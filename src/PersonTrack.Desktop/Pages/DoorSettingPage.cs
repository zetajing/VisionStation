using PersonTrack.Core.Models;
using PersonTrack.Desktop.Controls;
using PersonTrack.Desktop.Forms;

namespace PersonTrack.Desktop.Pages;

/// <summary>
/// 计数线设置页：管理单线、双线进出规则。
/// 可绘制、编辑名称、启用/停用、反转进入方向、设置双线超时以及关联内外侧区域。
/// </summary>
public partial class DoorSettingPage : UserControl, IActivatablePage
{
    private sealed class AreaChoice
    {
        public string? AreaId { get; set; }
        public string Display { get; set; } = "";
        public override string ToString() => Display;
    }

    private readonly ApplicationServices? services;
    private readonly List<CanvasShape> shapes = new();
    private List<AreaConfig> areas = new();
    private Bitmap? currentBitmap;
    private bool isUpdatingEditor;

    public DoorSettingPage()
    {
        InitializeComponent();
    }

    public DoorSettingPage(ApplicationServices services) : this()
    {
        this.services = services;
        canvas.ShapeCompleted += Canvas_ShapeCompleted;
        canvas.ShapesChanged += (_, _) => OnShapeEdited();
        canvas.SelectionChanged += (_, _) => SyncSelectionFromCanvas();
        cameraCombo.SelectedIndexChanged += OnCameraChanged;
        loadFrameButton.Click += (_, _) => LoadReferenceFrame();
        singleLineButton.Click += (_, _) => canvas.Tool = CanvasTool.SingleLine;
        doubleLineButton.Click += (_, _) => canvas.Tool = CanvasTool.DoubleLine;
        deleteButton.Click += (_, _) => DeleteSelectedShape();
        saveButton.Click += async (_, _) => await SaveShapesAsync();
        doorList.SelectedIndexChanged += ShapeList_SelectedIndexChanged;
        nameBox.TextChanged += NameBox_TextChanged;
        reversedCheck.CheckedChanged += ReversedCheck_CheckedChanged;
        timeoutBox.ValueChanged += TimeoutBox_ValueChanged;
        enabledCheck.CheckedChanged += EnabledCheck_CheckedChanged;
        insideAreaCombo.SelectedIndexChanged += InsideAreaCombo_SelectedIndexChanged;
        outsideAreaCombo.SelectedIndexChanged += OutsideAreaCombo_SelectedIndexChanged;
        Disposed += (_, _) => currentBitmap?.Dispose();
    }

    public void OnActivated()
    {
        if (services is null) return;
        string? selected = (cameraCombo.SelectedItem as CameraConfig)?.CameraId;
        cameraCombo.SelectedIndexChanged -= OnCameraChanged;
        cameraCombo.DataSource = null;
        cameraCombo.DataSource = services.Cameras.ToList();
        cameraCombo.DisplayMember = nameof(CameraConfig.CameraName);
        cameraCombo.ValueMember = nameof(CameraConfig.CameraId);
        if (selected != null)
        {
            int index = services.Cameras.FindIndex(camera => camera.CameraId == selected);
            if (index >= 0) cameraCombo.SelectedIndex = index;
        }
        cameraCombo.SelectedIndexChanged += OnCameraChanged;
        LoadShapesFromServices();
    }

    private void OnCameraChanged(object? sender, EventArgs e) => LoadShapesFromServices();

    private void LoadShapesFromServices()
    {
        if (services is null || cameraCombo.SelectedItem is not CameraConfig camera) return;
        shapes.Clear();
        areas = services.Areas.Where(item => item.CameraId == camera.CameraId).ToList();
        shapes.AddRange(CanvasShape.CreateFromConfiguration(
            Array.Empty<AreaConfig>(),
            services.Doors.Where(item => item.CameraId == camera.CameraId)));
        RefreshAreaChoices();
        canvas.Shapes = shapes;
        canvas.SelectedShapeId = null;
        RefreshShapeList(shapes.Count > 0 ? 0 : -1);
        statusLabel.Text = "已载入 " + camera.CameraName + " 的 " + shapes.Count + " 条计数线。";
    }

