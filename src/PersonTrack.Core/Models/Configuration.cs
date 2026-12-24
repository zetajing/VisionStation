using PersonTrack.Core.Geometry;

namespace PersonTrack.Core.Models;

/// <summary>计数模式。同一扇门只应配置一个正式计数规则，避免重复统计。</summary>
public enum CountMode
{
    SingleLine = 0,
    DoubleLine = 1
}

public sealed class CameraConfig
{
    public string CameraId { get; set; } = "";
    public string CameraName { get; set; } = "";
    public string SourceType { get; set; } = "LocalFile";
    public string SourcePath { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
    public string UpdatedAt { get; set; } = "";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(CameraId)) throw new ArgumentException("摄像头编号不能为空。");
        if (string.IsNullOrWhiteSpace(CameraName)) throw new ArgumentException("摄像头名称不能为空。");
        if (SourceType != "LocalFile" && SourceType != "Rtsp")
            throw new ArgumentException("视频来源类型只能是 LocalFile 或 Rtsp。");
    }
}

/// <summary>多边形区域。Polygon 为原始视频像素坐标，至少 3 个顶点。</summary>
public sealed class AreaConfig
{
    public string AreaId { get; set; } = "";
    public string CameraId { get; set; } = "";
    public string AreaName { get; set; } = "";
    public List<PixelPoint> Polygon { get; set; } = new();
    public string Color { get; set; } = "#2E86C1";
    public bool IsEnabled { get; set; } = true;
    public int ConfigVersion { get; set; } = 1;
    public string UpdatedAt { get; set; } = "";

    public bool Contains(PixelPoint point) => GeometryHelper.IsPointInPolygon(Polygon, point);

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(AreaId)) throw new ArgumentException("区域编号不能为空。");
        if (string.IsNullOrWhiteSpace(CameraId)) throw new ArgumentException("区域所属摄像头不能为空。");
        if (string.IsNullOrWhiteSpace(AreaName)) throw new ArgumentException("区域名称不能为空。");
        if (Polygon is null || Polygon.Count < 3) throw new ArgumentException("区域多边形至少需要 3 个顶点。");
        foreach (PixelPoint point in Polygon)
        {
            if (!float.IsFinite(point.X) || !float.IsFinite(point.Y))
                throw new ArgumentException("区域顶点坐标无效。");
        }
        if (GeometryHelper.PolygonArea(Polygon) < 1) throw new ArgumentException("区域面积太小，请重新绘制。");
    }
}

/// <summary>
/// 出入口配置。
/// 单线模式只使用 InnerLine；双线模式同时使用 InnerLine（内侧线）与 OuterLine（外侧线）。
/// 单线默认以有向线 A→B 的左侧为进入侧（内侧）；IsDirectionReversed 为 true 时交换进入/离开。
/// 双线以“远离另一条线的一侧”为内侧：默认从内线到外线依次穿越为离开、从外线到内线为进入；
/// IsDirectionReversed 为 true 时只交换进入/离开的业务含义，不改变几何内外侧。
/// </summary>
public sealed class DoorConfig
{
    public string DoorId { get; set; } = "";
    public string CameraId { get; set; } = "";
    public string DoorName { get; set; } = "";
    public string? InsideAreaId { get; set; }
    public string? OutsideAreaId { get; set; }
    public CountMode CountMode { get; set; } = CountMode.DoubleLine;
    public List<PixelPoint> InnerLine { get; set; } = new();
    public List<PixelPoint> OuterLine { get; set; } = new();
    public bool IsDirectionReversed { get; set; }
    public int CrossingTimeoutMs { get; set; } = 5000;
    public bool IsEnabled { get; set; } = true;
    public int ConfigVersion { get; set; } = 1;
    public string UpdatedAt { get; set; } = "";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(DoorId)) throw new ArgumentException("出入口编号不能为空。");
        if (string.IsNullOrWhiteSpace(CameraId)) throw new ArgumentException("出入口所属摄像头不能为空。");
        if (string.IsNullOrWhiteSpace(DoorName)) throw new ArgumentException("出入口名称不能为空。");
        if (CrossingTimeoutMs <= 0) throw new ArgumentException("双线穿越超时时间必须大于 0 毫秒。");
        ValidateLine(InnerLine, "内侧计数线");

        if (CountMode == CountMode.DoubleLine)
        {
            ValidateLine(OuterLine, "外侧计数线");
            if (GeometryHelper.SegmentsIntersect(InnerLine[0], InnerLine[1], OuterLine[0], OuterLine[1]))
                throw new ArgumentException("内侧线与外侧线不能相交。");
            float inner_to_outer = GeometryHelper.SignedDistance(InnerLine[0], InnerLine[1],
                GeometryHelper.Midpoint(OuterLine[0], OuterLine[1]));
            float outer_to_inner = GeometryHelper.SignedDistance(OuterLine[0], OuterLine[1],
                GeometryHelper.Midpoint(InnerLine[0], InnerLine[1]));
            if (MathF.Abs(inner_to_outer) < 1f || MathF.Abs(outer_to_inner) < 1f)
                throw new ArgumentException("内外侧计数线距离太近或重合，无法判断进入方向。");
        }
    }

    private static void ValidateLine(List<PixelPoint> line, string name)
    {
        if (line is null || line.Count != 2) throw new ArgumentException(name + "必须由两个端点组成。");
        if (!float.IsFinite(line[0].X) || !float.IsFinite(line[0].Y)
            || !float.IsFinite(line[1].X) || !float.IsFinite(line[1].Y))
            throw new ArgumentException(name + "端点坐标无效。");
        if (PixelPoint.Distance(line[0], line[1]) < 1f) throw new ArgumentException(name + "两个端点不能重合。");
    }
}

