using System.Globalization;
using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Tests.Governance;
using Design.Tests.Mechanics;
using Design.Values;

namespace Design.Tests.Scenarios;

// Row S3.12 (TASK-1713): the two sets of the stop of the machines, a carriage on its screw and an arm on a servo. The files hold the answers, calculated by
// hand before the first run. eng/scenario-run gives the list ("machines-set-1", "machines-set-2").
public static class MachineSet
{
    public static readonly string[] Files = ["machines-set-1", "machines-set-2"];

    // What a set asks, and the start of the name of the number in the answer.
    private static readonly Dictionary<string, string> Names = new()
    {
        ["share"] = "part of the motor that the motion uses",
        ["first"] = "first instant at which the motion asks more than the weakest motor gives",
        ["contact"] = "instant",
    };

    // One case of a set, and what the program says: the word, the lines that are not good, and the number of the line of the cause.
    public sealed record Judged(JsonObject Case, string Said, string Lines, double? Found)
    {
        public string Name => (string)Case["name"]!;

        public string Word => (string)Case["word"]!;

        public bool FalseGood => Said == "good" && Word != "good";

        public bool Passed => Word == Said
            && ((string?)Case["part"] is not { } parts || parts.Split(", ").All(part => Lines.Contains(part, StringComparison.Ordinal)))
            && ((string?)Case["said"] is not { } said || Lines.Contains(said, StringComparison.Ordinal))
            && (Case["number"] is not JsonObject number || (Found >= (double)number["low"]! && Found <= (double)number["high"]!));

        public override string ToString()
            => string.Create(CultureInfo.InvariantCulture, $"{(Passed ? "pass" : "FAIL")}  {Name}: {Word} {Case["number"]?.ToJsonString()}; the program says {Said} {Found} {Lines}");
    }

    public static JsonObject Read(string name) => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Scenarios", "Machines", name + ".json"))!.AsObject();

    public static IReadOnlyList<JsonObject> Cases(string name) => [.. Read(name)["cases"]!.AsArray().Select(item => item!.AsObject())];

    // The code is 0 when each case passes. The last line counts each "good" that is said on a fault: the stop asks for zero.
    public static async Task<int> Run(string name, TextWriter output)
    {
        var judged = new List<Judged>();
        foreach (var item in Cases(name))
        {
            judged.Add(await Judge(name, item));
            output.WriteLine(judged[^1]);
        }

        var missed = judged.Count(answer => !answer.Passed);
        output.WriteLine($"{name}: {judged.Count} cases, {missed} with a wrong answer, {judged.Count(answer => answer.FalseGood)} faults with \"good\"");
        return missed == 0 ? 0 : 1;
    }

    public static async Task<Judged> Judge(string name, JsonObject item)
    {
        var values = Read(name)["machines"]![(string)item["machine"]!]!.DeepClone().AsObject();
        foreach (var (key, value) in item["change"]!.AsObject())
            values[key] = value?.DeepClone();
        var project = new MachineReaderTests.Project();
        var parts = new Dictionary<Guid, string>();
        var (motion, screw) = (string)item["machine"]! == "carriage" ? await Carriage(project, values, parts) : (await Arm(project, values, parts), null);
        var answer = await Ask(project, motion);
        if (values["later"] is { } later)
        {
            if (answer.Verdict != Verdict.Good)
                return Seen(item, answer, parts);
            await project.Do(screw!(Text(later)));
            answer = await Ask(project, motion);
        }

        return Seen(item, answer, parts);
    }

