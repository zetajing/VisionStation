using PersonTrack.Core.Models;

namespace PersonTrack.Core.Geometry;

/// <summary>区域与计数线共用的平面几何计算。坐标单位为视频像素。</summary>
public static class GeometryHelper
{
    private const float EPSILON = 1e-4f;

    /// <summary>
    /// 点到有向直线的带符号垂直距离。叉积为正表示点在 A→B 方向的有向线左侧（数学坐标），
    /// 在屏幕坐标（Y 向下）中为正的一侧。距离单位为像素。
    /// </summary>
    public static float SignedDistance(PixelPoint lineStart, PixelPoint lineEnd, PixelPoint point)
    {
        float delta_x = lineEnd.X - lineStart.X;
        float delta_y = lineEnd.Y - lineStart.Y;
        float length = MathF.Sqrt(delta_x * delta_x + delta_y * delta_y);
        if (length < EPSILON) throw new ArgumentException("线段两个端点不能重合。");
        return (delta_x * (point.Y - lineStart.Y) - delta_y * (point.X - lineStart.X)) / length;
    }

    /// <summary>
    /// 求两条线段的交点。lineParameter 是交点在线段 a→b 上的比例，
    /// motionParameter 是交点在运动线段 p0→p1 上的比例，用于确定同一帧穿过两条线时的先后顺序。
    /// </summary>
    public static bool TryIntersectSegments(PixelPoint a, PixelPoint b, PixelPoint p0, PixelPoint p1,
        out PixelPoint point, out float lineParameter, out float motionParameter)
    {
        point = default;
        lineParameter = 0;
        motionParameter = 0;

        float delta_x = b.X - a.X;
        float delta_y = b.Y - a.Y;
        float move_x = p1.X - p0.X;
        float move_y = p1.Y - p0.Y;
        float denominator = delta_x * move_y - delta_y * move_x;
        if (MathF.Abs(denominator) < 1e-6f) return false;

        float start_x = p0.X - a.X;
        float start_y = p0.Y - a.Y;
        float line_parameter = (start_x * move_y - start_y * move_x) / denominator;
        float motion_parameter = (start_x * delta_y - start_y * delta_x) / denominator;
        if (line_parameter < -EPSILON || line_parameter > 1f + EPSILON) return false;
        if (motion_parameter < -EPSILON || motion_parameter > 1f + EPSILON) return false;

        lineParameter = Math.Clamp(line_parameter, 0f, 1f);
        motionParameter = Math.Clamp(motion_parameter, 0f, 1f);
        point = new PixelPoint(a.X + delta_x * lineParameter, a.Y + delta_y * lineParameter);
        return true;
    }

    public static bool SegmentsIntersect(PixelPoint a, PixelPoint b, PixelPoint p0, PixelPoint p1)
    {
        return TryIntersectSegments(a, b, p0, p1, out _, out _, out _);
    }

    /// <summary>射线法判断点是否在多边形内，边界上的点按区域内处理。</summary>
    public static bool IsPointInPolygon(IReadOnlyList<PixelPoint> polygon, PixelPoint point)
    {
        if (polygon.Count < 3) return false;
        if (IsPointOnPolygonBoundary(polygon, point, 0.5f)) return true;

        bool is_inside = false;
        int previous = polygon.Count - 1;
        for (int index = 0; index < polygon.Count; index++)
        {
            PixelPoint current = polygon[index];
            PixelPoint last = polygon[previous];
            bool crosses = (current.Y > point.Y) != (last.Y > point.Y);
            if (crosses)
            {
                float x = current.X + (point.Y - current.Y) * (last.X - current.X) / (last.Y - current.Y);
                if (point.X < x) is_inside = !is_inside;
            }
            previous = index;
        }
        return is_inside;
    }

    public static bool IsPointOnPolygonBoundary(IReadOnlyList<PixelPoint> polygon, PixelPoint point, float tolerance)
    {
        for (int index = 0; index < polygon.Count; index++)
        {
            PixelPoint a = polygon[index];
            PixelPoint b = polygon[(index + 1) % polygon.Count];
            if (DistanceToSegment(a, b, point) <= tolerance) return true;
        }
        return false;
    }

    public static float DistanceToSegment(PixelPoint a, PixelPoint b, PixelPoint point)
    {
        float delta_x = b.X - a.X;
        float delta_y = b.Y - a.Y;
        float length_squared = delta_x * delta_x + delta_y * delta_y;
        if (length_squared < 1e-8f) return PixelPoint.Distance(a, point);

        float t = ((point.X - a.X) * delta_x + (point.Y - a.Y) * delta_y) / length_squared;
        t = Math.Clamp(t, 0f, 1f);
        PixelPoint projection = new(a.X + delta_x * t, a.Y + delta_y * t);
        return PixelPoint.Distance(projection, point);
    }

    public static float DistanceToPolygonBoundary(IReadOnlyList<PixelPoint> polygon, PixelPoint point)
    {
        float nearest = float.MaxValue;
        for (int index = 0; index < polygon.Count; index++)
        {
            float distance = DistanceToSegment(polygon[index], polygon[(index + 1) % polygon.Count], point);
            nearest = MathF.Min(nearest, distance);
        }
        return nearest;
    }

    /// <summary>鞋带公式计算多边形面积，单位 px²。</summary>
    public static double PolygonArea(IReadOnlyList<PixelPoint> polygon)
    {
        double sum = 0;
        for (int index = 0; index < polygon.Count; index++)
        {
            PixelPoint a = polygon[index];
            PixelPoint b = polygon[(index + 1) % polygon.Count];
            sum += (double)a.X * b.Y - (double)b.X * a.Y;
        }
        return Math.Abs(sum) / 2.0;
    }

    public static PixelPoint Midpoint(PixelPoint a, PixelPoint b)
    {
        return new PixelPoint((a.X + b.X) / 2f, (a.Y + b.Y) / 2f);
    }

    public static PixelPoint Centroid(IReadOnlyList<PixelPoint> polygon)
    {
        if (polygon.Count == 0) return default;
        double sum_x = 0;
        double sum_y = 0;
        foreach (PixelPoint point in polygon)
        {
            sum_x += point.X;
            sum_y += point.Y;
        }
        return new PixelPoint((float)(sum_x / polygon.Count), (float)(sum_y / polygon.Count));
    }
}

