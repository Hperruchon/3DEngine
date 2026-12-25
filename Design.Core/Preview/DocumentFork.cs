using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Assets;
using Design.Core.Hosting;

namespace Design.Core.Preview;

// ADR-0185 item 2 (phase P15a, TASK-0456): the fork of a Document for the preview of a proposal. The owner allowed a second
// Document in one runtime (R-0055, ADR-0071), and chose its form on 2026-11-22 (Q2 A of the third codebase review of
// 2026-11-21): a copy of the log under the serial lock of the first session, then a replay of the copy in a new session with
// its own backend, off that lock.
//
// The fork is a DocumentSession with the in-memory sink of its kit and no broadcaster, so no event of a fork reaches a client
// (item 6). The first Document, its log, its version and its events do not change: the fork reads only its copy of the log.
public static class DocumentFork
{
    // Replays the copy of the log on a new backend of the factory, then applies the commands of the proposal in their order, as
    // an accept does (Proposals.Accept): the apply stops at the first command that the engine does not apply. P15b (TASK-0459,
    // items 8 to 10): the fork then reads the state of the solver, the measures and the checks after the commands, and, when a
    // value before them is necessary, replays the same copy again in a second session (the base) and reads it there. Each
    // session closes and each backend is freed before the next one starts, so at most one backend of a fork lives at a time.
    // The fork of an agent (AgentFork) is not such a fork: its replay holds the old backend until the new one is ready, so it holds
    // two backends for that time (ADR-0220 item 2, finding E270 of the codebase review of 2026-12-18 (b), TASK-0599).
    //
    // A copy that does not replay throws: BackendMismatchException when an entry records another backend (ADR-0015 item 6),
    // and ReplayDivergenceException when an entry does not apply again or gives another version. A factory that throws gives
    // its exception. A cancellation throws OperationCanceledException.
    //
    // ADR-0187 item 1 (phase R25, TASK-0462): shapes is the most triangles of the shapes after the commands, for a host that
    // draws, or 0 for no shape. The fork reads the triangles of each body with a new solid while its backend lives.
    public static Task<ForkResult> Run(
        ForkSource source,
        IReadOnlyList<Command> commands,
        Func<IGeometryBackend> backends,
        IAssetSource? assets = null,
        CancellationToken ct = default,
        int shapes = 0)
        => Run(source, commands, backends, assets, ct, shapes, PreviewWork.Most);

    // ADR-0188 item 8 (phase P16, TASK-0463): checkWork is the bound of the sum of the work of the checks of the preview. The
    // host gives PreviewWork.Most; a test gives a smaller bound, so a few small bodies pass it.
    internal static async Task<ForkResult> Run(
        ForkSource source,
        IReadOnlyList<Command> commands,
        Func<IGeometryBackend> backends,
        IAssetSource? assets,
        CancellationToken ct,
        int shapes,
        long checkWork)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(backends);

        var results = new List<CommandResult>(commands.Count);
        int? failedIndex = null;
        string? failedCode = null;
        BodyDifferences bodies;
        PreviewPlan plan;
        PreviewValues after;
        (IReadOnlyList<PreviewShape> Shapes, int LeftOut)? drawn = null;
        IReadOnlyList<Features.DependantEntry> dependants = [];
        IReadOnlyList<LimitChange> limits = [];
        // ADR-0188 item 8 (phase P16, TASK-0463): one bound of the work of the checks for the two sides of the preview.
        var work = new PreviewWork(checkWork);

