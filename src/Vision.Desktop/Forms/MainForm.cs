using Vision.Algorithms;
using Vision.Core.Models;
using Vision.Desktop.Controls;
using Vision.Desktop.Pages;

namespace Vision.Desktop.Forms;

/// <summary>只协调界面操作。算法、采集、存储和工位状态在独立服务中实现。</summary>
public partial class MainForm : Form
{
    private readonly ApplicationServices services = null!;
    private readonly ProductionPage production = null!;
    private readonly RecipePage recipePage = null!;
    private readonly DebugPage debugPage = null!;
    private readonly HistoryPage historyPage = null!;
    private readonly LogPage logPage = null!;
    private readonly DevicesPage devicesPage = null!;
    private readonly InformationPage calibrationPage = null!;
    private readonly InformationPage systemPage = null!;
    private readonly List<Button> navigationButtons = new();
    private readonly TaskCompletionSource initialized = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private CancellationTokenSource? inspectionCancellation;
    private string currentImagePath = "";
    private string currentOrigin = "手动";
    private string pendingRequestId = "";
    private long simulatedSequence;
    private readonly string simulatedSession = Guid.NewGuid().ToString("N")[..8];
    public Task Initialization => initialized.Task;

    /// <summary>无参构造函数供 WinForms Designer 编辑主窗体布局。</summary>
    public MainForm()
    {
        InitializeComponent();
    }

    public MainForm(ApplicationServices services) : this()
    {
        this.services = services;
        production = new ProductionPage();
        recipePage = new RecipePage(services);
        debugPage = new DebugPage(services);
        historyPage = new HistoryPage(services);
        logPage = new LogPage(services);
        devicesPage = new DevicesPage(services);
        calibrationPage = CreateCalibrationPage();
        systemPage = CreateSystemPage();
        AddNavigation();
        ConnectEvents();
        ShowPage("生产运行");
        ApplyRecipe(services.ActiveRecipe);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (services == null) return;
        try
        {
            await recipePage.RefreshAsync();
            await historyPage.RefreshAsync();
            LoadImage(Path.Combine(services.Paths.Samples, "01_OK_3-parts.png"), "手动");
            initialized.TrySetResult();
        }
        catch (Exception exception)
        {
            initialized.TrySetException(exception);
            ShowError(exception);
        }
    }

