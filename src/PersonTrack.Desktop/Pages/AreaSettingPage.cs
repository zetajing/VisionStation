using PersonTrack.Core.Models;
using PersonTrack.Desktop.Controls;
using PersonTrack.Desktop.Forms;

namespace PersonTrack.Desktop.Pages;

/// <summary>区域设置页：绘制、拖动、删除、保存多边形区域和单/双线计数规则。</summary>
public partial class AreaSettingPage : UserControl, IActivatablePage
{
    private readonly ApplicationServices? services;
    private readonly List<CanvasShape> shapes = new();
    private Bitmap? currentBitmap;
    private bool isUpdatingEditor;

    public AreaSettingPage()
    {
        InitializeComponent();
    }

    public AreaSettingPage(ApplicationServices services) : this()
    {
        this.services = services;
        canvas.ShapeCompleted += Canvas_ShapeCompleted;
        canvas.ShapesChanged += (_, _) => OnShapeEdited();
        canvas.SelectionChanged += (_, _) => SyncSelectionFromCanvas();
        cameraCombo.SelectedIndexChanged += OnCameraChanged;
        loadFrameButton.Click += (_, _) => LoadReferenceFrame();
        rectangleButton.Click += (_, _) => canvas.Tool = CanvasTool.Rectangle;
        polygonButton.Click += (_, _) => canvas.Tool = CanvasTool.Polygon;
        singleLineButton.Click += (_, _) => canvas.Tool = CanvasTool.SingleLine;
        doubleLineButton.Click += (_, _) => canvas.Tool = CanvasTool.DoubleLine;
        deleteButton.Click += (_, _) => DeleteSelectedShape();
        saveButton.Click += async (_, _) => await SaveShapesAsync();
        shapeList.SelectedIndexChanged += ShapeList_SelectedIndexChanged;
        nameBox.TextChanged += NameBox_TextChanged;
        reversedCheck.CheckedChanged += ReversedCheck_CheckedChanged;
        timeoutBox.ValueChanged += TimeoutBox_ValueChanged;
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
        foreach (AreaConfig area in services.Areas.Where(item => item.CameraId == camera.CameraId))
        {
            shapes.Add(new CanvasShape
            {
                Id = area.AreaId, Kind = CanvasShapeKind.Area, Name = area.AreaName,
                Points = area.Polygon.ToList(), Color = ParseColor(area.Color)
            });
        }
        foreach (DoorConfig door in services.Doors.Where(item => item.CameraId == camera.CameraId))
        {
            shapes.Add(new CanvasShape
            {
                Id = door.DoorId,
                Kind = door.CountMode == CountMode.SingleLine ? CanvasShapeKind.SingleLine : CanvasShapeKind.DoubleLine,
                Name = door.DoorName,
                Points = door.InnerLine.ToList(), OuterPoints = door.OuterLine.ToList(),
                IsReversed = door.IsDirectionReversed, CrossingTimeoutMs = door.CrossingTimeoutMs,
                Color = Color.FromArgb(230, 126, 34)
            });
        }
        canvas.Shapes = shapes;
        canvas.SelectedShapeId = null;
        RefreshShapeList(-1);
        statusLabel.Text = "已载入 " + camera.CameraName + " 的 " + shapes.Count + " 个区域/出入口配置。";
    }

    private static Color ParseColor(string text)
    {
        try { return ColorTranslator.FromHtml(text); }
        catch (Exception) { return Color.FromArgb(46, 134, 193); }
    }

    private void RefreshShapeList(int select_index)
    {
        shapeList.Items.Clear();
        foreach (CanvasShape shape in shapes) shapeList.Items.Add(shape.DisplayText);
        if (select_index >= 0 && select_index < shapes.Count) shapeList.SelectedIndex = select_index;
        else shapeList.ClearSelected();
        canvas.Invalidate();
    }

