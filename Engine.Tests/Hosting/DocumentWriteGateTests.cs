using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Engine.Contracts;
using Engine.Contracts.Fasteners;
using Engine.Contracts.Handlers;
using Engine.Contracts.Joints;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Determinism;
using Engine.Core.Hosting;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;
using Engine.Tests.Governance;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Engine.Tests.Hosting;

// Finding C1 of the council of 2026-12-04 (phase P0.211, TASK-0512, the answer C1 A of the owner). ADR-0008, validation rule 5,
// asks for a check that a query handler does not use the CommandBus or a mutating API, and anti-objective 3 says that a query
// never changes state. Until this task the rule held by convention only: `Engine.Contracts` gives `Engine.Core` its internals,
// so the compiler lets each file of `Engine.Core` call a write method of the Document. Three checks hold the rule now:
//
// 1. A scan: no file of an `Engine.*` project names a write method of the Document as a member, in a call or as a method
//    group, except `Engine.Core/CommandBus.cs`.
// 2. Reflection: the Document has no public method, no setter and no field that is not private, and `Engine.Contracts`
//    gives its internals to `Engine.Core` and to `Engine.Tests` only.
// 3. Behaviour: each query of `HandlerCatalog` runs with its required parameters on a Document with bodies, a joint, a
//    datum, a sketch and a sheet. The version, the log, the events and the value of each record stay the same.
//
// It runs engine code, so it is a test only, as DispatchSurfaceGateTests: eng/repo-gates does not compile it.
//
// Not covered: the caches of the backend (the second half of rule 5); a write through reflection; the optional parameters of
// a query. The scan matches by name, so a method of another type with the name of a write method is a false offence.
public class DocumentWriteGateTests
{
    // The one file that may call a write method of the Document (ADR-0008, anti-objective 2).
    private const string Bus = "Engine.Core/CommandBus.cs";

    private static readonly string[] EngineProjects =
        ["Engine.Contracts", "Engine.Core", "Engine.Kernel", "Engine.Geometry.Manifold", "Engine.Api.Http", "Engine.Api.Http.Server", "Engine.Cli"];

    // The reads of the internal scope. Each other internal or public method of the Document is a write, so a new method is a
    // write until this list names it.
    private static readonly HashSet<string> Reads = new(StringComparer.Ordinal) { "HasBody", "HasSketch" };

    internal static HashSet<string> WriteMethods() => typeof(Document)
        .GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
        .Where(method => (method.IsAssembly || method.IsFamilyOrAssembly || method.IsPublic) && !method.IsSpecialName && !Reads.Contains(method.Name))
        .Select(method => method.Name)
        .ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void The_Set_Of_Write_Methods_Is_Not_Empty_And_Holds_AppendCommand()
    {
        var methods = WriteMethods();
        Assert.Contains("AppendCommand", methods);
        Assert.Contains("AddBody", methods);
        Assert.DoesNotContain("HasBody", methods);
    }

