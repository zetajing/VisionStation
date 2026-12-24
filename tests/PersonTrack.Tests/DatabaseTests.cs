using System.IO.Compression;
using System.Xml.Linq;
using Microsoft.Data.Sqlite;
using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;
using PersonTrack.Infrastructure.Export;
using PersonTrack.Infrastructure.Storage;

namespace PersonTrack.Tests;

public sealed class DatabaseTests : IDisposable
{
    private readonly TempDirectory temp = TempDirectory.Create();
    private readonly PersonTrackDatabase database;

    public DatabaseTests()
    {
        database = new PersonTrackDatabase(Path.Combine(temp.Path, "persontrack.db"));
        database.InitializeAsync().GetAwaiter().GetResult();
    }

    private static DoorEvent CreateDoorEvent(string id, DoorDirection direction, int minute)
    {
        DateTimeOffset time = TestData.Start.AddMinutes(minute);
        return new DoorEvent
        {
            EventId = id,
            SessionId = "S1",
            CameraId = "C1",
            DoorId = "D1",
            DoorName = "办公室门",
            TrajectoryId = "C1-S1-TR00001",
            TrackId = 1,
            Direction = direction,
            EventTime = time,
            VideoOffsetMs = minute * 60000L,
            ConfigVersion = 1
        };
    }

    private static AreaEvent CreateAreaEvent(string id, AreaEventKind kind, int offset_ms, double dwell_ms)
    {
        return new AreaEvent
        {
            EventId = id,
            SessionId = "S1",
            CameraId = "C1",
            AreaId = "A1",
            AreaName = "办公室",
            TrajectoryId = "C1-S1-TR00001",
            TrackId = 1,
            Kind = kind,
            EventTime = TestData.Start.AddMilliseconds(offset_ms),
            VideoOffsetMs = offset_ms,
            DwellMs = dwell_ms
        };
    }

    [TestCase]
    public async Task SchemaContainsAllRequiredTables()
    {
        using SqliteConnection connection = new("Data Source=" + database.DatabasePath);
        await connection.OpenAsync();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name;";
        using SqliteDataReader reader = await command.ExecuteReaderAsync();
        List<string> names = new();
        while (await reader.ReadAsync()) names.Add(reader.GetString(0));
        string[] required =
        {
            "Camera", "VideoSession", "Area", "Door", "Trajectory", "TrajectoryPoint", "DoorEvent",
            "Journey", "OccupancyAdjustment", "SystemLog", "AreaEvent", "DoorReview"
        };
        foreach (string table in required) Check.True(names.Contains(table));
    }

    [TestCase]
    public async Task ConfigurationRoundTripsThroughSqlite()
    {
        CameraConfig camera = new() { CameraId = "C1", CameraName = "东侧走廊", SourceType = "LocalFile", SourcePath = @"D:\video\east.mp4" };
        await database.SaveCameraAsync(camera);
        AreaConfig area = TestData.OfficeArea();
        await database.SaveAreaAsync(area);
        DoorConfig door = TestData.DoubleDoor();
        await database.SaveDoorAsync(door);

        CameraConfig stored_camera = Check.Single(await database.ReadCamerasAsync());
        Check.Equal("东侧走廊", stored_camera.CameraName);
        AreaConfig stored_area = Check.Single(await database.ReadAreasAsync());
        Check.Equal(4, stored_area.Polygon.Count);
        Check.Equal(area.Polygon[2], stored_area.Polygon[2]);
        DoorConfig stored_door = Check.Single(await database.ReadDoorsAsync());
        Check.Equal(CountMode.DoubleLine, stored_door.CountMode);
        Check.Equal(2, stored_door.OuterLine.Count);
        Check.Equal(door.InnerLine[1], stored_door.InnerLine[1]);
    }

    [TestCase]
    public async Task DoorEventInsertIsIdempotent()
    {
        DoorEvent door_event = CreateDoorEvent("E1", DoorDirection.Enter, 0);
        Check.True(await database.InsertDoorEventAsync(door_event));
        Check.False(await database.InsertDoorEventAsync(door_event));
        DoorEvent stored = Check.Single(await database.ReadDoorEventsAsync());
        Check.Equal("E1", stored.EventId);
        Check.Equal(DoorDirection.Enter, stored.Direction);
        Check.Equal(door_event.EventTime, stored.EventTime);
        Check.Equal(1, stored.ConfigVersion);
    }

