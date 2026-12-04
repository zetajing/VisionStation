using OpenCvSharp;
using Vision.Algorithms;
using Vision.Core.Models;

namespace Vision.Tests;

/// <summary>使用独立构造的图形，验证计数、面积筛选和原图坐标。</summary>
public sealed class AlgorithmTests
{
    [TestCase]
    public void CountsExternalContoursWithoutCountingHolesOrNoise()
    {
        using Mat image = new(200, 400, MatType.CV_8UC3, Scalar.White);
        foreach (int x in new[] { 70, 200, 330 })
        {
            Cv2.Circle(image, new Point(x, 100), 30, Scalar.Black, -1);
            Cv2.Circle(image, new Point(x, 100), 10, Scalar.White, -1);
        }
        Cv2.Circle(image, new Point(20, 20), 2, Scalar.Black, -1);
        AnalysisOutput result = new BlobCountAlgorithm().Inspect(ImageCodec.ToFrame(image, "test"), new InspectionRecipe(), CancellationToken.None);
        Check.Equal(3, result.ActualCount);
        Check.Equal(400, result.ProcessedImage!.Width);
        Check.Equal(200, result.ProcessedImage.Height);
    }

    [TestCase]
    public void RoiReturnsCoordinatesRelativeToOriginalImage()
    {
        using Mat image = new(240, 400, MatType.CV_8UC3, Scalar.White);
        Cv2.Rectangle(image, new Rect(160, 100, 40, 30), Scalar.Black, -1);
        InspectionRecipe recipe = new() { RoiX = 120, RoiY = 80, RoiWidth = 150, RoiHeight = 100, MorphologySize = 0 };
        AnalysisOutput output = new BlobCountAlgorithm().Inspect(ImageCodec.ToFrame(image, "test"), recipe, CancellationToken.None);
        DetectedRegion region = Check.Single(output.Regions);
        Check.Equal(160, region.X);
        Check.Equal(100, region.Y);
        Check.Equal(40, region.Width);
        Check.Equal(30, region.Height);
    }

    [TestCase]
    public void RejectsOutOfBoundsRoiInsteadOfClippingSilently()
    {
        using Mat image = new(50, 50, MatType.CV_8UC3, Scalar.White);
        InspectionRecipe recipe = new() { RoiX = 40, RoiY = 0, RoiWidth = 20, RoiHeight = 20 };
        Check.Throws<ArgumentException>(() => new BlobCountAlgorithm().Inspect(ImageCodec.ToFrame(image, "test"), recipe, CancellationToken.None));
    }

    [TestCase]
    public void RecipeRejectsInvalidParametersAndUnsafeIdentifier()
    {
        Check.Throws<ArgumentException>(() => new InspectionRecipe { MorphologySize = 4 }.Validate());
        Check.Throws<ArgumentException>(() => new InspectionRecipe { MinimumArea = double.NaN }.Validate());
        Check.Throws<ArgumentException>(() => new InspectionRecipe { RoiWidth = 10, RoiHeight = 0 }.Validate());
        Check.Throws<ArgumentException>(() => new InspectionRecipe { Id = "../outside" }.Validate());
    }
}
