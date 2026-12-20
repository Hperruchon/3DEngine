using System.Collections;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Preview;
using Engine.Core.Proposing;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Assembly;
using Engine.Tests.Geometry; // NativeManifoldFact
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Engine.Tests.Http;

// ADR-0185 (phase P15a, TASK-0456): the preview of a proposal. The host copies the log of the Document under the serial lock,
// replays the copy in a second session with its own backend off the lock, and applies the commands of the proposal there
// (Q2 A of the third codebase review of 2026-11-21). It computes the preview when the proposal arrives and again at each new
// version (Q3 A), and compares the bodies by content (Q5 A). ADR-0185 names this file in its enforced-by field.
public sealed class ProposalPreviewTests
{
    // A new managed backend, and a new native backend. The bookcase needs Translate, which only the native backend has.
    private static Func<IGeometryBackend> Managed => () => new InProcessMeshBackend();

    private static Func<IGeometryBackend> Native => () => new ManifoldGeometryBackend();

    private sealed class Served : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private readonly DocumentFolder _folder;

        private Served(EngineHost host, WebApplication app, DocumentFolder folder, HttpClient http)
        {
            Host = host;
            _app = app;
            _folder = folder;
            Http = http;
        }

        public EngineHost Host { get; }

        public HttpClient Http { get; }

        // A host on the given backend, the managed backend by default, with the given forks.
        public static async Task<Served> Start(Func<IGeometryBackend>? forks, Func<IGeometryBackend>? backend = null)
        {
            var host = new EngineHost((backend ?? Managed)(), forks: forks);
            var folder = new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-preview-" + Guid.NewGuid().ToString("N")));
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(folder);
            builder.AddEngineSurface(host);
            var app = builder.Build();
            app.MapEngineSurface();
            await app.StartAsync();
            return new Served(host, app, folder, new HttpClient { BaseAddress = new Uri(app.Urls.First()) });
        }

