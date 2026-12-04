using System.Reflection;
using System.Runtime.InteropServices;

namespace Vision.Infrastructure.Devices;

// MVS C SDK 的 Win64 ABI。只有设备列表和设备、帧头中使用的字段需要解释。
internal static class MvsNative
{
    private const string LIBRARY = "MvCameraControl.dll";
    internal const int GIGE = 1;
    internal const int USB3 = 4;
    internal const int DEVICE_HEADER_SIZE = 32;
    internal const int GIGE_SERIAL_OFFSET = 164;
    internal const int GIGE_SERIAL_LENGTH = 16;
    internal const int USB_SERIAL_OFFSET = 396;
    internal const int USB_SERIAL_LENGTH = 64;
    internal const int MAX_DEVICES = 256;
    internal const int FRAME_INFO_CAPACITY = 4096;
    internal const int EXCLUSIVE = 1;

    static MvsNative()
    {
        NativeLibrary.SetDllImportResolver(typeof(MvsNative).Assembly, ResolveLibrary);
    }

    private static IntPtr ResolveLibrary(string name, Assembly assembly, DllImportSearchPath? paths)
    {
        if (name != LIBRARY)
            return IntPtr.Zero;
        string? override_path = Environment.GetEnvironmentVariable("VISION_MVS_DLL_PATH");
        if (!string.IsNullOrWhiteSpace(override_path))
            return NativeLibrary.Load(Path.GetFullPath(override_path));
        string? runtime = Environment.GetEnvironmentVariable("MVCAM_COMMON_RUNENV");
        string common_files = Environment.GetFolderPath(
            Environment.SpecialFolder.CommonProgramFilesX86);
        string[] roots = [runtime ?? "", Path.Combine(common_files, "MVS", "Runtime")];
        foreach (string root in roots.Where(Path.IsPathFullyQualified))
        {
            string path = Path.Combine(root, "Win64_x64", LIBRARY);
            if (NativeLibrary.TryLoad(path, out IntPtr handle))
                return handle;
        }
        return IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DeviceList
    {
        public uint Count;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MAX_DEVICES)]
        public IntPtr[] Devices;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DeviceHeader
    {
        public ushort Major;
        public ushort Minor;
        public uint MacHigh;
        public uint MacLow;
        public int Transport;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct FrameHeader
    {
        public ushort Width;
        public ushort Height;
        public uint PixelType;
        public uint FrameNumber;
        public uint DeviceTimestampHigh;
        public uint DeviceTimestampLow;
        public uint Reserved;
        public long HostTimestamp;
        public uint FrameLength;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct IntegerValue
    {
        public uint Current;
        public uint Maximum;
        public uint Minimum;
        public uint Increment;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public uint[] Reserved;
    }

    [DllImport(LIBRARY, ExactSpelling = true)] internal static extern int MV_CC_Initialize();
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_EnumDevices(int transport, ref DeviceList devices);
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_CreateHandle(out IntPtr handle, IntPtr info);
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_OpenDevice(IntPtr handle, int access, ushort key);
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_CloseDevice(IntPtr handle);
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_DestroyHandle(IntPtr handle);
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_StartGrabbing(IntPtr handle);
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_StopGrabbing(IntPtr handle);
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_ClearImageBuffer(IntPtr handle);
    [DllImport(LIBRARY, ExactSpelling = true, CharSet = CharSet.Ansi)]
    internal static extern int MV_CC_SetEnumValue(IntPtr handle, string name, uint value);
    [DllImport(LIBRARY, ExactSpelling = true, CharSet = CharSet.Ansi)]
    internal static extern int MV_CC_SetFloatValue(IntPtr handle, string name, float value);
    [DllImport(LIBRARY, ExactSpelling = true, CharSet = CharSet.Ansi)]
    internal static extern int MV_CC_SetCommandValue(IntPtr handle, string name);
    [DllImport(LIBRARY, ExactSpelling = true, CharSet = CharSet.Ansi)]
    internal static extern int MV_CC_GetIntValue(
        IntPtr handle, string name, ref IntegerValue value);
    [DllImport(LIBRARY, ExactSpelling = true)]
    internal static extern int MV_CC_GetOneFrameTimeout(
        IntPtr handle, IntPtr buffer, uint capacity, IntPtr frame_info, int timeout);
}
