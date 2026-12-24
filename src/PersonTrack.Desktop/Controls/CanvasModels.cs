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
    public bool IsEnabled { get; set; } = true;

    // 设置页和监控页共用原始像素坐标，编辑副本不改变正在分析的规则。
    internal static List<CanvasShape> CreateFromConfiguration(IEnumerable<AreaConfig> areas, IEnumerable<DoorConfig> doors)
    {
        List<CanvasShape> shapes = new();
        foreach (AreaConfig area in areas)
        {
            shapes.Add(new CanvasShape
            {
                Id = area.AreaId,
                Kind = CanvasShapeKind.Area,
                Name = area.AreaName,
                Points = area.Polygon.ToList(),
                Color = ParseColor(area.Color),
                IsEnabled = area.IsEnabled
            });
        }
        foreach (DoorConfig door in doors)
        {
            shapes.Add(new CanvasShape
            {
                Id = door.DoorId,
                Kind = door.CountMode == CountMode.SingleLine ? CanvasShapeKind.SingleLine : CanvasShapeKind.DoubleLine,
                Name = door.DoorName,
                Points = door.InnerLine.ToList(),
                OuterPoints = door.OuterLine.ToList(),
                IsReversed = door.IsDirectionReversed,
                CrossingTimeoutMs = door.CrossingTimeoutMs,
                InsideAreaId = door.InsideAreaId,
                OutsideAreaId = door.OutsideAreaId,
                IsEnabled = door.IsEnabled,
                Color = Color.FromArgb(230, 126, 34)
            });
        }
        return shapes;
    }

    private static Color ParseColor(string text)
    {
        try { return ColorTranslator.FromHtml(text); }
        catch (Exception) { return Color.FromArgb(46, 134, 193); }
    }

    public string DisplayText
    {
        get
        {
            string text;
            switch (Kind)
            {
                case CanvasShapeKind.Area: text = "区域 · " + Name; break;
                case CanvasShapeKind.SingleLine: text = "单线 · " + Name; break;
                default: text = "双线 · " + Name; break;
            }
            return IsEnabled ? text : text + "（停用）";
        }
    }
}

/// <summary>历史回放叠加层：整段轨迹、当前脚底位置点和事件发生位置标记。</summary>
public sealed class ReplayOverlay
{
    public IReadOnlyList<PixelPoint> Trail { get; set; } = Array.Empty<PixelPoint>();
    public PixelPoint? CurrentPoint { get; set; }
    public PixelPoint? EventPoint { get; set; }
    public string EventLabel { get; set; } = "";
    public Color Color { get; set; } = Color.FromArgb(255, 166, 0);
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

