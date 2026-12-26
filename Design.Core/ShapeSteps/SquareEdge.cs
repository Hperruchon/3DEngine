using static System.FormattableString;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Queries;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0301 items 4 and 5 (row B3.1, TASK-0662): one straight edge of a solid, between two flat faces, in the frame of the body. Along is the
// unit direction from Start to End, and In1 and In2 are the unit directions from the edge into the face First and into the face Second.
// (In1, In2, Along) is right-handed. Each value is a rational number: exact when the faces follow the axes, else the unit of a direction has
// the error of one double. This class uses + - * / and Math.Sqrt only (CLAUDE.md, determinism rules 1 to 4).
internal sealed record SquareEdge(EdgeName Name, PlaneR First, PlaneR Second, Vector3R Start, Vector3R End, Vector3R Along, Vector3R In1, Vector3R In2)
{
    // The largest part of a length, an area, a volume or a direction that the rounding of a turned body can change.
    private static readonly Rational Tolerance = new(1, 1_000_000_000);

    // The sine of the smallest angle that Past uses: the bulge of a chord of 1/64 turn divided by this sine is a little more than the chord.
    private static readonly Rational LeastSine = new(1, 82);

    public double Length => Root(End - Start);

    // Item 4: the edge of the name in the solid, or the reason that the solid has no such edge. A face of more than one plane is curved. The
    // two faces must meet on one straight part: one name cannot say which of two parts the person means.
    public static (SquareEdge? Edge, string? Reason) Find(KernelSolid solid, EdgeName name)
    {
        ArgumentNullException.ThrowIfNull(solid);
        ArgumentNullException.ThrowIfNull(name);
        var (a, b) = (Face(solid, name.First), Face(solid, name.Second));
        foreach (var (tag, pieces) in new[] { (name.First, a), (name.Second, b) })
        {
            if (pieces.Count == 0)
                return (null, $"The body has no face '{tag}', so it has no edge '{name}'.");
            if (pieces.Any(piece => piece.Plane != pieces[0].Plane))
                return (null, $"The face '{tag}' of the edge '{name}' is curved.");
        }

        var (first, second) = (a[0].Plane, b[0].Plane);
        var line = first.Normal.Cross(second.Normal);
        if (line.IsZero)
            return (null, $"The faces of '{name}' are parallel, so they have no common edge.");

        // The parts of the line that each face has on its border, and the parts that the two faces share.
        var (onA, onB) = (Sides(a, second, line), Sides(b, first, line));
        var shared = new List<(Rational From, Rational To)>();
        foreach (var x in Joined(onA, line))
        {
            foreach (var y in Joined(onB, line))
            {
                var (from, to) = (x.From > y.From ? x.From : y.From, x.To < y.To ? x.To : y.To);
                if (from < to)
                    shared.Add((from, to));
            }
        }

        if (shared.Count != 1)
            return (null, shared.Count == 0 ? $"The faces of '{name}' do not meet on an edge." : $"The faces of '{name}' meet on {shared.Count} separate parts, and one name cannot say which one.");

        var (low, high) = shared[0];
        var ends = onA.Concat(onB).SelectMany(side => new[] { side.From, side.To }).ToList();
        var (start, end) = (ends.First(point => line.Dot(point) == low), ends.First(point => line.Dot(point) == high));
        if (Inward(onA, first) is not { } in1 || Inward(onB, second) is not { } in2)
            return (null, $"More than two faces meet on the edge '{name}'.");
        return in1.Cross(in2).Dot(line).Sign > 0
            ? (new SquareEdge(name, first, second, start, end, Unit(line), in1, in2), null)
            : (new SquareEdge(name, first, second, end, start, Unit(-line), in1, in2), null);

        // The direction from the edge into the face, or null when the face is on the two sides of the edge.
        Vector3R? Inward(List<(Vector3R From, Vector3R To, KernelPolygon Piece)> sides, PlaneR plane)
        {
            var across = plane.Normal.Cross(line);
            var signs = sides.Where(side => Overlaps(side.From, side.To)).SelectMany(side => side.Piece.Vertices.Select(vertex => across.Dot(vertex - side.From).Sign)).Where(sign => sign != 0).Distinct().ToList();
            return signs.Count == 1 ? Unit(signs[0] > 0 ? across : -across) : null;
        }

        bool Overlaps(Vector3R p, Vector3R q)
        {
            var (s, t) = (line.Dot(p), line.Dot(q));
            return (s < t ? s : t) < high && (s < t ? t : s) > low;
        }
    }

