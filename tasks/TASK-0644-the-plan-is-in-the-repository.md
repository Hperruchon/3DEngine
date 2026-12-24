---
id: 0644
title: The plan, its sheets and the accepted mock-up are in the repository
status: Active
phase: P0.272
opened: 2026-12-24
depends-on: [0642]
governed-by: [0004, 0015, 0019, 0022, 0025, 0030, 0048, 0070, 0083, 0092, 0099, 0100, 0124, 0131, 0159, 0160, 0161, 0173, 0185, 0204, 0211, 0220, 0241, 0242, 0269, 0270, 0271, 0272, 0279, 0289]
writes:
  create:
    - tasks/TASK-0644-the-plan-is-in-the-repository.md
    - docs/design/README.md
    - docs/design/annex.md
    - docs/design/objects.md
    - docs/design/plan.md
    - docs/design/registry.md
    - docs/design/review-2026-12-24.md
    - docs/design/screens.md
    - docs/design/drawings/**
    - docs/design/five/**
    - docs/design/mock-up/index.html
    - docs/design/notes/**
    - docs/design/pages/**
    - docs/design/sheets/**
  modify:
    - tasks/TASK-0644-the-plan-is-in-the-repository.md
    - 3DEngine.ImageTests/BodyActionsTests.cs
    - 3DEngine.ImageTests/DesktopUiTests.cs
    - 3DEngine.Tests/IntentParityTests.cs
    - Engine.Api.Http.Server/Program.cs
    - Engine.Api.Http/EngineSurface.cs
    - Engine.Core/Export/StepExport.cs
    - Engine.Tests/Http/HostGuardTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/**
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/roadmap.md
    - scripts/first-demonstration.js
  forbid:
    - Engine.Contracts/**
---

# TASK-0644 — The plan, its sheets and the accepted mock-up are in the repository

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`docs/design/order.md` names sheets, and until this task the sheets were only on the computer of the owner. The review of 2026-12-24
left 127 findings to apply before the plan entered the repository. Register entry R-0105 waited for the end of the plan.

## Goal

An agent that reads only the repository finds its next row, the sheet of this row and the rule that stops it.

## Scope

In: the files of `docs/design/`, the corrections of the review, one row of the roadmap for each row of the order, the map, and the
places of the old charter that R-0105 names.

Out: the code of the first rows. The old documents leave in P0.285, and the names change in P0.286.

## Acceptance criteria

- [x] A fresh agent that reads only the repository names the next row of each lane and its stop rule.
- [x] No file of `docs/design/` holds the name of the owner, a folder of his computer or a private project.
- [x] Each finding of the review has its state, and no finding "to apply" stays without a row.
- [x] R-0105 is closed.

## Outcome

See the ledger entry v0.629.

## Method

Seven agents applied the findings, each one in its own files. Two other agents then read the result: one with no knowledge of the
plan, and one that looked for wrong corrections and for private text.

Self-review: three rounds. The seven agents left 28 findings, and three agents corrected them. A last reader found 5 faults in the
result, one of them grave: two sheets gave two different words for one gap. The rule is now in one place (`docs/design/registry.md`
11.2), and the slot of the wall rail is 18.240 in place of 18.205, so that this good object is "bon". Its volume was calculated again.
The reader found no private detail: no name of the owner, no folder of his computer, no link.

## Progress

- 2026-12-24: opened on the branch `p0272-plan-in-repo`.
- 2026-12-24: the corrections and the last reading are complete. Done at v0.629.
