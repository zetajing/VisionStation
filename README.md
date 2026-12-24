# VisionStation 工业视觉软件

VisionStation 是 Windows x64 工业视觉工位。支持海康 MVS 软触发、离线测图、可切换算法配方、SQLite 追溯，以及通过 `InduLink` 的 DLL 接入自定义 TCP、S7 或 Modbus TCP。

每个工位配置一种 PLC 协议。主程序启动为离线状态，可先用图片调试。真实相机型号、PLC 点表与生产模型需要现场确认后验收。

## 工控机部署与操作

1. 解压 Windows x64 自包含发布包，打开 `VisionStation.exe`。联机使用时，通过海康官网安装与相机匹配的 MVS Win64 运行环境和 GigE 或 USB3 驱动。非标准安装路径可通过 `VISION_MVS_DLL_PATH` 指定 `MvCameraControl.dll` 的绝对路径。
2. 到“相机与设备”搜索相机并选序列号。设置曝光和增益后点“实时预览”或“拍照并检测”。曝光填 0、增益填 -1 时保留相机已有参数。第一版支持 Mono8、BGR8/RGB8 和四种 Bayer8。
3. 到“配方管理”启用“卡簧孔距检测”，或复制为新产品后选择 YOLO / OpenCV。卡簧配方默认用 3072×2048 原图和固定工装 ROI，正装孔距为 220～260 px，含两端。结果图会标注孔心、连线和孔距。
4. 使用 YOLO 时选择“导入 ONNX”，准备 YOLOv8 Detect 的静态、单输入、未内置 NMS 的 ONNX 模型。输入为 RGB `[1,3,H,W]`，输出为 `[1,4+类别数,N]`，框为模型输入像素坐标下的 `cx,cy,w,h`。在配方中填实际输入宽高和按类别编号排列的 `OK,NG,IGNORE` 映射，先试运行，再发布并启用。
5. 在“相机与设备”设置 PLC 并点“开始联机”。PLC 根据 [通信协议](docs/PLC-PROTOCOL.md) 发请求及确认。发布包内可直接打开同名协议文档。

配方、模型、设置、图像和日志存放在同一运行数据目录。更换电脑时，可在停机后复制该目录；发布目录可单独升级。

## 图片标注与训练

同一解决方案包含独立的 `VisionTraining.exe`。可批量导入图片、快速画框、训练 YOLOv8 检测模型，并导出供现场配方使用的 ONNX。训练工具的「模型验证」页可用刚训练的模型遍历图片判定 OK/NG，并按判定分目录保存标注结果图。见[标注和训练操作](docs/YOLO-TRAINING.md)。

## PersonTrack 人员进出计数（同一解决方案）

解决方案的 `PersonTrack` 文件夹新增 `PersonTrack.Core`、`PersonTrack.Infrastructure`、`PersonTrack.Desktop`、`PersonTrack.Tests` 四个 C# 项目，以及 `src/PersonTrack.AI` Python 服务：YOLO 检测人体、BoT-SORT 持续追踪，C# 统一判断单线、双线、多边形区域计数与来源去向；第一版不启用人脸识别，只保留身份字段与接口。

```powershell
python -m pip install -r src/PersonTrack.AI/requirements.txt
python src/PersonTrack.AI/main.py --host 127.0.0.1 --port 8765 --model src/PersonTrack.AI/models/yolo11s.pt
dotnet run --project src/PersonTrack.Desktop -c Release
```

也可用 `.\scripts\Start-PersonTrack-AI.ps1` 启动 AI 服务。点击“开始分析”前请确认 AI 服务已启动（127.0.0.1:8765），否则桌面端会提示“AI 服务未启动”。没有 AI 服务时，在“实时监控”页点“演示数据”可运行合成演示（合成画面，不写数据库）。详见 [PersonTrack 说明](docs/PERSONTRACK.md)、[进出计数原理](docs/PERSONTRACK-COUNTING.md) 与 [AI 通信接口](docs/PERSONTRACK-AI-PROTOCOL.md)。

## 开发环境

- Windows x64。
- 正式发布使用 .NET 10 SDK。现有 .NET 9 SDK 可以编译 `net8.0` 兼容调试目标。
- 先构建 `InduLink` 的 Release 输出。工程默认引用同级目录 `Indulink\InduLink\bin\Release\net8.0`，也可通过 `-p:InduLinkDir=...` 指定同一版本的 DLL 目录。发布后无需保留 `InduLink` 工程。
- WinForms 页面和主窗体的控件布局在 Visual Studio 设计器中编辑，代码放在 `*.Designer.cs`，不要用构造函数动态创建界面。

依赖固定为 OpenCvSharp4 4.13.0.20260627、Microsoft.Data.Sqlite 10.0.12；OpenCV Windows 原生库在桌面工程和测试工程中引用。首次还原会下载原生依赖，耗时取决于网络。

## 打开与运行

用 Visual Studio 打开 `VisionStation.sln`，将 `Vision.Desktop` 设为启动项目。也可以在项目目录执行：

