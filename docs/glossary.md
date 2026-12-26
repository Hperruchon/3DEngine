# Glossary

Canonical vocabulary. One line per term + a pointer to where it is **defined** (file) and **decided** (ADR). Definitions here are nominal only — the *why* and the *rules* live in the linked ADR; the *current shape* lives in the code. Names listed are locked to what exists in `Design.Contracts/` and `Design.Core/` today; do not rename without an ADR (see [templates.md](templates.md), section 1).

## Triad

Each change to persistent state must use a command. A query must not change state. An event is an
observation of a change, and it appears only in the event stream.

| Term | Meaning | Defined / decided |
|---|---|---|
| **Command** | The only mutator. Serializable, versioned (`SchemaVersion`), replayable; carries `CommandId` and optional `ExpectedDocumentVersion`. The engine records it in the log and can replay it. | `Design.Contracts/Command.cs` · ADR-0006, ADR-0008 |
| **Query** | A read. Never logged, replayed, or streamed. Carries `QueryId` + `SchemaVersion`. | `Design.Contracts/Query.cs` · ADR-0008 |
| **Event** | An observation of what happened, derived from commands; surfaces only via the event stream. The record type is `EventRecord`. | concept · ADR-0005 |

## Result envelopes

| Term | Meaning | Defined / decided |
|---|---|---|
| **CommandResult** | Structured outcome of an `Apply` — `Status` (`CommandStatus`: Applied/Rejected/Cancelled), `AppliedAtSeq`, `DocumentVersion`, `Outputs`, diagnostics, optional `Error`. | `Design.Contracts/CommandResult.cs` · ADR-0008 (extends ADR-0006) |
| **QueryResult\<T\>** | Structured outcome of a query — `AsOfDocumentVersion`, typed `Result`, diagnostics, optional `Error`. | `Design.Contracts/QueryResult.cs` · ADR-0008 |
| **Outputs** | Typed-bag of named result values (`IReadOnlyDictionary<string, object?>`) with `TryGet<T>`. Returned by command handlers. | `Design.Contracts/Outputs.cs` · ADR-0008 |
| **Diagnostic** | A `Severity` + stable `Code` + message attached to a result (non-fatal channel). Codes are registered in [diagnostics.md](diagnostics.md). | `Design.Contracts/Diagnostic.cs` · ADR-0008 |
| **ErrorDetail** | The fatal-error channel on a result — `Code`, message, optional `Cause`, `Retriable`. Present iff the command/query failed. | `Design.Contracts/ErrorDetail.cs` · ADR-0008 |
| **EventRecord** | The event wire type — `Seq`, `Timestamp`, `DocumentId`, `CauseCommandId`, `Kind`, `Payload`. | `Design.Contracts/EventRecord.cs` · ADR-0005 |

## State

