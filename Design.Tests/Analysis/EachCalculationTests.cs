using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using Design.Contracts.Components;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Contracts.Fits;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Making;
using Design.Tests.Mechanics;
using Design.Tests.Queries;
using Design.Tests.Queries.PlantedFaults;
using Design.Tests.Wiring;
using Design.Values;

namespace Design.Tests.Analysis;

// ADR-0884 (row P0.560, TASK-1754): the behaviour that is common to each calculation, on the real path. The catalog gives the calculations, and the designs give their
// arguments, so a new calculation enters with no change here. Its own tests prove its numbers and its limits only.
public partial class EachCalculationTests
{
    // The distance of the moved design and of the far part, in mm. No other number of a design is near them.
    private const double Dx = 1234.5, Dy = -987.25, Far = 40000;

    private static readonly IReadOnlyList<IQueryHandler> Calculations =
        [.. HandlerCatalog.QueryHandlers().Where(query => query.QueryName.StartsWith("Check", StringComparison.Ordinal) || query is ICalculationHandler || query.Result.ContainsKey("verdict"))];

    private static readonly JsonSerializerOptions Json = new()
    {
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly IReadOnlyList<Type> RecordKinds =
        [.. typeof(IDesignRecord).Assembly.GetTypes().Where(type => type.IsClass && typeof(IDesignRecord).IsAssignableFrom(type))];

    // An open design, and the arguments that are no record of it.
    private sealed record Design(DocumentSession Session, Dictionary<string, object?> Given);

    private sealed record Question(IQueryHandler Query, Dictionary<string, object?> Arguments)
    {
        public override string ToString() => $"{Query.QueryName}({string.Join(", ", Arguments.Select(one => $"{one.Key}={one.Value}"))})";
    }

    // The small designs. Each one gives the word "good" to a calculation that no kept project brings there.
    private static readonly Dictionary<string, Func<Task<Design>>> Designs = new()
    {
        ["box-1"] = () => Kept("Design.Tests", "Scenarios", "box-1.3de"),
        ["program-of-a-motion"] = async () =>
        {
            var design = await Kept("testdata", "projects", "program-of-a-motion.3de");
            // A slider with no limits can touch a part at each distance.
            foreach (var joint in await Ids(design.Session, "Joint"))
                await Done(design.Session, new SetJointLimitsCommand { JointId = joint, LowerDistance = -1000, UpperDistance = 1000 });
            return new(design.Session, new() { ["poses"] = $"|{(await Ids(design.Session, "Joint"))[0]}:1" });
        },
        ["machine-and-electrics"] = () => Kept("testdata", "projects", "machine-and-electrics.3de"),
        ["wire-and-its-path"] = () => Kept("testdata", "projects", "wire-and-its-path.3de"),
        ["a box on a floor"] = async () =>
        {
            var project = await CheckStanceTests.Floor();
            await CheckStanceTests.Box(project, (-10, -20, 0), (20, 40, 60));
            return new(project.Session, []);
        },
        ["a clip"] = async () =>
        {
            var objects = new PlantedObjects();
            var clip = await CheckBendingTests.Clip(objects);
            await CheckBendingTests.Printed(objects, clip);
            var held = (await objects.Asked<FaceInfo>(new GetFaceAtQuery { BodyId = clip, X = 5, Y = 0, Z = 5, Nx = 0, Ny = -1, Nz = 0 })).Reference;
            return new(objects.Session, new()
            {
                ["heldFeatureId"] = held.FeatureId, ["heldElement"] = held.Element, ["heldItemId"] = held.ItemId, ["bodyId"] = clip, ["featureId"] = held.FeatureId, ["element"] = held.Element, ["itemId"] = held.ItemId,
                ["x"] = 18.0, ["y"] = 44.0, ["z"] = 5.0,
                ["dx"] = 1.0, ["dy"] = 0.0, ["dz"] = 0.0, ["forceLow"] = 0.0, ["forceHigh"] = 1.0,
            });
        },
        ["a printed slide"] = async () =>
        {
            var objects = new PlantedObjects();
            var (box, lid) = await CheckMakingTests.Slide(objects, 40, 39.67, FitRecord.SlideWide, 0.16, 0.5);
            await CheckMakingTests.Material(objects, box, lid);
            var process = await CheckMakingTests.Own(objects, CheckMakingTests.Grades(8, 11, 8, 11));
            await CheckMakingTests.Way(objects, box, process);
            await CheckMakingTests.Way(objects, lid, process);
            return new(objects.Session, []);
        },
        ["a screw in a plate"] = async () =>
        {
            var objects = new PlantedObjects();
            await objects.Screwed(20);
            return new(objects.Session, new() { ["diameter"] = 4.0, ["length"] = 50.0 });
        },
        ["a plug"] = async () => new((await PlugAccessTests.Bench.Of()).Project.Session, new() { ["connectorId"] = "j", ["holeDiameter"] = 12.0 }),
        ["a wire on its path"] = async () =>
        {
            var bench = await WireClearanceTests.Bench.Of();
            await bench.Ask();
            return new(bench.Project.Session, []);
        },
        ["a wire that turns"] = async () => new((await WireMotionTests.Arm.Of(WireMotionTests.Line, 2)).Project.Session, new() { ["freeLength"] = 205.0 }),
        ["a warm box"] = async () =>
        {
            var project = WiringProject.WithRealBodies();
            return new(project.Session, new() { ["bodyIds"] = await BoxHeatTests.Hollow(project, [100, 60, 30], [2, 2, 2, 2, 2, 2], 28), ["watts"] = 1.0 });
        },
    };

    // Slow questions that a design does not ask, because a faster design asks them.
    private static readonly HashSet<(string Design, string Calculation)> Elsewhere = [("box-1", "CheckTravel"), ("a screw in a plate", "CheckWallsAndGaps")];

    // A slow design does not ask these calculations again for each fact: a faster design asks them.
    private static readonly HashSet<(string Design, string Calculation)> Slow = [("box-1", "CheckCatch"), ("box-1", "CheckFits"), ("box-1", "CheckMaking"), ("box-1", "CheckStance"), ("machine-and-electrics", "CheckMaking"), ("machine-and-electrics", "CheckFits"), ("machine-and-electrics", "CheckStance")];

    // A calculation that no design brings to the word "good", or to an answer when it gives no word, with the reason.
    private static readonly Dictionary<string, string> NotReached = new()
    {
        ["CheckStrength"] = "it gives no good word today (docs/limits.md)",
    };

    private static bool HasWord(IQueryHandler query) => query is ICalculationHandler || query.Result.ContainsKey("verdict");

    // The optional arguments that no design gives: only the answer without them is checked here. A design gives one with its name.
    private static readonly string[] NotGiven =
    [
        "CheckAssemblyOrder.groups", "CheckBending.middle", "CheckEnvelope.jointId", "CheckInterference.gapRequirementId", "CheckInterference.intendedPairs", "CheckMaking.processId",
        "CheckMotion.intendedPairs", "CheckMotion.volts", "CheckPlugAccess.awayBodyIds", "CheckPoses.bodyIds", "CheckPoses.intendedPairs", "CheckPoses.margin", "CheckScrews.screwId",
        "CheckToolAccess.pose", "CheckTravel.tolerance", "CheckWallsAndGaps.gapRequirementId", "CheckWallsAndGaps.wallRequirementId", "CheckWireMotion.firstPoint",
    ];

    public static TheoryData<string> Names => [.. Designs.Keys];

    // Each design is opened one time, and each test undoes its changes. The tests of one class run one after the other.
    private static readonly Dictionary<string, (Design Design, List<Question> Questions, List<JsonNode?> Answers)> Opened = [];

    private static async Task<(Design Design, List<Question> Questions, List<JsonNode?> Answers)> Open(string name)
    {
        if (!Opened.TryGetValue(name, out var open))
        {
            var design = await Designs[name]();
            var questions = await Questions(name, design);
            Opened[name] = open = (design, questions, await Answers(design.Session, questions));
        }
        return open;
    }

    private static async Task Undo(DocumentSession session, params Command[] commands)
    {
        foreach (var command in commands.Reverse())
            Assert.Equal((command.GetType(), command.CommandId), (command.GetType(), (await session.Apply(new UndoCommand())).Outputs.TryGet<Guid>("commandId", out var undone) ? undone : Guid.Empty));
    }

    private static async Task<Design> Kept(params string[] place)
    {
        var path = RepositoryFiles.Path(place);
        var session = new DocumentSession(DesignHosting.CreateDefault(new ManifoldGeometryBackend(), DocumentFile.ReadLengthUnit(path), DocumentFile.ReadKind(path), new AssetBytes()));
        await DocumentFile.Read(session, path);
        return new(session, []);
    }

    private static Task<List<Guid>> Ids(DocumentSession session, string name) => session.Read((document, _) =>
        RecordKinds.SingleOrDefault(type => type.Name == name + "Record") is not { } kind ? [] :
            ((System.Collections.IEnumerable)typeof(IDocumentView).GetMethod("Records")!.MakeGenericMethod(kind).Invoke(document, null)!).Cast<IDesignRecord>().Select(record => record.Id).ToList());

    // Each calculation that the design can answer, one time for each record that it asks for.
    private static async Task<List<Question>> Questions(string name, Design design)
    {
        List<Question> questions = [];
        foreach (var query in Calculations.Where(one => !Elsewhere.Contains((name, one.QueryName))))
        {
            IEnumerable<Dictionary<string, object?>> all = [[]];
            foreach (var (argument, field) in query.Parameters)
            {
                List<object?> values = [];
                if (design.Given.TryGetValue(argument, out var given))
                    values = [given];
                else if (field.Required && argument.EndsWith("Id", StringComparison.Ordinal) && field.Type == "guid")
                    values = [.. (await Ids(design.Session, char.ToUpperInvariant(argument[0]) + argument[1..^2])).Take(4)];
                else if (!field.Required)
                    continue;
                all = [.. all.SelectMany(one => values.Select(value => new Dictionary<string, object?>(one) { [argument] = value }))];
            }
            questions.AddRange(all.Select(one => new Question(query, one)));
        }
        return questions;
    }

    private static async Task<JsonNode?> Ask(DocumentSession session, Question question)
    {
        var answer = await session.Query<object>(question.Query.Create(new QueryInput(question.Arguments, Guid.NewGuid())));
        return answer.Error is null ? JsonSerializer.SerializeToNode(answer.Result, answer.Result!.GetType(), Json) : null;
    }

    // The answers of the design, in the order of its questions. A question that the design cannot answer gives null.
    private static async Task<List<JsonNode?>> Answers(DocumentSession session, IEnumerable<Question> questions)
    {
        List<JsonNode?> answers = [];
        foreach (var question in questions)
            answers.Add(await Ask(session, question));
        return answers;
    }

    private static async Task<bool> Done(DocumentSession session, Command command) => (await session.Apply(command)).Status == CommandStatus.Applied;

    // Each word of an answer, under a name that the order of a list does not change. The least good one counts for two lines with one name.
    private static Dictionary<string, Verdict> WordsIn(JsonNode? answer)
    {
        Dictionary<string, Verdict> words = [];
        Walk(answer, "");
        return words;

        void Walk(JsonNode? node, string at)
        {
            if (node is JsonArray list)
            {
                foreach (var one in list)
                    Walk(one, at + "/" + NameOf(one));
                return;
            }
            if (node is not JsonObject record)
                return;
            foreach (var (name, value) in record)
            {
                // A part of an answer can have its own word, such as "PlugVerdict".
                if (name.EndsWith("Verdict", StringComparison.Ordinal) && Word(record, name) is { } word)
                    words[at + "/" + name] = words.TryGetValue(at + "/" + name, out var other) ? Verdicts.Worst([word, other]) : word;
                Walk(value, at + "/" + name);
            }
        }
    }

    private static string NameOf(JsonNode? one) => one is JsonObject line ? string.Join(' ', line.Where(field => IsName(field.Key)).Select(field => field.Value)) : "";

    private static bool IsName(string field) => field is "Name" or "Kind" or "Subject" or "Pin" or "Situation" or "Function" or "Feature" || field.EndsWith("Id", StringComparison.Ordinal) || field.EndsWith("IdA", StringComparison.Ordinal) || field.EndsWith("IdB", StringComparison.Ordinal);

    private static Verdict? Word(JsonObject record, string field = "Verdict")
        => record[field] is JsonValue value && value.TryGetValue<string>(out var text) ? Enum.GetValues<Verdict>().Single(word => word.ToString() == text || Verdicts.Token(word) == text) : null;

    // Null when each value of the first answer is in the second one, else the first place that differs. A list can have more elements, in another order.
    // With "adds", a place that was empty can have a value.
    private static string? Lost(JsonNode? old, JsonNode? now, Func<double, double, bool> same, bool adds = false, string at = "")
    {
        if (old is null || now is null)
            return old is null && (adds || now is null) ? null : $"{at}: {old?.ToJsonString() ?? "null"} -> {now?.ToJsonString() ?? "null"}";
        if (old is JsonObject record)
            return record.Select(field => Lost(field.Value, now[field.Key], same, adds, at + "/" + field.Key)).FirstOrDefault(one => one is not null);
        if (old is JsonArray list)
        {
            var left = now.AsArray().ToList();
            foreach (var one in list)
            {
                var place = left.FindIndex(other => Lost(one, other, same, adds) is null);
                if (place < 0)
                    return left.Count == 1 || one is not JsonObject ? Lost(one, left.FirstOrDefault(), same, adds, at + "[]")
                        : left.Where(other => NameOf(other) == NameOf(one)).Select(other => Lost(one, other, same, adds, $"{at}[{NameOf(one)}]")).FirstOrDefault() ?? $"{at}: {one.ToJsonString()} is not in the list";
                left.RemoveAt(place);
            }
            return null;
        }
        return JsonNode.DeepEquals(old, now) || old.GetValueKind() == JsonValueKind.Number && now.GetValueKind() == JsonValueKind.Number && same(old.GetValue<double>(), now.GetValue<double>())
            ? null : $"{at}: {old.ToJsonString()} -> {now.ToJsonString()}";
    }

    // Two places with one worst value are equal, so the choice between them can change with the last bit. The value itself is compared.
    private static JsonNode? WithoutPlaces(JsonNode? node)
    {
        if (node is JsonArray list)
            return new JsonArray([.. list.Where(one => one is not JsonObject line || line["Name"]?.ToString().StartsWith("place-", StringComparison.Ordinal) != true).Select(WithoutPlaces)]);
        return node is JsonObject record ? new JsonObject(record.Where(field => field.Key != "Point").Select(field => KeyValuePair.Create(field.Key, WithoutPlaces(field.Value)))) : node?.DeepClone();
    }

    // CheckEnvelope counts the bodies of the design (Taken), and CheckPoses its pairs of bodies (Clear). One more part changes these counts by their nature.
    private static JsonNode? WithoutCounts(JsonNode? node) => node switch
    {
        JsonArray list => new JsonArray([.. list.Select(WithoutCounts)]),
        JsonObject record => new JsonObject(record.Where(field => field.Key is not ("Taken" or "Clear")).Select(field => KeyValuePair.Create(field.Key, WithoutCounts(field.Value)))),
        _ => node?.DeepClone(),
    };

    private static void None(IEnumerable<string> faults) => Assert.True(!faults.Any(), string.Join(Environment.NewLine, faults));

    private static string Text(JsonNode? answer) => answer?.ToJsonString() ?? "no answer";

    [NativeManifoldTheory, MemberData(nameof(Names))]
    public async Task The_Same_Question_Gives_The_Same_Bits(string name)
    {
        var (design, questions, first) = await Open(name);
        var second = await Answers(design.Session, Enumerable.Reverse(questions));
        second.Reverse();
        Assert.Equal(first.Select(Text), second.Select(Text));
    }

    [NativeManifoldTheory, MemberData(nameof(Names))]
    public async Task A_Moved_Design_Has_The_Same_Answers(string name)
    {
        var (design, questions, before) = await Open(name);
        var places = await design.Session.Read((document, _) => document.Bodies.Where(body => JointTree.ParentOf(document.Joints, body.Handle.Id) is null).Select(body => (body.Handle.Id, Place: Placements.Of(body))).ToList());
        PlaceBodyCommand[] moves = [.. places.Select(one => Moved(one.Id, one.Place))];
        foreach (var move in moves)
            Assert.True(await Done(design.Session, move));
        var after = await Answers(design.Session, questions.Select(one => one with { Arguments = one.Arguments.ToDictionary(field => field.Key, field => field.Key switch { "x" => (double)field.Value! + Dx, "y" => (double)field.Value! + Dy, _ => field.Value }) }));
        await Undo(design.Session, moves);

        None(questions.Select((question, i) => (question, lost: Lost(WithoutPlaces(before[i]), WithoutPlaces(after[i]), Near))).Where(one => one.lost is not null).Select(one => $"{one.question}{one.lost}"));

        static PlaceBodyCommand Moved(Guid body, BodyPlacement place) => new() { BodyId = body, Qw = place.Qw, Qx = place.Qx, Qy = place.Qy, Qz = place.Qz, Dx = place.Dx + Dx, Dy = place.Dy + Dy, Dz = place.Dz };

        static bool Near(double old, double now) => new[] { 0, Dx, Dy }.Any(step => Math.Abs(now - old - step) <= 1e-6 * Math.Max(1, Math.Abs(old)));
    }

    [NativeManifoldTheory, MemberData(nameof(Names))]
    public async Task A_Free_Part_Far_Away_Changes_No_Answer(string name)
    {
        var (design, questions, before) = await Open(name);
        var box = new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 };
        Assert.True((await design.Session.Apply(box)).Outputs.TryGet<Guid>("bodyId", out var far));
        var move = new PlaceBodyCommand { BodyId = far, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = Far, Dy = Far, Dz = 0 };
        Assert.True(await Done(design.Session, move));
        var after = await Answers(design.Session, questions);
        await Undo(design.Session, box, move);

        None(questions.Select((question, i) => (question, lost: Lost(WithoutCounts(before[i]), WithoutCounts(after[i]), (_, _) => false, adds: true))).Where(one => one.lost is not null).Select(one => $"{one.question}{one.lost}"));
    }

