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
        if (project is not LabelProject current || operation is not null) return;
        string interpreter = python.Text.Trim();
        if (interpreter.Length == 0)
        {
            ShowOperationNotice("请先选择 Python。");
            return;
        }
        await RunOperationAsync(async (progress, token) =>
        {
            status.Text = "正在准备 Python 训练环境。";
            await TrainingRunner.PrepareAsync(interpreter, current.Root, progress, token);
            python.Text = TrainingRunner.ManagedPython;
            status.Text = "已安装训练依赖。";
        });
    }

    private async Task ExportAsync()
    {
        if (project is not LabelProject current || operation is not null) return;
        DatasetPlan? plan = PrepareDataset(current);
        if (plan is null) return;
        await RunOperationAsync(async (progress, token) =>
        {
            DatasetExport dataset = await Task.Run(() => YoloDataset.Export(plan, token), token);
            progress.Report($"数据集：{dataset.Manifest}");
            status.Text = $"已导出训练 {dataset.Train} 张、验证 {dataset.Validation} 张。";
        });
    }

    private async Task TrainAsync()
    {
        if (project is not LabelProject current || operation is not null) return;
        string interpreter = python.Text.Trim();
        TrainOptions options = new((int)size.Value, (int)epochs.Value, (int)batch.Value,
            device.SelectedIndex == 1);
        if (interpreter.Length == 0)
        {
            ShowOperationNotice("请选择 Python 解释器。");
            return;
        }
        if (options.ImageSize % 32 != 0)
        {
            ShowOperationNotice("输入尺寸须是 32 的倍数。");
            return;
        }
        DatasetPlan? plan = PrepareDataset(current);
        if (plan is null) return;
        await RunOperationAsync(async (progress, token) =>
        {
            status.Text = "正在导出数据集并启动训练。";
            DatasetExport dataset = await Task.Run(() => YoloDataset.Export(plan, token), token);
            progress.Report($"训练 {dataset.Train} 张，验证 {dataset.Validation} 张");
            last_model = await TrainingRunner.TrainAsync(interpreter, dataset, current.Root,
                options, progress, token);
            status.Text = "训练和 ONNX 导出完成。";
        });
    }

    private DatasetPlan? PrepareDataset(LabelProject current)
    {
        // 数据还没标完是正常状态，先提示用户，再决定是否启动后台任务。
        (DatasetPlan? plan, DatasetIssue? issue) = YoloDataset.Prepare(current);
        if (issue is null) return plan;
        if (issue.IsValidationMissing) ShowValidationPrompt(issue.Message);
        else ShowOperationNotice(issue.Message);
        return null;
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

    private void ShowValidationPrompt(string reason)
    {
        const string GUIDANCE = "在图片标注页选一张样图，把右下角的“样本用途”改为“验证集”。"
            + "画框后按 F 确认，已确认且有框的图片只需修改用途。";
        status.Text = reason;
        string message = $"{reason}\n\n{GUIDANCE}\n\n现在去图片标注页吗？";
        if (MessageBox.Show(this, message, "补齐验证集", MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning) != DialogResult.Yes) return;
        tabs.SelectedTab = annotation_tab;
        // 优先回到有框的验证集草稿，用户检查后可以直接按 F 确认。
        int draft = RequireProject().Data.Images.FindIndex(image =>
            image.Split == DatasetSplit.Validation && !image.IsReviewed && image.Boxes.Count > 0);
        if (draft >= 0) images.SelectedIndex = draft;
        status.Text = draft >= 0 ? "已打开验证集的有框草稿，检查后按 F 确认。" : GUIDANCE;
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
