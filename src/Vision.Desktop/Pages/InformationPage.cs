using System.Diagnostics;
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>设备与规划能力明确区分，尚未接入的模块不提供误导性的操作按钮。</summary>
public sealed class InformationPage : UserControl
{
    public InformationPage(string introduction, IEnumerable<(string Title, string Detail)> items)
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        FlowLayoutPanel stack = new()
        {
            Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, Padding = new Padding(22), BackColor = Color.White
        };
        Label description = UiStyle.TextLabel(introduction, 11, true);
        description.MaximumSize = new Size(790, 0);
        stack.Controls.Add(description);
        foreach ((string title, string detail) in items)
        {
            Label label = UiStyle.TextLabel(title, 10, true);
            label.Margin = new Padding(0, 18, 0, 6);
            stack.Controls.Add(label);
            Label body = UiStyle.TextLabel(detail, 10);
            body.MaximumSize = new Size(790, 0);
            stack.Controls.Add(body);
        }
        Controls.Add(stack);
        Resize += (_, _) =>
        {
            foreach (Control child in stack.Controls)
                child.MaximumSize = new Size(Math.Max(200, ClientSize.Width - 65), 0);
        };
    }

    public void AddOpenDirectoryButton(string directory)
    {
        FlowLayoutPanel stack = (FlowLayoutPanel)Controls[0];
        stack.Controls.Add(UiStyle.Button("打开数据目录", (_, _) =>
            Process.Start(new ProcessStartInfo { FileName = directory, UseShellExecute = true })));
    }
}
