---
id: 0251
title: The queue of the proposals is in the session layer, so a host with no surface shows a proposal
status: Accepted
topic: Agent, clients
date: 2026-12-18
supersedes: []
superseded-by: []
amends: ['0092']
amended-by: []
affects:
  - Engine.Core/Proposing/**
  - Engine.Api.Http/PersonContext.cs
  - Engine.Api.Http/EngineHost.cs
  - 3DEngine.App/QueueDesk.cs
  - 3DEngine.App/LocalSessionHost.cs
  - 3DEngine/HostedSession.cs
  - 3DEngine.Android/PhoneHost.cs
  - 3DEngine.ImageTests/PhoneProposalTests.cs
enforced-by: 3DEngine.ImageTests/PhoneProposalTests.cs
notes: Row P29, TASK-0567 (G12 item 6 A of 2026-12-06). The owner ordered autonomous work on 2026-12-18; the session took the recommended option for each choice and records the options here.
---

# ADR-0251 — The queue of the proposals is in the session layer, so a host with no surface shows a proposal

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0092 puts the queue of the proposals of an agent in the surface library (`Engine.Api.Http/Proposals.cs`). Item 8 says
that the phone has no HTTP surface (ADR-0019), so it shows no proposal. G12 item 6 A of the review of the roadmap of
2026-12-06 (ADR-0213 item 14) asks for row P29: the queue moves to the session layer of the host, and the surface reads it
there. The acceptance of the row: a test shows a proposal in the session of the phone host with no HTTP.

The queue reads only the session, its events and the forks of `Engine.Core/Preview`. It names no type of HTTP. One member
used the JSON options of the surface (`ApiJson.Options`) to compare the outputs of two results (`PreviewContent`).

The window reads the queue through `IProposalDesk` (ADR-0092 item 7). Only the desktop host (`HostedSession`) gives one,
because the application project does not reference the surface library. The phone runs `LocalSessionHost`.

On 2026-12-18 the owner ordered autonomous work on the roadmap and no design questions. The session took the recommended option
for each choice below and records the other options.

## Decision

1. **The place (choice C1, option A).** The queue (`Proposals`, its preview, `PreviewContent`) and its records (`Proposal`,
   `ProposedCommand`, `ProposalStates`, `ProposalReasons`, `ProposalAnswer`, `ProposalPreview`, `PreviewStates`, `KeptPreview`,
   `SelectionPath`, `EdgeFaces`) move to `Engine.Core/Proposing/`, namespace `Engine.Core.Proposing`. The members, the locks,
   the limits and the states do not change. The constructor, `Add` and `Withdraw` are public, because the surface is another
   assembly. No route calls `Accept` or `Reject`, so an agent still cannot accept its own proposal (ADR-0092 item 2). The outputs
   of two results compare as JSON text with one set of options of `Engine.Core` for both, so the comparison does not change.
   The surface keeps its routes, its wire records and `EngineHost.Proposals`.
2. **The host with no surface (choice C2, option A; amends ADR-0092 item 8).** `LocalSessionHost` keeps a queue on its session
   and its events, and gives the window `IProposalDesk`. The queue makes a preview on a fork when the host gives a factory of
   backends; the phone gives its factory, so the person sees the preview before the accept, as on the desktop. The host has no
   fork of an agent (`Working` is null) and no direct route (`AgentDirect` is false). The context of the person goes nowhere,
   because only a surface puts it on an event stream (ADR-0242 item 1). The host disposes its queue before it closes its session,
   as `EngineHost` does.
3. **One desk (choice C3, option A; amends ADR-0092 item 7).** The parts of the desk that read the queue (the cards, the accept,
   the reject, the preview) are in `3DEngine.App/QueueDesk.cs`. `HostedSession` and `LocalSessionHost` call them, so the window
   gets the same cards on each host.
4. **No source of proposals on the phone.** No agent reaches the phone: it has no surface and no other channel. Only a caller in
   the process adds a proposal (`Proposals.Add`). A later row gives the channel of an agent on the phone.

## Alternatives considered

- **C1 B: a new project for the queue.** It isolates the queue, but it adds a project, a reference for each host and a rule of
  the dependency gate for one folder.
- **C1 C: the queue in `3DEngine.App`.** The surface library cannot reference the application project (`CLAUDE.md`, the
  authority diagram), so the desktop would need two queues.
- **C2 B: a queue with no preview on the phone.** An accept then applies with no comparison (ADR-0188 item 5), so the person
  accepts a result that nobody showed. A fork costs work only when a proposal waits.
- **C3 B: one desk class for each host.** Two copies of the same mapping drift apart.

## Consequences

**Good:** the phone has the queue, the preview and the panel of the window for a proposal, with no HTTP. The surface and the
desktop behave as before. The window gets one desk on each host.

**Bad:**
- Nothing posts a proposal on the phone yet (item 4), so a person sees no proposal there in use.
- `Engine.Core` now holds a part of the host side: the queue and its threads. It references no HTTP type, and the dependency
  gate still holds.
- Thirteen ADRs got the new paths in their affects fields, with a line in their history.

## History

- 2026-12-18 · TASK-0567 · Accepted: the recommended option for C1 to C3, under the autonomous order of the owner of
  2026-12-18. Amends ADR-0092 items 7 and 8.
