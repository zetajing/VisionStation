using System.Drawing.Imaging;
using System.Security.Cryptography;
using System.Text.Json;

namespace Vision.Training;

internal enum DatasetSplit { Train, Validation }

internal sealed record BoxLabel(int ClassId, float Left, float Top, float Right, float Bottom)
{
    public bool IsValid(int class_count) => ClassId >= 0 && ClassId < class_count
        && Left >= 0 && Top >= 0 && Left < Right && Top < Bottom && Right <= 1 && Bottom <= 1;
}

internal sealed class LabelImage
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public DatasetSplit Split { get; set; }
    public bool IsReviewed { get; set; }
    public List<BoxLabel> Boxes { get; set; } = new();
}

internal sealed class Labels
{
    public List<string> Classes { get; set; } = new();
    public List<LabelImage> Images { get; set; } = new();
}

internal sealed class LabelProject
{
    internal const string MANIFEST = "vision-training.json";
    internal const string SOURCE_DIRECTORY = "source";
    internal const string IMAGE_EXTENSION = ".png";
    private static readonly JsonSerializerOptions JSON = new() { WriteIndented = true };
    private static readonly HashSet<string> IMAGE_TYPES = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", IMAGE_EXTENSION, ".bmp", ".tif", ".tiff"
    };

    public string Root { get; }
    public string Source { get; }
    public Labels Data { get; }

    private LabelProject(string root, Labels data)
    {
        Root = root;
        Source = Path.Combine(root, SOURCE_DIRECTORY);
        Data = data;
    }

    public static LabelProject Open(string folder)
    {
        string root = Path.GetFullPath(folder);
        string manifest = Path.Combine(root, MANIFEST);
        if (!File.Exists(manifest))
        {
            LabelProject created = new(root, new Labels());
            created.Save();
            return created;
        }

        Labels data = JsonSerializer.Deserialize<Labels>(File.ReadAllBytes(manifest))
            ?? throw new InvalidDataException("标注项目文件为空。");
        Validate(data);
        return new LabelProject(root, data);
    }

    public static bool IsImageFile(string path) => IMAGE_TYPES.Contains(Path.GetExtension(path));
    public string GetImagePath(LabelImage image) =>
        Path.Combine(Source, image.Id + IMAGE_EXTENSION);

    public void AddClass(string name)
    {
        if (!IsValidClass(name) || Data.Classes.Contains(name, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("类别名称须为 1～40 个字符，且不能重复。");
        Data.Classes.Add(name);
        Save();
    }

    public void RenameClass(int index, string name)
    {
        if (!IsValidClass(name) || Data.Classes.Where((_, i) => i != index)
            .Contains(name, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("类别名称须为 1～40 个字符，且不能重复。");
        Data.Classes[index] = name;
        Save();
    }

    public int Import(IEnumerable<string> paths, DatasetSplit split, Action<string> report,
        CancellationToken token = default)
    {
        HashSet<string> known = Data.Images.Select(image => image.Id)
            .ToHashSet(StringComparer.Ordinal);
        Directory.CreateDirectory(Source);
        int imported = 0;
        try
        {
            foreach (string path in paths.Where(IsImageFile))
            {
                token.ThrowIfCancellationRequested();
                if (IsProjectOutput(path))
                    continue;
                try
                {
                    if (!TryImport(path, split, known)) continue;
                    imported++;
                }
                catch (Exception error) when (error is ArgumentException or IOException
                    or UnauthorizedAccessException or NotSupportedException)
                {
                    report($"跳过 {Path.GetFileName(path)}：{error.Message}");
                }
            }
        }
        finally { if (imported > 0) Save(); }
        return imported;
    }

    private bool IsProjectOutput(string path)
    {
        string relative = Path.GetRelativePath(Root, path);
        string first = relative.Split(Path.DirectorySeparatorChar, 2)[0];
        return IsProjectOutputDirectory(first);
    }

    internal static bool IsProjectOutputDirectory(string name) =>
        name.Equals(SOURCE_DIRECTORY, StringComparison.OrdinalIgnoreCase)
        || name.Equals("exports", StringComparison.OrdinalIgnoreCase)
        || name.Equals("runs", StringComparison.OrdinalIgnoreCase);

    private bool TryImport(string path, DatasetSplit split, HashSet<string> known)
    {
        byte[] data = File.ReadAllBytes(path);
        string id = Convert.ToHexString(SHA256.HashData(data));
        if (known.Contains(id))
            return false;

        using MemoryStream input = new(data);
        using Image bitmap = Image.FromStream(input, useEmbeddedColorManagement: true,
            validateImageData: true);
        LabelImage image = new() { Id = id, Name = Path.GetFileName(path), Split = split };
        string destination = GetImagePath(image);
        // 存一份统一方向和像素格式的 PNG，确保框的位置和训练读取的像素一致。
        using Bitmap normalized = new(bitmap.Width, bitmap.Height, PixelFormat.Format24bppRgb);
        using (Graphics graphics = Graphics.FromImage(normalized))
            graphics.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height);
        WriteAtomically(destination, stream => normalized.Save(stream, ImageFormat.Png));
        known.Add(id);
        Data.Images.Add(image);
        return true;
    }

    public void Save()
    {
        Directory.CreateDirectory(Root);
        WriteAtomically(Path.Combine(Root, MANIFEST), stream =>
            JsonSerializer.Serialize(stream, Data, JSON));
    }

    private static void WriteAtomically(string path, Action<FileStream> write)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write))
                write(stream);
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    private static bool IsValidClass(string? name) => name is { Length: > 0 and <= 40 }
        && !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl);

    private static void Validate(Labels data)
    {
        if (data.Classes is null || data.Images is null
            || data.Classes.Any(name => !IsValidClass(name))
            || data.Classes.Distinct(StringComparer.OrdinalIgnoreCase).Count()
                != data.Classes.Count)
            throw new InvalidDataException("标注项目的类别内容无效。");
        HashSet<string> ids = new(StringComparer.Ordinal);
        foreach (LabelImage image in data.Images)
        {
            if (image?.Id is not { Length: 64 } id || !id.All(char.IsAsciiHexDigitUpper)
                || !ids.Add(id) || string.IsNullOrWhiteSpace(image.Name)
                || !Enum.IsDefined(image.Split) || image.Boxes is null
                || image.Boxes.Any(box => box?.IsValid(data.Classes.Count) != true))
                throw new InvalidDataException("标注项目有无法使用的图片条目或标注框。");
        }
    }
}
