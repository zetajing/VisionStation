namespace Vision.Training;

internal sealed partial class TrainingForm
{
    private static string FindPython()
    {
        if (File.Exists(TrainingRunner.ManagedPython))
            return TrainingRunner.ManagedPython;
        string app_data = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string local = Path.Combine(app_data,
            "Programs", "Python", "Python312", "python.exe");
        return File.Exists(local) ? local : "python";
    }

    private void SelectPython()
    {
        RunSafe(() =>
        {
            using OpenFileDialog picker = new()
            {
                Filter = "Python (python.exe)|python.exe",
                Title = "选择已安装的 Python 解释器"
            };
            if (picker.ShowDialog(this) == DialogResult.OK) python.Text = picker.FileName;
        });
    }

    private async Task PrepareTrainingAsync()
    {
        if (project is not LabelProject current) return;
        string interpreter = python.Text.Trim();
        await RunOperationAsync(async (progress, token) =>
        {
            if (interpreter.Length == 0) throw new InvalidOperationException("请先选择 Python。");
            status.Text = "正在准备 Python 训练环境。";
            await TrainingRunner.PrepareAsync(interpreter, current.Root, progress, token);
            python.Text = TrainingRunner.ManagedPython;
            status.Text = "已安装训练依赖。";
        });
    }

    private async Task ExportAsync()
    {
        if (project is not LabelProject current) return;
        await RunOperationAsync(async (progress, token) =>
        {
            DatasetExport dataset = await Task.Run(() => YoloDataset.Export(current, token), token);
            progress.Report($"数据集：{dataset.Manifest}");
            status.Text = $"已导出训练 {dataset.Train} 张、验证 {dataset.Validation} 张。";
        });
    }

    private async Task TrainAsync()
    {
        if (project is not LabelProject current) return;
        string interpreter = python.Text.Trim();
        TrainOptions options = new((int)size.Value, (int)epochs.Value, (int)batch.Value,
            device.SelectedIndex == 1);
        await RunOperationAsync(async (progress, token) =>
        {
            if (interpreter.Length == 0) throw new InvalidOperationException("请选择 Python 解释器。");
            if (options.ImageSize % 32 != 0)
                throw new InvalidOperationException("输入尺寸须是 32 的倍数。");
            status.Text = "正在导出数据集并启动训练。";
            DatasetExport dataset = await Task.Run(() => YoloDataset.Export(current, token), token);
            progress.Report($"训练 {dataset.Train} 张，验证 {dataset.Validation} 张");
            last_model = await TrainingRunner.TrainAsync(interpreter, dataset, current.Root,
                options, progress, token);
            status.Text = "训练和 ONNX 导出完成。";
        });
    }

    private async Task RunOperationAsync(Func<IProgress<string>, CancellationToken, Task> action)
    {
        if (operation is not null) return;
        using CancellationTokenSource cancellation = new();
        operation = cancellation;
        RefreshOperationControls();
        Progress<string> progress = new(message => log.AppendText(message + Environment.NewLine));
        try { await action(progress, cancellation.Token); }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { status.Text = "后台任务已停止。"; }
        catch (Exception error) { ShowError(error); }
        finally
        {
            operation = null;
            RefreshOperationControls();
        }
    }

    private void RefreshOperationControls()
    {
        bool can_edit = project is not null && operation is null;
        annotation_tab.Enabled = can_edit;
        python.Enabled = can_edit;
        size.Enabled = can_edit;
        epochs.Enabled = can_edit;
        batch.Enabled = can_edit;
        device.Enabled = can_edit;
        foreach (Button button in job_buttons) button.Enabled = can_edit;
        stop.Enabled = operation is not null;
        model_folder.Enabled = can_edit && last_model is not null;
    }
}
