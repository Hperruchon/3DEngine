using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Fits;
using Design.Tests.Geometry;
using Design.Tests.Objects;
using Design.Tests.Queries.PlantedFaults;
using Design.Values;
using static System.FormattableString;

namespace Design.Tests.Lids;

// ADR-0620 items 3 to 7 (row B5.8, TASK-1645): the knuckles and the lid that turns, against the sizes of the hinge box (docs/design/objects.md, section 5).
// The base is a box at the origin here, so a point of the case is less (40, 18, 7.5) here. It has no pockets.
public sealed class HingeTests
{
    internal static CutForLidCommand Hinge(Guid body) => new()
    {
        CommandId = Guid.NewGuid(), BodyId = body, Kind = "hinge", OpenFace = "+z", DirectionX = 0, DirectionY = 1, DirectionZ = 0, GapFunction = FitRecord.TurnWide,
        PinDiameter = 3, PinLength = 30, KnuckleDiameter = 7, KnuckleWidth = 8, KnuckleCount = 3, LidHeight = 17.4, Wall = 2.4,
    };

    private static double Answer(string name) => ObjectFile.Read("hinge-box").GetProperty("answers").EnumerateArray()
        .Single(answer => answer.GetProperty("name").GetString() == name).GetProperty("value").GetDouble();

    // The volume of the two knuckles of the base with their holes.
    private static double Knuckles => Answer("base: volume") - Answer("base block: volume");

    private static Task<Guid> Base(PlantedObjects objects) => objects.Made(new CreateBoxCommand { SizeX = 80, SizeY = 36, SizeZ = 15 });

    private static async Task<Guid> Pin(PlantedObjects objects, double diameter = 3, double length = 30)
    {
        var pin = await objects.Made(new CreateCylinderCommand { Radius = diameter / 2, Height = length });
        return await objects.Moved(await objects.Made(new RotateCommand { BodyId = pin, Qw = 1, Qx = 0, Qy = -1, Qz = 0 }), 0, 18.5 + 3.5, 7.5);
    }

    // The functions of the sheet and its joint from 0 to 110 degrees, as the window sends them after the lid.
    private static async Task<Guid> Held(PlantedObjects objects, Guid cut, Guid lid, Guid pin, Guid? closed = null)
    {
        var round = (await objects.Solid(pin)).Polygons.First(polygon => polygon.Plane.Normal.X.IsZero).Tag;
        var rod = $"face:{round.Feature}:{round.Element}";
        string Of(Guid feature, string element) => LidTests.Face(feature, element);
        await CheckFitsTests.Fit(objects, FitRecord.Press, rod, Of(cut, "hole"));
        await CheckFitsTests.Fit(objects, FitRecord.TurnWide, rod, Of(lid, "hole"));
        await CheckFitsTests.Fit(objects, FitRecord.TurnWide, Of(lid, "knuckle2-"), Of(cut, "knuckle1+"), Of(lid, "knuckle2+"), Of(cut, "knuckle3-"));
        var rim = (await objects.Solid(closed ?? cut)).Polygons.First(polygon => polygon.Tag.Element == "+z").Tag;
        await CheckFitsTests.Fit(objects, FitRecord.Rest, Of(lid, "-z"), Of(rim.Feature, "+z"));
        return await objects.Made(new AddJointCommand
        {
            Kind = "pivot", AsPlaced = true, ParentBodyId = pin, ParentFeatureId = round.Feature, ParentElement = round.Element, ChildBodyId = lid,
            LowerCos = 1, LowerSin = 0, UpperCos = -0.3420201433256687, UpperSin = 0.9396926207859084,
        }, "jointId");
    }

