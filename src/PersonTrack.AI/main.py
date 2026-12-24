"""PersonTrack AI 服务入口。

HTTP API:
  GET  /health                     模型、设备与身份接口状态
  POST /api/tasks                  创建分析任务
  GET  /api/tasks/{task_id}        查询任务状态
  POST /api/tasks/{task_id}/stop   停止分析任务
  WS   /ws/tasks/{task_id}         实时接收每帧人员坐标

运行：python main.py --host 127.0.0.1 --port 8765 --model models/yolo11s.pt
"""
from __future__ import annotations

import argparse
import asyncio
import logging
import threading
import uuid
from pathlib import Path
from typing import Optional

from fastapi import FastAPI, HTTPException, WebSocket, WebSocketDisconnect
from pydantic import BaseModel

from video_analyzer import AnalyzerSettings, VideoAnalyzer

logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s %(message)s")
LOGGER = logging.getLogger("persontrack.ai")

BASE_DIR = Path(__file__).resolve().parent
DEFAULT_MODEL_PATH = BASE_DIR / "models" / "yolo11s.pt"

app = FastAPI(title="PersonTrack AI Service", version="0.1.0")


class TaskRequest(BaseModel):
    cameraId: str = "Camera01"
    sessionId: str = ""
    source: str
    startMs: int = 0
    endMs: Optional[int] = None
    confidence: float = 0.35
    analysisFps: float = 15.0
    trackerConfig: str = "botsort.yaml"


class AnalysisTask:
    def __init__(self, task_id: str, request: TaskRequest, loop: asyncio.AbstractEventLoop, manager: "TaskManager"):
        self.task_id = task_id
        self.request = request
        self.loop = loop
        self.manager = manager
        self.queue: asyncio.Queue = asyncio.Queue(maxsize=64)
        self.stop_event = threading.Event()
        self.status = "pending"
        self.error = ""
        self.frames = 0
        self.thread = threading.Thread(target=self._run, name="persontrack-" + task_id, daemon=True)

    def start(self) -> None:
        self.thread.start()

    def _emit(self, message: dict) -> None:
        future = asyncio.run_coroutine_threadsafe(self.queue.put(message), self.loop)
        try:
            future.result(timeout=5)
        except Exception:
            LOGGER.exception("推送帧消息超时或失败，任务 %s", self.task_id)
            future.cancel()

    def _run(self) -> None:
        self.status = "running"
        try:
            settings = AnalyzerSettings(
                camera_id=self.request.cameraId, session_id=self.request.sessionId,
                confidence=self.request.confidence, analysis_fps=self.request.analysisFps,
                start_ms=self.request.startMs, end_ms=self.request.endMs,
                tracker_config=self.request.trackerConfig,
            )
            detector = self.manager.get_detector()
            analyzer = VideoAnalyzer(detector)
            for message in analyzer.analyze(self.request.source, settings, self.stop_event):
                if self.stop_event.is_set():
                    break
                self.frames += 1
                self._emit(message)
            self.status = "stopped" if self.stop_event.is_set() else "completed"
        except Exception as error:
            LOGGER.exception("分析任务失败：%s", self.task_id)
            self.status = "failed"
            self.error = str(error)
            self._emit({"type": "error", "taskId": self.task_id, "message": str(error)})
        finally:
            self._emit({"type": "finished", "taskId": self.task_id, "status": self.status, "frames": self.frames})


class TaskManager:
    def __init__(self) -> None:
        self.model_path = str(DEFAULT_MODEL_PATH)
        self.device = "auto"
        self._tasks: dict[str, AnalysisTask] = {}
        self._detector = None
        self._detector_lock = threading.Lock()

    def get_detector(self):
        with self._detector_lock:
            if self._detector is None:
                # 候选框密集时 YOLO 才会用到 torchvision 的 NMS，提前加载避免播放中途停顿。
                import torchvision  # noqa: F401

                from person_detector import PersonDetector

                self._detector = PersonDetector(self.model_path, device=self.device)
            return self._detector

    def is_model_loaded(self) -> bool:
        return self._detector is not None and self._detector.device != "pending"

    def get_device_name(self) -> str:
        return self._detector.device_name if self._detector is not None else "待分析"

    def create(self, request: TaskRequest, loop: asyncio.AbstractEventLoop) -> AnalysisTask:
        task = AnalysisTask(uuid.uuid4().hex, request, loop, self)
        self._tasks[task.task_id] = task
        return task

    def get(self, task_id: str) -> Optional[AnalysisTask]:
        return self._tasks.get(task_id)

    def describe(self, task: AnalysisTask) -> dict:
        return {
            "taskId": task.task_id,
            "status": task.status,
            "frames": task.frames,
            "error": task.error,
            "cameraId": task.request.cameraId,
            "sessionId": task.request.sessionId,
            "source": task.request.source,
        }


manager = TaskManager()


@app.get("/health")
def health() -> dict:
    return {
        "status": "ok",
        "service": "PersonTrack.AI",
        "version": "0.1.0",
        "modelPath": manager.model_path,
        "modelFileExists": Path(manager.model_path).is_file(),
        "modelLoaded": manager.is_model_loaded(),
        "inferenceDevice": manager.get_device_name(),
        "identity": "Disabled",
    }


@app.post("/api/tasks")
async def create_task(request: TaskRequest) -> dict:
    task = manager.create(request, asyncio.get_running_loop())
    task.start()
    return {"taskId": task.task_id, "status": task.status}


@app.get("/api/tasks/{task_id}")
def get_task(task_id: str) -> dict:
    task = manager.get(task_id)
    if task is None:
        raise HTTPException(status_code=404, detail="任务不存在")
    return manager.describe(task)


@app.post("/api/tasks/{task_id}/stop")
def stop_task(task_id: str) -> dict:
    task = manager.get(task_id)
    if task is None:
        raise HTTPException(status_code=404, detail="任务不存在")
    task.stop_event.set()
    return {"taskId": task.task_id, "status": "stopping"}


@app.websocket("/ws/tasks/{task_id}")
async def task_stream(websocket: WebSocket, task_id: str) -> None:
    task = manager.get(task_id)
    if task is None:
        await websocket.close(code=4404)
        return
    await websocket.accept()
    try:
        while True:
            message = await task.queue.get()
            await websocket.send_json(message)
            if message.get("type") == "finished":
                break
    except WebSocketDisconnect:
        # 每个任务只有一个结果接收端。断开后停止读帧，避免无人消费时继续推理并阻塞队列。
        task.stop_event.set()
        LOGGER.info("WebSocket 客户端断开：%s", task_id)


def main() -> None:
    parser = argparse.ArgumentParser(description="PersonTrack AI 服务")
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--model", default=str(DEFAULT_MODEL_PATH))
    parser.add_argument("--device", choices=["auto", "cpu", "cuda", "xpu"], default="auto")
    args = parser.parse_args()
    manager.device = args.device
    manager.model_path = str(Path(args.model).resolve())

    import uvicorn

    uvicorn.run(app, host=args.host, port=args.port)


if __name__ == "__main__":
    main()

