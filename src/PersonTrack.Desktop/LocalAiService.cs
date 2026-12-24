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

        using HttpClient client = new() { BaseAddress = new Uri(DesktopSettings.DEFAULT_AI_URL) };
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        try
        {
            services.ReportStatus("正在检查本地 AI 服务…");
            if (await IsReadyAsync(client, timeout.Token))
            {
                services.ReportStatus("已连接现有 AI 服务");
                return;
            }

            timeout.Token.ThrowIfCancellationRequested();
            services.ReportStatus("正在启动本地 AI 服务…");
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
                if (await IsReadyAsync(client, timeout.Token))
                {
                    services.ReportStatus("本地 AI 服务已就绪");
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
            services.ReportStatus("AI 服务异常，请检查依赖安装结果及日志：" + reason.Split('\n')[0]);
            LogError(exception);
        }
    }

    private static async Task<bool> IsReadyAsync(HttpClient client, CancellationToken token)
    {
        try
        {
            using HttpResponseMessage response = await client.GetAsync("/health", token);
            response.EnsureSuccessStatusCode();
            JsonElement health = await response.Content.ReadFromJsonAsync<JsonElement>(token);
            if (health.GetProperty("service").GetString() != "PersonTrack.AI" ||
                health.GetProperty("status").GetString() != "ok")
                throw new InvalidOperationException("8765 端口未返回正常的 PersonTrack.AI 状态。");
            return true;
        }
        catch (HttpRequestException exception) when (exception.InnerException is System.Net.Sockets.SocketException
        { SocketErrorCode: System.Net.Sockets.SocketError.ConnectionRefused })
        {
            return false;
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
