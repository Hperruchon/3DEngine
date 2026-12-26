using System.Globalization;
using System.Text.Json;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Governance;
using Design.Tests.Geometry;
using static System.FormattableString;

namespace Design.Tests.Objects;

// Row B5.0 (TASK-1213): the good files of box 1 and of the hinge box, and their planted faults, in the program of today. The answers were
// calculated by two agents apart, before a line of the program saw a file. today.json holds each word that is not "good" today, with its reason and
// with the row that removes it, so a later row that changes a word changes this file too.
public sealed class ObjectFileTests
{
    private static readonly string[] Names = ["box-1", "hinge-box"];
    private static readonly string[] MeasuredKinds = ["volume", "size", "weight", "thinnest wall", "total gap", "gap", "distance", "tightening", HookTouches, LidStops, HookOverlap, WayOut, NoWayToBend, TurnFree, TurnContact, FarCorner, FrontPass, Balance, OnTable, Holds, Tips];

    // Row B5.2: the two places where a slide stops. CheckTravel finds each one to 0.001 mm, also when the sheet has more digits.
    private const string HookTouches = "way before a hook touches";
    private const string LidStops = "way before the lid stops";

    // Row B5.5: the catch of the lid.
    private const string HookOverlap = "overlap of a hook and its bump";
    private const string WayOut = "way out";
    private const string NoWayToBend = "overlap with no way to bend";
    private const double PlaceStep = 0.001;

    // Row B5.11: the turn of the lid of the hinge box.
    private const string TurnFree = "free";
    private const string TurnContact = "contact";
    private const string FarCorner = "farthest corner of a bit from the axis";
    private const string FrontPass = "nearest pass at the front wall";

    // Row B5.8: the numbers of the weight of the hinge box. A later row says the word.
    private const string Balance = "balance of the lid";
    private const string OnTable = "touches the table with no limit";
    private const string Holds = "moment that holds it";
    private const string Tips = "moment that tips it";
    private const double BitGrams = 6.73;
    private const double Filling = 0.25;

    // Row B5.8: the smallest bought part of each function: the part, the step that gives its size, and the size.
    private static readonly Dictionary<string, (string Part, string Step, string Shape, double Size)> Smallest = new()
    {
        ["bit in its pocket"] = ("bits", "six sides", "hexagon", 6.292),
        ["pin in the lid"] = ("pin", "pin", "rod", 2.986),
        ["pin in the base"] = ("pin", "pin", "rod", 2.986),
    };

    // Row B5.6: the lines of the catch.
    private const string CatchLines = "catch, ";
    private const string Sag = "sag of the lips";
    private const string Plate = "both parts on a plate of 256 x 256";

    private static readonly JsonElement Today = ObjectFile.Read("today");

    public static TheoryData<string, string> Faults()
    {
        var faults = new TheoryData<string, string>();
        foreach (var name in Names)
        {
            foreach (var fault in ObjectFile.Read(name).GetProperty("faults").EnumerateArray())
                faults.Add(name, fault.GetProperty("fault").GetString()!);
        }

        return faults;
    }

    [NativeManifoldTheory]
    [InlineData("box-1")]
    [InlineData("hinge-box")]
    public async Task A_Good_File_Has_The_Sizes_Of_The_Sheet_And_The_Known_Words_Of_Today(string name)
    {
        using var file = await ObjectFile.Made(name);

        var said = await Said.Of(file, name, null);

        await Compare(file, said, ObjectFile.Read(name).GetProperty("answers"), Later(name));
        Assert.Equal(Good(name), said.Lines);
        Assert.DoesNotContain(said.Lines, line => line.Contains("| fail |", StringComparison.Ordinal) || line.Contains("| refused |", StringComparison.Ordinal));
    }

