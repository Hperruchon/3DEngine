using System.Globalization;
using System.Text.Json.Nodes;

namespace Client.App;

// Row S3.8 (TASK-1687, C22): the places « Demandé » of a motion in time, for the play bar. It follows the order of MotionOrders, and it calculates no motor: what the motors
// can do is the word of MotionCard. A line that cannot be asked has its reason by the row of the list, and the motion does not play then.
internal sealed class MotionCourse
{
    // A move with no time and no speed plays at these speeds, in mm/s and in degrees per second. The bar says « pour regarder ».
    public const double WatchMove = 40, WatchTurn = 90;

    private const int MostOrders = 1000;

    // A limit of a pivot comes from a cosine and a sine, so it has their rounding.
    private const double SamePlace = 1e-7;

    // A turn with no end shows for this time after the last order.
    private const double FreeTurn = 2;

    private readonly Dictionary<Guid, List<Piece>> _pieces = [];
    private readonly Dictionary<int, string> _refused = [];
    private readonly List<Mark> _marks = [];

    // One part of the way of a joint. Free is the row of a turn with no end. Joint: the piece shows no place past the limits of this joint.
    private sealed record Piece(double Begin, double End, Func<double, double> Place, double Speed = 0, int? Free = null, OrderJoint? Joint = null);

    public sealed record Mark(double Time, int Row);

    public double End { get; private set; }

    // True when a move has no time and no speed.
    public bool Watching { get; private set; }

    public IReadOnlyList<Mark> Marks => _marks;

    // The reason of each line that is « refusé », by its row.
    public IReadOnlyDictionary<int, string> Refused => _refused;

