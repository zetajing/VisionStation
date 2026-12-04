namespace Vision.Infrastructure.Storage;

/// <summary>运行数据放在用户目录，避免安装目录写权限和升级覆盖问题。</summary>
public sealed class AppPaths
{
    public string Root { get; }
    public string Recipes { get; }
    public string Images { get; }
    public string Samples { get; }
    public string Logs { get; }
    public string Database { get; }
    public string Models => Path.Combine(Root, "models");

    public AppPaths(string root)
    {
        Root = Path.GetFullPath(root);
        Recipes = Path.Combine(Root, "recipes");
        Images = Path.Combine(Root, "images");
        Samples = Path.Combine(Root, "samples");
        Logs = Path.Combine(Root, "logs");
        Database = Path.Combine(Root, "results.db");
        foreach (string directory in new[] { Root, Recipes, Images, Samples, Logs, Models })
            Directory.CreateDirectory(directory);
    }

    public static AppPaths CreateDefault()
    {
        string? configured = Environment.GetEnvironmentVariable("VISIONSTATION_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            if (!Path.IsPathFullyQualified(configured))
                throw new ArgumentException("VISIONSTATION_DATA_DIR 必须为绝对路径。");
            return new AppPaths(configured);
        }
        return new AppPaths(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VisionStation"));
    }
}
