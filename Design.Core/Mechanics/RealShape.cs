using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Kernel;
using Design.Mechanics;
using Design.Mechanics.Ground;

namespace Design.Core.Mechanics;

// The shape with which a body touches, in m. With no shape, Word says why (MachineWords), and Face is the name of
// the face that the method does not know.
internal sealed record RealShape(SolidShape? Shape, string? Word = null, string? Face = null, IReadOnlyList<IReadOnlyList<ShapeRound>>? Around = null)
{
    // The direction of the axle of a wheel that a person gave.
    public Vector3D? Axle { get; init; }

    // The kernel rounds the corners of a round face. They are this near to their circle, in m.
    private const double OnCircle = 1e-8;

    // From the mass centre and in the axes of the shape. The centre is the mass centre, in m, in the frame of the shape.
    public static RealShape Of(Document document, IGeometryBackend backend, BodyRecord body, Vector3D centre)
    {
        var (turn, start) = PlaceOf(body);
        var back = turn.Inverse();
        return Read(document, backend, body, way => back * way, corner => back * (corner - start) - centre, way => way, at => at - centre);
    }

    // At its place in the project and in the axes of the project.
    public static RealShape InProject(Document document, IGeometryBackend backend, BodyRecord body)
    {
        var (turn, start) = PlaceOf(body);
        return Read(document, backend, body, way => way, corner => corner, way => turn * way, at => turn * at + start);
    }

    // As InProject, with the faces of the body itself. A ball or a wheel that a person gave is a part of the body, and the rest of the body can touch before it.
    public static RealShape FacesInProject(Document document, IGeometryBackend backend, BodyRecord body) => Faces(document, backend, body, null, way => way, corner => corner);

    // The places of each face, with no shape, for a question that only needs places with the body between them: a part of a ball is the whole ball, and a cut round side has its whole circles.
    public static RealShape AroundInProject(Document document, IGeometryBackend backend, BodyRecord body) => Faces(document, backend, body, null, way => way, corner => corner, isAround: true);

    private static (UnitQuaternion Turn, Vector3D Start) PlaceOf(BodyRecord body)
    {
        var place = Placements.Of(body);
        var length = Math.Sqrt(place.Qw * place.Qw + place.Qx * place.Qx + place.Qy * place.Qy + place.Qz * place.Qz);
        return (new(place.Qw / length, place.Qx / length, place.Qy / length, place.Qz / length), new Vector3D(place.Dx, place.Dy, place.Dz) * 1e-3);
    }

    // The shape that a person gave takes the place of the faces. Way and at change a direction and a place of the project, and ownWay and ownAt those of the frame of the shape.
    private static RealShape Read(Document document, IGeometryBackend backend, BodyRecord body, Func<Vector3D, Vector3D> way, Func<Vector3D, Vector3D> at, Func<Vector3D, Vector3D> ownWay, Func<Vector3D, Vector3D> ownAt)
    {
        var (given, _, isCurrent) = ContactShapeResults.Of(document, body);
        if (!isCurrent)
            return new(null, MachineWords.OldContactShape);
        if (given is { Centre: { } centre, Radius: { } radius })
        {
            var middle = ownAt(new Vector3D(centre.X, centre.Y, centre.Z) * 1e-3);
            if (given is not { Axis: { } axle, Width: { } width })
                return new(new SolidShape([], [], [new(given.Kind, middle, radius * 1e-3)]));
            var along = ownWay(new Vector3D(axle.X, axle.Y, axle.Z).Unit());
            var half = along * (width * 0.5e-3);

            // The side between the two rims is a curved face too: a rail or another round part can touch it.
            return new(new SolidShape([], [], [new(given.Kind, middle - half, radius * 1e-3, along), new(given.Kind, middle + half, radius * 1e-3, along)],
                [new(given.Kind, middle, new Vector3D(width * 0.5e-3, radius * 1e-3, 0).Length() + OnCircle)])) { Axle = along };
        }

        return Faces(document, backend, body, given, way, at);
    }

