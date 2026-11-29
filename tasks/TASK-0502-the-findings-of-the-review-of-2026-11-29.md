---
id: 0502
title: The medium and low findings of the codebase review of 2026-11-29
status: Done
phase: P0.204
opened: 2026-11-29
depends-on: [0501]
governed-by: [0004, 0007, 0009, 0015, 0016, 0018, 0019, 0022, 0023, 0025, 0028, 0029, 0032, 0033, 0034, 0037, 0060, 0072, 0092, 0111, 0180, 0185, 0187, 0188, 0190, 0191, 0195, 0196, 0198, 0199, 0200, 0201]
writes:
  create:
    - tasks/TASK-0502-the-findings-of-the-review-of-2026-11-29.md
  modify:
    - tasks/TASK-0502-the-findings-of-the-review-of-2026-11-29.md
    - Engine.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Engine.Core/Queries/CheckTravelQueryHandler.cs
    - Engine.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Engine.Core/Queries/CutMass.cs
    - Engine.Core/DocumentSession.cs
    - Engine.Api.Http/Proposals.cs
    - 3DEngine.Core/Numeric/NumericPad.cs
    - 3DEngine.App/TurnHandle.cs
    - Engine.Tests/Queries/CheckAssemblyOrderTests.cs
    - Engine.Tests/Queries/CheckTravelTests.cs
    - Engine.Tests/Queries/CheckEnvelopeTests.cs
    - Engine.Tests/Commands/HoleCommandTests.cs
    - Engine.Tests/History/GroupHistoryTests.cs
    - 3DEngine.Tests/NumericPadTests.cs
    - 3DEngine.ImageTests/JointTurnTests.cs
    - docs/adr/0032-numeric-pad-and-evaluator.md
    - docs/adr/0195-the-travel-of-a-pivot.md
    - docs/adr/0198-the-hole-command.md
    - docs/adr/0199-a-joint-in-the-window.md
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - docs/adr/0201-the-envelope-beyond-a-reference-face.md
    - docs/diagnostics.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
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

- [x] Each finding of the scope has a test that fails with the old code, or a reason in the ledger.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · commit (the merge of the branch p0204-review-findings) · v0.486

## Method

Mechanical: the probes of the review, as tests; seven injections of the old code of each source file.
Judgement:  the correction of each finding, and the reasons for V242, T207, T208 and the open part of T209.
Weakest:    no person ran the window, so V241, V243 and V244 have image tests only, and the wait of V242 is not measured; the
            record of a proposal after E266 has a test of the session, not of the route.

## Progress

- 2026-11-29: opened by TASK-0501, the codebase review of 2026-11-29.
- 2026-11-29: the owner answered "A for both" (Q1 A, Q2 A) and "Then start P0.204". E261, V241, E262, E263, E264, E265, E266,
  V243, V244 and V245 corrected or recorded, each with a test that fails with the old code; T209 in part; V242, T207 and T208 stay
  open with their reasons. Ledger v0.486.
- 2026-11-29: merge of main after R27 (v0.485); the floor, the line in the list "Shipped", the measure of E262 in row K24, and the
  ledger entry v0.486.
- 2026-11-29: run 46244373488 of `f95fe5ef` passed on each job. Closed at v0.486.
