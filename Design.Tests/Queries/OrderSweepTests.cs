using System.Globalization;
using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Exact;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using Design.Tests.Rounds;
using Order = Design.Core.Queries.CheckAssemblyOrderQueryHandler;

namespace Design.Tests.Queries;

// ADR-0611 (row B5.1): the distance at which a part stops in the order of assembly. One planted fault for each rule, and one judge that reads no
// face, no edge and no intersection.
public sealed class OrderSweepTests
{
    private static readonly Order.Work Unlimited = new(long.MaxValue);

    private static Rational Q(long above, long below) => (Rational)above / (Rational)below;

    private static Vector3R V(Rational x, Rational y, Rational z) => new(x, y, z);

    private static Vector3R V(double x, double y, double z) => V(Rational.FromDouble(x), Rational.FromDouble(y), Rational.FromDouble(z));

    // The block between the two corners.
    private static KernelSolid Block(double x0, double x1, double y0, double y1, double z0, double z1)
        => KernelSolid.Box(Guid.NewGuid(), Rational.FromDouble(x1) - Rational.FromDouble(x0), Rational.FromDouble(y1) - Rational.FromDouble(y0), Rational.FromDouble(z1) - Rational.FromDouble(z0))
            .Translate((V(x0, y0, z0) + V(x1, y1, z1)) * Q(1, 2));

    private static KernelSolid Less(KernelSolid solid, KernelSolid tool) => PlanarBoolean.Subtract(solid, tool)!;

    private static Order.Part Part(KernelSolid solid) => Order.Part.Of(Guid.NewGuid(), solid);

    private static Rational? Stop(Order.Part a, Order.Part q, int direction, bool apart = false)
    {
        var (distance, within) = Order.Stop(a, q, direction, apart, Unlimited, Unlimited, CancellationToken.None);
        Assert.True(within);
        return distance;
    }

    // The solid of some unit cells, leaned over so that its faces are not square to the way. The leaning keeps each line along the axis on itself, so
    // it changes no distance along the axis.
    private static KernelSolid Cells(HashSet<(int X, int Y, int Z)> cells, int axis, Rational ahead)
    {
        Vector3R Leaned(int[] corner)
        {
            var (i, j) = ((axis + 1) % 3, (axis + 2) % 3);
            var at = new Rational[3];
            at[axis] = (Rational)corner[axis] + ahead + (Q(1, 3) * (Rational)corner[i]) - (Q(1, 2) * (Rational)corner[j]);
            at[i] = (Rational)corner[i] + (Q(1, 5) * (Rational)corner[j]);
            at[j] = (Rational)corner[j];
            return V(at[0], at[1], at[2]);
        }

        var faces = new List<(string, Guid?, IReadOnlyList<Vector3R>)>();
        foreach (var (x, y, z) in cells)
        {
            for (var k = 0; k < 3; k++)
            {
                foreach (var side in new[] { 0, 1 })
                {
                    int[] beside = [x, y, z];
                    beside[k] += side == 0 ? -1 : 1;
                    if (cells.Contains((beside[0], beside[1], beside[2])))
                        continue;
                    var corners = new[] { (0, 0), (1, 0), (1, 1), (0, 1) }.Select(corner =>
                    {
                        int[] at = [x, y, z];
                        at[k] += side;
                        at[(k + 1) % 3] += corner.Item1;
                        at[(k + 2) % 3] += corner.Item2;
                        return Leaned(at);
                    }).ToArray();
                    faces.Add(($"side{faces.Count}", null, side == 1 ? corners : [.. corners.Reverse()]));
                }
            }
        }

        return KernelSolid.Closed(Guid.NewGuid(), faces);
    }