    private static RealShape Faces(Document document, IGeometryBackend backend, BodyRecord body, ContactShapeRecord? given, Func<Vector3D, Vector3D> way, Func<Vector3D, Vector3D> at, bool isAround = false)
    {
        if (body.OwnFault() is not null || CheckInterferenceQueryHandler.Prepare(document, backend, body).Part is not { } part)
            return new(null, MachineWords.ShapeFault);
        var file = part.Solid is null ? CheckInterferenceQueryHandler.Resolve(part).Body : null;

        // Two pieces of one file can go one into the other, and nobody knows then what is inside.
        if (file?.Shells.Count > 0)
            return new(null, MachineWords.MorePieces);
        if ((part.Solid ?? file?.Solid) is not { } whole || Brep.Of(whole) is not { Valid: true } shape)
            return new(null, MachineWords.ShapeFault);

        // The faces are at the place of the body in the project.
        var reading = new Reading(shape, way, at);
        if (part.Solid is { } solid)
        {
            var curves = KernelProjection.Curves(document, part.Id);
            foreach (var tag in shape.Faces.Select(face => face.Tag).Distinct())
            {
                if ((curves.ContainsKey(tag) || MeasureTarget.IsCurved(solid, tag)) && !reading.Add(tag, MeasureTarget.CurveOf(document, part.Id, solid, tag).Curves ?? (isAround ? WholeOf(curves, solid, tag) : null), isAround))
                    return new(null, MachineWords.UnknownFace, tag.ToString());
            }
        }

        if (isAround)
            return new(null, Around: reading.Places());

        // The faces of a file can be the drawing of a round face, if the person did not say that they are flat.
        return new(reading.Shape(asksRound: part.Solid is null && given?.Kind != ContactShapeRecord.Faces));
    }

    // The whole curve of the design of a face that is only a part of it. Null: the face has no curve, or its parts look to two sides.
    private static IReadOnlyList<MeasureCurve.Surface>? WholeOf(IReadOnlyDictionary<FaceTag, SideCurve> curves, KernelSolid solid, FaceTag tag)
    {
        if (!curves.TryGetValue(tag, out var curve))
            return null;
        var inward = solid.Polygons.Where(polygon => polygon.Tag == tag)
            .Select(polygon => curve.Kind == SideCurveKind.Sphere ? polygon.Plane.Normal.Dot(polygon.Vertices[0] - curve.Base).Sign < 0 : MeasureCurve.Bites(polygon, curve.Base, curve.Axis))
            .Distinct().ToArray();
        return inward.Length == 1 ? [new(curve.Kind, curve.Base, curve.Axis, curve.Radius, curve.Base, Inward: inward[0])] : null;
    }

    private static Vector3D Metres(Vector3R of)
    {
        var (x, y, z) = of.ToDoubles();
        return new Vector3D(x, y, z) * 1e-3;
    }

    // Way: a direction of the project, in the frame of the shape. At: a place, in m, from the mass centre.
    private sealed class Reading(Brep of, Func<Vector3D, Vector3D> way, Func<Vector3D, Vector3D> at)
    {
        private readonly Vector3D[] corners = [.. of.Vertices.Select(corner => at(Metres(corner)))];
        private readonly List<ShapeRound> rounds = [];
        private readonly List<ShapeCurve> curves = [];
        private readonly HashSet<int> onCurve = [];

