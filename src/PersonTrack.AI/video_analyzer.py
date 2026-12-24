"""分析主流程：读帧 → 抽帧 → YOLO 检测 → BoT-SORT 追踪 → 输出每帧人员坐标。

区域、单线、双线计数完全由 C# 负责，Python 只输出 trackId、检测框和视频时间。
"""
from __future__ import annotations

import time
from dataclasses import dataclass
from datetime import datetime, timedelta
from typing import Iterator, Optional

from identity_provider import DisabledIdentityProvider, IdentityProvider
from person_detector import PersonDetector
from person_tracker import PersonTracker
from video_reader import VideoReader


@dataclass
class AnalyzerSettings:
    camera_id: str = "Camera01"
    session_id: str = ""
    confidence: float = 0.35
    analysis_fps: float = 15.0
    start_ms: int = 0
    end_ms: Optional[int] = None
    tracker_config: str = "botsort.yaml"


class VideoAnalyzer:
    """一次视频分析会话。每次调用 analyze 都对应一个新的 SessionId。"""

    def __init__(self, detector: PersonDetector, identity_provider: Optional[IdentityProvider] = None):
        self.detector = detector
        self.tracker = PersonTracker(detector)
        self.identity_provider = identity_provider or DisabledIdentityProvider()

    def analyze(self, source: str, settings: AnalyzerSettings, stop_event=None,
                base_time: Optional[datetime] = None) -> Iterator[dict]:
        reader = VideoReader(source)
        reader.open()
        try:
            info = reader.get_info()
            step = 1
            if info.fps > 0 and settings.analysis_fps > 0:
                step = max(1, int(round(info.fps / settings.analysis_fps)))
            session_id = settings.session_id or ("Session-" + datetime.now().strftime("%Y%m%d-%H%M%S"))
            base = base_time or datetime.now().astimezone()
            started = time.perf_counter()
            source_index = 0
            analyzed = 0

            while True:
                if stop_event is not None and stop_event.is_set():
                    break
                ok, frame = reader.read()
                if not ok:
                    break
                offset_ms = reader.position_ms
                if offset_ms < settings.start_ms:
                    source_index += 1
                    continue
                if settings.end_ms is not None and offset_ms > settings.end_ms:
                    break
                if source_index % step != 0:
                    source_index += 1
                    continue

                people = self.tracker.update(frame, settings.confidence)
                elapsed = max(time.perf_counter() - started, 1e-6)
                processing_fps = (analyzed + 1) / elapsed
                video_time = base + timedelta(milliseconds=offset_ms)
                yield {
                    "type": "frame",
                    "cameraId": settings.camera_id,
                    "sessionId": session_id,
                    "frameIndex": source_index,
                    "videoTime": video_time.isoformat(timespec="milliseconds"),
                    "videoOffsetMs": offset_ms,
                    "frameWidth": info.width,
                    "frameHeight": info.height,
                    "processingFps": round(processing_fps, 2),
                    "inferenceDevice": self.detector.device_name,
                    "persons": [self._build_person(frame, person) for person in people],
                }
                analyzed += 1
                source_index += 1
        finally:
            reader.close()

    def _build_person(self, frame, person) -> dict:
        identity = self.identity_provider.identify(frame, person)
        return {
            "trackId": person.track_id,
            "confidence": round(person.confidence, 4),
            "boundingBox": {
                "x": round(person.x, 2),
                "y": round(person.y, 2),
                "width": round(person.width, 2),
                "height": round(person.height, 2),
            },
            "personId": identity.person_id,
            "personName": identity.person_name,
            "identityStatus": identity.identity_status,
            "faceSimilarity": identity.face_similarity,
        }

