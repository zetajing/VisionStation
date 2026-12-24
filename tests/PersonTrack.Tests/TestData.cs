using PersonTrack.Core.Models;

namespace PersonTrack.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Start = new(2026, 12, 24, 8, 0, 0, TimeSpan.FromHours(8));

    public static PersonResult Person(int track_id, float foot_x, float foot_y, float confidence = 0.9f)
    {
        return new PersonResult
        {
            TrackId = track_id,
            BoundingBox = new BoundingBox(foot_x - 20, foot_y - 100, 40, 100),
            Confidence = confidence
        };
    }

    public static PersonFrame Frame(string session_id, long frame_index, int offset_ms, params PersonResult[] persons)
    {
        return new PersonFrame
        {
            CameraId = "C1",
            SessionId = session_id,
            FrameIndex = frame_index,
            VideoTime = Start.AddMilliseconds(offset_ms),
            VideoOffsetMs = offset_ms,
            FrameWidth = 1920,
            FrameHeight = 1080,
            Persons = persons.ToList()
        };
    }

    public static AreaConfig OfficeArea(string id = "A1")
    {
        return new AreaConfig
        {
            AreaId = id,
            CameraId = "C1",
            AreaName = "办公室",
            Polygon = new List<PixelPoint> { new(0, 0), new(100, 0), new(100, 100), new(0, 100) }
        };
    }

    public static AreaConfig CorridorArea(string id = "A2")
    {
        return new AreaConfig
        {
            AreaId = id,
            CameraId = "C1",
            AreaName = "走廊",
            Polygon = new List<PixelPoint> { new(0, 200), new(100, 200), new(100, 300), new(0, 300) }
        };
    }

    public static DoorConfig SingleDoor()
    {
        return new DoorConfig
        {
            DoorId = "D1",
            CameraId = "C1",
            DoorName = "办公室门",
            CountMode = CountMode.SingleLine,
            InnerLine = new List<PixelPoint> { new(0, 100), new(100, 100) }
        };
    }

    public static DoorConfig DoubleDoor()
    {
        return new DoorConfig
        {
            DoorId = "D2",
            CameraId = "C1",
            DoorName = "仓库门",
            CountMode = CountMode.DoubleLine,
            InnerLine = new List<PixelPoint> { new(0, 100), new(100, 100) },
            OuterLine = new List<PixelPoint> { new(0, 200), new(100, 200) }
        };
    }
}

