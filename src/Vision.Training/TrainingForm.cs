using System.Diagnostics;

namespace Vision.Training;

internal sealed partial class TrainingForm : Form
{
    private const string RESULT_IMAGE_SUFFIX = ".result.png";
    private const string ORIGINAL_IMAGE_SUFFIX = ".original.png";
    private LabelProject? project;
    private LabelImage? current_image;
    private CancellationTokenSource? operation;
    private string? last_model;
    private bool is_refreshing;

    internal TrainingForm()
    {
        BuildLayout();
        python.Text = FindPython();
        images.SelectedIndexChanged += (_, _) => { if (!is_refreshing) RunSafe(SelectImage); };
        boxes.SelectedIndexChanged += (_, _) => { if (!is_refreshing) RefreshCanvas(); };
        split.SelectedIndexChanged += (_, _) => { if (!is_refreshing) RunSafe(ChangeSplit); };
        canvas.BoxDrawn += rectangle => RunSafe(() => AddBox(rectangle));
        canvas.BoxEdited += (index, rectangle) => RunSafe(() => EditBox(index, rectangle));
        canvas.BoxSelected += index => boxes.SelectedIndex = index;
        ShowProject();
    }

    internal void ShowProjectForCheck(LabelProject opened)
    {
        project = opened;
        ShowProject();
        RefreshImages(0);
    }

    protected override bool ProcessCmdKey(ref Message message, Keys keys)
    {
        if (tabs.SelectedTab != annotation_tab || class_name.Focused || project is null
            || operation is not null || (keys & Keys.Modifiers) != Keys.None)
            return base.ProcessCmdKey(ref message, keys);
        if (keys == Keys.A) MoveImage(-1);
        else if (keys == Keys.D) MoveImage(1);
        else if (keys == Keys.F) Confirm(false);
        else if (keys == Keys.N) Confirm(true);
        else if (keys == Keys.C) CopyPreviousBoxes();
        else if (keys == Keys.Delete) DeleteBox();
        else
        {
            int index = (int)keys - (int)Keys.D1;
            if (index < 0 || index >= Math.Min(9, classes.Items.Count))
                return base.ProcessCmdKey(ref message, keys);
            classes.SelectedIndex = index;
        }
        return true;
    }

    protected override void OnFormClosing(FormClosingEventArgs args)
    {
        base.OnFormClosing(args);
        if (operation is null) return;
        args.Cancel = true;
        operation.Cancel();
        status.Text = "正在结束后台任务，结束后即可关闭。";
    }

    private void OpenProject()
    {
        RunSafe(() =>
        {
            using FolderBrowserDialog picker = new()
            {
                Description = "选择项目目录，也可以新建一个目录",
                UseDescriptionForTitle = true
            };
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            LabelProject opened = LabelProject.Open(picker.SelectedPath);
            last_model = TrainingRunner.FindLatestModel(opened.Root);
            project = opened;
            ShowProject();
        });
    }

    private void ShowProject()
    {
        project_name.Text = project?.Root ?? "请选择标注项目目录";
        classes.Items.Clear();
        if (project is not null)
            classes.Items.AddRange(project.Data.Classes.Cast<object>().ToArray());
        if (classes.Items.Count > 0) classes.SelectedIndex = 0;
        int next = project?.Data.Images.FindIndex(image => !image.IsReviewed) ?? 0;
        RefreshImages(next);
        RefreshOperationControls();
        status.Text = project is null
            ? "新建或打开项目后即可导入样图。"
            : "左键画框，滚轮缩放，右键拖动。A/D 翻页，F 确认，N 无目标，C 复制框。";
    }

    private void ImportFiles()
    {
        RunSafe(() =>
        {
            using OpenFileDialog picker = new()
            {
                Multiselect = true,
                Filter = "图片|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff",
                Title = "选择要导入的图片"
            };
            if (picker.ShowDialog(this) == DialogResult.OK) _ = ImportAsync(picker.FileNames);
        });
    }

