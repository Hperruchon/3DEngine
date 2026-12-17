---
id: 0562
title: The targets of the review of a fork
status: Done
phase: R45
opened: 2026-12-17
depends-on: [0561]
governed-by: [0016, 0019, 0025, 0092, 0111, 0185, 0220, 0223, 0239, 0240, 0242, 0247, 0248]
writes:
  create:
    - tasks/TASK-0562-the-targets-of-the-review-of-a-fork.md
    - docs/adr/0248-the-targets-of-the-review-of-a-fork.md
  modify:
    - tasks/TASK-0562-the-targets-of-the-review-of-a-fork.md
    - docs/adr/0248-the-targets-of-the-review-of-a-fork.md
    - docs/adr/0220-the-fork-of-the-agent.md
    - docs/adr/0242-the-context-of-the-person-and-the-targets-of-a-proposal.md
    - docs/adr/README.md
    - Engine.Api.Http/AgentFork.cs
    - Engine.Api.Http/Endpoints/AgentForkEndpoint.cs
    - Engine.Api.Http/Endpoints/ProposalsEndpoint.cs
    - Engine.Tests/Http/AgentForkTests.cs
    - 3DEngine.ImageTests/ShelfLoopWindowTests.cs
    - docs/guides/agent-loop.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0562 — The targets of the review of a fork

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The run of R45 of 2026-12-17 (TASK-0561) failed at step 3 of example 4: the agent removed "Fond" on its fork, and the review of
the fork could not name "Fond" as a target, so the window drew no amber target (R-0099). On 2026-12-17 the owner chose "Fork
review targets" (ADR-0248, "Context"). Under the answer "Small in R45, else row" of ADR-0247, the gap goes into R45.

## Goal

`POST /fork/review` takes the targets of a proposal, so an agent on its fork names the piece of the person in amber.

## Scope (in)

1. `targets` in the body of `POST /fork/review`, with the form and the checks of `POST /proposals` (ADR-0248 item 1).
2. The guide for an agent, section 13 (item 2).
3. Example 4 of `ShelfLoopWindowTests` on the fork, as the guide tells a real agent.
4. The close of R-0099.

## Scope (out)

- The close of R45. It needs a new run of example 4 in the window on a desktop built from this change.
- R-0100 and R-0101.
- A target that only the fork holds. The window draws targets on the Document of the person.

## Acceptance criteria

- [x] A review with a target of a live body of the Document gives a proposal with that target; a review with no target gives an
      empty list (`AgentForkTests.A_Review_Names_Its_Targets_From_The_Document_Of_The_Person`).
- [x] A review with 0 or 17 targets, with a body that only the fork holds, or with a member that a path does not name gives HTTP
      400 with `targets[i]`, and the fork stays `working` (same test).
- [x] Example 4 of `ShelfLoopWindowTests` removes the selected panel on the fork, and the card of the review names it as the target.
- [x] An injection for each new rule makes a named test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes
      (run 50040310213).

## Progress

- 2026-12-17: opened. The owner chose "Fork review targets" for R-0099.
- 2026-12-17: run 50040310213 of `4946e81f` passed each of its 7 jobs in attempt 1. The owner said "Merge after green". The task
  merges at v0.546 as Active, as TASK-0560 and TASK-0561: a Done task of the phase R45 marks the row done.
- 2026-12-17: Done at v0.547. The owner accepted the run of the four examples ("Accept, close R45"), and TASK-0563
  closes the row.

## Method

Mechanical: the body of the review, the call of the functions of the targets of a proposal, the history lines, the index row,
            the guide text, the close of R-0099.
Judgement:  the check reads the Document of the person and not the fork, because the window draws the targets on the Document;
            the shelf test of example 4 now takes the path of the guide (the fork), so the test and the run sheet agree; the
            `affects` field of ADR-0248 holds the route and its test only, so the two Active tasks of R45 need no new ADR.
Weakest:    a commit of the person between the check and the review can remove a target, as for a proposal; no test covers it.
Self-review: a review agent that did not write the change read the code diff. It found no bug and three small points. The task
            took one: the fourth case of the test reads "targets[1]: Malformed target". It kept two: the targets are checked
            before the state of the fork, so an agent with a bad target and no open fork gets HTTP 400 before HTTP 404; the
            test names no target with a face or an edge, which the tests of `POST /proposals` cover with the same function.
            The session first wrote in the ledger that the files of this task hold no open finding; a read of the review of
            2026-12-13 found E269, E270 and T211, and the entry names them.
