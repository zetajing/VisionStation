using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using PersonTrack.Core.Models;
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Pages;

/// <summary>仅用于界面演示的合成场景和人员轨迹，不写入数据库，也不冒充真实监控画面。</summary>
internal static class DemoScene
{
    public static List<AreaConfig> CreateAreas()
    {
        return new List<AreaConfig>
        {
            new()
            {
                AreaId = "DEMO-OFFICE", CameraId = "DEMO", AreaName = "办公室",
                Polygon = new List<PixelPoint> { new(100, 90), new(520, 90), new(520, 400), new(100, 400) }
            },
            new()
            {
                AreaId = "DEMO-CORRIDOR", CameraId = "DEMO", AreaName = "走廊",
                Polygon = new List<PixelPoint> { new(100, 430), new(1180, 430), new(1180, 650), new(100, 650) }
            },
            new()
            {
                AreaId = "DEMO-WAREHOUSE", CameraId = "DEMO", AreaName = "仓库",
                Polygon = new List<PixelPoint> { new(700, 90), new(1180, 90), new(1180, 400), new(700, 400) }
            }
        };
    }

    public static List<DoorConfig> CreateDoors()
    {
        return new List<DoorConfig>
        {
            new()
            {
                DoorId = "DEMO-DOOR-OFFICE", CameraId = "DEMO", DoorName = "办公室门口",
                CountMode = CountMode.SingleLine,
                InnerLine = new List<PixelPoint> { new(160, 400), new(460, 400) }
            },
            new()
            {
                DoorId = "DEMO-DOOR-WAREHOUSE", CameraId = "DEMO", DoorName = "仓库门口",
                CountMode = CountMode.SingleLine,
                InnerLine = new List<PixelPoint> { new(760, 400), new(1120, 400) }
            }
        };
    }

    public static List<CanvasShape> CreateShapes(IReadOnlyList<AreaConfig> areas, IReadOnlyList<DoorConfig> doors)
    {
        List<CanvasShape> shapes = new();
        foreach (AreaConfig area in areas)
        {
            shapes.Add(new CanvasShape
            {
                Id = area.AreaId, Kind = CanvasShapeKind.Area, Points = area.Polygon.ToList(),
                Name = area.AreaName, Color = Color.FromArgb(46, 134, 193)
            });
        }
        foreach (DoorConfig door in doors)
        {
            shapes.Add(new CanvasShape
            {
                Id = door.DoorId, Kind = CanvasShapeKind.SingleLine, Points = door.InnerLine.ToList(),
                Name = door.DoorName, Color = Color.FromArgb(230, 126, 34)
            });
        }
        return shapes;
    }

    public static Bitmap CreateScene(int width, int height)
    {
        Bitmap bitmap = new(width, height, PixelFormat.Format24bppRgb);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.FromArgb(236, 240, 244));
        using Font title_font = new("Microsoft YaHei UI", 15f, FontStyle.Bold);
        using Font area_font = new("Microsoft YaHei UI", 14f, FontStyle.Bold);
        using SolidBrush text_brush = new(Color.FromArgb(46, 64, 82));
        FillArea(graphics, new Rectangle(100, 90, 420, 310), "办公室", Color.FromArgb(205, 228, 246), area_font, text_brush);
        FillArea(graphics, new Rectangle(100, 430, 1080, 220), "走廊", Color.FromArgb(224, 238, 226), area_font, text_brush);
        FillArea(graphics, new Rectangle(700, 90, 480, 310), "仓库", Color.FromArgb(246, 236, 210), area_font, text_brush);
        graphics.DrawString("演示场景（合成画面，非真实监控）", title_font, text_brush, 20, 16);
        return bitmap;
    }

    private static void FillArea(Graphics graphics, Rectangle rectangle, string name, Color color,
        Font font, Brush text_brush)
    {
        using SolidBrush fill = new(color);
        graphics.FillRectangle(fill, rectangle);
        using Pen outline = new(Color.FromArgb(140, 160, 180), 2f);
        graphics.DrawRectangle(outline, rectangle);
        graphics.DrawString(name, font, text_brush, rectangle.X + 16, rectangle.Y + 12);
    }

    public static List<(int OffsetMs, PersonResult[] People)> CreateFrames()
    {
        (int Time, float X, float Y)[] first =
        {
            (0, 300, 600), (200, 300, 520), (400, 300, 440), (600, 300, 380), (800, 300, 300),
            (1000, 300, 200), (1200, 300, 140), (1400, 300, 200), (1600, 300, 300), (1800, 300, 380),
            (2000, 300, 440), (2200, 300, 520), (2400, 300, 600), (2600, 450, 600), (2800, 600, 600),
            (3000, 760, 600), (3200, 860, 600), (3400, 860, 520), (3600, 860, 440), (3800, 860, 380),
            (4000, 860, 300), (4200, 860, 200), (4400, 860, 140)
        };
        (int Time, float X, float Y)[] second =
        {
            (0, 200, 200), (200, 200, 280), (400, 200, 360), (600, 200, 420), (800, 200, 500),
            (1000, 200, 560), (1200, 350, 600), (1400, 550, 600), (1600, 700, 600), (1800, 830, 600),
            (2000, 860, 520), (2200, 860, 440), (2400, 860, 380), (2600, 860, 300), (2800, 860, 220)
        };

        List<(int OffsetMs, PersonResult[] People)> frames = new();
        for (int offset = 0; offset <= 4400; offset += 200)
        {
            List<PersonResult> people = new();
            people.Add(MakePerson(1, PositionAt(first, offset)));
            people.Add(MakePerson(2, PositionAt(second, offset)));
            frames.Add((offset, people.ToArray()));
        }
        return frames;
    }

    private static PixelPoint PositionAt((int Time, float X, float Y)[] path, int offset)
    {
        foreach ((int time, float x, float y) in path)
        {
            if (time == offset) return new PixelPoint(x, y);
        }
        return new PixelPoint(path[^1].X, path[^1].Y);
    }

    private static PersonResult MakePerson(int track_id, PixelPoint foot)
    {
        return new PersonResult
        {
            TrackId = track_id, Confidence = 0.9f,
            BoundingBox = new BoundingBox(foot.X - 23, foot.Y - 120, 46, 120)
        };
    }
}

