using Vision.Algorithms;
using Vision.Core.Models;
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>草稿预览使用同一算法，不把未发布参数写成生产检测记录。</summary>
public partial class DebugPage : UserControl
{
    private readonly ApplicationServices services = null!;
    private ImageFrame? frame;
    private AnalysisOutput? output;
    private long draftRevision;
    private InspectionRecipe Draft => (InspectionRecipe)editor.SelectedObject!;

    public ImageViewer Viewer => viewer;

    public event Action<InspectionRecipe>? PublishRequested;
    public event Action<Exception>? Failed;

    /// <summary>无参构造函数供 WinForms Designer 编辑界面布局。</summary>
    public DebugPage()
    {
        InitializeComponent();
    }

    public DebugPage(ApplicationServices services) : this()
    {
        this.services = services;
        reloadRecipeButton.Click += (_, _) => SetRecipe(services.ActiveRecipe);
        clearRoiButton.Click += (_, _) => ClearRoi();
        publishDraftButton.Click += (_, _) => PublishRequested?.Invoke(Draft.Copy());
        viewer.RoiSelected += SetRoi;
        binaryCheck.CheckedChanged += (_, _) => ShowImage();
        editor.PropertyValueChanged += (_, _) =>
        {
            draftRevision++;
            output = null;
            viewer.ImageRoi = new Rectangle(Draft.RoiX, Draft.RoiY, Draft.RoiWidth, Draft.RoiHeight);
            ShowImage();
            details.Text = "参数已修改，请重新试运行；生产配方未改变。";
        };
        SetRecipe(services.ActiveRecipe);
    }

    public void SetRecipe(InspectionRecipe recipe)
    {
        draftRevision++;
        editor.SelectedObject = recipe.Copy();
        output = null;
        Viewer.ImageRoi = new Rectangle(recipe.RoiX, recipe.RoiY, recipe.RoiWidth, recipe.RoiHeight);
        ShowImage();
    }

    public void SetImage(ImageFrame? image)
    {
        draftRevision++;
        frame = image;
        output = null;
        ShowImage();
    }

    private async Task PreviewAsync()
    {
        try
        {
            if (services.Station.State != StationState.Ready)
                throw new InvalidOperationException("请在工位就绪时进行草稿预览。");
            if (frame == null) throw new InvalidOperationException("请先在生产页加载图片。");
            previewButton.Enabled = false;
            InspectionRecipe snapshot = Draft.Copy();
            ImageFrame source = frame;
            long revision = draftRevision;
            AnalysisOutput preview = await Task.Run(() =>
                services.Algorithm.Inspect(source, snapshot, CancellationToken.None));
            if (revision != draftRevision)
            {
                details.Text = "图片或参数已改变，旧预览已丢弃，请重新试运行。";
                return;
            }
            output = preview;
            ShowImage();
            details.Text = output.Message.Length == 0
                ? $"目标 {output.ActualCount} 个，要求 {snapshot.ExpectedCount} 个。"
                : output.Message;
        }
        catch (Exception exception) { Failed?.Invoke(exception); }
        finally { previewButton.Enabled = true; }
    }

    private void SetRoi(Rectangle rectangle)
    {
        draftRevision++;
        Draft.RoiX = rectangle.X;
        Draft.RoiY = rectangle.Y;
        Draft.RoiWidth = rectangle.Width;
        Draft.RoiHeight = rectangle.Height;
        editor.Refresh();
        output = null;
        details.Text = $"草稿 ROI：X={rectangle.X} Y={rectangle.Y} W={rectangle.Width} H={rectangle.Height}，单位 px。请重新试运行。";
        ShowImage();
    }

    private void ClearRoi()
    {
        draftRevision++;
        Draft.RoiX = Draft.RoiY = Draft.RoiWidth = Draft.RoiHeight = 0;
        Viewer.ImageRoi = Rectangle.Empty;
        editor.Refresh();
        output = null;
        ShowImage();
    }

    private void ShowImage()
    {
        Viewer.SetImage(binaryCheck.Checked && output?.ProcessedImage != null ? output.ProcessedImage : frame, output?.Regions);
    }
}
