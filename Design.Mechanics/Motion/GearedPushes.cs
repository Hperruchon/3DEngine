namespace Design.Mechanics.Motion;

// One piece of what a motor or a friction can give to a joint, as a function of x, the change of its speed in the step. A free piece has one effort for each
// x: Low - Slope x, and Low is High. A fixed piece has one x, and the effort is between Low and High. Direction is the sign of the motion, or 0 at rest.
public readonly record struct PushPiece(double? At, double Low, double High, double Slope, double Direction)
{
    public static PushPiece Free(double push, double slope, double direction) => new(null, push, push, slope, direction);

    public static PushPiece Fixed(double at, double low, double high, double direction) => new(at, low, high, 0, direction);
}

// One joint: its pieces from the smallest x to the largest one, free and fixed one after the other, with an effort that never rises. Started has the pieces of
// a joint that left its rest: a friction is then smaller. First is the piece where the search starts.
public sealed record GearedRow(MotorAtJoint Side, PushPiece[] Pieces, int First, PushPiece[]? Started = null)
{
    private static readonly MotorAtJoint NoMotor = new(0, 0);

    public static GearedRow Passive(params PushPiece[] pieces) => new(NoMotor, pieces, 0);

    // A joint that nothing changes from the outside of the calculation: its x is known.
    public static GearedRow Known(double at) => Passive(PushPiece.Fixed(at, double.NegativeInfinity, double.PositiveInfinity, 0));

    // A joint at rest with a friction and stops. A side with a stop has no piece.
    public static GearedRow Rest(MotorAtJoint side, PushRange range)
    {
        PushPiece[] Of(double low, double high)
        {
            var pieces = new List<PushPiece> { PushPiece.Fixed(0, low, high, 0) };
            if (double.IsFinite(high))
                pieces.Insert(0, PushPiece.Free(high, 0, -1));
            if (double.IsFinite(low))
                pieces.Add(PushPiece.Free(low, 0, 1));
            return [.. pieces];
        }
        return new(side, Of(range.Low, range.High), double.IsFinite(range.High) ? 1 : 0, Of(range.LowMoving, range.HighMoving));
    }
}

// The motion of a step when motors drive some joints through a transmission with a loss (docs/design/sheets/pieces-reliees.md, sections 3.8 and 3.9).
// The parts of the machine want A x = r + h T, with T the effort that each motor side gives to them. The motor side gives J x + s h T = h P: P is in its
// pieces, and s is 1 / Forward when the motor drives the load, or Back when the load drives the motor. Nothing divides by s: it can be 0.
//
// Moves    x.
// Pushes   T.
// Efforts  P. At rest it is T.
// Pieces   the piece of each joint.
public sealed record GearedPushes(double[] Moves, double[] Pushes, double[] Efforts, PushPiece[] Pieces)
{
    private const int MostRounds = 2000;

