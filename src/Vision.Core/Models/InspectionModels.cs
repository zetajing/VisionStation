namespace Vision.Core.Models;

// 执行是否成功与质量是否合格分开，异常不会被显示成正常 NG。
public enum ExecutionStatus { Completed, Failed, Cancelled }
public enum QualityVerdict { Unknown, OK, NG }
public enum StationState { Stopped, Ready, Capturing, Inspecting, Saving, WaitingForAcknowledgement, Faulted }

/// <summary>一次检测请求的身份信息。模拟 PLC 使用会话编号避免重启后的编号冲突。</summary>
public sealed class InspectionRequest
{
    public string RequestId { get; set; } = Guid.NewGuid().ToString("N");
    public string ImagePath { get; set; } = "";
    public string Trigger { get; set; } = "手动";
    public bool RequiresAcknowledgement { get; set; }
}

/// <summary>坐标始终相对于原图，面积单位为像素平方。</summary>
public sealed class DetectedRegion
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Area { get; set; }
}

/// <summary>可直接保存的检测记录，不引用图像内存或界面对象。</summary>
public sealed class InspectionResult
{
    public string InspectionId { get; set; } = Guid.NewGuid().ToString("N");
    public string RequestId { get; set; } = "";
    public string Trigger { get; set; } = "";
    public string RecipeId { get; set; } = "";
    public string RecipeName { get; set; } = "";
    public int RecipeVersion { get; set; }
    public string SoftwareVersion { get; set; } = "0.1.0";
    public DateTimeOffset StartedAt { get; set; }
    public ExecutionStatus Status { get; set; }
    public QualityVerdict Verdict { get; set; }
    public int ExpectedCount { get; set; }
    public int ActualCount { get; set; }
    public double ElapsedMilliseconds { get; set; }
    public string Message { get; set; } = "";
    public string ErrorCode { get; set; } = "";
    public string ReasonCode { get; set; } = "";
    public double? Distance { get; set; }
    public string OriginalImagePath { get; set; } = "";
    public string ProcessedImagePath { get; set; } = "";
    public List<DetectedRegion> Regions { get; set; } = new();
}

/// <summary>算法中间图和最终记录一起返回，供手动与自动流程共同使用。</summary>
public sealed class AnalysisOutput
{
    public QualityVerdict? Verdict { get; set; }
    public string ReasonCode { get; set; } = "";
    public string Message { get; set; } = "";
    public double? Distance { get; set; }
    public int ActualCount { get; set; }
    public List<DetectedRegion> Regions { get; set; } = new();
    public ImageFrame? ProcessedImage { get; set; }
}

public sealed class InspectionRun
{
    public InspectionResult Result { get; set; } = new();
    public ImageFrame? OriginalImage { get; set; }
    public ImageFrame? ProcessedImage { get; set; }
}
