"""模拟驱动故障和设备选择，不依赖测试机显卡或模型权重。"""

import sys
import unittest
from pathlib import Path
from unittest.mock import MagicMock, patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src" / "PersonTrack.AI"))
from person_detector import PersonDetector


class DeviceSelectionTests(unittest.TestCase):
    def setUp(self):
        self.cuda = MagicMock()
        self.cuda.is_available.return_value = False
        self.core = MagicMock()
        self.core.available_devices = ["CPU", "GPU.0"]
        self.yolo = MagicMock()
        self.model = self.yolo.return_value
        self.model.track.return_value = []
        self.compiled = self.model.predictor.model.ov_compiled_model
        self.compiled.get_property.return_value = ["GPU.0"]
        modules = {
            "torch": MagicMock(cuda=self.cuda),
            "openvino": MagicMock(Core=MagicMock(return_value=self.core)),
            "ultralytics": MagicMock(YOLO=self.yolo),
        }
        self.enterContext(patch.dict(sys.modules, modules))
        self.enterContext(patch("person_detector.get_openvino_directory", return_value=Path("test_openvino_model")))
        self.detector = PersonDetector("test.pt")

    def test_cuda_first(self):
        self.cuda.is_available.return_value = True
        self.model.predictor.device.type = "cuda"
        self.detector.track(None)
        self.assertEqual(self.detector.device, "cuda:0")

    def test_no_gpu(self):
        self.core.available_devices = ["CPU", "NPU"]
        self.detector.track(None)
        self.assertEqual(self.detector.device, "cpu")

    def test_gpu_failure_retries_first_frame_only(self):
        self.model.track.side_effect = [RuntimeError("GPU compile failed"), [], []]
        with self.assertLogs("persontrack.detector", level="WARNING"):
            self.detector.track(None)
        self.detector.track(None)
        self.assertEqual([call.kwargs["device"] for call in self.model.track.call_args_list], ["xpu", "cpu", "cpu"])

    def test_openvino_cpu_is_not_reported_as_gpu(self):
        self.compiled.get_property.return_value = ["CPU"]
        with self.assertLogs("persontrack.detector", level="WARNING"):
            self.detector.track(None)
        self.assertEqual(self.detector.device_name, "CPU")

    def test_do_not_reset_tracker_on_later_failure(self):
        self.detector.track(None)
        self.assertEqual(self.detector.device_name, "Intel GPU")
        self.model.track.side_effect = RuntimeError("device lost")
        with self.assertRaisesRegex(RuntimeError, "device lost"):
            self.detector.track(None)
        self.yolo.assert_called_once()

    def test_explicit_gpu_does_not_silently_fallback(self):
        self.model.track.side_effect = RuntimeError("GPU unavailable")
        with self.assertRaisesRegex(RuntimeError, "GPU unavailable"):
            PersonDetector("test.pt", device="xpu").track(None)


if __name__ == "__main__":
    unittest.main()
