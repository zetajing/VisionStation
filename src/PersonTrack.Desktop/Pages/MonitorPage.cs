using System.Data;
using System.Drawing.Imaging;
using System.Globalization;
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
    // 与事件表行一一对应的回放定位信息；演示数据为 null。
    private readonly List<ReplayRequest?> eventReplays = new();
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
    private bool isAnalyzing;
    private bool isDemoRunning;
    private int enterCount;
    private int exitCount;
    private int currentPersonCount;
    private double lastProcessingFps;
    private int processedFrameCount;
    private DateTime analysisStartedAt;

    public MonitorPage()
    {
        InitializeComponent();
    }

    public MonitorPage(ApplicationServices services) : this()
    {
        this.services = services;
        services.AiStatusChanged += OnAiStatusChanged;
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
        stopAnalyzeButton.Click += (_, _) => analysisCancellation?.Cancel();
        snapshotButton.Click += SnapshotButton_Click;
        demoButton.Click += async (_, _) => await RunDemoAsync();
        progressBar.Scroll += ProgressBar_Scroll;
        correctButton.Click += async (_, _) => await ShowOccupancyDialogAsync();
        eventsGrid.CellDoubleClick += EventsGrid_CellDoubleClick;
        Disposed += (_, _) =>
        {
            services.AiStatusChanged -= OnAiStatusChanged;
            StopAll();
        };
        RefreshCameraList();
    }

    public void OnActivated() => RefreshCameraList();

    private void OnAiStatusChanged(string message)
    {
        if (!isDemoRunning && !IsDisposed) aiStatusLabel.Text = message;
    }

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
        if (isAnalyzing) return false;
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
            processedFrameCount = 0;
            analysisProgressBar.Value = 0;
            analysisProgressLabel.Text = "分析进度：未开始";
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
        Bitmap bitmap = VideoImageConverter.ToBitmap(mat);
        Bitmap? previous = currentBitmap;
        currentBitmap = bitmap;
        canvas.Frame = bitmap;
        previous?.Dispose();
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
        if (source.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase))
        {
            PausePlayback();
            capture?.Dispose();
            capture = null;
            loadedSource = source;
            totalFrames = 0;
            canvas.Frame = null;
            currentBitmap?.Dispose();
            currentBitmap = null;
        }
        else if (capture is null || !string.Equals(loadedSource, source, StringComparison.OrdinalIgnoreCase))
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
        processedFrameCount = 0;
        analysisStartedAt = DateTime.Now;
        analysisProgressBar.Value = 0;
        analysisProgressLabel.Text = "分析进度：准备中…";
        eventsTable.Rows.Clear();
        eventReplays.Clear();
        canvas.Tracks = Array.Empty<TrackOverlay>();
        currentCameraId = GetCameraId();
        const int MAX_RETRIES = 3;
        try
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    await AnalyzeSessionAsync(source, attempt < MAX_RETRIES, cancellation_token);
                    break;
                }
                catch (StreamInterruptedException error) when (attempt < MAX_RETRIES)
                {
                    analysisProgressLabel.Text = $"视频流中断，正在重连（{attempt + 1}/{MAX_RETRIES}）";
                    services.ReportStatus(error.Message + "，" + analysisProgressLabel.Text);
                    int delay_ms = Math.Clamp(services.Settings.Tracking.ReconnectInitialDelayMs, 500, 60000);
                    await Task.Delay(delay_ms, cancellation_token);
                }
            }
        }
        catch (OperationCanceledException) when (cancellation_token.IsCancellationRequested)
        {
            analysisProgressLabel.Text = "分析已停止";
        }
        finally
        {
            isAnalyzing = false;
            analysisCancellation.Dispose();
            analysisCancellation = null;
        }
    }

    private async Task AnalyzeSessionAsync(string source, bool can_retry, CancellationToken cancellation_token)
    {
        if (services is null) return;
        // 断流前的记录独立保留，新的计数引擎不能继承上一次的轨迹。
        currentSessionId = "S-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..4];
        engine = services.CreateEngine(currentCameraId);
        canvas.Shapes = CanvasShape.CreateFromConfiguration(engine.Areas.Where(area => area.IsEnabled), engine.Doors);
        UpdateStats();

        string source_type = source.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) ? "Rtsp" : "LocalFile";
        VideoSessionInfo session = new()
        {
            SessionId = currentSessionId,
            CameraId = currentCameraId,
            SourceType = source_type,
            SourcePath = source,
            StartedAt = DateTimeOffset.Now,
            Status = "Running"
        };
        using VisionClient client = new(services.Settings.AiServiceUrl);
        string? task_id = null;
        using CancellationTokenSource preview_stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation_token);
        Task? preview = null;
        bool has_session_record = false;
        try
        {
            if (services.Settings.AiServiceUrl.TrimEnd('/') == DesktopSettings.DEFAULT_AI_URL
                && !services.LocalAiStartup.IsCompleted)
            {
                analysisProgressLabel.Text = "等待 AI 模型就绪，随后自动开始分析…";
                if (!await services.LocalAiStartup.WaitAsync(cancellation_token))
                {
                    analysisProgressLabel.Text = "AI 启动失败，未开始分析";
                    return;
                }
                // 等待预热的时间不计入本次录像分析和剩余时间估算。
                analysisStartedAt = DateTime.Now;
                session.StartedAt = DateTimeOffset.Now;
            }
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
                CameraId = currentCameraId,
                SessionId = currentSessionId,
                Source = source,
                Confidence = services.Settings.Tracking.DetectionConfidence,
                VideoConnectTimeoutMs = Math.Clamp(services.Settings.Tracking.VideoConnectTimeoutMs, 500, 60000),
                AnalysisFps = services.Settings.Tracking.AnalysisFps
            };
            task_id = await client.StartTaskAsync(request, cancellation_token);
            aiStatusLabel.Text = "AI 服务：等待首帧结果";
            services.ReportStatus("分析中：" + currentSessionId);
            await foreach (PersonFrame frame in client.StreamFramesAsync(task_id, cancellation_token))
            {
                if (source_type == "Rtsp" && preview is null && !cancellation_token.IsCancellationRequested)
                    preview = PreviewStreamAsync(source, request.VideoConnectTimeoutMs, preview_stop.Token);
                await ProcessAnalysisFrameAsync(frame, cancellation_token);
                // 只统计已完成处理和写库的分析帧，抽帧后不能直接使用原始视频帧号。
                session.FrameCount++;
            }
            cancellation_token.ThrowIfCancellationRequested();
            analysisProgressBar.Value = 100;
            analysisProgressLabel.Text = "分析完成 · 已处理 " + processedFrameCount + " 帧 · 用时 "
                + FormatTime((long)(DateTime.Now - analysisStartedAt).TotalMilliseconds);
            session.Status = "Completed";
            string summary = engine.Doors.Count == 0
                ? "未配置计数线，未统计进出"
                : "进入 " + enterCount + "，离开 " + exitCount;
            services.ReportStatus("分析结束：" + currentSessionId + "，" + summary);
        }
        catch (StreamInterruptedException error) when (can_retry && source_type == "Rtsp")
        {
            session.Status = "Failed";
            session.LastError = error.Message;
            throw;
        }
        catch (OperationCanceledException error) when (cancellation_token.IsCancellationRequested || error is not TaskCanceledException)
        {
            session.Status = "Stopped";
            analysisProgressLabel.Text = "分析已停止 · 已处理 " + processedFrameCount + " 帧";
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
            analysisProgressLabel.Text = "分析失败 · 已处理 " + processedFrameCount + " 帧";
            services.ReportStatus("AI 分析失败：" + exception.Message);
            MessageBox.Show(this, exception.Message, "AI 分析失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            preview_stop.Cancel();
            if (task_id != null && session.Status != "Completed")
            {
                // 包括连接失败、接收超时、用户取消和本地写库失败。
                try
                {
                    using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(2));
                    await client.StopTaskAsync(task_id, timeout.Token);
                }
                catch (Exception error) { services.ReportStatus("停止 AI 任务失败：" + error.Message); }
            }
            if (preview != null) await preview;
            if (source_type == "Rtsp" && !IsDisposed)
            {
                currentPersonCount = 0;
                lastProcessingFps = 0;
                canvas.Tracks = Array.Empty<TrackOverlay>();
                UpdateStats();
            }
            if (has_session_record)
            {
                session.EndedAt = DateTimeOffset.Now;
                try { await services.Database.UpsertSessionAsync(session); }
                catch (Exception log_exception) { services.ReportStatus("保存会话状态失败：" + log_exception.Message); }
            }
            if (session.Status != "Completed" || session.FrameCount == 0)
                aiStatusLabel.Text = services.AiStatus;
        }
    }

    /// <summary>预览连接仅属于本次会话，网络读帧不能阻塞界面或 AI 结果接收。</summary>
    private async Task PreviewStreamAsync(string source, int timeout_ms, CancellationToken cancellation_token)
    {
        // OpenCV 的 CAP_PROP_OPEN_TIMEOUT_MSEC 和 CAP_PROP_READ_TIMEOUT_MSEC。
        const int OPEN_TIMEOUT_MS = 53;
        const int READ_TIMEOUT_MS = 54;
        int[] options = [OPEN_TIMEOUT_MS, timeout_ms, READ_TIMEOUT_MS, timeout_ms];
        try
        {
            using VideoCapture stream = await Task.Run(() => new VideoCapture(source, VideoCaptureAPIs.FFMPEG, options));
            using Mat image = new();
            while (!cancellation_token.IsCancellationRequested && stream.IsOpened())
            {
                if (!await Task.Run(() => stream.Read(image)) || image.Empty()) break;
                if (cancellation_token.IsCancellationRequested || IsDisposed) return;
                if (sourceWidth != image.Width || sourceHeight != image.Height || currentBitmap is null)
                {
                    sourceWidth = image.Width;
                    sourceHeight = image.Height;
                    infoLabel.Text = $"{sourceWidth}×{sourceHeight}  |  RTSP";
                }
                SetCanvasFrame(image);
            }
            if (!cancellation_token.IsCancellationRequested)
                services?.ReportStatus("RTSP 预览中断，计数状态以 AI 分析结果为准。");
        }
        catch (Exception error)
        {
            services?.ReportStatus("RTSP 预览失败：" + error.GetType().Name);
        }
        finally
        {
            canvas.Frame = null;
            currentBitmap?.Dispose();
            currentBitmap = null;
        }
    }

    private async Task ProcessAnalysisFrameAsync(PersonFrame frame, CancellationToken cancellation_token)
    {
        if (engine is null || services is null) return;
        FrameAnalysisResult result = engine.ProcessFrame(frame);
        // SQLite 异步接口也可能同步执行。每次只提交一帧，等写库结束后再处理下一帧。
        await Task.Run(() => services.Recorder.RecordAsync(result, engine, cancellation_token), cancellation_token);
        if (IsDisposed || Disposing) return;
        if (capture is not null) ShowFrameAt(frame.FrameIndex);
        currentPersonCount = frame.Persons.Count;
        lastProcessingFps = frame.ProcessingFps;

        foreach (DoorEvent door_event in result.DoorEvents)
        {
            if (door_event.Direction == DoorDirection.Enter) enterCount++;
            else exitCount++;
            AddEventRow(door_event.EventTime, "ID:" + door_event.TrackId.ToString("D3"), door_event.CameraId,
                door_event.DoorName, door_event.Direction == DoorDirection.Enter ? "进入" : "离开",
                CreateReplayRequest(door_event.DoorName + " " + (door_event.Direction == DoorDirection.Enter ? "进入" : "离开")
                    + " ID:" + door_event.TrackId.ToString("D3"), door_event.EventTime, door_event.VideoOffsetMs,
                    door_event.TrajectoryId, door_event.CrossingX, door_event.CrossingY));
        }
        foreach (AreaEvent area_event in result.AreaEvents)
        {
            AddEventRow(area_event.EventTime, "ID:" + area_event.TrackId.ToString("D3"), area_event.CameraId,
                area_event.AreaName, area_event.Kind == AreaEventKind.Enter ? "进入区域" : "离开区域",
                CreateReplayRequest(area_event.AreaName + " " + (area_event.Kind == AreaEventKind.Enter ? "进入区域" : "离开区域")
                    + " ID:" + area_event.TrackId.ToString("D3"), area_event.EventTime, area_event.VideoOffsetMs,
                    area_event.TrajectoryId, area_event.PositionX, area_event.PositionY));
        }

        UpdateOverlays(frame);
        UpdateStats();
        UpdateAnalysisProgress(frame);
        string device = string.IsNullOrEmpty(frame.InferenceDevice) ? "运行中" : frame.InferenceDevice;
        aiStatusLabel.Text = $"AI 推理：{device}\n分析帧率：{lastProcessingFps:0.0} FPS";
    }

    /// <summary>根据当前分析帧号更新分析进度条、已处理帧数、用时和预计剩余时间。</summary>
    private void UpdateAnalysisProgress(PersonFrame frame)
    {
        processedFrameCount++;
        double percent = totalFrames > 1
            ? Math.Clamp(frame.FrameIndex / (double)(totalFrames - 1), 0, 1)
            : 0;
        analysisProgressBar.Value = Math.Clamp((int)Math.Round(percent * 100), 0, 100);
        TimeSpan elapsed = DateTime.Now - analysisStartedAt;
        string remaining = "计算中";
        if (percent > 0.01 && elapsed.TotalSeconds > 0.5)
            remaining = FormatTime((long)(elapsed.TotalSeconds * (1 - percent) / percent * 1000));
        analysisProgressLabel.Text = "分析进度 " + (percent * 100).ToString("0.0") + "% · 已处理 "
            + processedFrameCount + " 帧 · 用时 " + FormatTime((long)elapsed.TotalMilliseconds)
            + " · 剩余 " + remaining;
    }

    private void AddEventRow(DateTimeOffset time, string person, string camera, string area, string action,
        ReplayRequest? replay = null)
    {
        DataRow row = eventsTable.NewRow();
        row["时间"] = time.ToLocalTime().ToString("HH:mm:ss.fff");
        row["人员编号"] = person;
        row["摄像头"] = camera;
        row["区域 / 出入口"] = area;
        row["动作"] = action;
        row["当前人数"] = currentPersonCount.ToString();
        eventsTable.Rows.InsertAt(row, 0);
        eventReplays.Insert(0, replay);
        while (eventsTable.Rows.Count > 500)
        {
            eventsTable.Rows.RemoveAt(eventsTable.Rows.Count - 1);
            eventReplays.RemoveAt(eventReplays.Count - 1);
        }
    }

    /// <summary>双击实时事件行：回放该事件发生前 3 秒的录像并叠加轨迹。</summary>
    private void EventsGrid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (services is null || e.RowIndex < 0 || e.RowIndex >= eventReplays.Count) return;
        ReplayRequest? replay = eventReplays[e.RowIndex];
        if (replay is null)
        {
            MessageBox.Show(this, "演示数据没有关联录像，无法回放。", "PersonTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ReplayForm form = new(services.Database, replay);
        form.Show(this);
    }

    private ReplayRequest CreateReplayRequest(string title, DateTimeOffset time, long offset_ms,
        string trajectory_id, float x, float y)
    {
        return new ReplayRequest
        {
            SessionId = currentSessionId,
            SourcePath = loadedSource,
            Title = title,
            EventOffsetMs = offset_ms,
            TrajectoryId = trajectory_id,
            EventPoint = new PixelPoint(x, y),
            EventTime = time
        };
    }

    private void UpdateOverlays(PersonFrame frame)
    {
        if (engine is null) { canvas.Tracks = Array.Empty<TrackOverlay>(); return; }
        // 容忍短时遮挡时保留追踪状态，但不把上一帧的框当成当前检测结果。
        HashSet<TrackKey> visible_tracks = new();
        foreach (PersonResult person in frame.Persons)
            visible_tracks.Add(new TrackKey(frame.CameraId, frame.SessionId, person.TrackId));
        List<TrackOverlay> overlays = new();
        foreach (TrackSnapshot snapshot in engine.GetTrackSnapshots(visible_tracks))
        {
            if (snapshot.IsLost) continue;
            overlays.Add(new TrackOverlay
            {
                TrackId = snapshot.Key.TrackId,
                Box = snapshot.Box,
                Trail = snapshot.Trail,
                Label = snapshot.PersonName ?? "",
                Color = VideoCanvas.GetTrackColor(snapshot.Key.TrackId)
            });
        }
        canvas.Tracks = overlays;
    }

    private void UpdateStats()
    {
        currentValueLabel.Text = currentPersonCount.ToString();
        enterValueLabel.Text = enterCount.ToString();
        exitValueLabel.Text = exitCount.ToString();
        netValueLabel.Text = (enterCount - exitCount).ToString();

        if (engine is null)
        {
            areaTitleLabel.Text = "各区域当前检测人数";
            areaCountsLabel.Text = "（未开始分析）";
            return;
        }

        StringBuilder builder = new();
        foreach ((string area_id, int count) in engine.GetAreaCounts())
        {
            string name = engine.Areas.FirstOrDefault(area => area.AreaId == area_id)?.AreaName ?? area_id;
            builder.AppendLine("  · " + name + "    " + count + " 人");
        }
        if (engine.Areas.Count == 0) builder.AppendLine("（未配置区域）");

        if (engine.Doors.Count == 0)
        {
            areaTitleLabel.Text = "未配置计数线，无法统计进出";
            areaCountsLabel.Text = "请到“计数线设置”页绘制并保存单线/双线，然后重新开始分析。\n\n" + builder;
        }
        else
        {
            areaTitleLabel.Text = "各区域当前检测人数";
            areaCountsLabel.Text = builder.ToString();
        }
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
        eventReplays.Clear();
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
            analysisProgressBar.Value = 100;
            analysisProgressLabel.Text = "演示完成（合成数据，不写数据库）";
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
        analysisCancellation?.Cancel();
        playTimer.Stop();
        isPlaying = false;
        capture?.Dispose();
        capture = null;
        currentBitmap?.Dispose();
        currentBitmap = null;
        canvas.Frame = null;
    }
}

