using System.Drawing.Drawing2D;
using PersonTrack.Core.Geometry;
using PersonTrack.Core.Models;

namespace PersonTrack.Desktop.Controls;

/// <summary>
/// 视频显示与鼠标绘图控件。支持矩形区域、多边形区域、单线和双线；
/// 选择形状后可拖动顶点或整体平移。坐标始终以原始视频像素保存。
/// </summary>
public sealed class VideoCanvas : Control
{
    private static readonly Color[] TRACK_COLORS =
    {
        Color.FromArgb(255, 166, 0), Color.FromArgb(0, 200, 255), Color.FromArgb(255, 99, 132),
        Color.FromArgb(120, 220, 120), Color.FromArgb(180, 140, 255), Color.FromArgb(255, 210, 90),
        Color.FromArgb(90, 190, 255), Color.FromArgb(250, 120, 200)
    };

    private Bitmap? frame;
    private IReadOnlyList<CanvasShape> shapes = Array.Empty<CanvasShape>();
    private IReadOnlyList<TrackOverlay> tracks = Array.Empty<TrackOverlay>();
    private ReplayOverlay? replay;
    private CanvasTool tool = CanvasTool.None;
    private readonly List<PixelPoint> pending = new();
    private PixelPoint? preview_point;
    private PixelPoint? rectangle_start;
    private string? selected_shape_id;
    private bool is_dragging;
    private string? drag_shape_id;
    private int drag_point_list;
    private int drag_point_index = -1;
    private PixelPoint drag_start_image;
    private List<PixelPoint> drag_original_points = new();
    private List<PixelPoint> drag_original_outer = new();

    public event EventHandler<CanvasShape>? ShapeCompleted;
    public event EventHandler? ShapesChanged;
    public event EventHandler? SelectionChanged;