    private static HashSet<(int X, int Y, int Z)> Grown(Random random, int count, int offset)
    {
        var cells = new HashSet<(int X, int Y, int Z)> { (random.Next(3) + offset, random.Next(3), random.Next(3)) };
        while (cells.Count < count)
        {
            var (x, y, z) = cells.ElementAt(random.Next(cells.Count));
            var next = random.Next(6) switch { 0 => (x + 1, y, z), 1 => (x - 1, y, z), 2 => (x, y + 1, z), 3 => (x, y - 1, z), 4 => (x, y, z + 1), _ => (x, y, z - 1) };
            cells.Add(next);
        }

        return cells;
    }

    // Item 3, the judge: on one line of cells along the way, a cell stops when its front reaches the back of a cell of the other solid. So the stop is
    // the smallest difference of two numbers. It must be the same number, with no tolerance, and the opposite move of the other solid has the same stop.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void The_Stop_Of_Two_Solids_Of_Cells_Is_The_Smallest_Way_On_A_Line_Of_Cells(int seed)
    {
        var random = new Random(seed);
        var (stopped, free, atStart) = (0, 0, 0);
        for (var i = 0; i < 10; i++)
        {
            var (a, q) = (Grown(random, random.Next(1, 7), random.Next(-2, 3)), Grown(random, random.Next(1, 9), 0));
            for (var d = 0; d < 6; d++)
            {
                var (axis, sign) = (d / 2, d % 2 == 0 ? 1 : -1);
                var ahead = random.Next(2) == 0 ? Rational.Zero : Q(sign, 3);
                int[] Of((int X, int Y, int Z) cell) => [cell.X, cell.Y, cell.Z];
                Rational? expected = null;
                foreach (var (one, other) in a.SelectMany(one => q.Select(other => (Of(one), Of(other)))))
                {
                    if (one[(axis + 1) % 3] != other[(axis + 1) % 3] || one[(axis + 2) % 3] != other[(axis + 2) % 3])
                        continue;
                    var way = ((Rational)(sign * (other[axis] - one[axis])) - (Rational)1) - ((Rational)sign * ahead);
                    // From -2 to 0 the two cells already share a volume.
                    if (way > (Rational)(-2) && (expected is null || way < expected.Value))
                        expected = way.Sign < 0 ? Rational.Zero : way;
                }

                var (moved, still) = (Part(Cells(a, axis, ahead)), Part(Cells(q, axis, Rational.Zero)));
                Assert.Equal(expected, Stop(moved, still, d));
                Assert.Equal(expected, Stop(still, moved, d ^ 1));
                _ = expected is not { } stop ? free++ : stop.IsZero ? atStart++ : stopped++;
            }
        }

        Assert.All([stopped, free, atStart], count => Assert.InRange(count, 1, 58));
    }

    // Item 2: a box in doubles never loses a point: not a point that no double holds, not one that moves, and not one on the way.
    [Fact]
    public void A_Box_In_Doubles_Holds_Its_Points_On_The_Whole_Way()
    {
        var random = new Random(1);
        Rational Any() => Q(random.Next(-9_999, 9_999), random.Next(1, 999));
        for (var i = 0; i < 200; i++)
        {
            var (point, offset, part) = (V(Any(), Any(), Any()), V(Any(), Any(), Any()), Q(random.Next(1, 7), 7));
            var box = ExactSweep.Box.Of([point]);
            foreach (var (held, at) in new[] { (box, point), (box.Moved(ExactSweep.Shift.Of(offset)), point + offset), (box.Swept(ExactSweep.Shift.Of(offset)), point + (offset * part)) })
            {
                Assert.True(Rational.FromDouble(held.LowX) < at.X && at.X < Rational.FromDouble(held.HighX));
                Assert.True(Rational.FromDouble(held.LowY) < at.Y && at.Y < Rational.FromDouble(held.HighY));
                Assert.True(Rational.FromDouble(held.LowZ) < at.Z && at.Z < Rational.FromDouble(held.HighZ));
            }
        }
    }

