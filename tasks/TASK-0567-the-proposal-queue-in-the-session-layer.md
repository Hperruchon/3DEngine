---
id: 0567
title: The queue of the proposals is in the session layer, so a host with no surface shows a proposal
status: Done
phase: P29
opened: 2026-12-18
depends-on: [0529, 0566]
governed-by: [0004, 0007, 0015, 0016, 0019, 0024, 0025, 0029, 0061, 0072, 0073, 0079, 0083, 0092, 0110, 0111, 0127, 0129, 0177, 0185, 0187, 0188, 0204, 0206, 0216, 0217, 0219, 0220, 0221, 0223, 0242, 0243, 0246, 0247, 0248, 0249, 0251]
writes:
  create:
    - tasks/TASK-0567-the-proposal-queue-in-the-session-layer.md
    - docs/adr/0251-the-proposal-queue-in-the-session-layer.md
    - Engine.Core/Proposing/Proposals.cs
    - Engine.Core/Proposing/Proposals.Preview.cs
    - Engine.Core/Proposing/PreviewContent.cs
    - Engine.Core/Proposing/SelectionPath.cs
    - 3DEngine.App/QueueDesk.cs
    - 3DEngine.ImageTests/PhoneProposalTests.cs
  modify:
    - tasks/TASK-0567-the-proposal-queue-in-the-session-layer.md
    - docs/adr/0251-the-proposal-queue-in-the-session-layer.md
    - Engine.Api.Http/Proposals.cs
    - Engine.Api.Http/Proposals.Preview.cs
    - Engine.Api.Http/PreviewContent.cs
    - Engine.Api.Http/PersonContext.cs
    - Engine.Api.Http/EngineHost.cs
    - Engine.Api.Http/AgentFork.cs
    - Engine.Api.Http/Endpoints/AgentForkEndpoint.cs
    - Engine.Api.Http/Endpoints/CommandsEndpoint.cs
    - Engine.Api.Http/Endpoints/ProposalsEndpoint.cs
    - 3DEngine/HostedSession.cs
    - 3DEngine.App/LocalSessionHost.cs
    - 3DEngine.Android/PhoneHost.cs
    - 3DEngine.ImageTests/AgentForkWindowTests.cs
    - 3DEngine.ImageTests/ProposalPreviewWindowTests.cs
    - 3DEngine.ImageTests/RejectReasonTests.cs
    - Engine.Tests/Assembly/SixpackScenarioTests.cs
    - Engine.Tests/Features/KeptBooleanTests.cs
    - Engine.Tests/Http/AgentForkTests.cs
    - Engine.Tests/Http/AgentRouteTests.cs
    - Engine.Tests/Http/PersonContextTests.cs
    - Engine.Tests/Http/ProposalAcceptTests.cs
    - Engine.Tests/Http/ProposalPreviewTests.cs
    - Engine.Tests/Http/ProposalsEndpointTests.cs
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/0110-a-proposal-shows-each-value-on-its-chip.md
    - docs/adr/0177-the-proposal-of-the-agent-on-the-sheet-page.md
    - docs/adr/0185-the-preview-of-a-proposal-on-a-fork.md
    - docs/adr/0187-the-preview-of-a-proposal-in-the-window.md
    - docs/adr/0188-the-accept-after-a-preview-and-the-group-in-the-log.md
    - docs/adr/0217-a-reason-with-a-reject.md
    - docs/adr/0220-the-fork-of-the-agent.md
    - docs/adr/0223-the-route-of-an-agent-to-its-fork.md
    - docs/adr/0242-the-context-of-the-person-and-the-targets-of-a-proposal.md
    - docs/adr/0243-the-window-sends-the-context-and-draws-the-targets.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0249-a-change-of-the-limits-of-a-joint.md
    - docs/adr/README.md
    - tasks/TASK-0326-the-agent-arc.md
    - tasks/TASK-0456-the-preview-of-a-proposal-on-a-fork.md
    - tasks/TASK-0463-the-accept-after-a-preview.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0567 — The queue of the proposals is in the session layer, so a host with no surface shows a proposal

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P29 (G12 item 6 A of 2026-12-06). The queue of the proposals is in the surface library, so the phone, which has no HTTP
surface (ADR-0092 item 8), cannot show a proposal. On 2026-12-18 the owner ordered autonomous work on the roadmap; the session
takes the recommended option for each choice and records the options in ADR-0251.

## Goal

The queue is in the session layer of the host, the surface reads it there, and the host of the phone gives the window a
proposal with no HTTP.

## Scope (in)

1. The move of the queue and its records to `Engine.Core/Proposing/` (ADR-0251 item 1).
2. The queue of `LocalSessionHost` and its desk (items 2 and 3).
3. The new paths in the affects fields of the ADRs that the moved code cites, and in the lists "create" of the three tasks
   that made the moved files (TASK-0326, TASK-0456, TASK-0463).

## Scope (out)

- A channel of an agent on the phone (item 4).
- A change of a route, a state, a limit or a lock of the queue.

## Acceptance criteria

- [x] The host of the phone shows a proposal with no HTTP: the card, the preview on a fork and the accept
      (`PhoneProposalTests.The_Host_Of_The_Phone_Shows_A_Proposal_With_No_Http`).
- [x] A reject on the phone applies nothing (`PhoneProposalTests.A_Reject_On_The_Phone_Applies_Nothing`).
- [x] Each test of the queue, the routes and the window passes with no change of an assertion.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, the project of the phone builds, and
      continuous integration passes.

## Outcome

Status: Done · v0.551

## Method

Mechanical: the move of three files and two records, a `using` in each file that names a moved type (found by the compiler, one
            file at a time), the parts of `HostedSession` that read the queue moved to `QueueDesk`, and the new paths in the
            affects fields that the citation gate named.
Judgement:  the place of the queue (`Engine.Core`, not a new project and not the application project), previews on the phone,
            and the comparison of the outputs with options of `Engine.Core` (ADR-0251, C1 to C3).
Weakest:    no agent posts on the phone, so the phone shows a proposal only in the test; the window of the phone ran in no
            test with a proposal, because the test reads the desk that the window reads.
Self-review: I read the whole diff before the commit. I found and corrected: a `using` that the first script added to files that
            name a moved type only in a string, and the order of the `using` lines.

## Progress

- 2026-12-18: opened after the review of 2026-12-18 (v0.550). The move, the desk of the host with no surface, two tests,
  ADR-0251 and ledger entry v0.551. Closed at v0.551.
- 2026-12-18: run 50292337492 of `1cfeee1b` passed on each job. TASK-0568 records it, because this task was Done in its commit.
