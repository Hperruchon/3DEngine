namespace Design.Making;

// ADR-0613 item 6 (row B7.2, TASK-1221; docs/design/sheets/nervures-fabrication.md, section 7.7): the test of a surface that hangs while the part is
// made in layers.
public static class SurfaceInAir
{
    // True when the surface looks down and is flatter than 45 degrees. Normal goes out of the part, and down goes to the plate. The lengths have no
    // meaning. At exactly 45 degrees each layer stands on the one below, so the surface does not hang. The caller knows if the surface is on the plate.
    public static bool Hangs((double X, double Y, double Z) normal, (double X, double Y, double Z) down) => Hangs(normal, down, 1);

    // The area that hangs of one flat piece, in the square of its unit: 0 when the piece does not hang, or when it lies on the plate. Plate is the largest
    // height along down of the part, and onPlate is the length that is nothing. The area is information, so the rounding of a turned part does not make
    // a surface of 45 degrees hang here.
    public static double Area(IReadOnlyList<(double X, double Y, double Z)> piece, (double X, double Y, double Z) normal, (double X, double Y, double Z) down, double plate, double onPlate)
    {
        ArgumentNullException.ThrowIfNull(piece);
        return !Hangs(normal, down, 1 + 1e-9) || piece.All(point => Dot(point, down) >= plate - onPlate) ? 0 : Area(piece);
    }

    // The area of one flat piece, in the square of its unit.
    public static double Area(IReadOnlyList<(double X, double Y, double Z)> piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        var (x, y, z) = (0.0, 0.0, 0.0);
        for (var i = 2; i < piece.Count; i++)
        {
            var (a, b) = (Less(piece[i - 1], piece[0]), Less(piece[i], piece[0]));
            (x, y, z) = (x + (a.Y * b.Z) - (a.Z * b.Y), y + (a.Z * b.X) - (a.X * b.Z), z + (a.X * b.Y) - (a.Y * b.X));
        }

        return Math.Sqrt(Dot((x, y, z), (x, y, z))) / 2;
    }

    private static bool Hangs((double X, double Y, double Z) normal, (double X, double Y, double Z) down, double margin)
    {
        var along = Dot(normal, down);
        return along > 0 && 2 * along * along > Dot(normal, normal) * Dot(down, down) * margin;
    }

    private static (double X, double Y, double Z) Less((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
