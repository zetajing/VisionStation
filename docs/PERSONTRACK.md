# PersonTrack — 智能人员进出计数及轨迹分析系统

PersonTrack 是 `VisionStation.sln` 中新增的独立子项目，与原有 VisionStation 工业视觉软件互不依赖。
它把“检测与追踪”和“计数与业务判断”分开：Python 只输出 YOLO + BoT-SORT 的 `trackId` 和检测框，
所有区域、单线、双线、行程与统计都由 `PersonTrack.Core` 的 C# 状态机统一判断。

第一版**不启用人脸识别**：不加载 InsightFace、不采集人脸特征、不建立人脸库，只保留字段和接口。

## 工程结构（解决方案 PersonTrack 文件夹）

| 项目 | 目标框架 | 职责 |
|---|---|---|
| `src/PersonTrack.Core` | net8.0 | 模型、几何、区域分析、单/双线状态机、行程分析、帧处理引擎、身份接口 |
| `src/PersonTrack.Infrastructure` | net8.0 | SQLite 表结构与仓储、统计查询、人数校正、轨迹记录、最小 XLSX 导出 |
| `src/PersonTrack.Desktop` | net8.0-windows | WinForms 主界面、视频画布、区域/计数线设置、监控/记录/统计/摄像头/设置页面、录像回放 |
| `tests/PersonTrack.Tests` | net8.0 | 直接运行的离线自检（53 项） |
| `src/PersonTrack.AI` | Python 3.12 | YOLO 检测、BoT-SORT 追踪、HTTP/WebSocket 服务、身份接口预留 |

`src/PersonTrack.AI` 由桌面端通过 Python 自动启动，也可独立运行。
相关文档：

- [进出计数原理与状态机](PERSONTRACK-COUNTING.md)
- [AI 服务通信接口](PERSONTRACK-AI-PROTOCOL.md)
- [第一版本地验证记录](PERSONTRACK-VERIFICATION.md)

## 快速开始

### 1. 准备 Python AI 服务

```powershell
cd src/PersonTrack.AI
python -m pip install -r requirements.txt
# 把 yolo11s.pt 放到 models/ 目录（也可用 --model 指定路径）
cd ../..
```

也可直接运行 `scripts\Start-PersonTrack-AI.ps1`（使用 `src\PersonTrack.AI\models\yolo11s.pt`）。
首次加载模型会读取 `yolo11s.pt`。第一版用预训练 COCO 模型的 person 类（类别 0）。
RTSP 与本地 MP4/AVI/MKV 由 OpenCV 的 FFmpeg 后端解码。

> 桌面端点“开始分析”时会先请求 `GET /health`；AI 服务未启动会弹出“AI 服务未启动”的提示并说明启动命令，
> 不再只显示“由于目标计算机积极拒绝，无法连接 (127.0.0.1:8765)”。

### 2. 启动桌面程序

```powershell
dotnet run --project src/PersonTrack.Desktop -c Release
```

或直接运行 `src\PersonTrack.Desktop\bin\Release\net8.0-windows\PersonTrack.exe`。

操作顺序：

1. “摄像头”页确认或新增摄像头（LocalFile 本地路径或 Rtsp 地址）。
2. “区域设置”页载入参考帧，画矩形/多边形区域，填名称并“保存区域”。
3. “计数线设置”页载入参考帧，画单线或双线；可编辑名称、启用/停用、反转进入方向、
   双线超时、关联内侧/外侧区域，然后“保存计数线”。区域与计数线分开保存，互不覆盖。
4. “实时监控”页选择摄像头、打开视频、“开始分析”。AI 服务按 WebSocket 返回每帧人员坐标，
   界面叠加检测框、临时 ID 和轨迹；视频下方显示分析进度（百分比、已处理帧数、用时、预计剩余）。
5. “进出记录”“行程记录”“数据统计”按日期查看；**双击记录行**打开回放窗体：
   从事件前 3 秒播放原始录像，叠加该人员轨迹与事件位置标记；统计页可导出 8 张工作表的 Excel。
   实时监控页的实时事件表同样支持双击回放。

没有 AI 服务时，可点“演示数据”运行合成的两人员路径（**合成画面，不写数据库**），验证计数与界面。

数据目录默认 `%LOCALAPPDATA%\PersonTrack`，可用环境变量 `PERSONTRACK_DATA_DIR` 指定绝对路径：

```text
persontrack.db             SQLite 配置、事件、轨迹、行程、统计
settings.json              追踪参数与 AI 服务地址
logs/                      设置读取错误等日志
exports/                   导出目录（界面导出时可另选路径）
snapshots/                 事件截图预留目录
models/                    模型目录预留
```

## 第一版实现范围

