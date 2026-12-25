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

// ADR-0188 (phase P16, TASK-0463): the accept after a preview. The accept compares the result of the commands at the version of
// its apply with the result that the person saw: at the version of that preview no fork runs (Q4 A); a different result applies
// nothing and keeps the proposal open with the new preview and the note W-API-PROPOSAL-RESULT-CHANGED; an equal result applies
// the commands as one group in one serial section, one step of undo; a commit between the comparison and the apply makes the
// accept compare again; a result that stops applies nothing. The checks of one preview share one bound of work (Q6 A).
// ADR-0188 names this file in its enforced-by field.
public sealed class ProposalAcceptTests
{
    // A host on the managed backend whose factory of forks counts its backends, and an optional action before each backend.
    private sealed class Served : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private int _forks;

        private Served(DesignHost host, WebApplication app, HttpClient http)
        {
            Host = host;
            _app = app;
            Http = http;
        }

        public DesignHost Host { get; private set; } = null!;

        public HttpClient Http { get; }

        public int Forks => Volatile.Read(ref _forks);

        // The action runs in the worker of the queue, before the factory gives a backend.
        public Action? BeforeFork { get; set; }

        public static async Task<Served> Start()
        {
            Served? served = null;
            var host = new DesignHost(new InProcessMeshBackend(), forks: () =>
            {
                Interlocked.Increment(ref served!._forks);
                served.BeforeFork?.Invoke();
                return new InProcessMeshBackend();
            });
            var folder = new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-accept-" + Guid.NewGuid().ToString("N")));
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(folder);
            builder.AddDesignSurface(host);
            var app = builder.Build();
            app.MapDesignSurface();
            await app.StartAsync();
            served = new Served(host, app, new HttpClient { BaseAddress = new Uri(app.Urls.First()) }) { Host = host };
            return served;
        }

