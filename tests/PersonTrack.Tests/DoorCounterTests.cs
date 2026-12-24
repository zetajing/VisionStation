using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;

namespace PersonTrack.Tests;

public sealed class DoorCounterTests
{
    private static readonly TrackKey TRACK = new("C1", "S1", 1);

    private static DoorConfig SingleLine(bool reversed = false)
    {
        return new DoorConfig
        {
            DoorId = "D-SINGLE",
            CameraId = "C1",
            DoorName = "单线门口",
            CountMode = CountMode.SingleLine,
            InnerLine = new List<PixelPoint> { new(0, 0), new(100, 0) },
            IsDirectionReversed = reversed
        };
    }

    private static DoorConfig DoubleLine(bool reversed = false)
    {
        return new DoorConfig
        {
            DoorId = "D-DOUBLE",
            CameraId = "C1",
            DoorName = "双线门口",
            CountMode = CountMode.DoubleLine,
            InnerLine = new List<PixelPoint> { new(0, 100), new(100, 100) },
            OuterLine = new List<PixelPoint> { new(0, 200), new(100, 200) },
            IsDirectionReversed = reversed
        };
    }

    private static DoorCounterResult Step(DoorCounter counter, float x, float y, int offset_ms)
    {
        return counter.Update(TRACK, new PixelPoint(x, y), TestData.Start.AddMilliseconds(offset_ms), offset_ms);
    }

    private static void AssertDirections(IEnumerable<DoorEvent> events, params DoorDirection[] expected)
    {
        Check.Equal(string.Join(",", expected), string.Join(",", events.Select(item => item.Direction)));
    }

    [TestCase]
    public void SingleLineCountsEnterThenExitAfterBoundaryReset()
    {
        DoorCounter counter = new(SingleLine());
        Check.Empty(Step(counter, 50, 50, 0).Events);
        DoorCounterResult enter = Step(counter, 50, -20, 200);
        AssertDirections(enter.Events, DoorDirection.Enter);
        DoorEvent first = enter.Events[0];
        Check.Equal("D-SINGLE", first.DoorId);
        Check.Equal(1, first.TrackId);
        Check.Equal("C1-S1-TR00001", first.TrajectoryId);
        Check.Equal(1, first.ConfigVersion);
        Check.True(first.IsConfirmed);
        Check.Near(0, first.CrossingY);

        Check.Empty(Step(counter, 50, -50, 300).Events);
        AssertDirections(Step(counter, 50, 20, 400).Events, DoorDirection.Exit);
    }

    [TestCase]
    public void SingleLineIgnoresJitterInsideDebounceBand()
    {
        DoorCounter counter = new(SingleLine());
        Step(counter, 50, 50, 0);
        for (int index = 0; index < 10; index++)
        {
            float y = index % 2 == 0 ? 5 : -5;
            Check.Empty(Step(counter, 50, y, 100 + index * 50).Events);
        }
        Check.Equal(DoorCrossingState.Idle, counter.GetSnapshot(TRACK)!.State);
    }

    [TestCase]
    public void SingleLineDoesNotCountWhenPassingOutsideLineEnd()
    {
        DoorCounter counter = new(SingleLine());
        Step(counter, 150, 50, 0);
        Check.Empty(Step(counter, 150, -50, 100).Events);
        Check.Equal(DoorCrossingState.Idle, counter.GetSnapshot(TRACK)!.State);
    }

    [TestCase]
    public void SingleLineCountsCrossingAfterWalkingParallelToLine()
    {
        // 回归：先沿平行方向走远，再穿线时不能用很久以前的锚点求交，否则交点会落到线段外。
        DoorCounter counter = new(SingleLine());
        Step(counter, 300, 50, 0);
        Step(counter, 50, 50, 100);
        Check.Empty(Step(counter, 50, 20, 200).Events);
        AssertDirections(Step(counter, 50, -20, 300).Events, DoorDirection.Enter);
    }

