using System.Data;
using PersonTrack.Core.Models;
using PersonTrack.Infrastructure.Export;

namespace PersonTrack.Desktop.Pages;

/// <summary>进出记录与行程记录共用页面，按日期查询，并可导出当日 Excel 报表。</summary>
public partial class HistoryPage : UserControl, IActivatablePage
{
    public enum HistoryMode { DoorEvents, Journeys }

    private readonly ApplicationServices? services;
    private HistoryMode mode = HistoryMode.DoorEvents;

    public HistoryPage()
    {
        InitializeComponent();
        datePicker.Value = DateTime.Today;
    }

    public HistoryPage(ApplicationServices services) : this()
    {
        this.services = services;
        refreshButton.Click += async (_, _) => await ReloadAsync();
        exportButton.Click += async (_, _) => await ExportAsync();
    }

    public void SetMode(HistoryMode new_mode)
    {
        mode = new_mode;
        titleLabel.Text = mode == HistoryMode.DoorEvents ? "进出记录" : "行程记录";
        grid.DataSource = null;
    }

    public void OnActivated() => _ = ReloadAsync();

    private async Task ReloadAsync()
    {
        if (services is null) return;
        try
        {
            DateOnly date = DateOnly.FromDateTime(datePicker.Value);
            if (mode == HistoryMode.DoorEvents)
            {
                IReadOnlyList<DoorEvent> door_events = await services.Database.ReadDoorEventsByDateAsync(date, 2000);
                IReadOnlyList<AreaEvent> all_area_events = await services.Database.ReadAreaEventsAsync(2000);
                List<AreaEvent> area_events = all_area_events
                    .Where(item => DateOnly.FromDateTime(item.EventTime.DateTime) == date).ToList();
                grid.DataSource = BuildEventTable(door_events, area_events);
                infoLabel.Text = date.ToString("yyyy-MM-dd") + "：出入口事件 " + door_events.Count + " 条，区域事件 " + area_events.Count + " 条";
            }
            else
            {
                IReadOnlyList<JourneyRecord> journeys = await services.Database.ReadJourneysByDateAsync(date, 2000);
                grid.DataSource = BuildJourneyTable(journeys);
                infoLabel.Text = date.ToString("yyyy-MM-dd") + "：行程 " + journeys.Count + " 条（通行人次，不是全天去重人数）";
            }
        }
        catch (Exception exception)
        {
            infoLabel.Text = "加载失败：" + exception.Message;
        }
    }

    private static DataTable BuildEventTable(IReadOnlyList<DoorEvent> door_events, IReadOnlyList<AreaEvent> area_events)
    {
        DataTable table = new();
        table.Columns.Add("时间", typeof(string));
        table.Columns.Add("人员编号", typeof(string));
        table.Columns.Add("摄像头", typeof(string));
        table.Columns.Add("区域 / 出入口", typeof(string));
        table.Columns.Add("动作", typeof(string));
        table.Columns.Add("事件编号", typeof(string));

        List<(DateTimeOffset Time, string Person, string Camera, string Area, string Action, string Id)> rows = new();
        foreach (DoorEvent item in door_events)
        {
            rows.Add((item.EventTime, "ID:" + item.TrackId.ToString("D3"), item.CameraId, item.DoorName,
                item.Direction == DoorDirection.Enter ? "进入" : "离开", item.EventId));
        }
        foreach (AreaEvent item in area_events)
        {
            rows.Add((item.EventTime, "ID:" + item.TrackId.ToString("D3"), item.CameraId, item.AreaName,
                item.Kind == AreaEventKind.Enter ? "进入区域" : "离开区域", item.EventId));
        }
        foreach (var row in rows.OrderByDescending(item => item.Time))
        {
            table.Rows.Add(row.Time.ToLocalTime().ToString("HH:mm:ss.fff"), row.Person, row.Camera, row.Area, row.Action, row.Id);
        }
        return table;
    }

    private static DataTable BuildJourneyTable(IReadOnlyList<JourneyRecord> journeys)
    {
        DataTable table = new();
        table.Columns.Add("人员编号", typeof(string));
        table.Columns.Add("临时编号", typeof(string));
        table.Columns.Add("来源区域", typeof(string));
        table.Columns.Add("离开时间", typeof(string));
        table.Columns.Add("目标区域", typeof(string));
        table.Columns.Add("到达时间", typeof(string));
        table.Columns.Add("耗时(秒)", typeof(string));
        table.Columns.Add("状态", typeof(string));
        table.Columns.Add("行程编号", typeof(string));
        foreach (JourneyRecord item in journeys)
        {
            table.Rows.Add(item.PersonId ?? "", "ID:" + item.TrackId.ToString("D3"), item.FromAreaName,
                item.LeaveTime.ToLocalTime().ToString("HH:mm:ss"), item.ToAreaName,
                item.ArriveTime.HasValue ? item.ArriveTime.Value.ToLocalTime().ToString("HH:mm:ss") : "—",
                Math.Round(item.DurationMs / 1000.0, 1), StatusText(item.Status), item.JourneyId);
        }
        return table;
    }

    private static string StatusText(JourneyStatus status)
    {
        switch (status)
        {
            case JourneyStatus.Completed: return "完成";
            case JourneyStatus.Returned: return "返回";
            case JourneyStatus.Moving: return "移动中";
            case JourneyStatus.Interrupted: return "追踪中断";
            case JourneyStatus.NeedsReview: return "待复核";
            default: return status.ToString();
        }
    }

    private async Task ExportAsync()
    {
        if (services is null) return;
        DateOnly date = DateOnly.FromDateTime(datePicker.Value);
        using SaveFileDialog dialog = new()
        {
            Filter = "Excel 工作簿|*.xlsx",
            FileName = "PersonTrack-" + date.ToString("yyyy-MM-dd") + ".xlsx"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            PersonTrackReportService report = new(services.Database);
            await report.ExportExcelAsync(date, dialog.FileName);
            services.ReportStatus("已导出：" + dialog.FileName);
            MessageBox.Show(this, "已导出 8 张工作表：" + dialog.FileName, "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "导出失败：" + exception.Message, "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

