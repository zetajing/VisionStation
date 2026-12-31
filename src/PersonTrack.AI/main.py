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
import time
import uuid
from concurrent.futures import Future, ThreadPoolExecutor
from contextlib import asynccontextmanager
from pathlib import Path

from fastapi import FastAPI, HTTPException, WebSocket, WebSocketDisconnect
from pydantic import BaseModel, Field
from video_analyzer import AnalyzerSettings, VideoAnalyzer
from video_reader import StreamInterrupted

logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s %(message)s")
LOGGER = logging.getLogger("persontrack.ai")

BASE_DIR = Path(__file__).resolve().parent
DEFAULT_MODEL_PATH = BASE_DIR / "models" / "yolo11s.pt"

MODEL_LOAD_TIMEOUT_SECONDS = 180


@asynccontextmanager
async def lifespan(app: FastAPI):
    # 每个服务进程只提交一次加载任务，HTTP 线程在编译模型期间仍能响应健康检查。
    with ThreadPoolExecutor(max_workers=1, thread_name_prefix="model-loader") as executor:
        manager.model_future = executor.submit(manager.load_model)
        try:
            yield
        finally:
            if manager.active is not None:
                manager.active.stop_event.set()
                await manager.active.worker


app = FastAPI(title="PersonTrack AI Service", version="0.1.0", lifespan=lifespan)


class TaskRequest(BaseModel):
    cameraId: str = "Camera01"
    sessionId: str = ""
    source: str
    startMs: int = 0
    endMs: int | None = None
    confidence: float = 0.35
    analysisFps: float = 15.0
    trackerConfig: str = "botsort.yaml"
    videoConnectTimeoutMs: int = Field(default=5000, ge=500, le=60000)


SUBSCRIBE_TIMEOUT_SECONDS = 15
# 桌面端界面或写库偶尔卡顿时，服务端等待队列腾出位置和发送完成的时间。
# 超时后任务失败并尽量把 error 与 finished 发出，再发送关闭帧，避免直接断开连接。
QUEUE_TIMEOUT_SECONDS = 30
SEND_TIMEOUT_SECONDS = 30
CLOSE_TIMEOUT_SECONDS = 2
MAX_PENDING_FRAMES = 64
HISTORY_SECONDS = 600
MAX_HISTORY = 100


class AnalysisTask:
    def __init__(self, task_id: str, request: TaskRequest, loop: asyncio.AbstractEventLoop, manager: TaskManager):
        self.task_id = task_id
        self.request = request
        self.loop = loop
        self.manager = manager
        # 帧数由信号量限制，额外保留 error 和 finished 的位置。
        self.queue = asyncio.Queue(maxsize=MAX_PENDING_FRAMES + 2)
        self.slots = threading.BoundedSemaphore(MAX_PENDING_FRAMES)
        self.stop_event = threading.Event()
        self.subscribed = False
        self.status = "pending"
        self.error = ""
        self.frames = 0
        self.worker: asyncio.Task | None = None

    async def run(self) -> None:
        try:
            deadline = self.loop.time() + SUBSCRIBE_TIMEOUT_SECONDS
            while not self.subscribed and not self.stop_event.is_set():
                if self.loop.time() >= deadline:
                    raise TimeoutError("等待 WebSocket 订阅超时")
                await asyncio.sleep(0.1)
            if not self.stop_event.is_set():
                self.status = "running"
                await asyncio.to_thread(self._analyze)
            self.status = "stopped" if self.stop_event.is_set() else "completed"
        except Exception as error:
            if self.stop_event.is_set():
                self.status = "stopped"
                return
            LOGGER.exception("分析任务失败：%s", self.task_id)
            self.status = "failed"
            self.error = str(error)
            code = "stream_interrupted" if isinstance(error, StreamInterrupted) else "analysis_failed"
            self.queue.put_nowait({"type": "error", "taskId": self.task_id, "message": self.error, "code": code})
        finally:
            self.queue.put_nowait(
                {"type": "finished", "taskId": self.task_id, "status": self.status, "frames": self.frames}
            )
            self.manager.finish(self)

    def _analyze(self) -> None:
        detector = self.manager.get_detector(self.stop_event)
        if detector is None:
            return
        try:
            detector.reset_tracking()
            settings = AnalyzerSettings(
                camera_id=self.request.cameraId,
                session_id=self.request.sessionId,
                confidence=self.request.confidence,
                analysis_fps=self.request.analysisFps,
                start_ms=self.request.startMs,
                end_ms=self.request.endMs,
                tracker_config=self.request.trackerConfig,
                connect_timeout_ms=self.request.videoConnectTimeoutMs,
            )
            analyzer = VideoAnalyzer(detector)
            for message in analyzer.analyze(self.request.source, settings, self.stop_event):
                if self.stop_event.is_set():
                    break
                if not self._acquire_slot():
                    if self.stop_event.is_set():
                        break
                    raise TimeoutError("结果队列已满，客户端未及时接收，分析不完整")
                self.loop.call_soon_threadsafe(self.queue.put_nowait, message)
                self.frames += 1
        finally:
            detector.reset_tracking()

    def _acquire_slot(self) -> bool:
        # 队列满时客户端可能只是短暂卡顿；分小段等待，用户停止分析时能立即退出。
        deadline = time.monotonic() + QUEUE_TIMEOUT_SECONDS
        while not self.stop_event.is_set():
            remaining = deadline - time.monotonic()
            if remaining <= 0:
                return False
            if self.slots.acquire(timeout=min(0.2, remaining)):
                return True
        return False


