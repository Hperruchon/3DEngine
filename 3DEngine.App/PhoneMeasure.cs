using System.Globalization;

namespace ThreeDEngine.Desktop;

// Phase R35 (TASK-0505, register entries R-0059 and R-0061): the values that the phone writes to its log. At each time in the
// foreground the host writes the size that its window gives and the scale of the display. With the extra "measure" the host
// also draws a box and a cylinder with the box selected, writes the time of its frames, imports a large mesh, and writes the
// time of its frames again; SessionBodies writes the time of the upload of the large mesh and of the search of its edges.
// The lines start with "3DEngine:", so that the test sheet of the phone reads them from the log.
internal sealed class PhoneMeasure
{
    // The count of the frames of one line of frame times: about 5 seconds at 60 frames a second.
    public const int Frames = 300;

    // The divisions of each edge of the octahedron of the large mesh: 8 × 193 × 193 = 297,992 triangles, the largest such
    // octahedron below the limit of an STL file of the engine (StlReader.MaximumTriangles).
    public const int Divisions = 193;

    // The size of a step of the lattice of the octahedron, in millimetres. A power of two keeps each coordinate exact.
    public const float Step = 0.25f;

    public const string LargeMeshName = "measure-octahedron.stl";

    // The most frames that the run waits for the edge lines of the large mesh: about 50 seconds at 60 frames a second.
    public const int MostFramesForLines = 3000;

    private readonly Func<Task<Guid?>> _drawSmall;
    private readonly Action<Guid> _select;
    private readonly Func<Task<Guid>> _importLarge;
    private readonly Func<Guid, bool> _hasLines;
    private readonly Action<string> _log;
    private readonly List<double> _render = new(Frames);
    private readonly List<double> _interval = new(Frames);
    private Task<Guid?>? _small;
    private Task<Guid>? _large;
    private int _waited;

    // drawSmall posts the box and the cylinder and gives the box; select selects a body in the window; importLarge imports the
    // large mesh and gives its body; hasLines tells if the mesh of a body draws its edge lines; log writes one line.
    // TASK-0505, the first run on the S23 Ultra (2026-12-03): the frames of the large mesh started at its import, and the search
    // of its edges took 966 ms, so most of the 300 frames drew it with no lines. The frames now start when its lines are up.
    public PhoneMeasure(Func<Task<Guid?>> drawSmall, Action<Guid> select, Func<Task<Guid>> importLarge, Func<Guid, bool> hasLines, Action<string> log)
    {
        _drawSmall = drawSmall;
        _select = select;
        _importLarge = importLarge;
        _hasLines = hasLines;
        _log = log;
    }

    public MeasureStage Stage { get; private set; } = MeasureStage.Start;

    // The line of the size of the window, in the units of SDL_GetWindowSize and in pixels, with the scale of the display
    // (SDL_GetWindowDisplayScale) and the density of the pixels (SDL_GetWindowPixelDensity).
    public static string WindowLine(int width, int height, int pixelWidth, int pixelHeight, float displayScale, float pixelDensity)
        => string.Create(CultureInfo.InvariantCulture,
            $"3DEngine: the window is {width} by {height} in the units of SDL_GetWindowSize and {pixelWidth} by {pixelHeight} pixels; the scale of the display is {displayScale:0.###} and the density of the pixels is {pixelDensity:0.###}.");

    // ADR-0221 item 1 (phase R47, TASK-0531): the scale of the user interface of a window of a phone. When SDL gives the size in
    // pixels (R-0059: the S23 Ultra gives 1440 by 3088 at a scale of the display of 3.75), the scale is the scale of the
    // display, so a unit is a point of Android (dp). When SDL gives points already, or the scale is not a number above 1, the
    // scale is 1.
    public static float UiScale(int width, int height, int pixelWidth, int pixelHeight, float displayScale)
        => width > 0 && height > 0 && width == pixelWidth && height == pixelHeight && float.IsFinite(displayScale) && displayScale > 1f
            ? displayScale
            : 1f;

    // The value at the rank of the fraction in the sorted values (the method of the nearest rank).
    public static double Rank(IReadOnlyList<double> sorted, double fraction)
    {
        ArgumentNullException.ThrowIfNull(sorted);
        if (sorted.Count == 0)
            throw new ArgumentException("The list has no value.", nameof(sorted));
        var rank = (int)Math.Ceiling(fraction * sorted.Count);
        return sorted[Math.Clamp(rank, 1, sorted.Count) - 1];
    }

    // The line of the frame times: the time in Render and the time from the start of one frame to the next, each as the
    // median and the 95th percentile, in milliseconds.
    public static string FramesLine(string what, IReadOnlyList<double> render, IReadOnlyList<double> interval)
    {
        ArgumentNullException.ThrowIfNull(render);
        ArgumentNullException.ThrowIfNull(interval);
        var r = render.Order().ToList();
        var i = interval.Order().ToList();
        return string.Create(CultureInfo.InvariantCulture,
            $"3DEngine: measure {r.Count} frames {what}: render median {Rank(r, 0.5):0.0} ms, 95th percentile {Rank(r, 0.95):0.0} ms; frame interval median {Rank(i, 0.5):0.0} ms, 95th percentile {Rank(i, 0.95):0.0} ms.");
    }

