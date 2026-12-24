using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using PersonTrack.Core.Models;

namespace PersonTrack.Infrastructure.Storage;

/// <summary>
/// PersonTrack 的 SQLite 数据入口。包含摄像头、区域、门、视频会话、轨迹点、进出事件、行程、
/// 待复核记录、人数校正与系统日志。事件按 EventId 唯一，重复写库返回 false，不会覆盖旧记录。
/// </summary>
public sealed partial class PersonTrackDatabase
{
    private const string SCHEMA_SQL = """
        CREATE TABLE IF NOT EXISTS Camera (
            CameraId TEXT PRIMARY KEY,
            CameraName TEXT NOT NULL,
            SourceType TEXT NOT NULL,
            SourcePath TEXT NOT NULL,
            IsEnabled INTEGER NOT NULL DEFAULT 1,
            UpdatedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS VideoSession (
            SessionId TEXT PRIMARY KEY,
            CameraId TEXT NOT NULL,
            SourceType TEXT NOT NULL,
            SourcePath TEXT NOT NULL,
            StartedAt TEXT NOT NULL,
            EndedAt TEXT,
            Status TEXT NOT NULL,
            FrameCount INTEGER NOT NULL DEFAULT 0,
            LastError TEXT NOT NULL DEFAULT ''
        );
        CREATE TABLE IF NOT EXISTS Area (
            AreaId TEXT PRIMARY KEY,
            CameraId TEXT NOT NULL,
            AreaName TEXT NOT NULL,
            PolygonJson TEXT NOT NULL,
            Color TEXT NOT NULL,
            IsEnabled INTEGER NOT NULL DEFAULT 1,
            ConfigVersion INTEGER NOT NULL DEFAULT 1,
            UpdatedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Door (
            DoorId TEXT PRIMARY KEY,
            CameraId TEXT NOT NULL,
            DoorName TEXT NOT NULL,
            InsideAreaId TEXT,
            OutsideAreaId TEXT,
            CountMode INTEGER NOT NULL,
            InnerLineJson TEXT NOT NULL,
            OuterLineJson TEXT,
            IsDirectionReversed INTEGER NOT NULL DEFAULT 0,
            CrossingTimeoutMs INTEGER NOT NULL DEFAULT 5000,
            IsEnabled INTEGER NOT NULL DEFAULT 1,
            ConfigVersion INTEGER NOT NULL DEFAULT 1,
            UpdatedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Trajectory (
            TrajectoryId TEXT PRIMARY KEY,
            SessionId TEXT NOT NULL,
            CameraId TEXT NOT NULL,
            TrackId INTEGER NOT NULL,
            PersonId TEXT,
            PersonName TEXT,
            IdentityStatus TEXT NOT NULL DEFAULT 'Disabled',
            FaceSimilarity REAL,
            StartedAt TEXT NOT NULL,
            LastSeenAt TEXT NOT NULL,
            IsLost INTEGER NOT NULL DEFAULT 0
        );
        CREATE TABLE IF NOT EXISTS TrajectoryPoint (
            PointId INTEGER PRIMARY KEY AUTOINCREMENT,
            TrajectoryId TEXT NOT NULL,
            VideoTime TEXT NOT NULL,
            VideoOffsetMs INTEGER NOT NULL,
            X REAL NOT NULL,
            Y REAL NOT NULL,
            BoxX REAL NOT NULL,
            BoxY REAL NOT NULL,
            BoxWidth REAL NOT NULL,
            BoxHeight REAL NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_TrajectoryPoint_Trajectory ON TrajectoryPoint(TrajectoryId, VideoOffsetMs);
        CREATE TABLE IF NOT EXISTS DoorEvent (
            EventId TEXT PRIMARY KEY,
            SessionId TEXT NOT NULL,
            CameraId TEXT NOT NULL,
            DoorId TEXT NOT NULL,
            DoorName TEXT NOT NULL,
            TrajectoryId TEXT NOT NULL,
            TrackId INTEGER NOT NULL,
            PersonId TEXT,
            PersonName TEXT,
            Direction TEXT NOT NULL,
            EventTime TEXT NOT NULL,
            EventDate TEXT NOT NULL,
            EventUnixMs INTEGER NOT NULL,
            VideoOffsetMs INTEGER NOT NULL,
            SnapshotPath TEXT NOT NULL DEFAULT '',
            IsConfirmed INTEGER NOT NULL DEFAULT 1,
            ConfigVersion INTEGER NOT NULL,
            CrossingX REAL NOT NULL DEFAULT 0,
            CrossingY REAL NOT NULL DEFAULT 0
        );
        CREATE INDEX IF NOT EXISTS IX_DoorEvent_Date ON DoorEvent(EventDate);
        CREATE INDEX IF NOT EXISTS IX_DoorEvent_UnixMs ON DoorEvent(EventUnixMs);
        CREATE INDEX IF NOT EXISTS IX_DoorEvent_Door ON DoorEvent(DoorId);
        CREATE TABLE IF NOT EXISTS AreaEvent (
            EventId TEXT PRIMARY KEY,
            SessionId TEXT NOT NULL,
            CameraId TEXT NOT NULL,
            AreaId TEXT NOT NULL,
            AreaName TEXT NOT NULL,
            TrajectoryId TEXT NOT NULL,
            TrackId INTEGER NOT NULL,
            PersonId TEXT,
            PersonName TEXT,
            Kind TEXT NOT NULL,
            EventTime TEXT NOT NULL,
            EventDate TEXT NOT NULL,
            EventUnixMs INTEGER NOT NULL,
            VideoOffsetMs INTEGER NOT NULL,
            DwellMs REAL NOT NULL DEFAULT 0,
            PositionX REAL NOT NULL DEFAULT 0,
            PositionY REAL NOT NULL DEFAULT 0
        );
        CREATE INDEX IF NOT EXISTS IX_AreaEvent_Date ON AreaEvent(EventDate);
        CREATE INDEX IF NOT EXISTS IX_AreaEvent_Area ON AreaEvent(AreaId);
        CREATE TABLE IF NOT EXISTS Journey (
            JourneyId TEXT PRIMARY KEY,
            TrajectoryId TEXT NOT NULL,
            SessionId TEXT NOT NULL,
            CameraId TEXT NOT NULL,
            TrackId INTEGER NOT NULL,
            PersonId TEXT,
            FromAreaId TEXT,
            FromAreaName TEXT NOT NULL DEFAULT '',
            ToAreaId TEXT,
            ToAreaName TEXT NOT NULL DEFAULT '',
            LeaveTime TEXT NOT NULL,
            LeaveDate TEXT NOT NULL,
            ArriveTime TEXT,
            DurationMs INTEGER NOT NULL DEFAULT 0,
            JourneyStatus TEXT NOT NULL,
            LeaveEventId TEXT,
            EnterEventId TEXT
        );
        CREATE INDEX IF NOT EXISTS IX_Journey_Date ON Journey(LeaveDate);
        CREATE TABLE IF NOT EXISTS DoorReview (
            ReviewId TEXT PRIMARY KEY,
            SessionId TEXT NOT NULL,
            CameraId TEXT NOT NULL,
            DoorId TEXT NOT NULL,
            TrajectoryId TEXT NOT NULL,
            TrackId INTEGER NOT NULL,
            State INTEGER NOT NULL,
            Time TEXT NOT NULL,
            EventDate TEXT NOT NULL,
            TimeUnixMs INTEGER NOT NULL,
            VideoOffsetMs INTEGER NOT NULL,
            Reason TEXT NOT NULL,
            PositionX REAL NOT NULL DEFAULT 0,
            PositionY REAL NOT NULL DEFAULT 0,
            IsResolved INTEGER NOT NULL DEFAULT 0
        );
        CREATE INDEX IF NOT EXISTS IX_DoorReview_Date ON DoorReview(EventDate);
        CREATE TABLE IF NOT EXISTS OccupancyAdjustment (
            AdjustmentId INTEGER PRIMARY KEY AUTOINCREMENT,
            AreaId TEXT NOT NULL,
            AdjustTime TEXT NOT NULL,
            AdjustUnixMs INTEGER NOT NULL,
            InitialCount INTEGER NOT NULL,
            DeltaCount INTEGER NOT NULL,
            Operator TEXT NOT NULL DEFAULT '',
            Reason TEXT NOT NULL DEFAULT '',
            ResultCount INTEGER NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_OccupancyAdjustment_Area ON OccupancyAdjustment(AreaId, AdjustmentId);
        CREATE TABLE IF NOT EXISTS SystemLog (
            LogId INTEGER PRIMARY KEY AUTOINCREMENT,
            Time TEXT NOT NULL,
            Level TEXT NOT NULL,
            Source TEXT NOT NULL,
            Message TEXT NOT NULL
        );
        """;

