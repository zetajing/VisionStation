using System.Diagnostics;
using Vision.Core.Models;
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>历史查看保留原始结论；重新检测将生成新的请求和记录。</summary>
public sealed class HistoryPage : UserControl
{
    private readonly ApplicationServices services;
    private readonly DataGridView grid = UiStyle.Grid();
    private readonly Label message = UiStyle.TextLabel("最近 200 条检测记录。双击可查看对应图像。", 9);
    private IReadOnlyList<InspectionResult> results = Array.Empty<InspectionResult>();

    public event Action<InspectionResult>? ViewRequested;
    public event Action<InspectionResult>? ReinspectRequested;
    public event Action<Exception>? Failed;

    public HistoryPage(ApplicationServices services)
    {
        this.services = services;
        Dock = DockStyle.Fill;
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        FlowLayoutPanel actions = new() { Dock = DockStyle.Fill };
        actions.Controls.Add(UiStyle.Button("刷新记录", async (_, _) => await RefreshSafelyAsync()));
        actions.Controls.Add(UiStyle.Button("查看所选结果", (_, _) => ViewSelected()));
        actions.Controls.Add(UiStyle.Button("用当前配方重检", (_, _) => ReinspectSelected()));
        actions.Controls.Add(UiStyle.Button("打开存图目录", (_, _) => OpenImageFolder()));
        root.Controls.Add(actions, 0, 0);
        foreach (string title in new[] { "时间", "产品 / 版本", "来源", "执行", "判定", "数量", "耗时(ms)", "请求编号" })
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, Name = title });
        grid.Columns[0].FillWeight = 145;
        grid.Columns[1].FillWeight = 150;
        grid.Columns[7].FillWeight = 160;
        root.Controls.Add(grid, 0, 1);
        message.Dock = DockStyle.Fill;
        root.Controls.Add(message, 0, 2);
        Controls.Add(root);
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ViewSelected(); };
    }

    public async Task RefreshAsync()
    {
        results = await services.Results.ReadRecentAsync(200, CancellationToken.None);
        grid.Rows.Clear();
        foreach (InspectionResult result in results)
        {
            grid.Rows.Add(result.StartedAt.ToLocalTime().ToString("MM-dd HH:mm:ss"), $"{result.RecipeName} V{result.RecipeVersion}",
                result.Trigger, result.Status, result.Verdict, $"{result.ActualCount}/{result.ExpectedCount}", result.ElapsedMilliseconds.ToString("F1"), result.RequestId);
        }
        message.Text = $"已读取 {results.Count} 条记录。重新检测使用当前已发布配方，并生成新记录。";
    }

    private async Task RefreshSafelyAsync()
    {
        try { await RefreshAsync(); }
        catch (Exception exception) { Failed?.Invoke(exception); }
    }

    private InspectionResult? SelectedResult()
    {
        int index = grid.CurrentRow?.Index ?? -1;
        return index >= 0 && index < results.Count ? results[index] : null;
    }

    private void ViewSelected()
    {
        InspectionResult? selected = SelectedResult();
        if (selected != null) ViewRequested?.Invoke(selected);
    }

    private void ReinspectSelected()
    {
        InspectionResult? selected = SelectedResult();
        if (selected != null) ReinspectRequested?.Invoke(selected);
    }

    private void OpenImageFolder()
    {
        try
        {
            using Process? explorer = Process.Start(new ProcessStartInfo
            {
                FileName = services.Paths.Images,
                UseShellExecute = true
            });
        }
        catch (Exception error) { Failed?.Invoke(error); }
    }
}
