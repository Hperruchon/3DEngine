using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Mechanics;

// One load case of a part: the forces on its faces, and its own mass. Source is the joint of the force, or null for the middle of the face.
internal sealed record PartLoad(double? Time, IReadOnlyList<PartForce> Forces, Vector3D WeightNPerKg, Vector3D? TurnRate);

// ADR-0837 item 2 (row S8.10, TASK-1674): the loads of one part at each instant of a motion. Each joint follows its orders: a motor that is late or too weak is the subject of
// CheckMotion. Mass is the high mass of the part. When a cause stops the calculation, Loads is empty and Reason names the cause.
internal sealed record MotionOnPart(IReadOnlyList<PartLoad> Loads, double MassKg, string? Reason)
{
    // Two corners of the orders have this many steps between them (choice). The place, the speed and the acceleration of an order change evenly between its corners.
    private const int Steps = 8;

    public static MotionOnPart Of(Machine machine, MotionOrders orders, int part, bool isHeld, CancellationToken stop)
    {
        static MotionOnPart None(string reason) => new([], 0, reason);
        if (orders.Fault is { } fault)
            return None(fault);
        if (orders.Switches)
            return None(MotionOrders.Switched);
        if (orders.Notes.Where(note => note.Word != Verdict.Good).Select(note => note.Reason).FirstOrDefault() is { } unsure)
            return None(unsure);
        if (machine.Parts[part].High is not { Mass: > 0 } mass || machine.Linked(its => its.High) is not { } linked)
            return None(StrengthWords.MassMissing);

        var instants = new List<MachineInstant>();
        double[] corners = [.. orders.Joints.Values.SelectMany(order => order.Instants).Append(0).Append(orders.End).Where(time => time >= 0 && time <= orders.End).Distinct().Order()];
        var all = machine.Joints.Select((joint, at) => orders.Joints.GetValueOrDefault(at) ?? JointOrder.Hold(joint.Now)).ToList();
        var status = machine.Parts.Min(its => its.Status);
        // A motion with no order is one instant: nothing changes.
        if (corners.Length == 1)
            corners = [0, 0];
        foreach (var (from, to) in corners.Zip(corners.Skip(1)))
            // The acceleration jumps at a corner, so the corner is there two times: once from each side.
            for (var step = 0; step <= (to > from ? Steps : 0); step++)
            {
                stop.ThrowIfCancellationRequested();
                var time = step == Steps ? to : from + (to - from) * step / Steps;
                var wanted = all.ConvertAll(order => order.Wanted(time, (from + to) / 2));
                if (wanted.Contains(null))
                    return None(StrengthWords.ForceNotKnown);
                JointMotion[] motions = [.. wanted.Select(motion => motion!.Value)];
                instants.Add(new(time, linked.Bodies(motions), [.. linked.Forces(motions, []).SelectMany(joint => new[] { joint.Drive, joint.Reaction })], status));
            }

        if (PartForces.Of(part, mass.Centre, instants) is not { Status: > ValueState.Unconfirmed } forces)
            return None(StrengthWords.ForceNotKnown);
        // The hold of a held body is not a joint: the held faces of the question take its place.
        var holds = machine.Joints.Where(joint => joint.JointId is null).Select(joint => joint.Link.Id).ToHashSet();
        return new([.. forces.All.Select(instant => new PartLoad(instant.Time, [.. instant.Forces.Where(force => !holds.Contains(force.Source))],
            isHeld ? machine.Gravity : default, isHeld ? null : instant.TurnRate))], mass.Mass, null);
    }
}
