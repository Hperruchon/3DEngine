using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics;

// The search of what each motor does at a joint with a loss, against the list of all the states (case MOT-41). The judge has its own equations and its own
// solution of them: it supposes for each joint a rest or a direction, a limit of the motor, and the sense of the load. Then it counts the states that fit.
public class GearedPushesTests
{
    // One joint of the judge. Speed is the direction of the motion, or 0 at rest. Low and High are the efforts of the motor, and Target is the acceleration that
    // it wants, or null when it gives High. The effort falls by Slope for each unit of acceleration in the direction of its push.
    private readonly record struct Joint(int Speed, double Low, double High, double Slope, double? Target, double Friction, double Rotor, double Forward, double Back)
    {
        public double Part(bool drives) => drives ? 1 / Forward : Back;

        public MotorAtJoint Side => new(Rotor, Friction, Forward, Back);

        public GearedRow Row()
        {
            if (Speed == 0)
                return new(Side, [PushPiece.Free(High + Friction, 0, -1), PushPiece.Fixed(0, High - Friction, High + Friction, 0), PushPiece.Free(High - Friction, 0, 1)], 1);
            var friction = -Speed * Friction;
            return Target is { } target
                ? new(Side, [PushPiece.Free(High + friction, Slope, Speed), PushPiece.Fixed(target, Low + friction, High - Slope * target + friction, Speed), PushPiece.Free(Low + friction, 0, Speed)], 1)
                : new(Side, [PushPiece.Free(High + friction, Slope, Speed)], 0);
        }
    }

    // What a joint can do: it has a known acceleration, or its motor side gives a known effort less Slope x acceleration.
    private readonly record struct State(int Direction, double? Known, double Effort, double Slope, bool Drives);

    private static IEnumerable<State> StatesOf(Joint joint)
    {
        int[] directions = joint.Speed == 0 ? [-1, 1] : [joint.Speed];
        if (joint.Speed == 0)
            yield return new(0, 0, 0, 0, false);
        else if (joint.Target is { } target)
            yield return new(joint.Speed, target, 0, 0, false);
        foreach (var direction in directions)
        {
            foreach (var drives in new[] { false, true })
            {
                yield return new(direction, null, joint.High - direction * joint.Friction, joint.Slope, drives);
                if (joint.Target is not null)
                    yield return new(direction, null, joint.Low - direction * joint.Friction, 0, drives);
            }
        }
    }

    private static bool Fits(Joint joint, State state, double move, double load)
    {
        const double Slack = 1e-8;
        // The motor side when the load is of one sense or of the other one.
        double Needs(int direction) => joint.Part(load * direction > 0) * load + joint.Rotor * move;
        if (state.Direction == 0)
            return joint.High - joint.Friction <= Needs(1) + Slack && joint.High + joint.Friction >= Needs(-1) - Slack;
        if (state.Known is not null)
        {
            var motor = Needs(state.Direction) + state.Direction * joint.Friction;
            return motor >= joint.Low - Slack && motor <= joint.High - joint.Slope * move + Slack;
        }
        if (Math.Abs(load) > Slack && state.Drives != load * state.Direction > 0)
            return false;
        if (joint.Speed == 0)
            return move * state.Direction > 0;
        // The motor gives all that it has only when its part does not come to the wanted acceleration.
        var up = state.Effort == joint.High - state.Direction * joint.Friction;
        return joint.Target is not { } target || (up ? move <= target + Slack : move >= target - Slack);
    }

    // Each answer that fits: the accelerations of the joints.
    private static List<double[]> Answers(double[,] matrix, double[] right, Joint[] joints)
    {
        var (answers, chosen) = (new List<double[]>(), new State[joints.Length]);
        void Choose(int at)
        {
            if (at < joints.Length)
            {
                foreach (var state in StatesOf(joints[at]))
                {
                    chosen[at] = state;
                    Choose(at + 1);
                }
                return;
            }
            if (Solve(matrix, right, joints, chosen) is not { } moves)
                return;
            double[] loads = [.. right.Select((number, row) => moves.Select((move, column) => matrix[row, column] * move).Sum() - number)];
            if (Enumerable.Range(0, joints.Length).All(i => Fits(joints[i], chosen[i], moves[i], loads[i])) && !answers.Any(other => other.Zip(moves, (a, b) => Math.Abs(a - b)).Max() < 1e-6))
                answers.Add(moves);
        }
        Choose(0);
        return answers;
    }

    // Gauss-Jordan with the largest pivot of the column. The solver of the module has another form.
    private static double[]? Solve(double[,] matrix, double[] right, Joint[] joints, State[] states)
    {
        var n = joints.Length;
        var rows = Enumerable.Range(0, n).Select(i =>
        {
            var row = new double[n + 1];
            if (states[i].Known is { } known)
            {
                (row[i], row[n]) = (1, known);
                return row;
            }
            var part = joints[i].Part(states[i].Drives);
            for (var k = 0; k < n; k++)
                row[k] = part * matrix[i, k] + (k == i ? joints[i].Rotor + states[i].Slope : 0);
            row[n] = states[i].Effort + part * right[i];
            return row;
        }).ToList();
        for (var i = 0; i < n; i++)
        {
            var best = Enumerable.Range(i, n - i).MaxBy(k => Math.Abs(rows[k][i]));
            (rows[i], rows[best]) = (rows[best], rows[i]);
            if (Math.Abs(rows[i][i]) < 1e-12)
                return null;
            for (var k = 0; k < n; k++)
            {
                if (k != i)
                    rows[k] = [.. rows[k].Select((number, column) => number - rows[k][i] / rows[i][i] * rows[i][column])];
            }
        }
        return [.. rows.Select((row, i) => row[n] / row[i])];
    }