    // Item 5: the reason, with its code, that a cut of the section on each of these edges of the solid is not in the law, or null. Curved is null
    // for a flat face, and for a face of a curve it gives the largest distance of its facets from the curve (EdgeCut.Curved).
    public static (string Code, string Message)? Fault(KernelSolid solid, IReadOnlyList<SquareEdge> edges, CutSection section, Func<FaceTag, Rational?> curved)
    {
        ArgumentNullException.ThrowIfNull(solid);
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(section);
        ArgumentNullException.ThrowIfNull(curved);
        foreach (var edge in edges)
        {
            if ((edge.OneEdge(curved) ?? edge.EndFault(solid, edge.Start, -edge.Along, curved) ?? edge.EndFault(solid, edge.End, edge.Along, curved) ?? edge.RoomFault(solid, section)) is { } fault)
                return fault;
        }

        // Two edges with no common corner: a little more than the two cuts must stay apart.
        var rooms = edges.Select(edge => edge.Prism(section.Around, Rational.Zero)).Select(room => (Room: room, Points: room.Polygons.SelectMany(piece => piece.Vertices).Distinct().ToArray())).ToArray();
        for (var i = 0; i < edges.Count; i++)
        {
            for (var j = i + 1; j < edges.Count; j++)
            {
                if (!edges[i].Meets(edges[j]) && !Apart(rooms[i].Points, rooms[j].Points) && PlanarBoolean.Intersect(rooms[i].Room, rooms[j].Room) is not null)
                    return (DiagnosticCodes.EdgeNoRoom, Invariant($"The cuts of {section.Size} mm on the edges '{edges[i].Name}' and '{edges[j].Name}' need more than the body has between them."));
            }
        }

        // No other face of the body comes into the cut or its margin, so the tool takes exactly the matter between the two faces.
        foreach (var edge in edges)
        {
            if (edge.OtherFace(solid, section, curved))
                return (DiagnosticCodes.EdgeNoRoom, Invariant($"Another part of the body, or a hollow, is in the way of a cut of {section.Size} mm on the edge '{edge.Name}', or too near it."));
        }

        foreach (var corner in section is RoundSection ? BallCorner.Of(edges) : [])
        {
            if (corner.OtherFace(solid, (RoundSection)section, curved))
                return (DiagnosticCodes.EdgeNoRoom, Invariant($"Another part of the body, or a hollow, is in the way of the ball of {section.Size} mm at the corner of the edges '{string.Join("', '", corner.Edges.Select(edge => edge.Name))}', or too near it."));
        }

        return null;
    }

    // True when an axis has a gap between the points of two solids. They need no boolean then, which takes most of the time.
    public static bool Apart(IReadOnlyList<Vector3R> a, IReadOnlyList<Vector3R> b)
        => new Func<Vector3R, Rational>[] { v => v.X, v => v.Y, v => v.Z }.Any(axis => a.Max(axis) < b.Min(axis) || b.Max(axis) < a.Min(axis));

    // Item 6: the solid that the cut takes away: its section beside the edge, with the margin outside the body. The face of the cut has the name
    // of the edge, with the feature and the element of the step.
    public KernelSolid Tool(Guid feature, CutSection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        return Prism(section.Tool, section.Margin).Retagged(tag => tag.Item == CutSection.Cut ? new FaceTag(feature, section.Element, Name.Item) : new FaceTag(feature, "tool"));
    }