| Term | Meaning | Defined / decided |
|---|---|---|
| **Document** | The design-truth aggregate: ordered command `Log` + materialized projections (`Bodies`) + metadata. Mutated only inside `CommandBus`'s commit section. | `Design.Contracts/Document.cs` · ADR-0004 |
| **document version** | `Document.Version`: the count of applied commands, which is the count of entries in `Document.Log`. A rejected or cancelled command does not change it, so a replay of the log rebuilds it. A command states it in `ExpectedDocumentVersion`. It is not `Seq`: no code computes one from the other. | `Design.Contracts/Document.cs` · ADR-0020, TASK-0035 |
| **log entry** | One applied command and the backend that applied it: `LogEntry(Command, Backend)`. `Document.Log` holds the entries in the order of the commits. The bus writes the backend, and a replay of entries refuses an entry of another backend. | `Design.Contracts/LogEntry.cs` · ADR-0015, TASK-0091 |
| **step** | An applied command that is not `Undo` or `Redo`. The command bus records the body records that each step created, consumed and changed. The Document has one history of steps, and each client shares it. | `Design.Core/StepHistory.cs` · ADR-0031 · TASK-0093 |
| **numeric pad** | A window of the desktop with three fields and the buttons of the grammar of an expression. A button and a typed character append the same text. An apply gives three numbers, and the desktop sends `CreateBox` or `Translate`; the command holds the numbers, never the text. | `Client.Core/Numeric/NumericPad.cs` · ADR-0032 · TASK-0094 |
| **expression** | The text of a field of the pad: numbers with the point as the decimal mark, `+ - * /`, a unary minus, parentheses, `pi` and `sqrt(...)`, 64 characters at most. The client evaluates it to one finite double. | `Client.Core/Numeric/Expression.cs` · ADR-0032 · TASK-0094 |
| **undo and redo** | The commands `Undo` and `Redo`. An `Undo` reverses the last step that is not undone; a `Redo` applies again the last undone step; a new step clears the redo list. Both go into the log and the document file, so an open rebuilds the history. Neither calls the backend. | `Design.Core/Commands/UndoCommandHandler.cs` · ADR-0031 · TASK-0093 |
| **document file** | The command log of one Document in JSON Lines, with the extension `.3de`: one header line with the format and the length unit, then one line for each log entry. The bus writes each line and flushes it to disk before the result of its command. An open applies each line through the bus of a new session. | `Design.Core/Persistence/` · ADR-0015, TASK-0091 |
| **length unit** | The one unit of each length of a Document, `Document.LengthUnit`. The millimetre (`mm`) is the only permitted unit; each number stays a double in that unit, and no code converts it. | `Design.Contracts/Document.cs` · ADR-0015, KD4 |
| **Seq** | Monotonic per-Document event sequence number on `EventRecord`; the cursor for replay/reconnect. Each event takes one, a rejection too. The reset snapshot gives the highest one as `seq`, and a client continues from `seq + 1`. | `Design.Contracts/EventRecord.cs` · ADR-0005, ADR-0020 |
| **document session** | The one serial boundary of one `Document`. It owns the Document, its backend, its command bus, its query bus and its event sink. A command, a query and a read of the Document enter one serial section, so a reader never sees a commit in the middle. Each host uses it. | `Design.Core/DocumentSession.cs` · ADR-0008 §6, ADR-0014 §3 · TASK-0034 |
| **surface library** | `Design.Api.Http`: the HTTP and WebSocket surface that a host mounts on a document session that the host owns, with `AddDesignSurface` and `MapDesignSurface`. Each host gets the same endpoints and the same address checks. The program `design-api-http` and the desktop host (TASK-0054) are hosts of it. | `Design.Api.Http/DesignSurface.cs` · ADR-0019 item 3 · TASK-0038 |

## Geometry

