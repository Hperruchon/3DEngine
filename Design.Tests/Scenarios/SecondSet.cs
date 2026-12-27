using System.Globalization;
using System.Text.Json;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Objects;

namespace Design.Tests.Scenarios;

// Row B5.9 (TASK-1702, TASK-1710): the later sets of the big stop 1 of the boxes. A fresh agent wrote the answers of each set before the first run and before
// it read the calculation. Each answer has a word, the parts and a number. A number passes at 0.01 mm at most. A fault passes only with its word "refused": "not-verified"
// is a fault that nobody found. The lines of the other words are shown too, so a person sees what a good object shows.
internal static class SecondSet
{
    public static readonly string[] Files = ["box-1-set-2", "hinge-box-set-2", "box-1-set-3", "hinge-box-set-3"];

    // The parts that a wrong answer must name. They come from the texts "how" of set 2. A later set gives them in its answer.
    private static readonly Dictionary<string, string> WrongParts = new()
    {
        ["1-A"] = "box, lid", ["1-B"] = "box, lid", ["1-C"] = "box, lid", ["1-D"] = "box", ["1-E"] = "box, lid", ["1-F"] = "box, lid",
        ["2-A"] = "base, bits", ["2-B"] = "bits, lid", ["2-C"] = "bits, lid", ["2-D"] = "base, lid", ["2-E"] = "lid, pin", ["2-F"] = "base, pin",
    };

    // The smallest bought part of a function: the part, the step that gives its size, and the size in mm (objects.md, section 5.2).
    private static readonly Dictionary<string, (string Part, string Step, string Shape, double Size)> Smallest = new()
    {
        ["bit in its pocket"] = ("bits", "six sides", "hexagon", 6.292),
        ["pin in the lid"] = ("pin", "pin", "rod", 2.986),
        ["pin in the base"] = ("pin", "pin", "rod", 2.986),
    };

    // One answer: what the set expects and what the program says. The numbers are in mm, degrees, mm3 or N.
    public sealed record Judged(string Name, string Word, string? Said, double[] Numbers, double[] Found, double Tolerance, string? Parts, string? Named)
    {
        public bool Passed => Word == Said && (Parts is null || Parts == Named)
            && Numbers.Length == Found.Length && Numbers.Zip(Found).All(pair => Math.Abs(pair.First - pair.Second) <= Tolerance);

        public override string ToString()
            => $"{(Passed ? "pass" : "FAIL")}  {Name}: {Shown(Word, Numbers, Parts)}{(Passed ? "" : $"; the program says {Shown(Said ?? "nothing", Found, Named)}")}";

        private static string Shown(string word, double[] numbers, string? parts)
            => $"{word}{(parts is null ? "" : $" [{parts}]")} {string.Join(" to ", numbers.Select(Text))}".TrimEnd();
    }

    public static IReadOnlyList<string> Faults(string name) => [.. ObjectFile.Read(name).GetProperty("faults").EnumerateArray().Select(fault => fault.GetProperty("fault").GetString()!)];

    // The program scenario-run: the good object, then its faults, as the set draws them. The code is 0 when each answer passes and 1 when one fails.
    // With "commands", only the variants that the two lid commands can make, made by them: it is a second line and never corrects the first one.
    public static async Task<int> Run(string name, bool commands, string? only, TextWriter output)
    {
        var (missed, faults) = (0, Faults(name).Prepend(null).Where(fault => (!commands || ObjectFile.ByCommands(name, fault)) && (only is null || only == (fault ?? "good"))).ToList());
        foreach (var fault in faults)
        {
            var (judged, other) = await Judge(name, fault, commands);
            missed += judged.All(answer => answer.Passed) ? 0 : 1;
            output.WriteLine($"{name}, {fault ?? "the good object"}{(commands ? ", made by the lid commands" : "")}");
            foreach (var line in judged)
                output.WriteLine($"  {line}");
            foreach (var line in other)
                output.WriteLine($"  shows: {line}");
        }

        output.WriteLine($"{name}: {faults.Count} objects, {missed} with a wrong answer");
        return missed == 0 && faults.Count > 0 ? 0 : 1;
    }