    // Item 6: the same tool for the backend.
    public ExtrudeParameters Backend(CutSection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        return new ExtrudeParameters(
            [.. section.Tool.Select(corner => (corner.X.ToDouble(), corner.Y.ToDouble()))], Length + (2 * section.Margin.ToDouble()),
            (Start - (Along * section.Margin)).ToDoubles(), In1.ToDoubles(), In2.ToDoubles(), Along.ToDoubles());
    }

    // ADR-0304 item 5: the cylinder that a round of the radius leaves, along the edge at the radius from the two faces.
    public SideCurve Cylinder(double radius)
        => new(SideCurveKind.Cylinder, Start + ((In1 + In2) * Rational.FromDouble(radius)), End - Start, Rational.FromDouble(radius), IsArc: true);

    // The section along the whole edge, and past its two ends by the margin.
    private KernelSolid Prism(IReadOnlyList<ProfileVertex> section, Rational margin)
        => KernelSolid.Extrude(Guid.Empty, section, Start - (Along * margin), In1, In2, End - Start + (Along * (margin * 2)), Rational.One);

    // An edge of two flat faces that are square to each other, with the matter in one quarter around it.
    private (string Code, string Message)? OneEdge(Func<FaceTag, Rational?> curved)
    {
        if (curved(Name.First) is not null || curved(Name.Second) is not null)
            return (DiagnosticCodes.EdgeInvalid, $"The face '{(curved(Name.First) is not null ? Name.First : Name.Second)}' of the edge '{Name}' is curved.");
        if (In1.Dot(Second.Normal).Sign > 0)
            return (DiagnosticCodes.EdgeInvalid, $"'{Name}' is an inside edge: the matter is on three sides of it.");
        return Small(First.Normal.Dot(Second.Normal), First.Normal, Second.Normal)
            ? null
            : (DiagnosticCodes.EdgeCorner, $"The two faces of the edge '{Name}' are not square to each other.");
    }

    // One end of the edge: the matter there must be the inside of one square corner. So each piece of the body at the point is on one of the two
    // faces or on the plane across the edge, and it stays on the inner side of the three.
    private (string Code, string Message)? EndFault(KernelSolid solid, Vector3R point, Vector3R outward, Func<FaceTag, Rational?> curved)
    {
        var pieces = solid.Polygons.Where(piece => piece.Plane.Side(point) == 0 && HoleTool.Inside(piece, point)).ToList();
        var (x, y, z) = point.ToDoubles();
        var at = Invariant($"At the end ({x}, {y}, {z}) of the edge '{Name}'");
        if (pieces.Any(piece => piece.Tag.Element == RoundSection.Name))
            return (DiagnosticCodes.EdgeCorner, $"{at}, the corner has an earlier round, and no cut goes into such a corner.");
        if (pieces.FirstOrDefault(piece => curved(piece.Tag) is not null || MeasureTarget.IsCurved(solid, piece.Tag)) is { } arc)
            return (DiagnosticCodes.EdgeInvalid, $"{at}, the body goes on with the curved face '{arc.Tag}'.");
        if (GoesOn(First, In1) && GoesOn(Second, In2))
            return (DiagnosticCodes.EdgeInvalid, $"{at}, the edge goes on between faces with other names, because two features have a face on one plane. One name gives a part of the edge only.");
        Vector3R[] normals = [First.Normal, Second.Normal, outward];
        return pieces.All(piece => normals.Any(normal => Same(piece.Plane.Normal, normal)) && piece.Vertices.All(vertex => normals.All(normal => Behind(vertex - point, normal))))
            ? null
            : (DiagnosticCodes.EdgeCorner, $"{at}, the corner is not one outside corner of three square faces.");

        bool GoesOn(PlaneR plane, Vector3R inward) => pieces.Any(piece => piece.Plane == plane && piece.Vertices.Any(vertex => !Behind(vertex - point, outward)) && piece.Vertices.All(vertex => Behind(vertex - point, -inward)));
    }

