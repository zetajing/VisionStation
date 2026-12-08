using OpenCvSharp;
using Vision.Algorithms;
using Vision.Core.Models;

namespace Vision.Tests;

public sealed class ProductionAlgorithmTests
{
    [TestCase(SampleDirectory = true)]
    public void CirclipPassesTheProvidedProductionSamples()
    {
        string directory = Environment.GetEnvironmentVariable("VISION_TEST_CIRCLIP_DIR")!;
        string[] files = Directory.GetFiles(directory, "*.jpg");
        Check.True(files.Length > 0);
        using RecipeAlgorithm algorithm = new(directory);
        InspectionRecipe recipe = new() { Algorithm = AlgorithmKind.Circlip };
        foreach (string file in files)
        {
            AnalysisOutput output = algorithm.Inspect(ImageCodec.Load(file), recipe, CancellationToken.None);
            if (output.Verdict != QualityVerdict.OK)
                throw new InvalidDataException($"{Path.GetFileName(file)}：{output.Message}");
        }
        Console.WriteLine($"真实卡簧正装样图通过 {files.Length} 张。");
    }

    [TestCase]
    public void CirclipUsesInclusiveLimitsAndReportsNgReasons()
    {
        Check.True(CirclipInspection.IsWithinDistance(220, 220, 260));
        Check.True(CirclipInspection.IsWithinDistance(260, 220, 260));
        Check.True(!CirclipInspection.IsWithinDistance(219.99, 220, 260));
        Check.True(!CirclipInspection.IsWithinDistance(260.01, 220, 260));
        using Mat image = new(2048, 3072, MatType.CV_8UC3, Scalar.White);
        Check.Equal(Finding.RingNotDetected, CirclipInspection.Inspect(image).Finding);
        DrawCirclip(image, 240, both_holes: false);
        Check.Equal(Finding.HolesUnclear, CirclipInspection.Inspect(image).Finding);
        DrawCirclip(image, 188, both_holes: true);
        Check.Equal(Finding.DistanceOutOfRange, CirclipInspection.Inspect(image).Finding);
        DrawCirclip(image, 300, both_holes: true);
        Check.Equal(Finding.DistanceOutOfRange, CirclipInspection.Inspect(image).Finding);
        DrawCirclip(image, 240, both_holes: true);
        Check.Equal(Finding.Correct, CirclipInspection.Inspect(image).Finding);
    }

    [TestCase]
    public void YoloPredictsBothClassesAndHandlesEmptyOrInvalidModel()
    {
        using TempDirectory temp = TempDirectory.Create();
        string directory = temp.Path;
        try
        {
            // 这个微型卷积模型只测试图像预处理和推理接口。红色为 OK，蓝色为 NG。
            File.WriteAllBytes(Path.Combine(directory, "fixture.onnx"), Convert.FromBase64String(
                "CAg6hgMKJAoGcGl4ZWxzEgdhdmVyYWdlIhFHbG9iYWxBdmVyYWdlUG9vbAo6CgdhdmVyYWdlCgd3ZWln"
                + "aHRzCgRiaWFzEgNib3giBENvbnYqFQoMa2VybmVsX3NoYXBlQAFAAaABBwogCgNib3gKBXNoYXBlEglk"
                + "ZXRlY3Rpb24iB1Jlc2hhcGUSEVZpc2lvbllvbG9GaXh0dXJlKl0IBggDCAEIARABQgd3ZWlnaHRzSkg"
                + "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAIA/AAAAAAAAAAAA"
                + "AAAAAAAAAAAAgD8qJAgGEAFCBGJpYXNKGAAAgEEAAIBBAACAQQAAgEEAAAAAAAAAAColCAMQB0IFc2hh"
                + "cGVKGAEAAAAAAAAABgAAAAAAAAABAAAAAAAAAFogCgZwaXhlbHMSFgoUCAESEAoCCAEKAggDCgIIIAoC"
                + "CCBiHwoJZGV0ZWN0aW9uEhIKEAgBEgwKAggBCgIIBgoCCAFCAhAN"));
            using RecipeAlgorithm algorithm = new(directory);
            InspectionRecipe recipe = new()
            {
                Algorithm = AlgorithmKind.Yolo,
                ModelFile = "fixture.onnx",
                ModelWidth = 32,
                ModelHeight = 32,
                RoiX = 8,
                RoiY = 8,
                RoiWidth = 32,
                RoiHeight = 32
            };
            AnalysisOutput ok = Predict(algorithm, recipe, Scalar.Red);
            Check.Equal(QualityVerdict.OK, ok.Verdict);
            Check.Equal(16, Check.Single(ok.Regions).X);
            Check.Equal("YOLO_DEFECT", Predict(algorithm, recipe, Scalar.Blue).ReasonCode);
            Check.Equal("YOLO_NO_TARGET", Predict(algorithm, recipe, Scalar.Black).ReasonCode);
            recipe.ModelClasses = "OK,NG,IGNORE";
            Check.Throws<InvalidDataException>(() => Predict(algorithm, recipe, Scalar.Red));
            recipe.ModelFile = "missing.onnx";
            Check.Throws<FileNotFoundException>(() => Predict(algorithm, recipe, Scalar.Red));
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    private static AnalysisOutput Predict(RecipeAlgorithm algorithm, InspectionRecipe recipe, Scalar color)
    {
        using Mat image = new(48, 48, MatType.CV_8UC3, color);
        return algorithm.Inspect(ImageCodec.ToFrame(image, "ONNX test"), recipe, CancellationToken.None);
    }

    private static void DrawCirclip(Mat image, double distance, bool both_holes)
    {
        const int EYE_OFFSET = 232;
        const int ARC_RADIUS = 256;
        const int EYE_RADIUS = 54;
        const int HOLE_RADIUS = 34;
        const double MID_ANGLE = -45;
        image.SetTo(Scalar.White);
        Point center = new(1767, 931);
        double spread = Math.Asin(distance / (2 * EYE_OFFSET)) * 180 / Math.PI;
        double start = MID_ANGLE + spread;
        double end = MID_ANGLE - spread + 360;
        Cv2.Ellipse(image, center, new Size(ARC_RADIUS, ARC_RADIUS), 0, start, end,
            Scalar.All(44), 48, LineTypes.AntiAlias);
        double[] angles = both_holes ? [MID_ANGLE - spread, start] : [MID_ANGLE - spread];
        foreach (double degrees in angles)
        {
            double radians = degrees * Math.PI / 180;
            Point eye = new(center.X + EYE_OFFSET * Math.Cos(radians),
                center.Y + EYE_OFFSET * Math.Sin(radians));
            Cv2.Circle(image, eye, EYE_RADIUS, Scalar.Black, -1, LineTypes.AntiAlias);
            Cv2.Circle(image, eye, HOLE_RADIUS, Scalar.White, -1, LineTypes.AntiAlias);
        }
    }
}