        var backend = backends();
        try
        {
            var session = await Replay(source, backend, assets, ct).ConfigureAwait(false);
            try
            {
                var (bodiesBefore, sketchesBefore, jointsBefore) = await session.Read(Records, ct).ConfigureAwait(false);

                for (var i = 0; i < commands.Count; i++)
                {
                    var result = await session.Apply(commands[i], ct).ConfigureAwait(false);
                    if (result.Status == CommandStatus.Cancelled && ct.IsCancellationRequested)
                        throw new OperationCanceledException(ct);

                    // Finding E198, as Proposals.Accept: a command whose identifier the session knows gets the cached result
                    // of the bus, and nothing applies. Its result then gives an earlier version, so the preview stops there
                    // with no result for that command.
                    if (result.Status == CommandStatus.Applied && result.DocumentVersion != source.Version + results.Count + 1)
                    {
                        (failedIndex, failedCode) = (i, DiagnosticCodes.ApiProposalCommandKnown);
                        break;
                    }

                    results.Add(result);
                    if (result.Status != CommandStatus.Applied)
                    {
                        (failedIndex, failedCode) = (i, result.Error?.Code);
                        break;
                    }
                }

                var (bodiesAfter, sketchesAfter, jointsAfter) = await session.Read(Records, ct).ConfigureAwait(false);
                // ADR-0249 item 4 (phase K31, TASK-0564): the joints whose limits the commands change.
                limits = LimitChange.Of(jointsBefore, jointsAfter);
                bodies = BodyDifferences.Of(bodiesBefore, bodiesAfter);
                plan = PreviewPlan.Of(bodiesBefore, bodiesAfter, sketchesBefore, sketchesAfter);
                // ADR-0246 item 6 (phase P25, TASK-0559): the dependants of each body that a RemoveBody of the commands removed, after
                // the commands, so a joint that the same commands remove is not one.
                var gone = bodies.Removed.Select(body => body.Handle.Id).ToList();
                dependants = await session.Read((document, _) => Dependants(document, gone), ct).ConfigureAwait(false);
                after = await PreviewValues.Read(session, plan, after: true, work, ct).ConfigureAwait(false);
                if (shapes > 0)
                    drawn = await PreviewShape.Read(session, plan, bodiesAfter, shapes, ct).ConfigureAwait(false);
            }
            finally
            {
                CloseSession(session);
            }
        }
        finally
        {
            (backend as IDisposable)?.Dispose();
        }

        // Item 10: the base, the fork before the first command of the proposal. It equals the first Document at its version by
        // the replay rule (ADR-0012), so the first Document is not read again and its serial lock is not taken.
        PreviewValues? before = null;
        if (plan.NeedsBase)
        {
            var baseBackend = backends();
            try
            {
                var session = await Replay(source, baseBackend, assets, ct).ConfigureAwait(false);
                try
                {
                    before = await PreviewValues.Read(session, plan, after: false, work, ct).ConfigureAwait(false);
                }
                finally
                {
                    CloseSession(session);
                }
            }
            finally
            {
                (baseBackend as IDisposable)?.Dispose();
            }
        }

        var (sketches, measures, checks) = PreviewValues.Differences(plan, after, before);
        return new ForkResult(source.Version, results, failedIndex, failedCode, bodies, sketches, measures, checks, drawn?.Shapes, drawn?.LeftOut ?? 0)
        {
            Dependants = dependants,
            Limits = limits,
        };
    }

    // ADR-0246 item 6: the dependants of each removed body whose consumer is a RemoveBody, as an array.
    private static Features.DependantEntry[] Dependants(IDocumentView document, IReadOnlyList<Guid> removed)
    {
        var list = Features.FeatureList.Of(document);
        return [.. removed.Where(body => list.Consumer(body) is Commands.RemoveBodyCommand).SelectMany(body => Features.Dependants.Of(document, body))];
    }

    // The bodies, the sketches and the joints of the Document, as arrays: the function of a read must not keep a reference to
    // the Document.
    // ADR-0220 item 2 (phase P27, TASK-0529): the fork of an agent stays open. Open replays the copy of the log on the backend,
    // as Run does, and gives the session of the fork; the caller applies its commands and queries to it, and calls Close at the
    // end. The caller owns the backend and frees it after Close. A copy that does not replay throws, as in Run, and closes its
    // session.
    public static Task<DocumentSession> Open(ForkSource source, IGeometryBackend backend, IAssetSource? assets = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(backend);
        return Replay(source, backend, assets, ct);
    }

    // ADR-0220 item 2: the end of a session that Open gave.
    public static void Close(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        CloseSession(session);
    }

    private static (BodyRecord[] Bodies, Design.Contracts.Sketch.SketchRecord[] Sketches, Design.Contracts.Joints.JointRecord[] Joints) Records(IDocumentView document, IEventLog events)
        => ([.. document.Bodies], [.. document.Sketches], [.. document.Joints]);

    // The replay of the copy in a new session on the backend. It applies each entry one time, with no look-up in the
    // idempotency cache, as an open of a document file does (ADR-0015 item 8). Each result still goes into the cache, as in the
    // first session. A replay that throws closes its session.
    // ADR-0185 item 11, amended by TASK-0461 (finding E239 of the codebase review of 2026-11-23): until Close the new Document is a
    // fork of the source Document for the kept booleans of the projection, so the replay takes the kept result of each boolean
    // of the log, and the new results of the fork leave with it.
    private static async Task<DocumentSession> Replay(ForkSource source, IGeometryBackend backend, IAssetSource? assets, CancellationToken ct)
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, source.LengthUnit, source.Kind, assets));
        Features.KernelProjection.BeginFork(session.DocumentId, source.DocumentId);
        try
        {
            for (var index = 0; index < source.Log.Count; index++)
            {
                var entry = source.Log[index];
                if (entry.Backend.Name != backend.Identity.Name)
                    throw new BackendMismatchException(index, entry, backend.Identity);

                CommandResult replayed;
                try
                {
                    replayed = await session.ApplyEntry(entry.Command, ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    throw new ReplayDivergenceException(index, entry.Command, ex);
                }

                if (replayed.Status == CommandStatus.Cancelled && ct.IsCancellationRequested)
                    throw new OperationCanceledException(ct);
                if (replayed.Status != CommandStatus.Applied || replayed.DocumentVersion != index + 1)
                    throw new ReplayDivergenceException(index, entry.Command, replayed);
            }

            return session;
        }
        catch
        {
            CloseSession(session);
            throw;
        }
    }

    // The session of a fork closes, and the kept booleans of the fork leave (TASK-0461).
    private static void CloseSession(DocumentSession session)
    {
        try
        {
            session.Close();
        }
        finally
        {
            Features.KernelProjection.EndFork(session.DocumentId);
        }
    }
}