    private static (double[,] Matrix, double[] Right, Joint[] Joints) Draw(Random random, bool holds, bool inside)
    {
        var n = 1 + random.Next(4);
        double Any(double size) => size * (2 * random.NextDouble() - 1);
        var root = new double[n, n];
        for (var i = 0; i < n * n; i++)
            root[i / n, i % n] = Any(1);
        var matrix = new double[n, n];
        for (var i = 0; i < n; i++)
        {
            for (var k = 0; k < n; k++)
                matrix[i, k] = Enumerable.Range(0, n).Sum(m => root[i, m] * root[k, m]) + (i == k ? 0.05 : 0);
        }
        var joints = Enumerable.Range(0, n).Select(i =>
        {
            var back = holds && (i == 0 || random.Next(2) == 0) ? -2 * random.NextDouble() : random.Next(5) == 0 ? 0 : random.NextDouble();
            var limit = n * Math.Max(-back, 0) * matrix[i, i];
            var rotor = inside ? limit * (1.001 + random.NextDouble()) + 0.1 * random.NextDouble() : limit * random.NextDouble();
            var speed = random.Next(3) - 1;
            var high = Any(2);
            // The line of the motor falls when it pushes up. The wanted acceleration is for a joint that moves.
            var target = speed != 0 && random.Next(2) == 0 ? Any(3) : (double?)null;
            return new Joint(speed, target is null ? high : -2 - random.NextDouble() - 3, high, speed == 0 ? 0 : random.NextDouble() / 4, target, random.Next(3) == 0 ? 0 : random.NextDouble(), rotor, 0.2 + 0.8 * random.NextDouble(), back);
        }).ToArray();
        return (matrix, [.. joints.Select(_ => Any(3))], joints);
    }

    private static GearedPushes? Search(double[,] matrix, double[] right, Joint[] joints, out MotionFault? fault) =>
        GearedPushes.Of(matrix, right, 1, [.. joints.Select(joint => joint.Row())], [.. joints.Select(_ => 1e-10)], joints.Length, out fault);

    // How many of the random cases have one answer, and the largest difference of the search with it. A case with no slope is linear in pieces, as in the sheet.
    private static (int One, double Difference) Count(bool holds)
    {
        var random = new Random(holds ? 41 : 14);
        var machines = Enumerable.Range(0, 4500).Select(_ => Draw(random, holds, inside: true)).ToList();
        double? Difference((double[,] Matrix, double[] Right, Joint[] Joints) machine)
        {
            var (matrix, right, joints) = machine;
            var answers = Answers(matrix, right, joints);
            if (answers.Count != 1)
                return null;
            var found = Search(matrix, right, joints, out var fault);
            Assert.Null(fault);
            var size = 1 + answers[0].Max(Math.Abs);
            return answers[0].Zip(found!.Moves, (a, b) => Math.Abs(a - b)).Max() / size;
        }
        var differences = machines.AsParallel().Select(Difference).OfType<double>().ToList();
        return (differences.Count, differences.Max());
    }

    private static readonly string[] Names =
    [
        "eta back of 0 or more: cases with one answer", "holding screws, inside the condition: cases with one answer", "largest relative difference of the sweeps", "outside the condition: word",
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Search_Finds_The_One_Answer_Of_Case_MOT_41(bool holds)
    {
        var (one, difference) = Count(holds);
        MotionCase.Judge("MOT-41.json", new() { [Names[holds ? 1 : 0]] = one, [Names[2]] = difference }, Names[holds ? 0 : 1], Names[3]);
    }

    // Outside the condition, the list of states has sometimes no answer and sometimes two. The search then gives no number when a screw that can jam moves.
    [Fact]
    public void A_Screw_That_Can_Jam_Gives_No_Number_In_Case_MOT_41()
    {
        var random = new Random(3);
        var (none, many, numbers) = (0, 0, 0);
        for (var i = 0; i < 2000; i++)
        {
            var (matrix, right, joints) = Draw(random, holds: true, inside: false);
            var answers = Answers(matrix, right, joints);
            (none, many) = (none + (answers.Count == 0 ? 1 : 0), many + (answers.Count > 1 ? 1 : 0));
            if (Search(matrix, right, joints, out var fault) is not { } found)
            {
                Assert.Equal(MotionFault.Jams, fault);
                continue;
            }
            numbers++;
            // The screws that can jam stand still in this answer, and the answer is a true one.
            Assert.Contains(answers, answer => answer.Zip(found.Moves, (a, b) => Math.Abs(a - b)).Max() < 1e-6 * (1 + answer.Max(Math.Abs)));
            Assert.All(Enumerable.Range(0, joints.Length).Where(k => joints[k].Back < 0 && joints[k].Rotor <= joints.Length * -joints[k].Back * matrix[k, k]), k => Assert.Equal(0, found.Pieces[k].Direction));
        }
        Assert.True(none > 100 && many > 100 && numbers > 100, $"{none} {many} {numbers}");
        MotionCase.Judge("MOT-41.json", [], new Dictionary<string, string> { [Names[3]] = Verdicts.Token(Verdict.NotVerified) }, Names[..3]);
    }
}
