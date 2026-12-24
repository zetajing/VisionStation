namespace PersonTrack.Core.Models;

public sealed class VideoSessionInfo
{
    public string SessionId { get; set; } = "";
    public string CameraId { get; set; } = "";
    public string SourceType { get; set; } = "";
    public string SourcePath { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string Status { get; set; } = "Running";
    public long FrameCount { get; set; }
    public string LastError { get; set; } = "";
}

/// <summary>区域初始人数或人工校正记录。ResultCount 为校正后的有效在场人数。</summary>
public sealed class OccupancyAdjustment
{
    public long AdjustmentId { get; set; }
    public string AreaId { get; set; } = "";
    public DateTimeOffset AdjustTime { get; set; }
    public int InitialCount { get; set; }
    public int DeltaCount { get; set; }
    public string Operator { get; set; } = "";
    public string Reason { get; set; } = "";
    public int ResultCount { get; set; }
}

/// <summary>区域估算人数 = 基线人数 + 进入人次 - 离开人次。结果为负时 IsNegative 为 true，不直接改成 0。</summary>
public sealed record OccupancyEstimate(int BaselineCount, int EnterCount, int ExitCount)
{
    public int EstimatedCount => BaselineCount + EnterCount - ExitCount;
    public bool IsNegative => EstimatedCount < 0;
}

public sealed class AnalysisLogEntry
{
    public string Level { get; set; } = "Info";
    public string Source { get; set; } = "";
    public string Message { get; set; } = "";
}