    private void ImportFolder()
    {
        RunSafe(() =>
        {
            using FolderBrowserDialog picker = new() { Description = "选择样图目录" };
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            EnumerationOptions options = new()
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden
                    | FileAttributes.System
            };
            IEnumerable<string> files = Directory.EnumerateFiles(picker.SelectedPath, "*", options);
            _ = ImportAsync(files.Where(IsSampleFile));
        });
    }

    private static bool IsSampleFile(string path)
    {
        if (!path.EndsWith(RESULT_IMAGE_SUFFIX, StringComparison.OrdinalIgnoreCase)) return true;
        // 批量导入现场档案时，避免把已画检测框的结果图也放进现场训练集。
        string original = path[..^RESULT_IMAGE_SUFFIX.Length] + ORIGINAL_IMAGE_SUFFIX;
        return !File.Exists(original);
    }

    private async Task ImportAsync(IEnumerable<string> files)
    {
        LabelProject current = RequireProject();
        DatasetSplit target = import_validation.Checked
            ? DatasetSplit.Validation : DatasetSplit.Train;
        int previous_count = current.Data.Images.Count;
        try
        {
            await RunOperationAsync(async (progress, token) =>
            {
                int count = await Task.Run(
                    () => current.Import(files, target, progress.Report, token), token);
                status.Text = $"新增 {count} 张图片。";
            });
        }
        finally { RunSafe(() => RefreshImages(previous_count)); }
    }

    private void RefreshImages(int index)
    {
        is_refreshing = true;
        try
        {
            images.Items.Clear();
            if (project is not null)
            {
                object[] descriptions = project.Data.Images.Select(DescribeImage).ToArray();
                images.Items.AddRange(descriptions);
            }
            if (images.Items.Count > 0)
                images.SelectedIndex = Math.Clamp(index, 0, images.Items.Count - 1);
        }
        finally { is_refreshing = false; }
        SelectImage();
        RefreshCounts();
    }

    private static string DescribeImage(LabelImage image)
    {
        string mark = image.IsReviewed ? image.Boxes.Count == 0 ? "空" : "✓" : "○";
        string usage = image.Split == DatasetSplit.Train ? "训" : "验";
        return $"{mark} {usage}  {image.Name}";
    }

    private void SelectImage()
    {
        current_image = null;
        if (project is not null && images.SelectedIndex >= 0)
        {
            LabelImage next = project.Data.Images[images.SelectedIndex];
            try { canvas.LoadImage(project.GetImagePath(next)); }
            catch
            {
                canvas.LoadImage(null);
                RefreshBoxes();
                throw;
            }
            current_image = next;
        }
        else
            canvas.LoadImage(null);
        is_refreshing = true;
        try { split.SelectedIndex = current_image is null ? -1 : (int)current_image.Split; }
        finally { is_refreshing = false; }
        RefreshBoxes();
    }

    private void RefreshCounts()
    {
        IReadOnlyList<LabelImage> all = (IReadOnlyList<LabelImage>?)project?.Data.Images
            ?? Array.Empty<LabelImage>();
        int reviewed = all.Count(image => image.IsReviewed);
        int validation = all.Count(image =>
            image.IsReviewed && image.Split == DatasetSplit.Validation);
        counts.Text = $"已确认 {reviewed}/{all.Count}   训练 {reviewed - validation}   验证 {validation}";
    }

    private void RefreshBoxes(int index = -1)
    {
        is_refreshing = true;
        try
        {
            boxes.Items.Clear();
            if (current_image is not null && project is not null)
            {
                foreach (BoxLabel box in current_image.Boxes)
                {
                    string name = project.Data.Classes[box.ClassId];
                    boxes.Items.Add($"{boxes.Items.Count + 1}. {name}");
                }
            }
            if (index >= 0 && boxes.Items.Count > 0)
                boxes.SelectedIndex = Math.Min(index, boxes.Items.Count - 1);
        }
        finally { is_refreshing = false; }
        RefreshCanvas();
    }

    private void RefreshCanvas()
    {
        IReadOnlyList<BoxLabel> labels = (IReadOnlyList<BoxLabel>?)current_image?.Boxes
            ?? Array.Empty<BoxLabel>();
        IReadOnlyList<string> names = (IReadOnlyList<string>?)project?.Data.Classes
            ?? Array.Empty<string>();
        canvas.ShowLabels(labels, names, boxes.SelectedIndex);
    }

    private void ChangeClass(bool is_rename)
    {
        RunSafe(() =>
        {
            LabelProject current = RequireProject();
            int index = classes.SelectedIndex;
            string name = class_name.Text.Trim();
            if (is_rename)
            {
                if (index < 0) throw new InvalidOperationException("先选中要改名的类别。");
                current.RenameClass(index, name);
                classes.Items[index] = name;
            }
            else
            {
                current.AddClass(name);
                classes.SelectedIndex = classes.Items.Add(name);
            }
            class_name.Clear();
            RefreshBoxes(boxes.SelectedIndex);
        });
    }

    private void AddBox(RectangleF rectangle)
    {
        LabelImage image = RequireImage();
        if (classes.SelectedIndex < 0)
            throw new InvalidOperationException("请先添加并选中类别，再画框。");
        image.Boxes.Add(new BoxLabel(classes.SelectedIndex,
            rectangle.Left, rectangle.Top, rectangle.Right, rectangle.Bottom));
        SaveBoxEdit(image.Boxes.Count - 1);
    }

    private void DeleteBox()
    {
        RunSafe(() =>
        {
            LabelImage image = RequireImage();
            int index = boxes.SelectedIndex;
            if (index < 0) return;
            image.Boxes.RemoveAt(index);
            SaveBoxEdit(index);
        });
    }

    private void EditBox(int index, RectangleF rectangle)
    {
        LabelImage image = RequireImage();
        int class_index = image.Boxes[index].ClassId;
        image.Boxes[index] = new BoxLabel(class_index, rectangle.Left, rectangle.Top,
            rectangle.Right, rectangle.Bottom);
        SaveBoxEdit(index);
    }

    private void ChangeBoxClass()
    {
        RunSafe(() =>
        {
            LabelImage image = RequireImage();
            int index = boxes.SelectedIndex;
            int class_index = classes.SelectedIndex;
            if (index < 0 || class_index < 0)
                throw new InvalidOperationException("先选择标注框和目标类别。");
            image.Boxes[index] = image.Boxes[index] with { ClassId = class_index };
            SaveBoxEdit(index);
        });
    }

    private void CopyPreviousBoxes()
    {
        RunSafe(() =>
        {
            LabelImage image = RequireImage();
            LabelProject current = RequireProject();
            int index = images.SelectedIndex;
            if (index <= 0 || image.Boxes.Count != 0
                || current.Data.Images[index - 1].Boxes.Count == 0)
            {
                status.Text = "当前图为空框、上一张有框时才可复制。";
                return;
            }
            image.Boxes.AddRange(current.Data.Images[index - 1].Boxes);
            SaveBoxEdit(0);
            status.Text = "已复制，检查框和类别后确认。";
        });
    }

    private void SaveBoxEdit(int index)
    {
        RequireImage().IsReviewed = false;
        SaveCurrentImage();
        RefreshBoxes(index);
    }

    private void ChangeSplit()
    {
        if (current_image is null || split.SelectedIndex < 0) return;
        current_image.Split = (DatasetSplit)split.SelectedIndex;
        SaveCurrentImage();
    }

    private void Confirm(bool is_negative)
    {
        RunSafe(() =>
        {
            LabelImage image = RequireImage();
            if (is_negative == (image.Boxes.Count > 0))
                throw new InvalidOperationException(is_negative
                    ? "当前图片还有标注框。请先删除，再确认无目标。"
                    : "请先画框，或点“无目标并下一张”。");
            image.IsReviewed = true;
            SaveCurrentImage();
            status.Text = is_negative ? "已确认当前图片无目标。" : "已确认当前图片的标注。";
            MoveImage(1);
        });
    }

    private void SaveCurrentImage()
    {
        LabelProject current = RequireProject();
        current.Save();
        int index = images.SelectedIndex;
        is_refreshing = true;
        try { images.Items[index] = DescribeImage(current.Data.Images[index]); }
        finally { is_refreshing = false; }
        RefreshCounts();
    }

    private void MoveImage(int offset)
    {
        RunSafe(() =>
        {
            if (images.Items.Count == 0) return;
            int next = images.SelectedIndex + offset;
            images.SelectedIndex = Math.Clamp(next, 0, images.Items.Count - 1);
        });
    }

    private LabelProject RequireProject() => project
        ?? throw new InvalidOperationException("请先选择标注项目目录。");

    private LabelImage RequireImage() => current_image
        ?? throw new InvalidOperationException("请先选择一张样图。");

    private void RunSafe(Action action)
    {
        if (operation is not null) return;
        try { action(); }
        catch (Exception error) { ShowError(error); }
    }

    private void ShowError(Exception error) => ShowOperationNotice(error.Message);

    private void ShowOperationNotice(string message)
    {
        status.Text = message;
        MessageBox.Show(this, message, "操作提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void OpenModelFolder()
    {
        RunSafe(() =>
        {
            if (last_model is null) return;
            using Process? explorer = Process.Start(new ProcessStartInfo
            {
                FileName = Path.GetDirectoryName(last_model)!,
                UseShellExecute = true
            });
        });
    }
}