/// <summary>可调参数。默认值为第一轮开发测试的参考值，需按现场视角标定。</summary>
public sealed class PersonTrackSettings
{
    public float DetectionConfidence { get; set; } = 0.35f;
    public double AnalysisFps { get; set; } = 15;
    public int TrailLength { get; set; } = 60;
    public float LineDebounceDistancePx { get; set; } = 8f;
    public float BoundaryResetDistancePx { get; set; } = 24f;
    public int AreaConfirmMs { get; set; } = 300;
    public int CrossingTimeoutMs { get; set; } = 5000;
    public int TrackLostTimeoutMs { get; set; } = 1000;
    public int TrajectorySaveIntervalMs { get; set; } = 200;
    public int VideoConnectTimeoutMs { get; set; } = 5000;
    public int ReconnectInitialDelayMs { get; set; } = 3000;

    public void Validate()
    {
        if (DetectionConfidence < 0f || DetectionConfidence > 1f)
            throw new ArgumentOutOfRangeException(nameof(DetectionConfidence), "检测置信度必须在 0 到 1 之间。");
        if (AnalysisFps <= 0 || AnalysisFps > 120)
            throw new ArgumentOutOfRangeException(nameof(AnalysisFps), "分析帧率必须在 0 到 120 之间。");
        if (TrailLength < 1) throw new ArgumentOutOfRangeException(nameof(TrailLength), "轨迹显示长度必须大于 0。");
        if (LineDebounceDistancePx <= 0)
            throw new ArgumentOutOfRangeException(nameof(LineDebounceDistancePx), "位置防抖距离必须大于 0。");
        if (BoundaryResetDistancePx <= LineDebounceDistancePx)
            throw new ArgumentOutOfRangeException(nameof(BoundaryResetDistancePx), "边界重置距离必须大于位置防抖距离。");
        if (AreaConfirmMs < 0) throw new ArgumentOutOfRangeException(nameof(AreaConfirmMs), "区域确认时间不能为负数。");
        if (CrossingTimeoutMs <= 0) throw new ArgumentOutOfRangeException(nameof(CrossingTimeoutMs), "穿越超时必须大于 0。");
        if (TrackLostTimeoutMs <= 0) throw new ArgumentOutOfRangeException(nameof(TrackLostTimeoutMs), "丢失容忍时间必须大于 0。");
        if (TrajectorySaveIntervalMs < 0) throw new ArgumentOutOfRangeException(nameof(TrajectorySaveIntervalMs), "轨迹保存间隔不能为负数。");
    }
}