    // The binary STL file of an octahedron whose faces are divided into a lattice: each corner is (a, b, c) × Step with whole
    // numbers and |a| + |b| + |c| = divisions, so two faces give the same coordinates at a shared vertex. Each face has
    // divisions² triangles, turned so that each normal points out. Only + − × ÷ (determinism rule 1).
    public static byte[] Octahedron(int divisions, float step)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(divisions, 1);
        var triangles = 8 * divisions * divisions;
        var bytes = new byte[84 + (50 * triangles)];
        BitConverter.TryWriteBytes(bytes.AsSpan(80), (uint)triangles);
        var at = 84;
        foreach (var sx in new[] { 1, -1 })
            foreach (var sy in new[] { 1, -1 })
                foreach (var sz in new[] { 1, -1 })
                {
                    // An odd count of negative signs turns the face, so its order of corners changes.
                    var turned = sx * sy * sz < 0;
                    (float X, float Y, float Z) Corner(int i, int j) => (sx * i * step, sy * j * step, sz * (divisions - i - j) * step);
                    for (var i = 0; i < divisions; i++)
                        for (var j = 0; j < divisions - i; j++)
                        {
                            Write(Corner(i, j), Corner(i + 1, j), Corner(i, j + 1));
                            if (j < divisions - i - 1)
                                Write(Corner(i + 1, j), Corner(i + 1, j + 1), Corner(i, j + 1));
                        }

                    void Write((float X, float Y, float Z) a, (float X, float Y, float Z) b, (float X, float Y, float Z) c)
                    {
                        if (turned)
                            (b, c) = (c, b);
                        at += 12;
                        foreach (var p in new[] { a, b, c })
                        {
                            BitConverter.TryWriteBytes(bytes.AsSpan(at), p.X);
                            BitConverter.TryWriteBytes(bytes.AsSpan(at + 4), p.Y);
                            BitConverter.TryWriteBytes(bytes.AsSpan(at + 8), p.Z);
                            at += 12;
                        }

                        at += 2;
                    }
                }

        return bytes;
    }

    // One drawn frame of the measure run: the time in Render and the time since the start of the frame before, in
    // milliseconds. A fault of a stage writes its line and ends the run.
    public void AfterFrame(double renderMilliseconds, double intervalMilliseconds)
    {
        switch (Stage)
        {
            case MeasureStage.Start:
                _log("3DEngine: measure starts: a box of 10 by 10 by 2 and a cylinder of radius 2 and height 8, the box selected.");
                _small = _drawSmall();
                Stage = MeasureStage.DrawSmall;
                break;
            case MeasureStage.DrawSmall when _small!.IsCompleted:
                if (_small.Status != TaskStatus.RanToCompletion || _small.Result is not { } box)
                {
                    End($"the box and the cylinder were not drawn: {(_small.Status == TaskStatus.RanToCompletion ? "the engine refused a command" : Fault(_small))}");
                    break;
                }

                _select(box);
                Stage = MeasureStage.FramesSmall;
                break;
            case MeasureStage.FramesSmall:
                if (Add(renderMilliseconds, intervalMilliseconds))
                {
                    _log(FramesLine("with edge lines, a box and a cylinder, the box selected", _render, _interval));
                    Clear();
                    _log(string.Create(CultureInfo.InvariantCulture,
                        $"3DEngine: measure imports an octahedron of {8 * Divisions * Divisions} triangles."));
                    _large = _importLarge();
                    Stage = MeasureStage.ImportLarge;
                }

                break;
            case MeasureStage.ImportLarge when _large!.IsCompleted:
                if (_large.Status != TaskStatus.RanToCompletion)
                {
                    End($"the import of the octahedron failed: {Fault(_large)}");
                    break;
                }

                Stage = MeasureStage.WaitLines;
                break;
            case MeasureStage.WaitLines:
                if (_hasLines(_large!.Result))
                    Stage = MeasureStage.FramesLarge;
                else if (++_waited >= MostFramesForLines)
                    End(string.Create(CultureInfo.InvariantCulture, $"the octahedron has no edge lines after {MostFramesForLines} frames"));
                break;
            case MeasureStage.FramesLarge:
                if (Add(renderMilliseconds, intervalMilliseconds))
                {
                    _log(FramesLine("with edge lines, the box, the cylinder and the octahedron", _render, _interval));
                    End(null);
                }

                break;
        }
    }

    private bool Add(double render, double interval)
    {
        _render.Add(render);
        _interval.Add(interval);
        return _render.Count >= Frames;
    }

    private void Clear()
    {
        _render.Clear();
        _interval.Clear();
    }

    private void End(string? fault)
    {
        _log(fault is null ? "3DEngine: measure ends." : $"3DEngine: measure ends: {fault}.");
        Stage = MeasureStage.Done;
    }

    private static string Fault(Task task)
        => task.Exception?.InnerException is { } inner ? $"{inner.GetType().Name}: {inner.Message}" : task.Status.ToString();
}

// The stages of the measure run, in their order.
internal enum MeasureStage
{
    Start,
    DrawSmall,
    FramesSmall,
    ImportLarge,
    WaitLines,
    FramesLarge,
    Done,
}
