using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Vision.Core.Models;

namespace Vision.Desktop.Controls;

/// <summary>自绘图像控件。坐标均来自原图，支持缩放、平移和矩形 ROI。</summary>
public sealed class ImageViewer : Control
{
    private Bitmap? bitmap;
    private float scale = 1;
    private PointF offset;
    private Point dragStart;
    private PointF originalOffset;
    private PointF selectionStart;
    private bool panning;
    private bool selecting;
    private Rectangle roi;
    private IReadOnlyList<DetectedRegion> regions = Array.Empty<DetectedRegion>();

    public bool RoiEditingEnabled { get; set; }
    public string EmptyText { get; set; } = "打开图片或加载示例，开始离线检测";
    public event Action<Rectangle>? RoiSelected;
    public event Action<string>? PixelInfoChanged;
    public Rectangle ImageRoi { get => roi; set { roi = value; Invalidate(); } }

    public ImageViewer()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(24, 36, 51);
        Dock = DockStyle.Fill;
        TabStop = true;
        Cursor = Cursors.Cross;
    }

    /// <summary>控件拥有转换后的 Bitmap；替换图片时立即释放旧资源。</summary>
    public void SetImage(ImageFrame? frame, IReadOnlyList<DetectedRegion>? detectedRegions = null)
    {
        Bitmap? replacement = frame == null ? null : CreateBitmap(frame);
        Bitmap? previous = bitmap;
        bitmap = replacement;
        previous?.Dispose();
        regions = detectedRegions ?? Array.Empty<DetectedRegion>();
        FitImage();
    }

    public void FitImage()
    {
        if (bitmap != null && ClientSize.Width > 0 && ClientSize.Height > 0)
        {
            scale = Math.Min((ClientSize.Width - 24f) / bitmap.Width, (ClientSize.Height - 24f) / bitmap.Height);
            scale = Math.Max(scale, 0.01f);
            offset = new PointF((ClientSize.Width - bitmap.Width * scale) / 2, (ClientSize.Height - bitmap.Height * scale) / 2);
        }
        Invalidate();
    }

    /// <summary>独立坐标换算方法，便于验证缩放和平移后的 ROI 是否准确。</summary>
    public PointF ClientToImage(PointF point)
    {
        return new PointF((point.X - offset.X) / scale, (point.Y - offset.Y) / scale);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); FitImage(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (bitmap == null)
        {
            TextRenderer.DrawText(e.Graphics, EmptyText, Font, ClientRectangle, Color.SlateGray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        e.Graphics.InterpolationMode = scale > 2 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
        e.Graphics.DrawImage(bitmap, offset.X, offset.Y, bitmap.Width * scale, bitmap.Height * scale);
        using Pen regionPen = new(Color.FromArgb(40, 225, 166), 2);
        int index = 1;
        foreach (DetectedRegion region in regions)
        {
            RectangleF rectangle = ToClientRectangle(new Rectangle(region.X, region.Y, region.Width, region.Height));
            e.Graphics.DrawRectangle(regionPen, rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
            e.Graphics.DrawString($"#{index++}  {region.Area:F0}px²", Font, Brushes.LimeGreen, rectangle.X, rectangle.Y - 23);
        }
        if (roi.Width > 0 && roi.Height > 0)
        {
            RectangleF rectangle = ToClientRectangle(roi);
            using Pen roiPen = new(Color.FromArgb(255, 191, 71), 2) { DashStyle = DashStyle.Dash };
            e.Graphics.DrawRectangle(roiPen, rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (bitmap == null) return;
        PointF anchor = ClientToImage(e.Location);
        scale = Math.Clamp(scale * (e.Delta > 0 ? 1.2f : 1 / 1.2f), 0.02f, 30);
        offset = new PointF(e.X - anchor.X * scale, e.Y - anchor.Y * scale);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (bitmap == null) return;
        if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle)
        {
            panning = true;
            dragStart = e.Location;
            originalOffset = offset;
            Capture = true;
        }
        else if (e.Button == MouseButtons.Left && RoiEditingEnabled)
        {
            selecting = true;
            selectionStart = ClampPoint(ClientToImage(e.Location));
            Capture = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (bitmap == null) return;
        PointF point = ClientToImage(e.Location);
        if (panning)
        {
            offset = new PointF(originalOffset.X + e.X - dragStart.X, originalOffset.Y + e.Y - dragStart.Y);
            Invalidate();
        }
        if (selecting)
        {
            PointF end = ClampPoint(point);
            roi = Rectangle.FromLTRB((int)Math.Min(selectionStart.X, end.X), (int)Math.Min(selectionStart.Y, end.Y),
                (int)Math.Max(selectionStart.X, end.X), (int)Math.Max(selectionStart.Y, end.Y));
            Invalidate();
        }
        if (point.X >= 0 && point.Y >= 0 && point.X < bitmap.Width && point.Y < bitmap.Height)
        {
            Color pixel = bitmap.GetPixel((int)point.X, (int)point.Y);
            PixelInfoChanged?.Invoke($"X={(int)point.X}  Y={(int)point.Y}   RGB=({pixel.R},{pixel.G},{pixel.B})");
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        bool completed = selecting;
        selecting = false;
        panning = false;
        Capture = false;
        if (completed && roi.Width > 0 && roi.Height > 0) RoiSelected?.Invoke(roi);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); FitImage(); }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture) { panning = false; selecting = false; }
    }

    private PointF ClampPoint(PointF point)
    {
        return new PointF(Math.Clamp(point.X, 0, bitmap!.Width), Math.Clamp(point.Y, 0, bitmap.Height));
    }

    private RectangleF ToClientRectangle(Rectangle rectangle)
    {
        return new RectangleF(offset.X + rectangle.X * scale, offset.Y + rectangle.Y * scale, rectangle.Width * scale, rectangle.Height * scale);
    }

    private static Bitmap CreateBitmap(ImageFrame image)
    {
        Bitmap target = new(image.Width, image.Height, PixelFormat.Format24bppRgb);
        BitmapData data = target.LockBits(new Rectangle(0, 0, image.Width, image.Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        try
        {
            // Bitmap 行有对齐填充，逐行复制，不把宽度当作 stride。
            int rowLength = image.Width * 3;
            for (int row = 0; row < image.Height; row++)
                Marshal.Copy(image.Pixels, row * rowLength, IntPtr.Add(data.Scan0, row * data.Stride), rowLength);
        }
        finally { target.UnlockBits(data); }
        return target;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) bitmap?.Dispose();
        base.Dispose(disposing);
    }
}
