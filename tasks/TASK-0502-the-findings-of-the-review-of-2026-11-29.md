---
id: 0502
title: The medium and low findings of the codebase review of 2026-11-29
status: Ready
phase: P0.204
opened: 2026-11-29
depends-on: [0501]
governed-by: []
writes:
  create:
    - tasks/TASK-0502-the-findings-of-the-review-of-2026-11-29.md
  modify:
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
---

# TASK-0502 — The medium and low findings of the codebase review of 2026-11-29

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The codebase review of 2026-11-29 (`docs/reviews/2026-11-29-codebase-review.md`) found two medium and ten low findings, and kept
T207 and T208 open. By the order of the review they come after the next product phase.

## Goal

Each finding of the list below is corrected with a test, or recorded with its reason.

## Scope (in)

1. E261: `CheckAssemblyOrder` refuses a list of fewer than two bodies, also from no value; a test of an empty Document and of
   one body.
2. V241: the end of a drag sends nothing when the record of the joint changed during the drag; the probe of the review as a test.
3. E264: the travel of a pivot decides that no travel is left from the exact turn, in each direction; the probe as a test.
4. E265: `CheckEnvelope` skips the excluded bodies before their solid, and takes the solid of a moving body as the other bodies.
5. V243 and V244: a drag that comes back to its start sends nothing, and a contact at the lower limit gives no free arc.
6. E262: the measure of a pin in its hole goes to row K24, and a test of `E-CHECK-WORK-LIMIT` of the order.
7. E263: the answer to Q1, then the code or a History line of ADR-0198.
8. V242: the read of the travel of the window does not stop a command of the frame, or a reason in the ledger.
9. E266: the record of a proposal keeps the refusal of the command when the reversal throws.
10. V245: the answer to Q2 for a comma in a pad.
11. T209, T208 and T207: the tests of the rules that have none, or a reason in the ledger.

The write set grows when the task starts.

## Scope (out)

- Each other open finding.

## Acceptance criteria

- [ ] Each finding of the scope has a test that fails with the old code, or a reason in the ledger.
- [ ] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Ready · no commit yet

## Method

Mechanical: the probes of the review.
Judgement:  the correction of each finding.
Weakest:    not started.

## Progress

- 2026-11-29: opened by TASK-0501, the codebase review of 2026-11-29.
