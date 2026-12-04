using OpenCvSharp;

namespace Vision.Algorithms;

public enum Finding { Correct, RingNotDetected, HolesUnclear, DistanceOutOfRange, ImageSize }

public readonly record struct Hole(Point2f Center, Size2f Size, float Angle);

public sealed record Inspection(Finding Finding, Hole[]? Holes = null, double? Distance = null)
{
    public bool IsOk => Finding == Finding.Correct;
}

public static class CirclipInspection
{
    public const int IMAGE_WIDTH = 3072;
    public const int IMAGE_HEIGHT = 2048;
    private const int RING_THRESHOLD = 110;
    private const int MIN_RING_SPAN = 510;
    private const int MAX_RING_SPAN = 610;
    private const int MIN_RING_AREA = 35_000;
    private const int HOLE_COUNT = 2;
    private const int MIN_HOLE_RADIUS = 28;
    private const int MAX_HOLE_RADIUS = 41;
    private const int MIN_HOLE_OFFSET = 195;
    private const int MAX_HOLE_OFFSET = 260;
    private const int MIN_HOLE_SEPARATION = 70;
    private const int HOUGH_EDGE_THRESHOLD = 100;
    private const int HOUGH_VOTE_THRESHOLD = 21;
    private const int EDGE_SAMPLES = 72;
    private const int EDGE_MARGIN = 3;
    private const int EDGE_SEARCH = 9;
    private const int MIN_EDGE_CONTRAST = 22;
    private const int MAX_SURFACE_GRAY = 120;
    private const int RADIUS_TOLERANCE = 5;
    private const int MIN_CONTRAST_POINTS = 64;
    private const int MIN_FIT_POINTS = 34;
    private const int MIN_FITTED_DIAMETER = 54;
    private const double MIN_AXIS_RATIO = 0.8;
    private const int MIN_DISTANCE = 220;
    private const int MAX_DISTANCE = 260;
    private static readonly Rect RING_ROI = new(1395, 550, 750, 760);
    private static readonly Size CLOSE_KERNEL = new(7, 7);

    public static Inspection Inspect(Mat image, Rect? roi = null,
        double minimum_distance = MIN_DISTANCE, double maximum_distance = MAX_DISTANCE)
    {
        if (image.Width != IMAGE_WIDTH || image.Height != IMAGE_HEIGHT)
            return new Inspection(Finding.ImageSize);

        Rect bounds = roi ?? RING_ROI;
        using Mat region = new(image, bounds);
        using Mat gray = new();
        using Mat mask = new();
        Cv2.CvtColor(region, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.Threshold(gray, mask, RING_THRESHOLD, byte.MaxValue, ThresholdTypes.BinaryInv);
        // 连上卡簧表面的细反光断点，孔边在原灰度图上单独测量。
        using Mat kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, CLOSE_KERNEL);
        Cv2.MorphologyEx(mask, mask, MorphTypes.Close, kernel);
        Cv2.FindContours(mask, out Point[][] contours, out HierarchyIndex[] hierarchy,
            RetrievalModes.Tree, ContourApproximationModes.ApproxSimple);

        Rect? ring_bounds = FindRingBounds(contours, hierarchy);
        if (ring_bounds is null)
            return new Inspection(Finding.RingNotDetected);

        Hole[] holes = FindHoles(gray, ring_bounds.Value, bounds.Location);
        if (holes.Length != HOLE_COUNT)
            return new Inspection(Finding.HolesUnclear);

        double distance = holes[0].Center.DistanceTo(holes[1].Center);
        Finding finding = Finding.DistanceOutOfRange;
        if (IsWithinDistance(distance, minimum_distance, maximum_distance))
            finding = Finding.Correct;
        return new Inspection(finding, holes, distance);
    }

    public static bool IsWithinDistance(double distance, double minimum, double maximum)
    {
        return distance >= minimum && distance <= maximum;
    }

    private static Rect? FindRingBounds(Point[][] contours, HierarchyIndex[] hierarchy)
    {
        for (int i = 0; i < contours.Length; i++)
        {
            if (hierarchy[i].Parent >= 0)
                continue;

            Rect bounds = Cv2.BoundingRect(contours[i]);
            bool has_expected_span = bounds.Width is >= MIN_RING_SPAN and <= MAX_RING_SPAN
                && bounds.Height is >= MIN_RING_SPAN and <= MAX_RING_SPAN;
            if (has_expected_span && Cv2.ContourArea(contours[i]) >= MIN_RING_AREA)
                return bounds;
        }
        return null;
    }

