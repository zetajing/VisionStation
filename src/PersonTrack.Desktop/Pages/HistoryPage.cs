using System.Data;
using PersonTrack.Core.Models;
using PersonTrack.Desktop.Forms;
using PersonTrack.Infrastructure.Export;

namespace PersonTrack.Desktop.Pages;

/// <summary>进出记录与行程记录共用页面，按日期查询，双击行回放对应录像，并可导出当日 Excel。</summary>
public partial class HistoryPage : UserControl, IActivatablePage
{
    public enum HistoryMode { DoorEvents, Journeys }

    private static readonly string[] HIDDEN_COLUMNS = { "会话", "偏移ms", "轨迹", "坐标X", "坐标Y", "定位事件", "事件时间" };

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
        grid.CellDoubleClick += async (_, e) => await OpenReplayAsync(e.RowIndex);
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
                infoLabel.Text = date.ToString("yyyy-MM-dd") + "：出入口事件 " + door_events.Count + " 条，区域事件 "
                    + area_events.Count + " 条    双击行可回放对应录像";
            }
            else
            {
                IReadOnlyList<JourneyRecord> journeys = await services.Database.ReadJourneysByDateAsync(date, 2000);
                grid.DataSource = BuildJourneyTable(journeys);
                infoLabel.Text = date.ToString("yyyy-MM-dd") + "：行程 " + journeys.Count
                    + " 条（通行人次，不是全天去重人数）    双击行可回放对应录像";
            }
            HideLocatorColumns();
        }
        catch (Exception exception)
        {
            infoLabel.Text = "加载失败：" + exception.Message;
        }
    }

    private void HideLocatorColumns()
    {
        foreach (string name in HIDDEN_COLUMNS)
        {
            if (grid.Columns.Contains(name)) grid.Columns[name].Visible = false;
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
        table.Columns.Add("会话", typeof(string));
        table.Columns.Add("偏移ms", typeof(long));
        table.Columns.Add("轨迹", typeof(string));
        table.Columns.Add("坐标X", typeof(float));
        table.Columns.Add("坐标Y", typeof(float));
        table.Columns.Add("事件时间", typeof(string));

        List<(DateTimeOffset Time, string Person, string Camera, string Area, string Action, string Id,
            string Session, long Offset, string Trajectory, float X, float Y)> rows = new();
        foreach (DoorEvent item in door_events)
        {
            rows.Add((item.EventTime, "ID:" + item.TrackId.ToString("D3"), item.CameraId, item.DoorName,
                item.Direction == DoorDirection.Enter ? "进入" : "离开", item.EventId,
                item.SessionId, item.VideoOffsetMs, item.TrajectoryId, item.CrossingX, item.CrossingY));
        }
        foreach (AreaEvent item in area_events)
        {
            rows.Add((item.EventTime, "ID:" + item.TrackId.ToString("D3"), item.CameraId, item.AreaName,
                item.Kind == AreaEventKind.Enter ? "进入区域" : "离开区域", item.EventId,
                item.SessionId, item.VideoOffsetMs, item.TrajectoryId, item.PositionX, item.PositionY));
        }
        foreach (var row in rows.OrderByDescending(item => item.Time))
        {
            table.Rows.Add(row.Time.ToLocalTime().ToString("HH:mm:ss.fff"), row.Person, row.Camera, row.Area,
                row.Action, row.Id, row.Session, row.Offset, row.Trajectory, row.X, row.Y, row.Time.ToString("O"));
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
        table.Columns.Add("会话", typeof(string));
        table.Columns.Add("轨迹", typeof(string));
        table.Columns.Add("定位事件", typeof(string));
        foreach (JourneyRecord item in journeys)
        {
            table.Rows.Add(item.PersonId ?? "", "ID:" + item.TrackId.ToString("D3"), item.FromAreaName,
                item.LeaveTime.ToLocalTime().ToString("HH:mm:ss"), item.ToAreaName,
                item.ArriveTime.HasValue ? item.ArriveTime.Value.ToLocalTime().ToString("HH:mm:ss") : "—",
                Math.Round(item.DurationMs / 1000.0, 1), StatusText(item.Status), item.JourneyId,
                item.SessionId, item.TrajectoryId, item.LeaveEventId ?? item.EnterEventId ?? "");
        }
        return table;
    }

    /// <summary>供离线渲染验证调用：与双击行完全相同的回放入口。</summary>
    public Task OpenReplayForCheckAsync(int row_index) => OpenReplayAsync(row_index);

    /// <summary>双击行：找到事件所属会话的原始视频，从事件前 3 秒开始回放并叠加轨迹。</summary>
    private async Task OpenReplayAsync(int row_index)
    {
        if (services is null || row_index < 0 || row_index >= grid.Rows.Count) return;
        DataGridViewRow row = grid.Rows[row_index];
        try
        {
            string session_id = Convert.ToString(row.Cells["会话"].Value) ?? "";
            string trajectory_id = Convert.ToString(row.Cells["轨迹"].Value) ?? "";
            if (session_id.Length == 0)
            {
                MessageBox.Show(this, "该记录没有关联的视频会话，无法回放。", "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            long offset_ms;
            float event_x = 0, event_y = 0;
            bool has_point = false;
            string title;
            DateTimeOffset event_time;
            if (mode == HistoryMode.DoorEvents)
            {
                offset_ms = Convert.ToInt64(row.Cells["偏移ms"].Value);
                event_x = Convert.ToSingle(row.Cells["坐标X"].Value);
                event_y = Convert.ToSingle(row.Cells["坐标Y"].Value);
                has_point = true;
                title = Convert.ToString(row.Cells["区域 / 出入口"].Value) + " " + Convert.ToString(row.Cells["动作"].Value)
                    + " " + Convert.ToString(row.Cells["人员编号"].Value);
                event_time = DateTimeOffset.Parse(Convert.ToString(row.Cells["事件时间"].Value) ?? "");
            }
            else
            {
                string locate_event_id = Convert.ToString(row.Cells["定位事件"].Value) ?? "";
                AreaEvent? locate_event = locate_event_id.Length == 0
                    ? null : await services.Database.FindAreaEventAsync(locate_event_id);
                if (locate_event is null)
                {
                    MessageBox.Show(this, "找不到该行程的定位事件，无法确定视频位置。", "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                offset_ms = locate_event.VideoOffsetMs;
                event_x = locate_event.PositionX;
                event_y = locate_event.PositionY;
                has_point = true;
                string to_area = Convert.ToString(row.Cells["目标区域"].Value) ?? "";
                title = Convert.ToString(row.Cells["来源区域"].Value) + " → "
                    + (to_area.Length == 0 ? "未知" : to_area) + " " + Convert.ToString(row.Cells["临时编号"].Value);
                event_time = locate_event.EventTime;
            }

            VideoSessionInfo? session = await services.Database.FindSessionAsync(session_id);
            if (session is null || session.SourcePath.Length == 0)
            {
                MessageBox.Show(this, "找不到会话 " + session_id + " 的原始视频路径（演示数据不写库）。",
                    "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ReplayRequest request = new()
            {
                SessionId = session_id,
                SourcePath = session.SourcePath,
                Title = title,
                EventOffsetMs = offset_ms,
                TrajectoryId = trajectory_id,
                EventPoint = has_point ? new PixelPoint(event_x, event_y) : null,
                EventTime = event_time
            };
            ReplayForm replay = new(services.Database, request);
            replay.Show(this);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "打开回放失败：" + exception.Message, "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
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
