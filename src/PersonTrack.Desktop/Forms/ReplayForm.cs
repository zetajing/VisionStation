using OpenCvSharp;
using PersonTrack.Core.Models;
using PersonTrack.Desktop.Controls;
using PersonTrack.Infrastructure.Storage;

namespace PersonTrack.Desktop.Forms;

/// <summary>历史回放请求：定位到事件发生前几秒，叠加该人员的轨迹与事件位置。</summary>
public sealed class ReplayRequest
{
    public string SessionId { get; set; } = "";
    public string SourcePath { get; set; } = "";
    public string Title { get; set; } = "";
    public long EventOffsetMs { get; set; }
    public string TrajectoryId { get; set; } = "";
    public PixelPoint? EventPoint { get; set; }
    public DateTimeOffset EventTime { get; set; }
}

/// <summary>
/// 录像回放窗体：打开事件所属会话的原始视频，从事件前 3 秒开始播放，
/// 叠加 TrajectoryPoint 抽样轨迹（默认 200ms 间隔）与事件位置标记。
/// </summary>
public partial class ReplayForm : Form
{
    private const long CONTEXT_BEFORE_MS = 3000;

    private readonly PersonTrackDatabase database;
    private readonly ReplayRequest request;
    private readonly System.Windows.Forms.Timer playTimer = new();
    private VideoCapture? capture;
    private Bitmap? currentBitmap;
    private IReadOnlyList<TrajectoryPointRecord> points = Array.Empty<TrajectoryPointRecord>();
    private double sourceFps = 25;
    private long durationMs;
    private bool isPlaying;
    private bool isSeeking;

    public ReplayForm()
    {
        InitializeComponent();
        database = null!;
        request = new ReplayRequest();
    }

    public ReplayForm(PersonTrackDatabase database, ReplayRequest request) : this()
    {
        this.database = database;
        this.request = request;
        Text = "录像回放 · " + request.Title;
        playPauseButton.Click += (_, _) => TogglePlay();
        backToEventButton.Click += (_, _) => { SeekTo(Math.Max(0, request.EventOffsetMs - CONTEXT_BEFORE_MS)); StartPlay(); };
        seekBar.Scroll += SeekBar_Scroll;
        playTimer.Tick += PlayTimer_Tick;
        Shown += ReplayForm_Shown;
    }

    private async void ReplayForm_Shown(object? sender, EventArgs e)
    {
        try
        {
            if (!File.Exists(request.SourcePath))
            {
                infoLabel.Text = "原始视频文件不存在或已被移动：" + request.SourcePath;
                playPauseButton.Enabled = false;
                backToEventButton.Enabled = false;
                return;
            }
            capture = new VideoCapture(request.SourcePath);
            if (!capture.IsOpened())
            {
                infoLabel.Text = "无法打开原始视频：" + request.SourcePath;
                playPauseButton.Enabled = false;
                return;
            }
            sourceFps = capture.Fps > 0 ? capture.Fps : 25;
            durationMs = (long)(capture.FrameCount / sourceFps * 1000);
            playTimer.Interval = Math.Clamp((int)(1000 / sourceFps), 15, 100);
            points = await database.ReadTrajectoryPointsAsync(request.TrajectoryId);

            infoLabel.Text = request.Title + "    事件时间 " + request.EventTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff")
                + "    视频位置 " + FormatTime(request.EventOffsetMs)
                + "\n视频：" + Path.GetFileName(request.SourcePath) + "    轨迹点 " + points.Count
                + " 个（抽样保存，非逐帧）    会话 " + request.SessionId;
            SeekTo(Math.Max(0, request.EventOffsetMs - CONTEXT_BEFORE_MS));
            StartPlay();
        }
        catch (Exception exception)
        {
            infoLabel.Text = "回放初始化失败：" + exception.Message;
        }
    }

    private void TogglePlay()
    {
        if (isPlaying) { isPlaying = false; playTimer.Stop(); playPauseButton.Text = "播放"; }
        else StartPlay();
    }

    private void StartPlay()
    {
        if (capture is null) return;
        isPlaying = true;
        playPauseButton.Text = "暂停";
        playTimer.Start();
    }

    private void PlayTimer_Tick(object? sender, EventArgs e)
    {
        if (capture is null || !isPlaying) return;
        long offset = (long)capture.Get(VideoCaptureProperties.PosMsec);
        using Mat mat = new();
        if (!capture.Read(mat) || mat.Empty())
        {
            isPlaying = false;
            playTimer.Stop();
            playPauseButton.Text = "播放";
            return;
        }
        ShowFrame(mat, offset);
    }

    private void SeekTo(long offset_ms)
    {
        if (capture is null) return;
        offset_ms = Math.Clamp(offset_ms, 0, Math.Max(0, durationMs - 100));
        capture.Set(VideoCaptureProperties.PosMsec, offset_ms);
        using Mat mat = new();
        if (capture.Read(mat) && !mat.Empty()) ShowFrame(mat, offset_ms);
    }

    private void SeekBar_Scroll(object? sender, EventArgs e)
    {
        if (isSeeking || capture is null) return;
        SeekTo((long)(seekBar.Value / 1000.0 * durationMs));
    }

    private void ShowFrame(Mat mat, long offset_ms)
    {
        Bitmap bitmap = VideoImageConverter.ToBitmap(mat);
        Bitmap? previous = currentBitmap;
        currentBitmap = bitmap;
        canvas.Frame = bitmap;
        previous?.Dispose();

        List<PixelPoint> trail = new();
        PixelPoint? current_point = null;
        foreach (TrajectoryPointRecord point in points)
        {
            if (point.VideoOffsetMs > offset_ms) break;
            PixelPoint position = new(point.X, point.Y);
            trail.Add(position);
            current_point = position;
        }
        canvas.Replay = new ReplayOverlay
        {
            Trail = trail,
            CurrentPoint = current_point,
            EventPoint = request.EventPoint ?? FindEventPoint(),
            EventLabel = request.Title,
            Color = Color.FromArgb(255, 166, 0)
        };

        isSeeking = true;
        seekBar.Value = durationMs > 0 ? Math.Clamp((int)(offset_ms * 1000L / durationMs), 0, 1000) : 0;
        isSeeking = false;
        timeLabel.Text = FormatTime(offset_ms) + " / " + FormatTime(durationMs);
    }

    private PixelPoint? FindEventPoint()
    {
        TrajectoryPointRecord? nearest = null;
        foreach (TrajectoryPointRecord point in points)
        {
            if (nearest is null || Math.Abs(point.VideoOffsetMs - request.EventOffsetMs)
                < Math.Abs(nearest.VideoOffsetMs - request.EventOffsetMs))
                nearest = point;
        }
        return nearest is null ? null : new PixelPoint(nearest.X, nearest.Y);
    }

    private static string FormatTime(long milliseconds)
    {
        TimeSpan time = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
        return ((int)time.TotalHours).ToString("00") + ":" + time.Minutes.ToString("00") + ":" + time.Seconds.ToString("00");
    }
}
