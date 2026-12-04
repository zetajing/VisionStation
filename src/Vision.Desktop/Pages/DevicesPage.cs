using Vision.Core.Models;
using Vision.Desktop.Controls;
using Vision.Infrastructure.Devices;

namespace Vision.Desktop.Pages;

public sealed class DevicesPage : UserControl
{
    private readonly ApplicationServices services;
    private readonly PropertyGrid editor = new() { Dock = DockStyle.Fill, ToolbarVisible = false };
    private readonly ImageViewer viewer = new() { EmptyText = "搜索相机并选择序列号后，可实时预览" };
    private readonly ComboBox cameras = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 180
    };
    private readonly Label status = UiStyle.TextLabel("离线", 10, true);
    private readonly Button start_button;
    private readonly Button stop_button;
    private readonly Button preview_button;
    private readonly Button save_button;
    private readonly Button scan_button;
    private readonly Button manual_button;
    private CancellationTokenSource? preview_stop;
    private bool is_working;

    public event Action<InspectionRun>? ManualCompleted;
    public event Action<Exception>? Failed;

    public DevicesPage(ApplicationServices services)
    {
        this.services = services;
        Dock = DockStyle.Fill;
        editor.SelectedObject = services.DeviceSettings;
        cameras.SelectedIndexChanged += SelectCamera;
        scan_button = UiStyle.Button("搜索相机", async (_, _) => await RunAsync(ScanAsync));
        save_button = UiStyle.Button("保存设置", (_, _) => Save());
        preview_button = UiStyle.Button("实时预览", async (_, _) => await TogglePreviewAsync());
        manual_button = UiStyle.Button("拍照并检测", async (_, _) => await RunAsync(InspectAsync));
        start_button = UiStyle.Button("开始联机", async (_, _) =>
            await RunAsync(() => services.StartLiveAsync(GetDraft())), true);
        stop_button = UiStyle.Button("停止联机", async (_, _) =>
            await RunAsync(services.StopLiveAsync));
        Controls.Add(BuildLayout());
        RefreshButtons();
    }

    private Control BuildLayout()
    {
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 345));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        FlowLayoutPanel actions = new() { Dock = DockStyle.Fill, AutoScroll = true };
        actions.Controls.AddRange([scan_button, cameras, save_button, preview_button,
            manual_button, start_button, stop_button]);
        layout.Controls.Add(actions, 0, 0);
        layout.SetColumnSpan(actions, 2);
        layout.Controls.Add(editor, 0, 1);
        layout.Controls.Add(viewer, 1, 1);
        layout.Controls.Add(status, 0, 2);
        layout.SetColumnSpan(status, 2);
        return layout;
    }

    private DeviceSettings Draft => (DeviceSettings)editor.SelectedObject!;
    private DeviceSettings GetDraft() => Draft.Copy();
    public bool IsWorking => is_working || preview_stop is not null;
    public bool IsPreviewing => preview_stop is not null;
    public void ShowStatus(string text) => status.Text = text;
    public void StopPreview() => preview_stop?.Cancel();

    private async Task ScanAsync()
    {
        IReadOnlyList<CameraDevice> found = await Task.Run(services.Camera.Enumerate);
        cameras.Items.Clear();
        foreach (CameraDevice camera in found)
            cameras.Items.Add($"{camera.Serial} | {camera.Transport}");
        if (found.Count == 1) cameras.SelectedIndex = 0;
        status.Text = $"找到 {found.Count} 台相机";
    }

    private void SelectCamera(object? sender, EventArgs args)
    {
        if (cameras.SelectedItem is not string text) return;
        Draft.CameraSerial = text.Split(" | ")[0];
        editor.Refresh();
    }

    private void Save()
    {
        try
        {
            services.SaveDevices(GetDraft());
            status.Text = "设置已保存";
        }
        catch (Exception error) { Failed?.Invoke(error); }
    }

    private async Task TogglePreviewAsync()
    {
        if (preview_stop is not null)
        {
            StopPreview();
            return;
        }
        using CancellationTokenSource cancellation = new();
        preview_stop = cancellation;
        RefreshButtons();
        DeviceSettings settings = GetDraft();
        try
        {
            settings.ValidateCamera();
            status.Text = "海康相机预览";
            while (!cancellation.IsCancellationRequested)
            {
                ImageFrame image = await Task.Run(() => services.Camera.Capture(settings,
                    cancellation.Token), cancellation.Token);
                if (cancellation.IsCancellationRequested || IsDisposed) break;
                viewer.SetImage(image, Array.Empty<DetectedRegion>());
                await Task.Delay(150, cancellation.Token);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            if (!IsDisposed) status.Text = "预览已停止";
        }
        catch (Exception error) { if (!IsDisposed) Failed?.Invoke(error); }
        finally
        {
            await Task.Run(services.Camera.Disconnect);
            preview_stop = null;
            if (!IsDisposed) RefreshButtons();
        }
    }

    private async Task InspectAsync()
    {
        DeviceSettings settings = GetDraft();
        settings.ValidateCamera();
        try
        {
            InspectionRun run = await services.RunCameraManualAsync(
                settings, CancellationToken.None);
            ManualCompleted?.Invoke(run);
        }
        finally { await Task.Run(services.Camera.Disconnect); }
    }

    private async Task RunAsync(Func<Task> operation)
    {
        if (IsWorking) return;
        is_working = true;
        RefreshButtons();
        try { await operation(); }
        catch (Exception error) { Failed?.Invoke(error); }
        finally
        {
            is_working = false;
            RefreshButtons();
        }
    }

    private void RefreshButtons()
    {
        bool can_edit = !services.IsOnline && !IsWorking;
        start_button.Enabled = can_edit;
        stop_button.Enabled = services.IsOnline && !IsWorking;
        editor.Enabled = can_edit;
        cameras.Enabled = can_edit;
        scan_button.Enabled = can_edit;
        save_button.Enabled = can_edit;
        manual_button.Enabled = can_edit;
        preview_button.Enabled = can_edit || IsPreviewing;
        preview_button.Text = IsPreviewing ? "停止预览" : "实时预览";
    }
}
