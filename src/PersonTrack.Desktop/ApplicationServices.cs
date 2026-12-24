using System.Text.Json;
using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;
using PersonTrack.Infrastructure.Storage;

namespace PersonTrack.Desktop;

/// <summary>界面之外的应用级配置：追踪参数与 Python AI 服务地址。</summary>
public sealed class DesktopSettings
{
    public PersonTrackSettings Tracking { get; set; } = new();
    internal const string DEFAULT_AI_URL = "http://127.0.0.1:8765";
    public string AiServiceUrl { get; set; } = DEFAULT_AI_URL;
}

/// <summary>集中组装数据目录、数据库、配置和追踪引擎，界面只调用这里的方法。</summary>
public sealed class ApplicationServices : IDisposable
{
    private static readonly JsonSerializerOptions JSON_OPTIONS = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public event Action<string>? StatusChanged;
    internal event Action<string>? AiStatusChanged;
    internal Task<bool> LocalAiStartup { get; set; } = Task.FromResult(true);
    internal string AiStatus { get; private set; } = "AI 服务：未分析";

    internal void ReportAiStatus(string message)
    {
        AiStatus = message;
        AiStatusChanged?.Invoke(message);
        ReportStatus(message);
    }

    public PersonTrackPaths Paths { get; }
    public PersonTrackDatabase Database { get; }
    public PersonTrackRecorder Recorder { get; }
    public DesktopSettings Settings { get; private set; } = new();
    public List<CameraConfig> Cameras { get; private set; } = new();
    public List<AreaConfig> Areas { get; private set; } = new();
    public List<DoorConfig> Doors { get; private set; } = new();

    public ApplicationServices(PersonTrackPaths paths)
    {
        Paths = paths;
        Database = new PersonTrackDatabase(paths.Database);
        Recorder = new PersonTrackRecorder(Database);
    }

    public async Task InitializeAsync()
    {
        await Database.InitializeAsync();
        LoadSettings();
        await ReloadConfigurationAsync();
        if (Cameras.Count == 0)
        {
            await Database.SaveCameraAsync(new CameraConfig
            {
                CameraId = "Camera01",
                CameraName = "摄像头01",
                SourceType = "LocalFile",
                SourcePath = ""
            });
            await ReloadConfigurationAsync();
        }
    }

    public async Task ReloadConfigurationAsync()
    {
        Cameras = (await Database.ReadCamerasAsync()).ToList();
        Areas = (await Database.ReadAreasAsync()).ToList();
        Doors = (await Database.ReadDoorsAsync()).ToList();
    }

    public PersonAnalysisEngine CreateEngine(string camera_id)
    {
        return new PersonAnalysisEngine(
            Areas.Where(area => area.CameraId == camera_id),
            Doors.Where(door => door.CameraId == camera_id),
            Settings.Tracking);
    }

    public string SettingsPath => Paths.SettingsFile;

    public void LoadSettings()
    {
        try
        {
            if (!File.Exists(Paths.SettingsFile))
            {
                Settings = new DesktopSettings();
                return;
            }
            DesktopSettings? loaded = JsonSerializer.Deserialize<DesktopSettings>(
                File.ReadAllText(Paths.SettingsFile), JSON_OPTIONS);
            if (loaded is null)
            {
                Settings = new DesktopSettings();
                return;
            }
            loaded.Tracking ??= new PersonTrackSettings();
            loaded.Tracking.Validate();
            Settings = loaded;
        }
        catch (Exception exception) when (exception is JsonException or IOException or ArgumentException)
        {
            // 配置损坏时退回默认值，但把原因写入日志，便于现场排查。
            Settings = new DesktopSettings();
            File.AppendAllText(Path.Combine(Paths.Logs, "settings-error.log"),
                DateTimeOffset.Now.ToString("O") + " 读取设置失败，已使用默认值：" + exception + Environment.NewLine);
        }
    }

    public void SaveSettings()
    {
        Settings.Tracking.Validate();
        string temporary = Paths.SettingsFile + ".tmp-" + Guid.NewGuid().ToString("N");
        File.WriteAllText(temporary, JsonSerializer.Serialize(Settings, JSON_OPTIONS));
        File.Move(temporary, Paths.SettingsFile, overwrite: true);
    }

    public void ReportStatus(string message) => StatusChanged?.Invoke(message);

    public void Dispose()
    {
        // 数据库连接都是按调用打开的短连接，不需要在这里释放；保留接口供后续增加后台任务。
    }
}

