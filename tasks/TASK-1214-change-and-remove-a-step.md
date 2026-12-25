---
id: 1214
title: Change a chamfer or a round, and remove a step
status: Done
phase: B3.5
opened: 2026-12-25
depends-on: []
governed-by: [0004, 0007, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0032, 0033, 0035, 0037, 0039, 0054, 0055, 0059, 0060, 0072, 0073, 0075, 0076, 0077, 0082, 0083, 0089, 0100, 0101, 0112, 0114, 0124, 0127, 0129, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0202, 0203, 0211, 0212, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0233, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0266, 0275, 0279, 0286, 0288, 0289, 0290, 0291, 0298, 0299, 0301, 0302, 0304, 0401, 0602, 0604, 0605, 0606, 0607, 0608, 0609, 0800, 0805]
writes:
  create:
    - Design.Core/Commands/EdgeCutChange.cs
    - Design.Core/Commands/FaceReaders.cs
    - Design.Core/Commands/RemoveFeatureCommand.cs
    - Design.Core/Commands/RemoveFeatureCommandHandler.cs
    - Design.Core/Commands/SetChamferCommand.cs
    - Design.Core/Commands/SetChamferCommandHandler.cs
    - Design.Core/Commands/SetRoundCommand.cs
    - Design.Core/Commands/SetRoundCommandHandler.cs
    - Design.Core/ShapeSteps/RemovedStep.cs
    - Design.Tests/Rounds/EditTests.cs
    - docs/adr/0609-change-and-remove-a-step.md
    - tasks/TASK-1214-change-and-remove-a-step.md
  modify:
    - Client.App/BodyActions.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/Commands/PrimitiveSize.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/Features/Regeneration.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CutMass.cs
    - Design.Core/Queries/GetFeaturesQuery.cs
    - Design.Core/Queries/GetFeaturesQueryHandler.cs
    - Design.Core/Queries/HiddenParts.cs
    - Design.Core/ShapeSteps/ChamferStep.cs
    - Design.Core/ShapeSteps/EdgeStep.cs
    - Design.Core/ShapeSteps/FirstStep.cs
    - Design.Core/ShapeSteps/HoleStep.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/HollowStep.cs
    - Design.Core/ShapeSteps/IndependentStep.cs
    - Design.Core/ShapeSteps/LaterStep.cs
    - Design.Core/ShapeSteps/MoveStep.cs
    - Design.Core/ShapeSteps/PairStep.cs
    - Design.Core/ShapeSteps/RepeatStep.cs
    - Design.Core/ShapeSteps/RoundStep.cs
    - Design.Core/ShapeSteps/ShapeStep.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Core/ShapeSteps/SharedShapeStep.cs
    - Design.Core/Sketch/FeatureGraph.cs
    - Design.Tests/Features/ShapeStepTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - Design.Tests/Queries/PlantedFaults/PlantedObjects.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0054-ordered-feature-list.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0265-an-instance-becomes-independent.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Client.App/Window/**
    - Design.Tests/Rounds/Cases/**
    - docs/design/order.md
---

# TASK-1214 — Change a chamfer or a round, and remove a step

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B3.5 of the plan is the part of B3.4 that needs no window. A chamfer and a round cannot change after their command, and only an undo takes a step away.

## Goal

An agent changes the edges and the size of a chamfer or of a round, and removes a step of a body. The later steps follow.

## Scope (in)

- `SetChamfer`, `SetRound` and `RemoveFeature`, and the fields `edges` and `values` of `GetFeatures`.
- `E-FEATURE-NOT-REMOVABLE` for a step that others read, and for a step that cannot leave alone.

## Scope (out)

- The window: the tap on an edge and the list of the steps (B3.4 and B2.18).
- A chain of edges, and two radii at one corner.

## Acceptance criteria

- [x] The cases RND-31 to RND-35 and RND-57 to RND-60 of `edits.json` pass, and no case file changes.
- [x] Each removable kind of step gives, after the removal, the body of a project that never had the step.
- [x] A step on a body of `MakeIndependent` changes and leaves, and an edit of the source does not change the kept shape.
- [x] Undo, redo, save, open and the replay of the log keep the state.
- [x] Each refusal has its reason, and the step or the body does not change.
- [x] The old project files open with the same design.

## Method

- The cases came first (B3.0). The judge of a removal is a second project without the step: the same volume, faces, edges and names.
- The judge of a change is a second project that has the last state from its first command.
- Two choices came during the work. A step that others read is refused and not removed with its readers. The code of the change is in its own class,
  because a gate counts each command that uses `EdgeCutHandler` as a command that cuts first.

Self-review: the diff was read before the merge. The first version had no test of a step after a `MakeIndependent`, and the reviewer found the fault there.

## Progress

- 2026-12-25 · The three commands, the query and the tests.
- 2026-12-25 · Nineteen planted faults, one for each rule. Each one makes a test of `EditTests` fail. The first run showed four rules with no test, and they have one now.
- 2026-12-25 · Rebased on v0.699. The ledger, the roadmap and the count of the tests are at v0.700.
- 2026-12-25 · Review: one high, one medium and one low finding. The three are corrected, with five more tests and ten more planted faults.
- 2026-12-25 · Second look: the three corrections and ADR-0609 are accepted. One low finding: a name of no face stopped a change. It is corrected, with two tests and three planted faults.
- 2026-12-25 · Rebased on v0.702. The version is v0.704. A new test shows that a typed mass (S3.1) is only supposed after an edit.
- 2026-12-25 · `Each_Command_Takes_A_Moved_Body_That_The_Owned_Kernel_Builds` needed the old fault of `MakeIndependent`, which ADR-0609 item 7 removes. The union now has no fault. The backend then loses the triangles of an operand, so the test keeps its purpose.

## Outcome

The ledger entry of B3.5 in `docs/CURRENT-STATE.md` holds the result.
