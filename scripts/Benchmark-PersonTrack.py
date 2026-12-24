"""对本地录像执行完整 AI 分析，计时包含解码、检测和追踪，不包含界面和数据库。"""

import argparse
import json
import sys
import time
from pathlib import Path


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("video", type=Path)
    parser.add_argument("--device", choices=["auto", "cpu", "xpu", "cuda"], default="auto")
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--ai-dir", type=Path, default=Path(__file__).resolve().parents[1] / "src" / "PersonTrack.AI")
    args = parser.parse_args()
    if not args.video.is_file():
        parser.error("未找到本地录像")

    model = args.ai_dir.resolve() / "models" / "yolo11s.pt"
    if not model.is_file():
        parser.error("未找到模型 " + str(model))
    sys.path.insert(0, str(args.ai_dir.resolve()))
    from person_detector import PersonDetector
    from video_analyzer import AnalyzerSettings, VideoAnalyzer

    started = time.perf_counter()
    detector = PersonDetector(str(model), device=args.device)
    analyzer = VideoAnalyzer(detector)
    settings = AnalyzerSettings()
    first_frame = None
    frames = 0
    boxes = 0
    for frame in analyzer.analyze(str(args.video.resolve()), settings):
        if first_frame is None:
            first_frame = time.perf_counter()
        frames += 1
        boxes += len(frame["persons"])
    finished = time.perf_counter()
    if frames < 2 or first_frame is None:
        raise RuntimeError("分析帧数不足，无法测速")

    # 单独列出首帧耗时，避免把模型编译时间计入后续帧率。
    report = {
        "video": args.video.name,
        "requested": args.device,
        "device": detector.device,
        "device_name": detector.device_name,
        "frames": frames,
        "tracked_boxes": boxes,
        "first_frame_seconds": round(first_frame - started, 3),
        "total_seconds": round(finished - started, 3),
        "steady_fps": round((frames - 1) / (finished - first_frame), 2),
    }
    result = json.dumps(report, ensure_ascii=False, indent=2)
    args.output.write_text(result, encoding="utf-8")
    print(result)


if __name__ == "__main__":
    main()
