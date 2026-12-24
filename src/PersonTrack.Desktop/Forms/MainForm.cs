using PersonTrack.Desktop.Controls;
using PersonTrack.Desktop.Pages;

namespace PersonTrack.Desktop.Forms;

/// <summary>主窗体只负责导航与状态栏，页面和业务逻辑在 Pages 与 ApplicationServices 中。</summary>
public partial class MainForm : Form
{
    private readonly ApplicationServices? services;
    private readonly List<Button> navigationButtons = new();
    private readonly Dictionary<string, Control> pageMap = new();
    private readonly System.Windows.Forms.Timer clockTimer = new();
    private readonly TaskCompletionSource initialized = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly DateTime startedAt = DateTime.Now;
    private string statusMessage = "就绪";
    private MonitorPage monitorPage = null!;
    private AreaSettingPage areaPage = null!;
    private DoorSettingPage doorPage = null!;
    private HistoryPage historyPage = null!;
    private StatisticsPage statisticsPage = null!;
    private CamerasPage camerasPage = null!;
    private SettingsPage settingsPage = null!;

    public Task Initialization => initialized.Task;

    /// <summary>无参构造函数供 WinForms Designer 编辑主窗体布局。</summary>
    public MainForm()
    {
        InitializeComponent();
    }

    public MainForm(ApplicationServices services) : this()
    {
        this.services = services;
        monitorPage = new MonitorPage(services);
        areaPage = new AreaSettingPage(services);
        doorPage = new DoorSettingPage(services);
        historyPage = new HistoryPage(services);
        statisticsPage = new StatisticsPage(services);
        camerasPage = new CamerasPage(services);
        settingsPage = new SettingsPage(services);

        pageMap["实时监控"] = monitorPage;
        pageMap["录像分析"] = monitorPage;
        pageMap["区域设置"] = areaPage;
        pageMap["计数线设置"] = doorPage;
        pageMap["进出记录"] = historyPage;
        pageMap["行程记录"] = historyPage;
        pageMap["数据统计"] = statisticsPage;
        pageMap["摄像头"] = camerasPage;
        pageMap["系统设置"] = settingsPage;

        AddNavigation();
        services.StatusChanged += OnStatusChanged;
        clockTimer.Interval = 1000;
        clockTimer.Tick += (_, _) => UpdateClock();
        clockTimer.Start();
        UpdateClock();
        ShowPage("实时监控");
        initialized.TrySetResult();
    }

    private void AddNavigation()
    {
        foreach (string name in new[] { "实时监控", "录像分析", "区域设置", "计数线设置", "进出记录", "行程记录", "数据统计", "摄像头", "系统设置" })
        {
            Button button = new()
            {
                Text = name, Tag = name, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(92, 32), Padding = new Padding(12, 2, 12, 2),
                FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = UiStyle.Text,
                Margin = new Padding(0, 0, 6, 0), Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (_, _) => ShowPage(name);
            navigationButtons.Add(button);
            nav.Controls.Add(button);
        }
    }

    public void ShowPage(string name)
    {
        if (!pageMap.TryGetValue(name, out Control? page)) throw new ArgumentException("未知页面：" + name, nameof(name));
        if (ReferenceEquals(page, monitorPage)) monitorPage.SetMode(name == "实时监控");
        if (ReferenceEquals(page, historyPage)) historyPage.SetMode(name == "进出记录" ? HistoryPage.HistoryMode.DoorEvents : HistoryPage.HistoryMode.Journeys);

        content.SuspendLayout();
        content.Controls.Clear();
        page.Dock = DockStyle.Fill;
        content.Controls.Add(page);
        content.ResumeLayout(true);
        foreach (Button button in navigationButtons)
        {
            bool is_active = (string?)button.Tag == name;
            button.BackColor = is_active ? UiStyle.Accent : Color.White;
            button.ForeColor = is_active ? Color.White : UiStyle.Text;
        }
        if (page is IActivatablePage activatable) activatable.OnActivated();
    }

    /// <summary>供离线渲染验证调用合成演示场景。</summary>
    public Task RunMonitorDemoAsync() => monitorPage.RunDemoForCheckAsync();

    /// <summary>供离线渲染验证调用历史记录双击回放入口。</summary>
    public Task OpenHistoryReplayForCheckAsync(int row_index) => historyPage.OpenReplayForCheckAsync(row_index);

    private void UpdateClock()
    {
        DateTime now = DateTime.Now;
        clockLabel.Text = now.ToString("yyyy-MM-dd HH:mm:ss");
        // 长时间分析同一段录像时，状态消息不变，运行时长仍需每秒刷新。
        TimeSpan elapsed = now - startedAt;
        footerLabel.Text = $"{statusMessage}    运行：{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
    }

    private void OnStatusChanged(string message)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(new Action(() => OnStatusChanged(message))); return; }
        statusMessage = message;
        UpdateClock();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        clockTimer.Stop();
        if (services != null) services.StatusChanged -= OnStatusChanged;
        monitorPage?.StopAll();
        base.OnFormClosing(e);
    }
}

