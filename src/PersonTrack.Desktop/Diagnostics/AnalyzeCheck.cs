using System.Drawing.Imaging;
using System.Text.Json;
using OpenCvSharp;
using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;
using PersonTrack.Desktop.Controls;
using PersonTrack.Desktop.Forms;
using PersonTrack.Desktop.Vision;

namespace PersonTrack.Desktop.Diagnostics;

/// <summary>
/// 真实录像实测入口：走与“开始分析”按钮相同的管线（AI 服务 → 引擎 → 数据库），
/// 输出带标注的截图、回放窗体截图和 JSON 报告。不模拟鼠标操作。
/// </summary>
internal static class AnalyzeCheck
{
    public static async Task<int> RunAsync(ApplicationServices services, string video_path, string output_directory)
    {
        Directory.CreateDirectory(output_directory);
        if (!File.Exists(video_path)) throw new FileNotFoundException("录像不存在。", video_path);
        await services.ReloadConfigurationAsync();
        string camera_id = services.Cameras.FirstOrDefault()?.CameraId ?? "Camera01";

        // 没有计数线时补一条竖直测试线（人行道中部），否则进出计数无法验证。
        bool created_door = false;
        if (!services.Doors.Any(door => door.CameraId == camera_id))
        {
            DoorConfig door = new()
            {
                DoorId = "Door-Check", CameraId = camera_id, DoorName = "测试计数线",
                CountMode = CountMode.SingleLine,
                InnerLine = new List<PixelPoint> { new(430, 190), new(430, 340) },
                CrossingTimeoutMs = services.Settings.Tracking.CrossingTimeoutMs,
                ConfigVersion = 1, UpdatedAt = DateTimeOffset.Now.ToString("O")
            };
            await services.Database.SaveDoorAsync(door);
            await services.ReloadConfigurationAsync();
            created_door = true;
        }

        PersonAnalysisEngine engine = services.CreateEngine(camera_id);
        string session_id = "CHECK-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        VideoSessionInfo session = new()
        {
            SessionId = session_id, CameraId = camera_id, SourceType = "LocalFile", SourcePath = video_path,
            StartedAt = DateTimeOffset.Now, Status = "Running"
        };
        await services.Database.UpsertSessionAsync(session);

        using VisionClient client = new(services.Settings.AiServiceUrl);
        using CancellationTokenSource cancellation = new();
        if (!await client.CheckHealthAsync(cancellation.Token))
            throw new InvalidOperationException("AI 服务未启动：" + services.Settings.AiServiceUrl);
        VisionTaskRequest request = new()
        {
            CameraId = camera_id, SessionId = session_id, Source = video_path,
            Confidence = services.Settings.Tracking.DetectionConfidence,
            AnalysisFps = services.Settings.Tracking.AnalysisFps
        };
        string task_id = await client.StartTaskAsync(request, cancellation.Token);

        int enter_count = 0, exit_count = 0, area_event_count = 0, journey_count = 0, review_count = 0;
        DoorEvent? first_door_event = null;
        double last_fps = 0;
        string inference_device = "";
        DateTime started = DateTime.Now;
        await foreach (PersonFrame frame in client.StreamFramesAsync(task_id, cancellation.Token))
        {
            FrameAnalysisResult result = engine.ProcessFrame(frame);
            await services.Recorder.RecordAsync(result, engine, cancellation.Token);
            session.FrameCount++;
            last_fps = frame.ProcessingFps;
            inference_device = frame.InferenceDevice;
            enter_count += result.DoorEvents.Count(item => item.Direction == DoorDirection.Enter);
            exit_count += result.DoorEvents.Count(item => item.Direction == DoorDirection.Exit);
            area_event_count += result.AreaEvents.Count;
            journey_count += result.Journeys.Count;
            review_count += result.Reviews.Count;
            first_door_event ??= result.DoorEvents.FirstOrDefault();
            if (session.FrameCount == 1 || session.FrameCount % 250 == 0)
                SaveAnnotatedFrame(engine, frame, video_path, output_directory, (int)session.FrameCount);
        }
        session.Status = "Completed";
        session.EndedAt = DateTimeOffset.Now;
        await services.Database.UpsertSessionAsync(session);
        SaveAnnotatedFrame(engine, null, video_path, output_directory, -1);

        // 真实打开回放窗体（离屏），验证双击回放所用的同一套代码。
        bool replay_ok = false;
        if (first_door_event != null)
        {
            ReplayRequest replay_request = new()
            {
                SessionId = session_id, SourcePath = video_path,
                Title = first_door_event.DoorName + " " + first_door_event.Direction + " ID:" + first_door_event.TrackId.ToString("D3"),
                EventOffsetMs = first_door_event.VideoOffsetMs, TrajectoryId = first_door_event.TrajectoryId,
                EventPoint = new PixelPoint(first_door_event.CrossingX, first_door_event.CrossingY),
                EventTime = first_door_event.EventTime
            };
            using ReplayForm replay = new(services.Database, replay_request);
            replay.ShowInTaskbar = false;
            replay.StartPosition = FormStartPosition.Manual;
            replay.Location = new System.Drawing.Point(-5000, -5000);
            replay.Shown += async (_, _) =>
            {
                await Task.Delay(3000);
                using Bitmap bitmap = new(replay.Width, replay.Height);
                replay.DrawToBitmap(bitmap, new Rectangle(System.Drawing.Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(output_directory, "replay.png"), ImageFormat.Png);
                replay_ok = true;
                replay.Close();
            };
            Application.Run(replay);
        }

        File.WriteAllText(Path.Combine(output_directory, "analyze-report.json"), JsonSerializer.Serialize(new
        {
            Passed = session.Status == "Completed",
            Video = video_path,
            SessionId = session_id,
            CreatedTestDoor = created_door,
            Frames = session.FrameCount,
            EnterCount = enter_count,
            ExitCount = exit_count,
            AreaEvents = area_event_count,
            Journeys = journey_count,
            Reviews = review_count,
            ProcessingFps = Math.Round(last_fps, 2),
            InferenceDevice = inference_device,
            ElapsedSeconds = Math.Round((DateTime.Now - started).TotalSeconds, 1),
            ReplayCaptured = replay_ok
        }, new JsonSerializerOptions { WriteIndented = true }));
        return session.Status == "Completed" ? 0 : 1;
    }

    /// <summary>截取指定分析帧（或最后一帧），叠加计数线与当前追踪框后保存。</summary>
    private static void SaveAnnotatedFrame(PersonAnalysisEngine engine, PersonFrame? frame, string video_path,
        string output_directory, int frame_number)
    {
        using VideoCapture capture = new(video_path);
        if (!capture.IsOpened()) return;
        if (frame != null) capture.Set(VideoCaptureProperties.PosFrames, frame.FrameIndex);
        else capture.Set(VideoCaptureProperties.PosFrames, Math.Max(0, capture.FrameCount - 2));
        using Mat mat = new();
        if (!capture.Read(mat) || mat.Empty()) return;
        using Bitmap bitmap = VideoImageConverter.ToBitmap(mat);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        foreach (DoorConfig door in engine.Doors)
        {
            using Pen pen = new(Color.FromArgb(230, 126, 34), 2f);
            graphics.DrawLine(pen, door.InnerLine[0].X, door.InnerLine[0].Y, door.InnerLine[1].X, door.InnerLine[1].Y);
        }
        foreach (TrackSnapshot snapshot in engine.GetTrackSnapshots())
        {
            if (snapshot.IsLost) continue;
            using Pen pen = new(VideoCanvas.GetTrackColor(snapshot.Key.TrackId), 2f);
            BoundingBox box = snapshot.Box;
            graphics.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
            using Font font = new("Microsoft YaHei UI", 9f);
            graphics.DrawString("ID:" + snapshot.Key.TrackId.ToString("D3"), font, Brushes.Yellow, box.X, Math.Max(0, box.Y - 16));
        }
        string name = frame_number < 0 ? "frame-final.png" : "frame-" + frame_number.ToString("D4") + ".png";
        bitmap.Save(Path.Combine(output_directory, name), ImageFormat.Png);
    }
}
