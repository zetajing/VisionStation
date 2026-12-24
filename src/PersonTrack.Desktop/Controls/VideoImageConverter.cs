using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using OpenCvSharp;

namespace PersonTrack.Desktop.Controls;

/// <summary>OpenCV Mat 与 WinForms Bitmap 的转换。BGR24 → BGRA32 后逐行复制到 Bitmap。</summary>
public static class VideoImageConverter
{
    public static Bitmap ToBitmap(Mat mat)
    {
        using Mat bgra = new();
        Cv2.CvtColor(mat, bgra, ColorConversionCodes.BGR2BGRA);
        int width = bgra.Width;
        int height = bgra.Height;
        byte[] pixels = new byte[width * height * 4];
        Marshal.Copy(bgra.Data, pixels, 0, pixels.Length);
        Bitmap bitmap = new(width, height, PixelFormat.Format32bppArgb);
        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < height; y++)
                Marshal.Copy(pixels, y * width * 4, IntPtr.Add(data.Scan0, y * data.Stride), width * 4);
        }
        finally { bitmap.UnlockBits(data); }
        return bitmap;
    }

    /// <summary>读取视频第一帧作为区域绘制的参考画面。</summary>
    public static Bitmap? LoadFirstFrame(string path)
    {
        using VideoCapture capture = new(path);
        if (!capture.IsOpened()) return null;
        using Mat mat = new();
        if (!capture.Read(mat) || mat.Empty()) return null;
        return ToBitmap(mat);
    }
}

