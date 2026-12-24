"""YOLO 人员检测。第一版使用预训练 yolo11s.pt，只保留 COCO 类别 0（person）。"""
from __future__ import annotations

from dataclasses import dataclass
from typing import Any, Optional

PERSON_CLASS_ID = 0


@dataclass
class Detection:
    track_id: Optional[int]
    confidence: float
    x: float
    y: float
    width: float
    height: float


class PersonDetector:
    """包装 ultralytics YOLO 模型。首次创建时才导入 ultralytics 并加载权重。"""

    def __init__(self, model_path: str, confidence: float = 0.35, device: Optional[str] = None):
        from ultralytics import YOLO

        self.model_path = model_path
        self.confidence = confidence
        self.device = device
        self._model = YOLO(model_path)

    def detect(self, frame: Any, confidence: Optional[float] = None) -> list[Detection]:
        threshold = self.confidence if confidence is None else confidence
        results = self._model.predict(
            frame, classes=[PERSON_CLASS_ID], conf=threshold,
            device=self.device, verbose=False,
        )
        return self._to_detections(results)

    def track(self, frame: Any, tracker_config: str = "botsort.yaml",
              confidence: Optional[float] = None) -> list[Detection]:
        """使用 ultralytics 内置 BoT-SORT 追踪器，persist=True 让同一视频会话保持 track id。"""
        threshold = self.confidence if confidence is None else confidence
        results = self._model.track(
            frame, persist=True, classes=[PERSON_CLASS_ID], conf=threshold,
            tracker=tracker_config, device=self.device, verbose=False,
        )
        return self._to_detections(results)

    def reset_tracking(self) -> None:
        predictor = getattr(self._model, "predictor", None)
        trackers = getattr(predictor, "trackers", None) if predictor is not None else None
        if trackers:
            for tracker in trackers:
                tracker.reset()

    @staticmethod
    def _to_detections(results: Any) -> list[Detection]:
        detections: list[Detection] = []
        for result in results:
            boxes = result.boxes
            if boxes is None:
                continue
            for index in range(len(boxes)):
                x1, y1, x2, y2 = boxes.xyxy[index].tolist()
                track_id: Optional[int] = None
                if boxes.id is not None:
                    track_id = int(boxes.id[index].item())
                detections.append(Detection(
                    track_id=track_id,
                    confidence=float(boxes.conf[index].item()),
                    x=float(x1), y=float(y1), width=float(x2 - x1), height=float(y2 - y1),
                ))
        return detections

