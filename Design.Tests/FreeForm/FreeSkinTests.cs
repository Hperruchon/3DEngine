using Design.Core.FreeForm;
using Design.Mechanics;
using Design.Tests.Making;

namespace Design.Tests.FreeForm;

// The cases C1 to C6 of the free form, the factors of the rule R1, and the cages that are refused (row B9.2).
public sealed class FreeSkinTests
{
    [Fact]
    public void Cubes_have_the_places_and_the_volumes_of_the_cases()
    {
        var (c1, c2, c4) = (Case("C1"), Case("C2"), Case("C4"));
        var round = Levels(Cube((_, _) => 0));
        var places = FreeSkin.Places(round, 1);
        Assert.All(places[..8], corner => Assert.All(Sizes(corner), size => c1.Is("corner, each coordinate, distance from 0", size)));
        Assert.All(places[8..20], middle => Assert.All(Sizes(middle)[1..], size => c1.Is("middle of an edge, each of its two coordinates, distance from 0", size)));
        Assert.All(places[20..], middle => c1.Is("middle of a face, distance from 0", Math.Sqrt(middle.Dot(middle))));
        for (var level = 1; level <= 7; level++)
            c2.Is($"volume, level {level}", Volume(round, level));
        c2.Is("volume, extrapolated", Extrapolated(round, 7));

        var rims = Levels(Cube((a, b) => a / 4 == b / 4 ? Cage.Sharp : 0));
        for (var level = 4; level <= 6; level++)
            c4.Is($"volume, level {level}", Volume(rims, level));
        c4.Is("volume, extrapolated", Extrapolated(rims, 6));
        Assert.All([c1, c2, c4], item => item.Whole());
    }

    [Fact]
    public void Cubes_with_soft_creases_have_the_places_and_the_volumes_of_the_case()
    {
        var c5 = Case("C5");
        for (var crease = 1; crease <= 4; crease++)
        {
            var levels = Levels(Cube((_, _) => crease));
            var places = FreeSkin.Places(levels, 1);
            Assert.All(places[..8], corner => Assert.All(Sizes(corner), size => c5.Is($"crease {crease}: corner, each coordinate, distance from 0", size)));
            Assert.All(places[8..20], middle => Assert.All(Sizes(middle)[1..], size => c5.Is($"crease {crease}: middle of an edge, each of its two coordinates, distance from 0", size)));
            // The case went to level 7. Level 6 gives the same number inside its tolerance, in less time.
            c5.Is($"crease {crease}: volume, extrapolated", Extrapolated(levels, 6));
        }
        // A sharp cube has the points of crease 4 up to level 2. Its limit there is the limit that is taken too early.
        var early = FreeSkin.Places(Levels(Cube((_, _) => Cage.Sharp)), 2).Zip(FreeSkin.Places(Levels(Cube((_, _) => 4)), 2), (a, b) => (a - b).Length());
        c5.Is("crease 4, level 2: largest distance between a limit taken at level 2 and the right limit", early.Max());
        c5.Whole();
    }

    [Fact]
    public void A_box_keeps_the_bits_of_its_planes()
    {
        var c3 = Case("C3");
        var size = new Vector3D(106.4, 66.4, 37.32);
        var cage = Grid(2, 2, 2, (i, j, k) => new(size.X * i / 2, size.Y * j / 2, size.Z * k / 2), sides: true);
        var skin = FreeSkin.ByRuleR1(cage);
        c3.Is("points", (double)cage.Net.Points.Length);
        c3.Is("faces", (double)cage.Net.Faces);
        c3.Is("level", (double)skin.Level);
        c3.Is("volume", Volume(skin.Points, skin.Triangles));
        // At each level the children of a face follow each other, so each side has a sixth of the triangles, in the order of Grid.
        var side = skin.Triangles.Count / 6;
        var flat = Enumerable.Range(0, 6).All(s => skin.Triangles.Skip(s * side).Take(side).Select(p => skin.Points[p])
            .All(p => new[] { p.Z == 0, p.Z == size.Z, p.Y == 0, p.Y == size.Y, p.X == 0, p.X == size.X }[s]));
        c3.Is("each vertex of each face has the bits of the plane of this face", flat ? "yes" : "no");
        c3.Whole();
    }

