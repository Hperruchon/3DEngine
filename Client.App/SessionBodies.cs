using System.Collections.Concurrent;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Queries;
using Client.App.Look;
using Client.Core.Measuring;
using Client.Core.Models;
using Client.Core.Picking;
using Client.Vulkan;

namespace Client.App;

// One live body as the desktop holds it: its identifier, its kind, its name and its
// visibility (ADR-0028), for the panel and the selection, and the fault of its last
// rebuild, or null (ADR-0037 item 6).
//
// ADR-0227 item 5 (phase K32, TASK-0539): Origin is the first body of the chain of consumers of the body, or null. An unnamed
// body shows the number of its origin (LogOrder.PartNumbers), so a Translate, a Rotate or a boolean changes no shown name.
internal sealed record LiveBody(Guid Id, string Kind, string? Name, bool Visible, BodyFault? Fault = null, BodyOrigin? Origin = null, int Number = 0)
{
    // The kind of the origin of the body, for the words that search a part.
    public string ShownKind => Origin?.Kind ?? Kind;

    public Guid ShownId => Origin?.Id ?? Id;

    // The name of the body for a person. A part with no name is « Pièce 1 », and always the same number.
    public string Label => Name ?? (Number > 0 ? WindowTexts.Say("body.number", Number) : WindowTexts.Say("body.unnamed"));
}

// The projection of the live bodies of the session into the scene of the desktop
// (roadmap phase R5, ADR-0009, ADR-0024). It reads the live bodies and subscribes to
// the events of the session in one read of the session, so it misses no body. The
// action of the subscription runs inside each commit and only puts the change in a
// queue; the render loop calls Apply, which fetches each new mesh with the query
// GetTessellation outside the commit, removes each consumed or removed body, and applies each
// change of a name or a visibility (body.changed, ADR-0028 item 7).
//
// ADR-0037 item 8 (K0c, TASK-0109): body.changed also gives the geometry key and the fault
// of the body. When the key differs from the key of the mesh that the desktop holds, a
// rebuild or an undo gave the body another solid, and Apply fetches its mesh again.
//
// A hidden body keeps its mesh and its triangles, but its entity leaves the scene, so the
// desktop does not draw it, cannot pick it, and leaves it out of the box that the camera
// frames (ADR-0029 item 3).
internal sealed class SessionBodies : IDisposable, IWindowScene
{
    private enum Change
    {
        Created,
        Consumed,
        Changed,
    }

    // One change of the queue, from an event or from the first read of the session.
    // ADR-0191 item 8 (phase P11.0, TASK-0474): the placement of the body, null at the identity. GetTessellation gives the
    // triangles with the placement, so another placement is another mesh, as another key is.
    // ADR-0227 item 5: the origin of a created body, or null.
    private readonly record struct Pending(
        Change Change, Guid BodyId, string Kind, string? Name, bool Visible, Guid Geometry, BodyFault? Fault, BodyPlacement? Placement = null, BodyOrigin? Origin = null);

    private readonly ISessionHost _host;
    private readonly ConcurrentQueue<Pending> _changes = new();
    private readonly IDisposable _subscription;

    // Each live body, in the order of its creation, for the panel of the user interface
    // (ADR-0027 item 7). It holds a body also when its mesh failed.
    private readonly List<LiveBody> _live = new();

    // The numbers of the parts, read again when a part comes that has none.
    private IReadOnlyDictionary<Guid, int> _numbers = new Dictionary<Guid, int>();

    // The geometry key and the placement of the mesh that the desktop holds for each live body.
    private readonly Dictionary<Guid, (Guid Key, BodyPlacement? Placement)> _geometry = new();

