using PersonTrack.Core.Models;

namespace PersonTrack.Infrastructure.Export;

/// <summary>Excel 导出的输入数据，对应设计文档要求的八张工作表。</summary>
public sealed class PersonTrackExportData
{
    public IReadOnlyList<DailySummary> DailySummaries { get; set; } = Array.Empty<DailySummary>();
    public IReadOnlyList<HourlyStat> HourlyStats { get; set; } = Array.Empty<HourlyStat>();
    public IReadOnlyList<AreaStat> AreaStats { get; set; } = Array.Empty<AreaStat>();
    public IReadOnlyList<DoorEvent> DoorEvents { get; set; } = Array.Empty<DoorEvent>();
    public IReadOnlyList<JourneyRecord> Journeys { get; set; } = Array.Empty<JourneyRecord>();
    public IReadOnlyList<FlowCell> FlowMatrix { get; set; } = Array.Empty<FlowCell>();
    public IReadOnlyList<DoorReviewRecord> Reviews { get; set; } = Array.Empty<DoorReviewRecord>();
    public IReadOnlyList<OccupancyAdjustment> Adjustments { get; set; } = Array.Empty<OccupancyAdjustment>();
}

/// <summary>把统计数据写成八张工作表：每日、每小时、区域、进出明细、行程、流向、异常和校正。</summary>
public static class PersonTrackExcelExporter
{
    public const string DailySheetName = "每日进出汇总";
    public const string HourlySheetName = "每小时进出统计";
    public const string AreaSheetName = "各区域人数统计";
    public const string DoorEventSheetName = "人员进出明细";
    public const string JourneySheetName = "人员行程明细";
    public const string FlowSheetName = "区域流向统计";
    public const string ReviewSheetName = "追踪中断及异常记录";
    public const string AdjustmentSheetName = "人数人工校正记录";

    public static IReadOnlyList<string> SheetNames { get; } = new[]
    {
        DailySheetName, HourlySheetName, AreaSheetName, DoorEventSheetName,
        JourneySheetName, FlowSheetName, ReviewSheetName, AdjustmentSheetName
    };

    public static void Export(string path, PersonTrackExportData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        SimpleXlsxWriter writer = new();

        SimpleXlsxSheet daily = writer.AddSheet(DailySheetName);
        daily.AddHeaderRow("日期", "进入人次", "离开人次", "净进入量", "异常记录");
        foreach (DailySummary item in data.DailySummaries)
            daily.AddRow(item.Date, item.EnterCount, item.ExitCount, item.NetChange, item.ReviewCount);

        SimpleXlsxSheet hourly = writer.AddSheet(HourlySheetName);
        hourly.AddHeaderRow("日期", "小时", "进入人次", "离开人次");
        foreach (HourlyStat item in data.HourlyStats)
            hourly.AddRow(item.Date, item.Hour.ToString("00"), item.EnterCount, item.ExitCount);

        SimpleXlsxSheet area = writer.AddSheet(AreaSheetName);
        area.AddHeaderRow("区域编号", "区域名称", "累计进入", "累计离开", "净变化", "平均停留(秒)", "最长停留(秒)");
        foreach (AreaStat item in data.AreaStats)
        {
            area.AddRow(item.AreaId, item.AreaName, item.EnterCount, item.ExitCount, item.NetChange,
                Math.Round(item.AverageDwellMs / 1000.0, 1), Math.Round(item.MaxDwellMs / 1000.0, 1));
        }

        SimpleXlsxSheet events = writer.AddSheet(DoorEventSheetName);
        events.AddHeaderRow("时间", "人员编号", "临时编号", "摄像头", "出入口", "方向", "视频偏移(ms)", "配置版本", "事件编号");
        foreach (DoorEvent item in data.DoorEvents)
        {
            events.AddRow(item.EventTime.ToString("yyyy-MM-dd HH:mm:ss.fff"), item.PersonName ?? item.PersonId ?? "",
                "ID:" + item.TrackId.ToString("D3"), item.CameraId, item.DoorName, item.Direction.ToString(),
                item.VideoOffsetMs, item.ConfigVersion, item.EventId);
        }

        SimpleXlsxSheet journey = writer.AddSheet(JourneySheetName);
        journey.AddHeaderRow("人员编号", "临时编号", "来源区域", "离开时间", "目标区域", "到达时间", "耗时(秒)", "状态", "行程编号");
        foreach (JourneyRecord item in data.Journeys)
        {
            journey.AddRow(item.PersonId ?? "", "ID:" + item.TrackId.ToString("D3"), item.FromAreaName,
                item.LeaveTime.ToString("yyyy-MM-dd HH:mm:ss"), item.ToAreaName,
                item.ArriveTime.HasValue ? item.ArriveTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                Math.Round(item.DurationMs / 1000.0, 1), item.Status.ToString(), item.JourneyId);
        }

        SimpleXlsxSheet flow = writer.AddSheet(FlowSheetName);
        flow.AddHeaderRow("来源区域", "目标区域", "通行人次");
        foreach (FlowCell item in data.FlowMatrix) flow.AddRow(item.FromAreaName, item.ToAreaName, item.Count);

        SimpleXlsxSheet review = writer.AddSheet(ReviewSheetName);
        review.AddHeaderRow("时间", "摄像头", "出入口", "临时编号", "步序", "原因", "是否已处理", "复核编号");
        foreach (DoorReviewRecord item in data.Reviews)
        {
            review.AddRow(item.Time.ToString("yyyy-MM-dd HH:mm:ss"), item.CameraId, item.DoorId,
                "ID:" + item.TrackId.ToString("D3"), (int)item.State, item.Reason, item.IsResolved ? "是" : "否", item.ReviewId);
        }

        SimpleXlsxSheet adjustment = writer.AddSheet(AdjustmentSheetName);
        adjustment.AddHeaderRow("时间", "区域编号", "基线人数", "变化量", "校正后人数", "操作人", "原因");
        foreach (OccupancyAdjustment item in data.Adjustments)
        {
            adjustment.AddRow(item.AdjustTime.ToString("yyyy-MM-dd HH:mm:ss"), item.AreaId, item.InitialCount,
                item.DeltaCount, item.ResultCount, item.Operator, item.Reason);
        }

        writer.Save(path);
    }
}

