---
id: 0277
title: A command that does not commit releases each solid that its handler made
status: Accepted
topic: Geometry, command bus
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Engine.Contracts/Geometry/IGeometryBackend.cs
  - Engine.Core/CommandBus.cs
  - Engine.Core/Geometry/RecordingBackend.cs
  - Engine.Core/Geometry/InProcessMeshBackend.cs
  - Engine.Core/Geometry/NullGeometryBackend.cs
  - Engine.Geometry.Manifold/ManifoldGeometryBackend.cs
enforced-by: Engine.Tests/Commands/ReleaseOnFailureTests.cs
notes: Phase P0.249, TASK-0617. Finding E21 of the codebase review of 2026-10-04 (R-0033). The owner, 2026-12-20, Q3 A.
---

# ADR-0277 — A command that does not commit releases each solid that its handler made

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A command handler makes its solids in the backend before the bus commits the command. When the handler then rejects the
command, or throws, or the bus refuses the result, the Document does not change, but the backend keeps the new solids (finding
E21 of the codebase review of 2026-10-04, R-0033). The backend of the session then differs from the backend of a replay
(ADR-0012 section 2), the native memory stays until the end of the session, and the same command is refused with
`E-GEOM-NATIVE-OP`, because the handle of its result is in use. `IGeometryBackend` had no way to free one solid.

The owner chose on 2026-12-20 (answer Q3 A) a release method on `IGeometryBackend`, with an ADR, and a release by the session
of each solid of a handler that fails. This is a change of the public shape of `Engine.Contracts`; the answer of the owner
approves it.

## Decision

1. **The release.** `IGeometryBackend.Release(BodyHandle handle)` frees the solid or the mesh under the handle and forgets the
   handle. A handle that the backend does not hold changes nothing, and the method must not throw. The native backend disposes
   the native solid; the managed backend removes its box or mesh; the null backend holds nothing.
2. **The view of the bus.** For each command the bus gives the handler a `RecordingBackend`, a view of its backend. Each
   operation that makes a solid (a first parameter `BodyHandle` and no value) goes to the backend, and on success the view
   records its handle. Each other capability is the capability of the backend. `ReleaseOnFailureTests` holds that the view
   implements each interface of `Engine.Contracts.Geometry` with such an operation.
3. **The release by the bus.** When the command does not commit, the bus frees each recorded handle, the last one first: on a
   rejection by the handler, a cancellation, a refusal of the bus after the handler (an instance consumed, a failed write of
   the log), and an exception that leaves the bus. From the call of the commit or of the move of the history on, the solids
   stay.
4. **No change of the log.** The log, the events and the replay do not change. A replay applies each entry through the same
   bus, so it releases the same solids.

## Alternatives considered

- **A mark and a release of each solid after the mark, in the backend.** It needs two methods of the contract and a journal in
  each backend.
- **A release in each handler.** Each of about 40 handlers would need its own path of failure, and a handler that throws has
  none.
- **A list of all handles of the backend.** The bus could compare the lists before and after the handler, but each command
  would read each handle.

## Consequences

**Good:** after a failed command the backend holds the solids of the Document only, and the same command can come again. The
native memory of a failed command is free at once.

**Bad:** each backend must implement `Release`, also a test backend. A new interface of the backend that makes a solid must be
recorded by the view; the test fails until it is.

## History

- 2026-12-20 · TASK-0617 · Accepted, by the answer Q3 A of the owner.
