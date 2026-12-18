using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0263 items 2 and 3 (phase K21, TASK-0579): the identifier and the placement of each copy of a pattern. The handler and the
// feature graph read the same function, so the record of a copy and the placement that the owned kernel applies are equal. It
// uses + - * / and sqrt only (CLAUDE.md, determinism rules 1 to 4).
public static class PatternSteps
{
    // Item 2: the most copies of one pattern.
    public const int MostCopies = 1000;

    // A fixed random guid that names the copies of a pattern.
    private static readonly Guid CopyStep = new("5d2b8e41-7c09-4f3a-b6e2-91a0c4d73f15");

    // Item 2: the identifier of copy k, from 1: a name-based key of the command and k, so a replay gives the same identifier.
    public static Guid Handle(Guid command, int k) => GeometryKeys.Derive(command, GeometryKeys.Derive(CopyStep, new Guid(k, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)));

    // Item 2: the reason that the values of the pattern give no copies, or null.
    public static string? Refusal(AddPatternCommand pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        static bool Finite(params double?[] values) => values.All(value => value is { } v && double.IsFinite(v));
        if (pattern.Kind is not (AddPatternCommand.Linear or AddPatternCommand.Grid or AddPatternCommand.Radial))
            return $"AddPattern has the kind '{pattern.Kind}'; the kinds are linear, grid and radial.";
        var second = pattern.Kind == AddPatternCommand.Grid ? pattern.Count2 ?? 0 : 1;
        if (pattern.Count < 1 || second < 1 || pattern.Count > MostCopies + 1 || second > MostCopies + 1 || (pattern.Count * second) - 1 is < 1 or > MostCopies)
            return $"AddPattern requires counts from 1 that give from 1 to {MostCopies} copies besides the source.";
        return pattern.Kind switch
        {
            AddPatternCommand.Linear when !Finite(pattern.Dx, pattern.Dy, pattern.Dz)
                => "A linear AddPattern requires dx, dy and dz finite.",
            AddPatternCommand.Grid when !Finite(pattern.Dx, pattern.Dy, pattern.Dz, pattern.Ex, pattern.Ey, pattern.Ez)
                => "A grid AddPattern requires count2, dx, dy, dz, ex, ey and ez, each finite.",
            AddPatternCommand.Radial when !Finite(pattern.Qw, pattern.Qx, pattern.Qy, pattern.Qz, pattern.Cx, pattern.Cy, pattern.Cz) || Unit(pattern) is null
                => "A radial AddPattern requires qw, qx, qy, qz, cx, cy and cz finite, with a quaternion that gives a turn.",
            _ => null,
        };
    }

    // Item 3: each copy with its identifier and its placement, from the placement of the source at the step of the pattern. A
    // linear copy k is at the placement of the source moved by k steps; a grid copy (i, j) by i first steps and j second steps,
    // with i first; a radial copy k turns the placement of the source k times about the centre. The pattern must have no refusal.
    public static IReadOnlyList<(Guid Handle, BodyPlacement Placement)> Copies(AddPatternCommand pattern, BodyPlacement source)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        var copies = new List<(Guid, BodyPlacement)>();
        if (pattern.Kind == AddPatternCommand.Radial)
        {
            var step = Unit(pattern)!.Value;
            var turn = step;
            for (var k = 1; k < pattern.Count; k++)
            {
                var (cx, cy, cz) = (pattern.Cx!.Value, pattern.Cy!.Value, pattern.Cz!.Value);
                var (x, y, z) = Placements.Apply(new BodyPlacement(turn.W, turn.X, turn.Y, turn.Z, 0, 0, 0), source.Dx - cx, source.Dy - cy, source.Dz - cz);
                var q = Product(turn, (source.Qw, source.Qx, source.Qy, source.Qz));
                copies.Add((Handle(pattern.CommandId, k), new BodyPlacement(q.W, q.X, q.Y, q.Z, x + cx, y + cy, z + cz)));
                turn = Product(step, turn);
            }

            return copies;
        }

        var (dx, dy, dz) = (pattern.Dx!.Value, pattern.Dy!.Value, pattern.Dz!.Value);
        var (ex, ey, ez) = pattern.Kind == AddPatternCommand.Grid ? (pattern.Ex!.Value, pattern.Ey!.Value, pattern.Ez!.Value) : (0.0, 0.0, 0.0);
        var rows = pattern.Kind == AddPatternCommand.Grid ? pattern.Count2!.Value : 1;
        var index = 0;
        for (var j = 0L; j < rows; j++)
        {
            for (var i = 0L; i < pattern.Count; i++)
            {
                if (i == 0 && j == 0)
                    continue;
                index++;
                copies.Add((Handle(pattern.CommandId, index), source with
                {
                    Dx = source.Dx + (i * dx) + (j * ex),
                    Dy = source.Dy + (i * dy) + (j * ey),
                    Dz = source.Dz + (i * dz) + (j * ez),
                }));
            }
        }

        return copies;
    }

    // The quaternion of the step of a radial pattern with the length 1, or null when it gives no turn.
    private static (double W, double X, double Y, double Z)? Unit(AddPatternCommand pattern)
    {
        var (w, x, y, z) = (pattern.Qw ?? 0, pattern.Qx ?? 0, pattern.Qy ?? 0, pattern.Qz ?? 0);
        if (Placements.Turn(new BodyPlacement(w, x, y, z, 0, 0, 0)) is null)
            return null;
        var length = Math.Sqrt((w * w) + (x * x) + (y * y) + (z * z));
        return (w / length, x / length, y / length, z / length);
    }

    // The product a b of two quaternions: the turn of b, then the turn of a.
    private static (double W, double X, double Y, double Z) Product((double W, double X, double Y, double Z) a, (double W, double X, double Y, double Z) b)
        => ((a.W * b.W) - (a.X * b.X) - (a.Y * b.Y) - (a.Z * b.Z),
            (a.W * b.X) + (a.X * b.W) + (a.Y * b.Z) - (a.Z * b.Y),
            (a.W * b.Y) - (a.X * b.Z) + (a.Y * b.W) + (a.Z * b.X),
            (a.W * b.Z) + (a.X * b.Y) - (a.Y * b.X) + (a.Z * b.W));
}
