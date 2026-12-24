using System.Text.Json;

namespace PersonTrack.Infrastructure.Storage;

/// <summary>配置文件与数据库 JSON 列共用的序列化选项。</summary>
internal static class PersonTrackJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };
}

