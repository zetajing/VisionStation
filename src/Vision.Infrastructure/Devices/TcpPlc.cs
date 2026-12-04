using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using InduLink.Transport;

namespace Vision.Infrastructure.Devices;

public sealed class TcpPlc : IDisposable
{
    private const int MAX_FRAME = 128;
    private static readonly byte[] LINE_END = [(byte)'\n'];
    private readonly TcpTransportServer server;
    private readonly IPAddress allowed_address;
    private readonly PlcCycles cycles;
    private readonly Action<string> status;
    private readonly Action<Exception> log;
    private readonly CancellationTokenSource stop = new();
    private readonly DelimiterMessageFramer framer = new(LINE_END, MAX_FRAME);
    private readonly ConcurrentDictionary<Guid, Peer> peers = new();
    private readonly object peer_lock = new();
    private Guid active_peer;

    private sealed class Peer
    {
        public List<byte> Buffer { get; } = new();
        public ushort Session { get; set; }
    }

    public TcpPlc(
        DeviceSettings settings, PlcCycles cycles, Action<string> status, Action<Exception> log)
    {
        settings.ValidatePlc();
        IPAddress listen_address = IPAddress.Parse(settings.ListenAddress);
        server = new TcpTransportServer(listen_address, settings.ListenPort,
            TimeSpan.FromMilliseconds(settings.CameraTimeout + 10_000));
        allowed_address = IPAddress.Parse(settings.TcpPeerAddress);
        this.cycles = cycles;
        this.status = status;
        this.log = log;
        server.SessionClosed += Disconnect;
        server.DataReceivedAsync += ReceiveAsync;
    }

    public async Task StartAsync(CancellationToken token)
    {
        await server.StartAsync(token).ConfigureAwait(false);
        status("TCP 等待 PLC 连接");
    }

    public async Task StopAsync()
    {
        await stop.CancelAsync().ConfigureAwait(false);
        await server.StopAsync(CancellationToken.None).ConfigureAwait(false);
    }

    private void Disconnect(object? sender, TransportSessionEventArgs args)
    {
        Guid id = args.Session.SessionId;
        peers.TryRemove(id, out _);
        lock (peer_lock)
        {
            if (active_peer != id) return;
            active_peer = Guid.Empty;
        }
        status("TCP 已断开，等待 PLC 重连");
    }

    private bool CanUsePeer(TcpTransportSession session)
    {
        if (session.RemoteEndPoint is not IPEndPoint endpoint
            || !endpoint.Address.MapToIPv6().Equals(allowed_address.MapToIPv6()))
            return false;
        lock (peer_lock)
        {
            if (active_peer == Guid.Empty) active_peer = session.SessionId;
            return active_peer == session.SessionId;
        }
    }

    private async Task ReceiveAsync(object sender, TransportDataReceivedEventArgs args,
        CancellationToken token)
    {
        TcpTransportSession session = args.Session;
        if (!CanUsePeer(session))
        {
            session.Dispose();
            return;
        }
        Peer peer = peers.GetOrAdd(session.SessionId, _ => new Peer());
        try
        {
            peer.Buffer.AddRange(args.Payload);
            while (framer.TryExtractFrame(peer.Buffer, out byte[] frame))
            {
                PlcReply? reply = await DispatchAsync(peer, frame, stop.Token)
                    .ConfigureAwait(false);
                await SendAsync(session, peer.Session, reply, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (
            token.IsCancellationRequested || stop.IsCancellationRequested)
        {
            status("TCP 会话已停止");
        }
        catch (Exception error)
        {
            log(error);
            session.Dispose();
        }
    }

    private async Task<PlcReply?> DispatchAsync(Peer peer, byte[] frame, CancellationToken token)
    {
        if (frame.Any(value => value > 127))
            return null;
        string[] fields = Encoding.ASCII.GetString(frame).TrimEnd('\r').Split(',');
        if (fields.Length is < 2 or > 3 || !TryReadNumber(fields[1], out ushort session))
            return null;
        if (fields.Length == 2 && fields[0] == "HELLO")
        {
            peer.Session = session;
            return await cycles.GetStateAsync(session, token).ConfigureAwait(false);
        }
        if (session != peer.Session)
            return null;
        if (fields.Length == 2 && fields[0] == "PING")
            return await cycles.GetStateAsync(session, token).ConfigureAwait(false);
        if (fields.Length != 3 || !TryReadNumber(fields[2], out ushort sequence))
            return null;
        PlcCycle cycle = new(session, sequence);
        if (fields[0] == "TRIG")
            return await cycles.TriggerAsync(cycle, token).ConfigureAwait(false);
        if (fields[0] == "ACK")
            return await cycles.AcknowledgeAsync(cycle, token).ConfigureAwait(false);
        return null;
    }

    private Task SendAsync(TcpTransportSession session, ushort number, PlcReply? reply,
        CancellationToken token)
    {
        string response;
        if (reply is null)
            response = "ERR,BAD_FRAME_OR_SESSION";
        else if (reply.Cycle is { } cycle)
            response = $"RESULT,{cycle.Session},{cycle.Sequence},{reply.Outcome},{reply.Reason}";
        else
            response = $"STATE,{number},{EncodeState(reply.State)},{reply.Reason}";
        if (reply is not null) status($"TCP {number} · {reply.State} · {reply.Reason}");
        return session.SendAsync(framer.Encode(Encoding.ASCII.GetBytes(response)), token);
    }

    private static string EncodeState(PlcState state) => state switch
    {
        PlcState.Ready => "READY",
        PlcState.Busy => "BUSY",
        PlcState.WaitAck => "WAIT_ACK",
        _ => "FAULT"
    };

    private static bool TryReadNumber(string value, out ushort number)
    {
        return ushort.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number)
            && number > 0;
    }

    public void Dispose()
    {
        server.Dispose();
        stop.Dispose();
    }
}
