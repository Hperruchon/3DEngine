using System.Text.Json;
using Design.Core.Commands;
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
// Notes   what each sensor does that the list waits for: when it touches, the word is not worse for it.
// Switches  an order puts a part of the circuit on or off. The calculation of the motion counts no such part.
internal sealed record MotionOrders(IReadOnlyDictionary<int, JointOrder> Joints, double End, string? Fault = null, Guid? FaultJoint = null, Verdict FaultWord = Verdict.NotVerified, bool Switches = false)
{
    // One for each sensor, with the worst word of its waits (ADR-0855). FaultPart is the sensor of the fault.
    public IReadOnlyList<(Guid Part, Verdict Word, string Reason)> Notes { get; init; } = [];
    public Guid? FaultPart { get; init; }

    public const string TooMany = "the motion has more orders than the calculation reads";
    public const string Twice = "two lines that start together give orders to one joint";
    public const string NoTime = "an order has no time and no speed";
    public const string FreeTurn = "a joint turns with no stop after it, moves before it stops, or its motor is released, and the calculation does not do it yet";
    public const string Waits = "the list waits for a sensor, and nothing says when it touches";
    public const string NotWired = "the list waits for a sensor that is not connected";
    public const string NeverTouched = "the sensor does not touch before the longest time of the wait, and the list stops";
    public const string TouchesInTime = "the sensor touches at the instant that the person gave";
    public const string OnJoint = "the sensor touches at a place of the ordered motion, and the real part arrives at another time";
    public const string OnBody = "the sensor touches a body, and the calculation does not look for this contact";
    public const string NoWatched = "the sensor watches a joint, and the calculation does not know where this joint is";
    public const string TouchGiven = "the instant of a sensor: the person gives it, or it is the instant of the ordered motion";
    public const string Switched = "the list puts a part of the circuit on or off, and the calculation of the motion does not count that part";
    public const string OutOfStops = "an order asks for a place that is not between the stops of the joint";
    public const string NoJoint = "an order is for a joint that is not calculated";

    // The parts of an order are copied for each new one, so a long list costs its square.
    private const int MostOrders = 1000;

    // A move is a third of the time faster and faster, a third at one speed and a third slower and slower. Its top speed is this many times its mean speed.
    private const double TopOfMean = 1.5;

    private const double SameTime = 1e-12;

    // In seconds. A touch must be this long before the maximum of its wait, and it must leave this long after the start of the wait. If not, the rounding decides.
    private const double SureTime = 1e-6;
    private const double SamePlace = 1e-9;

    private sealed class FaultException(string reason, Guid? joint, Verdict word = Verdict.NotVerified, Guid? part = null) : Exception(reason)
    {
        public Guid? Part => part;
        public Guid? Joint => joint;
        public Verdict Word => word;
    }

    // A sensor that never touches: the whole list stops at this second.
    private sealed class StopException(double time, Guid part) : Exception
    {
        public Guid Part => part;
        public double Time => time;
    }

