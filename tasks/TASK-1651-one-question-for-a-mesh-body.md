---
id: 1651
title: One question for a mesh body
status: Done
phase: P0.520
opened: 2026-12-26
depends-on: []
governed-by: [0083, 0292]
writes:
  create:
    - Design.Core/ExactSolid.cs
    - Design.Tests/Governance/ExactSolidGateTests.cs
    - tasks/TASK-1651-one-question-for-a-mesh-body.md
  modify:
    - Client.App/SessionScreen.cs
    - Client.App/SheetPlacement.cs
    - Client.App/Window/PlaceControls.cs
    - Client.App/WindowDispatch.cs
    - Design.Core/Commands/AddSketchReferenceCommandHandler.cs
    - Design.Core/Commands/BooleanStep.cs
    - Design.Core/Commands/CreateDatumCommandHandler.cs
    - Design.Core/Commands/EdgeCutHandler.cs
    - Design.Core/Commands/FitResults.cs
    - Design.Core/Commands/HoleCommandHandler.cs
    - Design.Core/Commands/JointResults.cs
    - Design.Core/Commands/MirrorBodyCommandHandler.cs
    - Design.Core/Commands/RepeatShapeCommandHandler.cs
    - Design.Core/Commands/RotateCommandHandler.cs
    - Design.Core/Commands/SubtractCommandHandler.cs
    - Design.Core/Commands/TranslateCommandHandler.cs
    - Design.Core/Drawing/DimensionLines.cs
    - Design.Core/Drawing/ViewEdges.cs
    - Design.Core/Export/MakingSheetExport.cs
    - Design.Core/Export/StepExport.cs
    - Design.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/CheckInterferenceQueryHandler.cs
    - Design.Core/Queries/GetFaceAtQueryHandler.cs
    - Design.Core/Queries/GetFacesQueryHandler.cs
    - Design.Core/Queries/MeasureTarget.cs
    - Design.Core/Queries/UnreadBodies.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/templates.md
    - Client.App/SessionBodies.cs
  forbid:
    - Design.Contracts/**
    - CLAUDE.md
---

## Context
R-0500. Many files asked if a body is a mesh file by the text of its kind. No test named a forgotten file.

## Goal
One member answers if a body has an exact solid. A gate refuses another comparison with the kind.

## Scope (in)
- `ExactSolid.HasExactSolid` in `Design.Core`, and its calls: 23 files of `Design.Core` and 5 files of `Client.App`.
- `ExactSolidGateTests`, its row in `docs/templates.md`, and the close of R-0500.

## Scope (out)
- R-0109.
- A change of behaviour, of an answer or of a saved form.

## Acceptance criteria
- [x] Each comparison outside the import step and the member calls the member.
- [x] The gate fails with one old comparison put back.
- [x] The build and the tests of the change pass.

## Progress
- 2026-12-26: R-0500 says eighteen files. The count is 23 files of `Design.Core` with 24 comparisons, and 5 files of `Client.App` with 7 comparisons.
- 2026-12-26: the window holds the kind of a body and not its record. It calls the member with the kind.
- 2026-12-26: the old comparison in `RotateCommandHandler.cs` made the gate fail with its file and line.
- 2026-12-26: no place stays. The import step keeps the kind: it declares it and gives it to the new body.
- 2026-12-26: an instance of a mesh body has the kind of an instance, so the member answers true for it, as each old comparison did. Nobody read in this
  task what each caller then answers for such an instance.
- 2026-12-26: the first quick check found two faults: the new file cited an ADR outside its affects field, and the closed entry had not its line. Both are corrected.

## Outcome
Status: Done · the commit that closes this task · v0.771

## Method
Mechanical: the replacement of the comparisons.
Judgement:  the window is not in the text of the row. Its places ask the same question, so they move too.
Weakest:    the gate reads two texts, the name of the constant and the text of the kind. A kind that a program builds in another way passes.
Self-review: the diff was read before the commit.
