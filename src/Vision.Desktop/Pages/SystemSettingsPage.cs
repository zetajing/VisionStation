using System.Diagnostics;

namespace Vision.Desktop.Pages;

/// <summary>系统设置页显示运行目录和当前版本能力，不在这里修改配置文件。</summary>
public partial class SystemSettingsPage : UserControl
{
    private string dataDirectory = "";

    /// <summary>无参构造函数供 WinForms Designer 编辑界面布局。</summary>
    public SystemSettingsPage()
    {
        InitializeComponent();
        Resize += (_, _) => FitTextWidth();
        openDirectoryButton.Click += (_, _) => OpenDataDirectory();
    }

    public void SetDataDirectory(string directory)
    {
        dataDirectory = directory;
        dataDirectoryLabel.Text = directory;
    }

    private void FitTextWidth()
    {
        foreach (Control child in stack.Controls)
            child.MaximumSize = new Size(Math.Max(200, ClientSize.Width - 65), 0);
    }

    private void OpenDataDirectory()
    {
        Process.Start(new ProcessStartInfo { FileName = dataDirectory, UseShellExecute = true });
    }
}
