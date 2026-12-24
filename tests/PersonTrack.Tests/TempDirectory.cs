namespace PersonTrack.Tests;

/// <summary>在仓库内创建临时目录，避免受限账户无法写入系统临时目录。</summary>
internal sealed class TempDirectory : IDisposable
{
    private const string ROOT_NAME = ".test-temp";

    public string Path { get; }

    private TempDirectory(string path) => Path = path;

    public static TempDirectory Create()
    {
        string root = System.IO.Path.Combine(AppContext.BaseDirectory, ROOT_NAME);
        Directory.CreateDirectory(root);
        string path = System.IO.Path.Combine(root, Guid.NewGuid().ToString("N"));
        return new TempDirectory(Directory.CreateDirectory(path).FullName);
    }

    public void Dispose()
    {
        try { Directory.Delete(Path, recursive: true); }
        catch (DirectoryNotFoundException) { }
    }
}