```powershell
dotnet restore VisionStation.sln
dotnet build VisionStation.sln -c Release
dotnet run --project src/Vision.Desktop -c Release
```

Windows 上构建和发布桌面程序时，项目会调用系统自带的 `icacls.exe`，将生成的 `VisionStation.exe` 设为中等完整性，避免从低完整性目录继承写入限制而无法创建 `results.db`。此步骤只处理生成的 EXE，不修改数据目录。若系统策略禁止设置完整性级别，构建会报错。解压或复制到其他目录后，文件的完整性标记可能随目标目录改变。

首次启动自动生成三张合成示例图和默认配方：

1. 生产页点击“示例 OK”，再点击“手动检测”：得到 3 个目标和 OK。
2. 点击“示例 NG”，再检测：得到 2 个目标和 NG。
3. 点击“模拟 PLC 请求”：保存记录后进入等待确认状态。
4. 点击“模拟 PLC 确认”：按同一请求编号结束周期。
5. 在“检测调试”左键拖动框选 ROI，调整参数并试运行草稿。
6. 点击“前往发布草稿”，发布新版本，再显式启用。
7. “历史记录”可查看原结果，或用当前配方重新检测原图并生成新记录。

滚轮缩放图像、右键拖动平移、双击适应窗口。坐标和检测框均相对于原图。

## 工程结构

```text
src/
  Vision.Desktop/          WinForms 主界面、图像控件、页面和依赖组装
  Vision.Core/             配方、结果、服务接口、单工位流程和状态
  Vision.Algorithms/       OpenCV 图像转换与连通目标计数
  Vision.Infrastructure/   文件图像源、模拟 PLC、JSON、SQLite、日志
  Vision.Training/         图片标注、YOLO 数据集导出和训练界面
tests/
  Vision.Tests/            算法、状态与持久化的离线自检程序
docs/
  ARCHITECTURE.md          流程、图像所有权与扩展约定
  PLC-PROTOCOL.md          模拟范围与真实设备协议接入要求
  ROADMAP.md               后续开发顺序与验收边界
scripts/
  Build.ps1               编译和测试
  Publish.ps1             发布到 artifacts/publish
  Verify-Ui.ps1            真实窗体渲染与交互验证
```

建议从 `ApplicationServices` 看对象组装，再看 `InspectionStation.RunAsync`、`BlobCountAlgorithm.Inspect` 和 `MainForm.RunInspectionAsync`。主要业务使用普通方法和明确的步骤，代码带中文说明。

## 数据目录

默认使用 `%LOCALAPPDATA%\VisionStation`，不写入安装目录：

```text
recipes/                  已发布配方的独立 JSON 版本
samples/                  合成示例图
images/OK/yyyy-MM-dd/     合格件原图和结果图
images/NG/yyyy-MM-dd/     不合格件原图和结果图
images/ERROR/yyyy-MM-dd/  异常周期已取得的图像
logs/                     操作和完整异常日志
results.db                SQLite 检测记录
```

可在启动前设置绝对路径环境变量 `VISIONSTATION_DATA_DIR`，隔离不同工位或测试数据。

```powershell
$env:VISIONSTATION_DATA_DIR = 'D:\VisionStationData'
dotnet run --project src/Vision.Desktop -c Release
```

每次检测保存已取得的原图和生成的结果图，文件名后缀分别是 `.original.png` 和 `.result.png`。
在“历史记录”点“打开存图目录”即可查看，旧记录仍可从原路径打开。图像和数据库记录保存成功后，视觉工位才回传 PLC 结果。

## 验证和发布

```powershell
.\scripts\Build.ps1
.\scripts\Verify-Ui.ps1
.\scripts\Publish.ps1
```

`Verify-Ui.ps1` 使用独立数据目录，运行离线窗体，验证 OK、NG、模拟请求与确认，并输出布局截图到 `artifacts/ui-check`。

`Verify-PersonTrack-UI.ps1` 使用独立数据目录运行 `PersonTrack.exe --render-check`，验证 8 个页面、合成演示计数与数据统计，截图输出到 `artifacts/persontrack-ui-check`。

`Vision.Tests` 是直接运行的检查程序，不依赖额外测试平台。可用 `dotnet run --project tests/Vision.Tests -c Release` 单独运行，检查失败会返回非零退出码。`Build.ps1` 还会保存 JSON 报告到 `artifacts/test-report.json`。

发布脚本默认生成 .NET 10 的自包含目录和 ZIP。使用 `-Dotnet` 可指定独立 SDK 中的 `dotnet.exe`。本地复现/联调可显式传 `-Framework net8.0` 以使用兼容目标。部署时复制整个发布目录。

## 当前检测算法的适用范围

- 阈值分割后目标应当相互分离。
- 外轮廓面积是包围面积，内孔不会重复计数，也不会从外轮廓面积中扣除。
- ROI 越界会明确报错，不自动裁剪。
- 面积单位为 px²，当前没有物理尺寸精度承诺。
- 合成样本用于软件验证，不能替代真实零件、光学和现场条件的验收。

当前交付在本机视觉工程目录。
