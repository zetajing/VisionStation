using System.Runtime.InteropServices;
using System.Text;
using OpenCvSharp;
using Vision.Algorithms;
using Vision.Core.Contracts;
using Vision.Core.Models;
using static Vision.Infrastructure.Devices.MvsNative;

namespace Vision.Infrastructure.Devices;

public sealed record CameraDevice(string Serial, string Transport);

public sealed class MvsCamera(Func<DeviceSettings> get_settings, Action<string> log)
    : IImageSource, IDisposable
{
    private const uint TRIGGER_ON = 1;
    private const uint SOURCE_SOFTWARE = 7;
    private const uint MONO8 = 0x01080001;
    private const uint RGB8 = 0x02180014;
    private const uint BGR8 = 0x02180015;
    private const uint BAYER_GR8 = 0x01080008;
    private const uint BAYER_RG8 = 0x01080009;
    private const uint BAYER_GB8 = 0x0108000A;
    private const uint BAYER_BG8 = 0x0108000B;
    private static readonly Lazy<bool> INITIALIZED = new(Initialize);
    private readonly object camera_lock = new();
    private IntPtr handle;
    private DeviceSettings? opened_settings;
    private bool is_disposed;
    public string Name => "海康 MVS";

    public Task<ImageFrame> CaptureAsync(InspectionRequest request, CancellationToken token)
    {
        return Task.Run(() => Capture(get_settings(), token), token);
    }

    public IReadOnlyList<CameraDevice> Enumerate()
    {
        lock (camera_lock)
        {
            ObjectDisposedException.ThrowIf(is_disposed, this);
            return EnumerateNative().Select(camera => camera.Device).ToArray();
        }
    }

    public ImageFrame Capture(DeviceSettings settings, CancellationToken token)
    {
        lock (camera_lock)
        {
            ObjectDisposedException.ThrowIf(is_disposed, this);
            token.ThrowIfCancellationRequested();
            try
            {
                EnsureOpen(settings);
                return Grab(settings.CameraTimeout, token);
            }
            catch
            {
                // 超时后关闭句柄，下一次软触发不会读取上一周期晚到的帧。
                Close();
                throw;
            }
        }
    }

    public void Prepare(DeviceSettings settings, CancellationToken token)
    {
        lock (camera_lock)
        {
            ObjectDisposedException.ThrowIf(is_disposed, this);
            token.ThrowIfCancellationRequested();
            try { EnsureOpen(settings); }
            catch
            {
                Close();
                throw;
            }
        }
    }

    public void Disconnect()
    {
        lock (camera_lock) { Close(); }
    }

    private void EnsureOpen(DeviceSettings settings)
    {
        settings.ValidateCamera();
        if (opened_settings?.HasSameCamera(settings) == true && handle != IntPtr.Zero)
            return;
        Close();
        var camera = EnumerateNative().SingleOrDefault(item =>
            item.Device.Serial == settings.CameraSerial);
        if (camera.Info == IntPtr.Zero)
            throw new InvalidOperationException($"未找到海康相机 {settings.CameraSerial}。");
        Check(MV_CC_CreateHandle(out handle, camera.Info), "创建相机句柄");
        Check(MV_CC_OpenDevice(handle, EXCLUSIVE, 0), "独占打开相机");
        Check(MV_CC_SetEnumValue(handle, "TriggerMode", TRIGGER_ON), "开启触发");
        Check(MV_CC_SetEnumValue(handle, "TriggerSource", SOURCE_SOFTWARE), "选择软触发");
        if (settings.Exposure > 0)
        {
            Check(MV_CC_SetEnumValue(handle, "ExposureAuto", 0), "关闭自动曝光");
            Check(MV_CC_SetFloatValue(handle, "ExposureTime", settings.Exposure), "设置曝光");
        }
        if (settings.Gain >= 0)
        {
            Check(MV_CC_SetEnumValue(handle, "GainAuto", 0), "关闭自动增益");
            Check(MV_CC_SetFloatValue(handle, "Gain", settings.Gain), "设置增益");
        }
        opened_settings = settings.Copy();
    }

    private ImageFrame Grab(int timeout, CancellationToken token)
    {
        IntegerValue payload = new() { Reserved = new uint[4] };
        Check(MV_CC_GetIntValue(handle, "PayloadSize", ref payload), "读取帧容量");
        if (payload.Current == 0 || payload.Current > Array.MaxLength)
            throw new InvalidDataException("相机帧容量无效。");
        using Mat buffer = new(1, checked((int)payload.Current), MatType.CV_8UC1);
        IntPtr info = Marshal.AllocHGlobal(FRAME_INFO_CAPACITY);
        try
        {
            Check(MV_CC_StartGrabbing(handle), "开始取流");
            Check(MV_CC_ClearImageBuffer(handle), "清空旧帧");
            token.ThrowIfCancellationRequested();
            Check(MV_CC_SetCommandValue(handle, "TriggerSoftware"), "发送软触发");
            Check(MV_CC_GetOneFrameTimeout(handle, buffer.Data, payload.Current, info, timeout),
                "等待本次触发帧");
            token.ThrowIfCancellationRequested();
            FrameHeader frame = Marshal.PtrToStructure<FrameHeader>(info);
            ImageFrame image = ConvertFrame(buffer, frame);
            Check(MV_CC_StopGrabbing(handle), "结束取流");
            return image;
        }
        finally { Marshal.FreeHGlobal(info); }
    }

    private ImageFrame ConvertFrame(Mat buffer, FrameHeader frame)
    {
        bool is_color = frame.PixelType is RGB8 or BGR8;
        int channels = is_color ? 3 : 1;
        if (frame.Width == 0 || frame.Height == 0 || frame.FrameLength > buffer.Cols
            || (long)frame.Width * frame.Height * channels != frame.FrameLength)
            throw new InvalidDataException("相机帧尺寸与缓冲区不匹配。");
        using Mat raw = Mat.FromPixelData(frame.Height, frame.Width,
            is_color ? MatType.CV_8UC3 : MatType.CV_8UC1, buffer.Data);
        string source = $"MVS:{opened_settings?.CameraSerial}:{frame.FrameNumber}";
        if (frame.PixelType == BGR8)
            return ImageCodec.ToFrame(raw, source);
        ColorConversionCodes conversion = frame.PixelType switch
        {
            MONO8 => ColorConversionCodes.GRAY2BGR,
            RGB8 => ColorConversionCodes.RGB2BGR,
            // OpenCV 的短名使用第二行第二列起的排列，与 PFNC 左上角命名不同。
            BAYER_GR8 => ColorConversionCodes.BayerGB2BGR,
            BAYER_RG8 => ColorConversionCodes.BayerBG2BGR,
            BAYER_GB8 => ColorConversionCodes.BayerGR2BGR,
            BAYER_BG8 => ColorConversionCodes.BayerRG2BGR,
            _ => throw new InvalidDataException($"不支持像素格式 0x{frame.PixelType:X8}，请选 8 位格式。")
        };
        using Mat converted = new();
        Cv2.CvtColor(raw, converted, conversion);
        return ImageCodec.ToFrame(converted, source);
    }

    private static List<(CameraDevice Device, IntPtr Info)> EnumerateNative()
    {
        _ = INITIALIZED.Value;
        DeviceList devices = new() { Devices = new IntPtr[MAX_DEVICES] };
        Check(MV_CC_EnumDevices(GIGE | USB3, ref devices), "枚举 GigE/USB3");
        List<(CameraDevice, IntPtr)> result = new();
        for (int i = 0; i < Math.Min(devices.Count, MAX_DEVICES); i++)
        {
            IntPtr info = devices.Devices[i];
            if (info == IntPtr.Zero)
                continue;
            int transport = Marshal.PtrToStructure<DeviceHeader>(info).Transport;
            if (transport is not (GIGE or USB3))
                continue;
            int offset = transport == GIGE ? GIGE_SERIAL_OFFSET : USB_SERIAL_OFFSET;
            int length = transport == GIGE ? GIGE_SERIAL_LENGTH : USB_SERIAL_LENGTH;
            byte[] serial = new byte[length];
            Marshal.Copy(info + DEVICE_HEADER_SIZE + offset, serial, 0, serial.Length);
            string text = Encoding.ASCII.GetString(serial).Split('\0')[0].Trim();
            if (text.Length > 0)
                result.Add((new CameraDevice(text, transport == GIGE ? "GigE" : "USB3"), info));
        }
        return result;
    }

    private static bool Initialize()
    {
        try { Check(MV_CC_Initialize(), "初始化"); }
        catch (Exception error) when (error is DllNotFoundException or BadImageFormatException
            or EntryPointNotFoundException)
        {
            throw new InvalidOperationException("请安装支持 Win64 的海康 MVS 运行环境。", error);
        }
        return true;
    }

    private static void Check(int status, string action)
    {
        if (status != 0)
            throw new IOException($"海康 MVS {action}失败 (0x{status:X8})。");
    }

    private void Close()
    {
        if (handle == IntPtr.Zero)
            return;
        int close_status = MV_CC_CloseDevice(handle);
        int destroy_status = MV_CC_DestroyHandle(handle);
        handle = IntPtr.Zero;
        opened_settings = null;
        if (close_status != 0 || destroy_status != 0)
            log($"MVS 关闭/销毁：0x{close_status:X8}/0x{destroy_status:X8}。");
    }

    public void Dispose()
    {
        lock (camera_lock)
        {
            is_disposed = true;
            Close();
        }
    }
}
