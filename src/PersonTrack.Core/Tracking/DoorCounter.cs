using PersonTrack.Core.Geometry;
using PersonTrack.Core.Models;

namespace PersonTrack.Core.Tracking;

/// <summary>单个出入口的 PLC 式进出判断状态机。每个 TrackKey 独立维护一份步序。</summary>
public sealed class DoorCounter
{
    private enum LineKind
    {
        Inner = 1,
        Outer = 2
    }

    private readonly record struct LineCrossing(LineKind Line, int FromSide, int ToSide, float MotionParameter, PixelPoint Point);
    private readonly record struct LineSample(PixelPoint Point, float InsideDistance);

    private sealed class TrackState
    {
        public DoorCrossingState State = DoorCrossingState.Idle;
        public DateTimeOffset StateChangedAt;
        public DateTimeOffset LastUpdateAt;
        public int InnerSide;
        public int OuterSide;
        public List<LineSample> InnerSamples = new();
        public List<LineSample> OuterSamples = new();
        public PixelPoint LastFoot;
        public PixelPoint PreviousFoot;
        public bool HasCrossedInnerLine;
        public bool HasCrossedOuterLine;
        public DoorDirection? LastConfirmedDirection;
    }

    private readonly DoorConfig door;
    private readonly float line_debounce_px;
    private readonly float boundary_reset_px;
    private readonly int inside_sign_inner;
    private readonly int inside_sign_outer;
    private readonly Dictionary<TrackKey, TrackState> states = new();

    public DoorCounter(DoorConfig door, float line_debounce_px = 8f, float boundary_reset_px = 24f)
    {
        ArgumentNullException.ThrowIfNull(door);
        door.Validate();
        if (line_debounce_px <= 0) throw new ArgumentOutOfRangeException(nameof(line_debounce_px), "位置防抖距离必须大于 0。");
        if (boundary_reset_px <= line_debounce_px)
            throw new ArgumentOutOfRangeException(nameof(boundary_reset_px), "边界重置距离必须大于位置防抖距离。");

        this.door = door;
        this.line_debounce_px = line_debounce_px;
        this.boundary_reset_px = boundary_reset_px;

        if (door.CountMode == CountMode.SingleLine)
        {
            // 单线默认以有向线 A→B 的左侧为进入侧（内侧）；勾选反转后交换。
            inside_sign_inner = door.IsDirectionReversed ? 1 : -1;
            inside_sign_outer = 0;
        }
        else
        {
            // 双线的内侧由两条线的几何关系确定：内侧线的内侧是远离外侧线的一侧，
            // 外侧线的内侧是包含内侧线中点的一侧。IsDirectionReversed 只交换“进入/离开”的业务含义。
            inside_sign_inner = ComputeInnerInsideSign(door.InnerLine, door.OuterLine);
            inside_sign_outer = ComputeOuterInsideSign(door.OuterLine, door.InnerLine);
        }
    }

    public DoorConfig Door => door;

    /// <summary>接收一帧脚底坐标，返回本帧确认的进出事件及待复核记录。</summary>
    public DoorCounterResult Update(TrackKey track, PixelPoint foot, DateTimeOffset time, long video_offset_ms,
        string? person_id = null, string? person_name = null)
    {
        DoorCounterResult result = new();
        if (!states.TryGetValue(track, out TrackState? state))
        {
            state = new TrackState { StateChangedAt = time, LastUpdateAt = time, LastFoot = foot, PreviousFoot = foot };
            InitializeSides(state, foot);
            states[track] = state;
            return result;
        }

        state.PreviousFoot = state.LastFoot;

        // 半程状态超时：本帧起转为待复核，不再自动确认穿越。
        if (IsInProgress(state.State) && (time - state.StateChangedAt).TotalMilliseconds > door.CrossingTimeoutMs)
        {
            result.Reviews.Add(CreateReview(track, state.State, time, video_offset_ms, "双线穿越超时，待复核", state.LastFoot));
            state.State = DoorCrossingState.Uncertain;
            state.StateChangedAt = time;
        }

        List<LineCrossing> crossings = new();
        LineCrossing? inner_crossing = UpdateLineSide(state, LineKind.Inner, inside_sign_inner, foot);
        if (inner_crossing.HasValue) crossings.Add(inner_crossing.Value);

        if (door.CountMode == CountMode.DoubleLine)
        {
            LineCrossing? outer_crossing = UpdateLineSide(state, LineKind.Outer, inside_sign_outer, foot);
            if (outer_crossing.HasValue) crossings.Add(outer_crossing.Value);
        }

        // 同一帧连续穿过两条线时，按运动线段与两条线的实际交点顺序判断。
        crossings.Sort((left, right) => left.MotionParameter.CompareTo(right.MotionParameter));
        foreach (LineCrossing crossing in crossings)
        {
            DoorEvent? confirmed = ApplyCrossing(track, state, crossing, time, video_offset_ms, person_id, person_name);
            if (confirmed != null) result.Events.Add(confirmed);
        }

        if (state.State == DoorCrossingState.ExitConfirmed || state.State == DoorCrossingState.EnterConfirmed)
        {
            state.State = DoorCrossingState.WaitingForReset;
            state.StateChangedAt = time;
        }

        if ((state.State == DoorCrossingState.WaitingForReset || state.State == DoorCrossingState.Uncertain)
            && IsClearOfBoundary(state, foot))
        {
            state.State = DoorCrossingState.Idle;
            state.StateChangedAt = time;
            state.HasCrossedInnerLine = false;
            state.HasCrossedOuterLine = false;
        }

        state.LastFoot = foot;
        state.LastUpdateAt = time;
        return result;
    }

