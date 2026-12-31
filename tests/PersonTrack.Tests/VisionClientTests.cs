using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using PersonTrack.Desktop.Vision;

namespace PersonTrack.Tests;

/// <summary>用本机回环连接验证真实的 WebSocket 读取、超时与取消。</summary>
public sealed class VisionClientTests : IDisposable
{
    private readonly VisionClient _client = new("http://127.0.0.1")
    {
        FirstFrameTimeout = TimeSpan.FromMilliseconds(300),
        FrameTimeout = TimeSpan.FromMilliseconds(200)
    };

    private readonly CancellationTokenSource _deadline = new(TimeSpan.FromSeconds(5));
    private readonly TcpClient _sender = new();
    private readonly TcpClient _receiver;
    private readonly WebSocket _server;
    private readonly WebSocket _socket;

    public VisionClientTests()
    {
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        _sender.Connect((IPEndPoint)listener.LocalEndpoint);
        _receiver = listener.AcceptTcpClient();
        _server = WebSocket.CreateFromStream(_sender.GetStream(), true, null, Timeout.InfiniteTimeSpan);
        _socket = WebSocket.CreateFromStream(_receiver.GetStream(), false, null, Timeout.InfiniteTimeSpan);
    }

    private Task SendAsync(string message, bool is_complete = true)
    {
        ArraySegment<byte> bytes = new(Encoding.UTF8.GetBytes(message));
        return _server.SendAsync(bytes, WebSocketMessageType.Text, is_complete, _deadline.Token);
    }

    private async Task<int> CountFramesAsync()
    {
        int count = 0;
        await foreach (var frame in _client.ReadFramesAsync(_socket, _deadline.Token))
            count++;
        return count;
    }

    [TestCase]
    public async Task CheckFirstFrameTimeoutAsync()
    {
        await SendAsync("{", false);
        try { await CountFramesAsync(); }
        catch (TimeoutException error) when (error.Message.Contains("首帧")) { return; }
        throw new InvalidOperationException("不完整的首帧应超时。");
    }

    [TestCase]
    public async Task CheckNextFrameTimeoutAsync()
    {
        await SendAsync("""{"type":"frame"}""");
        try { await CountFramesAsync(); }
        catch (TimeoutException error) when (error.Message.Contains("下一帧")) { return; }
        throw new InvalidOperationException("缺少后续消息应超时。");
    }

    [TestCase]
    public async Task CheckCancellationAsync()
    {
        _deadline.CancelAfter(50);
        try { await CountFramesAsync(); }
        catch (OperationCanceledException) when (_deadline.IsCancellationRequested) { return; }
        throw new InvalidOperationException("未区分用户停止和超时。");
    }

    [TestCase]
    public async Task CheckStreamInterruptedAsync()
    {
        await SendAsync("""{"type":"error","code":"stream_interrupted","message":"断流"}""");
        try { await CountFramesAsync(); }
        catch (StreamInterruptedException error) when (error.Message == "断流") { return; }
        throw new InvalidOperationException("未识别可重连的网络流中断。");
    }

    [TestCase]
    public async Task CheckCompletionAsync()
    {
        await SendAsync("""{"type":"frame"}""");
        await SendAsync("""{"type":"finished","status":"completed","frames":1}""");
        Check.Equal(1, await CountFramesAsync());
    }

    [TestCase]
    public async Task CheckMissingFrameAsync()
    {
        await SendAsync("""{"type":"finished","status":"completed","frames":1}""");
        try { await CountFramesAsync(); }
        catch (InvalidDataException error) when (error.Message.Contains("帧数不一致")) { return; }
        throw new InvalidOperationException("丢帧不能标记为完成。");
    }

    [TestCase]
    public async Task CheckAbruptDisconnectAsync()
    {
        // 服务端没有发送关闭帧直接断开 TCP 时，应转换成明确的中文错误并保留原始异常。
        _server.Abort();
        try { await CountFramesAsync(); }
        catch (InvalidDataException error) when (error.Message.Contains("连接意外中断")
            && error.InnerException is WebSocketException) { return; }
        throw new InvalidOperationException("未识别异常断开。");
    }

    public void Dispose()
    {
        _socket.Dispose();
        _server.Dispose();
        _receiver.Dispose();
        _sender.Dispose();
        _deadline.Dispose();
        _client.Dispose();
    }
}