// Item 2 (Q2 A): the copy of the log of a Document at one version, with its unit and its kind. Of must run inside
// DocumentSession.Read, so the copy is one state of the log. A log entry does not change, so the copy holds the entries.
// TASK-0461 (finding E239): DocumentId is the identity of the source Document, whose kept booleans a fork reads.
public sealed record ForkSource(long Version, IReadOnlyList<LogEntry> Log, string LengthUnit, string Kind)
{
    public Guid DocumentId { get; init; }

    public static ForkSource Of(IDocumentView document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return new ForkSource(document.Version, [.. document.Log], document.LengthUnit, document.Kind) { DocumentId = document.DocumentId };
    }
}

// Item 2: the outcome of the commands of a proposal on a fork at the version DocumentVersion. Results holds the result of each
// command that ran; FailedIndex and FailedCode name the command that stopped the apply, as in a failed accept.
// Items 8 to 10 (P15b, TASK-0459): Sketches, Measures and Checks give the state of the solver, the measures and the checks.
// ADR-0187 item 1 (phase R25, TASK-0462): Shapes holds the shape of each body with a new solid, or null when the caller asked
// for no shape; ShapesLeftOut counts the bodies whose shape is above the bound of the triangles.
public sealed record ForkResult(
    long DocumentVersion,
    IReadOnlyList<CommandResult> Results,
    int? FailedIndex,
    string? FailedCode,
    BodyDifferences Bodies,
    IReadOnlyList<SketchChange> Sketches,
    IReadOnlyList<MeasureChange> Measures,
    IReadOnlyList<PairChange> Checks,
    IReadOnlyList<PreviewShape>? Shapes = null,
    int ShapesLeftOut = 0)
{
    // ADR-0246 item 6 (phase P25, TASK-0559): the dependants of each body that a RemoveBody of the commands removed.
    public IReadOnlyList<Features.DependantEntry> Dependants { get; init; } = [];

    // ADR-0249 item 4 (phase K31, TASK-0564): each joint whose limits the commands change.
    public IReadOnlyList<LimitChange> Limits { get; init; } = [];
}

// Item 4 (Q5 A): the bodies that the commands add, remove and change, each list in the order of the body identifiers. A body
// changes when its record after the commands is not equal to its record before them. A body record has no list, so the
// equality of the record compares its content (ProposalPreviewTests holds that).
public sealed record BodyDifferences(
    IReadOnlyList<BodyRecord> Added,
    IReadOnlyList<BodyRecord> Removed,
    IReadOnlyList<BodyChange> Changed)
{
    public static BodyDifferences Of(IReadOnlyCollection<BodyRecord> before, IReadOnlyCollection<BodyRecord> after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        var was = before.ToDictionary(body => body.Handle.Id);
        var now = after.ToDictionary(body => body.Handle.Id);
        return new BodyDifferences(
            [.. after.Where(body => !was.ContainsKey(body.Handle.Id)).OrderBy(body => body.Handle.Id)],
            [.. before.Where(body => !now.ContainsKey(body.Handle.Id)).OrderBy(body => body.Handle.Id)],
            [.. after
                .Where(body => was.TryGetValue(body.Handle.Id, out var old) && !old.Equals(body))
                .OrderBy(body => body.Handle.Id)
                .Select(body => new BodyChange(was[body.Handle.Id], body))]);
    }
}

// Item 4: one changed body, its record before the commands and after them. The handle is the same.
public sealed record BodyChange(BodyRecord Before, BodyRecord After);
