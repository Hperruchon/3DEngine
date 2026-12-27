using Design.Contracts;
using Design.Core.Commands;
using Design.Mechanics;

namespace Design.Core.FreeForm;

/// <summary>
/// The start grid of a box or of a cylinder, centred on the origin as the body is. The number of a point is permanent,
/// because the log holds it: a new order of the points changes each saved free form (ADR-0879).
/// </summary>
internal sealed class StartGrid
{
    private const double WidestOfEight = 17.35;
    private const double WidestOfSixteen = 310;
    private readonly List<Vector3D> _points = [];
    private readonly List<IReadOnlyList<int>> _faces = [];
    private readonly Dictionary<(int, int), int> _creases = [];
    private readonly Dictionary<(int, int), int> _sideOfEdge = [];
    private readonly List<int> _acrossX = [];
    private readonly List<int> _acrossY = [];

    public IReadOnlyList<Vector3D> Points => _points;

    public IReadOnlyList<IReadOnlyList<int>> Faces => _faces;

    /// <summary>The edges of the cage, each one time, in the order of its faces.</summary>
    public IEnumerable<(int From, int To)> Edges
        => _faces.SelectMany(face => face.Select((point, at) => Edge(point, face[(at + 1) % face.Count]))).Distinct();

    /// <summary>The creases of the start: the edges where two faces of the solid meet are sharp.</summary>
    public IReadOnlyDictionary<(int, int), int> Creases => _creases;

    /// <summary>The point on the other side of the middle plane across the axis; a point on the plane gives itself.</summary>
    public int Across(char axis, int point) => (axis == 'x' ? _acrossX : _acrossY)[point];

    /// <summary>The key of an edge: the smaller number is first.</summary>
    public static (int, int) Edge(int a, int b) => a < b ? (a, b) : (b, a);

    /// <summary>The grid of a box, or the reason why the counts give none.</summary>
    public static (StartGrid? Grid, ErrorDetail? Fault) OfBox(Vector3D size, long x, long y, long z)
    {
        if (x < 1 || y < 1 || z < 1)
            return (null, new(DiagnosticCodes.CageInvalid, "Each count of cells of a box must be 1 or more."));
        if ((double)x * y * 8 + (double)y * z * 8 + (double)z * x * 8 > Cage.MostCorners)
            return (null, TooMany());
        var grid = new StartGrid();
        grid.Box(size, (int)x, (int)y, (int)z);
        return (grid, null);
    }

    /// <summary>The grid of a cylinder, or the reason why the counts give none.</summary>
    public static (StartGrid? Grid, ErrorDetail? Fault) OfCylinder(double radius, double height, long x, long y, long z)
    {
        if (x is not (8 or 16) || y != 0 || z < 1)
            return (null, new(DiagnosticCodes.CageInvalid,
                "A cylinder takes 8 or 16 points around in cellsX, 0 in cellsY and 1 or more in cellsZ."));
        if (radius > (x == 8 ? WidestOfEight : WidestOfSixteen))
            return (null, new(DiagnosticCodes.CageLimit, x == 8
                ? "8 points around keep the circle to 0.01 mm up to a radius of 17.35 mm. Use 16 points."
                : "16 points around keep the circle to 0.01 mm up to a radius of 310 mm."));
        if (4.0 * x * z + 2L * (x / 4) * (x / 4) * 4 > Cage.MostCorners)
            return (null, TooMany());
        var grid = new StartGrid();
        grid.Cylinder(radius, height, (int)x, (int)z);
        return (grid, null);
    }

    private static ErrorDetail TooMany()
        => new(DiagnosticCodes.CageLimit, "The cage has too many faces: the skin holds at most 100,000 triangles.");

