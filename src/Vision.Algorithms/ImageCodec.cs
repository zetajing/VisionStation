using System.Runtime.InteropServices;
using OpenCvSharp;
using Vision.Core.Models;

namespace Vision.Algorithms;

/// <summary>集中转换自有像素和 OpenCV Mat；支持中文文件路径。</summary>
public static class ImageCodec
{
    public static ImageFrame Load(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("图像文件不存在。", path);
        byte[] bytes = File.ReadAllBytes(path);
        using Mat image = Cv2.ImDecode(bytes, ImreadModes.Color);
        if (image.Empty())
            throw new InvalidDataException("文件不是有效图像，或图像格式不受支持。");
        return ToFrame(image, Path.GetFullPath(path));
    }

    public static Mat ToMat(ImageFrame image)
    {
        Mat mat = new(image.Height, image.Width, MatType.CV_8UC3);
        Marshal.Copy(image.Pixels, 0, mat.Data, image.Pixels.Length);
        return mat;
    }

    public static ImageFrame ToFrame(Mat image, string source)
    {
        if (image.Empty() || image.Type() != MatType.CV_8UC3)
            throw new ArgumentException("只接受非空的 BGR24 图像。");
        // Clone 生成连续的自有内存，ROI 的行跨度不会泄漏到 Core 层。
        using Mat continuous = image.Clone();
        byte[] pixels = new byte[checked(continuous.Width * continuous.Height * 3)];
        Marshal.Copy(continuous.Data, pixels, 0, pixels.Length);
        return new ImageFrame(continuous.Width, continuous.Height, pixels, source);
    }

    public static void SavePng(ImageFrame image, string path)
    {
        using Mat mat = ToMat(image);
        Cv2.ImEncode(".png", mat, out byte[] encoded);
        File.WriteAllBytes(path, encoded);
    }
}
