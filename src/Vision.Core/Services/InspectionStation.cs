using System.Diagnostics;
using Vision.Core.Contracts;
using Vision.Core.Models;

namespace Vision.Core.Services;

/// <summary>单工位串行流程。界面、离线回放和模拟 PLC 共用同一条检测调用链。</summary>
public sealed class InspectionStation
{
    private readonly IImageSource imageSource;
    private readonly IInspectionAlgorithm algorithm;
    private readonly IResultStore resultStore;
    private readonly IPlcGateway plc;
    private readonly SemaphoreSlim operationLock = new(1, 1);
    private string? pendingRequestId;
    private InspectionResult? pendingResult;

    public StationState State { get; private set; } = StationState.Ready;
    public event Action<StationState>? StateChanged;

    public InspectionStation(IImageSource imageSource, IInspectionAlgorithm algorithm, IResultStore resultStore, IPlcGateway plc)
    {
        this.imageSource = imageSource;
        this.algorithm = algorithm;
        this.resultStore = resultStore;
        this.plc = plc;
    }

    /// <summary>忙时明确拒绝，不建立无界队列；请求完成后等待同编号确认。</summary>
    public async Task<InspectionRun> RunAsync(InspectionRequest request, InspectionRecipe draft, CancellationToken cancellationToken)
    {
        if (!await operationLock.WaitAsync(0, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("工位正忙，请等待当前操作结束。");

        try
        {
            if (State != StationState.Ready)
                throw new InvalidOperationException("工位尚未就绪，请先确认结果或复位故障。");
            if (string.IsNullOrWhiteSpace(request.RequestId))
                throw new ArgumentException("请求编号不能为空。");
            if (request.RequiresAcknowledgement && !plc.IsConnected)
                throw new InvalidOperationException("PLC 接口未连接，不能接受自动请求。");

            InspectionRecipe recipe = draft.Copy();
            recipe.Validate();
            // 请求字段也复制，防止调用方在采图期间修改请求身份。
            InspectionRequest snapshot = new()
            {
                RequestId = request.RequestId,
                ImagePath = request.ImagePath,
                Trigger = request.Trigger,
                RequiresAcknowledgement = request.RequiresAcknowledgement
            };
            return await ExecuteAsync(snapshot, recipe, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            operationLock.Release();
        }
    }

    private async Task<InspectionRun> ExecuteAsync(InspectionRequest request, InspectionRecipe recipe, CancellationToken cancellationToken)
    {
        Stopwatch watch = Stopwatch.StartNew();
        InspectionRun run = new();
        InspectionResult result = run.Result;
        result.RequestId = request.RequestId;
        result.Trigger = request.Trigger;
        result.RecipeId = recipe.Id;
        result.RecipeName = recipe.Name;
        result.RecipeVersion = recipe.Version;
        result.ExpectedCount = recipe.ExpectedCount;
        result.StartedAt = DateTimeOffset.UtcNow;

        try
        {
            SetState(StationState.Capturing);
            run.OriginalImage = await imageSource.CaptureAsync(request, cancellationToken).ConfigureAwait(false);
            SetState(StationState.Inspecting);
            AnalysisOutput output = await Task.Run(() => algorithm.Inspect(run.OriginalImage, recipe, cancellationToken), cancellationToken).ConfigureAwait(false);
            result.ActualCount = output.ActualCount;
            result.Regions = output.Regions;
            run.ProcessedImage = output.ProcessedImage;
            result.Status = ExecutionStatus.Completed;
            result.Verdict = output.Verdict
                ?? (output.ActualCount == recipe.ExpectedCount ? QualityVerdict.OK : QualityVerdict.NG);
            result.Message = output.Message.Length == 0
                ? $"检测到 {output.ActualCount} 个目标，配方要求 {recipe.ExpectedCount} 个。"
                : output.Message;
            result.ReasonCode = output.ReasonCode;
            result.Distance = output.Distance;
        }
        catch (OperationCanceledException)
        {
            result.Status = ExecutionStatus.Cancelled;
            result.Verdict = QualityVerdict.Unknown;
            result.ErrorCode = "CANCELLED";
            result.Message = "检测已取消，未形成质量结论。";
        }
        catch (Exception exception)
        {
            result.Status = ExecutionStatus.Failed;
            result.Verdict = QualityVerdict.Unknown;
            result.ErrorCode = State == StationState.Capturing ? "CAPTURE_FAILED" : "INSPECTION_FAILED";
            result.Message = exception.Message;
        }

        result.ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds;
        try
        {
            SetState(StationState.Saving);
            // 取消采图后也保存一条取消记录；存储失败绝不发布“完成”。
            await resultStore.SaveAsync(run, CancellationToken.None).ConfigureAwait(false);
            if (request.RequiresAcknowledgement)
            {
                pendingRequestId = request.RequestId;
                pendingResult = result;
                await plc.PublishAsync(result, CancellationToken.None).ConfigureAwait(false);
                SetState(StationState.WaitingForAcknowledgement);
            }
            else
            {
                SetState(result.Status == ExecutionStatus.Completed ? StationState.Ready : StationState.Faulted);
            }
        }
        catch
        {
            SetState(StationState.Faulted);
            throw;
        }
        return run;
    }

    /// <summary>只有匹配的确认才能清除本周期；未知发布结果不能被复位直接覆盖。</summary>
    public async Task AcknowledgeAsync(string requestId, CancellationToken cancellationToken)
    {
        if (!await operationLock.WaitAsync(0, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("工位正忙。");
        try
        {
            if (State != StationState.WaitingForAcknowledgement || requestId != pendingRequestId)
                throw new InvalidOperationException("确认编号与当前等待的请求不一致。");
            await plc.AcknowledgeAsync(requestId, cancellationToken).ConfigureAwait(false);
            bool completed = pendingResult?.Status == ExecutionStatus.Completed;
            pendingRequestId = null;
            pendingResult = null;
            SetState(completed ? StationState.Ready : StationState.Faulted);
        }
        finally { operationLock.Release(); }
    }

    /// <summary>仅允许复位没有待确认结果的故障。</summary>
    public void ResetFault()
    {
        if (!operationLock.Wait(0))
            throw new InvalidOperationException("工位正忙，不能复位。");
        try
        {
            if (State != StationState.Faulted || pendingRequestId != null)
                throw new InvalidOperationException("当前状态不能复位；发布状态不确定时需先核对 PLC。");
            SetState(StationState.Ready);
        }
        finally { operationLock.Release(); }
    }

    private void SetState(StationState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }
}
