using System.Data;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using OpenCvSharp;
using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;
using PersonTrack.Desktop.Controls;
using PersonTrack.Desktop.Forms;
using PersonTrack.Desktop.Vision;

namespace PersonTrack.Desktop.Pages;

/// <summary>实时监控 / 录像分析共用页面：视频预览、AI 结果接收、实时统计与事件列表。</summary>
public partial class MonitorPage : UserControl, IActivatablePage
{
    private readonly ApplicationServices? services;
    private readonly System.Windows.Forms.Timer playTimer = new();
    private readonly DataTable eventsTable = CreateEventsTable();
    private VideoCapture? capture;
    private string loadedSource = "";
    private double sourceFps;
    private long totalFrames;
    private int sourceWidth;
    private int sourceHeight;
    private long currentFrameIndex;
    private Bitmap? currentBitmap;
    private bool isPlaying;
    private double playbackSpeed = 1.0;
    private bool isUpdatingProgress;
    private PersonAnalysisEngine? engine;
    private string currentCameraId = "";
    private string currentSessionId = "";
    private CancellationTokenSource? analysisCancellation;
    private VisionClient? activeClient;
    private string? activeTaskId;
    private bool isAnalyzing;
    private bool isDemoRunning;
    private int enterCount;
    private int exitCount;
    private int currentPersonCount;
    private double lastProcessingFps;

    public MonitorPage()
    {
        InitializeComponent();
    }

    public MonitorPage(ApplicationServices services) : this()
    {
        this.services = services;
        eventsGrid.DataSource = eventsTable;
        playTimer.Interval = 40;
        playTimer.Tick += PlayTimer_Tick;
        openButton.Click += OpenButton_Click;
        connectButton.Click += async (_, _) => await ConnectSourceAsync();
        playButton.Click += PlayButton_Click;
        pauseButton.Click += (_, _) => PausePlayback();
        stopButton.Click += (_, _) => { PausePlayback(); ShowFrameAt(0); };
        speedCombo.SelectedIndexChanged += (_, _) => UpdatePlaybackSpeed();
        analyzeButton.Click += async (_, _) => await StartAnalysisAsync();
        stopAnalyzeButton.Click += async (_, _) => await StopAnalysisAsync();
        snapshotButton.Click += SnapshotButton_Click;
        demoButton.Click += async (_, _) => await RunDemoAsync();
        progressBar.Scroll += ProgressBar_Scroll;
        correctButton.Click += async (_, _) => await ShowOccupancyDialogAsync();
        Disposed += (_, _) => StopAll();
        RefreshCameraList();
    }

    public void OnActivated() => RefreshCameraList();

    public void SetMode(bool is_live)
    {
        sourceBox.PlaceholderText = is_live
            ? "RTSP 地址，例如 rtsp://user:pass@192.168.1.10:554/stream1"
            : "本地视频路径，例如 D:\\videos\\office.mp4";
    }

    private void RefreshCameraList()
    {
        if (services is null) return;
        string? selected = (cameraCombo.SelectedItem as CameraConfig)?.CameraId;
        cameraCombo.DataSource = null;
        cameraCombo.DataSource = services.Cameras.ToList();
        cameraCombo.DisplayMember = nameof(CameraConfig.CameraName);
        cameraCombo.ValueMember = nameof(CameraConfig.CameraId);
        if (selected != null)
        {
            int index = services.Cameras.FindIndex(camera => camera.CameraId == selected);
            if (index >= 0) cameraCombo.SelectedIndex = index;
        }
    }

    private string GetCameraId()
    {
        if (cameraCombo.SelectedItem is CameraConfig camera) return camera.CameraId;
        return services?.Cameras.FirstOrDefault()?.CameraId ?? "Camera01";
    }

    private static DataTable CreateEventsTable()
    {
        DataTable table = new();
        table.Columns.Add("时间", typeof(string));
        table.Columns.Add("人员编号", typeof(string));
        table.Columns.Add("摄像头", typeof(string));
        table.Columns.Add("区域 / 出入口", typeof(string));
        table.Columns.Add("动作", typeof(string));
        table.Columns.Add("当前人数", typeof(string));
        return table;
    }

