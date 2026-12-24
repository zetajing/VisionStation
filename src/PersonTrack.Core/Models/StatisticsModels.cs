namespace PersonTrack.Core.Models;

public sealed class DailySummary
{
    public string Date { get; set; } = "";
    public int EnterCount { get; set; }
    public int ExitCount { get; set; }
    public int NetChange => EnterCount - ExitCount;
    public int ReviewCount { get; set; }
}

public sealed class HourlyStat
{
    public string Date { get; set; } = "";
    public int Hour { get; set; }
    public int EnterCount { get; set; }
    public int ExitCount { get; set; }
}

public sealed class AreaStat
{
    public string AreaId { get; set; } = "";
    public string AreaName { get; set; } = "";
    public int EnterCount { get; set; }
    public int ExitCount { get; set; }
    public int NetChange => EnterCount - ExitCount;
    public double AverageDwellMs { get; set; }
    public double MaxDwellMs { get; set; }
}

public sealed class FlowCell
{
    public string? FromAreaId { get; set; }
    public string FromAreaName { get; set; } = "未知";
    public string? ToAreaId { get; set; }
    public string ToAreaName { get; set; } = "未知";
    public int Count { get; set; }
}

