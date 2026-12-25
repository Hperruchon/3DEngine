---
id: 0653
title: The old documents leave the repository
status: Active
phase: P0.285
opened: 2026-12-25
depends-on: [0644, 0648]
governed-by: [0025, 0135, 0137, 0138, 0157, 0162, 0206, 0213, 0214, 0244, 0247, 0267, 0275, 0288, 0289, 0291, 0293]
writes:
  create:
    - tasks/TASK-0653-the-old-documents-leave.md
    - docs/adr/0293-the-old-documents-leave.md
  modify:
    - tasks/**
    - docs/reviews/**
    - docs/proposals/**
    - docs/archive/**
    - docs/adr/**
    - docs/history-map-2026-11-26.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/charter-numbers.md
    - docs/design/lane/done.json
    - docs/design/sheets/forme-libre.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/r45-the-shelf-with-the-agent.md
    - docs/register.md
    - docs/roadmap.md
    - docs/templates.md
    - .ignore
    - CLAUDE.md
    - 3DEngine.ImageTests/MixImageTests.cs
    - 3DEngine.ImageTests/ShelfLoopWindowTests.cs
    - Engine.Tests/Assembly/BookcaseCase.cs
    - Engine.Tests/Assembly/BookcaseCaseTests.cs
    - Engine.Tests/Assembly/LampSupportCase.cs
    - Engine.Tests/Assembly/RobotPartsProbeTests.cs
    - Engine.Tests/Scenarios/ScenarioFixtures.cs
    - Engine.Tests/Governance/AdrGateTests.cs
    - Engine.Tests/Governance/CodebaseReviewGateTests.cs
    - Engine.Tests/Governance/ObjectiveReferenceGateTests.cs
    - Engine.Tests/Governance/TaskGovernanceGateTests.cs
    - Engine.Tests/Governance/WriteSetGateTests.cs
    - eng/test-floor.txt
  forbid:
    - docs/CHARTER.md
---

# TASK-0653 — The old documents leave the repository

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner said on 2026-12-24 that the old documents leave (`docs/design/order.md`, section 5.1). P0.286 changes names in each
file, so the old files leave first.

## Goal

The repository holds only the documents that somebody still uses, and `docs/INDEX.md` says where the others are.

## Scope

In: the row P0.285 of `docs/design/order.md`.

Out: the code of the app, the charter, and a decision that is still in force.

## The list

| What | Leaves | Stays, and why |
|---|---|---|
| `tasks/` | 594 files, 61,575 lines | 46: the 43 tasks of the ledger since v0.598 and TASK-0508, which the review gate reads; TASK-0558, which the row B3.1 names; this task |
| `docs/reviews/` | 65 files, 56,112 lines | The review of 2026-12-20: the review gate reads it |
| `docs/proposals/` | 33 files, 7,041 lines | None: each decision holds its rule, and no open row needs a proposal |
| `docs/archive/`, `docs/adr/archive/`, the history map | 6 files, 2,194 lines | None. Each decision in force stays |
| `docs/CURRENT-STATE.md` | 19,149 lines | From v0.598, which the last review names |
| `docs/register.md` | The section "Closed" | Each open and each accepted entry |
| `docs/roadmap.md` | 494 rows, with their lines in "Shipped" | Each open row, each row whose task stays |

TASK-0019 had the status `Deferred`. P8a (TASK-0091) did its work, so it left too. The two low findings that are open (V29, V249) went to
`docs/fr/ou-on-en-est.md`.

## Progress

- 2026-12-25: the task is open.
- 2026-12-25: the old files left, the gates and the citations agree.
