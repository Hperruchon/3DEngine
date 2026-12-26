using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Values;

namespace Design.Core.Mechanics;

// One body of the machine. With no shape, Word says why, and Corners are the corners of its box, when it has one. Friction is the one before a slip.
// Beside is null when nobody gave a ball or a wheel for the body.
internal sealed record StanceBody(Guid Id, bool CountsInTheMass, SolidShape? Shape, string? Word, IReadOnlyList<Vector3D> Corners, UnitQuaternion Turn, Vector3D Position,
    string? Pair, string? Surface, LowHigh? Friction, FacesBeside? Beside);

// The faces of a body that are not inside of its given ball or wheel, at their place in the project, in m. The person said that the ball or the wheel touches, and these faces can touch
// before it. With no places, Word says why nobody knows them.
internal sealed record FacesBeside(IReadOnlyList<ShapeRound>? Places, string? Word)
{
    public static FacesBeside? Of(Document document, IGeometryBackend backend, BodyRecord body)
    {
        if (ContactShapeResults.Of(document, body).Shape?.Radius is null || RealShape.InProject(document, backend, body).Shape is not { } given)
            return null;
        var faces = RealShape.AroundInProject(document, backend, body);
        return new(faces.Around is { } around ? given.Beside(around, StandPlaces.Touch) : null, faces.Word);
    }
}

// ADR-0818 (row S7.12): what the check of a machine at rest reads from the project, in the section of the session. The machine is the one of a motion that holds the body and
// has no order. Near names the other bodies that can touch the machine, and Excluded the ones among them that a person took out with the role "excluded".
internal sealed record StanceReading(MachineReading Machine, IReadOnlyList<StanceBody> Bodies, IReadOnlyList<Guid> Near, IReadOnlyList<Guid> Excluded, IReadOnlyList<string> FrictionConditions);

internal static class StanceReader
{
    // Two boxes nearer than this can touch, in m.
    private const double Near = 1e-3;

    // These are about the hold of a motion or about its floor. The check of a machine at rest answers them itself.
    private static readonly string[] NotForHere = [MachineWords.StandsStill, MachineWords.CanTouch, MachineWords.NotHeld, MachineWords.OldContactShape];

    public static StanceReading Begin(Document document, IGeometryBackend backend, BodyRecord root, CancellationToken ct)
    {
        var id = root.Handle.Id;
        var motion = new MotionRecord(id, "stance", "[]", [MakingResults.OriginOf(root)], 0, 0, -1, null, null, null);
        var machine = MachineReader.Begin(document, backend, motion, ct);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var own = machine.Bodies.SelectMany(body => new[] { body.Id, MakingResults.OriginOf(live[body.Id]) }).ToHashSet();
        var every = document.Bodies.SelectMany(body => new[] { body.Handle.Id, MakingResults.OriginOf(body) }).ToHashSet();

        // A fault of another machine of the project says nothing about this one.
        IEnumerable<Guid> BodiesOf(Guid one) => every.Contains(one) ? [one]
            : document.Joints.FirstOrDefault(joint => joint.Id == one) is { } joint ? [joint.ParentBodyId, joint.ChildBodyId] : [];
        machine = machine with
        {
            Findings = [.. machine.Findings.Where(finding => !NotForHere.Contains(finding.Kind)
                && (finding.Ids.SelectMany(BodiesOf).ToList() is var named && (named.Count == 0 || named.Any(own.Contains))))],
        };

        var bodies = new List<StanceBody>();
        var boxes = new List<(Vector3D Low, Vector3D High)?>();
        foreach (var one in machine.Bodies.Select(body => live[body.Id]))
        {
            ct.ThrowIfCancellationRequested();
            var place = Placements.Of(one);
            var length = Math.Sqrt(place.Qw * place.Qw + place.Qx * place.Qx + place.Qy * place.Qy + place.Qz * place.Qz);
            var box = MachineReach.BoxOf(document, backend, one);
            boxes.Add(box);
            var shape = machine.Floor is null ? new(null) : RealShape.Of(document, backend, one, default);
            var contact = machine.Contacts.FirstOrDefault(contact => contact.BodyId == one.Handle.Id);
            bodies.Add(new(one.Handle.Id, one.RoleOrPrint == BodyRecord.Print, shape.Shape, shape.Face is null ? shape.Word : $"{shape.Word} ({shape.Face})",
                box is { } known ? MachineReach.Corners(known) : [], new(place.Qw / length, place.Qx / length, place.Qy / length, place.Qz / length), new Vector3D(place.Dx, place.Dy, place.Dz) * 1e-3,
                contact?.Pair, contact?.Surface, contact?.Start, machine.Floor is null ? null : FacesBeside.Of(document, backend, one)));
        }

        var near = document.Bodies.Where(body => !own.Contains(body.Handle.Id))
            .Where(body => MachineReach.BoxOf(document, backend, body) is not { } box || boxes.Any(mine => mine is not { } known || AreNear(known, box))).ToLookup(body => body.RoleOrPrint == BodyRecord.Excluded, body => body.Handle.Id);
        return new(machine, bodies, [.. near[false]], [.. near[true]], [.. bodies.Select(body => body.Pair).Distinct().SelectMany(pair => SurfaceFriction.Conditions(document, pair)).Distinct()]);
    }

    private static bool AreNear((Vector3D Low, Vector3D High) one, (Vector3D Low, Vector3D High) other)
    {
        static double Gap(double low, double high, double otherLow, double otherHigh) => Math.Max(0, Math.Max(otherLow - high, low - otherHigh));
        return new Vector3D(Gap(one.Low.X, one.High.X, other.Low.X, other.High.X), Gap(one.Low.Y, one.High.Y, other.Low.Y, other.High.Y),
            Gap(one.Low.Z, one.High.Z, other.Low.Z, other.High.Z)).Length() <= Near;
    }
}