    [Theory]
    [InlineData(16, 0.9745952)]
    [InlineData(8, 0.9018493)]
    public void A_cylinder_has_the_radius_and_the_level_of_the_case(int around, double shrink)
    {
        var (c6, cells, control) = (Case("C6"), around / 4, 20 / shrink);
        // The rim of the grid follows the circle, from the middle of the side +x. The inner points are at steps of the control radius.
        Vector3D Place(int i, int j, int k)
        {
            if (i > 0 && i < cells && j > 0 && j < cells)
                return new(control * (2.0 * i / cells - 1), control * (2.0 * j / cells - 1), 20 * k);
            var (x, y) = (2 * i - cells, 2 * j - cells);
            var step = x == cells ? y : y == cells ? 2 * cells - x : x == -cells ? 4 * cells - y : 6 * cells + x;
            var (sin, cos) = Math.SinCos(Math.PI * step / (4 * cells));
            return new(control * cos, control * sin, 20 * k);
        }
        var cage = Grid(cells, cells, 6, Place, sides: false);
        var levels = Levels(cage);
        // The rings that are not the two ends: the sharp rim has another limit.
        var radii = Enumerable.Range(3, 3).SelectMany(level => FreeSkin.Places(levels, level)).Where(p => p.Z is > 0 and < 120)
            .Select(p => Math.Sqrt(p.X * p.X + p.Y * p.Y));
        var name = $"{around} points: ";
        c6.Is(name + "points of the cage", (double)cage.Net.Points.Length);
        c6.Is(name + "faces", (double)cage.Net.Faces);
        c6.Is(name + "largest radius error of the limit points", radii.Max(radius => Math.Abs(radius - 20)));
        if (around == 8)
            return;
        var skin = FreeSkin.ByRuleR1(cage);
        c6.Is(name + "largest number of edges at a point", (double)cage.Net.MostEdgesAtAPoint);
        c6.Is(name + "control radius", control);
        c6.Is(name + "level", (double)skin.Level);
        c6.Is(name + "triangles", skin.Triangles.Count / 3.0);
        c6.Is(name + "e", skin.Error);
        c6.Is(name + "volume of the mesh", Volume(skin.Points, skin.Triangles));
        c6.Whole([.. c6.Names.Where(other => other.StartsWith("8 ", StringComparison.Ordinal))]);
    }

    [Theory]
    [InlineData(3, 1.5)]
    [InlineData(4, 1.5)]
    [InlineData(5, 2.25)]
    [InlineData(8, 2.25)]
    [InlineData(9, 3)]
    [InlineData(24, 3)]
    public void The_estimate_is_not_less_than_the_distance_to_a_finer_mesh(int count, double factor)
    {
        foreach (var (top, bottom) in new[] { (3.0, -30.0), (100.0, -100.0) })
            foreach (var pointed in new[] { true, false })
            {
                var levels = Levels(Tower(count, top, bottom, pointed));
                Assert.Equal(pointed ? factor : 1.5, FreeSkin.Factor(levels[0]));
                Assert.InRange(Distance(levels, 2, 4), 0.01, FreeSkin.Factor(levels[0]) * FreeSkin.Deviation(levels, 2));
            }
    }

    // The numbers come from a separate program (review of TASK-1730). Faces of 5, 4 and 3 corners, creases 255 and 2 at point 7,
    // and one sharp edge that ends at the points 0 and 1.
    [Fact]
    public void A_cage_with_mixed_faces_and_creases_has_the_places_of_a_separate_program()
    {
        var points = new Vector3D[]
        {
            new(0, 0, 0), new(30, -4, 0), new(40, 20, 2), new(18, 36, 0), new(-8, 22, -3), new(2, 1, 25), new(28, 0, 22), new(37, 19, 27),
            new(17, 33, 24), new(-6, 20, 20), new(15, 14, 48),
        };
        int[][] faces = [[4, 3, 2, 1, 0], [0, 1, 6, 5], [1, 2, 7, 6], [2, 3, 8, 7], [3, 4, 9, 8], [4, 0, 5, 9], [5, 6, 10], [6, 7, 10], [7, 8, 10], [8, 9, 10], [9, 5, 10]];
        var levels = Levels(new Cage(points, faces, new Dictionary<(int, int), int> { [(0, 1)] = Cage.Sharp, [(2, 7)] = Cage.Sharp, [(7, 8)] = Cage.Sharp, [(7, 10)] = 2 }));
        foreach (var (level, volume) in new[] { (1, 17128.455998993748), (2, 18989.642517295884), (4, 19631.615347234274) })
        {
            var places = FreeSkin.Places(levels, level);
            Assert.Equal(volume, Volume(levels, level), 1e-8);
            foreach (var (point, place) in new (int, Vector3D)[]
                { (0, new(6.785, 4.583, 4.7655)), (7, new(36.291666666666664, 19.625, 25.833333333333332)), (8, new(16.548714759535656, 27.09867330016583, 23.153192371475953)) })
                Assert.InRange((places[point] - place).Length(), 0, 1e-11);
        }
        // One sharp edge of a cube of 40 mm. With the smooth limit, the point 0 moved by 0.28 mm between the levels.
        var cube = Levels(new Cage([.. Cube((_, _) => 0).Net.Points.Select(p => p * 40)], [.. Cube((_, _) => 0).Net.Corners.Chunk(4)], new Dictionary<(int, int), int> { [(0, 1)] = Cage.Sharp }));
        Assert.InRange((FreeSkin.Places(cube, 2)[0] - FreeSkin.Places(cube, 5)[0]).Length(), 0, 1e-12);
        Assert.InRange(Distance(cube, 2, 5), 0, FreeSkin.Factor(cube[0]) * FreeSkin.Deviation(cube, 2));
    }