    // Unknown never gives "good": a word that is good with a fact taken away, or with a wide interval of it, is good with each value of it.
    [NativeManifoldTheory, MemberData(nameof(Names))]
    public async Task A_Fact_That_Is_Not_Known_Never_Makes_A_Word_Better(string name)
    {
        var (design, all, answers) = await Open(name);
        List<string> faults = [];
        var questions = all.Where(one => HasWord(one.Query) && !Slow.Contains((name, one.Query.QueryName))).ToList();
        var original = questions.Select(one => answers[all.IndexOf(one)]).ToList();
        foreach (var (fact, unknown, wide, values) in await Facts(design.Session))
        {
            List<(string State, List<JsonNode?> Answers)> states = [];
            foreach (var (state, less) in new[] { ("not known", unknown), ("wide", wide is null ? null : [wide]) })
                if (less is not null && await After(less, questions) is { } answered)
                    states.Add((state, answered));
                else if (less is [SetDataValueCommand { State: "unknown" } or AddDataSheetCommand, ..])
                    faults.Add($"{fact}: the design refuses a value that is not known");
            // Only a good word can be too good, so the values are asked for its questions only. A question whose answer never changes does not use the fact.
            var good = questions.Index().Where(one => states.Any(state => WordsIn(state.Answers[one.Index]).ContainsValue(Verdict.Good) && !states.All(other => Text(other.Answers[one.Index]) == Text(original[one.Index])))).ToList();
            List<List<JsonNode?>> points = [[.. good.Select(one => original[one.Index])]];
            foreach (var value in good.Count == 0 ? [] : values)
                if (await After(value, [.. good.Select(one => one.Item)]) is { } point)
                    points.Add(point);
            foreach (var (state, answered) in states)
                foreach (var point in points)
                    foreach (var ((i, question), other) in good.Zip(point))
                        Judge($"{fact} is {state}", question, WordsIn(answered[i]), WordsIn(other));
        }
        foreach (var (i, question) in questions.Index())
            foreach (var (argument, value) in question.Arguments.Where(one => !one.Key.EndsWith("Id", StringComparison.Ordinal)))
            {
                if (question.Query.Parameters[argument].Required is false)
                    Judge($"{argument} is not given", question, await WordsOf(With(question, (argument, null))), WordsIn(original[i]));
                if (argument.EndsWith("Low", StringComparison.Ordinal) && argument[..^3] + "High" is var high && question.Arguments.TryGetValue(high, out var last))
                    foreach (var end in new[] { value, (double)last! * 10 })
                        Judge($"{argument[..^3]} is wide", question, await WordsOf(With(question, (high, (double)last! * 10))), await WordsOf(With(question, (argument, end), (high, end))));
            }
        None(faults.Distinct());

        async Task<Dictionary<string, Verdict>> WordsOf(Question asked) => WordsIn(await Ask(design.Session, asked));

        static Question With(Question question, params (string Name, object? Value)[] changes)
            => question with { Arguments = question.Arguments.Where(one => changes.All(change => change.Name != one.Key)).Concat(changes.Where(one => one.Value is not null).Select(one => KeyValuePair.Create(one.Name, one.Value))).ToDictionary() };

        async Task<List<JsonNode?>?> After(Command[] commands, List<Question> asked)
        {
            var done = 0;
            while (done < commands.Length && await Done(design.Session, commands[done]))
                done++;
            var answered = done == commands.Length ? await Answers(design.Session, asked) : null;
            await Undo(design.Session, commands[..done]);
            return answered;
        }

        void Judge(string change, Question question, Dictionary<string, Verdict> words, Dictionary<string, Verdict> point)
            => faults.AddRange(words.Where(word => word.Value == Verdict.Good && point.TryGetValue(word.Key, out var other) && other != Verdict.Good)
                .Select(word => $"{question}{word.Key}: good when {change}, but {point[word.Key]} with a value"));
    }

