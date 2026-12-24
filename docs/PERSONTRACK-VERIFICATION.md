# PersonTrack 第一版本地验证记录

验证日期：2026-12-24。环境：Windows x64，.NET SDK 9.0.321，目标框架 net8.0 / net8.0-windows。

## 编译

`dotnet build VisionStation.sln -c Release` 成功：0 个警告，0 个错误。
新增的 4 个 C# 项目通过解决方案 PersonTrack 文件夹加入 `VisionStation.sln`；Python 服务不加入 .sln。

## 自动检查（53 项，全部通过）

`tests/PersonTrack.Tests` 是直接运行的离线检查程序（不依赖测试平台），`scripts/Build.ps1` 会运行并写入
`artifacts/persontrack-test-report.json`。

| 分组 | 检查内容 |
|---|---|
| GeometryTests | 带符号距离、线段求交与参数顺序、端点外不计数、点在多边形内/边界、凹多边形、距离夹紧、退化线拒绝 |
| DoorCounterTests | 单线进入/离开、防抖带抖动、端点外经过、方向反转、初始位置不虚报；双线外→内进入、内→外离开、原路返回不计数、同帧双线顺序、超时待复核、丢失待复核并恢复、两轨迹独立、事件编号可复现、非法配置拒绝、平行走位后穿线回归 |
| AreaAnalyzerTests | 确认时间、停留时间、短暂越界不确认、初始在区域内不虚报进入但离开计数、多区域独立、丢失取消候选、禁用区域忽略 |
| JourneyAnalyzerTests | 离开→到达完成、返回原区域、丢失中断、无来源进入（未知来源）、多段行程 |
| EngineTests | 帧→区域→行程、丢失超时、低置信度过滤、轨迹抽样间隔、门事件、身份提供器异常不影响计数、重复 TrackId 拒绝、跨摄像头门隔离 |
| DatabaseTests | 12 张表存在、配置往返、事件去重、行程更新、每日/每小时/区域统计、流向矩阵未知区域、人数校正基线、负估算不截零、记录器写库与轨迹点、Excel 8 张表有效 |

## 窗体验证（--render-check）

`scripts/Verify-PersonTrack-UI.ps1` 用独立数据目录启动真实 `PersonTrack.exe --render-check`：

- 1280×800 与 1600×900 主窗截图；
- 实时监控、录像分析、区域设置、进出记录、行程记录、数据统计、摄像头、系统设置 8 个页面；
- 合成演示路径（2 人、3 个区域、2 条单线）经真实引擎得到：进入 3 人次、离开 2 人次、净进入 1；
  画面显示 2 人、轨迹和 ID，事件表出现“进入/离开区域”“进入”记录；
- 数据统计页显示当天种子数据的进入 3 / 离开 3 / 异常 1；
- 截图与 `render-report.json` 位于 `artifacts/persontrack-ui-check`。

截图是合成演示场景（画面上明确标注“演示场景（合成画面，非真实监控）”），不是真实监控。

## 未验证 / 已知边界

- 没有安装 ultralytics/OpenCV Python 依赖，也没有 yolo11s.pt 模型：Python 文件只做了 `py_compile` 语法检查，
  **未运行 YOLO / BoT-SORT 真实推理**。
- 没有接入真实 RTSP 摄像头或真实监控录像；计数准确率、遮挡恢复、断线重连和长期运行未做现场验收。
- 没有启用 InsightFace（第一版明确 Disabled）。
- “保存分析视频”、事件截图回放、跨摄像头关联、多出入口统一统计未实现（见 PERSONTRACK.md 状态表）。
- 所有数值阈值均为文档建议的初始测试值，需要按现场视角标定。

