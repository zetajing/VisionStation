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
            CheckModelMetadata(directory, Path.Combine(directory, "sample-input"));
            output.WriteLine("PASS 模型元数据读取、类别映射推断与批量图片枚举");
            CheckVerificationRun(directory);
            output.WriteLine("PASS 训练模型遍历图片判定 OK/NG 并保存标注结果图");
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
            CheckWindow(form, project, directory,
                Path.Combine(directory, "verify-check", "fixture.onnx"));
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

    private static void CheckModelMetadata(string directory, string samples)
    {
        string model = Path.Combine(directory, "meta-check", "best.onnx");
        Directory.CreateDirectory(Path.GetDirectoryName(model)!);
        File.WriteAllBytes(model, [1, 2, 3]);
        File.WriteAllText(Path.ChangeExtension(model, ".json"),
            """{"image_size": 640, "classes": {"0": "合格", "1": "不合格", "2": "划伤"}}""");
        ModelInfo info = ModelMetadata.Load(model);
        Require(info.Width == 640 && info.Height == 640, "模型输入尺寸");
        Require(info.Classes.SequenceEqual(["合格", "不合格", "划伤"]), "类别顺序");
        string[] mapping = ModelMetadata.InferMapping(info.Classes);
        Require(mapping.SequenceEqual(["OK", "NG", "IGNORE"]), "类别映射推断");
        using ModelInspector inspector = new(info, mapping, samples,
            Path.Combine(directory, "verify-out"));
        Require(inspector.EnumerateImages(samples).Count == 13, "批量图片枚举");
        CheckSampleEnumeration(inspector, directory);
    }

    private static void CheckSampleEnumeration(ModelInspector inspector, string directory)
    {
        string project = Path.Combine(directory, "enumeration-check");
        Directory.CreateDirectory(project);
        File.WriteAllText(Path.Combine(project, LabelProject.MANIFEST), "{}");
        string raw = Path.Combine(project, "input.png");
        WriteColorImage(raw, Color.Red);
        string[] generated = ["source", "exports", "runs", ModelInspector.OUTPUT_DIRECTORY];
        foreach (string child in generated)
        {
            string folder = Path.Combine(project, child);
            Directory.CreateDirectory(folder);
            File.Copy(raw, Path.Combine(folder, "duplicate.png"));
        }
        Require(inspector.EnumerateImages(project).SequenceEqual([raw]), "只验证项目原图");
        Require(inspector.EnumerateImages(Path.Combine(project, "source")).Count == 1,
            "可以直接选择项目存图目录");
    }

    private const string FIXTURE_ONNX =
        "CAg6hgMKJAoGcGl4ZWxzEgdhdmVyYWdlIhFHbG9iYWxBdmVyYWdlUG9vbAo6CgdhdmVyYWdlCgd3ZWln"
        + "aHRzCgRiaWFzEgNib3giBENvbnYqFQoMa2VybmVsX3NoYXBlQAFAAaABBwogCgNib3gKBXNoYXBlEglk"
        + "ZXRlY3Rpb24iB1Jlc2hhcGUSEVZpc2lvbllvbG9GaXh0dXJlKl0IBggDCAEIARABQgd3ZWlnaHRzSkg"
        + "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAIA/AAAAAAAAAAAA"
        + "AAAAAAAAAAAAgD8qJAgGEAFCBGJpYXNKGAAAgEEAAIBBAACAQQAAgEEAAAAAAAAAAColCAMQB0IFc2hh"
        + "cGVKGAEAAAAAAAAABgAAAAAAAAABAAAAAAAAAFogCgZwaXhlbHMSFgoUCAESEAoCCAEKAggDCgIIIAoC"
        + "CCBiHwoJZGV0ZWN0aW9uEhIKEAgBEgwKAggBCgIIBgoCCAFCAhAN";

    private static void CheckVerificationRun(string directory)
    {
        string model_dir = Path.Combine(directory, "verify-check");
        Directory.CreateDirectory(model_dir);
        string model = Path.Combine(model_dir, "fixture.onnx");
        File.WriteAllBytes(model, Convert.FromBase64String(FIXTURE_ONNX));
        File.WriteAllText(Path.Combine(model_dir, "fixture.json"),
            """{"image_size": 32, "classes": {"0": "OK", "1": "NG"}}""");
        ModelInfo info = ModelMetadata.Load(model);
        string output = Path.Combine(model_dir, "output");
        CheckImages(info, model_dir, output);
        CheckConfidenceThreshold(info, model_dir, output);
    }

    private static void CheckConfidenceThreshold(ModelInfo info, string source, string output)
    {
        string file = Path.Combine(source, "weak.png");
        WriteColorImage(file, Color.FromArgb(64, 0, 0));
        string[] mapping = ModelMetadata.InferMapping(info.Classes);
        List<VerifyItem> items = new();
        using ModelInspector strict = new(info, mapping, source, output);
        strict.Run([file], new Collect(items), false, CancellationToken.None);
        Require(items[0].Reason == "YOLO_NO_TARGET" && items[0].Message.Contains("最高候选"),
            "低于阈值时显示候选置信度");
        using ModelInspector relaxed = new(info, mapping, source, output, confidence: 0.2f);
        VerifySummary summary = relaxed.Run([file], new Collect(items), false,
            CancellationToken.None);
        Require(summary.Ok == 1, "验证使用所选置信度阈值");
    }

    private static void CheckImages(ModelInfo info, string model_dir, string output)
    {
        string samples = Path.Combine(model_dir, "images");
        Directory.CreateDirectory(samples);
        WriteColorImage(Path.Combine(samples, "ok.png"), Color.Red);
        WriteColorImage(Path.Combine(samples, "ng.png"), Color.Blue);
        using ModelInspector inspector = new(info, ModelMetadata.InferMapping(info.Classes),
            samples, output);
        List<VerifyItem> items = new();
        VerifySummary summary = inspector.Run(inspector.EnumerateImages(samples),
            new Collect(items), true, CancellationToken.None);
        Require(summary.Total == 2 && summary.Ok == 1 && summary.Ng == 1 && summary.Errors == 0,
            "批量判定统计");
        Require(items.Count == 2, "逐张回调");
        Require(File.Exists(Path.Combine(output, "OK", "ok.png.png")), "OK 结果图");
        Require(File.Exists(Path.Combine(output, "NG", "ng.png.png")), "NG 结果图");
    }

    private static void WriteColorImage(string path, Color color)
    {
        using Bitmap image = new(48, 48);
        using Graphics graphics = Graphics.FromImage(image);
        graphics.Clear(color);
        image.Save(path, ImageFormat.Png);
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

    private static void CheckWindow(TrainingForm form, LabelProject project, string directory,
        string model_path)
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
        form.ShowModelForCheck(model_path);
        tabs.SelectedIndex = 2;
        Application.DoEvents();
        form.DrawToBitmap(screenshot, new Rectangle(Point.Empty, screenshot.Size));
        screenshot.Save(Path.Combine(directory, "verification.png"), ImageFormat.Png);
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

    private sealed class Collect(List<VerifyItem> items) : IProgress<VerifyItem>
    {
        public void Report(VerifyItem item) => items.Add(item);
    }
}