    // The answers of the good object or of one fault, and each line of the checks that is not "good". The question of the catch comes first: a part gets a
    // printer for the later ones. The smallest bought parts come last: they stay in the document, so the other lines come from a new one.
    public static async Task<(List<Judged> Answers, List<string> Other)> Judge(string name, string? fault, bool commands = false)
    {
        var read = ObjectFile.Read(name);
        var source = fault is null ? read : read.GetProperty("faults").EnumerateArray().Single(entry => entry.GetProperty("fault").GetString() == fault);
        using var file = await ObjectFile.Made(name, fault, commands);
        List<Judged> judged = [];
        Dictionary<string, Guid> ids = [];
        var answers = source.GetProperty("answers").EnumerateArray().ToList();
        foreach (var answer in answers.OrderBy(answer => answer.TryGetProperty("bought", out _) ? 4 : Order(answer.GetProperty("name").GetString()!)))
            judged.Add(await Answer(file, read.GetProperty("limits"), ids, answer, fault, commands));
        using var other = await ObjectFile.Made(name, fault, commands);
        return (judged, await Other(other, read.GetProperty("limits"), []));
    }

    // The last digits of ten equal gaps are not equal.
    private static double Rounded(double? gap) => Math.Round(gap ?? double.NaN, 6);

    private static int Order(string name) => name.StartsWith("catch, ", StringComparison.Ordinal) ? 0 : name.StartsWith("sag", StringComparison.Ordinal) ? 1 : name.StartsWith("both", StringComparison.Ordinal) ? 3 : 2;

    private static async Task<Judged> Answer(ObjectFile file, JsonElement limits, Dictionary<string, Guid> ids, JsonElement answer, string? fault, bool commands)
    {
        var name = answer.GetProperty("name").GetString()!;
        // "drawn" is the word for a catch that the set draws: the checks know only the catch of the lid commands (ADR-0859).
        var word = !commands && answer.TryGetProperty("drawn", out var drawn) ? drawn.GetString()! : answer.TryGetProperty("verdict", out var verdict) ? verdict.GetString()! : "good";
        var wanted = answer.TryGetProperty("value", out var value) ? Numbers(value) : [];
        var bought = answer.TryGetProperty("bought", out var range) ? Numbers(range) : [];
        // A right number is right to 0.01 mm at most, and a volume or a weight has the tolerance of its answer.
        var tolerance = answer.TryGetProperty("tolerance", out var typed) ? typed.GetDouble() : 0;
        var colon = name.IndexOf(": ", StringComparison.Ordinal);
        var (of, kind) = colon < 0 ? (name, "") : (name[..colon], name[(colon + 2)..]);
        var parts = word != "refused" ? null : answer.TryGetProperty("parts", out var wrong) ? wrong.GetString() : WrongParts[fault!];
        Judged Said(string? said, double[] found, IEnumerable<Guid?>? named = null) => new(name, word, said, [.. wanted, .. bought], found, tolerance, parts,
            named is null ? null : string.Join(", ", named.OfType<Guid>().Select(body => file.PartOf(body).Split(' ')[0]).Distinct().Order(StringComparer.Ordinal)));

        if (name.StartsWith("catch, ", StringComparison.Ordinal))
            return Said((await Catch(file, ids)).Lines.SingleOrDefault(line => line.Name == name["catch, ".Length..])?.Verdict, []);
        switch (name)
        {
            case "order":
                var order = await file.Objects.Session.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());
                var stuck = order.Result?.Stuck ?? [];
                // Each part that cannot leave is stuck, the parts behind a closed one too. The closed part is the one that one other part stops in each direction.
                var closed = stuck.Where(part => part.Blocks.Select(block => block.BodyId).Distinct().Count() == 1);
                return Said(order.Result is { } done ? Of(done.Complete || done.Outcome != LimitCheck.Pass ? done.Outcome : "undecided") : null, [],
                    closed.SelectMany(part => part.BodyIds.Concat(part.Blocks.Select(block => block.BodyId))).Select(body => (Guid?)body));
            case "sag of the lips":
                await Print(file);
                var lines = (await file.Asked<MakingCheckInfo>(new CheckMakingQuery())).Lines.Where(line => line.SurfaceBodyId is not null).ToList();
                return Said(lines.Count == 1 && lines[0].SurfaceBodyId == file.Body("box") ? lines[0].Verdict : null, []);
            case "both parts on a plate of 256 x 256":
                var print = await Print(file);
                foreach (var (key, size) in new[] { ("plateX", "256"), ("plateY", "256"), ("plateZ", "250"), ("cornerX", "18"), ("cornerY", "28") })
                    await file.Objects.Session.Apply(new SetDataValueCommand { SheetId = print, Key = key, Value = size, Unit = "mm", State = "typed", Source = "Test." });
                return Said(string.Join(", ", (await file.Asked<MakingCheckInfo>(new CheckMakingQuery())).Parts.Select(part => part.Plate.Verdict).Distinct()), []);
        }