| Term | Meaning | Defined / decided |
|---|---|---|
| **BodyHandle** | Opaque identity for a geometry body (`Guid Id`). Deterministic from `CommandId` for single-body creates, so replay is byte-stable. | `Design.Contracts/BodyHandle.cs` · ADR-0001, ADR-0012 |
| **Body** | Document-side body projection (`BodyRecord` = `Handle` + `Kind`): handles + minimum metadata only; the backend owns the geometry data. | `Design.Contracts/BodyRecord.cs` · ADR-0012 §3 |
| **name and visibility of a body** | Two fields of a body record: a name of 1 to 128 UTF-16 units or none, and a flag that tells a client to draw the body. Commands change them; a hidden body is a body for each query and command. | `Design.Contracts/BodyRecord.cs` · ADR-0028 · TASK-0085 |
| **live body** | A body in `Document.Bodies`. A body is live from the command that creates it to the command that consumes it. A consumed body becomes live again only by an `Undo` of the step that consumed it (ADR-0031). `Translate` consumes its source, and `Subtract` consumes both operands. A command on a body that is not live gets `E-GEOM-BODY-NOT-FOUND`. The order of `Document.Bodies` is not the order of creation after a body is consumed; it is the same for the same commands, so a replay agrees, but a client must not read it as history. | `Design.Contracts/Document.cs` · ADR-0021 · TASK-0037, TASK-0058 |
| **sketch** | A 2D record on a datum plane: points, lines that reference two points, and constraints. Each item has the identifier of the command that adds it. The Document holds one record for each live sketch. | `Design.Contracts/Sketch/SketchRecord.cs` · ADR-0033 · TASK-0100 |
| **residual** | The value of a constraint at the current positions: zero when the positions satisfy it. `GetSketch` gives the residual of each constraint. | `Design.Core/Sketch/SketchConstraints.cs` · ADR-0033 item 3 |
| **solver** | The function that moves the points of a sketch so that each constraint has a residual within 1e-9. Each sketch command gives its record through it, so the Document holds the solved positions and the log holds the inputs only. When no solution exists, the record keeps the positions of the command, and `GetSketch` says "not solved". | `Design.Core/Sketch/SketchSolver.cs` · ADR-0035 · TASK-0102 |
| **free degree** | A direction in which a point of a sketch can move with no change of a residual. `GetSketch` gives their number as `freedom`: two for each point other than the origin, less the rank of the equations. A sketch with no free degree is fully constrained. | `Design.Core/Sketch/SketchSolver.cs` · ADR-0035 item 8 |
| **profile** | The closed loop of all the lines and arcs of a sketch, or one circle (ADR-0040): each point that a curve uses as an end is the end of exactly two curves, the curves form one cycle, no two curves that share no point cross or touch, and the area is not zero. The engine orders it counter-clockwise. A point with no curve does not count. | `Design.Core/Sketch/SketchProfile.cs` · ADR-0036 item 2 · TASK-0103 |
| **extrude** | The command that makes a solid of the profile of a solved sketch, by a signed distance along the normal of its datum. The log holds the identifier of the sketch and the distance, and no coordinate. The sketch stays live, and the body has the kind `Extrude`. | `Design.Core/Commands/ExtrudeCommandHandler.cs` · ADR-0036 · TASK-0103 |
| **geometry key** | The key of the solid of a body in the backend. A body keeps its handle for its life, and a rebuild gives it a new key, so an undo gives back the old key and the old solid with no call of the backend. Each read of a solid uses it. | `Design.Contracts/BodyRecord.cs` · ADR-0037 items 1 to 3 · TASK-0108 |
| **rebuild** | The new solid of each live extrude of a sketch after an edit of the sketch, made inside the sketch command. When the profile breaks, the body keeps its last solid and gets a **fault** (`W-SKETCH-REBUILD-FAILED`); a later edit that mends the profile clears it. | `Design.Core/Sketch/SketchRebuild.cs` · ADR-0037 items 5 to 7 · TASK-0108 |
| **IGeometryBackend** | The only kernel type a handler sees. Exposes `Capabilities` flags + `TryGet<T>()`; backends are caches, swapped by replay. | `Design.Contracts/Geometry/IGeometryBackend.cs` · ADR-0001, ADR-0012 |
| **capability (`TryGet<T>`)** | A typed geometry interface negotiated at runtime via `IGeometryBackend.TryGet<T>()` (e.g. `IMeshOps`, `IGeometryQuery`, `ITransformOps`, `IBooleanOps`, `ITessellationOps`); declared by `BackendCapabilities`. Returns null, never silently falls back. | `Design.Contracts/Geometry/` · ADR-0001 §1, ADR-0012 §1 (Amendment 1) |
| **tessellation** | The triangles of a body: `Positions` (x, y and z of each vertex, double precision) and `Indices` (three for each triangle, counter-clockwise when seen from outside). A presentation output of the query `GetTessellation`; it never enters a command, an event, the Document or the log. Only the native backend gives it. | `Design.Contracts/Geometry/Tessellation.cs` · ADR-0018 · TASK-0028 |

## Rendering

