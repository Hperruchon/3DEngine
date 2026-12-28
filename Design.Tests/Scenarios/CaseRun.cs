using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Design.Api.Http;
using Design.Contracts.Geometry;
using Design.Core.Geometry;
using Design.Geometry.Manifold;
using Design.Tests.Http;
using Design.Tests.Persistence;

namespace Design.Tests.Scenarios;

// ADR-0884 (P0.568, TASK-1767): runs a file of a folder Cases with the member "run" on a real host, through its HTTP surface only. So the names,
// the arguments and the answers have the form of the wire, and this file has no parser of its own for them.
//
//   "run": {
//     "slow": "reason",                      above 3 seconds: the case goes to the test of the slow cases (eng/quick-check/slow-tests.txt)
//     "hosts": ["plain", "fork"],            the hosts, "plain" when absent; "fork" is the desktop (DesignHost.CommandsToFork)
//     "notRun": { "answer": "reason" },      each answer of the file is used by a line, or it is here
//     "lines": [
//       { "do": "CreateBox", "with": { "sizeX": 1, ... }, "as": "box" }     a command; "as" keeps its outputs
//       { "do": "SetJointValue", "with": { "jointId": "${j.jointId}" }, "refused": "E-JOINT-LIMIT" }
//       { "do": "SetJointValue", "with": { ... }, "answer": "over" }        the answer is "accepted" or the code of the refusal
//       { "ask": "GetJoints", "expect": { "joints[0].value.cos": 1 } }      a query; "as" keeps its result, or the part "at"
//       { "send": "GET /picture?${q}", "each": { "q": ["a", "b"] }, "headers": { ... }, "expect": { "status": 400 } }
//     ]                                      "with" is the body, "* *" is each route of the surface, "except" leaves some out
//   }
//
// "expect": from a path to what is there. Path: member, [2], [*] (each one, at least one), [member=text] (exactly one), length. Expected: a plain
// value (equal), { "value", "tolerance" } (a number, or a list for x, y, z), { "contains" }, or { "answer" } (the answer of the file with this name).
// "from" judges the distance from a point. An answer in prose takes the name and also its reading as data: { "answer", "value", "tolerance" }.
// The result of "send" is { status, events, body }, where events counts the events of the request.
//
// With no word in the file: a command with no refusal is applied, a request gives 2xx, a refusal leaves the content as it was, the saved project
// opens with the same content, and each planted error of an answer in use is refused (for an answer in prose: by
// its text, and not by the data beside it). The masses are not compared: they come from the triangles,
// and one takes more than a minute on a hollow sphere.
internal static partial class CaseRun
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed record Plan(IReadOnlyList<Line> Lines, IReadOnlyList<string>? Hosts = null, string? Slow = null, IReadOnlyDictionary<string, string>? NotRun = null);

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed record Line(string? Do, string? Ask, string? Send, JsonObject? With, JsonObject? Headers, IReadOnlyList<string>? Except, JsonObject? Each,
        string? As, string? At, string? Refused, string? Answer, JsonObject? Expect, string? Why)
    {
        public string Action => Do ?? Ask ?? Send ?? "";
    }

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<string> Hosts(JsonObject file) => Read(file).Hosts ?? ["plain"];

    public static bool IsSlow(JsonObject file) => Read(file).Slow is { Length: > 0 };

    // A case with no command needs no geometry, so it runs also on a computer that has no native library.
    public static bool HasGeometry(JsonObject file) => Read(file).Lines.Any(line => line.Do is not null);

    // Two members with one name are a fault: the first one would be lost.
    public static JsonObject Parsed(string text) => JsonNode.Parse(text, documentOptions: new() { AllowDuplicateProperties = false })!.AsObject();

    private static Plan Read(JsonObject file)
    {
        var plan = file["run"]?.Deserialize<Plan>(Options) ?? throw new CaseFault("the lines are not in the member run");
        Need(plan.Lines is { Count: > 0 } && plan.Lines.All(line => line is not null) && plan.Hosts is not { Count: 0 }, "the case has no line, or an empty list of hosts");
        return plan;
    }

    public static async Task Run(JsonObject file, string kind)
    {
        var plan = Read(file);
        var answers = (file["answers"]?.AsArray() ?? []).ToDictionary(answer => (string)answer!["name"]!, answer => answer!.AsObject());
        var used = new HashSet<string>();
        var geometry = HasGeometry(file);
        IGeometryBackend Backend() => geometry ? new ManifoldGeometryBackend() : new InProcessMeshBackend();
        var folder = Directory.CreateTempSubdirectory("3de-case-").FullName;
        var served = await ServedHost.Start(new DesignHost(Backend(), new DocumentFileOptions(null, folder), forks: Backend)
        {
            CommandsToFork = kind switch { "plain" => false, "fork" => true, _ => throw new CaseFault($"the host '{kind}' is not known") },
        });
        try
        {
            var (kept, checks) = (new JsonObject(), 0);
            for (var i = 0; i < plan.Lines.Count; i++)
            {
                try
                {
                    checks += await new Step(served, plan.Lines[i], answers, used, kept).Run();
                }
                catch (Exception fault) when (fault is CaseFault or JsonException or InvalidOperationException or HttpRequestException)
                {
                    throw new CaseFault($"line {i + 1} ({plan.Lines[i].Action}): {fault.Message}");
                }
            }

            Need(checks > 0, "the case checks nothing");
            var notRun = plan.NotRun ?? new Dictionary<string, string>();
            Need(notRun.All(one => one.Value.Length > 0 && !used.Contains(one.Key)), "an answer of notRun has no reason, or a line uses it");
            Need(answers.Keys.Order().SequenceEqual(used.Concat(notRun.Keys).Order()), $"no line and no notRun has the answers: {string.Join("; ", answers.Keys.Except(used).Except(notRun.Keys))}, or notRun has a name that is no answer");
            foreach (var planted in file["plantedErrors"]?.AsArray() ?? [])
                Need(answers.ContainsKey((string)planted!["name"]!), $"the planted error {planted["error"]} names no answer");
            foreach (var planted in file["plantedErrors"]?.AsArray() ?? [])
                Need(!used.Contains((string)planted!["name"]!) || Same(answers[(string)planted["name"]!], planted["property"] ?? planted["value"]) is not null, $"the comparison accepts the planted error {planted["error"]}");

            if (await served.Host.Session.Read((document, _) => document.Version) == 0)
                return;
            var (path, now) = (Path.Combine(folder, "case.3de"), await Content(served));
            var error = await served.Host.Session.SaveAs(path);
            Need(error is null, $"the project is not saved: {error?.Message}");
            await served.DisposeAsync();
            var again = OldProjectContent.Text(await OldProjectContent.Read(path, null, masses: false));
            Need(now == again, $"the saved project opens with another content: {Difference(now, again)}");
        }
        finally
        {
            await served.DisposeAsync();
            Directory.Delete(folder, recursive: true);
        }
    }

    private static async Task<string> Content(ServedHost served) => OldProjectContent.Text(await OldProjectContent.Read(served.Host.Session, masses: false));

    private static string Difference(string a, string b)
        => string.Join("; ", OldProjectContent.Differences(JsonNode.Parse(a), JsonNode.Parse(b)).Concat(OldProjectContent.Differences(JsonNode.Parse(b), JsonNode.Parse(a))).Take(5));

    private static void Need(bool holds, string fault)
    {
        if (!holds)
            throw new CaseFault(fault);
    }

    // One line of the file.
    private sealed class Step(ServedHost served, Line line, Dictionary<string, JsonObject> answers, HashSet<string> used, JsonObject kept)
    {
        // Gives the number of the checks.
        public async Task<int> Run()
        {
            Need(new[] { line.Do, line.Ask, line.Send }.Count(action => action is not null) == 1, "a line has one of do, ask and send");
            Need(line.Send is not null || (line.Headers ?? (object?)line.Except) is null, "only send takes headers and except");
            Need(line.Answer is null || (line.Do is not null && line.Refused is null), "only a do with no refused takes answer");
            Need(line.Each is null || (line.Each.Count == 1 && line.As is null), "each has one name, and it does not go with as");
            Need(line.Each is null || new[] { line.With, line.Headers, line.Expect, (JsonNode?)line.Send }.Any(part => part is not null && Reference().Matches(part.ToJsonString()).Any(match => match.Groups[1].Value.Split('.', '[')[0] == line.Each.Single().Key)), "no part of the line has the name of each");
            Need(line.At is null || line.As is not null, "at goes with as");
            Need(line.Ask is null || line.As is not null || line.Refused is not null || line.Expect is { Count: > 0 }, "the question checks nothing");
            var refusal = line.Refused ?? (line.Answer is { } name && Answer(name)["property"]?.ToString() is { } text && text.StartsWith("E-", StringComparison.Ordinal) ? text : null);
            var before = refusal is not null || (line.Send is { } send && !send.StartsWith("GET ", StringComparison.Ordinal)) ? await Content(served) : null;

            var (checks, applied) = (0, false);
            if (line.Each is not { } each)
            {
                checks = await Once(kept, refusal);
            }
            else
            {
                var (one, values) = each.Single();
                Need(values is JsonArray { Count: > 0 } && !kept.ContainsKey(one), $"each '{one}' has no list of values, or the name is taken");
                foreach (var value in values!.AsArray())
                {
                    var names = kept.DeepClone().AsObject();
                    names[one] = value?.DeepClone();
                    checks += await Once(names, refusal, value?.ToJsonString());
                }
            }

            if (before is not null && !applied)
                Need(before == await Content(served), $"a refusal changed the content: {Difference(before, await Content(served))}");
            return checks;

            async Task<int> Once(JsonObject names, string? code, string? value = null)
            {
                try
                {
                    return line.Send is null ? await Bus(names, code) : await Requests(names, code);
                }
                catch (CaseFault fault) when (value is not null)
                {
                    throw new CaseFault($"with {value}: {fault.Message}");
                }
            }

            async Task<int> Bus(JsonObject names, string? code)
            {
                var body = new JsonObject { ["name"] = line.Action, ["schemaVersion"] = 1, ["parameters"] = Filled(line.With, names) ?? new JsonObject() };
                var answer = await Request(HttpMethod.Post, line.Do is null ? "/queries" : "/commands", body, null);
                Need((int)answer["status"]! == 200, $"the request is refused: {answer.ToJsonString()}");
                return Judge(answer["body"]!.AsObject(), line.Do is null ? "result" : "outputs", names, code);
            }

            async Task<int> Requests(JsonObject names, string? code)
            {
                var parts = Filled(line.Send, names)!.ToString().Split(' ', 2);
                Need(parts.Length == 2, "send is a method and a path");
                var (sum, all) = (0, new[] { (Method: parts[0], Route: parts[1]) });
                if (parts.Contains("*"))
                {
                    var found = served.Routes().Where(route => (parts[0] == "*" || parts[0] == route.Method) && (parts[1] == "*" || parts[1] == route.Route)).ToArray();
                    all = [.. found.Where(route => line.Except?.Contains(route.Route) != true)];
                    Need(all.Length > 0 && (line.Except ?? []).All(left => found.Any(route => route.Route == left)), "no route is left, or except names no route");
                }

                foreach (var (method, route) in all)
                {
                    Need(served.Has(method, route.Split('?')[0]), $"the surface has no route {method} {route}");
                    Need(parts.Contains("*") || line.With is null || method != "GET", "a GET has no body");
                    var answer = await Request(new HttpMethod(method), route, Filled(line.With, names), Filled(line.Headers, names)?.AsObject());
                    var status = (int)answer["status"]!;
                    applied |= status < 400;
                    try
                    {
                        if (code is not null)
                            Need(status >= 400 && answer["body"]?["error"]?["code"]?.ToString() == code, $"the refusal {code} was expected, and the answer is {answer.ToJsonString()}");
                        else if (line.Expect?.ContainsKey("status") != true)
                            Need(status is >= 200 and < 300, $"the answer is {answer.ToJsonString()}");
                        sum += (code is null ? 0 : 1) + Expected(answer, names);
                    }
                    catch (CaseFault fault)
                    {
                        throw new CaseFault($"{method} {route}: {fault.Message}");
                    }

                    Keep(answer);
                }

                return sum;
            }
        }

        // The answer of the bus of commands or of queries.
        private int Judge(JsonObject answer, string result, JsonObject names, string? code)
        {
            var error = answer["error"];
            var got = error?["code"]?.ToString() ?? "accepted";
            Need(error is not null || line.Do is null || answer["status"]?.ToString() == "Applied", $"the command is not applied: {answer.ToJsonString()}");
            Need(got == (code ?? "accepted"), $"{code ?? "accepted"} was expected, and the answer is {got} {error?["message"]}");
            var checks = code is null ? 0 : 1;
            if (line.Answer is { } name)
            {
                Need(Same(Answer(name), got) is null, $"the answer '{name}' is {Answer(name)["property"]}, and the command is {got}");
                used.Add(name);
                checks = 1;
            }

            var part = error ?? answer[result];
            Keep(part);
            return checks + Expected(part, names);
        }

        private void Keep(JsonNode? part)
        {
            if (line.As is not { } name)
                return;
            Need(!kept.ContainsKey(name), $"the name '{name}' is taken");
            var found = line.At is { } at ? At(part, Filled(at, kept)!.ToString()) : [part];
            Need(found.Count == 1 && found[0] is not null, $"'{name}' is not one value");
            kept[name] = found[0]!.DeepClone();
        }

        private async Task<JsonObject> Request(HttpMethod method, string route, JsonNode? body, JsonObject? headers)
        {
            using var request = new HttpRequestMessage(method, route);
            if (body is not null && method != HttpMethod.Get)
                request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, headers?["Content-Type"]?.ToString() ?? "application/json");
            foreach (var (name, value) in headers ?? [])
                Need(name == "Content-Type" ? request.Content is not null || method == HttpMethod.Get : request.Headers.TryAddWithoutValidation(name, value!.ToString()), $"the header {name} is not sent");
            var events = served.EventCount();
            using var answer = await served.Http.SendAsync(request);
            var text = await answer.Content.ReadAsStringAsync();
            var json = answer.Content.Headers.ContentType?.MediaType == "application/json" && text.Length > 0;
            return new JsonObject { ["status"] = (int)answer.StatusCode, ["events"] = served.EventCount() - events, ["body"] = json ? JsonNode.Parse(text) : text };
        }

        private JsonObject Answer(string name) => answers.TryGetValue(name, out var answer) ? answer : throw new CaseFault($"the file has no answer '{name}'");

        private int Expected(JsonNode? result, JsonObject names)
        {
            foreach (var (path, raw) in line.Expect ?? [])
            {
                var (at, expected) = (Filled(path, names)!.ToString(), Filled(raw, names));
                foreach (var actual in At(result, at))
                {
                    var fault = Fault(expected, actual);
                    Need(fault is null, $"{at}: {fault}");
                }
            }

            return line.Expect?.Count ?? 0;
        }

        // What is wrong with the value, or null.
        private string? Fault(JsonNode? expected, JsonNode? actual)
        {
            if (expected is not JsonObject form)
                return Plain(expected) == Plain(actual) ? null : $"{Plain(expected)} was expected, and it is {Plain(actual)}";
            Need(form.All(member => member.Key is "answer" or "value" or "tolerance" or "contains" or "from"), $"a member of {form.ToJsonString()} is not known");
            if (form["from"] is { } from)
            {
                Need(Numbers(from).Length == Numbers(actual).Length, "from has another count of numbers");
                actual = Math.Sqrt(Numbers(from).Zip(Numbers(actual), (a, b) => (a - b) * (a - b)).Sum());
            }

            var data = form.ContainsKey("value") || form.ContainsKey("contains");
            Need(!form.ContainsKey("contains") || !(form.ContainsKey("value") || form.ContainsKey("tolerance") || form.ContainsKey("from")), "contains goes with no number");
            if (form["answer"]?.ToString() is { } name)
            {
                var answer = Answer(name);
                Need(!data || answer.ContainsKey("property"), $"the answer '{name}' is not prose, so the line cannot give another value");
                used.Add(name);
                form = data ? form : answer;
            }

            return Same(form, actual) is { } fault ? $"{(form["name"] is { } known ? $"'{known}': " : "")}{fault}" : null;
        }
    }

    private static string? Same(JsonObject form, JsonNode? actual)
    {
        if (form["contains"] is { } part)
            return Plain(actual).Contains(part.ToString(), StringComparison.Ordinal) && part.ToString().Length > 0 ? null : $"{Plain(actual)} does not contain {part}";
        if (form["property"] is { } text)
            return actual is JsonValue && actual.ToString() == text.ToString() ? null : $"{text} was expected, and it is {Plain(actual)}";
        if (form["atMost"] is { } most)
            return Numbers(actual).Single() <= most.GetValue<double>() ? null : $"at most {most} was expected, and it is {Plain(actual)}";
        Need(form["value"] is not null && form["tolerance"] is not null, $"the form {form.ToJsonString()} is not known");
        var (right, now, tolerance) = (Numbers(form["value"]), Numbers(actual), form["tolerance"]!.GetValue<double>());
        return right.Length == now.Length && right.Zip(now).All(pair => Math.Abs(pair.First - pair.Second) <= tolerance) ? null : $"{Plain(form["value"])} within {tolerance} was expected, and it is {Plain(actual)}";
    }

    // The numbers of a number, of a list, or of an object such as { x, y, z }.
    private static double[] Numbers(JsonNode? node) => node switch
    {
        JsonArray { Count: > 0 } list => [.. list.SelectMany(Numbers)],
        JsonObject { Count: > 0 } record => [.. record.SelectMany(member => Numbers(member.Value))],
        JsonValue value when value.GetValueKind() == JsonValueKind.Number => [double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture)],
        _ => throw new CaseFault($"{Plain(node)} is no number"),
    };

    private static string Plain(JsonNode? node)
        => node is JsonValue && node.GetValueKind() == JsonValueKind.Number ? Numbers(node)[0].ToString("R", CultureInfo.InvariantCulture) : node?.ToJsonString() ?? "null";

    // The values at the path. Each step of it must exist.
    private static List<JsonNode?> At(JsonNode? root, string path)
    {
        List<JsonNode?> found = [root];
        for (var rest = path; rest.Length > 0;)
        {
            var step = PathStep().Match(rest);
            Need(step.Success, $"the path '{path}' is not known at '{rest}'");
            rest = rest[step.Length..];
            found = [.. found.SelectMany(node => Next(node, step))];
        }

        return found;

        IEnumerable<JsonNode?> Next(JsonNode? node, Match step)
        {
            var (name, item) = (step.Groups["name"].Value, step.Groups["item"].Value);
            if (name.Length > 0 && node is JsonObject record && record.TryGetPropertyValue(name, out var member))
                return [member];
            if (name == "length" && node is JsonArray counted)
                return [counted.Count];
            Need(name.Length == 0 && node is JsonArray, $"'{path}' has nothing at '{step.Value}' of {Cut(node)}");
            var list = node!.AsArray();
            if (item == "*")
            {
                Need(list.Count > 0, $"'{path}': the list is empty");
                return list;
            }

            if (int.TryParse(item, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
            {
                Need(index < list.Count, $"'{path}': the list has {list.Count} items");
                return [list[index]];
            }

            var (key, text) = (item[..item.IndexOf('=', StringComparison.Ordinal)], item[(item.IndexOf('=', StringComparison.Ordinal) + 1)..]);
            var same = list.Where(one => one is JsonObject && one[key]?.ToString() == text).ToList();
            Need(same.Count == 1, $"'{path}': {same.Count} items have {item}, in {Cut(node)}");
            return same;
        }

        static string Cut(JsonNode? node) => node?.ToJsonString() is { } text ? text[..Math.Min(text.Length, 400)] : "null";
    }

    // The node with each ${path} replaced by the kept value. A text that is only one ${path} becomes the value itself.
    private static JsonNode? Filled(JsonNode? node, JsonObject names)
    {
        switch (node)
        {
            case JsonObject record:
                return new JsonObject(record.Select(member => KeyValuePair.Create(member.Key, Filled(member.Value, names))));
            case JsonArray list:
                return new JsonArray([.. list.Select(item => Filled(item, names))]);
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                var text = value.GetValue<string>();
                if (Reference().Match(text) is { Success: true } only && only.Length == text.Length)
                    return Named(only)?.DeepClone();
                return Reference().Replace(text, match => Named(match)?.ToString() ?? "");
            default:
                return node?.DeepClone();
        }

        JsonNode? Named(Match match) => At(names, match.Groups[1].Value) is [{ } one] ? one : throw new CaseFault($"'{match.Value}' is not one value");
    }

    [GeneratedRegex(@"^(?:\.?(?<name>[A-Za-z]\w*)|\[(?<item>\*|\d+|\w+=[^\]]+)\])")]
    private static partial Regex PathStep();

    [GeneratedRegex(@"\$\{([^}]*)\}")]
    private static partial Regex Reference();
}

internal sealed class CaseFault(string message) : Exception(message);
