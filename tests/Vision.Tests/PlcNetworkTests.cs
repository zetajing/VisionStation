using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using NModbus;
using S7.Net;
using Vision.Core.Models;
using Vision.Infrastructure.Devices;
using Vision.Infrastructure.Storage;

namespace Vision.Tests;

public sealed class PlcNetworkTests : IDisposable
{
    private readonly TempDirectory temp = TempDirectory.Create();
    private readonly AppPaths paths;
    private readonly CancellationTokenSource timeout = new(TimeSpan.FromSeconds(25));
    private Task? register_loop;
    private int capture_count;
    private int capture_delay;

    public PlcNetworkTests() => paths = new AppPaths(temp.Path);

    [TestCase(Network = true)]
    public async Task TcpHandlesSplitFramesReconnectAndWrongAck()
    {
        DeviceSettings settings = new() { ListenPort = ReservePort() };
        PlcCycles cycles = await CreateCyclesAsync(settings);
        using TcpPlc server = new(settings, cycles, Console.WriteLine, Console.WriteLine);
        await server.StartAsync(timeout.Token);
        try
        {
            using (TcpClient first = new())
            {
                await first.ConnectAsync(IPAddress.Loopback, settings.ListenPort, timeout.Token);
                using StreamReader reader = new(first.GetStream());
                await SendAsync(first, "HELL");
                await SendAsync(first, "O,14\nTRIG,14,7\nTRIG,14,7\n");
                Check.Equal("STATE,14,READY,None", await reader.ReadLineAsync(timeout.Token));
                Check.Equal("RESULT,14,7,OK,Ok", await reader.ReadLineAsync(timeout.Token));
                Check.Equal("RESULT,14,7,OK,Ok", await reader.ReadLineAsync(timeout.Token));
            }
            await Task.Delay(250, timeout.Token);
            using TcpClient second = new();
            await second.ConnectAsync(IPAddress.Loopback, settings.ListenPort, timeout.Token);
            using StreamReader response = new(second.GetStream());
            await SendAsync(second, "HELLO,15\nHELLO,14\nACK,14,8\nACK,14,7\nPING,14\n");
            Check.Equal("STATE,15,FAULT,SessionMismatch", await response.ReadLineAsync(timeout.Token));
            Check.Equal("RESULT,14,7,OK,Ok", await response.ReadLineAsync(timeout.Token));
            Check.Equal("STATE,14,WAIT_ACK,AckMismatch", await response.ReadLineAsync(timeout.Token));
            Check.Equal("STATE,14,READY,None", await response.ReadLineAsync(timeout.Token));
            Check.Equal("STATE,14,READY,None", await response.ReadLineAsync(timeout.Token));
            Check.Equal(1, capture_count);
        }
        finally { await server.StopAsync(); }
    }