    private readonly string connection_string;

    public PersonTrackDatabase(string database_path)
    {
        if (string.IsNullOrWhiteSpace(database_path)) throw new ArgumentException("数据库路径不能为空。", nameof(database_path));
        DatabasePath = Path.GetFullPath(database_path);
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        connection_string = new SqliteConnectionStringBuilder { DataSource = DatabasePath }.ToString();
    }

    public string DatabasePath { get; }

    public async Task InitializeAsync(CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = SCHEMA_SQL;
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellation_token)
    {
        SqliteConnection connection = new(connection_string);
        await connection.OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
        await command.ExecuteNonQueryAsync(cancellation_token);
        return connection;
    }

    private static void AddParameter(SqliteCommand command, string name, object? value)
    {
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);
    }

    private static string FormatTime(DateTimeOffset value) => value.ToString("O", CultureInfo.InvariantCulture);

    private static DateTimeOffset ParseTime(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    // ---------- 摄像头、区域、出入口配置 ----------

    public async Task SaveCameraAsync(CameraConfig camera, CancellationToken cancellation_token = default)
    {
        camera.Validate();
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Camera(CameraId, CameraName, SourceType, SourcePath, IsEnabled, UpdatedAt)
            VALUES($id, $name, $type, $path, $enabled, $updated)
            ON CONFLICT(CameraId) DO UPDATE SET CameraName = excluded.CameraName, SourceType = excluded.SourceType,
                SourcePath = excluded.SourcePath, IsEnabled = excluded.IsEnabled, UpdatedAt = excluded.UpdatedAt;
            """;
        AddParameter(command, "$id", camera.CameraId);
        AddParameter(command, "$name", camera.CameraName);
        AddParameter(command, "$type", camera.SourceType);
        AddParameter(command, "$path", camera.SourcePath);
        AddParameter(command, "$enabled", camera.IsEnabled ? 1 : 0);
        AddParameter(command, "$updated", string.IsNullOrEmpty(camera.UpdatedAt) ? FormatTime(DateTimeOffset.Now) : camera.UpdatedAt);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    public async Task<IReadOnlyList<CameraConfig>> ReadCamerasAsync(CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT CameraId, CameraName, SourceType, SourcePath, IsEnabled, UpdatedAt FROM Camera ORDER BY CameraId;";
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<CameraConfig> cameras = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            cameras.Add(new CameraConfig
            {
                CameraId = reader.GetString(0),
                CameraName = reader.GetString(1),
                SourceType = reader.GetString(2),
                SourcePath = reader.GetString(3),
                IsEnabled = reader.GetInt64(4) != 0,
                UpdatedAt = reader.GetString(5)
            });
        }
        return cameras;
    }

    public async Task DeleteCameraAsync(string camera_id, CancellationToken cancellation_token = default)
    {
        await ExecuteAsync("DELETE FROM Camera WHERE CameraId = $id;", ("$id", camera_id), cancellation_token);
    }

    public async Task SaveAreaAsync(AreaConfig area, CancellationToken cancellation_token = default)
    {
        area.Validate();
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Area(AreaId, CameraId, AreaName, PolygonJson, Color, IsEnabled, ConfigVersion, UpdatedAt)
            VALUES($id, $camera, $name, $polygon, $color, $enabled, $version, $updated)
            ON CONFLICT(AreaId) DO UPDATE SET CameraId = excluded.CameraId, AreaName = excluded.AreaName,
                PolygonJson = excluded.PolygonJson, Color = excluded.Color, IsEnabled = excluded.IsEnabled,
                ConfigVersion = excluded.ConfigVersion, UpdatedAt = excluded.UpdatedAt;
            """;
        AddParameter(command, "$id", area.AreaId);
        AddParameter(command, "$camera", area.CameraId);
        AddParameter(command, "$name", area.AreaName);
        AddParameter(command, "$polygon", JsonSerializer.Serialize(area.Polygon, PersonTrackJson.Options));
        AddParameter(command, "$color", area.Color);
        AddParameter(command, "$enabled", area.IsEnabled ? 1 : 0);
        AddParameter(command, "$version", area.ConfigVersion);
        AddParameter(command, "$updated", string.IsNullOrEmpty(area.UpdatedAt) ? FormatTime(DateTimeOffset.Now) : area.UpdatedAt);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    public async Task<IReadOnlyList<AreaConfig>> ReadAreasAsync(CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT AreaId, CameraId, AreaName, PolygonJson, Color, IsEnabled, ConfigVersion, UpdatedAt FROM Area ORDER BY AreaId;";
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<AreaConfig> areas = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            areas.Add(new AreaConfig
            {
                AreaId = reader.GetString(0),
                CameraId = reader.GetString(1),
                AreaName = reader.GetString(2),
                Polygon = JsonSerializer.Deserialize<List<PixelPoint>>(reader.GetString(3), PersonTrackJson.Options) ?? new(),
                Color = reader.GetString(4),
                IsEnabled = reader.GetInt64(5) != 0,
                ConfigVersion = reader.GetInt32(6),
                UpdatedAt = reader.GetString(7)
            });
        }
        return areas;
    }

    public async Task DeleteAreaAsync(string area_id, CancellationToken cancellation_token = default)
    {
        await ExecuteAsync("DELETE FROM Area WHERE AreaId = $id;", ("$id", area_id), cancellation_token);
    }

    public async Task SaveDoorAsync(DoorConfig door, CancellationToken cancellation_token = default)
    {
        door.Validate();
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Door(DoorId, CameraId, DoorName, InsideAreaId, OutsideAreaId, CountMode, InnerLineJson,
                OuterLineJson, IsDirectionReversed, CrossingTimeoutMs, IsEnabled, ConfigVersion, UpdatedAt)
            VALUES($id, $camera, $name, $inside, $outside, $mode, $inner, $outer, $reversed, $timeout, $enabled, $version, $updated)
            ON CONFLICT(DoorId) DO UPDATE SET CameraId = excluded.CameraId, DoorName = excluded.DoorName,
                InsideAreaId = excluded.InsideAreaId, OutsideAreaId = excluded.OutsideAreaId, CountMode = excluded.CountMode,
                InnerLineJson = excluded.InnerLineJson, OuterLineJson = excluded.OuterLineJson,
                IsDirectionReversed = excluded.IsDirectionReversed, CrossingTimeoutMs = excluded.CrossingTimeoutMs,
                IsEnabled = excluded.IsEnabled, ConfigVersion = excluded.ConfigVersion, UpdatedAt = excluded.UpdatedAt;
            """;
        AddParameter(command, "$id", door.DoorId);
        AddParameter(command, "$camera", door.CameraId);
        AddParameter(command, "$name", door.DoorName);
        AddParameter(command, "$inside", string.IsNullOrEmpty(door.InsideAreaId) ? null : door.InsideAreaId);
        AddParameter(command, "$outside", string.IsNullOrEmpty(door.OutsideAreaId) ? null : door.OutsideAreaId);
        AddParameter(command, "$mode", (int)door.CountMode);
        AddParameter(command, "$inner", JsonSerializer.Serialize(door.InnerLine, PersonTrackJson.Options));
        AddParameter(command, "$outer", door.OuterLine.Count == 0 ? null : JsonSerializer.Serialize(door.OuterLine, PersonTrackJson.Options));
        AddParameter(command, "$reversed", door.IsDirectionReversed ? 1 : 0);
        AddParameter(command, "$timeout", door.CrossingTimeoutMs);
        AddParameter(command, "$enabled", door.IsEnabled ? 1 : 0);
        AddParameter(command, "$version", door.ConfigVersion);
        AddParameter(command, "$updated", string.IsNullOrEmpty(door.UpdatedAt) ? FormatTime(DateTimeOffset.Now) : door.UpdatedAt);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    public async Task<IReadOnlyList<DoorConfig>> ReadDoorsAsync(CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT DoorId, CameraId, DoorName, InsideAreaId, OutsideAreaId, CountMode, InnerLineJson, OuterLineJson,
                   IsDirectionReversed, CrossingTimeoutMs, IsEnabled, ConfigVersion, UpdatedAt
            FROM Door ORDER BY DoorId;
            """;
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<DoorConfig> doors = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            string? outer_json = reader.IsDBNull(7) ? null : reader.GetString(7);
            doors.Add(new DoorConfig
            {
                DoorId = reader.GetString(0),
                CameraId = reader.GetString(1),
                DoorName = reader.GetString(2),
                InsideAreaId = reader.IsDBNull(3) ? null : reader.GetString(3),
                OutsideAreaId = reader.IsDBNull(4) ? null : reader.GetString(4),
                CountMode = (CountMode)reader.GetInt32(5),
                InnerLine = JsonSerializer.Deserialize<List<PixelPoint>>(reader.GetString(6), PersonTrackJson.Options) ?? new(),
                OuterLine = string.IsNullOrEmpty(outer_json) ? new() : JsonSerializer.Deserialize<List<PixelPoint>>(outer_json, PersonTrackJson.Options) ?? new(),
                IsDirectionReversed = reader.GetInt64(8) != 0,
                CrossingTimeoutMs = reader.GetInt32(9),
                IsEnabled = reader.GetInt64(10) != 0,
                ConfigVersion = reader.GetInt32(11),
                UpdatedAt = reader.GetString(12)
            });
        }
        return doors;
    }

    public async Task DeleteDoorAsync(string door_id, CancellationToken cancellation_token = default)
    {
        await ExecuteAsync("DELETE FROM Door WHERE DoorId = $id;", ("$id", door_id), cancellation_token);
    }

    private async Task ExecuteAsync(string sql, (string Name, object? Value) parameter, CancellationToken cancellation_token)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        AddParameter(command, parameter.Name, parameter.Value);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }
}

