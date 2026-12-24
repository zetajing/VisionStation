using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;

namespace PersonTrack.Tests;

public sealed class EngineTests
{
    [TestCase]
    public void GetSelectedTracksKeepsSessionsSeparateAndCopiesTrail()
    {
        PersonAnalysisEngine engine = new(Array.Empty<AreaConfig>(), Array.Empty<DoorConfig>(), new PersonTrackSettings());
        engine.ProcessFrame(TestData.Frame("S1", 0, 0, TestData.Person(1, 10, 20)));
        engine.ProcessFrame(TestData.Frame("S2", 0, 0, TestData.Person(1, 30, 40)));
        TrackKey key = new("C1", "S2", 1);
        HashSet<TrackKey> keys = new() { key, new TrackKey("C1", "S2", 99) };
        TrackSnapshot snapshot = Check.Single(engine.GetTrackSnapshots(keys));
        Check.Equal(key, snapshot.Key);
        snapshot.Trail.Clear();
        Check.Equal(1, Check.Single(engine.GetTrackSnapshots(keys)).Trail.Count);
        Check.Equal(2, engine.GetTrackSnapshots().Count);
    }

    private sealed class ThrowingIdentityProvider : IPersonIdentityProvider
    {
        public string ProviderName => "TestFace";
        public bool IsEnabled => true;
        public PersonIdentity Identify(PersonResult person) => throw new InvalidOperationException("模型未加载");
    }

    [TestCase]
    public void EngineTracksAreaJourneyFromFrames()
    {
        PersonTrackSettings settings = new() { AreaConfirmMs = 300, TrackLostTimeoutMs = 1000, TrajectorySaveIntervalMs = 200 };
        PersonAnalysisEngine engine = new(new[] { TestData.OfficeArea(), TestData.CorridorArea() },
            Array.Empty<DoorConfig>(), settings);

        (int Ms, float X, float Y)[] path =
        {
            (0, 50, 250), (100, 50, 150), (200, 50, 150), (300, 50, 150), (400, 50, 150),
            (500, 50, 50), (600, 50, 50), (700, 50, 50), (800, 50, 50)
        };
        List<FrameAnalysisResult> results = new();
        for (int index = 0; index < path.Length; index++)
        {
            results.Add(engine.ProcessFrame(TestData.Frame("S1", index, path[index].Ms,
                TestData.Person(1, path[index].X, path[index].Y))));
        }

        List<AreaEvent> area_events = results.SelectMany(result => result.AreaEvents).ToList();
        Check.Equal(2, area_events.Count);
        Check.Equal(AreaEventKind.Exit, area_events[0].Kind);
        Check.Equal("A2", area_events[0].AreaId);
        Check.Equal(AreaEventKind.Enter, area_events[1].Kind);
        Check.Equal("A1", area_events[1].AreaId);

        List<JourneyRecord> journeys = results.SelectMany(result => result.Journeys).ToList();
        Check.Equal(2, journeys.Count);
        Check.Equal(JourneyStatus.Completed, journeys.Last().Status);
        Check.Equal("A2", journeys.Last().FromAreaId);
        Check.Equal("A1", journeys.Last().ToAreaId);
        Check.Equal(400L, journeys.Last().DurationMs);

        TrackSnapshot snapshot = Check.Single(engine.GetTrackSnapshots());
        Check.True(snapshot.CurrentAreaIds.Contains("A1"));
        Check.Equal(JourneyStatus.Completed, snapshot.JourneyStatus);
        Check.Equal(1, engine.GetAreaCounts()["A1"]);
    }

