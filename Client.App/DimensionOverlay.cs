using System.Numerics;
using Client.Core.Measuring;
using Client.Core.Models;

namespace Client.App;

// ADR-0056 items 4 to 6 (phase R13, TASK-0178): the dimension lines of the overall box and of the selected body in
// pixels of the window, with their labels, and the text of the size of the selected body. The overlay is presentation
// (ADR-0007): it reads the boxes of the meshes that the desktop holds and sends nothing to the engine.
internal static class DimensionOverlay
{
    // Which box a stroke measures: the overall box, or the box of the selected body. ADR-0234 items 2 and 3 (phase R40,
    // TASK-0546): or a gap between the selected body and another body, an opening or a spacing.
    public enum Mark
    {
        Overall,
        Selected,
        Gap,
    }

    public sealed record Label(Vector2 At, string Text, Mark Mark);

    // ADR-0125 item 3 (phase R20c, TASK-0352): one dimension of a box: the measured edge on the screen, the side of its
    // dimension line away from the outline of the box, and the distance to the outside of that outline, as a value on an edge,
    // with the word of its kind and the value ("Outside 1200 mm"). The window adds the word of the box, the plate and the lines.
    public sealed record Measured(EdgeValues.Measure Line, string Text, Mark Mark);

    public sealed record Strokes(IReadOnlyList<Measured> Measures);

    // The text of a dimension: the word of its kind first, as "Outside 1200 mm". The line shows the direction (ADR-0234 item 1).
    public static string Words(Dimensions.Kind kind, double value, string unit)
    {
        var number = WindowTexts.Number(Dimensions.Format(value));
        return kind switch
        {
            Dimensions.Kind.Thickness => WindowTexts.Say("body.thickness", number, unit),
            Dimensions.Kind.Opening => WindowTexts.Say("body.opening", number, unit),
            Dimensions.Kind.Spacing => WindowTexts.Say("body.spacing", number, unit),
            _ => WindowTexts.Say("body.outside", number, unit),
        };
    }

    // The dimensions of each box that is not null, seen from the camera. Until TASK-0352 a dimension line was out from its
    // edge by one twentieth of the largest extent in the space of the Document, and the label was 20 pixels over its middle,
    // so a label lay on the body and on its edges.
    // ADR-0234 item 1 (phase R40, TASK-0546): each line says its kind. A line of a box is "Outside", and the line of the thin axis of
    // a selected board is "Thickness" (board: the selected body is a board and is not turned off the axes). Items 2 and 3: each gap
    // of the selected body is a line between its two faces, "Opening" or "Spacing".
    public static Strokes Of(
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? overall,
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? selected,
        Camera camera, double width, double height, string unit, bool board = false, IReadOnlyList<Gaps.Gap>? gaps = null)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(unit);
        var measures = new List<Measured>();
        var eye = camera.Eye();
        Add(overall, Mark.Overall);
        Add(selected, Mark.Selected);
        foreach (var gap in gaps ?? [])
        {
            if (SketchOverlay.Segment(camera, width, height, gap.From, gap.To) is not { } seen
                || Inside(seen.A, seen.B, (float)width, (float)height) is not { } part
                || Vector2.Distance(part.A, part.B) < 1f)
                continue;
            measures.Add(new Measured(Across(part.A, part.B), Words(gap.Kind, gap.Value, unit), Mark.Gap));
        }

        return new Strokes(measures);