    [Fact]
    public void A_form_that_is_too_large_stops_at_the_last_level_and_says_its_estimate()
    {
        var cube = Cube((_, _) => 0).Net;
        var skin = FreeSkin.ByRuleR1(new([.. cube.Points.Select(point => point * 1e5)], [.. cube.Corners.Chunk(4)], new Dictionary<(int, int), int>()));
        Assert.Equal((6, 49_152), (skin.Level, skin.Triangles.Count / 3));
        Assert.True(skin.Error > 0.01);
    }

    [Fact]
    public void A_set_of_faces_that_is_not_a_cage_is_refused()
    {
        Vector3D[] points = [new(0, 0, 0), new(1, 0, 0), new(0, 1, 0), new(0, 0, 1), new(5, 5, 5), new(6, 5, 5), new(5, 6, 5)];
        int[][] whole = [[0, 2, 1], [0, 1, 3], [1, 2, 3], [2, 0, 3]];
        var none = new Dictionary<(int, int), int>();
        // The points 4 to 6 are on no face: a removed point keeps its index.
        Assert.Null(Cage.Fault(points, whole, new Dictionary<(int, int), int> { [(0, 1)] = 4 }));
        Assert.All(
            [
                ([.. points[..6], new(double.NaN, 0, 0)], whole, none),
                ([.. points[..6], new(-1.1e9, 0, 0)], whole, none),
                (points, [], none),
                (points, whole[..3], none),
                (points, [.. whole[..3], [0, 2, 3]], none),
                (points, [.. whole[..3], [2, 0, 9]], none),
                (points, [.. whole[..3], [2, 0, 0, 3]], none),
                (points, [.. whole[..3], [2, 0]], none),
                (points, [[0, 1, 2], [2, 1, 0]], none),
                // Two closed forms that touch at the point 0 only.
                (points, [.. whole, [0, 5, 4], [0, 4, 6], [4, 5, 6], [5, 0, 6]], none),
                (points, [.. Enumerable.Repeat(whole[0], 4_167)], none),
                (points, whole, new() { [(0, 1)] = 5 }),
                (points, whole, new() { [(1, 0)] = 1 }),
                (points, whole, new() { [(0, 4)] = 1 }),
            ],
            ((Vector3D[] Points, int[][] Faces, Dictionary<(int, int), int> Creases) bad) =>
                Assert.Throws<ArgumentException>(() => new Cage(bad.Points, bad.Faces, bad.Creases)));
    }

    // The largest distance from a point of a finer level to the triangles of its own faces at the level. The children of a face follow each other.
    private static double Distance(List<CageNet> levels, int level, int finer)
    {
        var (fine, coarse) = (FreeSkin.Places(levels, finer), FreeSkin.Places(levels, level));
        var (net, deep) = (levels[level], levels[finer]);
        var nearest = Enumerable.Repeat(double.MaxValue, fine.Length).ToArray();
        for (var i = 0; i < deep.Corners.Length; i++)
        {
            var (point, face) = (deep.Corners[i], i / 4 >> 2 * (finer - level));
            var c = net.Corners[(4 * face)..(4 * face + 4)].Select(corner => coarse[corner]).ToArray();
            nearest[point] = Math.Min(nearest[point], Math.Min(FreeSkin.SquareToTriangle(fine[point], c[0], c[1], c[2]), FreeSkin.SquareToTriangle(fine[point], c[0], c[2], c[3])));
        }
        return Math.Sqrt(nearest.Max());
    }

