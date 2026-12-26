using System.Globalization;
using System.Numerics;
using Design.Contracts.Sketch;
using Design.Core.Queries;
using Client.Core.Measuring;
using Client.Core.Models;
using Client.App.Ui;

namespace Client.App;

// ADR-0082 (the redesign, slice c, TASK-0254): the values of the selected extrude that a command changes, each on the edge
// of the body that it measures, in pixels of the window. The values are presentation (ADR-0007): they read the entry of
// GetFaces and the sketch of the extrude, and send nothing.
internal static class EdgeValues
{
    // A value on an edge. Constraint is null for the distance of the extrude; Sketch is the sketch of the constraint.
    // ADR-0084 item 2 (TASK-0267): Label names the value in its row: "Distance", "Length" or "Radius".
    // ADR-0115 item 2 (phase R18c, TASK-0340): Line is the measured edge on the screen and the side of its dimension line, or
    // null for a value with no edge.
    // ADR-0148 item 1 (phase R22b, TASK-0383): InView is false for a value whose length the flat view does not show true; it
    // keeps its row and has no chip. Reference is true for the reference of a chain, which has a chip and no row and no pad.
    public sealed record Value(string Key, string Text, Vector2 At, double Number, Guid Body, Guid? Sketch, Guid? Constraint, string Label = "Value", Measure? Line = null, string? Name = null,
        bool InView = true, bool Reference = false, bool Free = false, (DatumPoint A, DatumPoint B)? Model = null,
        Vector4? Around = null);

    // Row B2.12: Around is the rectangle of the part on the screen, that no label covers while another place is free.

    // ADR-0176 item 1 (phase R30e, TASK-0421): Model is the two ends of the measured edge in the design, for "Put on sheet": the
    // middle of the curve two times for a radius, and null for a value with no edge of a body.

    // ADR-0149 item 2 (phase R22c, TASK-0384): the key of a length that no constraint fixes, on the line of a sketch.
    public static string FreeKey(Guid line) => $"Free:{line:N}";

    // ADR-0148 item 2: the key of the reference of a chain on the line of a sketch.
    public static string ReferenceKey(Guid line) => $"Reference:{line:N}";

    // ADR-0115 item 2: the two ends of the measured edge on the screen (one point, the same two times, for a radius), the
    // unit normal that points away from the outline, and the distance along it from the edge to the outside of the outline
    // and a gap. The window puts the dimension line and the pill farther by the half of the pill.
    public sealed record Measure(Vector2 A, Vector2 B, Vector2 Normal, float Offset)
    {
        public bool Leader => A == B;
    }

    // ADR-0115 item 2: the gap between the outline of the body and the nearest side of a pill, in pixels.
    public const float Gap = 16f;

    // ADR-0115 item 1 (Q6 A): a value with three decimals, and more when it has them, as "60.000" or "60.125"; at most 15
    // significant digits, so 0.1 + 0.2 gives "0.300". Until TASK-0340 a value had at most two decimals, as "60".
    public static string Exact(double value)
        => (value == 0d ? 0d : value).ToString("0.000############", CultureInfo.InvariantCulture);

    // ADR-0115 item 2: the dimension line of an edge from a to b is parallel to it, on the side away from the centre, past
    // each point of the outline. A radius has one point: its leader goes straight out from the centre.
    internal static Measure Outside(Vector2 a, Vector2 b, Vector2 centre, IReadOnlyList<Vector2> outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        var along = b - a;
        var length = along.Length();
        var middle = (a + b) / 2f;
        Vector2 normal;
        if (length < 1f)
        {
            var outward = middle - centre;
            normal = outward.Length() < 1e-3f ? new Vector2(0f, -1f) : Vector2.Normalize(outward);
            b = a;
        }
        else
        {
            normal = new Vector2(-along.Y, along.X) / length;
            if (Vector2.Dot(normal, middle - centre) < 0f)
                normal = -normal;
        }

        var reach = outline.Count == 0 ? 0f : Math.Max(0f, outline.Max(point => Vector2.Dot(point - a, normal)));
        return new Measure(a, b, normal, reach + Gap);
    }

