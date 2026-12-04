using Vision.Algorithms;
using Vision.Core.Models;
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>草稿预览使用同一算法，不把未发布参数写成生产检测记录。</summary>
public sealed class DebugPage : UserControl
{
    public ImageViewer Viewer { get; } = new() { RoiEditingEnabled = true };
    private readonly ApplicationServices services;
    private readonly PropertyGrid editor = new() { Dock = DockStyle.Fill, ToolbarVisible = false };
    private readonly Label details = UiStyle.TextLabel("从生产页加载图片后，可在此框选 ROI 并试运行。", 9);
    private readonly Button previewButton;
    private readonly CheckBox binaryCheck = new() { Text = "显示分割图", AutoSize = true, Margin = new Padding(4, 8, 0, 0) };
    private ImageFrame? frame;
    private AnalysisOutput? output;
    private long draftRevision;
    private InspectionRecipe Draft => (InspectionRecipe)editor.SelectedObject!;

    public event Action<InspectionRecipe>? PublishRequested;
    public event Action<Exception>? Failed;

    public DebugPage(ApplicationServices services)
    {
        this.services = services;
        Dock = DockStyle.Fill;
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        FlowLayoutPanel actions = new() { Dock = DockStyle.Fill };
        actions.Controls.Add(UiStyle.Button("重载当前配方", (_, _) => SetRecipe(services.ActiveRecipe)));
        previewButton = UiStyle.Button("试运行草稿", async (_, _) => await PreviewAsync(), true);
        actions.Controls.Add(previewButton);
        actions.Controls.Add(UiStyle.Button("ROI 设为整图", (_, _) => ClearRoi()));
        actions.Controls.Add(UiStyle.Button("前往发布草稿", (_, _) => PublishRequested?.Invoke(Draft.Copy())));
        actions.Controls.Add(binaryCheck);
        root.Controls.Add(actions, 0, 0);
        root.SetColumnSpan(actions, 2);
        root.Controls.Add(Viewer, 0, 1);
        root.Controls.Add(editor, 1, 1);
        details.MaximumSize = new Size(1000, 0);
        details.Dock = DockStyle.Fill;
        root.Controls.Add(details, 0, 2);
        root.SetColumnSpan(details, 2);
        Controls.Add(root);
        Viewer.RoiSelected += SetRoi;
        binaryCheck.CheckedChanged += (_, _) => ShowImage();
        editor.PropertyValueChanged += (_, _) =>
        {
            draftRevision++;
            output = null;
            Viewer.ImageRoi = new Rectangle(Draft.RoiX, Draft.RoiY, Draft.RoiWidth, Draft.RoiHeight);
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
