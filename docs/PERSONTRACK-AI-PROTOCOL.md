# PersonTrack AI 服务通信接口

Python 服务（`src/PersonTrack.AI`）负责视频读取、YOLO 检测和 BoT-SORT 追踪，**不做任何计数**。
C# `PersonTrack.Core` 负责区域、单线、双线、行程、统计。两边通过 HTTP API 与 WebSocket 通信。

## 启动

```powershell
python main.py --host 127.0.0.1 --port 8765 --model models/yolo11s.pt
```

默认监听 `127.0.0.1:8765`。桌面端在“系统设置 → AI 服务地址”配置，例如 `http://127.0.0.1:8765`。

## HTTP API

| 方法 | 路径 | 说明 |
|---|---|---|
| GET | `/health` | 服务状态：`modelPath`、`modelFileExists`、`modelLoaded`、`identity` |
| POST | `/api/tasks` | 创建分析任务，立即返回 `taskId` |
| GET | `/api/tasks/{taskId}` | 查询 `status`、`frames`、`error` |
| POST | `/api/tasks/{taskId}/stop` | 设置停止标志，任务结束发送 `finished` |

### POST /api/tasks 请求体

```json
{
  "cameraId": "Camera01",
  "sessionId": "S-20261224-083000-ab12",
  "source": "D:\\videos\\east.mp4",
  "startMs": 0,
  "endMs": null,
  "confidence": 0.35,
  "analysisFps": 15.0,
  "trackerConfig": "botsort.yaml"
}
```

| 字段 | 说明 |
|---|---|
| cameraId | 摄像头编号，C# 侧用它过滤本摄像头的门禁配置 |
| sessionId | 视频分析会话编号；每次开始分析重新生成，重连/重新分析不沿用旧状态 |
| source | 本地视频绝对路径或 RTSP 地址 |
| startMs / endMs | 指定分析时间段（视频毫秒），endMs 为空表示到结尾 |
| confidence | 人员检测置信度阈值 |
| analysisFps | 目标分析帧率，Python 按 `round(sourceFps / analysisFps)` 抽帧 |
| videoConnectTimeoutMs | 网络视频打开和读帧超时，500～60000 ms，默认 5000 ms |
| trackerConfig | ultralytics 追踪器配置，默认 `botsort.yaml` |

响应：`{"taskId":"<32位十六进制>","status":"pending"}`。

## WebSocket 实时帧

连接：`ws://127.0.0.1:8765/ws/tasks/{taskId}`（HTTPS 基地址对应 `wss://`）。

服务逐条发送 JSON 文本消息，`type` 字段区分：

- `frame`：一帧的检测/追踪结果；
- `error`：任务异常，带 `message`；
- `finished`：任务结束，带 `status`（`completed` / `stopped` / `failed`）和 `frames`。

### frame 消息示例

```json
{
  "type": "frame",
  "cameraId": "Camera01",
  "sessionId": "S-20261224-083000-ab12",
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
      "boundingBox": { "x": 350, "y": 180, "width": 100, "height": 300 },
      "personId": null,
      "personName": null,
      "identityStatus": "Disabled",
      "faceSimilarity": null
    }
  ]
}
```

| 字段 | 说明 |
|---|---|
| frameIndex | 原始视频帧序号（0 开始），C# 用它定位画面 |
| videoOffsetMs | 该帧在视频中的毫秒偏移（`CAP_PROP_POS_MSEC`） |
| videoTime | 视频时间（`基时间 + videoOffsetMs`，带时区偏移） |
| processingFps | 截至本帧的 AI 处理速度 |
| persons[].trackId | BoT-SORT 当前会话内的临时编号，C# 的 TrackKey = (CameraId, SessionId, TrackId) |
| persons[].boundingBox | 原始视频像素，检测框左上角 x/y、宽高 |
| persons[].identityStatus | 第一版固定 `Disabled` |

## 第一版的身份字段

- `personId`、`personName`、`faceSimilarity` 第一版为 `null`。
- `identityStatus` 取值为 `Disabled | Unknown | Pending | Confirmed | Conflict`，第一版固定 `Disabled`。
- Python `identity_provider.py` 的 `IdentityProvider.identify(frame, detection)` 是预留接口，
  `DisabledIdentityProvider` 不导入 InsightFace、不加载人脸模型、不读取任何人脸数据。
- 后续接 InsightFace 时只填这四个字段；C# 的计数、区域、行程逻辑不用改。
  C# 侧 `IPersonIdentityProvider` 抛异常时只记日志并按 Unknown 继续计数。

## 会话与错误处理约定

- 每次“开始分析”生成新 `SessionId`；C# 的 `DoorCounter`/`AreaAnalyzer` 状态都以 TrackKey 为键，
  旧会话状态不会串到新会话。
- `videoOffsetMs` 回退（重新定位/重复分析）由 C# 引擎按时间顺序处理；重复的事件编号由 SQLite 主键去重。
- 任务失败时 `error` 消息带 `message`，随后发送 `finished`；C# 捕获并提示，不会把失败当作正常完成。
- 停止任务：C# 取消 WebSocket 读取并调用 `POST /api/tasks/{id}/stop`。
- 一个服务进程只允许一个分析任务，忙时返回 HTTP 409。预热模型复用，每次任务前后重置追踪器。
- 创建后 15 秒内必须建立唯一的 WebSocket 订阅。断开连接会停止分析。终态可查询 10 分钟，最多保留 100 条。
- 最多积压 64 帧。客户端未及时接收时最多等待 30 秒，超时即失败，另留错误与结束消息空间。发送阻塞超过 30 秒按发送超时处理。
- 服务端发送 `finished` 后显式发送 WebSocket 关闭帧完成握手：正常结束用 1000，发送超时等异常用 1011；连接已断开时忽略关闭帧发送失败。
- 桌面端连接、首帧、后续完整消息的超时分别为 15、330、75 秒。用户取消或出错时另发停止请求，限时 2 秒。
- 桌面端在 socket 读取和界面处理之间缓存最多 512 帧，界面或写库短暂卡顿时不会停止接收数据。
- RTSP 打开失败或中断返回 `error.code=stream_interrupted`。桌面端按配置的重连间隔最多重试 3 次，
  每次用新任务、会话编号与计数引擎。中断的会话按 Failed 保存，断线期间的数据无法补回。
- 本地视频没有可读帧，或未达到容器声明的总帧数就结束时，按读取异常处理。总帧数未知时无法可靠区分后段损坏和正常结束。

## 检测与追踪实现（Python）

- `person_detector.py`：`ultralytics.YOLO` 模型，只保留 COCO 类别 0（person），`conf` 阈值可配。
- `person_tracker.py`：调用 `model.track(..., persist=True, tracker="botsort.yaml")`，
  由 ultralytics 内置 BoT-SORT 分配并保持 `trackId`；没有 track id 的检测直接跳过，不猜编号。
- `video_analyzer.py`：读帧 → 按 `analysisFps` 抽帧 → 追踪 → 组装 frame 消息；
  只有位置、检测框、trackId，没有区域/计数判断。
- `main.py`：FastAPI + uvicorn；任务用后台线程执行，消息进入有界队列（64）由 WebSocket 消费。