    private void AddNavigation()
    {
        foreach (string name in new[] { "生产运行", "配方管理", "检测调试", "相机与设备", "标定管理", "历史记录", "报警日志", "系统设置" })
        {
            Button button = new()
            {
                Text = name,
                Tag = name,
                Size = new Size(156, 44),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(198, 211, 226),
                BackColor = UiStyle.Sidebar,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                Margin = new Padding(0, 0, 0, 8),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += async (_, _) => await NavigateAsync(name);
            navigationButtons.Add(button);
            sidebar.Controls.Add(button);
        }
        Label build = UiStyle.TextLabel("VisionStation", 9);
        build.ForeColor = Color.FromArgb(137, 159, 180);
        build.Margin = new Padding(12, 20, 0, 0);
        sidebar.Controls.Add(build);
    }

    private void ConnectEvents()
    {
        production.OpenRequested += OpenImage;
        production.SampleRequested += good => RunSafely(() => LoadImage(Path.Combine(services.Paths.Samples, good ? "01_OK_3-parts.png" : "02_NG_2-parts.png"), "手动"));
        production.RunRequested += async simulate => await RunSafelyAsync(() => RunInspectionAsync(simulate));
        production.CancelRequested += () => inspectionCancellation?.Cancel();
        production.AcknowledgeRequested += async () => await RunSafelyAsync(AcknowledgeAsync);
        production.ResetRequested += () => RunSafely(() => services.Station.ResetFault());
        production.Viewer.PixelInfoChanged += text => footer.Text = text;
        debugPage.Viewer.PixelInfoChanged += text => footer.Text = text;
        recipePage.RecipeActivated += ApplyRecipe;
        recipePage.Failed += ShowError;
        debugPage.Failed += ShowError;
        historyPage.Failed += ShowError;
        debugPage.PublishRequested += draft =>
        {
            ShowPage("配方管理");
            recipePage.SetDraft(draft);
        };
        historyPage.ViewRequested += result => RunSafely(() => ViewHistory(result));
        historyPage.ReinspectRequested += async result => await RunSafelyAsync(async () =>
        {
            EnsureReady();
            LoadImage(result.OriginalImagePath, "历史回放（当前配方）");
            ShowPage("生产运行");
            await RunInspectionAsync(false);
        });
        services.Station.StateChanged += OnStationStateChanged;
        services.LiveRunCompleted += OnLiveRunCompleted;
        services.LiveRunStarted += OnLiveRunStarted;
        services.DeviceStatusChanged += OnDeviceStatusChanged;
        devicesPage.Failed += ShowError;
        devicesPage.ManualCompleted += OnManualCompleted;
    }

    /// <summary>使用普通 switch，页面选择和创建关系方便逐行调试。</summary>
    public void ShowPage(string name)
    {
        Control selected;
        switch (name)
        {
            case "生产运行": selected = production; break;
            case "配方管理": selected = recipePage; break;
            case "检测调试": selected = debugPage; break;
            case "相机与设备": selected = devicesPage; break;
            case "标定管理": selected = calibrationPage; break;
            case "历史记录": selected = historyPage; break;
            case "报警日志": selected = logPage; break;
            case "系统设置": selected = systemPage; break;
            default: throw new ArgumentException("未知页面。", nameof(name));
        }
        content.SuspendLayout();
        if (selected != devicesPage) devicesPage.StopPreview();
        content.Controls.Clear();
        content.Controls.Add(selected);
        content.ResumeLayout(true);
        pageTitle.Text = name;
        foreach (Button button in navigationButtons)
        {
            bool active = button.Text == name;
            button.BackColor = active ? UiStyle.Accent : UiStyle.Sidebar;
            button.ForeColor = active ? Color.White : Color.FromArgb(198, 211, 226);
        }
    }

    private async Task NavigateAsync(string name)
    {
        await RunSafelyAsync(async () =>
        {
            if (name == "历史记录") await historyPage.RefreshAsync();
            if (name == "报警日志") logPage.RefreshLog();
            ShowPage(name);
        });
    }

    private void OpenImage()
    {
        using OpenFileDialog dialog = new()
        {
            Title = "打开待检图像",
            Filter = "图像|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|所有文件|*.*",
            InitialDirectory = services.Paths.Samples
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            RunSafely(() => LoadImage(dialog.FileName, "手动"));
    }

    public void LoadImage(string path, string origin)
    {
        EnsureReady();
        ImageFrame frame = ImageCodec.Load(path);
        currentImagePath = path;
        currentOrigin = origin;
        production.SetSource(frame);
        debugPage.SetImage(frame);
        services.Log.Write("加载图片：" + path);
    }

    public async Task RunInspectionAsync(bool simulatePlc)
    {
        EnsureReady();
        if (string.IsNullOrWhiteSpace(currentImagePath))
            throw new InvalidOperationException("请先加载图片。");
        using CancellationTokenSource cancellation = new();
        inspectionCancellation = cancellation;
        InspectionRequest request = new()
        {
            ImagePath = currentImagePath,
            RequestId = simulatePlc ? $"SIM-{simulatedSession}-{++simulatedSequence:D6}" : Guid.NewGuid().ToString("N"),
            Trigger = simulatePlc ? "PLC 模拟" : currentOrigin,
            RequiresAcknowledgement = simulatePlc
        };
        production.BeginInspection(request.RequestId);
        bool stationCompleted = false;
        try
        {
            InspectionRun run = await services.Station.RunAsync(request, services.ActiveRecipe, cancellation.Token);
            stationCompleted = true;
            pendingRequestId = simulatePlc ? run.Result.RequestId : "";
            production.ShowRun(run);
            services.Log.Write($"检测结束：{run.Result.RequestId} / {run.Result.Status} / {run.Result.Verdict} / {run.Result.Message}");
            await historyPage.RefreshAsync();
        }
        catch
        {
            // 刷新历史或写日志失败，不得把已经发布的结果改称“未发布”。
            if (!stationCompleted) production.ShowOperationFailure();
            throw;
        }
        finally
        {
            inspectionCancellation = null;
            RefreshState(services.Station.State);
        }
    }

    public async Task AcknowledgeAsync()
    {
        await services.Station.AcknowledgeAsync(pendingRequestId, CancellationToken.None);
        services.Log.Write("模拟 PLC 确认：" + pendingRequestId);
        pendingRequestId = "";
    }

    private void ApplyRecipe(InspectionRecipe recipe)
    {
        EnsureReady();
        recipe.Validate();
        services.ActivateRecipe(recipe);
        production.SetRecipe(services.ActiveRecipe);
        debugPage.SetRecipe(services.ActiveRecipe);
        services.Log.Write($"启用配方：{recipe.Id} V{recipe.Version}");
    }

    private void ViewHistory(InspectionResult result)
    {
        EnsureReady();
        ImageFrame? original = string.IsNullOrWhiteSpace(result.OriginalImagePath) ? null : ImageCodec.Load(result.OriginalImagePath);
        ImageFrame? processed = string.IsNullOrWhiteSpace(result.ProcessedImagePath) ? null : ImageCodec.Load(result.ProcessedImagePath);
        production.ShowRun(new InspectionRun { Result = result, OriginalImage = original, ProcessedImage = processed }, false);
        if (original != null)
        {
            currentImagePath = result.OriginalImagePath;
            currentOrigin = "历史回放（当前配方）";
        }
        else
        {
            currentImagePath = "";
            currentOrigin = "手动";
        }
        debugPage.SetImage(original);
        ShowPage("生产运行");
    }

    private void OnStationStateChanged(StationState state)
    {
        if (IsDisposed || Disposing || !IsHandleCreated) return;
        if (InvokeRequired)
            BeginInvoke(new Action(() => RefreshState(state)));
        else
            RefreshState(state);
    }

    private void RefreshState(StationState state)
    {
        bool online = services.IsOnline;
        production.SetState(online ? StationState.Stopped : state);
        recipePage.SetState(online ? StationState.Stopped : state);
        string text;
        switch (state)
        {
            case StationState.Ready: text = "工位就绪"; break;
            case StationState.Capturing: text = "读取图像"; break;
            case StationState.Inspecting: text = "正在检测"; break;
            case StationState.Saving: text = "保存追溯数据"; break;
            case StationState.WaitingForAcknowledgement: text = "等待模拟 PLC 确认"; break;
            case StationState.Faulted: text = "工位故障，请查看日志并复位"; break;
            default: text = "已停止"; break;
        }
        if (!online) modeLabel.Text = "离线模式 / " + text;
    }

    private void EnsureReady()
    {
        if (services.Station.State != StationState.Ready || services.IsOnline)
            throw new InvalidOperationException("工位未就绪，请先结束当前请求、确认结果或复位。");
    }

    private void RunSafely(Action operation)
    {
        try { operation(); }
        catch (Exception exception) { ShowError(exception); }
    }

    private async Task RunSafelyAsync(Func<Task> operation)
    {
        try { await operation(); }
        catch (Exception exception) { ShowError(exception); }
    }

    private void ShowError(Exception exception)
    {
        try { services.Log.Write("操作失败", exception); }
        catch (Exception logException) { footer.Text = "日志写入失败：" + logException.Message; }
        MessageBox.Show(this, exception.Message, "操作未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (services != null && (services.IsOnline || devicesPage.IsWorking))
        {
            e.Cancel = true;
            devicesPage.StopPreview();
            footer.Text = "请停止联机并等待当前设备操作结束后关闭。";
        }
        if (services != null && (inspectionCancellation != null || services.Station.State == StationState.WaitingForAcknowledgement))
        {
            e.Cancel = true;
            inspectionCancellation?.Cancel();
            footer.Text = "已请求取消；请等待记录保存。待确认结果需先确认，之后再关闭。";
        }
        base.OnFormClosing(e);
    }

    private void OnDeviceStatusChanged(string text)
    {
        if (IsDisposed || Disposing || !IsHandleCreated) return;
        BeginInvoke(new Action(() =>
        {
            devicesPage.ShowStatus(text);
            RefreshState(services.Station.State);
            if (services.IsOnline) modeLabel.Text = text;
        }));
    }

    private void OnLiveRunCompleted(InspectionRun run)
    {
        if (IsDisposed || Disposing || !IsHandleCreated) return;
        BeginInvoke(new Action(() => production.ShowRun(run)));
    }

    private void OnLiveRunStarted(string request_id)
    {
        if (IsDisposed || Disposing || !IsHandleCreated) return;
        BeginInvoke(new Action(() => production.BeginInspection(request_id)));
    }

    private void OnManualCompleted(InspectionRun run)
    {
        production.ShowRun(run);
        currentImagePath = run.Result.OriginalImagePath;
        currentOrigin = "相机图像回放";
        debugPage.SetImage(run.OriginalImage);
        ShowPage("生产运行");
    }

    private static InformationPage CreateCalibrationPage()
    {
        return new InformationPage("当前版本仅提供像素区域与数量检测，尚未实现毫米测量或标定。", new[]
        {
            ("当前单位", "ROI 坐标为原图像素；面积为外轮廓面积 px²，包含内孔包围的区域。数量为筛选后的外轮廓个数。"),
            ("下一阶段", "接入标定数据、独立参考尺寸验证、直线/圆拟合，再增加孔距、宽度等测量工具。"),
            ("验收内容", "需要在实际光学与安装条件下检查偏差、重复性、重新放置以及视野位置变化。当前合成图像只用于验证软件流程。")
        });
    }

    private InformationPage CreateSystemPage()
    {
        InformationPage page = new("VisionStation · 工业视觉检测", new[]
        {
            ("运行数据目录", services.Paths.Root),
            ("存图", "原图和结果图按 OK、NG 和日期存放。历史记录页可以直接打开存图目录。"),
            ("配方", "发布版本单独保存。重启时恢复上次明确启用的版本。"),
            ("用户与权限 · 待实现", "当前没有账户登录和权限校验，所有操作面向开发调试。生产部署前需接入用户、角色和审计。"),
            ("设备与联机", "进入相机与设备页设置海康相机及 PLC。程序启动为离线状态。")
        });
        page.AddOpenDirectoryButton(services.Paths.Root);
        return page;
    }

    private void DisposePages()
    {
        if (services != null)
        {
            services.Station.StateChanged -= OnStationStateChanged;
            services.LiveRunCompleted -= OnLiveRunCompleted;
            services.LiveRunStarted -= OnLiveRunStarted;
            services.DeviceStatusChanged -= OnDeviceStatusChanged;
        }
        foreach (Control? page in new Control?[] { production, recipePage, debugPage, historyPage, logPage, devicesPage, calibrationPage, systemPage })
            page?.Dispose();
    }
}
