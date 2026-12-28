using System.Reflection;
using Design.Api.Http.WebSockets;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Proposing;

namespace Design.Api.Http;

// The document session that the surface serves, and what the surface needs to
// serve it. A host composes it and mounts the surface on it (ADR-0019 items 1 and
// 3, TASK-0038): design-api-http in its program, and the desktop host in its own
// process (TASK-0054). The host owns the session, so a host can also send typed
// commands and queries to it; each one goes through the same bus as a command
// over HTTP (ADR-0019 item 2).
//
// The host chooses the backend and gives it here; the host reads its name and version from
// the identity of the backend (finding E111 of the codebase review of 2026-10-31 (b),
// TASK-0142), which is the identity that the log records. The library references Design.Core and Design.Contracts only (ADR-0019 item 3), so
// it cannot name the native backend; that choice belongs to a composition root
// (ADR-0014 section 4). Until TASK-0038 this class chose the backend itself.
//
// The session gets a decorated sink, so that each committed event reaches each
// WebSocket subscriber (TASK-0010 section 2). Each endpoint reaches the engine
// through Session (TASK-0034): commands, queries and the WebSocket handshake
// enter one serial section.
public sealed class DesignHost : IDisposable
{
    // ADR-0015 item 10: a host with a file opens it, or makes it when it does not
    // exist, before its surface serves a request; a host with an unsaved folder
    // writes there from the first command. A host with no file keeps the document in
    // memory only, as each test that makes a host. A file that does not open throws
    // a DocumentFileException, and the backend is freed.
    // ADR-0083 item 2 (TASK-0258): assets is the store of the assets of the host, which the import of an STL file reads at
    // each apply and each open; a host with no store refuses the import.
    // ADR-0185 item 2 (TASK-0456): forks makes a new backend of the kind of backend for each fork of the preview of a
    // proposal; the host frees it after the fork. A host with no forks makes no preview, and its route gives HTTP 501.
    public DesignHost(IGeometryBackend backend, DocumentFileOptions? file = null, Design.Core.Assets.IAssetSource? assets = null, Func<IGeometryBackend>? forks = null)
    {
        ArgumentNullException.ThrowIfNull(backend);

        Backend = backend;
        Broadcaster = new EventBroadcaster();

        // One composition point for every other part, shared with the CLI.
        // Each registered handler comes from HandlerCatalog per ADR-0016.
        // Finding V91 of the codebase review of 2026-11-06 (b) (TASK-0225): a journal of the unsaved folder that a host opens
        // by its path is still a document with no name, so FileName reads the unsaved folder also with a path.
        // Finding E157 of the codebase review of 2026-11-06 (c) (TASK-0231): GetDirectoryName gives no final separator, so
        // the folder keeps none either.
        _unsavedFolder = file?.UnsavedFolder is { } unsaved ? Path.TrimEndingDirectorySeparator(Path.GetFullPath(unsaved)) : null;
        var opens = file?.Path is { } existing && File.Exists(existing);
        DesignKit kit;

        // ADR-0296: each step of the project records the version of the app, which the build writes into this assembly.
        var app = typeof(DesignHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        try
        {
            // ADR-0071 item 4: a file gives the kind of its header; a new document gets the kind of the options.
            if (file?.Kind is { } asked && asked is not (Document.Part or Document.Assembly))
                throw new DocumentFileException(DiagnosticCodes.IoLoadFailed, $"The kind {asked} is not a kind of document; a document is a {Document.Part} or an {Document.Assembly} (ADR-0071 item 4).");
            var kind = opens ? DocumentFile.ReadKind(file!.Path!) : file?.Kind ?? Document.Part;
            if (opens && file!.Kind is { } other && other != kind)
                throw new DocumentFileException(DiagnosticCodes.IoLoadFailed, $"The file {file.Path} is a document of the kind {kind}, and the host was asked for a {other} (ADR-0071 item 4).");
            kit = DesignHosting.CreateDefault(Backend, opens ? DocumentFile.ReadLengthUnit(file!.Path!) : Document.Millimetre, kind, assets, app);
        }
        catch
        {
            (Backend as IDisposable)?.Dispose();
            throw;
        }

        Document = kit.Document;
        CommandRegistry = kit.CommandRegistry;
        QueryRegistry = kit.QueryRegistry;
        Session = new DocumentSession(kit, new BroadcastingEventSink(kit.Events, Broadcaster));

        // ADR-0092 item 1 (TASK-0326): the queue of the proposals of an agent, outside the log. ADR-0185 item 2 (TASK-0456):
        // with the forks of its previews.
        Proposals = new Proposals(Session, Subscribe, forks, assets);

        // ADR-0220 item 1 (phase P27, TASK-0529): the fork of an agent, on a backend of the same factory. A host with no forks
        // gives an agent no fork, and its routes give HTTP 501.
        Fork = forks is null ? null : new AgentFork(Session, Proposals, Subscribe, forks, assets);

        try
        {
            if (file?.Path is { } path)
            {
                if (opens)
                    OpenWarnings = DocumentFile.Open(Session, path).GetAwaiter().GetResult();
                else
                {
                    DocumentFile.Create(Session, path);
                    NewFileMessage = $"The file {Path.GetFullPath(path)} did not exist, so the host made a new empty document file there. "
                        + "A save moves the file to its new name, so a start again with the same --file gives an empty document (ADR-0015 items 9 and 10).";
                }
            }
            else if (file?.UnsavedFolder is { } folder)
            {
                DocumentFile.Unsaved(Session, folder);
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private readonly string? _unsavedFolder;

    // Finding E159 of the codebase review of 2026-11-06 (d) (TASK-0242): Windows and macOS ignore the case of a path, so a
    // journal opened by a path of another case is still in the unsaved folder.
    internal static StringComparison FolderCase => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    // ADR-0030 item 4: the name of the document file, or null for a host with no file
    // and for a document that is still in the folder of unsaved documents.
    public string? FileName
        => Session.FilePath is { } path && !string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), _unsavedFolder, FolderCase)
            ? Path.GetFileName(path)
            : null;

    // The warnings of the open of the file (W-IO-TRUNCATED, W-IO-BACKEND-VERSION),
    // which the host writes on its error output.
    public IReadOnlyList<Diagnostic> OpenWarnings { get; } = Array.Empty<Diagnostic>();

    // ADR-0015 item 10: the line that a host writes on its error output when it made the
    // file of --file, or null. Until TASK-0099 a start after a save made an empty document
    // with no message (finding E77 of the second codebase review of 2026-10-28).
    public string? NewFileMessage { get; }

    public DocumentSession Session { get; }

    // ADR-0092 items 1 and 3 (TASK-0326): the open and the kept proposals of an agent. The routes of /proposals post, read and
    // withdraw them; only the window accepts or rejects one.
    public Proposals Proposals { get; }

    // Row B16.12 (TASK-1763): the requests of a picture, for a host with a window.
    public Pictures Pictures { get; init; } = new();

    // ADR-0242 item 1 (phase P23, TASK-0555): the last context of the person, or null before the first.
    public ContextMessage? Context => Broadcaster.Context;

    // ADR-0242 items 1 and 2: the window of the host sends the context of the person at each change of its selection; PUT /context
    // calls the same. The host keeps the last message only and sends it on the event stream. The result is the refusal of the
    // form of the message, or null when the host keeps it.
    public string? SetContext(ContextMessage context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (PersonContext.Refusal(context) is { } refusal)
            return refusal;
        Broadcaster.PublishContext(context);
        return null;
    }

    public AgentFork? Fork { get; }

    // ADR-0223 item 1 (phase P17b, TASK-0533): the write policy of the desktop. While it is true, POST /commands applies each
    // command of an agent to its fork (Fork) and opens the fork when none is open, POST /queries reads the fork while one is
    // open, and POST /document/open and POST /document/save give E-API-PERSON-ONLY. Only the accept of the person changes the
    // Document. A host with no fork cannot set it. design-api-http sets no policy, so its commands change its Document.
    public bool CommandsToFork
    {
        get => _commandsToFork;
        init
        {
            if (value && Fork is null)
                throw new InvalidOperationException("A host with no factory of backends has no fork, so it cannot send the commands of an agent to a fork (ADR-0223 item 1).");
            _commandsToFork = value;
        }
    }

    private readonly bool _commandsToFork;

    // The name and the version of the backend that the host composed, for
    // /schema/backend. Until TASK-0142 a host gave them as two free strings, and a test
    // host gave "test" for a backend that records "1" (E111).
    public string BackendName => Backend.Identity.Name;

    public string BackendVersion => Backend.Identity.Version;

    public CommandRegistry CommandRegistry { get; }

    public QueryRegistry QueryRegistry { get; }

    // Internal, so that a host reaches the backend through the bus only (ADR-0019
    // item 2). It was public until TASK-0062 (finding E56 of the review of
    // 2026-10-11).
    internal IGeometryBackend Backend { get; }

    internal EventBroadcaster Broadcaster { get; }

    // For the tests only. A read of the Document here has no lock, therefore an
    // endpoint must read through Session.Read. The identifier does not change,
    // and a test reads the version only when no command runs.
    internal Document Document { get; }

    // Gives each later event of the session to the action, after its commit and in
    // the order of the commits: the same events that /events gives (ADR-0024 item 1,
    // ADR-0019 item 2). The action runs inside the commit, so it must not call the
    // session and must not block; a host puts the event in a queue. An action that
    // throws is removed, with the warning W-API-SUBSCRIPTION-REMOVED on the error
    // output. The payload of each event is read-only. To read the live bodies and
    // subscribe with no gap, call this inside Session.Read. Dispose the result to stop;
    // an event of a commit in progress can still arrive after Dispose returns.
    public IDisposable Subscribe(Action<EventRecord> action) => Broadcaster.Listen(action);

    // ADR-0127 item 3 (phase R18g, TASK-0354): the count of the subscribers to the event stream of the surface now.
    // A subscription of Subscribe is not in the count, so the window of the desktop does not count itself.
    public int Listeners => Broadcaster.SubscriberCount;

    // The session closes first and waits for a command that still runs, so the
    // backend is never freed under it (finding E66 of the codebase review of
    // 2026-10-17, TASK-0079). The container of a host calls this after the stop.
    public void Dispose()
    {
        Fork?.Dispose();
        Pictures.Dispose();
        Proposals.Dispose();
        Session.Close();
        (Backend as IDisposable)?.Dispose();
    }
}

// ADR-0015 item 10: the document file of a host. Path names the file, which the host
// opens, or makes when it does not exist. With no path, UnsavedFolder is the folder of
// unsaved documents, and with neither the host has no file.
// ADR-0071 item 4: Kind is the kind of a new document, a part when it is null. A file that exists gives its own kind,
// and another kind here refuses the open.
public sealed record DocumentFileOptions(string? Path, string? UnsavedFolder = null, string? Kind = null);
