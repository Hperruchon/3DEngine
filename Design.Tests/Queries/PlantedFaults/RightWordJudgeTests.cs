using Design.Contracts.Geometry;
using Design.Core.Queries;
using Design.Kernel;

namespace Design.Tests.Queries.PlantedFaults;

// ADR-0305 (row B1.5, TASK-0667): each rule that changes a word, against a second simple method on small random objects. The seeds are
// fixed, so each run has the same objects.
public sealed class RightWordJudgeTests
{
    private const int Side = 3;

    // The solid of the cells. With slope, each cell is a leaning block: the points (x, y) go to (2x + y, 3y - x), which changes no contact.
    private static KernelSolid? Cells(IEnumerable<(int X, int Y, int Z)> cells, bool slope = false)
        => cells.Aggregate((KernelSolid?)null, (solid, cell) =>
        {
            var corners = new[] { (0, 0), (1, 0), (1, 1), (0, 1) }.Select(c => (X: cell.X + c.Item1, Y: cell.Y + c.Item2));
            var cube = KernelSolid.Extrude(Guid.NewGuid(), [.. corners.Select(c => slope ? new ProfileVertex((2 * c.X) + c.Y, (3 * c.Y) - c.X, Guid.NewGuid()) : new ProfileVertex(c.X, c.Y, Guid.NewGuid()))],
                new Vector3R(0, 0, cell.Z), new Vector3R(1, 0, 0), new Vector3R(0, 1, 0), new Vector3R(0, 0, 1), 1);
            return solid is null ? cube : PlanarBoolean.Union(solid, cube);
        });

    private static List<(int X, int Y, int Z)> Some(Random random, double share)
        => [.. Grid().Where(_ => random.NextDouble() < share)];

    private static IEnumerable<(int X, int Y, int Z)> Grid()
        => from x in Enumerable.Range(0, Side) from y in Enumerable.Range(0, Side) from z in Enumerable.Range(0, 2) select (x, y, z);

    // Item 2, the pinched place. Second method: about each corner of the grid, the full cells must hold together by faces, and the empty
    // cells too. The cells become blocks with sloped sides by one matrix, which changes no contact.
    [Fact]
    public void A_Pinched_Place_Is_Where_The_Cells_About_A_Corner_Do_Not_Hold_By_Faces()
    {
        var random = new Random(667);
        var words = new List<bool>();
        for (var trial = 0; trial < 40; trial++)
        {
            var full = Some(random, trial % 2 == 0 ? 0.15 : 0.85).ToHashSet();
            if (Cells(full) is not { } solid)
                continue;
            var expected = (from x in Enumerable.Range(0, Side + 1) from y in Enumerable.Range(0, Side + 1) from z in Enumerable.Range(0, 3) select Pinches(full, x, y, z)).Any(pinches => pinches);
            var tree = new NearestPoints.Tree([.. solid.Polygons.Select(polygon => new NearestPoints.Piece([.. polygon.Vertices.Select(Sloped)]))]);

            Assert.Equal(expected, PinchedPlaces.Any(tree, new NearestPoints.WorkCount(long.MaxValue)));
            words.Add(expected);
        }

        Assert.True(words.Count(word => word) >= 10 && words.Count(word => !word) >= 10);
    }

    private static Vector3R Sloped(Vector3R p) => new((3 * p.X) + p.Y, (2 * p.Y) - p.Z, (5 * p.Z) + p.X);

    private static bool Pinches(HashSet<(int X, int Y, int Z)> full, int x, int y, int z)
    {
        var about = Enumerable.Range(0, 8).ToLookup(k => full.Contains((x - (k & 1), y - ((k >> 1) & 1), z - (k >> 2))));
        return !Holds([.. about[true]]) || !Holds([.. about[false]]);
    }

    // Two cells about a corner share a face when their numbers differ in one bit.
    private static bool Holds(List<int> cells)
    {
        if (cells.Count == 0)
            return true;
        var reached = new HashSet<int> { cells[0] };
        for (var i = 0; i < 4; i++)
            reached.UnionWith([.. cells.Where(k => reached.Any(r => int.PopCount(r ^ k) == 1))]);
        return reached.Count == cells.Count;
    }