        public async ValueTask DisposeAsync()
        {
            Http.Dispose();
            await _app.DisposeAsync();
            Host.Dispose();
        }
    }

    private static string Box(Guid commandId, double size = 10)
        => $"{{\"name\":\"CreateBox\",\"schemaVersion\":1,\"commandId\":\"{commandId}\",\"parameters\":{{\"sizeX\":{size},\"sizeY\":10,\"sizeZ\":10}}}}";

    private static string Rename(Guid bodyId, string name)
        => $"{{\"name\":\"RenameBody\",\"schemaVersion\":1,\"commandId\":\"{Guid.NewGuid()}\",\"parameters\":{{\"bodyId\":\"{bodyId}\",\"name\":{JsonSerializer.Serialize(name)}}}}}";

    private static async Task<Guid> Post(Served served, string summary, params string[] envelopes)
    {
        var json = $"{{\"summary\":{JsonSerializer.Serialize(summary)},\"commands\":[{string.Join(",", envelopes)}]}}";
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await served.Http.PostAsync("/proposals", content);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"The post gave {response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<ProposalPreview> Preview(Served served, Guid id)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        return await served.Host.Proposals.Preview(id, limit.Token) ?? throw new InvalidOperationException("No preview.");
    }

    private static async Task<Proposal> Accept(Served served, Guid id, long? seen)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        return await served.Host.Proposals.Accept(id, seen, limit.Token) ?? throw new InvalidOperationException("The proposal is not open.");
    }

    private static Task<Guid> Made(Served served, double size = 10)
        => Task.Run(async () => BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = size, SizeY = 10, SizeZ = 10 })));

    private static Task<string[]> Names(Served served)
        => served.Host.Session.Read((document, _) => document.Bodies.Select(body => body.Name ?? "-").Order(StringComparer.Ordinal).ToArray());

    private static Task<string[]> Log(Served served)
        => served.Host.Session.Read((document, _) => document.Log.Select(entry => entry.Command.Name).ToArray());

    // Item 5 (Q4 A) and item 3: an accept at the version of the preview that the person saw runs no fork, applies the commands
    // as one group, one entry each, and one Undo reverses the whole proposal. The kept preview stays the preview that applied.
    [Fact]
    public async Task An_Accept_At_The_Version_Of_The_Preview_Runs_No_Fork_And_Is_One_Step_Of_Undo()
    {
        await using var served = await Served.Start();
        var box = await Made(served);
        var made = Guid.NewGuid();
        var id = await Post(served, "A box and two names", Box(made), Rename(made, "New"), Rename(box, "Old"));
        var seen = await Preview(served, id);
        var forks = served.Forks;

        var accepted = await Accept(served, id, seen.DocumentVersion);

        Assert.Equal(ProposalStates.Accepted, accepted.State);
        Assert.Null(accepted.Held);
        Assert.Equal(forks, served.Forks);
        Assert.Equal([2L, 3L, 4L], accepted.Results.Select(result => result.DocumentVersion));
        Assert.All(await served.Host.Session.Read((document, _) => document.Log.Skip(1).Select(entry => entry.Command.GroupId).ToArray()), group => Assert.Equal(id, group));
        Assert.Equal(["New", "Old"], await Names(served));
        Assert.Same(seen, served.Host.Proposals.Kept(id)!.Preview);

        Assert.Equal(CommandStatus.Applied, (await served.Host.Session.Apply(new UndoCommand())).Status);
        Assert.Equal(["-"], await Names(served));
        Assert.Equal(CommandStatus.Applied, (await served.Host.Session.Apply(new RedoCommand())).Status);
        Assert.Equal(["New", "Old"], await Names(served));
    }

    // Item 6: a commit after the preview that changes the result applies nothing. The proposal is open again with the new
    // preview, the answer of GET /proposals/{id} gives the note in held, and the next accept of the new preview applies.
    [Fact]
    public async Task A_Commit_That_Changes_The_Result_Applies_Nothing_And_Shows_The_New_Preview()
    {
        await using var served = await Served.Start();
        var box = await Made(served);
        var id = await Post(served, "Rename the box", Rename(box, "Shelf"));
        var seen = await Preview(served, id);
        await BookcaseCase.Applied(served.Host.Session, new RenameBodyCommand { BodyId = box, NewName = "Plate" });

        var held = await Accept(served, id, seen.DocumentVersion);

        Assert.Equal(ProposalStates.Open, held.State);
        Assert.Equal(DiagnosticCodes.ApiProposalResultChanged, held.Held?.Code);
        Assert.Empty(held.Results);
        Assert.Equal(["CreateBox", "RenameBody"], await Log(served));
        var kept = served.Host.Proposals.Kept(id)!;
        Assert.Equal(seen.DocumentVersion + 1, kept.Preview.DocumentVersion);
        Assert.Equal("Plate", Assert.Single(kept.Preview.Bodies!.Changed).Before.Name);
        Assert.Equal(DiagnosticCodes.ApiProposalResultChanged, kept.Held);
        Assert.True(kept.Current);

        using (var response = await served.Http.GetAsync($"/proposals/{id}"))
        {
            var proposal = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("open", proposal.GetProperty("state").GetString());
            Assert.Equal(DiagnosticCodes.ApiProposalResultChanged, proposal.GetProperty("held").GetProperty("code").GetString());
        }

        var accepted = await Accept(served, id, kept.Preview.DocumentVersion);
        Assert.Equal(ProposalStates.Accepted, accepted.State);
        Assert.Null(accepted.Held);
        Assert.Equal(["Shelf"], await Names(served));
    }

    // Item 6 (Q4 A): a commit that does not change the result runs one new fork, and the accept applies. The fork of the version 2
    // waits until the accept is applying, so the accept reads the preview of the version 1, which the person saw, as the kept
    // preview (finding T197 of the codebase review of 2026-11-25, R-0078). A fork that ends before the accept reads it makes the
    // kept preview the preview of the version 2, and the accept then holds the proposal open, by ADR-0188 "Bad" (Q3 A).
    [Fact]
    public async Task A_Commit_That_Does_Not_Change_The_Result_Runs_One_Fork_And_Applies()
    {
        await using var served = await Served.Start();
        var box = await Made(served);
        var id = await Post(served, "Rename the box", Rename(box, "Shelf"));
        var seen = await Preview(served, id);
        var forks = served.Forks;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var once = 0;
        served.BeforeFork = () =>
        {
            if (Interlocked.Exchange(ref once, 1) == 0)
                release.Task.Wait(TimeSpan.FromSeconds(60));
        };
        await BookcaseCase.Applied(served.Host.Session, new NoOpCommand { Echo = "elsewhere" });

        var accept = Accept(served, id, seen.DocumentVersion);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (served.Host.Proposals.Find(id)?.State != ProposalStates.Applying && clock.Elapsed < TimeSpan.FromSeconds(60))
            await Task.Delay(10);
        release.SetResult();
        var accepted = await accept;

        Assert.Equal(ProposalStates.Accepted, accepted.State);
        Assert.Equal(seen.DocumentVersion + 2, Assert.Single(accepted.Results).DocumentVersion);
        Assert.Equal(forks + 1, served.Forks);
        Assert.Equal(["Shelf"], await Names(served));
    }

    // Item 6: with no preview that the person saw, the accept applies nothing and shows the preview; the overload with no
    // version compares with the last preview of the queue.
    [Fact]
    public async Task With_No_Preview_That_The_Person_Saw_The_Accept_Applies_Nothing()
    {
        await using var served = await Served.Start();
        var box = await Made(served);
        var id = await Post(served, "Rename the box", Rename(box, "Shelf"));
        await Preview(served, id);

        var held = await Accept(served, id, seen: null);
        Assert.Equal((ProposalStates.Open, DiagnosticCodes.ApiProposalResultChanged), (held.State, held.Held?.Code));
        Assert.Equal(["-"], await Names(served));

        var stale = await Accept(served, id, seen: 99);
        Assert.Equal(ProposalStates.Open, stale.State);

        Assert.Equal(ProposalStates.Accepted, (await served.Host.Proposals.Accept(id))!.State);
        Assert.Equal(["Shelf"], await Names(served));
    }

    // TASK-0473 (finding E245 of the codebase review of 2026-11-25): a write of the file that fails at the second command of an
    // accept breaks the journal, so the session refuses the Undo of the group too. The first command stays in the Document and
    // in the file, and the proposal says so with E-API-PROPOSAL-NOT-REVERSED. Until TASK-0473 the proposal gave the code of the
    // failed write and said that nothing applied. The preview runs on a fork with no file, so it does not fail.
    [Fact]
    public async Task An_Undo_Of_The_Group_That_Does_Not_Apply_Gives_Its_Own_Code()
    {
        await using var served = await Served.Start();
        var stream = new FailingOnText("Fails here");
        served.Host.Session.Attach(Design.Core.Persistence.DocumentJournal.ForTest(
            Path.Combine(Path.GetTempPath(), $"3de-accept-{Guid.NewGuid():N}.3de"), Document.Millimetre, stream));
        var box = await Made(served);
        var id = await Post(served, "Two names", Rename(box, "Shelf"), Rename(box, "Fails here"));
        var seen = await Preview(served, id);
        Assert.Null(seen.FailedIndex);

        var failed = await Accept(served, id, seen.DocumentVersion);

        Assert.Equal((ProposalStates.Failed, 1, DiagnosticCodes.ApiProposalNotReversed), (failed.State, failed.FailedIndex, failed.FailedCode));
        Assert.Equal(["Shelf"], await Names(served));
        Assert.Equal(["CreateBox", "RenameBody"], await Log(served));
        Assert.Equal(1, stream.Failures);
    }

    // A stream whose write of a line that holds the text fails, as a full disk does.
    private sealed class FailingOnText(string text) : MemoryStream
    {
        public int Failures { get; private set; }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            Check(buffer);
            base.Write(buffer.ToArray(), 0, buffer.Length);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            Check(buffer.AsSpan(offset, count));
            base.Write(buffer, offset, count);
        }

        private void Check(ReadOnlySpan<byte> buffer)
        {
            if (!Encoding.UTF8.GetString(buffer).Contains(text, StringComparison.Ordinal))
                return;
            Failures++;
            throw new IOException("The disk is full.");
        }
    }

    // Item 7: a result that stops at a command applies nothing; the proposal is failed with the index and the code of the
    // preview, and the log does not change.
    [Fact]
    public async Task A_Result_That_Stops_Applies_Nothing()
    {
        await using var served = await Served.Start();
        await Made(served);
        var id = await Post(served, "A bad box", Box(Guid.NewGuid()), Box(Guid.NewGuid(), -1));
        var seen = await Preview(served, id);
        Assert.Equal(1, seen.FailedIndex);

        var failed = await Accept(served, id, seen.DocumentVersion);

        Assert.Equal((ProposalStates.Failed, 1, DiagnosticCodes.GeomInvalidParam), (failed.State, failed.FailedIndex, failed.FailedCode));
        Assert.Empty(failed.Results);
        Assert.Equal(["CreateBox"], await Log(served));
    }

    // Item 5: a commit that comes after the fork of the comparison and before the apply makes the group stale, so the accept
    // compares again at the new version. Here the fork of the version 2 waits until the accept waits for it; then another client
    // renames the box (version 3) and the fork ends. The result of the version 2 equals the result that the person saw, but the
    // apply at the version 2 is stale, and the result of the version 3 differs, so nothing applies. An apply that ignored the
    // version would rename the box to "Shelf".
    [Fact]
    public async Task A_Commit_Between_The_Comparison_And_The_Apply_Makes_The_Accept_Compare_Again()
    {
        await using var served = await Served.Start();
        var box = await Made(served);
        var id = await Post(served, "Rename the box", Rename(box, "Shelf"));
        var seen = await Preview(served, id);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var once = 0;
        served.BeforeFork = () =>
        {
            if (Interlocked.Exchange(ref once, 1) != 0)
                return;
            release.Task.Wait(TimeSpan.FromSeconds(60));
            BookcaseCase.Applied(served.Host.Session, new RenameBodyCommand { BodyId = box, NewName = "Plate" }).GetAwaiter().GetResult();
        };
        await BookcaseCase.Applied(served.Host.Session, new NoOpCommand { Echo = "version 2" });

        var accept = Accept(served, id, seen.DocumentVersion);
        // The accept reads the version 2 and waits for its fork, which waits for the release. TASK-0473 (finding T198 of the codebase
        // review of 2026-11-25): the test releases the fork only when the accept waits for a preview. Before the release the
        // Document has the version 2 only, so that wait is at the version 2, and the accept reaches the stale apply in each run.
        // Until TASK-0473 a sleep of 300 ms gave the accept the time, and a slow runner read the version 3 and tested no stale apply.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (served.Host.Proposals.WaitersOf(id) == 0 && !accept.IsCompleted && clock.Elapsed < TimeSpan.FromSeconds(60))
            await Task.Delay(10);
        Assert.Equal(1, served.Host.Proposals.WaitersOf(id));
        Assert.Equal(seen.DocumentVersion + 1, await served.Host.Session.Read((document, _) => document.Version));
        release.SetResult();
        var held = await accept;

        Assert.Equal((ProposalStates.Open, DiagnosticCodes.ApiProposalResultChanged), (held.State, held.Held?.Code));
        Assert.Equal(["Plate"], await Names(served));
        Assert.Equal(["CreateBox", "NoOp", "RenameBody"], await Log(served));
        Assert.Equal(seen.DocumentVersion + 2, served.Host.Proposals.Kept(id)!.Preview.DocumentVersion);
    }

    // Item 4: a proposal with an Undo stops at it in its preview, so its accept applies nothing.
    [Fact]
    public async Task A_Proposal_With_An_Undo_Stops_At_It_And_Applies_Nothing()
    {
        await using var served = await Served.Start();
        await Made(served);
        var id = await Post(served, "A box and an undo", Box(Guid.NewGuid()), "{\"name\":\"Undo\",\"schemaVersion\":1,\"parameters\":{}}");
        var seen = await Preview(served, id);

        var failed = await Accept(served, id, seen.DocumentVersion);

        Assert.Equal((ProposalStates.Failed, 1, DiagnosticCodes.CommandGroupMove), (failed.State, failed.FailedIndex, failed.FailedCode));
        Assert.Equal(["CreateBox"], await Log(served));
    }

    // Item 6: two previews of the same result at two versions compare equal: the version, the sequence, the time and a message
    // do not count. A record, an output or a code that changes makes them differ.
    [Fact]
    public void Two_Previews_Compare_By_Their_Content()
    {
        var body = Guid.NewGuid();
        CommandResult Result(long version, long seq, long time, string name, string message) => new(
            body, "RenameBody", CommandStatus.Applied, seq, version,
            new Outputs(new Dictionary<string, object?> { ["bodyId"] = body, ["name"] = name }),
            [new Diagnostic(Severity.Warning, "W-TEST", message)], null, time);
        ProposalPreview Of(long version, string name, string message = "a", string after = "Shelf") => new(
            Guid.Empty, PreviewStates.Ready, version, [Result(version + 1, version * 7, version * 3, name, message)], null, null,
            new BodyDifferences([], [], [new BodyChange(new BodyRecord(new BodyHandle(body), "Box"), new BodyRecord(new BodyHandle(body), "Box") { Name = after })]),
            [], [new MeasureChange(body, null, new BodyMeasure(null, new ErrorDetail("E-TEST", message)))],
            [new PairChange(body, Guid.Empty, null, new PairState(PairStates.Limit, null, new ErrorDetail(DiagnosticCodes.CheckWorkLimit, message)))], null);

        Assert.True(PreviewContent.Same(Of(3, "n"), Of(9, "n", "another message")));
        Assert.False(PreviewContent.Same(Of(3, "n"), Of(3, "m")));
        Assert.False(PreviewContent.Same(Of(3, "n"), Of(3, "n", after: "Plate")));
        Assert.False(PreviewContent.Same(Of(3, "n"), Of(3, "n") with { FailedIndex = 0 }));
        Assert.False(PreviewContent.Same(Of(3, "n"), Of(3, "n") with { Checks = [] }));
        Assert.False(PreviewContent.Same(Of(3, "n"), Of(3, "n") with { Sketches = [new SketchChange(body, null, new SketchState(SketchStates.Solved, 0, 0))] }));
        // ADR-0246 item 6: a dependant that is new, or another one, changes the result.
        var joint = new Design.Core.Features.DependantEntry(Design.Core.Features.Dependants.Joint, body, "fixed", body);
        Assert.False(PreviewContent.Same(Of(3, "n") with { Dependants = [] }, Of(3, "n") with { Dependants = [joint] }));
        Assert.False(PreviewContent.Same(Of(3, "n") with { Dependants = [joint] }, Of(3, "n") with { Dependants = [joint with { Kind = Design.Core.Features.Dependants.Group }] }));
        Assert.True(PreviewContent.Same(Of(3, "n") with { Dependants = [joint] }, Of(3, "n") with { Dependants = [joint with { }] }));
        // ADR-0247 items 2 and 3 (phase R45, TASK-0560): another body at the other end of a joint, or another box, changes the result.
        Assert.False(PreviewContent.Same(Of(3, "n") with { Dependants = [joint] }, Of(3, "n") with { Dependants = [joint with { OtherBodyId = body, OtherName = "Bas" }] }));
        var measure = new MeasureChange(body, null, new BodyMeasure(null, null) { Box = new Aabb(0, 0, 0, 1, 1, 1) });
        Assert.False(PreviewContent.Same(Of(3, "n") with { Measures = [measure] }, Of(3, "n") with { Measures = [measure with { After = measure.After with { Box = new Aabb(0, 0, 0, 1, 1, 2) } }] }));
        // ADR-0249 item 4 (phase K31, TASK-0564): a change of limits that is new, or other limits, changes the result.
        var limits = new LimitChange(body, "slider", body, null, new Design.Contracts.Joints.JointLimits(new(1, 0, 0), new(1, 0, 10)));
        Assert.False(PreviewContent.Same(Of(3, "n") with { Limits = [] }, Of(3, "n") with { Limits = [limits] }));
        Assert.False(PreviewContent.Same(Of(3, "n") with { Limits = [limits] }, Of(3, "n") with { Limits = [limits with { After = new(new(1, 0, 0), new(1, 0, 11)) }] }));
        Assert.True(PreviewContent.Same(Of(3, "n") with { Limits = [limits] }, Of(3, "n") with { Limits = [limits with { }] }));
    }

    // Item 6: the comparison names each member of the records of a preview. A new member fails this test, so the comparison
    // changes with it. "Not compared" is the list of ADR-0188 item 6: the version, the sequence, the time, and each message.
    [Fact]
    public void The_Comparison_Of_Two_Previews_Names_Each_Member()
    {
        var named = new Dictionary<Type, string[]>
        {
            [typeof(ProposalPreview)] = ["ProposalId", "State", "DocumentVersion", "Results", "FailedIndex", "FailedCode", "Bodies", "Sketches", "Measures", "Checks", "Error", "Dependants", "Limits"],
            [typeof(Design.Core.Features.DependantEntry)] = ["Kind", "Id", "Name", "BodyId", "SheetId", "OtherBodyId", "OtherName"],
            // ADR-0249 item 4 (phase K31, TASK-0564).
            [typeof(LimitChange)] = ["JointId", "Kind", "ChildBodyId", "Before", "After"],
            [typeof(Design.Contracts.Joints.JointLimits)] = ["Lower", "Upper"],
            // None is the static value (1, 0, 0) and no member of a value.
            [typeof(Design.Contracts.Joints.JointValue)] = ["Cos", "Sin", "Distance", "U", "V", "None"],
            [typeof(CommandResult)] = ["CommandId", "CommandName", "Status", "AppliedAtSeq", "DocumentVersion", "Outputs", "Diagnostics", "Error", "DurationMs"],
            [typeof(Diagnostic)] = ["Severity", "Code", "Message", "Path", "Data"],
            [typeof(ErrorDetail)] = ["Code", "Message", "Cause", "Retriable"],
            [typeof(BodyDifferences)] = ["Added", "Removed", "Changed"],
            [typeof(BodyChange)] = ["Before", "After"],
            [typeof(SketchChange)] = ["SketchId", "Before", "After"],
            [typeof(SketchState)] = ["State", "Freedom", "Residual"],
            [typeof(MeasureChange)] = ["BodyId", "Before", "After"],
            [typeof(BodyMeasure)] = ["Mass", "Error", "Box"],
            [typeof(MassProperties)] = ["Volume", "Centre", "Facets"],
            [typeof(DatumPoint)] = ["X", "Y", "Z"],
            [typeof(PairChange)] = ["BodyIdA", "BodyIdB", "Before", "After"],
            [typeof(PairState)] = ["State", "Check", "Error"],
            [typeof(PairCheck)] = ["BodyIdA", "BodyIdB", "Class", "Volume", "Box", "Gap", "PointA", "PointB", "Intended", "Fault", "MeshOnly", "Basis"],
            [typeof(Aabb)] = ["MinX", "MinY", "MinZ", "MaxX", "MaxY", "MaxZ"],
        };
        foreach (var (type, names) in named)
            Assert.True(
                names.Order().SequenceEqual(type.GetProperties().Select(property => property.Name).Order()),
                $"{type.Name} has the members {string.Join(", ", type.GetProperties().Select(property => property.Name))}; PreviewContent names {string.Join(", ", names)} (ADR-0188 item 6).");

        // The records that PreviewContent compares with the equality of the record hold no list, so that equality compares content.
        foreach (var type in new[] { typeof(SketchChange), typeof(SketchState), typeof(MassProperties), typeof(PairCheck), typeof(Aabb), typeof(DatumPoint), typeof(LimitChange), typeof(Design.Contracts.Joints.JointLimits), typeof(Design.Contracts.Joints.JointValue) })
            foreach (var property in type.GetProperties())
                Assert.False(
                    property.PropertyType != typeof(string) && typeof(System.Collections.IEnumerable).IsAssignableFrom(property.PropertyType),
                    $"{type.Name}.{property.Name} is a {property.PropertyType.Name}: the equality of the record compares it by reference (ADR-0188 item 6).");
    }

    // Item 8 (Q6 A): the check gives the work that it counted and refuses a pair above the limit that it got; the checks of one
    // preview share one bound, and the first pair above the work that the bound leaves, and each pair after it, has the state
    // limit. The answer of the query gives no work to a client. ADR-0206 item 3 (phase K24, TASK-0493): the work of a pair is a
    // count of the tests of its gap, so it depends on the place of the two bodies; the test reads the work of each pair of the
    // shelf on the session after the same commands.
    [NativeManifoldFact]
    public async Task The_Checks_Of_One_Preview_Share_One_Bound_Of_Work()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(Design.Core.Hosting.DesignHosting.CreateDefault(backend));
        try
        {
            var bodies = await BookcaseCase.Build(session);
            var pair = $"{bodies["Bas"]},{bodies["Haut"]}";
            var checkedPair = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = pair });
            var work = checkedPair.Result!.Work;
            Assert.True(work > 0);
            Assert.Null(typeof(InterferenceInfo).GetProperty("Work"));
            Assert.Null((await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = pair, WorkLimit = work })).Error);
            Assert.Equal(DiagnosticCodes.CheckWorkLimit, (await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = pair, WorkLimit = work - 1 })).Error?.Code);

            var source = await session.Read((document, _) => ForkSource.Of(document));
            var box = Guid.NewGuid();
            Command[] shelf =
            [
                new CreateBoxCommand { CommandId = box, SizeX = 1164, SizeY = 394, SizeZ = 18 },
                new TranslateCommand { BodyId = box, Dx = 300, Dy = -3, Dz = 1000 },
            ];
            Func<IGeometryBackend> backends = () => new ManifoldGeometryBackend();

            var whole = await DocumentFork.Run(source, shelf, backends, null, default, 0, PreviewWork.Most);
            Assert.DoesNotContain(whole.Checks, change => change.After?.State == PairStates.Limit);

            // The work of each pair of the new shelf, A before B in the order of the identifiers, as the plan of the preview checks
            // it (PreviewPlan.Of). A bound of the sum checks each pair; a bound of one less stops at the last pair.
            foreach (var command in shelf)
                Assert.Equal(CommandStatus.Applied, (await session.Apply(command)).Status);
            var ids = await session.Read((document, _) => document.Bodies.Select(body => body.Handle.Id).ToList());
            var added = Assert.Single(ids, id => !bodies.Values.Contains(id));
            var total = 0L;
            foreach (var other in ids.Where(id => id != added))
            {
                (Guid a, Guid b) = added.CompareTo(other) < 0 ? (added, other) : (other, added);
                total += (await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = $"{a},{b}" })).Result!.Work;
            }

            Assert.DoesNotContain((await DocumentFork.Run(source, shelf, backends, null, default, 0, total)).Checks, change => change.After?.State == PairStates.Limit);
            var bounded = await DocumentFork.Run(source, shelf, backends, null, default, 0, total - 1);
            var limited = Assert.Single(bounded.Checks, change => change.After?.State == PairStates.Limit);
            Assert.Equal(DiagnosticCodes.CheckWorkLimit, limited.After!.Error?.Code);
            var none = await DocumentFork.Run(source, shelf, backends, null, default, 0, 0);
            Assert.Equal(19, none.Checks.Count(change => change.After?.State == PairStates.Limit));
        }
        finally
        {
            session.Close();
        }
    }
}
