using System.Drawing.Imaging;
using OpenCvSharp;

namespace PersonTrack.Desktop.Controls;

/// <summary>将 OpenCV 视频帧直接转换到 WinForms 位图的像素缓冲区。</summary>
public static class VideoImageConverter
{
    public static Bitmap ToBitmap(Mat mat)
    {
        Bitmap bitmap = new(mat.Width, mat.Height, PixelFormat.Format32bppArgb);
        try
        {
            Rectangle bounds = new(0, 0, mat.Width, mat.Height);
            BitmapData data = bitmap.LockBits(bounds, ImageLockMode.WriteOnly, bitmap.PixelFormat);
            try
            {
                // Mat 仅在锁定期间借用像素地址，避免每帧分配整张图大小的托管数组。
                using Mat pixels = Mat.FromPixelData(mat.Height, mat.Width, MatType.CV_8UC4, data.Scan0, data.Stride);
                Cv2.CvtColor(mat, pixels, ColorConversionCodes.BGR2BGRA);
            }
            finally { bitmap.UnlockBits(data); }
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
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

