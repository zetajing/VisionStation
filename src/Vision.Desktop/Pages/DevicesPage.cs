using Vision.Core.Models;
using Vision.Infrastructure.Devices;

namespace Vision.Desktop.Pages;

/// <summary>相机与设备页只负责显示设置和发送操作意图，设备通讯由服务完成。</summary>
public partial class DevicesPage : UserControl
{
    private readonly ApplicationServices services = null!;
    private CancellationTokenSource? preview_stop;
    private bool is_working;

    public event Action<InspectionRun>? ManualCompleted;
    public event Action<Exception>? Failed;

    /// <summary>无参构造函数供 WinForms Designer 编辑界面布局。</summary>
    public DevicesPage()
    {
        InitializeComponent();
    }

    public DevicesPage(ApplicationServices services) : this()
    {
        this.services = services;
        editor.SelectedObject = services.DeviceSettings;
        cameras.SelectedIndexChanged += SelectCamera;
        scan_button.Click += async (_, _) => await RunAsync(ScanAsync);
        save_button.Click += (_, _) => Save();
        preview_button.Click += async (_, _) => await TogglePreviewAsync();
        manual_button.Click += async (_, _) => await RunAsync(InspectAsync);
        start_button.Click += async (_, _) => await RunAsync(() => services.StartLiveAsync(GetDraft()));
        stop_button.Click += async (_, _) => await RunAsync(services.StopLiveAsync);
        RefreshButtons();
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
