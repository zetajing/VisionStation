using Vision.Core.Models;
using Vision.Infrastructure.Storage;

namespace Vision.Infrastructure.Devices;

public enum PlcState : ushort { Ready = 1, Busy, WaitAck, Fault }
public enum PlcOutcome : ushort { None, OK, NG, ERROR }
public enum PlcReason : ushort
{
    None, Ok, CountMismatch, RingNotDetected, HolesUnclear, DistanceOutOfRange, YoloDefect,
    YoloNoTarget, CaptureFailed, InspectionFailed, Cancelled, Interrupted,
    SessionMismatch, AckMismatch, StorageFailure
}

public sealed record PlcCycle(ushort Session, ushort Sequence);

public sealed record PlcReply(PlcState State, PlcReason Reason = PlcReason.None,
    PlcCycle? Cycle = null, PlcOutcome Outcome = PlcOutcome.None);

public sealed class PlcCycles
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly SqliteResultStore store;
    private readonly string journal_path;
    private readonly string scope;
    private readonly Func<string, CancellationToken, Task<InspectionRun>> inspect;
    private readonly Action<Exception> log;
    private PlcCycle? pending;

    public PlcCycles(AppPaths paths, SqliteResultStore store, DeviceSettings settings,
        Func<string, CancellationToken, Task<InspectionRun>> inspect, Action<Exception> log)
    {
        this.store = store;
        this.inspect = inspect;
        this.log = log;
        scope = $"PLC-{settings.StationId}-{settings.Protocol}";
        journal_path = Path.Combine(paths.Root, scope + ".pending.json");
        pending = AtomicJson.Read<PlcCycle>(journal_path);
        if (pending is not null) ValidateCycle(pending);
    }

    public async Task<PlcReply> GetStateAsync(ushort session, CancellationToken token)
    {
        if (!await gate.WaitAsync(0, token).ConfigureAwait(false))
            return new PlcReply(PlcState.Busy);
        try
        {
            if (pending is null) return new PlcReply(PlcState.Ready);
            if (pending.Session != session)
                return new PlcReply(PlcState.Fault, PlcReason.SessionMismatch);
            return await ReadPendingAsync(pending, token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log(error);
            return new PlcReply(PlcState.Fault, PlcReason.StorageFailure);
        }
        finally { gate.Release(); }
    }

    public async Task<PlcReply> TriggerAsync(PlcCycle cycle, CancellationToken token)
    {
        ValidateCycle(cycle);
        if (!await gate.WaitAsync(0, token).ConfigureAwait(false))
            return new PlcReply(PlcState.Busy);
        try
        {
            if (pending == cycle)
                return await ReadPendingAsync(cycle, token).ConfigureAwait(false);
            if (pending is not null)
                return pending.Session == cycle.Session ? new PlcReply(PlcState.WaitAck)
                    : new PlcReply(PlcState.Fault, PlcReason.SessionMismatch);

            string request_id = FormatRequestId(cycle);
            InspectionResult? prior = await store.FindByRequestAsync(request_id, token)
                .ConfigureAwait(false);
            // 先记下受理编号。重启时由 SQLite 找回已存结果，绝不补拍原工件。
            AtomicJson.Write(journal_path, cycle);
            pending = cycle;
            if (prior is null)
            {
                InspectionRun run = await inspect(request_id, token).ConfigureAwait(false);
                prior = run.Result;
            }
            return Pack(cycle, prior);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log(error);
            return new PlcReply(PlcState.Fault, PlcReason.StorageFailure);
        }
        finally { gate.Release(); }
    }

    public async Task<PlcReply> AcknowledgeAsync(PlcCycle cycle, CancellationToken token)
    {
        ValidateCycle(cycle);
        if (!await gate.WaitAsync(0, token).ConfigureAwait(false))
            return new PlcReply(PlcState.Busy);
        try
        {
            if (pending is not null && pending != cycle)
                return new PlcReply(PlcState.WaitAck, PlcReason.AckMismatch);
            string request_id = FormatRequestId(cycle);
            if (await store.FindByRequestAsync(request_id, token).ConfigureAwait(false) is null)
                return new PlcReply(PlcState.Fault, PlcReason.AckMismatch);
            if (pending == cycle)
            {
                File.Delete(journal_path);
                pending = null;
            }
            return new PlcReply(PlcState.Ready);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log(error);
            return new PlcReply(PlcState.Fault, PlcReason.StorageFailure);
        }
        finally { gate.Release(); }
    }

    private async Task<PlcReply> ReadPendingAsync(PlcCycle cycle, CancellationToken token)
    {
        string request_id = FormatRequestId(cycle);
        InspectionResult? result = await store.FindByRequestAsync(request_id, token)
            .ConfigureAwait(false);
        if (result is not null) return Pack(cycle, result);

        // 有受理记录但无结果，可能曾断电或存储故障，无法重建原工件画面。
        InspectionRun interrupted = new();
        interrupted.Result.RequestId = request_id;
        interrupted.Result.Trigger = "PLC";
        interrupted.Result.StartedAt = DateTimeOffset.UtcNow;
        interrupted.Result.Status = ExecutionStatus.Failed;
        interrupted.Result.ErrorCode = "INTERRUPTED";
        interrupted.Result.Message = "上次检测在保存前中断，需人工确认工件。";
        await store.SaveAsync(interrupted, token).ConfigureAwait(false);
        return Pack(cycle, interrupted.Result);
    }

    private static PlcReply Pack(PlcCycle cycle, InspectionResult result)
    {
        PlcOutcome outcome = PlcOutcome.ERROR;
        if (result.Status == ExecutionStatus.Completed)
            outcome = result.Verdict == QualityVerdict.OK ? PlcOutcome.OK : PlcOutcome.NG;
        string code = outcome == PlcOutcome.ERROR ? result.ErrorCode : result.ReasonCode;
        PlcReason reason = code switch
        {
            "RING_NOT_DETECTED" => PlcReason.RingNotDetected,
            "HOLES_UNCLEAR" => PlcReason.HolesUnclear,
            "DISTANCE_OUT_OF_RANGE" => PlcReason.DistanceOutOfRange,
            "YOLO_DEFECT" => PlcReason.YoloDefect,
            "YOLO_NO_TARGET" => PlcReason.YoloNoTarget,
            "CAPTURE_FAILED" => PlcReason.CaptureFailed,
            "INSPECTION_FAILED" => PlcReason.InspectionFailed,
            "CANCELLED" => PlcReason.Cancelled,
            "INTERRUPTED" => PlcReason.Interrupted,
            _ => outcome == PlcOutcome.OK ? PlcReason.Ok : PlcReason.CountMismatch
        };
        return new PlcReply(PlcState.WaitAck, reason, cycle, outcome);
    }

    private static void ValidateCycle(PlcCycle cycle)
    {
        if (cycle.Session == 0 || cycle.Sequence == 0)
            throw new ArgumentException("会话号和请求号必须大于 0。");
    }

    private string FormatRequestId(PlcCycle cycle) => $"{scope}-{cycle.Session}-{cycle.Sequence}";
}
