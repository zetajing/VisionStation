using PersonTrack.Core.Models;

namespace PersonTrack.Core.Tracking;

/// <summary>
/// 用同一 TrackId 的连续区域事件生成来源→去向行程：
/// 离开区域时建立“移动中”行程，随后进入另一个区域时完成行程；回到原区域记为“返回”，
/// 追踪丢失则记为“中断”。行程只是通行人次，不等同于全天去重人数。
/// </summary>
public sealed class JourneyAnalyzer
{
    private sealed class TrackState
    {
        public JourneyRecord? OpenJourney { get; set; }
        public JourneyRecord? LastJourney { get; set; }
        public string? CurrentAreaId { get; set; }
    }

    private readonly Dictionary<TrackKey, TrackState> tracks = new();

    public IReadOnlyList<JourneyRecord> ApplyAreaEvents(IReadOnlyList<AreaEvent> area_events)
    {
        List<JourneyRecord> changed = new();
        foreach (AreaEvent area_event in area_events)
        {
            if (!tracks.TryGetValue(area_event.Track, out TrackState? state))
            {
                state = new TrackState();
                tracks[area_event.Track] = state;
            }

            if (area_event.Kind == AreaEventKind.Exit)
            {
                if (state.OpenJourney != null)
                {
                    state.OpenJourney.Status = JourneyStatus.Interrupted;
                    changed.Add(state.OpenJourney);
                }

                JourneyRecord journey = new()
                {
                    JourneyId = EventIdentity.Create("J", area_event.EventId),
                    TrajectoryId = area_event.TrajectoryId,
                    SessionId = area_event.SessionId,
                    CameraId = area_event.CameraId,
                    TrackId = area_event.TrackId,
                    PersonId = area_event.PersonId,
                    FromAreaId = area_event.AreaId,
                    FromAreaName = area_event.AreaName,
                    LeaveTime = area_event.EventTime,
                    Status = JourneyStatus.Moving,
                    LeaveEventId = area_event.EventId
                };
                state.OpenJourney = journey;
                state.LastJourney = journey;
                state.CurrentAreaId = null;
                changed.Add(journey);
                continue;
            }

            state.CurrentAreaId = area_event.AreaId;
            if (state.OpenJourney != null)
            {
                JourneyRecord journey = state.OpenJourney;
                journey.ToAreaId = area_event.AreaId;
                journey.ToAreaName = area_event.AreaName;
                journey.ArriveTime = area_event.EventTime;
                journey.DurationMs = (long)Math.Max(0, (area_event.EventTime - journey.LeaveTime).TotalMilliseconds);
                journey.EnterEventId = area_event.EventId;
                journey.Status = journey.FromAreaId == area_event.AreaId ? JourneyStatus.Returned : JourneyStatus.Completed;
                state.OpenJourney = null;
                state.LastJourney = journey;
                changed.Add(journey);
                continue;
            }

            // 没有离开事件就进入区域：来源记为未知，仍记录一条到达行程。
            JourneyRecord unknown_source = new()
            {
                JourneyId = EventIdentity.Create("J", area_event.EventId),
                TrajectoryId = area_event.TrajectoryId,
                SessionId = area_event.SessionId,
                CameraId = area_event.CameraId,
                TrackId = area_event.TrackId,
                PersonId = area_event.PersonId,
                FromAreaId = null,
                FromAreaName = "未知",
                ToAreaId = area_event.AreaId,
                ToAreaName = area_event.AreaName,
                LeaveTime = area_event.EventTime,
                ArriveTime = area_event.EventTime,
                DurationMs = 0,
                Status = JourneyStatus.Completed,
                EnterEventId = area_event.EventId
            };
            state.LastJourney = unknown_source;
            changed.Add(unknown_source);
        }
        return changed;
    }

    /// <summary>追踪丢失：把尚未到达的行程标为中断，并清空待到达状态。</summary>
    public IReadOnlyList<JourneyRecord> NotifyTrackLost(TrackKey track)
    {
        if (!tracks.TryGetValue(track, out TrackState? state)) return Array.Empty<JourneyRecord>();
        if (state.OpenJourney is null) return Array.Empty<JourneyRecord>();
        JourneyRecord journey = state.OpenJourney;
        journey.Status = JourneyStatus.Interrupted;
        state.OpenJourney = null;
        return new[] { journey };
    }

    public JourneyRecord? GetLatestJourney(TrackKey track)
    {
        if (!tracks.TryGetValue(track, out TrackState? state)) return null;
        return state.OpenJourney ?? state.LastJourney;
    }

    public string? GetCurrentAreaId(TrackKey track)
    {
        if (!tracks.TryGetValue(track, out TrackState? state)) return null;
        return state.CurrentAreaId;
    }

    public void Reset() => tracks.Clear();
}

