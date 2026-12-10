---
id: 0542
title: The closed forms that place a body from several planar parents, proved by tests before the record of planar
status: Done
phase: P11d1
opened: 2026-12-10
depends-on: [0537]
governed-by: [0004, 0012, 0016, 0021, 0028, 0031, 0033, 0037, 0060, 0230]
writes:
  create:
    - tasks/TASK-0542-the-closed-forms-of-several-planar-parents.md
    - docs/adr/0230-the-closed-forms-of-several-planar-parents.md
    - Engine.Core/Commands/PlanarForms.cs
    - Engine.Tests/Commands/PlanarFormsTests.cs
  modify:
    - tasks/TASK-0542-the-closed-forms-of-several-planar-parents.md
    - docs/adr/0230-the-closed-forms-of-several-planar-parents.md
    - docs/adr/README.md
    - Engine.Core/Commands/PlanarForms.cs
    - Engine.Tests/Commands/PlanarFormsTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Api.Http/**
    - 3DEngine.App/**
---

# TASK-0542 — The closed forms that place a body from several planar parents, proved by tests before the record of planar

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P11d1 of `docs/roadmap.md` (G6 A of 2026-12-06; ADR-0213 item 4). ADR-0213 item 4 places a body from several `planar`
constraints with closed forms, and the free degrees of freedom take their values from the first constraint, projected onto the
set that the others allow. G6 A asks for a proof with tests before row P11c2 fixes the record of `planar`. The row adds no
command, no change of the contract and no record.

## Goal

P11c2 and P11d2 start from closed forms that tests prove, with `+`, `-`, `*`, `/` and `sqrt` only.

## Scope (in)

1. The closed forms of the turn and of the move, and the states of the constraints (ADR-0230 items 2 to 4).
2. The proof of the fields that P11c2 stores (item 6).
3. ADR-0230.

## Scope (out)

- The kind `planar`, its record and its commands: P11c2.
- The pass over the graph of the bodies, and a caller of the forms: P11d2.

## Acceptance criteria

- [x] A board on a side, a back panel and a floor at a distance is fixed at its answer, in the Document and in a turned
      Document.
- [x] One or two constraints keep the free values of the first constraint; two planes at an angle give the nearest place.
- [x] A redundant face holds, a conflict fails, and a parallel face before the third fixes no move.
- [x] A turn that cannot hold is the nearest one, and its constraint fails; the alignment gives the sense of the normal.
- [x] An injection for each rule makes a named test fail, and a transcendental call fails the determinism gate.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes.

## Decisions

The owner decided the row (G6 A). On 2026-12-10 the owner took the recommended option of two questions: the code in
`Engine.Core` with no caller, and the nearest turn with the state "fails" (ADR-0230, "Context"). The session chose the start of
the move (the point of the first child face), the test of a normal in the span of the others, and the order in which the
constraints fix the turn and the moves. The owner can change these choices.

## Method

Mechanical: the index of the ADRs and the test floor.
Judgement:  the closed form of the turn, the projection of the move, the rule of the span, and the states.
Weakest:    the forms have no caller, so the proof covers them alone and not the pass of P11d2. A turn comes from the first two
            faces that can fix it, so a third face that is not square fails even if it fits better.
Self-review: the session read its own diff before the commit: the forms, the tests and the documents. A zero normal gives no
            number, and the forms do not refuse it; the class has no caller, so P11d2 must refuse it before the call. The first
            injection run found a test that missed a fault (the start of the move); the session moved the point of the test.
            The citation gate allows a code file to cite an ADR only when that ADR lists the file, so the comments cite ADR-0230
            only. It read ADR-0213 and ADR-0225, not each ADR of the field `governed-by`, which the gate computes from the write
            set.

## Progress

- 2026-12-10: opened. The owner took the recommended option of two questions. The forms and ten tests. Ten injections, each
  restored from its saved text, made a named test fail; one first made no test fail, because the point of the first face of
  the angle test was on the line of its normal, so the test now uses a point off that line.
- 2026-12-10: a clean build has 0 warnings; `dotnet build 3DEngine.Android` passes; the tests give 2273, 399, 3 and 1117; the write-set check and `eng/repo-gates` pass. Run 48651151499 of `5c8a53e7` passed
  each of its 7 jobs in attempt 1. Closed at v0.526.
