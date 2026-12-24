using PersonTrack.Core.Models;

namespace PersonTrack.Core.Tracking;

/// <summary>
/// 一帧人员追踪结果的处理入口：先按置信度过滤，再依次更新区域状态、门禁状态机和行程状态。
/// AI 只负责检测与追踪编号；所有计数、方向、来源去向都在这里统一判断，避免两套逻辑结果不一致。
/// </summary>
public sealed class PersonAnalysisEngine
{
    private sealed class TrackState
    {
        public TrackKey Key;
        public DateTimeOffset FirstSeenAt;
        public DateTimeOffset LastSeenAt;
        public long LastVideoOffsetMs;
        public PixelPoint LastFoot;
        public float LastCountingY;
        public BoundingBox LastBox;
        public List<PixelPoint> Trail = new();
        public bool IsLost;
        public PersonIdentity Identity = new();
        public long? LastSampleOffsetMs;
    }

    private readonly PersonTrackSettings settings;
    private readonly List<AreaConfig> areas;
    private readonly List<DoorConfig> doors;
    private readonly Dictionary<string, DoorCounter> door_counters = new(StringComparer.Ordinal);
    private readonly AreaAnalyzer area_analyzer;
    private readonly JourneyAnalyzer journey_analyzer = new();
    private readonly IPersonIdentityProvider identity_provider;
    private readonly Dictionary<TrackKey, TrackState> tracks = new();

    public PersonAnalysisEngine(IEnumerable<AreaConfig> areas, IEnumerable<DoorConfig> doors,
        PersonTrackSettings settings, IPersonIdentityProvider? identity_provider = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        this.settings = settings;
        this.areas = (areas ?? Array.Empty<AreaConfig>()).ToList();
        this.doors = (doors ?? Array.Empty<DoorConfig>()).Where(door => door.IsEnabled).ToList();
        foreach (AreaConfig area in this.areas) area.Validate();
        foreach (DoorConfig door in this.doors)
        {
            door.Validate();
            if (door_counters.ContainsKey(door.DoorId)) throw new ArgumentException("出入口编号重复：" + door.DoorId);
            door_counters[door.DoorId] = new DoorCounter(door, settings.LineDebounceDistancePx, settings.BoundaryResetDistancePx);
        }
        area_analyzer = new AreaAnalyzer(this.areas, settings.AreaConfirmMs);
        this.identity_provider = identity_provider ?? new DisabledIdentityProvider();
    }

    public PersonTrackSettings Settings => settings;
    public IReadOnlyList<AreaConfig> Areas => areas;
    public IReadOnlyList<DoorConfig> Doors => doors;