    private void ShapeList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (shapeList.SelectedIndex < 0 || shapeList.SelectedIndex >= shapes.Count)
        {
            canvas.SelectedShapeId = null;
            nameBox.Text = "";
            return;
        }
        CanvasShape shape = shapes[shapeList.SelectedIndex];
        if (canvas.SelectedShapeId != shape.Id) canvas.SelectedShapeId = shape.Id;
        isUpdatingEditor = true;
        nameBox.Text = shape.Name;
        reversedCheck.Checked = shape.IsReversed;
        timeoutBox.Value = Math.Clamp(shape.CrossingTimeoutMs, (int)timeoutBox.Minimum, (int)timeoutBox.Maximum);
        bool is_line = shape.Kind != CanvasShapeKind.Area;
        reversedCheck.Enabled = is_line;
        timeoutBox.Enabled = is_line;
        isUpdatingEditor = false;
    }

    private void SyncSelectionFromCanvas()
    {
        int index = canvas.SelectedShapeId == null ? -1 : shapes.FindIndex(shape => shape.Id == canvas.SelectedShapeId);
        if (index >= 0 && shapeList.SelectedIndex != index) shapeList.SelectedIndex = index;
    }

    private void NameBox_TextChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || shapeList.SelectedIndex < 0 || shapeList.SelectedIndex >= shapes.Count) return;
        int index = shapeList.SelectedIndex;
        shapes[index].Name = nameBox.Text;
        isUpdatingEditor = true;
        RefreshShapeList(index);
        isUpdatingEditor = false;
    }

    private void ReversedCheck_CheckedChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || shapeList.SelectedIndex < 0 || shapeList.SelectedIndex >= shapes.Count) return;
        shapes[shapeList.SelectedIndex].IsReversed = reversedCheck.Checked;
        canvas.Invalidate();
    }

    private void TimeoutBox_ValueChanged(object? sender, EventArgs e)
    {
        if (isUpdatingEditor || shapeList.SelectedIndex < 0 || shapeList.SelectedIndex >= shapes.Count) return;
        shapes[shapeList.SelectedIndex].CrossingTimeoutMs = (int)timeoutBox.Value;
    }

    private void Canvas_ShapeCompleted(object? sender, CanvasShape shape)
    {
        if (shape.Kind == CanvasShapeKind.Area)
        {
            shape.Name = "区域" + (shapes.Count(item => item.Kind == CanvasShapeKind.Area) + 1);
            shape.Color = Color.FromArgb(46, 134, 193);
        }
        else
        {
            shape.Name = "门口" + (shapes.Count(item => item.Kind != CanvasShapeKind.Area) + 1);
            shape.Color = Color.FromArgb(230, 126, 34);
            shape.CrossingTimeoutMs = services?.Settings.Tracking.CrossingTimeoutMs ?? 5000;
        }
        shape.Id = "new-" + Guid.NewGuid().ToString("N");
        shapes.Add(shape);
        RefreshShapeList(shapes.Count - 1);
        statusLabel.Text = "已新增：" + shape.DisplayText + "。请填写名称并点击“保存全部”。";
    }

    private void OnShapeEdited()
    {
        canvas.Invalidate();
        if (shapeList.SelectedIndex >= 0) RefreshShapeList(shapeList.SelectedIndex);
        statusLabel.Text = "几何已修改，请点击“保存全部”写入数据库。";
    }

    private void DeleteSelectedShape()
    {
        if (shapeList.SelectedIndex < 0 || shapeList.SelectedIndex >= shapes.Count) return;
        int index = shapeList.SelectedIndex;
        string name = shapes[index].Name;
        shapes.RemoveAt(index);
        canvas.SelectedShapeId = null;
        RefreshShapeList(Math.Min(index, shapes.Count - 1));
        statusLabel.Text = "已从列表移除：" + name + "。点击“保存全部”后生效。";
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
            List<AreaConfig> area_configs = new();
            List<DoorConfig> door_configs = new();
            foreach (CanvasShape shape in shapes)
            {
                if (string.IsNullOrWhiteSpace(shape.Name)) throw new InvalidOperationException("存在未命名的区域或门口，请填写名称。");
                if (shape.Kind == CanvasShapeKind.Area)
                {
                    AreaConfig area = new()
                    {
                        AreaId = shape.Id.StartsWith("new-", StringComparison.Ordinal) ? "Area-" + Guid.NewGuid().ToString("N")[..6] : shape.Id,
                        CameraId = camera.CameraId, AreaName = shape.Name,
                        Polygon = shape.Points.ToList(), Color = ColorTranslator.ToHtml(shape.Color),
                        IsEnabled = true, ConfigVersion = 1, UpdatedAt = DateTimeOffset.Now.ToString("O")
                    };
                    area.Validate();
                    area_configs.Add(area);
                    shape.Id = area.AreaId;
                }
                else
                {
                    DoorConfig door = new()
                    {
                        DoorId = shape.Id.StartsWith("new-", StringComparison.Ordinal) ? "Door-" + Guid.NewGuid().ToString("N")[..6] : shape.Id,
                        CameraId = camera.CameraId, DoorName = shape.Name,
                        CountMode = shape.Kind == CanvasShapeKind.SingleLine ? CountMode.SingleLine : CountMode.DoubleLine,
                        InnerLine = shape.Points.ToList(), OuterLine = shape.OuterPoints.ToList(),
                        IsDirectionReversed = shape.IsReversed, CrossingTimeoutMs = shape.CrossingTimeoutMs,
                        IsEnabled = true, ConfigVersion = 1, UpdatedAt = DateTimeOffset.Now.ToString("O")
                    };
                    door.Validate();
                    door_configs.Add(door);
                    shape.Id = door.DoorId;
                }
            }

            foreach (AreaConfig area in area_configs) await services.Database.SaveAreaAsync(area);
            foreach (DoorConfig door in door_configs) await services.Database.SaveDoorAsync(door);
            foreach (AreaConfig existing in services.Areas.Where(item => item.CameraId == camera.CameraId))
            {
                if (area_configs.All(item => item.AreaId != existing.AreaId)) await services.Database.DeleteAreaAsync(existing.AreaId);
            }
            foreach (DoorConfig existing in services.Doors.Where(item => item.CameraId == camera.CameraId))
            {
                if (door_configs.All(item => item.DoorId != existing.DoorId)) await services.Database.DeleteDoorAsync(existing.DoorId);
            }
            await services.ReloadConfigurationAsync();
            LoadShapesFromServices();
            statusLabel.Text = "已保存 " + camera.CameraName + " 的区域与出入口配置。";
            services.ReportStatus("已保存区域配置：" + camera.CameraName);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "保存区域配置失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