    // The text of a record is already in its one form (OrderText), so a member that is there can be read.
    public static MotionOrders Of(string text, IReadOnlyList<MachineJoint> joints, IReadOnlyList<MachineSensor>? sensors = null)
    {
        var found = new Dictionary<int, (JointOrder Order, double End, double Place)>();
        var (count, switches) = (0, false);
        var notes = new List<(double Start, Guid Part, Verdict Word, string Reason)>();
        // The joints of the lines that start together and are not read yet: their places are not known.
        var later = new HashSet<Guid>();
        try
        {
            using var parsed = JsonDocument.Parse(text);
            double end;
            try
            {
                end = List(parsed.RootElement, 0);
                if (found.Where(item => item.Value.Order.Turns).Select(item => (int?)item.Key).FirstOrDefault() is { } still)
                    throw new FaultException(FreeTurn, joints[still].JointId);
            }
            catch (StopException stop)
            {
                end = stop.Time;
                // A wait of another line that starts later does not come.
                notes.RemoveAll(note => note.Start >= end);
                // A joint that still turns goes on until then. Past its stop, there is no motion to calculate.
                if (found.Any(item => item.Value.Order.Turns && IsOut(item.Value.Order.Wanted(end, end)!.Value.Value, joints[item.Key])))
                    throw new FaultException(NeverTouched, null, Verdict.Refused, stop.Part);
            }

            return new(found.ToDictionary(item => item.Key, item => item.Value.Order), end > 0 ? end : 1, Switches: switches)
            {
                // Refused is before Depends, and Depends is before Good.
                Notes = [.. notes.GroupBy(note => note.Part).Select(part => part.MinBy(note => note.Word)).Select(note => (note.Part, note.Word, note.Reason))],
            };
        }
        catch (FaultException fault)
        {
            return new(new Dictionary<int, JointOrder>(), 0, fault.Message, fault.Joint, fault.Word) { FaultPart = fault.Part };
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
                    return Wait(order, time);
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
                    // The lines that wait for nothing come first: a sensor can watch a joint of them.
                    var lines = order.GetProperty("lines").EnumerateArray().Select(line => (Orders: line, Text: line.GetRawText())).Select(line => (line.Orders, line.Text, Joints: OrderText.Joints(line.Text)))
                        .OrderBy(line => OrderText.WaitedComponents(line.Text).Count > 0).ToList();
                    foreach (var id in lines.SelectMany(line => line.Joints))
                    {
                        if (!used.Add(id))
                            throw new FaultException(Twice, id);
                        later.Add(id);
                    }

                    StopException? first = null;
                    foreach (var line in lines)
                    {
                        later.ExceptWith(line.Joints);
                        try
                        {
                            last = Math.Max(last, List(line.Orders, time));
                        }
                        catch (StopException stop)
                        {
                            first = first is null || stop.Time < first.Time ? stop : first;
                        }
                    }

                    return first is null ? last : throw new StopException(first.Time, first.Part);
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
            if (time - until > SameTime * Math.Max(1, time))
                now = now.Wait(time - until);
            switch (Text(order, "do"))
            {
                case "turnAt":
                case "stop" when now.Turns && Text(order, "then") is null:
                    var seconds = Number(order, "in") ?? throw new FaultException(NoTime, jointId);
                    now = now.TurnTo(Text(order, "do") == "stop" ? 0 : Number(order, "speed")!.Value * SpeedUnit(Text(order, "speedUnit")!), seconds);
                    // The joint goes one way between two instants, so its farthest places are there.
                    if (now.Instants.Any(instant => IsOut(now.Wanted(instant, instant)!.Value.Value, joint)))
                        throw new FaultException(OutOfStops, jointId, Verdict.Refused);
                    found[index] = (now, time + seconds, now.Wanted(time + seconds, time + seconds)!.Value.Value);
                    return time + seconds;
                case "moveTo" or "moveBy" when now.Turns:
                    throw new FaultException(FreeTurn, jointId);
                case "moveTo":
                case "moveBy":
                    var to = Place(Number(order, "to") ?? Number(order, "by")!.Value + (from / Unit(joint)), joint);
                    // The two sides of a sum with a rounding: no move.
                    var way = Math.Abs(to - from) <= SamePlace * Math.Max(1, Math.Abs(to)) ? 0 : Math.Abs(to - from);
                    var duration = Number(order, "in")
                        ?? (Number(order, "speed") is { } speed && speed != 0 ? TopOfMean * way / Math.Abs(speed * SpeedUnit(Text(order, "speedUnit")!)) : throw new FaultException(NoTime, jointId));
                    if (!(duration > 0))
                        return way == 0 ? time : throw new FaultException(NoTime, jointId);
                    found[index] = (way == 0 ? now.Wait(duration) : now.GoTo(to, duration), time + duration, way == 0 ? from : to);
                    return time + duration;
                // Each move ends at rest, so a joint that did not turn freely is stopped already.
                case "stop" when Text(order, "then") is null:
                    return time;
                default:
                    throw new FaultException(FreeTurn, jointId);
            }
        }

        // ADR-0855 item 3: the second when the wait ends.
        double Wait(JsonElement order, double start)
        {
            var id = OrderText.WaitedComponents(order.GetRawText()).Single();
            var limit = start + Number(order, "atMost")!.Value;
            if (sensors?.FirstOrDefault(sensor => sensor.Id == id) is not { IsConnected: true } sensor)
                throw new FaultException(NotWired, null, Verdict.Refused, id);

            double? touch;
            var (word, reason) = (Verdict.Depends, OnJoint);
            if (sensor.Joint is { } watched)
            {
                if (later.Contains(watched) || !found.TryGetValue(joints.ToList().FindIndex(joint => joint.JointId == watched), out var path))
                    throw new FaultException(NoWatched, null, Verdict.Depends, id);
                touch = FirstTouch(path.Order, sensor, start, limit);
            }
            else if (sensor is { Touches: { } touches, Leaves: { } leaves })
            {
                touch = leaves > start + SureTime ? Math.Max(touches, start) : null;
                (word, reason) = sensor.WatchesBody ? (Verdict.Depends, OnBody) : (Verdict.Good, TouchesInTime);
            }
            else
            {
                throw new FaultException(sensor.WatchesBody ? OnBody : Waits, null, Verdict.Depends, id);
            }

            touch = touch < limit - SureTime ? touch : null;
            notes.Add(touch is null ? (start, id, Verdict.Refused, NeverTouched) : (start, id, word, reason));
            return touch ?? throw new StopException(limit, id);
        }
    }

    // The first second from start to limit where the ordered place is in the range of the sensor. Between two instants of an order the place goes one way,
    // and the range has one end, so the end of each part says if the sensor touches in it.
    private static double? FirstTouch(JointOrder order, MachineSensor sensor, double start, double limit)
    {
        bool IsIn(double time) => order.Wanted(time, time)!.Value.Value is var place && place >= sensor.From - SamePlace && place <= sensor.To + SamePlace;
        if (IsIn(start))
            return start;
        var before = start;
        foreach (var instant in order.Instants.Where(time => time > start && time < limit).Order().Append(limit))
        {
            if (!IsIn(instant))
            {
                before = instant;
                continue;
            }

            var after = instant;
            for (var half = (before + after) / 2; half > before && half < after; half = (before + after) / 2)
                (before, after) = IsIn(half) ? (before, half) : (half, after);
            return after;
        }

        return null;
    }

    private static double Unit(MachineJoint joint) => JointKinds.Of(joint.Link.Kind, @fixed: 0.001, pivot: SineCosine.Degree, slider: 0.001);

    // In rad/s or m/s.
    private static double SpeedUnit(string unit) => unit switch
    {
        "1/min" => 6 * SineCosine.Degree,
        "deg/s" => SineCosine.Degree,
        _ => 0.001,
    };

    private static bool IsOut(double place, MachineJoint joint) => place < joint.Low - SamePlace || place > joint.High + SamePlace;

    // The place at the joint. A rounding past a stop is the stop.
    private static double Place(double value, MachineJoint joint)
    {
        var place = value * Unit(joint);
        if (IsOut(place, joint))
            throw new FaultException(OutOfStops, joint.JointId, Verdict.Refused);
        return Math.Clamp(place, joint.Low, joint.High);
    }

    private static string? Text(JsonElement order, string member) => order.TryGetProperty(member, out var value) ? value.GetString() : null;

    private static double? Number(JsonElement order, string member) => Text(order, member) is { } text ? MachineDrives.Number(text, "1", "1") : null;
}
