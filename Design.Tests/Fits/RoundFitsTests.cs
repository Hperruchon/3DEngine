using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using static Design.Tests.Fits.CheckFitsTests;

namespace Design.Tests.Fits;

// ADR-0299 item 8 (row B1.3, TASK-0661): the gap of a hole and its shaft with their true radii. The expected answers are the files of
// Design.Tests/Fits/Cases, written before the code.
public sealed class RoundFitsTests
{
    // The name of the only round face of a body with a radius, from the measured distance of its corners from the z axis or from (x, y).
    internal static async Task<string> Round(PlantedObjects objects, Guid body, string? element = null)
        => Name(Assert.Single((await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces, face => face.Normal is null && (element is null || face.Reference.Element == element)).Reference);

    // The block of the cases, with a hole on the z axis.
    private static async Task<Guid> Holed(PlantedObjects objects, double hole = 30)
        => await objects.Cut(await objects.Block(-20, 20, -20, 20, -10, 10), await objects.Bar(hole, 0, 0, -11, 11));

    private static Task<Guid> Turned(PlantedObjects objects, Guid body, double w, double x, double y, double z)
        => objects.Made(new RotateCommand { BodyId = body, Qw = w, Qx = x, Qy = y, Qz = z });

    private static async Task<FitLine> Line(PlantedObjects objects, Guid shaft, Guid block, string function = FitRecord.TurnFine, double? low = null, double? high = null)
    {
        await Fit(objects, function, low, high, await Round(objects, shaft), await Round(objects, block));
        return Assert.Single((await Check(objects)).Lines);
    }

    private static void Is(FitLine line, string verdict, string? reason) => Assert.Equal((verdict, reason), (line.Verdict, line.Reason));

    [NativeManifoldTheory]
    [InlineData("round.json", "FIT-11")]
    [InlineData("round.json", "FIT-12")]
    [InlineData("round.json", "FIT-13")]
    [InlineData("round.json", "FIT-14")]
    [InlineData("round.json", "FIT-15")]
    [InlineData("round.json", "FIT-16")]
    [InlineData("round.json", "FIT-17")]
    [InlineData("round.json", "FIT-18")]
    [InlineData("not-verified.json", "FIT-34")]
    public async Task Each_Hole_And_Shaft_Has_The_Answer_Of_Its_Case(string file, string id)
    {
        var test = Case(file, id);
        var given = test["given"]!;
        var (hole, diameter) = ((double)given["hole"]!, (double)given["shaft"]!);
        using var objects = new PlantedObjects();
        var small = id == "FIT-15";
        var block = small ? await objects.Cut(await objects.Block(-3.5, 3.5, -3.5, 3.5, 0, 13.795), await objects.Bar(hole, 0, 0, -1, 15)) : await Holed(objects, hole);
        var shaft = small ? await objects.Bar(diameter, 0, 0, -8, 22) : await objects.Bar(diameter, 0, 0, -15, 15);
        if (given["shaftMoved"] is { } moved)
            shaft = await objects.Moved(shaft, (double)moved[0]!, (double)moved[1]!, (double)moved[2]!);
        if (given["turn"] is { } turn)
            shaft = await Turned(objects, shaft, 1 + (double)turn["cosine"]!, 0, (double)turn["sine"]!, 0);

        var line = await Line(objects, shaft, block, (string)given["function"]!);

        Agrees(test, line);
        Assert.Null(line.SideGaps);
    }

    // FIT-22: the shaft is the 64 facets of an STL file. It has no named face, so the pair has no function.
    [NativeManifoldFact]
    public async Task A_Shaft_Of_An_Stl_File_Is_Not_Verified()
    {
        using var objects = new PlantedObjects();
        await Holed(objects);
        var ring = Enumerable.Range(0, 64).Select(i => (X: (float)(14.985 * Math.Cos(Math.PI * i / 32)), Y: (float)(14.985 * Math.Sin(Math.PI * i / 32)))).ToArray();
        await objects.Mesh([.. Enumerable.Range(0, 64).SelectMany(i =>
        {
            var (p, q) = (ring[i], ring[(i + 1) % 64]);
            return new float[][] { [p.X, p.Y, -15, q.X, q.Y, -15, q.X, q.Y, 15], [p.X, p.Y, -15, q.X, q.Y, 15, p.X, p.Y, 15], [0, 0, 15, p.X, p.Y, 15, q.X, q.Y, 15], [0, 0, -15, q.X, q.Y, -15, p.X, p.Y, -15] };
        })]);

        Agrees(Case("not-verified.json", "FIT-22"), Assert.Single((await Check(objects)).Lines));
    }

    // FIT-42: a larger cut removes the wall. The line names it, and Undo brings the good answer back.
    [NativeManifoldFact]
    public async Task A_Lost_Wall_Is_Named_And_The_New_Wall_Does_Not_Take_Its_Place()
    {
        var test = Case("not-verified.json", "FIT-42");
        using var objects = new PlantedObjects();
        var (block, shaft) = (await Holed(objects), await objects.Bar(29.97, 0, 0, -15, 15));
        var wall = await Round(objects, block);
        await Line(objects, shaft, block);
        await objects.Cut(block, await objects.Bar(30.04, 0, 0, -11, 11));

        var line = (await Check(objects)).Lines[0];

        Agrees(test, line);
        Assert.Equal(wall, Name(line.LostFace!));
        await objects.Session.Apply(new UndoCommand());
        Assert.True(Holds((await Check(objects)).Lines[0], test["expected"]!["afterUndo"]!.AsObject()));
    }

    // The same good pair in other forms: the facets of the shaft are turned by a half of one, so the drawn bodies overlap by 0.003, the shaft goes
    // the other way, the hole has a keyway on half its length, the shaft has the tip of a cone, and the hole is the one of the command Hole.
    [NativeManifoldTheory]
    [InlineData("facets")]
    [InlineData("reversed")]
    [InlineData("keyway")]
    [InlineData("hole")]
    [InlineData("tip")]
    public async Task The_Facets_Do_Not_Change_A_Good_Answer(string form)
    {
        using var objects = new PlantedObjects();
        var block = form == "hole" ? await objects.Block(-20, 20, -20, 20, -10, 10) : await Holed(objects);
        if (form == "hole")
            block = await objects.Made(new HoleCommand { BodyId = block, FeatureId = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = block })).Faces[0].Reference.FeatureId, Element = "+z", X = 0, Y = 0, Z = 10, Diameter = 30 });
        if (form == "keyway")
            block = await objects.Cut(block, await objects.Block(0, 17, -2, 2, 0, 11));
        var shaft = await objects.Bar(29.97, 0, 0, -15, form == "tip" ? 0 : 15);
        var side = await Round(objects, shaft);
        if (form == "tip")
            shaft = await objects.Joined(shaft, await objects.Moved(await objects.Made(new CreateConeCommand { Radius = 14.985, Height = 5 }), 0, 0, 2.5));
        if (form == "facets")
            shaft = await Turned(objects, shaft, Math.Cos(Math.PI / 128), 0, 0, Math.Sin(Math.PI / 128));
        if (form == "reversed")
            shaft = await Turned(objects, shaft, 0, 1, 0, 0);
        var wall = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = block })).Faces.First(face => face.Normal is null).Reference;
        await Fit(objects, FitRecord.TurnFine, side, Name(wall));

        var line = Assert.Single((await Check(objects)).Lines);

        Is(line, "good", null);
        Assert.Equal((30, 0.03), (line.Size!.Value, Math.Round(line.TotalGap!.Value, 9)));
    }

    // A second place on the axis, or a part of the hole, is nearer than the gap of the two round faces. "hidden" and "tool" have a rib that is
    // between a facet of the hole and its true circle, so the drawn body does not show it: 14.992 from the axis, and the shaft is at 14.985.
    [NativeManifoldTheory]
    [InlineData("step")]
    [InlineData("rib")]
    [InlineData("hidden")]
    [InlineData("tool")]
    [InlineData("pad")]
    public async Task A_Nearer_Place_Is_Not_Good(string what)
    {
        using var objects = new PlantedObjects();
        Task<Guid> Rib() => objects.Block(14.975, 18, 0.716, 0.756, -5, 5);
        var tool = await objects.Bar(30, 0, 0, -10, 11);
        if (what == "tool")
            tool = await objects.Cut(tool, await Rib());
        var block = await objects.Cut(await objects.Block(-20, 20, -20, 20, -20, 10), tool);
        var wall = await Round(objects, block);
        var shaft = await objects.Bar(29.97, 0, 0, -9, 15);
        var side = await Round(objects, shaft);
        if (what == "step")
        {
            block = await objects.Cut(block, await objects.Bar(20, 0, 0, -21, -9));
            shaft = await objects.Joined(shaft, await objects.Bar(19.99, 0, 0, -15, -8));
        }

        if (what == "rib")
            block = await objects.Joined(block, await objects.Block(14.99, 18, -1, 1, -5, 5));
        if (what == "hidden")
            block = await objects.Joined(block, await Rib());
        if (what == "pad")
            shaft = await objects.Joined(shaft, await objects.Block(10, 14.995, -0.1, 0.1, -5, 5));
        await Fit(objects, FitRecord.TurnFine, side, wall);

        var line = (await Check(objects)).Lines[0];

        Is(line, "not-verified", what is "rib" or "hidden" or "tool" ? FitReason.HiddenPart : FitReason.NearerPlace);
        Assert.Equal(0.03, Math.Round(line.TotalGap!.Value, 9));
    }

    // A pair of round faces whose two radii are no gap: the reason of each one. "copy" has two walls of one name, 0.01 apart, and the record holds
    // the curve of one of them.
    [NativeManifoldTheory]
    [InlineData("half", FitReason.NotWhole)]
    [InlineData("cone", FitReason.NoRadius)]
    [InlineData("copy", FitReason.NoRadius)]
    [InlineData("flat", FitReason.RoundFace)]
    [InlineData("shafts", FitReason.NotASlot)]
    [InlineData("above", FitReason.NotFacing)]
    [InlineData("across", FitReason.NotInLine)]
    public async Task A_Pair_With_No_Known_Gap_Is_Not_Verified(string what, string reason)
    {
        using var objects = new PlantedObjects();
        var block = what == "shafts" ? await objects.Bar(30, 0, 0, -10, 10) : await Holed(objects);
        if (what == "copy")
        {
            var copy = await objects.Made(new AddInstanceCommand { SourceId = block, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0.01, Dy = 0, Dz = 0 });
            block = await objects.Joined(block, await objects.Made(new MakeIndependentCommand { BodyId = copy }));
        }

        var shaft = what switch
        {
            "cone" => await objects.Made(new CreateConeCommand { Radius = 14.985, Height = 30 }),
            "above" => await objects.Bar(29.97, 0, 0, 12, 20),
            "flat" => await objects.Block(-5, 5, -5, 5, -15, 15),
            _ => await objects.Bar(29.97, 0, 0, -15, 15),
        };
        if (what == "half")
            shaft = await objects.Cut(shaft, await objects.Block(-20, 14, -20, 20, -16, 16));
        if (what == "across")
            shaft = await Turned(objects, shaft, 1, 1, 0, 0);
        await Fit(objects, FitRecord.TurnFine, what == "flat" ? await Face(objects, shaft, 'x', 1, 5) : await Round(objects, shaft), await Round(objects, block));

        // A pair that also touches in the drawing gets the line of the contacts after this one.
        var line = (await Check(objects)).Lines[0];

        Is(line, "not-verified", reason);
        Assert.Null(line.TotalGap);
    }

    // The other functions on a hole of 30: H7/h6 is 0 to 0.034, H7/p6 is -0.035 to -0.001. "never-touch" has its minimum on each side.
    [NativeManifoldTheory]
    [InlineData("center", 29.98, null, 0, "good", null)]
    [InlineData("center", 29.98, null, 0.00001, "not-verified", FitReason.NotInLine)]
    [InlineData("press", 30.02, null, 0, "not-verified", FitReason.HoldNotCalculated)]
    [InlineData("press", 30, null, 0, "refused", FitReason.TooWide)]
    [InlineData("rest", 30, null, 0, "good", null)]
    [InlineData("rest", 29.99, null, 0, "refused", FitReason.TooWide)]
    [InlineData("never-touch", 29, 0.5, 0, "good", null)]
    [InlineData("never-touch", 29, 0.6, 0, "refused", FitReason.TooTight)]
    [InlineData("lock-turn", 29.98, 0.01, 0, "not-verified", FitReason.TurnNotCalculated)]
    public async Task Each_Function_Has_Its_Own_Test_On_Round_Faces(string function, double diameter, double? low, double dx, string verdict, string? reason)
    {
        using var objects = new PlantedObjects();
        var block = await Holed(objects);
        var shaft = await objects.Moved(await objects.Bar(diameter, 0, 0, -15, 15), dx, 0, 0);

        Is(await Line(objects, shaft, block, function, low, function == "lock-turn" ? 0.05 : null), verdict, reason);
    }

    // R-0114: the arm of a hinge whose round steps are drawn along +x and along -x. The two solids are the same, so the pressed pin gets the same words.
    // Along +x the overlap has a face of 5E-15 mm between two facets, and its rounding said that the axis is inside it.
    [NativeManifoldTheory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task The_Way_Of_The_Round_Steps_Does_Not_Change_The_Word_Of_A_Pressed_Pin(double way)
    {
        using var objects = new PlantedObjects();
        async Task<Guid> Rod(double diameter, double low, double high)
        {
            var rod = await Turned(objects, await objects.Made(new CreateCylinderCommand { Radius = diameter / 2, Height = high - low }), 1, 0, way, 0);
            return await objects.Moved(rod, (low + high) / 2, 40, 15);
        }

        var arm = await objects.Moved(await objects.Profile(Datums.YZ, 8, (36, 6.0503), (42.4749, 12.5251), (40, 15), (36, 15)), 25, 0, 0);
        var side = await Rod(7, 25, 33);
        var outside = await Round(objects, side);
        arm = await objects.Cut(await objects.Joined(arm, side), await Rod(2.989, 20, 60));
        var pin = await Rod(3, 25, 55);
        var hole = Assert.Single((await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = arm })).Faces.Where(face => face.Normal is null).Select(face => Name(face.Reference)), name => name != outside);
        await Fit(objects, FitRecord.Press, await Round(objects, pin), hole);

        Is(Assert.Single((await Check(objects)).Lines), "not-verified", FitReason.HoldNotCalculated);
    }

    // A pin turns in its hole, and its head rests on the block. The round faces do not stop the word of the head, also with a pressed pin. A head
    // that is in the material is the fault of its own function. With no function it is the fault of the pin.
    [NativeManifoldTheory]
    [InlineData(FitRecord.TurnFine, 29.97, 10, "good", "good")]
    [InlineData(FitRecord.Press, 30.02, 10, "not-verified", "good")]
    [InlineData(FitRecord.TurnFine, 29.97, 9.9, "good", "refused")]
    [InlineData(FitRecord.TurnFine, 29.97, 9.9, "refused", null)]
    public async Task A_Pin_With_A_Head_Has_Two_Lines(string function, double diameter, double seat, string turn, string? rest)
    {
        using var objects = new PlantedObjects();
        var block = await Holed(objects);
        var pin = await objects.Bar(diameter, 0, 0, -15, 12);
        pin = await Turned(objects, pin, Math.Cos(Math.PI / 128), 0, 0, Math.Sin(Math.PI / 128));
        var side = await Round(objects, pin);
        pin = await objects.Joined(pin, await objects.Block(-18, 18, -18, 18, seat, 13));
        await Fit(objects, function, side, await Round(objects, block));
        if (rest is not null)
            await Fit(objects, FitRecord.Rest, await Face(objects, pin, 'z', -1, seat), await Face(objects, block, 'z', 1, 10));

        var info = await Check(objects);

        Assert.Equal(rest is null ? [turn] : [turn, rest], info.Lines.Select(line => line.Verdict));
    }

    // The facets of a wall hide a rib, and the drawn bodies do not touch. "second" is another hole on the axis. "between" is a rib between two walls
    // of one tool, where no facet hides it. "frozen" is a copy that keeps the rib when the box of the rib becomes smaller.
    [NativeManifoldTheory]
    [InlineData("second", FitReason.NearerPlace)]
    [InlineData("between", FitReason.NearerPlace)]
    [InlineData("frozen", FitReason.HiddenPart)]
    public async Task A_Rib_In_Another_Place_Is_Not_Hidden(string what, string reason)
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(30, 0, 0, -1, 11);
        var wall = await Round(objects, tool);
        async Task<Guid> Copy(Guid source, double dx, double dz)
            => await objects.Made(new MakeIndependentCommand { BodyId = await objects.Made(new AddInstanceCommand { SourceId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = 0, Dz = dz }) });
        var second = what == "between" ? await Copy(tool, 0, 20) : default;
        var block = await objects.Cut(await objects.Block(-20, 20, -20, 20, what == "second" ? -10 : 0, 10), tool);
        var shaft = await objects.Bar(29.97, what == "frozen" ? 100 : 0, 0, what == "between" ? -5 : -0.5, 35);
        var side = await Round(objects, shaft);
        if (what == "second")
        {
            block = await objects.Cut(block, await objects.Bar(20, 0, 0, -11, 0));
            await objects.Joined(block, await objects.Block(9.979, 13, 0.4707, 0.5107, -8, -2));
            shaft = await objects.Joined(shaft, await objects.Bar(19.97, 0, 0, -15, -0.4));
        }
        else if (what == "between")
        {
            await objects.Joined(block, await objects.Block(14.975, 20, 0.716, 0.756, 10, 20), await objects.Cut(await objects.Block(-20, 20, -20, 20, 20, 30), second));
        }
        else
        {
            var box = await objects.Made(new CreateBoxCommand { SizeX = 3.025, SizeY = 0.04, SizeZ = 4 });
            var source = await objects.Joined(block, await objects.Moved(box, 16.4875, 0.736, 5));
            await Copy(source, 100, 0);
            Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBoxSizeCommand { CommandId = Guid.NewGuid(), BoxId = box, SizeX = 2, SizeY = 0.04, SizeZ = 4 })).Status);
            Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new RemoveBodyCommand { CommandId = Guid.NewGuid(), BodyId = source })).Status);
        }

        await Fit(objects, FitRecord.TurnFine, side, wall);

        Is(Assert.Single((await Check(objects)).Lines), "not-verified", reason);
    }

    // The tool of the hole, or the wall, comes from steps that hide a part. "arc" is a half bearing from a sketch, with a rib behind the facets of its
    // arc. "plug" is the part of a cylinder that a cut block keeps. "bite" is a cylinder that has a hole of 80 beside it.
    [NativeManifoldTheory]
    [InlineData("arc", FitReason.NearerPlace)]
    [InlineData("plug", FitReason.HiddenPart)]
    [InlineData("bite", FitReason.HiddenPart)]
    public async Task A_Part_Of_The_Tool_Or_Of_A_Sketch_Is_Not_Hidden(string what, string reason)
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(30, 0, 0, what == "arc" ? 9 : -12, 31);
        var wall = await Round(objects, tool);
        var shaft = await objects.Bar(29.97, 0, 0, 5, 35);
        var side = await Round(objects, shaft);
        if (what == "plug")
        {
            var around = await objects.Cut(await objects.Block(-30, 30, -30, 30, -12, 31), tool);
            var kept = await objects.Cut(await objects.Block(-25, 25, -25, 25, -11, 30), await objects.Block(14.971, 26, 0.7275, 0.7425, 12, 20));
            await objects.Cut(await objects.Block(-25, 25, -25, 25, 10, 29), await objects.Cut(kept, around));
        }
        else if (what == "bite")
        {
            var beside = await objects.Bar(80, 54.97 * Math.Cos(Math.PI / 64), 54.97 * Math.Sin(Math.PI / 64), -13, 32);
            var other = await objects.Cut(await objects.Block(-100, 100, -100, 100, -12, 31), beside);
            tool = await objects.Made(new IntersectCommand { FirstBodyId = tool, SecondBodyId = other });
            await objects.Cut(await objects.Block(-20, 20, -20, 20, 10, 30), tool);
        }
        else
        {
            var half = await objects.Joined(await HalfRing(objects), await objects.Block(99.78, 103, 4.85, 4.95, 2, 8));
            await objects.Joined(await objects.Cut(await objects.Block(-120, 120, -120, 120, 10, 30), tool), half);
            await objects.Joined(shaft, await objects.Bar(199.92, 0, 0, -5, 9.5));
        }

        await Fit(objects, FitRecord.TurnFine, side, wall);

        Is((await Check(objects)).Lines[0], "not-verified", reason);
    }

    // Half of a block with the half of a hole of 200, from one sketch.
    private static async Task<Guid> HalfRing(PlantedObjects objects)
    {
        var sketch = await objects.Made(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        Task<Guid> Point(double x, double y) => objects.Made(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        var centre = await Point(0, 0);
        var points = new[] { await Point(0, -100), await Point(0, -120), await Point(120, -120), await Point(120, 120), await Point(0, 120), await Point(0, 100) };
        for (var i = 0; i < 5; i++)
            await objects.Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[i + 1] }, "lineId");
        await objects.Made(new AddSketchArcCommand { SketchId = sketch, CenterPointId = centre, StartPointId = points[0], EndPointId = points[5] }, "arcId");
        return await objects.Made(new ExtrudeCommand { SketchId = sketch, Distance = 10 });
    }

    // The true rim of the shaft is 0.0939 from a rib above it, and the minimum is 0.1. The good gap of the shaft in its hole does not hide this.
    [NativeManifoldFact]
    public async Task A_Good_Round_Gap_Does_Not_Prove_Another_Direction()
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(30, 0, 0, -10, 5.02);
        var wall = await Round(objects, tool);
        var block = await objects.Cut(await objects.Block(-25, 25, -25, 25, -20, 20), tool, await objects.Bar(40, 0, 0, 5.02, 21));
        block = await objects.Joined(block, await objects.Block(14.882, 22, 0.721, 0.741, 5.05, 9));
        var shaft = await objects.Bar(29.64, 0, 0, -9.85, 5);
        await Fit(objects, FitRecord.TurnWide, await Round(objects, shaft), wall);
        await Fit(objects, FitRecord.NeverTouch, 0.1, null, await Face(objects, shaft, 'z', -1, -9.85), await Face(objects, block, 'z', 1, -10));

        var lines = (await Check(objects)).Lines;

        Is(lines[0], "good", null);
        Is(lines[1], "not-verified", FitReason.RoundFaceNear);
    }

    // Good forms whose drawn bodies overlap, because the facets of the shaft are turned by a half of one: a step in the shaft, and a keyway. The
    // stepped tool is one body, and the shaft stops above its step.
    [NativeManifoldTheory]
    [InlineData("step")]
    [InlineData("keyway")]
    [InlineData("tool")]
    public async Task An_Overlap_Of_The_Facets_Is_No_Overlap(string form)
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Bar(30, 0, 0, -5, 11);
        var wall = await Round(objects, tool);
        var block = await objects.Block(-22, 22, -22, 22, -10, 10);
        if (form == "tool")
            tool = await objects.Joined(tool, await objects.Bar(20, 0, 0, -11, -4));
        block = await objects.Cut(block, tool);
        var shaft = await objects.Bar(29.97, 0, 0, -4.5, 15);
        var side = await Round(objects, shaft);
        if (form == "step")
        {
            block = await objects.Cut(block, await objects.Bar(40, 0, 0, -11, -4));
            shaft = await objects.Joined(shaft, await objects.Bar(39.97, 0, 0, -15, -4.5));
        }

        if (form == "keyway")
            await objects.Cut(block, await objects.Block(0, 17, -2.2, 2.2, 0, 11));
        await Turned(objects, shaft, Math.Cos(Math.PI / 128), 0, 0, Math.Sin(Math.PI / 128));
        await Fit(objects, FitRecord.TurnFine, side, wall);

        Is(Assert.Single((await Check(objects)).Lines), "good", null);
    }

    // A lid with two pins in two holes. Each pin has its own function, so it does not stop the word of the other one.
    [NativeManifoldFact]
    public async Task Two_Pins_Of_One_Lid_Are_Good()
    {
        using var objects = new PlantedObjects();
        var (left, right) = (await objects.Bar(6, -10, 0, -1, 11), await objects.Bar(6, 10, 0, -1, 11));
        var walls = new[] { await Round(objects, left), await Round(objects, right) };
        await objects.Cut(await objects.Block(-20, 20, -20, 20, 0, 10), left, right);
        (left, right) = (await objects.Bar(5.99, -10, 0, 5, 12), await objects.Bar(5.99, 10, 0, 5, 12));
        await Fit(objects, FitRecord.Center, await Round(objects, left), walls[0]);
        await Fit(objects, FitRecord.Center, await Round(objects, right), walls[1]);
        await objects.Joined(await objects.Block(-20, 20, -20, 20, 10, 15), left, right);

        // The lid also rests on the block, and no function names it (ADR-0303 item 3).
        var lines = (await Check(objects)).Lines;
        Assert.Equal([("good", null), ("good", null), ("not-verified", FitReason.Contact)], lines.Select(line => (line.Verdict, line.Reason)));
        Assert.Single(lines[2].Contacts!);
    }
}