    // The answer, or null with the reason. The search supposes one piece and one sense of the load for each joint, solves directly and checks. It then changes the
    // first joint that does not fit, by one piece. When each Back is 0 or more, there is one answer.
    //
    // count   how many joints of the machine move. A screw that holds alone can jam: it has one answer only when the inertia of its rotor is larger than
    //         this count x |Back| x the inertia of the load. If not, a motion of this screw has no number.
    // slack   the rounding of each effort, and time x slack / mass is the rounding of a speed.
    public static GearedPushes? Of(double[,] matrix, double[] right, double step, GearedRow[] rows, double[] slack, int count, out MotionFault? fault)
    {
        int[] at = [.. rows.Select(row => row.First)];
        var (drives, started) = (new bool[rows.Length], new bool[rows.Length]);
        PushPiece[] PiecesOf(int joint) => started[joint] ? rows[joint].Started! : rows[joint].Pieces;
        var mayJam = rows.Any(row => row.Side.Back < 0);

        for (var round = 0; round < MostRounds; round++)
        {
            PushPiece[] pieces = [.. rows.Select((_, joint) => PiecesOf(joint)[at[joint]])];
            if (Solve(matrix, right, step, rows, pieces, drives) is not { } moves)
                break;
            double[] pushes = [.. right.Select((number, row) => (moves.Select((move, column) => matrix[row, column] * move).Sum() - number) / step)];
            double PartOf(int joint, double direction) => rows[joint].Side.PartOfLoad(pushes[joint] * direction > 0) * pushes[joint];
            double Needed(int joint, double direction) => PartOf(joint, direction) + rows[joint].Side.RotorInertia * moves[joint] / step;

            // The change that one joint needs: another piece, or the other sense of its load.
            (int Piece, bool Turns) Change(int joint)
            {
                var piece = pieces[joint];
                if (piece.At is not null)
                    return Needed(joint, piece.Direction == 0 ? -1 : piece.Direction) > piece.High + slack[joint] ? (-1, false)
                        : Needed(joint, piece.Direction == 0 ? 1 : piece.Direction) < piece.Low - slack[joint] ? (1, false) : (0, false);
                if (Math.Abs(pushes[joint]) > slack[joint] && rows[joint].Side is not { Forward: 1, Back: 1 } && drives[joint] != pushes[joint] * piece.Direction > 0)
                    return (0, true);
                var (all, speed) = (PiecesOf(joint), step * slack[joint] / (matrix[joint, joint] + rows[joint].Side.RotorInertia));
                return at[joint] > 0 && moves[joint] < all[at[joint] - 1].At - speed ? (-1, false)
                    : at[joint] < all.Length - 1 && moves[joint] > all[at[joint] + 1].At + speed ? (1, false) : (0, false);
            }

            if (Enumerable.Range(0, rows.Length).Select(joint => (Joint: joint, Change: Change(joint))).FirstOrDefault(joint => joint.Change != (0, false)) is { Change: not (0, false) } wrong)
            {
                var (joint, (piece, turns)) = wrong;
                at[joint] += piece;
                drives[joint] = turns ? !drives[joint] : pushes[joint] * PiecesOf(joint)[at[joint]].Direction > 0;
                continue;
            }
            var starts = Enumerable.Range(0, rows.Length).Where(joint => rows[joint].Started is not null && !started[joint] && pieces[joint].At is null).ToList();
            if (starts.Count > 0)
            {
                starts.ForEach(joint => started[joint] = true);
                continue;
            }

            bool CanJam(int joint) => rows[joint].Side.Back < 0 && pieces[joint].Direction != 0
                && !(rows[joint].Side.RotorInertia > count * -rows[joint].Side.Back * matrix[joint, joint]);
            if (!moves.Concat(pushes).All(double.IsFinite) || Enumerable.Range(0, rows.Length).Any(CanJam))
                break;
            fault = null;
            return new(moves, pushes, [.. pieces.Select((piece, joint) => piece.At is null ? piece.Low - piece.Slope * moves[joint] : piece.Direction == 0 ? pushes[joint] : Needed(joint, piece.Direction))], pieces);
        }
        fault = mayJam ? MotionFault.Jams : MotionFault.Limits;
        return null;
    }

    private static double[]? Solve(double[,] matrix, double[] right, double step, GearedRow[] rows, PushPiece[] pieces, bool[] drives)
    {
        var (all, numbers) = (new double[rows.Length, rows.Length], new double[rows.Length]);
        for (var row = 0; row < rows.Length; row++)
        {
            if (pieces[row].At is { } known)
            {
                (all[row, row], numbers[row]) = (1, known);
                continue;
            }
            var part = rows[row].Side.PartOfLoad(drives[row]);
            for (var column = 0; column < rows.Length; column++)
                all[row, column] = part * matrix[row, column];
            all[row, row] += rows[row].Side.RotorInertia + step * pieces[row].Slope;
            numbers[row] = part * right[row] + step * pieces[row].Low;
        }
        return Ground.LinearSystem.Solve(all, numbers);
    }
}
