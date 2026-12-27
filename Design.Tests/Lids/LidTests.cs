using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Objects;
using Design.Tests.Queries.PlantedFaults;
using Design.Values;
using static System.FormattableString;

namespace Design.Tests.Lids;

// ADR-0616 (row B5.2, TASK-1225): the lid that the box gives, against the sizes of box 1 of the test objects (Design.Tests/Objects/Cases/box-1.json).
// The space of box 1 is a box at the origin here, so a point of the case is less (53.2, 33.2, 17.4) here.
public sealed class LidTests
{
    private const double Near = 0.01;
    private const string Wide = FitRecord.SlideWide;

    internal static CutForLidCommand Cut(Guid body) => new()
    {
        CommandId = Guid.NewGuid(), BodyId = body, Kind = "slide", OpenFace = "+z", DirectionX = 1, DirectionY = 0, DirectionZ = 0,
        WallSide = 3.2, GrooveDepth = 1.6, GrooveHeight = 2.52, LidThickness = 2.4, LipThickness = 2.4, GapFunction = Wide,
    };

    internal static SetLidCommand Set(CutForLidCommand cut, Guid id) => new()
    {
        CommandId = Guid.NewGuid(), CutId = id, Kind = cut.Kind, OpenFace = cut.OpenFace, DirectionX = cut.DirectionX, DirectionY = cut.DirectionY, DirectionZ = cut.DirectionZ,
        WallSide = cut.WallSide, GrooveDepth = cut.GrooveDepth, GrooveHeight = cut.GrooveHeight, LidThickness = cut.LidThickness, LipThickness = cut.LipThickness, LipRise = cut.LipRise,
        GapFunction = cut.GapFunction, LidLengthExtra = cut.LidLengthExtra, LidWidthExtra = cut.LidWidthExtra,
        Catch = cut.Catch, ArmLength = cut.ArmLength, ArmWidth = cut.ArmWidth, SlitWidth = cut.SlitWidth, HookLength = cut.HookLength,
        NotchLength = cut.NotchLength, NotchDepth = cut.NotchDepth, BumpHeight = cut.BumpHeight, BumpCrest = cut.BumpCrest,
        PinDiameter = cut.PinDiameter, PinLength = cut.PinLength, KnuckleDiameter = cut.KnuckleDiameter, KnuckleWidth = cut.KnuckleWidth, KnuckleCount = cut.KnuckleCount,
        LidHeight = cut.LidHeight, Wall = cut.Wall, RimDepth = cut.RimDepth, RimThickness = cut.RimThickness, Gap = cut.Gap,
    };

    internal static HollowBodyCommand Hollow(Guid box, string keep = "inside", string open = "+z") => new() { CommandId = Guid.NewGuid(), BodyId = box, Thickness = 2.4, OpenFaces = open, Keep = keep };

    internal static async Task<(Guid Space, Guid Hollow)> Hollowed(PlantedObjects objects, double length = 100)
    {
        var space = await objects.Made(new CreateBoxCommand { SizeX = length, SizeY = 60, SizeZ = 30 });
        return (space, await objects.Made(Hollow(space)));
    }

    private static async Task<(Guid Space, Guid Cut, Guid Lid)> Made(PlantedObjects objects, double length = 100)
    {
        var (space, hollow) = await Hollowed(objects, length);
        var cut = await objects.Made(Cut(hollow));
        return (space, cut, await objects.Made(new CreateLidCommand { CutId = cut, BodyName = "lid" }));
    }