    [TestCase]
    public async Task JourneyIsUpdatedWhenArrivalCompletesIt()
    {
        JourneyRecord journey = new()
        {
            JourneyId = "J1", TrajectoryId = "C1-S1-TR00001", SessionId = "S1", CameraId = "C1", TrackId = 1,
            FromAreaId = "A1", FromAreaName = "办公室", LeaveTime = TestData.Start, Status = JourneyStatus.Moving
        };
        await database.SaveJourneyAsync(journey);
        journey.ToAreaId = "A2";
        journey.ToAreaName = "仓库";
        journey.ArriveTime = TestData.Start.AddSeconds(20);
        journey.DurationMs = 20000;
        journey.Status = JourneyStatus.Completed;
        await database.SaveJourneyAsync(journey);

        JourneyRecord stored = Check.Single(await database.ReadJourneysAsync());
        Check.Equal(JourneyStatus.Completed, stored.Status);
        Check.Equal("A2", stored.ToAreaId);
        Check.Equal(20000L, stored.DurationMs);
    }

    [TestCase]
    public async Task DailyHourlyAndAreaStatisticsMatchInsertedEvents()
    {
        await database.SaveAreaAsync(TestData.OfficeArea());
        await database.InsertDoorEventAsync(CreateDoorEvent("E1", DoorDirection.Enter, 0));
        await database.InsertDoorEventAsync(CreateDoorEvent("E2", DoorDirection.Exit, 5));
        await database.InsertDoorEventAsync(CreateDoorEvent("E3", DoorDirection.Enter, 65));
        await database.InsertDoorEventAsync(CreateDoorEvent("E4", DoorDirection.Enter, 70));
        await database.InsertAreaEventAsync(CreateAreaEvent("A-E1", AreaEventKind.Enter, 0, 0));
        await database.InsertAreaEventAsync(CreateAreaEvent("A-E2", AreaEventKind.Exit, 1500, 1500));
        await database.InsertReviewAsync(new DoorReviewRecord
        {
            ReviewId = "R1", SessionId = "S1", CameraId = "C1", DoorId = "D1", TrajectoryId = "C1-S1-TR00001",
            TrackId = 1, State = DoorCrossingState.CrossedInnerLine, Time = TestData.Start, Reason = "测试"
        });

        DateOnly date = new(2026, 12, 24);
        DailySummary summary = await database.GetDailySummaryAsync(date);
        Check.Equal(3, summary.EnterCount);
        Check.Equal(1, summary.ExitCount);
        Check.Equal(2, summary.NetChange);
        Check.Equal(1, summary.ReviewCount);

        IReadOnlyList<HourlyStat> hours = await database.GetHourlyStatsAsync(date);
        Check.Equal(24, hours.Count);
        Check.Equal(1, hours[8].EnterCount);
        Check.Equal(1, hours[8].ExitCount);
        Check.Equal(2, hours[9].EnterCount);
        Check.Equal(0, hours[9].ExitCount);

        AreaStat area = Check.Single(await database.GetAreaStatsAsync(date, date));
        Check.Equal(1, area.EnterCount);
        Check.Equal(1, area.ExitCount);
        Check.Near(1500, area.AverageDwellMs);
        Check.Near(1500, area.MaxDwellMs);
    }

