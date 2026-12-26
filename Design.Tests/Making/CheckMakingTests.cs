using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Making;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Fits;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Making;

// ADR-0613 (row B7.2, TASK-1221): CheckMaking on parts of the Document. The answers are those of Design.Tests/Making/Cases.
public sealed class CheckMakingTests
{
    // A value of a test sheet.
    internal static string Value(string key, string number, string unit = "mm", string state = "typed", string? condition = null)
        => $"{{ \"key\": \"{key}\", \"value\": \"{number}\", \"unit\": \"{unit}\", {(condition is null ? "" : $"\"condition\": \"{condition}\", ")}\"state\": \"{state}\", \"source\": \"Test.\" }}";

    internal static string[] Grades(int bestInside, int worstInside, int bestOutside, int worstOutside, string state = "typed") =>
    [
        Value("gradeBestInside", $"{bestInside}", "1", state), Value("gradeWorstInside", $"{worstInside}", "1", state),
        Value("gradeBestOutside", $"{bestOutside}", "1", state), Value("gradeWorstOutside", $"{worstOutside}", "1", state),
    ];

    internal static string[] Grade(int grade) => Grades(grade, grade, grade, grade);

    private static string Sheet(string key, IEnumerable<string> values, string errors = "")
        => $"{{ \"format\": 1, \"family\": \"process\", \"key\": \"{key}\", \"version\": 1, \"name\": \"Test\", \"values\": [{string.Join(", ", values)}], \"errors\": [{errors}] }}";

    private static Task<Guid> Add(PlantedObjects objects, string sheet) => objects.Made(new AddDataSheetCommand { Sheet = sheet }, "sheetId");

    internal static Task<Guid> Own(PlantedObjects objects, params string[] values) => Add(objects, Sheet($"test-{Guid.NewGuid()}", values));

    private static async Task<Guid> Library(PlantedObjects objects, string key)
        => await Add(objects, (await objects.Asked<LibraryInfo>(new GetLibraryQuery())).Sheets.Single(sheet => sheet.Key == key).Text);

    internal static async Task Way(PlantedObjects objects, Guid body, Guid? process, (double X, double Y, double Z)? down = null)
        => Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBodyProcessCommand { BodyId = body, ProcessId = process, DownX = down?.X, DownY = down?.Y, DownZ = down?.Z })).Status);

    internal static async Task Material(PlantedObjects objects, params Guid[] bodies)
    {
        var sheet = (await objects.Asked<MakingInfo>(new GetMakingQuery())).Materials.FirstOrDefault()?.SheetId ?? await Library(objects, "pla-basic");
        foreach (var body in bodies)
            Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet })).Status);
    }

    // A groove along x with its two sides across y, and a lid in the middle of it, over its floor. The lid is the first body of the function.
    internal static async Task<(Guid Box, Guid Lid)> Slide(PlantedObjects objects, double groove, double lid, string function = FitRecord.SlideWide, double? low = null, double? high = null)
    {
        var box = await objects.Cut(await objects.Block(0, 20, 0, groove + 10, 0, 20), await objects.Block(-1, 21, 5, groove + 5, 5, 25));
        var (from, to) = (5 + ((groove - lid) / 2), 5 + ((groove + lid) / 2));
        var made = await objects.Block(0, 20, from, to, 6, 25);
        await CheckFitsTests.Fit(objects, function, low, high, await CheckFitsTests.Face(objects, made, 'y', -1, from), await CheckFitsTests.Face(objects, box, 'y', 1, 5),
            await CheckFitsTests.Face(objects, made, 'y', 1, to), await CheckFitsTests.Face(objects, box, 'y', -1, groove + 5));
        return (box, made);
    }

    private static async Task<(Guid Block, Guid Shaft)> Turn(PlantedObjects objects, double hole, double shaft, string function, double? low = null, double? high = null)
    {
        var block = await objects.Cut(await objects.Block(-20, 20, -20, 20, -10, 10), await objects.Bar(hole, 0, 0, -11, 11));
        var bar = await objects.Bar(shaft, 0, 0, -15, 15);
        await CheckFitsTests.Fit(objects, function, low, high, await RoundFitsTests.Round(objects, bar), await RoundFitsTests.Round(objects, block));
        return (block, bar);
    }

    private static Task<MakingCheckInfo> Asked(PlantedObjects objects, Guid? process = null, params Guid[] bodies)
        => objects.Asked<MakingCheckInfo>(new CheckMakingQuery { ProcessId = process, BodyIds = bodies.Length == 0 ? null : string.Join(',', bodies) });

    private static async Task<MakingLine> Line(PlantedObjects objects, Guid? process = null, params Guid[] bodies)
        => Assert.Single((await Asked(objects, process, bodies)).Lines);

    private static void Is(MakingLine line, string verdict, string? reason) => Assert.Equal((verdict, reason), (line.Verdict, line.Reason));

    private static readonly (double, double, double) Under = (0, 0, -1);

    // M7-1 to M7-4, M7-6 and M7-7: the sides of box 1, with each process.
    [NativeManifoldFact]
    public async Task The_Sides_Of_Box_1_Have_The_Words_Of_The_Cases()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Slide(objects, 63.2, 62.87);
        await Material(objects, box, lid);
        var (print, precise, common) = (await Library(objects, "desktop-print"), await Library(objects, "precise-machining"), await Library(objects, "common-machining"));
        await Way(objects, box, print, Under);
        await Way(objects, lid, print, Under);

        var one = MakingCase.Read("M7-1");
        var line = await Line(objects, await Own(objects, Grade(11)));
        one.Is("drawn gap", line.TotalGap);
        one.Is("made gap, low", line.Worst!.Low);
        one.Is("made gap, high", line.Worst.High);
        one.Is("answer", line.Verdict);
        one.Whole();
        Assert.Equal(line.Worst, line.Best);
        Assert.DoesNotContain(line.Sizes, size => size.Decides);

        var two = MakingCase.Read("M7-2");
        line = await Line(objects);
        two.Is("best gap, low", line.Best!.Low);
        two.Is("best gap, high", line.Best.High);
        two.Is("worst gap, low", line.Worst!.Low);
        two.Is("worst gap, high", line.Worst.High);
        two.Is("answer", line.Verdict);
        two.Is("permitted error of each size", line.Sizes[0].PermittedError);
        two.Is("permitted error of each size", line.Sizes[1].PermittedError);
        Assert.Equal((MakingReason.PartsDecide, null, true, true), (line.Reason, line.PermittedGap, line.Sizes[0].Decides, line.Sizes[1].Decides));
        Assert.Equal((lid, "outside", "IT9", "IT14", box, "inside"), (line.Sizes[0].BodyId, line.Sizes[0].Feature, line.Sizes[0].GradeBest, line.Sizes[0].GradeWorst, line.Sizes[1].BodyId, line.Sizes[1].Feature));
        line = await Line(objects, await Own(objects, Grade(12)));
        two.Is("gap with IT12 for best and worst, low", line.Worst!.Low);
        two.Is("gap with IT12 for best and worst, high", line.Worst.High);
        two.Is("answer with IT12 for best and worst", line.Verdict);
        two.Whole();
        Assert.Equal(MakingReason.OutOfRange, line.Reason);

        var three = MakingCase.Read("M7-3");
        line = await Line(objects, precise);
        three.Is("made gap, low", line.Worst!.Low);
        three.Is("made gap, high", line.Worst.High);
        three.Is("answer", line.Verdict);
        three.Whole();
        Assert.Null(line.Reason);

        var six = MakingCase.Read("M7-6");
        line = await Line(objects, common);
        six.Is("best gap, fine, low", line.Best!.Low);
        six.Is("best gap, fine, high", line.Best.High);
        six.Is("worst gap, medium, low", line.Worst!.Low);
        six.Is("worst gap, medium, high", line.Worst.High);
        six.Is("answer", line.Verdict);
        six.Whole();

        var seven = MakingCase.Read("M7-7");
        line = await Line(objects, precise, box);
        seven.Is("best gap, low", line.Best!.Low);
        seven.Is("best gap, high", line.Best.High);
        seven.Is("worst gap, low", line.Worst!.Low);
        seven.Is("worst gap, high", line.Worst.High);
        seven.Is("answer", line.Verdict);
        seven.Is("part that decides", Assert.Single(line.Sizes, size => size.Decides).BodyId == lid ? "lid" : "groove");
        seven.Whole();

        // The process of the question is for the groove only: a bought lid keeps its two limits.
        await Way(objects, lid, await Own(objects, Value("outsideLow", "-0.1"), Value("outsideHigh", "0")));
        line = await Line(objects, precise);
        Assert.Equal(("good", new MadeRange(-0.1, 0), null, "IT7"), (line.Verdict, line.Sizes[0].Worst, line.Sizes[0].GradeBest, line.Sizes[1].GradeBest));
    }

    [NativeManifoldFact]
    public async Task Sides_That_Are_Drawn_Too_Near_Are_Refused_For_Each_Printer()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Slide(objects, 63.2, 63.15);
        await Material(objects, box, lid);
        var print = await Library(objects, "desktop-print");
        await Way(objects, box, print, Under);
        await Way(objects, lid, print, Under);

        var line = await Line(objects);

        var test = MakingCase.Read("M7-4");
        test.Is("best gap, low", line.Best!.Low);
        test.Is("best gap, high", line.Best.High);
        test.Is("answer", line.Verdict);
        test.Whole();
        Assert.Equal((FitReason.TooTight, null, null), (line.DrawnReason, line.Sizes[0].PermittedError, line.PermittedGap));
    }

    // M7-5: the hole and its shaft have the band of the hole, also for a pair on the two sides of a band.
    [NativeManifoldTheory]
    [InlineData("fine, machined", FitRecord.SlideFine, 10, 9.983)]
    [InlineData("fine, printed", FitRecord.SlideFine, 10, 9.983)]
    [InlineData("wide, machined", FitRecord.SlideWide, 10, 9.83)]
    [InlineData("wide, printed", FitRecord.SlideWide, 10, 9.83)]
    [InlineData("two sides of a band, printed", FitRecord.SlideWide, 10.1, 9.93)]
    public async Task A_Shaft_In_A_Hole_Has_The_Band_Of_The_Hole(string name, string function, double hole, double shaft)
    {
        using var objects = new PlantedObjects();
        var (block, bar) = await Turn(objects, hole, shaft, function);
        await Material(objects, block, bar);
        var process = await Library(objects, name.EndsWith("printed", StringComparison.Ordinal) ? "desktop-print" : "precise-machining");
        await Way(objects, block, process, Under);
        await Way(objects, bar, process, Under);

        var line = await Line(objects);

        var test = MakingCase.Read("M7-5");
        test.Is(name + ": answer", line.Verdict);
        foreach (var answer in test.Names.Where(answer => answer.StartsWith(name, StringComparison.Ordinal) && !answer.EndsWith("answer", StringComparison.Ordinal)))
        {
            var range = answer.Contains("best", StringComparison.Ordinal) ? line.Best! : line.Worst!;
            test.Is(answer, answer.EndsWith("low", StringComparison.Ordinal) ? range.Low : range.High);
        }

        test.Whole([.. test.Names.Where(answer => !answer.StartsWith(name, StringComparison.Ordinal))]);
        Assert.Equal(("outside", "hole"), (line.Sizes[0].Feature, line.Sizes[1].Feature));
    }

    // The layers go across the axis of the hole, so its height has layers too, and no error of the sheet is for that.
    [NativeManifoldFact]
    public async Task A_Hole_That_Is_Printed_On_Its_Side_Has_No_Word()
    {
        using var objects = new PlantedObjects();
        var (block, bar) = await Turn(objects, 10, 9.83, FitRecord.SlideWide);
        await Material(objects, block, bar);
        var print = await Library(objects, "desktop-print");
        await Way(objects, block, print, (1, 0, 0));
        await Way(objects, bar, print, Under);

        Is(await Line(objects), "not-verified", MakingReason.Tilted);
    }

    // M7-30: the pin of the hinge box comes from a shop, with its two limits. The gap is the tightening with the other sign.
    [NativeManifoldFact]
    public async Task The_Pin_Of_The_Hinge_Box_Has_Its_Numbers_And_No_Word()
    {
        using var objects = new PlantedObjects();
        var (block, pin) = await Turn(objects, 2.989, 3, FitRecord.Press);
        await Material(objects, block);
        var test = MakingCase.Read("M7-30");
        await Way(objects, pin, await Add(objects, Sheet("pin-3", [Value("outsideLow", "-0.014"), Value("outsideHigh", "0")])));
        await Way(objects, block, await Own(objects, Grades(9, 11, 9, 11)));

        var line = await Line(objects);

        test.Is("tightening with IT9, low", -line.Best!.High);
        test.Is("tightening with IT9, high", -line.Best.Low);
        test.Is("tightening with IT11, low", -line.Worst!.High);
        test.Is("tightening with IT11, high", -line.Worst.Low);
        test.Is("answer of the making", line.Verdict);
        test.Is("answer of the drawing", line.DrawnVerdict);
        test.Is("drawn tightening, low", -(line.TotalGap - line.Sizes[0].Worst!.Low));
        test.Is("drawn tightening, high", -(line.TotalGap - line.Sizes[0].Worst!.High));
        test.Whole();
        Assert.Equal((FitReason.HoldNotCalculated, 0, null), (line.Reason, line.Missing.Count, line.PermittedGap));
    }

    // M7-20, the part of this row: a line with no process or with no material has no word, and it names what is missing.
    [NativeManifoldFact]
    public async Task A_Missing_Value_Is_Named_And_Gives_No_Word()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Slide(objects, 63.2, 62.87);
        var test = MakingCase.Read("M7-20");
        async Task Missing(string reason, params (Guid Body, string Key)[] keys)
        {
            var line = await Line(objects);
            Is(line, "not-verified", reason);
            Assert.Equal(keys.Select(key => new MissingValue(key.Body, key.Key)), line.Missing);
        }

        var line = await Line(objects);
        test.Is("no process: answer", (line.Verdict, line.Reason, line.Best) == ("not-verified", MakingReason.NoProcess, null) ? "not chosen" : line.Verdict);
        await Missing(MakingReason.NoProcess, (box, "process"), (lid, "process"), (lid, "material"), (box, "material"));

        var precise = await Own(objects, Grade(7));
        await Way(objects, box, precise);
        await Way(objects, lid, precise);
        await Material(objects, box);
        line = await Line(objects);
        test.Is("no material: answer", line.Verdict);
        test.Is("no material: value that is missing", Assert.Single(line.Missing).Key);
        // The numbers are there, and the word is not.
        Assert.Equal((lid, true), (line.Missing[0].BodyId, line.Worst is not null));
        test.Whole([.. test.Names.Where(name => name.StartsWith("box 1", StringComparison.Ordinal))]);

        await Material(objects, lid);
        Is(await Line(objects), "good", null);

        // A sheet with one value less, with a value for another case, with an unknown one, and with no error for the size.
        async Task With(params string[] values) => await Way(objects, lid, await Own(objects, values));
        await With(Grade(7)[..3]);
        await Missing(MakingReason.ValueMissing, (lid, "gradeWorstOutside"));
        await With([.. Grade(7)[..3], Value("gradeWorstOutside", "7", "1", "typed", "another nozzle")]);
        await Missing(MakingReason.ValueMissing, (lid, "gradeWorstOutside"));
        await With([.. Grade(7)[..3], "{ \"key\": \"gradeWorstOutside\", \"unit\": \"1\", \"state\": \"unknown\", \"source\": \"Test.\" }"]);
        await Missing(MakingReason.ValueMissing, (lid, "gradeWorstOutside"));
        await Way(objects, lid, await Add(objects, Sheet("lines", Grade(7),
            "{ \"feature\": \"outside\", \"sizeFrom\": \"3\", \"sizeTo\": \"63\", \"low\": \"0.01\", \"high\": \"0.01\", \"unit\": \"mm\", \"state\": \"typed\", \"source\": \"Test.\" }")));
        await Missing(MakingReason.ValueMissing, (lid, "error for this size"));

        // The library knows no error for these three. A print has a side on the plate that nobody typed (row B7.3).
        await Way(objects, lid, await Library(objects, "bought"));
        await Missing(MakingReason.ValueMissing, (lid, "outsideLow"), (lid, "outsideHigh"));
        await With(Value("outsideLow", "0.02"), Value("outsideHigh", "0.01"));
        await Missing(MakingReason.ValueMissing, (lid, "outsideLow"));
        await With([.. Grade(7), Value("minWall", "1.2")]);
        Is(await Line(objects), "good", null);
        Assert.True((await Asked(objects, null, lid)).Parts.Single().PlateFace is { Calculated: true, Face: not null });

        // Limits that exist only with a condition: the grades do not take their place.
        await With([.. Grade(7), Value("outsideLow", "0.18", "mm", "measured", "black PETG"), Value("outsideHigh", "0.2", "mm", "measured", "black PETG")]);
        await Missing(MakingReason.ValueMissing, (lid, "outsideLow"), (lid, "outsideHigh"));

        // The states: a value that waits for a second reader, and a guess.
        await With(Grades(7, 7, 7, 7, "unconfirmed"));
        await Missing(MakingReason.NotConfirmed);
        await With(Grades(7, 7, 7, 7, "supposed"));
        Is(await Line(objects), "depends", MakingReason.Guessed);
    }

    // A bought part has a sheet that says only limits, and it needs no material. A sheet of a printer with a typed limit, with an unknown one beside the
    // measured ones, or with a class is not the sheet of a bought part.
    [NativeManifoldFact]
    public async Task A_Limit_In_The_Sheet_Of_A_Process_Does_Not_Make_A_Bought_Part()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Slide(objects, 63.2, 62.87);
        var other = await Own(objects, Grade(8));
        await Way(objects, box, await Own(objects, Grade(7)), Under);
        await Material(objects, box);
        string[] Limits(string state) => [Value("outsideLow", "-0.01", "mm", state), Value("outsideHigh", "0.01", "mm", state)];
        const string unknown = "{ \"key\": \"insideLow\", \"unit\": \"mm\", \"state\": \"unknown\", \"source\": \"Test.\" }";

        foreach (var (values, bought) in new (string[] Values, bool Bought)[]
        {
            (Limits("typed"), true),
            ([.. Limits("typed"), unknown], true),
            ([.. Limits("typed"), Value("layer", "0.2")], false),
            ([.. Limits("typed"), Value("gradeBestInside", "7", "1")], false),
            ([.. Limits("measured"), unknown], false),
        })
        {
            await Way(objects, lid, await Own(objects, values), Under);
            var line = await Line(objects);
            Is(line, bought ? "good" : "not-verified", bought ? null : MakingReason.ValueMissing);
            Assert.Equal(bought ? [] : [new MissingValue(lid, "material")], line.Missing);

            // The other process of the question takes the place of a process, and not of a bought part.
            Assert.Equal(bought, Assert.Single((await Line(objects, other)).Sizes, size => size.BodyId == lid).ProcessId != other);
        }
    }

    // The word again from the drawing: the two parts are drawn at the ends of their errors, and CheckFits gives the word of each of these pairs. The gap
    // of the best and of the worst parts is what CheckFits measures.
    [NativeManifoldTheory]
    [InlineData(0.33, "good")]
    [InlineData(0.24, "depends")]
    public async Task The_Word_Is_The_One_Of_The_Parts_Drawn_At_Their_Limits(double drawn, string word)
    {
        const double groove = 40, best = 0.039 / 2, worst = 0.16 / 2;
        using var objects = new PlantedObjects();
        var (box, lid) = await Slide(objects, groove, groove - drawn, FitRecord.SlideWide, 0.16, 0.5);
        await Material(objects, box, lid);
        var process = await Own(objects, Grades(8, 11, 8, 11));
        await Way(objects, box, process);
        await Way(objects, lid, process);
        var line = await Line(objects);

        async Task<FitLine> At(double error)
        {
            using var made = new PlantedObjects();
            await Slide(made, groove + error, groove - drawn - error, FitRecord.SlideWide, 0.16, 0.5);
            return Assert.Single((await CheckFitsTests.Check(made)).Lines);
        }

        var (small, large, finest, widest) = (await At(-worst), await At(worst), await At(-best), await At(best));
        Assert.Equal(word, line.Verdict);
        Assert.Equal(word == "good", small.Verdict == "good" && large.Verdict == "good");
        Assert.Equal(("good", "good"), (finest.Verdict, widest.Verdict));
        foreach (var (mine, theirs) in new[] { (line.Worst!.Low, small), (line.Worst.High, large), (line.Best!.Low, finest), (line.Best.High, widest) })
            Assert.Equal(theirs.TotalGap!.Value, mine, 0.000001);
    }

    // A gap in height, a gap across a turned part, and the surfaces of the gap that hang. The planted fault is the same part with its other side down.
    [NativeManifoldFact]
    public async Task A_Print_Has_A_Word_Only_Across_Its_Layers_And_A_Line_For_A_Surface_In_The_Air()
    {
        using var objects = new PlantedObjects();
        // A slot along x whose lower lip and upper lip are across z.
        var box = await objects.Cut(await objects.Block(0, 20, 0, 20, 0, 20), await objects.Block(-1, 21, 5, 21, 8, 12));
        var tongue = await objects.Block(0, 20, 6, 30, 8.07, 11.93);
        await CheckFitsTests.Fit(objects, FitRecord.SlideWide, await CheckFitsTests.Face(objects, tongue, 'z', -1, 8.07), await CheckFitsTests.Face(objects, box, 'z', 1, 8),
            await CheckFitsTests.Face(objects, tongue, 'z', 1, 11.93), await CheckFitsTests.Face(objects, box, 'z', -1, 12));
        await Material(objects, box, tongue);
        var print = await Own(objects, [.. Grade(7), Value("layer", "0.2")]);
        await Way(objects, box, print, (0, -1, 0));
        await Way(objects, tongue, print, (0, 0, -1));

        var line = Assert.Single((await Asked(objects)).Lines);
        Is(line, "not-verified", MakingReason.ValueMissing);
        Assert.Equal([new MissingValue(tongue, "firstLayer")], line.Missing);

        // The upper lip of the box hangs over its slot. The lower side of the tongue is on the plate, so it does not hang.
        await Way(objects, box, print, Under);
        var info = await Asked(objects);
        Assert.Equal(("not-verified", 2), (info.Verdict, info.Lines.Count));
        Is(info.Lines[1], "not-verified", MakingReason.SurfaceInAir);
        Assert.Equal((box, new MissingValue(box, "lipDrop")), (info.Lines[1].SurfaceBodyId!.Value, Assert.Single(info.Lines[1].Missing)));

        // With a typed drop the line needs what the gap needs, and then it has the word of the gap.
        info = await Asked(objects, await Own(objects, [.. Grade(7), Value("layer", "0.2"), Value("lipDrop", "0")]));
        Is(info.Lines[1], "not-verified", MakingReason.ValueMissing);
        Assert.Equal(["firstLayer", "firstLayer"], info.Lines[1].Missing.Select(value => value.Key));
        info = await Asked(objects, await Own(objects, [.. Grade(7), Value("layer", "0.2"), Value("firstLayer", "0.2"), Value("lipDrop", "0")]));
        Is(info.Lines[1], info.Lines[0].Verdict, info.Lines[0].Reason);
        Assert.Equal([0.2], info.Lines[0].PrintedGaps);

        // The two parts with their side down: the errors are for this gap. A turn of 0.6 degrees is a tilt.
        await Way(objects, box, print, (1, 0, 0));
        await Way(objects, tongue, print, (0, 1, 0));
        Is(Assert.Single((await Asked(objects)).Lines), "good", null);
        await Way(objects, tongue, print, (0, 1, 0.01));
        Is(Assert.Single((await Asked(objects)).Lines), "not-verified", MakingReason.Tilted);

        // The direction follows the part: the body turns, and its down turns with it.
        await Way(objects, tongue, print, (0, 1, 0));
        await objects.Made(new RotateCommand { BodyId = tongue, Qw = 1, Qx = 0, Qy = 0, Qz = 0 });
        Is(Assert.Single((await Asked(objects)).Lines), "good", null);
    }

    // What the making cannot change stays without a word: a drawing with a fault, a function with no gap, and a contact with no function.
    [NativeManifoldFact]
    public async Task A_Line_With_No_Gap_Of_The_Making_Has_No_Word()
    {
        using var objects = new PlantedObjects();
        var floor = await objects.Block(0, 20, 0, 20, 0, 10);
        var cube = await objects.Block(5, 15, 5, 15, 10, 20);
        var other = await objects.Block(40, 50, 0, 10, 0, 10);
        var info = await Asked(objects);
        Is(Assert.Single(info.Lines), "not-verified", MakingReason.Drawing);
        await CheckFitsTests.Fit(objects, FitRecord.Rest, await CheckFitsTests.Face(objects, cube, 'z', -1, 10), await CheckFitsTests.Face(objects, floor, 'z', 1, 10));
        info = await Asked(objects);
        Assert.Contains(info.Lines, line => line is { Function: FitRecord.Rest, Reason: MakingReason.NoRule, DrawnVerdict: "good" });
        Assert.All(info.Lines, line => Assert.Equal("not-verified", line.Verdict));
        Assert.Equal("not-verified", info.Verdict);
        Assert.Empty((await Asked(objects, null, other)).Lines);
        Assert.Equal("not-verified", (await Asked(objects, null, other)).Verdict);
    }

    [NativeManifoldFact]
    public async Task An_Unknown_Body_Or_Process_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var (box, _) = await Slide(objects, 20, 19.8);
        var material = await Library(objects, "pla-basic");
        async Task<string?> Code(string? bodies, Guid? process) => (await objects.Session.Query<MakingCheckInfo>(new CheckMakingQuery { BodyIds = bodies, ProcessId = process })).Error?.Code;

        Assert.Equal("E-DATA-NOT-FOUND", await Code(null, Guid.NewGuid()));
        Assert.Equal("E-DATA-SHEET-INVALID", await Code(null, material));
        Assert.NotNull(await Code(Guid.NewGuid().ToString(), null));
        Assert.Null(await Code(box.ToString(), null));
    }
}
