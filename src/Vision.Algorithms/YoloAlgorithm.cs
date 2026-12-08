using OpenCvSharp;
using OpenCvSharp.Dnn;
using Vision.Core.Models;

namespace Vision.Algorithms;

internal sealed class YoloAlgorithm(string model_directory) : IDisposable
{
    private const int BOX_CHANNELS = 4;
    private const float IOU_THRESHOLD = 0.45f;
    private const double NORMALIZE = 1d / 255;
    private readonly object model_lock = new();
    private string loaded_path = "";
    private Net? net;

    private sealed record Detection(int ClassId, float Confidence, Rect Bounds);
    private sealed record Letterbox(double Scale, int Left, int Top, Rect Roi);

    public AnalysisOutput Inspect(
        ImageFrame frame, InspectionRecipe recipe, CancellationToken token)
    {
        string[] classes = recipe.ReadModelClasses();
        using Mat image = ImageCodec.ToMat(frame);
        Rect roi = RecipeAlgorithm.GetRoi(frame, recipe);
        using Mat region = new(image, roi);
        using Mat input = CreateInput(region, roi, recipe, out Letterbox placement);
        using Mat output = Predict(input, Path.Combine(model_directory, recipe.ModelFile), token);
        float threshold = recipe.ModelConfidence;
        List<Detection> detections = Decode(output, placement, classes, threshold, token,
            out float highest_score);
        return Annotate(image, frame.Source, detections, classes, threshold, highest_score);
    }

    private static Mat CreateInput(Mat region, Rect roi, InspectionRecipe recipe,
        out Letterbox placement)
    {
        double scale = Math.Min((double)recipe.ModelWidth / roi.Width,
            (double)recipe.ModelHeight / roi.Height);
        int width = Math.Max(1, (int)Math.Round(roi.Width * scale));
        int height = Math.Max(1, (int)Math.Round(roi.Height * scale));
        int left = (recipe.ModelWidth - width) / 2;
        int top = (recipe.ModelHeight - height) / 2;
        placement = new Letterbox(scale, left, top, roi);
        using Mat padded = new(recipe.ModelHeight, recipe.ModelWidth, MatType.CV_8UC3,
            Scalar.All(114));
        using Mat destination = new(padded, new Rect(left, top, width, height));
        Cv2.Resize(region, destination, destination.Size());
        // YOLOv8 使用 RGB、0～1，补边后按原图比例还原坐标。
        return CvDnn.BlobFromImage(padded, NORMALIZE, padded.Size(), swapRB: true);
    }

    private Mat Predict(Mat input, string path, CancellationToken token)
    {
        lock (model_lock)
        {
            token.ThrowIfCancellationRequested();
            if (net is null || loaded_path != path)
            {
                if (!File.Exists(path))
                    throw new FileNotFoundException("YOLO 模型文件不存在。", path);
                Net replacement = CvDnn.ReadNetFromOnnx(File.ReadAllBytes(path))
                    ?? throw new InvalidDataException("无法加载 YOLO ONNX 网络。");
                net?.Dispose();
                net = replacement;
                loaded_path = path;
            }
            net.SetInput(input);
            using Mat result = net.Forward();
            // Forward 可能持有网络内部缓冲区，并发预览要拿到独立结果。
            return result.Clone();
        }
    }

    private static List<Detection> Decode(Mat output, Letterbox placement, string[] classes,
        float threshold, CancellationToken token, out float highest_score)
    {
        int class_count = classes.Length;
        if (output.Dims != 3 || output.Size(0) != 1 || output.Type() != MatType.CV_32FC1
            || output.Size(1) != BOX_CHANNELS + class_count || output.Size(2) < 1)
            throw new InvalidDataException("要求 YOLOv8 Detect 原始输出 [1,4+类别数,N]。");
        List<Detection> detections = new();
        highest_score = 0;
        for (int i = 0; i < output.Size(2); i++)
        {
            token.ThrowIfCancellationRequested();
            int best_class = 0;
            float best_score = 0;
            for (int j = 0; j < class_count; j++)
            {
                float score = output.At<float>(0, BOX_CHANNELS + j, i);
                if (!float.IsFinite(score) || score < 0 || score > 1)
                    throw new InvalidDataException("YOLO 类别置信度超出 0～1。");
                if (score > best_score)
                {
                    best_score = score;
                    best_class = j;
                }
            }
            if (classes[best_class] != "IGNORE")
                highest_score = Math.Max(highest_score, best_score);
            if (best_score < threshold)
                continue;
            Rect box = ReadBox(output, i, placement);
            if (box.Width > 0 && box.Height > 0)
                detections.Add(new Detection(best_class, best_score, box));
        }
        return detections;
    }