    [Fact]
    public void No_File_Other_Than_The_CommandBus_Calls_A_Write_Method_Of_The_Document()
    {
        var sources = new List<(string Path, string Source)>();
        foreach (var project in EngineProjects)
        {
            var directory = RepositoryFiles.Path(project);
            Assert.True(Directory.Exists(directory), $"{project} was not found.");
            foreach (var file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
            {
                var relative = RepositoryFiles.Relative(file);
                if (!relative.Contains("/obj/", StringComparison.Ordinal) && !relative.Contains("/bin/", StringComparison.Ordinal))
                    sources.Add((relative, File.ReadAllText(file)));
            }
        }

        var offences = Offences(sources, WriteMethods());

        Assert.True(
            offences.Count == 0,
            "Anti-objectives 2 and 3, ADR-0008 validation rule 5: only Engine.Core/CommandBus.cs writes to the Document. A query "
            + "handler, or any other file, must not call a write method of the Document. If the call is a method of another type "
            + "with the same name, rename that method.\n  " + string.Join("\n  ", offences));
    }

    // The scanner on its own cases, so that a pass of the gate above is evidence.
    [Theory]
    [InlineData("Engine.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d) { d.AddBody(null!); } }", true)]
    [InlineData("Engine.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d) { d?.AppendCommand(null!); } }", true)]
    [InlineData("Engine.Core/Features/Regeneration.cs", "class H { void F(Document d) => d.ReplaceBody(null!); }", true)]
    [InlineData("Engine.Core/CommandBus.cs", "class H { void F(Document d) { d.AddBody(null!); } }", false)]
    [InlineData("Engine.Core/Queries/GetBodiesQueryHandler.cs", "class H { // d.AddBody(x);\n void F() { } }", false)]
    [InlineData("Engine.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d) { var b = d.HasBody(default); } }", false)]
    [InlineData("Engine.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d, List<BodyRecord> r) { r.ForEach(d.AddBody); } }", true)]
    [InlineData("Engine.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d) { Action<BodyRecord> a = d.AddBody; } }", true)]
    [InlineData("Engine.Core/Queries/GetBodiesQueryHandler.cs", "class H { string F() => nameof(Document.AddBody); }", false)]
    public void The_Scan_Finds_A_Call_Of_A_Write_Method_Outside_The_CommandBus(string path, string source, bool offence)
    {
        var offences = Offences([(path, source)], WriteMethods());
        Assert.Equal(offence, offences.Count > 0);
    }

    private static List<string> Offences(IEnumerable<(string Path, string Source)> sources, HashSet<string> methods)
    {
        var offences = new List<string>();
        foreach (var (path, source) in sources)
        {
            if (path == Bus || path == "Engine.Contracts/Document.cs")
                continue;

            // Each member name, in a call or as a method group (`list.ForEach(d.AddBody)`), but not in `nameof`.
            var tree = CSharpSyntaxTree.ParseText(source, path: path);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                var name = node switch
                {
                    MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
                    MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
                    _ => null,
                };
                if (name is null || !methods.Contains(name) || InNameOf(node))
                    continue;
                var line = node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                offences.Add($"{path}:{line} names {name}");
            }
        }

        return offences;
    }