    // A fault has the lines of its good file in each check that runs for it, less "gone", and the lines of today.json that are its own. The gaps of all the
    // parts are not here: for a fault, the check of the walls reads the parts of its answers only.
    [NativeManifoldTheory]
    [MemberData(nameof(Faults))]
    public async Task A_Planted_Fault_Gets_Its_Word_Or_Waits_For_A_Row(string name, string fault)
    {
        using var file = await ObjectFile.Made(name, fault);
        var entry = Entry(name, fault);
        var answers = entry.GetProperty("answers");
        var today = Today.GetProperty("faults").GetProperty(name).GetProperty(fault);
        var later = today.GetProperty("later");

        var said = await Said.Of(file, name, [.. answers.EnumerateArray().Select(answer => answer.GetProperty("name").GetString()!)]);

        await Compare(file, said, answers, later);
        Assert.Equal(Texts(today.GetProperty("lines")), said.Lines.Except(Good(name)));
        var gone = today.TryGetProperty("gone", out var list) ? Texts(list) : [];
        Assert.Equal(gone, Good(name).Where(line => line.Split(' ')[0] is var check && check != "gap" && answers.EnumerateArray().Select(answer => CheckOf(answer.GetProperty("name").GetString()!)).Append("fit").Contains(check)).Except(said.Lines));
        // The program of today does not know the word of these answers. It must say that, and never "free" or "complete".
        foreach (var answer in later.EnumerateObject().Select(answer => CheckOf(answer.Name)).Where(check => check is "travel" or "order"))
            Assert.Contains(said.Lines, line => line.StartsWith(answer, StringComparison.Ordinal));
    }

