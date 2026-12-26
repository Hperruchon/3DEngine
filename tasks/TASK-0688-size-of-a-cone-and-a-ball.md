---
id: 0688
title: The size of a cone and of a ball
status: Done
phase: B2.16
opened: 2026-12-26
depends-on: [0687]
governed-by: [0089, 0245, 0313, 0602]
writes:
  create:
    - Design.Core/Commands/SetConeSizeCommand.cs
    - Design.Core/Commands/SetConeSizeCommandHandler.cs
    - Design.Core/Commands/SetSphereSizeCommand.cs
    - Design.Core/Commands/SetSphereSizeCommandHandler.cs
    - docs/adr/0313-the-size-of-a-cone-and-of-a-sphere.md
    - tasks/TASK-0688-size-of-a-cone-and-a-ball.md
  modify:
    - Client.App.Tests/PrimitiveSizeUiTests.cs
    - Client.App/BodyActions.cs
    - Client.App/OrderRun.cs
    - Client.App/PartSizes.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Window/NumberPad.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/WindowDispatch.cs
    - Design.Core/Commands/CreateConeCommandHandler.cs
    - Design.Core/Commands/CreateSphereCommandHandler.cs
    - Design.Core/Commands/PrimitiveSize.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/ShapeSteps/ConeStep.cs
    - Design.Core/ShapeSteps/FirstStep.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Core/ShapeSteps/SurfaceStep.cs
    - Design.Tests/Commands/PrimitiveSizeTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  delete:

  forbid:
    - testdata/**
---

# TASK-0688: The size of a cone and of a ball

## Motivation

A cone and a ball kept the size of their create (row B2.16). A box and a cylinder can change (ADR-0245).

## Scope (in)

- Two commands, their steps, and the same edit in the window, in the field for an order and for the agent.

## Scope (out)

- The size of a torus, and the drag of a face of a cone.

## Acceptance criteria

- A new size gives the body that a new create of that size gives. The later steps follow. Undo takes it back.
- A size of zero and a step of another kind are refused.

## Outcome

Status: Done · the commit that closes this task · v0.792

## Method

- The code of ADR-0245 does the edit. The two steps of a shape only give their sizes and their mesh.

Self-review: the author read the diff.
