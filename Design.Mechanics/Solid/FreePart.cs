namespace Design.Mechanics.Solid;

// A part that nothing holds: it flies, or joints and contacts push it and all their forces are loads (docs/design/sheets/resistance.md, section B4). Its own mass balances the loads. The
// weight is not a load here: it gives each grain of the part the same acceleration, and so no stress. DensityKgPerMm3: the mass of the part over its volume. TurnRate: how the part turns at
// this instant, in rad/s along the axes of the grid.
public sealed record FreePart(double DensityKgPerMm3, Vector3D TurnRate)
{
    private const double MmPerM = 1000;

    // The integral of the curve of each node over the material, and the integral of the curve times the place. An acceleration that changes evenly over the part then has its exact loads.
    internal static (double[] Volumes, Vector3D[] Moments) Shares(Grid grid)
    {
        var (volumes, moments) = (new double[grid.NodeCount], new Vector3D[grid.NodeCount]);
        double[] whole = [1.0 / 6, 4.0 / 6, 1.0 / 6];
        foreach (var copy in Enumerable.Range(0, grid.CopyCount).Where(grid.IsFull))
        {
            var (nodes, size, weights) = (grid.NodesOf(copy), grid.SizeMm(copy), grid.WeightsOf(copy));
            if (weights is null)
                for (var node = 0; node < nodes.Length; node++)
                    Add(nodes[node], size.X * size.Y * size.Z * (whole[node % 3] * whole[node / 3 % 3] * whole[node / 9]), grid.PlaceMm(nodes[node]));
            for (var point = 0; point < weights?.Length; point++)
            {
                var place = new Vector3D(CutCell.Places[point % CutCell.Along], CutCell.Places[point / CutCell.Along % CutCell.Along], CutCell.Places[point / CutCell.Along / CutCell.Along]);
                var parts = Element27.Parts(place);
                for (var node = 0; node < nodes.Length; node++)
                    Add(nodes[node], weights[point] * parts[node], grid.PlaceMm(nodes[0]) + new Vector3D(place.X * size.X, place.Y * size.Y, place.Z * size.Z));
            }
        }
        return (volumes, moments);

        void Add(int node, double volume, Vector3D placeMm) => (volumes[node], moments[node]) = (volumes[node] + volume, moments[node] + placeMm * volume);
    }

    // The volume, its middle, and the inertia of the volume about this middle, in mm5. A part with a wrong density or almost no width has no inertia.
    private static (double Volume, Vector3D Middle, double[,] Inertia) Body(Grid grid, double[] volumes, Vector3D[] moments)
    {
        var volume = volumes.Sum();
        var middle = moments.Aggregate(new Vector3D(0, 0, 0), (sum, moment) => sum + moment) * (1 / volume);
        var inertia = new double[3, 3];
        for (var node = 0; node < volumes.Length; node++)
        {
            var (arm, moment) = (grid.PlaceMm(node) - middle, moments[node] - middle * volumes[node]);
            var all = arm.Dot(moment);
            double[] arms = [arm.X, arm.Y, arm.Z], its = [moment.X, moment.Y, moment.Z];
            for (var row = 0; row < 3; row++)
                for (var column = row; column < 3; column++)
                    inertia[row, column] += (row == column ? all : 0) - (arms[row] * its[column] + arms[column] * its[row]) / 2;
        }
        (inertia[1, 0], inertia[2, 0], inertia[2, 1]) = (inertia[0, 1], inertia[0, 2], inertia[1, 2]);
        return (volume, middle, inertia);
    }

