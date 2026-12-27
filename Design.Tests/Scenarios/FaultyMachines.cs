using System.Text.Json;
using Design.Api.Http.Endpoints;
using Design.Contracts;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Governance;

namespace Design.Tests.Scenarios;

// Row S6.7 (TASK-1712): the machines with electricity, sensors and moving wires. A fresh agent wrote each word and each place before
// the first run. The file gives the commands of each machine, so the judge makes it as a client does.
internal static class FaultyMachines
{
    // One line of an answer: its word, its kind, its reason, and what it names. The ids are in the text "About".
    private sealed record Said(string Word, string Kind, string Text, string About, double[] Numbers);

    private static readonly JsonElement File = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Scenarios", "Machines", "faulty-machines.json")).RootElement;

    public static IEnumerable<string> Names => File.GetProperty("machines").EnumerateArray().Select(machine => Text(machine, "name")!);

    // The program scenario-run: each machine, its answers, and each other line that is not "good". With "commands", no question is asked.
    public static async Task<int> Run(bool commands, TextWriter output)
    {
        var missed = 0;
        foreach (var name in Names)
        {
            var (wrong, lines) = (new List<string>(), new List<string>());
            try
            {
                (wrong, lines) = await Judge(name, commands);
            }
            catch (InvalidOperationException refused)
            {
                wrong.Add(refused.Message);
            }

            missed += wrong.Count == 0 ? 0 : 1;
            output.WriteLine($"{(wrong.Count == 0 ? commands ? "made" : "pass" : "FAIL")}  {name}");
            foreach (var line in wrong.Concat(lines))
                output.WriteLine($"  {line}");
        }

        output.WriteLine($"{Names.Count()} machines, {missed} with a wrong answer");
        return missed == 0 ? 0 : 1;
    }

    // What is wrong in the answers of one machine, and the lines that the program shows.
    public static async Task<(List<string> Wrong, List<string> Lines)> Judge(string name, bool commands = false)
    {
        var machine = File.GetProperty("machines").EnumerateArray().Single(one => Text(one, "name") == name);
        using var backend = new ManifoldGeometryBackend();
        var kit = DesignHosting.CreateDefault(backend, assets: new AssetBytes());
        var session = new DocumentSession(kit);
        var ids = new Dictionary<string, string>();
        foreach (var sheet in File.GetProperty("sheets").EnumerateObject())
            await Do(kit, session, ids, new() { ["as"] = sheet.Name, ["do"] = "AddDataSheet", ["sheet"] = Sheet(sheet, machine) });
        foreach (var step in machine.GetProperty("steps").EnumerateArray())
            foreach (var one in step.ValueKind == JsonValueKind.String ? File.GetProperty("steps").GetProperty(step.GetString()!).EnumerateArray().ToArray() : [step])
                await Do(kit, session, ids, Raw(one));
        var (wrong, lines) = (new List<string>(), new List<string>());
        foreach (var answer in commands ? [] : machine.GetProperty("answers").EnumerateArray().ToArray())
        {
            // "today" is a known limit of the program: "word" stays the right one, and the test fails when the program changes.
            var (ask, word) = (Text(answer, "ask")!, Text(answer, "today") ?? Text(answer, "word")!);
            var (verdict, said) = await Ask(session, ids, answer, ask);
            lines.AddRange(said.Where(line => line.Word != "good").Select(line => $"{ask}: {line.Word}, {line.Kind}: {line.Text} [{Named(ids, line.About)}] {string.Join(" ", line.Numbers)}"));
            if (Text(answer, "today") is not null)
                lines.Add($"{ask}: KNOWN LIMIT, the right word is {Text(answer, "word")}, and the program says {verdict}");
            var found = word == "good" || Text(answer, "allBut") is not null ? said.All(line => line.Word == "good" || line.Kind == Text(answer, "allBut")) : said.Any(line => line.Word == (Text(answer, "todayLine") ?? word) && Fits(answer, line, ids));
            if (verdict != word || !found)
                wrong.Add($"{ask}: {word} {Text(answer, "line")} {Text(answer, "about")} expected; the program says {verdict}");
        }

        return (wrong, lines);
    }

    private static bool Fits(JsonElement answer, Said line, Dictionary<string, string> ids)
        => (Text(answer, "line") is not { } kind || line.Kind.StartsWith(kind))
            && (Text(answer, "about") is not { } about || line.About.Contains(ids[about]) || $" {line.Kind} {line.Text} ".Contains($" {about} "))
            && (!answer.TryGetProperty("between", out var limits) || line.Numbers.Any(number => number >= limits[0].GetDouble() && number <= limits[1].GetDouble()));

