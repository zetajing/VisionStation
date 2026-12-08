namespace Vision.Training;

internal sealed partial class TrainingForm
{
    private const string MAPPING_OK = "OK";
    private const string MAPPING_IGNORE = "IGNORE";
    private const string TIME_FORMAT = "yyyyMMdd_HHmmss";
    private ModelInfo? model_info;

    internal void ShowModelForCheck(string path) => LoadModel(path);

    private void SelectModel()
    {
        using OpenFileDialog picker = new()
        {
            Filter = "ONNX 模型|*.onnx",
            Title = "选择训练导出的 best.onnx"
        };
        if (picker.ShowDialog(this) == DialogResult.OK) LoadModel(picker.FileName);
    }

    private void UseLatestModel()
    {
        string? latest = last_model ?? TrainingRunner.FindLatestModel(RequireProject().Root);
        if (latest is null)
        {
            ShowOperationNotice("还没有训练好的模型，请先训练。");
            return;
        }
        LoadModel(latest);
    }

    private void LoadModel(string path)
    {
        model_info = ModelMetadata.Load(path);
        string[] mapping = ModelMetadata.InferMapping(model_info.Classes);
        verify_model.Text = path;
        mapping_grid.Rows.Clear();
        for (int i = 0; i < model_info.Classes.Length; i++)
            mapping_grid.Rows.Add(model_info.Classes[i], mapping[i]);
        verify_summary.Text = $"模型输入 {model_info.Width}×{model_info.Height}，"
            + $"{model_info.Classes.Length} 个类别；映射可修改。";
        status.Text = "模型和类别已载入，选择图片目录后开始验证。";
    }

    private void SelectImagesDirectory()
    {
        using FolderBrowserDialog picker = new() { Description = "选择要遍历的图片目录" };
        if (picker.ShowDialog(this) == DialogResult.OK)
            verify_images.Text = picker.SelectedPath;
    }

    private void UseProjectImages() => verify_images.Text = RequireProject().Source;

    private async Task StartVerificationAsync()
    {
        if (model_info is null || operation is not null) return;
        try
        {
            string? source = CheckSource();
            if (source is null) return;
            string[] mapping = ReadMapping();
            if (!mapping.Contains(MAPPING_OK))
            {
                ShowOperationNotice($"类别映射至少需要一项 {MAPPING_OK}。");
                return;
            }
            await RunVerificationAsync(source, mapping);
        }
        catch (Exception error) { ShowError(error); }
    }

    private string? CheckSource()
    {
        string source = verify_images.Text.Trim();
        if (source.Length == 0 || !Directory.Exists(source))
        {
            ShowOperationNotice("请先选择存在的图片目录。");
            return null;
        }
        return Path.GetFullPath(source);
    }

    private string[] ReadMapping()
    {
        if (model_info is null) return [];
        return model_info.Classes.Select((_, index) =>
            mapping_grid.Rows[index].Cells[1].Value as string ?? MAPPING_IGNORE).ToArray();
    }

    private async Task RunVerificationAsync(string source, string[] mapping)
    {
        string output = Path.Combine(source, ModelInspector.OUTPUT_DIRECTORY,
            DateTime.Now.ToString(TIME_FORMAT));
        results_grid.Rows.Clear();
        verify_summary.Text = "正在验证…";
        float confidence = (float)verify_confidence.Value;
        bool should_save = save_results.Checked;
        using ModelInspector verifier = new(model_info!, mapping, source, output, confidence);
        IReadOnlyList<string> files = verifier.EnumerateImages(source);
        if (files.Count == 0)
        {
            ShowOperationNotice("目录里没有支持的图片。");
            return;
        }
        Progress<VerifyItem> progress = new(AppendResult);
        await RunOperationAsync(async (log, token) =>
        {
            VerifySummary summary = await Task.Run(
                () => verifier.Run(files, progress, should_save, token), token);
            ShowSummary(summary);
        });
    }

    private void AppendResult(VerifyItem item) =>
        results_grid.Rows.Add(item.Name, item.Verdict, item.Reason, item.Message);

    private void ShowSummary(VerifySummary summary)
    {
        string text = $"共 {summary.Total} 张：OK {summary.Ok}，NG {summary.Ng}，"
            + $"失败 {summary.Errors}。";
        verify_summary.Text = save_results.Checked
            ? text + $" 结果图：{summary.OutputDirectory}" : text;
        status.Text = text;
    }
}
