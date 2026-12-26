using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;

namespace Design.Tests.Wiring;

// A project with electric parts, made through the commands only. A list is short texts: "p plus voltsMin=4 voltsMax=6, m minus" for the pins, "a p m
// contactOhmMax=0.02" for the connectors, "p-q ohm=0" for the links and "stallAmps 2 A @6 V, ampsLong 3 A !supposed" for the values.
internal sealed class WiringProject(DocumentSession? opened = null)
{
    public DocumentSession Session { get; } = opened ?? new(DesignHosting.CreateDefault(new InProcessMeshBackend()));

    // The same project with the kernel that moves and cuts bodies.
    public static WiringProject WithRealBodies() => new(new(DesignHosting.CreateDefault(new Design.Geometry.Manifold.ManifoldGeometryBackend())));

    // Two pins that touch.
    public Task<Guid> Plug(Guid a, string pinA, Guid b, string pinB) => Applied(new ConnectPinsCommand { ComponentA = a, PinA = pinA, ComponentB = b, PinB = pinB, Carrier = "plug" });

    private Guid? _thick;

    public static string Text(string kind, string pins = "", string values = "", string connectors = "", string links = "", string state = "published", string more = "")
    {
        static string[] Split(string list) => list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string End(string word) => $"\"state\":\"{word}\",\"source\":\"test\"";
        string Members(IEnumerable<string> words) => string.Concat(words.Select(word => word.Split('=')).Select(pair => $"\"{pair[0]}\":\"{pair[1]}\","));
        string Value(string text)
        {
            var (condition, own) = (text.Split('@') is [_, var rest] ? rest.Split('!')[0].Trim() : null, text.Split('!') is [_, var word] ? word : state);
            var words = text.Split('@', '!')[0].Trim().Split(' ');
            var number = words[0] is "type" or "pinMap" or "takesCurrentBack" ? $"\"text\":\"{string.Join(' ', words[1..]).Replace(';', ',')}\",\"unit\":\"1\"" : (words[1].Split("..") is [var low, var high] ? $"\"low\":\"{low}\",\"high\":\"{high}\"" : $"\"value\":\"{words[1]}\"") + $",\"unit\":\"{words[2]}\"";
            return $"{{\"key\":\"{words[0]}\",{number},{(condition is null ? "" : $"\"condition\":\"{condition}\",")}{End(own)}}}";
        }

        string Pin(string text)
        {
            var words = text.Split(' ');
            return $"{{\"id\":\"{words[0]}\",\"role\":\"{words[1]}\",{Members(words[2..])}{End(state)}}}";
        }

        string Connector(string text)
        {
            var words = text.Split(' ');
            return $"{{\"id\":\"{words[0]}\",\"pinIds\":[{string.Join(',', words[1..].Where(word => !word.Contains('=')).Select(word => $"\"{word}\""))}],{Members(words.Where(word => word.Contains('=')))}{End(state)}}}";
        }

        string Link(string text)
        {
            var words = text.Split(' ');
            return $"{{\"fromPin\":\"{words[0].Split('-')[0]}\",\"toPin\":\"{words[0].Split('-')[1]}\",{Members(words[1..])}{End(state)}}}";
        }

        return $"{{\"format\":1,\"family\":\"component\",\"kind\":\"{kind}\",\"key\":\"k-{Guid.NewGuid():N}\",\"version\":1,\"name\":\"Test\",\"reference\":\"T-1\",{more}\"values\":[{string.Join(',', Split(values).Select(Value))}],"
            + $"\"pins\":[{string.Join(',', Split(pins).Select(Pin))}],\"connectors\":[{string.Join(',', Split(connectors).Select(Connector))}],\"links\":[{string.Join(',', Split(links).Select(Link))}]}}";
    }

    public async Task<Guid> Applied(Command command, string output = "connectionId")
    {
        var result = await Session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message} {string.Join(' ', result.Diagnostics.Select(one => one.Message))}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    public async Task Refused(string code, string reason, Command command)
    {
        var result = await Session.Apply(command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Contains(reason, result.Error!.Message, StringComparison.Ordinal);
    }

    public Task<Guid> Sheet(string text) => Applied(new AddDataSheetCommand { Sheet = text }, "sheetId");

        public Task<Guid> Part(string kind, string pins, string values = "", string connectors = "", string links = "") => PartOf(Text(kind, pins, values, connectors, links));

    private async Task<Guid> PartOf(string text) => await Applied(new AddComponentCommand { ComponentName = "Part", SheetId = await Sheet(text) }, "componentId");

    // Two pins with a short thick wire that is soldered: it has no resistance and no heat that a test can see.
    public async Task<Guid> Join(Guid a, string pinA, Guid b, string pinB) => await Wire(a, pinA, b, pinB,
        _thick ??= await Sheet(Text("wire", values: "ohmPerMetre20 0.001 ohm/m, coreMm2 20 mm2, coreDiameter 7 mm, outerDiameter 7.4 mm, insulationCelsius 200 C")), "1");

    public Task<Guid> Wire(Guid a, string pinA, Guid b, string pinB, Guid? sheet = null, string? length = null)
        => Applied(new ConnectPinsCommand { ComponentA = a, PinA = pinA, ComponentB = b, PinB = pinB, WireSheetId = sheet, LengthMillimetres = length });

    public async Task<ElectricReport> Check() => (await Session.Query<ElectricReport>(new CheckElectricQuery())).Result!;

    public async Task<ElectricNetsInfo> Nets() => (await Session.Query<ElectricNetsInfo>(new GetElectricNetsQuery())).Result!;

    public async Task<ElectricLine> Line(string code, Guid? subject = null, string? pin = null)
        => Assert.Single((await Check()).Lines, line => line.Kind == code && (subject is null || line.Subject == subject) && (pin is null || line.Pin == pin));

    public async Task<string> Words() => string.Join('\n', (await Check()).Lines.Select(line => $"{line.Kind} {line.Verdict} {line.Pin} {line.Situation} {line.Value} {string.Join(' ', line.Inputs.Select(input => input.Key))}"));
}