    /// <summary>追踪丢失时把半程状态转为待复核；完整确认的计数不受影响。</summary>
    public DoorCounterResult NotifyTrackLost(TrackKey track, DateTimeOffset time, long video_offset_ms)
    {
        DoorCounterResult result = new();
        if (!states.TryGetValue(track, out TrackState? state)) return result;
        if (!IsInProgress(state.State)) return result;

        result.Reviews.Add(CreateReview(track, state.State, time, video_offset_ms, "追踪丢失，穿越未完成", state.LastFoot));
        state.State = DoorCrossingState.Uncertain;
        state.StateChangedAt = time;
        return result;
    }

    public DoorStateSnapshot? GetSnapshot(TrackKey track, DateTimeOffset? now = null)
    {
        if (!states.TryGetValue(track, out TrackState? state)) return null;
        DateTimeOffset snapshot_time = now ?? state.LastUpdateAt;
        return new DoorStateSnapshot
        {
            DoorId = door.DoorId,
            DoorName = door.DoorName,
            Track = track,
            State = state.State,
            HasCrossedInnerLine = state.HasCrossedInnerLine,
            HasCrossedOuterLine = state.HasCrossedOuterLine,
            ElapsedSinceStateChangeMs = Math.Max(0, (snapshot_time - state.StateChangedAt).TotalMilliseconds),
            Foot = state.LastFoot,
            PreviousFoot = state.PreviousFoot,
            InnerSide = state.InnerSide,
            OuterSide = state.OuterSide,
            LastConfirmedDirection = state.LastConfirmedDirection
        };
    }

    public void RemoveTrack(TrackKey track) => states.Remove(track);

    public void Reset() => states.Clear();

    private static int ComputeInnerInsideSign(IReadOnlyList<PixelPoint> inner, IReadOnlyList<PixelPoint> outer)
    {
        PixelPoint outer_midpoint = GeometryHelper.Midpoint(outer[0], outer[1]);
        float distance = GeometryHelper.SignedDistance(inner[0], inner[1], outer_midpoint);
        if (MathF.Abs(distance) < 1f) throw new ArgumentException("内外侧计数线重合，无法判断内侧方向。");
        return -Math.Sign(distance);
    }

    private static int ComputeOuterInsideSign(IReadOnlyList<PixelPoint> outer, IReadOnlyList<PixelPoint> inner)
    {
        PixelPoint inner_midpoint = GeometryHelper.Midpoint(inner[0], inner[1]);
        float distance = GeometryHelper.SignedDistance(outer[0], outer[1], inner_midpoint);
        if (MathF.Abs(distance) < 1f) throw new ArgumentException("内外侧计数线重合，无法判断内侧方向。");
        return Math.Sign(distance);
    }

    private static bool IsInProgress(DoorCrossingState state)
    {
        return state == DoorCrossingState.CrossedInnerLine || state == DoorCrossingState.CrossedOuterLine;
    }

    private void InitializeSides(TrackState state, PixelPoint foot)
    {
        state.InnerSide = GetInitialSide(door.InnerLine, inside_sign_inner, foot);
        state.InnerSamples.Add(new LineSample(foot, GetInsideDistance(door.InnerLine, inside_sign_inner, foot)));
        if (door.CountMode == CountMode.DoubleLine)
        {
            state.OuterSide = GetInitialSide(door.OuterLine, inside_sign_outer, foot);
            state.OuterSamples.Add(new LineSample(foot, GetInsideDistance(door.OuterLine, inside_sign_outer, foot)));
        }
    }

    private static float GetInsideDistance(IReadOnlyList<PixelPoint> line, int inside_sign, PixelPoint foot)
    {
        return GeometryHelper.SignedDistance(line[0], line[1], foot) * inside_sign;
    }

