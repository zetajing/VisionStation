using System.ComponentModel;

namespace Vision.Core.Models;

public enum AlgorithmKind { BlobCount, Circlip, Yolo }

/// <summary>产品配方。界面编辑草稿，每次检测使用独立快照。</summary>
public sealed class InspectionRecipe
{
    public const float DEFAULT_MODEL_CONFIDENCE = 0.5f;

    [Category("1. 产品"), DisplayName("检测算法")]
    public AlgorithmKind Algorithm { get; set; }

    [Category("5. 卡簧"), DisplayName("中心距下限(px)")]
    public double MinimumHoleDistance { get; set; } = 220;

    [Category("5. 卡簧"), DisplayName("中心距上限(px)")]
    public double MaximumHoleDistance { get; set; } = 260;

    [Category("6. YOLO"), DisplayName("ONNX 文件名")]
    public string ModelFile { get; set; } = "";

    [Category("6. YOLO"), DisplayName("类别映射"), Description("按类别编号填写，如 OK,NG,IGNORE")]
    public string ModelClasses { get; set; } = "OK,NG";

    [Category("6. YOLO"), DisplayName("输入宽(px)")]
    public int ModelWidth { get; set; } = 640;

    [Category("6. YOLO"), DisplayName("输入高(px)")]
    public int ModelHeight { get; set; } = 640;

    [Category("6. YOLO"), DisplayName("置信度")]
    public float ModelConfidence { get; set; } = DEFAULT_MODEL_CONFIDENCE;

    [Category("1. 产品"), DisplayName("配方编号"), ReadOnly(true)]
    public string Id { get; set; } = "washer-count";

    [Category("1. 产品"), DisplayName("产品名称")]
    public string Name { get; set; } = "垫片数量检测";

    [Category("1. 产品"), DisplayName("发布版本"), ReadOnly(true)]
    public int Version { get; set; } = 1;

    [Category("2. 分割"), DisplayName("灰度阈值"), Description("范围 0～255。先将图像转灰度，再分割目标。")]
    public int Threshold { get; set; } = 110;

    [Category("2. 分割"), DisplayName("检测暗色目标")]
    public bool DarkObjects { get; set; } = true;

    [Category("2. 分割"), DisplayName("开运算核尺寸"), Description("取 0 或 1 表示关闭；其他值必须是 3～31 的奇数。")]
    public int MorphologySize { get; set; } = 3;

    [Category("3. 筛选"), DisplayName("最小面积(px²)")]
    public double MinimumArea { get; set; } = 300;

    [Category("3. 筛选"), DisplayName("最大面积(px²)")]
    public double MaximumArea { get; set; } = 100000;

    [Category("3. 筛选"), DisplayName("预期数量")]
    public int ExpectedCount { get; set; } = 3;

    [Category("4. 检测区域"), DisplayName("ROI X(px)")]
    public int RoiX { get; set; }

    [Category("4. 检测区域"), DisplayName("ROI Y(px)")]
    public int RoiY { get; set; }

    [Category("4. 检测区域"), DisplayName("ROI 宽度(px)"), Description("宽高同时为 0 时使用整张图像。")]
    public int RoiWidth { get; set; }

    [Category("4. 检测区域"), DisplayName("ROI 高度(px)")]
    public int RoiHeight { get; set; }

    /// <summary>在保存和运行前检查参数，拒绝会产生含糊结果的配方。</summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Name))
            throw new ArgumentException("配方编号和名称不能为空。");
        if (Id.Length > 80 || Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_'))
            throw new ArgumentException("配方编号只能使用不超过 80 个英文字母、数字、横线或下划线。");
        if (Version < 1 || Threshold < 0 || Threshold > 255 || ExpectedCount < 0)
            throw new ArgumentException("版本、阈值或预期数量超出有效范围。");
        if (!double.IsFinite(MinimumArea) || !double.IsFinite(MaximumArea) || MinimumArea <= 0 || MaximumArea < MinimumArea)
            throw new ArgumentException("面积必须为有限正数，且最大面积不能小于最小面积。");
        if (MorphologySize < 0 || MorphologySize > 31 || (MorphologySize > 1 && MorphologySize % 2 == 0))
            throw new ArgumentException("形态学核必须为 0、1 或 3～31 的奇数。");
        if (RoiX < 0 || RoiY < 0 || RoiWidth < 0 || RoiHeight < 0 || (RoiWidth == 0) != (RoiHeight == 0))
            throw new ArgumentException("ROI 坐标不能为负数，宽高必须同时为 0 或同时为正数。");
        ValidateAlgorithm();
    }

    private void ValidateAlgorithm()
    {
        if (!Enum.IsDefined(Algorithm))
            throw new ArgumentException("检测算法无效。");
        if (Algorithm == AlgorithmKind.Circlip
            && (!double.IsFinite(MinimumHoleDistance) || !double.IsFinite(MaximumHoleDistance)
                || MinimumHoleDistance <= 0 || MaximumHoleDistance < MinimumHoleDistance))
            throw new ArgumentException("卡簧中心距上下限无效。");
        if (Algorithm != AlgorithmKind.Yolo)
            return;
        if (string.IsNullOrWhiteSpace(ModelFile) || Path.GetFileName(ModelFile) != ModelFile
            || ModelFile.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || !ModelFile.EndsWith(".onnx", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择导入的 ONNX 文件。");
        if (ModelWidth is < 32 or > 2048 || ModelHeight is < 32 or > 2048
            || ModelWidth % 32 != 0 || ModelHeight % 32 != 0)
            throw new ArgumentException("YOLO 输入宽高应为 32 的倍数，范围 32～2048。");
        if (!float.IsFinite(ModelConfidence) || ModelConfidence is <= 0 or > 1)
            throw new ArgumentException("置信度须大于 0 且不超过 1。");
        string[] classes = ReadModelClasses();
        if (!classes.Contains("OK") || classes.Any(label => label is not ("OK" or "NG" or "IGNORE")))
            throw new ArgumentException("类别须填写 OK、NG 或 IGNORE，且至少有一个 OK 类别。");
    }

    public string[] ReadModelClasses() => (ModelClasses ?? "").ToUpperInvariant()
        .Split(',', StringSplitOptions.TrimEntries);

    /// <summary>全部字段都是值或不可变字符串，复制后不会受到界面继续编辑的影响。</summary>
    public InspectionRecipe Copy()
    {
        return (InspectionRecipe)MemberwiseClone();
    }
}
