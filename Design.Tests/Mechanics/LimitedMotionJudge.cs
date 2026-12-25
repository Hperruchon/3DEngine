using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics;

// The second calculation of a motion with frictions and stops, with nothing of the step: the accelerations of MassPointJudge, the rule of the fourth order,
// the list of all states of the joints, and halves to find each instant when a joint turns, comes to a stop or starts.
internal sealed class LimitedMotionJudge(MassPointJudge judge, MotionJudge.Law law, IReadOnlyList<JointFriction> frictions, IReadOnlyList<JointRange> ranges)
{
    // Of a joint in one part of the motion. Sign: 0 when it stays. Push: what its friction gives when it moves.
    private readonly record struct State(bool Held, int Sign, double Push);

    private const double Nothing = 1e-9;

    // The count of the instants that the judge found, to know that the random machines have some.
    public int Turns { get; private set; }

    public int Shocks { get; private set; }

    public int Starts { get; private set; }

    public (double[] Values, double[] Speeds) Move(double[] values, double[] speeds, double duration, int steps)
    {
        var (now, size) = (0.0, duration / steps);
        (values, speeds) = ([.. values], [.. speeds]);
        var states = States(now, values, speeds);
        while (duration - now > 1e-12)
        {
            var step = Math.Min(size, duration - now);
            var next = Step(now, values, speeds, states, step);
            if (Fits(now + step, next, states, step))
            {
                (now, (values, speeds)) = (now + step, next);
                continue;
            }
            var (low, high) = (0.0, step);
            for (var i = 0; i < 36; i++)
            {
                var middle = (low + high) / 2;
                (low, high) = Fits(now + middle, Step(now, values, speeds, states, middle), states, middle) ? (middle, high) : (low, middle);
            }
            next = Step(now, values, speeds, states, high);
            (now, (values, speeds)) = (now + high, next);
            var shock = false;
            for (var joint = 0; joint < values.Length; joint++)
            {
                if (!states[joint].Held && speeds[joint] * states[joint].Sign <= Nothing && Limited(joint))
                {
                    speeds[joint] = 0;
                    Turns++;
                }
                var (least, most) = Ends(joint);
                if (values[joint] < least + Nothing)
                    values[joint] = least;
                if (values[joint] > most - Nothing)
                    values[joint] = most;
                shock |= speeds[joint] < 0 && values[joint] == least || speeds[joint] > 0 && values[joint] == most;
            }
            if (shock)
            {
                speeds = AfterShock(values, speeds);
                Shocks++;
            }
            var before = states;
            states = States(now, values, speeds);
            Starts += states.Where((state, joint) => before[joint].Held && !state.Held).Count();
        }
        return (values, speeds);
    }

    private bool Limited(int joint) => frictions.Any(friction => friction.Joint == joint) || ranges.Any(range => range.Joint == joint);

    private (double Least, double Most) Ends(int joint) =>
        ranges.Where(range => range.Joint == joint).Select(range => (range.Low, range.High)).DefaultIfEmpty((double.NegativeInfinity, double.PositiveInfinity)).First();

    private (double Least, double Most) Pushes(int joint, double value, bool isStarted)
    {
        var friction = frictions.Where(friction => friction.Joint == joint).Select(friction => isStarted ? friction.Slide : friction.Hold).DefaultIfEmpty(0).First();
        var (least, most) = Ends(joint);
        return (value == most ? double.NegativeInfinity : -friction, value == least ? double.PositiveInfinity : friction);
    }

    // The accelerations with no friction and no stop, and how much each effort changes them.
    private (double[] Free, double[,] Answers) Response(double time, double[] values, double[] speeds)
    {
        var (efforts, pushes) = law(time, values, speeds, judge.Places([.. values.Zip(speeds, (value, speed) => new JointMotion(value, speed, 0))]));
        return Response(values, speeds, efforts, pushes);
    }

