namespace PersonTrack.Core.Models;

public enum DoorDirection
{
    Enter = 1,
    Exit = 2
}

/// <summary>门禁计数状态机步序，数值与设计文档保持一致，便于现场对照调试。</summary>
public enum DoorCrossingState
{
    Idle = 0,
    CrossedInnerLine = 10,
    CrossedOuterLine = 20,
    ExitConfirmed = 30,
    EnterConfirmed = 40,
    WaitingForReset = 50,
    Uncertain = 90
}

/// <summary>确认后的进出事件。EventId 由会话、门、轨迹、方向和视频时间确定，重复写库会被唯一键拒绝。</summary>
public sealed class DoorEvent
{
    public string EventId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public string CameraId { get; set; } = "";
    public string DoorId { get; set; } = "";
    public string DoorName { get; set; } = "";
    public string TrajectoryId { get; set; } = "";
    public int TrackId { get; set; }
    public string? PersonId { get; set; }
    public string? PersonName { get; set; }
    public DoorDirection Direction { get; set; }
    public DateTimeOffset EventTime { get; set; }
    public long VideoOffsetMs { get; set; }
    public string SnapshotPath { get; set; } = "";
    public bool IsConfirmed { get; set; } = true;
    public int ConfigVersion { get; set; }
    public float CrossingX { get; set; }
    public float CrossingY { get; set; }
}

public enum AreaEventKind
{
    Enter = 1,
    Exit = 2
}

/// <summary>多边形区域进入或离开事件。Exit 事件带本次区域停留时间 DwellMs。</summary>
public sealed class AreaEvent
{
    public string EventId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public string CameraId { get; set; } = "";
    public string AreaId { get; set; } = "";
    public string AreaName { get; set; } = "";
    public string TrajectoryId { get; set; } = "";
    public int TrackId { get; set; }
    public TrackKey Track => new(CameraId, SessionId, TrackId);
    public string? PersonId { get; set; }
    public string? PersonName { get; set; }
    public AreaEventKind Kind { get; set; }
    public DateTimeOffset EventTime { get; set; }
    public long VideoOffsetMs { get; set; }
    public double DwellMs { get; set; }
    public float PositionX { get; set; }
    public float PositionY { get; set; }
}

public enum JourneyStatus
{
    Moving = 0,
    Completed = 1,
    Returned = 2,
    Interrupted = 3,
    NeedsReview = 4
}

/// <summary>一次从来源区域离开到到达目标区域的行程。ToAreaId 为空表示未知或追踪中断。</summary>
public sealed class JourneyRecord
{
    public string JourneyId { get; set; } = "";
    public string TrajectoryId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public string CameraId { get; set; } = "";
    public int TrackId { get; set; }
    public string? PersonId { get; set; }
    public string? FromAreaId { get; set; }
    public string FromAreaName { get; set; } = "";
    public string? ToAreaId { get; set; }
    public string ToAreaName { get; set; } = "";
    public DateTimeOffset LeaveTime { get; set; }
    public DateTimeOffset? ArriveTime { get; set; }
    public long DurationMs { get; set; }
    public JourneyStatus Status { get; set; } = JourneyStatus.Moving;
    public string? LeaveEventId { get; set; }
    public string? EnterEventId { get; set; }
}

public enum TrackEventKind
{
    Appeared = 1,
    Lost = 2,
    Recovered = 3
}

/// <summary>人员出现、丢失或恢复追踪的会话事件。</summary>
public sealed class TrackEvent
{
    public string EventId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public string CameraId { get; set; } = "";
    public int TrackId { get; set; }
    public string TrajectoryId { get; set; } = "";
    public TrackEventKind Kind { get; set; }
    public DateTimeOffset EventTime { get; set; }
    public long VideoOffsetMs { get; set; }
    public float PositionX { get; set; }
    public float PositionY { get; set; }
}

/// <summary>半程穿越超时或追踪丢失等需要人工复核的记录，不参与自动计数。</summary>
public sealed class DoorReviewRecord
{
    public string ReviewId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public string CameraId { get; set; } = "";
    public string DoorId { get; set; } = "";
    public string TrajectoryId { get; set; } = "";
    public int TrackId { get; set; }
    public DoorCrossingState State { get; set; }
    public DateTimeOffset Time { get; set; }
    public long VideoOffsetMs { get; set; }
    public string Reason { get; set; } = "";
    public float PositionX { get; set; }
    public float PositionY { get; set; }
    public bool IsResolved { get; set; }
}

/// <summary>按轨迹保存间隔抽样的轨迹点，写入 TrajectoryPoint 表。</summary>
public sealed class TrajectorySample
{
    public TrackKey Key { get; set; }
    public DateTimeOffset VideoTime { get; set; }
    public long VideoOffsetMs { get; set; }
    public PixelPoint Foot { get; set; }
    public BoundingBox Box { get; set; }
}

/// <summary>界面显示用的当前人员快照，不直接入库。</summary>
public sealed class TrackSnapshot
{
    public TrackKey Key { get; set; }
    public DateTimeOffset FirstSeenAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public PixelPoint Foot { get; set; }
    public BoundingBox Box { get; set; }
    public List<PixelPoint> Trail { get; set; } = new();
    public bool IsLost { get; set; }
    public IdentityStatus IdentityStatus { get; set; }
    public string? PersonId { get; set; }
    public string? PersonName { get; set; }
    public float? FaceSimilarity { get; set; }
    public List<string> CurrentAreaIds { get; set; } = new();
    public string? FromAreaId { get; set; }
    public string? ToAreaId { get; set; }
    public JourneyStatus? JourneyStatus { get; set; }
}

/// <summary>一帧处理后产生的全部事件，供界面刷新与 SQLite 落库。</summary>
public sealed class FrameAnalysisResult
{
    public List<DoorEvent> DoorEvents { get; } = new();
    public List<AreaEvent> AreaEvents { get; } = new();
    public List<JourneyRecord> Journeys { get; } = new();
    public List<TrackEvent> TrackEvents { get; } = new();
    public List<DoorReviewRecord> Reviews { get; } = new();
    public List<TrajectorySample> TrajectorySamples { get; } = new();
    public List<AnalysisLogEntry> Logs { get; } = new();
}

/// <summary>门禁状态机对外提供的调试快照，对应设计文档中的步序、已穿越标志、等待时间与脚底坐标。</summary>
public sealed class DoorStateSnapshot
{
    public string DoorId { get; set; } = "";
    public string DoorName { get; set; } = "";
    public TrackKey Track { get; set; }
    public DoorCrossingState State { get; set; }
    public bool HasCrossedInnerLine { get; set; }
    public bool HasCrossedOuterLine { get; set; }
    public double ElapsedSinceStateChangeMs { get; set; }
    public PixelPoint Foot { get; set; }
    public PixelPoint PreviousFoot { get; set; }
    public int InnerSide { get; set; }
    public int OuterSide { get; set; }
    public DoorDirection? LastConfirmedDirection { get; set; }
}

