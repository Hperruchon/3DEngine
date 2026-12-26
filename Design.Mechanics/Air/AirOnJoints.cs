using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Mechanics.Air;

// Which way the high estimate of the air pushes each joint. Against is against the speed that its order wants, and with the weight when the joint must stand still.
public enum AirPush
{
    Against,
    WithWeight,
    Up,
    Down,
}

// The high estimate of the air on a machine that a person holds, as an effort on each joint (row S3.11, TASK-1697).
//
// Nobody knows the direction of the force, or its place on the part. So each joint gets the largest effort that this force can give it, from any direction
// and at any place in the box of the part, and the efforts of all the parts that the joint carries add up. This is at least the effort of each direction of the sheet.
// The acceleration has the speeds of the moment and the largest acceleration of each order. The caller compares both with its runs: a late motor can be faster.
//
// Parts      the shape of each part, or null when it has none that moves.
// The force is not a value of the machine, so its state does not change a word by itself: the caller compares the words with it and without it.
public sealed class AirOnJoints(LinkedParts linked, IReadOnlyList<AirShape?> parts, IReadOnlyList<JointOrder> orders, AirPush push) : IForceSource
{
    public int StateSize => 0;

    public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces)
    {
        var efforts = new double[orders.Count];
        var turning = linked.SpeedAccelerations(bodies);
        var levers = new double[orders.Count];
        for (var part = 0; part < parts.Count; part++)
        {
            if (parts[part] is not { } shape)
                continue;
            var (body, air) = (bodies[part], medium.At(bodies[part].Position + bodies[part].Turn * shape.Middle, time));
            var (speed, acceleration) = (0.0, 0.0);
            var (own, turn) = turning[part];
            var columns = linked.Columns(bodies, part, body.Position);
            Array.Clear(levers);
            foreach (var corner in shape.Corners)
            {
                // A speed and a lever change evenly in the box, so a corner has the largest one.
                var arm = body.Turn * corner;
                speed = Math.Max(speed, (body.Velocity + body.TurnRate.Cross(arm) - air.Velocity).Length());
                var most = (own + turn.Cross(arm) + body.TurnRate.Cross(body.TurnRate.Cross(arm))).Length();
                for (var joint = 0; joint < columns.Length; joint++)
                {
                    var lever = (columns[joint].Velocity + columns[joint].TurnRate.Cross(arm)).Length();
                    levers[joint] = Math.Max(levers[joint], lever);
                    most += orders[joint].LargestAcceleration * lever;
                }

                acceleration = Math.Max(acceleration, most);
            }

            var force = shape.HighForce(air, speed, acceleration);
            for (var joint = 0; joint < efforts.Length; joint++)
                efforts[joint] += force * levers[joint];
        }

        var weight = linked.WeightOnJoints(bodies);
        for (var joint = 0; joint < efforts.Length; joint++)
        {
            if (!(efforts[joint] > 0))
                continue;
            var speed = push == AirPush.Against ? orders[joint].Wanted(time, time)?.Speed ?? orders[joint].Aim(time, 0, 0, 0) ?? 0 : 0;
            var side = push == AirPush.Down || push != AirPush.Up && (speed != 0 ? speed > 0 : weight[joint] < 0) ? -1 : 1;
            var (link, axis) = linked.JointAt(bodies, joint);
            var effort = axis * (side * efforts[joint]);
            forces.Add(new(link.Child, link.Parent, default, link.Kind == JointKind.Slider ? effort : default, link.Kind == JointKind.Pivot ? effort : default,
                null, null, null, "air", ValueState.Standard));
        }
    }

    public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
    {
    }
}
