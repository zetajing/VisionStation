using System.Text;
using System.Text.Json;

namespace Vision.Training;

internal sealed record DatasetExport(string Directory, string Manifest, int Train, int Validation);

internal sealed record DatasetIssue(string Message, bool IsValidationMissing = false);
internal sealed record DatasetPlan(LabelProject Project, string[] Classes, LabelImage[] Reviewed);

internal static class YoloDataset
{
    public static (DatasetPlan? Plan, DatasetIssue? Issue) Prepare(LabelProject project)
    {
        LabelImage[] reviewed = project.Data.Images.Where(image => image.IsReviewed).ToArray();
        DatasetIssue? issue = CheckLabels(reviewed, project.Data.Classes);
        if (issue is not null) return (null, issue);
        return (new DatasetPlan(project, project.Data.Classes.ToArray(), reviewed), null);
    }

    public static DatasetExport Export(DatasetPlan plan, CancellationToken token = default)
    {
        LabelImage[] reviewed = plan.Reviewed;
        int train_count = reviewed.Count(image => image.Split == DatasetSplit.Train);
        int validation_count = reviewed.Length - train_count;
        string name = DateTime.Now.ToString("yyyyMMdd-HHmmss")
            + "-" + Guid.NewGuid().ToString("N")[..8];
        LabelProject project = plan.Project;
        string root = Path.Combine(project.Root, "exports", name);
        foreach (string split in new[] { "train", "val" })
        {
            Directory.CreateDirectory(Path.Combine(root, "images", split));
            Directory.CreateDirectory(Path.Combine(root, "labels", split));
        }
        foreach (LabelImage image in reviewed)
        {
            token.ThrowIfCancellationRequested();
            ExportImage(project, root, image);
        }
        token.ThrowIfCancellationRequested();
        string manifest = Path.Combine(root, "dataset.yaml");
        // 清单最后写入；意外中断的目录无法作为完整数据集启动训练。
        WriteManifest(manifest, root, plan.Classes);
        return new DatasetExport(root, manifest, train_count, validation_count);
    }

    private static DatasetIssue? CheckLabels(LabelImage[] images, List<string> classes)
    {
        if (classes.Count == 0)
            return new DatasetIssue("请先添加至少一个类别。");
        foreach (DatasetSplit split in Enum.GetValues<DatasetSplit>())
        {
            HashSet<int> labels = images.Where(image => image.Split == split)
                .SelectMany(image => image.Boxes).Select(box => box.ClassId).ToHashSet();
            if (labels.Count == 0 && split == DatasetSplit.Validation)
                return new DatasetIssue("验证集至少需要一张已画框并确认的图片。",
                    IsValidationMissing: true);
            if (labels.Count == 0)
                return new DatasetIssue("训练集至少需要一张已画框并确认的图片。");
            if (split == DatasetSplit.Train && labels.Count != classes.Count)
            {
                string missing = string.Join("、",
                    classes.Where((_, index) => !labels.Contains(index)));
                return new DatasetIssue($"训练集缺少已确认的类别：{missing}。");
            }
        }
        return null;
    }

    private static void ExportImage(LabelProject project, string root, LabelImage image)
    {
        string split = image.Split == DatasetSplit.Train ? "train" : "val";
        string filename = image.Id + LabelProject.IMAGE_EXTENSION;
        string source = project.GetImagePath(image);
        File.Copy(source, Path.Combine(root, "images", split, filename));
        string label_path = Path.Combine(root, "labels", split, image.Id + ".txt");
        File.WriteAllLines(label_path, image.Boxes.Select(FormatBox));
    }

    internal static string FormatBox(BoxLabel box)
    {
        float width = box.Right - box.Left;
        float height = box.Bottom - box.Top;
        float center_x = box.Left + width / 2;
        float center_y = box.Top + height / 2;
        return FormattableString.Invariant(
            $"{box.ClassId} {center_x:F8} {center_y:F8} {width:F8} {height:F8}");
    }

    private static void WriteManifest(string manifest, string root, IReadOnlyList<string> classes)
    {
        StringBuilder text = new();
        text.AppendLine($"path: {JsonSerializer.Serialize(root.Replace('\\', '/'))}");
        text.AppendLine("train: images/train");
        text.AppendLine("val: images/val");
        text.AppendLine("names:");
        for (int i = 0; i < classes.Count; i++)
            text.AppendLine($"  {i}: {JsonSerializer.Serialize(classes[i])}");
        File.WriteAllText(manifest, text.ToString());
    }
}