        switch (kind)
        {
            case "volume":
                return Said(word, [file.Volumes[of]]);
            case "weight":
                var density = (await file.Asked<MakingInfo>(new GetMakingQuery())).Materials.Single().Values.Single(line => line is { Key: "density", Condition: "full" }).Value;
                return Said(word, [double.Parse(density!, CultureInfo.InvariantCulture) * file.Volumes[of] * 1e-9 * 9.81]);
            case "thinnest wall":
                var walls = await Walls(file, limits, ids);
                var wall = walls.Walls.Single(line => line.BodyId == file.Body(of));
                var items = walls.Limits.Where(limit => limit.Measure == LimitCheck.Wall).SelectMany(limit => limit.Items).Where(item => item.BodyId == wall.BodyId).ToList();
                return Said(items.Count == 0 ? null : Of(items.Select(item => item.Outcome).MaxBy(Rank)!), wall.Complete ? [wall.Thickness ?? double.NaN] : [], [wall.BodyId]);
            case "way out":
                var travel = await Travel(file);
                return Said(travel.Free == true ? "good" : travel.Contact is null ? "not-verified" : "refused", [await End(file, "box", true) - await End(file, "lid", false)]);
            case "overlap of a hook and its bump":
            case "way before a hook touches":
                var way = await Travel(file);
                if (way.Shallow is { } passed)
                    return Said("not-verified", [.. passed.Select(touch => Rounded(kind[0] == 'o' ? touch.Depth : touch.From)).Distinct()]);
                var hooks = (way.Catches ?? []).Select(hook => kind[0] == 'o' ? hook.Overlap : hook.Touch).ToList();
                return Said(hooks.Count == 2 ? "good" : null, [.. hooks.Distinct()]);
            case "way before the lid stops":
                var stop = await Travel(file);
                return Said(stop.Free switch { true => "good", null => "not-verified", _ => "refused" }, stop.Contact is null ? [] : [stop.Contact.Distance], [stop.MovingBodyId, stop.FixedBodyId]);
            case "contact":
            case "free":
                var turn = await Travel(file);
                return Said(turn.Contact is not null ? "refused" : turn.Free == true ? "good" : "not-verified",
                    kind == "free" ? [Degrees(turn.Lower), Degrees(turn.Upper)] : turn.Contact is null ? [] : [Degrees(turn.Contact)], [turn.MovingBodyId, turn.FixedBodyId]);
        }

