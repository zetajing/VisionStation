using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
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
    public string TrackerConfig { get; set; } = "botsort.yaml";
}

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
        catch (TaskCanceledException) { return false; }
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
        await socket.ConnectAsync(builder.Uri, cancellation_token);
        byte[] buffer = new byte[64 * 1024];
        using MemoryStream message = new();
        long received_frames = 0;
        while (!cancellation_token.IsCancellationRequested)
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellation_token);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                cancellation_token.ThrowIfCancellationRequested();
                throw new InvalidDataException("AI 连接提前关闭，未收到任务完成确认，分析记录可能不完整。");
            }
            message.Write(buffer, 0, result.Count);
            if (!result.EndOfMessage) continue;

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

