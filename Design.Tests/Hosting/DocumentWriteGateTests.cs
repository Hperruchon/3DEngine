using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Determinism;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Design.Tests.Hosting;

// Finding C1 of the council of 2026-12-04 (phase P0.211, TASK-0512, the answer C1 A of the owner). ADR-0008, validation rule 5,
// asks for a check that a query handler does not use the CommandBus or a mutating API, and anti-objective 3 says that a query
// never changes state. Until this task the rule held by convention only: `Design.Contracts` gives `Design.Core` its internals,
// so the compiler lets each file of `Design.Core` call a write method of the Document. Three checks hold the rule now:
//
// 1. A scan: no file of an `Design.*` project names a write method of the Document as a member, in a call or as a method
//    group, except `Design.Core/CommandBus.cs`.
// 2. Reflection: the Document has no public method, no setter and no field that is not private, and `Design.Contracts`
//    gives its internals to `Design.Core` and to `Design.Tests` only.
// 3. Behaviour: each query of `HandlerCatalog` runs with its required parameters on a Document with bodies, a joint, a
//    datum, a sketch and a sheet, or on a plate with a screw. The version, the log, the events, the value of each record and
//    the geometry stay the same.
//
// It runs engine code, so it is a test only, as DispatchSurfaceGateTests: eng/repo-gates does not compile it.
//
// Not covered: the caches of the backend (the second half of rule 5); a write through reflection; the optional parameters of
// a query. The scan matches by name, so a method of another type with the name of a write method is a false offence.
public class DocumentWriteGateTests
{
    // The one file that may call a write method of the Document (ADR-0008, anti-objective 2).
    private const string Bus = "Design.Core/CommandBus.cs";

    private static readonly string[] DesignProjects =
        ["Design.Contracts", "Design.Core", "Design.Electric", "Design.Kernel", "Design.Making", "Design.Mechanics", "Design.Values", "Design.Geometry.Manifold", "Design.Api.Http", "Design.Api.Http.Server", "Design.Cli"];

