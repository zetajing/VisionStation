"""Train and export the raw detection format that VisionStation imports."""

import argparse
import json
import os
from pathlib import Path

import matplotlib
import onnx
import torch
from matplotlib import font_manager
from onnxslim import slim
from ultralytics import YOLO, settings

BASE_MODEL = "yolov8n.pt"
RUN_NAME = "inspection"
EXPORT_OPSET = 13
CPU_DEVICE = "cpu"


def read_options():
    parser = argparse.ArgumentParser()
    parser.add_argument("data", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("size", type=int)
    parser.add_argument("epochs", type=int)
    parser.add_argument("batch", type=int)
    parser.add_argument("device", choices=["cpu", "0"])
    return parser.parse_args()


def resolve_device(requested):
    # 托管环境装的是 CPU 版 torch，选了 GPU 也必然失败，这里静默回退以免中断训练。
    if requested == CPU_DEVICE or torch.cuda.is_available():
        return requested
    print(f"CUDA 不可用，已回退到 CPU（torch {torch.__version__}）", flush=True)
    return CPU_DEVICE


def train_model(options):
    settings.update({"sync": False, "hub": False})
    configure_plot_font()
    print("Starting YOLOv8 detection training", flush=True)
    model = YOLO(BASE_MODEL)
    model.train(
        data=str(options.data),
        epochs=options.epochs,
        batch=options.batch,
        imgsz=options.size,
        device=resolve_device(options.device),
        workers=0,
        project=str(options.output),
        name=RUN_NAME,
        plots=True,
        # Fixed-camera geometry can encode the product state.
        fliplr=0.0,
        flipud=0.0,
    )
    weights = Path(model.trainer.best)
    if not weights.is_file():
        raise RuntimeError("Training completed without best.pt")
    return weights


def configure_plot_font():
    cache = os.getenv("YOLO_CONFIG_DIR")
    if not cache:
        return
    font = Path(cache) / "Ultralytics" / "Arial.Unicode.ttf"
    if font.is_file():
        font_manager.fontManager.addfont(font)
        matplotlib.rcParams["font.family"] = font_manager.FontProperties(fname=font).get_name()


def export_model(weights, size):
    model = YOLO(str(weights))
    network = model.model.cpu().float().eval().fuse(verbose=False)
    network.requires_grad_(False)
    head = network.model[-1]
    head.export = True
    head.dynamic = False
    head.format = "onnx"
    sample = torch.zeros(1, 3, size, size)
    exported = weights.with_suffix(".onnx")
    with torch.no_grad():
        network(sample)
        # 显式使用常规导出器，保证工位 OpenCV 读取的是静态无 NMS 的检测结果。
        torch.onnx.export(
            network,
            sample,
            str(exported),
            input_names=["images"],
            output_names=["output0"],
            opset_version=EXPORT_OPSET,
            dynamo=False,
        )
    graph = slim(onnx.load(exported))
    onnx.checker.check_model(graph)
    onnx.save(graph, exported)
    metadata_path = exported.with_suffix(".json")
    metadata_path.write_text(
        json.dumps({"image_size": size, "classes": model.names}, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(f"ONNX: {exported}", flush=True)


if __name__ == "__main__":
    options = read_options()
    export_model(train_model(options), options.size)
