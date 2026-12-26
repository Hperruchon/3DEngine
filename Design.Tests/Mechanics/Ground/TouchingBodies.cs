using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Values;

namespace Design.Tests.Mechanics.Ground;

// Bodies that are free in space, and the places where they touch. It gives the matrix, the speeds and the pushes of ContactSolver. eng/long-cases
// compiles this file too.
internal sealed class TouchingBodies
{
    public sealed record Body(double Mass, SymmetricMatrix Inertia, SymmetricMatrix InverseInertia, Vector3D Velocity, Vector3D TurnRate)
    {
        // The energy of the motion.
        public double Energy => (Mass * Velocity.Dot(Velocity) + TurnRate.Dot(Inertia * TurnRate)) / 2;
    }

    // The normal goes from the other body to this one. The arms go from the two mass centres to the place. Other -1 is the floor, which never moves.
    public sealed record Place(int Body, int Other, Vector3D Normal, Vector3D Arm, Vector3D OtherArm, double Friction, double Bounce = 0);

    public List<Body> Bodies { get; } = [];

    public List<Place> Places { get; } = [];

    // What the joints hold: each line is one speed between two bodies that stays 0. A second way for LinkedParts, which has no such lines.
    public List<(int Body, Vector3D Along, Vector3D Turn)[]> Held { get; } = [];

    // The axis is the axis of the pivot or of the slider, and the arms go from the two mass centres to the joint.
    public void Join(int body, int other, Vector3D axis, Vector3D arm, Vector3D otherArm, bool isPivot)
    {
        var axes = Axes(axis);
        Held.AddRange((isPivot ? axes : axes[1..]).Select(way => new[] { (body, way, arm.Cross(way)), (other, -way, -otherArm.Cross(way)) }));
        Held.AddRange((isPivot ? axes[1..] : axes).Select(way => new[] { (body, default(Vector3D), way), (other, default(Vector3D), -way) }));
    }

    // The speeds of the bodies after the pushes at the places.
    public (Vector3D Velocity, Vector3D TurnRate)[] After(double[] pushes)
    {
        var rows = Places.SelectMany(place => Axes(place.Normal).Select(axis => Lines(place, axis).ToArray())).ToArray();
        var holds = Hold(rows);
        var all = rows.Zip(pushes).Concat(Held.Select((line, i) => (line, -pushes.Select((push, row) => push * holds[row][i]).Sum()))).ToArray();
        return [.. Bodies.Select((body, i) =>
        {
            var (velocity, turnRate) = (body.Velocity, body.TurnRate);
            foreach (var (lines, push) in all)
                foreach (var line in lines.Where(line => line.Body == i))
                    (velocity, turnRate) = (velocity + line.Along * (push / body.Mass), turnRate + body.InverseInertia * line.Turn * push);
            return (velocity, turnRate);
        })];
    }

    private double Answer((int Body, Vector3D Along, Vector3D Turn)[] row, (int Body, Vector3D Along, Vector3D Turn)[] column) => (
        from one in row
        from two in column
        where one.Body == two.Body
        select one.Along.Dot(two.Along) / Bodies[one.Body].Mass + one.Turn.Dot(Bodies[one.Body].InverseInertia * two.Turn)).Sum();

    // What each joint line gives for each push of 1: it stops what this push does to the line.
    private double[][] Hold((int Body, Vector3D Along, Vector3D Turn)[][] rows)
    {
        var count = Held.Count;
        return [.. rows.Select(row =>
        {
            // Gauss, with the largest number of each column.
            var table = Held.Select(line => (double[])[.. Held.Select(other => Answer(line, other)), Answer(line, row)]).ToArray();
            for (var k = 0; k < count; k++)
            {
                var most = Enumerable.Range(k, count - k).MaxBy(i => Math.Abs(table[i][k]));
                (table[k], table[most]) = (table[most], table[k]);
                for (var i = 0; i < count; i++)
                    if (i != k && table[i][k] / table[k][k] is var part)
                        for (var j = k; j <= count; j++)
                            table[i][j] -= part * table[k][j];
            }
            return Enumerable.Range(0, count).Select(k => table[k][count] / table[k][k]).ToArray();
        })];
    }