    // Item 2, the sharp edge. Second method: the angle at each corner of the section, from its two sides in whole numbers. No angle of a
    // triangle on a grid is 60 degrees.
    [Fact]
    public void A_Straight_Bar_Is_Complete_When_Each_Angle_Of_Its_Section_Is_More_Than_60_Degrees()
    {
        var random = new Random(305);
        var words = new List<bool>();
        for (var trial = 0; trial < 80; trial++)
        {
            var section = Hull([.. Enumerable.Range(0, 3 + random.Next(6)).Select(_ => (random.Next(20), random.Next(20)))]);
            if (section.Count < 3)
                continue;
            var expected = Enumerable.Range(0, section.Count).All(i =>
            {
                var (p, a, b) = (section[i], section[(i + 1) % section.Count], section[(i + section.Count - 1) % section.Count]);
                var (ax, ay, bx, by) = (a.X - p.X, a.Y - p.Y, b.X - p.X, b.Y - p.Y);
                var dot = (ax * bx) + (ay * by);
                return dot <= 0 || 4 * dot * dot < ((ax * ax) + (ay * ay)) * ((bx * bx) + (by * by));
            });
            var bar = KernelSolid.Extrude(Guid.NewGuid(), [.. section.Select(p => new ProfileVertex(p.X, p.Y, Guid.NewGuid()))],
                new Vector3R(0, 0, 0), new Vector3R(1, 0, 0), new Vector3R(0, 1, 0), new Vector3R(0, 0, 1), 7);
            var tree = new NearestPoints.Tree([.. bar.Polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))]);