    // The text of a chip whose value the proposal changes: the text of the chip with the arrow
    // and the proposed value before the unit, "C3  60 → 75 mm". The unit is the last word of the text of the chip.
    internal static string PendingText(string text, double proposed)
    {
        ArgumentNullException.ThrowIfNull(text);
        var unit = text.LastIndexOf(' ');
        return unit < 0
            ? $"{text} {Theme.Arrow} {Exact(proposed)}"
            : $"{text[..unit]} {Theme.Arrow} {Exact(proposed)}{text[unit..]}";
    }

    public static string DistanceKey(Guid body) => $"Value:{body:N}:distance";

    public static string ConstraintKey(Guid constraint) => $"Value:{constraint:N}";

    // A round body has no edge along its height: the lines from its first circle to its last one take that place.
    private static IEnumerable<EdgeEntry> Round(Guid body, IReadOnlyList<EdgeEntry> edges)
    {
        EdgeEntry? Rim(string end) => edges.FirstOrDefault(edge => edge.First.FeatureId == body && edge.Second.FeatureId == body
            && ((edge.First.Element == "side" && edge.Second.Element == end) || (edge.First.Element == end && edge.Second.Element == "side")));
        if (Rim("start") is not { } low || Rim("end") is not { } high)
            yield break;
        double Middle(EdgeEntry rim, Func<DatumPoint, double> of) => rim.Segments.Average(segment => (of(segment.Start) + of(segment.End)) / 2);
        double Way(Func<DatumPoint, double> of) => Middle(high, of) - Middle(low, of);
        var (x, y, z) = (Way(point => point.X), Way(point => point.Y), Way(point => point.Z));
        foreach (var segment in low.Segments)
            yield return low with { Segments = [segment with { End = new(segment.Start.X + x, segment.Start.Y + y, segment.Start.Z + z) }] };
    }

