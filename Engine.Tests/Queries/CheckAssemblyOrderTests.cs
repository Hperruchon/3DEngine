using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Kernel;
using Engine.Tests.Geometry;

namespace Engine.Tests.Queries;

// Row K19 (TASK-0499): the query CheckAssemblyOrder (ADR-0200). ADR-0200 names this file in enforced-by. Each box is placed by a
// Translate of its centre, so each expected distance comes from the faces by hand.
public sealed class CheckAssemblyOrderTests
{
    private static DocumentSession NewSession(IGeometryBackend backend) => new(EngineHosting.CreateDefault(backend));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result)
        => result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No output bodyId.");

    // A box of the sizes with its centre at the point.
    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double cx, double cy, double cz)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }));
        return cx == 0 && cy == 0 && cz == 0 ? box : Output(await Applied(session, new TranslateCommand { BodyId = box, Dx = cx, Dy = cy, Dz = cz }));
    }

    private static async Task<Guid> Cut(DocumentSession session, Guid body, Guid tool)
        => Output(await Applied(session, new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = tool }));

    private static Task<CheckAssemblyOrderQueryHandler.Part> Part(DocumentSession session, Guid body)
        => session.Read((document, _) => CheckAssemblyOrderQueryHandler.Part.Of(body, MeasureTarget.SolidOf(SectionView.Live(document), body).Solid!));

    private static async Task<AssemblyOrderInfo> Order(DocumentSession session, string? bodyIds = null, string? groups = null)
    {
        var result = await session.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = bodyIds, Groups = groups });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    // The distance at which the part a, moved in the direction, first shares a volume with the part q, or null.
    private static double? Stop(CheckAssemblyOrderQueryHandler.Part a, CheckAssemblyOrderQueryHandler.Part q, string direction)
    {
        var index = Array.FindIndex(CheckAssemblyOrderQueryHandler.Directions, d => d.Name == direction);
        var (distance, within) = CheckAssemblyOrderQueryHandler.Stop(a, q, index, new CheckAssemblyOrderQueryHandler.Work(long.MaxValue), CancellationToken.None);
        Assert.True(within);
        return distance?.ToDouble();
    }

    // Item 4: each case of a touch. The base is [-20, 20] × [-20, 20] × [-5, 5] with a wall [15, 25] × [-20, 20] × [-5, 15] in
    // one body. The block A on the base, [-5, 5] on x and y and [5, 15] on z: down goes into the base at once; up leaves; along -x
    // and ±y it slides on the face and meets nothing; along +x it slides 10 to the wall. The block D touches the inner face of
    // the wall and stands 5 above the base, [5, 15] on x and [10, 20] on z: along +x it goes into the wall at once; along -x it
    // leaves the wall; up it slides along the wall and leaves; down it slides along the wall 5 to the base. The block E touches A
    // on the edge x = 5, z = 15 only, [5, 15] on x and [15, 25] on z: no move of A or of E along an axis stops at that edge.
    [NativeManifoldFact]
    public async Task A_Touch_Stops_A_Move_Only_When_The_Move_Goes_Into_The_Other_Body()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Box(session, 40, 40, 10, 0, 0, 0);
        var wall = await Box(session, 10, 40, 20, 20, 0, 5);
        var l = Output(await Applied(session, new UnionCommand { FirstBodyId = plate, SecondBodyId = wall }));
        var a = await Part(session, await Box(session, 10, 10, 10, 0, 0, 10));
        var d = await Part(session, await Box(session, 10, 10, 10, 10, 0, 15));
        var e = await Part(session, await Box(session, 10, 10, 10, 10, 0, 20));
        var floor = await Part(session, l);

        Assert.Equal(0, Stop(a, floor, "-z"));
        Assert.Null(Stop(a, floor, "+z"));
        Assert.Null(Stop(a, floor, "-x"));
        Assert.Null(Stop(a, floor, "+y"));
        Assert.Null(Stop(a, floor, "-y"));
        Assert.Equal(10, Stop(a, floor, "+x"));

        Assert.Equal(0, Stop(d, floor, "+x"));
        Assert.Null(Stop(d, floor, "-x"));
        Assert.Null(Stop(d, floor, "+z"));
        Assert.Equal(5, Stop(d, floor, "-z"));

        foreach (var direction in CheckAssemblyOrderQueryHandler.Directions)
        {
            Assert.Null(Stop(a, e, direction.Name));
            Assert.Null(Stop(e, a, direction.Name));
        }
    }

    // Item 3: a block fits in a pocket of a plate and touches its floor and its four walls. The plate goes first: each direction
    // but down goes into the block, and down moves the floor away while the walls slide along the block. The block is the base.
    [NativeManifoldFact]
    public async Task A_Plate_Leaves_Its_Block_Down_And_The_Block_Is_The_Base()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Cut(session, await Box(session, 40, 40, 10, 0, 0, 0), await Box(session, 10, 10, 10, 0, 0, 4));
        var block = await Box(session, 10, 10, 6, 0, 0, 2);

        var order = await Order(session);

        Assert.True(order.Complete);
        Assert.Equal(new[] { new OrderStep([plate], "-z"), new OrderStep([block], null) }, order.Steps, new StepComparer());
        Assert.Empty(order.Stuck);
    }

    // Items 1 and 3: a block of 6 in a closed void of 10 of a hollow cube of 30, on the floor of the void, and a box apart. The box
    // leaves first; the cube and the block stop each other in each direction, so the order is not complete: the block meets the
    // walls after 2 along x and y, the ceiling after 4 up, and the floor at once down. As one group the cube and the block leave
    // along -x, away from the box, and the box is the base.
    [NativeManifoldFact]
    public async Task A_Block_In_A_Closed_Void_Is_Stuck_Alone_And_Leaves_With_Its_Cube_As_A_Group()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var cube = await Cut(session, await Box(session, 30, 30, 30, 0, 0, 0), await Box(session, 10, 10, 10, 0, 0, 0));
        var block = await Box(session, 6, 6, 6, 0, 0, -2);
        var box = await Box(session, 10, 10, 10, 25, 0, 0);

        var alone = await Order(session);

        Assert.False(alone.Complete);
        Assert.Equal(new[] { new OrderStep([box], "+x") }, alone.Steps, new StepComparer());
        Assert.Equal(new[] { new[] { cube }, new[] { block } }, alone.Stuck.Select(stuck => stuck.BodyIds.ToArray()).ToArray());
        Assert.Equal(
            new OrderBlock[] { new("+x", cube, 2), new("-x", cube, 2), new("+y", cube, 2), new("-y", cube, 2), new("+z", cube, 4), new("-z", cube, 0) },
            alone.Stuck[1].Blocks);

        var together = await Order(session, groups: $"{block}:{cube}");

        Assert.True(together.Complete);
        Assert.Equal(new[] { new OrderStep([cube, block], "-x"), new OrderStep([box], null) }, together.Steps, new StepComparer());
    }

    // Item 1: a list of the bodies or of the groups that is not valid is refused.
    [NativeManifoldFact]
    public async Task A_List_Of_Groups_That_Is_Not_Valid_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var a = await Box(session, 2, 2, 2, 0, 0, 0);
        var b = await Box(session, 2, 2, 2, 5, 0, 0);
        var c = await Box(session, 2, 2, 2, 10, 0, 0);

        (string? BodyIds, string? Groups, string Code)[] cases =
        [
            ($"{a}", null, DiagnosticCodes.CheckPairInvalid),
            (null, "not-an-id", DiagnosticCodes.CheckGroupInvalid),
            (null, $"{a}", DiagnosticCodes.CheckGroupInvalid),
            (null, $"{a}:{a}", DiagnosticCodes.CheckGroupInvalid),
            (null, $"{a}:{b},{b}:{c}", DiagnosticCodes.CheckGroupInvalid),
            ($"{a},{b}", $"{a}:{c}", DiagnosticCodes.CheckGroupInvalid),
            ($"{a},{Guid.NewGuid()}", null, DiagnosticCodes.GeomBodyNotFound),
        ];
        foreach (var (bodyIds, groups, code) in cases)
        {
            var result = await session.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = bodyIds, Groups = groups });
            Assert.Equal(code, result.Error?.Code);
        }

        Assert.True((await Order(session, $"{a},{b}")).Complete);
    }

    // Item 1 and finding E261 of the codebase review of 2026-11-29 (TASK-0502): with no bodyIds, a Document of no live body or of
    // one live body gives no order, as an explicit list of one body does; it threw for no body and gave a complete order for one.
    [Fact]
    public async Task A_Document_Of_Fewer_Than_Two_Live_Bodies_Gives_No_Order()
    {
        var session = NewSession(new InProcessMeshBackend());
        Assert.Equal(DiagnosticCodes.CheckPairInvalid, (await session.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Error?.Code);

        await Box(session, 2, 2, 2, 0, 0, 0);
        Assert.Equal(DiagnosticCodes.CheckPairInvalid, (await session.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Error?.Code);

        var second = Output(await Applied(session, new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 }));
        await Applied(session, new PlaceBodyCommand { BodyId = second, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 5, Dy = 0, Dz = 0 });
        Assert.True((await Order(session)).Complete);
    }

    // ADR-0283 (TASK-0630, finding E262 of the codebase review of 2026-11-29): a round pin in a through hole of the command Hole.
    // Until TASK-0630 the sweeps of the pin and the hole needed 5,458,464 tests of the features, above the bound of work. The rule
    // of a prism in a passage decides the pair with a few intersections: the plate, first in the list, leaves up, and the pin is
    // the base. A pin of radius 3 in the hole of diameter 6 shares a volume with the plate, because its facets go past the facets
    // of the hole, so it stops at the distance 0 in each direction.
    [NativeManifoldFact]
    public async Task A_Round_Pin_In_Its_Hole_Leaves_Along_Its_Axis()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }));
        plate = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 6 }));
        var pin = Output(await Applied(session, new CreateCylinderCommand { Radius = 2.5, Height = 30 }));

        var order = await Order(session);
        Assert.True(order.Complete);
        Assert.Equal([new OrderStep([plate], "+z"), new OrderStep([pin], null)], order.Steps, new StepComparer());

        await Applied(session, new SetCylinderSizeCommand { CylinderId = pin, Radius = 3, Height = 30 });
        var stuck = await Order(session);
        Assert.False(stuck.Complete);
        var part = Assert.Single(stuck.Stuck, s => s.BodyIds.SequenceEqual([pin]));
        Assert.All(part.Blocks, block => Assert.Equal((plate, 0.0), (block.BodyId, block.Distance)));
    }

    // ADR-0283 item 3: a stop that a passage decides gets its distance from the sweeps when a part is stuck. A square peg through
    // a square hole of the same size in a plate, with a cap above and a cap below in one group with the plate: the peg touches
    // the walls of the hole, so each move across its axis stops at 0, and each cap stops it 1 along its axis.
    [NativeManifoldFact]
    public async Task A_Stuck_Peg_Gets_The_Distances_Of_The_Stops_Of_Its_Passage()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Cut(session, await Box(session, 20, 20, 4, 0, 0, 0), await Box(session, 2, 2, 10, 0, 0, 0));
        var peg = await Box(session, 2, 2, 30, 0, 0, 0);
        var top = await Box(session, 6, 6, 2, 0, 0, 17);
        var bottom = await Box(session, 6, 6, 2, 0, 0, -17);

        var order = await Order(session, groups: $"{plate}:{top}:{bottom}");
        Assert.False(order.Complete);
        var part = Assert.Single(order.Stuck, s => s.BodyIds.SequenceEqual([peg]));
        Assert.Equal(
            [("+x", plate, 0.0), ("-x", plate, 0.0), ("+y", plate, 0.0), ("-y", plate, 0.0), ("+z", top, 1.0), ("-z", bottom, 1.0)],
            part.Blocks.Select(block => (block.Direction, block.BodyId, block.Distance)));
    }

    // ADR-0283 item 1: a box is a prism along x, the first axis that fits; a cylinder is a prism along its axis; a plate with a
    // hole is not convex, so it is no prism.
    [NativeManifoldFact]
    public async Task A_Convex_Prism_Is_Found_Along_The_First_Axis_That_Fits()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = await Box(session, 2, 4, 6, 0, 0, 0);
        var cylinder = Output(await Applied(session, new CreateCylinderCommand { Radius = 1, Height = 5 }));
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }));
        plate = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 6 }));

        var boxPrism = PrismPassage.PrismOf((await Part(session, box)).Solid)!;
        Assert.Equal((0, -1.0, 1.0, 4), (boxPrism.Axis, boxPrism.Low.ToDouble(), boxPrism.High.ToDouble(), boxPrism.Section.Count));
        Assert.Equal(2, PrismPassage.PrismOf((await Part(session, cylinder)).Solid)!.Axis);
        Assert.Null(PrismPassage.PrismOf((await Part(session, plate)).Solid));
    }

    // Two steps are equal when they have the same bodies in the same order and the same direction.
    private sealed class StepComparer : IEqualityComparer<OrderStep>
    {
        public bool Equals(OrderStep? x, OrderStep? y) => x is not null && y is not null && x.Direction == y.Direction && x.BodyIds.SequenceEqual(y.BodyIds);

        public int GetHashCode(OrderStep obj) => obj.Direction?.GetHashCode(StringComparison.Ordinal) ?? 0;
    }
}