        void Add(((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? box, Mark mark)
        {
            if (box is not { } b)
                return;
            // ADR-0125 item 3: the outline of a box on the screen is its corners in front of the eye, and its centre is their
            // mean. A box is convex, so a dimension line past each corner is outside the outline.
            var outline = Corners(b.Min, b.Max)
                .Select(corner => SketchOverlay.Segment(camera, width, height, corner, corner)?.A)
                .OfType<Vector2>()
                .ToList();
            if (outline.Count == 0)
                return;
            var centre = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Count;
            var thin = mark == Mark.Selected && board ? Gaps.Thin(new Gaps.Box(Guid.Empty, b.Min, b.Max)) : (Dimensions.Axis?)null;
            // V147 (TASK-0311): the dimensions take the up axis of the camera.
            foreach (var dimension in Dimensions.Of(b.Min, b.Max, eye, camera.ZUp))
            {
                // Finding V80 of the codebase review of 2026-11-05 (TASK-0181): the clip keeps a band of one window on
                // each side, so the middle of a line partly behind the eye was outside the window. The measure takes the
                // part of the edge inside the window, and an edge with no such part has no dimension.
                if (SketchOverlay.Segment(camera, width, height, dimension.EdgeFrom, dimension.EdgeTo) is not { } edge
                    || Inside(edge.A, edge.B, (float)width, (float)height) is not { } shown)
                    continue;
                var kind = dimension.Along == thin ? Dimensions.Kind.Thickness : Dimensions.Kind.Outside;
                measures.Add(new Measured(EdgeValues.Outside(shown.A, shown.B, centre, outline), Words(kind, dimension.Value, unit), mark));
            }
        }
    }

    // ADR-0234 items 1 to 3 (phase R40, TASK-0546): whether the selected body is a board for its thickness line, and its gaps. A body
    // that is turned off the axes has a box that is not its faces, so it has no thickness line and no gap, and no gap goes to it.
    // The other bodies are the visible live bodies, and the hidden ones too while "Hidden too" is on, as for the overall box.
    public static (bool Board, IReadOnlyList<Gaps.Gap>? Gaps) GapsOf(
        Guid selected, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box, IReadOnlyList<LiveBody> live,
        Func<Guid, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)?> boxOf, Func<Guid, Design.Contracts.BodyPlacement> placementOf,
        bool hiddenToo)
    {
        ArgumentNullException.ThrowIfNull(live);
        ArgumentNullException.ThrowIfNull(boxOf);
        ArgumentNullException.ThrowIfNull(placementOf);
        if (!Aligned(selected))
            return (false, null);
        var (min, max) = box;
        double[] extents = [max.X - min.X, max.Y - min.Y, max.Z - min.Z];
        var board = Board(min, max, extents.Min());
        var others = new List<Gaps.Box>();
        foreach (var body in live)
        {
            if (body.Id == selected || (!body.Visible && !hiddenToo) || !Aligned(body.Id) || boxOf(body.Id) is not { } other)
                continue;
            others.Add(new Gaps.Box(body.Id, other.Min, other.Max));
        }

        return (board, Gaps.Of(new Gaps.Box(selected, min, max), others, board));

        bool Aligned(Guid id)
        {
            var placement = placementOf(id);
            return Gaps.AxisAligned(placement.Qw, placement.Qx, placement.Qy, placement.Qz);
        }
    }

    // ADR-0234 item 2: the measure of a gap: its line on the screen, with the plate beside its middle, on the side up the screen.
    internal static EdgeValues.Measure Across(Vector2 a, Vector2 b)
    {
        var along = Vector2.Normalize(b - a);
        var normal = new Vector2(-along.Y, along.X);
        if (normal.Y > 0f || (normal.Y == 0f && normal.X > 0f))
            normal = -normal;
        return new EdgeValues.Measure(a, b, normal, 0f);
    }

    // The eight corners of a box.
    private static IEnumerable<(double X, double Y, double Z)> Corners((double X, double Y, double Z) min, (double X, double Y, double Z) max)
    {
        foreach (var x in new[] { min.X, max.X })
        {
            foreach (var y in new[] { min.Y, max.Y })
            {
                foreach (var z in new[] { min.Z, max.Z })
                    yield return (x, y, z);
            }
        }
    }

    // The part of a segment inside the window from (0, 0) to (width, height), or null (the clip of Liang and Barsky).
    internal static (Vector2 A, Vector2 B)? Inside(Vector2 a, Vector2 b, float width, float height)
    {
        var (low, high) = (0f, 1f);
        var d = b - a;
        foreach (var (p, q) in new[] { (-d.X, a.X), (d.X, width - a.X), (-d.Y, a.Y), (d.Y, height - a.Y) })
        {
            if (p == 0)
            {
                if (q < 0)
                    return null;
                continue;
            }

            var t = q / p;
            if (p < 0)
                low = Math.Max(low, t);
            else
                high = Math.Min(high, t);
            if (low > high)
                return null;
        }

        return (a + (d * low), a + (d * high));
    }

    // The gap between two labels that the placement moves apart, in pixels.
    private const float LabelGap = 2f;