    public FrameAnalysisResult ProcessFrame(PersonFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (string.IsNullOrWhiteSpace(frame.CameraId)) throw new ArgumentException("帧缺少 CameraId。");
        if (string.IsNullOrWhiteSpace(frame.SessionId)) throw new ArgumentException("帧缺少 SessionId。");
        if (frame.VideoTime == default) throw new ArgumentException("帧缺少 VideoTime。");

        FrameAnalysisResult result = new();
        HashSet<TrackKey> seen = new();

        foreach (PersonResult person in frame.Persons)
        {
            if (person.TrackId < 0) throw new InvalidDataException("TrackId 不能为负数：" + person.TrackId);
            if (!person.BoundingBox.IsValid) throw new InvalidDataException("检测框无效，TrackId=" + person.TrackId);
            if (person.Confidence < settings.DetectionConfidence) continue;

            TrackKey key = new(frame.CameraId, frame.SessionId, person.TrackId);
            if (!seen.Add(key)) throw new InvalidDataException("同一帧出现重复的 TrackId：" + person.TrackId);

            person.CameraId = frame.CameraId;
            person.SessionId = frame.SessionId;
            if (person.VideoTime == default) person.VideoTime = frame.VideoTime;
            PersonIdentity identity = ResolveIdentity(person, result);
            ApplyIdentity(person, identity);

            if (!tracks.TryGetValue(key, out TrackState? track))
            {
                track = new TrackState { Key = key, FirstSeenAt = frame.VideoTime };
                tracks[key] = track;
                result.TrackEvents.Add(CreateTrackEvent(TrackEventKind.Appeared, key, frame, person));
            }
            else if (track.IsLost)
            {
                track.IsLost = false;
                result.TrackEvents.Add(CreateTrackEvent(TrackEventKind.Recovered, key, frame, person));
            }

            PixelPoint counting_foot = GetCountingFoot(track, person.BoundingBox, frame.VideoTime);
            track.LastCountingY = counting_foot.Y;
            track.LastSeenAt = frame.VideoTime;
            track.LastVideoOffsetMs = frame.VideoOffsetMs;
            track.LastFoot = person.FootPoint;
            track.LastBox = person.BoundingBox;
            track.Identity = identity;
            track.Trail.Add(person.FootPoint);
            while (track.Trail.Count > Math.Max(1, settings.TrailLength)) track.Trail.RemoveAt(0);

            IReadOnlyList<AreaEvent> area_events = area_analyzer.Update(key, person.FootPoint, frame.VideoTime, frame.VideoOffsetMs);
            foreach (AreaEvent area_event in area_events)
            {
                area_event.PersonId = identity.PersonId;
                area_event.PersonName = identity.PersonName;
                result.AreaEvents.Add(area_event);
            }
            result.Journeys.AddRange(journey_analyzer.ApplyAreaEvents(area_events));

            foreach (DoorCounter counter in door_counters.Values)
            {
                if (!string.Equals(counter.Door.CameraId, frame.CameraId, StringComparison.Ordinal)) continue;
                DoorCounterResult door_result = counter.Update(key, counting_foot, frame.VideoTime,
                    frame.VideoOffsetMs, identity.PersonId, identity.PersonName);
                result.DoorEvents.AddRange(door_result.Events);
                result.Reviews.AddRange(door_result.Reviews);
            }

            if (ShouldSaveSample(track, frame))
            {
                track.LastSampleOffsetMs = frame.VideoOffsetMs;
                result.TrajectorySamples.Add(new TrajectorySample
                {
                    Key = key,
                    VideoTime = frame.VideoTime,
                    VideoOffsetMs = frame.VideoOffsetMs,
                    Foot = person.FootPoint,
                    Box = person.BoundingBox
                });
            }
        }

        // 连续若干帧没有出现同一 TrackId：超过丢失容忍时间才标记丢失，不直接判定离开。
        foreach (TrackState track in tracks.Values)
        {
            if (track.Key.CameraId != frame.CameraId || track.Key.SessionId != frame.SessionId) continue;
            if (seen.Contains(track.Key) || track.IsLost) continue;
            if ((frame.VideoTime - track.LastSeenAt).TotalMilliseconds < settings.TrackLostTimeoutMs) continue;

            track.IsLost = true;
            result.TrackEvents.Add(CreateTrackEvent(TrackEventKind.Lost, track.Key, frame, null));
            area_analyzer.NotifyTrackLost(track.Key);
            foreach (DoorCounter counter in door_counters.Values)
            {
                if (!string.Equals(counter.Door.CameraId, frame.CameraId, StringComparison.Ordinal)) continue;
                DoorCounterResult lost_result = counter.NotifyTrackLost(track.Key, frame.VideoTime, frame.VideoOffsetMs);
                result.Reviews.AddRange(lost_result.Reviews);
            }
            result.Journeys.AddRange(journey_analyzer.NotifyTrackLost(track.Key));
        }

        return result;
    }

    private PixelPoint GetCountingFoot(TrackState track, BoundingBox box, DateTimeOffset time)
    {
        BoundingBox previous = track.LastBox;
        if (!previous.IsValid || (time - track.LastSeenAt).TotalMilliseconds >= settings.TrackLostTimeoutMs)
            return box.FootPoint;

        // 手推车或遮挡可能使框底连续反向跳动。与上次用于计数的位置比较累计偏移，
        // 避免后续小幅跳动绕过防抖。框顶和框底恢复同向或框高稳定后再采用实际位置。
        float top_delta = box.Top - previous.Top;
        float bottom_delta = box.Bottom - previous.Bottom;
        bool is_box_stretching = top_delta * bottom_delta <= 0 && bottom_delta != 0;
        if (is_box_stretching && MathF.Abs(box.Bottom - track.LastCountingY) > settings.LineDebounceDistancePx)
            return new PixelPoint(box.FootPoint.X, track.LastCountingY);

        return box.FootPoint;
    }

    public IReadOnlyList<TrackSnapshot> GetTrackSnapshots()
    {
        return CreateSnapshots(tracks.Values);
    }

    /// <summary>只复制指定轨迹，避免每帧重复排序和复制整段录像中已经离场的人员。</summary>
    public IReadOnlyList<TrackSnapshot> GetTrackSnapshots(IReadOnlySet<TrackKey> keys)
    {
        List<TrackState> selected = new(keys.Count);
        foreach (TrackKey key in keys)
        {
            if (tracks.TryGetValue(key, out TrackState? track)) selected.Add(track);
        }
        return CreateSnapshots(selected);
    }

