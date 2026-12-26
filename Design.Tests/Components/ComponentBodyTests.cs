using System.Net;
using System.Text;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Proposing;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Wiring;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Design.Tests.Components;

// ADR-0409 (row S5.11, TASK-0825): the body of an electric part. An agent asks for the steps and posts them as they are, and the person accepts them.
public sealed class ComponentBodyTests
{
    private const string End = "\"state\":\"sheet\",\"source\":\"Written for the test.\"}";

    // A box with one corner at the origin, a round nose along X, a round nose along Y and a hole along Z.
    private const string Shape = "\"shape\":[{\"form\":\"box\",\"x\":\"20\",\"y\":\"10\",\"z\":\"5\",\"sizeX\":\"40\",\"sizeY\":\"20\",\"sizeZ\":\"10\"," + End
        + ",{\"form\":\"cylinder\",\"x\":\"42\",\"y\":\"10\",\"z\":\"5\",\"axis\":\"x\",\"diameter\":\"6\",\"height\":\"10\"," + End
        + ",{\"form\":\"cylinder\",\"x\":\"10\",\"y\":\"22\",\"z\":\"5\",\"axis\":\"y\",\"diameter\":\"4\",\"height\":\"6\"," + End
        + ",{\"form\":\"hole\",\"x\":\"30\",\"y\":\"5\",\"axis\":\"z\",\"diameter\":\"3\"," + End + "],";

    private sealed class Bench : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private readonly HttpClient _http;

        private Bench(DesignHost host, WebApplication app)
        {
            (_app, Host, Project) = (app, host, new WiringProject(host.Session));
            _http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        }

        public DesignHost Host { get; }

        public WiringProject Project { get; }

        public static async Task<Bench> Start()
        {
            var host = new DesignHost(new ManifoldGeometryBackend(), forks: () => new ManifoldGeometryBackend());
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.AddDesignSurface(host);
            var app = builder.Build();
            app.MapDesignSurface();
            await app.StartAsync();
            return new Bench(host, app);
        }

        public async Task<Guid> Part(string shape, string name = "Battery")
            => await Project.Applied(new AddComponentCommand { ComponentName = name, SheetId = await Project.Sheet(WiringProject.Text("battery", "p plus, m minus", more: shape)) }, "componentId");

