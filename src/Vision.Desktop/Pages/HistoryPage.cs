using System.Diagnostics;
using Vision.Core.Models;

namespace Vision.Desktop.Pages;

/// <summary>历史查看保留原始结论；重新检测将生成新的请求和记录。</summary>
public partial class HistoryPage : UserControl
{
    private readonly ApplicationServices services = null!;
    private IReadOnlyList<InspectionResult> results = Array.Empty<InspectionResult>();

    public event Action<InspectionResult>? ViewRequested;
    public event Action<InspectionResult>? ReinspectRequested;
    public event Action<Exception>? Failed;

    /// <summary>无参构造函数供 WinForms Designer 编辑界面布局。</summary>
    public HistoryPage()
    {
        InitializeComponent();
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ViewSelected(); };
    }

    public HistoryPage(ApplicationServices services) : this()
    {
        this.services = services;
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
