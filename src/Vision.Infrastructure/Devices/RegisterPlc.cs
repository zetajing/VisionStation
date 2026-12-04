using InduLink.Abstractions;
using InduLink.Protocols.Modbus;
using InduLink.Protocols.S7;

namespace Vision.Infrastructure.Devices;

public sealed class RegisterPlc(DeviceSettings settings, PlcCycles cycles, Action<string> status,
    Action<Exception> log)
{
    public const int INPUT_WORDS = 4;
    public const int OUTPUT_WORDS = 6;
    private const int POLL_INTERVAL = 100;
    private const int HEARTBEAT_INTERVAL = 1000;
    private const int RETRY_INTERVAL = 2000;
    private const int PLC_TIMEOUT = 3000;

    private enum Input { Session, RequestSequence, AckSession, AckSequence }
    private enum Output { State, Session, Result, Reason, CompletedSequence, Heartbeat }
    private sealed record Snapshot(
        ushort Session, ushort Sequence, ushort AckSession, ushort AckSequence);

    public async Task RunAsync(CancellationToken token)
    {
        settings.ValidatePlc();
        while (!token.IsCancellationRequested)
        {
            try
            {
                using IRegisterClient client = CreateRegisterClient(settings);
                await client.ConnectAsync(token).ConfigureAwait(false);
                await PollAsync(client, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                status("PLC 已停止");
                return;
            }
            catch (Exception error)
            {
                log(error);
                status("PLC 通信异常，等待重新连接");
            }
            await Task.Delay(RETRY_INTERVAL, token).ConfigureAwait(false);
        }
    }

    private async Task PollAsync(IRegisterClient client, CancellationToken token)
    {
        PlcReply? written = null;
        ushort written_session = 0;
        Snapshot? previous = null;
        using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(POLL_INTERVAL));
        long heartbeat_time = Environment.TickCount64 - HEARTBEAT_INTERVAL;
        while (!token.IsCancellationRequested)
        {
            Snapshot? snapshot = await ReadSnapshotAsync(client, token).ConfigureAwait(false);
            if (snapshot is not null)
            {
                PlcReply reply = await HandleSnapshotAsync(client, snapshot, previous, token)
                    .ConfigureAwait(false);
                if (reply != written || snapshot.Session != written_session)
                {
                    await WriteReplyAsync(client, snapshot.Session, reply, token)
                        .ConfigureAwait(false);
                    status($"{settings.Protocol} {snapshot.Session} · {reply.State} · "
                        + reply.Reason);
                    written = reply;
                    written_session = snapshot.Session;
                }
                previous = snapshot;
            }
            if (Environment.TickCount64 - heartbeat_time >= HEARTBEAT_INTERVAL)
            {
                await SendHeartbeatAsync(client, token).ConfigureAwait(false);
                heartbeat_time = Environment.TickCount64;
            }
            if (!await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                return;
        }
    }

    private async Task<PlcReply> HandleSnapshotAsync(IRegisterClient client, Snapshot snapshot,
        Snapshot? previous, CancellationToken token)
    {
        PlcReply reply = await cycles.GetStateAsync(snapshot.Session, token).ConfigureAwait(false);
        if (snapshot.Session == 0)
            return new PlcReply(PlcState.Fault, PlcReason.SessionMismatch);
        if (reply.Cycle is { } pending && snapshot.AckSession == pending.Session
            && snapshot.AckSequence == pending.Sequence)
            reply = await cycles.AcknowledgeAsync(pending, token).ConfigureAwait(false);
        bool has_ack = snapshot.AckSession == snapshot.Session
            && snapshot.AckSequence == snapshot.Sequence;
        bool has_request = snapshot.Sequence != 0 && !has_ack;
        if (!has_request || reply.State != PlcState.Ready)
            return reply;
        // 相同序号在 PLC 保持区停留时只受理一次。PLC 可在复位重连后重发原序号。
        if (previous == snapshot)
            return reply;
        await WriteAsync(client, Output.State, (ushort)PlcState.Busy, token).ConfigureAwait(false);
        PlcCycle cycle = new(snapshot.Session, snapshot.Sequence);
        return await RunWithHeartbeatAsync(client, cycle, token).ConfigureAwait(false);
    }

    private async Task<PlcReply> RunWithHeartbeatAsync(IRegisterClient client, PlcCycle cycle,
        CancellationToken token)
    {
        Task<PlcReply> result = cycles.TriggerAsync(cycle, token);
        try
        {
            while (!result.IsCompleted)
            {
                Task interval = Task.Delay(HEARTBEAT_INTERVAL, token);
                if (await Task.WhenAny(result, interval).ConfigureAwait(false) == result)
                    break;
                await SendHeartbeatAsync(client, token).ConfigureAwait(false);
            }
        }
        catch
        {
            // 发送心跳失败时仍等待已受理周期落盘，重连后由原请求取回结果。
            await result.ConfigureAwait(false);
            throw;
        }
        return await result.ConfigureAwait(false);
    }

    private Task SendHeartbeatAsync(IRegisterClient client, CancellationToken token)
    {
        ushort value = unchecked((ushort)(Environment.TickCount64 / HEARTBEAT_INTERVAL));
        return WriteAsync(client, Output.Heartbeat, value, token);
    }

    private async Task<Snapshot?> ReadSnapshotAsync(IRegisterClient client, CancellationToken token)
    {
        ushort session = await ReadAsync(client, Input.Session, token).ConfigureAwait(false);
        ushort sequence = await ReadAsync(client, Input.RequestSequence, token)
            .ConfigureAwait(false);
        ushort ack = await ReadAsync(client, Input.AckSequence, token).ConfigureAwait(false);
        ushort ack_session = await ReadAsync(client, Input.AckSession, token).ConfigureAwait(false);
        // 请求号和确认号是提交字段，只处理两次读取一致的快照。
        if (ack != await ReadAsync(client, Input.AckSequence, token).ConfigureAwait(false)
            || sequence != await ReadAsync(client, Input.RequestSequence, token)
                .ConfigureAwait(false)
            || session != await ReadAsync(client, Input.Session, token).ConfigureAwait(false))
            return null;
        return new Snapshot(session, sequence, ack_session, ack);
    }

    private async Task WriteReplyAsync(IRegisterClient client, ushort session, PlcReply reply,
        CancellationToken token)
    {
        await WriteAsync(client, Output.CompletedSequence, 0, token).ConfigureAwait(false);
        ushort reply_session = reply.Cycle?.Session ?? session;
        await WriteAsync(client, Output.Session, reply_session, token).ConfigureAwait(false);
        await WriteAsync(client, Output.Result, (ushort)reply.Outcome, token).ConfigureAwait(false);
        await WriteAsync(client, Output.Reason, (ushort)reply.Reason, token).ConfigureAwait(false);
        await WriteAsync(client, Output.State, (ushort)reply.State, token).ConfigureAwait(false);
        if (reply.Cycle is { } cycle)
            await WriteAsync(client, Output.CompletedSequence, cycle.Sequence, token)
                .ConfigureAwait(false);
    }

    private async Task<ushort> ReadAsync(
        IRegisterClient client, Input input, CancellationToken token)
    {
        string address = FormatAddress(true, (int)input);
        DataValue value = await client.ReadAsync(new ReadRequest(client.DeviceId, address,
            DataType.UInt16), token).ConfigureAwait(false);
        if (value.Quality != QualityStatus.Good)
            throw new IOException($"读取 PLC {address} 失败：{value.ErrorMessage}");
        return Convert.ToUInt16(value.Value);
    }

    private Task WriteAsync(
        IRegisterClient client, Output output, ushort value, CancellationToken token)
    {
        string address = FormatAddress(false, (int)output);
        WriteRequest request = new(client.DeviceId, address, DataType.UInt16, value);
        return client.WriteAsync(request, token);
    }

    private string FormatAddress(bool is_input, int offset)
    {
        if (settings.Protocol == PlcProtocol.S7)
        {
            int start = is_input ? settings.S7Input : settings.S7Output;
            return $"DB{settings.S7Db}.DBW{start + offset * 2}";
        }
        int register = is_input ? settings.ModbusInput : settings.ModbusOutput;
        return $"HR{register + offset}";
    }

    private static IRegisterClient CreateRegisterClient(DeviceSettings settings)
    {
        if (settings.Protocol == PlcProtocol.S7)
            return new SiemensS7Client(new SiemensS7ClientOptions
            {
                DeviceId = settings.StationId,
                Host = settings.PlcHost,
                CpuType = settings.S7Cpu,
                Slot = settings.S7Slot,
                Rack = settings.S7Rack,
                AutoReconnect = false,
                AutoReconnectWrites = false,
                ConnectTimeoutMilliseconds = PLC_TIMEOUT,
                OperationTimeoutMilliseconds = PLC_TIMEOUT
            });
        return new ModbusTcpClient(new ModbusTcpClientOptions
        {
            DeviceId = settings.StationId,
            Host = settings.PlcHost,
            Port = settings.ModbusPort,
            SlaveId = settings.ModbusUnit,
            DeviceProfile = ModbusDeviceProfiles.Generic,
            ConnectTimeoutMilliseconds = PLC_TIMEOUT,
            OperationTimeoutMilliseconds = PLC_TIMEOUT
        });
    }
}
