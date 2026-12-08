using System.Drawing.Imaging;

namespace Vision.Training;

internal static class TrainingCheck
{
    public static int Run(string directory)
    {
        Directory.CreateDirectory(directory);
        string report = Path.Combine(directory, "check.txt");
        using StreamWriter output = new(report) { AutoFlush = true };
        try
        {
            CheckPythonResolution(directory);
            output.WriteLine("PASS 排除 Windows 商店占位程序并优先选择训练专用 Python");
            LabelProject project = MakeProject(directory);
            DatasetExport dataset = CheckExport(project);
            output.WriteLine("PASS 标注自动保存、排除未确认图、训练/验证分组及 YOLO 标签");
            CheckMissingValidation(project);
            output.WriteLine("PASS 验证集缺少已确认框时正常返回提示，不抛异常");
            string? python = Environment.GetEnvironmentVariable("VISION_TRAINING_PYTHON");
            if (!string.IsNullOrWhiteSpace(python))
            {
                TrainOptions options = new(64, 1, 2, UseGpu: false);
                Task<string> training = Task.Run(() => TrainingRunner.TrainAsync(python, dataset,
                    project.Root, options, new Log(output), CancellationToken.None));
                string model = training.GetAwaiter().GetResult();
                output.WriteLine($"PASS 真实 YOLOv8 训练和 ONNX 导出：{model}");
            }
            using TrainingForm form = new();
            CheckWindow(form, project, directory);
            output.WriteLine("PASS WinForms 标注窗口已渲染");
            return 0;
        }
        catch (Exception error)
        {
            output.WriteLine(error);
            return 1;
        }
    }

    private static void CheckPythonResolution(string directory)
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string alias = Path.Combine(local, "Microsoft", "WindowsApps", "python.exe");
        Require(TrainingRunner.ResolvePython(alias) is null, "不选 Windows Store 占位 Python");
        string missing = Path.Combine(directory, "missing-interpreter", "python.exe");
        Require(TrainingRunner.ResolvePython(missing) is null, "解释器文件必须存在");
        if (File.Exists(TrainingRunner.ManagedPython))
            Require(TrainingRunner.ResolvePython("python") == TrainingRunner.ManagedPython,
                "专用 Python 应当优先于 PATH");
    }

    private static LabelProject MakeProject(string directory)
    {
        string samples = Path.Combine(directory, "sample-input");
        Directory.CreateDirectory(samples);
        for (int i = 0; i < 13; i++)
            WriteSample(Path.Combine(samples, $"sample-{i:D2}.png"), i);
        LabelProject project = LabelProject.Open(Path.Combine(directory, "测试项目 Label Check"));
        project.AddClass("合格");
        project.AddClass("不合格");
        string[] files = Directory.GetFiles(samples, "*.png").Order().ToArray();
        Require(project.Import(files, DatasetSplit.Train, _ => { }) == files.Length, "导入数量");
        Require(project.Import(files, DatasetSplit.Train, _ => { }) == 0, "重复导入");
        for (int i = 0; i < files.Length; i++)
        {
            LabelImage image = project.Data.Images[i];
            image.IsReviewed = i < 12;
            if (i >= 8) image.Split = DatasetSplit.Validation;
            if (i % 4 != 3)
                image.Boxes.Add(new BoxLabel(i % 2, 0.25f, 0.25f, 0.75f, 0.75f));
        }
        project.Save();
        return LabelProject.Open(project.Root);
    }

    private static DatasetExport CheckExport(LabelProject project)
    {
        (DatasetPlan? plan, DatasetIssue? issue) = YoloDataset.Prepare(project);
        if (plan is null) throw new InvalidOperationException(issue?.Message ?? "无法准备数据集。");
        DatasetExport dataset = YoloDataset.Export(plan);
        Require(dataset.Train == 8 && dataset.Validation == 4, "数据分组");
        string train_labels = Path.Combine(dataset.Directory, "labels", "train");
        string item = Path.Combine(train_labels, project.Data.Images[0].Id + ".txt");
        string background = Path.Combine(train_labels, project.Data.Images[3].Id + ".txt");
        Require(File.ReadAllText(item).Trim() == "0 0.50000000 0.50000000 0.50000000 0.50000000",
            "框转换");
        Require(new FileInfo(background).Length == 0, "背景图空标签");
        string skipped = Path.Combine(dataset.Directory, "images", "val",
            project.Data.Images[^1].Id + ".png");
        Require(!File.Exists(skipped), "未确认图未导出");
        return dataset;
    }

    private static void CheckMissingValidation(LabelProject project)
    {
        LabelImage[] positives = project.Data.Images.Where(image =>
            image.Split == DatasetSplit.Validation && image.IsReviewed && image.Boxes.Count > 0)
            .ToArray();
        foreach (LabelImage image in positives) image.IsReviewed = false;
        try
        {
            (DatasetPlan? plan, DatasetIssue? issue) = YoloDataset.Prepare(project);
            Require(plan is null && issue is { IsValidationMissing: true }, "验证集提示");
            positives[0].IsReviewed = true;
            (plan, issue) = YoloDataset.Prepare(project);
            Require(plan is not null && issue is null, "确认验证图后可以准备导出");
        }
        finally
        {
            foreach (LabelImage image in positives) image.IsReviewed = true;
        }
    }

    private static void WriteSample(string path, int seed)
    {
        const int SIDE = 128;
        using Bitmap image = new(SIDE, SIDE);
        using Graphics graphics = Graphics.FromImage(image);
        graphics.Clear(Color.FromArgb(32 + seed, 38, 46));
        if (seed % 4 != 3)
        {
            Brush brush = seed % 2 == 0 ? Brushes.SpringGreen : Brushes.Salmon;
            if (seed % 2 == 0) graphics.FillEllipse(brush, 32, 32, 64, 64);
            else graphics.FillRectangle(brush, 32, 32, 64, 64);
        }
        image.Save(path, ImageFormat.Png);
    }

    private static void CheckWindow(TrainingForm form, LabelProject project, string directory)
    {
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-5000, -5000);
        form.ShowProjectForCheck(project);
        form.Show();
        Application.DoEvents();
        using Bitmap screenshot = new(form.Width, form.Height);
        form.DrawToBitmap(screenshot, new Rectangle(Point.Empty, screenshot.Size));
        screenshot.Save(Path.Combine(directory, "annotation.png"), ImageFormat.Png);
        TableLayoutPanel root = form.Controls.OfType<TableLayoutPanel>().Single();
        TabControl tabs = root.Controls.OfType<TabControl>().Single();
        tabs.SelectedIndex = 1;
        Application.DoEvents();
        form.DrawToBitmap(screenshot, new Rectangle(Point.Empty, screenshot.Size));
        screenshot.Save(Path.Combine(directory, "training.png"), ImageFormat.Png);
        form.Close();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Log(StreamWriter output) : IProgress<string>
    {
        public void Report(string value)
        {
            lock (output) output.WriteLine(value);
        }
    }
}