    // The reads of the internal scope. Each other internal or public method of the Document is a write, so a new method is a
    // write until this list names it.
    private static readonly HashSet<string> Reads = new(StringComparer.Ordinal) { "FindRecord" };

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
        Assert.Contains("AddRecord", methods);
        Assert.DoesNotContain("FindRecord", methods);
    }

    [Fact]
    public void No_File_Other_Than_The_CommandBus_Calls_A_Write_Method_Of_The_Document()
    {
        var sources = new List<(string Path, string Source)>();
        foreach (var project in DesignProjects)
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
            "Anti-objectives 2 and 3, ADR-0008 validation rule 5: only Design.Core/CommandBus.cs writes to the Document. A query "
            + "handler, or any other file, must not call a write method of the Document. If the call is a method of another type "
            + "with the same name, rename that method.\n  " + string.Join("\n  ", offences));
    }

    // The scanner on its own cases, so that a pass of the gate above is evidence.
    [Theory]
    [InlineData("Design.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d) { d.AddRecord(null!); } }", true)]
    [InlineData("Design.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d) { d?.AppendCommand(null!); } }", true)]
    [InlineData("Design.Core/Features/Regeneration.cs", "class H { void F(Document d) => d.ReplaceRecord(null!); }", true)]
    [InlineData("Design.Core/CommandBus.cs", "class H { void F(Document d) { d.AddRecord(null!); } }", false)]
    [InlineData("Design.Core/Queries/GetBodiesQueryHandler.cs", "class H { // d.AddRecord(x);\n void F() { } }", false)]
    [InlineData("Design.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d) { var b = d.FindRecord(null!, default); } }", false)]
    [InlineData("Design.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d, List<BodyRecord> r) { r.ForEach(d.AddRecord); } }", true)]
    [InlineData("Design.Core/Queries/GetBodiesQueryHandler.cs", "class H { void F(Document d) { Action<BodyRecord> a = d.AddRecord; } }", true)]
    [InlineData("Design.Core/Queries/GetBodiesQueryHandler.cs", "class H { string F() => nameof(Document.AddRecord); }", false)]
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
            if (path == Bus || path == "Design.Contracts/Document.cs")
                continue;

            // Each member name, in a call or as a method group (`list.ForEach(d.AddRecord)`), but not in `nameof`.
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
    public void Design_Contracts_Gives_Its_Internals_To_Design_Core_And_Design_Tests_Only()
    {
        var friends = typeof(Document).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(attribute => attribute.AssemblyName)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(["Design.Core", "Design.Tests"], friends);
    }

    // A Document, and the value of each required parameter of the queries that run on it, by its name.
    private sealed record Scene(DocumentSession Session, ManifoldGeometryBackend Backend, IReadOnlyDictionary<string, object?> Values);

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");
    }

    // A parent box of 40 x 30 x 10 and a child box of 20 x 10 x 6 on a pivot from the face "+x" of the parent to the face "-z"
    // of the child, a datum on the face "+z" of the parent, a closed sketch with its extrude, and a sheet with one view that a
    // command moved. The pivot turns about 1 degree, so the check of its travel has few steps.
    private static async Task<Scene> NewScene()
    {
        var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var parent = await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }, "bodyId");
        var child = await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 6 }, "bodyId");
        var joint = await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
            ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z",
            Cos = 1, Sin = 0, LowerCos = 1, LowerSin = 0, UpperCos = 50, UpperSin = 1,
        }, "jointId");
        var strength = await Applied(session, new AddStrengthCheckCommand { CheckName = "Lid", Kind = StrengthCheckRecord.Catch, BodyId = child, OtherBodyId = parent }, "strengthCheckId");
        var whole = await Applied(session, new AddStrengthCheckCommand { CheckName = "Whole", Kind = StrengthCheckRecord.Whole, BodyId = child }, "strengthCheckId");
        var savedView = await Applied(session, new AddSavedViewCommand { View = new(Guid.Empty, "V", new(300, -400, 200), new(0, 0, 0), new(0, 0, 1), 50, null, new(1, -1, 2), 0.8, 0.5) }, "savedViewId");
        var motion = await Applied(session, new AddMotionCommand
        {
            MotionName = "Lid", HeldBodyIds = parent.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1,
            Orders = $$"""[{"do":"moveTo","axis":"joint:{{joint}}","to":"1","unit":"deg","in":"1"}]""",
        }, "motionId");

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
        // An electric part whose sheet has a shape (ADR-0409).
        var battery = await Applied(session, new AddDataSheetCommand { Sheet = Design.Tests.Wiring.WiringProject.Text("battery", "p plus, m minus", connectors: "j p m", more: """
            "shape":[{"form":"box","x":"0","y":"0","z":"0","sizeX":"3","sizeY":"2","sizeZ":"1","state":"sheet","source":"test"}],
            """) }, "sheetId");
        var component = await Applied(session, new AddComponentCommand { ComponentName = "Battery", SheetId = battery }, "componentId");
        var second = await Applied(session, new AddComponentCommand { ComponentName = "Second battery", SheetId = battery }, "componentId");
        var gauge = await Applied(session, new AddDataSheetCommand { Sheet = Design.Tests.Wiring.WiringProject.Text("wire", values: "ohmPerMetre20 0.053 ohm/m, coreMm2 0.33 mm2, coreDiameter 0.76 mm, outerDiameter 1.7 mm, insulationCelsius 80 C") }, "sheetId");
        var wire = await Applied(session, new ConnectPinsCommand { ComponentA = component, PinA = "p", ComponentB = second, PinB = "p", Carrier = "wire", WireSheetId = gauge, LengthMillimetres = "150" }, "connectionId");
        var wirePath = await Applied(session, new SetWirePathCommand { ConnectionIds = $"{wire}", Points = $"{parent}:0:0:50:false|{parent}:0:0:90:false" }, "wirePathId");
        var process = await Applied(session, new AddDataSheetCommand { Sheet = """{"format":1,"family":"process","key":"test","version":1,"name":"Test","values":[]}""" }, "sheetId");
        var view = await Applied(session, new AddSheetViewCommand
        {
            SheetId = sheet, RightX = 1, RightY = 0, RightZ = 0, UpX = 0, UpY = 1, UpZ = 0, EyeX = 0, EyeY = 0, EyeZ = 1,
            ScaleNumerator = 1, ScaleDenominator = 1, X = 200, Y = 150,
        }, "viewId");
        // A move of the view stores the views of the sheet as a list that can grow, so the check of the values has a list that a
        // cast can change in place.
        await Applied(session, new MoveSheetViewCommand { SheetId = sheet, ViewId = view, X = 210, Y = 150 }, "viewId");

        return new Scene(session, backend, new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = parent,
            ["featureId"] = parent,
            ["element"] = "+z",
            ["bodyIdA"] = parent,
            ["featureIdA"] = parent,
            ["elementA"] = "+x",
            ["bodyIdB"] = child,
            ["featureIdB"] = child,
            ["elementB"] = "-z",
            ["jointId"] = joint,
            ["strengthCheckId"] = strength,
            ["CheckStrength.strengthCheckId"] = whole,
            ["savedViewId"] = savedView,
            ["motionId"] = motion,
            ["poses"] = $"|{joint}:50:1",
            ["datumId"] = datum,
            ["sketchId"] = sketch,
            ["sheetId"] = sheet,
            ["componentId"] = component,
            ["processId"] = process,
            ["connectorId"] = "j",
            ["wirePathId"] = wirePath,
            ["bodyIds"] = $"{parent}",
            ["viewId"] = view,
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
            ["heldFeatureId"] = parent,
            ["heldElement"] = "-x",
            ["dx"] = 0.0,
            ["dy"] = 0.0,
            ["dz"] = -1.0,
            ["forceLow"] = 1.0,
            ["forceHigh"] = 1.0,
        });
    }

    // ADR-0264 item 1 (phase K20, TASK-0580): a plate with a screw, for the queries of the screws.
    private static async Task<Scene> NewScrewScene()
    {
        var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var plate = await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 10 }, "bodyId");
        var holed = await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 5.5 }, "bodyId");
        var screw = await Applied(session, new AddScrewCommand
        {
            BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = "M5", Length = 8,
            Head = ScrewRecord.SocketHead,
        }, "screwId");

        return new Scene(session, backend, new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["screwId"] = screw,
            ["diameter"] = 4.0,
            ["length"] = 10.0,
        });
    }

    // The state that a query must not change: the version, the count of the log and of the events, the time of the last
    // change, and each record of the Document by reference (a Replace gives a new reference) and by value as JSON (a sketch and
    // a sheet hold lists, which a cast can change in place).
    private sealed record State(long Version, int Log, int Events, DateTime UpdatedAt, IReadOnlyList<object> Records, IReadOnlyList<string> Values);

    private static async Task<State> Read(Scene scene)
    {
        var state = await scene.Session.Read((document, events) => new State(
            document.Version,
            document.Log.Count,
            events.Count,
            document.UpdatedAt,
            [.. document.Bodies, .. document.Sketches, .. document.Images, .. document.Datums, .. document.References, .. document.Sheets, .. document.Joints, .. document.Screws],
            []));
        return state with { Values = [.. state.Records.Select(record => JsonSerializer.Serialize(record, record.GetType()))] };
    }

    // The hash of the bits of each mesh, sketch point and datum frame of the determinism probe (ADR-0074).
    private static Task<string> Geometry(Scene scene)
        => scene.Session.ReadGeometry((document, backend) => CrossPlatformProbe.State(SectionView.Live(document), backend).Hash);

    // The queries of the screws run on their own scene. The facets of a hole make each other check much slower.
    private static bool IsOfScrews(IQueryHandler handler) => handler is GetScrewsQueryHandler or CheckScrewsQueryHandler or CheckToolAccessQueryHandler;

    [NativeManifoldFact]
    public async Task No_Query_Of_The_Catalog_Changes_The_Document_The_Events_Or_The_Geometry()
        => await NoneChanges(await NewScene(), [.. HandlerCatalog.QueryHandlers().Where(handler => !IsOfScrews(handler) && handler is not (GetCageQueryHandler or GetUnfreedZonesQueryHandler))]);

    [NativeManifoldFact]
    public async Task No_Query_Of_The_Screws_Changes_The_Document_The_Events_Or_The_Geometry()
        => await NoneChanges(await NewScrewScene(), [.. HandlerCatalog.QueryHandlers().Where(IsOfScrews)]);

    // The checks refuse a free body (ADR-0879), so the queries of its cage and of its exact zones have their own scene.
    [NativeManifoldFact]
    public async Task The_Query_Of_A_Cage_Changes_No_Document_No_Event_And_No_Geometry()
    {
        var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var free = await Applied(session, new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 5 }, "bodyId");
        await Applied(session, new FreeBaseCommand { FeatureId = free, CellsX = 1, CellsY = 1, CellsZ = 1 }, "featureId");
        await NoneChanges(new Scene(session, backend, new Dictionary<string, object?>(StringComparer.Ordinal) { ["featureId"] = free, ["bodyId"] = free }), [new GetCageQueryHandler(), new GetUnfreedZonesQueryHandler()]);
    }

    // Each query runs one time. The records are compared after each query, and the geometry one time at the end, because a read
    // of each mesh after each query took most of the time.
    private static async Task NoneChanges(Scene scene, IReadOnlyList<IQueryHandler> handlers)
    {
        using var backend = scene.Backend;
        var before = await Read(scene);
        var geometry = await Geometry(scene);
        var refused = new List<string>();

        foreach (var handler in handlers)
        {
            // A new query with a new required parameter fails here until its scene gives a value, so each query of the catalog runs.
            var required = handler.Parameters.Where(p => p.Value.Required).Select(p => p.Key).ToList();
            var missing = required.Where(name => !scene.Values.ContainsKey(name)).ToList();
            Assert.True(missing.Count == 0, $"{handler.QueryName}: the scene gives no value for {string.Join(", ", missing)}.");

            var result = await scene.Session.Query<object>(handler.Create(new QueryInput(required.ToDictionary(name => name, name => scene.Values.GetValueOrDefault($"{handler.QueryName}.{name}") ?? scene.Values[name]), Guid.NewGuid())));
            if (result.Error is not null)
                refused.Add($"{handler.QueryName}: {result.Error.Code}");

            var after = await Read(scene);
            Assert.True(
                (before.Version, before.Log, before.Events, before.UpdatedAt) == (after.Version, after.Log, after.Events, after.UpdatedAt),
                $"{handler.QueryName} changed the version, the log, the events or the time of the last change.");
            Assert.True(before.Records.SequenceEqual(after.Records, ReferenceEqualityComparer.Instance), $"{handler.QueryName} added, removed or replaced a record.");
            Assert.True(before.Values.SequenceEqual(after.Values), $"{handler.QueryName} changed the value of a record.");
        }

        // Each query must succeed with its required parameters, so a refusal at the first check does not make this test pass.
        // The optional parameters do not run (see the comment of the class).
        Assert.True(refused.Count == 0, "Each query of the catalog must succeed on the scene:\n  " + string.Join("\n  ", refused));
        Assert.True(geometry == await Geometry(scene), "A query changed the geometry of a body, a sketch point or a datum.");
    }
}