    private void RefreshAreaChoices()
    {
        isUpdatingEditor = true;
        insideAreaCombo.Items.Clear();
        outsideAreaCombo.Items.Clear();
        insideAreaCombo.Items.Add(new AreaChoice { AreaId = null, Display = "（无）" });
        outsideAreaCombo.Items.Add(new AreaChoice { AreaId = null, Display = "（无）" });
        foreach (AreaConfig area in areas)
        {
            insideAreaCombo.Items.Add(new AreaChoice { AreaId = area.AreaId, Display = area.AreaName });
            outsideAreaCombo.Items.Add(new AreaChoice { AreaId = area.AreaId, Display = area.AreaName });
        }
        if (insideAreaCombo.Items.Count > 0) insideAreaCombo.SelectedIndex = 0;
        if (outsideAreaCombo.Items.Count > 0) outsideAreaCombo.SelectedIndex = 0;
        isUpdatingEditor = false;
    }

    private static void SelectAreaCombo(ComboBox combo, string? area_id)
    {
        combo.SelectedIndex = 0;
        for (int index = 0; index < combo.Items.Count; index++)
        {
            if (combo.Items[index] is AreaChoice choice && choice.AreaId == area_id)
            {
                combo.SelectedIndex = index;
                return;
            }
        }
    }

    private void RefreshShapeList(int select_index)
    {
        doorList.Items.Clear();
        foreach (CanvasShape shape in shapes) doorList.Items.Add(shape.DisplayText);
        if (select_index >= 0 && select_index < shapes.Count) doorList.SelectedIndex = select_index;
        else doorList.ClearSelected();
        canvas.Invalidate();
    }

