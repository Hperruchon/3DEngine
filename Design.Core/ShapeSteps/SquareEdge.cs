using static System.FormattableString;
using Design.Contracts.Geometry;
using Design.Core.Commands;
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

    // The part of the size that must stay on each face beside the cut, so a face never ends exactly at the cut.
    private static readonly Rational Room = Rational.One + new Rational(1, 1 << 20);

    // A tool goes this part of the size outside the body, so none of its faces is on a face of the body.
    private const int MarginPart = 64;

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

    // Item 5: the reason, with its code, that a cut of the size on each of these edges of the solid is not in the law, or null. Curved gives the
    // names of the faces of a curve of the design, because a short arc can have one flat facet only.
    public static (string Code, string Message)? Fault(KernelSolid solid, IReadOnlyList<SquareEdge> edges, double size, Func<FaceTag, bool> curved)
    {
        ArgumentNullException.ThrowIfNull(solid);
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(curved);
        foreach (var edge in edges)
        {
            if ((edge.OneEdge(curved) ?? edge.EndFault(solid, edge.Start, -edge.Along, curved) ?? edge.EndFault(solid, edge.End, edge.Along, curved) ?? edge.RoomFault(solid, size)) is { } fault)
                return fault;
        }

        // Two edges with no common corner: a little more than the two cuts must stay apart.
        var wide = Rational.FromDouble(size) * Room;
        for (var i = 0; i < edges.Count; i++)
        {
            for (var j = i + 1; j < edges.Count; j++)
            {
                if (!edges[i].Meets(edges[j]) && PlanarBoolean.Intersect(edges[i].Prism(wide, Rational.Zero), edges[j].Prism(wide, Rational.Zero)) is not null)
                    return (DiagnosticCodes.EdgeNoRoom, Invariant($"The cuts of {size} mm on the edges '{edges[i].Name}' and '{edges[j].Name}' need more than the body has between them."));
            }
        }

        // No other face of the body comes into the cut or its margin, so the tool takes exactly the matter between the two faces.
        foreach (var edge in edges)
        {
            if (edge.OtherFace(solid, size))
                return (DiagnosticCodes.EdgeNoRoom, Invariant($"Another part of the body, or a hollow, is in the way of a cut of {size} mm on the edge '{edge.Name}'."));
        }

        return null;
    }

    // Item 6: the solid that the cut takes away: the triangle of the size beside the edge, with the margin outside the body. The face of the
    // cut has the name of the edge, with the feature and the element of the step.
    public KernelSolid Tool(Guid feature, string element, double size)
        => Prism(Rational.FromDouble(size), Margin(size)).Retagged(tag => tag.Item == Cut ? new FaceTag(feature, element, Name.Item) : new FaceTag(feature, "tool"));

    // Item 6: the same tool for the backend.
    public ExtrudeParameters Backend(double size)
    {
        var margin = size / MarginPart;
        return new ExtrudeParameters(
            [(-margin, -margin), (size + margin, -margin), (-margin, size + margin)], Length + (2 * margin),
            (Start - (Along * Rational.FromDouble(margin))).ToDoubles(), In1.ToDoubles(), In2.ToDoubles(), Along.ToDoubles());
    }

    private static Rational Margin(double size) => Rational.FromDouble(size / MarginPart);

    // The item of the side of the prism that the cut leaves on the body.
    private static readonly Guid Cut = new("4c1f0e6b-93d2-4a57-8e0b-6a7d25c3f918");

    // The triangle with the corners 0, size and size on the two faces, moved out by the margin on each side but the one of the cut.
    private KernelSolid Prism(Rational size, Rational margin)
        => KernelSolid.Extrude(
            Guid.Empty,
            [new(-margin, -margin, Guid.Empty), new(size + margin, -margin, Cut), new(-margin, size + margin, Guid.Empty)],
            Start - (Along * margin), In1, In2, End - Start + (Along * (margin * 2)), Rational.One);

    // An edge of two flat faces that are square to each other, with the matter in one quarter around it.
    private (string Code, string Message)? OneEdge(Func<FaceTag, bool> curved)
    {
        if (curved(Name.First) || curved(Name.Second))
            return (DiagnosticCodes.EdgeInvalid, $"The face '{(curved(Name.First) ? Name.First : Name.Second)}' of the edge '{Name}' is curved.");
        if (In1.Dot(Second.Normal).Sign > 0)
            return (DiagnosticCodes.EdgeInvalid, $"'{Name}' is an inside edge: the matter is on three sides of it.");
        return Small(First.Normal.Dot(Second.Normal), First.Normal, Second.Normal)
            ? null
            : (DiagnosticCodes.EdgeCorner, $"The two faces of the edge '{Name}' are not square to each other.");
    }

    // One end of the edge: the matter there must be the inside of one square corner. So each piece of the body at the point is on one of the two
    // faces or on the plane across the edge, and it stays on the inner side of the three.
    private (string Code, string Message)? EndFault(KernelSolid solid, Vector3R point, Vector3R outward, Func<FaceTag, bool> curved)
    {
        var pieces = solid.Polygons.Where(piece => piece.Plane.Side(point) == 0 && HoleTool.Inside(piece, point)).ToList();
        var (x, y, z) = point.ToDoubles();
        var at = Invariant($"At the end ({x}, {y}, {z}) of the edge '{Name}'");
        if (pieces.FirstOrDefault(piece => curved(piece.Tag) || MeasureTarget.IsCurved(solid, piece.Tag)) is { } arc)
            return (DiagnosticCodes.EdgeInvalid, $"{at}, the body goes on with the curved face '{arc.Tag}'.");
        if (GoesOn(First, In1) && GoesOn(Second, In2))
            return (DiagnosticCodes.EdgeInvalid, $"{at}, the edge goes on between faces with other names, because two features have a face on one plane. One name gives a part of the edge only.");
        Vector3R[] normals = [First.Normal, Second.Normal, outward];
        return pieces.All(piece => normals.Any(normal => Same(piece.Plane.Normal, normal)) && piece.Vertices.All(vertex => normals.All(normal => Behind(vertex - point, normal))))
            ? null
            : (DiagnosticCodes.EdgeCorner, $"{at}, the corner is not one outside corner of three square faces.");

        bool GoesOn(PlaneR plane, Vector3R inward) => pieces.Any(piece => piece.Plane == plane && piece.Vertices.Any(vertex => (vertex - point).Dot(outward).Sign > 0) && piece.Vertices.All(vertex => Behind(vertex - point, -inward)));
    }

    // Each of the two faces has more than the size beside the whole edge. Two faces with two names on one plane count as one.
    private (string Code, string Message)? RoomFault(KernelSolid solid, double size)
    {
        var wide = Rational.FromDouble(size) * Room;
        var along = End - Start;
        foreach (var (plane, tag, inward) in new[] { (First, Name.First, In1), (Second, Name.Second, In2) })
        {
            var strip = along.Cross(inward * wide).Dot(plane.Normal);
            var (length, width) = (along.Dot(along), inward.Dot(inward) * wide);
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
                return (DiagnosticCodes.EdgeNoRoom, Invariant($"The face '{tag}' does not have more than {size} mm beside the whole edge '{Name}'."));
        }

        return null;
    }

    // True when a face of the body, other than the two faces and the faces across the two ends, comes into the cut or into the margin on any side
    // of it. A volume cannot say this: a hollow that touches the cut, or a very small one inside it, changes no digit of the sum.
    private bool OtherFace(KernelSolid solid, double size)
    {
        var (margin, wide, along) = (Margin(size), Rational.FromDouble(size) * Room, End - Start);
        var (length, squared1, squared2) = (along.Dot(along), In1.Dot(In1), In2.Dot(In2));
        var beyond = margin * Along.Dot(along);
        var exact = Rational.FromDouble(size);
        Rational X(Vector3R p) => (p - Start).Dot(In1) / squared1;
        Rational Y(Vector3R p) => (p - Start).Dot(In2) / squared2;
        Func<Vector3R, Rational>[] around = [p => X(p) + margin, p => Y(p) + margin, p => (p - Start).Dot(along) + beyond, p => length + beyond - (p - Start).Dot(along)];

        // The tool itself, whose slope goes on outside the two faces, and the margin behind the cut, between the two faces only: a face can end just
        // after the size.
        Func<Vector3R, Rational>[] tool = [.. around, p => exact - X(p) - Y(p)];
        Func<Vector3R, Rational>[] behind = [.. around, p => wide - X(p), p => wide - Y(p), p => exact + margin - X(p) - Y(p)];
        return solid.Polygons.Any(piece => piece.Plane != First && piece.Plane != Second && !Across(piece, End, Along) && !Across(piece, Start, -Along) && (Comes(piece, tool) || Comes(piece, behind)));

        bool Comes(KernelPolygon piece, Func<Vector3R, Rational>[] sides)
        {
            IReadOnlyList<Vector3R>? part = piece.Vertices;
            foreach (var side in sides)
                part = part is null ? null : CurvedDistance.Clip(part, side)?.Vertices;
            return part is { Count: > 2 };
        }

        // The faces across an end have the rounding of a turned body.
        bool Across(KernelPolygon piece, Vector3R end, Vector3R outward)
            => Same(piece.Plane.Normal, outward) && piece.Vertices.All(vertex => (vertex - end).Dot(along) is var gap && gap * gap <= Tolerance * Tolerance * length * length);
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