    [TestCase]
    public void SingleLineReversedDirectionSwapsEnterAndExit()
    {
        DoorCounter normal = new(SingleLine());
        Step(normal, 50, -50, 0);
        AssertDirections(Step(normal, 50, 50, 100).Events, DoorDirection.Exit);

        DoorCounter reversed = new(SingleLine(reversed: true));
        Step(reversed, 50, -50, 0);
        AssertDirections(Step(reversed, 50, 50, 100).Events, DoorDirection.Enter);
    }

    [TestCase]
    public void SingleLineInitialPositionInsideDoesNotCreateFalseEnter()
    {
        DoorCounter counter = new(SingleLine());
        Check.Empty(Step(counter, 50, -50, 0).Events);
        Check.Empty(Step(counter, 50, -80, 100).Events);
        Check.Equal(DoorCrossingState.Idle, counter.GetSnapshot(TRACK)!.State);
    }

    [TestCase]
    public void DoubleLineEnterRequiresOuterThenInner()
    {
        DoorCounter counter = new(DoubleLine());
        Step(counter, 50, 300, 0);
        Check.Empty(Step(counter, 50, 150, 100).Events);
        Check.Equal(DoorCrossingState.CrossedOuterLine, counter.GetSnapshot(TRACK)!.State);
        Check.True(counter.GetSnapshot(TRACK)!.HasCrossedOuterLine);
        Check.False(counter.GetSnapshot(TRACK)!.HasCrossedInnerLine);

        DoorCounterResult enter = Step(counter, 50, 50, 200);
        AssertDirections(enter.Events, DoorDirection.Enter);
        Check.Equal(DoorCrossingState.Idle, counter.GetSnapshot(TRACK)!.State);
    }

    [TestCase]
    public void DoubleLineExitRequiresInnerThenOuter()
    {
        DoorCounter counter = new(DoubleLine());
        Step(counter, 50, 50, 0);
        Check.Empty(Step(counter, 50, 110, 100).Events);
        Check.Equal(DoorCrossingState.CrossedInnerLine, counter.GetSnapshot(TRACK)!.State);
        Check.True(counter.GetSnapshot(TRACK)!.HasCrossedInnerLine);
        Check.False(counter.GetSnapshot(TRACK)!.HasCrossedOuterLine);

        AssertDirections(Step(counter, 50, 300, 200).Events, DoorDirection.Exit);
    }

    [TestCase]
    public void DoubleLineReturnBeforeSecondLineDoesNotCount()
    {
        DoorCounter counter = new(DoubleLine());
        Step(counter, 50, 300, 0);
        Check.Empty(Step(counter, 50, 150, 100).Events);
        Check.Empty(Step(counter, 50, 300, 200).Events);
        Check.Equal(DoorCrossingState.Idle, counter.GetSnapshot(TRACK)!.State);

        Step(counter, 50, 50, 300);
        Check.Empty(Step(counter, 50, 110, 400).Events);
        Check.Empty(Step(counter, 50, 50, 500).Events);
        Check.Equal(DoorCrossingState.Idle, counter.GetSnapshot(TRACK)!.State);
    }

    [TestCase]
    public void DoubleLineSameFrameCrossingCountsOnceInCorrectOrder()
    {
        DoorCounter exit_counter = new(DoubleLine());
        Step(exit_counter, 50, 50, 0);
        AssertDirections(Step(exit_counter, 50, 300, 100).Events, DoorDirection.Exit);

        DoorCounter enter_counter = new(DoubleLine());
        Step(enter_counter, 50, 300, 0);
        AssertDirections(Step(enter_counter, 50, 50, 100).Events, DoorDirection.Enter);
    }

    [TestCase]
    public void DoubleLineTimeoutCreatesReviewAndDoesNotCount()
    {
        DoorCounter counter = new(DoubleLine());
        Step(counter, 50, 50, 0);
        Step(counter, 50, 110, 100);
        DoorCounterResult timed_out = Step(counter, 50, 110, 6000);
        Check.Empty(timed_out.Events);
        DoorReviewRecord review = Check.Single(timed_out.Reviews);
        Check.Equal(DoorCrossingState.CrossedInnerLine, review.State);
        Check.True(review.Reason.Contains("超时"));
        Check.Equal(DoorCrossingState.Uncertain, counter.GetSnapshot(TRACK)!.State);

        Check.Empty(Step(counter, 50, 300, 6100).Events);
        Check.Equal(DoorCrossingState.Idle, counter.GetSnapshot(TRACK)!.State);
    }

