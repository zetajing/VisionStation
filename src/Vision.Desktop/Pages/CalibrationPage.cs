namespace Vision.Desktop.Pages;

/// <summary>标定管理页明确当前只提供像素检测，未实现毫米测量或标定。</summary>
public partial class CalibrationPage : UserControl
{
    /// <summary>无参构造函数供 WinForms Designer 编辑界面布局。</summary>
    public CalibrationPage()
    {
        InitializeComponent();
        Resize += (_, _) => FitTextWidth();
    }

    private void FitTextWidth()
    {
        foreach (Control child in stack.Controls)
            child.MaximumSize = new Size(Math.Max(200, ClientSize.Width - 65), 0);
    }
}