    private int GetInitialSide(IReadOnlyList<PixelPoint> line, int inside_sign, PixelPoint foot)
    {
        float inside_distance = GetInsideDistance(line, inside_sign, foot);
        if (inside_distance > line_debounce_px) return 1;
        if (inside_distance < -line_debounce_px) return -1;
        return 0;
    }

    private static void SetSide(TrackState state, LineKind kind, int side)
    {
        if (kind == LineKind.Inner) state.InnerSide = side;
        else state.OuterSide = side;
    }

    /// <summary>
    /// 维护计数线两侧的稳定侧状态。只有脚底点越过防抖带（|带符号距离| &gt; 防抖距离）
    /// 才更新稳定侧。稳定侧翻转时，从最近的点对向前回溯，找到真正发生符号变化的一对采样点，
    /// 用这对点的运动线段与计数线求交；交点必须落在线段范围内（从端点外经过不计数）。
    /// 保留最近若干采样点，避免人员沿平行方向走远后旧锚点求交落到线段外而漏计。
    /// </summary>
    private LineCrossing? UpdateLineSide(TrackState state, LineKind kind, int inside_sign, PixelPoint foot)
    {
        IReadOnlyList<PixelPoint> line = kind == LineKind.Inner ? door.InnerLine : door.OuterLine;
        List<LineSample> samples = kind == LineKind.Inner ? state.InnerSamples : state.OuterSamples;
        float inside_distance = GetInsideDistance(line, inside_sign, foot);
        int side = inside_distance > line_debounce_px ? 1 : inside_distance < -line_debounce_px ? -1 : 0;
        int previous_side = kind == LineKind.Inner ? state.InnerSide : state.OuterSide;
        samples.Add(new LineSample(foot, inside_distance));

        if (previous_side == 0)
        {
            if (side != 0)
            {
                SetSide(state, kind, side);
                samples.Clear();
                samples.Add(new LineSample(foot, inside_distance));
            }
            else
            {
                TrimSamples(samples);
            }
            return null;
        }
        if (side == 0 || side == previous_side)
        {
            TrimSamples(samples);
            return null;
        }

        LineCrossing? crossing = null;
        for (int index = samples.Count - 1; index >= 1; index--)
        {
            LineSample previous_sample = samples[index - 1];
            LineSample current_sample = samples[index];
            if (MathF.Sign(previous_sample.InsideDistance) == MathF.Sign(current_sample.InsideDistance)) continue;
            if (!GeometryHelper.TryIntersectSegments(line[0], line[1], previous_sample.Point, current_sample.Point,
                    out PixelPoint point, out _, out _)) continue;
            float motion_parameter = GetMotionParameter(state.LastFoot, foot, point);
            crossing = new LineCrossing(kind, previous_side, side, motion_parameter, point);
            break;
        }

        SetSide(state, kind, side);
        samples.Clear();
        samples.Add(new LineSample(foot, inside_distance));
        return crossing;
    }

    private static float GetMotionParameter(PixelPoint from, PixelPoint to, PixelPoint point)
    {
        float delta_x = to.X - from.X;
        float delta_y = to.Y - from.Y;
        float length_squared = delta_x * delta_x + delta_y * delta_y;
        if (length_squared < 1e-6f) return 0f;
        float t = ((point.X - from.X) * delta_x + (point.Y - from.Y) * delta_y) / length_squared;
        return Math.Clamp(t, 0f, 1f);
    }

    private static void TrimSamples(List<LineSample> samples)
    {
        const int MAX_SAMPLES = 30;
        while (samples.Count > MAX_SAMPLES) samples.RemoveAt(0);
    }

    private DoorEvent? ApplyCrossing(TrackKey track, TrackState state, LineCrossing crossing, DateTimeOffset time,
        long video_offset_ms, string? person_id, string? person_name)
    {
        if (door.CountMode == CountMode.SingleLine)
        {
            if (state.State != DoorCrossingState.Idle || crossing.Line != LineKind.Inner) return null;
            DoorDirection direction = crossing.ToSide == 1 ? DoorDirection.Enter : DoorDirection.Exit;
            return Confirm(track, state, direction, crossing.Point, time, video_offset_ms, person_id, person_name);
        }

        switch (state.State)
        {
            case DoorCrossingState.Idle:
                if (crossing.Line == LineKind.Inner && crossing.FromSide == 1 && crossing.ToSide == -1)
                {
                    state.State = DoorCrossingState.CrossedInnerLine;
                    state.StateChangedAt = time;
                    state.HasCrossedInnerLine = true;
                }
                else if (crossing.Line == LineKind.Outer && crossing.FromSide == -1 && crossing.ToSide == 1)
                {
                    state.State = DoorCrossingState.CrossedOuterLine;
                    state.StateChangedAt = time;
                    state.HasCrossedOuterLine = true;
                }
                return null;

            case DoorCrossingState.CrossedInnerLine:
                if (crossing.Line == LineKind.Outer && crossing.FromSide == 1 && crossing.ToSide == -1)
                    return Confirm(track, state, DoorDirection.Exit, crossing.Point, time, video_offset_ms, person_id, person_name);
                if (crossing.Line == LineKind.Inner && crossing.FromSide == -1 && crossing.ToSide == 1)
                    ResetToIdle(state, time);
                return null;

            case DoorCrossingState.CrossedOuterLine:
                if (crossing.Line == LineKind.Inner && crossing.FromSide == -1 && crossing.ToSide == 1)
                    return Confirm(track, state, DoorDirection.Enter, crossing.Point, time, video_offset_ms, person_id, person_name);
                if (crossing.Line == LineKind.Outer && crossing.FromSide == 1 && crossing.ToSide == -1)
                    ResetToIdle(state, time);
                return null;

            default:
                return null;
        }
    }

