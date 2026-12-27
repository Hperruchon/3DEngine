using System.Collections;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Preview;
using Design.Core.Proposing;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Assembly;
using Design.Tests.Geometry; // NativeManifoldFact
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Design.Tests.Http;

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

        private Served(DesignHost host, WebApplication app, DocumentFolder folder, HttpClient http)
        {
            Host = host;
            _app = app;
            _folder = folder;
            Http = http;
        }

        public DesignHost Host { get; }

        public HttpClient Http { get; }

        // A host on the given backend, the managed backend by default, with the given forks.
        public static async Task<Served> Start(Func<IGeometryBackend>? forks, Func<IGeometryBackend>? backend = null)
        {
            var host = new DesignHost((backend ?? Managed)(), forks: forks);
            var folder = new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-preview-" + Guid.NewGuid().ToString("N")));
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(folder);
            builder.AddDesignSurface(host);
            var app = builder.Build();
            app.MapDesignSurface();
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

    private static Task<State> Read(DesignHost host)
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

    private static async Task<string?> Code(HttpResponseMessage response)
        => JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("error").GetProperty("code").GetString();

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
