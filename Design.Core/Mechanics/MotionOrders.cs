using System.Text.Json;
using Design.Core.Data;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0815 item 2 (row S3.6, TASK-1640): the orders of a motion as one JointOrder for each joint, in rad, m and s.
//
// Joints  the orders by the place of the joint in the list of the machine. A joint with no order is not in it.
// End     the time of the whole motion. A motion that only holds takes 1 s.
// Fault   why the orders give no motion, with the joint of it. FaultWord is Refused when the project shows that the order is impossible, else NotVerified.
// Switches  an order puts a part of the circuit on or off. The calculation of the motion counts no such part.
internal sealed record MotionOrders(IReadOnlyDictionary<int, JointOrder> Joints, double End, string? Fault = null, Guid? FaultJoint = null, Verdict FaultWord = Verdict.NotVerified, bool Switches = false)
{
    public const string TooMany = "the motion has more orders than the calculation reads";
    public const string Twice = "two lines that start together give orders to one joint";
    public const string NoTime = "an order has no time and no speed";
    public const string FreeTurn = "an order asks for a speed with no end, or releases the motor, and the calculation does not do it yet";
    public const string Waits = "the list waits for a sensor, and the calculation of the motion does not count a sensor";
    public const string Switched = "the list puts a part of the circuit on or off, and the calculation of the motion does not count that part";
    public const string OutOfStops = "an order asks for a place that is not between the stops of the joint";
    public const string NoJoint = "an order is for a joint that is not calculated";

    // The parts of an order are copied for each new one, so a long list costs its square.
    private const int MostOrders = 1000;

    // A move is a third of the time faster and faster, a third at one speed and a third slower and slower. Its top speed is this many times its mean speed.
    private const double TopOfMean = 1.5;

    private const double SameTime = 1e-12;
    private const double SamePlace = 1e-9;

    private sealed class FaultException(string reason, Guid? joint, Verdict word = Verdict.NotVerified) : Exception(reason)
    {
        public Guid? Joint => joint;
        public Verdict Word => word;
    }

    // The text of a record is already in its one form (OrderText), so a member that is there can be read.
    public static MotionOrders Of(string text, IReadOnlyList<MachineJoint> joints)
    {
        var found = new Dictionary<int, (JointOrder Order, double End, double Place)>();
        var (count, switches) = (0, false);
        try
        {
            using var parsed = JsonDocument.Parse(text);
            var end = List(parsed.RootElement, 0);
            return new(found.ToDictionary(item => item.Key, item => item.Value.Order), end > 0 ? end : 1, Switches: switches);
        }
        catch (FaultException fault)
        {
            return new(new Dictionary<int, JointOrder>(), 0, fault.Message, fault.Joint, fault.Word);
        }

        double List(JsonElement orders, double time)
        {
            foreach (var order in orders.EnumerateArray())
            {
                if (++count > MostOrders)
                    throw new FaultException(TooMany, null);
                time = One(order, time);
            }

            return time;
        }

        double One(JsonElement order, double time)
        {
            switch (Text(order, "do"))
            {
                case "wait" when Text(order, "component") is not null:
                    throw new FaultException(Waits, null, Verdict.Depends);
                case "switch":
                    switches = true;
                    return time;
                case "wait":
                    return time + Number(order, "for")!.Value;
                case "repeat":
                    // The loop stops at the limit of the orders, and an empty list repeats nothing.
                    var times = Number(order, "times")!.Value;
                    for (var turn = 0; turn < times && order.GetProperty("orders").GetArrayLength() > 0; turn++)
                        time = List(order.GetProperty("orders"), time);
                    return time;
                case "together":
                    var last = time;
                    var used = new HashSet<Guid>();
                    foreach (var line in order.GetProperty("lines").EnumerateArray())
                    {
                        foreach (var id in OrderText.Joints(line.GetRawText()).Distinct())
                        {
                            if (!used.Add(id))
                                throw new FaultException(Twice, id);
                        }

                        last = Math.Max(last, List(line, time));
                    }

                    return last;
            }

            var jointId = OrderText.Joints($"[{order.GetRawText()}]").Single();
            var index = joints.ToList().FindIndex(joint => joint.JointId == jointId);
            if (index < 0)
                throw new FaultException(NoJoint, jointId);
            var joint = joints[index];
            if (Text(order, "do") == "start")
            {
                var at = Place(Number(order, "at")!.Value, joint);
                found[index] = (JointOrder.Hold(at), 0, at);
                return time;
            }

            var (now, until, from) = found.TryGetValue(index, out var before) ? before : (JointOrder.Hold(joint.Now), 0, joint.Now);
            switch (Text(order, "do"))
            {
                case "moveTo":
                case "moveBy":
                    var to = Place(Number(order, "to") ?? Number(order, "by")!.Value + (from / Unit(joint)), joint);
                    // The two sides of a sum with a rounding: no move.
                    var way = Math.Abs(to - from) <= SamePlace * Math.Max(1, Math.Abs(to)) ? 0 : Math.Abs(to - from);
                    var duration = Number(order, "in")
                        ?? (Number(order, "speed") is { } speed && speed != 0 ? TopOfMean * way / Math.Abs(speed * SpeedUnit(Text(order, "speedUnit")!)) : throw new FaultException(NoTime, jointId));
                    if (!(duration > 0))
                        return way == 0 ? time : throw new FaultException(NoTime, jointId);
                    if (time - until > SameTime * Math.Max(1, time))
                        now = now.Wait(time - until);
                    found[index] = (way == 0 ? now.Wait(duration) : now.GoTo(to, duration), time + duration, way == 0 ? from : to);
                    return time + duration;
                // Each move ends at rest, so a joint that did not turn freely is stopped already.
                case "stop" when Text(order, "then") is null:
                    return time;
                default:
                    throw new FaultException(FreeTurn, jointId);
            }
        }
    }

    private static double Unit(MachineJoint joint) => joint.Link.Kind == JointKind.Pivot ? SineCosine.Degree : 0.001;

    // In rad/s or m/s.
    private static double SpeedUnit(string unit) => unit switch
    {
        "1/min" => 6 * SineCosine.Degree,
        "deg/s" => SineCosine.Degree,
        _ => 0.001,
    };

    // The place at the joint. A rounding past a stop is the stop.
    private static double Place(double value, MachineJoint joint)
    {
        var place = value * Unit(joint);
        if (place < joint.Low - SamePlace || place > joint.High + SamePlace)
            throw new FaultException(OutOfStops, joint.JointId, Verdict.Refused);
        return Math.Clamp(place, joint.Low, joint.High);
    }

    private static string? Text(JsonElement order, string member) => order.TryGetProperty(member, out var value) ? value.GetString() : null;

    private static double? Number(JsonElement order, string member) => Text(order, member) is { } text ? MachineDrives.Number(text, "1", "1") : null;
}