        public async ValueTask DisposeAsync()
        {
            Http.Dispose();
            await _app.DisposeAsync();
            Host.Dispose();
            _ = _folder;
        }
    }

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static string Translate(Guid commandId, Guid bodyId, double dx, double dy, double dz)
        => $"{{\"name\":\"Translate\",\"schemaVersion\":1,\"commandId\":\"{commandId}\",\"parameters\":{{\"bodyId\":\"{bodyId}\",\"dx\":{Number(dx)},\"dy\":{Number(dy)},\"dz\":{Number(dz)}}}}}";

    private static string Rename(Guid commandId, Guid bodyId, string name)
        => $"{{\"name\":\"RenameBody\",\"schemaVersion\":1,\"commandId\":\"{commandId}\",\"parameters\":{{\"bodyId\":\"{bodyId}\",\"name\":{JsonSerializer.Serialize(name)}}}}}";

    private static string Box(Guid commandId)
        => $"{{\"name\":\"CreateBox\",\"schemaVersion\":1,\"commandId\":\"{commandId}\",\"parameters\":{{\"sizeX\":10,\"sizeY\":10,\"sizeZ\":10}}}}";

    private static async Task<Guid> Post(Served served, string summary, params string[] envelopes)
    {
        var json = $"{{\"summary\":{JsonSerializer.Serialize(summary)},\"commands\":[{string.Join(",", envelopes)}]}}";
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await served.Http.PostAsync("/proposals", content);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"The post gave {response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.GetProperty("id").GetGuid();
    }

    // The limit only ends a test that would wait for ever, for example when no fork computes the preview; a pass does not wait
    // for it. TASK-0513: the message gives the limit from the same value.
    private static readonly TimeSpan PreviewWait = TimeSpan.FromSeconds(60);

    private static async Task<ProposalPreview> Preview(Served served, Guid id)
    {
        using var limit = new CancellationTokenSource(PreviewWait);
        ProposalPreview? preview;
        try
        {
            preview = await served.Host.Proposals.Preview(id, limit.Token);
        }
        catch (OperationCanceledException) when (limit.IsCancellationRequested)
        {
            Assert.Fail($"No preview of the proposal {id} came in {PreviewWait.TotalSeconds} s.");
            throw;
        }

        Assert.NotNull(preview);
        return preview;
    }

    // The state of the first Document: its version, the entries of its log, its bodies and the count of its events.
    private sealed record State(long Version, LogEntry[] Log, BodyRecord[] Bodies, int Events);

    private static Task<State> Read(EngineHost host)
        => host.Session.Read((document, events) => new State(document.Version, [.. document.Log], [.. document.Bodies.OrderBy(body => body.Handle.Id)], events.Count));

    private static void Unchanged(State before, State after)
    {
        Assert.Equal(before.Version, after.Version);
        Assert.Equal(before.Log.Length, after.Log.Length);
        for (var i = 0; i < before.Log.Length; i++)
            Assert.Same(before.Log[i], after.Log[i]);
        Assert.Equal(before.Bodies, after.Bodies);
        Assert.Equal(before.Events, after.Events);
    }

    // Items 2 and 4: a proposal of three commands on the bookcase of K10a gives the outcome of each command and the bodies that
    // it adds, removes and changes. The first Document keeps its version, its log, its bodies and its events.
    [NativeManifoldFact]
    public async Task Three_Commands_On_The_Bookcase_Give_Three_Outcomes_And_The_Body_Differences_And_Change_Nothing()
    {
        await using var served = await Served.Start(Native, Native);
        var bodies = await BookcaseCase.Build(served.Host.Session);
        var before = await Read(served.Host);
        Assert.Equal(BookcaseCase.CommandCount, before.Version);

        var module = bodies["Module 1 - volume indicatif"];
        var bas = bodies["Bas"];
        var lifted = Guid.NewGuid();
        var id = await Post(
            served,
            "Lift module 1 and rename Bas",
            Translate(lifted, module, 0, 0, 10),
            Rename(Guid.NewGuid(), lifted, "Module 1 - lifted"),
            Rename(Guid.NewGuid(), bas, "Bas 2"));

        var preview = await Preview(served, id);

        Assert.Equal(id, preview.ProposalId);
        Assert.Equal(PreviewStates.Ready, preview.State);
        Assert.Null(preview.Error);
        Assert.Equal(before.Version, preview.DocumentVersion);
        Assert.Equal(["Translate", "RenameBody", "RenameBody"], preview.Results.Select(result => result.CommandName));
        Assert.All(preview.Results, result => Assert.Equal(CommandStatus.Applied, result.Status));
        Assert.Null(preview.FailedIndex);
        Assert.Null(preview.FailedCode);

        var differences = preview.Bodies!;
        var added = Assert.Single(differences.Added);
        Assert.Equal(lifted, added.Handle.Id);
        Assert.Equal("Module 1 - lifted", added.Name);
        Assert.Equal(module, Assert.Single(differences.Removed).Handle.Id);
        var changed = Assert.Single(differences.Changed);
        Assert.Equal(bas, changed.Before.Handle.Id);
        Assert.Equal(bas, changed.After.Handle.Id);
        Assert.Equal("Bas", changed.Before.Name);
        Assert.Equal("Bas 2", changed.After.Name);

        Unchanged(before, await Read(served.Host));
        var proposal = served.Host.Proposals.Find(id)!;
        Assert.Equal(ProposalStates.Open, proposal.State);
        Assert.Empty(proposal.Results);

        // P15b item 9: the measures of the added module and of the renamed shelf. The rename keeps the solid of Bas, so its
        // measures before are its measures after. No sketch changes (item 8).
        Assert.Empty(preview.Sketches!);
        Assert.Equal(new[] { lifted, bas }.Order(), preview.Measures!.Select(measure => measure.BodyId));
        var liftedMeasure = preview.Measures!.Single(measure => measure.BodyId == lifted);
        Assert.Null(liftedMeasure.Before);
        Assert.Null(liftedMeasure.After.Error);
        Assert.Equal(800.0 * 400 * 1000, liftedMeasure.After.Mass!.Volume);
        Assert.Equal(new DatumPoint(-1300, 0, 510), liftedMeasure.After.Mass.Centre);
        var basMeasure = preview.Measures!.Single(measure => measure.BodyId == bas);
        Assert.Equal(1164.0 * 394 * 18, basMeasure.After.Mass!.Volume);
        Assert.Equal(basMeasure.After, basMeasure.Before);

        // P15b item 10: module 1 touched the modules 7, 8, 9 and 12, and the Translate removes it. The lifted module overlaps
        // module 7 by 10 mm and touches the modules 8, 9 and 12. Bas keeps its solid, so it is in no pair.
        string[] neighbours = ["Module 7 - volume indicatif", "Module 8 - volume indicatif", "Module 9 - volume indicatif", "Module 12 - volume indicatif"];
        Assert.Equal(8, preview.Checks!.Count);
        Assert.All(preview.Checks, check => Assert.True(check.BodyIdA.CompareTo(check.BodyIdB) < 0));
        Assert.DoesNotContain(preview.Checks, check => check.BodyIdA == bas || check.BodyIdB == bas);
        foreach (var name in neighbours)
        {
            var old = Pair(preview, module, bodies[name]);
            Assert.Equal(PairStates.Touching, old.Before!.State);
            Assert.Null(old.After);
            var now = Pair(preview, lifted, bodies[name]);
            Assert.Null(now.Before);
            Assert.Equal(name == neighbours[0] ? PairStates.Overlapping : PairStates.Touching, now.After!.State);
        }

        var overlap = Pair(preview, lifted, bodies[neighbours[0]]).After!.Check!;
        Assert.Equal(800.0 * 400 * 10, overlap.Volume);
        Assert.True(overlap.Fault);
    }

    // The pair of the two bodies in the checks of the preview, in either order.
    private static PairChange Pair(ProposalPreview preview, Guid x, Guid y)
        => Assert.Single(preview.Checks!, check => (check.BodyIdA == x && check.BodyIdB == y) || (check.BodyIdA == y && check.BodyIdB == x));

    private static string Envelope(string name, string parameters)
        => $"{{\"name\":\"{name}\",\"schemaVersion\":1,\"commandId\":\"{Guid.NewGuid()}\",\"parameters\":{parameters}}}";

    private static Guid Out(CommandResult result, string name)
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"{result.CommandName} gave no output {name}.");

    // A rectangle of 10 by 6 mm on the plane XY with a corner at (0, 0): the sketch, its four points and its four lines.
    private static async Task<(Guid Sketch, Guid[] Points, Guid[] Lines)> Rectangle(DocumentSession session)
    {
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 6), (0, 6)];
        var sketch = Out(await BookcaseCase.Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = Out(await BookcaseCase.Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        var lines = new Guid[points.Length];
        for (var i = 0; i < lines.Length; i++)
            lines[i] = Out(await BookcaseCase.Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] }), "lineId");
        return (sketch, points, lines);
    }

    // P15b items 9 and 10: a new distance of an extrude changes its body in place. The preview gives the measures of the body
    // before and after the command, to the double, and the one pair whose class changes: the extrude now overlaps the box above
    // it. The far box stays apart, so its pair is not a difference, and the sketch of the extrude does not change.
    [NativeManifoldFact]
    public async Task A_Changed_Body_Gives_Its_Measures_Before_And_After_And_The_Pair_Whose_Class_Changes()
    {
        await using var served = await Served.Start(Native, Native);
        var session = served.Host.Session;
        var (sketch, _, _) = await Rectangle(session);
        var extrude = Out(await BookcaseCase.Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 5 }), "bodyId");
        var above = BookcaseCase.Output(await BookcaseCase.Applied(session, new TranslateCommand
        {
            BodyId = BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 })),
            Dx = 5, Dy = 3, Dz = 12,
        }));
        await BookcaseCase.Applied(session, new TranslateCommand
        {
            BodyId = BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 })),
            Dx = 100, Dy = 0, Dz = 0,
        });
        var before = await Read(served.Host);

        var id = await Post(served, "Make the extrude 8 mm high", Envelope("SetExtrudeDistance", $"{{\"extrudeId\":\"{extrude}\",\"distance\":8}}"));
        var preview = await Preview(served, id);

        Assert.Equal(PreviewStates.Ready, preview.State);
        Assert.Equal(extrude, Assert.Single(preview.Bodies!.Changed).After.Handle.Id);
        Assert.Empty(preview.Sketches!);

        var measure = Assert.Single(preview.Measures!);
        Assert.Equal(extrude, measure.BodyId);
        Assert.Equal(new MassProperties(300, new DatumPoint(5, 3, 2.5), false), measure.Before!.Mass);
        Assert.Equal(new MassProperties(480, new DatumPoint(5, 3, 4), false), measure.After.Mass);
        // ADR-0247 item 3 (phase R45, TASK-0560): the box of the body before and after, through the JSON of the surface.
        Assert.Equal((new Aabb(0, 0, 0, 10, 6, 5), new Aabb(0, 0, 0, 10, 6, 8)), (measure.Before.Box, measure.After.Box));

        var pair = Assert.Single(preview.Checks!);
        Assert.Equal(new[] { extrude, above }.Order(), new[] { pair.BodyIdA, pair.BodyIdB });
        Assert.Equal(PairStates.Apart, pair.Before!.State);
        Assert.Equal(2, pair.Before.Check!.Gap);
        Assert.Equal(PairStates.Overlapping, pair.After!.State);
        Assert.Equal(60, pair.After.Check!.Volume);
        Unchanged(before, await Read(served.Host));
    }

    // P15b item 10 (Q4 A): a pair above the bound of work of the preview (ADR-0188 item 8) has the state limit, with
    // E-CHECK-WORK-LIMIT and no answer of a check. A body that the proposal adds counts as apart before it, so the pair is a
    // difference. TASK-0513: the fork gets a bound of 1,000 tests, so the work of the test does not depend on PreviewWork.Most;
    // two spheres 10 mm apart already need about 1,100 tests, so the place of the second sphere does not change the state.
    // Since K24 (ADR-0206 item 3) the check counts its tests as they run, and two spheres in the same place used the whole
    // bound of 150,000 tests before the state limit: more than 60 s on a Linux runner of the pipeline (run 47293363263).
    [NativeManifoldFact]
    public async Task A_Pair_Above_The_Bound_Of_Work_Has_The_State_Limit()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(Engine.Core.Hosting.EngineHosting.CreateDefault(backend));
        Guid first;
        ForkSource source;
        try
        {
            first = BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateSphereCommand { Radius = 10 }));
            source = await session.Read((document, _) => ForkSource.Of(document));
        }
        finally
        {
            session.Close();
        }

        var second = new CreateSphereCommand { Radius = 10 };
        var made = second.CommandId;
        var preview = await DocumentFork.Run(source, [second], Native, null, default, 0, 1_000);

        Assert.Null(preview.FailedIndex);
        var pair = Assert.Single(preview.Checks!);
        Assert.Equal(new[] { first, made }.Order(), new[] { pair.BodyIdA, pair.BodyIdB });
        Assert.Null(pair.Before);
        Assert.Equal(PairStates.Limit, pair.After!.State);
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, pair.After.Error?.Code);
        Assert.Null(pair.After.Check);
        var measure = Assert.Single(preview.Measures!);
        Assert.Equal(made, measure.BodyId);
        Assert.True(measure.After.Mass!.Volume > 0);
    }

    // Finding E267 of the codebase review of 2026-12-06 (TASK-0552), the probe of reviewer A: a mesh of 40,000 triangles and a box A
    // in the Document, and a proposal that adds a box X at the place of A. The piece limit refuses the pair (mesh, X) before any
    // test (ADR-0206 item 4), so it spends no work of the preview: the pair (A, X) is checked and overlaps. Before TASK-0552 it had
    // the state limit with "reached the bound", and no check.
    [NativeManifoldFact]
    public async Task A_Pair_That_The_Piece_Limit_Refuses_Spends_No_Work_Of_The_Preview()
    {
        var assets = new Engine.Core.Assets.AssetBytes();
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(Engine.Core.Hosting.EngineHosting.CreateDefault(backend, assets: assets));
        Guid mesh, box;
        ForkSource source;
        try
        {
            var layers = new byte[84 + (50 * 40_000)];
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(layers.AsSpan(80), 40_000);
            for (var k = 0; k < 40_000; k++)
            {
                float[] triangle = [0, 0, k, 10, 0, k, 0, 10, k];
                for (var i = 0; i < 9; i++)
                    System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(layers.AsSpan(84 + (50 * k) + 12 + (i * 4)), triangle[i]);
            }

            mesh = BookcaseCase.Output(await BookcaseCase.Applied(session, new ImportStlCommand { Asset = assets.Add(layers) }));
            box = BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
            source = await session.Read((document, _) => ForkSource.Of(document));
        }
        finally
        {
            session.Close();
        }

        var added = new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 };
        var preview = await DocumentFork.Run(source, [added], Native, assets, default, 0, PreviewWork.Most);

        Assert.Null(preview.FailedIndex);
        bool Of(PairChange pair, Guid other) => new[] { pair.BodyIdA, pair.BodyIdB }.Order().SequenceEqual(new[] { other, added.CommandId }.Order());
        var refused = Assert.Single(preview.Checks!, pair => Of(pair, mesh));
        Assert.Equal((PairStates.Limit, DiagnosticCodes.CheckWorkLimit), (refused.After!.State, refused.After.Error?.Code));
        Assert.Contains("pieces", refused.After.Error!.Message, StringComparison.Ordinal);
        var checkedPair = Assert.Single(preview.Checks!, pair => Of(pair, box));
        Assert.Equal((PairStates.Overlapping, PairClass.Overlapping), (checkedPair.After!.State, checkedPair.After.Check!.Class));
    }

    // P15b item 8: the state of the solver of each sketch that the proposal changes, before and after its commands. A second
    // distance on the same line conflicts, so the sketch goes from under to over, with the residual of the conflict. Four fixed
    // points at their places give no free degree, so the sketch goes from under to solved.
    [Fact]
    public async Task A_Sketch_That_The_Proposal_Changes_Gives_Its_State_Before_And_After()
    {
        await using var served = await Served.Start(Managed);
        var (sketch, points, lines) = await Rectangle(served.Host.Session);
        await BookcaseCase.Applied(served.Host.Session, new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[0], Value = 10 });

        var conflict = await Post(served, "Make the first line 7 mm", Envelope("AddSketchConstraint", $"{{\"sketchId\":\"{sketch}\",\"kind\":\"distance\",\"first\":\"{lines[0]}\",\"value\":7}}"));
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 6), (0, 6)];
        var fix = await Post(
            served,
            "Fix the four corners",
            [.. points.Select((point, i) => Envelope("AddSketchConstraint", $"{{\"sketchId\":\"{sketch}\",\"kind\":\"fixed\",\"first\":\"{point}\",\"value\":{Number(corners[i].X)},\"secondValue\":{Number(corners[i].Y)}}}"))]);

        var over = Assert.Single((await Preview(served, conflict)).Sketches!);
        Assert.Equal(sketch, over.SketchId);
        Assert.Equal(SketchStates.Under, over.Before!.State);
        Assert.Equal(7, over.Before.Freedom);
        Assert.Equal(0, over.Before.Residual);
        Assert.Equal(SketchStates.Over, over.After.State);
        Assert.Equal(3, over.After.Residual);

        var solved = Assert.Single((await Preview(served, fix)).Sketches!);
        Assert.Equal(SketchStates.Under, solved.Before!.State);
        Assert.Equal(SketchStates.Solved, solved.After.State);
        Assert.Equal(0, solved.After.Freedom);
        Assert.Equal(0, solved.After.Residual);
    }

    // P15b items 8 to 10: a proposal that changes no record gives three empty differences, and the fork needs no base. A rename
    // changes the record of the body and keeps its solid: the measures before are the measures after, no pair is checked, and the
    // fork needs no base either. Each preview takes one backend of the factory.
    [Fact]
    public async Task A_Proposal_That_Changes_Nothing_Gives_Empty_Differences_And_No_Base()
    {
        var backends = 0;
        await using var served = await Served.Start(() =>
        {
            Interlocked.Increment(ref backends);
            return new InProcessMeshBackend();
        });
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));

        var nothing = await Preview(served, await Post(served, "Nothing", Envelope("NoOp", "{\"echo\":\"x\"}")));
        Assert.Equal(CommandStatus.Applied, Assert.Single(nothing.Results).Status);
        Assert.Empty(nothing.Bodies!.Added);
        Assert.Empty(nothing.Bodies.Removed);
        Assert.Empty(nothing.Bodies.Changed);
        Assert.Empty(nothing.Sketches!);
        Assert.Empty(nothing.Measures!);
        Assert.Empty(nothing.Checks!);
        Assert.Equal(1, Volatile.Read(ref backends));

        var renamed = await Preview(served, await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box")));
        var measure = Assert.Single(renamed.Measures!);
        Assert.Equal(box, measure.BodyId);
        Assert.Equal(1000, measure.After.Mass!.Volume);
        Assert.Equal(measure.After, measure.Before);
        Assert.Empty(renamed.Checks!);
        Assert.Equal(2, Volatile.Read(ref backends));
    }

    // P15b item 8 (Q5 A): the preview compares two sketch records by content, member by member, because the equality of the
    // record compares each list by reference (SketchContent). A new member of a sketch record or of one of its items fails this
    // test, so the comparison changes with it.
    [Fact]
    public void The_Comparison_Of_Two_Sketches_Reads_Each_Member_Of_A_Sketch_Record()
    {
        var read = new Dictionary<Type, string[]>
        {
            [typeof(SketchRecord)] = ["Id", "DatumId", "Name", "Points", "Lines", "Circles", "Arcs", "Constraints", "References"],
            [typeof(SketchPoint)] = ["Id", "X", "Y"],
            [typeof(SketchLine)] = ["Id", "Start", "End"],
            [typeof(SketchCircle)] = ["Id", "Center", "Radius"],
            [typeof(SketchArc)] = ["Id", "Center", "Start", "End"],
            [typeof(SketchConstraint)] = ["Id", "Kind", "Items", "Values"],
            [typeof(SketchReference)] = ["Id", "Target", "Points", "Line", "Fault"],
            [typeof(DatumReference)] = ["FeatureId", "Element", "ItemId"],
            [typeof(DatumFault)] = ["Code", "Message"],
        };
        foreach (var (type, names) in read)
            Assert.True(
                names.Order().SequenceEqual(type.GetProperties().Select(property => property.Name).Order()),
                $"{type.Name} has the members {string.Join(", ", type.GetProperties().Select(property => property.Name))}; SketchContent reads {string.Join(", ", names)} (ADR-0185 item 8).");
    }

    // Item 2 and ADR-0092 item 6: a refused command gives its code, and the commands after it do not run. ADR-0188 item 7
    // (TASK-0463): the accept of the same proposal gives the same index and code, and applies nothing, because the result that
    // the person saw stops; no command ran on the Document, so the proposal has no result.
    [NativeManifoldFact]
    public async Task A_Refused_Command_Gives_Its_Code_And_Stops_The_Rest_As_The_Accept_Does()
    {
        await using var served = await Served.Start(Native, Native);
        var bodies = await BookcaseCase.Build(served.Host.Session);
        var before = await Read(served.Host);

        var id = await Post(
            served,
            "Rename two shelves",
            Rename(Guid.NewGuid(), bodies["Bas"], "Bas 2"),
            Translate(Guid.NewGuid(), Guid.NewGuid(), 0, 0, 10),
            Rename(Guid.NewGuid(), bodies["Haut"], "Haut 2"));

        var preview = await Preview(served, id);

        Assert.Equal(PreviewStates.Ready, preview.State);
        Assert.Equal(2, preview.Results.Count);
        Assert.Equal(CommandStatus.Applied, preview.Results[0].Status);
        Assert.Equal(CommandStatus.Rejected, preview.Results[1].Status);
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, preview.Results[1].Error?.Code);
        Assert.Equal(1, preview.FailedIndex);
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, preview.FailedCode);
        Assert.Equal("Bas 2", Assert.Single(preview.Bodies!.Changed).After.Name);
        Assert.Empty(preview.Bodies.Added);
        Assert.Empty(preview.Bodies.Removed);
        Unchanged(before, await Read(served.Host));

        var accepted = await served.Host.Proposals.Accept(id);
        Assert.Equal(ProposalStates.Failed, accepted!.State);
        Assert.Equal(preview.FailedIndex, accepted.FailedIndex);
        Assert.Equal(preview.FailedCode, accepted.FailedCode);
        Assert.Empty(accepted.Results);
        Unchanged(before, await Read(served.Host));
    }

    // Finding E198 and ADR-0092 item 6: a command whose identifier the log holds does not apply again. The preview stops there
    // with E-API-PROPOSAL-COMMAND-KNOWN and no result for that command, as the accept does.
    [NativeManifoldFact]
    public async Task A_Known_Command_Identifier_Stops_The_Preview_As_It_Stops_The_Accept()
    {
        await using var served = await Served.Start(Native, Native);
        var bodies = await BookcaseCase.Build(served.Host.Session);
        var known = await served.Host.Session.Read((document, _) => document.Log[0].Command.CommandId);

        var id = await Post(served, "Rename Bas and make a known box", Rename(Guid.NewGuid(), bodies["Bas"], "Bas 2"), Box(known));
        var preview = await Preview(served, id);

        Assert.Equal(CommandStatus.Applied, Assert.Single(preview.Results).Status);
        Assert.Equal(1, preview.FailedIndex);
        Assert.Equal(DiagnosticCodes.ApiProposalCommandKnown, preview.FailedCode);

        var accepted = await served.Host.Proposals.Accept(id);
        Assert.Equal(preview.FailedIndex, accepted!.FailedIndex);
        Assert.Equal(preview.FailedCode, accepted.FailedCode);
    }

    // Item 3 (Q3 A): a new version of the Document computes the preview again on the new log. Here the person moves the shelf
    // that the proposal renames, so the new preview refuses the rename.
    [NativeManifoldFact]
    public async Task A_New_Version_Of_The_Document_Computes_The_Preview_Again()
    {
        await using var served = await Served.Start(Native, Native);
        var bodies = await BookcaseCase.Build(served.Host.Session);
        var bas = bodies["Bas"];
        var id = await Post(served, "Rename Bas", Rename(Guid.NewGuid(), bas, "Bas 2"));

        var first = await Preview(served, id);
        Assert.Equal(BookcaseCase.CommandCount, first.DocumentVersion);
        Assert.Null(first.FailedIndex);
        Assert.Equal("Bas 2", Assert.Single(first.Bodies!.Changed).After.Name);

        await BookcaseCase.Applied(served.Host.Session, new TranslateCommand { BodyId = bas, Dx = 0, Dy = 0, Dz = 5 });

        var second = await Preview(served, id);
        Assert.Equal(BookcaseCase.CommandCount + 1, second.DocumentVersion);
        Assert.Equal(0, second.FailedIndex);
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, second.FailedCode);
        Assert.Equal(CommandStatus.Rejected, Assert.Single(second.Results).Status);
        Assert.Empty(second.Bodies!.Changed);
        Assert.True(served.Host.Proposals.Find(id)!.Stale);
    }

    // Item 6: a fork sends no event. A subscriber of the host gets the events of the command of the person only, and the sink
    // of the first Document holds no event of a fork.
    [NativeManifoldFact]
    public async Task No_Event_Of_A_Fork_Reaches_A_Subscriber()
    {
        await using var served = await Served.Start(Native, Native);
        var bodies = await BookcaseCase.Build(served.Host.Session);
        var received = new List<EventRecord>();
        using var subscription = served.Host.Subscribe(record =>
        {
            lock (received)
                received.Add(record);
        });
        var before = await Read(served.Host);

        var lifted = Guid.NewGuid();
        var first = await Post(served, "Lift module 1", Translate(lifted, bodies["Module 1 - volume indicatif"], 0, 0, 10), Rename(Guid.NewGuid(), lifted, "Lifted"));
        var second = await Post(served, "Rename Haut", Rename(Guid.NewGuid(), bodies["Haut"], "Haut 2"));
        await Preview(served, first);
        await Preview(served, second);
        lock (received)
            Assert.Empty(received);
        Unchanged(before, await Read(served.Host));

        var person = new RenameBodyCommand { BodyId = bodies["Fond"], NewName = "Fond 2" };
        await BookcaseCase.Applied(served.Host.Session, person);
        Assert.Equal(before.Version + 1, (await Preview(served, first)).DocumentVersion);
        Assert.Equal(before.Version + 1, (await Preview(served, second)).DocumentVersion);

        lock (received)
        {
            Assert.NotEmpty(received);
            Assert.All(received, record => Assert.Equal(person.CommandId, record.CauseCommandId));
        }
    }

    // Item 2 (Q2 A): the host copies the log under the serial lock and makes the fork off it. While a fork waits for its
    // backend, a command of the person applies. The limit of 30 s only ends a test that would wait for ever; a pass does not wait.
    [Fact]
    public async Task The_Fork_Runs_Off_The_Serial_Lock()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var gate = new ManualResetEventSlim(false);
        await using var served = await Served.Start(() =>
        {
            started.TrySetResult();
            gate.Wait();
            return new InProcessMeshBackend();
        });
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var id = await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box"));
        var forked = await Task.WhenAny(started.Task, Task.Delay(TimeSpan.FromSeconds(60)));
        if (forked != started.Task)
            gate.Set();
        Assert.True(forked == started.Task, "The post of a proposal started no fork.");

        var apply = served.Host.Session.Apply(new RenameBodyCommand { BodyId = box, NewName = "Person" });
        var done = await Task.WhenAny(apply, Task.Delay(TimeSpan.FromSeconds(60)));
        gate.Set();
        Assert.True(done == apply, "A command of the person waited for a fork: the fork holds the serial lock.");
        Assert.Equal(CommandStatus.Applied, (await apply).Status);

        var preview = await Preview(served, id);
        Assert.Equal(2, preview.DocumentVersion);
        Assert.Equal("Box", Assert.Single(preview.Bodies!.Changed).After.Name);
    }

    // Item 5: one preview for each proposal of the queue, so at most 8 open and 32 kept. A closed proposal keeps its last
    // preview and gets no new one; a proposal that leaves the queue takes its preview with it.
    [Fact]
    public async Task The_Queue_Keeps_One_Preview_For_Each_Proposal_And_A_Closed_Proposal_Keeps_Its_Last_Preview()
    {
        await using var served = await Served.Start(Managed);
        var proposals = served.Host.Proposals;
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));

        // The witness stays open, so the new versions copy the log again while the first proposal is closed.
        var first = await Post(served, "Rename the box A", Rename(Guid.NewGuid(), box, "A"));
        var witness = await Post(served, "Rename the box W", Rename(Guid.NewGuid(), box, "W"));
        Assert.Equal(1, (await Preview(served, first)).DocumentVersion);
        Assert.Equal(ProposalStates.Accepted, (await proposals.Accept(first))!.State);
        await BookcaseCase.Applied(served.Host.Session, new RenameBodyCommand { BodyId = box, NewName = "B" });
        Assert.Equal(3, (await Preview(served, witness)).DocumentVersion);
        var kept = await Preview(served, first);
        Assert.Equal(1, kept.DocumentVersion);
        Assert.Null(kept.FailedIndex);
        Assert.NotNull(proposals.Reject(witness));

        var open = new List<Guid>();
        for (var i = 0; i < Proposals.MostOpen; i++)
            open.Add(await Post(served, $"Open {i}", Rename(Guid.NewGuid(), box, $"Open {i}")));
        foreach (var id in open)
            Assert.Equal(3, (await Preview(served, id)).DocumentVersion);
        Assert.Equal(Proposals.MostOpen + 2, proposals.KeptPreviews);

        for (var i = 0; i < Proposals.MostKept; i++)
        {
            Assert.NotNull(proposals.Reject(open[0]));
            open.RemoveAt(0);
            var id = await Post(served, $"Next {i}", Rename(Guid.NewGuid(), box, $"Next {i}"));
            open.Add(id);
            await Preview(served, id);
            Assert.True(proposals.KeptPreviews <= Proposals.MostOpen + Proposals.MostKept, $"{proposals.KeptPreviews} previews are kept.");
        }

        Assert.Null(proposals.Find(first));
        Assert.Null(await proposals.Preview(first));
        Assert.Equal(Proposals.MostOpen + Proposals.MostKept, proposals.KeptPreviews);
    }

    // Item 3: GET /proposals/{id}/preview gives the preview as JSON; an identifier that no proposal has gives HTTP 404 with
    // E-API-PROPOSAL-NOT-FOUND, and a host with no backend for a fork gives HTTP 501 with E-API-NOT-SUPPORTED.
    [Fact]
    public async Task The_Route_Gives_The_Preview_And_Its_Refusals()
    {
        await using var served = await Served.Start(Managed);
        var made = Guid.NewGuid();
        var id = await Post(served, "Make a box", Box(made));

        using (var response = await served.Http.GetAsync($"/proposals/{id}/preview"))
        {
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{response.StatusCode}: {text}");
            var body = JsonDocument.Parse(text).RootElement;
            Assert.Equal(id, body.GetProperty("proposalId").GetGuid());
            Assert.Equal("ready", body.GetProperty("state").GetString());
            Assert.Equal(0, body.GetProperty("documentVersion").GetInt64());
            Assert.Equal("Applied", body.GetProperty("results")[0].GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Null, body.GetProperty("failedIndex").ValueKind);
            Assert.Equal(JsonValueKind.Null, body.GetProperty("error").ValueKind);
            var bodies = body.GetProperty("bodies");
            Assert.Equal(made, bodies.GetProperty("added")[0].GetProperty("handle").GetProperty("id").GetGuid());
            Assert.Equal(0, bodies.GetProperty("removed").GetArrayLength());
            Assert.Equal(0, bodies.GetProperty("changed").GetArrayLength());
            // P15b (TASK-0459): the three other differences. The new box has its measures after the command only.
            Assert.Equal(0, body.GetProperty("sketches").GetArrayLength());
            var measure = body.GetProperty("measures")[0];
            Assert.Equal(made, measure.GetProperty("bodyId").GetGuid());
            Assert.Equal(JsonValueKind.Null, measure.GetProperty("before").ValueKind);
            Assert.Equal(1000, measure.GetProperty("after").GetProperty("mass").GetProperty("volume").GetDouble());
            Assert.Equal(0, body.GetProperty("checks").GetArrayLength());
        }

        foreach (var route in new[] { $"/proposals/{Guid.NewGuid()}/preview", "/proposals/not-a-guid/preview" })
        {
            using var missing = await served.Http.GetAsync(route);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Equal(DiagnosticCodes.ApiProposalNotFound, JsonDocument.Parse(await missing.Content.ReadAsStringAsync()).RootElement.GetProperty("error").GetProperty("code").GetString());
        }

        await using var plain = await Served.Start(forks: null);
        var other = await Post(plain, "Make a box", Box(Guid.NewGuid()));
        using var refused = await plain.Http.GetAsync($"/proposals/{other}/preview");
        Assert.Equal(HttpStatusCode.NotImplemented, refused.StatusCode);
        Assert.Equal(DiagnosticCodes.ApiNotSupported, JsonDocument.Parse(await refused.Content.ReadAsStringAsync()).RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    // Item 2: a fork that cannot replay the log, here on a backend of another name or with no backend, gives a failed preview
    // with E-API-PREVIEW-FAILED and the cause, and no outcome.
    [Fact]
    public async Task A_Fork_That_Cannot_Replay_The_Log_Gives_A_Failed_Preview()
    {
        Func<IGeometryBackend>[] forks = [() => new NullGeometryBackend(), () => throw new InvalidOperationException("No backend for this fork.")];
        string[] causes = [DiagnosticCodes.IoBackendMismatch, "No backend for this fork."];
        for (var i = 0; i < forks.Length; i++)
        {
            await using var served = await Served.Start(forks[i]);
            var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
            var id = await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box"));

            var preview = await Preview(served, id);

            Assert.Equal(PreviewStates.Failed, preview.State);
            Assert.Equal(DiagnosticCodes.ApiPreviewFailed, preview.Error?.Code);
            Assert.Contains(causes[i], preview.Error!.Message, StringComparison.Ordinal);
            Assert.Equal(1, preview.DocumentVersion);
            Assert.Empty(preview.Results);
            Assert.Null(preview.Bodies);
            Assert.Null(preview.Sketches);
            Assert.Null(preview.Measures);
            Assert.Null(preview.Checks);
        }
    }

    // Item 4 (Q5 A): the preview compares two body records with the equality of the record. That equality compares content only
    // while no member of a body record is a list, because a list compares by reference. A member with a list fails this test, so
    // the comparison of the preview changes with it.
    [Fact]
    public void A_Body_Record_Has_No_List_So_Its_Equality_Compares_Content()
    {
        foreach (var type in new[] { typeof(BodyRecord), typeof(BodyHandle), typeof(BodyFault) })
            foreach (var property in type.GetProperties())
                Assert.False(
                    property.PropertyType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(property.PropertyType),
                    $"{type.Name}.{property.Name} is a {property.PropertyType.Name}: the equality of the record compares it by reference, not by content (ADR-0185 item 4).");
    }

    // ADR-0187 items 1 and 2 (phase R25, TASK-0462): a host that draws sets KeepShapes, and the queue keeps the shape of each body
    // with a new solid of the last preview of an open proposal: the new box has a shape, and the renamed box keeps its solid and
    // has none. The shape is the tessellation of the box after the accept. A closed proposal keeps its preview and drops its
    // shapes. The native backend, because only it gives the triangles of a body (ITessellationOps).
    [NativeManifoldFact]
    public async Task With_KeepShapes_The_Queue_Keeps_The_Shape_Of_Each_New_Solid_Until_The_Proposal_Closes()
    {
        await using var served = await Served.Start(Native, Native);
        served.Host.Proposals.KeepShapes = true;
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var made = Guid.NewGuid();
        var id = await Post(served, "A box and a name", Box(made), Rename(Guid.NewGuid(), box, "Old"));
        await Preview(served, id);

        var kept = served.Host.Proposals.Kept(id) ?? throw new InvalidOperationException("No kept preview.");
        Assert.True(kept.Current);
        Assert.Equal(0, kept.ShapesLeftOut);
        var shape = Assert.Single(kept.Shapes);
        Assert.Equal(made, shape.BodyId);
        Assert.Equal(12, shape.Triangles.TriangleCount);
        Assert.Null(served.Host.Proposals.Kept(Guid.NewGuid()));

        Assert.Equal(ProposalStates.Accepted, (await served.Host.Proposals.Accept(id))!.State);
        var accepted = (await served.Host.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = made })).Result!;
        Assert.Equal(accepted.Positions, shape.Triangles.Positions);
        Assert.Equal(accepted.Indices, shape.Triangles.Indices);
        var closed = served.Host.Proposals.Kept(id) ?? throw new InvalidOperationException("The closed proposal has no preview.");
        Assert.Empty(closed.Shapes);
        Assert.Same(kept.Preview, closed.Preview);
    }

    // ADR-0187 item 1: with no KeepShapes, as engine-api-http, the fork reads no shape, and the answer of the route has no member
    // for the shapes in each case: a shape is presentation, for the window of the host only (ADR-0007).
    [NativeManifoldFact]
    public async Task With_No_KeepShapes_The_Fork_Reads_No_Shape_And_The_Route_Gives_None()
    {
        foreach (var keep in new[] { false, true })
        {
            await using var served = await Served.Start(Native, Native);
            served.Host.Proposals.KeepShapes = keep;
            var id = await Post(served, "Make a box", Box(Guid.NewGuid()));
            await Preview(served, id);
            Assert.Equal(keep ? 1 : 0, served.Host.Proposals.Kept(id)!.Shapes.Count);

            using var response = await served.Http.GetAsync($"/proposals/{id}/preview");
            var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal(
                ["proposalId", "state", "documentVersion", "results", "failedIndex", "failedCode", "bodies", "sketches", "measures", "checks", "error", "dependants", "limits"],
                body.EnumerateObject().Select(member => member.Name));
        }
    }

    // ADR-0187 item 2: the shapes of one preview stay under the bound of the triangles, in the order of the body identifiers; a
    // body whose shape passes the bound has no shape and counts in ShapesLeftOut. With no bound the fork reads no shape.
    [NativeManifoldFact]
    public async Task The_Shapes_Of_One_Preview_Stay_Under_The_Bound_Of_The_Triangles()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(Engine.Core.Hosting.EngineHosting.CreateDefault(backend));
        ForkSource source;
        try
        {
            source = await session.Read((document, _) => ForkSource.Of(document));
        }
        finally
        {
            session.Close();
        }

        Command[] commands = [new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 20 }];
        var all = await DocumentFork.Run(source, commands, Native, shapes: int.MaxValue);
        Assert.Equal(commands.Select(command => command.CommandId).Order(), all.Shapes!.Select(shape => shape.BodyId));
        Assert.Equal(0, all.ShapesLeftOut);

        var first = all.Shapes![0].Triangles.TriangleCount;
        var bounded = await DocumentFork.Run(source, commands, Native, shapes: first);
        Assert.Equal([all.Shapes[0].BodyId], bounded.Shapes!.Select(shape => shape.BodyId));
        Assert.Equal(1, bounded.ShapesLeftOut);

        var none = await DocumentFork.Run(source, commands, Native);
        Assert.Null(none.Shapes);
        Assert.Equal(0, none.ShapesLeftOut);
    }

    // ADR-0187 item 3: while a later version of the Document waits for its fork, the kept preview is not current, so the window
    // says "updating"; when the fork ends, the new preview is current.
    [NativeManifoldFact]
    public async Task A_Kept_Preview_Is_Not_Current_While_A_Later_Version_Waits_For_Its_Fork()
    {
        var forks = 0;
        using var gate = new ManualResetEventSlim(true);
        var blocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var served = await Served.Start(() =>
        {
            if (Interlocked.Increment(ref forks) > 1 && !gate.IsSet)
                blocked.TrySetResult();
            gate.Wait();
            return new ManifoldGeometryBackend();
        }, Native);
        served.Host.Proposals.KeepShapes = true;
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var id = await Post(served, "Make a box", Box(Guid.NewGuid()));
        await Preview(served, id);
        Assert.True(served.Host.Proposals.Kept(id)!.Current);

        gate.Reset();
        await BookcaseCase.Applied(served.Host.Session, new RenameBodyCommand { BodyId = box, NewName = "Later" });
        var waited = await Task.WhenAny(blocked.Task, Task.Delay(TimeSpan.FromSeconds(60)));
        var stale = served.Host.Proposals.Kept(id)!;
        gate.Set();
        Assert.True(waited == blocked.Task, "The new version started no fork.");
        Assert.False(stale.Current);
        Assert.Equal(1, stale.Preview.DocumentVersion);
        Assert.Single(stale.Shapes);

        await Preview(served, id);
        var fresh = served.Host.Proposals.Kept(id)!;
        Assert.True(fresh.Current);
        Assert.Equal(2, fresh.Preview.DocumentVersion);
        Assert.Single(fresh.Shapes);
    }

    // TASK-0461 (finding T192 of the codebase review of 2026-11-23): a factory of backends that counts the backends that it made,
    // the backends that live now and the most that lived at one time. Each backend of a fork is freed by the fork (item 2).
    private sealed class Counter
    {
        private int _made;
        private int _live;
        private int _most;

        public int Made => Volatile.Read(ref _made);

        public int Live => Volatile.Read(ref _live);

        public int Most => Volatile.Read(ref _most);

        public Func<IGeometryBackend> Of(Func<IGeometryBackend> make) => () =>
        {
            var backend = make();
            Interlocked.Increment(ref _made);
            var live = Interlocked.Increment(ref _live);
            int most;
            while ((most = Volatile.Read(ref _most)) < live && Interlocked.CompareExchange(ref _most, live, most) != most)
            {
            }

            return new Counted(backend, this);
        };

        private void Freed() => Interlocked.Decrement(ref _live);

        private sealed class Counted(IGeometryBackend inner, Counter counter) : IGeometryBackend, IDisposable
        {
            // A release goes to the backend inside.
            public void Release(BodyHandle handle) => inner.Release(handle);

            private int _freed;

            public BackendCapabilities Capabilities => inner.Capabilities;

            public BackendIdentity Identity => inner.Identity;

            public T? TryGet<T>() where T : class => inner.TryGet<T>();

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _freed, 1) != 0)
                    return;
                (inner as IDisposable)?.Dispose();
                counter.Freed();
            }
        }
    }

    // A factory that holds each fork until the test opens the gate, and says when the first fork asks for a backend.
    private sealed class Held : IDisposable
    {
        private readonly ManualResetEventSlim _gate = new(false);
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Func<IGeometryBackend> Of(Func<IGeometryBackend> make) => () =>
        {
            _started.TrySetResult();
            _gate.Wait();
            return make();
        };

        // The first fork asked for its backend. The limit of 30 s only ends a test that would wait for ever.
        public async Task Started()
        {
            var done = await Task.WhenAny(_started.Task, Task.Delay(TimeSpan.FromSeconds(60)));
            Assert.True(done == _started.Task, "No fork started in 30 s.");
        }

        public void Open() => _gate.Set();

        // A scope that opens the gate at its end. A test takes it after the start of its host, so the gate opens before the stop
        // of the host, which waits for the held fork, also when an assertion fails.
        public IDisposable Release() => new Opening(this);

        private sealed class Opening(Held held) : IDisposable
        {
            public void Dispose() => held.Open();
        }

        public void Dispose()
        {
            _gate.Set();
            _gate.Dispose();
        }
    }

    private static async Task<T> Within<T>(Task<T> task, string what)
    {
        var done = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(60)));
        Assert.True(done == task, $"{what} did not end in 30 s.");
        return await task;
    }

    private static async Task<string?> Code(HttpResponseMessage response)
        => JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("error").GetProperty("code").GetString();

    // TASK-0461 (finding E240 of the codebase review of 2026-11-23, item 5): a proposal with no preview that leaves the queue
    // while a caller waits for its preview gives null, as an identifier that no proposal has, and the route gives HTTP 404 with
    // E-API-PROPOSAL-NOT-FOUND. The fork of the proposal waits for its backend, so the proposal has no preview when it leaves
    // after 32 later closed proposals. Until TASK-0461 the wait was cancelled, and the route gave no error envelope.
    [Fact]
    public async Task A_Proposal_That_Leaves_The_Queue_While_A_Caller_Waits_Gives_Not_Found()
    {
        using var held = new Held();
        await using var served = await Served.Start(held.Of(() => new InProcessMeshBackend()));
        using var release = held.Release();
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var gone = await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box"));
        await held.Started();

        var waiting = served.Host.Proposals.Preview(gone);
        var route = served.Http.GetAsync($"/proposals/{gone}/preview");
        Assert.False(waiting.IsCompleted, "The caller did not wait for the fork.");
        Assert.NotNull(served.Host.Proposals.Reject(gone));
        for (var i = 0; i < Proposals.MostKept; i++)
            Assert.NotNull(served.Host.Proposals.Reject(await Post(served, $"Next {i}", Rename(Guid.NewGuid(), box, $"Next {i}"))));

        Assert.Null(served.Host.Proposals.Find(gone));
        Assert.Null(await Within(waiting, "The wait of the caller"));
        using var response = await Within(route, "The route");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(DiagnosticCodes.ApiProposalNotFound, await Code(response));
    }

    // TASK-0461 (findings E240 and T192, item 7): the stop of the host while a fork waits for its backend. The stop waits for the
    // fork, the fork stops at its first read of the token and frees its backend, a caller that waits gets a cancellation, and the
    // route gives HTTP 503 with E-API-HOST-STOPPED, also for a request after the stop. Until TASK-0461 the route gave no error
    // envelope, and no test disposed a host during a fork.
    [Fact]
    public async Task The_Stop_Of_The_Host_During_A_Fork_Frees_Its_Backend_And_The_Route_Gives_Host_Stopped()
    {
        var counter = new Counter();
        using var held = new Held();
        await using var served = await Served.Start(counter.Of(held.Of(() => new InProcessMeshBackend())));
        using var release = held.Release();
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var id = await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box"));
        await held.Started();

        var waiting = served.Host.Proposals.Preview(id);
        var route = served.Http.GetAsync($"/proposals/{id}/preview");
        var stop = Task.Run(served.Host.Dispose);
        // The gate opens only after the stop started, so the fork always meets the stop. The limit of 30 s only ends a test that
        // would wait for ever.
        var started = System.Diagnostics.Stopwatch.StartNew();
        while (!served.Host.Proposals.Stopped && started.Elapsed < TimeSpan.FromSeconds(60))
            await Task.Delay(10);
        Assert.True(served.Host.Proposals.Stopped, "The stop of the host did not start in 30 s.");
        held.Open();
        await Within(stop.ContinueWith(_ => true, TaskScheduler.Default), "The stop of the host");
        await stop;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Within(waiting, "The wait of the caller"));
        Assert.Equal(1, counter.Made);
        Assert.Equal(0, counter.Live);
        foreach (var request in new[] { route, served.Http.GetAsync($"/proposals/{id}/preview") })
        {
            using var response = await Within(request, "The route");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.Equal(DiagnosticCodes.ApiHostStopped, await Code(response));
        }
    }

    // TASK-0461 (finding T192, item 2): each backend of a fork is freed, after a preview with a base and after a fork that
    // cannot replay the log, and at most one backend of a fork lives at a time.
    [NativeManifoldFact]
    public async Task Each_Backend_Of_A_Fork_Is_Freed_And_At_Most_One_Lives_At_A_Time()
    {
        var counter = new Counter();
        await using (var served = await Served.Start(counter.Of(Native), Native))
        {
            var session = served.Host.Session;
            BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
            var far = BookcaseCase.Output(await BookcaseCase.Applied(session, new TranslateCommand { BodyId = BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 })), Dx = 100, Dy = 0, Dz = 0 }));
            var moved = await Preview(served, await Post(served, "Move the far box", Translate(Guid.NewGuid(), far, 50, 0, 0)));
            Assert.Equal(PreviewStates.Ready, moved.State);
            Assert.Equal(2, counter.Made);
            Assert.Equal(1, counter.Most);
            Assert.Equal(0, counter.Live);
        }

        var failing = new Counter();
        await using (var served = await Served.Start(failing.Of(() => new NullGeometryBackend())))
        {
            var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
            var preview = await Preview(served, await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box")));
            Assert.Equal(PreviewStates.Failed, preview.State);
            Assert.Equal(1, failing.Made);
            Assert.Equal(0, failing.Live);
        }
    }

    // TASK-0461 (finding T192, item 7): the request of a caller can stop its own wait, and the fork goes on: a later wait gets
    // the preview of that fork.
    [Fact]
    public async Task A_Cancelled_Wait_Leaves_The_Fork_And_A_Later_Wait_Gets_The_Preview()
    {
        using var held = new Held();
        await using var served = await Served.Start(held.Of(() => new InProcessMeshBackend()));
        using var release = held.Release();
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var id = await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box"));
        await held.Started();

        using (var cancel = new CancellationTokenSource())
        {
            var first = served.Host.Proposals.Preview(id, cancel.Token);
            cancel.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        }

        held.Open();
        var preview = await Preview(served, id);
        Assert.Equal(PreviewStates.Ready, preview.State);
        Assert.Equal(1, preview.DocumentVersion);
    }

    // TASK-0461 (finding T192, item 3): a burst of commits while a fork runs gives one copy of the log at the last version, so one
    // more fork, and not one fork for each version.
    [Fact]
    public async Task A_Burst_Of_Commits_During_A_Fork_Gives_One_More_Fork_At_The_Last_Version()
    {
        var counter = new Counter();
        using var held = new Held();
        await using var served = await Served.Start(counter.Of(held.Of(() => new InProcessMeshBackend())));
        using var release = held.Release();
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var id = await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box"));
        await held.Started();

        for (var i = 0; i < 10; i++)
            await BookcaseCase.Applied(served.Host.Session, new RenameBodyCommand { BodyId = box, NewName = $"Person {i}" });
        held.Open();

        var preview = await Preview(served, id);
        Assert.Equal(11, preview.DocumentVersion);
        Assert.Equal(2, counter.Made);
    }

    // TASK-0461 (run 45362050126 of the branch p0187-review-findings, ADR-0188 item 5): a caller that waits for the first
    // preview of a new proposal while its fork runs at the version of the call does not mark the queue behind, so the preview of
    // that fork is current as soon as the caller gets it. Until TASK-0461 the call compared the version with the last preview
    // only, which a new proposal does not have: the queue was behind, and Kept gave Current false until the worker read the log
    // again. A slow runner read Kept in that window (ProposalPreviewWindowTests on macOS). The limit of 30 s only ends a test that
    // would wait for ever.
    [Fact]
    public async Task A_Caller_That_Waits_For_A_Fork_At_Its_Version_Does_Not_Mark_The_Queue_Behind()
    {
        using var held = new Held();
        await using var served = await Served.Start(held.Of(() => new InProcessMeshBackend()));
        using var release = held.Release();
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var id = await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box"));
        await held.Started();

        var waiting = served.Host.Proposals.Preview(id);
        var started = System.Diagnostics.Stopwatch.StartNew();
        while (served.Host.Proposals.WaitersOf(id) == 0 && !waiting.IsCompleted && started.Elapsed < TimeSpan.FromSeconds(60))
            await Task.Delay(10);
        Assert.Equal(1, served.Host.Proposals.WaitersOf(id));
        Assert.False(served.Host.Proposals.Behind, "The fork at the version of the call runs, but the queue is behind.");

        held.Open();
        var preview = await Within(waiting, "The wait of the caller");
        Assert.Equal(1, preview!.DocumentVersion);
        Assert.True(served.Host.Proposals.Kept(id)!.Current, "The preview of the version of the call is not current.");
    }

    // TASK-0482 (run 46103697245 of the close of TASK-0480): a caller that waits for the preview of a new version after the worker
    // took the copy of the log at that version, and before the worker gave the copy to the proposal, does not mark the queue
    // behind, so the preview of that copy is current as soon as the caller gets it. Until TASK-0482 the call marked the queue
    // behind in that window, and Kept gave Current false until the worker read the log again (ProposalPreviewWindowTests on
    // Windows). The seam AfterCopy holds the worker in the window. The limit of 60 s only ends a test that would wait for ever.
    [Fact]
    public async Task A_Caller_That_Waits_While_The_Copy_Of_Its_Version_Is_Not_Yet_Given_Does_Not_Mark_The_Queue_Behind()
    {
        await using var served = await Served.Start(() => new InProcessMeshBackend());
        var box = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var id = await Post(served, "Rename the box", Rename(Guid.NewGuid(), box, "Box"));
        Assert.Equal(1, (await Preview(served, id)).DocumentVersion);

        var copied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var open = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        served.Host.Proposals.AfterCopy = async ct =>
        {
            copied.TrySetResult();
            await open.Task.WaitAsync(ct);
        };
        try
        {
            await BookcaseCase.Applied(served.Host.Session, new RenameBodyCommand { BodyId = box, NewName = "Person" });
            await copied.Task.WaitAsync(TimeSpan.FromSeconds(60));

            var waiting = served.Host.Proposals.Preview(id);
            var started = System.Diagnostics.Stopwatch.StartNew();
            while (served.Host.Proposals.WaitersOf(id) == 0 && !waiting.IsCompleted && started.Elapsed < TimeSpan.FromSeconds(60))
                await Task.Delay(10);
            Assert.Equal(1, served.Host.Proposals.WaitersOf(id));
            Assert.False(served.Host.Proposals.Behind, "The copy of the version of the call is in flight, but the queue is behind.");

            open.SetResult();
            var preview = await Within(waiting, "The wait of the caller");
            Assert.Equal(2, preview!.DocumentVersion);
            Assert.True(served.Host.Proposals.Kept(id)!.Current, "The preview of the version of the call is not current.");
        }
        finally
        {
            open.TrySetResult();
            served.Host.Proposals.AfterCopy = null;
        }
    }

    // TASK-0461 (finding T192, item 10): a body that gets a fault from the commands gives a measure with no mass and the refusal
    // in its error, and its pair with a box has the state refused and the refusal in its error. The second corner of the sketch
    // moves above the third, so two lines cross and the rebuild gives the extrude a fault.
    [NativeManifoldFact]
    public async Task A_Body_With_A_Fault_Gives_A_Measure_With_An_Error_And_A_Pair_With_The_State_Refused()
    {
        await using var served = await Served.Start(Native, Native);
        var session = served.Host.Session;
        var (sketch, points, _) = await Rectangle(session);
        var plate = BookcaseCase.Output(await BookcaseCase.Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 3 }));
        var far = BookcaseCase.Output(await BookcaseCase.Applied(session, new TranslateCommand { BodyId = BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 })), Dx = 100, Dy = 0, Dz = 0 }));

        var preview = await Preview(served, await Post(served, "Cross two lines", Envelope("MoveSketchPoint", $"{{\"sketchId\":\"{sketch}\",\"pointId\":\"{points[1]}\",\"x\":5,\"y\":12}}")));

        Assert.Equal(PreviewStates.Ready, preview.State);
        Assert.NotNull(Assert.Single(preview.Bodies!.Changed).After.Fault);
        var measure = Assert.Single(preview.Measures!);
        Assert.Equal(plate, measure.BodyId);
        Assert.NotNull(measure.Before?.Mass);
        Assert.Null(measure.After.Mass);
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, measure.After.Error?.Code);
        var pair = Pair(preview, plate, far);
        Assert.Equal(PairStates.Apart, pair.Before?.State);
        Assert.Equal(PairStates.Refused, pair.After?.State);
        Assert.Null(pair.After?.Check);
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, pair.After?.Error?.Code);
    }
}
