using System.Drawing.Drawing2D;

namespace Vision.Training;

internal sealed class LabelCanvas : Control
{
    private const float PADDING = 16;
    private const float ZOOM_FACTOR = 1.2f;
    private const int MIN_DRAG = 4;
    private const int HANDLE_SIZE = 9;
    private static readonly Color[] COLORS =
        [Color.MediumSpringGreen, Color.Gold, Color.DeepSkyBlue, Color.HotPink, Color.Tomato];
    private Bitmap? bitmap;
    private IReadOnlyList<BoxLabel> boxes = Array.Empty<BoxLabel>();
    private IReadOnlyList<string> names = Array.Empty<string>();
    private int selected = -1;
    private float zoom = 1;
    private PointF offset;
    private Point? drag_origin;
    private PointF image_origin;
    private PointF pan_origin;
    private RectangleF pending;
    private bool is_panning;
    private int edited_box = -1;
    private RectangleF edit_origin;
    private PointF? resize_anchor;

    public event Action<RectangleF>? BoxDrawn;
    public event Action<int, RectangleF>? BoxEdited;
    public event Action<int>? BoxSelected;

    public LabelCanvas()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(24, 35, 49);
        ForeColor = Color.FromArgb(193, 208, 223);
        DoubleBuffered = true;
        ResizeRedraw = true;
        TabStop = true;
        Cursor = Cursors.Cross;
    }

    public void LoadImage(string? path)
    {
        Bitmap? next = null;
        if (path is not null)
        {
            using FileStream stream = File.OpenRead(path);
            using Image source = Image.FromStream(stream);
            next = new Bitmap(source);
        }
        bitmap?.Dispose();
        bitmap = next;
        CenterImage();
    }

    public void ShowLabels(IReadOnlyList<BoxLabel> labels, IReadOnlyList<string> classes, int index)
    {
        boxes = labels;
        names = classes;
        selected = index;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs args)
    {
        base.OnPaint(args);
        if (bitmap is null)
        {
            TextRenderer.DrawText(args.Graphics, "打开标注项目并导入图片", Font, ClientRectangle,
                ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        Graphics graphics = args.Graphics;
        graphics.InterpolationMode = zoom > ZOOM_FACTOR
            ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
        graphics.DrawImage(bitmap, offset.X, offset.Y, bitmap.Width * zoom, bitmap.Height * zoom);
        for (int i = 0; i < boxes.Count; i++)
            if (i != edited_box || !drag_origin.HasValue)
                DrawBox(graphics, boxes[i], i == selected);
        if (drag_origin.HasValue && !is_panning && pending.Width > 0 && pending.Height > 0)
        {
            using Pen dash = new(Color.White, 2) { DashStyle = DashStyle.Dash };
            graphics.DrawRectangle(dash, ToScreen(pending));
        }
    }

    private void DrawBox(Graphics graphics, BoxLabel label, bool is_selected)
    {
        Rectangle rectangle = ToScreen(BoxRectangle(label));
        Color color = COLORS[label.ClassId % COLORS.Length];
        using Pen outline = new(color, is_selected ? 3 : 1.5f);
        graphics.DrawRectangle(outline, rectangle);
        string name = names[label.ClassId];
        Size size = TextRenderer.MeasureText(name, Font);
        Point anchor = new(rectangle.Left, Math.Max(0, rectangle.Top - size.Height));
        using SolidBrush chip = new(color);
        graphics.FillRectangle(chip, new Rectangle(anchor, size));
        TextRenderer.DrawText(graphics, name, Font, anchor, Color.FromArgb(12, 22, 32));
        if (is_selected)
        {
            foreach (Point corner in Corners(rectangle))
                graphics.FillRectangle(chip, HandleAt(corner));
        }
    }

    private static RectangleF BoxRectangle(BoxLabel label) =>
        RectangleF.FromLTRB(label.Left, label.Top, label.Right, label.Bottom);

    private static Point[] Corners(Rectangle rectangle) =>
        [rectangle.Location, new(rectangle.Right, rectangle.Top),
         new(rectangle.Left, rectangle.Bottom), new(rectangle.Right, rectangle.Bottom)];

    private static Rectangle HandleAt(Point point) =>
        new(point.X - HANDLE_SIZE / 2, point.Y - HANDLE_SIZE / 2, HANDLE_SIZE, HANDLE_SIZE);

    private void CenterImage()
    {
        if (bitmap is not null)
        {
            zoom = Math.Max(0.01f, Math.Min((ClientSize.Width - PADDING * 2) / bitmap.Width,
                (ClientSize.Height - PADDING * 2) / bitmap.Height));
            offset = new PointF((ClientSize.Width - bitmap.Width * zoom) / 2,
                (ClientSize.Height - bitmap.Height * zoom) / 2);
        }
        Invalidate();
    }

    private PointF ToImage(Point point) => new(
        Math.Clamp((point.X - offset.X) / (bitmap!.Width * zoom), 0, 1),
        Math.Clamp((point.Y - offset.Y) / (bitmap.Height * zoom), 0, 1));

    private Rectangle ToScreen(RectangleF rectangle)
    {
        float width = bitmap!.Width * zoom;
        float height = bitmap.Height * zoom;
        return Rectangle.Round(new RectangleF(offset.X + rectangle.Left * width,
            offset.Y + rectangle.Top * height, rectangle.Width * width, rectangle.Height * height));
    }

    protected override void OnResize(EventArgs args) { base.OnResize(args); CenterImage(); }
    protected override void OnMouseDoubleClick(MouseEventArgs args)
    {
        base.OnMouseDoubleClick(args);
        if (args.Button == MouseButtons.Right) CenterImage();
    }

    protected override void OnMouseWheel(MouseEventArgs args)
    {
        base.OnMouseWheel(args);
        if (bitmap is null) return;
        float previous = zoom;
        zoom = Math.Clamp(args.Delta > 0 ? zoom * ZOOM_FACTOR : zoom / ZOOM_FACTOR, 0.01f, 24);
        offset = new PointF(args.X - (args.X - offset.X) * zoom / previous,
            args.Y - (args.Y - offset.Y) * zoom / previous);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs args)
    {
        base.OnMouseDown(args);
        if (bitmap is null || args.Button is not (MouseButtons.Left or MouseButtons.Right))
            return;
        Focus();
        drag_origin = args.Location;
        image_origin = ToImage(args.Location);
        pan_origin = offset;
        is_panning = args.Button == MouseButtons.Right;
        pending = RectangleF.Empty;
        edited_box = -1;
        resize_anchor = null;
        if (!is_panning) StartBoxEdit(args.Location);
        Capture = true;
    }

    private void StartBoxEdit(Point pointer)
    {
        if (selected < 0) return;
        RectangleF rectangle = BoxRectangle(boxes[selected]);
        Point[] corners = Corners(ToScreen(rectangle));
        for (int i = 0; i < corners.Length; i++)
        {
            if (!HandleAt(corners[i]).Contains(pointer)) continue;
            resize_anchor = new PointF(i % 2 == 0 ? rectangle.Right : rectangle.Left,
                i < 2 ? rectangle.Bottom : rectangle.Top);
            break;
        }
        // Shift 将拖框与新建框分开，允许标注重叠目标。
        bool is_moving = ModifierKeys.HasFlag(Keys.Shift) && rectangle.Contains(image_origin);
        if (resize_anchor is null && !is_moving) return;
        edited_box = selected;
        edit_origin = rectangle;
        pending = rectangle;
    }

    protected override void OnMouseMove(MouseEventArgs args)
    {
        base.OnMouseMove(args);
        if (drag_origin is not Point origin) return;
        if (is_panning)
            offset = new PointF(pan_origin.X + args.X - origin.X, pan_origin.Y + args.Y - origin.Y);
        else pending = GetDragRectangle(ToImage(args.Location));
        Invalidate();
    }

    private RectangleF GetDragRectangle(PointF end)
    {
        if (edited_box >= 0 && resize_anchor is null)
        {
            float left = Math.Clamp(edit_origin.Left + end.X - image_origin.X,
                0, 1 - edit_origin.Width);
            float top = Math.Clamp(edit_origin.Top + end.Y - image_origin.Y,
                0, 1 - edit_origin.Height);
            return new RectangleF(left, top, edit_origin.Width, edit_origin.Height);
        }
        PointF anchor = resize_anchor ?? image_origin;
        return RectangleF.FromLTRB(Math.Min(anchor.X, end.X), Math.Min(anchor.Y, end.Y),
            Math.Max(anchor.X, end.X), Math.Max(anchor.Y, end.Y));
    }

    protected override void OnMouseUp(MouseEventArgs args)
    {
        base.OnMouseUp(args);
        if (drag_origin is not Point origin) return;
        bool is_drawing = !is_panning;
        RectangleF rectangle = GetDragRectangle(ToImage(args.Location));
        int edited = edited_box;
        drag_origin = null;
        Capture = false;
        Invalidate();
        if (!is_drawing) return;
        if (edited >= 0)
        {
            if (args.Location != origin && ToScreen(rectangle) is { Width: >= MIN_DRAG,
                Height: >= MIN_DRAG }) BoxEdited?.Invoke(edited, rectangle);
            return;
        }
        if (Math.Abs(args.X - origin.X) >= MIN_DRAG && Math.Abs(args.Y - origin.Y) >= MIN_DRAG
            && rectangle.Width > 0 && rectangle.Height > 0)
            BoxDrawn?.Invoke(rectangle);
        else
            BoxSelected?.Invoke(FindBox(ToImage(args.Location)));
    }

    private int FindBox(PointF point)
    {
        for (int i = boxes.Count - 1; i >= 0; i--)
        {
            BoxLabel label = boxes[i];
            if (point.X >= label.Left && point.X <= label.Right
                && point.Y >= label.Top && point.Y <= label.Bottom)
                return i;
        }
        return -1;
    }

    protected override void OnMouseCaptureChanged(EventArgs args)
    {
        base.OnMouseCaptureChanged(args);
        if (!Capture)
        {
            drag_origin = null;
            Invalidate();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) bitmap?.Dispose();
        base.Dispose(disposing);
    }
}