    [TestCase]
    public async Task FlowMatrixGroupsJourneysBySourceAndTarget()
    {
        for (int index = 0; index < 3; index++)
        {
            await database.SaveJourneyAsync(new JourneyRecord
            {
                JourneyId = "J-A-B-" + index, TrajectoryId = "T" + index, SessionId = "S1", CameraId = "C1", TrackId = index,
                FromAreaId = "A1", FromAreaName = "办公室", ToAreaId = "A2", ToAreaName = "仓库",
                LeaveTime = TestData.Start.AddMinutes(index), Status = JourneyStatus.Completed
            });
        }
        await database.SaveJourneyAsync(new JourneyRecord
        {
            JourneyId = "J-A-UNKNOWN", TrajectoryId = "T9", SessionId = "S1", CameraId = "C1", TrackId = 9,
            FromAreaId = "A1", FromAreaName = "办公室", LeaveTime = TestData.Start.AddMinutes(9), Status = JourneyStatus.Interrupted
        });

        IReadOnlyList<FlowCell> matrix = await database.GetFlowMatrixAsync(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 24));
        Check.Equal(2, matrix.Count);
        Check.Equal(3, matrix.Single(cell => cell.ToAreaId == "A2").Count);
        FlowCell unknown = matrix.Single(cell => cell.ToAreaId == null);
        Check.Equal("未知", unknown.ToAreaName);
        Check.Equal(1, unknown.Count);
    }

    [TestCase]
    public async Task OccupancyAdjustmentUsesLatestBaselineAndKeepsHistory()
    {
        await database.SaveAreaAsync(TestData.OfficeArea());
        OccupancyEstimate empty = await database.GetOccupancyEstimateAsync("A1");
        Check.Equal(0, empty.EstimatedCount);

        OccupancyAdjustment first = await database.AdjustOccupancyAsync("A1", 10, "管理员", "开班校正", TestData.Start);
        Check.Equal(10, first.ResultCount);
        Check.Equal(10, first.DeltaCount);
        Check.Equal(1, first.AdjustmentId);

        await database.InsertAreaEventAsync(CreateAreaEvent("A-E1", AreaEventKind.Enter, 1000, 0));
        OccupancyEstimate after_enter = await database.GetOccupancyEstimateAsync("A1");
        Check.Equal(10, after_enter.BaselineCount);
        Check.Equal(11, after_enter.EstimatedCount);

        OccupancyAdjustment second = await database.AdjustOccupancyAsync("A1", 3, "管理员", "人工校正",
            TestData.Start.AddMinutes(1));
        Check.Equal(-8, second.DeltaCount);
        Check.Equal(3, second.ResultCount);
        Check.Equal(2, (await database.ReadAdjustmentsAsync()).Count);
        Check.Equal(3, (await database.GetOccupancyEstimateAsync("A1")).EstimatedCount);
    }

    [TestCase]
    public async Task NegativeOccupancyIsReportedNotClamped()
    {
        await database.InsertAreaEventAsync(CreateAreaEvent("A-E1", AreaEventKind.Exit, 100, 100));
        OccupancyEstimate estimate = await database.GetOccupancyEstimateAsync("A1");
        Check.Equal(-1, estimate.EstimatedCount);
        Check.True(estimate.IsNegative);
    }

    [TestCase]
    public async Task RecorderUpdatesLostAndRecoveredStatusBetweenSamples()
    {
        PersonTrackSettings settings = new() { TrackLostTimeoutMs = 1000, TrajectorySaveIntervalMs = 3000 };
        PersonAnalysisEngine engine = new(Array.Empty<AreaConfig>(), Array.Empty<DoorConfig>(), settings);
        PersonTrackRecorder recorder = new(database);
        using SqliteConnection connection = new("Data Source=" + database.DatabasePath);
        await connection.OpenAsync();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT IsLost FROM Trajectory WHERE TrajectoryId = 'C1-S1-TR00001';";

        await recorder.RecordAsync(engine.ProcessFrame(TestData.Frame("S1", 0, 0, TestData.Person(1, 20, 30))), engine);
        await recorder.RecordAsync(engine.ProcessFrame(TestData.Frame("S1", 1, 1100)), engine);
        Check.Equal(1L, (long)(await command.ExecuteScalarAsync())!);

        await recorder.RecordAsync(engine.ProcessFrame(TestData.Frame("S1", 2, 1200, TestData.Person(1, 30, 40))), engine);
        Check.Equal(0L, (long)(await command.ExecuteScalarAsync())!);
        Check.Equal(1, (await database.ReadTrajectoryPointsAsync("C1-S1-TR00001")).Count);
    }

    [TestCase]
    public async Task RecorderPersistsEngineEventsJourneysAndTrajectorySamples()
    {
        PersonTrackSettings settings = new() { AreaConfirmMs = 0, TrajectorySaveIntervalMs = 200 };
        PersonAnalysisEngine engine = new(new[] { TestData.OfficeArea() }, Array.Empty<DoorConfig>(), settings);
        PersonTrackRecorder recorder = new(database);

        FrameAnalysisResult[] results =
        {
            engine.ProcessFrame(TestData.Frame("S1", 0, 0, TestData.Person(1, 200, 200))),
            engine.ProcessFrame(TestData.Frame("S1", 1, 100, TestData.Person(1, 50, 50))),
            engine.ProcessFrame(TestData.Frame("S1", 2, 300, TestData.Person(1, 50, 50))),
            engine.ProcessFrame(TestData.Frame("S1", 3, 400, TestData.Person(1, 200, 200)))
        };
        foreach (FrameAnalysisResult result in results) await recorder.RecordAsync(result, engine);

        Check.Equal(2, (await database.ReadAreaEventsAsync()).Count);
        Check.Equal(2, (await database.ReadJourneysAsync()).Count);
        IReadOnlyList<TrajectoryPointRecord> points = await database.ReadTrajectoryPointsAsync("C1-S1-TR00001");
        Check.Equal(2, points.Count);
        Check.Equal(0L, points[0].VideoOffsetMs);
        Check.Equal(300L, points[1].VideoOffsetMs);
        Check.True((await database.ReadRecentLogsAsync()).Count > 0);

        using SqliteConnection connection = new("Data Source=" + database.DatabasePath);
        await connection.OpenAsync();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Trajectory;";
        Check.Equal(1L, (long)(await command.ExecuteScalarAsync())!);
    }

    [TestCase]
    public async Task ExcelReportHasEightValidSheetsWithExpectedData()
    {
        await database.SaveAreaAsync(TestData.OfficeArea());
        await database.InsertDoorEventAsync(CreateDoorEvent("E1", DoorDirection.Enter, 0));
        await database.InsertAreaEventAsync(CreateAreaEvent("A-E1", AreaEventKind.Enter, 0, 0));
        await database.InsertReviewAsync(new DoorReviewRecord
        {
            ReviewId = "R1", SessionId = "S1", CameraId = "C1", DoorId = "D1", TrajectoryId = "C1-S1-TR00001",
            TrackId = 1, State = DoorCrossingState.CrossedInnerLine, Time = TestData.Start, Reason = "超时"
        });
        await database.AdjustOccupancyAsync("A1", 5, "管理员", "初始人数", TestData.Start);
        await database.SaveJourneyAsync(new JourneyRecord
        {
            JourneyId = "J1", TrajectoryId = "C1-S1-TR00001", SessionId = "S1", CameraId = "C1", TrackId = 1,
            FromAreaId = "A1", FromAreaName = "办公室", ToAreaId = "A2", ToAreaName = "仓库",
            LeaveTime = TestData.Start, ArriveTime = TestData.Start.AddSeconds(20), DurationMs = 20000,
            Status = JourneyStatus.Completed
        });

        PersonTrackReportService service = new(database);
        string path = Path.Combine(temp.Path, "report.xlsx");
        await service.ExportExcelAsync(new DateOnly(2026, 12, 24), path);
        Check.True(File.Exists(path));

        using ZipArchive archive = ZipFile.OpenRead(path);
        string[] entry_names = archive.Entries.Select(entry => entry.FullName).ToArray();
        Check.True(entry_names.Contains("xl/workbook.xml"));
        Check.True(entry_names.Contains("xl/styles.xml"));
        Check.Equal(8, entry_names.Count(name => name.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal)));

        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XDocument workbook;
        using (StreamReader reader = new(archive.GetEntry("xl/workbook.xml")!.Open()))
            workbook = XDocument.Parse(await reader.ReadToEndAsync());
        List<string> sheet_names = workbook.Descendants(ns + "sheet").Select(element => (string)element.Attribute("name")!).ToList();
        Check.Equal(8, sheet_names.Count);
        foreach (string expected in PersonTrackExcelExporter.SheetNames) Check.True(sheet_names.Contains(expected));

        foreach (ZipArchiveEntry entry in archive.Entries.Where(item => item.FullName.EndsWith(".xml", StringComparison.Ordinal)))
        {
            using StreamReader reader = new(entry.Open());
            XDocument.Parse(await reader.ReadToEndAsync());
        }

        using StreamReader events_reader = new(archive.GetEntry("xl/worksheets/sheet4.xml")!.Open());
        string events_xml = await events_reader.ReadToEndAsync();
        Check.True(events_xml.Contains("办公室门"));
        Check.True(events_xml.Contains("Enter"));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        temp.Dispose();
    }
}