    // The entity, the box and the triangles of each live body that has a mesh, by the
    // identifier of its mesh. The entity of a hidden body is not in the scene.
    private readonly Dictionary<string, Entity> _entities = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)> _boxes = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, (double[] Positions, uint[] Indices)> _triangles = new();
    private readonly BodyVisibility _visibility = new();

    // ADR-0121 (finding V167, TASK-0345): the search of the edges of each mesh with more than MostTrianglesAtUpload
    // triangles, on the thread pool, by the identifier of its mesh. The mesh goes up with no lines; Apply puts it up again
    // with its lines when the search is complete. RemoveMesh drops the search, so a result of an old mesh is not used.
    // Phase R35 (TASK-0505): Searched is the time of the search on the thread pool, which the search writes before its task
    // is complete.
    private readonly Dictionary<string, (float[] Narrowed, uint[] Indices, Task<float[]?> Lines, System.Runtime.CompilerServices.StrongBox<TimeSpan> Searched)> _searches = new(StringComparer.Ordinal);

    // Phase R35 (TASK-0505, R-0061): the lines of the time of the upload of a mesh that finds its edges on the thread pool and
    // of the search of its edges. The host gives them to the log; a test reads them.
    internal Action<string> Note { get; init; } = line => Console.Error.WriteLine(line);

    // A test can lower the count to send a small mesh to the thread pool, and hold a search to choose when it is complete.
    internal int MostTrianglesAtUpload { get; set; } = EdgeLines.MostTrianglesAtUpload;
    internal Func<Func<float[]?>, Task<float[]?>> RunSearch { get; init; } = search => Task.Run(search);

    // Complete when each search of edges that is in progress is complete.
    internal Task Searches => Task.WhenAll(_searches.Values.Select(search => search.Lines));

    // Row B18.2: the shown colour of each body that has one, by the identifier of its mesh. A look or a material can change it
    // with an event that names no body, so each event asks for one read in the next frame.
    private Dictionary<string, System.Numerics.Vector4> _fills = new(StringComparer.Ordinal);
    private int _looksToRead = 1;

    // The colour of the body of the mesh, or null for the usual colour.
    internal System.Numerics.Vector4? Fill(string meshId) => _fills.TryGetValue(meshId, out var fill) ? fill : null;

    public SessionBodies(ISessionHost host)
    {
        _host = host;

        // The live bodies enter the queue inside the read, before the subscription, so
        // each later event comes after them. Until TASK-0074 they entered after the
        // read, behind newer events (finding E61 of the codebase review of 2026-10-13).
        _subscription = host.Session.Read((document, _) =>
        {
            // ADR-0227 item 5: the bodies in the order of the log of their origins, so a moved body keeps its place in the list.
            var order = new Dictionary<Guid, int>();
            for (var i = 0; i < document.Log.Count; i++)
                order.TryAdd(document.Log[i].Command.CommandId, i);
            foreach (var body in document.Bodies.OrderBy(body => order.GetValueOrDefault(body.Origin?.Id ?? body.Handle.Id, int.MaxValue)))
                _changes.Enqueue(new Pending(Change.Created, body.Handle.Id, body.Kind, body.Name, body.Visible, body.GeometryKey, body.Fault, body.Placement, body.Origin));
            return host.Subscribe(OnEvent);
        }).GetAwaiter().GetResult();
    }

    // Inside the commit: no call of the session, and no wait.
    private void OnEvent(EventRecord record)
    {
        Volatile.Write(ref _looksToRead, 1);
        if (record.Payload is not IReadOnlyDictionary<string, object?> payload
            || payload.GetValueOrDefault("bodyId") is not Guid bodyId)
            return;

        var name = payload.GetValueOrDefault("name") as string;
        var visible = payload.GetValueOrDefault("visible") is not false;
        var geometry = payload.GetValueOrDefault("geometry") is Guid key ? key : bodyId;
        var fault = payload.GetValueOrDefault("fault") is IReadOnlyDictionary<string, object?> fields
            && fields.GetValueOrDefault("code") is string code
            ? new BodyFault(code, fields.GetValueOrDefault("message") as string ?? string.Empty)
            : null;
        var placement = Placement(payload.GetValueOrDefault("placement"));
        switch (record.Kind)
        {
            case "body.created":
                _changes.Enqueue(new Pending(Change.Created, bodyId, payload.GetValueOrDefault("kind") as string ?? string.Empty, name, visible, geometry, fault, placement, Origin(payload.GetValueOrDefault("origin"))));
                break;
            // ADR-0031 item 11: a body that an Undo removed leaves the scene as a consumed body does.
            case "body.consumed":
            case "body.removed":
                _changes.Enqueue(new Pending(Change.Consumed, bodyId, string.Empty, null, false, bodyId, null));
                break;
            case "body.changed":
                _changes.Enqueue(new Pending(Change.Changed, bodyId, string.Empty, name, visible, geometry, fault, placement));
                break;
        }
    }

    // ADR-0227 item 5: the member origin of an event, or null when the event has none.
    private static BodyOrigin? Origin(object? member)
        => member is IReadOnlyDictionary<string, object?> o && o.GetValueOrDefault("id") is Guid id && o.GetValueOrDefault("kind") is string kind
            ? new BodyOrigin(id, kind)
            : null;

    // ADR-0191 item 8: the seven numbers of the member placement of an event, or null when the event has none.
    private static BodyPlacement? Placement(object? member)
        => member is IReadOnlyDictionary<string, object?> p
            && p.GetValueOrDefault("qw") is double qw && p.GetValueOrDefault("qx") is double qx && p.GetValueOrDefault("qy") is double qy
            && p.GetValueOrDefault("qz") is double qz && p.GetValueOrDefault("dx") is double dx && p.GetValueOrDefault("dy") is double dy
            && p.GetValueOrDefault("dz") is double dz
            ? new BodyPlacement(qw, qx, qy, qz, dx, dy, dz)
            : null;

    // The count of meshes that Apply uploaded, for a test of V48 (TASK-0118).
    public int Meshes { get; private set; }

    // Each live body, as the last call of Apply left them.
    public IReadOnlyList<LiveBody> Live => _live;

    // ADR-0238 item 1 (phase P0.221, TASK-0551): the live bodies for the dispatch of the window, with no GPU in a test.
    IReadOnlyList<LiveBody> IWindowScene.LiveBodies => _live;

    // The count of live bodies that are visible and have a mesh.
    public int VisibleCount => _visibility.VisibleCount;

    // The triangles of each live body that has a mesh, with its visibility, for a pick.
    public IEnumerable<PickBody> PickBodies
        => _triangles.Select(body => new PickBody(body.Key, body.Value.Positions, body.Value.Indices, IsVisible(body.Key.ToString())));

    // ADR-0184 item 3 (phase R26, TASK-0447): each live body with a mesh, as the section view cuts it: the key of its mesh, a
    // solid of the kernel or a mesh body, the origin of its entity and its triangles. TASK-0449 (finding V231 of the third
    // codebase review of 2026-11-21): the visible bodies only, because a hidden body is not drawn.
    public IReadOnlyList<SectionBody> SectionBodies
        => [.. _live.Where(body => _triangles.ContainsKey(body.Id) && _entities.ContainsKey(body.Id.ToString()) && IsVisible(body.Id.ToString())).Select(body => new SectionBody(
            body.Id, new MeshKey(_geometry.GetValueOrDefault(body.Id).Key, _geometry.GetValueOrDefault(body.Id).Placement), Design.Core.ExactSolid.HasExactSolid(body.Kind),
            _entities[body.Id.ToString()].Origin, _triangles[body.Id].Positions, _triangles[body.Id].Indices))];

    // On the render loop: one entity and one mesh for each live body. The mesh is
    // narrowed around the centre of its box, and that centre is the origin of the
    // entity, in double precision (ADR-0024 item 2). It returns true when the scene changed.
    //
    // A failure of one body is written as a warning, and the next body continues.
    // Until TASK-0074 a throw ended the window and the session (E65).
    public bool Apply(Scene scene, IDictionary<string, GpuMesh> meshes, GraphicsDevice device)
    {
        // ADR-0121: the lines of a search that an earlier frame started. A search that this frame starts gives its lines
        // to a later frame, also when it is complete before the end of this one.
        TakeLines(meshes, device);

        var changed = Interlocked.Exchange(ref _looksToRead, 0) == 1 && ReadLooks();
        // Finding V48 of the codebase review of 2026-10-30 (TASK-0118): twenty changes of one body
        // in one frame gave twenty meshes. Each body.changed carries the whole state of the body, so
        // a change that a later change of the same body follows, with no other event of it between,
        // is skipped.
        var queued = new List<Pending>();
        while (_changes.TryDequeue(out var next))
            queued.Add(next);

        // V81: a change of a body can change a box or a visibility, so the kept unions go.
        if (queued.Count > 0)
            _unions = null;

        for (var i = 0; i < queued.Count; i++)
        {
            var change = queued[i];
            if (change.Change == Change.Changed && Superseded(queued, i))
                continue;
            // Finding V55 of the codebase review of 2026-10-30 (b) (TASK-0124): a creation and then
            // changes of the same body in one frame gave two meshes. The creation takes the state of
            // the last change, so the change that follows it has the key of the mesh already.
            if (change.Change == Change.Created && LastChange(queued, i) is { } last)
                // Finding V240 of the codebase review of 2026-11-28 (TASK-0477): and its placement, so a creation and a PlaceBody in one
                // frame give one mesh.
                change = change with { Name = last.Name, Visible = last.Visible, Geometry = last.Geometry, Fault = last.Fault, Placement = last.Placement };
            try
            {
                changed |= ApplyOne(change, scene, meshes, device);
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[WARN] The body {change.BodyId} was not {change.Change switch { Change.Created => "drawn", Change.Consumed => "removed", _ => "changed" }}: {exception.GetType().Name}: {exception.Message}");
            }
        }

        return changed;
    }

    // True when a colour changed.
    private bool ReadLooks()
    {
        var before = _fills;
        _fills = _host.Session.Query<LooksInfo>(new GetLooksQuery()).GetAwaiter().GetResult().Result?.Looks
            .Where(look => look.Colour is not null)
            .ToDictionary(look => look.BodyId.ToString(), look => ShownColour.Fill(look.Colour!), StringComparer.Ordinal) ?? before;
        return _fills.Count != before.Count || _fills.Except(before).Any();
    }

    // ADR-0121: each mesh whose search of edges is complete goes up again with its lines. The scene and the count of meshes
    // do not change, because the body keeps its entity and its triangles; the next frame draws the lines.
    private void TakeLines(IDictionary<string, GpuMesh> meshes, GraphicsDevice device)
    {
        if (_searches.Count == 0)
            return;

        foreach (var meshId in _searches.Where(search => search.Value.Lines.IsCompleted).Select(search => search.Key).ToList())
        {
            _searches.Remove(meshId, out var search);
            if (search.Lines.IsFaulted)
            {
                Console.WriteLine($"[WARN] No edge lines for body {meshId}: {search.Lines.Exception?.InnerException?.Message}");
                continue;
            }

            if (search.Lines.Result is not { } lines || !meshes.TryGetValue(meshId, out var old))
                continue;

            // The old mesh stays when the new one fails, as a failure of one body in Apply (E65). A frame in flight can still
            // read the buffers of the old mesh.
            try
            {
                var started = System.Diagnostics.Stopwatch.GetTimestamp();
                var replacement = new GpuMesh(device, search.Narrowed, search.Indices, lines);
                device.WaitIdle();
                old.Dispose();
                meshes[meshId] = replacement;
                Note(FormattableString.Invariant($"3DEngine: the search of the edges of body {meshId} took {search.Searched.Value.TotalMilliseconds:0} ms and found {lines.Length / (EdgeLines.VerticesPerEdge * EdgeLines.FloatsPerVertex)} edges; the mesh with its lines went up again in {System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds:0} ms."));
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[WARN] No edge lines for body {meshId}: {exception.GetType().Name}: {exception.Message}");
            }
        }
    }

    // True when the next event of the same body after the change at the index is a change too.
    private static bool Superseded(List<Pending> queued, int index)
    {
        for (var j = index + 1; j < queued.Count; j++)
        {
            if (queued[j].BodyId == queued[index].BodyId)
                return queued[j].Change == Change.Changed;
        }
        return false;
    }

    // The last change of the body of the event at the index in the run of changes that follows it,
    // or null when the next event of the same body is not a change.
    private static Pending? LastChange(List<Pending> queued, int index)
    {
        Pending? last = null;
        for (var j = index + 1; j < queued.Count; j++)
        {
            if (queued[j].BodyId != queued[index].BodyId)
                continue;
            if (queued[j].Change != Change.Changed)
                break;
            last = queued[j];
        }
        return last;
    }

    // One change of the queue. It returns true when the scene changed.
    private bool ApplyOne(Pending change, Scene scene, IDictionary<string, GpuMesh> meshes, GraphicsDevice device)
    {
        var meshId = change.BodyId.ToString();
        switch (change.Change)
        {
            case Change.Consumed:
                _live.RemoveAll(body => body.Id == change.BodyId);
                _geometry.Remove(change.BodyId);
                _visibility.Remove(meshId);
                return RemoveMesh(change.BodyId, scene, meshes, device);

            case Change.Changed:
                var index = _live.FindIndex(body => body.Id == change.BodyId);
                if (index < 0)
                    return false;
                _live[index] = _live[index] with { Name = change.Name, Visible = change.Visible, Fault = change.Fault };
                _visibility.Set(meshId, change.Visible);

                // ADR-0037 item 8: another key is another solid, so the mesh comes again. ADR-0191 item 8: another placement too.
                if (_geometry.GetValueOrDefault(change.BodyId) != (change.Geometry, change.Placement))
                {
                    var removed = RemoveMesh(change.BodyId, scene, meshes, device);
                    _geometry[change.BodyId] = (change.Geometry, change.Placement);
                    return AddMesh(change, scene, meshes, device) | removed;
                }

                return Show(meshId, scene, change.Visible);
        }

        // ADR-0227 item 5: a body with the origin of a live body takes the place of that body in the list. The commit gives
        // body.created before body.consumed, so the body of the same origin is still in the list.
        var created = new LiveBody(change.BodyId, change.Kind, change.Name, change.Visible, change.Fault, change.Origin);
        if (!_numbers.ContainsKey(created.ShownId))
            _numbers = _host.Session.Read((document, _) => LogOrder.PartNumbers(document)).GetAwaiter().GetResult();
        created = created with { Number = _numbers.GetValueOrDefault(created.ShownId) };
        var place = _live.FindIndex(body => body.ShownId == created.ShownId);
        if (place < 0)
            _live.Add(created);
        else
            _live.Insert(place, created);
        _geometry[change.BodyId] = (change.Geometry, change.Placement);
        _visibility.Set(meshId, change.Visible);
        return AddMesh(change, scene, meshes, device);
    }

    // Fetches the triangles of the body and puts its mesh and its entity in place.
    private bool AddMesh(Pending change, Scene scene, IDictionary<string, GpuMesh> meshes, GraphicsDevice device)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var meshId = change.BodyId.ToString();
        var result = _host.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = change.BodyId })
            .GetAwaiter().GetResult();

        // A command can consume a body before the next frame; its consumption follows
        // in the queue, so the missing body is not a defect (E61).
        if (result.Error is { Code: DiagnosticCodes.GeomBodyNotFound })
            return false;

        if (result.Error is { } error)
        {
            Console.WriteLine($"[WARN] No mesh for body {change.BodyId}: {error.Code} {error.Message}");
            return false;
        }

        var tessellation = result.Result!;
        if (tessellation.TriangleCount == 0)
            return false;

        var centre = MeshVertex.Centre(tessellation.Positions);
        // Phase R18b (TASK-0333): the feature edges of the triangles go up with the mesh, as lines around the same centre,
        // when they are not too many. ADR-0121: the edges of a large mesh are found on the thread pool, and the mesh goes up
        // now with no lines.
        var narrowed = MeshVertex.Narrow(tessellation.Positions, centre, 1.0);
        float[]? edges = null;
        var onThreadPool = tessellation.TriangleCount > MostTrianglesAtUpload;
        if (!onThreadPool)
        {
            edges = EdgeLines.Lines(narrowed, tessellation.Positions, tessellation.Indices);
        }
        else
        {
            var (positions, indices) = (tessellation.Positions, tessellation.Indices);
            var searched = new System.Runtime.CompilerServices.StrongBox<TimeSpan>();
            _searches[meshId] = (narrowed, indices, RunSearch(() =>
            {
                var start = System.Diagnostics.Stopwatch.GetTimestamp();
                var lines = EdgeLines.Lines(narrowed, positions, indices);
                searched.Value = System.Diagnostics.Stopwatch.GetElapsedTime(start);
                return lines;
            }), searched);
        }

        meshes[meshId] = new GpuMesh(device, narrowed, tessellation.Indices, edges);
        if (onThreadPool)
            Note(FormattableString.Invariant($"3DEngine: the mesh of body {change.BodyId} with {tessellation.TriangleCount} triangles went up in {System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds:0} ms with no edge lines; the search of its edges runs on the thread pool."));
        Meshes++;
        _entities[meshId] = new Entity { Name = $"Body {change.BodyId}", MeshId = meshId, Origin = centre };
        _boxes[meshId] = Box(tessellation.Positions);
        _triangles[change.BodyId] = (tessellation.Positions, tessellation.Indices);
        _visibility.SetMesh(meshId);
        return Show(meshId, scene, change.Visible);
    }

    // Takes the mesh, the entity, the box and the triangles of a body away. It returns true
    // when the scene changed.
    private bool RemoveMesh(Guid bodyId, Scene scene, IDictionary<string, GpuMesh> meshes, GraphicsDevice device)
    {
        var meshId = bodyId.ToString();
        _searches.Remove(meshId);
        _triangles.Remove(bodyId);
        _boxes.Remove(meshId);
        _visibility.RemoveMesh(meshId);
        var changed = _entities.Remove(meshId, out var gone) && scene.Entities.Remove(gone);
        if (!meshes.Remove(meshId, out var mesh))
            return changed;

        // A frame in flight can still read the buffers of the mesh.
        device.WaitIdle();
        mesh.Dispose();
        return true;
    }

    // Puts the entity of a mesh in the scene or takes it out. It returns true when the scene
    // changed.
    private bool Show(string meshId, Scene scene, bool visible)
    {
        if (!_entities.TryGetValue(meshId, out var entity))
            return false;

        var shown = scene.Entities.Contains(entity);
        if (visible == shown)
            return false;

        if (visible)
            scene.Entities.Add(entity);
        else
            scene.Entities.Remove(entity);
        return true;
    }

    private bool IsVisible(string meshId) => _visibility.IsVisible(meshId);

    // ADR-0038 item 7: the pivot of the gizmo, the centre of the box of a visible live body with a
    // mesh, or null.
    public (double X, double Y, double Z)? Pivot(Guid bodyId)
        => _entities.TryGetValue(bodyId.ToString(), out var entity) && IsVisible(bodyId.ToString()) ? entity.Origin : null;

    // ADR-0038 item 2: the drawing of a body moves by the offset of a drag. The engine does not
    // change, and an offset of zero gives the drawing back.
    public void Preview(Guid bodyId, System.Numerics.Vector3 offset)
    {
        if (_entities.TryGetValue(bodyId.ToString(), out var entity))
        {
            entity.Transform = entity.Transform with { Position = offset };
            _unions = null;
        }
    }

    // ADR-0199 item 5 (phase R23, TASK-0497): the drawing of a body turns by the unit quaternion about the pivot of a drag of the
    // turn handle. The engine does not change, and null gives the drawing back.
    public void PreviewTurn(Guid bodyId, (double X, double Y, double Z) pivot, (double W, double X, double Y, double Z)? turn, System.Numerics.Vector3 shift = default)
    {
        if (_entities.TryGetValue(bodyId.ToString(), out var entity))
        {
            entity.Transform = turn is { } q && TurnHandle.Preview(entity.Origin, pivot, q) is var turned
                ? turned with { Scale = entity.Transform.Scale, Position = turned.Position + shift }
                : entity.Transform with { Position = System.Numerics.Vector3.Zero, Rotation = System.Numerics.Quaternion.Identity };
            _unions = null;
        }
    }

    // ADR-0199 item 3: the placement of a live body as its last event gave it, or the identity (ADR-0191 item 1).
    public BodyPlacement PlacementOf(Guid bodyId)
        => _geometry.TryGetValue(bodyId, out var key) && key.Placement is { } placement ? placement : BodyPlacement.Identity;

    // The box around each visible live body that has a mesh, or null when none has one.
    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Bounds => Union(hiddenToo: false);

    // Finding V197 of the codebase review of 2026-11-18 (TASK-0410): the box of the bodies that a sheet draws, for the size and
    // the scale of a new view (SheetPlacement.Drawn).
    public SheetPlacement.Box? SheetBox
        => SheetPlacement.Drawn(_live.Where(body => _boxes.ContainsKey(body.Id.ToString()))
            .Select(body => (body, new SheetPlacement.Box(_boxes[body.Id.ToString()].Min, _boxes[body.Id.ToString()].Max))));

    // ADR-0056 item 3 (phase R13): the box around each live body that has a mesh, the visible ones only or each one, or
    // null when none has one.
    // Finding V81 of the codebase review of 2026-11-05 (TASK-0181): the overlay made the union of each box in each frame.
    // The two unions are kept until a change of the bodies or of a preview, so the far plane of each frame (V78) and the
    // dimensions read them at no cost. UnionsMade counts each new pair, for a test.
    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Union(bool hiddenToo)
    {
        if (_unions is not { } unions)
        {
            unions = (Dimensions.Union(_boxes.Keys.Where(IsVisible).Select(Shifted)), Dimensions.Union(_boxes.Keys.Select(Shifted)));
            _unions = unions;
            UnionsMade++;
        }

        return hiddenToo ? unions.All : unions.Visible;
    }

    internal int UnionsMade { get; private set; }

    private (((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Visible, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? All)? _unions;

    // ADR-0056 item 6: the box of the mesh of a visible live body, or null.
    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? BoxOf(Guid bodyId)
        => _boxes.ContainsKey(bodyId.ToString()) && IsVisible(bodyId.ToString()) ? Shifted(bodyId.ToString()) : null;

    // Finding V248 of the codebase review of 2026-12-18 (b) (TASK-0593): the gaps of the selected body. The other bodies
    // take the box of their mesh whether they are visible or not, so a hidden body counts while "Hidden too" is on. Until TASK-0593
    // the window gave BoxOf, which is null for a hidden body, and DimensionOverlay.GapsOf skipped each hidden body.
    public (bool Board, IReadOnlyList<Client.Core.Measuring.Gaps.Gap>? Gaps) GapsOf(
        Guid selected, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box, bool hiddenToo)
        => DimensionOverlay.GapsOf(selected, box, _live, AnyBoxOf, PlacementOf, hiddenToo);

    // The box of the mesh of a live body, visible or hidden, or null.
    private ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? AnyBoxOf(Guid bodyId)
        => _boxes.ContainsKey(bodyId.ToString()) ? Shifted(bodyId.ToString()) : null;

    // Finding V109 of the codebase review of 2026-11-06 (d) (TASK-0243): the geometry key of the mesh of a live body, which
    // a rebuild changes (ADR-0037 item 2), or null. Finding V239 of the codebase review of 2026-11-28 (TASK-0477): a PlaceBody
    // keeps the geometry key and moves each face (ADR-0191 item 8), so a placed body gives a key of its geometry key and the
    // bits of its seven numbers. BodyActions keeps the faces and the edges of the selected body under this key, so it reads them
    // again after a placement; until TASK-0477 it drew the selected face at the old place.
    public Guid? KeyOf(Guid bodyId) => _geometry.TryGetValue(bodyId, out var key) ? MeshId(key.Key, key.Placement) : null;

    // The geometry key of a body at the identity, or a name-based key of the geometry key and the placement (ADR-0037 item 3).
    private static Guid MeshId(Guid key, BodyPlacement? placement)
    {
        if (placement is not { } p)
            return key;
        double[] values = [p.Qw, p.Qx, p.Qy, p.Qz, p.Dx, p.Dy, p.Dz];
        Span<byte> bits = stackalloc byte[8 * 7];
        for (var i = 0; i < values.Length; i++)
            System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(bits[(8 * i)..], BitConverter.DoubleToInt64Bits(values[i]));
        Span<byte> hash = stackalloc byte[32];
        System.Security.Cryptography.SHA256.HashData(bits, hash);
        return GeometryKeys.Derive(key, new Guid(hash[..16]));
    }

    // Finding V87 of the codebase review of 2026-11-05 (b) (TASK-0191): the box of the mesh of a visible live body with
    // no offset of a preview, or null. A preview does not change the engine, so a query of the body keeps this key.
    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? RestBoxOf(Guid bodyId)
        => _boxes.TryGetValue(bodyId.ToString(), out var rest) && IsVisible(bodyId.ToString()) ? rest : null;

    // Finding V82 of the codebase review of 2026-11-05 (TASK-0181): the box of a mesh moves with the preview of a drag,
    // so the dimensions follow the body that the person drags.
    private ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Shifted(string meshId)
    {
        var (min, max) = _boxes[meshId];
        // ADR-0199 item 5 (phase R23, TASK-0497): the drawing of a turn moves no box, because its position is not an offset of the
        // box; the box stays at rest until the command.
        var offset = _entities.TryGetValue(meshId, out var entity) && entity.Transform.Rotation.IsIdentity ? entity.Transform.Position : System.Numerics.Vector3.Zero;
        return ((min.X + offset.X, min.Y + offset.Y, min.Z + offset.Z), (max.X + offset.X, max.Y + offset.Y, max.Z + offset.Z));
    }

    private static ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Box(double[] positions)
    {
        (double X, double Y, double Z) min = (double.MaxValue, double.MaxValue, double.MaxValue);
        (double X, double Y, double Z) max = (double.MinValue, double.MinValue, double.MinValue);
        for (var index = 0; index + 2 < positions.Length; index += 3)
        {
            min = (Math.Min(min.X, positions[index]), Math.Min(min.Y, positions[index + 1]), Math.Min(min.Z, positions[index + 2]));
            max = (Math.Max(max.X, positions[index]), Math.Max(max.Y, positions[index + 1]), Math.Max(max.Z, positions[index + 2]));
        }

        return (min, max);
    }

    public void Dispose() => _subscription.Dispose();
}
