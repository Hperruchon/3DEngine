---
id: 0555
title: The context of the person and the targets of a proposal
status: Done
phase: P23
opened: 2026-12-14
depends-on: [0554]
governed-by: [0005, 0010, 0015, 0016, 0019, 0020, 0024, 0030, 0083, 0092, 0111, 0127, 0159, 0160, 0161, 0185, 0187, 0188, 0211, 0217, 0220, 0223, 0239, 0240, 0242]
writes:
  create:
    - tasks/TASK-0555-the-context-of-the-person-and-the-targets-of-a-proposal.md
    - docs/adr/0242-the-context-of-the-person-and-the-targets-of-a-proposal.md
    - Engine.Api.Http/PersonContext.cs
    - Engine.Api.Http/Endpoints/ContextEndpoint.cs
    - Engine.Tests/Http/PersonContextTests.cs
  modify:
    - tasks/TASK-0555-the-context-of-the-person-and-the-targets-of-a-proposal.md
    - docs/adr/0242-the-context-of-the-person-and-the-targets-of-a-proposal.md
    - docs/adr/0005-event-stream-and-replay.md
    - docs/adr/0007-ui-ephemeral-state-boundary.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/README.md
    - docs/guides/agent-loop.md
    - Engine.Api.Http/PersonContext.cs
    - Engine.Api.Http/EngineHost.cs
    - Engine.Api.Http/EngineSurface.cs
    - Engine.Api.Http/Json/ApiJson.cs
    - Engine.Api.Http/Endpoints/ContextEndpoint.cs
    - Engine.Api.Http/Endpoints/ProposalsEndpoint.cs
    - Engine.Api.Http/Proposals.cs
    - Engine.Api.Http/WebSockets/EventBroadcaster.cs
    - Engine.Tests/Http/PersonContextTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0555 — The context of the person and the targets of a proposal

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0213 item 8 (the owner, 2026-12-05, Q4 A) gives an agent the context of the person and the targets of a proposal. Row P23
is the surface of it; row R39 is the window. On 2026-12-14 the owner said "Start P23" and answered four questions (ADR-0242,
"Context").

## Goal

An agent reads what the person looks at, and asks the person "is this the piece?" before it changes anything.

## Scope (in)

1. The context message, `EngineHost.SetContext`, `GET /context` and `PUT /context` (ADR-0242 item 1).
2. The context frame on the event stream, with the last one at subscribe (item 2).
3. The targets of a proposal, checked at the post (item 3).
4. The question: a proposal with targets and no command, whose accept applies nothing (item 4).
5. The guide for an agent (item 5).

## Scope (out)

- The window that sends the context and draws the targets in amber (R39).
- An identity of a client on the surface.

## Acceptance criteria

- [x] `GET /context` gives null, then the last message only; `PUT /context` and `EngineHost.SetContext` replace it; the log
      does not change.
- [x] A message with a bad form gives HTTP 400 and keeps the last message.
- [x] A subscriber gets the last context after its reset or resume and each new one live, with no `seq`; a resume with no room
      for the context gives a reset.
- [x] Each target names a live body, and a face and an edge that the Document has now; a refused target gives HTTP 400 with
      its index.
- [x] The accept of a question applies nothing and closes it as accepted.
- [x] The example of the guide runs.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49313354660).

## Decisions

The owner took the four answers of ADR-0242, "Context", on 2026-12-14. The session chose: the form of the message and of a
target (the path of a selection, with the faces of an edge); the limits of 1024 hidden bodies and of a name of 64 characters;
the check of the form only for a context; the answer `{ "context": … }` of both routes. The owner can change these choices.

## Method

Mechanical: the history lines and the index rows of ADR-0005, 0007 and 0092; the count of the tests.
Judgement:  the lock of the last context with the list of the subscribers; the slot of the queue for the context at a resume;
            the check of a face and an edge with `GetFaces`.
Weakest:    no window sends a context yet (R39), so the tests send it with `PUT /context` and `EngineHost.SetContext` only.
            The post checks the targets before it adds the proposal, so a commit between the two can remove a target body;
            the window then draws no body for that target.
Self-review: the diff of the code, the tests, ADR-0242 and the guide. The context frame enters the queue of each subscriber
            under the lock of the broadcaster, so two contexts keep their order. The check of a face and an edge runs the
            query GetFaces outside the read of the post, because a query cannot run inside a read. Open finding P1 of the
            broadcaster stays: its correction changes the order of the handshake (TASK-0034, R-0027).

## Progress

- 2026-12-14: opened. The owner said "Start P23" and answered four questions.
- 2026-12-14: run 49313354660 of `290db792` passed each of its 7 jobs in attempt 1. Done at v0.539.
