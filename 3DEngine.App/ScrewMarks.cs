using System.Numerics;
using Engine.Contracts.Fasteners;
using Engine.Core;
using Engine.Core.Queries;
using ThreeDEngine.Core.Models;

namespace ThreeDEngine.Desktop;

// ADR-0257 (row R51, TASK-0573, Q5 A of 2026-12-18): the window draws each screw of GetScrews as lines over the view, with no body
// (Q5 A). The shank is a cylinder of the nominal diameter from its start to the tip, and the head is a cylinder of dk
// and k above the seat, or a cone from dk at the seat to d at k under it for ISO 10642. Each cylinder is two circles and four
// lines along its axis. The lines are presentation (ADR-0007): they read the query and send nothing.
internal static class ScrewMarks
{
    // The number of straight parts of a circle.
    public const int Sides = 24;

    // The lines of each screw with a place, in pixels of the window. A screw with a fault has no lines.
    public static IReadOnlyList<(Vector2 A, Vector2 B)> Layout(Camera camera, double width, double height, ScrewsInfo? screws)
    {
        ArgumentNullException.ThrowIfNull(camera);
        var lines = new List<(Vector2, Vector2)>();
        if (screws is null)
            return lines;
        foreach (var screw in screws.Screws)
        {
            if (screw.Frame is not { } f)
                continue;
            (double X, double Y, double Z) At(double t, double r, double angle)
            {
                // A point of the circle of the radius r at the distance t along the axis. The angles of a drawing need no replay,
                // so the window may use the sine and the cosine (CLAUDE.md, determinism rules cover the log only).
                var (c, s) = (r * Math.Cos(angle), r * Math.Sin(angle));
                return (f.Origin.X + (t * f.Normal.X) + (c * f.U.X) + (s * f.V.X),
                        f.Origin.Y + (t * f.Normal.Y) + (c * f.U.Y) + (s * f.V.Y),
                        f.Origin.Z + (t * f.Normal.Z) + (c * f.U.Z) + (s * f.V.Z));
            }

            void Add((double X, double Y, double Z) a, (double X, double Y, double Z) b)
            {
                if (SketchOverlay.Segment(camera, width, height, a, b) is { } segment)
                    lines.Add(segment);
            }

            void Part(double from, double rFrom, double to, double rTo)
            {
                for (var i = 0; i < Sides; i++)
                {
                    var (a, b) = (2 * Math.PI * i / Sides, 2 * Math.PI * (i + 1) / Sides);
                    Add(At(from, rFrom, a), At(from, rFrom, b));
                    Add(At(to, rTo, a), At(to, rTo, b));
                }

                for (var i = 0; i < 4; i++)
                    Add(At(from, rFrom, Math.PI * i / 2), At(to, rTo, Math.PI * i / 2));
            }

            var (d, k, dk) = (screw.Diameter, screw.HeadHeight, screw.HeadDiameter);
            if (screw.Head == ScrewRecord.Countersunk)
            {
                Part(0, dk / 2, k, d / 2);
                Part(k, d / 2, screw.Length, d / 2);
            }
            else
            {
                Part(-k, dk / 2, 0, dk / 2);
                Part(0, d / 2, screw.Length, d / 2);
            }
        }

        return lines;
    }

    // The screws of the session, off the frame thread.
    public static async Task<ScrewsInfo?> Read(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return (await session.Query<ScrewsInfo>(new GetScrewsQuery()).ConfigureAwait(false)).Result;
    }
}

// ADR-0257 item 3: the screws of the last read, one read for each key, and the last result while a new read runs.
internal sealed class ScrewsCache
{
    private string? _asked;
    private Task<ScrewsInfo?>? _reading;
    private ScrewsInfo? _last;

    // The number of reads that started, for a test.
    public int Computed { get; private set; }

    public ScrewsInfo? Read(string key, Func<Task<ScrewsInfo?>> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        if (_reading is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully)
                _last = done.Result;
            _ = done.Exception;
            _reading = null;
        }

        if (_asked != key && _reading is null)
        {
            _asked = key;
            _reading = read();
            Computed++;
        }

        return _last;
    }
}