    // The files agree with each other and with the plan: when a row is done, no word waits for it any more.
    [Fact]
    public void Each_Word_That_Waits_Names_A_Row_That_Is_Not_Done()
    {
        List<string> problems = [];
        foreach (var name in Names)
        {
            var good = ObjectFile.Read(name);
            var words = Today.GetProperty("faults").GetProperty(name);
            problems.AddRange(good.GetProperty("faults").EnumerateArray().Select(fault => fault.GetProperty("fault").GetString()!)
                .Except(words.EnumerateObject().Select(fault => fault.Name)).Select(fault => $"{name}, {fault}: today.json does not say what the program says"));
            problems.AddRange(Unknown($"{name}, the good file", good.GetProperty("answers"), Later(name)));
            foreach (var fault in words.EnumerateObject())
                problems.AddRange(Unknown($"{name}, {fault.Name}", Entry(name, fault.Name).GetProperty("answers"), fault.Value.GetProperty("later")));
        }

        var rows = Names.SelectMany(name => Today.GetProperty("good").GetProperty(name).EnumerateArray().Select(line => line.GetProperty("removedBy"))
                .Concat(Later(name).EnumerateObject().Select(answer => answer.Value))
                .Concat(Today.GetProperty("faults").GetProperty(name).EnumerateObject().SelectMany(fault => fault.Value.GetProperty("later").EnumerateObject().Select(answer => answer.Value))))
            .Where(row => row.ValueKind != JsonValueKind.Null).Select(row => row.GetString()!).Distinct().ToList();
        var (all, done) = (UnusedGateTests.Rows(), UnusedGateTests.DoneRows());
        problems.AddRange(rows.Where(row => !all.Contains(row)).Select(row => $"{row} is not a row of the plan"));
        problems.AddRange(rows.Where(done.Contains).Select(row => $"{row} is done, and today.json still waits for it"));

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // An answer is compared today, or it waits for a row. It is never in the two, and never in none.
    private static IEnumerable<string> Unknown(string file, JsonElement answers, JsonElement later)
    {
        var names = answers.EnumerateArray().Select(answer => answer.GetProperty("name").GetString()!).ToList();
        var waits = later.EnumerateObject().Select(answer => answer.Name).ToList();
        return names.Where(answer => waits.Contains(answer) == IsMeasured(answer)).Select(answer => $"{file}: the answer \"{answer}\" is compared and waits, or none of the two")
            .Concat(waits.Except(names).Select(answer => $"{file}: no answer has the name \"{answer}\""));
    }

    // Row B5.0: an arm up to 2.4 mm thick counts as filled, and a thicker bar does not. Below a filling of 25 % nobody knows its stiffness.
    [NativeManifoldTheory]
    [InlineData(null)]
    [InlineData("10 %")]
    public async Task A_Thick_Bar_With_A_Low_Filling_Gets_No_Number(string? fault)
    {
        using var file = await ObjectFile.Made("thick-bar", fault);
        var good = ObjectFile.Read("thick-bar");
        double[] Numbers(string member) => [.. good.GetProperty("force").GetProperty(member).EnumerateArray().Select(number => number.GetDouble())];
        var (at, along, newtons) = (Numbers("at"), Numbers("along"), good.GetProperty("force").GetProperty("newtons").GetDouble());
        var held = Numbers("held");
        var face = await file.FaceAt("bar", held[0], held[1], held[2], held[3], held[4], held[5]);

        var info = await file.Asked<BendingInfo>(new CheckBendingQuery
        {
            BodyId = file.Body("bar"), HeldFeatureId = face.FeatureId, HeldElement = face.Element, HeldItemId = face.ItemId,
            X = at[0], Y = at[1], Z = at[2], Dx = along[0], Dy = along[1], Dz = along[2], ForceLow = newtons, ForceHigh = newtons,
        });

        Assert.Equal((60, 10, 10), (info.Bar!.Length, info.Bar.Width, info.Bar.Thickness));
        if (fault is null)
        {
            var bends = good.GetProperty("answers").EnumerateArray().Where(answer => answer.GetProperty("unit").GetString() == "mm").Select(answer => answer.GetProperty("value").GetDouble()).ToList();
            Assert.Equal(2, bends.Count);
            Assert.InRange(bends.Min(), info.BendLow!.Value, info.BendHigh!.Value);
            Assert.InRange(bends.Max(), info.BendLow.Value, info.BendHigh.Value);
            Assert.DoesNotContain(BendingWords.LowFilling, info.Reasons);
        }
        else
        {
            Assert.Equal(("not-verified", BendingWords.LowFilling), (info.Verdict, Assert.Single(info.Reasons)));
            Assert.Equal((null, null, null, null, null), (info.BendLow, info.BendHigh, info.StrainLow, info.StrainHigh, info.GoodForce));
        }
    }

    // The answers of the file against the numbers of the program. A number of a later row is not here: "later" names it.
    private static async Task Compare(ObjectFile file, Said said, JsonElement answers, JsonElement later)
    {
        // The words of the catch are for a box with no printer, and the answer about the plate gives the parts one. So the catch is first.
        foreach (var answer in answers.EnumerateArray().Where(answer => !later.TryGetProperty(answer.GetProperty("name").GetString()!, out _))
            .OrderBy(answer => !answer.GetProperty("name").GetString()!.StartsWith(CatchLines, StringComparison.Ordinal)))
        {
            var name = answer.GetProperty("name").GetString()!;
            if (name == "order")
            {
                Assert.Equal(answer.GetProperty("verdict").GetString() == "refused", said.Lines.Any(line => line.StartsWith("order | ", StringComparison.Ordinal)));
                continue;
            }

            if (name == Plate)
            {
                await PlateOf(file, answer.GetProperty("verdict").GetString()!);
                continue;
            }

            if (name == Sag)
            {
                await SagOf(file, answer.GetProperty("verdict").GetString()!);
                continue;
            }

            if (name.StartsWith(CatchLines, StringComparison.Ordinal))
            {
                var line = (await CatchOf(file)).Lines.SingleOrDefault(line => line.Name == name[CatchLines.Length..]);
                Assert.True(answer.GetProperty("verdict").GetString() == line?.Verdict, $"{name}: {line}");
                continue;
            }

            var (of, kind) = (name[..name.IndexOf(": ", StringComparison.Ordinal)], name[(name.IndexOf(": ", StringComparison.Ordinal) + 2)..]);
            var tolerance = answer.GetProperty("tolerance").GetDouble();
            void Near(double value, double measured) => Assert.True(Math.Abs(value - measured) <= tolerance, Invariant($"{name}: {measured}, and not {value}."));
            var value = answer.GetProperty("value");
            switch (kind)
            {
                case "volume":
                    Near(value.GetDouble(), file.Volumes[of]);
                    break;
                case "weight":
                    var density = (await file.Asked<MakingInfo>(new GetMakingQuery())).Materials.Single().Values.Single(entry => entry is { Key: "density", Condition: "full" });
                    Near(value.GetDouble(), file.Volumes[of] * double.Parse(density.Value!, CultureInfo.InvariantCulture) * 1e-9 * 9.81);
                    break;
                case "size":
                    var corners = (await file.Objects.Solid(file.Body(of))).Polygons.SelectMany(piece => piece.Vertices).ToList();
                    foreach (var (size, along) in value.EnumerateArray().Zip<JsonElement, Func<Design.Kernel.Vector3R, double>>([c => c.X.ToDouble(), c => c.Y.ToDouble(), c => c.Z.ToDouble()]))
                        Near(size.GetDouble(), corners.Max(along) - corners.Min(along));
                    break;
                case "thinnest wall":
                    var wall = said.Walls.Single(wall => wall.BodyId == file.Body(of));
                    Near(value.GetDouble(), wall.Thickness!.Value);
                    Assert.True(wall.Complete);
                    break;
                case HookTouches:
                    await EachHook(file, touch => Near(value.GetDouble(), touch.Touch));
                    break;
                case HookOverlap:
                    await EachHook(file, touch => Near(value.GetDouble(), touch.Overlap));
                    break;
                case WayOut:
                    Assert.True((await file.Asked<TravelInfo>(new CheckTravelQuery { JointId = file.Joint })).Free);
                    Near(value.GetDouble(), await End(file, "box", 1) + await End(file, "lid", -1));
                    break;
                case NoWayToBend:
                    // The width of the lid at its hooks less the free width between the crests of the two bumps.
                    Assert.Null((await file.Asked<TravelInfo>(new CheckTravelQuery { JointId = file.Joint })).Catches);
                    Assert.InRange(await Stop(file), 0.5, 0.6);
                    var bumps = PlanarBoolean.Intersect(await file.Objects.Solid(file.Body("box")), KernelSolid.Box(Guid.NewGuid(), 1, 100, 2).Translate(Vector3R.FromDoubles(5.2, 33.2, 33.6)))!;
                    var corners2 = bumps.Polygons.SelectMany(piece => piece.Vertices).Select(corner => corner.Y.ToDouble()).ToList();
                    Near(value.GetDouble(), 62.87 - (corners2.Where(y => y > 33.2).Min() - corners2.Where(y => y < 33.2).Max()));
                    break;
                case TurnFree:
                    var turn = await file.Asked<TravelInfo>(new CheckTravelQuery { JointId = file.Joint });
                    Assert.True(turn.Free);
                    Assert.Equal(value.EnumerateArray().Select(end => end.GetDouble()), [Degrees(turn.Lower), Degrees(turn.Upper)]);
                    break;
                case TurnContact:
                    var stop = await file.Asked<TravelInfo>(new CheckTravelQuery { JointId = file.Joint });
                    // 2-C: the front wall of the lid comes to a front bit. 2-D: the back edge of the lid goes into the base at once.
                    Assert.False(stop.Free);
                    Assert.StartsWith(value.GetDouble() > 0 ? "bits" : "base", file.PartOf(stop.FixedBodyId!.Value), StringComparison.Ordinal);
                    Near(value.GetDouble(), Degrees(stop.Contact!));
                    break;
                case FarCorner:
                    Near(value.GetDouble(), await Farthest(file));
                    break;
                case FrontPass:
                    // The inner side of the front wall is the end of the lid in a thin bar across that wall.
                    var wall2 = PlanarBoolean.Intersect(await file.Objects.Solid(file.Body("lid")), KernelSolid.Box(Guid.NewGuid(), 1, 4, 1).Translate(Vector3R.FromDoubles(40, 2, 25)))!;
                    Near(value.GetDouble(), (await Axis(file)).Y - wall2.Polygons.SelectMany(piece => piece.Vertices).Max(corner => corner.Y.ToDouble()) - await Farthest(file));
                    break;
                case LidStops:
                    foreach (var way in new[] { 110, 104.8 })
                    {
                        await Sent(file, new SetJointLimitsCommand { JointId = file.Joint, LowerDistance = 0, UpperDistance = way });
                        Assert.InRange(Math.Abs(value.GetDouble() - await Stop(file)), 0, PlaceStep);
                    }

                    break;
                case Balance:
                    var (back, up, _) = await Centre(file, "lid");
                    Near(value.GetDouble(), Math.Atan2(back, up) * 180 / Math.PI);
                    break;
                case OnTable:
                    // The lid turns away from the base. A corner starts at an angle from the vertical through the axis, and it is on the table at a height of zero.
                    var axis = await Axis(file);
                    Near(value.GetDouble(), (await file.Objects.Solid(file.Body("lid"))).Polygons.SelectMany(piece => piece.Vertices)
                        .Select(corner => (Y: corner.Y.ToDouble() - axis.Y, Z: corner.Z.ToDouble() - axis.Z)).Where(corner => Math.Sqrt((corner.Y * corner.Y) + (corner.Z * corner.Z)) > axis.Z)
                        .Min(corner => Math.Acos(-axis.Z / Math.Sqrt((corner.Y * corner.Y) + (corner.Z * corner.Z))) - Math.Atan2(corner.Y, corner.Z)) * 180 / Math.PI);
                    break;
                case Holds:
                    // About the lower back edge of the base, at y 36: the ten bits, and the base with the least filling.
                    var (fromAxis, _, base2) = await Centre(file, "base");
                    var edge = (await Axis(file)).Y - 36;
                    Near(value.GetDouble(), (10 * BitGrams * (36 - 18)) + (base2 * Filling * (fromAxis - edge)));
                    break;
                case Tips:
                    var (y, z, grams) = await Centre(file, "lid");
                    Near(value.GetDouble(), grams * ((await Axis(file)).Y - 36 + Math.Sqrt((y * y) + (z * z))));
                    break;
                default:
                    var lines = said.Fits[of].ToList();
                    Assert.NotEmpty(lines);
                    foreach (var line in lines)
                    {
                        Near(value.GetDouble(), kind == "tightening" ? -line.TotalGap!.Value : line.TotalGap!.Value);
                        Assert.Equal(answer.GetProperty("verdict").GetString() == "refused", line.Verdict == "refused");
                        if (answer.TryGetProperty("range", out var range))
                            Assert.Equal(kind == "tightening" ? (-range[1].GetDouble(), -range[0].GetDouble()) : (range[0].GetDouble(), range[1].GetDouble()), (line.Minimum, line.Maximum));
                        if (answer.TryGetProperty("sides", out var sides))
                        {
                            Near(sides[0].GetDouble(), line.SideGaps!.Min());
                            Near(sides[1].GetDouble(), line.SideGaps!.Max());
                        }
                    }

                    break;
            }
        }

        // The smallest bought parts come last: each is one more body in the place of the drawn one.
        var bought = answers.EnumerateArray().Where(answer => answer.TryGetProperty("bought", out _)).Select(answer => (Answer: answer, Name: answer.GetProperty("name").GetString()!)).ToList();
        var smallest = await file.WithSizes(bought.Select(entry => entry.Name.Split(": ")[0]).Select(of => Smallest[of] is var (part, step, shape, size) ? (of, part, step, shape, size) : default));
        foreach (var ((answer, name), line) in bought.Zip(smallest))
        {
            var tightening = name.EndsWith("tightening", StringComparison.Ordinal);
            var small = line.TotalGap!.Value;
            var least = answer.GetProperty("bought").EnumerateArray().Select(end => end.GetDouble()).ToList();
            Assert.Equal(tightening ? -least[0] : least[1], small, 1e-9);
        }
    }

    // The centre of the mass of a part, from the axis of the hinge: how far to the front, how far up, and the mass in grams when it is printed full.
    private static async Task<(double Front, double Up, double Grams)> Centre(ObjectFile file, string part)
    {
        var axis = await Axis(file);
        var mass = await file.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = file.Body(part) });
        return (axis.Y - mass.Centre.Y, mass.Centre.Z - axis.Z, mass.Volume * 1.24e-3);
    }

    // The box and the lid on the printer of the library, each on its floor. The two answers about the print share the sheet.
    private static async Task<Guid> PrintedOnFloor(ObjectFile file)
    {
        const string Key = "desktop-print";
        var held = (await file.Asked<DataSheetsInfo>(new GetDataSheetsQuery())).Sheets.SingleOrDefault(sheet => sheet.Sheet.Key == Key);
        if (held is not null)
            return held.Sheet.Id;
        var library = await file.Asked<LibraryInfo>(new GetLibraryQuery());
        var print = await file.Objects.Made(new AddDataSheetCommand { Sheet = library.Sheets.Single(sheet => sheet.Key == Key).Text }, "sheetId");
        foreach (var part in new[] { "box", "lid" })
            Assert.Null((await file.Objects.Session.Apply(new SetBodyProcessCommand { BodyId = file.Body(part), ProcessId = print, DownX = 0, DownY = 0, DownZ = -1 })).Error);
        return print;
    }

    private static async Task Sent(ObjectFile file, Command command) => Assert.Null((await file.Objects.Session.Apply(command with { CommandId = Guid.NewGuid() })).Error);

    private static async Task EachHook(ObjectFile file, Action<CatchTouch> check)
    {
        var hooks = (await file.Asked<TravelInfo>(new CheckTravelQuery { JointId = file.Joint })).Catches!;
        Assert.Equal(2, hooks.Count);
        Assert.All(hooks, check);
    }

    private static double Degrees(Design.Contracts.Joints.JointValue value) => Math.Round(Math.Atan2(value.Sin, value.Cos) * 180 / Math.PI, 9);

    // The axis of the hinge goes along x through the middle of the pin.
    private static async Task<(double Y, double Z)> Axis(ObjectFile file)
    {
        var corners = (await file.Objects.Solid(file.Body("pin"))).Polygons.SelectMany(piece => piece.Vertices).ToList();
        double Middle(Func<Vector3R, double> along) => (corners.Min(along) + corners.Max(along)) / 2;
        return (Middle(corner => corner.Y.ToDouble()), Middle(corner => corner.Z.ToDouble()));
    }

    private static async Task<double> Farthest(ObjectFile file)
    {
        var (y, z) = await Axis(file);
        var most = 0.0;
        foreach (var bit in file.Bodies("bits"))
        {
            most = (await file.Objects.Solid(bit)).Polygons.SelectMany(piece => piece.Vertices).Select(corner => (Y: corner.Y.ToDouble() - y, Z: corner.Z.ToDouble() - z))
                .Max(corner => Math.Max(most, Math.Sqrt((corner.Y * corner.Y) + (corner.Z * corner.Z))));
        }

        return most;
    }

    // The end of a part along x, or along -x.
    private static async Task<double> End(ObjectFile file, string part, int sign)
        => (await file.Objects.Solid(file.Body(part))).Polygons.SelectMany(piece => piece.Vertices).Max(corner => sign * corner.X.ToDouble());

    // The place where the slide of the file stops between its two limits.
    private static async Task<double> Stop(ObjectFile file)
    {
        var travel = await file.Asked<TravelInfo>(new CheckTravelQuery { JointId = file.Joint });
        Assert.False(travel.Free);
        return travel.Contact!.Distance;
    }

    // Row B7.2: box 1 printed on its floor. The two upper lips of the groove are in the air at the gap in height, and no value of the library gives their drop.
    // The upper side of the lid looks up, so it has no such line. The sides of the lid are across the plate.
    private static async Task SagOf(ObjectFile file, string word)
    {
        _ = await PrintedOnFloor(file);

        var info = await file.Asked<MakingCheckInfo>(new CheckMakingQuery());

        var lip = Assert.Single(info.Lines, line => line.SurfaceBodyId is not null);
        Assert.Equal((word, MakingReason.SurfaceInAir, file.Body("box"), new MissingValue(file.Body("box"), "lipDrop")), (lip.Verdict, lip.Reason, lip.SurfaceBodyId!.Value, Assert.Single(lip.Missing)));
        Assert.Contains(info.Lines, line => line.FitId == lip.FitId && line is { SurfaceBodyId: null, Reason: MakingReason.ValueMissing } && line.Missing.Any(missing => missing.Key == "layer"));
        Assert.Contains(info.Lines, line => line.Reason == MakingReason.PartsDecide && line.Best is { Low: > 0.25 and < 0.26 });
        Assert.Equal("not-verified", info.Verdict);
    }

    // Row B7.4: the two parts of box 1 on the plate that the case names, with its closed corner. The library has a plate for each printer, so a person types this one.
    private static async Task PlateOf(ObjectFile file, string word)
    {
        var print = await PrintedOnFloor(file);
        Assert.All((await file.Asked<MakingCheckInfo>(new CheckMakingQuery())).Parts, part => Assert.Equal(("not-verified", 5), (part.Plate.Verdict, part.Plate.Missing.Count)));
        foreach (var (key, value) in new[] { ("plateX", "256"), ("plateY", "256"), ("plateZ", "250"), ("cornerX", "18"), ("cornerY", "28") })
            Assert.Null((await file.Objects.Session.Apply(new SetDataValueCommand { SheetId = print, Key = key, Value = value, Unit = "mm", State = "typed", Source = "Test." })).Error);

        var parts = (await file.Asked<MakingCheckInfo>(new CheckMakingQuery())).Parts.ToDictionary(part => part.BodyId, part => part.Plate);

        Assert.Equal((word, word), (parts[file.Body("box")].Verdict, parts[file.Body("lid")].Verdict));
        Assert.Equal((106.4, 66.4, 104.8, 62.87), (Math.Round(parts[file.Body("box")].Length!.Value, 9), Math.Round(parts[file.Body("box")].Width!.Value, 9), Math.Round(parts[file.Body("lid")].Length!.Value, 9), Math.Round(parts[file.Body("lid")].Width!.Value, 9)));
    }

    // Row B5.6: the saved question about the catch of the lid, and its answer.
    private static async Task<CatchCheckInfo> CatchOf(ObjectFile file)
        => await file.Asked<CatchCheckInfo>(new CheckCatchQuery
        {
            StrengthCheckId = await file.Objects.Made(new AddStrengthCheckCommand { CheckName = "Catch", Kind = "catch", BodyId = file.Body("lid"), OtherBodyId = file.Body("box") }, "strengthCheckId"),
        });

    private static bool IsMeasured(string answer) => answer is "order" or Sag or Plate || answer.StartsWith(CatchLines, StringComparison.Ordinal) || MeasuredKinds.Any(kind => answer.EndsWith(": " + kind, StringComparison.Ordinal));

    private static string CheckOf(string answer) => answer switch
    {
        "order" => "order",
        _ when answer.EndsWith("thinnest wall", StringComparison.Ordinal) => "wall",
        _ when answer.StartsWith("slide:", StringComparison.Ordinal) || answer.StartsWith("hinge:", StringComparison.Ordinal) => "travel",
        _ => "fit",
    };

    private static JsonElement Entry(string name, string fault)
        => ObjectFile.Read(name).GetProperty("faults").EnumerateArray().Single(entry => entry.GetProperty("fault").GetString() == fault);

    private static JsonElement Later(string name) => Today.GetProperty("later").GetProperty(name);

    private static List<string> Good(string name) => [.. Today.GetProperty("good").GetProperty(name).EnumerateArray().Select(line => line.GetProperty("line").GetString()!)];

    private static List<string> Texts(JsonElement list) => [.. list.EnumerateArray().Select(text => text.GetString()!)];

    // What the checks say: the functions always, and each other check when one of the answers needs it. With no answers, each check runs. The check of a tool needs a
    // screw, and the two objects have none. Lines has each word that is not "good".
    private sealed record Said(ILookup<string, FitLine> Fits, IReadOnlyList<WallMeasure> Walls, IReadOnlyList<string> Lines)
    {
        public static async Task<Said> Of(ObjectFile file, string name, string[]? answers)
        {
            bool Asked(string check) => answers is null || answers.Any(answer => CheckOf(answer) == check);

            var fits = await file.Fits();
            List<string> lines = [.. Counted(fits.SelectMany(group => group.Where(line => line.Verdict != "good")
                .Select(line => $"fit | {group.Key} | {line.Verdict} | {line.Reason} | {(line.FitId is null ? $"{line.Contacts!.Count} contacts" : Number(line.TotalGap))}")))];
            IReadOnlyList<WallMeasure> walls = [];
            if (Asked("wall"))
            {
                var limits = ObjectFile.Read(name).GetProperty("limits");
                var info = await file.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery
                {
                    BodyIds = answers is null ? null : string.Join(',', answers.Where(answer => CheckOf(answer) == "wall").Select(answer => file.Body(answer.Split(':')[0]))),
                    WallRequirementId = await file.Objects.Limit(limits.GetProperty("wall").GetDouble()), GapRequirementId = await file.Objects.Limit(limits.GetProperty("gap").GetDouble()),
                });
                walls = info.Walls;
                lines.AddRange(Counted(info.Limits.SelectMany(limit => limit.Items.Where(item => item.Outcome != LimitCheck.Pass)
                    .Select(item => $"{limit.Measure} | {Part(file, item.BodyId)}{(item.BodyIdB is { } other ? " and " + Part(file, other) : "")} | {item.Outcome} | {Number(item.Value)}"))));
                lines.AddRange(walls.Where(wall => !wall.Complete).Select(wall => $"wall | {Part(file, wall.BodyId)} | not complete"));
            }

            if (Asked("screw") && (await file.Asked<ScrewChecksInfo>(new CheckScrewsQuery())).Screws.Count > 0)
                lines.Add("screw | a screw that the file does not have");
            if (Asked("order"))
            {
                var order = await file.Objects.Session.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());
                if (order.Result is not { Complete: true, Fault: null })
                {
                    // Each part that cannot leave, with the first body that stops it in each direction.
                    string First(IEnumerable<OrderBlock> blocks) => blocks.MinBy(block => block.Distance) is var first ? $"{first!.Direction} {Part(file, first.BodyId)} {Number(first.Distance)}" : "";
                    lines.AddRange(order.Result is not { } stuck ? [$"order | {order.Error!.Code}"] : Counted(stuck.Stuck.Select(part =>
                        $"order | {stuck.Outcome} | {string.Join(" and ", part.BodyIds.Select(id => Part(file, id)))} | {string.Join(", ", part.Blocks.GroupBy(block => block.Direction).Select(First))}")));
                    Assert.True(order.Result is null || order.Result.Stuck.Count > 0);
                }
            }

            if (Asked("travel"))
            {
                var travel = await file.Asked<TravelInfo>(new CheckTravelQuery { JointId = file.Joint });
                if (travel.Free != true)
                    lines.Add($"travel | contact at {(travel.Contact is { } at ? at.Distance != 0 ? Number(at.Distance) + " mm" : Number(Math.Atan2(at.Sin, at.Cos) * 180 / Math.PI) + " degrees" : "an unknown place")}");
            }

            return new(fits, walls, lines);
        }

        private static IEnumerable<string> Counted(IEnumerable<string> lines) => lines.GroupBy(line => line).Select(group => group.Count() == 1 ? group.Key : $"{group.Key} | {group.Count()} times");

        private static string Part(ObjectFile file, Guid body) => file.PartOf(body).Split(' ')[0];

        private static string Number(double? value) => value?.ToString("0.####", CultureInfo.InvariantCulture) ?? "no number";
    }
}