    public static MotionCourse Of(JsonArray orders, IReadOnlyList<OrderRow> rows, IReadOnlyList<OrderJoint> joints)
    {
        var course = new MotionCourse();
        var row = new Dictionary<JsonNode, int>(ReferenceEqualityComparer.Instance);
        for (var index = 0; index < rows.Count; index++)
        {
            var node = rows[index].List[rows[index].At]!;
            row[node] = index;
            if (node is JsonArray { Count: 1 } line)
                row[line[0]!] = index;
        }

        // The latest end of a wait for a sensor. The wait can end earlier than the window shows, so the place of a joint that turned before this end is not known until it goes to a
        // place again. Only the calculation knows if such a joint passes a limit (S6.11).
        var sensor = double.NegativeInfinity;
        var unknown = new HashSet<Guid>();
        var count = 0;
        var end = List(orders, 0);
        foreach (var (id, pieces) in course._pieces)
        {
            if (pieces is not [.., { Free: { } free } last])
                continue;
            end = Math.Max(end, last.End + FreeTurn);
            FreeLimits(joints.First(joint => joint.Id == id), last, end, free);
        }

        course.End = end;
        return course;

        double List(JsonNode list, double time)
        {
            foreach (var order in list.AsArray())
                time = One(order!.AsObject(), time);
            return time;
        }

        double One(JsonObject order, double time)
        {
            var at = row[order];
            if (++count > MostOrders)
            {
                course._refused[at] = WindowTexts.Say("orders.too-many", MostOrders);
                return time;
            }

            var what = OrderWords.Member(order, "do");
            switch (what)
            {
                case "wait":
                    course._marks.Add(new(time, at));
                    // The window does not know when a sensor touches, so it shows the longest wait.
                    if (Number(order, "for") is null)
                        sensor = Math.Max(sensor, time + Number(order, "atMost")!.Value);
                    return time + (Number(order, "for") ?? Number(order, "atMost"))!.Value;
                case "switch":
                    course._marks.Add(new(time, at));
                    return time;
                case "repeat":
                    for (var turn = 0; turn < Number(order, "times") && count <= MostOrders; turn++)
                        time = List(order["orders"]!, time);
                    return time;
                case "together":
                    // Two lines that start together cannot move one part. The two stay, and the two say it.
                    var lines = order["lines"]!.AsArray();
                    var used = lines.Select(line => OrderList.Joints(line).ToHashSet()).ToList();
                    for (var index = 0; index < lines.Count; index++)
                    {
                        if (used.Where((_, other) => other != index).Any(other => other.Overlaps(used[index])))
                            course._refused[row[lines[index]!]] = WindowTexts.Say("orders.overlap");
                    }

                    return lines.Select(line => List(line!, time)).ToList().Append(time).Max();
            }

            if (joints.FirstOrDefault(joint => joint.Id == OrderWords.JointOf(order)) is not { } joint)
            {
                course._refused[at] = WindowTexts.Say("orders.lost");
                return time;
            }

            if (!course._pieces.TryGetValue(joint.Id, out var pieces))
                course._pieces[joint.Id] = pieces = [];
            if (what == "start")
            {
                var place = Number(order, "at")!.Value;
                Limits(joint, place, at);
                pieces.Add(new(0, 0, _ => place));
                return time;
            }

            course._marks.Add(new(time, at));
            var from = course.At(joint.Id, time) ?? joint.Now;
            var before = pieces.LastOrDefault();
            if (before is { Free: { } free })
                FreeLimits(joint, before, time, free);
            var duration = Number(order, "in");
            if (what == "stop")
            {
                var (speed, slows) = (before is { Free: not null } ? before.Speed : 0, duration ?? 0);
                if (speed != 0)
                    pieces.Add(new(time, time + slows, gone => slows > 0 ? from + (speed * (gone - (gone * gone / (2 * slows)))) : from, Joint: joint));
                return time + (speed != 0 ? slows : 0);
            }

            if (what == "turnAt")
            {
                var (first, speed, rise) = (before is { Free: not null } ? before.Speed : 0, Speed(order), duration ?? 0);
                // A joint that changes its direction goes farthest where it rests.
                if (first * speed < 0 && !unknown.Contains(joint.Id))
                    Limits(joint, from + (first * first * rise / (2 * (first - speed))), at);
                pieces.Add(new(time, time + rise, gone => from + (gone < rise ? (first * gone) + ((speed - first) * gone * gone / (2 * rise)) : ((first + speed) * rise / 2) + (speed * (gone - rise))), speed, at, joint));
                return time + rise;
            }

            var to = Number(order, "to") ?? from + Number(order, "by")!.Value;
            if (OrderWords.Member(order, "to") is not null)
                unknown.Remove(joint.Id);
            if (!unknown.Contains(joint.Id))
                Limits(joint, to, at);
            var way = Math.Abs(to - from);
            var asked = OrderWords.Member(order, "speed") is null ? (double?)null : Math.Abs(Speed(order));
            course.Watching |= duration is null && asked is null;
            // The top speed of a move is one and a half times its mean speed.
            var takes = duration ?? 1.5 * way / (asked ?? (joint.Turns ? WatchTurn : WatchMove));
            if (takes > 0)
                pieces.Add(new(time, time + takes, gone => from + ((to - from) * Thirds(gone / takes)), Joint: unknown.Contains(joint.Id) ? joint : null));
            return time + takes;
        }

        void FreeLimits(OrderJoint joint, Piece turn, double time, int at)
        {
            if (sensor > turn.Begin)
                unknown.Add(joint.Id);
            if (!unknown.Contains(joint.Id))
                Limits(joint, turn.Place(time - turn.Begin), at);
        }

        void Limits(OrderJoint joint, double place, int at)
        {
            if ((joint.Low is { } low && place < low - SamePlace) || (joint.High is { } high && place > high + SamePlace))
                course._refused[at] = WindowTexts.Say("orders.past-limit", joint.Name, Amount(joint.Low), Amount(joint.High));

            string Amount(double? value) => OrderWords.Amount(Math.Round(value ?? 0, 2).ToString("0.##", CultureInfo.InvariantCulture), joint.Turns ? "deg" : "mm");
        }
    }

    // The place of a joint, or null for a joint that the motion does not move.
    public double? At(Guid joint, double time)
        => !_pieces.TryGetValue(joint, out var pieces) || pieces.FindLast(piece => piece.Begin <= time) is not { } piece ? null
            : Math.Clamp(piece.Place(piece.Free is null ? Math.Min(time, piece.End) - piece.Begin : time - piece.Begin), piece.Joint?.Low ?? double.NegativeInfinity, piece.Joint?.High ?? double.PositiveInfinity);

    // A third of the time faster and faster, a third at one speed, and a third slower and slower.
    private static double Thirds(double part) => part < 1.0 / 3 ? 2.25 * part * part : part < 2.0 / 3 ? 0.25 + (1.5 * (part - (1.0 / 3))) : 1 - (2.25 * (1 - part) * (1 - part));

    private static double Speed(JsonObject order) => Number(order, "speed")!.Value * (OrderWords.Member(order, "speedUnit") == "1/min" ? 6 : 1);

    private static double? Number(JsonObject order, string member) => OrderWords.Member(order, member) is { } text ? double.Parse(text, CultureInfo.InvariantCulture) : null;
}
