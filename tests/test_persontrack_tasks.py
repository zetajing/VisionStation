"""离线检查任务互斥、断流、背压和会话清理。"""

import asyncio
import sys
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import AsyncMock, Mock, patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src" / "PersonTrack.AI"))
import main


class TaskTests(unittest.IsolatedAsyncioTestCase):
    def setUp(self):
        self.manager = main.TaskManager()
        self.enterContext(patch.object(main, "manager", self.manager))
        self.detector = Mock(device_name="CPU")
        self.detector.track.return_value = []
        self.manager.model_future = main.Future()
        self.manager.model_future.set_result(self.detector)
        self.reader = Mock(is_stream=False, position_ms=0)
        self.reader.get_info.return_value = SimpleNamespace(fps=15, width=320, height=240, frame_count=1)
        self.reader_factory = self.enterContext(patch("video_analyzer.VideoReader", return_value=self.reader))

    def create(self, subscribed=True, **settings):
        request = main.TaskRequest(source="offline", **settings)
        task = self.manager.create(request, asyncio.get_running_loop())
        task.subscribed = subscribed
        return task

    async def test_busy_until_cancel_is_complete(self):
        task = self.create(False)
        await main.stop_task(task.task_id)
        with self.assertRaises(main.HTTPException) as error:
            self.create()
        self.assertEqual(error.exception.status_code, 409)
        await task.worker
        self.assertEqual(task.status, "stopped")
        self.assertIsNone(self.manager.active)

    async def test_session_reset_and_tracker_selection(self):
        for config in ("botsort.yaml", "bytetrack.yaml"):
            self.reader.read.side_effect = [(True, 1), (False, None)]
            task = self.create(trackerConfig=config, videoConnectTimeoutMs=1500)
            await task.worker
            self.assertEqual((task.status, task.frames), ("completed", 1))
            self.detector.track.assert_called_with(1, config, 0.35)
            self.reader_factory.assert_called_with("offline", 1500)
        self.assertEqual(self.detector.reset_tracking.call_count, 4)
        self.assertEqual(self.reader.close.call_count, 2)

    async def test_network_loss_and_truncated_recording(self):
        for is_stream, code in [(True, "stream_interrupted"), (False, "analysis_failed")]:
            self.reader.is_stream = is_stream
            self.reader.read.return_value = (False, None)
            with self.assertLogs("persontrack.ai", level="ERROR"):
                task = self.create()
                await task.worker
            self.assertEqual(task.status, "failed")
            self.assertEqual(task.queue.get_nowait()["code"], code)
            self.assertEqual(task.queue.get_nowait()["status"], "failed")
        self.assertEqual(self.detector.reset_tracking.call_count, 4)

    async def test_queue_timeout_preserves_terminal_messages(self):
        self.reader.read.return_value = (True, 1)
        with (
            patch.object(main, "MAX_PENDING_FRAMES", 1),
            patch.object(main, "QUEUE_TIMEOUT_SECONDS", 0.02),
            self.assertLogs("persontrack.ai", level="ERROR"),
        ):
            task = self.create()
            await asyncio.wait_for(task.worker, 2)
        self.assertEqual((task.status, task.frames), ("failed", 1))
        self.assertEqual([task.queue.get_nowait()["type"] for _ in range(3)], ["frame", "error", "finished"])
        self.reader.close.assert_called_once()

    async def test_subscription_deadline_and_history_cleanup(self):
        with patch.object(main, "MAX_HISTORY", 1), patch.object(main, "HISTORY_SECONDS", 0.1):
            with patch.object(main, "SUBSCRIBE_TIMEOUT_SECONDS", 0), self.assertLogs("persontrack.ai", level="ERROR"):
                first = self.create(False)
                await first.worker
                second = self.create(False)
                await second.worker
            self.assertEqual(first.status, "failed")
            self.assertIsNone(self.manager.get(first.task_id))
            self.assertIsNotNone(self.manager.get(second.task_id))
            await asyncio.sleep(0.15)
            self.assertFalse(self.manager._tasks)

    async def test_disconnect_during_preload(self):
        self.manager.model_future = main.Future()
        task = self.create(False)
        socket = AsyncMock()
        socket.receive.return_value = {"type": "websocket.disconnect"}
        await asyncio.wait_for(main.task_stream(socket, task.task_id), 2)
        self.assertEqual(task.status, "stopped")
        self.assertTrue(task.queue.empty())
        self.assertIsNone(self.manager.active)

    async def test_stream_delivers_all_frames_and_releases_queue(self):
        self.reader.read.side_effect = [(True, 1), (True, 2), (False, None)]
        socket = AsyncMock()
        socket.receive.side_effect = asyncio.Event().wait
        task = self.create(False)
        await asyncio.wait_for(main.task_stream(socket, task.task_id), 2)
        messages = [call.args[0] for call in socket.send_json.call_args_list]
        self.assertEqual([message["type"] for message in messages], ["frame", "frame", "finished"])
        self.assertEqual(messages[-1]["frames"], 2)
        self.assertTrue(task.queue.empty())
        socket.close.assert_awaited_once_with(code=1000)

    async def test_stop_interrupts_full_queue_wait(self):
        self.reader.read.return_value = (True, 1)
        with patch.object(main, "MAX_PENDING_FRAMES", 1), patch.object(main, "QUEUE_TIMEOUT_SECONDS", 30):
            task = self.create()
            await asyncio.sleep(0.2)
            self.assertEqual(task.frames, 1)
            task.stop_event.set()
            await asyncio.wait_for(task.worker, 2)
        self.assertEqual(task.status, "stopped")

    async def test_send_timeout_closes_with_error_code(self):
        self.reader.read.side_effect = [(True, 1), (False, None)]
        socket = AsyncMock()
        socket.receive.side_effect = asyncio.Event().wait

        async def slow_send(message):
            await asyncio.sleep(1)

        socket.send_json.side_effect = slow_send
        with patch.object(main, "SEND_TIMEOUT_SECONDS", 0.02), self.assertLogs("persontrack.ai", level="WARNING"):
            task = self.create(False)
            await asyncio.wait_for(main.task_stream(socket, task.task_id), 2)
        socket.close.assert_awaited_once_with(code=1011)
