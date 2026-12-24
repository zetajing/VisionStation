using System.Security.Cryptography;
using System.Text;

namespace PersonTrack.Core.Tracking;

/// <summary>生成可复现的事件编号：相同会话、门、轨迹与时间重复分析得到相同编号，便于数据库去重。</summary>
public static class EventIdentity
{
    public static string Create(string prefix, params string[] parts)
    {
        string text = string.Join("|", parts);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        string hex = Convert.ToHexString(hash).ToLowerInvariant();
        return prefix + "-" + hex[..24];
    }
}