    private static Rect ReadBox(Mat output, int index, Letterbox placement)
    {
        float center_x = output.At<float>(0, 0, index);
        float center_y = output.At<float>(0, 1, index);
        float width = output.At<float>(0, 2, index);
        float height = output.At<float>(0, 3, index);
        if (!float.IsFinite(center_x) || !float.IsFinite(center_y)
            || !float.IsFinite(width) || !float.IsFinite(height))
            throw new InvalidDataException("YOLO 输出框坐标无效。");
        Rect roi = placement.Roi;
        int left = MapCoordinate(center_x - width / 2d, placement.Left, placement.Scale, roi.Width);
        int right = MapCoordinate(
            center_x + width / 2d, placement.Left, placement.Scale, roi.Width);
        int top = MapCoordinate(center_y - height / 2d, placement.Top, placement.Scale, roi.Height);
        int bottom = MapCoordinate(
            center_y + height / 2d, placement.Top, placement.Scale, roi.Height);
        return new Rect(left + roi.X, top + roi.Y, right - left, bottom - top);
    }

    private static int MapCoordinate(double value, int padding, double scale, int limit)
    {
        return (int)Math.Round(Math.Clamp((value - padding) / scale, 0, limit));
    }

    private static AnalysisOutput Annotate(Mat image, string source, List<Detection> detections,
        string[] classes, float confidence, float highest_score)
    {
        List<DetectedRegion> regions = new();
        bool has_ok = false;
        bool has_ng = false;
        foreach (IGrouping<int, Detection> group in detections.GroupBy(item => item.ClassId))
        {
            string label = classes[group.Key];
            if (label == "IGNORE")
                continue;
            Detection[] items = group.ToArray();
            CvDnn.NMSBoxes(items.Select(item => item.Bounds), items.Select(item => item.Confidence),
                MathF.BitDecrement(confidence), IOU_THRESHOLD, out int[] kept);
            foreach (int index in kept)
            {
                Detection item = items[index];
                bool is_ok = label == "OK";
                has_ok |= is_ok;
                has_ng |= !is_ok;
                regions.Add(DrawDetection(image, item, label, is_ok));
            }
        }
        bool passed = has_ok && !has_ng;
        string no_target = $"YOLO 未检出目标（最高候选 {highest_score:F3}，阈值 {confidence:F2}）。";
        return new AnalysisOutput
        {
            Verdict = passed ? QualityVerdict.OK : QualityVerdict.NG,
            ReasonCode = has_ng ? "YOLO_DEFECT" : passed ? "OK" : "YOLO_NO_TARGET",
            Message = has_ng ? "YOLO 检出 NG 类别。" : passed ? "YOLO 检出 OK 类别。" : no_target,
            ActualCount = regions.Count,
            Regions = regions,
            ProcessedImage = ImageCodec.ToFrame(image, source)
        };
    }

    private static DetectedRegion DrawDetection(Mat image, Detection item, string label, bool is_ok)
    {
        Rect box = item.Bounds;
        Scalar color = is_ok ? Scalar.LimeGreen : Scalar.Red;
        Cv2.Rectangle(image, box, color, 3);
        Point origin = new(box.X, Math.Clamp(box.Y, 0, image.Height - 1));
        Cv2.PutText(image, $"{label} #{item.ClassId} {item.Confidence:P0}", origin,
            HersheyFonts.HersheySimplex, 0.8, color, 2);
        return new DetectedRegion
        {
            X = box.X,
            Y = box.Y,
            Width = box.Width,
            Height = box.Height,
            Area = box.Width * box.Height
        };
    }

    public void Dispose()
    {
        lock (model_lock)
        {
            net?.Dispose();
            net = null;
        }
    }
}