    // At 3 x node + direction: the forces of the own mass against the loads, whose sum and moment about a place are given. Null: almost no width.
    internal double[]? LoadsN(Grid grid, Vector3D forceN, Vector3D momentNmm, Vector3D aboutMm)
    {
        if (!(DensityKgPerMm3 > 0 && double.IsFinite(DensityKgPerMm3) && double.IsFinite(TurnRate.Length())))
            throw new InvalidOperationException("The density of a part is above 0, and its turn is a number.");
        var (volumes, moments) = Shares(grid);
        var (volume, middle, inertia) = Body(grid, volumes, moments);
        // The turn of the part is Euler's equation of a stiff body, with a density of 1: the force of each mm3 is density x acceleration.
        var density = DensityKgPerMm3 / MmPerM;
        var spin = new Vector3D(Row(0), Row(1), Row(2));
        var moment = momentNmm + (aboutMm - middle).Cross(forceN) - TurnRate.Cross(spin) * density;
        if (SymmetricSolver.Of(inertia)?.Solve([moment.X, moment.Y, moment.Z]) is not { } turns)
            return null;
        var (even, turn) = (forceN * (1 / volume), new Vector3D(turns[0], turns[1], turns[2]));
        return [.. volumes.Zip(moments).SelectMany(node =>
        {
            var arm = node.Second - middle * node.First;
            var force = -(even * node.First + turn.Cross(arm) + TurnRate.Cross(TurnRate.Cross(arm)) * density);
            return new[] { force.X, force.Y, force.Z };
        })];

        double Row(int row) => inertia[row, 0] * TurnRate.X + inertia[row, 1] * TurnRate.Y + inertia[row, 2] * TurnRate.Z;
    }

    // Springs that stop the six movements of a stiff part and nothing more: three at one corner, two at the corner that is the farthest from it, and one at the corner that is the farthest
    // from their line. So they feel no force when the loads balance.
    internal static Spring[] Hold(Grid grid, double stiffnessMPa)
    {
        var corners = Enumerable.Range(0, grid.CopyCount).Where(grid.IsFull).SelectMany(copy => grid.CornersOf(copy).Select(place => (Copy: copy, Place: place))).ToList();
        var first = corners[0];
        var second = corners.MaxBy(corner => (corner.Place - first.Place).Length());
        var line = (second.Place - first.Place).Unit();
        var third = corners.MaxBy(corner => line.Cross(corner.Place - first.Place).Length());
        var across = line.Cross(third.Place - first.Place).Unit();
        var size = grid.SizeMm(first.Copy);
        var stiffness = stiffnessMPa * Math.Min(size.X, Math.Min(size.Y, size.Z));
        return [At(first, line), At(first, across), At(first, line.Cross(across)), At(second, across), At(second, line.Cross(across)), At(third, across)];

        Spring At((int Copy, Vector3D Place) corner, Vector3D direction) => new(new(corner.Copy, corner.Place, direction, 1), direction, stiffness);
    }

    // The same movements with no move and no turn of the part as a whole. The springs of Hold are at one place of one grid, and three grids need the same view.
    internal static double[]? AboutTheMiddle(Grid grid, double[] movementsMm)
    {
        var (volumes, moments) = Shares(grid);
        var (volume, middle, inertia) = Body(grid, volumes, moments);
        var (move, turn) = (new Vector3D(0, 0, 0), new Vector3D(0, 0, 0));
        for (var node = 0; node < volumes.Length; node++)
            if (grid.HasMaterial(node))
                (move, turn) = (move + At(node) * volumes[node], turn + (moments[node] - middle * volumes[node]).Cross(At(node)));
        if (SymmetricSolver.Of(inertia)?.Solve([turn.X, turn.Y, turn.Z]) is not { } turns)
            return null;
        return [.. Enumerable.Range(0, volumes.Length).SelectMany(node =>
        {
            var left = At(node) - move * (1 / volume) - new Vector3D(turns[0], turns[1], turns[2]).Cross(grid.PlaceMm(node) - middle);
            return new[] { left.X, left.Y, left.Z };
        })];

        Vector3D At(int node) => new(movementsMm[3 * node], movementsMm[3 * node + 1], movementsMm[3 * node + 2]);
    }
}
