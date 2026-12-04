using OpenCvSharp;
using Vision.Algorithms;

namespace CirclipBatch;

internal static class Program
{
    private const string PICK_DIRECTORY = "--pick";
    private const string RESULTS_DIRECTORY = "_circlip_results";
    private const string PNG_EXTENSION = ".png";
    private const string OK = "OK";
    private const string NG = "NG";
    private const int FILE_ERROR = 2;
    private const int LABEL_STROKE = 5;
    private static readonly Point LABEL_POSITION = new(50, 100);
    private static readonly Scalar LABEL_OUTLINE = Scalar.Black;
    private static readonly HashSet<string> IMAGE_EXTENSIONS = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", PNG_EXTENSION, ".bmp", ".tif", ".tiff"
    };

    [STAThread]
    private static int Main(string[] arguments)
    {
        try
        {
            string? source_path = arguments.FirstOrDefault();
            if (source_path is null or PICK_DIRECTORY)
            {
                using FolderBrowserDialog picker = new() { Description = "选择卡簧图片目录" };
                if (picker.ShowDialog() != DialogResult.OK)
                    return 0;
                source_path = picker.SelectedPath;
            }

            source_path = Path.GetFullPath(source_path);
            string output_base = arguments.ElementAtOrDefault(1) ?? source_path;
            return InspectDirectory(source_path, Path.GetFullPath(output_base));
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"批处理失败：{error.Message}");
            return FILE_ERROR;
        }
    }

    private static int InspectDirectory(string source_path, string output_base)
    {
        string[] files = EnumerateImages(source_path)
            .Order(StringComparer.OrdinalIgnoreCase).ToArray();
        if (files.Length == 0)
        {
            Console.WriteLine("目录中没有支持的图片。");
            return 0;
        }

        // 每次使用独立目录，重复运行或同时运行时也能保留各批结果。
        string suffix = Path.GetRandomFileName();
        string run_path = Path.Combine(output_base, RESULTS_DIRECTORY,
            $"{DateTime.Now:yyyyMMdd_HHmmss}_{suffix}");
        Directory.CreateDirectory(run_path);
        int ok_count = 0;
        int ng_count = 0;
        int error_count = 0;
        foreach (string file_path in files)
        {
            string relative_path = Path.GetRelativePath(source_path, file_path);
            try
            {
                if (InspectAndSave(file_path, relative_path, run_path))
                    ok_count++;
                else
                    ng_count++;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException
                or InvalidDataException or OpenCVException)
            {
                error_count++;
                Console.Error.WriteLine($"ERROR  {relative_path}  {error.Message}");
            }
        }
        Console.WriteLine($"OK {ok_count} 张，NG {ng_count} 张，处理失败 {error_count} 张。");
        Console.WriteLine($"结果目录：{run_path}");
        return error_count == 0 ? 0 : FILE_ERROR;
    }

    private static IEnumerable<string> EnumerateImages(string source_path)
    {
        Stack<string> pending = new();
        pending.Push(source_path);
        while (pending.TryPop(out string? folder))
        {
            foreach (string file in Directory.EnumerateFiles(folder))
            {
                if (IMAGE_EXTENSIONS.Contains(Path.GetExtension(file)))
                    yield return file;
            }

            foreach (DirectoryInfo child in new DirectoryInfo(folder).EnumerateDirectories())
            {
                if (child.Name.Equals(RESULTS_DIRECTORY, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!child.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    pending.Push(child.FullName);
            }
        }
    }

    private static bool InspectAndSave(string file_path, string relative_path, string run_path)
    {
        byte[] bytes = File.ReadAllBytes(file_path);
        using Mat image = Cv2.ImDecode(bytes, ImreadModes.Color);
        if (image.Empty())
            throw new InvalidDataException("无法解码图片。");

        Inspection result = CirclipInspection.Inspect(image);
        string status = result.IsOk ? OK : NG;
        string label = $"{status} - {Describe(result)}";
        DrawAnnotation(image, result, label);

        // 保留原扩展名再加 .png，同目录的同名 JPG 和 BMP 都能各自保存。
        string output_path = Path.Combine(run_path, status, relative_path + PNG_EXTENSION);
        Directory.CreateDirectory(Path.GetDirectoryName(output_path)!);
        if (!Cv2.ImEncode(PNG_EXTENSION, image, out byte[] encoded))
            throw new IOException("标注图编码失败。");
        File.WriteAllBytes(output_path, encoded);
        Console.WriteLine($"{label}  {relative_path}");
        return result.IsOk;
    }

    private static string Describe(Inspection result)
    {
        return result.Finding switch
        {
            Finding.Correct => FormattableString.Invariant($"{result.Distance:F1} px"),
            Finding.DistanceOutOfRange =>
                FormattableString.Invariant($"{result.Distance:F1} px (out of range)"),
            Finding.RingNotDetected => "Ring not detected",
            Finding.HolesUnclear => "Holes unclear",
            Finding.ImageSize =>
                $"Expected {CirclipInspection.IMAGE_WIDTH} x {CirclipInspection.IMAGE_HEIGHT}",
            _ => throw new ArgumentOutOfRangeException(nameof(result))
        };
    }

    private static void DrawAnnotation(Mat image, Inspection result, string label)
    {
        Scalar color = result.IsOk ? new Scalar(50, 225, 55) : new Scalar(35, 45, 255);
        const HersheyFonts FONT = HersheyFonts.HersheySimplex;
        const double FONT_SCALE = 2.2;
        Point origin = LABEL_POSITION;
        if (image.Height < LABEL_POSITION.Y)
            origin = new Point(0, image.Height - 1);
        Cv2.PutText(image, label, origin, FONT, FONT_SCALE, LABEL_OUTLINE,
            LABEL_STROKE * 2, LineTypes.AntiAlias);
        Cv2.PutText(image, label, origin, FONT, FONT_SCALE, color, LABEL_STROKE,
            LineTypes.AntiAlias);

        if (result.Holes is not { } holes)
            return;
        Point first = (Point)holes[0].Center;
        Point second = (Point)holes[1].Center;
        Cv2.Line(image, first, second, color, LABEL_STROKE, LineTypes.AntiAlias);
        foreach (Hole hole in holes)
        {
            RotatedRect ellipse = new(hole.Center, hole.Size, hole.Angle);
            Cv2.Ellipse(image, ellipse, color, LABEL_STROKE, LineTypes.AntiAlias);
            Cv2.Circle(image, (Point)hole.Center, LABEL_STROKE, color, -1, LineTypes.AntiAlias);
        }
    }
}
