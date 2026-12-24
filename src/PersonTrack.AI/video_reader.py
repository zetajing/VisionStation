"""OpenCV 视频读取：本地 MP4/AVI/MKV 与 RTSP。RTSP 断线由分析主循环负责重连。"""
from __future__ import annotations

from dataclasses import dataclass

import cv2


class VideoOpenError(RuntimeError):
    """无法打开视频源。"""


@dataclass(frozen=True)
class VideoInfo:
    width: int
    height: int
    fps: float
    frame_count: int


class VideoReader:
    """按帧读取视频，position_ms 返回当前帧在视频中的毫秒偏移。"""

    def __init__(self, source: str, connect_timeout_ms: int = 5000):
        self.source = source
        self.connect_timeout_ms = connect_timeout_ms
        self.is_stream = source.lower().startswith(("rtsp://", "rtmp://", "http://", "https://"))
        self._capture = None

    def open(self) -> None:
        self.close()
        if self.is_stream:
            # 部分 OpenCV 构建不支持超时参数，失败时回退到普通打开方式。
            try:
                params = [
                    cv2.CAP_PROP_OPEN_TIMEOUT_MSEC, float(self.connect_timeout_ms),
                    cv2.CAP_PROP_READ_TIMEOUT_MSEC, float(self.connect_timeout_ms),
                ]
                capture = cv2.VideoCapture(self.source, cv2.CAP_FFMPEG, params)
            except (TypeError, cv2.error):
                capture = cv2.VideoCapture(self.source)
        else:
            capture = cv2.VideoCapture(self.source)
        if not capture.isOpened():
            capture.release()
            raise VideoOpenError(f"无法打开视频源：{self.source}")
        self._capture = capture

    def get_info(self) -> VideoInfo:
        if self._capture is None:
            raise VideoOpenError("视频尚未打开。")
        return VideoInfo(
            width=int(self._capture.get(cv2.CAP_PROP_FRAME_WIDTH)),
            height=int(self._capture.get(cv2.CAP_PROP_FRAME_HEIGHT)),
            fps=float(self._capture.get(cv2.CAP_PROP_FPS) or 0.0),
            frame_count=int(self._capture.get(cv2.CAP_PROP_FRAME_COUNT) or 0),
        )

    def read(self):
        if self._capture is None:
            raise VideoOpenError("视频尚未打开。")
        ok, frame = self._capture.read()
        if not ok:
            return False, None
        return True, frame

    @property
    def position_ms(self) -> int:
        if self._capture is None:
            return 0
        return int(self._capture.get(cv2.CAP_PROP_POS_MSEC) or 0)

    def close(self) -> None:
        if self._capture is not None:
            self._capture.release()
            self._capture = None

