using System.Globalization;
using Microsoft.Data.Sqlite;
using PersonTrack.Core.Models;

namespace PersonTrack.Infrastructure.Storage;

public sealed partial class PersonTrackDatabase
{
    public async Task UpsertSessionAsync(VideoSessionInfo session, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO VideoSession(SessionId, CameraId, SourceType, SourcePath, StartedAt, EndedAt, Status, FrameCount, LastError)
            VALUES($id, $camera, $type, $path, $started, $ended, $status, $frames, $error)
            ON CONFLICT(SessionId) DO UPDATE SET EndedAt = excluded.EndedAt, Status = excluded.Status,
                FrameCount = excluded.FrameCount, LastError = excluded.LastError;
            """;
        AddParameter(command, "$id", session.SessionId);
        AddParameter(command, "$camera", session.CameraId);
        AddParameter(command, "$type", session.SourceType);
        AddParameter(command, "$path", session.SourcePath);
        AddParameter(command, "$started", FormatTime(session.StartedAt));
        AddParameter(command, "$ended", session.EndedAt.HasValue ? FormatTime(session.EndedAt.Value) : null);
        AddParameter(command, "$status", session.Status);
        AddParameter(command, "$frames", session.FrameCount);
        AddParameter(command, "$error", session.LastError);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    public async Task<IReadOnlyList<VideoSessionInfo>> ReadRecentSessionsAsync(int limit = 20,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT SessionId, CameraId, SourceType, SourcePath, StartedAt, EndedAt, Status, FrameCount, LastError
            FROM VideoSession ORDER BY StartedAt DESC LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<VideoSessionInfo> sessions = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            sessions.Add(new VideoSessionInfo
            {
                SessionId = reader.GetString(0),
                CameraId = reader.GetString(1),
                SourceType = reader.GetString(2),
                SourcePath = reader.GetString(3),
                StartedAt = ParseTime(reader.GetString(4)),
                EndedAt = reader.IsDBNull(5) ? null : ParseTime(reader.GetString(5)),
                Status = reader.GetString(6),
                FrameCount = reader.GetInt64(7),
                LastError = reader.GetString(8)
            });
        }
        return sessions;
    }

    /// <summary>按会话编号查找视频会话；历史回放需要用它找到原始视频路径。</summary>
    public async Task<VideoSessionInfo?> FindSessionAsync(string session_id, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT SessionId, CameraId, SourceType, SourcePath, StartedAt, EndedAt, Status, FrameCount, LastError
            FROM VideoSession WHERE SessionId = $id;
            """;
        command.Parameters.AddWithValue("$id", session_id);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        if (!await reader.ReadAsync(cancellation_token)) return null;
        return new VideoSessionInfo
        {
            SessionId = reader.GetString(0),
            CameraId = reader.GetString(1),
            SourceType = reader.GetString(2),
            SourcePath = reader.GetString(3),
            StartedAt = ParseTime(reader.GetString(4)),
            EndedAt = reader.IsDBNull(5) ? null : ParseTime(reader.GetString(5)),
            Status = reader.GetString(6),
            FrameCount = reader.GetInt64(7),
            LastError = reader.GetString(8)
        };
    }

    // ---------- 进出事件、区域事件、行程、待复核 ----------

