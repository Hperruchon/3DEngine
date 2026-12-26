using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Drawing;
using Design.Kernel;
using Design.Making;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0816 item 3 (row B7.3, TASK-1644): the face on the plate of each part with layers. StartFace has the rule. This class gives it the faces of the body and how
// far a round face can come under them. A file of triangles does not say which of its faces is round, so it has no sure face.
internal sealed class PlateFaces
{
    private readonly Dictionary<Guid, CheckInterferenceQueryHandler.Part?> _bodies;
    private readonly Dictionary<Guid, IReadOnlyDictionary<FaceTag, SideCurve>?> _curves;
    private readonly Dictionary<Guid, MadePart> _found = [];
    private readonly Dictionary<KernelSolid, RoundFaces> _round = new(ReferenceEqualityComparer.Instance);

    // It reads the Document. On does not.
    public PlateFaces(Document document, IGeometryBackend backend, IEnumerable<MadePart> parts)
    {
        var layered = parts.Where(part => part is { Layered: true, Bought: false }).Select(part => part.BodyId).ToHashSet();
        _bodies = document.Bodies.Where(body => layered.Contains(body.Handle.Id)).ToDictionary(body => body.Handle.Id, body => CheckInterferenceQueryHandler.Prepare(document, backend, body).Part);
        _curves = GapLimit.Curves(document, _bodies.Values.OfType<CheckInterferenceQueryHandler.Part>());
    }

    // The part with its face on the plate, and with the direction of this face when nobody typed one. Another part comes back as it is.
    public MadePart On(MadePart part)
    {
        if (!_bodies.TryGetValue(part.BodyId, out var body))
            return part;
        if (!_found.TryGetValue(part.BodyId, out var known))
            _found.Add(part.BodyId, known = Find(part, body));
        return known;
    }

    // The round faces of a part. A question reads them two times, and they take long for a ball.
    public RoundFaces RoundOf(KernelSolid solid, IReadOnlyDictionary<FaceTag, SideCurve>? curves)
    {
        if (!_round.TryGetValue(solid, out var faces))
            _round.Add(solid, faces = new RoundFaces(solid, curves));
        return faces;
    }

    private MadePart Find(MadePart part, CheckInterferenceQueryHandler.Part? body)
    {
        var calculated = part.Down is null;
        if (body is not { Solid: { } solid, Pieces: <= CheckInterferenceQueryHandler.PieceLimit } || _curves.GetValueOrDefault(part.BodyId) is not { } curves)
            return part.On(new PlateFace(part.BodyId, null, 0, calculated, MakingReason.NoPlateFace), null);
        var tags = new List<FaceTag>();
        var numbers = new Dictionary<FaceTag, (int Number, bool IsFlat)>();
        var pieces = new List<SurfacePiece>(solid.Polygons.Count);
        foreach (var polygon in solid.Polygons)
        {
            if (!numbers.TryGetValue(polygon.Tag, out var face))
            {
                numbers.Add(polygon.Tag, face = (tags.Count, !RoundFaces.IsRound(solid, curves, polygon.Tag)));
                tags.Add(polygon.Tag);
            }

            pieces.Add(Piece(polygon, face.Number, face.IsFlat));
        }

        double Highest(int piece, (double X, double Y, double Z) direction, double plate) => Top(solid.Polygons[piece], RoundOf(solid, curves), curves, new(direction.X, direction.Y, direction.Z), plate);
        var found = part.Down is { } typed ? StartFace.On(pieces, (typed.X, typed.Y, typed.Z), Highest) : StartFace.Of(pieces, Highest);
        if (found is null)
            return part.On(new PlateFace(part.BodyId, null, 0, calculated, MakingReason.NoPlateFace), null);
        var unknown = found.Unknown is { } round ? tags[round] : Hidden(curves, numbers.ContainsKey, solid, new(found.Down.X, found.Down.Y, found.Down.Z));
        var plate = new PlateFace(part.BodyId, Reference(tags[found.Face]), found.Area, calculated, unknown is null ? null : MakingReason.NoPlateFace)
        {
            UnknownFace = unknown is { } under ? Reference(under) : null,
        };
        return part.On(plate, unknown is null ? new FlatGap.Point(found.Down.X, found.Down.Y, found.Down.Z) : null);
    }

    // A round face with no facet on the body, because all of them are inside. Its true surface can come under the plate.
    private static FaceTag? Hidden(IReadOnlyDictionary<FaceTag, SideCurve> curves, Func<FaceTag, bool> isSeen, KernelSolid solid, FlatGap.Point down)
    {
        var plate = solid.Polygons.Max(polygon => polygon.Vertices.Max(vertex => FlatGap.Point.Of(vertex).Dot(down)));
        foreach (var (tag, curve) in curves)
        {
            if (!isSeen(tag) && ComesUnder(curve, down, plate, RoundGap.FacetDepth(curve, [])))
                return tag;
        }
        return null;
    }