    // Each word that is not good says why, each number has its unit, and each code is registered.
    [NativeManifoldTheory, MemberData(nameof(Names))]
    public async Task Each_Answer_Has_The_Common_Form(string name)
    {
        var (_, questions, answers) = await Open(name);
        var codes = typeof(DiagnosticCodes).GetFields().Select(field => field.GetRawConstantValue() as string).ToHashSet();
        List<string> faults = [];
        foreach (var (question, answer) in questions.Zip(answers))
            Walk(answer, question.ToString(), Empty(answer) || question.Query.QueryName == "CheckElectric");
        None(faults.Distinct());

        // said: a record around this one gives the reason. A line of CheckElectric gives it by its kind, such as "not-powered".
        void Walk(JsonNode? node, string at, bool said)
        {
            if (node is JsonArray list)
                foreach (var one in list)
                    Walk(one, at + "/" + NameOf(one), said);
            else if (node is JsonValue value && value.TryGetValue<string>(out var text) && Code().IsMatch(text) && !codes.Contains(text))
                faults.Add($"{at}: the code {text} is not registered");
            else if (node is JsonObject record)
            {
                if (Word(record) is { } word and not Verdict.Good && !said && !Says(record))
                    faults.Add($"{at}: {word} with no reason: {record.ToJsonString()[..Math.Min(700, record.ToJsonString().Length)]}");
                if (record.ContainsKey("Unit") && string.IsNullOrWhiteSpace(record["Unit"]?.ToString()) && new[] { "Value", "Low", "High", "Limit" }.Any(number => record[number] is not null))
                    faults.Add($"{at}: a number with no unit: {record.ToJsonString()}");
                foreach (var (field, one) in record)
                    Walk(one, at + "/" + field, said || record.Any(Reason));
            }
        }

        static bool Says(JsonNode? node) => node switch
        {
            JsonArray list => list.Any(Says),
            JsonObject record => record.Any(field => Reason(field) || Says(field.Value)),
            _ => false,
        };
        static bool Reason(KeyValuePair<string, JsonNode?> field) => field is { Key: "Reason" or "Reasons" or "Decides", Value: JsonArray { Count: > 0 } or JsonValue } && !string.IsNullOrWhiteSpace(field.Value.ToString());
        // An answer with no line had nothing to judge.
        static bool Empty(JsonNode? answer) => answer is JsonObject record && record.Any(field => field.Value is JsonArray { Count: 0 }) && !record.Any(field => field.Value is JsonArray { Count: > 0 });
    }