class TaskManager:
    def __init__(self) -> None:
        self.model_path = str(DEFAULT_MODEL_PATH)
        self.device = "auto"
        self.active: AnalysisTask | None = None
        self._tasks: dict[str, AnalysisTask] = {}
        self.model_future: Future | None = None

    def load_model(self):
        try:
            if not Path(self.model_path).is_file():
                raise FileNotFoundError(f"未找到模型：{self.model_path}")
            import numpy as np
            import torchvision  # noqa: F401 - 提前加载密集检测框的 NMS 依赖
            from person_detector import PersonDetector

            detector = PersonDetector(self.model_path, device=self.device)
            # 按常见 16:9 录像预热检测和跟踪。空白帧不进入分析管线，不产生业务记录。
            detector.track(np.zeros((360, 640, 3), dtype=np.uint8))
            detector.reset_tracking()
            LOGGER.info("模型预热完成：%s", detector.device_name)
            return detector
        except Exception:
            LOGGER.exception("模型预热失败")
            raise

    def get_detector(self, stop_event: threading.Event):
        future = self.model_future
        if future is None:
            raise RuntimeError("服务尚未启动模型加载")
        deadline = time.monotonic() + MODEL_LOAD_TIMEOUT_SECONDS
        while not future.done():
            # 停止分析仅取消本次等待，不中断其他请求共用的模型初始化。
            if stop_event.wait(0.1):
                return None
            if time.monotonic() >= deadline:
                raise TimeoutError("等待模型加载超时")
        return None if stop_event.is_set() else future.result()

    def create(self, request: TaskRequest, loop: asyncio.AbstractEventLoop) -> AnalysisTask:
        # 创建和释放均在同一事件循环中执行，停止请求不能提前释放模型。
        if self.active is not None:
            raise HTTPException(status_code=409, detail="AI 正在分析其他任务，请稍后重试")
        task = AnalysisTask(uuid.uuid4().hex, request, loop, self)
        self._tasks[task.task_id] = task
        self.active = task
        task.worker = loop.create_task(task.run())
        return task

    def finish(self, task: AnalysisTask) -> None:
        self.active = None
        while len(self._tasks) > MAX_HISTORY:
            del self._tasks[next(iter(self._tasks))]
        task.loop.call_later(HISTORY_SECONDS, self._tasks.pop, task.task_id, None)

    def get(self, task_id: str) -> AnalysisTask | None:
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
    future = manager.model_future
    finished = future is not None and future.done()
    error = future.exception() if finished else None
    loaded = finished and error is None
    return {
        "status": "ok",
        "service": "PersonTrack.AI",
        "version": "0.1.0",
        "modelPath": manager.model_path,
        "modelFileExists": Path(manager.model_path).is_file(),
        "modelLoaded": loaded,
        "modelError": (str(error) or type(error).__name__) if error is not None else "",
        "inferenceDevice": future.result().device_name if loaded else "",
        "identity": "Disabled",
    }


@app.post("/api/tasks")
async def create_task(request: TaskRequest) -> dict:
    task = manager.create(request, asyncio.get_running_loop())
    return {"taskId": task.task_id, "status": task.status}


@app.get("/api/tasks/{task_id}")
async def get_task(task_id: str) -> dict:
    task = manager.get(task_id)
    if task is None:
        raise HTTPException(status_code=404, detail="任务不存在")
    return manager.describe(task)


@app.post("/api/tasks/{task_id}/stop")
async def stop_task(task_id: str) -> dict:
    task = manager.get(task_id)
    if task is None:
        raise HTTPException(status_code=404, detail="任务不存在")
    if task.worker.done():
        return {"taskId": task.task_id, "status": task.status}
    task.stop_event.set()
    return {"taskId": task.task_id, "status": "stopping"}


@app.websocket("/ws/tasks/{task_id}")
async def task_stream(websocket: WebSocket, task_id: str) -> None:
    task = manager.get(task_id)
    if task is None:
        await websocket.close(code=4404)
        return
    if task.subscribed or task.worker.done():
        await websocket.close(code=4409)
        return
    task.subscribed = True
    close_code = 1000
    try:
        await websocket.accept()
        sender = asyncio.create_task(send_results(websocket, task))
        listener = asyncio.create_task(websocket.receive())
        try:
            finished, _ = await asyncio.wait([sender, listener], return_when=asyncio.FIRST_COMPLETED)
            for operation in finished:
                operation.result()
        finally:
            sender.cancel()
            listener.cancel()
            await asyncio.gather(sender, listener, return_exceptions=True)
    except (WebSocketDisconnect, OSError, TimeoutError, RuntimeError) as error:
        close_code = 1011
        LOGGER.warning("WebSocket 已断开或发送超时：%s（%s）", task_id, error)
    finally:
        task.stop_event.set()
        # 显式发送关闭帧完成握手；直接返回时 uvicorn 会直接断开 TCP，桌面端会报“未完成关闭握手”。
        try:
            await asyncio.wait_for(websocket.close(code=close_code), timeout=CLOSE_TIMEOUT_SECONDS)
        except (WebSocketDisconnect, OSError, TimeoutError, RuntimeError) as error:
            LOGGER.info("WebSocket 关闭握手未完成：%s（%s）", task_id, error)
        await task.worker
        while not task.queue.empty():
            task.queue.get_nowait()


async def send_results(websocket: WebSocket, task: AnalysisTask) -> None:
    while True:
        message = await task.queue.get()
        await asyncio.wait_for(websocket.send_json(message), timeout=SEND_TIMEOUT_SECONDS)
        if message["type"] == "frame":
            task.slots.release()
        if message["type"] == "finished":
            break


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