| 功能 | 状态 |
|---|---|
| 本地视频打开、播放/暂停/停止、进度条、倍速、分辨率/帧率 | 已实现（OpenCV VideoCapture） |
| 指定时间段分析、实时 AI 处理速度 | 协议已支持（startMs/endMs、processingFps）；界面当前未提供时间段输入框 |
| 单线双向计数、双线进出计数、多边形区域计数 | 已实现并有离线检查 |
| 防抖、边界重置、超时/丢失待复核、同帧双线顺序 | 已实现并有离线检查 |
| 区域进入/离开、停留时间、当前区域人数 | 已实现 |
| 行程（来源→去向）、返回、移动中、中断 | 已实现（同一摄像头、同一 TrackId 内） |
| 实时进出记录、历史查询、每小时/每日/区域/流向统计 | 已实现 |
| Excel 导出 8 张工作表 | 已实现（最小 XLSX 写入器，无第三方库） |
| 鼠标绘制矩形/多边形/单线/双线，拖动顶点或整体，删除，保存 | 已实现（区域与计数线分页管理） |
| 计数线属性：名称、启用/停用、反转方向、双线超时、关联内外侧区域 | 已实现 |
| 分析进度：百分比、已处理帧数、用时、预计剩余 | 已实现 |
| 历史记录/实时事件双击回放（事件前 3 秒 + 轨迹 + 事件标记） | 已实现 |
| 人数校正（保留基线、变化量、原因） | 已实现 |
| 摄像头配置、多摄像头独立区域/门/分析会话 | 配置与引擎已实现；界面一次分析一个摄像头 |
| 轨迹点抽样保存 | 已实现（TrajectoryPoint） |
| 人脸身份识别 | 仅接口预留，第一版 Disabled |
| 跨摄像头身份关联 / ReID | 未实现，仅数据结构预留 |
| RTSP 断线自动重连 | 网络流打开或读取中断后按配置间隔最多重试 3 次，每次新建会话，断线期间无法补计 |
| 保存带分析结果的视频 | 未实现 |
| 事件截图（SnapshotPath） | 未实现（字段与 snapshots 目录已预留）；录像回放已实现 |
| 多门统一统计（同一区域多个出入口） | 未实现（Door.InsideAreaId 字段已预留） |

## 数据库表

`PersonTrackDatabase.InitializeAsync` 会创建以下表（均为 `CREATE TABLE IF NOT EXISTS`）：

`Camera`、`VideoSession`、`Area`、`Door`、`Trajectory`、`TrajectoryPoint`、`DoorEvent`、
`AreaEvent`（补充）、`Journey`、`DoorReview`（补充）、`OccupancyAdjustment`、`SystemLog`。

关键约束：

- `DoorEvent.EventId` / `AreaEvent.EventId` 为主键，重复写库返回 `false`，不覆盖旧记录。
- `DoorEvent.EventId` 由门、摄像头、会话、TrackId、方向和视频时间哈希得到，重复分析同一录像编号稳定。
- `Journey.JourneyId` 以离开事件为键，到达/中断时更新同一条记录。
- `TrajectoryPoint` 按 `TrajectorySaveIntervalMs`（默认 200ms）抽样，不逐帧存。
- `OccupancyAdjustment` 保存每次校正的基线、变化量、结果与原因；估算人数为负时 `IsNegative=true`，不静默清零。

## 设计要点

- 坐标全部是原始视频像素；判断使用检测框底部中心点（脚底点）近似人员位置。
- 区域与计数线独立：同一个画面可以同时有多个区域、多个门，每人每个门独立维护状态。
- Python 不做计数；C# 是唯一的计数实现。
- 追踪丢失不直接判离开；半程穿越丢失/超时进入 `Uncertain (90)`，写 `DoorReview` 待复核，不计数。
- 视频刚打开时已在区域内/线一侧的人员只初始化状态，不生成虚假进入事件。
- `SessionId` 每次分析重新生成；重连/重新分析不会串用旧会话状态。
- 第一版“人数”是通行人次或区域估算人数，不是全天去重人数（无身份识别时无法承诺去重）。

## 推理设备与测速

启动 EXE 后，本地 AI 服务在后台加载模型，依次尝试 CUDA、Intel GPU（OpenVINO）、CPU。
预热使用空白帧，完成后清空追踪状态，不打开视频源或写入业务数据。
提前点击“开始分析”会等待预热完成，点击“停止分析”可取消等待。CUDA 需要支持 CUDA 的 PyTorch 和驱动。
默认离线包使用 CPU 版 PyTorch，Intel GPU 由 OpenVINO 独立调用。首次编译可能需要几秒。
监控页和 `/health` 的 `inferenceDevice` 显示预热验证后的设备。GPU 探测或预热失败时，
自动模式会尝试下一设备。已输出轨迹后发生错误会报告任务失败，防止重置追踪 ID 引起重复计数。

