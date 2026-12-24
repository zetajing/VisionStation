namespace PersonTrack.Infrastructure.Storage;

/// <summary>运行数据默认放在 %LOCALAPPDATA%\PersonTrack，避免安装目录权限与升级覆盖问题。</summary>
public sealed class PersonTrackPaths
{
    public string Root { get; }
    public string Logs { get; }
    public string Exports { get; }
    public string Snapshots { get; }
    public string Models { get; }
    public string Database { get; }
    public string SettingsFile { get; }

    public PersonTrackPaths(string root)
    {
        if (string.IsNullOrWhiteSpace(root)) throw new ArgumentException("数据目录不能为空。", nameof(root));
        if (!Path.IsPathFullyQualified(root)) throw new ArgumentException("数据目录必须为绝对路径。", nameof(root));
        Root = Path.GetFullPath(root);
        Logs = Path.Combine(Root, "logs");
        Exports = Path.Combine(Root, "exports");
        Snapshots = Path.Combine(Root, "snapshots");
        Models = Path.Combine(Root, "models");
        Database = Path.Combine(Root, "persontrack.db");
        SettingsFile = Path.Combine(Root, "settings.json");
        foreach (string directory in new[] { Root, Logs, Exports, Snapshots, Models })
            Directory.CreateDirectory(directory);
    }

    public static PersonTrackPaths CreateDefault()
    {
        string? configured = Environment.GetEnvironmentVariable("PERSONTRACK_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            if (!Path.IsPathFullyQualified(configured))
                throw new ArgumentException("PERSONTRACK_DATA_DIR 必须为绝对路径。");
            return new PersonTrackPaths(configured);
        }
        return new PersonTrackPaths(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonTrack"));
    }
}

