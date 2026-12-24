using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

namespace PersonTrack.Desktop;

/// <summary>只管理本次桌面程序启动的 Python 进程，不接管用户已有的服务。</summary>
internal sealed class LocalAiService(ApplicationServices services) : IDisposable
{
    private readonly CancellationTokenSource _shutdown = new();
    private Process? _process;
    private volatile string _last_error = "";

    public async Task StartAsync()
    {
        if (services.Settings.AiServiceUrl?.TrimEnd('/') != DesktopSettings.DEFAULT_AI_URL) return;

        // 分析按钮和启动流程共用本次等待。提前点击时不重复启动 Python。
        TaskCompletionSource<bool> startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        services.LocalAiStartup = startup.Task;
        using HttpClient client = new() { BaseAddress = new Uri(DesktopSettings.DEFAULT_AI_URL) };
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        try
        {
            services.ReportAiStatus("正在检查本地 AI 服务…");
            JsonElement? health = await GetHealthAsync(client, timeout.Token);
            if (health.HasValue)
            {
                await WaitForModelAsync(client, health.Value, timeout);
                startup.TrySetResult(true);
                return;
            }

            timeout.Token.ThrowIfCancellationRequested();
            services.ReportAiStatus("正在启动本地 AI 服务…");
            _process = StartPython();
            // 持续读取，避免长时间运行时 Python 因错误输出管道写满而阻塞。
            _process.ErrorDataReceived += (_, args) =>
            {
                if (!string.IsNullOrWhiteSpace(args.Data)) _last_error = args.Data;
            };
            _process.BeginErrorReadLine();
            while (!_process.HasExited)
            {
                await Task.Delay(500, timeout.Token);
                health = await GetHealthAsync(client, timeout.Token);
                if (health.HasValue)
                {
                    await WaitForModelAsync(client, health.Value, timeout);
                    startup.TrySetResult(true);
                    await _process.WaitForExitAsync(_shutdown.Token);
                    break;
                }
            }
            _shutdown.Token.ThrowIfCancellationRequested();
            throw new InvalidOperationException($"Python 退出码 {_process.ExitCode}，{_last_error}");
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
        {
            // 关窗时终止启动检查，进程由 Dispose 回收。
        }
        catch (Exception exception)
        {
            StopPython();
            string reason = exception is OperationCanceledException ? "启动超时" : exception.Message;
            services.ReportAiStatus("AI 服务异常：" + reason.Split('\n')[0]);
            LogError(exception);
        }
        finally
        {
            // 初始化异常或退出时释放等待中的分析请求，不创建无效录像会话。
            startup.TrySetResult(false);
        }
    }

    private async Task WaitForModelAsync(HttpClient client, JsonElement health, CancellationTokenSource timeout)
    {
        // 旧服务没有预热状态，仍按原方式在首次分析时加载。
        if (!health.TryGetProperty("modelError", out _))
        {
            services.ReportAiStatus("已连接现有 AI 服务");
            return;
        }
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        if (!health.GetProperty("modelLoaded").GetBoolean())
            services.ReportAiStatus("AI 已连接，正在后台加载模型…");
        while (!health.GetProperty("modelLoaded").GetBoolean())
        {
            string? error = health.GetProperty("modelError").GetString();
            if (!string.IsNullOrWhiteSpace(error))
                throw new InvalidOperationException("模型加载失败：" + error);
            await Task.Delay(500, timeout.Token);
            health = await GetHealthAsync(client, timeout.Token)
                ?? throw new InvalidOperationException("加载模型时 AI 服务断开。");
        }
        timeout.CancelAfter(Timeout.InfiniteTimeSpan);
        services.ReportAiStatus("AI 模型已就绪 · " + health.GetProperty("inferenceDevice").GetString());
    }

    private static async Task<JsonElement?> GetHealthAsync(HttpClient client, CancellationToken token)
    {
        try
        {
            using HttpResponseMessage response = await client.GetAsync("/health", token);
            response.EnsureSuccessStatusCode();
            JsonElement health = await response.Content.ReadFromJsonAsync<JsonElement>(token);
            if (health.GetProperty("service").GetString() != "PersonTrack.AI" ||
                health.GetProperty("status").GetString() != "ok")
                throw new InvalidOperationException("8765 端口未返回正常的 PersonTrack.AI 状态。");
            return health;
        }
        catch (HttpRequestException exception) when (exception.InnerException is System.Net.Sockets.SocketException
        { SocketErrorCode: System.Net.Sockets.SocketError.ConnectionRefused })
        {
            return null;
        }
    }

    private static Process StartPython()
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "AI");
        string model = Path.Combine(directory, "models", "yolo11s.pt");
        if (!File.Exists(model)) throw new FileNotFoundException("缺少 AI 模型：" + model);
        string python = Path.GetFullPath(Path.Combine(directory, "..", "..", "python", "python.exe"));
        ProcessStartInfo start = new()
        {
            FileName = File.Exists(python) ? python : "python",
            WorkingDirectory = directory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            ArgumentList = { "main.py", "--host", "127.0.0.1", "--port", "8765", "--model", model }
        };
        return Process.Start(start) ?? throw new InvalidOperationException("无法启动 Python。");
    }

    private void LogError(Exception exception)
    {
        try
        {
            File.AppendAllText(Path.Combine(services.Paths.Logs, "ai-error.log"),
                $"{DateTimeOffset.Now:O} {exception}{Environment.NewLine}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            services.ReportStatus("AI 错误日志写入失败：" + error.Message);
        }
    }

    private void StopPython()
    {
        if (_process == null) return;
        try
        {
            if (!_process.HasExited) _process.Kill(entireProcessTree: true);
            if (!_process.WaitForExit(3000)) throw new TimeoutException("AI 进程退出超时。");
        }
        catch (Exception exception)
        {
            LogError(exception);
        }
        finally
        {
            _process.Dispose();
            _process = null;
        }
    }

    public void Dispose()
    {
        _shutdown.Cancel();
        StopPython();
        _shutdown.Dispose();
    }
}
