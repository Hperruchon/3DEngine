using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Core.Mechanics;

// One instant of a motion, in s: where the bodies are and what pushes them. Forces has the joints, the contacts, the air and the springs. The weight is not in it: a free part turns and
// flies with it, and it gives no stress there. Status: the weakest state of all that moves the machine, such as a spring or a friction. A joint force does not have that state itself.
public sealed record MachineInstant(double Time, IReadOnlyList<BodyMotion> Bodies, IReadOnlyList<ForceRecord> Forces, ValueState Status)
{
    // The middle of a step of a machine, where its forces are. outside: what is not a joint, at this instant. Null when a joint came to its stop: nobody calculates the force of a shock.
    public static MachineInstant? Of(LinkedParts machine, StepResult step, IEnumerable<ForceRecord> outside)
    {
        if (step.Shocks.Length > 0)
            return null;
        var (start, end) = (step.Start, step.End);
        JointMotion[] middle = [.. start.Values.Select((value, joint) => new JointMotion((value + end.Values[joint]) / 2, (start.Speeds[joint] + end.Speeds[joint]) / 2, 0))];
        return new((start.Time + end.Time) / 2, machine.Bodies(middle), [.. step.Forces.SelectMany(joint => new[] { joint.Drive, joint.Reaction }), .. outside], step.Status);
    }
}

// What one joint or one contact does to a part, in the frame of the part: the load of a face of it (docs/design/sheets/resistance.md, section B4). Moment is about Place.
public sealed record PartForce(string Source, Vector3D PlaceMm, Vector3D ForceN, Vector3D MomentNmm);

// TurnRate: how the part turns, in rad/s in its own frame. The mass of the part and this number give the forces of its own mass.
public sealed record PartInstant(double Time, Vector3D TurnRate, IReadOnlyList<PartForce> Forces);

// The instants of a motion that a strength check calculates for one part (section B4, ADR-0832). Status is the weakest state of the whole motion and of all forces of the part.
public sealed record PartForces(IReadOnlyList<PartInstant> Instants, ValueState Status)
{
    private const double MmPerM = 1000;

    // Each instant of the motion. Instants are those for the stress, and they can miss the one with the largest bend: a moment about the centre of mass is not the one at a support.
    public required IReadOnlyList<PartInstant> All { get; init; }

    // centre: the centre of mass of the part, in m in its frame. For each measure of an instant, the first instant with the largest number stays: at most ten instants. The operations have
    // one result on each device, so the instants are the same there. Null when nobody knows one force at one instant, since this instant can be the worst one.
    public static PartForces? Of(int part, Vector3D centre, IReadOnlyList<MachineInstant> motion)
    {
        var status = ValueState.Standard;
        var instants = new List<PartInstant>();
        var most = new List<(double Size, int Instant)>();
        foreach (var instant in motion)
        {
            var body = instant.Bodies[part];
            status = instant.Status < status ? instant.Status : status;
            var toPart = body.Turn.Inverse();
            var forces = new List<PartForce>();
            foreach (var record in instant.Forces.Where(record => record.Body == part || record.Against == part))
            {
                status = record.Status < status ? record.Status : status;
                // The other body receives the opposite force and the opposite moment, at the same place of the world.
                var (on, side) = (instant.Bodies[record.Body], record.Body == part ? 1 : -1);
                var place = record.Body == part ? record.Point : toPart * (on.Position + on.Turn * record.Point - body.Position);
                forces.Add(new(record.Source, place * MmPerM, toPart * record.Force * side, toPart * record.Moment * (side * MmPerM)));
            }
            // The two forces of one joint are one load.
            forces = [.. forces.GroupBy(force => (force.Source, force.PlaceMm)).Select(same => new PartForce(same.Key.Source, same.Key.PlaceMm,
                Sum(same.Select(force => force.ForceN)), Sum(same.Select(force => force.MomentNmm))))];
            instants.Add(new(instant.Time, toPart * body.TurnRate, forces));

            var sizes = Sizes(instants[^1], centre * MmPerM);
            if (status == ValueState.Unknown || !sizes.All(double.IsFinite))
                return null;
            for (var size = 0; size < sizes.Length; size++)
                if (most.Count == size)
                    most.Add((sizes[size], 0));
                else if (sizes[size] > most[size].Size)
                    most[size] = (sizes[size], instants.Count - 1);
        }
        return motion.Count == 0 ? null : new([.. most.Select(one => one.Instant).Distinct().Order().Select(instant => instants[instant])], status) { All = instants };
    }

    // Each component of the forces and of the moments about the centre, and the sum of the forces. Two opposite forces pull the part, so the signs do not count. Then the three
    // accelerations: the force that is left, the moment that is left, and the turn.
    private static double[] Sizes(PartInstant instant, Vector3D centreMm)
    {
        var forces = instant.Forces.Select(force => force.ForceN).ToList();
        var moments = instant.Forces.Select(force => force.MomentNmm + (force.PlaceMm - centreMm).Cross(force.ForceN)).ToList();
        return [.. Components(forces), .. Components(moments), forces.Sum(force => force.Length()), Sum(forces).Length(), Sum(moments).Length(), instant.TurnRate.Length()];

        static double[] Components(List<Vector3D> vectors) => [vectors.Sum(vector => Math.Abs(vector.X)), vectors.Sum(vector => Math.Abs(vector.Y)), vectors.Sum(vector => Math.Abs(vector.Z))];
    }

    private static Vector3D Sum(IEnumerable<Vector3D> vectors) => vectors.Aggregate(new Vector3D(0, 0, 0), (sum, vector) => sum + vector);
}
