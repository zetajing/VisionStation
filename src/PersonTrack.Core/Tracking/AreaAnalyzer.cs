using PersonTrack.Core.Geometry;
using PersonTrack.Core.Models;

namespace PersonTrack.Core.Tracking;

/// <summary>
/// 根据人员脚底点判断其是否位于多边形区域内。
/// 每个区域独立维护候选状态，只有持续满足确认时间后才生成进入或离开事件。
/// 首次看到人员时只初始化所在区域，不生成进入事件，避免视频开始时出现虚假进入记录。
/// </summary>
public sealed class AreaAnalyzer
{
    private sealed class AreaMembership
    {
        public bool IsInside { get; set; }
        public bool HasPending { get; set; }
        public bool PendingInside { get; set; }
        public DateTimeOffset PendingSince { get; set; }
        public DateTimeOffset EnteredAt { get; set; }
    }

    private sealed class TrackState
    {
        public Dictionary<string, AreaMembership> Memberships { get; } = new(StringComparer.Ordinal);
    }

    private readonly List<AreaConfig> areas;
    private readonly int confirm_ms;
    private readonly Dictionary<TrackKey, TrackState> tracks = new();

    public AreaAnalyzer(IEnumerable<AreaConfig> areas, int confirm_ms)
    {
        if (confirm_ms < 0) throw new ArgumentOutOfRangeException(nameof(confirm_ms), "区域确认时间不能为负数。");
        this.areas = areas.Where(area => area.IsEnabled).ToList();
        foreach (AreaConfig area in this.areas) area.Validate();
        this.confirm_ms = confirm_ms;
    }

    public IReadOnlyList<AreaConfig> Areas => areas;

    public IReadOnlyList<AreaEvent> Update(TrackKey track, PixelPoint foot, DateTimeOffset time, long video_offset_ms)
    {
        List<AreaEvent> events = new();
        if (!tracks.TryGetValue(track, out TrackState? state))
        {
            state = new TrackState();
            tracks[track] = state;
        }

        foreach (AreaConfig area in areas)
        {
            bool is_inside_now = GeometryHelper.IsPointInPolygon(area.Polygon, foot);
            if (!state.Memberships.TryGetValue(area.AreaId, out AreaMembership? membership))
            {
                // 第一次看到该人员时只记录所在区域，不生成进入事件。
                state.Memberships[area.AreaId] = new AreaMembership
                {
                    IsInside = is_inside_now,
                    EnteredAt = is_inside_now ? time : default
                };
                continue;
            }

            if (is_inside_now == membership.IsInside)
            {
                membership.HasPending = false;
                continue;
            }

            if (!membership.HasPending || membership.PendingInside != is_inside_now)
            {
                membership.HasPending = true;
                membership.PendingInside = is_inside_now;
                membership.PendingSince = time;
            }

            double elapsed_ms = (time - membership.PendingSince).TotalMilliseconds;
            if (elapsed_ms < confirm_ms) continue;

            membership.HasPending = false;
            membership.IsInside = is_inside_now;
            if (is_inside_now)
            {
                membership.EnteredAt = time;
                events.Add(CreateEvent(track, area, AreaEventKind.Enter, time, video_offset_ms, 0, foot));
            }
            else
            {
                double dwell_ms = Math.Max(0, (time - membership.EnteredAt).TotalMilliseconds);
                events.Add(CreateEvent(track, area, AreaEventKind.Exit, time, video_offset_ms, dwell_ms, foot));
                membership.EnteredAt = default;
            }
        }

        return events;
    }

    /// <summary>追踪丢失时取消尚未确认的候选状态，已确认的所在区域保持不变。</summary>
    public void NotifyTrackLost(TrackKey track)
    {
        if (!tracks.TryGetValue(track, out TrackState? state)) return;
        foreach (AreaMembership membership in state.Memberships.Values)
            membership.HasPending = false;
    }

    public IReadOnlyList<string> GetCurrentAreaIds(TrackKey track)
    {
        if (!tracks.TryGetValue(track, out TrackState? state)) return Array.Empty<string>();
        return state.Memberships.Where(pair => pair.Value.IsInside).Select(pair => pair.Key).ToList();
    }

    public IReadOnlyDictionary<string, int> CountCurrentTracks()
    {
        Dictionary<string, int> counts = new(StringComparer.Ordinal);
        foreach (AreaConfig area in areas) counts[area.AreaId] = 0;
        foreach (TrackState state in tracks.Values)
        {
            foreach ((string area_id, AreaMembership membership) in state.Memberships)
            {
                if (membership.IsInside) counts[area_id] = counts.GetValueOrDefault(area_id) + 1;
            }
        }
        return counts;
    }

    public void RemoveTrack(TrackKey track) => tracks.Remove(track);

    public void Reset() => tracks.Clear();

    private static AreaEvent CreateEvent(TrackKey track, AreaConfig area, AreaEventKind kind,
        DateTimeOffset time, long video_offset_ms, double dwell_ms, PixelPoint foot)
    {
        return new AreaEvent
        {
            EventId = EventIdentity.Create("AE", area.AreaId, track.CameraId, track.SessionId,
                track.TrackId.ToString(), kind.ToString(), time.ToString("O")),
            SessionId = track.SessionId,
            CameraId = track.CameraId,
            AreaId = area.AreaId,
            AreaName = area.AreaName,
            TrajectoryId = track.TrajectoryId,
            TrackId = track.TrackId,
            Kind = kind,
            EventTime = time,
            VideoOffsetMs = video_offset_ms,
            DwellMs = dwell_ms,
            PositionX = foot.X,
            PositionY = foot.Y
        };
    }
}