    private (double[] Free, double[,] Answers) Response(double[] values, double[] speeds, double[] efforts, List<MassPointJudge.Push> pushes)
    {
        var free = judge.Accelerations(values, speeds, efforts, pushes);
        var answers = new double[values.Length, values.Length];
        for (var joint = 0; joint < values.Length; joint++)
        {
            var one = judge.Accelerations(values, speeds, [.. efforts.Select((effort, at) => at == joint ? effort + 1 : effort)], pushes);
            for (var row = 0; row < values.Length; row++)
                answers[row, joint] = one[row] - free[row];
        }
        return (free, answers);
    }

    // The pushes of the held joints, that keep them at rest.
    private static (double[] Pushes, double[] Moves) Held(double[] free, double[,] answers, IReadOnlyList<State> states)
    {
        int[] held = [.. Enumerable.Range(0, free.Length).Where(joint => states[joint].Held)];
        double[] pushes = [.. states.Select(state => state.Held ? 0 : state.Push)];
        double Move(int row) => free[row] + Enumerable.Range(0, free.Length).Sum(joint => answers[row, joint] * pushes[joint]);
        var lines = new double[held.Length, held.Length + 1];
        for (var row = 0; row < held.Length; row++)
        {
            lines[row, held.Length] = -Move(held[row]);
            for (var column = 0; column < held.Length; column++)
                lines[row, column] = answers[held[row], held[column]];
        }
        var solved = Solved(lines);
        for (var i = 0; i < held.Length; i++)
            pushes[held[i]] = solved[i];
        return (pushes, [.. Enumerable.Range(0, free.Length).Select(row => states[row].Held ? 0 : Move(row))]);
    }

    public static double[] Solved(double[,] lines)
    {
        var count = lines.GetLength(0);
        for (var pivot = 0; pivot < count; pivot++)
        {
            var best = Enumerable.Range(pivot, count - pivot).MaxBy(row => Math.Abs(lines[row, pivot]));
            for (var column = 0; column <= count; column++)
                (lines[pivot, column], lines[best, column]) = (lines[best, column], lines[pivot, column]);
            for (var row = 0; row < count; row++)
            {
                var factor = row == pivot ? 0 : lines[row, pivot] / lines[pivot, pivot];
                for (var column = pivot; column <= count; column++)
                    lines[row, column] -= factor * lines[pivot, column];
            }
        }
        return [.. Enumerable.Range(0, count).Select(row => lines[row, count] / lines[row, row])];
    }

    // Each list of states that fits. Free: the moves with no push, answers: the inverse of the matrix, limits: least and most push of each joint.
    public static List<(double[] Pushes, double[] Moves, bool[] Held)> All(double[] free, double[,] answers, IReadOnlyList<(double Least, double Most)> limits, double error)
    {
        IEnumerable<State[]> lists = [[]];
        foreach (var (least, most) in limits)
        {
            List<State> ways = least == most ? [new(false, 0, least)] : [new(true, 0, 0)];
            if (least != most && double.IsFinite(least))
                ways.Add(new(false, 1, least));
            if (least != most && double.IsFinite(most))
                ways.Add(new(false, -1, most));
            lists = lists.SelectMany(list => ways.Select(way => (State[])[.. list, way]));
        }
        var found = new List<(double[] Pushes, double[] Moves, bool[] Held)>();
        foreach (var states in lists.Select(list => list.ToArray()))
        {
            var (pushes, moves) = Held(free, answers, states);
            if (states.Select((state, joint) => state.Held
                ? pushes[joint] >= limits[joint].Least - error && pushes[joint] <= limits[joint].Most + error
                : moves[joint] * state.Sign >= 0).All(fits => fits))
                found.Add((pushes, moves, [.. states.Select(state => state.Held)]));
        }
        return found;
    }

