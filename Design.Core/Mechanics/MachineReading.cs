using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Air;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Core.Mechanics;

// Row S3.5, TASK-1631: all that the calculation of one motion reads from its project. The long part has no other source, and MotionInputs gives each member to the key of the result.
// So a member that the key does not have makes a test fail (MotionInputsTests).
internal sealed record MachineReading(
    MotionRecord Motion,
    IReadOnlyList<Guid> Held,
    IReadOnlyList<MachineBody> Bodies,
    IReadOnlyList<MachineJoint> Joints,
    Vector3D Gravity,
    IReadOnlyList<MachineMotor> Motors,
    IReadOnlyList<MachineSpring> Springs,
    IReadOnlyList<MachineTransmission> Transmissions,
    FloorRecord? Floor,
    IReadOnlyList<FloorContact> Contacts,
    IReadOnlyList<MachineFinding> Findings)
{
    // The parts that the orders wait for (ADR-0855).
    public IReadOnlyList<MachineSensor> Sensors { get; init; } = [];

    // Nobody holds the machine, and its first body stands for the held one (ADR-0821).
    public bool IsFree => Motion.HeldBodyIds.Count == 0 && Held.Count > 0;

    public const string NoTypicalMass = "the mass has its sides and no typical value";

    // The long part, after the section: the sums of the masses.
    public Machine Machine(CancellationToken ct)
    {
        // A second call starts from the same findings.
        List<MachineFinding> all = [.. Findings];
        if (Held.Count == 0)
            return new([], [], [], default, [], [], [], all);

        var parts = new List<MachinePart> { new(null, default(BodyMass), default(BodyMass), default(BodyMass), ValueState.Standard, false) };
        foreach (var body in Bodies)
        {
            ct.ThrowIfCancellationRequested();
            parts.Add(Part(body, body.Mass is { } mass ? GetInertiaQueryHandler.Rest(body.Id, mass, ct) : null, MachineReader.Into(all)));
        }

        return new(Held, parts, Joints, Gravity, Motors, Springs, Transmissions, all);
    }

    private static MachinePart Part(MachineBody body, QueryHandlerResult? answer, Find find)
    {
        var (id, hasFault, moves, _, air) = body;
        if (hasFault)
            find(MachineWords.ShapeFault, Verdict.NotVerified, [id]);
        if (answer is null)
        {
            // The part moves with no mass, and it can have one.
            find(MachineWords.NotCounted, moves ? Verdict.Depends : Verdict.Good, [id]);
            return new(id, default(BodyMass), default(BodyMass), default(BodyMass), ValueState.Standard, moves) { Air = air };
        }

        var info = (InertiaInfo)answer.Result!;
        var status = info.State is { } word ? ValueStates.Read(word)!.Value : ValueState.Unknown;
        var (low, value, high) = (Mass(info.MassLow, info.InertiaLow), Mass(info.Mass, info.Inertia), Mass(info.MassHigh, info.InertiaHigh));
        if ((low ?? value ?? high) is null || status <= ValueState.Unconfirmed)
            find(MachineWords.NoMass, Verdict.NotVerified, [id], info.Reasons);
        else if (info.Reasons.Count > 0 || value is null)
            find(MachineWords.MassNotSure, Verdict.Depends, [id], [.. info.Reasons, .. value is null ? new[] { NoTypicalMass } : []]);
        return new(id, low, value, high, status, moves) { Air = air };

        BodyMass? Mass(double? grams, InertiaMatrix? inertia)
            => grams is { } known && inertia is { } about && info.Centre is { } centre
                // No body has an inertia about one line that is larger than the sum of the two others: the shape has a fault that nobody saw.
                && 2 * Math.Max(about.Xx, Math.Max(about.Yy, about.Zz)) <= (about.Xx + about.Yy + about.Zz) * (1 + 1e-9)
                ? new(known / 1000, new Vector3D(centre.X, centre.Y, centre.Z) * 1e-3, new(about.Xx, about.Yy, about.Zz, about.Xy, about.Xz, about.Yz)) : null;
    }
}

// A body of the tree. Mass is null for a body that does not count in the mass because of its role.
internal sealed record MachineBody(Guid Id, bool HasFault, bool Moves, GetInertiaQueryHandler.Inputs? Mass, AirShape? Air);