    // Item 1: the distance on an edge between two side faces, and each length and radius of the sketch on its edge
    // between the face "end" and the side face of its item. The sketch is the sketch whose items name the side faces.
    public static IReadOnlyList<Value> Of(Guid body, double? distance, IReadOnlyList<EdgeEntry> edges, IReadOnlyCollection<SketchInfo> sketches,
        Camera camera, double width, double height, string unit)
    {
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(sketches);
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(unit);

        // The middle of the body on the screen: the mean of the middles of its edges on the screen.
        var middles = edges.Select(edge => Middle(edge, camera, width, height)).OfType<Vector2>().ToList();
        if (middles.Count == 0)
            return [];
        var centre = middles.Aggregate(Vector2.Zero, (sum, point) => sum + point) / middles.Count;

        // ADR-0115 item 2: the outline of the body on the screen: the ends of each segment of each edge.
        var outline = edges.SelectMany(edge => edge.Segments).SelectMany(segment => new[] { segment.Start, segment.End })
            .Select(point => Pixel(point, camera, width, height)).OfType<Vector2>().ToList();
        Measure MeasureOf(EdgeEntry edge, Vector2 fallback)
            => Ends(edge, camera, width, height) is { } ends ? Outside(ends.A, ends.B, centre, outline) : Outside(fallback, fallback, centre, outline);

        var values = new List<Value>();
        bool Side(DatumReference face) => face.FeatureId == body && face.Element == "side";
        if (distance is { } d)
        {
            var along = edges.Where(edge => Side(edge.First) && Side(edge.Second)).DefaultIfEmpty().SelectMany(edge => edge is null ? Round(body, edges) : [edge])
                .Select(edge => (Edge: edge, At: Middle(edge, camera, width, height)))
                .Where(pair => pair.At is not null)
                .OrderByDescending(pair => Vector2.DistanceSquared(pair.At.GetValueOrDefault(), centre))
                .FirstOrDefault();
            if (along.At is { } on)
            {
                var line = MeasureOf(along.Edge, on);
                values.Add(new Value(DistanceKey(body), $"{Exact(d)} {unit}", Placed(line), d, body, null, null, "Distance", line, InView: TrueLength(along.Edge, camera, radius: false),
                    Model: Ends(along.Edge)));
            }
        }

        var items = edges.SelectMany(edge => new[] { edge.First, edge.Second }).Where(Side).Select(face => face.ItemId).OfType<Guid>().ToHashSet();
        if (sketches.FirstOrDefault(sketch => sketch.Lines.Any(line => items.Contains(line.Id)) || sketch.Circles.Any(circle => items.Contains(circle.Id)) || sketch.Arcs.Any(arc => items.Contains(arc.Id))) is not { } of)
            return Around(values, outline);

        // ADR-0117 item 3 (phase R18d, TASK-0342): the name of each constraint in its sketch, as "C3".
        var names = SketchText.Labels(of);
        var measured = new Dictionary<Guid, (EdgeEntry Edge, double Number)>();
        foreach (var constraint in of.Constraints)
        {
            if (constraint.Values.Count == 0)
                continue;
            var (item, prefix, label) = constraint.Kind switch
            {
                "distance" => (LineOf(of, constraint.Items), string.Empty, "Length"),
                "radius" when constraint.Items.Count == 1 => (constraint.Items[0], "R ", "Radius"),
                _ => ((Guid?)null, string.Empty, string.Empty),
            };
            if (item is not { } id)
                continue;
            var edge = edges.FirstOrDefault(candidate => Pair(candidate, body, id));
            // ADR-0115 item 2: a radius has a leader from the middle of its edge, straight out from the centre.
            if (edge is not null && Middle(edge, camera, width, height) is { } at)
            {
                var line = constraint.Kind == "radius" ? Outside(at, at, centre, outline) : MeasureOf(edge, at);
                // ADR-0117 item 3: a length along an axis is a width, a depth or a height.
                var named = constraint.Kind == "distance" ? Direction(edge) : label;
                values.Add(new Value(ConstraintKey(constraint.Id), $"{prefix}{Exact(constraint.Values[0])} {unit}", Placed(line), constraint.Values[0], body, of.SketchId, constraint.Id, named, line,
                    names.TryGetValue(constraint.Id, out var name) ? name : null, InView: TrueLength(edge, camera, constraint.Kind == "radius"),
                    Model: constraint.Kind == "radius" ? (MiddleOf(edge), MiddleOf(edge)) : Ends(edge)));
                if (constraint.Kind == "distance")
                    measured[id] = (edge, constraint.Values[0]);
            }
        }

        if (camera.Flat is not null)
            values.AddRange(References(body, of, edges, measured, camera, MeasureOf, edge => Middle(edge, camera, width, height), unit));
        return Around(values, outline);
    }

    internal static IReadOnlyList<Value> Around(List<Value> values, IReadOnlyList<Vector2> outline)
    {
        if (outline.Count == 0)
            return values;
        var (low, high) = (outline.Aggregate(Vector2.Min), outline.Aggregate(Vector2.Max));
        return [.. values.Select(value => value with { Around = new(low.X, low.Y, high.X, high.Y) })];
    }

