"""分析主流程：读帧 → 抽帧 → YOLO 检测 → BoT-SORT 追踪 → 输出每帧人员坐标。

区域、单线、双线计数完全由 C# 负责，Python 只输出 trackId、检测框和视频时间。
"""

from __future__ import annotations

import time
import uuid
from collections.abc import Iterator
from dataclasses import dataclass
from datetime import datetime, timedelta

from identity_provider import DisabledIdentityProvider, IdentityProvider
from person_detector import PersonDetector
from person_tracker import PersonTracker
from video_reader import StreamInterrupted, VideoReader


@dataclass
class AnalyzerSettings:
    camera_id: str = "Camera01"
    session_id: str = ""
    confidence: float = 0.35
    analysis_fps: float = 15.0
    start_ms: int = 0
    end_ms: int | None = None
    tracker_config: str = "botsort.yaml"
    connect_timeout_ms: int = 5000


class VideoAnalyzer:
    """一次视频分析会话。每次调用 analyze 都对应一个新的 SessionId。"""

    def __init__(self, detector: PersonDetector, identity_provider: IdentityProvider | None = None):
        self.detector = detector
        self.identity_provider = identity_provider or DisabledIdentityProvider()

    def analyze(
        self, source: str, settings: AnalyzerSettings, stop_event=None, base_time: datetime | None = None
    ) -> Iterator[dict]:
        tracker = PersonTracker(self.detector, settings.tracker_config)
        reader = VideoReader(source, settings.connect_timeout_ms)
        reader.open()
        try:
            info = reader.get_info()
            step = 1
            if info.fps > 0 and settings.analysis_fps > 0:
                step = max(1, round(info.fps / settings.analysis_fps))
            session_id = settings.session_id or ("Session-" + uuid.uuid4().hex)
            base = base_time or datetime.now().astimezone()
            started = time.perf_counter()
            source_index = 0
            analyzed = 0

            while True:
                if stop_event is not None and stop_event.is_set():
                    break
                ok, frame = reader.read()
                if not ok:
                    if stop_event is not None and stop_event.is_set():
                        break
                    if reader.is_stream:
                        raise StreamInterrupted("网络视频流读取中断")
                    if source_index == 0 or source_index < info.frame_count:
                        raise OSError("录像读取提前结束，请检查视频文件")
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

                people = tracker.update(frame, settings.confidence)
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
