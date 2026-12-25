---
id: 0653
title: The old documents leave the repository
status: Done
phase: P0.285
opened: 2026-12-25
depends-on: [0644, 0648]
governed-by: [0025, 0135, 0137, 0138, 0157, 0162, 0206, 0213, 0214, 0244, 0247, 0267, 0275, 0280, 0288, 0289, 0291, 0293]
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
    - Engine.Tests/Governance/WriteSetJudgeTests.cs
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

## Outcome

Status: Done · v0.645. See the ledger entry v0.645.

## Method

Mechanical: scripts removed the files, the entries and the rows, and they changed the citations.
Judgement: the coordinator decided that a citation of a source is not a need, so all the proposals leave.
Weakest: a decision can still point to a proposal for a rule. The review read six decisions and found one, ADR-0157. A script then listed each
decision that says that an old file gives something: each one holds its rule in its own text.
Self-review: a fresh agent read the change one time. It found 2 medium and 4 low findings, all corrected. The version is
v0.645 since the merge of `main`. It accepted ADR-0293 after the corrections. The agent opened one old task and one old review with `docs/INDEX.md` only.

## Planted faults

Each fault made the old gate fail at `e4ded768` and the new gate fail on this branch: a task with no line "Self-review:", an open task
that depends on no task, a task with no front matter, a citation of an objective that no table holds, a superseded record, a plan with the number 0003, a
`supersedes` that names no record, and a record 0011 that comes back. A README with no line "Removed numbers" fails too.

## Progress

- 2026-12-25: the task is open.
- 2026-12-25: the old files left, the gates and the citations agree.
- 2026-12-25: the findings of the review are corrected.
- 2026-12-25: six tests of the judge read two old task files. They now hold their own example, and a planted fault in the judge makes one fail.
- 2026-12-25: ADR-0280 governs the tests of the judge.
- 2026-12-25: `main` at v0.644 is in the branch, and the conflict in three lists is corrected. The version is v0.645.
- 2026-12-25: the task is done.
