---
id: 0696
title: The lid that is put on
status: Done
phase: B5.13
opened: 2026-12-26
depends-on: [1637, 1645]
governed-by: [0012, 0016, 0018, 0028, 0155, 0194, 0200, 0239, 0245, 0289, 0616, 0618, 0620, 0318]
writes:
  create:
    - Client.App/LidPlan.Rim.cs
    - Client.App.Tests/RimCardTests.cs
    - Design.Core/ShapeSteps/RimShape.cs
    - Design.Tests/Lids/RimTests.cs
    - docs/adr/0318-the-lid-that-is-put-on.md
    - tasks/TASK-0696-the-lid-that-is-put-on.md
  modify:
    - docs/fr/ou-on-en-est.md
    - Client.App.Tests/LidCardTests.cs
    - Client.App/LidArm.cs
    - Client.App/LidPlan.Read.cs
    - Client.App/LidPlan.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Window/FunctionTool.cs
    - Design.Core/Commands/CutForLidCommand.cs
    - Design.Core/Commands/CutForLidCommandHandler.cs
    - Design.Core/Commands/SetLidCommand.cs
    - Design.Core/Commands/SetLidCommandHandler.cs
    - Design.Core/ShapeSteps/HingeShape.cs
    - Design.Core/ShapeSteps/LidCutStep.cs
    - Design.Core/ShapeSteps/LidPair.cs
    - Design.Core/ShapeSteps/LidShape.cs
    - Design.Tests/Lids/LidTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/limits.md
    - eng/test-floor.txt
  delete: []
  forbid: []
---

## Context

Row B5.13 of `docs/design/order.md`. The card of the lid had a lid that slides and a lid that turns, and no lid that is put on.

## Goal

`CutForLid` makes a box and a lid with a rim that goes into the opening, and the card « Emboîté » draws, checks and changes it (ADR-0318).

## Outcome

Status: Done · the commit that closes this task · v0.831

## Method

- 2026-12-26: a second agent calculated the volumes, the gap and the word of four lids before the code. The code gave the same numbers at the first run.
- 2026-12-26: the pictures on 360 x 640 showed buttons under the scroll bar of the card. `FunctionTool` now gives the bar its own room, for each card that scrolls.
- 2026-12-26: two planted faults, each caught by `RimTests`: the whole gap on one side of the rim (3 failures), and the larger of the two high limits (1 failure).
- 2026-12-26: another agent reviewed the change one time and accepted ADR-0318. It found one false "good": a plate of 60.1 mm on an opening of 60 mm rested on the walls,
  but the rim can move by half of its gap, and the plate then leaves one wall. The plate must now be larger than the opening and the gap. Two low findings are corrected: the
  reason for a side of more than 500 mm, and a comment on the gap.
- 2026-12-26: a second look at the correction of the plate found no accepted plate that leaves a wall (800,000 random positions, on one axis and on two).

Self-review: the gap that is larger after the plate is made now has its own limit in the card. The test of the kinds is shorter, so it stays near one second.
