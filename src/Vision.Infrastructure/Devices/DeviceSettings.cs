using System.ComponentModel;
using System.Net;

namespace Vision.Infrastructure.Devices;

public enum PlcProtocol { Tcp, S7, ModbusTcp }

public sealed class DeviceSettings
{
    [Category("相机"), DisplayName("相机序列号")]
    public string CameraSerial { get; set; } = "";
    [Category("相机"), DisplayName("曝光时间 (µs)"), Description("0 使用相机现有设置")]
    public float Exposure { get; set; }
    [Category("相机"), DisplayName("增益 (dB)"), Description("-1 使用相机现有设置")]
    public float Gain { get; set; } = -1;
    [Category("相机"), DisplayName("取图超时 (ms)")]
    public int CameraTimeout { get; set; } = 3000;
    [Category("PLC"), DisplayName("通信协议")]
    public PlcProtocol Protocol { get; set; }
    [Category("PLC"), DisplayName("工位标识"), Description("同一工位请保持标识，避免丢失待确认周期")]
    public string StationId { get; set; } = "station-1";
    [Category("PLC"), DisplayName("S7 / Modbus PLC IP")]
    public string PlcHost { get; set; } = "";
    [Category("TCP"), DisplayName("监听 IP")]
    public string ListenAddress { get; set; } = "127.0.0.1";
    [Category("TCP"), DisplayName("监听端口")]
    public int ListenPort { get; set; } = 9100;
    [Category("TCP"), DisplayName("允许的 PLC IP"), Description("仅允许该 IP 建立业务会话")]
    public string TcpPeerAddress { get; set; } = "127.0.0.1";
    [Category("S7"), DisplayName("CPU 系列")]
    public S7.Net.CpuType S7Cpu { get; set; } = S7.Net.CpuType.S71200;
    [Category("S7"), DisplayName("机架")]
    public short S7Rack { get; set; }
    [Category("S7"), DisplayName("槽号")]
    public short S7Slot { get; set; } = 1;
    [Category("S7"), DisplayName("DB 编号")]
    public int S7Db { get; set; } = 1;
    [Category("S7"), DisplayName("PLC 输入字节偏移")]
    public int S7Input { get; set; }
    [Category("S7"), DisplayName("视觉输出字节偏移")]
    public int S7Output { get; set; } = 16;
    [Category("Modbus TCP"), DisplayName("端口")]
    public int ModbusPort { get; set; } = 502;
    [Category("Modbus TCP"), DisplayName("站号")]
    public byte ModbusUnit { get; set; } = 1;
    [Category("Modbus TCP"), DisplayName("输入起始 HR"), Description("PLC 写入，零基保持寄存器")]
    public int ModbusInput { get; set; }
    [Category("Modbus TCP"), DisplayName("输出起始 HR"), Description("视觉写入，零基保持寄存器")]
    public int ModbusOutput { get; set; } = 8;

    public DeviceSettings Copy() => (DeviceSettings)MemberwiseClone();

    public bool HasSameCamera(DeviceSettings other) => CameraSerial == other.CameraSerial
        && Exposure == other.Exposure && Gain == other.Gain;

    public void ValidateCamera()
    {
        if (string.IsNullOrWhiteSpace(CameraSerial))
            throw new ArgumentException("请先设置海康相机序列号。");
        if (!float.IsFinite(Exposure) || Exposure < 0 || !float.IsFinite(Gain) || Gain < -1
            || CameraTimeout is < 100 or > 30_000)
            throw new ArgumentException("相机曝光、增益或取图超时无效。");
    }

    public void ValidatePlc()
    {
        if (string.IsNullOrWhiteSpace(StationId) || StationId.Length > 32
            || StationId.Any(value => !char.IsAsciiLetterOrDigit(value) && value != '-'))
            throw new ArgumentException("工位标识须为 1～32 位 ASCII 字母、数字或短横线。");
        if (Protocol == PlcProtocol.Tcp)
        {
            if (!IPAddress.TryParse(ListenAddress, out _)
                || !IPAddress.TryParse(TcpPeerAddress, out _)
                || ListenPort is < 1 or > ushort.MaxValue)
                throw new ArgumentException("请填写有效的 TCP 监听地址、端口和对端 IP。");
            return;
        }
        if (!IPAddress.TryParse(PlcHost, out _))
            throw new ArgumentException("请填写真实 PLC IP。");
        if (Protocol == PlcProtocol.S7)
        {
            if (S7Db is < 1 or > ushort.MaxValue || S7Slot < 0 || S7Rack < 0
                || !Enum.IsDefined(S7Cpu)
                || S7Input % 2 != 0 || S7Output % 2 != 0)
                throw new ArgumentException("S7 DB、机架、槽号或 WORD 偏移无效。");
            ValidateWordRange(S7Input / 2, S7Output / 2);
        }
        else if (Protocol == PlcProtocol.ModbusTcp)
        {
            if (ModbusPort is < 1 or > ushort.MaxValue || ModbusUnit is 0 or > 247)
                throw new ArgumentException("Modbus TCP 端口或站号无效。");
            ValidateWordRange(ModbusInput, ModbusOutput);
        }
        else
            throw new ArgumentException("未知的 PLC 通信协议。");
    }

    private static void ValidateWordRange(int input, int output)
    {
        int input_end = input + RegisterPlc.INPUT_WORDS - 1;
        int output_end = output + RegisterPlc.OUTPUT_WORDS - 1;
        bool overlaps = input <= output_end && output <= input_end;
        if (input is < 0 or > ushort.MaxValue || output is < 0 or > ushort.MaxValue
            || input_end > ushort.MaxValue || output_end > ushort.MaxValue || overlaps)
            throw new ArgumentException("PLC 输入输出地址越界或互相重叠。");
    }
}
