using Design.Mechanics;
using Design.Mechanics.Motion;

namespace Design.Tests.Mechanics;

// The second calculation of LinkedParts, with nothing of its method. Each part is some heavy points, so there is no inertia and no turn speed. The place
// of a part is a matrix with its first and second change in time, from the product rule. The effort of a joint comes from the virtual work: what each
// point needs, times the move of this point when only this joint moves. The force in a joint comes from all the points that the joint carries.
internal sealed class MassPointJudge(IReadOnlyList<MassPointJudge.Part> parts, IReadOnlyList<MassPointJudge.Joint> joints, int held, double[,] place, Vector3D gravity)
{
    // The points of a part in its frame, with their masses.
    public sealed record Part((double Mass, Vector3D Point)[] Points);

    public sealed record Joint(JointKind Kind, int Parent, int Child, double[,] InParent, double[,] InChild);

    // A force of the outside at a point of the frame of Body. The part Against, if there is one, gets the opposite force.
    public readonly record struct Push(int Body, int? Against, Vector3D Point, Vector3D Force);

    // A matrix of 4 x 4 numbers, its speed and its acceleration.
    public readonly record struct Moving(double[,] At, double[,] Speed, double[,] Change)
    {
        public static Moving operator *(Moving left, Moving right) => new(
            Times(left.At, right.At),
            Sum(Times(left.Speed, right.At), Times(left.At, right.Speed)),
            Sum(Times(left.Change, right.At), Times(left.Speed, right.Speed), Times(left.Speed, right.Speed), Times(left.At, right.Change)));

        // From T U = 1: T' U + T U' = 0, and T'' U + 2 T' U' + T U'' = 0.
        public Moving Inverse()
        {
            var back = Back(At);
            var speed = Scaled(Times(back, Times(Speed, back)), -1);
            return new(back, speed, Scaled(Times(back, Sum(Times(Change, back), Scaled(Times(Speed, speed), 2))), -1));
        }
    }

    public static Moving Still(double[,] matrix) => new(matrix, new double[4, 4], new double[4, 4]);

    // The place of each part.
    public Moving[] Places(IReadOnlyList<JointMotion> motions)
    {
        var places = new Moving?[parts.Count];
        places[held] = Still(place);
        while (places.Any(found => found is null))
            for (var i = 0; i < joints.Count; i++)
            {
                var joint = joints[i];
                var link = Still(joint.InParent) * Moved(joint.Kind, motions[i]) * Still(Back(joint.InChild));
                if (places[joint.Parent] is { } parent)
                    places[joint.Child] ??= parent * link;
                else if (places[joint.Child] is { } child)
                    places[joint.Parent] = child * link.Inverse();
            }
        return [.. places.Select(found => found!.Value)];
    }

    // The effort of each joint, and the whole force and moment on its child at the origin of InChild. Size is the sum of the lengths of the forces and
    // of their moments: the rounding is in proportion to it.
    public (double Effort, Vector3D Force, Vector3D Moment)[] Forces(IReadOnlyList<JointMotion> motions, IReadOnlyList<Push> pushes, out double size)
    {
        var places = Places(motions);
        var needs = new List<(int Part, Vector3D At, Vector3D Force)>();
        for (var part = 0; part < parts.Count; part++)
            foreach (var (mass, point) in parts[part].Points)
                needs.Add((part, On(places[part].At, point), (On(places[part].Change, point) - gravity) * mass));
        foreach (var push in pushes)
        {
            var at = On(places[push.Body].At, push.Point);
            needs.Add((push.Body, at, -push.Force));
            if (push.Against is { } against)
                needs.Add((against, at, push.Force));
        }
        size = needs.Sum(need => need.Force.Length() * (1 + need.At.Length()));

        return [.. joints.Select((joint, i) =>
        {
            var alone = Places([.. motions.Select((motion, other) => new JointMotion(motion.Value, other == i ? 1 : 0, 0))]);
            var effort = needs.Sum(need => need.Force.Dot(On(Times(alone[need.Part].Speed, Back(places[need.Part].At)), need.At)));

            var carried = Beyond(i);
            var sign = carried.Contains(joint.Child) ? 1 : -1;
            var origin = On(Times(places[joint.Child].At, joint.InChild), default);
            var (force, moment) = (default(Vector3D), default(Vector3D));
            foreach (var need in needs.Where(need => carried.Contains(need.Part)))
                (force, moment) = (force + need.Force * sign, moment + (need.At - origin).Cross(need.Force) * sign);
            return (effort, force, moment);
        })];
    }

    // The acceleration of each joint, when the efforts of the joints and the pushes are given. Each point has a mass, a move for each joint and an
    // acceleration that comes from the speeds alone. The virtual work gives one line for each joint, and an elimination with the largest number first
    // solves them. A fixed joint has the acceleration 0.
    public double[] Accelerations(IReadOnlyList<double> values, IReadOnlyList<double> speeds, IReadOnlyList<double> efforts, IReadOnlyList<Push> pushes)
    {
        var count = joints.Count;
        var places = Places([.. values.Zip(speeds, (value, speed) => new JointMotion(value, speed, 0))]);
        var moves = Enumerable.Range(0, count).Select(i => Places([.. values.Select((value, other) => new JointMotion(value, joints[i].Kind != JointKind.Fixed && other == i ? 1 : 0, 0))])).ToArray();
        var lines = new double[count, count + 1];
        for (var i = 0; i < count; i++)
        {
            lines[i, count] = efforts[i];
            foreach (var push in pushes)
            {
                var at = On(places[push.Body].At, push.Point);
                lines[i, count] += push.Force.Dot(On(moves[i][push.Body].Speed, push.Point));
                if (push.Against is { } against)
                    lines[i, count] -= push.Force.Dot(On(Times(moves[i][against].Speed, Back(places[against].At)), at));
            }
            for (var part = 0; part < parts.Count; part++)
                foreach (var (mass, point) in parts[part].Points)
                {
                    var move = On(moves[i][part].Speed, point) * mass;
                    lines[i, count] += move.Dot(gravity - On(places[part].Change, point));
                    for (var j = 0; j < count; j++)
                        lines[i, j] += move.Dot(On(moves[j][part].Speed, point));
                }
            if (joints[i].Kind == JointKind.Fixed)
                (lines[i, i], lines[i, count]) = (1, 0);
        }
        return Solved(lines);
    }

