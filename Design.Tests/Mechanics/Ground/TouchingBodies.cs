using Design.Mechanics;
using Design.Mechanics.Ground;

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
    public sealed record Place(int Body, int Other, Vector3D Normal, Vector3D Arm, Vector3D OtherArm, double Friction);

    public List<Body> Bodies { get; } = [];

    public List<Place> Places { get; } = [];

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
        return (answers, speeds, [.. Places.Select(place => new Push(PushKind.Contact, place.Friction))]);
    }

    // Solves the pushes of the instant. Null, or the first fault of the law or of the energy.
    public string? Fault(out bool isSolved, List<double>? found = null)
    {
        var (answers, speeds, pushes) = Rows();
        var answer = ContactSolver.Solve(answers, speeds, pushes);
        found?.AddRange(answer.Pushes);
        isSolved = answer.IsSolved;
        if (!isSolved)
            return null;
        var after = ContactLaw.SpeedsAfter(answers, speeds, answer.Pushes);
        var gain = answer.Pushes.Select((push, row) => push * (speeds[row] + after[row]) / 2).Sum();
        return gain > 1e-9 * Bodies.Sum(body => body.Energy) ? $"it gives {gain} J" : ContactLaw.Fault(answers, speeds, pushes, answer.Pushes);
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