    private static bool InNameOf(SyntaxNode node) => node.Ancestors().OfType<InvocationExpressionSyntax>()
        .Any(call => call.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" });

    // The keyword `internal` keeps each write method away from a client. A change to `public` passed each gate before
    // this task, and the rule of one authority depends on that keyword. A setter or a field gives a write that the scan does
    // not see, because it is an assignment and not a member call, so each one must be private.
    [Fact]
    public void The_Document_Has_No_Public_Write_Member()
    {
        var problems = new List<string>();
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        foreach (var method in typeof(Document).GetMethods(all).Where(method => method.IsPublic && !method.IsSpecialName))
            problems.Add($"public method {method.Name} (a read is a property)");
        foreach (var property in typeof(Document).GetProperties(all))
            if (property.SetMethod is { IsPrivate: false })
                problems.Add($"setter of {property.Name} that is not private");
        foreach (var field in typeof(Document).GetFields(all))
            if (!field.IsLiteral && !field.IsPrivate && !field.Name.Contains('<', StringComparison.Ordinal))
                problems.Add($"field {field.Name} that is not private");

        Assert.True(
            problems.Count == 0,
            "The Document gives each client a read only. A write goes through the CommandBus (anti-objective 2).\n  "
            + string.Join("\n  ", problems));
    }

    [Fact]
    public void Engine_Contracts_Gives_Its_Internals_To_Engine_Core_And_Engine_Tests_Only()
    {
        var friends = typeof(Document).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(attribute => attribute.AssemblyName)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(["Engine.Core", "Engine.Tests"], friends);
    }

    // The value of each required parameter of a query, by its name. A new query with a new required parameter fails here
    // until this table gives a value, so the test runs each query of the catalog.
    private static Dictionary<string, object?> Values(Scene scene) => new(StringComparer.Ordinal)
    {
        ["bodyId"] = scene.Parent,
        ["featureId"] = scene.Parent,
        ["element"] = "+z",
        ["bodyIdA"] = scene.Parent,
        ["featureIdA"] = scene.Parent,
        ["elementA"] = "+x",
        ["bodyIdB"] = scene.Child,
        ["featureIdB"] = scene.Child,
        ["elementB"] = "-z",
        ["jointId"] = scene.Joint,
        ["poses"] = $"|{scene.Joint}:0:1",
        ["datumId"] = scene.Datum,
        ["sketchId"] = scene.Sketch,
        ["sheetId"] = scene.Sheet,
        ["viewId"] = scene.View,
        ["x"] = 20.0,
        ["y"] = 0.0,
        ["z"] = 0.0,
        ["nx"] = 1.0,
        ["ny"] = 0.0,
        ["nz"] = 0.0,
        ["rightX"] = 1.0,
        ["rightY"] = 0.0,
        ["rightZ"] = 0.0,
        ["upX"] = 0.0,
        ["upY"] = 1.0,
        ["upZ"] = 0.0,
        ["eyeX"] = 0.0,
        ["eyeY"] = 0.0,
        ["eyeZ"] = 1.0,
        ["screwId"] = scene.Screw,
        ["diameter"] = 4.0,
        ["length"] = 10.0,
    };

    private sealed record Scene(DocumentSession Session, ManifoldGeometryBackend Backend, Guid Parent, Guid Child, Guid Joint, Guid Datum, Guid Sketch, Guid Sheet, Guid View, Guid Screw);

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");
    }

