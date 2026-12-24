using System.Drawing.Imaging;
using System.Text.Json;
using OpenCvSharp;
using Size = System.Drawing.Size;
using Point = System.Drawing.Point;
using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;
using PersonTrack.Desktop.Forms;
using PersonTrack.Infrastructure.Storage;

namespace PersonTrack.Desktop.Diagnostics;

/// <summary>用真实窗体和临时数据目录生成截图并走一遍演示流程，验证布局、数据库与页面加载。</summary>
internal static class RenderCheck
{
    public static void Run(MainForm form, ApplicationServices services, string output_directory)
    {
        Directory.CreateDirectory(output_directory);
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-5000, -5000);
        form.Shown += async (_, _) =>
        {
            try
            {
                await form.Initialization;
                await SeedAsync(services, output_directory);
                await services.ReloadConfigurationAsync();

                form.ShowPage("实时监控");
                await form.RunMonitorDemoAsync();
                await SaveAsync(form, "实时监控", new Size(1280, 800), output_directory, "monitor-1280.png");
                await SaveAsync(form, "实时监控", new Size(1600, 900), output_directory, "monitor-1600.png");
                await SaveAsync(form, "录像分析", new Size(1280, 800), output_directory, "video-analysis-1280.png");
                await SaveAsync(form, "区域设置", new Size(1280, 800), output_directory, "areas-1280.png");
                await SaveAsync(form, "计数线设置", new Size(1280, 800), output_directory, "doors-1280.png");
                await SaveAsync(form, "进出记录", new Size(1280, 800), output_directory, "door-events-1280.png");
                await SaveAsync(form, "行程记录", new Size(1280, 800), output_directory, "journeys-1280.png");
                await SaveAsync(form, "数据统计", new Size(1280, 800), output_directory, "statistics-1280.png");
                await SaveAsync(form, "摄像头", new Size(1280, 800), output_directory, "cameras-1280.png");
                await SaveAsync(form, "系统设置", new Size(1280, 800), output_directory, "settings-1280.png");

                // 双击回放入口：与 HistoryPage 双击行完全相同的处理函数。
                form.ShowPage("进出记录");
                await Task.Delay(500);
                await form.OpenHistoryReplayForCheckAsync(0);
                await Task.Delay(2500);
                ReplayForm? replay = Application.OpenForms.OfType<ReplayForm>().FirstOrDefault();
                if (replay is null) throw new InvalidOperationException("双击回放入口没有打开回放窗体。");
                using (Bitmap replay_bitmap = new(replay.Width, replay.Height))
                {
                    replay.DrawToBitmap(replay_bitmap, new Rectangle(Point.Empty, replay_bitmap.Size));
                    replay_bitmap.Save(Path.Combine(output_directory, "replay-check.png"), ImageFormat.Png);
                }
                replay.Close();

                DailySummary summary = await services.Database.GetDailySummaryAsync(DateOnly.FromDateTime(DateTime.Today));
                File.WriteAllText(Path.Combine(output_directory, "render-report.json"), JsonSerializer.Serialize(new
                {
                    Passed = true,
                    Viewports = new[] { "1280x800", "1600x900" },
                    DailyEnter = summary.EnterCount,
                    DailyExit = summary.ExitCount,
                    HardwareConnected = false,
                    ReplayChecked = true,
                    Note = "离线渲染验证：合成演示场景，不代表真实摄像头或模型效果。"
                }, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception exception)
            {
                Environment.ExitCode = 1;
                File.WriteAllText(Path.Combine(output_directory, "render-error.txt"), exception.ToString());
            }
            finally
            {
                form.Close();
            }
        };
        Application.Run(form);
    }

    private static async Task SaveAsync(MainForm form, string page, Size size, string directory, string name)
    {
        form.ClientSize = size;
        form.ShowPage(page);
        await Task.Delay(350);
        form.PerformLayout();
        form.Refresh();
        using Bitmap bitmap = new(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(Path.Combine(directory, name), ImageFormat.Png);
    }

    private static async Task SeedAsync(ApplicationServices services, string output_directory)
    {
        PersonTrackDatabase database = services.Database;
        DateTimeOffset start = new(DateTime.Today.AddHours(8));

        // 合成一段 4 秒小视频和轨迹点，供“双击回放”入口离线验证。
        string video_path = Path.Combine(output_directory, "replay-source.mp4");
        using (VideoWriter writer = new(video_path, FourCC.MP4V, 10, new OpenCvSharp.Size(640, 360)))
        {
            for (int index = 0; index < 40; index++)
            {
                using Mat frame = new(360, 640, MatType.CV_8UC3, new Scalar(40 + index, 60, 90));
                Cv2.Rectangle(frame, new Rect(80 + index * 12, 150, 40, 100), new Scalar(255, 255, 255), -1);
                writer.Write(frame);
            }
        }
        await database.UpsertSessionAsync(new VideoSessionInfo
        {
            SessionId = "DEMO-SESSION", CameraId = "Camera01", SourceType = "LocalFile", SourcePath = video_path,
            StartedAt = start, EndedAt = start.AddSeconds(4), Status = "Completed", FrameCount = 40
        });
        TrackKey replay_key = new("Camera01", "DEMO-SESSION", 1);
        await database.UpsertTrajectoryAsync(new TrackSnapshot
        {
            Key = replay_key, FirstSeenAt = start, LastSeenAt = start.AddSeconds(3)
        });
        List<TrajectorySample> samples = new();
        for (int index = 0; index <= 6; index++)
        {
            long offset_ms = index * 500;
            PixelPoint foot = new(100 + index * 60, 250);
            samples.Add(new TrajectorySample
            {
                Key = replay_key,
                VideoTime = start.AddMilliseconds(offset_ms),
                VideoOffsetMs = offset_ms,
                Foot = foot,
                Box = new BoundingBox(foot.X - 20, foot.Y - 100, 40, 100)
            });
        }
        await database.InsertTrajectorySamplesAsync(samples);
        await database.InsertDoorEventAsync(new DoorEvent
        {
            EventId = "DEMO-REPLAY-EVENT", SessionId = "DEMO-SESSION", CameraId = "Camera01",
            DoorId = "Door-Office", DoorName = "办公室门口", TrajectoryId = replay_key.TrajectoryId, TrackId = 1,
            Direction = DoorDirection.Enter, EventTime = start.AddMinutes(35), VideoOffsetMs = 2000,
            ConfigVersion = 1, IsConfirmed = true, CrossingX = 300, CrossingY = 250
        });

        await database.SaveAreaAsync(new AreaConfig
        {
            AreaId = "Area-Office", CameraId = "Camera01", AreaName = "办公室", Color = "#2E86C1",
            Polygon = new List<PixelPoint> { new(100, 90), new(520, 90), new(520, 400), new(100, 400) }
        });
        await database.SaveAreaAsync(new AreaConfig
        {
            AreaId = "Area-Corridor", CameraId = "Camera01", AreaName = "走廊", Color = "#27AE60",
            Polygon = new List<PixelPoint> { new(100, 430), new(1180, 430), new(1180, 650), new(100, 650) }
        });
        await database.SaveAreaAsync(new AreaConfig
        {
            AreaId = "Area-Warehouse", CameraId = "Camera01", AreaName = "仓库", Color = "#D68910",
            Polygon = new List<PixelPoint> { new(700, 90), new(1180, 90), new(1180, 400), new(700, 400) }
        });
        await database.SaveDoorAsync(new DoorConfig
        {
            DoorId = "Door-Office", CameraId = "Camera01", DoorName = "办公室门口", CountMode = CountMode.SingleLine,
            InnerLine = new List<PixelPoint> { new(160, 400), new(460, 400) }, InsideAreaId = "Area-Office"
        });
        await database.SaveDoorAsync(new DoorConfig
        {
            DoorId = "Door-Warehouse", CameraId = "Camera01", DoorName = "仓库门口", CountMode = CountMode.SingleLine,
            InnerLine = new List<PixelPoint> { new(760, 400), new(1120, 400) }, InsideAreaId = "Area-Warehouse"
        });

        (int Minute, int Second, DoorDirection Direction, string DoorId, string DoorName, int TrackId)[] doors =
        {
            (30, 15, DoorDirection.Enter, "Door-Office", "办公室门口", 1),
            (30, 35, DoorDirection.Exit, "Door-Office", "办公室门口", 1),
            (31, 10, DoorDirection.Enter, "Door-Warehouse", "仓库门口", 1),
            (32, 15, DoorDirection.Enter, "Door-Office", "办公室门口", 2),
            (32, 30, DoorDirection.Exit, "Door-Office", "办公室门口", 2),
            (33, 5, DoorDirection.Exit, "Door-Warehouse", "仓库门口", 2)
        };
        foreach (var item in doors)
        {
            DateTimeOffset time = start.AddMinutes(item.Minute).AddSeconds(item.Second);
            await database.InsertDoorEventAsync(new DoorEvent
            {
                EventId = EventIdentity.Create("DEMO-DE", item.DoorId, item.TrackId.ToString(), item.Direction.ToString(), time.ToString("O")),
                SessionId = "DEMO-SESSION", CameraId = "Camera01", DoorId = item.DoorId, DoorName = item.DoorName,
                TrajectoryId = "Camera01-DEMO-SESSION-TR" + item.TrackId.ToString("D5"), TrackId = item.TrackId,
                Direction = item.Direction, EventTime = time, VideoOffsetMs = (long)(time - start).TotalMilliseconds,
                ConfigVersion = 1, IsConfirmed = true
            });
        }

        await database.InsertAreaEventAsync(new AreaEvent
        {
            EventId = "DEMO-AE-1", SessionId = "DEMO-SESSION", CameraId = "Camera01", AreaId = "Area-Office", AreaName = "办公室",
            TrajectoryId = "Camera01-DEMO-SESSION-TR00001", TrackId = 1, Kind = AreaEventKind.Enter,
            EventTime = start.AddMinutes(30).AddSeconds(15), VideoOffsetMs = 1815000, DwellMs = 0
        });
        await database.InsertAreaEventAsync(new AreaEvent
        {
            EventId = "DEMO-AE-2", SessionId = "DEMO-SESSION", CameraId = "Camera01", AreaId = "Area-Office", AreaName = "办公室",
            TrajectoryId = "Camera01-DEMO-SESSION-TR00001", TrackId = 1, Kind = AreaEventKind.Exit,
            EventTime = start.AddMinutes(30).AddSeconds(35), VideoOffsetMs = 1835000, DwellMs = 20000
        });
        await database.InsertAreaEventAsync(new AreaEvent
        {
            EventId = "DEMO-AE-3", SessionId = "DEMO-SESSION", CameraId = "Camera01", AreaId = "Area-Warehouse", AreaName = "仓库",
            TrajectoryId = "Camera01-DEMO-SESSION-TR00001", TrackId = 1, Kind = AreaEventKind.Enter,
            EventTime = start.AddMinutes(31).AddSeconds(10), VideoOffsetMs = 1870000, DwellMs = 0
        });

        await database.SaveJourneyAsync(new JourneyRecord
        {
            JourneyId = "DEMO-J-1", TrajectoryId = "Camera01-DEMO-SESSION-TR00001", SessionId = "DEMO-SESSION", CameraId = "Camera01",
            TrackId = 1, FromAreaId = "Area-Office", FromAreaName = "办公室", ToAreaId = "Area-Warehouse", ToAreaName = "仓库",
            LeaveTime = start.AddMinutes(30).AddSeconds(35), ArriveTime = start.AddMinutes(31).AddSeconds(10), DurationMs = 35000,
            Status = JourneyStatus.Completed
        });
        await database.SaveJourneyAsync(new JourneyRecord
        {
            JourneyId = "DEMO-J-2", TrajectoryId = "Camera01-DEMO-SESSION-TR00002", SessionId = "DEMO-SESSION", CameraId = "Camera01",
            TrackId = 2, FromAreaId = "Area-Office", FromAreaName = "办公室", ToAreaId = "Area-Office", ToAreaName = "办公室",
            LeaveTime = start.AddMinutes(32).AddSeconds(30), ArriveTime = start.AddMinutes(32).AddSeconds(45), DurationMs = 15000,
            Status = JourneyStatus.Returned
        });

        await database.InsertReviewAsync(new DoorReviewRecord
        {
            ReviewId = "DEMO-REVIEW-1", SessionId = "DEMO-SESSION", CameraId = "Camera01", DoorId = "Door-Office",
            TrajectoryId = "Camera01-DEMO-SESSION-TR00003", TrackId = 3, State = DoorCrossingState.CrossedInnerLine,
            Time = start.AddMinutes(34), VideoOffsetMs = 2040000, Reason = "双线穿越超时，待复核"
        });

        await database.AdjustOccupancyAsync("Area-Office", 4, "管理员", "演示初始人数", start.AddSeconds(-5));
    }
}

