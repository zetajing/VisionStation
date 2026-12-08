using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Vision.Training;

internal sealed record TrainOptions(int ImageSize, int Epochs, int Batch, bool UseGpu);

internal static class TrainingRunner
{
    private const string PYTHON_NAME = "python.exe";
    private const int PYTHON_NOT_FOUND = 9009;
    internal const string PYTHON_SETUP_HINT =
        "请安装 Python 3.12，点击“选择 Python”选中 python.exe，再点“安装训练依赖”。";
    private const string TORCH_CPU_INDEX = "https://download.pytorch.org/whl/cpu";
    private static readonly Regex ANSI_SEQUENCE = new(@"\x1B\[[0-?]*[ -/]*[@-~]");
    private static readonly string ENVIRONMENT = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "VisionTraining", "venv");
    internal static string ManagedPython => Path.Combine(ENVIRONMENT, "Scripts", PYTHON_NAME);

    public static string? ResolvePython(string input)
    {
        string configured = input.Trim().Trim('"');
        if (configured.Length > 0
            && !configured.Equals("python", StringComparison.OrdinalIgnoreCase)
            && !configured.Equals(PYTHON_NAME, StringComparison.OrdinalIgnoreCase))
            return IsPythonFile(configured) ? configured : null;

        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string program_files = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string[] standard =
        [
            ManagedPython,
            Path.Combine(local, "Programs", "Python", "Python312", PYTHON_NAME),
            Path.Combine(program_files, "Python312", PYTHON_NAME)
        ];
        string[] search_paths = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<string> path_candidates = search_paths.Select(path =>
            Path.Combine(path.Trim().Trim('"'), PYTHON_NAME));
        return standard.Concat(path_candidates).FirstOrDefault(IsPythonFile);
    }

    private static bool IsPythonFile(string path)
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string aliases = Path.Combine(local, "Microsoft", "WindowsApps")
            + Path.DirectorySeparatorChar;
        // 商店的占位程序名也叫 python.exe，但没安装解释器时会返回 9009。
        return Path.IsPathFullyQualified(path) && File.Exists(path)
            && !Path.GetFullPath(path).StartsWith(aliases, StringComparison.OrdinalIgnoreCase);
    }

    public static string? FindLatestModel(string project_root)
    {
        string runs = Path.Combine(project_root, "runs");
        if (!Directory.Exists(runs)) return null;
        return Directory.EnumerateDirectories(runs).OrderDescending()
            .Select(GetModelPath).FirstOrDefault(HasModelFiles);
    }

    public static async Task PrepareAsync(string python, string work_dir,
        IProgress<string> feedback, CancellationToken token)
    {
        feedback.Report($"Python 安装来源：{python}");
        if (!File.Exists(ManagedPython))
        {
            await RunAsync(python, ["-I", "-m", "venv", ENVIRONMENT], work_dir, feedback, token);
        }
        // 普通工控机使用 CPU 版，避免首次安装下载整套 CUDA 依赖。
        await RunAsync(ManagedPython, ["-I", "-m", "pip", "install", "--index-url",
            TORCH_CPU_INDEX, "torch", "torchvision"], work_dir, feedback, token);
        await RunAsync(ManagedPython, ["-I", "-m", "pip", "install", "ultralytics==8.3.196",
            "onnx", "onnxslim"], work_dir, feedback, token);
    }

    public static async Task<string> TrainAsync(string python, DatasetExport dataset,
        string project_root, TrainOptions options, IProgress<string> feedback,
        CancellationToken token)
    {
        // 同一项目复用下载的初始权重，每次训练的输出仍保存到独立目录。
        string runs = Path.Combine(project_root, "runs");
        string output = Path.Combine(runs, Path.GetFileName(dataset.Directory));
        Directory.CreateDirectory(output);
        PrepareTrainingFonts(runs);
        feedback.Report($"训练使用的 Python：{python}");
        await RunAsync(python, ["-I", "-X", "utf8", "-c", "import ultralytics, onnx, onnxslim"],
            runs, feedback, token, "训练依赖检查失败，请查看日志或点“安装训练依赖”。");
        string driver = Path.Combine(AppContext.BaseDirectory, "train_yolo.py");
        string source = dataset.Manifest;
        string size = options.ImageSize.ToString(CultureInfo.InvariantCulture);
        string epochs = options.Epochs.ToString(CultureInfo.InvariantCulture);
        string batch = options.Batch.ToString(CultureInfo.InvariantCulture);
        string device = options.UseGpu ? "0" : "cpu";
        await RunAsync(python, ["-I", "-X", "utf8", "-u", driver, source, output, size, epochs,
            batch, device], runs, feedback, token);
        string model = GetModelPath(output);
        if (!HasModelFiles(model))
            throw new InvalidDataException("训练未生成可用的 best.onnx。");
        return model;
    }

    private static string GetModelPath(string run) =>
        Path.Combine(run, "inspection", "weights", "best.onnx");

    private static bool HasModelFiles(string path) =>
        File.Exists(path) && new FileInfo(path).Length > 0
        && File.Exists(Path.ChangeExtension(path, ".json"));

    private static void PrepareTrainingFonts(string folder)
    {
        // Ultralytics 检查数据集时会向外网下载字体。优先使用 Windows 已安装的字体。
        string cache = Path.Combine(folder, "settings", "Ultralytics");
        Directory.CreateDirectory(cache);
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        CopyFontIfPresent(Path.Combine(fonts, "arial.ttf"), Path.Combine(cache, "Arial.ttf"));
        string chinese_font = Path.Combine(fonts, "msyh.ttc");
        if (!File.Exists(chinese_font)) chinese_font = Path.Combine(fonts, "simsun.ttc");
        CopyFontIfPresent(chinese_font, Path.Combine(cache, "Arial.Unicode.ttf"));
    }

    private static void CopyFontIfPresent(string source, string destination)
    {
        if (File.Exists(source) && !File.Exists(destination)) File.Copy(source, destination);
    }

    private static async Task RunAsync(string python, string[] arguments, string folder,
        IProgress<string> feedback, CancellationToken token, string? failure_hint = null)
    {
        token.ThrowIfCancellationRequested();
        using Process process = new() { StartInfo = CreateStartInfo(python, arguments, folder) };
        try
        {
            if (!process.Start())
                throw new InvalidOperationException("无法启动 Python。");
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            throw new InvalidOperationException("请安装 Python 3.12 或选择可用的 python.exe。", error);
        }
        Task stdout = ReadLogAsync(process.StandardOutput, feedback);
        Task stderr = ReadLogAsync(process.StandardError, feedback);
        try { await process.WaitForExitAsync(token).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            // 停止时也结束库启动的子进程，避免后台继续改写训练权重。
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync().ConfigureAwait(false);
            await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
            throw;
        }
        await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
        if (process.ExitCode == 0) return;
        feedback.Report($"Python 退出码：{process.ExitCode}");
        if (process.ExitCode == PYTHON_NOT_FOUND)
            throw new InvalidOperationException(
                $"Python 启动失败（{PYTHON_NOT_FOUND}）。{PYTHON_SETUP_HINT}");
        throw new InvalidOperationException(failure_hint
            ?? $"Python 退出码 {process.ExitCode}，请查看训练日志。");
    }

    private static ProcessStartInfo CreateStartInfo(string python, string[] arguments,
        string folder)
    {
        ProcessStartInfo start = new(python)
        {
            WorkingDirectory = folder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8
        };
        foreach (string argument in arguments) start.ArgumentList.Add(argument);
        start.Environment["YOLO_CONFIG_DIR"] = Path.Combine(folder, "settings");
        start.Environment["MPLCONFIGDIR"] = Path.Combine(folder, "settings", "matplotlib");
        return start;
    }

    private static async Task ReadLogAsync(StreamReader reader, IProgress<string> feedback)
    {
        string? line;
        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) is not null)
        {
            string message = ANSI_SEQUENCE.Replace(line, "");
            if (!string.IsNullOrWhiteSpace(message)) feedback.Report(message);
        }
    }
}
