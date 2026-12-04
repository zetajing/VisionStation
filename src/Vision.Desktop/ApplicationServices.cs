using Vision.Algorithms;
using Vision.Core.Models;
using Vision.Core.Services;
using Vision.Infrastructure.Devices;
using Vision.Infrastructure.Samples;
using Vision.Infrastructure.Storage;

namespace Vision.Desktop;

/// <summary>集中组装依赖。首版使用普通构造函数，方便跟踪对象和调用链。</summary>
public sealed class ApplicationServices : IDisposable
{
    private sealed record RecipeSelection(string Id, int Version);
    private readonly InspectionStation camera_station;
    private readonly string devices_path;
    private readonly string selection_path;
    private CancellationTokenSource? live_stop;
    private TcpPlc? tcp;
    private Task? register_loop;
    private DeviceSettings device_settings = new();
    public AppPaths Paths { get; }
    public AppLog Log { get; }
    public RecipeRepository Recipes { get; }
    public SqliteResultStore Results { get; }
    public SimulatedPlcGateway Plc { get; }
    public InspectionStation Station { get; }
    public RecipeAlgorithm Algorithm { get; }
    public MvsCamera Camera { get; }
    public InspectionRecipe ActiveRecipe { get; private set; } = new();
    public bool IsOnline => live_stop is not null;
    public DeviceSettings DeviceSettings => device_settings.Copy();
    public event Action<InspectionRun>? LiveRunCompleted;
    public event Action<string>? LiveRunStarted;
    public event Action<string>? DeviceStatusChanged;

    public ApplicationServices(AppPaths paths)
    {
        Paths = paths;
        Log = new AppLog(paths);
        Recipes = new RecipeRepository(paths);
        Results = new SqliteResultStore(paths);
        Plc = new SimulatedPlcGateway();
        Algorithm = new RecipeAlgorithm(Paths.Models);
        Camera = new MvsCamera(() => DeviceSettings, message => Log.Write(message));
        Station = new InspectionStation(new FileImageSource(), Algorithm, Results, Plc);
        camera_station = new InspectionStation(Camera, Algorithm, Results, Plc);
        devices_path = Path.Combine(paths.Root, "devices.json");
        selection_path = Path.Combine(paths.Root, "active-recipe.json");
    }

    public async Task InitializeAsync()
    {
        await Results.InitializeAsync();
        SampleImageGenerator.EnsureCreated(Paths);
        IReadOnlyList<InspectionRecipe> recipes = await Recipes.ReadAllAsync();
        InspectionRecipe? washer = recipes.FirstOrDefault(recipe => recipe.Id == "washer-count");
        if (washer is null && recipes.Count == 0)
            washer = await Recipes.PublishAsync(new InspectionRecipe());
        if (!recipes.Any(recipe => recipe.Id == "circlip"))
        {
            await Recipes.PublishAsync(new InspectionRecipe
            {
                Id = "circlip", Name = "卡簧孔距检测", Algorithm = AlgorithmKind.Circlip
            });
        }
        RecipeSelection? selected = AtomicJson.Read<RecipeSelection>(selection_path);
        ActiveRecipe = recipes.FirstOrDefault(recipe =>
            selected is not null && recipe.Id == selected.Id && recipe.Version == selected.Version)
            ?? washer ?? recipes[0];
        device_settings = AtomicJson.Read<DeviceSettings>(devices_path) ?? new DeviceSettings();
        Log.Write("程序启动为离线模式，需手动开启相机与 PLC。");
    }

    public void ActivateRecipe(InspectionRecipe recipe)
    {
        if (IsOnline && (recipe.Id != ActiveRecipe.Id || recipe.Version != ActiveRecipe.Version))
            throw new InvalidOperationException("请先停止联机再切换配方。");
        recipe.Validate();
        AtomicJson.Write(selection_path, new RecipeSelection(recipe.Id, recipe.Version));
        ActiveRecipe = recipe.Copy();
    }

    public void SaveDevices(DeviceSettings settings)
    {
        if (IsOnline)
            throw new InvalidOperationException("请先停止联机再修改设备。");
        AtomicJson.Write(devices_path, settings);
        device_settings = settings.Copy();
    }

    public async Task StartLiveAsync(DeviceSettings settings)
    {
        if (IsOnline || Station.State != StationState.Ready)
            throw new InvalidOperationException("请先结束当前检测或停止联机。");
        settings.ValidatePlc();
        settings.ValidateCamera();
        ActiveRecipe.Validate();
        SaveDevices(settings);
        CancellationTokenSource run_stop = new();
        live_stop = run_stop;
        try
        {
            ReportStatus("正在连接海康相机");
            await Task.Run(() => Camera.Prepare(settings, run_stop.Token), run_stop.Token);
            PlcCycles cycles = new(Paths, Results, settings, RunLiveAsync, ReportError);
            if (settings.Protocol == PlcProtocol.Tcp)
            {
                tcp = new TcpPlc(settings, cycles, ReportStatus, ReportError);
                await tcp.StartAsync(run_stop.Token);
            }
            else
            {
                RegisterPlc register = new(settings, cycles, ReportStatus, ReportError);
                ReportStatus($"正在连接 {settings.Protocol}");
                register_loop = Task.Run(() => register.RunAsync(run_stop.Token));
            }
        }
        catch
        {
            await StopLiveAsync();
            throw;
        }
    }

    public async Task StopLiveAsync()
    {
        CancellationTokenSource? stopping = live_stop;
        if (stopping is null) return;
        await stopping.CancelAsync();
        try
        {
            if (tcp is not null) await tcp.StopAsync();
            if (register_loop is not null) await register_loop;
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            Log.Write("联机任务已取消。");
        }
        finally
        {
            tcp?.Dispose();
            tcp = null;
            register_loop = null;
            live_stop = null;
            stopping.Dispose();
            await Task.Run(Camera.Disconnect);
            ReportStatus("离线");
        }
    }

    public async Task<InspectionRun> RunCameraManualAsync(DeviceSettings settings, CancellationToken token)
    {
        SaveDevices(settings);
        return await RunCameraAsync(Guid.NewGuid().ToString("N"), "相机手动", token);
    }

    private async Task<InspectionRun> RunLiveAsync(string request_id, CancellationToken token)
    {
        LiveRunStarted?.Invoke(request_id);
        InspectionRun result = await RunCameraAsync(request_id, "PLC " + device_settings.Protocol, token);
        try { LiveRunCompleted?.Invoke(result); }
        catch (Exception error) { ReportError(error); }
        return result;
    }

    private async Task<InspectionRun> RunCameraAsync(string request_id, string source, CancellationToken token)
    {
        if (camera_station.State == StationState.Faulted)
            camera_station.ResetFault();
        InspectionRequest request = new() { RequestId = request_id, Trigger = source };
        return await camera_station.RunAsync(request, ActiveRecipe, token).ConfigureAwait(false);
    }

    private void ReportStatus(string status) => DeviceStatusChanged?.Invoke(status);
    private void ReportError(Exception error)
    {
        try { Log.Write("设备通讯异常", error); }
        catch (Exception log_error)
        {
            ReportStatus($"设备异常：{error.Message}。日志写入失败：{log_error.Message}");
        }
    }

    public void Dispose()
    {
        StopLiveAsync().ConfigureAwait(false).GetAwaiter().GetResult();
        Camera.Dispose();
        Algorithm.Dispose();
    }
}
