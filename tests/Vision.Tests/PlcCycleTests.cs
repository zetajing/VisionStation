using Vision.Core.Models;
using Vision.Infrastructure.Devices;
using Vision.Infrastructure.Storage;

namespace Vision.Tests;

public sealed class PlcCycleTests : IDisposable
{
    private readonly TempDirectory temp = TempDirectory.Create();
    private readonly AppPaths paths;
    private SqliteResultStore store = null!;
    private int captures;

    public PlcCycleTests() => paths = new AppPaths(temp.Path);

    [TestCase]
    public async Task ReplayAndRestartNeverCaptureTwice()
    {
        PlcCycles coordinator = await CreateAsync();
        PlcCycle key = new(14, 15);
        PlcReply first = await coordinator.TriggerAsync(key, CancellationToken.None);
        Check.Equal(PlcOutcome.OK, first.Outcome);
        Check.Equal(first, await coordinator.TriggerAsync(key, CancellationToken.None));
        Check.Equal(PlcState.WaitAck,
            (await coordinator.TriggerAsync(new PlcCycle(14, 16), CancellationToken.None)).State);
        PlcCycles reopened = NewCoordinator();
        Check.Equal(PlcReason.SessionMismatch,
            (await reopened.GetStateAsync(99, CancellationToken.None)).Reason);
        Check.Equal(first, await reopened.GetStateAsync(14, CancellationToken.None));
        Check.Equal(PlcReason.AckMismatch,
            (await reopened.AcknowledgeAsync(new PlcCycle(14, 16), CancellationToken.None)).Reason);
        Check.Equal(PlcState.Ready, (await reopened.AcknowledgeAsync(key, CancellationToken.None)).State);
        Check.Equal(first, await reopened.TriggerAsync(key, CancellationToken.None));
        Check.Equal(1, captures);
    }

    [TestCase]
    public async Task InterruptedRequestIsPublishedAsErrorWithoutRecapture()
    {
        await CreateAsync();
        PlcCycle interrupted = new(24, 25);
        AtomicJson.Write(Path.Combine(paths.Root, "PLC-station-1-Tcp.pending.json"), interrupted);
        PlcCycles reopened = NewCoordinator();
        PlcReply reply = await reopened.GetStateAsync(24, CancellationToken.None);
        Check.Equal(PlcOutcome.ERROR, reply.Outcome);
        Check.Equal(PlcReason.Interrupted, reply.Reason);
        Check.Equal(reply, await NewCoordinator().GetStateAsync(24, CancellationToken.None));
        Check.Equal(0, captures);
    }

    private async Task<PlcCycles> CreateAsync()
    {
        store = new SqliteResultStore(paths);
        await store.InitializeAsync();
        return NewCoordinator();
    }

    private PlcCycles NewCoordinator() =>
        new(paths, store, new DeviceSettings(), InspectAsync, error => throw error);

    private async Task<InspectionRun> InspectAsync(string request_id, CancellationToken token)
    {
        captures++;
        InspectionRun run = new();
        run.Result.RequestId = request_id;
        run.Result.StartedAt = DateTimeOffset.UtcNow;
        run.Result.Status = ExecutionStatus.Completed;
        run.Result.Verdict = QualityVerdict.OK;
        await store.SaveAsync(run, token);
        return run;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        temp.Dispose();
    }
}