    // ADR-0149 item 2: the length of a line of the sketch, from its two points, or null.
    private static double? SketchLength(SketchInfo sketch, Guid line)
    {
        if (sketch.Lines.FirstOrDefault(candidate => candidate.Id == line) is not { } found)
            return null;
        var points = sketch.Points.ToDictionary(point => point.Id);
        if (!points.TryGetValue(found.Start, out var a) || !points.TryGetValue(found.End, out var b))
            return null;
        var (dx, dy) = (b.X - a.X, b.Y - a.Y);
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    // ADR-0148 item 2 (phase R22b, TASK-0383): in a flat view a line of the sketch with no value of its own closes a chain when,
    // along its direction, it and the lines with a value tile exactly the interval of one other line with a value, the total:
    // each part one after the other, with no gap and no overlap. Its reference is the total less the sum of the parts, from
    // the values of the design, in parentheses (ISO 129-1), on its edge. Each line is across the view, and each direction and
    // interval comes from the edge of the line; the test of a direction and of an end uses a limit of 1e-6 of the length.
    private static IEnumerable<Value> References(Guid body, SketchInfo sketch, IReadOnlyList<EdgeEntry> edges,
        Dictionary<Guid, (EdgeEntry Edge, double Number)> measured, Camera camera, Func<EdgeEntry, Vector2, Measure> measureOf,
        Func<EdgeEntry, Vector2?> middleOf, string unit)
    {
        static (double X, double Y, double Z) Minus(DatumPoint a, DatumPoint b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
        var lines = new List<(Guid Line, EdgeEntry Edge)>();
        foreach (var line in sketch.Lines)
        {
            if (edges.FirstOrDefault(candidate => Pair(candidate, body, line.Id)) is { } edge && edge.Segments.Count > 0 && TrueLength(edge, camera, radius: false))
                lines.Add((line.Id, edge));
        }

        var fixedLengths = sketch.FixedLengths.ToHashSet();

        // ADR-0151 item 1 (phase P0.156, TASK-0387): two edges are one line on the view when their ends differ only along the
        // direction of the view, within 1e-6 of the length. A free size or a reference on the line of a value that shows, or
        // on the line of one that this view already gives, says again what the view shows, so it does not show. Until
        // TASK-0387 the far side of a plate gave "not fixed" over the near side and its value, from the front.
        var forward = camera.Axes().Forward;
        var forwardSquare = Dot(forward, forward);
        bool Same(DatumPoint p, DatumPoint q, double limit)
        {
            var w = Minus(p, q);
            var along = Dot(w, forward);
            return Dot(w, w) - (along * along / forwardSquare) <= limit * limit;
        }

        bool Coincide(EdgeEntry a, EdgeEntry b)
        {
            var ((a0, a1), (b0, b1)) = (Ends(a), Ends(b));
            var size = Math.Sqrt(Dot(Minus(a1, a0), Minus(a1, a0)));
            var limit = 1e-6 * size;
            return (Same(a0, b0, limit) && Same(a1, b1, limit)) || (Same(a0, b1, limit) && Same(a1, b0, limit));
        }

        var given = measured.Values.Select(entry => entry.Edge).Where(other => other.Segments.Count > 0 && TrueLength(other, camera, radius: false)).ToList();
        foreach (var (free, edge) in lines.Where(entry => !measured.ContainsKey(entry.Line)))
        {
            var (start, end) = Ends(edge);
            var d = Minus(end, start);
            var length = Math.Sqrt(Dot(d, d));
            if (!(length > 0) || given.Any(other => Coincide(edge, other)))
                continue;

            // ADR-0149 item 2: a line whose length the design does not fix shows that length in amber, "not fixed", so the
            // view does not hide a gap in the design. Its length is the length of the line in the sketch.
            if (!fixedLengths.Contains(free))
            {
                if (middleOf(edge) is { } at && SketchLength(sketch, free) is { } sketched)
                {
                    var measure = measureOf(edge, at);
                    given.Add(edge);
                    yield return new Value(FreeKey(free), $"{Exact(sketched)} {unit}", Placed(measure), sketched, body, sketch.SketchId, null, "Not fixed", measure, Free: true);
                }

                continue;
            }

            var unitD = (d.X / length, d.Y / length, d.Z / length);
            (double A, double B)? Interval(EdgeEntry other)
            {
                var (otherStart, otherEnd) = Ends(other);
                var o = Minus(otherEnd, otherStart);
                var along = Dot(o, unitD);
                if (Dot(o, o) - (along * along) > 1e-12 * Dot(o, o))
                    return null;
                var a = Dot(Minus(otherStart, start), unitD);
                var b = Dot(Minus(otherEnd, start), unitD);
                return (Math.Min(a, b), Math.Max(a, b));
            }

            var limit = 1e-6 * length;
            var valued = lines.Where(entry => measured.ContainsKey(entry.Line)).Select(entry => (entry.Line, Range: Interval(entry.Edge)))
                .Where(entry => entry.Range is not null).Select(entry => (entry.Line, Range: entry.Range!.Value, Number: measured[entry.Line].Number)).ToList();
            var own = Interval(edge)!.Value;
            foreach (var total in valued)
            {
                var parts = valued.Where(entry => entry.Line != total.Line && entry.Range.A >= total.Range.A - limit && entry.Range.B <= total.Range.B + limit
                    && !(Math.Abs(entry.Range.A - total.Range.A) <= limit && Math.Abs(entry.Range.B - total.Range.B) <= limit)).ToList();
                if (parts.Count == 0)
                    continue;
                var chain = parts.Select(entry => entry.Range).Append(own).OrderBy(range => range.A).ToList();
                var tiles = Math.Abs(chain[0].A - total.Range.A) <= limit && Math.Abs(chain[^1].B - total.Range.B) <= limit
                    && chain.Zip(chain.Skip(1)).All(pair => Math.Abs(pair.First.B - pair.Second.A) <= limit);
                if (!tiles)
                    continue;
                var number = total.Number - parts.Sum(entry => entry.Number);
                var middle = middleOf(edge);
                if (middle is not { } at)
                    break;
                var measure = measureOf(edge, at);
                given.Add(edge);
                yield return new Value(ReferenceKey(free), $"({Exact(number)} {unit})", Placed(measure), number, body, sketch.SketchId, null, "Reference", measure, Reference: true);
                break;
            }
        }
    }

    // ADR-0146 item 1 (phase R22a, TASK-0381): in a flat view a value shows only where its length is true, as on a drawing:
    // the edge of a length or of a distance is across the direction of the view, and the circle of a radius faces the view.
    // With perspective each value shows. An edge is across the view when the part of its direction
    // along the view is at most 0.001 of its length; a circle faces the view when the normal of its plane is along the view
    // within the same limit. Each test squares both sides, so it needs no square root.
    internal static bool TrueLength(EdgeEntry edge, Camera camera, bool radius)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(camera);
        if (camera.Flat is null || edge.Segments.Count == 0)
            return true;
        var forward = camera.Axes().Forward;
        static (double X, double Y, double Z) Minus(DatumPoint a, DatumPoint b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
        static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
            => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
        const double limit = 1e-6;
        if (!radius)
        {
            var (start, end) = Ends(edge);
            var d = Minus(end, start);
            var part = Dot(d, forward);
            return part * part <= limit * Dot(d, d) * Dot(forward, forward);
        }

        // The normal of the plane of the circle, from two chords of its segments.
        var count = edge.Segments.Count;
        if (count < 3)
            return true;
        var origin = edge.Segments[0].Start;
        var normal = Cross(Minus(edge.Segments[count / 3].Start, origin), Minus(edge.Segments[2 * count / 3].Start, origin));
        var off = Cross(normal, forward);
        return Dot(off, off) <= limit * Dot(normal, normal) * Dot(forward, forward);
    }

    // A distance of one line, or of the start and the end of one line, measures that line.
    internal static Guid? LineOf(SketchInfo sketch, IReadOnlyList<Guid> items) => items switch
    {
        [var line] when sketch.Lines.Any(candidate => candidate.Id == line) => line,
        [var a, var b] => sketch.Lines.FirstOrDefault(line => (line.Start == a && line.End == b) || (line.Start == b && line.End == a))?.Id,
        _ => null,
    };

    // True for the edge between the face "end" of the body and the side face of the item.
    internal static bool Pair(EdgeEntry edge, Guid body, Guid item)
    {
        static bool End(DatumReference face, Guid body) => face.FeatureId == body && face.Element == "end";
        bool SideOf(DatumReference face) => face.FeatureId == body && face.Element == "side" && face.ItemId == item;
        return (End(edge.First, body) && SideOf(edge.Second)) || (End(edge.Second, body) && SideOf(edge.First));
    }

    // The middle of the middle segment of the edge on the screen, or null when it is behind the eye.
    private static Vector2? Middle(EdgeEntry edge, Camera camera, double width, double height)
    {
        if (edge.Segments.Count == 0)
            return null;
        var middle = MiddleOf(edge);
        return SketchOverlay.Segment(camera, width, height, (middle.X, middle.Y, middle.Z), (middle.X, middle.Y, middle.Z))?.A;
    }

    // The middle of the middle segment of an edge with at least one segment, in the design. ADR-0176 item 1 (TASK-0421): the
    // point of a radius for "Put on sheet". Until TASK-0421 the code was a part of Middle.
    private static DatumPoint MiddleOf(EdgeEntry edge)
    {
        var segment = edge.Segments[edge.Segments.Count / 2];
        return new((segment.Start.X + segment.End.X) / 2, (segment.Start.Y + segment.End.Y) / 2, (segment.Start.Z + segment.End.Z) / 2);
    }

    // ADR-0117 item 3 (phase R18d, TASK-0342): the label of a length from the direction of its edge in the Document: along
    // the x axis "Width", along the y axis "Depth", along the z axis "Height" (the z axis is up), else "Length".
    // An edge is along an axis when that part of its direction is at least 0.999 of its length; the test squares both
    // sides, so it needs no square root.
    internal static string Direction(EdgeEntry edge)
    {
        ArgumentNullException.ThrowIfNull(edge);
        if (edge.Segments.Count == 0)
            return "Length";
        var (a, b) = Ends(edge);
        var (x, y, z) = (b.X - a.X, b.Y - a.Y, b.Z - a.Z);
        var length = (x * x) + (y * y) + (z * z);
        const double along = 0.999 * 0.999;
        return length <= 0d ? "Length"
            : x * x >= along * length ? "Width"
            : y * y >= along * length ? "Depth"
            : z * z >= along * length ? "Height"
            : "Length";
    }

    // ADR-0115 item 2: the place of a value before the window adds the half of its pill: the middle of the dimension line.
    internal static Vector2 Placed(Measure line) => ((line.A + line.B) / 2f) + (line.Normal * line.Offset);

    // ADR-0115 item 2: the two ends of an edge on the screen (Ends), or null when one of them is behind the eye.
    private static (Vector2 A, Vector2 B)? Ends(EdgeEntry edge, Camera camera, double width, double height)
        => edge.Segments.Count > 0 && Ends(edge) is var (start, end) && Pixel(start, camera, width, height) is { } a
            && Pixel(end, camera, width, height) is { } b ? (a, b) : null;

    // TASK-0392 (finding V192 of the codebase review of 2026-11-15): the two ends of an edge with at least one segment. An
    // edge in one part goes from the start of its first segment to the end of its last. The parts of an edge in more than one
    // part need not follow each other, as the lower edge of an L that a box cut, from x = 5 to 30 and from x = -30 to -5; its
    // ends are then the two points of its segments that are farthest apart: the point farthest from the first start, and the
    // point farthest from that one, with the end nearer to the first start as the start. The first point of the largest
    // distance wins a tie.
    internal static (DatumPoint Start, DatumPoint End) Ends(EdgeEntry edge)
    {
        ArgumentNullException.ThrowIfNull(edge);
        var (first, last) = (edge.Segments[0].Start, edge.Segments[^1].End);
        if (edge.Parts <= 1)
            return (first, last);

        static double Square(DatumPoint a, DatumPoint b) => ((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)) + ((a.Z - b.Z) * (a.Z - b.Z));
        var points = edge.Segments.SelectMany(segment => new[] { segment.Start, segment.End }).ToList();
        DatumPoint Farthest(DatumPoint from)
        {
            var best = points[0];
            foreach (var point in points)
            {
                if (Square(point, from) > Square(best, from))
                    best = point;
            }
            return best;
        }

        var one = Farthest(first);
        var other = Farthest(one);
        return Square(other, first) <= Square(one, first) ? (other, one) : (one, other);
    }

    private static Vector2? Pixel(DatumPoint point, Camera camera, double width, double height)
        => SketchOverlay.Segment(camera, width, height, (point.X, point.Y, point.Z), (point.X, point.Y, point.Z))?.A;
}