    // A solid block. Its turn puts it in the world.
    public static Body Block(double mass, Vector3D size, UnitQuaternion turn, Vector3D velocity = default, Vector3D turnRate = default)
    {
        double Side(double one, double two) => mass * (one * one + two * two) / 12;
        var (x, y, z) = (Side(size.Y, size.Z), Side(size.X, size.Z), Side(size.X, size.Y));
        return new(mass, new SymmetricMatrix(x, y, z, 0, 0, 0).TurnedBy(turn), new SymmetricMatrix(1 / x, 1 / y, 1 / z, 0, 0, 0).TurnedBy(turn), velocity, turnRate);
    }

    // Fall: the speed that the weight gives to each body in the step.
    public (double[,] Answers, double[] Speeds, Push[] Pushes) Rows(Vector3D fall = default)
    {
        var rows = Places.SelectMany(place => Axes(place.Normal).Select(axis => Lines(place, axis).ToArray())).ToArray();
        var answers = new double[rows.Length, rows.Length];
        var speeds = new double[rows.Length];
        for (var row = 0; row < rows.Length; row++)
        {
            speeds[row] = rows[row].Sum(line => line.Along.Dot(Bodies[line.Body].Velocity + fall) + line.Turn.Dot(Bodies[line.Body].TurnRate));
            for (var column = 0; column <= row; column++)
                foreach (var one in rows[row])
                    foreach (var two in rows[column])
                        if (one.Body == two.Body)
                            answers[row, column] += one.Along.Dot(two.Along) / Bodies[one.Body].Mass + one.Turn.Dot(Bodies[one.Body].InverseInertia * two.Turn);
            for (var column = 0; column < row; column++)
                answers[column, row] = answers[row, column];
        }
        if (Held.Count > 0)
        {
            var holds = Hold(rows);
            for (var row = 0; row < rows.Length; row++)
                for (var column = 0; column <= row; column++)
                    answers[column, row] = answers[row, column] -= Held.Select((line, i) => Answer(rows[row], line) * holds[column][i]).Sum();
        }
        return (answers, speeds, [.. Places.Select(place => new Push(PushKind.Contact, place.Friction))]);
    }

    // Solves the pushes of the instant. Null, or the first fault of the law or of the energy.
    public string? Fault(out bool isSolved, List<double>? found = null)
    {
        var (answers, speeds, pushes) = Rows();
        var answer = ContactSolver.Solve(answers, speeds, pushes, ValueState.Typed);
        found?.AddRange(answer.Pushes);
        isSolved = answer.IsSolved;
        if (!isSolved)
            return null;
        var after = ContactLaw.SpeedsAfter(answers, speeds, answer.Pushes);
        var gain = answer.Pushes.Select((push, row) => push * (speeds[row] + after[row]) / 2).Sum();
        return gain > 1e-9 * Bodies.Sum(body => body.Energy) ? $"it gives {gain} J" : ContactLaw.Fault(answers, speeds, pushes, answer.Pushes);
    }

    // Solves the whole shock with the bounces of the places. Null, or the first fault.
    public string? ShockFault(out bool isSolved, out double closing, List<double>? found = null)
    {
        var (answers, speeds, pushes) = Rows();
        double[] bounces = [.. Places.Select(place => place.Bounce)];
        var shock = GroundShock.Of(answers, speeds, pushes, bounces, ValueState.Typed);
        found?.AddRange(shock?.All ?? []);
        (isSolved, closing) = (shock is not null, 0);
        return shock is null ? null : ShockLaw.Fault(answers, speeds, pushes, bounces, shock, Bodies.Sum(body => body.Energy), out closing);
    }

    private static Vector3D[] Axes(Vector3D normal)
    {
        var side = (Math.Abs(normal.X) < 0.6 ? new Vector3D(1, 0, 0) : new Vector3D(0, 1, 0)).Cross(normal).Unit();
        return [normal, side, normal.Cross(side)];
    }

    // The bodies that one row moves, with the axis and its moment.
    private static IEnumerable<(int Body, Vector3D Along, Vector3D Turn)> Lines(Place place, Vector3D axis)
    {
        yield return (place.Body, axis, place.Arm.Cross(axis));
        if (place.Other >= 0)
            yield return (place.Other, -axis, -place.OtherArm.Cross(axis));
    }
}
