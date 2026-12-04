using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>读取本地真实运行日志，保留异常调用栈。</summary>
public sealed class LogPage : UserControl
{
    private readonly ApplicationServices services;
    private readonly TextBox text = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both,
        WordWrap = false, BackColor = Color.White, BorderStyle = BorderStyle.None,
        Font = new Font("Consolas", 10)
    };
    public LogPage(ApplicationServices services)
    {
        this.services = services;
        Dock = DockStyle.Fill;
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        FlowLayoutPanel actions = new() { Dock = DockStyle.Fill };
        actions.Controls.Add(UiStyle.Button("刷新日志", (_, _) => RefreshLog()));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(text, 0, 1);
        Controls.Add(layout);
    }

    public void RefreshLog() { text.Text = services.Log.ReadToday(); }
}
