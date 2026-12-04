using OpenCvSharp;
using Vision.Core.Contracts;
using Vision.Core.Models;

namespace Vision.Algorithms;

public sealed class RecipeAlgorithm(string model_directory) : IInspectionAlgorithm, IDisposable
{
    private readonly BlobCountAlgorithm blob = new();
    private readonly YoloAlgorithm yolo = new(model_directory);

    public AnalysisOutput Inspect(
        ImageFrame image, InspectionRecipe recipe, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        recipe.Validate();
        return recipe.Algorithm switch
        {
            AlgorithmKind.BlobCount => blob.Inspect(image, recipe, token),
            AlgorithmKind.Circlip => InspectCirclip(image, recipe),
            AlgorithmKind.Yolo => yolo.Inspect(image, recipe, token),
            _ => throw new InvalidOperationException("不支持的检测算法。")
        };
    }

    private static AnalysisOutput InspectCirclip(ImageFrame frame, InspectionRecipe recipe)
    {
        using Mat image = ImageCodec.ToMat(frame);
        Rect? roi = null;
        if (recipe.RoiWidth > 0)
            roi = GetRoi(frame, recipe);
        Inspection found = CirclipInspection.Inspect(image, roi,
            recipe.MinimumHoleDistance, recipe.MaximumHoleDistance);
        if (found.Finding == Finding.ImageSize)
            throw new InvalidDataException(
                $"卡簧配方要求 {CirclipInspection.IMAGE_WIDTH}×{CirclipInspection.IMAGE_HEIGHT} 原图。");

        string reason = found.Finding switch
        {
            Finding.Correct => "OK",
            Finding.RingNotDetected => "RING_NOT_DETECTED",
            Finding.HolesUnclear => "HOLES_UNCLEAR",
            _ => "DISTANCE_OUT_OF_RANGE"
        };
        string message = found.Finding switch
        {
            Finding.RingNotDetected => "未检测到卡簧。",
            Finding.HolesUnclear => "未能可靠定位两个卡簧孔。",
            _ => $"两孔中心距 {found.Distance:F1} px，允许 {recipe.MinimumHoleDistance:g}～"
                + $"{recipe.MaximumHoleDistance:g} px。"
        };
        DrawCirclip(image, found, reason);
        return new AnalysisOutput
        {
            Verdict = found.IsOk ? QualityVerdict.OK : QualityVerdict.NG,
            ReasonCode = reason,
            Message = message,
            Distance = found.Distance,
            ActualCount = found.Holes?.Length ?? 0,
            ProcessedImage = ImageCodec.ToFrame(image, frame.Source)
        };
    }

    private static void DrawCirclip(Mat image, Inspection found, string reason)
    {
        Scalar color = found.IsOk ? Scalar.LimeGreen : Scalar.Red;
        const int STROKE = 5;
        if (found.Holes is { Length: 2 } holes)
        {
            Cv2.Line(image, (Point)holes[0].Center, (Point)holes[1].Center, color, STROKE);
            foreach (Hole hole in holes)
            {
                RotatedRect ellipse = new(hole.Center, hole.Size, hole.Angle);
                Cv2.Ellipse(image, ellipse, color, STROKE);
                Cv2.Circle(image, (Point)hole.Center, STROKE, color, -1);
            }
        }
        string text = found.Distance is null ? reason : $"{reason} {found.Distance:F1} px";
        Cv2.PutText(image, text, new Point(50, 100), HersheyFonts.HersheySimplex, 2, color, STROKE);
    }

    internal static Rect GetRoi(ImageFrame frame, InspectionRecipe recipe)
    {
        if (recipe.RoiWidth == 0)
            return new Rect(0, 0, frame.Width, frame.Height);
        if (recipe.RoiWidth > frame.Width - recipe.RoiX
            || recipe.RoiHeight > frame.Height - recipe.RoiY)
            throw new ArgumentException("配方 ROI 超出图像边界。");
        return new Rect(recipe.RoiX, recipe.RoiY, recipe.RoiWidth, recipe.RoiHeight);
    }

    public void Dispose() => yolo.Dispose();
}
