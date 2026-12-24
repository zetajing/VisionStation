using System.Data;
using PersonTrack.Core.Models;

namespace PersonTrack.Desktop.Pages;

/// <summary>摄像头管理页：增删改本地视频与 RTSP 来源，每个摄像头可独立配置区域和计数线。</summary>
public partial class CamerasPage : UserControl, IActivatablePage
{
    private readonly ApplicationServices? services;
    private List<CameraConfig> cameras = new();
    private bool isFilling;

    public CamerasPage()
    {
        InitializeComponent();
    }

    public CamerasPage(ApplicationServices services) : this()
    {
        this.services = services;
        reloadButton.Click += async (_, _) => await ReloadAsync();
        newButton.Click += (_, _) => StartNew();
        saveButton.Click += async (_, _) => await SaveAsync();
        deleteButton.Click += async (_, _) => await DeleteAsync();
        browseButton.Click += (_, _) => BrowseSource();
        cameraGrid.SelectionChanged += (_, _) => FillEditorFromSelection();
    }

    public void OnActivated() => _ = ReloadAsync();

    private async Task ReloadAsync()
    {
        if (services is null) return;
        try
        {
            cameras = (await services.Database.ReadCamerasAsync()).ToList();
            DataTable table = new();
            table.Columns.Add("编号", typeof(string));
            table.Columns.Add("名称", typeof(string));
            table.Columns.Add("来源类型", typeof(string));
            table.Columns.Add("地址", typeof(string));
            table.Columns.Add("启用", typeof(string));
            foreach (CameraConfig camera in cameras)
                table.Rows.Add(camera.CameraId, camera.CameraName, camera.SourceType, camera.SourcePath, camera.IsEnabled ? "是" : "否");
            cameraGrid.DataSource = table;
            FillEditorFromSelection();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "读取摄像头失败：" + exception.Message, "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void FillEditorFromSelection()
    {
        if (cameraGrid.CurrentRow is null || cameraGrid.CurrentRow.Index < 0 || cameraGrid.CurrentRow.Index >= cameras.Count) return;
        CameraConfig camera = cameras[cameraGrid.CurrentRow.Index];
        isFilling = true;
        cameraIdBox.Text = camera.CameraId;
        cameraNameBox.Text = camera.CameraName;
        sourceTypeCombo.SelectedItem = camera.SourceType;
        sourcePathBox.Text = camera.SourcePath;
        enabledCheck.Checked = camera.IsEnabled;
        isFilling = false;
    }

    private void StartNew()
    {
        isFilling = true;
        cameraIdBox.Text = "Camera" + (cameras.Count + 1).ToString("00");
        cameraNameBox.Text = "摄像头" + (cameras.Count + 1).ToString("00");
        sourceTypeCombo.SelectedIndex = 0;
        sourcePathBox.Text = "";
        enabledCheck.Checked = true;
        isFilling = false;
        cameraIdBox.Focus();
    }

    private void BrowseSource()
    {
        using OpenFileDialog dialog = new()
        {
            Title = "选择本地视频",
            Filter = "视频文件|*.mp4;*.avi;*.mkv;*.mov;*.wmv|所有文件|*.*"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) sourcePathBox.Text = dialog.FileName;
    }

    private async Task SaveAsync()
    {
        if (services is null || isFilling) return;
        try
        {
            CameraConfig camera = new()
            {
                CameraId = cameraIdBox.Text.Trim(),
                CameraName = cameraNameBox.Text.Trim(),
                SourceType = sourceTypeCombo.SelectedItem?.ToString() ?? "LocalFile",
                SourcePath = sourcePathBox.Text.Trim(),
                IsEnabled = enabledCheck.Checked,
                UpdatedAt = DateTimeOffset.Now.ToString("O")
            };
            camera.Validate();
            await services.Database.SaveCameraAsync(camera);
            await services.ReloadConfigurationAsync();
            await ReloadAsync();
            services.ReportStatus("已保存摄像头：" + camera.CameraName);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "保存摄像头失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task DeleteAsync()
    {
        if (services is null || cameraIdBox.Text.Trim().Length == 0) return;
        string camera_id = cameraIdBox.Text.Trim();
        if (MessageBox.Show(this, "确定删除摄像头 " + camera_id + " 的配置？区域与计数线不会被自动删除。",
            "PersonTrack", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            await services.Database.DeleteCameraAsync(camera_id);
            await services.ReloadConfigurationAsync();
            await ReloadAsync();
            services.ReportStatus("已删除摄像头：" + camera_id);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "删除摄像头失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

