using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;
using static Design.Tests.Lids.LidTests;

namespace Design.Tests.Lids;

// ADR-0814 (row B5.6, TASK-1639): the words of the catch on the lid that CutForLid makes. ObjectFileTests holds the words of box 1 and of its faults.
public sealed class CheckCatchTests
{
    private static readonly string Pla = RepositoryFiles.Read("Design.Values", "Library", "material", "pla-basic.json");

    private static CutForLidCommand Caught(Guid body) => Cut(body) with
    {
        Catch = CutForLidCommand.Arms, HookLength = 2, ArmLength = 55, ArmWidth = 5.6, SlitWidth = 1.6, NotchLength = 3.2, NotchDepth = 1.4, BumpHeight = 1, BumpCrest = 0.4,
    };

    // The box, its lid, and the slide between them.
    internal static async Task<(Guid Box, Guid Lid)> Made(PlantedObjects objects, Func<CutForLidCommand, CutForLidCommand>? change = null, double length = 100)
    {
        var (_, hollow) = await Hollowed(objects, length);
        var box = await objects.Made((change ?? (cut => cut))(Caught(hollow)));
        var lid = await objects.Made(new CreateLidCommand { CutId = box });
        await Slide(objects, box, lid);
        return (box, lid);
    }

    private static Task<Guid> Slide(PlantedObjects objects, Guid box, Guid lid)
        => objects.Made(new AddJointCommand { Kind = JointRecord.Slider, ParentBodyId = box, ParentFeatureId = box, ParentElement = "groove-x", ChildBodyId = lid, AsPlaced = true, LowerDistance = 0, UpperDistance = 100 }, "jointId");