    private void ShapeList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (doorList.SelectedIndex < 0 || doorList.SelectedIndex >= shapes.Count)
        {
            canvas.SelectedShapeId = null;
            nameBox.Text = "";
            modeValueLabel.Text = "—";
            return;
        }
        CanvasShape shape = shapes[doorList.SelectedIndex];
        if (canvas.SelectedShapeId != shape.Id) canvas.SelectedShapeId = shape.Id;
        isUpdatingEditor = true;
        nameBox.Text = shape.Name;
        modeValueLabel.Text = shape.Kind == CanvasShapeKind.SingleLine ? "单线 · 双向计数" : "双线 · 内→外离开";
        reversedCheck.Checked = shape.IsReversed;
        timeoutBox.Value = Math.Clamp(shape.CrossingTimeoutMs, (int)timeoutBox.Minimum, (int)timeoutBox.Maximum);
        timeoutBox.Enabled = shape.Kind == CanvasShapeKind.DoubleLine;
        enabledCheck.Checked = shape.IsEnabled;
        SelectAreaCombo(insideAreaCombo, shape.InsideAreaId);
        SelectAreaCombo(outsideAreaCombo, shape.OutsideAreaId);
        isUpdatingEditor = false;
    }

    private void SyncSelectionFromCanvas()
    {
        int index = canvas.SelectedShapeId == null ? -1 : shapes.FindIndex(shape => shape.Id == canvas.SelectedShapeId);
        if (index >= 0 && doorList.SelectedIndex != index) doorList.SelectedIndex = index;
    }

    private void NameBox_TextChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || doorList.SelectedIndex < 0 || doorList.SelectedIndex >= shapes.Count) return;
        int index = doorList.SelectedIndex;
        shapes[index].Name = nameBox.Text;
        isUpdatingEditor = true;
        RefreshShapeList(index);
        isUpdatingEditor = false;
    }

    private void ReversedCheck_CheckedChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || doorList.SelectedIndex < 0 || doorList.SelectedIndex >= shapes.Count) return;
        shapes[doorList.SelectedIndex].IsReversed = reversedCheck.Checked;
        canvas.Invalidate();
    }

    private void TimeoutBox_ValueChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || doorList.SelectedIndex < 0 || doorList.SelectedIndex >= shapes.Count) return;
        shapes[doorList.SelectedIndex].CrossingTimeoutMs = (int)timeoutBox.Value;
    }

    private void EnabledCheck_CheckedChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || doorList.SelectedIndex < 0 || doorList.SelectedIndex >= shapes.Count) return;
        shapes[doorList.SelectedIndex].IsEnabled = enabledCheck.Checked;
        int index = doorList.SelectedIndex;
        isUpdatingEditor = true;
        RefreshShapeList(index);
        isUpdatingEditor = false;
    }

    private void InsideAreaCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || doorList.SelectedIndex < 0 || doorList.SelectedIndex >= shapes.Count) return;
        shapes[doorList.SelectedIndex].InsideAreaId = (insideAreaCombo.SelectedItem as AreaChoice)?.AreaId;
    }

    private void OutsideAreaCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || doorList.SelectedIndex < 0 || doorList.SelectedIndex >= shapes.Count) return;
        shapes[doorList.SelectedIndex].OutsideAreaId = (outsideAreaCombo.SelectedItem as AreaChoice)?.AreaId;
    }

    private void Canvas_ShapeCompleted(object? sender, CanvasShape shape)
    {
        if (shape.Kind == CanvasShapeKind.Area) return;
        shape.Name = "门口" + (shapes.Count + 1);
        shape.Color = Color.FromArgb(230, 126, 34);
        shape.CrossingTimeoutMs = services?.Settings.Tracking.CrossingTimeoutMs ?? 5000;
        shape.IsEnabled = true;
        shape.Id = "new-" + Guid.NewGuid().ToString("N");
        shapes.Add(shape);
        RefreshShapeList(shapes.Count - 1);
        statusLabel.Text = "已新增：" + shape.DisplayText + "。请设置方向与超时后点击“保存计数线”。";
    }

    private void OnShapeEdited()
    {
        canvas.Invalidate();
        if (doorList.SelectedIndex >= 0) RefreshShapeList(doorList.SelectedIndex);
        statusLabel.Text = "几何已修改，请点击“保存计数线”写入数据库。";
    }

    private void DeleteSelectedShape()
    {
        if (doorList.SelectedIndex < 0 || doorList.SelectedIndex >= shapes.Count) return;
        int index = doorList.SelectedIndex;
        string name = shapes[index].Name;
        shapes.RemoveAt(index);
        canvas.SelectedShapeId = null;
        RefreshShapeList(Math.Min(index, shapes.Count - 1));
        statusLabel.Text = "已从列表移除：" + name + "。点击“保存计数线”后生效。";
    }

    private void LoadReferenceFrame()
    {
        using OpenFileDialog dialog = new()
        {
            Title = "载入参考帧",
            Filter = "图片或视频|*.png;*.jpg;*.jpeg;*.bmp;*.mp4;*.avi;*.mkv|所有文件|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            string extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
            Bitmap? bitmap = extension is ".png" or ".jpg" or ".jpeg" or ".bmp"
                ? new Bitmap(dialog.FileName)
                : VideoImageConverter.LoadFirstFrame(dialog.FileName);
            if (bitmap is null)
            {
                MessageBox.Show(this, "无法从该文件读取参考帧。", "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Bitmap? previous = currentBitmap;
            currentBitmap = bitmap;
            canvas.Frame = bitmap;
            previous?.Dispose();
            statusLabel.Text = "参考帧：" + Path.GetFileName(dialog.FileName);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "载入参考帧失败：" + exception.Message, "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task SaveShapesAsync()
    {
        if (services is null || cameraCombo.SelectedItem is not CameraConfig camera) return;
        try
        {
            List<DoorConfig> door_configs = new();
            foreach (CanvasShape shape in shapes)
            {
                if (string.IsNullOrWhiteSpace(shape.Name)) throw new InvalidOperationException("存在未命名的计数线，请填写名称。");
                DoorConfig door = new()
                {
                    DoorId = shape.Id.StartsWith("new-", StringComparison.Ordinal) ? "Door-" + Guid.NewGuid().ToString("N")[..6] : shape.Id,
                    CameraId = camera.CameraId, DoorName = shape.Name,
                    CountMode = shape.Kind == CanvasShapeKind.SingleLine ? CountMode.SingleLine : CountMode.DoubleLine,
                    InnerLine = shape.Points.ToList(),
                    OuterLine = shape.Kind == CanvasShapeKind.DoubleLine ? shape.OuterPoints.ToList() : new List<PixelPoint>(),
                    IsDirectionReversed = shape.IsReversed, CrossingTimeoutMs = shape.CrossingTimeoutMs,
                    IsEnabled = shape.IsEnabled,
                    InsideAreaId = shape.InsideAreaId, OutsideAreaId = shape.OutsideAreaId,
                    ConfigVersion = 1, UpdatedAt = DateTimeOffset.Now.ToString("O")
                };
                door.Validate();
                door_configs.Add(door);
                shape.Id = door.DoorId;
            }

            foreach (DoorConfig door in door_configs) await services.Database.SaveDoorAsync(door);
            foreach (DoorConfig existing in services.Doors.Where(item => item.CameraId == camera.CameraId))
            {
                if (door_configs.All(item => item.DoorId != existing.DoorId)) await services.Database.DeleteDoorAsync(existing.DoorId);
            }
            await services.ReloadConfigurationAsync();
            LoadShapesFromServices();
            statusLabel.Text = "已保存 " + camera.CameraName + " 的 " + door_configs.Count + " 条计数线（区域配置不受影响）。";
            services.ReportStatus("已保存计数线配置：" + camera.CameraName);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "保存计数线失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
