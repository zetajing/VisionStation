namespace Vision.Desktop.Pages;

/// <summary>读取本地真实运行日志，保留异常调用栈。</summary>
public partial class LogPage : UserControl
{
    private readonly ApplicationServices services = null!;

    /// <summary>无参构造函数供 WinForms Designer 编辑界面布局。</summary>
    public LogPage()
    {
        InitializeComponent();
        refreshButton.Click += (_, _) => RefreshLog();
    }

    public LogPage(ApplicationServices services) : this()
    {
        this.services = services;
    }

    public void RefreshLog() { text.Text = services.Log.ReadToday(); }
}