    // Item 3, a touch at the start: the angle of the body touches the roof of its cap, so it cannot go up. It is first in the list, and up comes before
    // down, so an order that forgets this touch says "+z".
    [NativeManifoldFact]
    public async Task A_Body_That_Touches_The_Roof_Of_Its_Cap_Leaves_Down()
    {
        using var objects = new PlantedObjects();
        var inside = await objects.Cut(await objects.Block(5, 15, 5, 15, 2, 10), await objects.Block(10, 16, 10, 16, 0, 11));
        var cap = await objects.Cut(await objects.Block(0, 20, 0, 20, 0, 20), await objects.Block(4, 16, 4, 16, -1, 10));

        var info = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());

        Assert.True(info.Complete);
        Assert.Equal((inside, "-z"), (info.Steps[0].BodyIds.Single(), info.Steps[0].Direction));
        Assert.Equal(cap, info.Steps[1].BodyIds.Single());
    }

    // Item 3, a rounding at the start: the peg goes into the wall behind it by 7e-15. It is not stopped there, and it is stopped by the wall in front
    // of it. The way back goes into the wall at once.
    [Fact]
    public void A_Rounding_At_The_Start_Hides_No_Stop()
    {
        var room = Part(Less(Block(-10, 10, -10, 10, -1, 1), Block(0, 6, -2, 2, -2, 2)));
        var peg = Part(Block(-7e-15, 1, -1, 1, -0.5, 0.5));

        Assert.Equal((Rational)5, Stop(peg, room, 0));
        Assert.InRange(Stop(peg, room, 1)!.Value.ToDouble(), 0, 1e-12);
    }

    // The same, with an event just after the start: the back of the peg comes to the edge of a post beside it after 1e-14. The look before this event sees a
    // rounding only, and no front goes into the wall later, because the front is in the wall already. The peg is stopped all the same.
    [Fact]
    public void A_Rounding_At_The_Start_With_An_Event_After_It_Hides_No_Stop()
    {
        var room = Part(Less(Less(Block(-10, 10, -10, 10, -1, 1), Block(0, 6, -2, 1, -2, 2)), Block(0, 1 - 1e-14, 0, 2, -2, 2)));
        var peg = Part(Block(-7e-15, 1, -1, 1, -0.5, 0.5));

        Assert.InRange(Stop(peg, room, 1)!.Value.ToDouble(), 0, 1e-12);
    }

    // Item 3: the first piece that goes in decides, also when a larger piece goes in after it.
    [Theory]
    [InlineData(-3, -2)]
    [InlineData(2, 3)]
    public void A_Small_Tooth_That_Goes_In_First_Stops_The_Move(double low, double high)
    {
        var wall = Part(Block(8, 9, -5, 5, -5, 5));
        var tooth = Part(Less(Block(0, 6, -3, 3, -3, 3), Block(5, 7, low < 0 ? high : -4, low < 0 ? 4 : low, -4, 4)));

        Assert.Equal((Rational)2, Stop(tooth, wall, 0));
        Assert.Equal((Rational)2, Stop(wall, tooth, 1));
    }

    // Item 1: two ridges that cross meet with their edges, 1 above the other, and the events hold this distance.
    [Fact]
    public void Two_Edges_That_Cross_Give_An_Event()
    {
        // A bar with three sides and its tip along x or along y. Each face looks away from the inside point.
        static KernelSolid Ridge(int tip, int foot, bool alongX)
        {
            Vector3R At(int along, int beside, int z) => alongX ? V((Rational)along, (Rational)beside, (Rational)z) : V((Rational)beside, (Rational)along, (Rational)z);
            Vector3R[] one = [At(-4, -1, foot), At(-4, 1, foot), At(-4, 0, tip)], two = [At(4, -1, foot), At(4, 1, foot), At(4, 0, tip)];
            var inside = (one[0] + one[1] + one[2] + two[0] + two[1] + two[2]) * Q(1, 6);
            Vector3R[][] faces = [one, two, [one[0], one[1], two[1], two[0]], [one[1], one[2], two[2], two[1]], [one[2], one[0], two[0], two[2]]];
            return KernelSolid.Closed(Guid.NewGuid(), [.. faces.Select((face, k) => ($"face{k}", (Guid?)null,
                (IReadOnlyList<Vector3R>)((face[1] - face[0]).Cross(face[2] - face[0]).Dot(face[0] - inside).Sign > 0 ? face : [.. face.Reverse()])))]);
        }

        var (lower, upper) = (Part(Ridge(0, -2, true)), Part(Ridge(1, 3, false)));

        Assert.Contains(Rational.One, ExactSweep.Events(lower.Features, upper.Features, V(0.0, 0, 1), Rational.Zero, (Rational)5, Unlimited, CancellationToken.None)!);
        Assert.Equal(Rational.One, Stop(lower, upper, 4));
        Assert.Equal(12, Part(Block(0, 4, 0, 4, 0, 1)).Features.Edges.Count);
    }

    // Item 4: an intersection counts the pairs of tiles that can meet. A block in a hollow meets the walls with its tiles; far from it, no pair counts.
    [Fact]
    public void An_Intersection_Counts_The_Tiles_That_Can_Meet()
    {
        var (one, other) = (Part(Block(0, 1, 0, 1, 0, 1)), Part(Block(0.5, 3, -1, 2, -1, 2)));

        // The four sides of the first block and its front meet the plane x = 0.5 or not: the sides do, the front at x = 1 does not.
        Assert.Equal(4, one.Features.Pairs(V(0.0, 0, 0), other.Features));
        Assert.Equal(0, one.Features.Pairs(V(-9.0, 0, 0), other.Features));
    }

    // Item 3, a rounding after the entry: the first step of the front is only 1e-13 before the second one. What the first one alone shares is a
    // rounding, so the look after it decides nothing, and the next look finds the stop.
    [Fact]
    public void A_Rounding_After_The_Entry_Hides_No_Stop()
    {
        var wall = Part(Block(3, 5, -2, 2, -2, 2));
        var stepped = Part(Less(Block(0, 1 + 1e-13, -1, 1, -1, 1), Block(1, 2, 0, 2, -2, 2)));

        Assert.InRange(Stop(stepped, wall, 0, apart: true)!.Value.ToDouble(), 2 - 2e-13, 2 + 2e-13);
    }

    // The same with no stop: the side of the peg goes into the side of the slot by 7e-15 on the whole way. The entry is only a rounding, so the peg is free.
    [Fact]
    public void A_Side_That_Goes_In_By_A_Rounding_Does_Not_Stop()
    {
        var rail = Part(Block(3, 5, 1, 2, -2, 2));
        var peg = Part(Block(0, 1, -1, 1 + 7e-15, -1, 1));

        Assert.NotNull(ExactSweep.Entry(peg.Features, rail.Features, V(1.0, 0, 0), (Rational)5, Unlimited, CancellationToken.None).First);
        Assert.Null(Stop(peg, rail, 0, apart: true));
    }

    // Item 3, the short proof: a front of 16 that is 0.4 in the wall shares 6.4. When a hollow of one of the two solids is in this body, the proof says nothing.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Short_Proof_Says_Nothing_When_A_Hollow_Is_In_Its_Body(bool hollowWall)
    {
        var block = Block(0, 4, 0, 4, 0, 4);
        var wall = Block(6, 9, -1, 5, -1, 5);
        var a = Part(hollowWall ? block : Less(block, Block(3, 3.5, 1, 3, 1, 3)));
        var q = Part(hollowWall ? Less(wall, Block(6.5, 7, 1, 3, 1, 3)) : wall);
        var n = V(1.0, 0, 0);

        var way = ExactSweep.Entry(a.Features, q.Features, n, (Rational)9, Unlimited, CancellationToken.None).First!;

        Assert.Equal((Rational)2, way.Distance);
        Assert.Equal(Q(32, 5), way.Shared(a.Features, q.Features, n, Q(12, 5)));
        Assert.Equal(Rational.Zero, way.Shared(a.Features, q.Features, n, Q(27, 10)));
    }

    // Item 3: the place of a look is between its two events, with no exception, and it is a double when a double is there.
    [Fact]
    public void The_Place_Of_A_Look_Is_Between_Its_Two_Events()
    {
        foreach (var (low, high) in new[] { (Rational.Zero, Rational.FromDouble(1e-13)), (Q(1, 3), Q(2, 3)), (Q(1_000_001, 3), Q(1_000_001, 3) + Q(1, 1L << 60)), (Q(5, 2), Q(7, 2)) })
        {
            var place = Order.Place(low, high);
            Assert.True(low < place && place < high);
        }

        var between = Order.Place(Q(1, 3), Q(2, 3));
        Assert.Equal(between, Rational.FromDouble(between.ToDouble()));
    }

    // The rule of the prism: the plate is under the pin, so the pin goes through the plate only when it is longer. The rule leaves the pair to the
    // sweeps, and they give the distance 3.
    [Fact]
    public void A_Plate_Under_A_Pin_Is_Not_A_Passage()
    {
        var (pin, plate) = (Part(Block(-1, 1, -1, 1, 5, 9)), Part(Block(-8, 8, -8, 8, 0, 2)));
        var prism = new PrismPassage.Prism(2, (Rational)5, (Rational)9, [(-1, -1), (1, -1), (1, 1), (-1, 1)]);

        Assert.Equal((null, true), PrismPassage.Of(prism, plate, _ => 50, Unlimited, CancellationToken.None));
        Assert.Equal((Rational)3, Stop(pin, plate, 5));
    }

    // Item 4: each of the three works has its own limit. Above it there is no answer, and the message names the work. The pin in its plate is free and has a notch,
    // so it is no prism. The block above it is one. The angle in its box is closed in, so the first limit does not hide the others.
    [NativeManifoldTheory]
    [InlineData(1, 0, 0, "The rule of a prism in a passage needs")]
    [InlineData(0, 1, 0, "The sweeps of the order need")]
    [InlineData(0, 0, 1, "The intersections of the order need")]
    public async Task Above_Each_Limit_The_Order_Gives_No_Answer(long rule, long sweeps, long shares, string message)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(30, 50, 0, 20, 0, 4), await objects.Block(36, 44, 6, 14, -1, 5));
        await objects.Cut(await objects.Block(37, 43, 7, 13, -5, 9), await objects.Block(41, 44, 6, 14, -6, 0));
        await objects.Block(37, 43, 7, 13, 12, 14);
        await objects.Cut(await objects.Block(0, 20, 0, 20, 0, 20), await objects.Block(4, 16, 4, 16, 4, 16));
        await objects.Cut(await objects.Block(5, 15, 5, 15, 5, 15), await objects.Block(10, 16, 10, 16, 0, 16));
        Task<QueryHandlerResult> With(Order handler) => objects.Session.Read((document, _) => handler.Handle(new CheckAssemblyOrderQuery(), SectionView.Live(document), null!, CancellationToken.None)).Unwrap();
        long Limit(long given) => given == 0 ? long.MaxValue : given;

        Assert.Equal(DiagnosticCodes.CheckWorkLimit, (await With(new Order { Limits = (Limit(rule), Limit(sweeps), Limit(shares)) })).Error?.Code);
        Assert.StartsWith(message, (await With(new Order { Limits = (Limit(rule), Limit(sweeps), Limit(shares)) })).Error!.Message, StringComparison.Ordinal);
        Assert.False(((AssemblyOrderInfo)(await With(new Order())).Result!).Complete);
    }

    // The good box 1 with no catch, sharp and with rounds, and the pin of the hinge box in the knuckle of the lid: each one was above the limit before
    // ADR-0611. The lid leaves along +x, so the box leaves along -x when it is the first one of the list. The rounds of the drawing have three radii at
    // one corner, and no command makes such a corner: here each box has two radii that do not meet.
    [NativeManifoldTheory]
    [InlineData("")]
    [InlineData("2.4 -x/+y -x/-y;1.3 +x/+y +x/-y")]
    public async Task The_Lid_Of_Box_1_Leaves_Along_Its_Groove(string rounds)
    {
        using var objects = new PlantedObjects();
        var box = await objects.Block(0, 106.4, 0, 66.4, 0, 37.32);
        foreach (var round in rounds.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(text => text.Split(' ')))
        {
            var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = box })).Faces;
            string Face(string element) => faces.Single(face => face.Reference.Element == element).Reference is var name ? EdgeCases.Face(name.FeatureId, name.Element, name.ItemId) : "";
            box = await objects.Made(new RoundEdgesCommand
            {
                BodyId = box, Radius = double.Parse(round[0], CultureInfo.InvariantCulture),
                Edges = string.Join('|', round[1..].Select(edge => string.Join(',', edge.Split('/').Select(Face)))),
            });
        }

        await objects.Cut(box, await objects.Block(3.2, 103.2, 3.2, 63.2, 2.4, 40), await objects.Block(1.6, 110, 1.6, 64.8, 32.4, 34.92), await objects.Block(100, 110, 3.2, 63.2, 32.4, 40));
        await objects.Lid1(62.87);

        var info = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());

        Assert.True(info.Complete);
        Assert.Equal("-x", info.Steps[0].Direction);
    }

    // Item 3: two bodies that share a volume at the start stop each other at once, in each direction, and nothing hides it.
    [Fact]
    public async Task A_Block_That_Is_In_Another_One_At_The_Start_Is_Stuck()
    {
        using var objects = new PlantedObjects();
        // Each body has a step, so none is a prism in a passage, and the sweeps decide.
        await objects.Cut(await objects.Block(0, 2, 0, 2, 0, 2), await objects.Block(-1, 0.5, -1, 0.5, -1, 0.5));
        await objects.Cut(await objects.Block(1, 9, -3, 5, -3, 5), await objects.Block(8, 10, 4, 6, 4, 6));

        var info = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());

        Assert.False(info.Complete);
        Assert.All(info.Stuck, part => Assert.Equal(6, part.Blocks.Count(block => block.Distance == 0)));
    }

    // Fault 1-C: the front wall goes up to the top, and the lid is enclosed. The answer names the front wall, at 0 along +x.
    [NativeManifoldFact]
    public async Task A_Lid_Behind_A_Closed_Front_Wall_Is_Stuck()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Block(0, 106.4, 0, 66.4, 0, 37.32);
        await objects.Cut(box, await objects.Block(3.2, 103.2, 3.2, 63.2, 2.4, 40), await objects.Block(1.6, 103.2, 1.6, 64.8, 32.4, 34.92));
        var lid = await objects.Block(1.6, 103.2, 1.765, 64.635, 32.4, 34.8);

        var info = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());

        Assert.False(info.Complete);
        var front = info.Stuck.Single(part => part.BodyIds.Contains(lid)).Blocks.Single(block => block.Direction == "+x");
        Assert.True(front.Distance < 1e-9 && front.BodyId != lid);
    }

    [NativeManifoldFact]
    public async Task The_Pin_Of_The_Hinge_Box_Leaves_The_Knuckle_Of_The_Lid()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Bar(7, 0, 0, 0, 13.795), await objects.Bar(3.113, 0, 0, -1, 14.795));
        await objects.Bar(3, 0, 0, -8, 22);

        var info = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());

        Assert.True(info.Complete);
        Assert.Equal("+z", info.Steps[0].Direction);
    }

    // An area above the range of a double says nothing: the overlap of two such bodies is a true one, and no rounding.
    [Theory]
    [InlineData(1e76)]
    [InlineData(1e78)]
    public void An_Overlap_With_An_Area_Above_The_Range_Of_A_Double_Is_No_Rounding(double size)
    {
        var overlap = Block(0, size, 0, size, 0, size);

        Assert.False(LengthTolerance.IsRounding(overlap));
        Assert.False(LengthTolerance.IsContactOverlap(overlap));
    }
}
