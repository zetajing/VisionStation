using System.Globalization;
using Microsoft.Data.Sqlite;
using PersonTrack.Core.Models;

namespace PersonTrack.Infrastructure.Storage;

public sealed partial class PersonTrackDatabase
{
    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public async Task<DailySummary> GetDailySummaryAsync(DateOnly date, CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        DailySummary summary = new() { Date = FormatDate(date) };

        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT Direction, COUNT(*) FROM DoorEvent WHERE EventDate = $date GROUP BY Direction;
                """;
            command.Parameters.AddWithValue("$date", FormatDate(date));
            using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
            while (await reader.ReadAsync(cancellation_token))
            {
                int count = reader.GetInt32(1);
                if (reader.GetString(0) == nameof(DoorDirection.Enter)) summary.EnterCount = count;
                else if (reader.GetString(0) == nameof(DoorDirection.Exit)) summary.ExitCount = count;
            }
        }

        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "SELECT COUNT(*) FROM DoorReview WHERE EventDate = $date;";
            command.Parameters.AddWithValue("$date", FormatDate(date));
            summary.ReviewCount = Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token));
        }
        return summary;
    }

    /// <summary>返回指定日期 0 到 23 时的每小时进入、离开人次，便于直接绘制柱状图。</summary>
    public async Task<IReadOnlyList<HourlyStat>> GetHourlyStatsAsync(DateOnly date,
        CancellationToken cancellation_token = default)
    {
        string date_text = FormatDate(date);
        Dictionary<int, HourlyStat> hours = new();
        for (int hour = 0; hour < 24; hour++)
        {
            hours[hour] = new HourlyStat { Date = date_text, Hour = hour };
        }

        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT CAST(substr(EventTime, 12, 2) AS INTEGER) AS HourOfDay, Direction, COUNT(*)
            FROM DoorEvent WHERE EventDate = $date GROUP BY HourOfDay, Direction;
            """;
        command.Parameters.AddWithValue("$date", date_text);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        while (await reader.ReadAsync(cancellation_token))
        {
            int hour = reader.GetInt32(0);
            if (!hours.TryGetValue(hour, out HourlyStat? stat)) continue;
            if (reader.GetString(1) == nameof(DoorDirection.Enter)) stat.EnterCount = reader.GetInt32(2);
            else if (reader.GetString(1) == nameof(DoorDirection.Exit)) stat.ExitCount = reader.GetInt32(2);
        }
        return hours.Values.ToList();
    }