    // The other tests prove nothing for a calculation that no design reaches.
    [NativeManifoldFact]
    public async Task Each_Calculation_Is_Reached_By_A_Design()
    {
        HashSet<string> reached = [], given = [];
        foreach (var name in Designs.Keys)
        {
            var (_, questions, answers) = await Open(name);
            given.UnionWith(questions.SelectMany(one => one.Arguments.Keys.Select(argument => $"{one.Query.QueryName}.{argument}")));
            reached.UnionWith(questions.Zip(answers).Where(one => HasWord(one.First.Query) ? WordsIn(one.Second).ContainsValue(Verdict.Good) : one.Second is not null).Select(one => one.First.Query.QueryName));
        }
        Assert.Equal(string.Join(", ", NotReached.Keys.Order()), string.Join(", ", Calculations.Select(one => one.QueryName).Except(reached).Order()));
        Assert.Equal(string.Join(", ", NotGiven), string.Join(", ", Calculations.Where(one => !NotReached.ContainsKey(one.QueryName)).SelectMany(one => one.Parameters.Keys.Select(argument => $"{one.QueryName}.{argument}")).Except(given).Order(StringComparer.Ordinal)));
    }

    [System.Text.RegularExpressions.GeneratedRegex("^[EWI]-[A-Z0-9-]+$")]
    private static partial System.Text.RegularExpressions.Regex Code();