    [TestCase]
    public void EngineMarksLostTrackAndInterruptsJourney()
    {
        PersonTrackSettings settings = new() { AreaConfirmMs = 0, TrackLostTimeoutMs = 1000 };
        PersonAnalysisEngine engine = new(new[] { TestData.OfficeArea() }, Array.Empty<DoorConfig>(), settings);
        FrameAnalysisResult first = engine.ProcessFrame(TestData.Frame("S1", 0, 0, TestData.Person(1, 50, 50)));
        Check.Empty(first.AreaEvents);
        FrameAnalysisResult exit = engine.ProcessFrame(TestData.Frame("S1", 1, 100, TestData.Person(1, 200, 200)));
        Check.Equal(AreaEventKind.Exit, Check.Single(exit.AreaEvents).Kind);
        Check.Equal(JourneyStatus.Moving, exit.Journeys.Last().Status);

        FrameAnalysisResult idle = engine.ProcessFrame(TestData.Frame("S1", 2, 200));
        Check.Empty(idle.TrackEvents);
        FrameAnalysisResult lost = engine.ProcessFrame(TestData.Frame("S1", 3, 1200));
        Check.Equal(TrackEventKind.Lost, Check.Single(lost.TrackEvents).Kind);
        Check.Equal(JourneyStatus.Interrupted, Check.Single(lost.Journeys).Status);
        Check.True(Check.Single(engine.GetTrackSnapshots()).IsLost);

        FrameAnalysisResult recovered = engine.ProcessFrame(TestData.Frame("S1", 4, 1300, TestData.Person(1, 200, 200)));
        Check.Equal(TrackEventKind.Recovered, Check.Single(recovered.TrackEvents).Kind);
    }

    [TestCase]
    public void EngineFiltersLowConfidenceDetection()
    {
        PersonAnalysisEngine engine = new(Array.Empty<AreaConfig>(), Array.Empty<DoorConfig>(), new PersonTrackSettings());
        FrameAnalysisResult result = engine.ProcessFrame(TestData.Frame("S1", 0, 0, TestData.Person(1, 50, 50, confidence: 0.2f)));
        Check.Empty(result.TrackEvents);
        Check.Empty(engine.GetTrackSnapshots());

        FrameAnalysisResult accepted = engine.ProcessFrame(TestData.Frame("S1", 1, 100, TestData.Person(1, 50, 50, confidence: 0.8f)));
        Check.Equal(TrackEventKind.Appeared, Check.Single(accepted.TrackEvents).Kind);
    }

    [TestCase]
    public void EngineSamplesTrajectoryAtConfiguredInterval()
    {
        PersonTrackSettings settings = new() { AreaConfirmMs = 0, TrajectorySaveIntervalMs = 200 };
        PersonAnalysisEngine engine = new(new[] { TestData.OfficeArea() }, Array.Empty<DoorConfig>(), settings);
        List<long> offsets = new();
        for (int index = 0; index <= 10; index++)
        {
            FrameAnalysisResult result = engine.ProcessFrame(TestData.Frame("S1", index, index * 100,
                TestData.Person(1, 50, 50)));
            offsets.AddRange(result.TrajectorySamples.Select(sample => sample.VideoOffsetMs));
        }
        Check.Equal("0,200,400,600,800,1000", string.Join(",", offsets));
    }

    [TestCase]
    public void CartBoxJumpDoesNotCountAsReturnButRealReturnStillCounts()
    {
        DoorConfig door = TestData.SingleDoor();
        door.InnerLine = new List<PixelPoint> { new(0, 285), new(959, 285) };
        PersonAnalysisEngine engine = new(Array.Empty<AreaConfig>(), new[] { door }, new PersonTrackSettings());

        // 录像中行人持续向上走，检测框短暂包含手推车，框底从 260 跳到 294 后恢复。
        (int Top, int Bottom)[] boxes =
        {
            (226, 299), (221, 289), (217, 283), (214, 279), (209, 273),
            (205, 268), (202, 268), (197, 260), (192, 286), (189, 294), (184, 266), (181, 249)
        };
        List<DoorEvent> events = new();
        for (int i = 0; i < boxes.Length; i++)
        {
            (int top, int bottom) = boxes[i];
            PersonResult person = new() { TrackId = 1, BoundingBox = new BoundingBox(480, top, 40, bottom - top) };
            FrameAnalysisResult result = engine.ProcessFrame(TestData.Frame("S1", i, i * 167, person));
            events.AddRange(result.DoorEvents);
        }
        Check.Equal(DoorDirection.Enter, Check.Single(events).Direction);

        // 人员真正折返时，框顶和框底一起向下移动。
        PersonResult returning = new() { TrackId = 1, BoundingBox = new BoundingBox(480, 235, 40, 68) };
        FrameAnalysisResult exit = engine.ProcessFrame(TestData.Frame("S1", boxes.Length, boxes.Length * 167, returning));
        Check.Equal(DoorDirection.Exit, Check.Single(exit.DoorEvents).Direction);
    }