    private static double[] Solved(double[,] lines)
    {
        var count = lines.GetLength(0);
        for (var column = 0; column < count; column++)
        {
            var largest = Enumerable.Range(column, count - column).MaxBy(row => Math.Abs(lines[row, column]));
            for (var i = 0; i <= count; i++)
                (lines[column, i], lines[largest, i]) = (lines[largest, i], lines[column, i]);
            for (var row = 0; row < count; row++)
            {
                var factor = row == column ? 0 : lines[row, column] / lines[column, column];
                for (var i = column; i <= count; i++)
                    lines[row, i] -= factor * lines[column, i];
            }
        }
        return [.. Enumerable.Range(0, count).Select(row => lines[row, count] / lines[row, row])];
    }

    // The parts that lose the held part when the joint is away.
    private HashSet<int> Beyond(int away)
    {
        var rest = new HashSet<int> { held };
        while (joints.Where((_, i) => i != away).FirstOrDefault(joint => rest.Contains(joint.Parent) != rest.Contains(joint.Child)) is { } joint)
            rest.UnionWith([joint.Parent, joint.Child]);
        return [.. Enumerable.Range(0, parts.Count).Except(rest)];
    }

    // The matrix of a turn about any axis of the length 1 (formula of Rodrigues), then a move.
    public static double[,] Matrix(Vector3D axis, double angle, Vector3D move)
    {
        var (sine, cosine) = Math.SinCos(angle);
        var (x, y, z) = axis;
        var rest = 1 - cosine;
        return new[,]
        {
            { cosine + x * x * rest, x * y * rest - z * sine, x * z * rest + y * sine, move.X },
            { y * x * rest + z * sine, cosine + y * y * rest, y * z * rest - x * sine, move.Y },
            { z * x * rest - y * sine, z * y * rest + x * sine, cosine + z * z * rest, move.Z },
            { 0, 0, 0, 1 },
        };
    }

    // A point after the matrix.
    public static Vector3D On(double[,] matrix, Vector3D point) => new(
        matrix[0, 0] * point.X + matrix[0, 1] * point.Y + matrix[0, 2] * point.Z + matrix[0, 3],
        matrix[1, 0] * point.X + matrix[1, 1] * point.Y + matrix[1, 2] * point.Z + matrix[1, 3],
        matrix[2, 0] * point.X + matrix[2, 1] * point.Y + matrix[2, 2] * point.Z + matrix[2, 3]);

    private static Moving Moved(JointKind kind, JointMotion motion)
    {
        var (value, speed, change) = motion;
        var (matrix, first, second) = (Matrix(new(0, 0, 1), kind == JointKind.Pivot ? value : 0, new(0, 0, kind == JointKind.Slider ? value : 0)), new double[4, 4], new double[4, 4]);
        if (kind == JointKind.Slider)
            (first[2, 3], second[2, 3]) = (speed, change);
        if (kind == JointKind.Pivot)
        {
            var (sine, cosine) = Math.SinCos(value);
            (first[0, 0], first[0, 1], first[1, 0], first[1, 1]) = (-sine * speed, -cosine * speed, cosine * speed, -sine * speed);
            var (alongSine, alongCosine) = (-cosine * speed * speed - sine * change, -sine * speed * speed + cosine * change);
            (second[0, 0], second[0, 1], second[1, 0], second[1, 1]) = (alongSine, -alongCosine, alongCosine, alongSine);
        }
        return new(matrix, first, second);
    }

    private static double[,] Each(Func<int, int, double> number)
    {
        var result = new double[4, 4];
        for (var row = 0; row < 4; row++)
            for (var column = 0; column < 4; column++)
                result[row, column] = number(row, column);
        return result;
    }

    private static double[,] Times(double[,] left, double[,] right) => Each((row, column) =>
        left[row, 0] * right[0, column] + left[row, 1] * right[1, column] + left[row, 2] * right[2, column] + left[row, 3] * right[3, column]);

    private static double[,] Sum(params double[][,] matrices) => Each((row, column) => matrices.Sum(matrix => matrix[row, column]));

    private static double[,] Scaled(double[,] matrix, double factor) => Each((row, column) => matrix[row, column] * factor);

    // The inverse of a turn and a move: the transpose, and the move turned back.
    private static double[,] Back(double[,] matrix) => Each((row, column) => (row, column) switch
    {
        (3, 3) => 1,
        (3, _) => 0,
        (_, 3) => -(matrix[0, row] * matrix[0, 3] + matrix[1, row] * matrix[1, 3] + matrix[2, row] * matrix[2, 3]),
        _ => matrix[column, row],
    });
}
