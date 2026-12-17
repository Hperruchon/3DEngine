---
id: 0560
title: The shelf with the person and the agent
status: Done
phase: R45
opened: 2026-12-16
depends-on: [0559]
governed-by: [0004, 0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0054, 0072, 0185, 0187, 0188, 0191, 0206, 0218, 0239, 0240, 0242, 0246, 0247]
writes:
  create:
    - tasks/TASK-0560-the-shelf-with-the-person-and-the-agent.md
    - docs/adr/0247-the-shelf-with-the-person-and-the-agent.md
    - docs/guides/r45-the-shelf-with-the-agent.md
    - 3DEngine.ImageTests/ShelfLoopWindowTests.cs
  modify:
    - tasks/TASK-0560-the-shelf-with-the-person-and-the-agent.md
    - docs/adr/0247-the-shelf-with-the-person-and-the-agent.md
    - docs/adr/0185-the-preview-of-a-proposal-on-a-fork.md
    - docs/adr/0187-the-preview-of-a-proposal-in-the-window.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/README.md
    - docs/guides/agent-loop.md
    - docs/guides/r45-the-shelf-with-the-agent.md
    - docs/INDEX.md
    - Engine.Core/Features/Dependants.cs
    - Engine.Core/Preview/PreviewDifferences.cs
    - Engine.Api.Http/PreviewContent.cs
    - 3DEngine.App/DependantTexts.cs
    - 3DEngine.App/Ui/DesktopUi.Preview.cs
    - 3DEngine.ImageTests/ShelfLoopWindowTests.cs
    - 3DEngine.ImageTests/ProposalPreviewWindowTests.cs
    - Engine.Tests/Commands/RemoveBodyTests.cs
    - Engine.Tests/Http/ProposalPreviewTests.cs
    - Engine.Tests/Http/ProposalAcceptTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0560 — The shelf with the person and the agent

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R45 checks the four acceptance examples of items 1 to 4 of the review of the owner on the PC in the window, and closes
only after the owner runs them. P25 (TASK-0559) gave the removal that examples 2 and 4 need. On 2026-12-16 the owner chose
"Tests + run sheet", "Claude Code, real" and "Small in R45, else row", and then "Size row under volume" (ADR-0247, "Context").

## Goal

Each example passes in a window test with a scripted agent, and the owner has a run sheet to do the same examples with a real
agent.

## Scope (in)

1. One window test for each example, on the window of the desktop host and a scripted agent (ADR-0247 item 1).
2. The run sheet of the owner (item 1).
3. The gaps that the tests found: a joint names its other body (item 2), and the size in the preview (item 3).
4. The guide for an agent: the box of a measure and the other body of a joint.

## Scope (out)

- The run of the owner. A later task records it and closes the row (item 4).
- A ring that turns (row R50).
- A grounded body, the explanation of a conflict, and a warning for a body with no support: the review lists them, but the
  four acceptance examples do not need them.

## Acceptance criteria

- [x] Example 1: the person moves the five panels to their places and fixes them with "Fix here"; each panel keeps its box;
      the back panel is free and each other panel is fixed; a move of the back panel moves each panel by the same distance.
- [x] Example 2: "Remove" on the back panel opens a card that names the joint with each shelf; "Remove with its joints"
      removes them in one step; the person fixes the top shelf again; two undos give the back panel back.
- [x] Example 3: the preview of a shelf of the agent that is too wide shows its size and two overlaps, and Accept counts two
      new faults; the agent reads the reject; the preview of the right shelf shows no fault; the accept adds it.
- [x] Example 4: the agent names the selected panel from `GET /context`; the preview names the joint with each shelf that
      becomes unresolved; the accept removes the panel, and the structure view lists the two joints.
- [x] An injection for each new rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49773006690).
- [x] The owner runs `docs/guides/r45-the-shelf-with-the-agent.md`, and each example passes. A later task records this.
      On 2026-12-17 a session did the run on the order of the owner (TASK-0561, TASK-0563), and the owner accepted it.

## Decisions

The owner took the answers of ADR-0247, "Context". The session chose: the five panels of the open case and the tree of the
joints with the back panel as the root; the words of the run sheet; the text "Joint fixed with Bas"; the size as a line and not
a column; the engine as the place of the other body of a joint. The owner can change these choices.
- 2026-12-17: Done at v0.547. The owner accepted the run of the four examples ("Accept, close R45"), and TASK-0563
  closes the row.

## Method

Mechanical: the member lists of the comparison of two previews, the expected lines of the preview test, the guide example.
Judgement:  the tests run the real window parts on a real surface, and they found the two gaps; the other body of a joint is a
            rule of the engine, so the card, the rows, the preview and an agent read the same body.
Weakest:    no person ran the examples; the run sheet is the proof of the row and is not done.
Self-review: I read the full diff before the commit. Each new rule has an injection that a named test catches (13), and two
            injections in old code show that the window tests read the window. The first form of the other body also read
            the chain of each live body; no test needed it, because a joint follows its bodies, so I removed it. The order of
            two bodies in a check line follows their identifiers, so the test of example 3 reads both orders. The size is
            presentation: it is not in the log.

## Progress

- 2026-12-16: opened. The owner said "Start R45" on 2026-12-15, and answered three questions and the size on 2026-12-16.
- 2026-12-16: run 49773006690 of `0f506a08` passed each of its 7 jobs in attempt 1. Merged at v0.544 as Active: the row waits
  for the run of the owner (ADR-0247 item 4).