    [TestCase]
    public void EngineProducesDoorEventsFromFrames()
    {
        PersonAnalysisEngine engine = new(Array.Empty<AreaConfig>(), new[] { TestData.DoubleDoor() }, new PersonTrackSettings());
        engine.ProcessFrame(TestData.Frame("S1", 0, 0, TestData.Person(1, 50, 300)));
        FrameAnalysisResult middle = engine.ProcessFrame(TestData.Frame("S1", 1, 100, TestData.Person(1, 50, 150)));
        Check.Empty(middle.DoorEvents);
        FrameAnalysisResult enter = engine.ProcessFrame(TestData.Frame("S1", 2, 200, TestData.Person(1, 50, 50)));
        DoorEvent door_event = Check.Single(enter.DoorEvents);
        Check.Equal(DoorDirection.Enter, door_event.Direction);
        Check.Equal("D2", door_event.DoorId);
        Check.Equal(200L, door_event.VideoOffsetMs);
        Check.Equal(TestData.Start.AddMilliseconds(200), door_event.EventTime);
        Check.Equal("C1-S1-TR00001", door_event.TrajectoryId);
        Check.Null(door_event.PersonId);
        DoorStateSnapshot? snapshot = engine.GetDoorSnapshot("D2", new TrackKey("C1", "S1", 1), TestData.Start.AddMilliseconds(200));
        Check.NotNull(snapshot);
        Check.Equal(DoorDirection.Enter, snapshot!.LastConfirmedDirection);
    }

    [TestCase]
    public void EngineIdentityProviderFailureDoesNotStopCounting()
    {
        PersonTrackSettings settings = new() { AreaConfirmMs = 0 };
        PersonAnalysisEngine engine = new(new[] { TestData.OfficeArea() }, Array.Empty<DoorConfig>(), settings,
            new ThrowingIdentityProvider());
        engine.ProcessFrame(TestData.Frame("S1", 0, 0, TestData.Person(1, 50, 50)));
        FrameAnalysisResult result = engine.ProcessFrame(TestData.Frame("S1", 1, 100, TestData.Person(1, 200, 200)));
        Check.Equal(1, result.Logs.Count);
        Check.True(result.Logs[0].Message.Contains("模型未加载"));
        Check.Equal(AreaEventKind.Exit, Check.Single(result.AreaEvents).Kind);
        Check.Equal(IdentityStatus.Unknown, Check.Single(engine.GetTrackSnapshots()).IdentityStatus);
    }

    [TestCase]
    public void EngineRejectsDuplicateTrackIdInSameFrame()
    {
        PersonAnalysisEngine engine = new(Array.Empty<AreaConfig>(), Array.Empty<DoorConfig>(), new PersonTrackSettings());
        PersonFrame frame = TestData.Frame("S1", 0, 0, TestData.Person(1, 50, 50), TestData.Person(1, 60, 60));
        Check.Throws<InvalidDataException>(() => engine.ProcessFrame(frame));
    }

    [TestCase]
    public void EngineDoesNotUseDoorFromAnotherCamera()
    {
        DoorConfig door = TestData.DoubleDoor();
        door.CameraId = "C2";
        PersonAnalysisEngine engine = new(Array.Empty<AreaConfig>(), new[] { door }, new PersonTrackSettings());
        engine.ProcessFrame(TestData.Frame("S1", 0, 0, TestData.Person(1, 50, 300)));
        FrameAnalysisResult result = engine.ProcessFrame(TestData.Frame("S1", 1, 100, TestData.Person(1, 50, 50)));
        Check.Empty(result.DoorEvents);
    }
}

