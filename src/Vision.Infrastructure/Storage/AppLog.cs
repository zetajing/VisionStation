namespace Vision.Infrastructure.Storage;

/// <summary>记录实际操作和异常详情；日志写失败仍向上报告，不静默吞掉。</summary>
public sealed class AppLog
{
    private readonly AppPaths paths;
    private readonly object writeLock = new();
    public AppLog(AppPaths paths) { this.paths = paths; }

    public void Write(string message, Exception? exception = null)
    {
        lock (writeLock)
        {
            string path = Path.Combine(paths.Logs, $"{DateTime.Today:yyyy-MM-dd}.log");
            string line = $"{DateTimeOffset.Now:O} {message}";
            if (exception != null) line += Environment.NewLine + exception;
            File.AppendAllText(path, line + Environment.NewLine);
        }
    }

    public string ReadToday()
    {
        lock (writeLock)
        {
            string path = Path.Combine(paths.Logs, $"{DateTime.Today:yyyy-MM-dd}.log");
            return File.Exists(path) ? File.ReadAllText(path) : "今天还没有日志。";
        }
    }
}
