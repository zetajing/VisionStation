using Vision.Algorithms;
using Vision.Core.Contracts;
using Vision.Core.Models;

namespace Vision.Infrastructure.Devices;

/// <summary>离线图像源。真实相机替换此接口实现，检测层保持不变。</summary>
public sealed class FileImageSource : IImageSource
{
    public string Name => "离线图片（未接工业相机）";

    public Task<ImageFrame> CaptureAsync(InspectionRequest request, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            ImageFrame image = ImageCodec.Load(request.ImagePath);
            cancellationToken.ThrowIfCancellationRequested();
            return image;
        }, cancellationToken);
    }
}
