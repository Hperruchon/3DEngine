---
id: 0274
title: A client reads the origin of a body from GetBodyInfo, GetBodies and the snapshot
status: Accepted
topic: Queries, events
date: 2026-12-19
supersedes: []
superseded-by: []
amends: ['0227']
amended-by: []
affects:
  - Design.Core/Queries/GetBodyInfoQuery.cs
  - Design.Core/Queries/GetBodyInfoQueryHandler.cs
  - Design.Core/Queries/GetBodiesQueryHandler.cs
  - Design.Api.Http/WebSockets/WireMessage.cs
  - Design.Tests/Commands/BodyNameAndVisibilityTests.cs
  - Design.Tests/Queries/DocumentListQueryTests.cs
enforced-by: Design.Tests/Commands/BodyNameAndVisibilityTests.cs
notes: Phase P0.240, TASK-0607. Finding E274 (low) of the codebase review of 2026-12-06 offered two corrections; the session took the first, which the review gave first.
---

# ADR-0274 — A client reads the origin of a body from GetBodyInfo, GetBodies and the snapshot

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0227 item 5 gives a body the optional origin, the first body of its chain of consumers, and says that a client shows an
unnamed body by its origin and orders the bodies by it. Only `body.created` gave the origin to a client. A client after
`subscription.reset`, or one that reads `GetBodies` first, could not show a body of a `Translate` or a boolean as the window
does (finding E274). No field of `Design.Contracts` changes: `BodyOrigin` is there since ADR-0227.

## Decision

1. **The queries.** `BodyInfo`, the result of `GetBodyInfo` and each item of `GetBodies`, gets the optional last member `Origin`,
   the `BodyOrigin` of the record, or null.
2. **The snapshot.** Each body of the snapshot of a subscription (ADR-0012 §6) gets the optional member `origin`, an object with
   `id` and `kind`, or null, as `body.created` gives it.
3. **The window.** The window reads the record in the process, as before. ADR-0223 item 5 gives the window no read that the
   surface does not give; the surface now gives the origin, so that read of the window has a match on the surface.

## Alternatives considered

- **Record the limit in ADR-0227.** A client would then show a body by its own kind after a reset, and the order of the bodies
  would change at a reset. This keeps the fault that the finding names.

## Consequences

**Good:** a client shows the same names and the same order after a reset as after the events from the start.

**Bad:** a test that compares a whole `BodyInfo` of a moved or a cut body names its origin too; two tests changed.

## History

- 2026-12-19 · TASK-0607 · Accepted. Amends ADR-0227 item 5.