        // A function of two faces. Each place of it must give the same answer, and so must the smallest bought part.
        var sign = kind == "tightening" ? -1 : 1;
        var fits = (await file.Fits())[of].ToList();
        var small = bought.Length > 0 && Smallest.TryGetValue(of, out var part) ? await file.WithSizes([(of, part.Part, part.Step, part.Shape, part.Size)]) : [];
        double[] all = [.. fits.Select(line => sign * Rounded(line.TotalGap)).Distinct()];
        double[] ends = [.. fits.Take(1).Concat(small).Select(line => sign * (line.TotalGap ?? double.NaN)).Order()];
        return Said(string.Join(", ", fits.Concat(small).Select(line => line.Verdict).Distinct()), bought.Length > 0 ? [.. all, .. ends] : all, fits.SelectMany(line => new[] { line.BodyIdA, line.BodyIdB }));
    }

    // Each line that is not "good", of the checks that the window asks on the object.
    private static async Task<List<string>> Other(ObjectFile file, JsonElement limits, Dictionary<string, Guid> ids)
    {
        List<string> lines = [.. file.Differences];
        foreach (var fit in (await file.Asked<FitsCheckInfo>(new CheckFitsQuery())).Lines.Where(line => line.Verdict != "good").GroupBy(line => (Name: line.FitId is null ? "no function" : file.FunctionOf(line), line.Verdict, line.Reason, TotalGap: line.TotalGap is null ? null : (double?)Rounded(line.TotalGap))))
            lines.Add($"fit, {fit.Key.Name}, {fit.Key.Verdict}, {fit.Key.Reason}, {(fit.Key.TotalGap is { } gap ? Text(gap) : "no gap")}, {fit.Count()} times");
        foreach (var limit in (await Walls(file, limits, ids)).Limits)
            foreach (var item in limit.Items.Where(item => item.Outcome != LimitCheck.Pass).GroupBy(item => (A: file.PartOf(item.BodyId).Split(' ')[0], B: item.BodyIdB is { } other ? file.PartOf(other).Split(' ')[0] : "", item.Outcome, item.Value)))
                lines.Add($"{limit.Measure}, {item.Key.A} {item.Key.B}, {item.Key.Outcome}, {item.Key.Value}, {item.Count()} times");
        var order = (await file.Objects.Session.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Result;
        foreach (var part in order?.Stuck ?? [])
            lines.Add($"order, {string.Join(" and ", part.BodyIds.Select(file.PartOf))}: {string.Join(", ", part.Blocks.Select(block => $"{block.Direction} {file.PartOf(block.BodyId)} {Text(block.Distance)}"))}");
        var travel = await Travel(file);
        if (travel.Free != true)
            lines.Add($"travel, {(travel.Contact is { } contact ? $"contact at {Text(contact.Distance)} mm, {Text(Degrees(contact))} degrees" : "not verified")}");
        foreach (var group in travel.Catches is null ? [] : (await Catch(file, ids)).Lines.Where(line => line.Verdict != "good"))
            lines.Add($"catch, {group.Name}, {group.Verdict}, {group.Reason}");
        return lines;
    }

    private static Task<TravelInfo> Travel(ObjectFile file) => file.Asked<TravelInfo>(new CheckTravelQuery { JointId = file.Joint });

    private static async Task<WallsAndGapsInfo> Walls(ObjectFile file, JsonElement limits, Dictionary<string, Guid> ids)
    {
        async Task<Guid> Limit(string key) => ids.TryGetValue(key, out var id) ? id : ids[key] = await file.Objects.Limit(limits.GetProperty(key).GetDouble());
        return await file.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = await Limit("wall"), GapRequirementId = await Limit("gap") });
    }

    private static async Task<CatchCheckInfo> Catch(ObjectFile file, Dictionary<string, Guid> ids)
    {
        if (!ids.TryGetValue("catch", out var id))
            ids["catch"] = id = await file.Objects.Made(new AddStrengthCheckCommand { CheckName = "Catch", Kind = "catch", BodyId = file.Body("lid"), OtherBodyId = file.Body("box") }, "strengthCheckId");
        return await file.Asked<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = id });
    }

    // The box and its lid, printed on the floor side.
    private static async Task<Guid> Print(ObjectFile file)
    {
        const string Key = "desktop-print";
        if ((await file.Asked<DataSheetsInfo>(new GetDataSheetsQuery())).Sheets.SingleOrDefault(sheet => sheet.Sheet.Key == Key) is { } held)
            return held.Sheet.Id;
        var text = (await file.Asked<LibraryInfo>(new GetLibraryQuery())).Sheets.Single(sheet => sheet.Key == Key).Text;
        var print = await file.Objects.Made(new AddDataSheetCommand { Sheet = text }, "sheetId");
        foreach (var part in new[] { "box", "lid" })
            await file.Objects.Session.Apply(new SetBodyProcessCommand { BodyId = file.Body(part), ProcessId = print, DownX = 0, DownY = 0, DownZ = -1 });
        return print;
    }

    private static async Task<double> End(ObjectFile file, string part, bool high)
    {
        var all = (await file.Objects.Solid(file.Body(part))).Polygons.SelectMany(piece => piece.Vertices).Select(corner => corner.X.ToDouble()).ToList();
        return high ? all.Max() : all.Min();
    }

    private static double Degrees(JointValue value) => Math.Round(Math.Atan2(value.Sin, value.Cos) * 180 / Math.PI, 9);

    private static string Of(string outcome) => outcome switch { LimitCheck.Pass => "good", LimitCheck.Fail => "refused", _ => "not-verified" };

    private static int Rank(string outcome) => outcome switch { LimitCheck.Pass => 0, LimitCheck.Undecided => 1, _ => 2 };

    private static double[] Numbers(JsonElement value) => value.ValueKind == JsonValueKind.Array ? [.. value.EnumerateArray().Select(entry => entry.GetDouble())] : [value.GetDouble()];

    private static string Text(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
