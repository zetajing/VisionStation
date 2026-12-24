using System.Data;
using PersonTrack.Core.Models;
using PersonTrack.Infrastructure.Export;

namespace PersonTrack.Desktop.Pages;

/// <summary>数据统计页：每日汇总、每小时统计、区域统计、区域流向，并导出 Excel。</summary>
public partial class StatisticsPage : UserControl, IActivatablePage
{
    private readonly ApplicationServices? services;

    public StatisticsPage()
    {
        InitializeComponent();
        datePicker.Value = DateTime.Today;
    }

    public StatisticsPage(ApplicationServices services) : this()
    {
        this.services = services;
        queryButton.Click += async (_, _) => await ReloadAsync();
        exportButton.Click += async (_, _) => await ExportAsync();
        datePicker.ValueChanged += async (_, _) => await ReloadAsync();
    }

    public void OnActivated() => _ = ReloadAsync();

    private async Task ReloadAsync()
    {
        if (services is null) return;
        try
        {
            DateOnly date = DateOnly.FromDateTime(datePicker.Value);
            DailySummary summary = await services.Database.GetDailySummaryAsync(date);
            summaryLabel.Text = "进入人次 " + summary.EnterCount + "    离开人次 " + summary.ExitCount
                + "    净进入量 " + summary.NetChange + "    异常记录 " + summary.ReviewCount;

            IReadOnlyList<HourlyStat> hours = await services.Database.GetHourlyStatsAsync(date);
            DataTable hourly_table = new();
            hourly_table.Columns.Add("小时", typeof(string));
            hourly_table.Columns.Add("进入人次", typeof(int));
            hourly_table.Columns.Add("离开人次", typeof(int));
            foreach (HourlyStat stat in hours)
                hourly_table.Rows.Add(stat.Hour.ToString("00") + ":00", stat.EnterCount, stat.ExitCount);
            hourlyGrid.DataSource = hourly_table;

            IReadOnlyList<AreaStat> areas = await services.Database.GetAreaStatsAsync(date, date);
            DataTable area_table = new();
            area_table.Columns.Add("区域编号", typeof(string));
            area_table.Columns.Add("区域名称", typeof(string));
            area_table.Columns.Add("累计进入", typeof(int));
            area_table.Columns.Add("累计离开", typeof(int));
            area_table.Columns.Add("净变化", typeof(int));
            area_table.Columns.Add("平均停留(秒)", typeof(double));
            area_table.Columns.Add("最长停留(秒)", typeof(double));
            foreach (AreaStat stat in areas)
            {
                area_table.Rows.Add(stat.AreaId, stat.AreaName, stat.EnterCount, stat.ExitCount, stat.NetChange,
                    Math.Round(stat.AverageDwellMs / 1000.0, 1), Math.Round(stat.MaxDwellMs / 1000.0, 1));
            }
            areaGrid.DataSource = area_table;

            IReadOnlyList<FlowCell> flow = await services.Database.GetFlowMatrixAsync(date, date);
            DataTable flow_table = new();
            flow_table.Columns.Add("来源区域", typeof(string));
            flow_table.Columns.Add("目标区域", typeof(string));
            flow_table.Columns.Add("通行人次", typeof(int));
            foreach (FlowCell cell in flow) flow_table.Rows.Add(cell.FromAreaName, cell.ToAreaName, cell.Count);
            flowGrid.DataSource = flow_table;
        }
        catch (Exception exception)
        {
            summaryLabel.Text = "查询失败：" + exception.Message;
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

