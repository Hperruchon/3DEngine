---
id: 0242
title: The context of the person and the targets of a proposal
status: Amended
topic: Agent, surface
date: 2026-12-14
supersedes: []
superseded-by: []
amends: ['0005', '0007', '0092']
amended-by: ['0243', '0248']
affects:
  - Engine.Api.Http/PersonContext.cs
  - Engine.Api.Http/EngineHost.cs
  - Engine.Api.Http/EngineSurface.cs
  - Engine.Api.Http/Json/ApiJson.cs
  - Engine.Api.Http/Endpoints/ContextEndpoint.cs
  - Engine.Api.Http/Endpoints/ProposalsEndpoint.cs
  - Engine.Core/Proposing/Proposals.cs
  - Engine.Api.Http/WebSockets/EventBroadcaster.cs
  - Engine.Tests/Http/PersonContextTests.cs
  - docs/guides/agent-loop.md
  - Engine.Core/Proposing/SelectionPath.cs
  - 3DEngine.App/LocalSessionHost.cs
enforced-by: Engine.Tests/Http/PersonContextTests.cs
notes: P23. ADR-0213 item 8 (the owner, 2026-12-05, Q4 A). The owner answered four questions on 2026-12-14.
---

# ADR-0242 — The context of the person and the targets of a proposal

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0213 item 8 (the owner, 2026-12-05, Q4 A) gives the context of the person to an agent. At each change of the selection the
window sends its host one message. The host keeps the last message only, puts a copy on the event stream, and gives it at
`GET /context`. The message never enters the Document, a command or the log. A proposal can name targets, and a proposal with
targets and no command is a question whose accept means "yes, this one". Row P23 of the roadmap is the surface of this decision;
row R39 is the window that sends the message and draws the targets.

On 2026-12-14 the owner said "Start P23" and answered four questions that ADR-0213 item 8 left open:

- **The stream.** "Last one at subscribe": a new or resumed subscriber gets the last context after its first frame.
- **The writer.** "Also PUT /context": a client of the person can send the message over HTTP too, not only the window of the host
  in its process. The surface has no identity of a client, so an agent can also send one.
- **The targets.** "Check at the post": each target must name a live body, and a face and an edge that the Document has now.
- **The question.** "Close as accepted": the accept of a question needs no preview, applies nothing and closes it as accepted.

## Decision

1. **The message (amends ADR-0007).** A context message holds:
   - `selection`: the path of the selection, a body with a face and an edge of it, or null. A face is a `DatumReference`, the
     reference of `GetFaces` and `GetFaceAt`. An edge is the pair of the faces that meet at it, as `GetFaces` gives it.
   - `focus`: the body of the focus (ADR-0101), or null;
   - `hidden`: the hidden bodies, at most 1024;
   - `view`: the direction from the eye to the target, a vector of length 1 in the Document, or null;
   - `tool`: the name of the active tool, 1 to 64 characters with no control character, or null;
   - `proposal`: the identifier of the proposal that the client shows, or null.

   The window of the host gives it to `EngineHost.SetContext`, and `PUT /context` calls the same. The host checks the form only,
   and does not read the Document: the message is a copy of the state of the client at its send, and a body can go before the
   message arrives. A refused message gives HTTP 400 with `E-API-BAD-REQUEST`, and the host keeps the last message. A member that
   the message does not name is refused, also in a reference of a face. The host keeps the last message only, and no history.
   `GET /context` gives `{ "context": message }`, with null before the first message. The message never enters the Document, a
   command or the log, so a replay is the same with or without it. The selection stays a state of the client: the message is a
   copy that the client sends, and no client reads the state of another client. This amends ADR-0007, which put a shared
   selection after V2. The phone has no HTTP surface (ADR-0092 item 8), so it sends no message.
2. **The stream (amends ADR-0005 sections 5 and 7).** Each new message goes to each subscriber as a frame
   `{ "kind": "context", "context": message }`. The frame has no `seq`, as a heartbeat has none, because the log does not hold
   it; a client does not count it in the check of the gaps of section 5. A new subscriber gets the last message after its
   `subscription.reset` or after its `subscription.resume` and the replay, and no older message. A resume keeps one slot of the
   queue for it, so a replay that fills the queue gives a reset. The last message and the list of the subscribers have one lock,
   so a subscriber gets a new message either in its handshake or live, never twice and never not at all. The frame is a frame of
   the runtime, as `heartbeat` and `subscription.*` are (section 7), not an event of the Document: `Engine.Contracts` and the
   schema of the events do not change.
3. **The targets (amends ADR-0092 items 2 and 4).** `POST /proposals` takes `targets`, a list of 1 to 16 paths with the form of
   item 1. The post checks each target: the form of item 1, a live body, and a face and an edge that `GetFaces` of the body gives
   now (an edge in either order of its faces). A target with no face and no edge needs only a live body, so a mesh body can be a
   target. A refused target gives HTTP 400 with `E-API-BAD-REQUEST`, the text `targets[i]: …` and the index `i`. A proposal gives
   its targets in `targets`, empty for none. A proposal with targets has from 0 to 16 envelopes; a proposal with no target keeps
   from 1 to 16. ADR-0248 item 1: `POST /fork/review` takes the same targets, with the same checks.
4. **The question (amends ADR-0092 item 6).** A proposal with targets and no command is a question. Its accept needs no preview,
   applies nothing, and closes the proposal as `accepted` with no result, so an agent reads "yes, this one" at
   `GET /proposals/{id}`. A reject keeps the answer of the person (ADR-0217). The window shows a question from R39; until then it
   shows "0 commands".
5. **The guide.** The guide for an agent says how to read the context and how to ask a question, with an example that its test
   runs.

## Consequences

- An agent knows which piece the person looks at, and can ask "is this the piece?" before it changes anything.
- An agent can send a context too, because the surface has no identity of a client. The owner took this; a context is a hint,
  and only the person accepts a proposal.
- The window sends nothing until R39, so the context is null in the desktop until then, except after a `PUT /context`.

## Alternatives considered

- **Only new changes on the stream.** The owner chose the last one at subscribe, so an agent that connects late knows the
  selection at once.
- **The host only, with no HTTP route.** The owner chose `PUT /context` too.
- **Only the body of a target checked.** The owner chose the check of each face and edge at the post.
- **A new state "confirmed" for a question.** The owner chose "accepted", which an agent already reads.
- **The context in the log.** A selection is not design truth (ADR-0007), and a replay must not depend on it.

## History

- 2026-12-14 · TASK-0555 · Accepted.
- 2026-12-15 · TASK-0556 · ADR-0243 amends item 1: the desktop window sends the context through its host on each change and at
  the end of an orbit, never once for each frame.
- 2026-12-17 · TASK-0562 · ADR-0248 item 1 amends item 3: the review of a fork takes the same targets.
- 2026-12-18 · TASK-0567 · No decision changes. ADR-0251 moves the queue of the proposals to `Engine.Core/Proposing/` and the
  parts of the desk that read it to `3DEngine.App/QueueDesk.cs`, and the affects field names the new files.
