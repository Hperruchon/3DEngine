namespace Design.Making;

// ADR-0615 item 1 (row B7.4, TASK-1224; docs/design/sheets/nervures-fabrication.md, section 7.6): a part as it stands on the plate. The direction that
// was down in the drawing is down on the plate, the lowest point has the height 0, and the outline starts at 0. It is a turn and never a mirror.
public sealed class PlatePosition
{
    private readonly (double X, double Y, double Z) _u, _v, _up;

    // Down has the length 1.
    public PlatePosition((double X, double Y, double Z) down)
    {
        _up = (-down.X, -down.Y, -down.Z);
        var (x, y, z) = (Math.Abs(down.X), Math.Abs(down.Y), Math.Abs(down.Z));

        // The axis of the project that is the most level becomes the side X of the plate, less its part along the height. So a part that stands straight in
        // the project keeps its numbers.
        (double X, double Y, double Z) axis = x <= y && x <= z ? (1, 0, 0) : y <= z ? (0, 1, 0) : (0, 0, 1);
        var along = Dot(axis, _up);
        (double X, double Y, double Z) level = (axis.X - (along * _up.X), axis.Y - (along * _up.Y), axis.Z - (along * _up.Z));
        var length = Math.Sqrt(Dot(level, level));
        _u = (level.X / length, level.Y / length, level.Z / length);
        _v = ((_up.Y * _u.Z) - (_up.Z * _u.Y), (_up.Z * _u.X) - (_up.X * _u.Z), (_up.X * _u.Y) - (_up.Y * _u.X));
    }

    // The points on the plate: X and Y are the two sides of the plate, and Z is the height.
    public IReadOnlyList<(double X, double Y, double Z)> Placed(IReadOnlyCollection<(double X, double Y, double Z)> points)
    {
        var turned = points.Select(point => (X: Dot(point, _u), Y: Dot(point, _v), Z: Dot(point, _up))).ToList();
        var (x, y, z) = (turned.Min(point => point.X), turned.Min(point => point.Y), turned.Min(point => point.Z));
        return [.. turned.Select(point => (point.X - x, point.Y - y, point.Z - z))];
    }

    // Points around one point of a round face, whose true surface can be farther by the reach. Flat gives those to the sides, and else those up and down.
    public IEnumerable<(double X, double Y, double Z)> Around((double X, double Y, double Z) point, double reach, bool flat)
        => flat ? [Moved(point, reach, reach, 0), Moved(point, reach, -reach, 0), Moved(point, -reach, reach, 0), Moved(point, -reach, -reach, 0)]
            : [Moved(point, 0, 0, reach), Moved(point, 0, 0, -reach)];

    private (double X, double Y, double Z) Moved((double X, double Y, double Z) point, double u, double v, double up)
        => (point.X + (u * _u.X) + (v * _v.X) + (up * _up.X), point.Y + (u * _u.Y) + (v * _v.Y) + (up * _up.Y), point.Z + (u * _u.Z) + (v * _v.Z) + (up * _up.Z));

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