    internal static async Task Printed(PlantedObjects objects, Guid body, string? filling = "full")
    {
        var sheets = (await objects.Asked<DataSheetsInfo>(new GetDataSheetsQuery())).Sheets;
        var sheet = sheets.Count > 0 ? sheets[0].Sheet.Id : await objects.Made(new AddDataSheetCommand { Sheet = Pla }, "sheetId");
        Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = filling })).Status);
    }

    internal static Task<Guid> Asked(PlantedObjects objects, Guid lid, Guid box, string? contents = null)
        => objects.Made(new AddStrengthCheckCommand { CheckName = "Lid", Kind = StrengthCheckRecord.Catch, BodyId = lid, OtherBodyId = box, ContentsMass = contents }, "strengthCheckId");

    private static Task<CatchCheckInfo> Check(PlantedObjects objects, Guid check) => objects.Asked<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = check });

    private static CatchLine LineOf(CatchCheckInfo info, string name) => info.Lines.Single(line => line.Name == name);

    private static (string, string?) Word(CatchCheckInfo info, string name) => (LineOf(info, name).Verdict, LineOf(info, name).Reason);

    // The low side and the high side of one number. A side that nobody knows is NaN.
    private static (double Low, double High) Number(CatchCheckInfo info, string line, string name)
        => LineOf(info, line).Numbers.Single(number => number.Name == name) is var found ? (found.Low ?? double.NaN, found.High ?? double.NaN) : default;

    private static void Near(double wanted, double found, double tolerance) => Assert.True(Math.Abs(wanted - found) <= tolerance, $"{found} and not {wanted}");

    internal static async Task<Guid> Process(PlantedObjects objects, params Guid[] bodies)
    {
        var library = await objects.Asked<LibraryInfo>(new GetLibraryQuery());
        var print = await objects.Made(new AddDataSheetCommand { Sheet = library.Sheets.Single(sheet => sheet.Key == "desktop-print").Text }, "sheetId");
        foreach (var body in bodies)
            await Sent(objects, new SetBodyProcessCommand { BodyId = body, ProcessId = print, DownX = 0, DownY = 0, DownZ = -1 });
        return print;
    }

    internal static async Task Sent(PlantedObjects objects, Command command)
    {
        var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
    }

    // The numbers of docs/design/objects.md, section 3.4, for a lid that is printed full. Another person calculated them from the sizes that made the lid, and
    // the check reads the two solids.
    [NativeManifoldFact]
    public async Task The_Lid_Of_The_Lid_Step_Has_The_Numbers_Of_The_Sheet()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Made(objects);
        await Printed(objects, lid);
        await Printed(objects, box);
        var question = await Asked(objects, lid, box);
        var info = await Check(objects, question);

        Assert.Equal(("good", null), Word(info, CatchWords.Falls));
        Assert.Equal(("good", null), Word(info, CatchWords.Opens));
        Assert.Equal(("good", null), Word(info, CatchWords.Breaks));
        Assert.Equal(("good", null), Word(info, CatchWords.Gap));
        Assert.Equal(("depends", CatchWords.Load), Word(info, CatchWords.Contents));
        Assert.Equal("depends", info.Verdict);
        Near(0.4981, Number(info, CatchWords.Falls, CatchWords.Hold).Low, 0.0001);
        Near(0.18355, Number(info, CatchWords.Falls, CatchWords.Weight).High, 0.0001);
        Near(2.71, Number(info, CatchWords.Falls, CatchWords.Times).Low, 0.006);
        Near(12.37, Number(info, CatchWords.Falls, CatchWords.Slow).Low, 0.006);
        Near(6.19, Number(info, CatchWords.Falls, CatchWords.AtOnce).Low, 0.006);
        Near(0.0552, Number(info, CatchWords.Falls, CatchWords.FlatSpeed).Low, 0.0001);
        Near(0.0188, Number(info, CatchWords.Falls, CatchWords.DownSpeed).Low, 0.0001);
        Near(12.41, Number(info, CatchWords.Opens, CatchWords.OpeningForce).High, 0.006);
        Near(15.04, Number(info, CatchWords.Opens, CatchWords.ClosingForce).High, 0.006);
        Near(0.00453, Number(info, CatchWords.Breaks, CatchWords.Stretch).High, 0.000006);
        Near(23.60, Number(info, CatchWords.Contents, CatchWords.SureMass).Low, 0.01);
        Near(0.33, Number(info, CatchWords.Gap, CatchWords.DrawnPlay).Low, 1e-9);

        // The library gives no lightest plastic, so no speed is known from which the lid opens. A weighed lid gives it.
        Assert.Equal(double.NaN, Number(info, CatchWords.Falls, CatchWords.FlatSpeed).High);
        Assert.Equal([CatchWords.Layers, CatchWords.LibraryFriction, CatchWords.Process], info.Unverified);
        Assert.Contains("repeated-shake", info.NotCounted);
        await Sent(objects, new SetBodyMassCommand { BodyId = lid, Mass = "18.7174", MassLow = "18.7174", MassHigh = "18.7174", State = "measured", Source = "Written for the test." });
        info = await Check(objects, question);
        Near(1.128, Number(info, CatchWords.Falls, CatchWords.FlatSpeed).High, 0.001);
        Near(0.0552, Number(info, CatchWords.Falls, CatchWords.FlatSpeed).Low, 0.0001);
    }

    // The same section, with the errors of a home printer: the play can close by 0.41 or open to 1.07.
    [NativeManifoldFact]
    public async Task The_Errors_Of_The_Printer_Take_The_Good_Word_Away()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Made(objects);
        await Printed(objects, lid);
        await Printed(objects, box);
        var print = await Process(objects, lid, box);
        var question = await Asked(objects, lid, box);
        var info = await Check(objects, question);

        Assert.Equal(("depends", CatchWords.SidePlay), Word(info, CatchWords.Falls));
        Near(0.221, Number(info, CatchWords.Falls, CatchWords.Hold).Low, 0.001);
        Near(13.23, Number(info, CatchWords.Opens, CatchWords.OpeningForce).High, 0.01);
        Near(-0.41, Number(info, CatchWords.Gap, CatchWords.MadePlay).Low, 0.01);
        Near(1.07, Number(info, CatchWords.Gap, CatchWords.MadePlay).High, 0.01);
        Assert.Equal([CatchWords.LayerHeight, CatchWords.LibraryFriction], info.Unverified);

        // A lid that is printed on its side bends its layers apart, and the sheet has no value for that.
        await Sent(objects, new SetBodyProcessCommand { BodyId = lid, ProcessId = print, DownX = 1, DownY = 0, DownZ = 0 });
        Assert.Equal(("not-verified", CatchWords.LayersAcross), Word(await Check(objects, question), CatchWords.Falls));
    }

    // The check measures the arms and the bumps on the solids. The numbers that made them are the second way.
    [NativeManifoldFact]
    public async Task The_Check_Finds_The_Sizes_That_Made_The_Catch()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Made(objects, cut => cut with { HookLength = 2.4, ArmLength = 48, ArmWidth = 4.8, SlitWidth = 1.7, NotchLength = 3.4, NotchDepth = 1.45, BumpHeight = 1.05, BumpCrest = 0.5 });
        var shape = new CatchShape(await objects.Solid(lid), await objects.Solid(box), Vector3R.FromDoubles(1, 0, 0), default);

        Assert.Null(shape.Reason);
        Assert.True(shape is { HasArms: true, HasBumps: true });
        foreach (var (wanted, found) in new[] { (2.4, shape.Hook), (4.8, shape.Along), (48, shape.Length), (2.4, shape.Radius), (2.4, shape.Across), (1.05, shape.Bump), (0.5, shape.Crest), (0.33, shape.Play), (62.87, shape.LidWidth) })
            Near(wanted, found, 1e-4);
    }

    // The box starts at the origin in box-1.json, and here the middle of its free room is there.
    private static async Task<Guid> CutAt(PlantedObjects objects, Guid body, double[] block)
        => await objects.Cut(body, await objects.Block(block[0] - 53.2, block[1] - 53.2, block[2] - 33.2, block[3] - 33.2, block[4] - 17.4, block[5] - 17.4));

    // The places are the ones of box-1.json.
    public static TheoryData<string, string, double[]> Spoiled => new()
    {
        { "a hole through an arm", "lid", [30, 32, 4, 6, 30, 40] },
        { "a cut through an arm", "lid", [30, 31, 0, 8, 30, 40] },
        { "a cut that makes an arm thinner", "lid", [30, 40, 0, 2.5, 30, 40] },
        { "a hook that is gone", "lid", [0, 3.7, 0, 7.365, 30, 40] },
        { "the free end of an arm that is gone", "lid", [0, 20, 0, 7.365, 30, 40] },
        { "a hook that is too thin", "lid", [0, 3.58, 0, 7.365, 30, 40] },
        { "a slot behind the held end", "lid", [67.1, 68.1, -1, 25, 30, 40] },
        { "a window behind the held ends", "lid", [61.8, 75, 13.5, 52.9, 30, 40] },
        { "a bump that is gone", "box", [3.9, 6.5, 1.6, 2.7, 32.2, 34.92] },
        { "a lip that is gone", "box", [-1, 110, 0, 10, 34.92, 40] },
    };

    // Sizes that made the lid would give "good" for each of these.
    [NativeManifoldTheory]
    [MemberData(nameof(Spoiled))]
    public async Task A_Spoiled_Catch_Is_Never_Good(string what, string part, double[] block)
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Made(objects);
        await Printed(objects, lid);
        await Printed(objects, box);
        var question = await Asked(objects, lid, box);
        await CutAt(objects, part == "lid" ? lid : box, block);
        var info = await Check(objects, question);

        Assert.True((info.Verdict, LineOf(info, CatchWords.Falls).Verdict) == ("not-verified", "not-verified"), what + "\n" + Text(info));
        Assert.DoesNotContain(info.Lines, line => line.Verdict == "good" && line.Name != CatchWords.Gap);
    }

    private static string Text(CatchCheckInfo info) => string.Join("\n", info.Lines.Select(line
        => $"{line.Name} {line.Verdict} {line.Reason} " + string.Join(", ", line.Numbers.Select(number => $"{number.Name} {number.Low:0.#####}..{number.High:0.#####} {number.Unit}")))) + "\n" + string.Join(" ", info.Unverified);

    // Bumps of 0.1 are lower than the play of one side can be, so the arms can stay straight.
    // The notch of the finger comes near the held ends of the arms when the lid is shorter. It takes a third of the plate, and the lid step makes it.
    [NativeManifoldTheory]
    [InlineData(98)]
    [InlineData(90)]
    [InlineData(80)]
    public async Task The_Notch_Of_The_Finger_Takes_No_Word_Away(double length)
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Made(objects, length: length);
        await Printed(objects, lid);
        await Printed(objects, box);

        Assert.Equal(("good", null as string), Word(await Check(objects, await Asked(objects, lid, box)), CatchWords.Falls));
    }

    [NativeManifoldFact]
    public async Task Bumps_That_The_Arms_May_Never_Touch_Are_Not_Good()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Made(objects);
        await Printed(objects, lid);
        await Printed(objects, box);
        var question = await Asked(objects, lid, box);
        await CutAt(objects, await CutAt(objects, box, [3.9, 6.5, 1.7, 3, 32.4, 34.92]), [3.9, 6.5, 63.4, 64.7, 32.4, 34.92]);
        var info = await Check(objects, question);

        Assert.Equal(("depends", 0.0), (LineOf(info, CatchWords.Falls).Verdict, Number(info, CatchWords.Falls, CatchWords.Hold).Low));
    }

    [NativeManifoldFact]
    public async Task A_Value_That_Nobody_Gave_Is_Named()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Made(objects);
        var question = await Asked(objects, lid, box);
        async Task Says(string word, string reason) => Assert.Equal((word, reason), Word(await Check(objects, question), CatchWords.Falls));

        await Says("not-verified", CatchWords.NoMaterial);
        await Printed(objects, lid);
        await Says("not-verified", CatchWords.NoMaterial);
        await Printed(objects, box, null);
        await Says("depends", CatchWords.Filling);
        await Printed(objects, box, "5");
        await Says("depends", CatchWords.LowFilling);
        await Printed(objects, box);
        await Printed(objects, lid, null);
        await Says("depends", CatchWords.Filling);
        await Printed(objects, lid, "5");
        await Says("not-verified", CatchWords.LowFilling);

        await Printed(objects, lid);
        // A sheet of the box with values for a full part only says nothing of an unknown filling.
        var onlyFull = string.Join("\n", Pla.Split('\n').Where(line => !line.Contains("\"condition\":\"part\"", StringComparison.Ordinal))).Replace("\"version\": 1,", "\"version\": 2,", StringComparison.Ordinal);
        await Sent(objects, new SetBodyMaterialCommand { BodyId = box, MaterialId = await objects.Made(new AddDataSheetCommand { Sheet = onlyFull }, "sheetId") });
        await Says("depends", CatchWords.Filling);
        await Printed(objects, box);
        await objects.Made(new AddJointCommand { Kind = JointRecord.Planar, ParentBodyId = box, ParentFeatureId = box, ParentElement = "groove-x", ChildBodyId = lid, AsPlaced = true }, "jointId");
        await Says("not-verified", CatchWords.OtherJoint);
        await Sent(objects, new RemoveBodyCommand { BodyId = box });
        await Says("not-verified", CatchWords.NoBody);
    }

    // The sure mass of section 3.4 is 23.60 g.
    [NativeManifoldFact]
    public async Task The_Things_On_The_Lid_Have_Their_Word()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Made(objects);
        await Printed(objects, lid);
        await Printed(objects, box);
        var question = await Asked(objects, lid, box, "23");
        var info = await Check(objects, question);
        Assert.Equal((("good", null), "good"), (Word(info, CatchWords.Contents), info.Verdict));

        await Sent(objects, new SetStrengthCheckCommand { StrengthCheckId = question, CheckName = "Lid", Kind = StrengthCheckRecord.Catch, BodyId = lid, OtherBodyId = box, ContentsMass = "24" });
        info = await Check(objects, question);
        Assert.Equal((("depends", CatchWords.Load), ("good", null)), (Word(info, CatchWords.Contents), Word(info, CatchWords.Falls)));
    }
}
