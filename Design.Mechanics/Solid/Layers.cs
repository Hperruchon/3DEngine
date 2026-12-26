using Design.Values;

namespace Design.Mechanics.Solid;

// The nine numbers of a material that is not the same in its three directions (docs/design/sheets/resistance.md, section B5). In a print, 1 and 2 are in the layer and 3 goes
// through the layers. S: the stiffness for a pull along one direction, in MPa. G: the stiffness for a slip between two directions, in MPa. V12: the shrink along 2 for a pull along 1,
// over the stretch along 1.
public sealed record LayerNumbers(double S1, double S2, double S3, double G12, double G23, double G31, double V12, double V13, double V23)
{
    // The stretches along 1, 2 and 3 for a pull of 1 MPa along each of them.
    internal double[,] Stretches() => new[,] { { 1 / S1, -V12 / S1, -V13 / S1 }, { -V12 / S1, 1 / S2, -V23 / S2 }, { -V13 / S1, -V23 / S2, 1 / S3 } };

    // A material that is the same in each direction, and that gives way at least as much as this one under each stress and in each print direction (ADR-0831). So the loads of a part go at
    // least as far, over the whole part, as with the worst direction. For the numbers of the open study it is 2 to 3 % softer than the worst direction.
    public (double StiffnessMPa, double SideContraction) Softest()
    {
        LayeredMaterial.Check(this);
        var stretches = Stretches();
        return Enumerable.Range(0, 50).Select(hundredths => hundredths * 0.01).Select(side =>
        {
            var (low, high) = (0.0, Math.Min(Math.Min(S1, Math.Min(S2, S3)), 2 * (1 + side) * Math.Min(G12, Math.Min(G23, G31))));
            for (var cut = 0; cut < 60; cut++)
                (low, high) = (low + high) / 2 is var middle && GivesWayMore(1 / middle, side) ? (middle, high) : (low, middle);
            return (low, side);
        }).MaxBy(one => one.low);

        // The difference of the stretches is positive for each pull: its three corner determinants are.
        bool GivesWayMore(double one, double side)
        {
            var (a, b, c) = (one - stretches[0, 0], one - stretches[1, 1], one - stretches[2, 2]);
            var (d, e, f) = (-side * one - stretches[0, 1], -side * one - stretches[0, 2], -side * one - stretches[1, 2]);
            return a > 0 && a * b - d * d > 0 && a * (b * c - f * f) - d * (d * c - f * e) + e * (d * f - b * e) > 0;
        }
    }
}

// The material of a print as it lies in the part. Along: the direction 1, in the layer. Normal: the direction 3, through the layers. Both have a length of 1, in the frame of the part.
public sealed record LayeredMaterial(LayerNumbers Numbers, Vector3D Along, Vector3D Normal)
{
    // At 27 i + 9 k + 3 j + l: the stress on i and k for a stretch on j and l.
    internal double[] Stiffness()
    {
        if (!(Math.Abs(Along.Length() - 1) < 1e-9 && Math.Abs(Normal.Length() - 1) < 1e-9 && Math.Abs(Along.Dot(Normal)) < 1e-9))
            throw new ArgumentException("The two directions of a print have a length of 1 and a right angle between them.");
        var solver = Check(Numbers);
        double[][] pulls = [solver.Solve([1, 0, 0]), solver.Solve([0, 1, 0]), solver.Solve([0, 0, 1])];
        var second = Normal.Cross(Along);
        double[][] axes = [[Along.X, Along.Y, Along.Z], [second.X, second.Y, second.Z], [Normal.X, Normal.Y, Normal.Z]];
        double[] slips = [Numbers.G12, Numbers.G23, Numbers.G31];
        var all = new double[81];
        for (var at = 0; at < all.Length; at++)
        {
            var (i, k, j, l) = (at / 27, at / 9 % 3, at / 3 % 3, at % 3);
            for (var p = 0; p < 3; p++)
            {
                for (var q = 0; q < 3; q++)
                    all[at] += pulls[Math.Min(p, q)][Math.Max(p, q)] * (axes[p][i] * axes[p][k]) * (axes[q][j] * axes[q][l]);
                var (one, other) = (axes[p], axes[(p + 1) % 3]);
                all[at] += slips[p] * (one[i] * other[k] + other[i] * one[k]) * (one[j] * other[l] + other[j] * one[l]);
            }
        }
        return all;
    }

    // A material with other numbers would give work back when somebody pulls it.
    internal static SymmetricSolver Check(LayerNumbers numbers)
    {
        double[] above = [numbers.S1, numbers.S2, numbers.S3, numbers.G12, numbers.G23, numbers.G31];
        return above.All(number => number > 0 && double.IsFinite(number)) && SymmetricSolver.Of(numbers.Stretches()) is { } solver ? solver
            : throw new ArgumentException("No material has these nine numbers.", nameof(numbers));
    }
}