    public VideoCanvas()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(24, 30, 40);
        Font = new Font("Microsoft YaHei UI", 9f);
        TabStop = true;
    }

    public Bitmap? Frame
    {
        get => frame;
        set { frame = value; Invalidate(); }
    }

    public IReadOnlyList<CanvasShape> Shapes
    {
        get => shapes;
        set { shapes = value; Invalidate(); }
    }

    public IReadOnlyList<TrackOverlay> Tracks
    {
        get => tracks;
        set { tracks = value; Invalidate(); }
    }

    /// <summary>历史回放时绘制的轨迹与事件标记；为 null 时不绘制。</summary>
    public ReplayOverlay? Replay
    {
        get => replay;
        set { replay = value; Invalidate(); }
    }

    public CanvasTool Tool
    {
        get => tool;
        set
        {
            tool = value;
            pending.Clear();
            preview_point = null;
            rectangle_start = null;
            is_dragging = false;
            Cursor = value == CanvasTool.None ? Cursors.Default : Cursors.Cross;
            Invalidate();
        }
    }

    public string? SelectedShapeId
    {
        get => selected_shape_id;
        set
        {
            if (selected_shape_id == value) return;
            selected_shape_id = value;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public static Color GetTrackColor(int track_id)
    {
        int index = Math.Abs(track_id) % TRACK_COLORS.Length;
        return TRACK_COLORS[index];
    }

    public Rectangle GetImageRectangle()
    {
        if (frame is null) return Rectangle.Empty;
        float scale = Math.Min((float)ClientSize.Width / frame.Width, (float)ClientSize.Height / frame.Height);
        int width = Math.Max(1, (int)(frame.Width * scale));
        int height = Math.Max(1, (int)(frame.Height * scale));
        return new Rectangle((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2, width, height);
    }

    private PixelPoint ToImage(Point client)
    {
        Rectangle rect = GetImageRectangle();
        if (frame is null || rect.Width == 0) return default;
        float x = (client.X - rect.X) * frame.Width / (float)rect.Width;
        float y = (client.Y - rect.Y) * frame.Height / (float)rect.Height;
        return new PixelPoint(Math.Clamp(x, 0, frame.Width), Math.Clamp(y, 0, frame.Height));
    }

    private PointF ToClient(PixelPoint point)
    {
        Rectangle rect = GetImageRectangle();
        if (frame is null || rect.Width == 0) return default;
        return new PointF(rect.X + point.X * rect.Width / (float)frame.Width,
            rect.Y + point.Y * rect.Height / (float)frame.Height);
    }

    private PointF[] ToClientPoints(IReadOnlyList<PixelPoint> points)
    {
        PointF[] result = new PointF[points.Count];
        for (int index = 0; index < points.Count; index++) result[index] = ToClient(points[index]);
        return result;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(BackColor);
        if (frame is null)
        {
            TextRenderer.DrawText(graphics, "请打开视频或载入参考帧", Font, ClientRectangle,
                Color.FromArgb(150, 165, 180), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        Rectangle image_rect = GetImageRectangle();
        graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
        graphics.DrawImage(frame, image_rect);
        graphics.SetClip(image_rect);
        foreach (CanvasShape shape in shapes) DrawShape(graphics, shape);
        foreach (TrackOverlay track in tracks) DrawTrack(graphics, track);
        if (replay != null) DrawReplay(graphics, replay);
        graphics.ResetClip();
        DrawPending(graphics);
        DrawHint(graphics);
    }

    private void DrawShape(Graphics graphics, CanvasShape shape)
    {
        bool is_selected = shape.Id == selected_shape_id;
        float thickness = is_selected ? 3.5f : 2.2f;
        if (shape.Kind == CanvasShapeKind.Area)
        {
            if (shape.Points.Count < 3) return;
            PointF[] points = ToClientPoints(shape.Points);
            using SolidBrush fill = new(Color.FromArgb(48, shape.Color));
            graphics.FillPolygon(fill, points);
            using Pen outline = new(shape.Color, thickness);
            graphics.DrawPolygon(outline, points);
            if (is_selected) DrawHandles(graphics, shape.Points);
            DrawLabel(graphics, shape.Name, GeometryHelper.Centroid(shape.Points), shape.Color);
            return;
        }

        if (shape.Kind == CanvasShapeKind.SingleLine)
        {
            if (shape.Points.Count != 2) return;
            DrawSegment(graphics, shape.Points[0], shape.Points[1], shape.Color, thickness);
            if (is_selected) DrawHandles(graphics, shape.Points);
            PixelPoint midpoint = GeometryHelper.Midpoint(shape.Points[0], shape.Points[1]);
            DrawLabel(graphics, shape.Name, midpoint, shape.Color);
            PixelPoint normal = GetSingleLineInsideNormal(shape.Points[0], shape.Points[1], shape.IsReversed);
            DrawArrow(graphics, midpoint, new PixelPoint(midpoint.X + normal.X * 40, midpoint.Y + normal.Y * 40), shape.Color);
            return;
        }

        if (shape.Points.Count == 2)
        {
            DrawSegment(graphics, shape.Points[0], shape.Points[1], shape.Color, thickness);
            if (is_selected) DrawHandles(graphics, shape.Points);
            DrawLabel(graphics, shape.Name + " 内线", GeometryHelper.Midpoint(shape.Points[0], shape.Points[1]), shape.Color);
        }
        if (shape.OuterPoints.Count == 2)
        {
            Color outer_color = Color.FromArgb(255, 200, 90);
            DrawSegment(graphics, shape.OuterPoints[0], shape.OuterPoints[1], outer_color, thickness);
            if (is_selected) DrawHandles(graphics, shape.OuterPoints);
            DrawLabel(graphics, shape.Name + " 外线", GeometryHelper.Midpoint(shape.OuterPoints[0], shape.OuterPoints[1]), outer_color);
            PixelPoint from = GeometryHelper.Midpoint(shape.OuterPoints[0], shape.OuterPoints[1]);
            PixelPoint to = GeometryHelper.Midpoint(shape.Points[0], shape.Points[1]);
            if (shape.IsReversed) (from, to) = (to, from);
            DrawArrow(graphics, from, to, shape.Color);
        }
    }

    private static PixelPoint GetSingleLineInsideNormal(PixelPoint start, PixelPoint end, bool reversed)
    {
        float delta_x = end.X - start.X;
        float delta_y = end.Y - start.Y;
        float length = MathF.Sqrt(delta_x * delta_x + delta_y * delta_y);
        if (length < 1e-4f) return default;
        float sign = reversed ? -1f : 1f;
        return new PixelPoint(delta_y / length * sign, -delta_x / length * sign);
    }

    private void DrawHandles(Graphics graphics, IReadOnlyList<PixelPoint> points)
    {
        using SolidBrush brush = new(Color.White);
        using Pen pen = new(Color.FromArgb(20, 30, 45), 1.5f);
        foreach (PixelPoint point in points)
        {
            PointF client = ToClient(point);
            RectangleF handle = new(client.X - 4, client.Y - 4, 8, 8);
            graphics.FillRectangle(brush, handle);
            graphics.DrawRectangle(pen, handle.X, handle.Y, handle.Width, handle.Height);
        }
    }

    private void DrawSegment(Graphics graphics, PixelPoint start, PixelPoint end, Color color, float thickness)
    {
        using Pen pen = new(color, thickness);
        graphics.DrawLine(pen, ToClient(start), ToClient(end));
        using SolidBrush dot = new(color);
        foreach (PixelPoint point in new[] { start, end })
        {
            PointF client = ToClient(point);
            graphics.FillEllipse(dot, client.X - 4, client.Y - 4, 8, 8);
        }
    }

    private void DrawArrow(Graphics graphics, PixelPoint from, PixelPoint to, Color color)
    {
        using Pen pen = new(color, 2.2f);
        pen.CustomEndCap = new AdjustableArrowCap(4f, 5f);
        graphics.DrawLine(pen, ToClient(from), ToClient(to));
    }

    private void DrawLabel(Graphics graphics, string text, PixelPoint anchor, Color color)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        PointF client = ToClient(anchor);
        Size size = TextRenderer.MeasureText(text, Font);
        Rectangle box = new((int)client.X - 2, (int)client.Y - size.Height - 4, size.Width + 6, size.Height + 2);
        using SolidBrush background = new(Color.FromArgb(190, 15, 23, 34));
        graphics.FillRectangle(background, box);
        TextRenderer.DrawText(graphics, text, Font, box, color, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private void DrawTrack(Graphics graphics, TrackOverlay track)
    {
        if (track.Trail.Count >= 2)
        {
            using Pen trail_pen = new(Color.FromArgb(170, track.Color), 2f);
            graphics.DrawLines(trail_pen, ToClientPoints(track.Trail));
        }
        PointF left_top = ToClient(new PixelPoint(track.Box.Left, track.Box.Top));
        PointF right_bottom = ToClient(new PixelPoint(track.Box.Right, track.Box.Bottom));
        RectangleF box = RectangleF.FromLTRB(left_top.X, left_top.Y, right_bottom.X, right_bottom.Y);
        using Pen pen = new(track.IsLost ? Color.Gray : track.Color, 2.2f);
        graphics.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
        string label = "ID:" + track.TrackId.ToString("D3");
        if (!string.IsNullOrEmpty(track.Label)) label += " " + track.Label;
        Size size = TextRenderer.MeasureText(label, Font);
        Rectangle label_rect = new((int)box.X, Math.Max(0, (int)box.Y - size.Height - 4), size.Width + 6, size.Height + 2);
        using SolidBrush background = new(Color.FromArgb(210, 15, 23, 34));
        graphics.FillRectangle(background, label_rect);
        TextRenderer.DrawText(graphics, label, Font, label_rect, track.Color, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    /// <summary>回放叠加：半透明轨迹线 + 当前脚底位置实心点 + 事件位置圆环标记。</summary>
    private void DrawReplay(Graphics graphics, ReplayOverlay overlay)
    {
        if (overlay.Trail.Count >= 2)
        {
            using Pen trail_pen = new(Color.FromArgb(150, overlay.Color), 2f);
            graphics.DrawLines(trail_pen, ToClientPoints(overlay.Trail));
        }
        if (overlay.CurrentPoint.HasValue)
        {
            PointF current = ToClient(overlay.CurrentPoint.Value);
            using SolidBrush dot = new(overlay.Color);
            graphics.FillEllipse(dot, current.X - 6, current.Y - 6, 12, 12);
            using Pen ring = new(Color.White, 1.5f);
            graphics.DrawEllipse(ring, current.X - 6, current.Y - 6, 12, 12);
        }
        if (overlay.EventPoint.HasValue)
        {
            PointF event_point = ToClient(overlay.EventPoint.Value);
            using Pen marker = new(Color.FromArgb(255, 80, 80), 2.5f);
            graphics.DrawEllipse(marker, event_point.X - 11, event_point.Y - 11, 22, 22);
            graphics.DrawLine(marker, event_point.X - 16, event_point.Y, event_point.X + 16, event_point.Y);
            graphics.DrawLine(marker, event_point.X, event_point.Y - 16, event_point.X, event_point.Y + 16);
            if (overlay.EventLabel.Length > 0)
                DrawLabel(graphics, overlay.EventLabel, overlay.EventPoint.Value, Color.FromArgb(255, 120, 120));
        }
    }

    private void DrawPending(Graphics graphics)
    {
        if (tool == CanvasTool.None) return;
        using Pen pen = new(Color.FromArgb(255, 255, 120), 2f);
        pen.DashStyle = DashStyle.Dash;

        if (tool == CanvasTool.Rectangle && rectangle_start.HasValue && preview_point.HasValue)
        {
            PointF start = ToClient(rectangle_start.Value);
            PointF current = ToClient(preview_point.Value);
            graphics.DrawRectangle(pen, Math.Min(start.X, current.X), Math.Min(start.Y, current.Y),
                Math.Abs(start.X - current.X), Math.Abs(start.Y - current.Y));
            return;
        }

        if (tool == CanvasTool.Polygon && pending.Count > 0)
        {
            PointF[] points = ToClientPoints(pending);
            for (int index = 0; index + 1 < points.Length; index++) graphics.DrawLine(pen, points[index], points[index + 1]);
            if (preview_point.HasValue) graphics.DrawLine(pen, points[^1], ToClient(preview_point.Value));
            if (pending.Count >= 3 && preview_point.HasValue) graphics.DrawLine(pen, ToClient(preview_point.Value), points[0]);
            using SolidBrush dot = new(Color.FromArgb(255, 255, 120));
            foreach (PointF point in points) graphics.FillEllipse(dot, point.X - 3, point.Y - 3, 6, 6);
            return;
        }

        if (tool == CanvasTool.SingleLine && pending.Count == 1 && preview_point.HasValue)
        {
            graphics.DrawLine(pen, ToClient(pending[0]), ToClient(preview_point.Value));
            return;
        }

        if (tool == CanvasTool.DoubleLine && pending.Count > 0)
        {
            if (pending.Count >= 2) graphics.DrawLine(pen, ToClient(pending[0]), ToClient(pending[1]));
            if (pending.Count == 1 && preview_point.HasValue) graphics.DrawLine(pen, ToClient(pending[0]), ToClient(preview_point.Value));
            if (pending.Count == 3 && preview_point.HasValue) graphics.DrawLine(pen, ToClient(pending[2]), ToClient(preview_point.Value));
            using SolidBrush dot = new(Color.FromArgb(255, 255, 120));
            foreach (PixelPoint point in pending)
            {
                PointF client = ToClient(point);
                graphics.FillEllipse(dot, client.X - 3, client.Y - 3, 6, 6);
            }
        }
    }

    private void DrawHint(Graphics graphics)
    {
        string hint = GetToolHint();
        if (hint.Length == 0) return;
        Size size = TextRenderer.MeasureText(hint, Font);
        Rectangle box = new(10, 10, size.Width + 16, size.Height + 8);
        using SolidBrush background = new(Color.FromArgb(210, 10, 20, 30));
        graphics.FillRectangle(background, box);
        TextRenderer.DrawText(graphics, hint, Font, box, Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private string GetToolHint()
    {
        switch (tool)
        {
            case CanvasTool.Rectangle: return "绘制矩形区域：按住左键拖动，松开完成";
            case CanvasTool.Polygon: return "绘制多边形区域：单击添加顶点，双击或右键完成（至少 3 点）";
            case CanvasTool.SingleLine: return "绘制单线：依次单击起点和终点（默认从线左侧进入，可勾选反转）";
            case CanvasTool.DoubleLine: return "绘制双线：先点内侧线两点，再点外侧线两点";
            default: return "";
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (frame is null) return;
        Focus();
        PixelPoint point = ToImage(e.Location);
        if (tool == CanvasTool.None)
        {
            HandleSelectionMouseDown(e.Location, point);
            return;
        }
        if (e.Button == MouseButtons.Right && tool == CanvasTool.Polygon)
        {
            CompletePolygon();
            return;
        }
        if (e.Button != MouseButtons.Left) return;

        switch (tool)
        {
            case CanvasTool.Rectangle:
                rectangle_start = point;
                preview_point = point;
                break;
            case CanvasTool.Polygon:
                if (e.Clicks >= 2) { CompletePolygon(); break; }
                pending.Add(point);
                preview_point = point;
                break;
            case CanvasTool.SingleLine:
                pending.Add(point);
                if (pending.Count == 2) CompleteSingleLine();
                break;
            case CanvasTool.DoubleLine:
                pending.Add(point);
                if (pending.Count == 4) CompleteDoubleLine();
                break;
        }
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (frame is null) return;
        if (is_dragging && drag_shape_id != null)
        {
            ApplyDrag(ToImage(e.Location));
            return;
        }
        if (tool == CanvasTool.None) return;
        preview_point = ToImage(e.Location);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (frame is null) return;
        if (tool == CanvasTool.Rectangle && e.Button == MouseButtons.Left && rectangle_start.HasValue)
        {
            PixelPoint end = ToImage(e.Location);
            PixelPoint start = rectangle_start.Value;
            float width = MathF.Abs(end.X - start.X);
            float height = MathF.Abs(end.Y - start.Y);
            if (width >= 3 && height >= 3)
            {
                float left = MathF.Min(start.X, end.X);
                float top = MathF.Min(start.Y, end.Y);
                List<PixelPoint> polygon = new()
                {
                    new(left, top), new(left + width, top), new(left + width, top + height), new(left, top + height)
                };
                FinishShape(new CanvasShape { Kind = CanvasShapeKind.Area, Points = polygon });
                return;
            }
            rectangle_start = null;
            preview_point = null;
            Invalidate();
            return;
        }
        if (is_dragging)
        {
            is_dragging = false;
            Capture = false;
            ShapesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void CompletePolygon()
    {
        if (pending.Count < 3) return;
        FinishShape(new CanvasShape { Kind = CanvasShapeKind.Area, Points = pending.ToList() });
    }

    private void CompleteSingleLine()
    {
        FinishShape(new CanvasShape { Kind = CanvasShapeKind.SingleLine, Points = pending.ToList() });
    }

    private void CompleteDoubleLine()
    {
        FinishShape(new CanvasShape
        {
            Kind = CanvasShapeKind.DoubleLine,
            Points = pending.Take(2).ToList(),
            OuterPoints = pending.Skip(2).Take(2).ToList()
        });
    }

    private void FinishShape(CanvasShape shape)
    {
        shape.Id = "new-" + Guid.NewGuid().ToString("N");
        shape.Name = "";
        pending.Clear();
        preview_point = null;
        rectangle_start = null;
        tool = CanvasTool.None;
        Cursor = Cursors.Default;
        Invalidate();
        ShapeCompleted?.Invoke(this, shape);
    }

    private void HandleSelectionMouseDown(Point client, PixelPoint point)
    {
        int tolerance = 9;
        foreach (CanvasShape shape in shapes.Reverse())
        {
            List<PixelPoint>[] lists = shape.Kind == CanvasShapeKind.DoubleLine
                ? new[] { shape.Points, shape.OuterPoints } : new[] { shape.Points };
            for (int list_index = 0; list_index < lists.Length; list_index++)
            {
                for (int point_index = 0; point_index < lists[list_index].Count; point_index++)
                {
                    PointF screen = ToClient(lists[list_index][point_index]);
                    if (MathF.Abs(screen.X - client.X) <= tolerance && MathF.Abs(screen.Y - client.Y) <= tolerance)
                    {
                        BeginDrag(shape, list_index, point_index, point);
                        return;
                    }
                }
            }
        }

        foreach (CanvasShape shape in shapes.Reverse())
        {
            bool is_hit = shape.Kind == CanvasShapeKind.Area
                ? GeometryHelper.IsPointInPolygon(shape.Points, point)
                : IsNearLine(shape, point);
            if (!is_hit) continue;
            BeginDrag(shape, 0, -1, point);
            return;
        }
        SelectedShapeId = null;
        Invalidate();
    }

    private static bool IsNearLine(CanvasShape shape, PixelPoint point)
    {
        if (shape.Points.Count == 2 && GeometryHelper.DistanceToSegment(shape.Points[0], shape.Points[1], point) <= 12f)
            return true;
        if (shape.Kind == CanvasShapeKind.DoubleLine && shape.OuterPoints.Count == 2
            && GeometryHelper.DistanceToSegment(shape.OuterPoints[0], shape.OuterPoints[1], point) <= 12f)
            return true;
        return false;
    }

    private void BeginDrag(CanvasShape shape, int list_index, int point_index, PixelPoint point)
    {
        SelectedShapeId = shape.Id;
        is_dragging = true;
        drag_shape_id = shape.Id;
        drag_point_list = list_index;
        drag_point_index = point_index;
        drag_start_image = point;
        drag_original_points = shape.Points.ToList();
        drag_original_outer = shape.OuterPoints.ToList();
        Capture = true;
        Invalidate();
    }

    private void ApplyDrag(PixelPoint current)
    {
        CanvasShape? shape = shapes.FirstOrDefault(item => item.Id == drag_shape_id);
        if (shape is null) return;
        float delta_x = current.X - drag_start_image.X;
        float delta_y = current.Y - drag_start_image.Y;
        if (drag_point_index >= 0)
        {
            List<PixelPoint> list = drag_point_list == 0 ? shape.Points : shape.OuterPoints;
            List<PixelPoint> original = drag_point_list == 0 ? drag_original_points : drag_original_outer;
            if (drag_point_index < list.Count && drag_point_index < original.Count)
            {
                list[drag_point_index] = new PixelPoint(original[drag_point_index].X + delta_x,
                    original[drag_point_index].Y + delta_y);
            }
        }
        else
        {
            for (int index = 0; index < shape.Points.Count && index < drag_original_points.Count; index++)
            {
                shape.Points[index] = new PixelPoint(drag_original_points[index].X + delta_x,
                    drag_original_points[index].Y + delta_y);
            }
            for (int index = 0; index < shape.OuterPoints.Count && index < drag_original_outer.Count; index++)
            {
                shape.OuterPoints[index] = new PixelPoint(drag_original_outer[index].X + delta_x,
                    drag_original_outer[index].Y + delta_y);
            }
        }
        Invalidate();
    }
}

