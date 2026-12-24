using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;

namespace PersonTrack.Tests;

public sealed class AreaAnalyzerTests
{
    private static readonly TrackKey TRACK = new("C1", "S1", 1);

    private static IReadOnlyList<AreaEvent> Step(AreaAnalyzer analyzer, float x, float y, int offset_ms)
    {
        return analyzer.Update(TRACK, new PixelPoint(x, y), TestData.Start.AddMilliseconds(offset_ms), offset_ms);
    }

    [TestCase]
    public void EnterRequiresConfirmationTime()
    {
        AreaAnalyzer analyzer = new(new[] { TestData.OfficeArea() }, 300);
        Check.Empty(Step(analyzer, 200, 200, 0));
        Check.Empty(Step(analyzer, 50, 50, 100));
        Check.Empty(Step(analyzer, 50, 50, 300));
        AreaEvent enter = Check.Single(Step(analyzer, 50, 50, 400));
        Check.Equal(AreaEventKind.Enter, enter.Kind);
        Check.Equal("A1", enter.AreaId);
        Check.Equal("办公室", enter.AreaName);
        Check.Equal("C1-S1-TR00001", enter.TrajectoryId);
        Check.Equal(1, analyzer.CountCurrentTracks()["A1"]);
    }

    [TestCase]
    public void ExitRecordsDwellTime()
    {
        AreaAnalyzer analyzer = new(new[] { TestData.OfficeArea() }, 300);
        Step(analyzer, 200, 200, 0);
        Step(analyzer, 50, 50, 100);
        Check.Single(Step(analyzer, 50, 50, 400));
        Check.Empty(Step(analyzer, 200, 200, 500));
        Check.Empty(Step(analyzer, 200, 200, 700));
        AreaEvent exit = Check.Single(Step(analyzer, 200, 200, 800));
        Check.Equal(AreaEventKind.Exit, exit.Kind);
        Check.Near(400, exit.DwellMs);
        Check.Equal(0, analyzer.CountCurrentTracks()["A1"]);
    }

    [TestCase]
    public void BriefCrossingDoesNotConfirmAreaChange()
    {
        AreaAnalyzer analyzer = new(new[] { TestData.OfficeArea() }, 300);
        Step(analyzer, 200, 200, 0);
        Step(analyzer, 50, 50, 100);
        Check.Single(Step(analyzer, 50, 50, 400));
        Check.Empty(Step(analyzer, 200, 200, 500));
        Check.Empty(Step(analyzer, 50, 50, 600));
        Check.Empty(Step(analyzer, 50, 50, 900));
        Check.Equal(1, analyzer.CountCurrentTracks()["A1"]);
    }

    [TestCase]
    public void InitialInsideDoesNotEmitEnterButExitIsRecorded()
    {
        AreaAnalyzer analyzer = new(new[] { TestData.OfficeArea() }, 300);
        Check.Empty(Step(analyzer, 50, 50, 0));
        Check.Equal(1, analyzer.CountCurrentTracks()["A1"]);
        Check.Empty(Step(analyzer, 200, 200, 100));
        AreaEvent exit = Check.Single(Step(analyzer, 200, 200, 400));
        Check.Equal(AreaEventKind.Exit, exit.Kind);
        Check.Near(400, exit.DwellMs);
    }

    [TestCase]
    public void MultipleAreasAreEvaluatedIndependently()
    {
        AreaAnalyzer analyzer = new(new[] { TestData.OfficeArea(), TestData.CorridorArea() }, 0);
        Check.Empty(Step(analyzer, 50, 250, 0));
        Check.Equal(1, analyzer.CountCurrentTracks()["A2"]);
        Check.Equal(0, analyzer.CountCurrentTracks()["A1"]);
        AreaEvent leave = Check.Single(Step(analyzer, 50, 150, 100));
        Check.Equal("A2", leave.AreaId);
        Check.Equal(AreaEventKind.Exit, leave.Kind);
        Check.Empty(Step(analyzer, 50, 150, 200));
        AreaEvent enter = Check.Single(Step(analyzer, 50, 50, 300));
        Check.Equal("A1", enter.AreaId);
        Check.Equal(1, analyzer.CountCurrentTracks()["A1"]);
        Check.Equal(0, analyzer.CountCurrentTracks()["A2"]);
    }

    [TestCase]
    public void TrackLostCancelsPendingConfirmation()
    {
        AreaAnalyzer analyzer = new(new[] { TestData.OfficeArea() }, 300);
        Step(analyzer, 200, 200, 0);
        Step(analyzer, 50, 50, 100);
        Check.Single(Step(analyzer, 50, 50, 400));
        Step(analyzer, 200, 200, 500);
        analyzer.NotifyTrackLost(TRACK);
        Check.Empty(Step(analyzer, 200, 200, 600));
        Check.Equal(1, analyzer.CountCurrentTracks()["A1"]);
        Check.Single(Step(analyzer, 200, 200, 900));
        Check.Equal(0, analyzer.CountCurrentTracks()["A1"]);
    }

    [TestCase]
    public void DisabledAreaIsIgnored()
    {
        AreaConfig area = TestData.OfficeArea();
        area.IsEnabled = false;
        AreaAnalyzer analyzer = new(new[] { area }, 0);
        Check.Empty(Step(analyzer, 50, 50, 0));
        Check.Empty(Step(analyzer, 50, 50, 100));
        Check.Equal(0, analyzer.CountCurrentTracks().Count);
    }
}

