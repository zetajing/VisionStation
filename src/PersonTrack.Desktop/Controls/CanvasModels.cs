using PersonTrack.Core.Models;

namespace PersonTrack.Desktop.Controls;

public enum CanvasTool
{
    None,
    Rectangle,
    Polygon,
    SingleLine,
    DoubleLine
}

public enum CanvasShapeKind
{
    Area,
    SingleLine,
    DoubleLine
}

/// <summary>区域设置页的可编辑形状。保存时转换为 AreaConfig 或 DoorConfig。</summary>
public sealed class CanvasShape
{
    public string Id { get; set; } = "";
    public CanvasShapeKind Kind { get; set; }
    public List<PixelPoint> Points { get; set; } = new();
    public List<PixelPoint> OuterPoints { get; set; } = new();
    public string Name { get; set; } = "";
    public Color Color { get; set; } = Color.FromArgb(46, 134, 193);
    public bool IsReversed { get; set; }
    public string? InsideAreaId { get; set; }
    public string? OutsideAreaId { get; set; }
    public int CrossingTimeoutMs { get; set; } = 5000;

    public string DisplayText
    {
        get
        {
            switch (Kind)
            {
                case CanvasShapeKind.Area: return "区域 · " + Name;
                case CanvasShapeKind.SingleLine: return "单线 · " + Name;
                default: return "双线 · " + Name;
            }
        }
    }
}

/// <summary>视频画布上的追踪框、标签和轨迹。</summary>
public sealed class TrackOverlay
{
    public int TrackId { get; set; }
    public string Label { get; set; } = "";
    public BoundingBox Box { get; set; }
    public IReadOnlyList<PixelPoint> Trail { get; set; } = Array.Empty<PixelPoint>();
    public Color Color { get; set; } = Color.Orange;
    public bool IsLost { get; set; }
}