    // Each of the two faces has more than the size beside the whole edge. Two faces with two names on one plane count as one.
    private (string Code, string Message)? RoomFault(KernelSolid solid, CutSection section)
    {
        var along = End - Start;
        foreach (var (plane, tag, inward) in new[] { (First, Name.First, In1), (Second, Name.Second, In2) })
        {
            var strip = along.Cross(inward * section.Wide).Dot(plane.Normal);
            var (length, width) = (along.Dot(along), inward.Dot(inward) * section.Wide);
            var area = Rational.Zero;
            foreach (var polygon in solid.Polygons.Where(polygon => polygon.Plane == plane))
            {
                IReadOnlyList<Vector3R>? piece = polygon.Vertices;
                foreach (var side in new Func<Vector3R, Rational>[] { p => (p - Start).Dot(along), p => length - (p - Start).Dot(along), p => (p - Start).Dot(inward), p => width - (p - Start).Dot(inward) })
                    piece = piece is null ? null : CurvedDistance.Clip(piece, side)?.Vertices;
                for (var i = 1; piece is not null && i + 1 < piece.Count; i++)
                    area += (piece[i] - piece[0]).Cross(piece[i + 1] - piece[0]).Dot(plane.Normal) / 2;
            }

            if (!Near(area, strip.Sign < 0 ? -strip : strip))
                return (DiagnosticCodes.EdgeNoRoom, Invariant($"The face '{tag}' does not have more than {section.Size} mm beside the whole edge '{Name}'."));
        }

        return null;
    }

    // True when a face of the body, other than the two faces and the faces across the two ends, comes into the cut or into the margin on any side
    // of it. A volume cannot say this: a hollow that touches the cut, or a very small one inside it, changes no digit of the sum. The true circle
    // of a hole goes a little past its facets, so for a round the test of such a face has this distance more.
    private bool OtherFace(KernelSolid solid, CutSection section, Func<FaceTag, Rational?> curved)
    {
        var along = End - Start;
        var (length, squared1, squared2) = (along.Dot(along), In1.Dot(In1), In2.Dot(In2));
        var beyond = section.Margin * Along.Dot(along);
        Rational X(Vector3R p) => (p - Start).Dot(In1) / squared1;
        Rational Y(Vector3R p) => (p - Start).Dot(In2) / squared2;
        var flats = section.CountsCircles ? Flats(solid, curved) : [];
        return solid.Polygons.Any(piece => piece.Plane != First && piece.Plane != Second && !Across(piece, End, Along) && !Across(piece, Start, -Along) && section.Regions.Any(region => Comes(piece, region)));

        bool Comes(KernelPolygon piece, IReadOnlyList<(Rational A, Rational B, Rational C)> region)
        {
            IReadOnlyList<Vector3R>? part = piece.Vertices;
            var more = section.CountsCircles && curved(piece.Tag) is { } bulge ? Past(piece, bulge, flats) : Rational.Zero;
            Func<Vector3R, Rational>[] ends = [p => (p - Start).Dot(along) + beyond, p => length + beyond - (p - Start).Dot(along)];
            foreach (var side in region.Select(half => (Func<Vector3R, Rational>)(p => half.A + more + (half.B * X(p)) + (half.C * Y(p)))).Concat(ends))
                part = part is null ? null : CurvedDistance.Clip(part, side)?.Vertices;
            return part is { Count: > 2 } && part.Any(p => section.Takes(X(p), Y(p), more));
        }
    }

    // The planes of the flat faces of the body, for Past.
    public static IReadOnlyList<PlaneR> Flats(KernelSolid solid, Func<FaceTag, Rational?> curved)
        => [.. solid.Polygons.Where(piece => curved(piece.Tag) is null).Select(piece => piece.Plane).Distinct()];