        // A round face becomes its two true circles, or its true ball. The side of a hole keeps its flat faces: they are inside the true hole. False: the face is not known.
        public bool Add(FaceTag tag, IReadOnlyList<MeasureCurve.Surface>? surfaces, bool isAround)
        {
            if (surfaces is null || surfaces.Any(surface => surface.Inward != surfaces[0].Inward))
                return false;
            if (surfaces[0].Inward)
                return isAround || surfaces.All(surface => surface.Kind != SideCurveKind.Sphere);
            var name = tag.ToString();
            if (surfaces is [{ Kind: SideCurveKind.Sphere, Arc: null } ball])
            {
                if (!isAround && of.Faces.Any(face => face.Tag != tag))
                    return false;
                if (!isAround)
                    onCurve.UnionWith(Enumerable.Range(0, corners.Length));
                rounds.Add(new(name, at(Metres(ball.Base)), ball.Radius.ToDouble() * 1e-3));
                return true;
            }
            if (!isAround && surfaces.Any(surface => surface.Arc is not null || surface.Kind == SideCurveKind.Sphere))
                return false;

            var (circles, tips) = (new List<ShapeRound>(), new List<Vector3D>());
            foreach (var surface in surfaces)
            {
                var (first, axis) = (at(Metres(surface.Base)), way(Metres(surface.Axis)));
                var radius = surface.Radius.ToDouble() * 1e-3;
                if (surface.Kind == SideCurveKind.Sphere)
                {
                    rounds.Add(new(name, first, radius));
                    continue;
                }
                var top = surface.Kind == SideCurveKind.Cylinder ? radius : (surface.Top?.ToDouble() ?? 0) * 1e-3;
                circles.Add(new(name, first, radius, axis.Unit()));
                if (top > 0)
                    circles.Add(new(name, first + axis, top, axis.Unit()));
                else
                    tips.Add(first + axis);
                curves.Add(new(name, first + axis * 0.5, new Vector3D(axis.Length() / 2, Math.Max(radius, top), 0).Length() + OnCircle));
            }

            if (isAround)
            {
                rounds.AddRange(circles);
                return true;
            }

            // Each circle is whole: the sides go around it with no gap. A cut in the side leaves a corner that is on no circle, or an end.
            var sides = of.Faces.Where(face => face.Tag == tag).SelectMany(face => face.Loops)
                .SelectMany(loop => loop.Vertices.Select((from, i) => (From: from, To: loop.Vertices[(i + 1) % loop.Vertices.Count]))).ToArray();
            var on = circles.Select(circle => sides.Select(side => side.From).Where(corner => IsOn(circle, corners[corner])).ToHashSet()).ToArray();
            if (sides.Any(side => !on.Any(circle => circle.Contains(side.From)) && !tips.Any(tip => (corners[side.From] - tip).Length() < OnCircle)))
                return false;
            foreach (var circle in on)
            {
                var along = sides.Where(side => circle.Contains(side.From) && circle.Contains(side.To)).ToArray();
                if (circle.Count < 3 || !circle.SetEquals(along.Select(side => side.From)) || !circle.SetEquals(along.Select(side => side.To)))
                    return false;
            }
            rounds.AddRange(circles);

            // A corner on the flat end, inside of the circle, touches no flat face before the circle does.
            for (var corner = 0; corner < corners.Length; corner++)
                if (circles.Any(circle => Math.Abs((corners[corner] - circle.Centre).Dot(circle.Axis!.Value)) < OnCircle && (corners[corner] - circle.Centre).Length() < circle.Radius + OnCircle))
                    onCurve.Add(corner);
            return true;
        }

        // It makes no edge: a body with two corners at one place in double has its places too.
        public IReadOnlyList<IReadOnlyList<ShapeRound>> Places() =>
        [
            .. of.Faces.Select(face => face.Loops.SelectMany(loop => loop.Vertices).Distinct().Select(corner => new ShapeRound(face.Tag.ToString(), corners[corner], 0)).ToArray()),
            .. rounds.GroupBy(round => round.Name).Select(face => face.ToArray()),
        ];

        public SolidShape Shape(bool asksRound) => new(corners, [.. of.Faces.Select(face => new ShapeFace(face.Tag.ToString(), way(Metres(face.Plane.Normal).Unit()).Unit(),
            [.. face.Loops.Select(loop => loop.Vertices)]))], rounds, curves, onCurve, asksRound);

        private static bool IsOn(ShapeRound circle, Vector3D place)
        {
            var height = (place - circle.Centre).Dot(circle.Axis!.Value);
            return Math.Abs(height) < OnCircle && Math.Abs((place - circle.Centre - circle.Axis.Value * height).Length() - circle.Radius) < OnCircle;
        }
    }
}
