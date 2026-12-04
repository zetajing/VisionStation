using Vision.Core.Contracts;
using Vision.Core.Models;
using Vision.Core.Services;
using Vision.Infrastructure.Devices;

namespace Vision.Tests;

/// <summary>验证请求身份、配方快照和失败路径，防止错误结果发布到设备。</summary>
public sealed class StationTests
{
    [TestCase]
    public async Task HoldsResultUntilMatchingAcknowledgement()
    {
        MemoryStore store = new();
        SimulatedPlcGateway plc = new();
        InspectionStation station = new(new ImmediateSource(), new FixedAlgorithm(), store, plc);
        InspectionRun run = await station.RunAsync(new InspectionRequest { RequestId = "request-1", RequiresAcknowledgement = true }, new InspectionRecipe(), CancellationToken.None);
        Check.Equal(QualityVerdict.OK, run.Result.Verdict);
        Check.Single(store.Results);
        Check.Equal(StationState.WaitingForAcknowledgement, station.State);
        await Check.ThrowsAsync<InvalidOperationException>(() => station.RunAsync(new InspectionRequest(), new InspectionRecipe(), CancellationToken.None));
        await Check.ThrowsAsync<InvalidOperationException>(() => station.AcknowledgeAsync("wrong-id", CancellationToken.None));
        Check.NotNull(plc.PendingResult);
        await station.AcknowledgeAsync("request-1", CancellationToken.None);
        Check.Equal(StationState.Ready, station.State);
        Check.Null(plc.PendingResult);
    }

    [TestCase]
    public async Task CapturesRecipeAndRequestBeforeAwaitingImage()
    {
        DelayedSource source = new();
        InspectionStation station = new(source, new FixedAlgorithm(), new MemoryStore(), new SimulatedPlcGateway());
        InspectionRecipe recipe = new() { ExpectedCount = 3, Version = 7 };
        InspectionRequest request = new() { RequestId = "original" };
        Task<InspectionRun> task = station.RunAsync(request, recipe, CancellationToken.None);
        await source.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        recipe.ExpectedCount = 99;
        recipe.Version = 8;
        request.RequestId = "modified";
        source.Completion.SetResult(new ImageFrame(1, 1, new byte[3], "test"));
        InspectionRun run = await task;
        Check.Equal("original", run.Result.RequestId);
        Check.Equal(3, run.Result.ExpectedCount);
        Check.Equal(7, run.Result.RecipeVersion);
        Check.Equal(QualityVerdict.OK, run.Result.Verdict);
    }

    [TestCase]
    public async Task RejectsConcurrentRequestAndPersistsCancellationAsUnknown()
    {
        DelayedSource source = new();
        MemoryStore store = new();
        InspectionStation station = new(source, new FixedAlgorithm(), store, new SimulatedPlcGateway());
        using CancellationTokenSource cancel = new();
        Task<InspectionRun> first = station.RunAsync(new InspectionRequest(), new InspectionRecipe(), cancel.Token);
        await source.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Check.ThrowsAsync<InvalidOperationException>(() => station.RunAsync(new InspectionRequest(), new InspectionRecipe(), CancellationToken.None));
        cancel.Cancel();
        InspectionRun run = await first;
        Check.Equal(ExecutionStatus.Cancelled, run.Result.Status);
        Check.Equal(QualityVerdict.Unknown, run.Result.Verdict);
        Check.Single(store.Results);
        Check.Equal(StationState.Faulted, station.State);
        station.ResetFault();
        Check.Equal(StationState.Ready, station.State);
    }

    [TestCase]
    public async Task DoesNotPublishCompletionWhenPersistenceFails()
    {
        SimulatedPlcGateway plc = new();
        InspectionStation station = new(new ImmediateSource(), new FixedAlgorithm(), new FailingStore(), plc);
        await Check.ThrowsAsync<IOException>(() => station.RunAsync(new InspectionRequest { RequiresAcknowledgement = true }, new InspectionRecipe(), CancellationToken.None));
        Check.Equal(StationState.Faulted, station.State);
        Check.Null(plc.PendingResult);
    }

    [TestCase]
    public async Task CaptureFailureIsNotAQualityRejection()
    {
        MemoryStore store = new();
        InspectionStation station = new(new FailingSource(), new FixedAlgorithm(), store, new SimulatedPlcGateway());
        InspectionRun run = await station.RunAsync(new InspectionRequest(), new InspectionRecipe(), CancellationToken.None);
        Check.Equal(ExecutionStatus.Failed, run.Result.Status);
        Check.Equal(QualityVerdict.Unknown, run.Result.Verdict);
        Check.Equal("CAPTURE_FAILED", run.Result.ErrorCode);
        Check.Single(store.Results);
    }

    [TestCase]
    public async Task InvalidRecipeDoesNotConsumeStationOrCreateRecord()
    {
        MemoryStore store = new();
        InspectionStation station = new(new ImmediateSource(), new FixedAlgorithm(), store, new SimulatedPlcGateway());
        await Check.ThrowsAsync<ArgumentException>(() => station.RunAsync(new InspectionRequest(), new InspectionRecipe { Threshold = 300 }, CancellationToken.None));
        Check.Equal(StationState.Ready, station.State);
        Check.Empty(store.Results);
        InspectionRun valid = await station.RunAsync(new InspectionRequest(), new InspectionRecipe(), CancellationToken.None);
        Check.Equal(QualityVerdict.OK, valid.Result.Verdict);
    }

    private sealed class ImmediateSource : IImageSource
    {
        public string Name => "test";
        public Task<ImageFrame> CaptureAsync(InspectionRequest request, CancellationToken cancellationToken)
            => Task.FromResult(new ImageFrame(1, 1, new byte[3], "test"));
    }

    private sealed class FailingSource : IImageSource
    {
        public string Name => "test";
        public Task<ImageFrame> CaptureAsync(InspectionRequest request, CancellationToken cancellationToken)
            => throw new IOException("模拟相机无图");
    }

    private sealed class DelayedSource : IImageSource
    {
        public string Name => "test";
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<ImageFrame> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<ImageFrame> CaptureAsync(InspectionRequest request, CancellationToken cancellationToken)
        {
            Started.SetResult();
            return Completion.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed class FixedAlgorithm : IInspectionAlgorithm
    {
        public AnalysisOutput Inspect(ImageFrame image, InspectionRecipe recipe, CancellationToken cancellationToken)
            => new() { ActualCount = 3 };
    }

    private sealed class MemoryStore : IResultStore
    {
        public List<InspectionResult> Results { get; } = new();
        public Task SaveAsync(InspectionRun run, CancellationToken cancellationToken)
        {
            Results.Add(run.Result);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<InspectionResult>> ReadRecentAsync(int limit, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<InspectionResult>>(Results);
    }

    private sealed class FailingStore : IResultStore
    {
        public Task SaveAsync(InspectionRun run, CancellationToken cancellationToken) => throw new IOException("模拟磁盘写入失败");
        public Task<IReadOnlyList<InspectionResult>> ReadRecentAsync(int limit, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<InspectionResult>>(Array.Empty<InspectionResult>());
    }
}