    // Two cones on one ring of points, or a prism with two ends of as many corners.
    private static Cage Tower(int count, double top, double bottom, bool pointed)
    {
        Vector3D On(int i, double z) => new(10 * Math.Cos(2 * Math.PI * i / count), 10 * Math.Sin(2 * Math.PI * i / count), z);
        var ring = Enumerable.Range(0, count).ToArray();
        return pointed
            ? new([.. ring.Select(i => On(i, 0)), new(0, 0, top), new(0, 0, bottom)],
                [.. ring.Select(i => (int[])[i, (i + 1) % count, count]), .. ring.Select(i => (int[])[(i + 1) % count, i, count + 1])], new Dictionary<(int, int), int>())
            : new([.. ring.Select(i => On(i, bottom)), .. ring.Select(i => On(i, top))],
                [[.. ring.Reverse()], [.. ring.Select(i => count + i)], .. ring.Select(i => (int[])[i, (i + 1) % count, count + (i + 1) % count, count + i])],
                new Dictionary<(int, int), int>());
    }

    private static MakingCase Case(string id) => MakingCase.Read(id, "FreeForm");

    private static List<CageNet> Levels(Cage cage) => [cage.Net];

    private static double[] Sizes(Vector3D place) => [.. new[] { Math.Abs(place.X), Math.Abs(place.Y), Math.Abs(place.Z) }.Order()];

    private static double Volume(List<CageNet> levels, int level) => Volume(FreeSkin.Places(levels, level), FreeSkin.Triangulated(levels[level]));

    private static double Volume(IReadOnlyList<Vector3D> places, IReadOnlyList<int> triangles) =>
        triangles.Chunk(3).Sum(t => places[t[0]].Dot(places[t[1]].Cross(places[t[2]]))) / 6;

    private static double Extrapolated(List<CageNet> levels, int last) => Volume(levels, last) + (Volume(levels, last) - Volume(levels, last - 1)) / 3;

    // A cube from -1 to 1. The points 0 to 3 are the bottom.
    private static Cage Cube(Func<int, int, int> crease)
    {
        int[][] faces = [[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]];
        return new([.. Enumerable.Range(0, 8).Select(i => new Vector3D(i % 4 is 1 or 2 ? 1 : -1, i % 4 > 1 ? 1 : -1, i > 3 ? 1 : -1))], faces,
            faces.SelectMany(face => face.Select((a, i) => (A: a, B: face[(i + 1) % 4]))).Where(e => e.A < e.B).ToDictionary(e => e, e => crease(e.A, e.B)));
    }

    // The skin of a grid of cells: the sides -z, +z, -y, +y, -x, +x. The two ends have a sharp rim, and with "sides" also the four edges along z.
    private static Cage Grid(int nx, int ny, int nz, Func<int, int, int, Vector3D> place, bool sides)
    {
        var (points, index, faces) = (new List<Vector3D>(), new Dictionary<(int I, int J, int K), int>(), new List<IReadOnlyList<int>>());
        int At((int I, int J, int K) at)
        {
            if (index.TryAdd(at, points.Count))
                points.Add(place(at.I, at.J, at.K));
            return index[at];
        }
        void Side(int nu, int nv, bool turned, Func<int, int, (int, int, int)> to)
        {
            for (var u = 0; u < nu; u++)
                for (var v = 0; v < nv; v++)
                {
                    int[] face = [At(to(u, v)), At(to(u + 1, v)), At(to(u + 1, v + 1)), At(to(u, v + 1))];
                    faces.Add(turned ? [.. face.Reverse()] : face);
                }
        }
        foreach (var end in new[] { 0, 1 })
            Side(nx, ny, end == 0, (u, v) => (u, v, end * nz));
        foreach (var end in new[] { 0, 1 })
            Side(nx, nz, end == 1, (u, v) => (u, end * ny, v));
        foreach (var end in new[] { 0, 1 })
            Side(ny, nz, end == 0, (u, v) => (end * nx, u, v));
        var at = index.ToDictionary(pair => pair.Value, pair => pair.Key);
        int Outer(int a, int b) => new[] { at[a].I == at[b].I && at[a].I % nx == 0, at[a].J == at[b].J && at[a].J % ny == 0, at[a].K == at[b].K && at[a].K % nz == 0 }.Count(x => x);
        bool Rim(int a, int b) => Outer(a, b) > 1 && (sides || at[a].K == at[b].K);
        return new(points, faces, faces.SelectMany(face => face.Select((a, i) => (A: a, B: face[(i + 1) % 4]))).Where(e => e.A < e.B && Rim(e.A, e.B))
            .ToDictionary(e => e, _ => Cage.Sharp));
    }
}