            Assert.Equal(expected, CheckWallsAndGapsQueryHandler.Thinnest(tree, new NearestPoints.WorkCount(long.MaxValue), CancellationToken.None)!.Complete);
            words.Add(expected);
        }

        Assert.True(words.Count(word => word) >= 10 && words.Count(word => !word) >= 10);
    }

    // The outer corners of the points, against the clock, with no corner on a straight side.
    private static List<(int X, int Y)> Hull(List<(int X, int Y)> points)
    {
        var sorted = points.Distinct().OrderBy(p => p).ToList();
        static List<(int X, int Y)> Half(IEnumerable<(int X, int Y)> points)
        {
            var line = new List<(int X, int Y)>();
            foreach (var p in points)
            {
                while (line.Count >= 2 && ((line[^1].X - line[^2].X) * (p.Y - line[^2].Y)) - ((line[^1].Y - line[^2].Y) * (p.X - line[^2].X)) <= 0)
                    line.RemoveAt(line.Count - 1);
                line.Add(p);
            }

            return line;
        }

        var (low, high) = (Half(sorted), Half(Enumerable.Reverse(sorted)));
        return sorted.Count < 3 ? sorted : [.. low.Take(low.Count - 1), .. high.Take(high.Count - 1)];
    }

    // Items 3 and 4: a flat piece in a cylinder. Second method: the points of a fine net on the piece. A point in a cylinder that is smaller by
    // the step of the net is enough for "in", and no point in a cylinder that is larger by the step is enough for "not in".
    [Fact]
    public void A_Piece_Is_In_A_Cylinder_When_A_Point_Of_Its_Net_Is()
    {
        var random = new Random(3);
        var words = new List<bool>();
        double Number() => (random.NextDouble() * 12) - 6;
        for (var trial = 0; trial < 400; trial++)
        {
            (double X, double Y, double Z)[] p = [(Number(), Number(), Number()), (Number(), Number(), Number()), (Number(), Number(), Number())];
            var way = Unit((Number(), Number(), Number()));
            var tool = new AxisCylinder((Number() / 3, Number() / 3, Number() / 3), way, -2, 3, 1.5);
            const int Net = 60;
            var points = (from i in Enumerable.Range(0, Net + 1) from j in Enumerable.Range(0, Net + 1 - i) select Mix(p, i / (double)Net, j / (double)Net)).ToList();
            var step = p.Max(a => p.Max(b => Math.Sqrt(Square(Less(a, b))))) / Net;
            bool In(double more) => points.Any(point => tool.At(point) is var at && at > -2 - more && at < 3 + more
                && Math.Sqrt(Square(Less(point, tool.Point(at)))) < 1.5 + more);
            var said = tool.Entered(p, Unit(Cross(Less(p[1], p[0]), Less(p[2], p[0])))) is not null;
            var (surely, maybe) = (In(-1e-6), In(step));

            Assert.True(said ? maybe : !surely, $"trial {trial}");
            if (surely == maybe)
                words.Add(said);
        }

        Assert.True(words.Count(word => word) >= 60 && words.Count(word => !word) >= 60);
    }

    // Items 3 and 5: two cylinders of two screws. Second method: the points of a net in the first cylinder. A net point in the second cylinder is
    // enough for "can meet". No net point in a cylinder that is larger by the step of the net, and by the 2.8% of the prism, is enough for "apart".
    [Fact]
    public void Two_Cylinders_Can_Meet_When_A_Point_Of_A_Net_Is_In_Both()
    {
        var random = new Random(16);
        var words = new List<bool>();
        double Number(double size) => (random.NextDouble() * 2 * size) - size;
        for (var trial = 0; trial < 250; trial++)
        {
            AxisCylinder Any() => new((Number(4), Number(4), Number(4)), Unit((Number(1), Number(1), Number(1))), -2 - random.NextDouble(), 2 + random.NextDouble(), 0.3 + (2 * random.NextDouble()));
            var (a, b) = (Any(), Any());
            var u = Unit(Cross(a.Direction, Math.Abs(a.Direction.X) < 0.6 ? (1, 0, 0) : (0, 1, 0)));
            var v = Cross(a.Direction, u);
            const int Along = 24, Out = 6, Round = 30;
            var points = (from i in Enumerable.Range(0, Along + 1) from j in Enumerable.Range(0, Out + 1) from k in Enumerable.Range(0, j == 0 ? 1 : Round)
                          let r = a.Radius * j / Out let angle = 2 * Math.PI * k / Round let c = a.Point(a.From + ((a.To - a.From) * i / Along))
                          select (X: c.X + (r * ((Math.Cos(angle) * u.X) + (Math.Sin(angle) * v.X))), Y: c.Y + (r * ((Math.Cos(angle) * u.Y) + (Math.Sin(angle) * v.Y))), Z: c.Z + (r * ((Math.Cos(angle) * u.Z) + (Math.Sin(angle) * v.Z))))).ToList();
            var step = ((a.To - a.From) / Along / 2) + (a.Radius / Out / 2) + (a.Radius * Math.PI / Round);
            bool In(double more) => points.Any(point => b.At(point) is var at && at > b.From - more && at < b.To + more && Math.Sqrt(Square(Less(point, b.Point(at)))) < b.Radius + more);
            var said = ToolWay.CanMeet(a, b);
            var (surely, maybe) = (In(-1e-6), In(step + (0.028 * b.Radius)));

            Assert.True(said ? maybe : !surely, $"trial {trial}");
            if (surely == maybe)
                words.Add(said);
        }

        Assert.True(words.Count(word => word) >= 40 && words.Count(word => !word) >= 40);

        // A small one that is all in a large one, or that comes in through one of its two ends: no side of the large one is near it.
        var large = new AxisCylinder((0, 0, 0), (0, 0, 1), -5, 5, 4);
        foreach (var (from, to) in new[] { (-1, 1), (3, 20), (-20, -3) })
            Assert.True(ToolWay.CanMeet(new AxisCylinder((0.5, 0, 0), (0, 0, 1), from, to, 0.3), large));
    }

    // Item 3: the parts of the wall of a hole along the axis, and the parts where it goes around. Second method: a wall of 7 sides and 6 layers with
    // some pieces out. A layer is in a part when it has a piece, and it goes around when it has all of them.
    [Fact]
    public void A_Wall_Goes_Around_The_Axis_In_The_Layers_That_Have_Each_Piece()
    {
        var random = new Random(31);
        (double X, double Y)[] corners = [(4, 0), (3, 3), (-1, 4), (-4, 1), (-3, -3), (0, -4), (3, -3)];
        var line = new CheckScrewsQueryHandler.Line(new Vector3R(1, 0, 0), new Vector3R(0, 0, 1));
        var closed = 0;
        for (var trial = 0; trial < 60; trial++)
        {
            var layers = Enumerable.Range(0, 6).Select(_ => Enumerable.Range(0, corners.Length).Where(_ => random.NextDouble() < 0.4 + (0.5 * (trial % 3))).ToHashSet()).ToList();
            var wall = layers.SelectMany((sides, z) => KernelSolid.Extrude(Guid.NewGuid(), [.. corners.Select(c => new ProfileVertex(Rational.FromDouble(c.X), Rational.FromDouble(c.Y), Guid.NewGuid()))],
                    new Vector3R(0, 0, z), new Vector3R(1, 0, 0), new Vector3R(0, 1, 0), new Vector3R(0, 0, 1), 1)
                .Polygons.Where(polygon => polygon.Plane.Normal.Z.Sign == 0).Where((_, side) => sides.Contains(side))).ToList();

            var parts = CheckScrewsQueryHandler.Parts(wall, line).ToList();

            Assert.Equal(Runs(layers.Select(sides => sides.Count > 0)), parts.Select(part => (part.From, part.To)));
            Assert.Equal(Runs(layers.Select(sides => sides.Count == corners.Length)), parts.SelectMany(part => part.Closed));
            closed += parts.Sum(part => part.Closed.Count);
        }

        Assert.True(closed >= 20);
    }

    // The runs of true, from the first place to the place after the last one.
    private static List<(double From, double To)> Runs(IEnumerable<bool> layers)
    {
        var runs = new List<(double From, double To)>();
        foreach (var (full, z) in layers.Select((full, z) => (full, z)))
        {
            if (full && runs.Count > 0 && runs[^1].To == z)
                runs[^1] = (runs[^1].From, z + 1);
            else if (full)
                runs.Add((z, z + 1));
        }

        return runs;
    }

    // Item 4, the way of the tool: "free" is true only when one straight way is free. Second method: for each way, the distance between the
    // section of each block and the line of the axis in the view from above, point by point. It looks at 64 directions, and the check at 16 with the
    // same main eight.
    [Fact]
    public void A_Tool_Is_Free_When_One_Straight_Way_Passes_Beside_Each_Block()
    {
        var random = new Random(4);
        var words = new List<bool>();
        const double R = 2, Long = 10, Touch = CheckToolAccessQueryHandler.Touch;
        for (var trial = 0; trial < 150; trial++)
        {
            // The tool goes from z = 0 to z = 10. Its axis distances go down, so "up" is the smaller side. The check makes the tool smaller by
            // Touch, so that a contact is no obstacle.
            var tool = new AxisCylinder((0, 0, 0), (0, 0, -1), -Long + Touch, -Touch, R - Touch);
            var blocks = Enumerable.Range(0, 10 + random.Next(15)).Select(_ =>
            {
                var (x, y, z) = (random.Next(-9, 8), random.Next(-9, 8), random.Next(-2, 14));
                return (X0: (double)x, X1: (double)x + random.Next(1, 9), Y0: (double)y, Y1: (double)y + random.Next(1, 9), Z0: (double)z, Z1: (double)z + random.Next(1, 9));
            }).Where(block => !(block.Z0 < Long && block.Z1 > 0 && From(block, 0, 0) < R + 0.01)).ToList();
            if (blocks.Count == 0)
                continue;
            double From((double X0, double X1, double Y0, double Y1, double Z0, double Z1) b, double x, double y)
                => Math.Sqrt(Math.Pow(Math.Max(0, Math.Max(b.X0 - x, x - b.X1)), 2) + Math.Pow(Math.Max(0, Math.Max(b.Y0 - y, y - b.Y1)), 2));
            var above = blocks.Where(b => b.Z1 > Long && From(b, 0, 0) < R).Select(b => b.Z0 - Long).DefaultIfEmpty(double.PositiveInfinity).Min();
            bool Free(double more, int ways) => above == double.PositiveInfinity || new[] { 0, above }.Any(lift => Enumerable.Range(0, ways).Any(k =>
            {
                var (a, b) = (Math.Cos(k * 2 * Math.PI / ways), Math.Sin(k * 2 * Math.PI / ways));
                return blocks.Where(block => block.Z0 < Long + lift && block.Z1 > lift)
                    .All(block => Enumerable.Range(0, 100).All(i => From(block, a * i * 0.25, b * i * 0.25) >= R + more));
            }));
            var said = ToolWay.IsFree(tool, [.. blocks.SelectMany(b => Faces(b))], CancellationToken.None);
            var (surely, maybe) = (Free(0.15, 8), Free(-0.15, 64));

            Assert.True(said ? maybe : !surely, $"trial {trial}, {said}, {above}: {string.Join(' ', blocks)}");
            if (surely == maybe && above < double.PositiveInfinity)
                words.Add(said);
        }

        Assert.True(words.Count(word => word) >= 15 && words.Count(word => !word) >= 10);
    }

    private static IEnumerable<ToolWay.Piece> Faces((double X0, double X1, double Y0, double Y1, double Z0, double Z1) b)
        => ToolWay.Faces(new Aabb(b.X0, b.Y0, b.Z0, b.X1, b.Y1, b.Z1));

    // Item 5, the slide with no gap. Second method: the moving body goes to the side by a very small length in each of eight directions, and
    // in one of them no cell on its way touches a cell of the other body. Each second object has leaning sides.
    [Fact]
    public void A_Slide_Is_Pinched_When_No_Small_Move_To_The_Side_Parts_The_Cells()
    {
        var random = new Random(5);
        var words = new List<bool>();
        for (var trial = 0; trial < 80; trial++)
        {
            var moving = Some(random, 0.15 + (0.2 * random.NextDouble()));
            var still = Grid().Except(moving).Where(_ => random.NextDouble() < 0.35).Where(cell => !moving.Any(m => m.X == cell.X && m.Y == cell.Y && m.Z < cell.Z)).ToList();
            if (Cells(moving, trial % 2 == 1) is not { } a || Cells(still, trial % 2 == 1) is not { } q)
                continue;
            var near = (from m in moving from s in still where s.Z >= m.Z select (X: s.X - m.X, Y: s.Y - m.Y)).Where(d => Math.Abs(d.X) <= 1 && Math.Abs(d.Y) <= 1).Distinct().ToList();
            var sides = from u in Enumerable.Range(-1, 3) from v in Enumerable.Range(-1, 3) where u != 0 || v != 0 select (U: u, V: v);
            var expected = near.Count > 0 && !sides.Any(side => near.All(d => d.X * side.U < 0 || d.Y * side.V < 0));

            Assert.True(expected == PinchedSlide.IsPinched(PinchedSlide.Contacts(a, q, 2, 1, CancellationToken.None)),
                $"trial {trial}, {expected}: {string.Join(' ', moving)} | {string.Join(' ', still)}");
            words.Add(expected);
        }

        Assert.True(words.Count(word => word) >= 15 && words.Count(word => !word) >= 10);
    }

    private static (double X, double Y, double Z) Mix((double X, double Y, double Z)[] p, double s, double t)
        => (p[0].X + (s * (p[1].X - p[0].X)) + (t * (p[2].X - p[0].X)), p[0].Y + (s * (p[1].Y - p[0].Y)) + (t * (p[2].Y - p[0].Y)), p[0].Z + (s * (p[1].Z - p[0].Z)) + (t * (p[2].Z - p[0].Z)));

    private static (double X, double Y, double Z) Less((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static double Square((double X, double Y, double Z) a) => (a.X * a.X) + (a.Y * a.Y) + (a.Z * a.Z);

    private static (double X, double Y, double Z) Unit((double X, double Y, double Z) a) => Math.Sqrt(Square(a)) is var length ? (a.X / length, a.Y / length, a.Z / length) : a;
}
