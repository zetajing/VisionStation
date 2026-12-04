using OpenCvSharp;
using Vision.Algorithms;
using Vision.Infrastructure.Storage;

namespace Vision.Infrastructure.Samples;

/// <summary>生成可重复的合成图片，首次运行不需要相机或用户提供样本。</summary>
public static class SampleImageGenerator
{
    public static void EnsureCreated(AppPaths paths)
    {
        Create(Path.Combine(paths.Samples, "01_OK_3-parts.png"), 3);
        Create(Path.Combine(paths.Samples, "02_NG_2-parts.png"), 2);
        Create(Path.Combine(paths.Samples, "03_NG_empty.png"), 0);
    }

    private static void Create(string path, int count)
    {
        if (File.Exists(path)) return;
        using Mat image = new(680, 1000, MatType.CV_8UC3, new Scalar(238, 241, 245));
        for (int i = 0; i < count; i++)
        {
            Point center = new(210 + i * 290, 340);
            Cv2.Circle(image, center, 83, new Scalar(43, 48, 56), -1);
            Cv2.Circle(image, center, 34, new Scalar(238, 241, 245), -1);
        }
        // 小噪点应由面积筛选剔除，用于演示中间处理结果。
        Cv2.Circle(image, new Point(95, 110), 3, Scalar.Black, -1);
        Cv2.Circle(image, new Point(890, 570), 4, Scalar.Black, -1);
        ImageCodec.SavePng(ImageCodec.ToFrame(image, "合成样本"), path);
    }
}
