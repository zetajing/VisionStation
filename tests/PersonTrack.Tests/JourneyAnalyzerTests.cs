using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;

namespace PersonTrack.Tests;

public sealed class JourneyAnalyzerTests
{
    private static readonly TrackKey TRACK = new("C1", "S1", 1);

    private static AreaEvent Event(AreaEventKind kind, string area_id, int offset_ms)
    {
        return new AreaEvent
        {
            EventId = "E-" + kind + "-" + area_id + "-" + offset_ms,
            SessionId = "S1",
            CameraId = "C1",
            AreaId = area_id,
            AreaName = area_id == "A1" ? "办公室" : "仓库",
            TrajectoryId = TRACK.TrajectoryId,
            TrackId = 1,
            Kind = kind,
            EventTime = TestData.Start.AddMilliseconds(offset_ms),
            VideoOffsetMs = offset_ms,
            DwellMs = kind == AreaEventKind.Exit ? 1000 : 0
        };
    }

    [TestCase]
    public void ExitThenEnterAnotherAreaCompletesJourney()
    {
        JourneyAnalyzer analyzer = new();
        JourneyRecord opened = Check.Single(analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Exit, "A1", 0) }));
        Check.Equal(JourneyStatus.Moving, opened.Status);
        Check.Equal("A1", opened.FromAreaId);
        Check.Null(opened.ToAreaId);

        JourneyRecord completed = Check.Single(analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Enter, "A2", 5000) }));
        Check.Equal(opened.JourneyId, completed.JourneyId);
        Check.Equal(JourneyStatus.Completed, completed.Status);
        Check.Equal("A2", completed.ToAreaId);
        Check.Equal(5000L, completed.DurationMs);
        Check.Equal("E-Exit-A1-0", completed.LeaveEventId);
        Check.Equal("E-Enter-A2-5000", completed.EnterEventId);
    }

    [TestCase]
    public void ReturningToSameAreaIsMarkedReturned()
    {
        JourneyAnalyzer analyzer = new();
        analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Exit, "A1", 0) });
        JourneyRecord returned = Check.Single(analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Enter, "A1", 15000) }));
        Check.Equal(JourneyStatus.Returned, returned.Status);
        Check.Equal(15000L, returned.DurationMs);
    }

    [TestCase]
    public void TrackLostMarksOpenJourneyInterrupted()
    {
        JourneyAnalyzer analyzer = new();
        analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Exit, "A1", 0) });
        JourneyRecord interrupted = Check.Single(analyzer.NotifyTrackLost(TRACK));
        Check.Equal(JourneyStatus.Interrupted, interrupted.Status);
        Check.Null(interrupted.ToAreaId);
        Check.Empty(analyzer.NotifyTrackLost(TRACK));
    }

    [TestCase]
    public void EnterWithoutExitCreatesUnknownSourceJourney()
    {
        JourneyAnalyzer analyzer = new();
        JourneyRecord record = Check.Single(analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Enter, "A2", 1000) }));
        Check.Null(record.FromAreaId);
        Check.Equal("未知", record.FromAreaName);
        Check.Equal("A2", record.ToAreaId);
        Check.Equal(JourneyStatus.Completed, record.Status);
    }

    [TestCase]
    public void MultipleCyclesCreateDistinctJourneys()
    {
        JourneyAnalyzer analyzer = new();
        List<JourneyRecord> changed = new();
        changed.AddRange(analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Exit, "A1", 0) }));
        changed.AddRange(analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Enter, "A2", 1000) }));
        changed.AddRange(analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Exit, "A2", 2000) }));
        changed.AddRange(analyzer.ApplyAreaEvents(new[] { Event(AreaEventKind.Enter, "A1", 3000) }));
        string[] ids = changed.Select(item => item.JourneyId).Distinct().ToArray();
        Check.Equal(2, ids.Length);
        Check.Equal(JourneyStatus.Completed, changed[3].Status);
    }
}