    private static Hole[] FindHoles(Mat gray, Rect ring_bounds, Point origin)
    {
        using Mat smoothed = new();
        Cv2.GaussianBlur(gray, smoothed, new Size(5, 5), 0);
        CircleSegment[] candidates = Cv2.HoughCircles(smoothed, HoughModes.Gradient, 1,
            MIN_HOLE_SEPARATION, HOUGH_EDGE_THRESHOLD, HOUGH_VOTE_THRESHOLD,
            MIN_HOLE_RADIUS, MAX_HOLE_RADIUS);
        Point2f ring_center = new(ring_bounds.X + ring_bounds.Width / 2f,
            ring_bounds.Y + ring_bounds.Height / 2f);
        const int BORDER = MAX_HOLE_RADIUS + EDGE_SEARCH + EDGE_MARGIN + 1;
        Rect safe_bounds = new(BORDER, BORDER, gray.Width - 2 * BORDER, gray.Height - 2 * BORDER);
        List<Hole> holes = new();
        foreach (CircleSegment candidate in candidates)
        {
            double offset = candidate.Center.DistanceTo(ring_center);
            if (offset < MIN_HOLE_OFFSET || offset > MAX_HOLE_OFFSET)
                continue;
            if (!safe_bounds.Contains((Point)candidate.Center))
                continue;

            Hole? hole = FitHole(smoothed, candidate, origin);
            if (hole.HasValue)
                holes.Add(hole.Value);
        }
        return holes.ToArray();
    }

    private static Hole? FitHole(Mat gray, CircleSegment circle, Point origin)
    {
        List<(Point2f Point, int Radius)> samples = new();
        for (int i = 0; i < EDGE_SAMPLES; i++)
        {
            double angle = i * Math.Tau / EDGE_SAMPLES;
            Point2f direction = new((float)Math.Cos(angle), (float)Math.Sin(angle));
            int radius = FindEdgeRadius(gray, circle, direction);
            if (radius > 0)
                samples.Add((circle.Center + direction * radius, radius));
        }
        if (samples.Count < MIN_CONTRAST_POINTS)
            return null;

        // 先排除偏离典型半径的反光，再拟合真实孔边，减少霍夫圆心的偏移。
        int[] radii = samples.Select(sample => sample.Radius).Order().ToArray();
        int median_radius = radii[radii.Length / 2];
        Point2f[] points = samples.Where(sample =>
            Math.Abs(sample.Radius - median_radius) <= RADIUS_TOLERANCE)
            .Select(sample => sample.Point).ToArray();
        if (points.Length < MIN_FIT_POINTS)
            return null;

        RotatedRect ellipse = Cv2.FitEllipse(points);
        double minor = Math.Min(ellipse.Size.Width, ellipse.Size.Height);
        double major = Math.Max(ellipse.Size.Width, ellipse.Size.Height);
        if (minor < MIN_FITTED_DIAMETER || major > MAX_HOLE_RADIUS * 2
            || minor / major < MIN_AXIS_RATIO)
            return null;
        if (ellipse.Center.DistanceTo(circle.Center) > EDGE_SEARCH)
            return null;

        Point2f center = ellipse.Center + new Point2f(origin.X, origin.Y);
        return new Hole(center, ellipse.Size, ellipse.Angle);
    }

    private static int FindEdgeRadius(Mat gray, CircleSegment circle, Point2f direction)
    {
        int start = (int)Math.Round(circle.Radius) - EDGE_SEARCH;
        int end = start + EDGE_SEARCH * 2;
        int best_radius = 0;
        int best_gradient = MIN_EDGE_CONTRAST;
        for (int radius = start; radius <= end; radius++)
        {
            Point inner = (Point)(circle.Center + direction * (radius - EDGE_MARGIN));
            Point outer = (Point)(circle.Center + direction * (radius + EDGE_MARGIN));
            int outer_gray = gray.At<byte>(outer.Y, outer.X);
            // 钳孔边缘朝外应进入黑色卡簧面，排除亮金属上的假圆弧。
            if (outer_gray > MAX_SURFACE_GRAY)
                continue;

            int gradient = gray.At<byte>(inner.Y, inner.X) - outer_gray;
            if (gradient <= best_gradient)
                continue;
            best_gradient = gradient;
            best_radius = radius;
        }
        return best_radius;
    }
}