    // How far the true circle can go past the facet. Where the facet ends on a flat face with a small angle, as at a shallow groove, the circle
    // meets the face farther away: the bulge divided by the sine of the angle, and never more than one chord. The face can be any flat face of the
    // body: one of the two faces, a face across an end, or a wall beside the cut.
    public static Rational Past(KernelPolygon piece, Rational bulge, IReadOnlyList<PlaneR> flats)
    {
        var past = bulge;
        foreach (var face in flats.Where(face => piece.Vertices.Any(vertex => face.Side(vertex) == 0)))
        {
            var sine = Rational.FromDouble(Root(Unit(piece.Plane.Normal).Cross(Unit(face.Normal))));
            past = new[] { past, bulge / (sine > LeastSine ? sine : LeastSine) }.Max();
        }

        return past;
    }

    // A face across an end of the edge. It has the rounding of a turned body.
    private bool Across(KernelPolygon piece, Vector3R end, Vector3R outward)
    {
        var along = End - Start;
        var length = along.Dot(along);
        return Same(piece.Plane.Normal, outward) && piece.Vertices.All(vertex => (vertex - end).Dot(along) is var gap && gap * gap <= Tolerance * Tolerance * length * length);
    }

    private bool Meets(SquareEdge other) => Start == other.Start || Start == other.End || End == other.Start || End == other.End;

    private static List<KernelPolygon> Face(KernelSolid solid, FaceTag tag) => [.. solid.Polygons.Where(polygon => polygon.Tag == tag)];

    // The sides of the pieces of a face that are on the plane of the other face.
    private static List<(Vector3R From, Vector3R To, KernelPolygon Piece)> Sides(List<KernelPolygon> pieces, PlaneR other, Vector3R line)
    {
        var sides = new List<(Vector3R From, Vector3R To, KernelPolygon Piece)>();
        foreach (var piece in pieces)
        {
            for (var i = 0; i < piece.Vertices.Count; i++)
            {
                var (p, q) = (piece.Vertices[i], piece.Vertices[(i + 1) % piece.Vertices.Count]);
                if (other.Side(p) == 0 && other.Side(q) == 0)
                    sides.Add(line.Dot(p) < line.Dot(q) ? (p, q, piece) : (q, p, piece));
            }
        }

        return sides;
    }

    // The sides as separate parts of the line: two sides that touch are one part.
    private static List<(Rational From, Rational To)> Joined(List<(Vector3R From, Vector3R To, KernelPolygon Piece)> sides, Vector3R line)
    {
        var parts = new List<(Rational From, Rational To)>();
        foreach (var (from, to) in sides.Select(side => (From: line.Dot(side.From), To: line.Dot(side.To))).OrderBy(side => side.From))
        {
            if (parts.Count > 0 && from <= parts[^1].To)
                parts[^1] = (parts[^1].From, to > parts[^1].To ? to : parts[^1].To);
            else
                parts.Add((from, to));
        }

        return parts;
    }

    private static bool Near(Rational? value, Rational whole)
        => value is { } known && known > whole * (Rational.One - Tolerance) && known < whole * (Rational.One + Tolerance);

    // True when the two directions are square to each other.
    private static bool Small(Rational dot, Vector3R a, Vector3R b) => dot * dot <= Tolerance * Tolerance * a.Dot(a) * b.Dot(b);

    private static bool Same(Vector3R a, Vector3R b)
    {
        var across = a.Cross(b);
        return a.Dot(b).Sign > 0 && across.Dot(across) <= Tolerance * Tolerance * a.Dot(a) * b.Dot(b);
    }

    private static bool Behind(Vector3R way, Vector3R normal)
    {
        var dot = way.Dot(normal);
        return dot.Sign <= 0 || Small(dot, way, normal);
    }

    private static double Root(Vector3R v) => Math.Sqrt(v.Dot(v).ToDouble());

    // The unit of a direction. The largest part becomes 1 first, so a direction on an axis is exact.
    private static Vector3R Unit(Vector3R v)
    {
        var largest = new[] { v.X, v.Y, v.Z }.Select(part => part.Sign < 0 ? -part : part).Max();
        var scaled = v * (Rational.One / largest);
        return scaled * (Rational.One / Rational.FromDouble(Root(scaled)));
    }
}