    [TestCase]
    public void DoubleLineTrackLostCreatesReviewAndRecoversAfterBoundaryReset()
    {
        DoorCounter counter = new(DoubleLine());
        Step(counter, 50, 50, 0);
        Step(counter, 50, 110, 100);
        DoorCounterResult lost = counter.NotifyTrackLost(TRACK, TestData.Start.AddMilliseconds(1100), 1100);
        Check.Empty(lost.Events);
        Check.Equal(1, lost.Reviews.Count);
        Check.Equal(DoorCrossingState.Uncertain, counter.GetSnapshot(TRACK)!.State);

        Check.Empty(Step(counter, 50, 300, 1200).Events);
        Check.Equal(DoorCrossingState.Idle, counter.GetSnapshot(TRACK)!.State);
        Step(counter, 50, 150, 1300);
        AssertDirections(Step(counter, 50, 50, 1400).Events, DoorDirection.Enter);
    }

    [TestCase]
    public void DoubleLineReversedDirectionSwapsEnterAndExit()
    {
        DoorCounter counter = new(DoubleLine(reversed: true));
        Step(counter, 50, 300, 0);
        Step(counter, 50, 150, 100);
        AssertDirections(Step(counter, 50, 50, 200).Events, DoorDirection.Exit);
    }

    [TestCase]
    public void TwoTracksKeepIndependentStateMachines()
    {
        DoorCounter counter = new(DoubleLine());
        TrackKey second = new("C1", "S1", 2);
        counter.Update(TRACK, new PixelPoint(50, 50), TestData.Start, 0);
        counter.Update(second, new PixelPoint(50, 300), TestData.Start, 0);
        counter.Update(TRACK, new PixelPoint(50, 110), TestData.Start.AddMilliseconds(100), 100);
        counter.Update(second, new PixelPoint(50, 150), TestData.Start.AddMilliseconds(100), 100);

        Check.Equal(DoorCrossingState.CrossedInnerLine, counter.GetSnapshot(TRACK)!.State);
        Check.Equal(DoorCrossingState.CrossedOuterLine, counter.GetSnapshot(second)!.State);

        DoorCounterResult first_result = counter.Update(TRACK, new PixelPoint(50, 300), TestData.Start.AddMilliseconds(200), 200);
        DoorCounterResult second_result = counter.Update(second, new PixelPoint(50, 50), TestData.Start.AddMilliseconds(200), 200);
        AssertDirections(first_result.Events, DoorDirection.Exit);
        AssertDirections(second_result.Events, DoorDirection.Enter);
        Check.Equal(1, first_result.Events[0].TrackId);
        Check.Equal(2, second_result.Events[0].TrackId);
    }

    [TestCase]
    public void SameEventIdIsStableForDuplicateAnalysis()
    {
        DoorCounter first = new(DoubleLine());
        Step(first, 50, 50, 0);
        string first_id = Check.Single(Step(first, 50, 300, 100).Events).EventId;

        DoorCounter second = new(DoubleLine());
        Step(second, 50, 50, 0);
        string second_id = Check.Single(Step(second, 50, 300, 100).Events).EventId;
        Check.Equal(first_id, second_id);
    }

    [TestCase]
    public void InvalidDoorConfigurationIsRejected()
    {
        DoorConfig crossing_lines = DoubleLine();
        crossing_lines.OuterLine = new List<PixelPoint> { new(0, 50), new(100, 150) };
        Check.Throws<ArgumentException>(() => crossing_lines.Validate());

        DoorConfig missing_outer = DoubleLine();
        missing_outer.OuterLine = new List<PixelPoint>();
        Check.Throws<ArgumentException>(() => missing_outer.Validate());
    }
}

