---
id: 1740
title: A box or a cylinder becomes a free form that a person pulls and creases
status: Done
phase: B9.3
opened: 2026-12-27
depends-on: [1730]
governed-by: [0028, 0289, 0292, 0602, 0614, 0824, 0872, 0879]
writes:
  create:
    - tasks/TASK-1740-free-pull-crease.md
    - docs/adr/0879-a-free-form-is-a-change-of-its-base.md
    - Design.Core/**
    - Design.Tests/FreeForm/FreeFormCommandTests.cs
  modify:
    - docs/**
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Client.App/StepTexts.cs
    - Client.App/FitCard.cs
    - Client.App/Texts/**
    - Design.Tests/Features/ShapeStepTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Sizes/SizeFieldsTests.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/FreeForm/Cases/**
---

# TASK-1740 — A box or a cylinder becomes a free form that a person pulls and creases
## Goal
Four commands and one query for a free base, with the log as the only record. Out of scope: a window (B9.6), later exact zones (B9.4), and the checks of a free body (B9.5).
## Acceptance criteria
- [x] The cases C3, C7, C15, C31, C32 and C35 pass with the numbers of B9.0.
- [x] A cage that crosses itself, points inward or leaves the limits is refused with a reason, and the body does not change.
- [x] Save, open, undo and redo give the same bits. No record is added to the saved file.
- [x] No check says "good" about a free body. Each one gives "not verified" or an error with the reason.
## Method
- The commands edit the step of the base, as `SetBoxSize` does. `FreedStep` makes the mesh again from the log (ADR-0879).
- `SkinCheck` tests each near pair of triangles: a separating plane first, then exact arithmetic. A judge tests all pairs with the exact test.
- The body has the kind of a mesh, so each exact answer already refuses it. The text names the free form.
- Checks run on a free body: making, stance, inertia, bending, heat of a box, envelope, mass, thin zones, wall range, distance, faces, assembly order, interference, walls and gaps.
- Checks verified by reading only: catch, electric, fits, motion, plug access, screws, strength, tool access, travel, wire motion, wire path.
- Planted faults: a volume below zero accepted, and one pair of boxes not tested. The tests failed on both.
- Limits: the seven tests of the skin take more than one second, because the check of 49,152 triangles has no small form.
Self-review: each file was read again. The saved form, the identifiers and the old bodies do not change.
Another agent reviewed the range one time: one medium and two low findings, corrected with two test cases.
## Outcome
Status: Done · the commit that closes this task · v0.887
