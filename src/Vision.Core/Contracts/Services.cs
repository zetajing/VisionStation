using Vision.Core.Models;

namespace Vision.Core.Contracts;

/// <summary>采集边界。真实驱动接入时只实现这里，不修改检测流程。</summary>
public interface IImageSource
{
    string Name { get; }
    Task<ImageFrame> CaptureAsync(InspectionRequest request, CancellationToken cancellationToken);
}

public interface IInspectionAlgorithm
{
    AnalysisOutput Inspect(ImageFrame image, InspectionRecipe recipe, CancellationToken cancellationToken);
}

/// <summary>保存成功以后，工位才允许发布本次完成结果。</summary>
public interface IResultStore
{
    Task SaveAsync(InspectionRun run, CancellationToken cancellationToken);
    Task<IReadOnlyList<InspectionResult>> ReadRecentAsync(int limit, CancellationToken cancellationToken);
}

/// <summary>PLC 适配器必须明确连接状态；模拟器不能冒充真实设备。</summary>
public interface IPlcGateway
{
    string Name { get; }
    bool IsConnected { get; }
    Task PublishAsync(InspectionResult result, CancellationToken cancellationToken);
    Task AcknowledgeAsync(string requestId, CancellationToken cancellationToken);
}