    // The surface of a body, with no word about which of its faces is round.
    public static IReadOnlyList<SurfacePiece> PiecesOf(KernelSolid solid) => [.. solid.Polygons.Select(polygon => Piece(polygon, 0, true))];

    private static SurfacePiece Piece(KernelPolygon polygon, int face, bool isFlat)
    {
        var normal = FlatGap.Face.Of([polygon]).Normal;
        return new([.. polygon.Vertices.Select(FlatGap.Point.Of).Select(at => (at.X, at.Y, at.Z))], (normal.X, normal.Y, normal.Z), face, isFlat);
    }

    private static DatumReference Reference(FaceTag tag) => new(tag.Feature, tag.Element, tag.Item);

    // The greatest height that the true surface of one round piece can have.
    private static double Top(KernelPolygon facet, RoundFaces faces, IReadOnlyDictionary<FaceTag, SideCurve> curves, FlatGap.Point up, double plate)
    {
        var points = facet.Vertices.Select(FlatGap.Point.Of).ToList();
        var top = points.Max(point => point.Dot(up));
        if (faces.Out(facet) is not (> 0 and var reach))
            return top;
        var piece = new NearestPoints.Piece(facet.Vertices);
        if (curves.GetValueOrDefault(facet.Tag) is not { } curve || RoundFaces.Turns(curve, piece) is null)
            return top + reach;
        var (from, radius) = (FlatGap.Point.Of(curve.Base), curve.Radius.ToDouble());

        // A round face can come out of a flat face by less than its facets show. All its facets are then behind the flat face here. A deeper one has a facet that comes out.
        if (ComesUnder(curve, up, plate, reach))
            return Lowest(curve, up);
        if (curve.Kind == SideCurveKind.Sphere)
            return Math.Min(top + reach, from.Dot(up) + radius);

        // The rim of a wall that stands on the plate has its true height, because its faces go only to the sides. A cut across it has a longer reach. The rim of a cone
        // has two points of a facet at one height.
        var axis = FlatGap.Point.Unit(FlatGap.Point.Of(curve.Axis));
        var (along, cross) = (axis.Dot(up), axis.Cross(up));
        var stands = Math.Sqrt(cross.Dot(cross)) <= CheckMakingQueryHandler.NoTilt && reach <= RoundGap.FacetDepth(curve, [piece]) * (1 + 1e-9);
        if (stands && (curve.Kind == SideCurveKind.Cylinder || points.Count(point => point.Dot(up) >= top - FitTable.OnLimit) > 1))
            return top;
        if (curve.Kind == SideCurveKind.Cone)
            return top + reach;

        // A cylinder that lies on the plate, such as a round edge, does not go lower than its lowest line.
        var way = points.Max(point => point.Less(from).Dot(axis) * along) + (reach * Math.Abs(along));
        return Math.Min(top + reach, from.Dot(up) + way + (radius * Math.Sqrt(Math.Max(0, 1 - (along * along)))));
    }

    // True when a round face can come under the plate behind its facets. When the whole face goes deeper than the depth of a facet and no facet shows it, a cut took
    // a part of it away, and the curve does not say where the rest ends. Two faces are the exception: a face that stands on the plate goes only to the sides, and
    // an arc that lies along the plate is only a part of its turn.
    private static bool ComesUnder(SideCurve curve, FlatGap.Point up, double plate, double depth)
    {
        var lowest = Lowest(curve, up);
        if (lowest <= plate + FitTable.OnLimit)
            return false;
        if (lowest <= plate + depth)
            return true;
        if (curve.Kind == SideCurveKind.Sphere)
            return !curve.IsArc;
        var axis = FlatGap.Point.Unit(FlatGap.Point.Of(curve.Axis));
        var cross = axis.Cross(up);
        return Math.Sqrt(cross.Dot(cross)) > CheckMakingQueryHandler.NoTilt && !(curve.IsArc && Math.Abs(axis.Dot(up)) <= CheckMakingQueryHandler.NoTilt);
    }

    // The greatest height of a whole round face. A cone has its tip at the end of its axis.
    private static double Lowest(SideCurve curve, FlatGap.Point up)
    {
        var (from, radius) = (FlatGap.Point.Of(curve.Base).Dot(up), curve.Radius.ToDouble());
        if (curve.Kind == SideCurveKind.Sphere)
            return from + radius;
        var (axis, cross) = (FlatGap.Point.Of(curve.Axis).Dot(up), FlatGap.Point.Unit(FlatGap.Point.Of(curve.Axis)).Cross(up));
        var side = radius * Math.Sqrt(cross.Dot(cross));
        return curve.Kind == SideCurveKind.Cone ? Math.Max(from + side, from + axis) : from + side + Math.Max(0, axis);
    }
}
