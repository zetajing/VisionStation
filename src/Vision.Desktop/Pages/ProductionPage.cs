using Vision.Core.Models;
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>生产页只负责显示和发送操作意图，检测流程由工位控制器执行。</summary>
public partial class ProductionPage : UserControl
{
    private ImageFrame? original;
    private ImageFrame? processed;
    private IReadOnlyList<DetectedRegion> regions = Array.Empty<DetectedRegion>();
    private int okCount;
    private int ngCount;
    private int errorCount;

    public ImageViewer Viewer => viewer;

    public event Action? OpenRequested;
    public event Action<bool>? SampleRequested;
    public event Action<bool>? RunRequested;
    public event Action? CancelRequested;
    public event Action? AcknowledgeRequested;
    public event Action? ResetRequested;

    /// <summary>无参构造函数供 WinForms Designer 编辑界面布局。</summary>
    public ProductionPage()
    {
        InitializeComponent();
        openButton.Click += (_, _) => OpenRequested?.Invoke();
        okButton.Click += (_, _) => SampleRequested?.Invoke(true);
        ngButton.Click += (_, _) => SampleRequested?.Invoke(false);
        runButton.Click += (_, _) => RunRequested?.Invoke(false);
        plcButton.Click += (_, _) => RunRequested?.Invoke(true);
        cancelButton.Click += (_, _) => CancelRequested?.Invoke();
        acknowledgeButton.Click += (_, _) => AcknowledgeRequested?.Invoke();
        resetButton.Click += (_, _) => ResetRequested?.Invoke();
        binaryCheck.CheckedChanged += (_, _) => RefreshImage();
        SetState(StationState.Ready);
    }

    public void SetRecipe(InspectionRecipe recipe)
    {
        string algorithm = recipe.Algorithm switch
        {
            AlgorithmKind.Circlip => $"卡簧 · {recipe.MinimumHoleDistance:g}～{recipe.MaximumHoleDistance:g} px",
            AlgorithmKind.Yolo => "YOLO",
            _ => $"预期 {recipe.ExpectedCount} 个"
        };
        recipeLabel.Text = $"{recipe.Name}\n已发布 V{recipe.Version} · {algorithm}";
        Viewer.ImageRoi = new Rectangle(recipe.RoiX, recipe.RoiY, recipe.RoiWidth, recipe.RoiHeight);
    }

    public void SetSource(ImageFrame frame)
    {
        original = frame;
        processed = null;
        regions = Array.Empty<DetectedRegion>();
        verdictLabel.Text = "待检测";
        verdictLabel.ForeColor = UiStyle.Text;
        detailLabel.Text = "当前图像尚未形成检测结论。";
        imageLabel.Text = $"{frame.Width} × {frame.Height}   {Path.GetFileName(frame.Source)}   |   滚轮缩放 · 右键平移 · 双击适应";
        RefreshImage();
    }

    public void ShowRun(InspectionRun run, bool addToSession = true)
    {
        original = run.OriginalImage;
        processed = run.ProcessedImage;
        regions = run.Result.Regions;
        InspectionResult result = run.Result;
        imageLabel.Text = original == null ? "本次没有获得有效图像。" : $"{original.Width} × {original.Height}  |  请求 {result.RequestId}  |  滚轮缩放 · 右键平移";
        verdictLabel.Text = result.Status == ExecutionStatus.Completed ? result.Verdict.ToString() : "ERROR";
        verdictLabel.ForeColor = result.Verdict == QualityVerdict.OK ? Color.SeaGreen : Color.Firebrick;
        detailLabel.Text = $"{result.Message}\n采图与算法：{result.ElapsedMilliseconds:F1} ms\n（不含存储与 PLC 确认）";
        requestLabel.Text = $"{result.Trigger}\n请求编号：\n{FormatRequestId(result.RequestId)}\n配方：{result.RecipeName} V{result.RecipeVersion}";
        if (addToSession)
        {
            if (result.Status != ExecutionStatus.Completed) errorCount++;
            else if (result.Verdict == QualityVerdict.OK) okCount++;
            else ngCount++;
        }
        countsLabel.Text = $"本次会话\nOK {okCount}    NG {ngCount}    异常 {errorCount}";
        RefreshImage();
    }

    /// <summary>清除上一次结论，避免新周期出错时仍显示旧 OK。</summary>
    public void BeginInspection(string requestId)
    {
        verdictLabel.Text = "检测中";
        verdictLabel.ForeColor = UiStyle.Text;
        detailLabel.Text = "本周期尚未产生有效结论。";
        requestLabel.Text = "请求：" + requestId;
        processed = null;
        regions = Array.Empty<DetectedRegion>();
        RefreshImage();
    }

    public void ShowOperationFailure()
    {
        verdictLabel.Text = "ERROR";
        verdictLabel.ForeColor = Color.Firebrick;
        detailLabel.Text = "本周期未完成，未发布完成结果。请查看工位状态和日志。";
    }

    public void SetState(StationState state)
    {
        bool ready = state == StationState.Ready;
        openButton.Enabled = ready;
        okButton.Enabled = ready;
        ngButton.Enabled = ready;
        runButton.Enabled = ready;
        plcButton.Enabled = ready;
        cancelButton.Enabled = state is StationState.Capturing or StationState.Inspecting;
        acknowledgeButton.Enabled = state == StationState.WaitingForAcknowledgement;
        resetButton.Enabled = state == StationState.Faulted;
    }

    private void RefreshImage()
    {
        Viewer.SetImage(binaryCheck.Checked && processed != null ? processed : original, regions);
    }

    private static string FormatRequestId(string requestId)
    {
        if (requestId.Length <= 20) return requestId;
        // 长 GUID 按固定位置换行，避免侧栏只剩最后一个字符单独占一行。
        return requestId[..16] + Environment.NewLine + requestId[16..];
    }
}