    // The points of the surface, by k, then by j, then by i.
    private void Box(Vector3D size, int nx, int ny, int nz)
    {
        var numbers = new Dictionary<(int, int, int), int>();
        for (var k = 0; k <= nz; k++)
            for (var j = 0; j <= ny; j++)
                for (var i = 0; i <= nx; i++)
                    if (i == 0 || i == nx || j == 0 || j == ny || k == 0 || k == nz)
                    {
                        numbers[(i, j, k)] = _points.Count;
                        _points.Add(new(Place(i, nx, size.X), Place(j, ny, size.Y), Place(k, nz, size.Z)));
                    }
        foreach (var (i, j, k) in numbers.Keys)
        {
            _acrossX.Add(numbers[(nx - i, j, k)]);
            _acrossY.Add(numbers[(i, ny - j, k)]);
        }
        for (var end = 0; end < 2; end++)
        {
            var e = end;
            Side(e, nx, ny, e == 0, (u, v) => numbers[(u, v, e * nz)]);
            Side(2 + e, nx, nz, e == 1, (u, v) => numbers[(u, e * ny, v)]);
            Side(4 + e, ny, nz, e == 0, (u, v) => numbers[(e * nx, u, v)]);
        }
    }

    // The points of the rings from the lower end to the upper end, then the inner points of the lower end and of the upper end.
    private void Cylinder(double radius, double height, int around, int cells)
    {
        // The limit of a uniform ring is inside its points: these two factors put it on the circle.
        var control = radius / (around == 8 ? 0.9018493 : 0.9745952);
        var circle = CreateCylinderCommandHandler.Circle(control);
        for (var k = 0; k <= cells; k++)
            for (var i = 0; i < around; i++)
            {
                var (x, y) = circle[i * (circle.Count / around)];
                _points.Add(new(x, y, Place(k, cells, height)));
                _acrossX.Add(k * around + (around + around / 2 - i) % around);
                _acrossY.Add(k * around + (around - i) % around);
            }
        Side(2, around, cells, false, (u, v) => v * around + u % around);

        var c = around / 4;
        var rim = Rim(c);
        for (var end = 0; end < 2; end++)
        {
            var (first, ring, z) = (_points.Count, end * cells * around, end == 0 ? -height / 2 : height / 2);
            int At(int a, int b) => rim.TryGetValue((a, b), out var direction)
                ? ring + direction : first + (b - 1) * (c - 1) + a - 1;
            for (var b = 1; b < c; b++)
                for (var a = 1; a < c; a++)
                {
                    _points.Add(new((2 * a - c) / (double)c * control, (2 * b - c) / (double)c * control, z));
                    _acrossX.Add(At(c - a, b));
                    _acrossY.Add(At(a, c - b));
                }
            Side(end, c, c, end == 0, At);
        }
    }

    // The direction of each point on the border of the grid of an end: the middle of the +x side is the first one.
    private static Dictionary<(int, int), int> Rim(int c)
    {
        var rim = new Dictionary<(int, int), int>();
        var (a, b) = (c, c / 2);
        while (rim.TryAdd((a, b), rim.Count))
            (a, b) = a == c && b < c ? (a, b + 1) : b == c && a > 0 ? (a - 1, b) : a == 0 && b > 0 ? (a, b - 1) : (a + 1, b);
        return rim;
    }

    private static double Place(int index, int cells, double size) => (index / (double)cells - 0.5) * size;

    private void Side(int side, int across, int up, bool turned, Func<int, int, int> at)
    {
        for (var v = 0; v < up; v++)
            for (var u = 0; u < across; u++)
            {
                int[] face = [at(u, v), at(u + 1, v), at(u + 1, v + 1), at(u, v + 1)];
                if (turned)
                    Array.Reverse(face);
                _faces.Add(face);
                for (var i = 0; i < 4; i++)
                {
                    var edge = Edge(face[i], face[(i + 1) % 4]);
                    if (!_sideOfEdge.TryAdd(edge, side) && _sideOfEdge[edge] != side)
                        _creases[edge] = Cage.Sharp;
                }
            }
    }
}
