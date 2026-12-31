using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using PersonTrack.Core.Models;
using PersonTrack.Desktop.Vision;

namespace PersonTrack.Tests;

/// <summary>用本机最小 WebSocket 服务验证 StreamFramesAsync 的读取缓冲、完成、取消和错误传递。</summary>
public sealed class VisionStreamTests : IDisposable
{
    private readonly VisionClient _client;
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _deadline = new(TimeSpan.FromSeconds(10));

    public VisionStreamTests()
    {
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        int port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _client = new VisionClient("http://127.0.0.1:" + port);
    }

    private async Task RunServerAsync(Func<WebSocket, CancellationToken, Task> handler)
    {
        using TcpClient peer = await _listener.AcceptTcpClientAsync(_deadline.Token);
        NetworkStream stream = peer.GetStream();
        string request = await ReadRequestAsync(stream, _deadline.Token);
        string key_line = request.Split("\r\n")
            .First(line => line.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase));
        string key = key_line.Split(':', 2)[1].Trim();
        string accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(
            key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
        string response = "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
            + "Sec-WebSocket-Accept: " + accept + "\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(response), _deadline.Token);
        using WebSocket server = WebSocket.CreateFromStream(stream, true, null, Timeout.InfiniteTimeSpan);
        await handler(server, _deadline.Token);
    }

    private static async Task<string> ReadRequestAsync(Stream stream, CancellationToken cancellation_token)
    {
        StringBuilder builder = new();
        byte[] one = new byte[1];
        while (!builder.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            int read = await stream.ReadAsync(one, cancellation_token);
            if (read == 0) throw new IOException("WebSocket 握手前连接已关闭。");
            builder.Append((char)one[0]);
        }
        return builder.ToString();
    }

    private static Task SendAsync(WebSocket socket, string message, CancellationToken cancellation_token)
    {
        ArraySegment<byte> bytes = new(Encoding.UTF8.GetBytes(message));
        return socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellation_token);
    }

    [TestCase]
    public async Task CheckStreamCompletesAsync()
    {
        Task server = RunServerAsync(async (socket, token) =>
        {
            await SendAsync(socket, """{"type":"frame"}""", token);
            await SendAsync(socket, """{"type":"frame"}""", token);
            await SendAsync(socket, """{"type":"finished","status":"completed","frames":2}""", token);
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", token);
        });
        int count = 0;
        await foreach (PersonFrame frame in _client.StreamFramesAsync("task", _deadline.Token))
            count++;
        Check.Equal(2, count);
        await server;
    }

    [TestCase]
    public async Task CheckStreamErrorAsync()
    {
        Task server = RunServerAsync(async (socket, token) =>
        {
            await SendAsync(socket, """{"type":"frame"}""", token);
            await SendAsync(socket, """{"type":"error","code":"analysis_failed","message":"模拟失败"}""", token);
            await SendAsync(socket, """{"type":"finished","status":"failed","frames":1}""", token);
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", token);
        });
        int count = 0;
        try
        {
            await foreach (PersonFrame frame in _client.StreamFramesAsync("task", _deadline.Token))
                count++;
        }
        catch (InvalidOperationException error) when (error.Message.Contains("模拟失败"))
        {
            Check.Equal(1, count);
            await server;
            return;
        }
        throw new InvalidOperationException("应把服务端错误交给调用方。");
    }

    [TestCase]
    public async Task CheckStreamCancellationAsync()
    {
        Task server = RunServerAsync(async (socket, token) =>
        {
            await SendAsync(socket, """{"type":"frame"}""", token);
            try { await Task.Delay(Timeout.Infinite, token); }
            catch (OperationCanceledException) { }
        });
        using CancellationTokenSource cancel = new(TimeSpan.FromMilliseconds(300));
        int count = 0;
        try
        {
            await foreach (PersonFrame frame in _client.StreamFramesAsync("task", cancel.Token))
                count++;
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            Check.Equal(1, count);
            _deadline.Cancel();
            try { await server; }
            catch (OperationCanceledException) { }
            return;
        }
        throw new InvalidOperationException("取消后未结束枚举。");
    }

    public void Dispose()
    {
        _client.Dispose();
        _listener.Stop();
        _deadline.Dispose();
    }
}