namespace PersonTrack.Core.Models;

/// <summary>原始视频像素坐标中的点。X 向右、Y 向下，单位为像素。</summary>
public readonly record struct PixelPoint(float X, float Y)
{
    /// <summary>计算两点之间的直线距离（像素）。</summary>
    public static float Distance(PixelPoint first, PixelPoint second)
    {
        float delta_x = second.X - first.X;
        float delta_y = second.Y - first.Y;
        return MathF.Sqrt(delta_x * delta_x + delta_y * delta_y);
    }

    public override string ToString()
    {
        return "(" + X.ToString("0.#") + ", " + Y.ToString("0.#") + ")";
    }
}

/// <summary>YOLO 检测框，使用原始视频像素坐标。</summary>
public readonly record struct BoundingBox(float X, float Y, float Width, float Height)
{
    public float Left => X;
    public float Top => Y;
    public float Right => X + Width;
    public float Bottom => Y + Height;

    /// <summary>检测框底部中心点，近似作为人员在地面上的脚底位置。</summary>
    public PixelPoint FootPoint => new(X + Width / 2f, Y + Height);

    public bool IsValid => float.IsFinite(X) && float.IsFinite(Y)
        && float.IsFinite(Width) && float.IsFinite(Height) && Width > 0 && Height > 0;

    public static BoundingBox FromLtrb(float left, float top, float right, float bottom)
    {
        return new BoundingBox(left, top, right - left, bottom - top);
    }
}