| Term | Meaning | Defined / decided |
|---|---|---|
| **draw list** | The draws of one frame: one record for each entity that has a mesh, with the mesh and its model-view matrix relative to the eye. The host fills it from the scene graph, and the Vulkan layer executes it with one direct draw for each record. | `Client.Core/Rendering/DrawList.cs` · ADR-0023 · TASK-0070 |
| **reversed depth** | The near plane gets depth 1 and the far plane depth 0, the depth buffer is cleared to 0, and a fragment with a greater depth wins. A float holds the most precision near 0, which this gives to the far range. | `Client.Core/Models/Camera.cs` · ADR-0023 |
| **body origin** | The `Origin` of an `Entity` in double precision: the centre of the box of the mesh of a body, around which the host narrows the mesh to float (ADR-0024 item 2). | `Client.Core/Models/Entity.cs` · ADR-0024 · TASK-0071 |
| **offscreen target** | A colour image and a depth image with their own render pass, and a copy of the colour to memory that the host reads. A device with no window draws into it. | `Client.Vulkan/OffscreenTarget.cs` · ADR-0025 · TASK-0076 |
| **presenter** | The presentation of a device to a window: the swapchain, the resources of each frame, the acquire and the present. A device with no window has none. | `Client.Vulkan/Presenter.cs` · ADR-0025 · TASK-0076 |
| **image test** | A test that draws a scene into an offscreen target and compares the picture by structure, with no reference picture. | `Client.App.Tests/` · ADR-0025 · TASK-0076 |
| **panel** | A window of the user interface inside the window of the desktop, drawn by Dear ImGui and the renderer of `Client.Vulkan/Ui/`. A pointer gesture that starts over a panel belongs to it. | `Client.App/Window/WindowFrame.cs` · ADR-0027 · TASK-0084 |
| **intent** | What the person asks for, with no kind of device: orbit, pan, zoom, select or cancel. The intent layer gives it from the samples of touch, pen, mouse and keyboard. | `Client.Core/Input/Intents.cs` · ADR-0026 · TASK-0082 |
| **sample** | One record of input with its kind of device, its device, its pointer, its position, its time and its phase; a wheel and a key have their own samples. The host collects the samples of one frame. | `Client.Core/Input/InputSamples.cs` · ADR-0026 |
| **map of gestures** | The setting of the client that gives each gesture (a drag, a pinch, a tap, a key) its action. | `Client.Core/Input/Intents.cs` · ADR-0026 |
| **relative to the eye** | Each position is moved by minus the eye of the camera in double precision before it is narrowed to float, so a body far from the origin of the engine keeps its detail. | `Client.Core/Rendering/SceneWalker.cs` · ADR-0023 |

## Concepts

| Term | Meaning | Defined / decided |
|---|---|---|
| **Replay** | Reconstructing an equivalent `Document` (+ backend state) by re-applying a log on a fresh backend. Equivalence holds modulo `Timestamp`/`DocumentId`. | `Design.Core/Replay.cs` · ADR-0005, ADR-0012 §2 |
| **projection** | Any state regenerable from the log — `Document.Bodies`, the event stream, render scene, snapshots. Losing a projection is recovery, not data loss. | concept · [CHARTER.md](CHARTER.md) promise 1 · ADR-0012 §3 |
| **design truth** | The authoritative, ordered, replayable command log (the `Document`) that every other piece of state is downstream of. Owned by `Design.*`. | concept · [CHARTER.md](CHARTER.md) promises 1 and 2 · ADR-0004 |
| **promise** | A rule of the charter that no change can break. There are ten, and each one has a number. Only the owner changes one. | [CHARTER.md](CHARTER.md) "Ten promises" · ADR-0288 |
| **limit** | A thing that the project does not do now, with its reason and the moment to read it again. Only the owner opens one. | [limits.md](limits.md) · ADR-0288 |
| **objective**, **anti-objective** | A numbered rule of the charter of 2026-09-20. The number stays valid in an old text, and a new text cites a promise or a limit. | [INDEX.md](INDEX.md), "The old documents" · ADR-0288 |
| **Demyr** | The name of the program since 2026-12-21. The window, the data folders and the exported files keep "3DEngine" until the owner orders the change. The projects have no name of the app (ADR-0294). | [fr/charte.md](fr/charte.md) |
| **client** | A program or a window that a person or an agent uses to read and to change the Document. | ADR-0294 |
| **host** | A program that owns a document session. A headless host has no window. | ADR-0019, ADR-0294 |
| **subscriber** | A program that listens to the stream of the events, for example an agent. | `Design.Api.Http/WebSockets/Subscriber.cs` · ADR-0294 |
| **the two kernels** | `Design.*` (design truth) and `Client.Core` (render state) — peers that never reference each other; render hosts own the projection from events. | [CLAUDE.md](../CLAUDE.md) "Authority diagram" · ADR-0009 |
| **Vulkan layer** | `Client.Vulkan` — the first-party GPU code. It draws render state and never sees design truth; only a host that draws references it. | `Client.Vulkan/` · ADR-0017 |
| **V1** | The label of the first six milestones, v0.1 to v0.6: the engine spine, the command-line host and the first gates. ADR-0001 to ADR-0015 use it. | [CURRENT-STATE.md](CURRENT-STATE.md) v0.6 |
| **V1.x** | The label of the milestones v0.7 to v0.15: the HTTP surface, the first geometry slice and the Manifold backend. | [CURRENT-STATE.md](CURRENT-STATE.md) v0.14 |