    private void OpenButton_Click(object? sender, EventArgs e)
    {
        using OpenFileDialog dialog = new()
        {
            Title = "打开本地视频",
            Filter = "视频文件|*.mp4;*.avi;*.mkv;*.mov;*.wmv|所有文件|*.*"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadVideo(dialog.FileName);
    }

    private async Task ConnectSourceAsync()
    {
        string source = sourceBox.Text.Trim();
        if (source.Length == 0) { ShowMessage("请先填写视频路径或 RTSP 地址。"); return; }
        LoadVideo(source);
        await Task.CompletedTask;
    }

    private bool LoadVideo(string path)
    {
        PausePlayback();
        try
        {
            VideoCapture next = new(path);
            if (!next.IsOpened())
            {
                next.Dispose();
                ShowMessage("无法打开视频源：" + path);
                return false;
            }
            capture?.Dispose();
            capture = next;
            loadedSource = path;
            canvas.Tracks = Array.Empty<TrackOverlay>();
            canvas.Shapes = Array.Empty<CanvasShape>();
            sourceBox.Text = path;
            sourceFps = capture.Fps;
            totalFrames = capture.FrameCount;
            sourceWidth = capture.FrameWidth;
            sourceHeight = capture.FrameHeight;
            currentFrameIndex = 0;
            isUpdatingProgress = true;
            progressBar.Minimum = 0;
            progressBar.Maximum = (int)Math.Max(1, Math.Min(int.MaxValue, totalFrames - 1));
            progressBar.Value = 0;
            isUpdatingProgress = false;
            UpdateInfoLabel();
            ShowFrameAt(0);
            services?.ReportStatus("已载入视频：" + Path.GetFileName(path));
            return true;
        }
        catch (Exception exception)
        {
            ShowMessage("打开视频失败：" + exception.Message);
            return false;
        }
    }

    private void ShowFrameAt(long index)
    {
        if (capture is null) return;
        if (totalFrames > 0) index = Math.Clamp(index, 0, totalFrames - 1);
        // 本地分析通常按固定步长向前抽帧。顺序跳过中间帧，避免每次定位都从关键帧重新解码。
        long skipped_frames = index - currentFrameIndex - 1;
        if (isAnalyzing && totalFrames > 0 && skipped_frames >= 0 && skipped_frames < sourceFps)
        {
            for (long i = 0; i < skipped_frames; i++)
            {
                if (!capture.Grab()) throw new InvalidDataException($"视频跳帧失败，目标帧 {index}。");
            }
        }
        else
        {
            capture.Set(VideoCaptureProperties.PosFrames, index);
        }
        using Mat mat = new();
        if (!capture.Read(mat) || mat.Empty()) return;
        SetCanvasFrame(mat);
        currentFrameIndex = index;
        UpdateTimeLabels();
    }

    private void SetCanvasFrame(Mat mat)
    {
        Bitmap bitmap = ToBitmap(mat);
        Bitmap? previous = currentBitmap;
        currentBitmap = bitmap;
        canvas.Frame = bitmap;
        previous?.Dispose();
    }

    private static Bitmap ToBitmap(Mat mat)
    {
        using Mat bgra = new();
        Cv2.CvtColor(mat, bgra, ColorConversionCodes.BGR2BGRA);
        int width = bgra.Width;
        int height = bgra.Height;
        byte[] pixels = new byte[width * height * 4];
        Marshal.Copy(bgra.Data, pixels, 0, pixels.Length);
        Bitmap bitmap = new(width, height, PixelFormat.Format32bppArgb);
        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < height; y++)
                Marshal.Copy(pixels, y * width * 4, IntPtr.Add(data.Scan0, y * data.Stride), width * 4);
        }
        finally { bitmap.UnlockBits(data); }
        return bitmap;
    }

    private void UpdateInfoLabel()
    {
        if (sourceWidth <= 0) { infoLabel.Text = "未载入视频"; return; }
        infoLabel.Text = sourceWidth + "×" + sourceHeight + "  |  " + sourceFps.ToString("0.##") + " FPS  |  " + totalFrames + " 帧";
    }

    private void UpdateTimeLabels()
    {
        double fps = sourceFps > 0 ? sourceFps : 25;
        long current_ms = (long)(currentFrameIndex / fps * 1000.0);
        long total_ms = totalFrames > 0 ? (long)(totalFrames / fps * 1000.0) : 0;
        timeLabel.Text = FormatTime(current_ms) + " / " + FormatTime(total_ms);
        if (totalFrames > 0)
        {
            isUpdatingProgress = true;
            progressBar.Value = (int)Math.Clamp(currentFrameIndex, progressBar.Minimum, progressBar.Maximum);
            isUpdatingProgress = false;
        }
    }

    private static string FormatTime(long milliseconds)
    {
        TimeSpan time = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
        return ((int)time.TotalHours).ToString("00") + ":" + time.Minutes.ToString("00") + ":" + time.Seconds.ToString("00");
    }

    private void PlayButton_Click(object? sender, EventArgs e)
    {
        if (capture is null) { ShowMessage("请先打开视频。"); return; }
        if (isAnalyzing) { ShowMessage("正在分析中，画面由 AI 结果驱动。"); return; }
        isPlaying = true;
        playTimer.Interval = Math.Max(15, (int)(40 / Math.Max(0.25, playbackSpeed)));
        playTimer.Start();
    }

    private void PausePlayback()
    {
        isPlaying = false;
        playTimer.Stop();
    }

    private void PlayTimer_Tick(object? sender, EventArgs e)
    {
        if (!isPlaying || capture is null || isAnalyzing) return;
        using Mat mat = new();
        if (!capture.Read(mat) || mat.Empty()) { PausePlayback(); return; }
        SetCanvasFrame(mat);
        currentFrameIndex++;
        UpdateTimeLabels();
        if (totalFrames > 0 && currentFrameIndex >= totalFrames - 1) PausePlayback();
    }

    private void UpdatePlaybackSpeed()
    {
        string text = speedCombo.Text.TrimEnd('x', 'X');
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double speed) && speed > 0)
            playbackSpeed = speed;
    }

    private void ProgressBar_Scroll(object? sender, EventArgs e)
    {
        if (isUpdatingProgress || capture is null || isAnalyzing) return;
        ShowFrameAt(progressBar.Value);
    }

    private void SnapshotButton_Click(object? sender, EventArgs e)
    {
        if (currentBitmap is null) { ShowMessage("当前没有可截图的画面。"); return; }
        using SaveFileDialog dialog = new()
        {
            Filter = "PNG 图像|*.png",
            FileName = "persontrack-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            currentBitmap.Save(dialog.FileName, ImageFormat.Png);
            services?.ReportStatus("截图已保存：" + dialog.FileName);
        }
        catch (Exception exception)
        {
            ShowMessage("截图保存失败：" + exception.Message);
        }
    }

    private async Task StartAnalysisAsync()
    {
        if (services is null || isAnalyzing || isDemoRunning) return;
        string source = sourceBox.Text.Trim();
        if (source.Length == 0) { ShowMessage("请先选择本地视频或填写 RTSP 地址。"); return; }
        if (capture is null || !string.Equals(loadedSource, source, StringComparison.OrdinalIgnoreCase))
        {
            if (!LoadVideo(source)) return;
        }

        PausePlayback();
        isAnalyzing = true;
        analysisCancellation = new CancellationTokenSource();
        CancellationToken cancellation_token = analysisCancellation.Token;
        enterCount = 0;
        exitCount = 0;
        currentPersonCount = 0;
        lastProcessingFps = 0;
        eventsTable.Rows.Clear();
        canvas.Tracks = Array.Empty<TrackOverlay>();
        currentCameraId = GetCameraId();
        currentSessionId = "S-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..4];
        engine = services.CreateEngine(currentCameraId);
        canvas.Shapes = CanvasShape.CreateFromConfiguration(engine.Areas.Where(area => area.IsEnabled), engine.Doors);
        UpdateStats();

        string source_type = source.StartsWith("rtsp", StringComparison.OrdinalIgnoreCase) ? "Rtsp" : "LocalFile";
        VideoSessionInfo session = new()
        {
            SessionId = currentSessionId, CameraId = currentCameraId, SourceType = source_type, SourcePath = source,
            StartedAt = DateTimeOffset.Now, Status = "Running"
        };
        VisionClient client = new(services.Settings.AiServiceUrl);
        activeClient = client;
        bool has_session_record = false;
        try
        {
            // 先做健康检查：AI 服务未启动时给出明确指引，而不是只显示“目标计算机积极拒绝”。
            if (!await client.CheckHealthAsync(cancellation_token))
            {
                services.ReportStatus("AI 服务未启动：" + services.Settings.AiServiceUrl);
                MessageBox.Show(this,
                    "无法连接 AI 服务：" + services.Settings.AiServiceUrl
                    + "\n\n请先启动 PersonTrack.AI 服务：\n"
                    + "  python src/PersonTrack.AI/main.py --host 127.0.0.1 --port 8765\n"
                    + "首次使用先安装依赖：\n"
                    + "  python -m pip install -r src/PersonTrack.AI/requirements.txt\n\n"
                    + "详细说明见 docs/PERSONTRACK.md。",
                    "AI 服务未启动", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            await services.Database.UpsertSessionAsync(session);
            has_session_record = true;
            VisionTaskRequest request = new()
            {
                CameraId = currentCameraId, SessionId = currentSessionId, Source = source,
                Confidence = services.Settings.Tracking.DetectionConfidence,
                AnalysisFps = services.Settings.Tracking.AnalysisFps
            };
            activeTaskId = await client.StartTaskAsync(request, cancellation_token);
            aiStatusLabel.Text = "AI 服务：运行中";
            services.ReportStatus("分析中：" + currentSessionId);
            await foreach (PersonFrame frame in client.StreamFramesAsync(activeTaskId, cancellation_token))
            {
                await ProcessAnalysisFrameAsync(frame, cancellation_token);
                // 只统计已完成处理和写库的分析帧，抽帧后不能直接使用原始视频帧号。
                session.FrameCount++;
            }
            session.Status = cancellation_token.IsCancellationRequested ? "Stopped" : "Completed";
            string summary = engine.Doors.Count == 0
                ? "未配置计数线，未统计进出"
                : "进入 " + enterCount + "，离开 " + exitCount;
            services.ReportStatus("分析结束：" + currentSessionId + "，" + summary);
        }
        catch (OperationCanceledException)
        {
            session.Status = "Stopped";
            services.ReportStatus("分析已停止。");
        }
        catch (HttpRequestException exception)
        {
            session.Status = "Failed";
            session.LastError = exception.Message;
            services.ReportStatus("无法连接 AI 服务：" + exception.Message);
            MessageBox.Show(this,
                "无法连接 AI 服务：" + services.Settings.AiServiceUrl + "\n请确认 PersonTrack.AI 已启动。\n\n" + exception.Message,
                "AI 服务连接失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception exception)
        {
            session.Status = "Failed";
            session.LastError = exception.Message;
            services.ReportStatus("AI 分析失败：" + exception.Message);
            MessageBox.Show(this, exception.Message, "AI 分析失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (has_session_record)
            {
                session.EndedAt = DateTimeOffset.Now;
                try { await services.Database.UpsertSessionAsync(session); }
                catch (Exception log_exception) { services.ReportStatus("保存会话状态失败：" + log_exception.Message); }
            }
            isAnalyzing = false;
            activeTaskId = null;
            activeClient = null;
            client.Dispose();
            analysisCancellation?.Dispose();
            analysisCancellation = null;
            aiStatusLabel.Text = "AI 服务：未运行";
        }
    }

    private async Task ProcessAnalysisFrameAsync(PersonFrame frame, CancellationToken cancellation_token)
    {
        if (engine is null || services is null) return;
        if (capture is not null) ShowFrameAt(frame.FrameIndex);
        FrameAnalysisResult result = engine.ProcessFrame(frame);
        await services.Recorder.RecordAsync(result, engine, cancellation_token);
        currentPersonCount = frame.Persons.Count;
        lastProcessingFps = frame.ProcessingFps;

        foreach (DoorEvent door_event in result.DoorEvents)
        {
            if (door_event.Direction == DoorDirection.Enter) enterCount++;
            else exitCount++;
            AddEventRow(door_event.EventTime, "ID:" + door_event.TrackId.ToString("D3"), door_event.CameraId,
                door_event.DoorName, door_event.Direction == DoorDirection.Enter ? "进入" : "离开");
        }
        foreach (AreaEvent area_event in result.AreaEvents)
        {
            AddEventRow(area_event.EventTime, "ID:" + area_event.TrackId.ToString("D3"), area_event.CameraId,
                area_event.AreaName, area_event.Kind == AreaEventKind.Enter ? "进入区域" : "离开区域");
        }

        UpdateOverlays(frame);
        UpdateStats();
        aiStatusLabel.Text = "AI 服务：运行中\n分析帧率：" + lastProcessingFps.ToString("0.0") + " FPS";
    }

    private async Task StopAnalysisAsync()
    {
        analysisCancellation?.Cancel();
        if (activeClient != null && activeTaskId != null)
        {
            try
            {
                using CancellationTokenSource timeout = new(2000);
                await activeClient.StopTaskAsync(activeTaskId, timeout.Token);
            }
            catch (Exception exception)
            {
                services?.ReportStatus("停止 AI 任务时出错：" + exception.Message);
            }
        }
    }

    private void AddEventRow(DateTimeOffset time, string person, string camera, string area, string action)
    {
        DataRow row = eventsTable.NewRow();
        row["时间"] = time.ToLocalTime().ToString("HH:mm:ss.fff");
        row["人员编号"] = person;
        row["摄像头"] = camera;
        row["区域 / 出入口"] = area;
        row["动作"] = action;
        row["当前人数"] = currentPersonCount.ToString();
        eventsTable.Rows.InsertAt(row, 0);
        while (eventsTable.Rows.Count > 500) eventsTable.Rows.RemoveAt(eventsTable.Rows.Count - 1);
    }

    private void UpdateOverlays(PersonFrame frame)
    {
        if (engine is null) { canvas.Tracks = Array.Empty<TrackOverlay>(); return; }
        // 容忍短时遮挡时保留追踪状态，但不把上一帧的框当成当前检测结果。
        HashSet<int> visible_ids = frame.Persons.Select(person => person.TrackId).ToHashSet();
        List<TrackOverlay> overlays = new();
        foreach (TrackSnapshot snapshot in engine.GetTrackSnapshots())
        {
            if (snapshot.IsLost || !visible_ids.Contains(snapshot.Key.TrackId)) continue;
            overlays.Add(new TrackOverlay
            {
                TrackId = snapshot.Key.TrackId,
                Box = snapshot.Box,
                Trail = snapshot.Trail.ToList(),
                Label = snapshot.PersonName ?? "",
                Color = VideoCanvas.GetTrackColor(snapshot.Key.TrackId)
            });
        }
        canvas.Tracks = overlays;
    }

    private void UpdateStats()
    {
        StringBuilder builder = new();
        builder.AppendLine("当前画面人数：" + currentPersonCount);
        builder.AppendLine();
        if (engine != null && engine.Doors.Count == 0)
        {
            builder.AppendLine("未配置计数线，无法统计进出。");
            builder.AppendLine("请在“区域设置”中绘制并保存");
            builder.AppendLine("单线或双线后重新分析。");
        }
        else
        {
            builder.AppendLine("进入人次：" + enterCount);
            builder.AppendLine("离开人次：" + exitCount);
            builder.AppendLine("净进入量：" + (enterCount - exitCount));
        }
        builder.AppendLine();
        builder.AppendLine("各区域当前检测人数：");
        if (engine is null)
        {
            builder.AppendLine("  （未开始分析）");
        }
        else
        {
            foreach ((string area_id, int count) in engine.GetAreaCounts())
            {
                string name = engine.Areas.FirstOrDefault(area => area.AreaId == area_id)?.AreaName ?? area_id;
                builder.AppendLine("  " + name + "：" + count);
            }
            if (engine.Areas.Count == 0) builder.AppendLine("  （未配置区域）");
        }
        statsBody.Text = builder.ToString();
    }

    /// <summary>供离线渲染验证调用：运行合成演示并刷新界面。</summary>
    public Task RunDemoForCheckAsync() => RunDemoAsync();

    private async Task RunDemoAsync()
    {
        if (services is null || isAnalyzing || isDemoRunning) return;
        isDemoRunning = true;
        try
        {
            PausePlayback();
            List<AreaConfig> demo_areas = DemoScene.CreateAreas();
            List<DoorConfig> demo_doors = DemoScene.CreateDoors();
            currentCameraId = GetCameraId();
            foreach (AreaConfig area in demo_areas) area.CameraId = currentCameraId;
            foreach (DoorConfig door in demo_doors) door.CameraId = currentCameraId;
            PersonAnalysisEngine demo_engine = new(demo_areas, demo_doors, services.Settings.Tracking);
            engine = demo_engine;
            enterCount = 0;
            exitCount = 0;
            currentPersonCount = 0;
            eventsTable.Rows.Clear();
            currentCameraId = GetCameraId();
            currentSessionId = "DEMO-" + DateTime.Now.ToString("HHmmss");

            Bitmap scene = DemoScene.CreateScene(1280, 720);
            Bitmap? previous = currentBitmap;
            currentBitmap = scene;
            canvas.Frame = scene;
            previous?.Dispose();
            canvas.Shapes = DemoScene.CreateShapes(demo_areas, demo_doors);

            foreach ((int offset_ms, PersonResult[] people) in DemoScene.CreateFrames())
            {
                if (IsDisposed) return;
                PersonFrame frame = new()
                {
                    CameraId = currentCameraId, SessionId = currentSessionId,
                    FrameIndex = offset_ms / 100, VideoOffsetMs = offset_ms,
                    VideoTime = DateTimeOffset.Now.AddMilliseconds(offset_ms),
                    FrameWidth = 1280, FrameHeight = 720, ProcessingFps = 20,
                    Persons = people.ToList()
                };
                FrameAnalysisResult result = demo_engine.ProcessFrame(frame);
                currentPersonCount = frame.Persons.Count;
                foreach (DoorEvent door_event in result.DoorEvents)
                {
                    if (door_event.Direction == DoorDirection.Enter) enterCount++; else exitCount++;
                    AddEventRow(door_event.EventTime, "ID:" + door_event.TrackId.ToString("D3"), door_event.CameraId,
                        door_event.DoorName, door_event.Direction == DoorDirection.Enter ? "进入" : "离开");
                }
                foreach (AreaEvent area_event in result.AreaEvents)
                {
                    AddEventRow(area_event.EventTime, "ID:" + area_event.TrackId.ToString("D3"), area_event.CameraId,
                        area_event.AreaName, area_event.Kind == AreaEventKind.Enter ? "进入区域" : "离开区域");
                }
                UpdateOverlays(frame);
                UpdateStats();
                aiStatusLabel.Text = "演示数据：未连接 AI 服务\n（仅演示，不写入数据库）";
                await Task.Delay(35);
            }
            services.ReportStatus("演示完成：进入 " + enterCount + "，离开 " + exitCount);
        }
        finally
        {
            isDemoRunning = false;
        }
    }

    private async Task ShowOccupancyDialogAsync()
    {
        if (services is null) return;
        if (engine is null || engine.Areas.Count == 0) { ShowMessage("请先在区域设置中配置区域。"); return; }
        using OccupancyDialog dialog = new(services, engine.Areas);
        dialog.ShowDialog(this);
        await Task.CompletedTask;
    }

    private void ShowMessage(string message)
    {
        services?.ReportStatus(message);
        MessageBox.Show(this, message, "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public void StopAll()
    {
        try { analysisCancellation?.Cancel(); }
        catch (ObjectDisposedException) { }
        playTimer.Stop();
        isPlaying = false;
        capture?.Dispose();
        capture = null;
        currentBitmap?.Dispose();
        currentBitmap = null;
        canvas.Frame = null;
    }
}

