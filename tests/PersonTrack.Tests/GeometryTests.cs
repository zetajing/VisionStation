using PersonTrack.Core.Geometry;
using PersonTrack.Core.Models;

namespace PersonTrack.Tests;

public sealed class GeometryTests
{
    [TestCase]
    public void SignedDistanceReportsSideAndPixelDistance()
    {
        PixelPoint start = new(0, 0);
        PixelPoint end = new(100, 0);
        Check.Equal(25f, GeometryHelper.SignedDistance(start, end, new PixelPoint(50, 25)));
        Check.Equal(-25f, GeometryHelper.SignedDistance(start, end, new PixelPoint(50, -25)));
        Check.Equal(0f, GeometryHelper.SignedDistance(start, end, new PixelPoint(50, 0)));
    }

    [TestCase]
    public void SegmentIntersectionReturnsParametersForOrdering()
    {
        bool is_crossing = GeometryHelper.TryIntersectSegments(new PixelPoint(0, 100), new PixelPoint(100, 100),
            new PixelPoint(50, 50), new PixelPoint(50, 250), out PixelPoint point, out float line_parameter, out float motion_parameter);
        Check.True(is_crossing);
        Check.Near(50, point.X);
        Check.Near(100, point.Y);
        Check.Near(0.5, line_parameter);
        Check.Near(0.25, motion_parameter);
    }

    [TestCase]
    public void SegmentIntersectionRejectsCrossingBeyondLineEndpoint()
    {
        bool is_crossing = GeometryHelper.TryIntersectSegments(new PixelPoint(0, 0), new PixelPoint(100, 0),
            new PixelPoint(150, -50), new PixelPoint(150, 50), out _, out _, out _);
        Check.False(is_crossing);
    }

    [TestCase]
    public void PointInPolygonHandlesInsideOutsideAndBoundary()
    {
        List<PixelPoint> square = new() { new(0, 0), new(100, 0), new(100, 100), new(0, 100) };
        Check.True(GeometryHelper.IsPointInPolygon(square, new PixelPoint(50, 50)));
        Check.False(GeometryHelper.IsPointInPolygon(square, new PixelPoint(150, 50)));
        Check.True(GeometryHelper.IsPointInPolygon(square, new PixelPoint(0, 50)));
        Check.True(GeometryHelper.IsPointInPolygon(square, new PixelPoint(100, 100)));
        Check.Near(10000, GeometryHelper.PolygonArea(square));
    }

    [TestCase]
    public void ConvexAndConcavePolygonsAreSupported()
    {
        List<PixelPoint> concave = new() { new(0, 0), new(100, 0), new(100, 100), new(50, 40), new(0, 100) };
        Check.True(GeometryHelper.IsPointInPolygon(concave, new PixelPoint(50, 20)));
        Check.False(GeometryHelper.IsPointInPolygon(concave, new PixelPoint(50, 80)));
    }

    [TestCase]
    public void DistanceToSegmentClampsToEndpoint()
    {
        Check.Near(10, GeometryHelper.DistanceToSegment(new PixelPoint(0, 0), new PixelPoint(100, 0), new PixelPoint(110, 0)));
        Check.Near(5, GeometryHelper.DistanceToSegment(new PixelPoint(0, 0), new PixelPoint(100, 0), new PixelPoint(50, 5)));
    }

    [TestCase]
    public void DegenerateLineIsRejected()
    {
        Check.Throws<ArgumentException>(() => GeometryHelper.SignedDistance(new PixelPoint(5, 5), new PixelPoint(5, 5), new PixelPoint(0, 0)));
    }
}

