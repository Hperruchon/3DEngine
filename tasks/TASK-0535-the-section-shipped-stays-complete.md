---
id: 0535
title: A gate fails when a row of the roadmap is done and the section "Shipped" has no line for it
status: Done
phase: P0.218
opened: 2026-12-07
depends-on: [0534]
governed-by: []
writes:
  create:
    - tasks/TASK-0535-the-section-shipped-stays-complete.md
    - Engine.Tests/Governance/ShippedGateTests.cs
  modify:
    - tasks/TASK-0535-the-section-shipped-stays-complete.md
    - Engine.Tests/Governance/ShippedGateTests.cs
    - docs/templates.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0535 — A gate fails when a row of the roadmap is done and the section "Shipped" has no line for it

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.218 of `docs/roadmap.md`. The review of the roadmap of 2026-12-06 found eight done phases with no line in "Shipped"
(G10). The owner took A: the missing lines, which TASK-0523 added, and a gate that fails when a row says "Done at" and has no
line in "Shipped" (ADR-0213 item 14). The roadmap says that a phase that is not in "Shipped" is pending, so a missing line
gives a false answer to the question "did this phase ship".

Only 31 rows say "Done at". The field `status` of the task file is the authority for "did this phase ship" (the head of the
roadmap), so the gate also reads each task with the status Done.

## Goal

A gate fails when a row of the roadmap is done and the section "Shipped" has no line that names it.

## Scope (in)

1. `ShippedGateTests`: a row is done when its text says "Done at", or when a task with the status Done has its identifier as
   the field `phase`. The label of a line of "Shipped" is the text between "- " and " — "; a label can name more than one
   row, with ", ", " and " or ", then ". Each done row must be in a label.
2. A check that each line of "Shipped" has a label, so that the parser does not drop a line with no error.
3. The row of the gate in `docs/templates.md`, section 5, and a correction of the row of `ObjectiveReferenceGateTests`, which
   still said "1 to 20" after P0.219.

## Scope (out)

- A line of "Shipped" for a task whose phase is not a row, as the reviews ("governance"). Their lines exist, but no row
  defines their label.
- A check that a line gives the correct version or task.

## Acceptance criteria

- [x] With the roadmap and the tasks of `main`, the gate passes.
- [x] An injection that removes the line of P0.219 from "Shipped" makes the gate fail and names P0.219.
- [x] An injection that removes the line of R2, whose row does not say "Done at", makes the gate fail and names TASK-0028.
- [x] An injection of a row that says "Done at", with no task and no line, makes the gate fail.
- [x] An injection of a line of "Shipped" with no label makes the gate fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided the gate (G10 A). The session chose to read the status of the task files as well as the words "Done at",
and the forms of a label that names more than one row. The owner can change these choices.

## Outcome

Status: Done · commit (the merge of the branch p0218-shipped-gate) · v0.519

## Method

Mechanical: the parser of the section "Shipped" and of the tables of phases, the row in `docs/templates.md`, the count of
            `Engine.Tests`.
Judgement:  the status of the task files as a second sign of a done row; the words that join two rows in one label; the
            correction of the row of `ObjectiveReferenceGateTests`, which P0.219 left at "1 to 20".
Weakest:    the gate checks that a line names the row, not that the line gives the correct version or task.
Self-review: the session read its own diff before the close: the parser against the 475 lines of "Shipped" and the rows of
            each table, and each message of the gate. The injection of R2 found a fault in a message, which the session
            corrected (Progress).

## Progress

- 2026-12-07: opened. A measure of `main` at `05322380` found 475 lines in "Shipped", 31 rows that say "Done at" and 418
  phases of Done tasks; each done row has its line.
- 2026-12-07: the gate and its row in `docs/templates.md`. Four injections, each restored from its saved text, made the named
  test fail and named the row: no line for P0.219; no line for R2, whose row does not say "Done at" (TASK-0028 is Done); a
  row P0.299 that says "Done at" with no task and no line; and a line "- P0.219:" with no label. The injection of R2 found
  that the message said "TASK-TASK-0028": the identifier of a task already has its prefix. Corrected.
- 2026-12-07: run 47920256784 of `faf0eb99` passed each of its 7 jobs in attempt 2. In attempt 1 the job on macOS
  waited for a runner and was cancelled, and the comparison of the hashes was skipped. Closed at v0.519.
