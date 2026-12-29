"""YOLO 人员检测。第一版使用预训练 yolo11s.pt，只保留 COCO 类别 0（person）。"""

from __future__ import annotations

import hashlib
import logging
import os
import shutil
import tempfile
import threading
from dataclasses import dataclass
from pathlib import Path
from typing import Any

PERSON_CLASS_ID = 0
LOGGER = logging.getLogger("persontrack.detector")


def export_openvino(model_path: Path) -> Path:
    """发布时从同一份权重导出动态尺寸模型，保持原有等比例缩放和补边。"""
    from ultralytics import YOLO

    directory = Path(YOLO(str(model_path)).export(format="openvino", dynamic=True, device="cpu", imgsz=640))
    digest = hashlib.sha256(model_path.read_bytes()).hexdigest()
    (directory / "source.sha256").write_text(digest, encoding="ascii")
    return directory


def get_openvino_directory(model_path: Path) -> Path:
    directory = model_path.with_name(model_path.stem + "_openvino_model")
    signature = directory / "source.sha256"
    digest = hashlib.sha256(model_path.read_bytes()).hexdigest()
    if signature.exists() and signature.read_text(encoding="ascii") == digest:
        return directory

    # 源码运行或替换权重时按内容缓存，避免每次重启都转换模型或写入安装目录。
    default_root = Path(os.getenv("LOCALAPPDATA", Path.home())) / "PersonTrack"
    cache = Path(os.getenv("PERSONTRACK_DATA_DIR") or default_root) / "models" / digest
    target = cache / directory.name
    if target.is_dir():
        return target
    cache.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=cache) as temporary:
        copy = Path(temporary) / model_path.name
        shutil.copyfile(model_path, copy)
        exported = export_openvino(copy)
        try:
            exported.rename(target)
        except FileExistsError:
            LOGGER.info("另一进程已完成模型导出：%s", target)
    return target


@dataclass
class Detection:
    track_id: int | None
    confidence: float
    x: float
    y: float
    width: float
    height: float


class PersonDetector:
    """首帧选择推理设备并加载 YOLO，后续帧沿用同一模型。"""

    def __init__(self, model_path: str, confidence: float = 0.35, device: str | None = None):
        self.model_path = model_path
        self.confidence = confidence
        self.requested_device = device or "auto"
        self.device = "pending"
        self.device_name = "初始化中"
        self._model = None
        self._init_lock = threading.Lock()

    def _candidate_devices(self):
        if self.requested_device != "auto":
            yield self.requested_device
            return

        import torch

        try:
            has_cuda = torch.cuda.is_available()
        except Exception:
            LOGGER.warning("CUDA 探测失败，继续检查 Intel GPU", exc_info=True)
            has_cuda = False
        if has_cuda:
            yield "cuda:0"
        try:
            import openvino as ov

            if any(name.split(".")[0] == "GPU" for name in ov.Core().available_devices):
                yield "xpu"
        except Exception:
            LOGGER.warning("Intel GPU 探测失败，使用 CPU", exc_info=True)
        yield "cpu"

    @staticmethod
    def _infer(model, device, frame, threshold, tracker_config):
        if tracker_config is None:
            return model.predict(frame, classes=[PERSON_CLASS_ID], conf=threshold, device=device, verbose=False)
        return model.track(
            frame,
            persist=True,
            classes=[PERSON_CLASS_ID],
            conf=threshold,
            tracker=tracker_config,
            device=device,
            verbose=False,
        )

    def _run_first_frame(self, frame, threshold, tracker_config):
        from ultralytics import YOLO

        # 只有成功处理首帧才采用该模型。失败的候选模型及其追踪状态一起丢弃。
        for device in self._candidate_devices():
            try:
                if device == "xpu":
                    directory = get_openvino_directory(Path(self.model_path))
                    model = YOLO(str(directory), task="detect")
                else:
                    model = YOLO(self.model_path)
                results = self._infer(model, device, frame, threshold, tracker_config)
                if device == "xpu":
                    compiled = model.predictor.model.ov_compiled_model
                    devices = compiled.get_property("EXECUTION_DEVICES")
                    if not devices or not all(name.startswith("GPU") for name in devices):
                        raise RuntimeError(f"OpenVINO 实际执行设备为 {devices}")
                    self.device_name = "Intel GPU"
                elif device == "cpu":
                    self.device_name = "CPU"
                else:
                    if model.predictor.device.type != "cuda":
                        raise RuntimeError(f"CUDA 实际执行设备为 {model.predictor.device}")
                    self.device_name = str(model.predictor.device).upper()
                self.device = device
                self._model = model
                LOGGER.info("推理设备：%s", self.device_name)
                return results
            except Exception:
                if device == "cpu" or self.requested_device != "auto":
                    raise
                LOGGER.warning("%s 推理初始化失败，尝试下一设备", device, exc_info=True)

    def _run(self, frame, confidence, tracker_config) -> list[Detection]:
        threshold = self.confidence if confidence is None else confidence
        if self._model is None:
            with self._init_lock:
                if self._model is None:
                    return self._to_detections(self._run_first_frame(frame, threshold, tracker_config))
        # 已经输出追踪 ID 后不静默更换模型，以免同一会话内 ID 重置导致重复计数。
        results = self._infer(self._model, self.device, frame, threshold, tracker_config)
        return self._to_detections(results)

    def detect(self, frame: Any, confidence: float | None = None) -> list[Detection]:
        return self._run(frame, confidence, None)

    def track(
        self, frame: Any, tracker_config: str = "botsort.yaml", confidence: float | None = None
    ) -> list[Detection]:
        """使用 ultralytics 内置 BoT-SORT 追踪器，persist=True 让同一视频会话保持 track id。"""
        return self._run(frame, confidence, tracker_config)

    def reset_tracking(self) -> None:
        predictor = getattr(self._model, "predictor", None)
        trackers = getattr(predictor, "trackers", None) if predictor is not None else None
        if trackers:
            for tracker in trackers:
                tracker.reset()
            # persist=True 会复用已有槽位。清空后下一会话按本次 YAML 创建追踪器，保留模型权重。
            predictor.trackers = []

    @staticmethod
    def _to_detections(results: Any) -> list[Detection]:
        detections: list[Detection] = []
        for result in results:
            boxes = result.boxes
            if boxes is None:
                continue
            for index in range(len(boxes)):
                x1, y1, x2, y2 = boxes.xyxy[index].tolist()
                track_id: int | None = None
                if boxes.id is not None:
                    track_id = int(boxes.id[index].item())
                detections.append(
                    Detection(
                        track_id=track_id,
                        confidence=float(boxes.conf[index].item()),
                        x=float(x1),
                        y=float(y1),
                        width=float(x2 - x1),
                        height=float(y2 - y1),
                    )
                )
        return detections