    /// <summary>按 EventId 去重写入进出事件；已存在返回 false，不覆盖旧记录。</summary>
    public async Task<bool> InsertDoorEventAsync(DoorEvent door_event, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO DoorEvent(EventId, SessionId, CameraId, DoorId, DoorName, TrajectoryId, TrackId, PersonId, PersonName,
                Direction, EventTime, EventDate, EventUnixMs, VideoOffsetMs, SnapshotPath, IsConfirmed, ConfigVersion, CrossingX, CrossingY)
            VALUES($event, $session, $camera, $door, $door_name, $trajectory, $track, $person, $person_name,
                $direction, $time, $date, $unix, $offset, $snapshot, $confirmed, $version, $x, $y)
            ON CONFLICT(EventId) DO NOTHING;
            """;
        AddParameter(command, "$event", door_event.EventId);
        AddParameter(command, "$session", door_event.SessionId);
        AddParameter(command, "$camera", door_event.CameraId);
        AddParameter(command, "$door", door_event.DoorId);
        AddParameter(command, "$door_name", door_event.DoorName);
        AddParameter(command, "$trajectory", door_event.TrajectoryId);
        AddParameter(command, "$track", door_event.TrackId);
        AddParameter(command, "$person", door_event.PersonId);
        AddParameter(command, "$person_name", door_event.PersonName);
        AddParameter(command, "$direction", door_event.Direction.ToString());
        AddParameter(command, "$time", FormatTime(door_event.EventTime));
        AddParameter(command, "$date", door_event.EventTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        AddParameter(command, "$unix", door_event.EventTime.ToUnixTimeMilliseconds());
        AddParameter(command, "$offset", door_event.VideoOffsetMs);
        AddParameter(command, "$snapshot", door_event.SnapshotPath ?? "");
        AddParameter(command, "$confirmed", door_event.IsConfirmed ? 1 : 0);
        AddParameter(command, "$version", door_event.ConfigVersion);
        AddParameter(command, "$x", door_event.CrossingX);
        AddParameter(command, "$y", door_event.CrossingY);
        return await command.ExecuteNonQueryAsync(cancellation_token) == 1;
    }

    public async Task UpdateDoorEventSnapshotAsync(string event_id, string snapshot_path,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE DoorEvent SET SnapshotPath = $path WHERE EventId = $id;";
        AddParameter(command, "$path", snapshot_path);
        AddParameter(command, "$id", event_id);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    private const string DOOR_EVENT_COLUMNS = """
        EventId, SessionId, CameraId, DoorId, DoorName, TrajectoryId, TrackId, PersonId, PersonName,
        Direction, EventTime, EventDate, EventUnixMs, VideoOffsetMs, SnapshotPath, IsConfirmed, ConfigVersion, CrossingX, CrossingY
        """;

    public async Task<IReadOnlyList<DoorEvent>> ReadDoorEventsAsync(int limit = 200,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT " + DOOR_EVENT_COLUMNS + " FROM DoorEvent ORDER BY EventUnixMs DESC, EventId LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", limit);
        return await ReadDoorEventRowsAsync(command, cancellation_token);
    }

    public async Task<IReadOnlyList<DoorEvent>> ReadDoorEventsByDateAsync(DateOnly date, int limit = 500,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT " + DOOR_EVENT_COLUMNS
            + " FROM DoorEvent WHERE EventDate = $date ORDER BY EventUnixMs, EventId LIMIT $limit;";
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$limit", limit);
        return await ReadDoorEventRowsAsync(command, cancellation_token);
    }

    private static async Task<IReadOnlyList<DoorEvent>> ReadDoorEventRowsAsync(SqliteCommand command,
        CancellationToken cancellation_token)
    {
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<DoorEvent> events = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            events.Add(new DoorEvent
            {
                EventId = reader.GetString(0),
                SessionId = reader.GetString(1),
                CameraId = reader.GetString(2),
                DoorId = reader.GetString(3),
                DoorName = reader.GetString(4),
                TrajectoryId = reader.GetString(5),
                TrackId = reader.GetInt32(6),
                PersonId = reader.IsDBNull(7) ? null : reader.GetString(7),
                PersonName = reader.IsDBNull(8) ? null : reader.GetString(8),
                Direction = Enum.Parse<DoorDirection>(reader.GetString(9)),
                EventTime = ParseTime(reader.GetString(10)),
                VideoOffsetMs = reader.GetInt64(13),
                SnapshotPath = reader.GetString(14),
                IsConfirmed = reader.GetInt64(15) != 0,
                ConfigVersion = reader.GetInt32(16),
                CrossingX = (float)reader.GetDouble(17),
                CrossingY = (float)reader.GetDouble(18)
            });
        }
        return events;
    }

    public async Task<bool> InsertAreaEventAsync(AreaEvent area_event, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO AreaEvent(EventId, SessionId, CameraId, AreaId, AreaName, TrajectoryId, TrackId, PersonId, PersonName,
                Kind, EventTime, EventDate, EventUnixMs, VideoOffsetMs, DwellMs, PositionX, PositionY)
            VALUES($event, $session, $camera, $area, $area_name, $trajectory, $track, $person, $person_name,
                $kind, $time, $date, $unix, $offset, $dwell, $x, $y)
            ON CONFLICT(EventId) DO NOTHING;
            """;
        AddParameter(command, "$event", area_event.EventId);
        AddParameter(command, "$session", area_event.SessionId);
        AddParameter(command, "$camera", area_event.CameraId);
        AddParameter(command, "$area", area_event.AreaId);
        AddParameter(command, "$area_name", area_event.AreaName);
        AddParameter(command, "$trajectory", area_event.TrajectoryId);
        AddParameter(command, "$track", area_event.TrackId);
        AddParameter(command, "$person", area_event.PersonId);
        AddParameter(command, "$person_name", area_event.PersonName);
        AddParameter(command, "$kind", area_event.Kind.ToString());
        AddParameter(command, "$time", FormatTime(area_event.EventTime));
        AddParameter(command, "$date", area_event.EventTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        AddParameter(command, "$unix", area_event.EventTime.ToUnixTimeMilliseconds());
        AddParameter(command, "$offset", area_event.VideoOffsetMs);
        AddParameter(command, "$dwell", area_event.DwellMs);
        AddParameter(command, "$x", area_event.PositionX);
        AddParameter(command, "$y", area_event.PositionY);
        return await command.ExecuteNonQueryAsync(cancellation_token) == 1;
    }

    /// <summary>按事件编号查找单条区域事件；行程回放用它定位视频偏移与事件坐标。</summary>
    public async Task<AreaEvent?> FindAreaEventAsync(string event_id, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT EventId, SessionId, CameraId, AreaId, AreaName, TrajectoryId, TrackId, PersonId, PersonName, Kind,
                   EventTime, VideoOffsetMs, DwellMs, PositionX, PositionY
            FROM AreaEvent WHERE EventId = $id;
            """;
        command.Parameters.AddWithValue("$id", event_id);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        if (!await reader.ReadAsync(cancellation_token)) return null;
        return new AreaEvent
        {
            EventId = reader.GetString(0),
            SessionId = reader.GetString(1),
            CameraId = reader.GetString(2),
            AreaId = reader.GetString(3),
            AreaName = reader.GetString(4),
            TrajectoryId = reader.GetString(5),
            TrackId = reader.GetInt32(6),
            PersonId = reader.IsDBNull(7) ? null : reader.GetString(7),
            PersonName = reader.IsDBNull(8) ? null : reader.GetString(8),
            Kind = Enum.Parse<AreaEventKind>(reader.GetString(9)),
            EventTime = ParseTime(reader.GetString(10)),
            VideoOffsetMs = reader.GetInt64(11),
            DwellMs = reader.GetDouble(12),
            PositionX = (float)reader.GetDouble(13),
            PositionY = (float)reader.GetDouble(14)
        };
    }

    public async Task<IReadOnlyList<AreaEvent>> ReadAreaEventsAsync(int limit = 200,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT EventId, SessionId, CameraId, AreaId, AreaName, TrajectoryId, TrackId, PersonId, PersonName, Kind,
                   EventTime, VideoOffsetMs, DwellMs, PositionX, PositionY
            FROM AreaEvent ORDER BY EventUnixMs DESC, EventId LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<AreaEvent> events = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            events.Add(new AreaEvent
            {
                EventId = reader.GetString(0),
                SessionId = reader.GetString(1),
                CameraId = reader.GetString(2),
                AreaId = reader.GetString(3),
                AreaName = reader.GetString(4),
                TrajectoryId = reader.GetString(5),
                TrackId = reader.GetInt32(6),
                PersonId = reader.IsDBNull(7) ? null : reader.GetString(7),
                PersonName = reader.IsDBNull(8) ? null : reader.GetString(8),
                Kind = Enum.Parse<AreaEventKind>(reader.GetString(9)),
                EventTime = ParseTime(reader.GetString(10)),
                VideoOffsetMs = reader.GetInt64(11),
                DwellMs = reader.GetDouble(12),
                PositionX = (float)reader.GetDouble(13),
                PositionY = (float)reader.GetDouble(14)
            });
        }
        return events;
    }

    /// <summary>按 JourneyId 插入或更新行程；行程会随“到达”或“中断”多次更新同一条记录。</summary>
    public async Task SaveJourneyAsync(JourneyRecord journey, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Journey(JourneyId, TrajectoryId, SessionId, CameraId, TrackId, PersonId, FromAreaId, FromAreaName,
                ToAreaId, ToAreaName, LeaveTime, LeaveDate, ArriveTime, DurationMs, JourneyStatus, LeaveEventId, EnterEventId)
            VALUES($id, $trajectory, $session, $camera, $track, $person, $from_id, $from_name, $to_id, $to_name,
                $leave, $leave_date, $arrive, $duration, $status, $leave_event, $enter_event)
            ON CONFLICT(JourneyId) DO UPDATE SET PersonId = excluded.PersonId, ToAreaId = excluded.ToAreaId,
                ToAreaName = excluded.ToAreaName, ArriveTime = excluded.ArriveTime, DurationMs = excluded.DurationMs,
                JourneyStatus = excluded.JourneyStatus, EnterEventId = excluded.EnterEventId;
            """;
        AddParameter(command, "$id", journey.JourneyId);
        AddParameter(command, "$trajectory", journey.TrajectoryId);
        AddParameter(command, "$session", journey.SessionId);
        AddParameter(command, "$camera", journey.CameraId);
        AddParameter(command, "$track", journey.TrackId);
        AddParameter(command, "$person", journey.PersonId);
        AddParameter(command, "$from_id", journey.FromAreaId);
        AddParameter(command, "$from_name", journey.FromAreaName);
        AddParameter(command, "$to_id", journey.ToAreaId);
        AddParameter(command, "$to_name", journey.ToAreaName);
        AddParameter(command, "$leave", FormatTime(journey.LeaveTime));
        AddParameter(command, "$leave_date", journey.LeaveTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        AddParameter(command, "$arrive", journey.ArriveTime.HasValue ? FormatTime(journey.ArriveTime.Value) : null);
        AddParameter(command, "$duration", journey.DurationMs);
        AddParameter(command, "$status", journey.Status.ToString());
        AddParameter(command, "$leave_event", journey.LeaveEventId);
        AddParameter(command, "$enter_event", journey.EnterEventId);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    public async Task<IReadOnlyList<JourneyRecord>> ReadJourneysAsync(int limit = 200,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT JourneyId, TrajectoryId, SessionId, CameraId, TrackId, PersonId, FromAreaId, FromAreaName, ToAreaId,
                   ToAreaName, LeaveTime, ArriveTime, DurationMs, JourneyStatus, LeaveEventId, EnterEventId
            FROM Journey ORDER BY LeaveTime DESC, JourneyId LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);
        return await ReadJourneyRowsAsync(command, cancellation_token);
    }

    public async Task<IReadOnlyList<JourneyRecord>> ReadJourneysByDateAsync(DateOnly date, int limit = 500,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT JourneyId, TrajectoryId, SessionId, CameraId, TrackId, PersonId, FromAreaId, FromAreaName, ToAreaId,
                   ToAreaName, LeaveTime, ArriveTime, DurationMs, JourneyStatus, LeaveEventId, EnterEventId
            FROM Journey WHERE LeaveDate = $date ORDER BY LeaveTime, JourneyId LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$limit", limit);
        return await ReadJourneyRowsAsync(command, cancellation_token);
    }

    private static async Task<IReadOnlyList<JourneyRecord>> ReadJourneyRowsAsync(SqliteCommand command,
        CancellationToken cancellation_token)
    {
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<JourneyRecord> journeys = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            journeys.Add(new JourneyRecord
            {
                JourneyId = reader.GetString(0),
                TrajectoryId = reader.GetString(1),
                SessionId = reader.GetString(2),
                CameraId = reader.GetString(3),
                TrackId = reader.GetInt32(4),
                PersonId = reader.IsDBNull(5) ? null : reader.GetString(5),
                FromAreaId = reader.IsDBNull(6) ? null : reader.GetString(6),
                FromAreaName = reader.GetString(7),
                ToAreaId = reader.IsDBNull(8) ? null : reader.GetString(8),
                ToAreaName = reader.GetString(9),
                LeaveTime = ParseTime(reader.GetString(10)),
                ArriveTime = reader.IsDBNull(11) ? null : ParseTime(reader.GetString(11)),
                DurationMs = reader.GetInt64(12),
                Status = Enum.Parse<JourneyStatus>(reader.GetString(13)),
                LeaveEventId = reader.IsDBNull(14) ? null : reader.GetString(14),
                EnterEventId = reader.IsDBNull(15) ? null : reader.GetString(15)
            });
        }
        return journeys;
    }

    public async Task<bool> InsertReviewAsync(DoorReviewRecord review, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO DoorReview(ReviewId, SessionId, CameraId, DoorId, TrajectoryId, TrackId, State, Time, EventDate,
                TimeUnixMs, VideoOffsetMs, Reason, PositionX, PositionY, IsResolved)
            VALUES($id, $session, $camera, $door, $trajectory, $track, $state, $time, $date, $unix, $offset, $reason, $x, $y, $resolved)
            ON CONFLICT(ReviewId) DO NOTHING;
            """;
        AddParameter(command, "$id", review.ReviewId);
        AddParameter(command, "$session", review.SessionId);
        AddParameter(command, "$camera", review.CameraId);
        AddParameter(command, "$door", review.DoorId);
        AddParameter(command, "$trajectory", review.TrajectoryId);
        AddParameter(command, "$track", review.TrackId);
        AddParameter(command, "$state", (int)review.State);
        AddParameter(command, "$time", FormatTime(review.Time));
        AddParameter(command, "$date", review.Time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        AddParameter(command, "$unix", review.Time.ToUnixTimeMilliseconds());
        AddParameter(command, "$offset", review.VideoOffsetMs);
        AddParameter(command, "$reason", review.Reason);
        AddParameter(command, "$x", review.PositionX);
        AddParameter(command, "$y", review.PositionY);
        AddParameter(command, "$resolved", review.IsResolved ? 1 : 0);
        return await command.ExecuteNonQueryAsync(cancellation_token) == 1;
    }

    public async Task<IReadOnlyList<DoorReviewRecord>> ReadReviewsAsync(int limit = 200,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT ReviewId, SessionId, CameraId, DoorId, TrajectoryId, TrackId, State, Time, VideoOffsetMs, Reason,
                   PositionX, PositionY, IsResolved
            FROM DoorReview ORDER BY TimeUnixMs DESC, ReviewId LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<DoorReviewRecord> reviews = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            reviews.Add(new DoorReviewRecord
            {
                ReviewId = reader.GetString(0),
                SessionId = reader.GetString(1),
                CameraId = reader.GetString(2),
                DoorId = reader.GetString(3),
                TrajectoryId = reader.GetString(4),
                TrackId = reader.GetInt32(5),
                State = (DoorCrossingState)reader.GetInt32(6),
                Time = ParseTime(reader.GetString(7)),
                VideoOffsetMs = reader.GetInt64(8),
                Reason = reader.GetString(9),
                PositionX = (float)reader.GetDouble(10),
                PositionY = (float)reader.GetDouble(11),
                IsResolved = reader.GetInt64(12) != 0
            });
        }
        return reviews;
    }

    // ---------- 轨迹与日志 ----------

    public async Task UpsertTrajectoryAsync(TrackSnapshot snapshot, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Trajectory(TrajectoryId, SessionId, CameraId, TrackId, PersonId, PersonName, IdentityStatus,
                FaceSimilarity, StartedAt, LastSeenAt, IsLost)
            VALUES($id, $session, $camera, $track, $person, $person_name, $identity, $similarity, $started, $seen, $lost)
            ON CONFLICT(TrajectoryId) DO UPDATE SET PersonId = excluded.PersonId, PersonName = excluded.PersonName,
                IdentityStatus = excluded.IdentityStatus, FaceSimilarity = excluded.FaceSimilarity,
                LastSeenAt = excluded.LastSeenAt, IsLost = excluded.IsLost;
            """;
        AddParameter(command, "$id", snapshot.Key.TrajectoryId);
        AddParameter(command, "$session", snapshot.Key.SessionId);
        AddParameter(command, "$camera", snapshot.Key.CameraId);
        AddParameter(command, "$track", snapshot.Key.TrackId);
        AddParameter(command, "$person", snapshot.PersonId);
        AddParameter(command, "$person_name", snapshot.PersonName);
        AddParameter(command, "$identity", snapshot.IdentityStatus.ToString());
        AddParameter(command, "$similarity", snapshot.FaceSimilarity.HasValue ? snapshot.FaceSimilarity.Value : null);
        AddParameter(command, "$started", FormatTime(snapshot.FirstSeenAt));
        AddParameter(command, "$seen", FormatTime(snapshot.LastSeenAt));
        AddParameter(command, "$lost", snapshot.IsLost ? 1 : 0);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    public async Task InsertTrajectorySamplesAsync(IEnumerable<TrajectorySample> samples,
        CancellationToken cancellation_token = default)
    {
        List<TrajectorySample> items = samples.ToList();
        if (items.Count == 0) return;
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteTransaction transaction = connection.BeginTransaction();
        foreach (TrajectorySample sample in items)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO TrajectoryPoint(TrajectoryId, VideoTime, VideoOffsetMs, X, Y, BoxX, BoxY, BoxWidth, BoxHeight)
                VALUES($trajectory, $time, $offset, $x, $y, $box_x, $box_y, $box_width, $box_height);
                """;
            AddParameter(command, "$trajectory", sample.Key.TrajectoryId);
            AddParameter(command, "$time", FormatTime(sample.VideoTime));
            AddParameter(command, "$offset", sample.VideoOffsetMs);
            AddParameter(command, "$x", sample.Foot.X);
            AddParameter(command, "$y", sample.Foot.Y);
            AddParameter(command, "$box_x", sample.Box.X);
            AddParameter(command, "$box_y", sample.Box.Y);
            AddParameter(command, "$box_width", sample.Box.Width);
            AddParameter(command, "$box_height", sample.Box.Height);
            await command.ExecuteNonQueryAsync(cancellation_token);
        }
        await transaction.CommitAsync(cancellation_token);
    }

    public async Task<IReadOnlyList<TrajectoryPointRecord>> ReadTrajectoryPointsAsync(string trajectory_id,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT VideoOffsetMs, X, Y FROM TrajectoryPoint WHERE TrajectoryId = $id ORDER BY VideoOffsetMs, PointId;
            """;
        command.Parameters.AddWithValue("$id", trajectory_id);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<TrajectoryPointRecord> points = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            points.Add(new TrajectoryPointRecord(reader.GetInt64(0), (float)reader.GetDouble(1), (float)reader.GetDouble(2)));
        }
        return points;
    }

    public async Task WriteLogAsync(string level, string source, string message,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "INSERT INTO SystemLog(Time, Level, Source, Message) VALUES($time, $level, $source, $message);";
        AddParameter(command, "$time", FormatTime(DateTimeOffset.Now));
        AddParameter(command, "$level", level);
        AddParameter(command, "$source", source);
        AddParameter(command, "$message", message);
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    public async Task<IReadOnlyList<string>> ReadRecentLogsAsync(int limit = 200,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Time, Level, Source, Message FROM SystemLog ORDER BY LogId DESC LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", limit);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<string> logs = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            logs.Add(reader.GetString(0) + " [" + reader.GetString(1) + "] " + reader.GetString(2) + " " + reader.GetString(3));
        }
        return logs;
    }
}

/// <summary>按轨迹回放时使用的简化坐标点。</summary>
public sealed record TrajectoryPointRecord(long VideoOffsetMs, float X, float Y);