    // Each fact of the design: the command that takes it away, the one that gives a wide interval, and those that give one value of that interval.
    private static async Task<List<(string Fact, Command[] Unknown, Command? Wide, List<Command[]> Values)>> Facts(DocumentSession session)
    {
        List<(string, Command[], Command?, List<Command[]>)> facts = [];
        foreach (var sheet in (await session.Query<DataSheetsInfo>(new GetDataSheetsQuery())).Result!.Sheets)
            foreach (var value in sheet.Values)
            {
                var numbers = new[] { value.Low, value.Value, value.High }.Where(text => text is not null).Select(text => double.Parse(text!, CultureInfo.InvariantCulture)).ToList();
                Command Set(double? one, double? low = null, double? high = null) => new SetDataValueCommand
                {
                    SheetId = sheet.Sheet.Id, Key = value.Key, Value = Number(one), Low = Number(low), High = Number(high), Unit = value.Unit, Condition = value.Condition, State = value.State, Source = value.Source, Date = value.Date,
                };
                var ends = numbers.All(one => one == 0) ? [] : new[] { numbers.Min() / 2, numbers.Min() * 2, numbers.Max() / 2, numbers.Max() * 2 };
                facts.Add(($"{sheet.Sheet.Key} {value.Key} [{value.Condition}]", [new SetDataValueCommand { SheetId = sheet.Sheet.Id, Key = value.Key, Condition = value.Condition, Unit = value.Unit, State = "unknown", Source = "not known" }],
                    ends.Length == 0 ? null : Set(null, ends.Min(), ends.Max()), ends.Length == 0 ? [] : [.. new[] { ends.Min(), ends.Max() }.Select(one => new[] { Set(one, one, one) })]));
            }
        foreach (var body in await session.Read((document, _) => document.Bodies.Select(one => one.Handle.Id).ToList()))
        {
            facts.Add(($"material of {body}", [new SetBodyMaterialCommand { BodyId = body }], null, []));
            facts.Add(($"mass of {body}", [new SetBodyMassCommand { BodyId = body }], null, []));
            facts.Add(($"process of {body}", [new SetBodyProcessCommand { BodyId = body }], null, []));
            facts.Add(($"contact shape of {body}", [new RemoveContactShapeCommand { BodyId = body }], null, []));
        }
        facts.Add(("floor", [new RemoveFloorCommand()], null, []));
        // The connectors, the pins and the other parts of a sheet are no values: a new version of the sheet takes away the numbers of one kind, or makes them two times smaller or larger.
        foreach (var (component, sheet) in await session.Read((document, _) => document.Records<ComponentRecord>().Select(one => (one.Id, document.Records<DataSheetRecord>().Single(own => own.Id == one.SheetId))).ToList()))
            foreach (var kind in new[] { "connectors", "pins", "links", "tables", "shape" }.Where(kind => JsonNode.Parse(sheet.Text)![kind] is JsonArray { Count: > 0 }))
                facts.Add(($"{kind} of {sheet.Key}", Changed(component, sheet, kind, null), null, kind == "tables" ? [] : [Changed(component, sheet, kind, 0.5), Changed(component, sheet, kind, 2)]));
        return facts;

        static string? Number(double? value) => value?.ToString("0.############", CultureInfo.InvariantCulture);

        static Command[] Changed(Guid component, DataSheetRecord sheet, string kind, double? factor)
        {
            var text = JsonNode.Parse(sheet.Text)!.AsObject();
            text["version"] = sheet.Version + 1;
            // The lines of a table and of a shape are only numbers. The other parts stay with their names and lose their numbers.
            if (factor is null && kind is ("tables" or "shape"))
                text.Remove(kind);
            else
                foreach (var part in text[kind]!.AsArray().Select(one => one!.AsObject()))
                {
                    foreach (var (name, word) in part.Where(one => one.Key is not ("id" or "number" or "name") && one.Value is JsonValue).Select(one => (one.Key, one.Value!.ToString())).ToList())
                        if (double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                            {
                            part.Remove(name);
                            if (factor is { } times)
                                part[name] = Number(number * times);
                        }
                    if (factor is null)
                        (part["state"], part["source"]) = ("unknown", "not known");
                }
            var next = new AddDataSheetCommand { Sheet = text.ToJsonString() };
            return [next, new SetComponentSheetCommand { ComponentId = component, SheetId = next.CommandId }];
        }
    }
}