    // The volume of the owned kernel, which the triangles of the backend must also have.
    internal static async Task<double> Volume(DocumentSession session, Guid body)
    {
        var exact = (await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!)).Volume().ToDouble();
        var mesh = await session.Query<Tessellation>(new GetTessellationQuery { BodyId = body });
        Assert.Equal(exact, ManifoldTessellationTests.SignedVolume(mesh.Result!), 1e-3);
        return exact;
    }

    internal static double Answer(string name) => ObjectFile.Read("box-1").GetProperty("answers").EnumerateArray()
        .Single(answer => answer.GetProperty("name").GetString() == name).GetProperty("value").GetDouble();

    internal static string Face(Guid feature, string element) => $"face:{feature}:{element}";

    // The two functions of the sheet and its slide, as the window sends them after the lid (docs/design/registry.md).
    private static async Task<Guid> Held(PlantedObjects objects, Guid cut, Guid lid, double way = 104.8)
    {
        await objects.Made(new AddFitCommand { Function = Wide, Faces = $"{Face(lid, "-y")},{Face(cut, "groove-y")},{Face(lid, "+y")},{Face(cut, "groove+y")}" }, "fitId");
        await objects.Made(new AddFitCommand { Function = Wide, Faces = $"{Face(lid, "+z")},{Face(cut, "groove+z")},{Face(lid, "-z")},{Face(cut, "groove-z")}" }, "fitId");
        await objects.Made(new AddFitCommand { Function = FitRecord.Rest, Faces = $"{Face(lid, "-x")},{Face(cut, "groove-x")}" }, "fitId");
        return await Slide(objects, cut, lid, lid, way);
    }

    // The end of the lid on the end of the groove. The two connectors name a face, so the lid stays closed when the box gets longer.
    private static Task<Guid> Slide(PlantedObjects objects, Guid cut, Guid lid, Guid face, double way) => objects.Made(new AddJointCommand
    {
        Kind = "slider", ParentBodyId = cut, ParentFeatureId = cut, ParentElement = "groove-x", ChildBodyId = lid, ChildFeatureId = face, ChildElement = "-x",
        Distance = 0, LowerDistance = 0, UpperDistance = way,
    }, "jointId");

    // The gaps come from the check of the functions, which measures the solids. 100 to 140 mm is one SetBoxSize: the lid is as long as its box, and the gap stays.
    [NativeManifoldFact]
    public async Task The_Lid_Has_The_Volumes_Of_Box_1_And_Follows_A_Longer_Space()
    {
        using var objects = new PlantedObjects();
        var (space, cut, lid) = await Made(objects);
        var joint = await Held(objects, cut, lid);

        Assert.Equal(Answer("box with no bumps: volume"), await Volume(objects.Session, cut), Near);
        Assert.Equal(Answer("plate: volume"), await Volume(objects.Session, lid), Near);
        await Gaps();
        Assert.True((await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = joint })).Free);

        await objects.Made(new SetBoxSizeCommand { BoxId = space, SizeX = 140, SizeY = 60, SizeZ = 30 }, "boxId");

        Assert.Equal(144.8 * 62.87 * 2.4, await Volume(objects.Session, lid), Near);
        Assert.Equal((146.4 * 66.4 * 37.32) - (140 * 60 * 30) - (144.8 * 63.2 * 2.52) - (143.2 * 60 * 2.4), await Volume(objects.Session, cut), Near);
        await Gaps();
        Assert.True((await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = joint })).Free);

        async Task Gaps()
        {
            var lines = (await objects.Asked<FitsCheckInfo>(new CheckFitsQuery())).Lines;
            Assert.All(lines, line => Assert.Equal("good", line.Verdict));
            foreach (var (gap, line) in new[] { 0.33, 0.12, 0 }.Zip(lines, (gap, line) => (gap, line)))
                Assert.Equal(gap, line.TotalGap!.Value, 1e-9);
            Assert.Equal(3, lines.Count);
        }
    }

    // Fault 1-E of the sheet on a lid that the box gives: a rib under the lid meets the front wall after 103.2 - 52.0 mm. The length of the travel does not change the place.
    [NativeManifoldTheory]
    [InlineData(104.8)]
    [InlineData(110)]
    public async Task A_Lid_That_Stops_At_Half_Is_Refused_With_The_Place(double way)
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var joined = await objects.Joined(lid, await objects.Block(50.8 - 53.2, 52 - 53.2, 13.2 - 33.2, 53.2 - 33.2, 29.4 - 17.4, 32.6 - 17.4));

        var travel = await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = await Slide(objects, cut, joined, lid, way) });

        Assert.False(travel.Free);
        Assert.InRange(travel.Contact!.Distance, 51.2 - 1e-9, 51.201);
        Assert.Equal((joined, cut), (travel.MovingBodyId, travel.FixedBodyId));
    }

    // ADR-0616 item 7: a layer of 0.005 mm that starts less than one sample before the stop is a contact that goes along, and not the stop.
    [NativeManifoldTheory]
    [InlineData(10.5, 11.9)]
    [InlineData(10.2, 10.8)]
    public async Task A_Thin_Layer_Just_Before_The_Stop_Is_Not_The_Stop(double layer, double stop)
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Block(0, 60, -10, 10, 0, 4);
        var foot = await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 40, SizeZ = 40 });
        var ground = await objects.Joined(await objects.Moved(foot, -5, 0, 0), await objects.Block(-10, 250, -20, 20, -30, -20),
            await objects.Block(60 + layer, 62.5 + layer, -5, 5, -20, 0.005), await objects.Block(60 + stop, 80 + stop, 5, 7, -20, 2));
        var joint = await objects.Made(new AddJointCommand
        {
            Kind = "slider", ParentBodyId = ground, ParentFeatureId = foot, ParentElement = "+x", ChildBodyId = plate, AsPlaced = true, LowerDistance = 0, UpperDistance = 40,
        }, "jointId");

        var travel = await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = joint });

        Assert.False(travel.Free);
        Assert.InRange(travel.Contact!.Distance, stop, stop + 0.05);
    }

    // The cut reads the hollow, also when the box moved between the two, so the hollow does not leave.
    [NativeManifoldFact]
    public async Task The_Hollow_Of_A_Lid_Does_Not_Leave()
    {
        using var objects = new PlantedObjects();
        var (_, hollow) = await Hollowed(objects);
        await objects.Made(Cut(await objects.Moved(hollow, 5, 0, 0)));

        var result = await objects.Session.Apply(new RemoveFeatureCommand { CommandId = Guid.NewGuid(), FeatureId = hollow });

        Assert.Equal(DiagnosticCodes.FeatureNotRemovable, result.Error?.Code);
    }

    // Each value of SetLid moves its own part of the shape: 1.2 mm more of lid, of groove and of lip make the outside 2.4 mm higher, and the space stays.
    [NativeManifoldFact]
    public async Task A_New_Value_Changes_The_Box_And_The_Lid_In_One_Command()
    {
        using var objects = new PlantedObjects();
        var (_, id, lid) = await Made(objects);
        var joint = await Held(objects, id, lid);
        var thick = Cut(id) with { GrooveHeight = 3.72, LidThickness = 3.6, LipThickness = 3.6, LidLengthExtra = -2, LidWidthExtra = 0.05 };

        await objects.Made(Set(thick, id), "cutId");

        Assert.Equal((106.4 * 66.4 * 39.72) - (100 * 60 * 30) - (104.8 * 63.2 * 3.72) - (103.2 * 60 * 3.6), await Volume(objects.Session, id), Near);
        Assert.Equal(102.8 * 62.92 * 3.6, await Volume(objects.Session, lid), Near);
        var fits = (await objects.Asked<FitsCheckInfo>(new CheckFitsQuery())).Lines;
        Assert.Equal(new[] { 0.28, 0.12, 0 }, fits.Select(line => Math.Round(line.TotalGap!.Value, 9)));
        var feature = (await objects.Asked<FeaturesInfo>(new GetFeaturesQuery())).Features.Single(item => item.FeatureId == id);
        Assert.Equal((3.6, -2.0, "slide"), (feature.Values!["lidThickness"], feature.Values["lidLengthExtra"], feature.Choices!["kind"]));

        // Another way of the lid takes out the front of the groove, which the functions and the joint do not all keep.
        var turned = await objects.Session.Apply(Set(thick with { DirectionX = -1 }, id));
        Assert.Equal(DiagnosticCodes.FeatureNotRemovable, turned.Error?.Code);
        Assert.True((await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = joint })).Free);

        // An undo gives the first sizes to the two bodies.
        Assert.Null((await objects.Session.Apply(new UndoCommand { CommandId = Guid.NewGuid() })).Error);
        Assert.Equal(Answer("plate: volume"), await Volume(objects.Session, lid), Near);
        Assert.Equal(Answer("box with no bumps: volume"), await Volume(objects.Session, id), Near);
    }

    [NativeManifoldFact]
    public async Task A_Value_With_No_Good_Lid_Is_Refused_With_Its_Reason()
    {
        using var objects = new PlantedObjects();
        var (space, body) = await Hollowed(objects);
        var good = Cut(body);
        foreach (var (command, code) in new (Command, string)[]
        {
            (good with { Kind = "hinge" }, DiagnosticCodes.LidInvalid),
            (good with { Kind = "clip" }, DiagnosticCodes.LidInvalid),
            (good with { PinDiameter = 3 }, DiagnosticCodes.LidInvalid),
            (good with { OpenFace = "-z" }, DiagnosticCodes.LidInvalid),
            (good with { GapFunction = "rest" }, DiagnosticCodes.LidInvalid),
            (good with { DirectionX = 0, DirectionZ = 1 }, DiagnosticCodes.LidInvalid),
            (good with { DirectionY = 1 }, DiagnosticCodes.LidInvalid),
            (good with { DirectionX = 0 }, DiagnosticCodes.LidInvalid),
            (good with { WallSide = 0 }, DiagnosticCodes.LidInvalid),
            (good with { LipRise = 0 }, DiagnosticCodes.LidInvalid),
            (good with { LipRise = 1.6 }, DiagnosticCodes.LidNoRoom),
            (good with { Kind = "rim", LipRise = 1.7 }, DiagnosticCodes.LidInvalid),
            (good with { LipThickness = -1 }, DiagnosticCodes.LidInvalid),
            (good with { GrooveDepth = 3.2 }, DiagnosticCodes.LidNoRoom),
            (good with { LidThickness = 2.52 }, DiagnosticCodes.LidNoRoom),
            (good with { LidWidthExtra = 0.33 }, DiagnosticCodes.LidNoRoom),
            (good with { LidWidthExtra = -3 }, DiagnosticCodes.LidNoRoom),
            (good with { LidLengthExtra = -104.8 }, DiagnosticCodes.LidNoRoom),
            (good with { BodyId = Guid.NewGuid() }, DiagnosticCodes.GeomBodyNotFound),
            (good with { BodyId = await objects.Made(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }) }, DiagnosticCodes.LidInvalid),
            (good with { BodyId = await objects.Made(Hollow(await objects.Made(new CreateBoxCommand { SizeX = 9, SizeY = 9, SizeZ = 9 }), open: "+z|+x")) }, DiagnosticCodes.LidInvalid),
            (new CreateLidCommand { CutId = body }, DiagnosticCodes.LidNotFound),
            (Set(good, body), DiagnosticCodes.LidNotFound),
        })
        {
            var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
            Assert.True(result.Error?.Code == code, $"{command}: {result.Error?.Code} {result.Error?.Message}");
        }

        // A space that is too wide for the table of the gaps has no lid, and a size that breaks the lid later keeps the last good shapes with a fault.
        var cut = await objects.Made(good);
        var lid = await objects.Made(new CreateLidCommand { CutId = cut });
        await objects.Made(new SetBoxSizeCommand { BoxId = space, SizeX = 100, SizeY = 600, SizeZ = 30 }, "boxId");
        var faults = await objects.Session.Read((document, _) => document.Bodies.Where(item => item.Handle.Id == cut || item.Handle.Id == lid).Select(item => item.Fault?.Code).ToList());
        Assert.Equal(new[] { DiagnosticCodes.FeatureSizeRebuildFailed, DiagnosticCodes.FeatureSizeRebuildFailed }, faults);

        // A box that moved after its cut has no place for a lid.
        await objects.Made(new SetBoxSizeCommand { BoxId = space, SizeX = 100, SizeY = 60, SizeZ = 30 }, "boxId");
        await objects.Moved(cut, 1, 0, 0);
        Assert.Equal(DiagnosticCodes.LidNotFound, (await objects.Session.Apply(new CreateLidCommand { CommandId = Guid.NewGuid(), CutId = cut })).Error?.Code);
    }

    // The commands of a lid come back from a file with the same bodies.
    [NativeManifoldFact]
    public async Task The_Lid_Follows_An_Open()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (space, hollow) = (Guid.NewGuid(), Guid.NewGuid());
            var cut = Cut(hollow) with { LidLengthExtra = 0.5 };
            var lid = new CreateLidCommand { CommandId = Guid.NewGuid(), CutId = cut.CommandId, BodyName = "lid" };
            foreach (var command in new Command[]
            {
                new CreateBoxCommand { CommandId = space, SizeX = 100, SizeY = 60, SizeZ = 30 }, Hollow(space) with { CommandId = hollow }, cut, lid,
                Set(cut with { GrooveDepth = 2, WallSide = 4 }, cut.CommandId), new SetBoxSizeCommand { CommandId = Guid.NewGuid(), BoxId = space, SizeX = 80, SizeY = 60, SizeZ = 30 },
            })
                Assert.Null((await session.Apply(command)).Error);
            var volume = await Volume(session, lid.CommandId);
            Assert.Equal((80 + 4 + 2 + 0.5) * (64 - 0.33) * 2.4, volume, Near);
            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            session.Close();

            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            Assert.Equal(volume, await Volume(opened, lid.CommandId));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // A second calculation with no solid and no kernel: the volume of each layer of the box, and what a point of a layer is. The box is moved and turned by the
    // choice of its open face and of the way of its lid, so each axis and each sign has its turn.
    [Theory]
    [InlineData(1, 60)]
    [InlineData(2, 60)]
    [InlineData(3, 60)]
    public void The_Box_And_The_Lid_Agree_With_A_Second_Calculation(int seed, int count)
    {
        var random = new Random(seed);
        double Halves(int from, int to) => random.Next(from, to) / 2.0;
        var (made, refused) = (0, 0);
        for (var i = 0; i < count; i++)
        {
            var (up, along) = (random.Next(3), random.Next(2));
            var way = Enumerable.Range(0, 3).Where(axis => axis != up).ElementAt(along);
            var side = 3 - up - way;
            var (upSign, waySign, inside) = (random.Next(2) == 0 ? 1 : -1, random.Next(2) == 0 ? 1 : -1, random.Next(2) == 0);
            var size = new double[3];
            for (var axis = 0; axis < 3; axis++)
                size[axis] = random.Next(8, 90);
            var box = new CreateBoxCommand { CommandId = Guid.NewGuid(), SizeX = size[0], SizeY = size[1], SizeZ = size[2] };
            var hollow = Hollow(box.CommandId, inside ? "inside" : "outside", (upSign > 0 ? "+" : "-") + "xyz"[up]) with { Thickness = Halves(1, 7) };
            var cut = new CutForLidCommand
            {
                CommandId = Guid.NewGuid(), BodyId = hollow.CommandId, Kind = "slide", OpenFace = hollow.OpenFaces, DirectionX = way == 0 ? 2 * waySign : 0, DirectionY = way == 1 ? 2 * waySign : 0,
                DirectionZ = way == 2 ? 2 * waySign : 0, WallSide = Halves(2, 10), GrooveDepth = Halves(1, 8), GrooveHeight = Halves(2, 10), LidThickness = Halves(1, 8), LipThickness = Halves(1, 8),
                GapFunction = random.Next(2) == 0 ? Wide : FitRecord.SlideFine, LidLengthExtra = random.Next(3) == 0 ? Halves(-6, 6) : null, LidWidthExtra = random.Next(4) == 0 ? Halves(-6, 3) : null,
            };
            var said = $"{string.Join(" x ", size)}, {hollow.Keep} {hollow.Thickness}, {cut}";
            var (t, w, d, g, p, l) = (hollow.Thickness, cut.WallSide!.Value, cut.GrooveDepth!.Value, cut.GrooveHeight!.Value, cut.LidThickness!.Value, cut.LipThickness!.Value);
            var (length, across, high) = (size[way] - (inside ? 0 : 2 * t), size[side] - (inside ? 0 : 2 * t), size[up] - (inside ? 0 : t));
            var range = FitTable.Range(cut.GapFunction == Wide ? "H11/c11" : "H7/g6", across + (2 * d));
            var (shape, code, message) = LidShape.Of(cut, FeatureGraph.Of(new List<LogEntry> { new(box, new BackendIdentity("None", "1")), new(hollow, new BackendIdentity("None", "1")) }));
            Assert.NotNull(range);
            var (plateLength, plateWidth) = (length + w + d + (cut.LidLengthExtra ?? 0), across + (2 * d) - ((range.Minimum + range.Maximum) / 2) + (cut.LidWidthExtra ?? 0));
            if (d >= w || p >= g || plateWidth >= across + (2 * d) || plateWidth <= across || plateLength <= 0)
            {
                Assert.True(shape is null && code == DiagnosticCodes.LidNoRoom, $"{said}: {code} {message}");
                refused++;
                continue;
            }

            Assert.True(shape is not null, $"{said}: {code} {message}");
            var (solid, plate) = (shape.Box(Guid.NewGuid(), cut)!, shape.Plate(Guid.NewGuid())!);
            var volume = ((length + (2 * w)) * (across + (2 * w)) * (t + high + g + l)) - (length * across * high) - ((length + w + d) * (across + (2 * d)) * g) - ((length + w) * across * l);
            Assert.True(Math.Abs(volume - solid.Volume().ToDouble()) < 1e-6, $"{said}: {solid.Volume().ToDouble()}, and not {volume}");
            Assert.True(Math.Abs((plateLength * plateWidth * p) - plate.Volume().ToDouble()) < 1e-6, said);

            // The height goes from the floor of the space, and the length from its back wall.
            var floor = (-size[up] / 2) + (inside ? 0 : t);
            for (var j = 0; j < 20; j++)
            {
                var (u, v, h) = ((random.NextDouble() * (length + (2 * w) + 4)) - w - 2, (random.NextDouble() * (across + (2 * w) + 4)) - (across / 2) - w - 2, (random.NextDouble() * (t + high + g + l + 4)) - t - 2);
                var point = new double[3];
                (point[way], point[side], point[up]) = (waySign * (u - (length / 2)), v, upSign * (h + floor));
                var wide = Math.Abs(v);
                var inBox = u > -w && u < length + w && wide < (across / 2) + w && h > -t && h < high + g + l;
                var empty = h < 0 ? false : h < high ? u > 0 && u < length && wide < across / 2 : h < high + g ? u > -d && wide < (across / 2) + d : u > 0 && wide < across / 2;
                Assert.True((inBox && !empty) == Inside(solid, point), Invariant($"{said}: the box at {u}, {v}, {h}"));
                Assert.True((u > -d && u < plateLength - d && wide < plateWidth / 2 && h > high && h < high + p) == Inside(plate, point), Invariant($"{said}: the lid at {u}, {v}, {h}"));
            }

            made++;
        }

        Assert.InRange(made, count / 10, count);
        Assert.InRange(refused, count / 10, count);
    }

    // A line up from the point goes out of a solid as often as it goes in, less one time when it starts inside.
    private static bool Inside(KernelSolid solid, double[] point)
    {
        var inside = false;
        foreach (var polygon in solid.Polygons)
        {
            var corners = polygon.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
            if (corners.Any(corner => corner.Z != corners[0].Z) || corners[0].Z < point[2])
                continue;
            for (var i = 0; i < corners.Count; i++)
            {
                var (a, b) = (corners[i], corners[(i + 1) % corners.Count]);
                if (a.Y > point[1] != b.Y > point[1] && point[0] < a.X + ((point[1] - a.Y) / (b.Y - a.Y) * (b.X - a.X)))
                    inside = !inside;
            }
        }

        return inside;
    }
}
