using System.Reflection;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Hosting;
using Design.Core.Proposing;
using Client.App.Ui;
using Design.Core.Persistence;

namespace Client.App;

// ADR-0072 item 2 (phase R14e2, TASK-0226): the session of a host with no surface, as on the phone (ADR-0061 item 4).
// It composes a DocumentSession on the backend that the host gives, with a sink that gives each committed event to each
// subscription after the inner sink holds it, as DesignHost does through its broadcaster. The document has no file in
// this slice; the picker of Android comes in a later slice of R14e.
//
// ADR-0251 items 2 and 3 (phase P29, TASK-0567): the host keeps the queue of the proposals of the session layer, so the window
// shows a proposal on the phone as on the desktop, with no HTTP surface. The queue makes previews on forks when the host gives
// a factory of backends; the window of the phone draws the shapes of a preview, so the queue keeps them. No agent posts on the
// phone yet: the host has no surface, so only a caller in the process adds a proposal (Proposals.Add).
internal sealed class LocalSessionHost : ISessionHost, IProposalDesk, IDisposable
{
    private readonly IGeometryBackend _backend;
    private readonly FanOutSink _sink;

    // ADR-0083 item 2 (TASK-0260): assets is the store of the phone, which the import of an STL file reads.
    // ADR-0251 item 2: forks makes the backend of each fork of a preview, or null for no preview.
    // ADR-0205 item 1 (phase R34, TASK-0508): open is a working file that the session opens and holds as its journal; else
    // unsaved is the folder of the journal of a new part, from its first command. name gives the name for the top bar.
    public LocalSessionHost(IGeometryBackend backend, Design.Core.Assets.IAssetSource? assets = null, Func<IGeometryBackend>? forks = null, string? open = null, string? unsaved = null, Func<string?>? name = null)
    {
        ArgumentNullException.ThrowIfNull(backend);
        _backend = backend;
        _name = name;
        // ADR-0296: each step of the project records the version of the app, which the build writes into this assembly.
        var app = typeof(LocalSessionHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var kit = open is null
            ? DesignHosting.CreateDefault(backend, assets: assets, app: app)
            : DesignHosting.CreateDefault(backend, DocumentFile.ReadLengthUnit(open), DocumentFile.ReadKind(open), assets, app);
        _sink = new FanOutSink(kit.Events);
        Session = new DocumentSession(kit, _sink);
        Proposals = new Proposals(Session, _sink.Listen, forks, assets) { KeepShapes = true };
        try
        {
            if (open is not null)
                OpenWarnings = DocumentFile.Open(Session, open).GetAwaiter().GetResult();
            else if (unsaved is not null)
                DocumentFile.Unsaved(Session, unsaved);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private readonly Func<string?>? _name;

    public DocumentSession Session { get; }

    // ADR-0251 item 2: the queue of the proposals of this session.
    public Proposals Proposals { get; }

    public Task<T?> Try<T>(Func<DocumentSession, Task<T>> work, CancellationToken ct) where T : class => Proposals.Try(work, ct);

    public IReadOnlyList<ProposalCard> Waiting() => QueueDesk.Waiting(Proposals);

    // No fork of an agent on a host with no surface (ADR-0220), so no count.
    public int? Working() => null;

    // ADR-0223 item 4: an agent on this host has no route to the Document, so its commands never change it directly.
    public bool AgentDirect => false;

    public Task<ProposalOutcome> Accept(Guid id, long? seen) => QueueDesk.Accept(Proposals, id, seen);

    public ProposalOutcome Reject(Guid id, string? reason, string? text) => QueueDesk.Reject(Proposals, id, reason, text);

    public PreviewCard? Preview(Guid id) => QueueDesk.Preview(Proposals, id);

    // ADR-0251 item 2: the context of the person goes to an agent on the event stream of a surface (ADR-0242), and this host has
    // none, so the host keeps nothing.
    public void SendContext(PersonContextCard context) => ArgumentNullException.ThrowIfNull(context);

    // The warnings of the open of a working file (ADR-0205 item 1).
    public IReadOnlyList<Diagnostic> OpenWarnings { get; } = [];

    public string? FileName => _name?.Invoke();

    public IDisposable Subscribe(Action<EventRecord> action) => _sink.Listen(action);

    // The session closes first and waits for a command that still runs, then the backend is freed, as DesignHost does. ADR-0251
    // item 2: the queue stops its forks before, as DesignHost disposes its queue.
    public void Dispose()
    {
        Proposals.Dispose();
        Session.Close();
        (_backend as IDisposable)?.Dispose();
    }
}

// The sink of LocalSessionHost. It stores the event in the inner sink first, then gives it to each subscription, in the
// order of the commits. A sink must not throw, by contract (DesktopSinkContractTests): an action that throws is removed,
// with W-API-SUBSCRIPTION-REMOVED on the error output, as for a subscription of DesignHost.
internal sealed class FanOutSink(IEventSink inner) : IEventSink
{
    private readonly object _lock = new();
    private readonly List<Listener> _listeners = [];

    public async Task Append(EventRecord record, CancellationToken ct = default)
    {
        await inner.Append(record, ct).ConfigureAwait(false);
        Listener[] listeners;
        lock (_lock)
            listeners = [.. _listeners];
        foreach (var listener in listeners)
        {
            try
            {
                listener.Action(record);
            }
            catch (Exception exception)
            {
                if (Remove(listener))
                    Announce($"{DiagnosticCodes.ApiSubscriptionRemoved}: the action of a subscription threw "
                        + $"{exception.GetType().Name} at the event {record.Seq} ({record.Kind}), and it receives no later "
                        + $"event: {exception.Message}");
            }
        }
    }

    // The channel of the report. The test gives its own, so that it does not change the error output of the process.
    internal Action<string> Report { get; set; } = message => Console.Error.WriteLine(message);

    // Finding V100 of the codebase review of 2026-11-06 (c) (TASK-0232): the report ran inside the commit, so a report that
    // threw stopped the commit after the Document held its change, the defect that E67 removed from EventBroadcaster. The
    // report runs on the thread pool, out of the commit, as EventBroadcaster.Announce does, and a report that throws is lost.
    private void Announce(string message)
    {
        var report = Report;
        using (ExecutionContext.SuppressFlow())
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    report(message);
                }
                catch (Exception)
                {
                    // The report is the last channel for this message; no other exists.
                }
            });
        }
    }

    public IReadOnlyList<EventRecord> Snapshot() => inner.Snapshot();

    public int Count => inner.Count;

    public IDisposable Listen(Action<EventRecord> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var listener = new Listener(this, action);
        lock (_lock)
            _listeners.Add(listener);
        return listener;
    }

    private bool Remove(Listener listener)
    {
        lock (_lock)
            return _listeners.Remove(listener);
    }

    // One subscription. The list compares entries by reference.
    private sealed class Listener(FanOutSink sink, Action<EventRecord> action) : IDisposable
    {
        public Action<EventRecord> Action => action;

        public void Dispose() => sink.Remove(this);
    }
}
