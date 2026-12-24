"""BoT-SORT 多人持续追踪。ultralytics 内置 tracker 返回的 track id 只在当前会话内有效。"""
from __future__ import annotations

from dataclasses import dataclass

from person_detector import PersonDetector


@dataclass
class TrackedPerson:
    track_id: int
    confidence: float
    x: float
    y: float
    width: float
    height: float


class PersonTracker:
    """调用 YOLO 的 track 接口，由 BoT-SORT 分配并保持 track_id。"""

    def __init__(self, detector: PersonDetector, tracker_config: str = "botsort.yaml"):
        self.detector = detector
        self.tracker_config = tracker_config

    def update(self, frame, confidence: float | None = None) -> list[TrackedPerson]:
        people: list[TrackedPerson] = []
        for detection in self.detector.track(frame, self.tracker_config, confidence):
            if detection.track_id is None:
                # 追踪器还没为这一帧建立 ID 时不猜测编号，C# 侧不会为它计数。
                continue
            people.append(TrackedPerson(
                track_id=detection.track_id,
                confidence=detection.confidence,
                x=detection.x, y=detection.y,
                width=detection.width, height=detection.height,
            ))
        return people

    def reset(self) -> None:
        self.detector.reset_tracking()

