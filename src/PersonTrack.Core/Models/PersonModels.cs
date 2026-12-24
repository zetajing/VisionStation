namespace PersonTrack.Core.Models;

/// <summary>人员身份识别状态。第一版固定为 Disabled，不采集人脸特征。</summary>
public enum IdentityStatus
{
    Disabled = 0,
    Unknown = 1,
    Pending = 2,
    Confirmed = 3,
    Conflict = 4
}

/// <summary>AI 服务返回的单个人员检测及追踪结果。坐标均为原始视频像素。</summary>
public sealed class PersonResult
{
    public string CameraId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public int TrackId { get; set; }
    public string? PersonId { get; set; }
    public string? PersonName { get; set; }
    public IdentityStatus IdentityStatus { get; set; } = IdentityStatus.Disabled;
    public float? FaceSimilarity { get; set; }
    public BoundingBox BoundingBox { get; set; }
    public DateTimeOffset VideoTime { get; set; }
    public float Confidence { get; set; } = 1f;

    public PixelPoint FootPoint => BoundingBox.FootPoint;
}

/// <summary>AI 服务按帧输出的追踪结果。</summary>
public sealed class PersonFrame
{
    public string CameraId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public long FrameIndex { get; set; }
    public DateTimeOffset VideoTime { get; set; }
    public long VideoOffsetMs { get; set; }
    public int FrameWidth { get; set; }
    public int FrameHeight { get; set; }
    public double ProcessingFps { get; set; }
    /// <summary>首帧推理验证后的实际设备，旧版本服务未提供时为空。</summary>
    public string InferenceDevice { get; set; } = "";
    public List<PersonResult> Persons { get; set; } = new();
}

/// <summary>临时追踪键。摄像头重连后 SessionId 改变，旧会话的轨迹不会混入新会话。</summary>
public readonly record struct TrackKey(string CameraId, string SessionId, int TrackId)
{
    public string TrajectoryId => CameraId + "-" + SessionId + "-TR" + TrackId.ToString("D5");
}

/// <summary>身份识别结果。第一版只使用 Disabled 状态。</summary>
public sealed class PersonIdentity
{
    public string? PersonId { get; set; }
    public string? PersonName { get; set; }
    public IdentityStatus Status { get; set; } = IdentityStatus.Disabled;
    public float? FaceSimilarity { get; set; }
}

/// <summary>预留的人脸身份识别接口。第一版不加载人脸模型，也不采集人脸特征。</summary>
public interface IPersonIdentityProvider
{
    string ProviderName { get; }
    bool IsEnabled { get; }
    PersonIdentity Identify(PersonResult person);
}

/// <summary>第一版使用的空身份提供器：始终返回 Disabled。</summary>
public sealed class DisabledIdentityProvider : IPersonIdentityProvider
{
    public string ProviderName => "Disabled";
    public bool IsEnabled => false;

    public PersonIdentity Identify(PersonResult person)
    {
        return new PersonIdentity { Status = IdentityStatus.Disabled };
    }
}

