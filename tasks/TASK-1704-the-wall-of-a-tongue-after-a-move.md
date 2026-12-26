---
id: 1704
title: The wall of a tongue after a move
status: Done
phase: P0.535
opened: 2026-12-26
depends-on: []
governed-by: [0289, 0315, 0614, 0824]
writes:
  create:
    - tasks/TASK-1704-the-wall-of-a-tongue-after-a-move.md
    - Design.Core/ShapeSteps/PartEnd.cs
  modify:
    - docs/**
    - tasks/TASK-1704-the-wall-of-a-tongue-after-a-move.md
    - Design.Core/**
    - Design.Tests/Lids/TongueTests.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Client.App/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - docs/reviews/**
---

# TASK-1704 — The wall of a tongue after a move

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Finding E308 of the review 2026-12-26 e. `SetTongue` judges the wall after a move and a union, and never accepts in silence a part that it cannot follow.

## Scope (out)

A cut, a move or a union that comes after the tongue gets no judgement itself (ADR-0315 item 7).

## Acceptance criteria

- [x] The case of the review, a move of 0.5 mm before the cut, gives `E-TONGUE-NO-ROOM`. The place of the fault is the present one.
- [x] A turn, a union, a placed part and two moves give the same answer. A sound wall stays accepted.
- [x] A step that the check cannot follow gives `W-TONGUE-NOT-JUDGED`, and the card says "not verified".
- [x] A change after a joined mirror gives the same warning. A union that fills the groove gives `E-TONGUE-NO-ROOM`.
- [x] A stored `SetTongue` opens without the new judgement.
- [x] The lip, the catch and the hinge do not have the fault.

## Progress

- 2026-12-26 · The case of the review failed before the correction and passes after it.
- 2026-12-26 · The review found two cases that stayed in silence: a cut in the second half of a joined mirror, and a union that fills the groove. Both are corrected, with a test row each.

## Outcome

Status: Done · the commit that closes this task · v0.847

## Method

Lip and hinge refuse a later step (`RimShape.cs:43`, `HingeShape.cs:46`). The catch follows moves (`LidCatch.cs:81`). The box of the lid refuses at a move (`LidShape.cs:180`).
Self-review: the diff was read before the commit.