    private static void ResetToIdle(TrackState state, DateTimeOffset time)
    {
        state.State = DoorCrossingState.Idle;
        state.StateChangedAt = time;
        state.HasCrossedInnerLine = false;
        state.HasCrossedOuterLine = false;
    }

    private DoorEvent Confirm(TrackKey track, TrackState state, DoorDirection direction, PixelPoint point,
        DateTimeOffset time, long video_offset_ms, string? person_id, string? person_name)
    {
        // 双线勾选反转后，内侧→外侧仍走同一套步序，但最终确认的进入/离开方向互换。
        if (door.CountMode == CountMode.DoubleLine && door.IsDirectionReversed)
            direction = direction == DoorDirection.Enter ? DoorDirection.Exit : DoorDirection.Enter;
        state.State = direction == DoorDirection.Enter ? DoorCrossingState.EnterConfirmed : DoorCrossingState.ExitConfirmed;
        state.StateChangedAt = time;
        state.HasCrossedInnerLine = true;
        state.HasCrossedOuterLine = true;
        state.LastConfirmedDirection = direction;

        return new DoorEvent
        {
            EventId = EventIdentity.Create("DE", door.DoorId, track.CameraId, track.SessionId,
                track.TrackId.ToString(), direction.ToString(), time.ToString("O"), video_offset_ms.ToString()),
            SessionId = track.SessionId,
            CameraId = track.CameraId,
            DoorId = door.DoorId,
            DoorName = door.DoorName,
            TrajectoryId = track.TrajectoryId,
            TrackId = track.TrackId,
            PersonId = person_id,
            PersonName = person_name,
            Direction = direction,
            EventTime = time,
            VideoOffsetMs = video_offset_ms,
            IsConfirmed = true,
            ConfigVersion = door.ConfigVersion,
            CrossingX = point.X,
            CrossingY = point.Y
        };
    }

    private DoorReviewRecord CreateReview(TrackKey track, DoorCrossingState state, DateTimeOffset time,
        long video_offset_ms, string reason, PixelPoint position)
    {
        return new DoorReviewRecord
        {
            ReviewId = EventIdentity.Create("DR", door.DoorId, track.CameraId, track.SessionId,
                track.TrackId.ToString(), state.ToString(), time.ToString("O")),
            SessionId = track.SessionId,
            CameraId = track.CameraId,
            DoorId = door.DoorId,
            TrajectoryId = track.TrajectoryId,
            TrackId = track.TrackId,
            State = state,
            Time = time,
            VideoOffsetMs = video_offset_ms,
            Reason = reason,
            PositionX = position.X,
            PositionY = position.Y,
            IsResolved = false
        };
    }

    /// <summary>脚底点已离开边界带（两条线都超过重置距离，且在一致的一侧）时才允许下一次计数。</summary>
    private bool IsClearOfBoundary(TrackState state, PixelPoint foot)
    {
        float inner_distance = GeometryHelper.SignedDistance(door.InnerLine[0], door.InnerLine[1], foot) * inside_sign_inner;
        if (door.CountMode == CountMode.SingleLine)
            return MathF.Abs(inner_distance) >= boundary_reset_px;

        float outer_distance = GeometryHelper.SignedDistance(door.OuterLine[0], door.OuterLine[1], foot) * inside_sign_outer;
        bool is_inside_both = inner_distance >= boundary_reset_px && outer_distance >= boundary_reset_px;
        bool is_outside_both = inner_distance <= -boundary_reset_px && outer_distance <= -boundary_reset_px;
        return is_inside_both || is_outside_both;
    }
}

/// <summary>DoorCounter 一次更新的输出：确认事件与待复核记录。</summary>
public sealed class DoorCounterResult
{
    public List<DoorEvent> Events { get; } = new();
    public List<DoorReviewRecord> Reviews { get; } = new();
}