    // First each joint at rest has its friction at rest. One that starts then has its friction in motion, and this can start another one.
    private State[] States(double time, double[] values, double[] speeds)
    {
        // Just after this instant, when a push can jump there or grow from its limit.
        var (free, answers) = Response(time + 1e-7, values, speeds);
        var started = new bool[values.Length];
        while (true)
        {
            (double Least, double Most)[] limits = [.. values.Select((value, joint) =>
            {
                var (least, most) = Pushes(joint, value, started[joint] || speeds[joint] != 0);
                var known = !Limited(joint) ? 0 : speeds[joint] > 0 ? Pushes(joint, double.NaN, true).Least : Pushes(joint, double.NaN, true).Most;
                return speeds[joint] != 0 || !Limited(joint) ? (known, known) : (least, most);
            })];
            var (pushes, moves, held) = All(free, answers, limits, 1e-9)[0];
            var starts = Enumerable.Range(0, values.Length).Where(joint => limits[joint].Least != limits[joint].Most && !held[joint] && !started[joint]).ToList();
            if (starts.Count == 0)
                return [.. pushes.Select((push, joint) => new State(held[joint], speeds[joint] != 0 ? Math.Sign(speeds[joint]) : Math.Sign(moves[joint]), held[joint] ? 0 : push))];
            starts.ForEach(joint => started[joint] = true);
        }
    }

    // A shock changes the speeds with the same answers as an effort. The friction gives nothing.
    private double[] AfterShock(double[] values, double[] speeds)
    {
        var (_, answers) = Response(values, new double[values.Length], new double[values.Length], []);
        (double, double)[] limits = [.. values.Select((value, joint) =>
            (value == Ends(joint).Most ? double.NegativeInfinity : 0, value == Ends(joint).Least ? double.PositiveInfinity : 0))];
        return [.. All(speeds, answers, limits, 1e-12)[0].Moves.Select(speed => Math.Abs(speed) < Nothing ? 0 : speed)];
    }

    private bool Fits(double time, (double[] Values, double[] Speeds) end, State[] states, double step)
    {
        for (var joint = 0; joint < states.Length; joint++)
        {
            var (least, most) = Ends(joint);
            if (!states[joint].Held && Limited(joint) && (end.Speeds[joint] * states[joint].Sign < 0 || end.Values[joint] < least || end.Values[joint] > most))
                return false;
        }
        if (step <= 0 || !states.Any(state => state.Held))
            return true;
        var (free, answers) = Response(time, end.Values, end.Speeds);
        var pushes = Held(free, answers, states).Pushes;
        return Enumerable.Range(0, states.Length).Where(joint => states[joint].Held).All(joint =>
            pushes[joint] >= Pushes(joint, end.Values[joint], false).Least - 1e-9 && pushes[joint] <= Pushes(joint, end.Values[joint], false).Most + 1e-9);
    }

    private (double[] Values, double[] Speeds) Step(double time, double[] values, double[] speeds, State[] states, double step)
    {
        double[] Along(double[] from, double[] change, double part) => [.. from.Zip(change, (number, rate) => number + rate * part)];
        double[] Change(double at, double[] place, double[] speed)
        {
            if (states.Any(state => state.Held))
            {
                var (free, answers) = Response(at, place, speed);
                return Held(free, answers, states).Moves;
            }
            var (efforts, pushes) = law(at, place, speed, judge.Places([.. place.Zip(speed, (value, rate) => new JointMotion(value, rate, 0))]));
            return judge.Accelerations(place, speed, [.. efforts.Select((effort, joint) => effort + states[joint].Push)], pushes);
        }
        var change1 = Change(time, values, speeds);
        var speed2 = Along(speeds, change1, step / 2);
        var change2 = Change(time + step / 2, Along(values, speeds, step / 2), speed2);
        var speed3 = Along(speeds, change2, step / 2);
        var change3 = Change(time + step / 2, Along(values, speed2, step / 2), speed3);
        var speed4 = Along(speeds, change3, step);
        var change4 = Change(time + step, Along(values, speed3, step), speed4);
        double[] Mean(double[] a, double[] b, double[] c, double[] d) => [.. a.Select((number, j) => (number + 2 * b[j] + 2 * c[j] + d[j]) / 6)];
        return (Along(values, Mean(speeds, speed2, speed3, speed4), step), Along(speeds, Mean(change1, change2, change3, change4), step));
    }
}