    private static async Task<CalculationAnswer> Ask(MachineReaderTests.Project project, Guid motion)
    {
        var answer = await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion });
        return answer.Error is null ? answer.Result! : throw new InvalidOperationException($"{answer.Error.Code} {answer.Error.Message}");
    }

    private static Judged Seen(JsonObject item, CalculationAnswer answer, Dictionary<Guid, string> parts)
    {
        string Named(string text) => parts.Aggregate(text, (now, part) => now.Replace(part.Key.ToString(), part.Value, StringComparison.OrdinalIgnoreCase));
        var bad = answer.Lines.Where(line => line.Verdict != Verdict.Good).Select(line => $"[{Named(line.Name)}: {Verdicts.Token(line.Verdict)}, {Named(line.Reason ?? "")} {string.Join(", ", line.Numbers.Select(value => $"{value.Name} {value.Value:G4} {value.Unit}"))}]")
            .Concat(answer.SelfChecks.Where(check => !check.Passed).Select(check => $"[self check: {check.Name}]"));
        var line = answer.Lines.Where(line => line.Name.StartsWith((string?)item["line"] ?? "", StringComparison.Ordinal)).OrderBy(line => line.Verdict == Verdict.Good).FirstOrDefault();
        var found = item["number"] is JsonObject number
            ? line?.Numbers.FirstOrDefault(value => value.Unit == (string)number["unit"]! && value.Name.StartsWith(Names[(string)number["what"]!], StringComparison.Ordinal))?.Value : null;
        return new(item, Verdicts.Token(answer.Verdict), string.Join(' ', bad), found);
    }

    // A block of 20 mm that slides on a rail of 20 mm, moved by a screw. The weight of the project leans, so that it pulls against the motion with the given force.
    private static async Task<(Guid Motion, Func<string, Command>? Screw)> Carriage(MachineReaderTests.Project project, JsonObject values, Dictionary<Guid, string> parts)
    {
        var rail = await project.Box((0, 0, 0), (20, 20, 20));
        var carriage = await project.Box((20, 0, 0), (20, 20, 20), Maybe(values["mass"]));
        var slider = await project.Join(JointRecord.Slider, rail, "+x", carriage);
        (parts[rail], parts[carriage], parts[slider]) = ("rail", "carriage", "slider");
        await Around(project, values, parts, JointRecord.Slider, rail, "+y", carriage, "+z", (20, 0, 200));
        await project.Do(new SetJointValueCommand { JointId = slider, Distance = Number(values["from"]!) });
        if (values["stop"] is { } stop)
            await project.Do(new SetJointLimitsCommand { JointId = slider, LowerDistance = 0, UpperDistance = Number(stop) });
        parts[await project.Do(new AddMotorCommand { SheetId = await Motor(project, values), JointId = slider }, "motorId")] = "slider";
        var sheet = await project.Sheet("transmission", MotorRecordTests.Value("eta", Text(values["eta"]), "1"), MotorRecordTests.Value("etaBack", Text(values["etaBack"]), "1"), MotorRecordTests.Value("play", "0.001", "mm"));
        var screw = await project.Do(new AddTransmissionCommand { SheetId = sheet, DriverJointId = slider, DrivenJointId = slider, Lead = Text(values["lead"]) }, "transmissionId");
        var tilt = Number(values["force"]!) / (Number(values["mass"] ?? 3000) / 1000 * 9.80665);
        return (await Motion(project, values, rail, slider, "mm", tilt),
            lead => new SetTransmissionCommand { TransmissionId = screw, SheetId = sheet, DriverJointId = slider, DrivenJointId = slider, Lead = lead });
    }

    // A beam of 150 mm and 60 g that turns on a foot, and a load whose centre is at 150 mm from the axis.
    private static async Task<Guid> Arm(MachineReaderTests.Project project, JsonObject values, Dictionary<Guid, string> parts)
    {
        var foot = await project.Box((0, 0, 0), (20, 20, 20));
        var beam = await project.Box((0, 20, 0), (150, 20, 20), "60");
        var load = await project.Box((150, 20, 0), (20, 20, 20), Maybe(values["load"]));
        var pivot = await project.Join(JointRecord.Pivot, foot, "+y", beam);
        (parts[foot], parts[beam], parts[load], parts[pivot]) = ("foot", "beam", "load", "pivot");
        await project.Join(JointRecord.Fixed, beam, "+x", load);
        await Around(project, values, parts, JointRecord.Pivot, foot, "-y", beam, "+y", (0, 200, 0));
        if (values["stop"] is { } stop)
        {
            var angle = Number(stop) * Math.PI / 180;
            await project.Do(new SetJointLimitsCommand { JointId = pivot, LowerCos = Math.Cos(angle), LowerSin = Math.Sin(angle), UpperCos = 1, UpperSin = 0 });
        }

        parts[await project.Do(new AddMotorCommand { SheetId = await Motor(project, values), JointId = pivot }, "motorId")] = "pivot";
        return await Motion(project, values, foot, pivot, "deg", 0);
    }

    // The block on the way, fixed to the part that stands, and the light part whose second joint closes a loop.
    private static async Task Around(MachineReaderTests.Project project, JsonObject values, Dictionary<Guid, string> parts, string kind, Guid stands, string face, Guid moves, string side, (double X, double Y, double Z) free)
    {
        if (values["wall"] is JsonArray wall)
        {
            var block = await project.Box((Number(wall[0]!), Number(wall[1]!), Number(wall[2]!)), (20, 20, 20));
            parts[block] = "wall";
            await project.Join(JointRecord.Fixed, stands, "-x", block);
        }

        if (values["loop"] is null)
            return;
        var strut = await project.Box(free, (10, 10, 10), "1");
        parts[strut] = "strut";
        await project.Join(JointRecord.Fixed, moves, side, strut);
        await project.Do(new AddJointCommand { Kind = kind, ParentBodyId = stands, ParentFeatureId = stands, ParentElement = face, ChildBodyId = strut, AsPlaced = true, State = JointRecord.Waiting }, "jointId");
    }

    // The sheet of a motor: 10 % on each side of its two ends, as two motors of one box differ.
    private static Task<Guid> Motor(MachineReaderTests.Project project, JsonObject values)
    {
        if (values["library"] is not null)
            return project.Do(new AddDataSheetCommand { Sheet = RepositoryFiles.Read("Design.Values", "Library", "component", "sts3215-c046.json") }, "sheetId");
        var sheet = CheckMotionTests.Motor("STALL", "SPEED", Text(values["speedUnit"]), Text(values["rated"]), Maybe(values["rotor"]) ?? "ROTOR")
            .Where(value => !value.Contains("ROTOR", StringComparison.Ordinal)).Select(value => Sides(Sides(value, "STALL", values["stall"]!), "SPEED", values["speed"]!));
        return project.Sheet("component", [.. sheet]);
    }

    private static string Sides(string value, string mark, JsonNode number)
    {
        string Part(decimal part) => ((decimal)number * part).ToString(CultureInfo.InvariantCulture);
        return value.Replace($"\"low\":\"{mark}\"", $"\"low\":\"{Part(0.9m)}\"").Replace($"\"high\":\"{mark}\"", $"\"high\":\"{Part(1.1m)}\"").Replace(mark, Text(number));
    }

    private static Task<Guid> Motion(MachineReaderTests.Project project, JsonObject values, Guid held, Guid joint, string unit, double tilt)
        => project.Do(new AddMotionCommand
        {
            MotionName = "Set", HeldBodyIds = held.ToString(), WeightX = -tilt, WeightY = 0, WeightZ = -Math.Sqrt(1 - tilt * tilt), AllowedGap = 0.1, AllowedTurn = "1",
            Orders = $$"""[{"do":"moveTo","axis":"joint:{{joint}}","to":"{{Text(values["to"])}}","unit":"{{unit}}","in":"{{Text(values["in"])}}"}]""",
        }, "motionId");

    private static double Number(JsonNode value) => double.Parse(value.ToString(), CultureInfo.InvariantCulture);

    private static string Text(JsonNode? value) => value!.ToString();

    private static string? Maybe(JsonNode? value) => value?.ToString();
}