    // Finding V79 of the codebase review of 2026-11-05 (TASK-0181): the labels of a thin board overlapped. Each label, in
    // its order, stays inside the window, and moves down while it meets a label placed before it; at the bottom edge it
    // moves up from its place. The size of each text comes from the caller, so the rule holds for each font.
    // ADR-0125 item 4 (phase R20c, TASK-0352): a label also moves off each rectangle of the covers (min x, min y, max x,
    // max y), the controls that are drawn over it. When the moves down and up do not free it, it moves right of the cover
    // that it meets, then left of it, from its place.
    internal static IReadOnlyList<Label> Place(IReadOnlyList<Label> labels, Func<string, Vector2> size, Vector2 window, IReadOnlyList<Vector4>? covers = null)
    {
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(size);
        var blocked = (covers ?? []).Select(cover => (Min: new Vector2(cover.X, cover.Y), Max: new Vector2(cover.Z, cover.W))).ToList();
        var placed = new List<(Label Label, Vector2 Min, Vector2 Max)>();
        var steps = labels.Count + blocked.Count;
        foreach (var label in labels)
        {
            var extent = size(label.Text);
            var at = Clamp(label.At, extent, window);
            var start = at;
            for (var step = 0; step <= steps && Meets(at, extent) is { } other; step++)
                at = Clamp(new Vector2(at.X, other.Max.Y + LabelGap), extent, window);
            for (var step = 0; step <= steps && Meets(at, extent) is { } other; step++)
                at = Clamp(new Vector2(start.X, Math.Min(at.Y, other.Min.Y) - extent.Y - LabelGap), extent, window);
            if (Meets(at, extent) is not null)
            {
                at = start;
                for (var step = 0; step <= steps && Meets(at, extent) is { } other; step++)
                    at = Clamp(new Vector2(Math.Max(at.X, other.Max.X) + LabelGap, start.Y), extent, window);
                for (var step = 0; step <= steps && Meets(at, extent) is { } other; step++)
                    at = Clamp(new Vector2(Math.Min(at.X, other.Min.X) - extent.X - LabelGap, start.Y), extent, window);

                // Finding V176 of the codebase review of 2026-11-14 (TASK-0356): a label that no move frees stays at its place,
                // under the control (ADR-0125, consequences). Until TASK-0356 it stayed where the moves up ended, at the top
                // edge, on the other labels of the same case.
                if (Meets(at, extent) is not null)
                    at = start;
            }

            placed.Add((label with { At = at }, at, at + extent));
        }

        return [.. placed.Select(item => item.Label)];

        (Vector2 Min, Vector2 Max)? Meets(Vector2 at, Vector2 extent)
        {
            foreach (var (_, min, max) in placed)
            {
                if (at.X < max.X && at.X + extent.X > min.X && at.Y < max.Y && at.Y + extent.Y > min.Y)
                    return (min, max);
            }
            foreach (var (min, max) in blocked)
            {
                if (at.X < max.X && at.X + extent.X > min.X && at.Y < max.Y && at.Y + extent.Y > min.Y)
                    return (min, max);
            }
            return null;
        }
    }

    private static Vector2 Clamp(Vector2 at, Vector2 extent, Vector2 window)
        => new(Math.Clamp(at.X, 0f, Math.Max(0f, window.X - extent.X)), Math.Clamp(at.Y, 0f, Math.Max(0f, window.Y - extent.Y)));

    // ADR-0056 item 6 (Q1 A): the size of the selected body and its thickness, for the panel, on two lines, because one
    // line of the panel at the font size of ADR-0027 does not hold both.
    // ADR-0125 item 5 (phase R20c, TASK-0352): a body that is not a board has no thickness line. Until TASK-0352 a cube of
    // 400 showed "Thickness 400 mm".
    public static string SizeText(((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box, double? distance, string unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var (min, max) = box;
        var size = WindowTexts.Say("body.size", Number(max.X - min.X), Number(max.Y - min.Y), Number(max.Z - min.Z), unit);
        var thickness = Dimensions.Thickness(min, max, distance);
        return Board(min, max, thickness) ? $"{size}\n{WindowTexts.Say("body.thickness", Number(thickness), unit)}" : size;

        static string Number(double value) => WindowTexts.Number(Dimensions.Format(value));
    }

    // ADR-0125 item 5: a body is a board when its thickness is more than zero and at most a quarter of the middle extent of
    // its box. A panel of 18 by 400 by 800 is a board; a cube, and a bar of 40 by 40 by 800, are not.
    internal const double BoardRatio = 4;

    internal static bool Board((double X, double Y, double Z) min, (double X, double Y, double Z) max, double thickness)
    {
        double[] extents = [max.X - min.X, max.Y - min.Y, max.Z - min.Z];
        Array.Sort(extents);
        return thickness > 0 && thickness * BoardRatio <= extents[1];
    }
}
