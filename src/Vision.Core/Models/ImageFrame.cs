namespace Vision.Core.Models;

/// <summary>自有 BGR24 像素。采集层必须复制 SDK 缓冲区；接收方只读，不共享 SDK 指针。</summary>
public sealed class ImageFrame
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }
    public string Source { get; }
    public DateTimeOffset CapturedAt { get; }

    public ImageFrame(int width, int height, byte[] pixels, string source)
    {
        if (width <= 0 || height <= 0 || pixels.Length != checked(width * height * 3))
            throw new ArgumentException("图像必须为连续排列的 BGR24 数据。");
        Width = width;
        Height = height;
        Pixels = pixels;
        Source = source;
        CapturedAt = DateTimeOffset.UtcNow;
    }
}
