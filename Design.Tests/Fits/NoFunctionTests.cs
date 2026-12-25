using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using Design.Values;
using static Design.Tests.Fits.CheckFitsTests;
using static Design.Tests.Fits.RoundFitsTests;

namespace Design.Tests.Fits;

// ADR-0303 (row B1.4, TASK-0664): the bodies with no function that overlap, touch or are near. ADR-0303 names this file in enforced-by. The
// expected answers of FIT-65 and FIT-104 are in Design.Tests/Fits/Cases, written before the code.
public sealed class NoFunctionTests
{
    private static async Task<FitLine> Only(PlantedObjects objects) => Assert.Single((await Check(objects)).Lines);

    private static async Task Join(PlantedObjects objects, Guid a, Guid b, double x)
    {
        var face = (await Face(objects, a, 'x', 1, x)).Split(':');
        await objects.Made(new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = a, ParentFeatureId = Guid.Parse(face[1]), ParentElement = face[2], ChildBodyId = b, AsPlaced = true }, "jointId");
    }

    // The action "Poser": the function "rest" for each contact that can take it.
    private static async Task RestAll(PlantedObjects objects)
    {
        foreach (var contact in (await Check(objects)).Lines.Single(line => line.Contacts is not null).Contacts!.Where(contact => contact.Faces is not null))
            await Fit(objects, FitRecord.Rest, contact.Faces!);
    }

    [NativeManifoldFact]
    public async Task Two_Near_Parts_Above_250_Have_The_Answer_Of_Their_Case()
    {
        using var objects = new PlantedObjects();
        var a = await objects.Block(0, 257, 0, 20, 0, 20);
        var b = await objects.Block(0, 257, 20.9, 40.9, 0, 20);

        var line = await Only(objects);

        Agrees(Case("table.json", "FIT-104"), line);
        Assert.Equal((FitReason.NoFunction, 0.9, a, b), (line.Reason, Math.Round(line.NearestDistance!.Value, 9), line.BodyIdA, line.BodyIdB));
    }

    // Section 2.4 of faits-a-confirmer.md, and FIT-105 above 500 mm.
    [Theory]
    [InlineData(104.8, 0.62)]
    [InlineData(250, 0.86)]
    [InlineData(250.001, 0.94)]
    [InlineData(280, 0.94)]
    [InlineData(315, 0.97)]
    [InlineData(355, 1.08)]
    [InlineData(400, 1.12)]
    [InlineData(450, 1.24)]
    [InlineData(500, 1.28)]
    [InlineData(501, 1.28)]
    [InlineData(5000, 1.28)]
    public void The_Distance_Comes_From_The_Table(double size, double distance) => Assert.Equal(distance, FitTable.NearDistance(size));

    // The size is the largest side of the smaller body: 0.62 for a bar of 105 beside a plate of 400. A distance on the limit is near.
    [NativeManifoldTheory]
    [InlineData(0.62, true)]
    [InlineData(0.621, false)]
    public async Task The_Smaller_Body_Gives_The_Size(double gap, bool near)
    {
        using var objects = new PlantedObjects();
        await objects.Block(0, 400, 0, 400, -10, 0);
        await objects.Block(0, 105, 0, 5, gap, gap + 5);

        var lines = (await Check(objects)).Lines;

        Assert.Equal(near ? [0.62] : [], lines.Select(line => line.NearDistance!.Value));
    }

    // The box of a corner piece holds the block, and the two bodies are 2 mm apart: the distance of the bodies decides, and not the boxes.
    [NativeManifoldFact]
    public async Task Two_Bodies_Whose_Boxes_Meet_Can_Be_Far()
    {
        using var objects = new PlantedObjects();
        await objects.Profile(10, (0, 0), (20, 0), (20, 5), (5, 5), (5, 20), (0, 20));
        await objects.Block(7, 17, 7, 17, 0, 10);

        var info = await Check(objects);

        Assert.Equal((0, 2), (info.Lines.Count, info.BodiesRead));
    }

    // FIT-65: the lid of 63.20 touches the two walls of its groove. One action gives "rest" to the two contacts.
    [NativeManifoldFact]
    public async Task A_Contact_With_No_Function_Is_Not_Verified_And_Takes_Rest()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Box1();
        var lid = await objects.Moved(await objects.Lid1(63.2), 1, 0, 0.06);

        var line = await Only(objects);

        Agrees(Case("lids.json", "FIT-65"), line);
        Assert.Equal([$"{await Face(objects, box, 'y', 1, 1.6)},{await Face(objects, lid, 'y', -1, 1.6)}", $"{await Face(objects, box, 'y', -1, 64.8)},{await Face(objects, lid, 'y', 1, 64.8)}"], line.Contacts!.Select(contact => contact.Faces));
        await RestAll(objects);
        var info = await Check(objects);
        Assert.Equal((2, "good"), (info.Lines.Count, info.Verdict));
    }

    // A joint, a group and an intended contact say that two bodies hold together, and not that the contact is right.
    [NativeManifoldTheory]
    [InlineData("nothing")]
    [InlineData("joint")]
    [InlineData("group")]
    [InlineData("intended")]
    public async Task A_Contact_Is_Not_Verified_Also_In_A_Joint_Or_A_Group(string how)
    {
        using var objects = new PlantedObjects();
        var (a, b) = (await objects.Block(0, 10, 0, 10, 0, 10), await objects.Block(10, 20, 0, 10, 0, 10));
        if (how == "joint")
            await Join(objects, a, b, 10);
        else if (how == "group")
            await objects.Made(new AddGroupCommand { GroupName = "Pair", MemberIds = $"{a},{b}" }, "groupId");
        else if (how == "intended")
            await objects.Made(new AddIntendedContactCommand { BodyIdA = a, BodyIdB = b }, "contactId");

        var info = await Check(objects);
        var gaps = (await objects.Asked<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = await objects.Limit(0.07) })).Gaps!;

        Assert.Equal(("not-verified", FitReason.Contact), (info.Verdict, Assert.Single(info.Lines).Reason));
        Assert.Equal((LimitCheck.Undecided, 0.0), (gaps.Outcome, Assert.Single(gaps.Items).Value));
        await RestAll(objects);
        Assert.Equal("good", (await Check(objects)).Verdict);
    }

    // The sides of the lid have a good function, and its low face rests on the floor of the groove with no function.
    [NativeManifoldFact]
    public async Task A_Contact_Beside_A_Good_Function_Is_Seen()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Box1();
        var lid = await objects.Moved(await objects.Lid1(62.87), 1, 0, 0);
        await Fit(objects, FitRecord.SlideWide, await Face(objects, lid, 'y', -1, 1.765), await Face(objects, box, 'y', 1, 1.6), await Face(objects, lid, 'y', 1, 64.635), await Face(objects, box, 'y', -1, 64.8));

        var info = await Check(objects);

        Assert.Equal([("good", null), ("not-verified", FitReason.Contact)], info.Lines.Select(line => (line.Verdict, line.Reason)));
        Assert.Equal("not-verified", info.Verdict);
        Assert.Equal(new[] { await Face(objects, box, 'z', 1, 32.4), await Face(objects, lid, 'z', -1, 32.4) }.Order(), Assert.Single(info.Lines[1].Contacts!).Faces!.Split(',').Order());
        await RestAll(objects);
        Assert.Equal("good", (await Check(objects)).Verdict);
    }

    // An overlap with no function. Only a declared one is not a fault. A pin of the diameter of its hole, turned by a half of a facet, overlaps
    // in the drawing only. A pin in a plate with no hole overlaps by more than its facets.
    [NativeManifoldTheory]
    [InlineData("nothing", "refused", FitReason.Overlap, 100.0)]
    [InlineData("joint", "refused", FitReason.Overlap, 100.0)]
    [InlineData("intended", "not-verified", FitReason.DeclaredOverlap, 100.0)]
    [InlineData("thin", "refused", FitReason.Overlap, 0.5)]
    [InlineData("inside", "refused", FitReason.Overlap, 8.0)]
    [InlineData("pin", "refused", FitReason.Overlap, 282.289)]
    [InlineData("facets", "not-verified", FitReason.RoundFaceNear, null)]
    public async Task An_Overlap_With_No_Function_Is_Refused(string what, string verdict, string reason, double? volume)
    {
        using var objects = new PlantedObjects();
        var a = await objects.Block(0, 10, 0, 10, 0, 10);
        Guid b;
        if (what == "facets")
        {
            await objects.Cut(a, await objects.Bar(6, 5, 5, -1, 11));
            b = await objects.Made(new CreateCylinderCommand { Radius = 3, Height = 14 });
            b = await objects.Made(new RotateCommand { BodyId = b, Qw = Math.Cos(Math.PI / 128), Qx = 0, Qy = 0, Qz = Math.Sin(Math.PI / 128) });
            await objects.Moved(b, 5, 5, 5);
        }
        else
        {
            b = what == "pin" ? await objects.Bar(6, 5, 5, -1, 11) : what == "inside" ? await objects.Block(4, 6, 4, 6, 4, 6) : await objects.Block(what == "thin" ? 9.995 : 9, 20, 0, 10, 0, 10);
        }

        if (what == "joint")
            await Join(objects, a, b, 10);
        if (what == "intended")
            await objects.Made(new AddIntendedContactCommand { BodyIdA = a, BodyIdB = b }, "contactId");

        var line = await Only(objects);

        Assert.Equal((verdict, reason), (line.Verdict, line.Reason));
        Assert.True(volume is null || Math.Abs(volume.Value - line.OverlapVolume!.Value) < 0.001, $"{line.OverlapVolume}");
    }

    // The pair has a function that is not good, and the two bodies overlap in another place: the line of the overlap refuses.
    [NativeManifoldFact]
    public async Task An_Overlap_Beside_A_Function_That_Is_Not_Good_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var slot = await objects.Cut(await objects.Block(0, 20, 0, 20, 0, 10), await objects.Block(-1, 21, 5, 15, 5, 11));
        slot = await objects.Joined(slot, await objects.Block(8, 10, 9, 11, 4, 6.5));
        var bar = await objects.Block(1, 19, 5, 15, 6, 9);
        await Fit(objects, FitRecord.Press, await Face(objects, bar, 'y', -1, 5), await Face(objects, slot, 'y', 1, 5), await Face(objects, bar, 'y', 1, 15), await Face(objects, slot, 'y', -1, 15));

        var info = await Check(objects);

        Assert.Equal([("not-verified", FitReason.HoldNotCalculated), ("refused", FitReason.Overlap)], info.Lines.Select(line => (line.Verdict, line.Reason)));
        Assert.Equal(2, Math.Round(info.Lines[1].OverlapVolume!.Value, 9));
    }

    // A contact that "rest" cannot take: an edge on a face, two round faces, and a face whose name is on two bodies.
    [NativeManifoldTheory]
    [InlineData("edge", FitReason.EdgeOrPoint)]
    [InlineData("round", FitReason.RoundFace)]
    [InlineData("copy", FitReason.FaceOnTwoBodies)]
    public async Task A_Contact_That_Rest_Cannot_Take_Says_Why(string what, string reason)
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Block(0, 40, 0, 40, -10, 0);
        if (what == "edge")
            await objects.Moved(await objects.Profile(20, (0, 0), (5, 5), (-5, 5)), 20, 0, 10);
        else if (what == "copy")
            await objects.Made(new AddInstanceCommand { SourceId = plate, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 10 });
        else
            await objects.Bar(6, 20, 20, -10, 5);
        if (what == "edge")
            await objects.Moved(plate, 0, -40, 15);
        if (what == "round")
            await objects.Cut(plate, await objects.Bar(6, 20, 20, -11, 1));

        var line = await Only(objects);

        Assert.All(line.Contacts!, contact => Assert.Equal((null, reason), (contact.Faces, contact.Reason)));
        Assert.NotEmpty(line.Contacts!);
    }

    // A foot whose edge is a round of small facets rests on a table. The facets beside the edge are at most 0.01 above the table, and they are
    // the same contact. A second foot, 0.004 above the table on its edge only, is another one.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_Edge_Of_A_Known_Contact_Is_The_Same_Contact(bool second)
    {
        using var objects = new PlantedObjects();
        var table = await objects.Block(-50, 50, -10, 0, 0, 20);
        var foot = await objects.Profile(20, (0, 0), (10, 0), (10.2, 0.0098), (10.4, 0.0393), (12, 5), (0, 5));
        if (second)
            foot = await objects.Joined(foot, await objects.Profile(20, (12, 5), (0, 5), (0, 4.9), (20, 4.9), (25, 0.004), (30, 5), (30, 8), (0, 8)));
        await Fit(objects, FitRecord.Rest, await Face(objects, foot, 'y', -1, 0, 0.0001), await Face(objects, table, 'y', 1, 0));

        var info = await Check(objects);

        Assert.Equal(second ? ["good", "not-verified"] : ["good"], info.Lines.Select(line => line.Verdict));
        if (second)
            Assert.Equal((25, 0.004), (Math.Round(info.Lines[1].Contacts![0].Point.X, 3), Math.Round(info.Lines[1].Contacts![0].Gap, 9)));
    }

    // The two feet rest on the table with their function. The sharp edge between them also touches it, and its two ends are on the feet.
    [NativeManifoldFact]
    public async Task An_Edge_Between_Two_Known_Contacts_Is_Another_Contact()
    {
        using var objects = new PlantedObjects();
        var table = await objects.Block(0, 40, -10, 0, 0, 20);
        var feet = await objects.Cut(await objects.Block(0, 40, 0, 10, 0, 20), await objects.Block(10, 30, -1, 9, -1, 21));
        var blade = await objects.Made(new RotateCommand { BodyId = await objects.Profile(20, (0, 0), (5, 5), (-5, 5)), Qw = 1 / Math.Sqrt(2), Qx = 0, Qy = 1 / Math.Sqrt(2), Qz = 0 });
        var foot = await objects.Joined(feet, await objects.Moved(blade, 10, 0, 10));
        await Fit(objects, FitRecord.Rest, await Face(objects, foot, 'y', -1, 0), await Face(objects, table, 'y', 1, 0));

        var info = await Check(objects);

        Assert.Equal(("good", FitReason.Contact), (info.Lines[0].Verdict, info.Lines[1].Reason));
        Assert.Equal(FitReason.EdgeOrPoint, Assert.Single(info.Lines[1].Contacts!).Reason);
    }

    // The true surface of a round pin is nearer than its facets: 0.66 in the drawing and 0.60 in truth, for a distance of 0.62.
    [NativeManifoldFact]
    public async Task The_Facets_Of_A_Round_Part_Do_Not_Hide_That_It_Is_Near()
    {
        using var objects = new PlantedObjects();
        var pin = await objects.Made(new CreateCylinderCommand { Radius = 50, Height = 20 });
        await objects.Made(new RotateCommand { BodyId = pin, Qw = Math.Cos(Math.PI / 128), Qx = 0, Qy = 0, Qz = Math.Sin(Math.PI / 128) });
        await objects.Block(50.6, 80, -60, 60, -10, 10);

        var line = await Only(objects);

        Assert.True(line.NearestDistance > line.NearDistance, $"{line.NearestDistance}");
        Assert.Equal(("not-verified", FitReason.NoFunction), (line.Verdict, line.Reason));
    }

    // An STL cube in a block, near it and far from it. A cube of 2 is near up to 0.18, and 1 % of its diagonal is 0.035 more. An excluded body is in no pair.
    [NativeManifoldTheory]
    [InlineData(2, 0.0)]
    [InlineData(10.1, 0.1)]
    [InlineData(10.2, 0.2)]
    [InlineData(15, null)]
    public async Task An_Stl_Body_That_Is_Near_Is_Not_Verified(double x, double? distance)
    {
        using var objects = new PlantedObjects();
        var block = await objects.Block(0, 10, 0, 10, 0, 10);
        await objects.MeshCube((float)x, 4, 4, 2);

        var lines = (await Check(objects)).Lines;

        Assert.Equal(distance is null ? [] : [(FitReason.MeshBody, distance)], lines.Select(line => (line.Reason, (double?)Math.Round(line.NearestDistance!.Value, 6))));
        await objects.Session.Apply(new SetBodyRoleCommand { CommandId = Guid.NewGuid(), BodyId = block, Role = BodyRecord.Excluded });
        Assert.Empty((await Check(objects)).Lines);
    }

    // ADR-0403 item 4 (finding E283): a good function that names an excluded body does not count, so nothing is verified.
    [NativeManifoldFact]
    public async Task A_Function_That_Names_An_Excluded_Body_Does_Not_Count()
    {
        using var objects = new PlantedObjects();
        var (block, lid) = (await objects.Block(0, 10, 0, 10, 0, 10), await objects.Block(0, 10, 0, 10, 10, 20));
        await Fit(objects, FitRecord.Rest, await Face(objects, lid, 'z', -1, 10), await Face(objects, block, 'z', 1, 10));
        Assert.Equal("good", (await Check(objects)).Verdict);

        await objects.Session.Apply(new SetBodyRoleCommand { CommandId = Guid.NewGuid(), BodyId = lid, Role = BodyRecord.Excluded });

        var info = await Check(objects);
        Assert.Equal(("not-verified", 0), (info.Verdict, info.Lines.Count));
    }

    // The count of the work: the middle block is read one time for its two neighbours, and a body that is far is not read.
    [NativeManifoldFact]
    public async Task The_Work_Is_Done_One_Time_For_Each_Body()
    {
        using var objects = new PlantedObjects();
        await objects.Block(0, 10, 0, 10, 0, 10);
        await objects.Block(10.1, 20, 0, 10, 0, 10);
        await objects.Block(-10, -0.1, 0, 10, 0, 10);
        await objects.Block(0, 10, 0, 10, 50, 60);

        var info = await Check(objects);
        Assert.Equal((2, 3), (info.Lines.Count, info.BodiesRead));
        Assert.InRange(info.Work, 1, 200);
    }

    // The search in doubles gives the distance of the exact search: a face over a face, an edge over an edge, a corner over a face, and two
    // bodies that are in each other.
    [Theory]
    [InlineData(1, 0, 0, 0, 14, 3, 1, 4)]
    [InlineData(4, 1, 2, 3, 17, 3, 1, null)]
    [InlineData(4, 1, 2, 3, 13, 13, 0, null)]
    [InlineData(5, 2, 0, 3, 12, 11, 13, null)]
    [InlineData(5, -3, 2, 1, 1, 2, -19, null)]
    [InlineData(5, 2, 0, 3, 7, 4, 1, 0)]
    [InlineData(1, 0, 0, 0, 0, 0, 9, 0)]
    public void The_Distance_In_Doubles_Is_The_Exact_One(int w, int x, int y, int z, int dx, int dy, int dz, int? known)
    {
        // A turn by a quaternion of whole numbers has exact numbers.
        var n = (Rational)((w * w) + (x * x) + (y * y) + (z * z));
        Vector3R Turned(int a, int b, int c) => new((Rational)a / n, (Rational)b / n, (Rational)c / n);
        var (u, v, up) = (Turned((w * w) + (x * x) - (y * y) - (z * z), 2 * ((x * y) + (w * z)), 2 * ((x * z) - (w * y))),
            Turned(2 * ((x * y) - (w * z)), (w * w) - (x * x) + (y * y) - (z * z), 2 * ((y * z) + (w * x))),
            Turned(2 * ((x * z) + (w * y)), 2 * ((y * z) - (w * x)), (w * w) - (x * x) - (y * y) + (z * z)));
        ProfileVertex[] corners = [new(-5, -5, Guid.NewGuid()), new(5, -5, Guid.NewGuid()), new(5, 5, Guid.NewGuid()), new(-5, 5, Guid.NewGuid())];
        var plate = PlanarBoolean.Subtract(KernelSolid.Box(Guid.NewGuid(), 10, 10, 10), KernelSolid.Cylinder(Guid.NewGuid(), [(3, 0), (1, 2), (-2, 2), (-3, -1), (1, -3)], 12))!;
        var other = KernelSolid.Extrude(Guid.NewGuid(), corners, new Vector3R(dx, dy, dz) - (up * (Rational)5), u, v, up, 10);
        var bodies = new[] { plate, other }.Select(solid => CheckInterferenceQueryHandler.Resolve(new(Guid.NewGuid(), null!, solid, null, 0)).Body!).ToList();
        var work = new NearestPoints.WorkCount(1_000_000);

        var exact = Math.Sqrt(NearestPoints.Nearest(bodies[0].Tree, bodies[1].Tree, work, default)!.Value.Squared.ToDouble());

        Assert.Equal(exact, DrawnPieces.Nearest(new DrawnPieces(bodies[0]), new DrawnPieces(bodies[1]), work, default)!.Value.Distance, 1e-9);
        Assert.True(known is null || exact == known, $"{exact}");
    }

    // Finding A of the review: the flat head of the pin rests on the sharp rim of the hole of a cone. Its gap away from the axis is good.
    [NativeManifoldFact]
    public async Task A_Head_On_The_Sharp_Rim_Of_Its_Hole_Is_A_Contact()
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(10.04, 0, 0, -20, 20);
        var wall = await Round(objects, tool);
        await objects.Cut(await objects.Made(new CreateConeCommand { Radius = 25, Height = 8 }), tool);
        var pin = await objects.Bar(10, 0, 0, -10, 10);
        var side = await Round(objects, pin);

        // The cone goes from -4 to 4, and its radius is 5.02 at 4 - (8 x 5.02 / 25).
        var top = 4 - (8 * 5.02 / 25);
        await objects.Joined(pin, await objects.Block(-12, 12, -12, 12, top, 12));
        await Fit(objects, FitRecord.TurnFine, side, wall);

        var info = await Check(objects);

        Assert.Equal(("good", FitReason.Contact, "not-verified"), (info.Lines[0].Verdict, info.Lines[1].Reason, info.Verdict));
    }

    // Finding B of the review: the true collar of 200 is above the edge of a post, 99.95 from the axis. Its facet is not, because it is 0.12 inside
    // the circle there. The same collar 1 above the post, and a post out of the true circle, are good.
    [NativeManifoldTheory]
    [InlineData(99.83, 10, false)]
    [InlineData(99.83, 9.995, false)]
    [InlineData(99.83, 9, true)]
    [InlineData(100.4, 10, true)]
    public async Task A_Collar_Touches_With_Its_True_Edge(double from, double top, bool good)
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(30, 0, 0, -10, 5);
        var wall = await Round(objects, tool);
        var block = await objects.Cut(await objects.Block(-20, 20, -20, 20, -10, 5), tool);
        await objects.Joined(block, await objects.Block(16, 110, 4.85, 4.95, -10, -5), await objects.Block(from, 110, 4.85, 4.95, -10, top));
        var pin = await objects.Bar(29.97, 0, 0, -15, 11);
        var side = await Round(objects, pin);
        await objects.Joined(pin, await objects.Bar(200, 0, 0, 10, 20));
        await Fit(objects, FitRecord.TurnFine, side, wall);

        var info = await Check(objects);

        Assert.True(info.Verdict == (good ? "good" : "not-verified"), string.Join("; ", info.Lines));
        Assert.True(good || info.Lines[1].Reason == FitReason.RoundFaceNear, info.Lines[^1].Reason);
    }

    // Finding C of the review: a slope starts at the edge of the known contact on one half of its length. On the other half it touches alone.
    [NativeManifoldTheory]
    [InlineData(-1, 8)]
    [InlineData(12, 21)]
    public async Task A_Slope_That_Touches_Alone_Is_Another_Contact(double from, double to)
    {
        using var objects = new PlantedObjects();
        var table = await objects.Block(-50, 50, -10, 0, 0, 20);
        var foot = await objects.Profile(20, (0, 0), (10, 0), (11, 0.009), (11, 5), (0, 5));
        foot = await objects.Cut(foot, await objects.Block(9, 12, -1, 6, 8, 12), await objects.Block(-1, 10, -1, 1, from, to));
        await Fit(objects, FitRecord.Rest, await Face(objects, foot, 'y', -1, 0, 0.0001), await Face(objects, table, 'y', 1, 0));

        Assert.Equal("not-verified", (await Check(objects)).Verdict);
    }

    // The second look of the review, with the facet of a collar of 200 across the x axis, 99.88 from the centre. "second pin": the axis of another good
    // pin does not say where the true collar is. "oblique": the drawn collar is nearest to a corner of a post that is out of the true circle, and
    // the middle of the edge is in it. "slope": the drawn collar is nearest to the edge of the table under it, and its true edge goes into
    // the slope that starts there. "table" and "wide" have no slope, and they are good. "blade": a sharp edge
    // starts at the end of the table, and the true edge of the collar rests on it too. "ridge": an oblique sharp
    // edge is in a pocket of the wide table, and its two ends are on the table.
    [NativeManifoldTheory]
    [InlineData("second pin")]
    [InlineData("oblique")]
    [InlineData("slope")]
    [InlineData("table")]
    [InlineData("wide")]
    [InlineData("blade")]
    [InlineData("ridge")]
    public async Task The_True_Edge_Is_Not_At_The_Nearest_Drawn_Point(string what)
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(30, 0, 0, -10, 5);
        var wall = await Round(objects, tool);
        var block = await objects.Cut(await objects.Block(what == "second pin" ? -80 : -20, 20, -20, 20, -10, 5), tool);
        var pin = await objects.Bar(29.97, 0, 0, -9, 11);
        var side = await Round(objects, pin);
        pin = await objects.Joined(pin, await objects.Bar(200, 0, 0, 10, 20));
        pin = await objects.Made(new RotateCommand { BodyId = pin, Qw = Math.Cos(Math.PI / 128), Qx = 0, Qy = 0, Qz = Math.Sin(Math.PI / 128) });
        await Fit(objects, FitRecord.TurnFine, side, wall);
        block = await objects.Joined(block, await objects.Block(16, 105, -3, 3, -10, -5));
        if (what == "second pin")
        {
            var second = await objects.Bar(30, -60, 0, -10, 5);
            var (secondWall, other) = (await Round(objects, second), await objects.Bar(29.97, -60, 0, -9, 11));
            await Fit(objects, FitRecord.TurnFine, await Round(objects, other), secondWall);
            await objects.Joined(pin, other);
            await objects.Joined(await objects.Cut(block, second), await objects.Block(99.985, 105, -0.5, 0.5, -10, 10));
        }
        else if (what == "oblique")
        {
            await objects.Joined(block, await objects.Moved(await objects.Profile(20, (99.8995, -4.85), (105, -4.85), (105, 4.85), (99.9795, 4.85)), 0, 0, -10));
        }
        else
        {
            // The table ends in a wall that leans by 45 degrees, or it has no wall.
            (double, double)[] outline = what == "slope" ? [(80, -10), (105, -10), (105, 15.07), (99.93, 10), (80, 10)] : what is "wide" or "ridge" ? [(80, -10), (104, -10), (104, 10), (80, 10)] : [(80, -10), (99.93, -10), (99.93, 10), (80, 10)];
            var half = 1 / Math.Sqrt(2);
            var table = await objects.Made(new RotateCommand { BodyId = await objects.Profile(6, outline), Qw = half, Qx = half, Qy = 0, Qz = 0 });
            block = await objects.Joined(block, await objects.Moved(table, 0, 3, 0));
            if (what == "blade")
            {
                var blade = await objects.Made(new RotateCommand { BodyId = await objects.Profile(8, (0, 0), (-1, -3), (1, -3)), Qw = 0.5, Qx = 0.5, Qy = 0.5, Qz = 0.5 });
                block = await objects.Joined(block, await objects.Moved(blade, 99.93, 0, 10));
            }

            var top = await Face(objects, block, 'z', 1, 10);
            if (what == "ridge")
            {
                var ridge = await objects.Made(new RotateCommand { BodyId = await objects.Profile(5, (0, 3), (2, 3), (0, 10)), Qw = half, Qx = half, Qy = 0, Qz = 0 });
                ridge = await objects.Made(new RotateCommand { BodyId = await objects.Moved(ridge, 0, 2.5, 0), Qw = Math.Cos(0.0075), Qx = 0, Qy = 0, Qz = -Math.Sin(0.0075) });
                await objects.Joined(await objects.Cut(block, await objects.Block(99.9, 103, -2, 2, 4, 11)), await objects.Moved(ridge, 99.965, 0, 0));
            }

            await Fit(objects, FitRecord.Rest, await Face(objects, pin, 'z', -1, 10), top);
        }

        var info = await Check(objects);

        if (what == "slope")
            Assert.Equal(FitReason.RoundFaceNear, info.Lines[1].Reason);
        else
            Assert.Equal("good", info.Lines[0].Verdict);
        Assert.True(info.Verdict == (what is "table" or "wide" ? "good" : "not-verified"), string.Join("; ", info.Lines));
    }

    // The third look of the review: the pin has the round hole of its function, and it touches the four walls of a square hole above it. "side": the
    // hole goes higher on one side, and a flat post is on the other side. "ledge": the pin stands on a ledge at the end of its hole. A cone at the end of the hole is no other contact.
    [NativeManifoldTheory]
    [InlineData(FitRecord.Center, 30, "square")]
    [InlineData(FitRecord.SlideFine, 29.99, "square")]
    [InlineData(FitRecord.SlideFine, 29.99, "side")]
    [InlineData(FitRecord.SlideFine, 29.99, "ledge")]
    [InlineData(FitRecord.SlideFine, 29.99, "cone")]
    public async Task Only_The_Wall_Of_A_Function_Is_Its_Contact(string function, double size, string what)
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(30, 0, 0, -10, what == "side" ? 30 : 5);
        var wall = await Round(objects, tool);
        var block = await objects.Block(-20, 20, -20, 20, -10, 5);
        if (what == "side")
            block = await objects.Joined(block, await objects.Block(-20, -5, -20, 20, 5, 30));
        block = await objects.Cut(block, tool);
        if (what == "ledge")
        {
            await objects.Joined(block, await objects.Cut(await objects.Block(-20, 20, -20, 20, -14, -10), await objects.Block(-10, 10, -10, 10, -15, -9)));
        }
        else if (what == "side")
        {
            await objects.Joined(block, await objects.Block(15, 20, -5, 5, 20, 30), await objects.Block(17, 20, -5, 5, 5, 20));
        }
        else if (what == "square")
        {
            var plate = await objects.Cut(await objects.Block(-20, 20, -20, 20, 20, 30), await objects.Block(-15, 15, -15, 15, 19, 31));
            await objects.Joined(block, plate, await objects.Block(17, 20, -20, 20, 5, 20));
        }
        else
        {
            // The cone has its point down, and its radius is 15 at z = 4.
            var cone = await objects.Made(new CreateConeCommand { Radius = 18, Height = 18 });
            cone = await objects.Made(new RotateCommand { BodyId = cone, Qw = 0, Qx = 1, Qy = 0, Qz = 0 });
            await objects.Cut(block, await objects.Moved(cone, 0, 0, -2));
        }

        await Fit(objects, function, await Round(objects, await objects.Bar(size, 0, 0, -10, 40)), wall);

        var info = await Check(objects);

        Assert.True(info.Verdict == (what == "cone" ? "good" : "not-verified") && info.Lines[0].Verdict == "good", string.Join("; ", info.Lines));
    }

    // The nose of the pin touches a sharp edge in the smaller hole under the hole of its function. Each part of the pin is in the circle of the pin.
    [NativeManifoldFact]
    public async Task An_Edge_Under_The_Nose_Of_A_Pin_Is_A_Contact()
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(30, 0, 0, -10, 6);
        var wall = await Round(objects, tool);
        var blade = await objects.Made(new RotateCommand { BodyId = await objects.Profile(18, (0, 0), (-3, -3), (3, -3)), Qw = 1 / Math.Sqrt(2), Qx = 1 / Math.Sqrt(2), Qy = 0, Qz = 0 });
        var block = await objects.Cut(await objects.Block(-20, 20, -20, 20, -20, 5), await objects.Block(-10, 10, -10, 10, -21, -9), tool);
        await objects.Joined(block, await objects.Block(-15, 15, -15, 15, -20, -14), await objects.Moved(blade, 0, 9, -12));
        var pin = await objects.Bar(29.97, 0, 0, -9, 10);
        var side = await Round(objects, pin);
        await objects.Joined(pin, await objects.Block(-5, 5, -5, 5, -12, 0));
        await Fit(objects, FitRecord.TurnFine, side, wall);

        var info = await Check(objects);

        Assert.True(info.Verdict == "not-verified" && info.Lines[0].Verdict == "good", string.Join("; ", info.Lines));
        Assert.Equal((-12, FitReason.EdgeOrPoint), (Math.Round(info.Lines[1].Contacts![0].Point.Z, 6), info.Lines[1].Contacts![0].Reason));
    }

    // The second look of the review: a narrow arm of the pin rests on the sharp rim of a hole. The drawn rim is nearer to the axis than the true one
    // there, and the arm is over the true one too.
    [NativeManifoldFact]
    public async Task An_Arm_Over_The_True_Rim_Is_A_Contact()
    {
        using var objects = new PlantedObjects();
        var turn = new RotateCommand { BodyId = default, Qw = Math.Cos(Math.PI / 128), Qx = 0, Qy = 0, Qz = Math.Sin(Math.PI / 128) };
        var tool = await objects.Bar(100.1, 0, 0, -20, 20);
        var wall = await Round(objects, tool);
        var cone = await objects.Cut(await objects.Made(new CreateConeCommand { Radius = 100, Height = 32 }), tool);
        await objects.Made(turn with { BodyId = cone });
        var pin = await objects.Bar(100, 0, 0, -20, 0);
        var side = await Round(objects, pin);
        pin = await objects.Made(turn with { BodyId = pin });

        // The cone goes from -16 to 16, and its radius is 50.05 at 16 - (32 x 50.05 / 100).
        await objects.Joined(pin, await objects.Block(-70, 70, -0.5, 0.5, 16 - (32 * 50.05 / 100), 10));
        await Fit(objects, FitRecord.TurnFine, side, wall);

        var info = await Check(objects);

        Assert.True(info.Verdict == "not-verified", string.Join("; ", info.Lines));
    }

    // The collar of 200 is on a pin of 199.9, and its true edge is above a post. The circle of the pin says nothing of the collar.
    // The second collar is 0.005 smaller than the hole and 5 above it, so the circle of the pin decides in the hole. The third shaft ends in the
    // plane of the end of its hole. These two are good.
    [NativeManifoldTheory]
    [InlineData(200.3, 199.9, 200, 99.845, false)]
    [InlineData(200.01, 199.9, 200, 120, true)]
    [InlineData(200.3, 199.98, 199.98, 120, true)]
    public async Task The_True_Circle_At_The_Height_Of_A_Point_Decides(double hole, double shaft, double collar, double post, bool good)
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(hole, 0, 0, -10, 5);
        var wall = await Round(objects, tool);
        var block = await objects.Cut(await objects.Block(-110, 125, -110, 110, -10, 5), tool);
        await objects.Joined(block, await objects.Block(post, 125, 4.85, 4.95, 4, 10));
        var pin = await objects.Bar(shaft, 0, 0, -10, 10);
        var side = await Round(objects, pin);
        if (collar > shaft)
            await objects.Joined(pin, await objects.Bar(collar, 0, 0, 10, 20));
        await Fit(objects, FitRecord.NeverTouch, 0.01, null, side, wall);

        var info = await Check(objects);

        Assert.True(info.Verdict == (good ? "good" : "not-verified"), string.Join("; ", info.Lines));
    }

    // Finding D of the review: a piece whose corners are one point as doubles has no inside.
    [Fact]
    public void A_Piece_With_No_Area_Has_No_Inside()
    {
        FlatGap.Face Piece(params (double X, double Y, double Z)[] points)
            => new(new FaceTag(Guid.NewGuid(), "+z", null), new FlatGap.Point(0, 0, 1), [[.. points.Select(p => new FlatGap.Point(p.X, p.Y, p.Z))]]);
        var other = Piece((-5, -5, 1), (5, -5, 1), (5, 5, 1), (-5, 5, 1));

        Assert.Equal(Math.Sqrt(26), DrawnPieces.Between(Piece((10, 0, 0), (10, 0, 0), (10, 0, 0)), other).Distance, 1e-12);
        Assert.Equal(Math.Sqrt(26), DrawnPieces.Between(Piece((10, 0, 0), (12, 0, 0), (11, 0, 0)), other).Distance, 1e-12);
        Assert.Equal(1, DrawnPieces.Between(Piece((3, 0, 0), (3, 0, 0), (3, 0, 0)), other).Distance, 1e-12);
    }

    // A search that passes its limit gives no distance and no list, so the line says "work limit".
    [NativeManifoldFact]
    public void A_Search_That_Passes_Its_Limit_Gives_Nothing()
    {
        var solid = KernelSolid.Box(Guid.NewGuid(), 10, 10, 10);
        var body = CheckInterferenceQueryHandler.Resolve(new(Guid.NewGuid(), null!, solid, null, 6)).Body!;
        var drawn = new DrawnPieces(body);

        Assert.Null(DrawnPieces.Nearest(drawn, drawn, new NearestPoints.WorkCount(3), default));
        Assert.Null(ContactPlaces.Of(drawn, drawn, ContactPlaces.Facts.None, new NearestPoints.WorkCount(3), default));
        Assert.Equal(0, DrawnPieces.Nearest(drawn, drawn, new NearestPoints.WorkCount(1000), default)!.Value.Distance);
    }
}
