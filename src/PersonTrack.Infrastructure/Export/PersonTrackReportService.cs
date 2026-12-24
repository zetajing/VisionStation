using PersonTrack.Core.Models;

namespace PersonTrack.Infrastructure.Export;

/// <summary>从数据库组装某一天的统计与明细，并导出 Excel 报表。</summary>
public sealed class PersonTrackReportService
{
    private readonly Storage.PersonTrackDatabase database;

    public PersonTrackReportService(Storage.PersonTrackDatabase database)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public async Task<PersonTrackExportData> BuildAsync(DateOnly date, CancellationToken cancellation_token = default)
    {
        DailySummary daily = await database.GetDailySummaryAsync(date, cancellation_token);
        IReadOnlyList<HourlyStat> hourly = await database.GetHourlyStatsAsync(date, cancellation_token);
        IReadOnlyList<AreaStat> areas = await database.GetAreaStatsAsync(date, date, cancellation_token);
        IReadOnlyList<DoorEvent> events = await database.ReadDoorEventsByDateAsync(date, 100000, cancellation_token);
        IReadOnlyList<JourneyRecord> journeys = await database.ReadJourneysByDateAsync(date, 100000, cancellation_token);
        IReadOnlyList<FlowCell> flow = await database.GetFlowMatrixAsync(date, date, cancellation_token);
        IReadOnlyList<DoorReviewRecord> reviews = (await database.ReadReviewsAsync(100000, cancellation_token))
            .Where(item => DateOnly.FromDateTime(item.Time.DateTime) == date).ToList();
        IReadOnlyList<OccupancyAdjustment> adjustments = (await database.ReadAdjustmentsAsync(100000, cancellation_token))
            .Where(item => DateOnly.FromDateTime(item.AdjustTime.DateTime) == date).ToList();

        return new PersonTrackExportData
        {
            DailySummaries = new[] { daily },
            HourlyStats = hourly,
            AreaStats = areas,
            DoorEvents = events,
            Journeys = journeys,
            FlowMatrix = flow,
            Reviews = reviews,
            Adjustments = adjustments
        };
    }

    public async Task ExportExcelAsync(DateOnly date, string path, CancellationToken cancellation_token = default)
    {
        PersonTrackExportData data = await BuildAsync(date, cancellation_token);
        PersonTrackExcelExporter.Export(path, data);
    }
}

