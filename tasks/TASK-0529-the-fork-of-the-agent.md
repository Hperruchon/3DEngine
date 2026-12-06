---
id: 0529
title: The fork of the agent
status: Done
phase: P27
opened: 2026-12-06
depends-on: [0527, 0523]
governed-by: [0004, 0007, 0013, 0015, 0016, 0019, 0024, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0093, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0120, 0124, 0127, 0129, 0130, 0131, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0152, 0153, 0155, 0158, 0159, 0160, 0161, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0178, 0179, 0184, 0185, 0187, 0188, 0193, 0195, 0197, 0198, 0199, 0200, 0201, 0202, 0211, 0212, 0215, 0216, 0217, 0218, 0220]
writes:
  create:
    - tasks/TASK-0529-the-fork-of-the-agent.md
    - docs/adr/0220-the-fork-of-the-agent.md
    - Engine.Api.Http/AgentFork.cs
    - Engine.Api.Http/Endpoints/AgentForkEndpoint.cs
    - Engine.Tests/Http/AgentForkTests.cs
    - 3DEngine.ImageTests/AgentForkWindowTests.cs
  modify:
    - tasks/TASK-0529-the-fork-of-the-agent.md
    - docs/adr/0220-the-fork-of-the-agent.md
    - Engine.Api.Http/AgentFork.cs
    - Engine.Api.Http/Endpoints/AgentForkEndpoint.cs
    - Engine.Tests/Http/AgentForkTests.cs
    - 3DEngine.ImageTests/AgentForkWindowTests.cs
    - Engine.Core/Preview/DocumentFork.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Api.Http/Endpoints/ProposalsEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Api.Http/EngineHost.cs
    - Engine.Api.Http/EngineSurface.cs
    - 3DEngine/HostedSession.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Proposal.cs
    - 3DEngine.App/Ui/DesktopUi.Fixed.cs
    - 3DEngine.ImageTests/AcceptConsequenceTests.cs
    - Engine.Tests/Assembly/SixpackScenarioTests.cs
    - docs/guides/agent-loop.md
    - docs/diagnostics.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/0185-the-preview-of-a-proposal-on-a-fork.md
    - docs/adr/README.md
    - docs/roadmap.md
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0529 — The fork of the agent

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P27 of `docs/roadmap.md`. On 2026-12-06 the owner answered G2 A and G12 A of the review of the roadmap by five agents with
no earlier context (ADR-0213 item 14): the agent gets a fork of the Document that stays open, its log since the base is the
proposal, and the task measures the time of the replay at each commit of the person. The fork replaces the draft of ADR-0214
item 5. A first branch built the draft (`p27-agent-draft`, commit `513f98fe`, not merged) before the answer reached `main`.
The owner then said "Start new P27". P25 is first in the lane of the agent, but it changes the contract and waits for the
owner, so this row comes first.

## Goal

An agent works on a long task on its own fork, checks it with queries, and asks the person for one review; the person accepts
the whole change in one step.

## Scope (in)

1. The fork of an agent in the surface library: the routes `/fork`, `/fork/commands`, `/fork/queries` and `/fork/review`, and
   the public `DocumentFork.Open` and `DocumentFork.Close` in `Engine.Core` (ADR-0220 items 1 and 2).
2. The replay at each commit of the person, the cut at a command that no longer applies, and the measure on the shelf and on
   the SIXpack, with a limit (item 3).
3. The bound of 256 commands, the group of the fork that makes the bus refuse `Undo` and `Redo`, and the four new codes
   (items 1 and 4).
4. The review as one proposal, and the word "AGENT IS WORKING · n commands" in the window (item 5), from the draft branch.
5. A section of the guide for an agent with examples that a test runs, ADR-0220, the history of ADR-0092 and ADR-0185, the
   roadmap and the ledger.

## Scope (out)

- The route of `POST /commands` of the desktop to the fork (P17b).
- A fork from a checkpoint: the measure passes the limit.
- An `Undo` on the fork, and a fork for each agent.

## Acceptance criteria

- [x] An agent builds a change of 40 commands on its fork of the shelf, checks it with queries, and the person accepts it in
      one step; one `Undo` takes it back.
- [x] A commit of the person makes the fork apply its commands again, and a command that no longer applies gives
      `failedIndex`.
- [x] The time of one replay with 40 commands is measured on the shelf and on the SIXpack, and is under the limit of ADR-0220.
- [x] The window says "AGENT IS WORKING · n commands" with no arc and no dim, and the longest word lies on no text and no panel.
- [x] The guide shows the fork, and its examples run.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided the fork, its log as the proposal, the replay at each commit of the person, the measure and the limit before
a checkpoint (G2 A, G12 A). The session chose the routes, the four codes, the bound of 256 commands, the refusal of `Undo`,
the limit of 2 seconds, the worker of the replay, and the word of the draft branch. The owner can change them.

## Outcome

Status: Done · commit (the merge of the branch p27-agent-fork) · v0.513

## Method

Mechanical: the fork of ADR-0185, the checks of an envelope of ADR-0092, the word of the draft branch.
Judgement:  the worker of the replay; a command with no expected version; no `Undo`; the limit.
Weakest:    one fork for each host; after a reject the word comes back only at the next request or commit (ADR-0220).
Self-review: the session read its own diff. A replay that a request stopped left the fork marked as current, and the stop
             of the host freed a token that a late request reads; both are corrected (Progress).

## Progress

- 2026-12-06: the measure, one run of a Debug build on the computer of the owner, the native backend: one replay with 40
  commands of the agent takes 2 ms on the shelf (58 entries in the log) and 10 ms on the SIXpack (69 entries). The SIXpack
  files came from the archive in the folder `Downloads` of the owner, extracted to the scratchpad of the session; no file enters
  the repository.
- 2026-12-06: eleven injections, each restored from its saved text. Each made a test fail: no strip of the expected version, no
  limit of 256, no cut at a failed command, a reject that keeps the review, an accept that keeps the commands, a commit that
  does not mark the fork, a count in review, a command to the Document of the person, an `Undo` on the fork, no word in the
  window, and a dim while the agent works. The first form of two of them did not build or passed: the cut needed another
  form, and the test of the accept now also checks `failedIndex` and `dropped`.
- 2026-12-06: the script of the injections restored each source but built only before each run, so the test binary still held
  the last injection, and the guide test failed with `E-API-PROPOSAL-COMMAND-KNOWN`. A trace and a clean build showed it; the
  guide test then passed three times.
- 2026-12-06: three gates failed in the first run of the whole `Engine.Tests`. The gate of ADR-0016 refused the names "Undo"
  and "Redo" in the endpoint: the fork now gives each command its group, and the bus refuses an `Undo` and a `Redo` with
  `E-CMD-GROUP-MOVE` (ADR-0188 item 4). The gate of the field `affects` refused citations of ADR-0092, ADR-0185 and ADR-0188
  in the new files, which now cite ADR-0220 only. The field `governed-by` now holds the list that its gate computes.
  The three injections that the change touched ran again, and each made a test fail; the script now builds again after the
  last restore.
- 2026-12-06: the session read its own diff. A replay that a request stopped set the fork current and left it at the old
  base; the fork is now behind again after a stop. `Dispose` freed the token of the stop, which a late request reads; it no
  longer frees it. No test covers the stopped replay: the stop of a request inside a replay of 10 ms is not repeatable.
- 2026-12-06: run 47707944412 of `52d3a47e` passed each of its 7 jobs in attempt 1, with the comparison of the determinism
  hashes. Closed at v0.513.