        public async Task<JsonElement> Post(string route, object body)
        {
            using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            using var response = await _http.PostAsync(route, content);
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created, text);
            return JsonDocument.Parse(text).RootElement;
        }

        // The answer of the query goes into the proposal with no change.
        public async Task<(Guid Body, JsonElement Answer)> Make(Guid component, Guid? body = null)
        {
            var asked = new Dictionary<string, object> { ["componentId"] = component };
            if (body is { } given)
                asked["bodyId"] = given;
            var answer = (await Post("/queries", new { name = "GetComponentBodySteps", schemaVersion = 1, parameters = asked })).GetProperty("result");
            var proposal = (await Post("/proposals", new { summary = "The body of the part", commands = answer.GetProperty("steps") })).GetProperty("id").GetGuid();
            await Host.Proposals.Preview(proposal);
            var closed = await Host.Proposals.Accept(proposal);
            Assert.True(closed?.State == ProposalStates.Accepted, JsonSerializer.Serialize(closed));
            return (answer.GetProperty("bodyId").GetGuid(), answer);
        }

        public async Task<ComponentEntry> Entry() => Assert.Single((await Host.Session.Query<ComponentsInfo>(new GetComponentsQuery())).Result!.Components);

        public async ValueTask DisposeAsync()
        {
            _http.Dispose();
            await _app.DisposeAsync();
        }
    }

    [NativeManifoldFact]
    public async Task The_Sheet_Gives_The_Body_In_One_Step_And_No_Print_Holds_It()
    {
        await using var bench = await Bench.Start();
        var box = await bench.Project.Applied(new CreateBoxCommand { SizeX = 60, SizeY = 60, SizeZ = 2 }, "bodyId");
        var component = await bench.Part(Shape);
        var (body, answer) = await bench.Make(component);

        Assert.Equal(JsonValueKind.Null, answer.GetProperty("oldBodyId").ValueKind);
        Assert.Equal((body, false), ((await bench.Entry()).LiveBodyId!.Value, (await bench.Entry()).BodyMissing));
        var live = (await bench.Host.Session.Query<BodyInfo>(new GetBodyInfoQuery { BodyId = body })).Result!;
        Assert.Equal(("Battery", BodyRecord.Context), (live.Name, live.Role));

        // The volumes and the centres by hand: the noses go 3 mm and 1 mm into the box, so a nose in a wrong direction has another volume. The round faces are plane facets, so the difference is small and not zero.
        (double Volume, double X, double Y, double Z)[] forms = [(8000, 20, 10, 5), (63 * Math.PI, 43.5, 10, 5), (20 * Math.PI, 10, 22.5, 5), (-22.5 * Math.PI, 30, 5, 5)];
        var mass = (await bench.Host.Session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Result!;
        var volume = forms.Sum(form => form.Volume);
        Assert.Equal(volume, mass.Volume, volume * 0.0003);
        Assert.Equal(forms.Sum(form => form.Volume * form.X) / volume, mass.Centre.X, 0.02);
        Assert.Equal(forms.Sum(form => form.Volume * form.Y) / volume, mass.Centre.Y, 0.02);
        Assert.Equal(5, mass.Centre.Z, 0.001);

        // The proof of the row: the print export has the box only.
        Assert.Equal(box, Assert.Single(await bench.Host.Session.ReadGeometry(StlExport.Print)).BodyId);

        await bench.Project.Applied(new UndoCommand());
        Assert.Equal((null, false), ((await bench.Entry()).LiveBodyId, (await bench.Entry()).BodyMissing));
        Assert.Equal(box, Assert.Single(await bench.Host.Session.ReadGeometry(StlExport.Print)).BodyId);
    }

    [NativeManifoldFact]
    public async Task The_Part_Follows_Its_Body_And_A_Real_Shape_Takes_Its_Place()
    {
        await using var bench = await Bench.Start();
        var component = await bench.Part(Shape);
        var switched = await bench.Project.Part("switch", "a none, b none", links: "a-b ohm=0");
        var wire = await bench.Project.Wire(component, "p", switched, "a", length: "100");
        async Task<ComponentEntry> Battery() => (await bench.Host.Session.Query<ComponentsInfo>(new GetComponentsQuery())).Result!.Components.Single(entry => entry.Component.Id == component);

        var (body, _) = await bench.Make(component);
        var moved = await bench.Project.Applied(new TranslateCommand { BodyId = body, Dx = 100, Dy = 0, Dz = 0 }, "bodyId");
        Assert.Equal(moved, (await Battery()).LiveBodyId);

        // A shape that a person drew is a part to print until it takes the place.
        var real = await bench.Project.Applied(new CreateBoxCommand { SizeX = 41, SizeY = 21, SizeZ = 11 }, "bodyId");
        var (after, answer) = await bench.Make(component, real);
        Assert.Equal((real, moved), (after, answer.GetProperty("oldBodyId").GetGuid()));
        Assert.Equal(real, (await Battery()).LiveBodyId);
        Assert.Equal(["p", "m"], (await Battery()).Parts.Pins.Select(pin => pin.Id));
        Assert.Equal(wire, Assert.Single((await bench.Project.Nets()).Connections).Id);
        Assert.Empty(await bench.Host.Session.ReadGeometry(StlExport.Print));

        // The same body again needs its role only.
        var (_, again) = await bench.Make(component, real);
        Assert.Equal("SetBodyRole", Assert.Single(again.GetProperty("steps").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, again.GetProperty("oldBodyId").ValueKind);
    }

    // ADR-0828 item 2 (row S5.12): the real steps of the body give the frame of the part back, also for a cylinder that lies along X or Y. A small box is 3 mm in front of each plug.
    [NativeManifoldTheory]
    [InlineData("x")]
    [InlineData("y")]
    [InlineData("z")]
    public async Task The_Body_Of_The_Sheet_Shows_The_Place_Of_A_Plug(string axis)
    {
        await using var bench = await Bench.Start();
        var shape = $"\"shape\":[{{\"form\":\"cylinder\",\"axis\":\"{axis}\",\"x\":\"5\",\"y\":\"6\",\"z\":\"7\",\"diameter\":\"8\",\"height\":\"20\",\"state\":\"sheet\",\"source\":\"test\"}}],";
        const string size = "plugLength=4 plugWidth=2 plugHeight=2";
        var sheet = await bench.Project.Sheet(WiringProject.Text("battery", "p plus, m minus", connectors: $"a p plugX=40 plugY=1 plugZ=2 plugOut=+x plugUp=+z {size}, b m plugX=3 plugY=-50 plugZ=4 plugOut=-y plugUp=+x {size}", more: shape));
        var component = await bench.Project.Applied(new AddComponentCommand { ComponentName = "Motor", SheetId = sheet }, "componentId");
        await bench.Make(component);
        foreach (var (connector, x, y, z) in new[] { ("a", 48, 1, 2), ("b", 3, -58, 4) })
        {
            var small = await bench.Project.Applied(new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 }, "bodyId");
            small = await bench.Project.Applied(new TranslateCommand { BodyId = small, Dx = x, Dy = y, Dz = z }, "bodyId");
            var way = (await bench.Host.Session.Query<PlugAccessInfo>(new CheckPlugAccessQuery { ComponentId = component, ConnectorId = connector })).Result!.Way;
            Assert.Equal((small, 3.0), (Assert.Single(way.BodyIds), Math.Round(way.Travel!.Value, 6)));
        }
    }

    [NativeManifoldFact]
    public async Task A_Servo_Of_The_Library_Has_The_Size_Of_Its_Drawing()
    {
        await using var bench = await Bench.Start();
        var sheet = await bench.Project.Sheet(RepositoryFiles.Read("Design.Values", "Library", "component", "sts3215-c046.json"));
        var (body, answer) = await bench.Make(await bench.Project.Applied(new AddComponentCommand { ComponentName = "Servo", SheetId = sheet }, "componentId"));
        Assert.Equal(["CreateBox", "RenameBody", "SetBodyRole", "SetComponentBody"], answer.GetProperty("steps").EnumerateArray().Select(step => step.GetProperty("name").GetString()));
        Assert.Equal(45.23 * 24.73 * 36.5, (await bench.Host.Session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Result!.Volume, 1e-6);
    }

    [NativeManifoldFact]
    public async Task A_Sheet_With_No_Shape_Gives_No_Size()
    {
        await using var bench = await Bench.Start();
        var component = await bench.Part("");
        async Task Refused(string code, GetComponentBodyStepsQuery query)
        {
            var result = await bench.Host.Session.Query<ComponentBodyStepsInfo>(query);
            Assert.Null(result.Result);
            Assert.Equal(code, result.Error?.Code);
        }

        await Refused(DiagnosticCodes.ComponentInvalid, new() { ComponentId = component });
        await Refused(DiagnosticCodes.ComponentInvalid, new() { ComponentId = component, BodyId = Guid.NewGuid() });
        await Refused(DiagnosticCodes.ComponentNotFound, new() { ComponentId = Guid.NewGuid() });
    }
}
