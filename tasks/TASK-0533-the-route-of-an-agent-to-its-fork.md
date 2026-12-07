---
id: 0533
title: The route of an agent to its fork
status: Done
phase: P17b
opened: 2026-12-07
depends-on: [0529, 0523]
governed-by: [0004, 0007, 0013, 0015, 0016, 0018, 0019, 0024, 0025, 0027, 0029, 0030, 0032, 0034, 0061, 0072, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0090, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0120, 0124, 0127, 0129, 0130, 0131, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0152, 0153, 0155, 0158, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0179, 0184, 0185, 0187, 0188, 0193, 0195, 0197, 0198, 0199, 0200, 0201, 0202, 0204, 0211, 0212, 0215, 0217, 0218, 0219, 0220, 0221, 0222, 0223]
writes:
  create:
    - tasks/TASK-0533-the-route-of-an-agent-to-its-fork.md
    - docs/adr/0223-the-route-of-an-agent-to-its-fork.md
    - Engine.Tests/Http/AgentRouteTests.cs
    - 3DEngine.ImageTests/AgentRouteWindowTests.cs
  modify:
    - tasks/TASK-0533-the-route-of-an-agent-to-its-fork.md
    - docs/adr/0223-the-route-of-an-agent-to-its-fork.md
    - Engine.Tests/Http/AgentRouteTests.cs
    - 3DEngine.ImageTests/AgentRouteWindowTests.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Api.Http/EngineHost.cs
    - Engine.Api.Http/AgentFork.cs
    - Engine.Api.Http/Endpoints/CommandsEndpoint.cs
    - Engine.Api.Http/Endpoints/QueriesEndpoint.cs
    - Engine.Api.Http/Endpoints/DocumentEndpoint.cs
    - Engine.Api.Http/Endpoints/AgentForkEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - 3DEngine/DesktopSurface.cs
    - 3DEngine/DesktopSession.cs
    - 3DEngine/DesktopEngineHost.cs
    - 3DEngine/HostedSession.cs
    - 3DEngine/Documentation/Running.md
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Proposal.cs
    - 3DEngine.ImageTests/ProjectPathTests.cs
    - 3DEngine.ImageTests/StlOpenTests.cs
    - Engine.Tests/Guides/AgentGuideExamplesTests.cs
    - docs/guides/agent-loop.md
    - docs/diagnostics.md
    - docs/adr/0019-hybrid-deployment-topology.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/0214-the-interaction-of-the-person-and-the-agent.md
    - docs/adr/0220-the-fork-of-the-agent.md
    - docs/adr/README.md
    - docs/roadmap.md
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0533 — The route of an agent to its fork

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P17b of `docs/roadmap.md`. On 2026-12-05 the owner took Q1 A of ADR-0214: one door, a write policy of the desktop, and a
start option with the word "AGENT CHANGES DIRECTLY". On 2026-12-06 the owner took G2 A (ADR-0213 item 14): the commands of an
agent go to its fork (row P27, ADR-0220) in place of the refusal of ADR-0214 item 1. P27 merged at v0.513. On 2026-12-07 the
owner said "Start P17b". P25 is first in the lane of the agent, but it changes the contract and waits for the owner.

## Goal

An agent that sends `POST /commands` to the desktop changes its fork and never the Document of the person; the change shows as
the proposal of the fork, and only the accept of the person applies it.

## Scope (in)

1. The write policy `EngineHost.CommandsToFork`: `POST /commands` goes to the fork and opens it at the first command (ADR-0223
   item 1).
2. Where a query of the agent goes (item 2), and where `POST /document/open` and `POST /document/save` go, with the new code
   `E-API-PERSON-ONLY` (item 3).
3. The setting `Desktop:AgentDirect` and the word "AGENT CHANGES DIRECTLY" in the top bar (item 4, ADR-0214 item 1).
4. The guide: the route, the rule that an edit of the person is intent (ADR-0214 item 2), and examples that a test runs on a host
   with the policy of the desktop.
5. ADR-0223, the history of ADR-0019, ADR-0092, ADR-0214 and ADR-0220, the roadmap and the ledger.

## Scope (out)

- A route for a query of the Document of the person while the fork is open (ADR-0223, "Consequences").
- A fork for each agent, and an `Undo` on the fork (ADR-0220).
- A change of the text of the charter: the line "No consumer has a privilege" stays true (ADR-0223 item 5).

## Acceptance criteria

- [x] An agent sends `POST /commands` to the desktop, the Document of the person does not change, and the change shows as the
      proposal of the fork.
- [x] `POST /queries` reads the fork while one is open, and the Document of the person with no fork.
- [x] An open and a save of an agent on the desktop give `E-API-PERSON-ONLY`, and `engine-api-http` keeps its direct commands.
- [x] The setting `Desktop:AgentDirect` gives a direct run, the top bar says "AGENT CHANGES DIRECTLY", and the word lies on no
      text and no panel.
- [x] The guide gives the route and the rule of intent, and its examples run.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided the route to the fork (G2 A), the one door, the start option and its word (Q1 A), and the rule of intent
(ADR-0214 item 2). The session chose that a query reads the fork while one is open, that the first command opens the fork, that
the desktop refuses an open and a save of an agent with a new code, and that the word of a direct run is amber. The owner can
change them.

## Outcome

Status: Done · commit (the merge of the branch p17b-agent-route) · v0.517

## Method

Mechanical: the routes of the fork of ADR-0220, the settings of the desktop, the word of P27.
Judgement:  a query reads the fork; a save is refused; the first command opens the fork.
Weakest:    while its fork is open, an agent reads the Document of the person with no query (ADR-0223).
Self-review: the session read its own diff. It found no fault. A command with a name that no handler knows also opens the
             fork, so the window shows "AGENT IS WORKING · 0 commands"; ADR-0223 item 1 says that the first command opens it.

## Progress

- 2026-12-07: eleven injections, each restored from its saved text. Each made a named test fail: a command to the Document of
  the person, an unknown name to the Document of the person, a query to the Document of the person, a save of an agent, an
  open of an agent, a policy on a host with no fork, no open at the first command, the desktop with no policy, no refusal of a
  setting that is not true or false, no word of a direct run, and the word of a direct run before "AGENT IS WORKING".
- 2026-12-07: two tests of the desktop used the save and the open of an agent: `ProjectPathTests` (finding E197) and
  `StlOpenTests` (finding V125). They now start the desktop with the setting `Desktop:AgentDirect`, so each still tests its
  path and not the new refusal. The guide test gives its host the policy of the desktop; its example of the Document of the
  person in section 13 now reads `GET /document`, because `POST /queries` reads the fork.
- 2026-12-07: run 47765621836 of `bb3dc6ea` passed each of its 7 jobs in attempt 1, with the comparison of the determinism
  hashes. Closed at v0.517.