    [TestCase(Network = true)]
    public async Task ModbusExchangesRegistersAndHoldsCompletedResult()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        ModbusFactory factory = new();
        using IModbusSlaveNetwork network = factory.CreateSlaveNetwork(listener);
        IModbusSlave slave = factory.CreateSlave(1);
        network.AddSlave(slave);
        Task listen = network.ListenAsync(timeout.Token);
        DeviceSettings settings = new()
        {
            Protocol = PlcProtocol.ModbusTcp,
            PlcHost = "127.0.0.1",
            ModbusPort = ((IPEndPoint)listener.LocalEndpoint).Port
        };
        try
        {
            capture_delay = 1800;
            await StartRegisterAsync(settings);
            slave.DataStore.HoldingRegisters.WritePoints(0, [41, 17, 0, 0]);
            await WaitForAsync(() => Task.FromResult(ReadModbus(slave, 8)), (ushort)PlcState.Busy);
            ushort heartbeat = ReadModbus(slave, 13);
            await Task.Delay(1200, timeout.Token);
            Check.True(heartbeat != ReadModbus(slave, 13));
            await WaitForAsync(() => Task.FromResult(ReadModbus(slave, 12)), 17);
            Check.Equal((ushort)PlcOutcome.OK, ReadModbus(slave, 10));
            slave.DataStore.HoldingRegisters.WritePoints(2, [41, 18]);
            await Task.Delay(250, timeout.Token);
            Check.Equal((ushort)17, ReadModbus(slave, 12));
            slave.DataStore.HoldingRegisters.WritePoints(2, [41, 17]);
            await WaitForAsync(() => Task.FromResult(ReadModbus(slave, 8)), (ushort)PlcState.Ready);
            Check.Equal((ushort)0, ReadModbus(slave, 12));
            Check.Equal(1, capture_count);
        }
        finally
        {
            await StopNetworkAsync();
            listener.Stop();
            try { await listen; }
            catch (Exception error) when (timeout.IsCancellationRequested
                && (error is OperationCanceledException
                    || error is SocketException { SocketErrorCode: SocketError.OperationAborted }))
            { Console.WriteLine("Modbus 模拟端已停止。"); }
        }
    }

    [TestCase(Network = true)]
    public async Task S7ExchangesDbWordsWithTotalSnap7Simulator()
    {
        string executable = Environment.GetEnvironmentVariable("VISION_TEST_SNAP7")
            ?? throw new InvalidOperationException("请设置 VISION_TEST_SNAP7 为 InduLink 的 Snap7 模拟器 EXE。");
        using Process simulator = StartSnap7(executable);
        try
        {
            string? startup = await simulator.StandardOutput.ReadLineAsync(timeout.Token);
            if (startup is null)
                throw new InvalidOperationException(await simulator.StandardError.ReadToEndAsync(timeout.Token));
            DeviceSettings settings = new() { Protocol = PlcProtocol.S7, PlcHost = "127.0.0.1" };
            using Plc peer = new(CpuType.S71200, settings.PlcHost, 0, 1);
            await peer.OpenAsync(timeout.Token);
            await StartRegisterAsync(settings);
            await peer.WriteAsync("DB1.DBW0", (ushort)41, timeout.Token);
            await peer.WriteAsync("DB1.DBW2", (ushort)17, timeout.Token);
            await WaitForAsync(async () => Convert.ToUInt16(await peer.ReadAsync(
                "DB1.DBW24", timeout.Token)), 17);
            Check.Equal((ushort)PlcOutcome.OK, Convert.ToUInt16(await peer.ReadAsync(
                "DB1.DBW20", timeout.Token)));
            await peer.WriteAsync("DB1.DBW4", (ushort)41, timeout.Token);
            await peer.WriteAsync("DB1.DBW6", (ushort)17, timeout.Token);
            await WaitForAsync(async () => Convert.ToUInt16(await peer.ReadAsync(
                "DB1.DBW16", timeout.Token)), (ushort)PlcState.Ready);
            Check.Equal(1, capture_count);
        }
        finally
        {
            await StopNetworkAsync();
            if (!simulator.HasExited) simulator.Kill();
            await simulator.WaitForExitAsync();
        }
    }

    private static Process StartSnap7(string executable)
    {
        ProcessStartInfo start = new(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (string part in new[] { "--address", "127.0.0.1", "--bool", "false",
            "--float", "0", "--point", "INT DB1.DBW2=0" })
            start.ArgumentList.Add(part);
        return Process.Start(start) ?? throw new InvalidOperationException("无法启动 Snap7 模拟器。");
    }

    private static ushort ReadModbus(IModbusSlave slave, ushort register)
    {
        return slave.DataStore.HoldingRegisters.ReadPoints(register, 1)[0];
    }

    private async Task WaitForAsync(Func<Task<ushort>> read, ushort expected)
    {
        ushort found;
        while ((found = await read()) != expected)
        {
            if (timeout.IsCancellationRequested) Check.Equal(expected, found);
            await Task.Delay(80, timeout.Token);
        }
    }

    private async Task StartRegisterAsync(DeviceSettings settings)
    {
        PlcCycles cycles = await CreateCyclesAsync(settings);
        RegisterPlc adapter = new(settings, cycles, Console.WriteLine, Console.WriteLine);
        register_loop = Task.Run(() => adapter.RunAsync(timeout.Token));
    }

    private async Task StopNetworkAsync()
    {
        await timeout.CancelAsync();
        if (register_loop is null) return;
        try { await register_loop; }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        { Console.WriteLine("PLC 轮询已停止。"); }
    }

    private async Task<PlcCycles> CreateCyclesAsync(DeviceSettings settings)
    {
        SqliteResultStore store = new(paths);
        await store.InitializeAsync();
        return new PlcCycles(paths, store, settings, async (request_id, token) =>
        {
            capture_count++;
            if (capture_delay > 0) await Task.Delay(capture_delay, token);
            InspectionRun run = new();
            run.Result.RequestId = request_id;
            run.Result.StartedAt = DateTimeOffset.UtcNow;
            run.Result.Verdict = QualityVerdict.OK;
            await store.SaveAsync(run, token);
            return run;
        }, Console.WriteLine);
    }

    private async Task SendAsync(TcpClient client, string text)
    {
        await client.GetStream().WriteAsync(Encoding.ASCII.GetBytes(text), timeout.Token);
    }

    private static int ReservePort()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        try { return ((IPEndPoint)listener.LocalEndpoint).Port; }
        finally { listener.Stop(); }
    }

    public void Dispose()
    {
        timeout.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        temp.Dispose();
    }
}
