"""检查 AI 生命周期、预热状态和分析请求取消，不访问摄像头或现场数据库。"""

import asyncio
import sys
import threading
import unittest
from pathlib import Path
from unittest.mock import MagicMock, patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src" / "PersonTrack.AI"))
import main


class PreloadTests(unittest.IsolatedAsyncioTestCase):
    def setUp(self):
        self.manager = main.TaskManager()
        self.manager.model_path = __file__
        self.enterContext(patch.object(main, "manager", self.manager))
        self.enterContext(patch.dict(sys.modules, {"torchvision": MagicMock()}))
        self.detector = self.enterContext(patch("person_detector.PersonDetector")).return_value
        self.detector.device_name = "CPU"

    async def test_load_once_before_first_task(self):
        gate = threading.Event()
        self.detector.track.side_effect = lambda frame: gate.wait(5)
        async with main.lifespan(main.app):
            try:
                self.assertFalse(main.health()["modelLoaded"])
                cancel = threading.Event()
                cancel.set()
                self.assertIsNone(await asyncio.to_thread(self.manager.get_detector, cancel))
            finally:
                gate.set()
            for _ in range(2):
                detector = await asyncio.to_thread(self.manager.get_detector, threading.Event())
                self.assertIs(detector, self.detector)
            self.assertTrue(main.health()["modelLoaded"])
            self.assertEqual(main.health()["inferenceDevice"], "CPU")
            self.detector.track.assert_called_once()
            self.detector.reset_tracking.assert_called_once()
            self.assertFalse(self.manager._tasks)

    async def test_failed_warmup_is_not_ready(self):
        self.detector.track.side_effect = RuntimeError("warmup failed")
        with self.assertLogs("persontrack.ai", level="ERROR"):
            async with main.lifespan(main.app):
                with self.assertRaisesRegex(RuntimeError, "warmup failed"):
                    await asyncio.to_thread(self.manager.get_detector, threading.Event())
                self.assertFalse(main.health()["modelLoaded"])
                self.assertEqual(main.health()["modelError"], "warmup failed")


if __name__ == "__main__":
    unittest.main()
