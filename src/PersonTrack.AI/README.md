# PersonTrack.AI

PersonTrack 的 Python AI 服务：读取视频、YOLO 人员检测、BoT-SORT 多人追踪，
并把每帧 `trackId`、检测框和视频时间通过 HTTP API / WebSocket 交给 C#。

**Python 不做计数。** 区域、单线、双线、行程等业务判断全部在 `PersonTrack.Core` 中，
避免两套实现产生不同结果。

## 安装与运行

```powershell
cd src/PersonTrack.AI
python -m pip install -r requirements.txt
# 把 yolo11s.pt 放到 models/ 目录（首次使用也可由 ultralytics 自动下载）
python main.py --host 127.0.0.1 --port 8765 --model models/yolo11s.pt
```

本地 MP4 / AVI / MKV 和 RTSP 都由 OpenCV 的 FFmpeg 后端解码。
RTSP 断线后由 C# 侧重连并新建 SessionId，旧会话的状态机不会串到新会话。

## 接口

| 方法 | 路径 | 用途 |
|---|---|---|
| GET | `/health` | 服务、模型与身份接口状态 |
| POST | `/api/tasks` | 创建分析任务（cameraId、source、startMs、endMs 等） |
| GET | `/api/tasks/{taskId}` | 查询任务状态与已处理帧数 |
| POST | `/api/tasks/{taskId}/stop` | 停止任务 |
| WS | `/ws/tasks/{taskId}` | 接收 `type=frame` 的每帧人员坐标，结束后收到 `type=finished` |

帧消息示例：

```json
{
  "type": "frame",
  "cameraId": "Camera01",
  "sessionId": "Session-20261224-083000",
  "frameIndex": 120,
  "videoTime": "2026-12-24T08:30:15.320+08:00",
  "videoOffsetMs": 3200,
  "frameWidth": 1920,
  "frameHeight": 1080,
  "processingFps": 18.5,
  "persons": [
    {
      "trackId": 18,
      "confidence": 0.91,
      "boundingBox": {"x": 350, "y": 180, "width": 100, "height": 300},
      "personId": null,
      "personName": null,
      "identityStatus": "Disabled",
      "faceSimilarity": null
    }
  ]
}
```

## 人脸识别预留

- `identity_provider.py` 定义 `IdentityProvider.identify(frame, detection)`。
- 第一版只有 `DisabledIdentityProvider`，不导入 InsightFace、不加载人脸模型、不采集人脸特征。
- 后续增加 `InsightFaceIdentityProvider` 时只改 `_build_person` 的身份字段，C# 计数逻辑无需改动。

