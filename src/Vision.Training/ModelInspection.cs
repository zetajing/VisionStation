using System.Text.Json;
using System.Text.Json.Serialization;
using OpenCvSharp;
using Vision.Algorithms;
using Vision.Core.Models;

namespace Vision.Training;

internal sealed record ModelInfo(string Path, int Width, int Height, string[] Classes);
internal sealed record VerifyItem(string Name, string Verdict, string Reason, string Message);
internal sealed record VerifySummary(int Total, int Ok, int Ng, int Errors, string OutputDirectory);

/// <summary>读取训练导出的 best.json，并把类别名转成工位使用的 OK/NG 映射。</summary>
internal static class ModelMetadata
{
    private const string MAPPING_OK = "OK";
    private const string MAPPING_NG = "NG";
    private const string MAPPING_IGNORE = "IGNORE";
    private const int MIN_SIZE = 32;
    private const int MAX_SIZE = 2048;
    private static readonly string[] NG_HINTS = ["ng", "不合格", "缺陷", "不良", "bad", "fail"];
    private static readonly string[] OK_HINTS = ["ok", "合格", "good", "pass"];
    private static readonly JsonSerializerOptions JSON = new() { PropertyNameCaseInsensitive = true };

    public static ModelInfo Load(string model_path)
    {
        if (!File.Exists(model_path))
            throw new FileNotFoundException("模型文件不存在。", model_path);
        string metadata_path = Path.ChangeExtension(model_path, ".json");
        if (!File.Exists(metadata_path))
            throw new FileNotFoundException("模型目录缺少同名 best.json，无法读取输入尺寸和类别。",
                metadata_path);
        ModelDocument document = JsonSerializer.Deserialize<ModelDocument>(
            File.ReadAllBytes(metadata_path), JSON)
            ?? throw new InvalidDataException("模型元数据文件为空。");
        return CreateInfo(model_path, document);
    }

    private static ModelInfo CreateInfo(string model_path, ModelDocument document)
    {
        if (document.ImageSize is < MIN_SIZE or > MAX_SIZE || document.ImageSize % MIN_SIZE != 0)
            throw new InvalidDataException("模型元数据中的输入尺寸无效。");
        string[] classes = document.ReadClasses();
        if (classes.Length == 0)
            throw new InvalidDataException("模型元数据没有类别。");
        return new ModelInfo(model_path, document.ImageSize, document.ImageSize, classes);
    }

    public static string[] InferMapping(string[] classes)
    {
        string[] mapping = classes.Select(Infer).ToArray();
        if (!mapping.Contains(MAPPING_OK) && mapping.Length > 0)
            mapping[0] = MAPPING_OK;
        return mapping;
    }

    private static string Infer(string name)
    {
        // 先查 NG："不合格" 同时包含 "合格"，顺序反了会误判为 OK。
        string text = name.ToLowerInvariant();
        if (NG_HINTS.Any(hint => text.Contains(hint))) return MAPPING_NG;
        if (OK_HINTS.Any(hint => text.Contains(hint))) return MAPPING_OK;
        return MAPPING_IGNORE;
    }

    private sealed class ModelDocument
    {
        [JsonPropertyName("image_size")]
        public int ImageSize { get; set; }

        [JsonPropertyName("classes")]
        public Dictionary<string, string>? Classes { get; set; }

        public string[] ReadClasses()
        {
            if (Classes is null) return [];
            return Enumerable.Range(0, Classes.Count)
                .Select(index => Classes.TryGetValue(index.ToString(), out string? name) ? name : "")
                .ToArray();
        }
    }
}

