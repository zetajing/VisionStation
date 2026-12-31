using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using PersonTrack.Core.Models;

namespace PersonTrack.Desktop.Vision;

/// <summary>POST /api/tasks 的请求体。字段名按 Python 服务的 camelCase 约定序列化。</summary>
public sealed class VisionTaskRequest
{
    public string CameraId { get; set; } = "Camera01";
    public string SessionId { get; set; } = "";
    public string Source { get; set; } = "";
    public long StartMs { get; set; }
    public long? EndMs { get; set; }
    public double Confidence { get; set; } = 0.35;
    public double AnalysisFps { get; set; } = 15;
    public int VideoConnectTimeoutMs { get; set; } = 5000;
    public string TrackerConfig { get; set; } = "botsort.yaml";
}

/// <summary>仅网络视频源中断时允许自动重新分析。</summary>
public sealed class StreamInterruptedException(string message) : IOException(message);

/// <summary>与 PersonTrack.AI 的 HTTP / WebSocket 通信。只传检测与追踪结果，不做计数。</summary>
public sealed class VisionClient : IDisposable
{
    private static readonly JsonSerializerOptions JSON_OPTIONS = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        // Python 按名称发送身份状态，未启用人脸识别时也会返回 "Disabled"。
        Converters = { new JsonStringEnumConverter<IdentityStatus>() }
    };

    private const int CONNECT_TIMEOUT_SECONDS = 15;
    // 界面或写库短暂卡顿时先缓存已收到的帧，避免停止读取 socket 导致服务端队列积压。
    private const int FRAME_BUFFER_CAPACITY = 512;
    // 模型最多预热 180 秒，另给网络源打开、读帧和首次推理留出时间。
    internal TimeSpan FirstFrameTimeout { get; set; } = TimeSpan.FromSeconds(330);
    internal TimeSpan FrameTimeout { get; set; } = TimeSpan.FromSeconds(75);

    private readonly HttpClient http;
    private readonly Uri base_uri;

    public VisionClient(string base_url)
    {
        if (string.IsNullOrWhiteSpace(base_url)) throw new ArgumentException("AI 服务地址不能为空。");
        if (!Uri.TryCreate(base_url.TrimEnd('/') + "/", UriKind.Absolute, out Uri? parsed))
            throw new ArgumentException("AI 服务地址无效：" + base_url);
        base_uri = parsed;
        http = new HttpClient { BaseAddress = base_uri, Timeout = TimeSpan.FromSeconds(15) };
    }

    public async Task<bool> CheckHealthAsync(CancellationToken cancellation_token)
    {
        try
        {
            using HttpResponseMessage response = await http.GetAsync("health", cancellation_token);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException) { return false; }
        catch (TaskCanceledException) when (!cancellation_token.IsCancellationRequested) { return false; }
    }

    public async Task<string> StartTaskAsync(VisionTaskRequest request, CancellationToken cancellation_token)
    {
        using HttpResponseMessage response = await http.PostAsJsonAsync("api/tasks", request, JSON_OPTIONS, cancellation_token);
        string body = await response.Content.ReadAsStringAsync(cancellation_token);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException("AI 服务拒绝任务（HTTP " + (int)response.StatusCode + "）：" + body);
        using JsonDocument document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("taskId").GetString()
            ?? throw new InvalidDataException("AI 服务没有返回 taskId。");
    }

    public async Task StopTaskAsync(string task_id, CancellationToken cancellation_token)
    {
        using HttpResponseMessage response = await http.PostAsync("api/tasks/" + task_id + "/stop", null, cancellation_token);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>逐帧返回人员坐标，收到服务端完成确认并核对帧数后才正常结束。</summary>
    public async IAsyncEnumerable<PersonFrame> StreamFramesAsync(string task_id,
        [EnumeratorCancellation] CancellationToken cancellation_token)
    {
        UriBuilder builder = new(base_uri)
        {
            Scheme = base_uri.Scheme == "https" ? "wss" : "ws",
            Path = base_uri.AbsolutePath.TrimEnd('/') + "/ws/tasks/" + task_id
        };
        using ClientWebSocket socket = new();
        using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation_token))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(CONNECT_TIMEOUT_SECONDS));
            try { await socket.ConnectAsync(builder.Uri, timeout.Token); }
            catch (OperationCanceledException) when (!cancellation_token.IsCancellationRequested)
            {
                throw new TimeoutException("连接 AI WebSocket 超时。");
            }
        }
        // 读 socket 与界面处理解耦：界面或写库卡顿时仍继续接收，服务端不会因发送阻塞而断开。
        Channel<PersonFrame> frames = Channel.CreateBounded<PersonFrame>(new BoundedChannelOptions(FRAME_BUFFER_CAPACITY)
        {
            SingleReader = true,
            SingleWriter = true,
            FullMode = BoundedChannelFullMode.Wait
        });
        using CancellationTokenSource reader_stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation_token);
        Task reader = Task.Run(() => ReadToChannelAsync(socket, frames.Writer, reader_stop.Token));
        try
        {
            await foreach (PersonFrame frame in frames.Reader.ReadAllAsync(cancellation_token))
                yield return frame;
        }
        finally
        {
            reader_stop.Cancel();
            await reader;
        }
    }

    private async Task ReadToChannelAsync(WebSocket socket, ChannelWriter<PersonFrame> writer,
        CancellationToken cancellation_token)
    {
        try
        {
            await foreach (PersonFrame frame in ReadFramesAsync(socket, cancellation_token))
                await writer.WriteAsync(frame, cancellation_token);
            writer.TryComplete();
        }
        catch (Exception error)
        {
            // 通过通道把异常交还给枚举端，保持原有异常类型和处理位置。
            writer.TryComplete(error);
        }
    }

    internal async IAsyncEnumerable<PersonFrame> ReadFramesAsync(WebSocket socket,
        [EnumeratorCancellation] CancellationToken cancellation_token)
    {
        byte[] buffer = new byte[64 * 1024];
        using MemoryStream message = new();
        long received_frames = 0;
        while (true)
        {
            // 同一条消息的分片共用截止时间，写库和界面处理不占用下一帧的时间。
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation_token);
            timeout.CancelAfter(received_frames == 0 ? FirstFrameTimeout : FrameTimeout);
            try
            {
                await ReadMessageAsync(socket, message, buffer, timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellation_token.IsCancellationRequested)
            {
                throw new TimeoutException(received_frames == 0 ? "等待 AI 首帧超时。" : "等待 AI 下一帧超时。");
            }
            catch (WebSocketException exception)
            {
                cancellation_token.ThrowIfCancellationRequested();
                throw new InvalidDataException("与 AI 服务的连接意外中断，未收到任务完成确认，分析记录可能不完整。", exception);
            }
            cancellation_token.ThrowIfCancellationRequested();
            timeout.CancelAfter(Timeout.Infinite);
            string text = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
            message.SetLength(0);
            string message_type = ReadStringProperty(text, "type");

            if (message_type == "frame")
            {
                PersonFrame frame = JsonSerializer.Deserialize<PersonFrame>(text, JSON_OPTIONS)
                    ?? throw new InvalidDataException("AI 返回了空的分析帧。");
                received_frames++;
                yield return frame;
            }
            else if (message_type == "error")
            {
                if (ReadStringProperty(text, "code") == "stream_interrupted")
                    throw new StreamInterruptedException(ReadStringProperty(text, "message"));
                throw new InvalidOperationException("AI 分析失败：" + ReadStringProperty(text, "message"));
            }
            else if (message_type == "finished")
            {
                // 服务端主动停止也会发送 finished，不能将部分数据标记为完整录像。
                string status = ReadStringProperty(text, "status");
                if (status == "stopped") throw new OperationCanceledException("AI 服务已停止任务。");
                if (status != "completed") throw new InvalidDataException("AI 任务未正常完成，状态：" + status);

                using JsonDocument document = JsonDocument.Parse(text);
                long expected_frames = document.RootElement.GetProperty("frames").GetInt64();
                if (received_frames != expected_frames)
                    throw new InvalidDataException($"分析帧数不一致，AI 处理 {expected_frames} 帧，收到 {received_frames} 帧。");
                yield break;
            }
            else throw new InvalidDataException("未知 AI 消息类型：" + message_type);
        }
    }

    private static async Task ReadMessageAsync(WebSocket socket, MemoryStream message, byte[] buffer,
        CancellationToken cancellation_token)
    {
        while (true)
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellation_token);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                cancellation_token.ThrowIfCancellationRequested();
                throw new InvalidDataException("AI 连接提前关闭，未收到任务完成确认，分析记录可能不完整。");
            }
            message.Write(buffer, 0, result.Count);
            if (result.EndOfMessage) return;
        }
    }

    private static string ReadStringProperty(string json, string name)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? "" : "";
    }

    public void Dispose() => http.Dispose();
}