    // A parent box of 40 x 30 x 10 and a child box of 20 x 10 x 6 on a pivot from the face "+x" of the parent to the face "-z"
    // of the child (the scene of CheckTravelTests), a datum on the face "+z" of the parent, a closed sketch with its extrude, and
    // a sheet with one view that a command moved, and a plate with a screw.
    private static async Task<Scene> NewScene()
    {
        var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend));
        var parent = await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }, "bodyId");
        var child = await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 6 }, "bodyId");
        var joint = await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
            ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z",
            Cos = 1, Sin = 0, LowerCos = 1, LowerSin = 0, UpperCos = 0, UpperSin = 1,
        }, "jointId");

        var datum = await Applied(session, new CreateDatumCommand { FeatureId = parent, Element = "+z" }, "datumId");
        var sketch = await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        (double X, double Y)[] corners = [(60, 0), (70, 0), (70, 6), (60, 6)];
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }, "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] }, "lineId");
        await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 5 }, "bodyId");

        var sheet = await Applied(session, new CreateSheetCommand { SheetName = "Sheet 1" }, "sheetId");
        var view = await Applied(session, new AddSheetViewCommand
        {
            SheetId = sheet, RightX = 1, RightY = 0, RightZ = 0, UpX = 0, UpY = 1, UpZ = 0, EyeX = 0, EyeY = 0, EyeZ = 1,
            ScaleNumerator = 1, ScaleDenominator = 1, X = 200, Y = 150,
        }, "viewId");
        // A move of the view stores the views of the sheet as a list that can grow, so the check of the values has a list that a
        // cast can change in place.
        await Applied(session, new MoveSheetViewCommand { SheetId = sheet, ViewId = view, X = 210, Y = 150 }, "viewId");

        // ADR-0264 item 1 (phase K20, TASK-0580): a plate with a screw, apart from the other bodies, for CheckToolAccess.
        var plate = await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 10 }, "bodyId");
        var moved = await Applied(session, new TranslateCommand { BodyId = plate, Dx = 0, Dy = 200, Dz = 0 }, "bodyId");
        var holed = await Applied(session, new HoleCommand { BodyId = moved, FeatureId = plate, Element = "+z", X = 0, Y = 200, Z = 5, Diameter = 5.5 }, "bodyId");
        var screw = await Applied(session, new AddScrewCommand
        {
            BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = "M5", Length = 8,
            Head = ScrewRecord.SocketHead,
        }, "screwId");

        return new Scene(session, backend, parent, child, joint, datum, sketch, sheet, view, screw);
    }

    // The state that a query must not change: the version, the count of the log and of the events, the time of the last
    // change, each record of the Document by reference (a Replace gives a new reference) and by value as JSON (a sketch and a
    // sheet hold lists, which a cast can change in place), and the hash of the bits of each mesh, sketch point and datum frame
    // of the determinism probe (ADR-0074).
    private sealed record State(long Version, int Log, int Events, DateTime UpdatedAt, IReadOnlyList<object> Records, IReadOnlyList<string> Values, string Hash);

    private static async Task<State> Read(Scene scene)
    {
        var state = await scene.Session.Read((document, events) => new State(
            document.Version,
            document.Log.Count,
            events.Count,
            document.UpdatedAt,
            [.. document.Bodies, .. document.Sketches, .. document.Images, .. document.Datums, .. document.References, .. document.Sheets, .. document.Joints],
            [],
            ""));
        state = state with { Values = [.. state.Records.Select(record => JsonSerializer.Serialize(record, record.GetType()))] };
        var hash = await scene.Session.ReadGeometry((document, backend) => CrossPlatformProbe.State(SectionView.Live(document), backend).Hash);
        return state with { Hash = hash };
    }

    [NativeManifoldFact]
    public async Task Each_Query_Of_The_Catalog_Leaves_The_Document_And_The_Events_As_They_Were()
    {
        var scene = await NewScene();
        using var backend = scene.Backend;
        var values = Values(scene);
        var before = await Read(scene);
        var refused = new List<string>();

        foreach (var handler in HandlerCatalog.QueryHandlers())
        {
            var missing = handler.Parameters.Where(p => p.Value.Required && !values.ContainsKey(p.Key)).Select(p => p.Key).ToList();
            Assert.True(missing.Count == 0, $"{handler.QueryName}: the table Values gives no value for {string.Join(", ", missing)}.");

            var parameters = handler.Parameters.Where(p => p.Value.Required).ToDictionary(p => p.Key, p => values[p.Key]);
            var query = handler.Create(new QueryInput(parameters, Guid.NewGuid()));
            var result = await scene.Session.Query<object>(query);
            if (result.Error is not null)
                refused.Add($"{handler.QueryName}: {result.Error.Code}");

            var after = await Read(scene);
            Assert.True(before.Version == after.Version, $"{handler.QueryName} changed the version.");
            Assert.True(before.Log == after.Log, $"{handler.QueryName} changed the log.");
            Assert.True(before.Events == after.Events, $"{handler.QueryName} wrote an event.");
            Assert.True(before.UpdatedAt == after.UpdatedAt, $"{handler.QueryName} changed the time of the last change.");
            Assert.True(before.Records.Count == after.Records.Count, $"{handler.QueryName} added or removed a record.");
            for (var i = 0; i < before.Records.Count; i++)
            {
                Assert.True(ReferenceEquals(before.Records[i], after.Records[i]), $"{handler.QueryName} replaced the record {before.Records[i]}.");
                Assert.True(before.Values[i] == after.Values[i], $"{handler.QueryName} changed the value of the record {before.Records[i]}.");
            }
            Assert.True(before.Hash == after.Hash, $"{handler.QueryName} changed the geometry of a body, a sketch point or a datum.");
        }

        // Each query must succeed with its required parameters, so a refusal at the first check does not make this test pass.
        // The optional parameters do not run (see the comment of the class).
        Assert.True(refused.Count == 0, "Each query of the catalog must succeed on the scene:\n  " + string.Join("\n  ", refused));
    }
}
