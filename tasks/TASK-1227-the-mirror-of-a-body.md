---
id: 1227
title: The mirror of a body, as a new part or as the second half of one body
status: Done
phase: B6.6
opened: 2026-12-25
depends-on: [1219]
governed-by: [0004, 0006, 0007, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0029, 0031, 0033, 0035, 0037, 0039, 0045, 0048, 0049, 0054, 0057, 0058, 0059, 0060, 0070, 0072, 0076, 0083, 0089, 0112, 0114, 0127, 0129, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0185, 0188, 0189, 0190, 0191, 0192, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0204, 0206, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0269, 0270, 0271, 0272, 0274, 0275, 0277, 0279, 0281, 0286, 0287, 0288, 0289, 0290, 0291, 0296, 0297, 0298, 0299, 0301, 0302, 0304, 0401, 0602, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0616, 0617, 0800, 0805, 0807, 0808]
writes:
  create:
    - Design.Core/Commands/MirrorBodyCommand.cs
    - Design.Core/Commands/MirrorBodyCommandHandler.cs
    - Design.Core/Commands/MirrorPlane.cs
    - Design.Core/Commands/Mirrors.cs
    - Design.Core/Commands/SetMirrorCommand.cs
    - Design.Core/Commands/SetMirrorCommandHandler.cs
    - Design.Core/Features/StepPlace.cs
    - Design.Core/ShapeSteps/JoinedMirror.cs
    - Design.Core/ShapeSteps/JoinedMirrorStep.cs
    - Design.Tests/Repeat/MirrorBodyTests.cs
    - docs/adr/0617-the-mirror-of-a-body.md
    - tasks/TASK-1227-the-mirror-of-a-body.md
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Contracts/BodyRecord.cs
    - Design.Core/CommandBus.cs
    - Design.Core/Commands/AddInstanceCommandHandler.cs
    - Design.Core/Commands/AddPatternCommandHandler.cs
    - Design.Core/Commands/InstanceFollow.cs
    - Design.Core/Commands/MakingResults.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Export/StepExport.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/Features/KernelProjection.cs
    - Design.Core/HistoryKinds/MakingFollow.cs
    - Design.Core/HistoryKinds/StepFollow.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/GetBodiesQueryHandler.cs
    - Design.Core/Queries/GetBodyInfoQuery.cs
    - Design.Core/Queries/GetBodyInfoQueryHandler.cs
    - Design.Core/Queries/GetFeaturesQuery.cs
    - Design.Core/Queries/HiddenParts.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/IndependentStep.cs
    - Design.Core/ShapeSteps/ShapeStep.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Core/ShapeSteps/SharedShapeStep.cs
    - Design.Core/Sketch/FeatureGraph.cs
    - Design.Kernel/Geometry.cs
    - Design.Kernel/KernelSolid.cs
    - Design.Kernel/Polygon.cs
    - Design.Tests/Features/ShapeStepTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Rounds/EditTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0262-an-instance-of-a-body.md
    - docs/adr/0610-the-process-of-a-body.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Client.App/Window/**
    - Design.Tests/Repeat/Cases/**
    - docs/design/order.md
---

# TASK-1227 — The mirror of a body, as a new part or as the second half of one body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B6.6 of the plan. A left part and a right part need two drawings now, because a turn never gives a mirror.

## Goal

An agent makes the mirror of a part, and the two parts stay equal after each change.

## Scope (in)

- `MirrorBody` with the modes `new` and `joined`, and `SetMirror` (ADR-0617).
- The exact mirror of a solid in the kernel, the names of the faces, and what the copy takes and does not take.

## Scope (out)

- The tool in the window, and the axis of a round row (B6.7).
- The mirror of a mesh body.

## Acceptance criteria

- [x] REP-10, REP-11, REP-12, REP-20 and REP-29 pass. No case file changes.
- [x] A mirrored solid is closed, its volume is positive, and each face keeps its source.
- [x] The output names the joints, the fits, the screws and the typed mass that the copy does not take.
- [x] Undo, save and open keep the mirrors. The old project files open with the same design.

## Method

- Two judges read no code of the row. The first one mirrors the corners of turned bodies with doubles. The second one counts cubes and says if they are one piece.
- Five planted faults: the order of the corners, the normal of the project, two pieces accepted, no snap to a face, and no turn after two mirrors. Each one makes
  a test of `MirrorBodyTests` fail.

Self-review: the diff was read before the review. A public field that nobody used left `JoinedMirrorStep`.
Review: three medium and two low findings, all corrected. The shape, the place and the volume agree with a second calculation by hand.

## Progress

- 2026-12-25 · The commands, the kernel, the texts, the decision and 20 tests.
- 2026-12-25 · The findings of the review: the typed mass and direction of a copy stay with it, a screw is always named, and the role goes to the copy.

## Outcome

Status: Done · the commit that closes this task · v0.731

The ledger entry of B6.6 in `docs/CURRENT-STATE.md` holds the result.