/// <summary>用训练好的 ONNX 模型遍历图片，逐张给出 OK/NG 判定并可选保存标注图。</summary>
internal sealed class ModelInspector : IDisposable
{
    internal const string OUTPUT_DIRECTORY = "_yolo_verify";
    private const string VERDICT_OK = "OK";
    private const string VERDICT_NG = "NG";
    private const string VERDICT_ERROR = "ERROR";
    private const string REASON_FAILED = "INSPECTION_FAILED";
    private const string PNG_EXTENSION = ".png";
    private static readonly HashSet<string> IMAGE_TYPES = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", PNG_EXTENSION, ".bmp", ".tif", ".tiff"
    };
    private readonly RecipeAlgorithm algorithm;
    private readonly InspectionRecipe recipe;
    private readonly string source_root;
    private readonly string output_root;

    public ModelInspector(ModelInfo info, string[] mapping, string source_root, string output_root,
        float confidence = InspectionRecipe.DEFAULT_MODEL_CONFIDENCE)
    {
        algorithm = new RecipeAlgorithm(Path.GetDirectoryName(info.Path)!);
        recipe = new InspectionRecipe
        {
            Algorithm = AlgorithmKind.Yolo,
            ModelFile = Path.GetFileName(info.Path),
            ModelWidth = info.Width,
            ModelHeight = info.Height,
            ModelClasses = string.Join(",", mapping),
            ModelConfidence = confidence
        };
        this.source_root = source_root;
        this.output_root = output_root;
    }

    public IReadOnlyList<string> EnumerateImages(string directory)
    {
        EnumerationOptions options = new()
        {
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden
                | FileAttributes.System
        };
        string[] files = ListSamples(directory, options).Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string source = Path.Combine(directory, LabelProject.SOURCE_DIRECTORY);
        if (files.Length == 0 && IsLabelProject(directory) && Directory.Exists(source))
            return ListSamples(source, options).Order(StringComparer.OrdinalIgnoreCase).ToArray();
        return files;
    }

    private static IEnumerable<string> ListSamples(string directory, EnumerationOptions options)
    {
        foreach (string file in Directory.EnumerateFiles(directory, "*", options))
        {
            if (IMAGE_TYPES.Contains(Path.GetExtension(file))) yield return file;
        }
        bool is_label_project = IsLabelProject(directory);
        foreach (string folder in Directory.EnumerateDirectories(directory, "*", options))
        {
            string name = Path.GetFileName(folder);
            // 验证项目原图时，排除重复的导出图与上次的结果图。
            if (name.Equals(OUTPUT_DIRECTORY, StringComparison.OrdinalIgnoreCase)
                || (is_label_project && LabelProject.IsProjectOutputDirectory(name))) continue;
            foreach (string file in ListSamples(folder, options)) yield return file;
        }
    }

    private static bool IsLabelProject(string directory) =>
        File.Exists(Path.Combine(directory, LabelProject.MANIFEST));

    public VerifySummary Run(IReadOnlyList<string> files, IProgress<VerifyItem> progress,
        bool save_images, CancellationToken token)
    {
        int ok_count = 0;
        int ng_count = 0;
        int error_count = 0;
        foreach (string file in files)
        {
            token.ThrowIfCancellationRequested();
            (VerifyItem item, ImageFrame? image) = Inspect(file, token);
            Count(item.Verdict, ref ok_count, ref ng_count, ref error_count);
            if (save_images && image is not null) SaveImage(file, item.Verdict, image);
            progress.Report(item);
        }
        return new VerifySummary(files.Count, ok_count, ng_count, error_count, output_root);
    }

    private static void Count(string verdict, ref int ok_count, ref int ng_count, ref int error_count)
    {
        if (verdict == VERDICT_OK) ok_count++;
        else if (verdict == VERDICT_NG) ng_count++;
        else error_count++;
    }

    private (VerifyItem, ImageFrame?) Inspect(string file, CancellationToken token)
    {
        string name = Path.GetFileName(file);
        try
        {
            AnalysisOutput output = algorithm.Inspect(ImageCodec.Load(file), recipe, token);
            string verdict = output.Verdict == QualityVerdict.OK ? VERDICT_OK : VERDICT_NG;
            return (new VerifyItem(name, verdict, output.ReasonCode, output.Message),
                output.ProcessedImage);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or InvalidDataException or OpenCVException or ArgumentException)
        {
            return (new VerifyItem(name, VERDICT_ERROR, REASON_FAILED, error.Message), null);
        }
    }

    private void SaveImage(string file, string verdict, ImageFrame image)
    {
        string relative = Path.GetRelativePath(source_root, file);
        string destination = Path.Combine(output_root, verdict, relative + PNG_EXTENSION);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        ImageCodec.SavePng(image, destination);
    }

    public void Dispose() => algorithm.Dispose();
}