// The stresses that break a print, in MPa: a pull in the layer, a pull that takes two layers apart, and a slip between two layers (sections B5 and B6).
public sealed record LayerStrength(LowHigh InPlane, LowHigh Across, LowHigh Slip)
{
    // Two printed parts of a study broke 27 % and 34 % below the calculation (section B6).
    private const double PartOfPrint = 0.66;

    // The part of the strength that a stress uses: above 1 the print can break. Null when nobody knows a strength, and the word is then "not verified". normal: the direction through the
    // layers, or null when nobody knows it. The answer is then the one of the worst direction, and no look at some directions is necessary (ADR-0831).
    public double? Use(SymmetricMatrix stressMPa, Vector3D? normal)
    {
        if (normal is { } given && !(Math.Abs(given.Length() - 1) < 1e-9))
            throw new ArgumentException("The direction through the layers has a length of 1.", nameof(normal));
        if (Low(InPlane) is not { } inPlane || Low(Across) is not { } across || Low(Slip) is not { } slip)
            return null;
        var (least, most) = Ends(stressMPa);
        // The pull through the layers and the square of the slip between them.
        double pull, slipSquared;
        if (normal is { } direction)
        {
            var force = stressMPa * direction;
            pull = force.Dot(direction);
            slipSquared = (force - direction * pull).Dot(force - direction * pull);
        }
        else
        {
            // For one pull between the two ends, the largest slip is on the largest circle of Mohr. The sum of the two squares is then a parabola of the pull.
            var bend = 1 / (slip * slip) - 1 / (across * across);
            double[] pulls = bend > 0 ? [least, most, Math.Clamp((least + most) / (2 * slip * slip * bend), least, most)] : [least, most];
            pull = pulls.MaxBy(one => Squares(one, SlipSquared(one)));
            slipSquared = SlipSquared(pull);
        }
        var (x, y, z) = (stressMPa.XX - stressMPa.YY, stressMPa.YY - stressMPa.ZZ, stressMPa.ZZ - stressMPa.XX);
        var mises = Math.Sqrt((x * x + y * y + z * z) / 2 + 3 * (stressMPa.XY * stressMPa.XY + stressMPa.XZ * stressMPa.XZ + stressMPa.YZ * stressMPa.YZ));
        var use = Math.Max(Math.Max(mises, Math.Max(Math.Abs(least), Math.Abs(most))) / inPlane, Math.Sqrt(Squares(pull, slipSquared)));
        return double.IsFinite(use) ? use : null;

        double Squares(double through, double slips) => through * through / (across * across) + slips / (slip * slip);
        double SlipSquared(double through) => Math.Max(0, (most - through) * (through - least));
    }

    // A person who typed or measured a strength did it on his own object.
    private static double? Low(LowHigh strength) => strength.State <= ValueState.Unconfirmed || strength.Low is not (> 0 and var low) || !double.IsFinite(low) ? null
        : strength.State is ValueState.Typed or ValueState.Measured ? low : PartOfPrint * low;

    // The smallest and the largest pull of a stress over all directions. Each turn removes one slip, the largest one (method of Jacobi).
    private static (double Least, double Most) Ends(SymmetricMatrix stress)
    {
        double[,] matrix = { { stress.XX, stress.XY, stress.XZ }, { stress.XY, stress.YY, stress.YZ }, { stress.XZ, stress.YZ, stress.ZZ } };
        // About ten turns reach the last digit.
        for (var turn = 0; turn < 20; turn++)
        {
            var (p, q) = new[] { (0, 1), (0, 2), (1, 2) }.MaxBy(pair => Math.Abs(matrix[pair.Item1, pair.Item2]));
            if (matrix[p, q] == 0)
                break;
            var half = (matrix[q, q] - matrix[p, p]) / (2 * matrix[p, q]);
            var slope = (half < 0 ? -1 : 1) / (Math.Abs(half) + Math.Sqrt(half * half + 1));
            var (rest, change) = (3 - p - q, slope * matrix[p, q]);
            var cosine = 1 / Math.Sqrt(slope * slope + 1);
            var (one, other) = (matrix[p, rest], matrix[q, rest]);
            (matrix[p, p], matrix[q, q], matrix[p, q], matrix[q, p]) = (matrix[p, p] - change, matrix[q, q] + change, 0, 0);
            matrix[p, rest] = matrix[rest, p] = cosine * (one - slope * other);
            matrix[q, rest] = matrix[rest, q] = cosine * (other + slope * one);
        }
        return (Math.Min(matrix[0, 0], Math.Min(matrix[1, 1], matrix[2, 2])), Math.Max(matrix[0, 0], Math.Max(matrix[1, 1], matrix[2, 2])));
    }
}
