using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Assets;
using Design.Core.Queries;

namespace Design.Core.Hosting;

// One composition point for the default engine. Salvaged from branch
// claude/happy-booth-1cef3f, which held a working factory that nobody merged.
// Register entry R-0012 recorded that branch.
//
// The factory does not choose the geometry backend. The caller gives it. The
// reason is a boundary rule: ADR-0014 section 4 permits a reference to
// Design.Geometry.Manifold only at the composition root of a host, and
// CLAUDE.md permits Design.Core to reference only Design.Contracts. A factory
// that selected the native backend would break both rules, and the dependency
// direction gate of v0.19 would fail. Each host therefore keeps its own backend
// selection, and that duplication is correct. Since TASK-0036 a host requires the
// native backend and stops with E-GEOM-BACKEND-INIT when its library does not load.
//
// The factory does not construct a bus either. The original branch gave the
// reason and it still holds: the HTTP host wraps the event sink in
// BroadcastingEventSink before the bus sees it, and the command-line host uses
// the sink directly. The kit gives two helpers instead, so each host names the
// sink that it wants and nothing else.
//
// Handler registration belongs to HandlerCatalog per ADR-0016. The branch
// version carried its own RegisterDefaultCommands and RegisterDefaultQueries.
// Those methods are deliberately not salvaged: a second registration surface is
// the exact defect that register entry R-0003 recorded.
public static class DesignHosting
{
    // ADR-0015 item 8: a host that opens a document file makes the Document with the
    // length unit of its header, and since ADR-0071 item 4 with its kind.
    // ADR-0083 item 2 (TASK-0258): assets is the store of the assets of the host, for the import of an STL file.
    // ADR-0296: app is the version of the app that each step of the document file records. Null writes nothing.
    public static DesignKit CreateDefault(IGeometryBackend backend, string lengthUnit = Document.Millimetre, string kind = Document.Part, IAssetSource? assets = null, string? app = null)
    {
        ArgumentNullException.ThrowIfNull(backend);

        var document = new Document(lengthUnit: lengthUnit, kind: kind);
        var commands = new CommandRegistry();
        var queries = new QueryRegistry();
        HandlerCatalog.RegisterAll(commands, queries, assets);

        return new DesignKit(document, commands, queries, new InMemoryEventSink(), backend, app);
    }
}

// The kit holds the parts. A host composes a bus from them.
//
// The branch version exposed the concrete backend type. This version exposes
// IGeometryBackend, because two implementations exist: the native backend, which
// each host requires, and the managed backend, which the tests and the canonical
// replay gate use (ADR-0014 section 4). The kit must carry either one.
public sealed record DesignKit(
    Document Document,
    CommandRegistry CommandRegistry,
    QueryRegistry QueryRegistry,
    InMemoryEventSink Events,
    IGeometryBackend Backend,
    string? App = null)
{
    // ADR-0297 item 5: the kinds of record of the Document. A test gives a list with one more kind.
    internal HistoryKinds.RecordKinds Kinds { get; init; } = HistoryKinds.RecordKinds.All;

    // The sink parameter is the decorated sink when a host decorates one, and
    // Events when a host does not. Finding E24 part 2 (TASK-0628, ADR-0281): the
    // session makes its bus here, and a host gets the bus from its DocumentSession.
    internal CommandBus CreateCommandBus(IEventSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        return new CommandBus(Document, CommandRegistry, sink, Backend, app: App, kinds: Kinds);
    }

    internal CommandBus CreateCommandBus() => CreateCommandBus(Events);

    public QueryBus CreateQueryBus() => new(Document, QueryRegistry, Backend);
}
