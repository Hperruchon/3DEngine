using System.Buffers.Binary;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Mechanics;
using Design.Geometry.Manifold;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics;

// Row S7.7, TASK-1638: the shape with which a body of a project touches (docs/design/sheets/sol-chocs-marche.md, section 6.6).
public sealed class RealShapeTests
{
    private readonly ManifoldGeometryBackend backend = new();
    private readonly MachineReaderTests.Project project;

    public RealShapeTests() => project = new(own: backend);

    private Task<Guid> Cylinder(double radius, double height) => project.Do(new CreateCylinderCommand { Radius = radius, Height = height });

    private Task<Guid> Box(double x, double y, double z) => project.Do(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z });

    private Task<Guid> Cut(Guid from, Guid cut) => project.Do(new SubtractCommand { MinuendBodyId = from, SubtrahendBodyId = cut });

    private async Task<Guid> Placed(Guid body, UnitQuaternion turn, Vector3D place)
        => await project.Do(new PlaceBodyCommand { BodyId = body, Qw = turn.W, Qx = turn.X, Qy = turn.Y, Qz = turn.Z, Dx = place.X, Dy = place.Y, Dz = place.Z }) is var moved && moved != Guid.Empty ? moved : body;

    private Task<Guid> Typed(Guid body, string kind, double? radius = null, double? width = null) => project.Do(new SetContactShapeCommand
    {
        BodyId = body, Kind = kind, Radius = radius, Width = width, CentreX = radius is null ? null : 0, CentreY = radius is null ? null : 0, CentreZ = radius is null ? null : 0,
        AxisX = width is null ? null : 0, AxisY = width is null ? null : 0, AxisZ = width is null ? null : 1,
    });

    private Task<RealShape> Read(Guid body, Vector3D centre = default)
        => project.Session.Read((document, _) => RealShape.Of(SectionView.Live(document), backend, document.Bodies.Single(one => one.Handle.Id == body), centre));

    private static UnitQuaternion Turn(Random random)
    {
        var numbers = Enumerable.Range(0, 4).Select(_ => random.NextDouble() * 2 - 1).ToArray();
        var size = Math.Sqrt(numbers.Sum(number => number * number));
        return new(numbers[0] / size, numbers[1] / size, numbers[2] / size, numbers[3] / size);
    }

    // The places of the outside of each part come from its formula, in mm. No place is lower than the lowest one of the shape, in each direction, and one place comes to it.
    [Theory]
    [InlineData("box")]
    [InlineData("box with a hole")]
    [InlineData("cylinder")]
    [InlineData("cone")]
    [InlineData("tube")]
    [InlineData("ball")]
    public async Task No_Place_Of_The_True_Part_Is_Lower_Than_Its_Shape(string part)
    {
        var random = new Random(77);
        double Of(double low, double high) => low + (high - low) * random.NextDouble();
        var (one, two, three) = (Of(10, 40), Of(10, 40), Of(5, 60));
        var body = part switch
        {
            "box" => await Box(one, two, three),
            "box with a hole" => await Cut(await Box(one, two, three), await Cylinder(4, 2 * three)),
            "cylinder" => await Cylinder(one, three),
            "cone" => await project.Do(new CreateConeCommand { Radius = one, Height = three }),
            "tube" => await Cut(await Cylinder(one, three), await Cylinder(one / 2, 2 * three)),
            _ => await project.Do(new CreateSphereCommand { Radius = one }),
        };
        Vector3D Round(int i, double radius, double height) => new(radius * Math.Cos(i * Math.PI / 5000), radius * Math.Sin(i * Math.PI / 5000), height);
        Vector3D OnBall(int i)
        {
            var height = 1 - (i + 0.5) / 5000;
            return Round((int)(i * 6180.339887 % 10000), one * Math.Sqrt(1 - height * height), one * height);
        }
        Vector3D[] places = [.. Enumerable.Range(0, 10000).SelectMany<int, Vector3D>(i => part switch
        {
            "box" or "box with a hole" => [new((i & 1) * one - one / 2, (i >> 1 & 1) * two - two / 2, (i >> 2 & 1) * three - three / 2)],
            "cone" => [Round(i, one, -three / 2), new(0, 0, three / 2)],
            "ball" => [OnBall(i)],
            _ => [Round(i, one, -three / 2), Round(i, one, three / 2)],
        })];

        // The shape is in the frame of the part, so the place of the body changes nothing. A ball does not turn: its middle is the zero of its part, so a turn is no proof, and it costs one second.
        body = await Placed(body, part == "ball" ? new(1, 0, 0, 0) : Turn(random), new(30, -20, 50));
        var centre = new Vector3D(1, 2, -3) * 1e-3;
        var shape = (await Read(body, centre)).Shape!;
        for (var i = 0; i < 20; i++)
        {
            var down = Turn(random) * new Vector3D(0, 0, 1);
            Assert.InRange(places.Min(place => (place * 1e-3 - centre).Dot(down)) - shape.Lowest(down), -1e-8, part == "ball" ? 1e-5 : 1e-8);
        }
    }

    // A machine of one body on a slope along x. The body lies on its side when it is a wheel that can roll.
    private static (Verdict Word, double Move) Slides(RealShape real, double degrees, bool liesDown, double over)
    {
        var turn = Slope(degrees, 0, out var normal);
        var root = Math.Sqrt(0.5);
        var step = new SolidStep(
            [new(Alone(Solid(0.1, new(0.03, 0.03, 0.03)), normal * over, liesDown ? turn * new UnitQuaternion(root, root, 0, 0) : turn), true)],
            [new("body", new(0, 0), real.Shape!), new("floor", null, SolidShape.Plane(default, normal))], [new(0, 1, 0.3, ValueState.Standard, 0)], []);
        var start = step.Start([[]]);
        var run = GroundRun.Of(step, start, 0.05, 0.05, [2e-4], (piece, numbers) => numbers[0] = (Place(piece.End) - Place(start)).Length());
        return run.Numbers is { } moves ? (moves[0] < 2e-4 ? Verdict.Good : Verdict.Refused, moves[0]) : (GroundRun.WordWithout(run.Fault!.Value), double.NaN);
    }

    [Theory]
    [InlineData(5, false, Verdict.Good)]
    [InlineData(25, false, Verdict.Refused)]
    [InlineData(5, true, Verdict.Refused)]
    [InlineData(0, true, Verdict.Good)]
    public async Task A_Cylinder_And_Its_Typed_Wheel_Give_The_Same_Word(double degrees, bool liesDown, Verdict word)
    {
        var body = await Cylinder(20, 10);
        var over = liesDown ? 0.02 : 0.005;
        var real = Slides(await Read(body), degrees, liesDown, over);
        await Typed(body, ContactShapeRecord.Wheel, 20, 10);
        var typed = Slides(await Read(body), degrees, liesDown, over);
        Assert.Equal((word, word), (real.Word, typed.Word));
        Assert.Equal(typed.Move, real.Move, 1e-9);
    }

    // The upper rim lies on a plate of 2 mm, and the lower rim is under the plate: the roller goes through a plate that has no hole.
    [Fact]
    public async Task A_Wheel_That_Goes_Through_A_Thin_Plate_Gives_No_Number()
    {
        var roller = await Cylinder(5, 40);
        var plate = (await Read(await Box(200, 200, 2))).Shape!;
        var real = await Read(roller);
        await Typed(roller, ContactShapeRecord.Wheel, 5, 40);
        foreach (var shape in new[] { real, await Read(roller) })
        {
            var step = new SolidStep(
                [new(Alone(Solid(1, new(0.2, 0.2, 0.002)), default, new(1, 0, 0, 0)), false), new(Alone(Solid(0.1, new(0.01, 0.01, 0.04)), new(0, 0, -0.019), new(1, 0, 0, 0)), true)],
                [new("first", new(0, 0), plate), new("second", new(1, 0), shape.Shape!)], [new(1, 0, 0.3, ValueState.Standard, 0)], []);
            Assert.Null(step.Next(step.Start([[], []]), 0.01, out var fault));
            Assert.Equal(MotionFault.Limits, fault);
        }
    }

    // The side of a roller lies on a rail, 0.1 mm over it: its two rims are in the air. A ball or another wheel can be there in place of the rail.
    [Theory]
    [InlineData("rail")]
    [InlineData("ball")]
    [InlineData("wheel")]
    public async Task The_Side_Of_A_Typed_Wheel_Does_Not_Go_Through_A_Part(string under)
    {
        var roller = await Cylinder(5, 40);
        var over = 0.0151;
        var real = await Read(roller);
        await Typed(roller, ContactShapeRecord.Wheel, 5, 40);
        var fixedPart = under == "rail" ? await Box(100, 20, 20) : await Cylinder(10, 20);
        if (under != "rail")
            await Typed(fixedPart, under == "ball" ? ContactShapeRecord.Ball : ContactShapeRecord.Wheel, 10, under == "ball" ? null : 20);
        var root = Math.Sqrt(0.5);
        foreach (var shape in new[] { real, await Read(roller) })
        {
            var step = new SolidStep(
                [new(Alone(Solid(1, new(0.1, 0.02, 0.02)), default, new(1, 0, 0, 0)), false), new(Alone(Solid(0.1, new(0.01, 0.01, 0.04)), new(0, 0, over), new(root, root, 0, 0)), true)],
                [new("first", new(0, 0), (await Read(fixedPart)).Shape!), new("second", new(1, 0), shape.Shape!)], [new(1, 0, 0.3, ValueState.Standard, 0)], []);
            Assert.Null(step.Next(step.Start([[], []]), 0.01, out var fault));
            Assert.Equal(MotionFault.UnknownShape, fault);
            Assert.Equal(("second", "first", false), (step.Unknown!.First, step.Unknown.Second, string.IsNullOrEmpty(step.Unknown.Face)));
        }
    }

    [Theory]
    [InlineData(5, Verdict.Refused)]
    [InlineData(0, Verdict.Good)]
    public async Task A_Ball_And_Its_Typed_Ball_Give_The_Same_Word(double degrees, Verdict word)
    {
        var body = await project.Do(new CreateSphereCommand { Radius = 20 });
        var real = Slides(await Read(body), degrees, false, 0.02);
        await Typed(body, ContactShapeRecord.Ball, 20);
        var typed = Slides(await Read(body), degrees, false, 0.02);
        Assert.Equal((word, word), (real.Word, typed.Word));
        Assert.Equal(typed.Move, real.Move, 1e-9);
    }

    // Only a part of a turn, a round face with a cut and a ring have no known touch.
    [Theory]
    [InlineData("a side with a hole")]
    [InlineData("a round end")]
    [InlineData("a ring")]
    public async Task A_Face_That_The_Method_Does_Not_Know_Gives_Its_Name(string part)
    {
        async Task<Guid> Lies(double radius) => await Placed(await Cylinder(radius, 100), new(Math.Sqrt(0.5), Math.Sqrt(0.5), 0, 0), default);
        var body = part switch
        {
            "a side with a hole" => await Cut(await Cylinder(20, 40), await Lies(5)),
            "a round end" => await project.Do(new UnionCommand { FirstBodyId = await Box(40, 20, 10), SecondBodyId = await Placed(await Cylinder(10, 10), new(1, 0, 0, 0), new(20, 0, 0)) }),
            _ => await project.Do(new CreateTorusCommand { Radius = 20, TubeRadius = 5 }),
        };
        var real = await Read(body);
        Assert.Equal((null, MachineWords.UnknownFace), (real.Shape, real.Word));
        Assert.False(string.IsNullOrEmpty(real.Face));
    }

    // The file of a prism, with one piece at each place. The outline is convex. All sizes are in mm.
    private static byte[] Stl(Vector3D[] outline, double height, params Vector3D[] places)
    {
        var (up, n) = (new Vector3D(0, 0, height), outline.Length);
        var prism = Enumerable.Range(0, n).SelectMany(i => (outline[0], outline[i], outline[(i + 1) % n]) is var (first, from, to)
            ? new[] { from, to, to + up, from, to + up, from + up }.Concat(i is 0 || i == n - 1 ? [] : [first + up, from + up, to + up, first, to, from]) : []);
        var triangles = places.SelectMany(place => prism.Select(at => at + place)).ToArray();
        var bytes = new byte[84 + 50 * (triangles.Length / 3)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), (uint)(triangles.Length / 3));
        for (var i = 0; i < triangles.Length; i++)
        {
            var at = 84 + 50 * (i / 3) + 12 + 12 * (i % 3);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(at), (float)triangles[i].X);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(at + 4), (float)triangles[i].Y);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(at + 8), (float)triangles[i].Z);
        }
        return bytes;
    }

    private async Task<Guid> File(byte[] bytes) => await project.Do(new ImportStlCommand { Asset = project.Assets.Add(bytes) });

    // The file of a wheel has flat sides. Nobody knows if the true part is round, until a person says it.
    [Fact]
    public async Task A_Round_File_Asks_Before_It_Gives_A_Word()
    {
        var body = await File(Stl([.. Enumerable.Range(0, 64).Select(i => new Vector3D(20 * Math.Cos((i + 0.5) * Math.PI / 32), 20 * Math.Sin((i + 0.5) * Math.PI / 32), 0))], 10, default(Vector3D)));
        var over = 0.02 * Math.Cos(Math.PI / 64);
        Assert.Equal(Verdict.NotVerified, Slides(await Read(body), 2, true, over).Word);
        await Typed(body, ContactShapeRecord.Faces);
        Assert.Equal(Verdict.Good, Slides(await Read(body), 2, true, over).Word);
        await Typed(body, ContactShapeRecord.Wheel, 20, 10);
        Assert.Equal(Verdict.Refused, Slides(await Read(body), 2, true, 0.02).Word);
    }

    [Fact]
    public async Task A_Shape_That_Nobody_Can_Trust_Gives_Its_Reason()
    {
        Vector3D[] square = [new(0, 0, 0), new(20, 0, 0), new(20, 20, 0), new(0, 20, 0)];
        var whole = Stl(square, 20, default(Vector3D));
        Assert.Null((await Read(await File(whole))).Word);
        Assert.Equal((null, MachineWords.MorePieces), await Word(await File(Stl(square, 20, default, new(100, 0, 0)))));

        // One triangle of the file is missing.
        var open = whole[..^50];
        BinaryPrimitives.WriteUInt32LittleEndian(open.AsSpan(80), 11);
        Assert.Equal((null, MachineWords.ShapeFault), await Word(await File(open)));

        var body = await Cylinder(20, 10);
        await Typed(body, ContactShapeRecord.Wheel, 20, 10);
        Assert.Equal((null, MachineWords.OldContactShape), await Word(await Cut(body, await Placed(await Cylinder(2, 100), new(1, 0, 0, 0), new(10, 0, 0)))));

        async Task<(SolidShape?, string?)> Word(Guid id) => (await Read(id)) is var real ? (real.Shape, real.Word) : default;
    }
}
