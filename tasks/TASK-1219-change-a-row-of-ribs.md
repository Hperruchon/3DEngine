---
id: 1219
title: Change, remove, rebuild and undo a row of ribs
status: Done
phase: B6.3
opened: 2026-12-25
depends-on: [1209, 1214]
governed-by: [0004, 0007, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0054, 0060, 0072, 0076, 0083, 0089, 0112, 0114, 0127, 0129, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0227, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0279, 0286, 0288, 0289, 0290, 0291, 0298, 0299, 0301, 0302, 0304, 0401, 0602, 0604, 0605, 0606, 0607, 0608, 0609, 0800, 0805]
writes:
  create:
    - Design.Core/Commands/SetRepeatCommand.cs
    - Design.Core/Commands/SetRepeatCommandHandler.cs
    - Design.Tests/Repeat/SetRepeatTests.cs
    - tasks/TASK-1219-change-a-row-of-ribs.md
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/Commands/PrimitiveSize.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/GetFeaturesQuery.cs
    - Design.Core/Queries/GetFeaturesQueryHandler.cs
    - Design.Core/ShapeSteps/RepeatStep.cs
    - Design.Core/ShapeSteps/ShapeStep.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0263-a-pattern-of-a-body.md
    - docs/adr/0606-the-ribs-of-a-row-on-a-flat-face.md
    - docs/adr/0609-change-and-remove-a-step.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Client.App/Window/**
    - Design.Tests/Repeat/Cases/**
    - docs/design/order.md
---

# TASK-1219 — Change, remove, rebuild and undo a row of ribs

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B6.3 of the plan. `RepeatShape` (B6.2) makes a row of ribs, and nothing changes the row after that. `RemoveFeature` exists since B3.5.

## Goal

An agent changes a row of ribs and removes it. The row and the later steps follow each new size.

## Scope (in)

- `SetRepeat`, and the fields `values` and `choices` of `GetFeatures` for a row.
- The faults: a lost face, no room after a new size, and a face that something else reads.
- The removal of a row with `RemoveFeature`, and the undo of each command.

## Scope (out)

- The card in the window (B6.4). A groove, a hole, a grid and copies left out (B6.5).
- A change of the face of a row (ADR-0606 item 11).

## Acceptance criteria

- [x] The case REP-2 passes after a change of the size of the body, and REP-21 passes with its removals. No case file changes.
- [x] A lost face and a size with no room keep the last solid and give a fault. A change repairs the row, and no check of the body gives a word before that.
- [x] Undo, save and open keep the state.
- [x] Each refusal has its reason, and the row does not change.
- [x] The old project files open with the same design.

## Method

- The cases came first (B6.0). The judge of a change is a second project that has the last row from its first command: the same polygons and names.
- A second judge calculates the count and the volume of random rows by hand, and it reads no code of the row.
- The bus answers a command sent again from its cache. So the test of `E-REPEAT-ID-IN-USE` empties the cache first.

Self-review: the diff was read before the review. The rule for a face with a reader needed three cases: a rib that leaves, a face that the ribs cover, and a row with a fault.

## Progress

- 2026-12-25 · The command, the query, the texts and 14 tests.
- 2026-12-25 · Twenty-four planted faults, one for each rule. Each one makes a test of `SetRepeatTests` fail.
- 2026-12-25 · The review accepted items 11 and 12 with two medium findings. A rib under a roof hid its face from the check of the readers: corrected, with
  a test and a planted fault. A joint on a face of a later step loses this face with no word: R-0115, because four older commands do the same.
- 2026-12-25 · Rebased on v0.707. The handler asked for the type of a step, and the gate of ADR-0602 refused it. `ShapeStep.Row` now gives the values.
  The roadmap had the line of B2.7 two times after a merge: the line with the wrong version left.

## Outcome

The ledger entry of B6.3 in `docs/CURRENT-STATE.md` holds the result.
