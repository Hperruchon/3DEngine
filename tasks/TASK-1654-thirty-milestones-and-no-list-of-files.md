---
id: 1654
title: A review follows thirty milestones, and a record lists no files
status: Done
phase: P0.522
opened: 2026-12-26
depends-on: []
governed-by: [0293, 0614, 0811, 0823]
writes:
  create:
    - docs/adr/0823-a-review-after-thirty-milestones-and-no-list-of-files.md
    - Design.Tests/Governance/AdrCitationGateTests.cs
    - tasks/TASK-1654-thirty-milestones-and-no-list-of-files.md
  modify:
    - CLAUDE.md
    - docs/adr/**
    - docs/templates.md
    - docs/design/order.md
    - docs/design/lane/order.template.md
    - docs/design/lane/check.js
    - docs/design/sheets/circuit-imprime.md
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - Design.Tests/Governance/AdrGateTests.cs
    - Design.Tests/Governance/AffectsCitationGateTests.cs
    - Design.Tests/Governance/CodebaseReviewGateTests.cs
    - Design.Tests/Governance/PathPatternWorkTests.cs
    - Design.Tests/Governance/RepositoryFiles.cs
    - Design.Tests/Governance/TaskGovernanceGateTests.cs
    - eng/write-set-check/TaskFiles.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1654 — A review follows thirty milestones, and a record lists no files

## Context

The owner accepted three points of a report on the tokens of each row, on 2026-12-26. ADR-0823 gives them.

## Goal

A review is due after thirty product milestones. No record has a list of files.

## Scope (in)

- The limit of `CodebaseReviewGateTests`, the texts of the rule and the start of a review in the plan.
- The removal of the field `affects` from each record, from the template and from the gates.

## Scope (out)

- The old ledger entries and the history lines of the records.

## Acceptance criteria

- [x] A thirty-first milestone makes the review gate fail.
- [x] A record with the field `affects` makes the front matter gate fail.
- [x] The quick check and the strict write-set check pass.

## Progress
- 2026-12-26: a script removed the field from 333 records. It removes 3236 lines and adds none.
- 2026-12-26: with 31 injected milestones the review gate fails. With 30 it passes. A record with the field and a task with an unknown record also fail.
- 2026-12-26: `AffectsCitationGateTests` also holds that a cited record exists. That part stays, in `AdrCitationGateTests`.
- 2026-12-26: one test leaves, the count of the expressions of the gate of `governed-by`. The test floor of Linux goes from 4605 to 4604. The other systems run no governance test, so their floor stays 4499.
- 2026-12-26: the plan starts a review at 23 counted rows, not at 9, so that the same margin stays below the limit.

## Outcome
Status: Done · the commit that closes this task · v0.773

## Method
Mechanical: the removal of the field and the texts that give the limit.
Judgement:  the start of a review in the plan moves with the limit. The owner sees it in the list of the choices.
Weakest:    nothing now finds a record that a task forgets. The gate holds only that each named record is in force.
Self-review: the diff of the gates, of the write-set check and of the new record was read before the commit.
