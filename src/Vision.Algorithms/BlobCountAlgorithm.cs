using OpenCvSharp;
using Vision.Core.Contracts;
using Vision.Core.Models;

namespace Vision.Algorithms;

/// <summary>首个可运行工具：阈值分割、开运算、外轮廓面积筛选、数量判定。</summary>
public sealed class BlobCountAlgorithm : IInspectionAlgorithm
{
    public AnalysisOutput Inspect(ImageFrame image, InspectionRecipe recipe, CancellationToken cancellationToken)
    {
        recipe.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        Rect roi = GetRoi(image, recipe);
        using Mat source = ImageCodec.ToMat(image);
        using Mat cropped = new(source, roi);
        using Mat gray = new();
        using Mat binary = new();
        Cv2.CvtColor(cropped, gray, ColorConversionCodes.BGR2GRAY);
        ThresholdTypes thresholdType = recipe.DarkObjects ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary;
        Cv2.Threshold(gray, binary, recipe.Threshold, 255, thresholdType);
        if (recipe.MorphologySize > 1)
        {
            using Mat kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size(recipe.MorphologySize, recipe.MorphologySize));
            Cv2.MorphologyEx(binary, binary, MorphTypes.Open, kernel);
        }

        cancellationToken.ThrowIfCancellationRequested();
        Cv2.FindContours(binary, out Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
        AnalysisOutput output = new();
        foreach (Point[] contour in contours)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // 使用外轮廓面积，不把垫片内孔重复计数；此值不是材料净面积。
            double area = Cv2.ContourArea(contour);
            if (area < recipe.MinimumArea || area > recipe.MaximumArea)
                continue;
            Rect bounds = Cv2.BoundingRect(contour);
            output.Regions.Add(new DetectedRegion
            {
                X = bounds.X + roi.X,
                Y = bounds.Y + roi.Y,
                Width = bounds.Width,
                Height = bounds.Height,
                Area = area
            });
        }
        output.Regions = output.Regions.OrderBy(region => region.X).ThenBy(region => region.Y).ToList();
        output.ActualCount = output.Regions.Count;

        // 中间图保持原图尺寸，界面上的 ROI 和结果始终使用同一套坐标。
        using Mat fullBinary = new(image.Height, image.Width, MatType.CV_8UC3, Scalar.Black);
        using Mat coloredBinary = new();
        using Mat target = new(fullBinary, roi);
        Cv2.CvtColor(binary, coloredBinary, ColorConversionCodes.GRAY2BGR);
        coloredBinary.CopyTo(target);
        output.ProcessedImage = ImageCodec.ToFrame(fullBinary, "阈值分割结果");
        return output;
    }

    private static Rect GetRoi(ImageFrame image, InspectionRecipe recipe)
    {
        if (recipe.RoiWidth == 0 && recipe.RoiHeight == 0)
            return new Rect(0, 0, image.Width, image.Height);
        if ((long)recipe.RoiX + recipe.RoiWidth > image.Width || (long)recipe.RoiY + recipe.RoiHeight > image.Height)
            throw new ArgumentException("ROI 超出当前图像，已拒绝检测；请重新设置检测区域。");
        return new Rect(recipe.RoiX, recipe.RoiY, recipe.RoiWidth, recipe.RoiHeight);
    }
}