    [NativeManifoldFact]
    public async Task The_Hinge_Has_The_Numbers_Of_The_Sheet_And_Each_Part_Goes_In()
    {
        using var objects = new PlantedObjects();
        var cut = await objects.Made(Hinge(await Base(objects)));
        var lid = await objects.Made(new CreateLidCommand { CutId = cut, BodyName = "lid" });
        var pin = await Pin(objects);
        var joint = await Held(objects, cut, lid, pin);

        Assert.Equal((80 * 36 * 15) + Knuckles, await LidTests.Volume(objects.Session, cut), 0.6);
        Assert.Equal(Answer("lid: volume"), await LidTests.Volume(objects.Session, lid), 0.4);

        var lines = (await CheckFitsTests.Check(objects)).Lines;
        Assert.Equal([-0.011, 0.113, 0.205, 0], lines.Select(line => Math.Round(line.TotalGap ?? double.NaN, 6)));
        Assert.All(lines, line => Assert.True((line.TooTightBy ?? line.TooWideBy) is null, $"{line}"));

        var travel = await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = joint });
        Assert.True(travel.Free, $"{travel}");

        var order = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());
        Assert.True(order.Complete, $"{order.Fault} {string.Join(',', order.Stuck.SelectMany(part => part.BodyIds))}");
        Assert.Contains(order.Steps, step => step.BodyIds.SequenceEqual([pin]) && step.Direction!.EndsWith('x'));
    }

    // Fault 2-F of the sheet: the outside ends of the two knuckles are closed over 1 mm, so the pin does not go in.
    [NativeManifoldFact]
    public async Task A_Pin_Behind_Two_Closed_Ends_Is_Refused_With_Its_Name()
    {
        using var objects = new PlantedObjects();
        var cut = await objects.Made(Hinge(await Base(objects)));
        var lid = await objects.Made(new CreateLidCommand { CutId = cut });
        var closed = await objects.Joined(cut, await objects.Block(-16, -15, 20, 24, 5.5, 9.5), await objects.Block(15, 16, 20, 24, 5.5, 9.5));
        var pin = await Pin(objects);
        await Held(objects, cut, lid, pin, closed);

        var order = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());

        Assert.False(order.Complete);
        Assert.Contains(order.Stuck, part => part.BodyIds.Contains(pin));
    }

    [NativeManifoldFact]
    public async Task A_New_Pin_Changes_The_Box_And_The_Lid_In_One_Command()
    {
        using var objects = new PlantedObjects();
        var block = await Base(objects);
        var good = Hinge(block);
        var cut = await objects.Made(good);
        var lid = await objects.Made(new CreateLidCommand { CutId = cut });
        var (before, plate) = (await LidTests.Volume(objects.Session, cut), await LidTests.Volume(objects.Session, lid));

        await objects.Made(LidTests.Set(good with { PinDiameter = 4, KnuckleDiameter = 8 }, cut), "cutId");
        Assert.True(await LidTests.Volume(objects.Session, cut) > before + 1);
        Assert.True(await LidTests.Volume(objects.Session, lid) > plate + 1);

        await objects.Made(LidTests.Set(good, cut), "cutId");
        await objects.Made(new SetBoxSizeCommand { BoxId = block, SizeX = 60, SizeY = 40, SizeZ = 20 }, "boxId");
        Assert.Equal((60 * 40 * 20) + Knuckles, await LidTests.Volume(objects.Session, cut), 0.6);
        Assert.Equal((60 * 40 * 17.4) - (55.2 * 35.2 * 15) + Answer("lid: volume") - Answer("shell: volume"), await LidTests.Volume(objects.Session, lid), 0.4);
    }

    [NativeManifoldFact]
    public async Task A_Value_With_No_Good_Hinge_Is_Refused_With_Its_Reason()
    {
        using var objects = new PlantedObjects();
        var (_, open) = await LidTests.Hollowed(objects);
        var good = Hinge(await Base(objects));
        foreach (var (command, code) in new (CutForLidCommand, string)[]
        {
            (good with { OpenFace = "z" }, DiagnosticCodes.LidInvalid),
            (good with { BodyId = open, OpenFace = "-z" }, DiagnosticCodes.LidInvalid),
            (good with { GapFunction = FitRecord.SlideWide }, DiagnosticCodes.LidInvalid),
            (good with { DirectionY = 0, DirectionZ = 1 }, DiagnosticCodes.LidInvalid),
            (good with { Catch = CutForLidCommand.Arms }, DiagnosticCodes.LidInvalid),
            (good with { WallSide = 3.2 }, DiagnosticCodes.LidInvalid),
            (good with { BumpCrest = 1 }, DiagnosticCodes.LidInvalid),
            (good with { PinDiameter = null }, DiagnosticCodes.LidInvalid),
            (good with { Wall = 0 }, DiagnosticCodes.LidInvalid),
            (good with { KnuckleCount = 1 }, DiagnosticCodes.LidInvalid),
            (good with { KnuckleCount = 4 }, DiagnosticCodes.LidInvalid),
            (good with { KnuckleCount = 101 }, DiagnosticCodes.LidInvalid),
            // The hole of the lid is 3.113, so a knuckle of 5.513 has the smallest wall of 1.2.
            (good with { KnuckleDiameter = 5.512 }, DiagnosticCodes.LidNoRoom),
            (good with { PinLength = 16 }, DiagnosticCodes.LidNoRoom),
            (good with { PinLength = 80.1 }, DiagnosticCodes.LidNoRoom),
            // The arm of a knuckle of 7 goes 8.95 down.
            (good with { LidHeight = 8.9 }, DiagnosticCodes.LidNoRoom),
            (good with { LidHeight = 2.4 }, DiagnosticCodes.LidNoRoom),
            (good with { Wall = 18 }, DiagnosticCodes.LidNoRoom),
            (good with { LidWidthExtra = -51 }, DiagnosticCodes.LidNoRoom),
            (good with { LidLengthExtra = -31.2 }, DiagnosticCodes.LidNoRoom),
            // Each table of the gaps ends at 500.
            (good with { PinDiameter = 501, KnuckleDiameter = 600 }, DiagnosticCodes.LidNoRoom),
        })
        {
            var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
            Assert.True(result.Error?.Code == code, $"{command}: {result.Error?.Code} {result.Error?.Message}");
        }

        Assert.Null((await objects.Session.Apply(good with { KnuckleDiameter = 5.514 })).Error);
    }

    [NativeManifoldFact]
    public async Task The_Hinge_Follows_An_Open()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (space, hollow) = (Guid.NewGuid(), Guid.NewGuid());
            var cut = Hinge(hollow);
            var lid = new CreateLidCommand { CommandId = Guid.NewGuid(), CutId = cut.CommandId, BodyName = "lid" };
            foreach (var command in new Command[]
            {
                new CreateBoxCommand { CommandId = space, SizeX = 80, SizeY = 36, SizeZ = 15 }, LidTests.Hollow(space) with { CommandId = hollow }, cut, lid,
                LidTests.Set(cut with { KnuckleCount = 5, PinLength = 50, LidLengthExtra = 1 }, cut.CommandId),
            })
                Assert.Null((await session.Apply(command)).Error);
            var volume = await LidTests.Volume(session, lid.CommandId);
            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            session.Close();

            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            Assert.Equal(volume, await LidTests.Volume(opened, lid.CommandId));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // A second calculation with no solid and no kernel: the area of a knuckle with true circles, and what a point is. A point near a round is left out,
    // because the kernel has 64 flat sides there. The box has each open face, each side and each way of its walls. The solids are few, because each takes long.
    [Theory]
    [InlineData(1, 400, 0)]
    [InlineData(2, 9, 1)]
    [InlineData(3, 9, 1)]
    [InlineData(4, 9, 1)]
    [InlineData(5, 9, 1)]
    [InlineData(6, 9, 1)]
    [InlineData(7, 9, 1)]
    [InlineData(8, 9, 1)]
    [InlineData(9, 9, 1)]
    [InlineData(10, 9, 1)]
    [InlineData(11, 9, 1)]
    public void The_Hinge_Agrees_With_A_Second_Calculation(int seed, int count, int solids)
    {
        var random = new Random(seed);
        double Halves(int from, int to) => random.Next(from, to) / 2.0;
        var (made, refused) = (0, 0);
        for (var i = 0; i < count; i++)
        {
            var (up, along) = (random.Next(3), random.Next(2));
            var way = Enumerable.Range(0, 3).Where(axis => axis != up).ElementAt(along);
            var side = 3 - up - way;
            var (upSign, waySign, hollowed, inside) = (random.Next(2) == 0 ? 1 : -1, random.Next(2) == 0 ? 1 : -1, random.Next(3) > 0, random.Next(2) == 0);
            var size = new double[3];
            for (var axis = 0; axis < 3; axis++)
                size[axis] = random.Next(16, 90);
            var box = new CreateBoxCommand { CommandId = Guid.NewGuid(), SizeX = size[0], SizeY = size[1], SizeZ = size[2] };
            var hollow = LidTests.Hollow(box.CommandId, inside ? "inside" : "outside", (upSign > 0 ? "+" : "-") + "xyz"[up]) with { Thickness = Halves(2, 7) };
            var cut = new CutForLidCommand
            {
                CommandId = Guid.NewGuid(), BodyId = hollowed ? hollow.CommandId : box.CommandId, Kind = "hinge", OpenFace = hollow.OpenFaces, DirectionX = way == 0 ? 2 * waySign : 0,
                DirectionY = way == 1 ? 2 * waySign : 0, DirectionZ = way == 2 ? 2 * waySign : 0, PinDiameter = Halves(3, 10), PinLength = Halves(20, 100), KnuckleDiameter = Halves(9, 20),
                KnuckleWidth = Halves(6, 16), KnuckleCount = 3 + (2 * random.Next(3)), LidHeight = Halves(16, 60), Wall = Halves(2, 7), GapFunction = random.Next(2) == 0 ? FitRecord.TurnWide : FitRecord.TurnFine,
                LidLengthExtra = random.Next(3) == 0 ? Halves(-6, 6) : null, LidWidthExtra = random.Next(4) == 0 ? Halves(-6, 3) : null,
            };
            var said = $"{string.Join(" x ", size)}, {(hollowed ? hollow.Keep : "whole")} {hollow.Thickness}, {cut}";
            var (t, d, p, r, own, n, h, w) = (hollow.Thickness, cut.PinDiameter!.Value, cut.PinLength!.Value, cut.KnuckleDiameter!.Value / 2, cut.KnuckleWidth!.Value, (int)cut.KnuckleCount!.Value, cut.LidHeight!.Value, cut.Wall!.Value);
            var out2 = hollowed && inside ? t : 0;
            var (length, across, high) = (size[way] + (2 * out2), size[side] + (2 * out2), size[up] + out2);
            var table = cut.GapFunction == FitRecord.TurnWide ? FitTable.Wide : FitTable.TurnFine;
            double Loose(string fit, double at) => FitTable.Range(fit, at) is { } range ? (range.Minimum + range.Maximum) / 2 : double.NaN;
            var (boxHole, lidHole) = (d - (FitTable.Width(8, d)!.Value / 2) + Loose(FitTable.Press, d), d - (FitTable.Width(8, d)!.Value / 2) + Loose(table, d));
            var slot = (p - ((n + 1) / 2 * own)) / ((n - 1) / 2);
            var gap = slot > 0 ? Loose(table, slot) : 0;
            var drop = r + 0.5 + (r * Math.Sqrt(2));
            var (lidLength, lidAcross) = (length + (cut.LidLengthExtra ?? 0), across + (cut.LidWidthExtra ?? 0));
            var (shape, code, message) = HingeShape.Of(cut, FeatureGraph.Of([.. new Command[] { box, hollow }.Take(hollowed ? 2 : 1).Select(command => new LogEntry(command, new BackendIdentity("None", "1")))]));
            if (r - (lidHole / 2) < 1.2 || slot <= gap || p > Math.Min(across, lidAcross) || drop >= Math.Min(high, h) || w >= h || (2 * w) >= Math.Min(lidLength, lidAcross))
            {
                Assert.True(shape is null && code == DiagnosticCodes.LidNoRoom, $"{said}: {code} {message}");
                refused++;
                continue;
            }

            Assert.True(shape is not null, $"{said}: {code} {message}");
            if (++made > solids)
                continue;
            var (solid, plate) = (shape.Box(Guid.NewGuid(), cut)!, shape.Plate(Guid.NewGuid())!);

            // The side of a knuckle: five eighths of the circle, and the four corners between its middle and the side of the part.
            var section = (r * r * Math.PI * 5 / 8) + (((((r + 0.5) + (r / Math.Sqrt(2))) * drop) + ((r + 0.5) * r / Math.Sqrt(2))) / 2);
            var room = hollowed ? (length - (2 * t)) * (across - (2 * t)) * (high - t) : 0;
            var volume = (length * across * high) - room + ((n + 1) / 2 * own * (section - (boxHole * boxHole * Math.PI / 4)));
            var lidVolume = (lidLength * lidAcross * h) - ((lidLength - (2 * w)) * (lidAcross - (2 * w)) * (h - w)) + ((n - 1) / 2 * (slot - gap) * (section - (lidHole * lidHole * Math.PI / 4)));
            double Facets(double width) => 0.0017 * r * r * Math.PI * width;
            Assert.True(Math.Abs(volume - solid.Volume().ToDouble()) < Facets(p), $"{said}: {solid.Volume().ToDouble()}, and not {volume}");
            Assert.True(Math.Abs(lidVolume - plate.Volume().ToDouble()) < Facets(p), $"{said}: {plate.Volume().ToDouble()}, and not {lidVolume}");

            // From the side of the hinge, from the middle of the pin and from the rim.
            var middle = size[up] / 2;
            for (var j = 0; j < 40; j++)
            {
                var near = j % 2 == 0;
                var (u, v, z) = near ? ((random.NextDouble() * ((2 * r) + 3)) - 1, (random.NextDouble() - 0.5) * (p + 2), (random.NextDouble() - 0.5) * 2.2 * drop)
                    : ((random.NextDouble() * -(length + 6)) + 1, (random.NextDouble() - 0.5) * (across + 4), (random.NextDouble() * (high + h + 4)) - high - 2);
                var point = new double[3];
                (point[way], point[side], point[up]) = (waySign * (u + (length / 2)), v, upSign * (z + middle));
                var far = Math.Sqrt(((u - r - 0.5) * (u - r - 0.5)) + (z * z));
                if (new[] { r, boxHole / 2, lidHole / 2 }.Any(round => Math.Abs(far - round) < 0.01))
                    continue;
                // Past the middle of the pin, the arm is between the circle and the line at 45 degrees.
                bool Arm(double down) => far < r || (u > 0 && down > 0 && u < drop - down && (u <= r + 0.5 || (u - r - 0.5) < down));
                var place = v + (p / 2);
                bool In(bool odd, double less)
                {
                    var start = 0.0;
                    for (var k = 1; k <= n; k++)
                    {
                        var next = start + (k % 2 == 1 ? own : slot);
                        if ((k % 2 == 1) == odd && place > start + less && place < next - less)
                            return true;
                        start = next;
                    }

                    return false;
                }

                var inBlock = u < 0 && u > -length && Math.Abs(v) < across / 2 && z < 0 && z > -high
                    && !(hollowed && u < -t && u > t - length && Math.Abs(v) < (across / 2) - t && z > t - high);
                var inShell = u < 0 && u > -lidLength && Math.Abs(v) < lidAcross / 2 && z > 0 && z < h && !(u < -w && u > w - lidLength && Math.Abs(v) < (lidAcross / 2) - w && z < h - w);
                Assert.True((inBlock || (In(true, 0) && Arm(-z) && far > boxHole / 2)) == Inside(solid, point), Invariant($"{said}: the box at {u}, {v}, {z}"));
                Assert.True((inShell || (In(false, gap / 2) && Arm(z) && far > lidHole / 2)) == Inside(plate, point), Invariant($"{said}: the lid at {u}, {v}, {z}"));
            }
        }

        Assert.InRange(made, count / 10, count);
        Assert.InRange(refused, count / 10, count);
    }

    // A line up from the point goes out of a solid as often as it goes in, less one time when it starts inside. The sides that the line cannot cross count for nothing.
    private static bool Inside(KernelSolid solid, double[] point)
    {
        var inside = false;
        foreach (var polygon in solid.Polygons.Where(polygon => !polygon.Plane.Normal.Z.IsZero))
        {
            var corners = polygon.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
            var normal = polygon.Plane.Normal.ToDoubles();
            var height = corners[0].Z - (((normal.X * (point[0] - corners[0].X)) + (normal.Y * (point[1] - corners[0].Y))) / normal.Z);
            for (var i = 0; i < corners.Count && height > point[2]; i++)
            {
                var (a, b) = (corners[i], corners[(i + 1) % corners.Count]);
                if (a.Y > point[1] != b.Y > point[1] && point[0] < a.X + ((point[1] - a.Y) / (b.Y - a.Y) * (b.X - a.X)))
                    inside = !inside;
            }
        }

        return inside;
    }

    // The two holes of each usual pin keep their function for the smallest and the largest pin of the class h8.
    [Fact]
    public void Each_Pin_Of_A_Shop_Has_Its_Two_Holes()
    {
        foreach (var pin in new[] { 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10 })
        {
            foreach (var (function, fit) in new[] { (FitRecord.Press, FitTable.Press), (FitRecord.TurnWide, FitTable.Wide), (FitRecord.TurnFine, FitTable.TurnFine) })
            {
                var hole = HingeShape.Hole(pin, function);
                Assert.True(hole is not null, $"{pin}, {function}");
                var range = FitTable.Range(fit, hole.Value)!;
                Assert.InRange(hole.Value - pin, range.Minimum, range.Maximum);
                Assert.InRange(hole.Value - pin + FitTable.Width(8, pin)!.Value, range.Minimum, range.Maximum);
            }
        }

        // The hole of this pin is in the next row of the table, and there the smallest pin is out of the range.
        Assert.Null(HingeShape.Hole(3.01, FitRecord.Press));
        Assert.Equal((2.989, 3.113), (HingeShape.Hole(3, FitRecord.Press), HingeShape.Hole(3, FitRecord.TurnWide)));
    }
}