    private IReadOnlyList<TrackSnapshot> CreateSnapshots(IEnumerable<TrackState> selected)
    {
        List<TrackSnapshot> snapshots = new();
        foreach (TrackState track in selected
            .OrderBy(track => track.Key.CameraId).ThenBy(track => track.Key.SessionId).ThenBy(track => track.Key.TrackId))
        {
            JourneyRecord? journey = journey_analyzer.GetLatestJourney(track.Key);
            snapshots.Add(new TrackSnapshot
            {
                Key = track.Key,
                FirstSeenAt = track.FirstSeenAt,
                LastSeenAt = track.LastSeenAt,
                Foot = track.LastFoot,
                Box = track.LastBox,
                Trail = track.Trail.ToList(),
                IsLost = track.IsLost,
                IdentityStatus = track.Identity.Status,
                PersonId = track.Identity.PersonId,
                PersonName = track.Identity.PersonName,
                FaceSimilarity = track.Identity.FaceSimilarity,
                CurrentAreaIds = area_analyzer.GetCurrentAreaIds(track.Key).ToList(),
                FromAreaId = journey?.FromAreaId,
                ToAreaId = journey?.ToAreaId,
                JourneyStatus = journey?.Status
            });
        }
        return snapshots;
    }

    public IReadOnlyDictionary<string, int> GetAreaCounts() => area_analyzer.CountCurrentTracks();

    public DoorStateSnapshot? GetDoorSnapshot(string door_id, TrackKey track, DateTimeOffset? now = null)
    {
        if (!door_counters.TryGetValue(door_id, out DoorCounter? counter)) return null;
        return counter.GetSnapshot(track, now);
    }

    public void Reset()
    {
        tracks.Clear();
        area_analyzer.Reset();
        journey_analyzer.Reset();
        foreach (DoorCounter counter in door_counters.Values) counter.Reset();
    }

    private PersonIdentity ResolveIdentity(PersonResult person, FrameAnalysisResult result)
    {
        PersonIdentity identity = new()
        {
            PersonId = person.PersonId,
            PersonName = person.PersonName,
            Status = person.IdentityStatus,
            FaceSimilarity = person.FaceSimilarity
        };
        if (!identity_provider.IsEnabled) return identity;

        try
        {
            PersonIdentity provided = identity_provider.Identify(person);
            if (provided != null) identity = provided;
        }
        catch (Exception exception)
        {
            // 身份识别失败不能影响基本进出计数：记录日志后按未知身份继续。
            result.Logs.Add(new AnalysisLogEntry
            {
                Level = "Error",
                Source = identity_provider.ProviderName,
                Message = "身份识别失败，已按未知身份继续计数：" + exception.Message
            });
            identity = new PersonIdentity { Status = IdentityStatus.Unknown };
        }
        return identity;
    }

    private static void ApplyIdentity(PersonResult person, PersonIdentity identity)
    {
        person.PersonId = identity.PersonId;
        person.PersonName = identity.PersonName;
        person.IdentityStatus = identity.Status;
        person.FaceSimilarity = identity.FaceSimilarity;
    }

    private bool ShouldSaveSample(TrackState track, PersonFrame frame)
    {
        if (track.LastSampleOffsetMs is null) return true;
        if (frame.VideoOffsetMs < track.LastSampleOffsetMs.Value) return true;
        return frame.VideoOffsetMs - track.LastSampleOffsetMs.Value >= Math.Max(0, settings.TrajectorySaveIntervalMs);
    }

    private static TrackEvent CreateTrackEvent(TrackEventKind kind, TrackKey key, PersonFrame frame, PersonResult? person)
    {
        return new TrackEvent
        {
            EventId = EventIdentity.Create("TE", key.CameraId, key.SessionId, key.TrackId.ToString(),
                kind.ToString(), frame.VideoTime.ToString("O")),
            SessionId = key.SessionId,
            CameraId = key.CameraId,
            TrackId = key.TrackId,
            TrajectoryId = key.TrajectoryId,
            Kind = kind,
            EventTime = frame.VideoTime,
            VideoOffsetMs = frame.VideoOffsetMs,
            PositionX = person?.FootPoint.X ?? 0,
            PositionY = person?.FootPoint.Y ?? 0
        };
    }
}

