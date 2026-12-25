---
id: 1212
title: More rows can start while the window is made
status: Done
phase: P0.505
opened: 2026-12-25
depends-on: [0652]
governed-by: [0289, 0290, 0291]
writes:
  create:
    - tasks/TASK-1212-the-answers-of-four-blocks.md
  modify:
    - tasks/TASK-1212-the-answers-of-four-blocks.md
    - Design.Tests/Pipeline/LaneToolTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0291-four-lanes-two-for-each-list.md
    - docs/design/annex.md
    - docs/design/lane/order.template.md
    - docs/design/lane/packages-b.js
    - docs/design/lane/packages-s.js
    - docs/design/order.md
    - docs/design/registry.md
    - docs/design/sheets/nervures-fabrication.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/lane/lane.js
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1212 — More rows can start while the window is made

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-25 the work became slower. The tool of the lanes gave the answers only for the first three blocks with work. The blocks B3 and B4 had
one row left each, and both rows waited for the window (B2.8). So the answers of B5 waited too, and no code of B5 could start.
The owner then asked if work can go forward while the window is made, and he freed some far answers by name.

## Goal

A row outside the window waits only for what it uses.

## Scope (in)

- `NEAR_BLOCKS` in `eng/lane/lane.js` is 4 in place of 3.
- The rule 2 of "Fast" in `docs/design/order.md`, its template, and item 6 of ADR-0291 say the same number.
- The owner freed seven far answers by name. Six of them have an end: 2026-12-27 at 09:00 UTC. In `next`, each other free row goes first.
- The new row B3.5 has the commands of B3.4. B3.4 needs B3.5 and B2.8. B6.3 needs B6.2 and B3.5.
- S3.1 needs S2.2 and B2.1. S3.2 and S3.3 need S3.1 and S2.7. `annex.md`, C7, gives the exception of the mass.

## Scope (out)

- A rule that does not count a block whose last rows wait for the window.

## Acceptance criteria

- [x] The answers of the fourth block with work are free, and those of the fifth block wait.
- [x] The old number makes a test fail.
- [x] A freed answer is free before its end, waits after it, and goes after each other free row.
- [x] `check.js` finds no fault in the plan.
- [x] Another agent reviewed the change.

## Progress

- 2026-12-25: the number, the freed answers, the rows, their tests, the order, the decision and the lists are written.
- 2026-12-25: another agent reviewed the change and accepts items 6 and 7 of ADR-0291. It had three low findings. Two are corrected: a lane that helps the other
  list also takes a far answer last, and `docs/INDEX.md` names B3.5. The third stays: the sentence of `order.md` on the rows "left on the day of the go" counts B3.5 too, because
  the script makes the number.

## Outcome
Status: Done · the commit that closes this task · v0.697

## Method
Mechanical: three tests give the tool a list of blocks and demand the exact names of the blocks that are permitted.
Judgement:  one more place is the smallest change. The answers stay near their code.
Weakest:    the number is a choice for the present list. The tool does not read that a row waits for the window.
Self-review: a script read the plan and the finished rows, and it shows that B2, B3, B4 and B5 are now the first four blocks with work.
