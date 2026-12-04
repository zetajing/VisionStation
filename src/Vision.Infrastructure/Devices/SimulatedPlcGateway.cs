using Vision.Core.Contracts;
using Vision.Core.Models;

namespace Vision.Infrastructure.Devices;

/// <summary>仅模拟结果保持和编号确认，不读写任何实际 PLC。</summary>
public sealed class SimulatedPlcGateway : IPlcGateway
{
    public string Name => "PLC 协议模拟器（无实际连接）";
    public bool IsConnected => true;
    public InspectionResult? PendingResult { get; private set; }

    public Task PublishAsync(InspectionResult result, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (PendingResult != null)
            throw new InvalidOperationException("模拟 PLC 的上一条结果还没有确认。");
        PendingResult = result;
        return Task.CompletedTask;
    }

    public Task AcknowledgeAsync(string requestId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (PendingResult == null || PendingResult.RequestId != requestId)
            throw new InvalidOperationException("模拟 PLC 确认编号不匹配。");
        PendingResult = null;
        return Task.CompletedTask;
    }
}
