using Design.Contracts.Geometry;
using Design.Core.Queries;

namespace Design.Core.Export;

// ADR-0817 item 3 (row B7.6, TASK-1647): the triangles of a part as it lies on the plate: its down direction goes down, and its lowest point and its
// two near sides are at 0. Only + - * / and sqrt are used, so each platform gives the same bytes.
internal static class PrintPosition
{
    // Down is null for a part with no known face on the plate. It then keeps the turn of the drawing.
    public static Tessellation Of(Tessellation mesh, FlatGap.Point? down)
    {
        // Two vertices that are one vertex in the floats of the file stay one vertex after the turn, so a closed mesh stays closed.
        var known = new Dictionary<(float, float, float), (double X, double Y, double Z)>();
        var positions = new double[mesh.Positions.Length];
        var turn = down is { } way ? Turn(way) : null;
        for (var i = 0; i + 2 < positions.Length; i += 3)
        {
            var at = (X: mesh.Positions[i], Y: mesh.Positions[i + 1], Z: mesh.Positions[i + 2]);
            var key = ((float)at.X, (float)at.Y, (float)at.Z);
            if (!known.TryGetValue(key, out var point))
                known.Add(key, point = turn is null ? at : Turned(turn, at));
            (positions[i], positions[i + 1], positions[i + 2]) = point;
        }

        for (var axis = 0; axis < 3; axis++)
        {
            var least = double.PositiveInfinity;
            for (var i = axis; i < positions.Length; i += 3)
                least = Math.Min(least, positions[i]);
            for (var i = axis; i < positions.Length; i += 3)
                positions[i] -= least;
        }

        return mesh with { Positions = positions };
    }

    private static (double X, double Y, double Z) Turned(double[] turn, (double X, double Y, double Z) p)
        => ((turn[0] * p.X) + (turn[1] * p.Y) + (turn[2] * p.Z), (turn[3] * p.X) + (turn[4] * p.Y) + (turn[5] * p.Z), (turn[6] * p.X) + (turn[7] * p.Y) + (turn[8] * p.Z));

    // The turn that brings the unit direction d to (0, 0, -1). A direction that points up first turns by a half turn about X, so the divisor is 1 or
    // more. A face along an axis gives a turn of zeros and ones. It is a turn and never a mirror.
    private static double[] Turn(FlatGap.Point d)
    {
        var up = d.Z > 0;
        var (x, y, c) = (d.X, up ? -d.Y : d.Y, Math.Abs(d.Z));
        var s = 1 / (1 + c);

        // I + [v] + [v][v] / (1 + c), with v = d x (0, 0, -1) = (-y, x, 0).
        double[] turn = [1 - (x * x * s), -(x * y * s), x, -(x * y * s), 1 - (y * y * s), y, -x, -y, 1 - (((x * x) + (y * y)) * s)];
        if (up)
            foreach (var i in new[] { 1, 2, 4, 5, 7, 8 })
                turn[i] = -turn[i];
        return turn;
    }
}