    private static async Task<(string Verdict, List<Said> Lines)> Ask(DocumentSession session, Dictionary<string, string> ids, JsonElement answer, string ask)
    {
        if (ask == "CheckElectric")
        {
            var electric = Good(await session.Query<ElectricReport>(new CheckElectricQuery()));
            return (electric.Verdict, [.. electric.Lines.Select(line => new Said(line.Verdict, line.Kind, $"{line.Pin} {line.Situation}", $"{line.Subject}",
                [.. new[] { line.Value, line.Low, line.High, line.Limit }.OfType<double>()]))]);
        }

        if (ask == "CheckWireMotion")
        {
            var wire = Good(await session.Query<WireMotionInfo>(new CheckWireMotionQuery { WirePathId = Guid.Parse(ids["path"]), FreeLength = answer.GetProperty("freeLength").GetDouble() }));
            return (wire.Verdict, [.. wire.Sections.SelectMany(section => section.Findings).Select(finding => new Said(finding.Verdict, finding.Reason, $"from {finding.FromAngle} to {finding.ToAngle}",
                string.Join(" ", finding.BodyIds), [.. new[] { finding.Value }.OfType<double>()]))]);
        }

        var motion = Good(await session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = Guid.Parse(ids["motion"]), Volts = 12 }));
        return (Word(motion.Verdict), [.. motion.Lines.Select(line => new Said(Word(line.Verdict), line.Name, line.Reason ?? "", $"{line.Name} {line.Reason} {string.Join(" ", line.Numbers.Select(number => number.Name))}",
            [.. line.Numbers.Where(number => number.Unit == "s").Select(number => number.Value)]))]);
    }

    private static string Word(object verdict) => verdict.ToString() == "NotVerified" ? "not-verified" : verdict.ToString()!.ToLowerInvariant();

    private static T Good<T>(QueryResult<T> answer) where T : class => answer.Error is null ? answer.Result! : throw new InvalidOperationException($"{answer.Error}");

    private static string Named(Dictionary<string, string> ids, string text) => ids.Aggregate(text, (now, id) => now.Replace(id.Value, id.Key));

    // One command of the file. A "$name" becomes the id that the step of this name gave, and the orders are written with single quotes.
    private static async Task Do(DesignKit kit, DocumentSession session, Dictionary<string, string> ids, Dictionary<string, object?> step)
    {
        var (name, made) = ((string)step["do"]!, step.GetValueOrDefault("as") as string);
        var raw = step.Where(one => one.Key is not ("do" or "as")).ToDictionary(one => one.Key, one => one.Value is string text && one.Key != "sheet" ? Filled(text, ids) : one.Value);
        if (!kit.CommandRegistry.TryFind(name, 1, out var handler) || ParameterBinder.Bind(handler.Parameters, raw) is not { } bound || !bound.IsSuccess)
            throw new InvalidOperationException($"{name} {made}: {(handler is null ? "no such command" : ParameterBinder.Bind(handler.Parameters, raw).FirstMessage)}");
        var result = await session.Apply(handler.Create(new Design.Contracts.Handlers.CommandInput(bound.Values!, Guid.NewGuid(), null)));
        if (result.Status != CommandStatus.Applied)
            throw new InvalidOperationException($"{name} {made}: {result.Error}");
        if (made is not null)
            ids[made] = new[] { "bodyId", "jointId", "sheetId", "componentId", "motorId", "connectionId", "wirePathId", "motionId" }
                .Select(output => result.Outputs.TryGet<Guid>(output, out var id) ? $"{id}" : null).First(id => id is not null)!;
    }

    private static string Filled(string text, Dictionary<string, string> ids)
        => ids.OrderByDescending(id => id.Key.Length).Aggregate(text.Replace('\'', '"'), (now, id) => now.Replace("$" + id.Key, id.Value));

    // The short form of a sheet: "key@condition": "value unit", and a machine can change a value or take it away with null.
    private static string Sheet(JsonProperty sheet, JsonElement machine)
    {
        var values = sheet.Value.GetProperty("values").EnumerateObject().ToDictionary(one => one.Name, one => one.Value.GetString());
        if (machine.TryGetProperty("sheets", out var all) && all.TryGetProperty(sheet.Name, out var changes))
            foreach (var change in changes.EnumerateObject())
                values[change.Name] = change.Value.GetString();
        const string source = "Sheet of the test";
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["format"] = 1, ["family"] = "component", ["kind"] = Text(sheet.Value, "kind"), ["key"] = $"s6-7-{sheet.Name}", ["version"] = 1, ["name"] = sheet.Name, ["maker"] = "Test", ["reference"] = $"S67-{sheet.Name}",
            ["values"] = values.Where(one => one.Value is not null).Select(one =>
            {
                var (key, parts) = (one.Key.Split('@'), one.Value!.Split(' '));
                var value = new Dictionary<string, object?> { ["key"] = key[0], [parts.Length == 1 ? "text" : "value"] = parts[0], ["unit"] = parts.ElementAtOrDefault(1) ?? "1", ["state"] = "sheet", ["source"] = source, ["date"] = "2026-12-27" };
                if (parts.Length > 1)
                    value["low"] = value["high"] = parts[0];
                if (key.Length > 1)
                    value["condition"] = key[1];
                return value;
            }),
            ["pins"] = sheet.Value.TryGetProperty("pins", out var pins) ? pins.EnumerateArray().Select((pin, index) => pin.EnumerateObject().ToDictionary(one => one.Name, one => (object)one.Value.GetString()!)
                .Concat(new Dictionary<string, object> { ["number"] = $"{index + 1}", ["name"] = Text(pin, "id")!, ["state"] = "sheet", ["source"] = source }).ToDictionary()) : [],
            ["tables"] = sheet.Value.TryGetProperty("tables", out var tables) ? tables : Array.Empty<object>(),
            ["sources"] = new[] { new { title = source, link = "https://example.org", date = "2026-12-27", licence = "none", readerA = "A", readerB = "B" } },
        });
    }

    private static Dictionary<string, object?> Raw(JsonElement step) => new(JsonParameters.AsRaw(step.EnumerateObject().ToDictionary(one => one.Name, one => one.Value)));

    private static string? Text(JsonElement element, string name) => element.TryGetProperty(name, out var value) ? value.GetString() : null;
}
