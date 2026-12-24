using PersonTrack.Core.Models;

namespace PersonTrack.Desktop.Pages;

/// <summary>系统设置页：调整检测、防抖、超时、丢失容忍和轨迹保存等可调参数。</summary>
public partial class SettingsPage : UserControl, IActivatablePage
{
    private readonly ApplicationServices? services;

    public SettingsPage()
    {
        InitializeComponent();
    }

    public SettingsPage(ApplicationServices services) : this()
    {
        this.services = services;
        saveButton.Click += (_, _) => SaveSettings();
        reloadButton.Click += (_, _) => LoadSettings();
        defaultsButton.Click += (_, _) => FillInputs(new PersonTrackSettings(), "已填入默认值，点击保存后生效。");
        LoadSettings();
    }

    public void OnActivated() => LoadSettings();

    private void LoadSettings()
    {
        if (services is null) return;
        FillInputs(services.Settings.Tracking, "已载入当前设置。");
        aiUrlBox.Text = services.Settings.AiServiceUrl;
    }

    private void FillInputs(PersonTrackSettings settings, string message)
    {
        confidenceBox.Value = Clamp((decimal)settings.DetectionConfidence, confidenceBox);
        analysisFpsBox.Value = Clamp((decimal)settings.AnalysisFps, analysisFpsBox);
        trailLengthBox.Value = Clamp(settings.TrailLength, trailLengthBox);
        debounceBox.Value = Clamp((decimal)settings.LineDebounceDistancePx, debounceBox);
        resetBox.Value = Clamp((decimal)settings.BoundaryResetDistancePx, resetBox);
        areaConfirmBox.Value = Clamp(settings.AreaConfirmMs, areaConfirmBox);
        crossingTimeoutBox.Value = Clamp(settings.CrossingTimeoutMs, crossingTimeoutBox);
        trackLostBox.Value = Clamp(settings.TrackLostTimeoutMs, trackLostBox);
        trajectoryIntervalBox.Value = Clamp(settings.TrajectorySaveIntervalMs, trajectoryIntervalBox);
        connectTimeoutBox.Value = Clamp(settings.VideoConnectTimeoutMs, connectTimeoutBox);
        reconnectBox.Value = Clamp(settings.ReconnectInitialDelayMs, reconnectBox);
        infoLabel.Text = message;
    }

    private static decimal Clamp(decimal value, NumericUpDown box)
    {
        return Math.Clamp(value, box.Minimum, box.Maximum);
    }

    private void SaveSettings()
    {
        if (services is null) return;
        try
        {
            PersonTrackSettings settings = new()
            {
                DetectionConfidence = (float)confidenceBox.Value,
                AnalysisFps = (double)analysisFpsBox.Value,
                TrailLength = (int)trailLengthBox.Value,
                LineDebounceDistancePx = (float)debounceBox.Value,
                BoundaryResetDistancePx = (float)resetBox.Value,
                AreaConfirmMs = (int)areaConfirmBox.Value,
                CrossingTimeoutMs = (int)crossingTimeoutBox.Value,
                TrackLostTimeoutMs = (int)trackLostBox.Value,
                TrajectorySaveIntervalMs = (int)trajectoryIntervalBox.Value,
                VideoConnectTimeoutMs = (int)connectTimeoutBox.Value,
                ReconnectInitialDelayMs = (int)reconnectBox.Value
            };
            settings.Validate();
            services.Settings.Tracking = settings;
            services.Settings.AiServiceUrl = aiUrlBox.Text.Trim();
            services.SaveSettings();
            infoLabel.Text = "已保存设置到 " + services.SettingsPath;
            services.ReportStatus("已保存系统设置。");
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "保存设置失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