    public async Task<IReadOnlyList<AreaStat>> GetAreaStatsAsync(DateOnly from_date, DateOnly to_date,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.AreaId, a.AreaName,
                COALESCE(SUM(CASE WHEN e.Kind = 'Enter' THEN 1 ELSE 0 END), 0) AS EnterCount,
                COALESCE(SUM(CASE WHEN e.Kind = 'Exit' THEN 1 ELSE 0 END), 0) AS ExitCount,
                COALESCE(AVG(CASE WHEN e.Kind = 'Exit' THEN e.DwellMs END), 0) AS AverageDwellMs,
                COALESCE(MAX(CASE WHEN e.Kind = 'Exit' THEN e.DwellMs END), 0) AS MaxDwellMs
            FROM Area a LEFT JOIN AreaEvent e ON e.AreaId = a.AreaId
                AND e.EventDate >= $from AND e.EventDate <= $to
            GROUP BY a.AreaId, a.AreaName ORDER BY a.AreaId;
            """;
        command.Parameters.AddWithValue("$from", FormatDate(from_date));
        command.Parameters.AddWithValue("$to", FormatDate(to_date));
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<AreaStat> stats = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            stats.Add(new AreaStat
            {
                AreaId = reader.GetString(0),
                AreaName = reader.GetString(1),
                EnterCount = reader.GetInt32(2),
                ExitCount = reader.GetInt32(3),
                AverageDwellMs = reader.GetDouble(4),
                MaxDwellMs = reader.GetDouble(5)
            });
        }
        return stats;
    }

    /// <summary>按来源区域、目标区域统计行程通行人次，未知来源或去向使用空字符串分组。</summary>
    public async Task<IReadOnlyList<FlowCell>> GetFlowMatrixAsync(DateOnly from_date, DateOnly to_date,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT COALESCE(FromAreaId, ''), COALESCE(ToAreaId, ''),
                   CASE WHEN COALESCE(FromAreaId, '') = '' THEN '未知' ELSE MAX(FromAreaName) END,
                   CASE WHEN COALESCE(ToAreaId, '') = '' THEN '未知' ELSE MAX(ToAreaName) END, COUNT(*)
            FROM Journey WHERE LeaveDate >= $from AND LeaveDate <= $to
            GROUP BY COALESCE(FromAreaId, ''), COALESCE(ToAreaId, '')
            ORDER BY COUNT(*) DESC, COALESCE(FromAreaId, ''), COALESCE(ToAreaId, '');
            """;
        command.Parameters.AddWithValue("$from", FormatDate(from_date));
        command.Parameters.AddWithValue("$to", FormatDate(to_date));
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<FlowCell> cells = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            string from_id = reader.GetString(0);
            string to_id = reader.GetString(1);
            cells.Add(new FlowCell
            {
                FromAreaId = from_id.Length == 0 ? null : from_id,
                FromAreaName = reader.GetString(2),
                ToAreaId = to_id.Length == 0 ? null : to_id,
                ToAreaName = reader.GetString(3),
                Count = reader.GetInt32(4)
            });
        }
        return cells;
    }

    // ---------- 区域人数估算与人工校正 ----------

    /// <summary>取最近一次校正的 ResultCount 为基线，加上其后的区域进入/离开事件得到估算人数。</summary>
    public async Task<OccupancyEstimate> GetOccupancyEstimateAsync(string area_id,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        int baseline = 0;
        long since_ms = long.MinValue;
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT ResultCount, AdjustUnixMs FROM OccupancyAdjustment
                WHERE AreaId = $area ORDER BY AdjustmentId DESC LIMIT 1;
                """;
            command.Parameters.AddWithValue("$area", area_id);
            using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
            if (await reader.ReadAsync(cancellation_token))
            {
                baseline = reader.GetInt32(0);
                since_ms = reader.GetInt64(1);
            }
        }

        int enter_count = 0;
        int exit_count = 0;
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT COALESCE(SUM(CASE WHEN Kind = 'Enter' THEN 1 ELSE 0 END), 0),
                       COALESCE(SUM(CASE WHEN Kind = 'Exit' THEN 1 ELSE 0 END), 0)
                FROM AreaEvent WHERE AreaId = $area AND EventUnixMs > $since;
                """;
            command.Parameters.AddWithValue("$area", area_id);
            command.Parameters.AddWithValue("$since", since_ms);
            using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
            if (await reader.ReadAsync(cancellation_token))
            {
                enter_count = reader.GetInt32(0);
                exit_count = reader.GetInt32(1);
            }
        }
        return new OccupancyEstimate(baseline, enter_count, exit_count);
    }

    /// <summary>人工把区域人数校正到 new_count，同时保留校正前的基线、变化量和操作原因。</summary>
    public async Task<OccupancyAdjustment> AdjustOccupancyAsync(string area_id, int new_count,
        string operator_name, string reason, DateTimeOffset time, CancellationToken cancellation_token = default)
    {
        if (new_count < 0) throw new ArgumentOutOfRangeException(nameof(new_count), "人数不能为负数。");
        OccupancyEstimate estimate = await GetOccupancyEstimateAsync(area_id, cancellation_token);
        OccupancyAdjustment adjustment = new()
        {
            AreaId = area_id,
            AdjustTime = time,
            InitialCount = estimate.BaselineCount,
            DeltaCount = new_count - estimate.EstimatedCount,
            Operator = operator_name,
            Reason = reason,
            ResultCount = new_count
        };

        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO OccupancyAdjustment(AreaId, AdjustTime, AdjustUnixMs, InitialCount, DeltaCount, Operator, Reason, ResultCount)
            VALUES($area, $time, $unix, $initial, $delta, $operator, $reason, $result);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$area", area_id);
        command.Parameters.AddWithValue("$time", FormatTime(time));
        command.Parameters.AddWithValue("$unix", time.ToUnixTimeMilliseconds());
        command.Parameters.AddWithValue("$initial", adjustment.InitialCount);
        command.Parameters.AddWithValue("$delta", adjustment.DeltaCount);
        command.Parameters.AddWithValue("$operator", operator_name ?? "");
        command.Parameters.AddWithValue("$reason", reason ?? "");
        command.Parameters.AddWithValue("$result", adjustment.ResultCount);
        object? id = await command.ExecuteScalarAsync(cancellation_token);
        adjustment.AdjustmentId = Convert.ToInt64(id);
        return adjustment;
    }

    public async Task<IReadOnlyList<OccupancyAdjustment>> ReadAdjustmentsAsync(int limit = 200,
        CancellationToken cancellation_token = default)
    {
        using SqliteConnection connection = await OpenAsync(cancellation_token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT AdjustmentId, AreaId, AdjustTime, InitialCount, DeltaCount, Operator, Reason, ResultCount
            FROM OccupancyAdjustment ORDER BY AdjustmentId DESC LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        List<OccupancyAdjustment> adjustments = new();
        while (await reader.ReadAsync(cancellation_token))
        {
            adjustments.Add(new OccupancyAdjustment
            {
                AdjustmentId = reader.GetInt64(0),
                AreaId = reader.GetString(1),
                AdjustTime = ParseTime(reader.GetString(2)),
                InitialCount = reader.GetInt32(3),
                DeltaCount = reader.GetInt32(4),
                Operator = reader.GetString(5),
                Reason = reader.GetString(6),
                ResultCount = reader.GetInt32(7)
            });
        }
        return adjustments;
    }
}