在项目根目录运行以下命令对比同一录像。计时包含解码、检测和追踪，排除桌面显示和数据库写入。
`first_frame_seconds` 包含加载和首次编译，`steady_fps` 只统计首帧之后的速度。

~~~powershell
python scripts/Benchmark-PersonTrack.py D:\video.mp4 --device auto --output auto.json
python scripts/Benchmark-PersonTrack.py D:\video.mp4 --device cpu --output cpu.json
~~~

手动运行 AI 服务时也可指定 `--device cpu`、`--device xpu`（Intel）或 `--device cuda`。
强制模式在指定设备不可用时直接报错，便于诊断。不同推理后端的浮点精度可能影响临界检测框，
请使用现场录像复核计数。

## 部署

```powershell
.\scripts\Publish-PersonTrack.ps1            # 自包含上位机 + AI 脚本/模型 + 安装/启动脚本
.\scripts\Publish-PersonTrack.ps1 -Offline   # 预装 Python 依赖，解压即用
```

输出 `artifacts\release\PersonTrack-win-x64-<时间戳>` 目录与同名 ZIP。包内结构：

```text
app\            自包含 .NET 上位机（目标机无需装 .NET）；app\AI 含服务脚本与 models\yolo11s.pt
python\         嵌入式 Python 与已安装的 AI 依赖（仅离线包）
install-ai.ps1  联网安装 AI 依赖（仅精简包）
start-ai.ps1    启动 AI 服务 127.0.0.1:8765
部署说明.txt     目标机操作步骤与注意事项
```

Windows x64 离线包完整解压后，直接双击 `app\PersonTrack.exe`，等待状态栏提示 AI 已就绪。
请保留 `app` 和 `python` 的相对位置，建议解压至较短的目录，避免 Windows 路径过长。
默认地址 `http://127.0.0.1:8765` 自动启动本地 AI，退出时只关闭自己启动的进程。
手动运行 `.\start-ai.ps1` 的服务可复用。自定义地址需自行启动对应服务。
双击项目根目录的 `一键离线打包.bat` 即可生成离线包。打包电脑可能需要联网下载指定版本的依赖。
Windows x64 / Python 3.12 的直接和间接依赖均在 `src/PersonTrack.AI/requirements.txt` 用 `==` 固定。
如需升级，请手动调整相关版本，重新打包并验证模型预加载和录像分析。指定版本不可用时，请检查软件源，不要放宽版本范围。
离线打包时 `-Python` 指定的解释器主次版本需与 `-PythonVersion` 一致，默认 3.12。
打包脚本自动查找 Visual Studio 的 x64 VC++ 运行库，也可用 `-VcRuntimePath` 指定 `Redist\MSVC\<版本>\x64\Microsoft.VC143.CRT`。
不带 `-Offline` 的精简包要求目标机有 Python 3.12 x64，首次启动前需联网执行 `.\install-ai.ps1`。
数据目录默认 `%LOCALAPPDATA%\PersonTrack`，可用 `PERSONTRACK_DATA_DIR` 隔离。

## 构建与验证

```powershell
.\scripts\Build.ps1                    # 还原、编译整个解决方案、运行 Vision.Tests 与 PersonTrack.Tests
.\scripts\Verify-PersonTrack-UI.ps1    # 离线窗体渲染验证，输出截图到 artifacts/persontrack-ui-check
```

也可单独运行：

```powershell
dotnet run --project tests/PersonTrack.Tests -c Release
dotnet run --project src/PersonTrack.Desktop -c Release -- --render-check artifacts/persontrack-ui-check
# 真实录像实测（与界面“开始分析”同一管线；建议用 PERSONTRACK_DATA_DIR 指定独立数据目录）
dotnet run --project src/PersonTrack.Desktop -c Release -- --analyze-check D:\videos\test.mp4 artifacts/persontrack-real-test
```

`--render-check` 现在还会走一遍“双击回放”的同一处理函数（合成小视频 + 轨迹点），输出 `replay-check.png`。
`--analyze-check` 输出带计数线/检测框标注的帧截图、回放窗体截图和 `analyze-report.json`；
没有计数线时会自动补一条名为“测试计数线”的竖直单线（仅写入所用数据目录）。

## 验证边界

本次是离线软件验证：几何、状态机、区域、行程、SQLite、Excel、真实 WinForms 渲染和合成演示路径。
**没有**接入真实摄像头、RTSP 现场网络、真实监控录像、YOLO 模型推理或 InsightFace。
现场计数准确率必须用有代表性录像人工标注比对后验收（参见设计文档的验收表）。

