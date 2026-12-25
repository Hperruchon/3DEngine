namespace Design.Making;

// ADR-0613 item 6 (row B7.2, TASK-1221; docs/design/sheets/nervures-fabrication.md, section 7.7): the test of a surface that hangs while the part is
// made in layers.
public static class SurfaceInAir
{
    // True when the surface looks down and is flatter than 45 degrees. Normal goes out of the part, and down goes to the plate. The lengths have no
    // meaning. At exactly 45 degrees each layer stands on the one below, so the surface does not hang. The caller knows if the surface is on the plate.
    public static bool Hangs((double X, double Y, double Z) normal, (double X, double Y, double Z) down)
    {
        var along = Dot(normal, down);
        return along > 0 && 2 * along * along > Dot(normal, normal) * Dot(down, down);
    }

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
