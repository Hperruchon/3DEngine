---
id: 1645
title: The hinge with a bought pin
status: Done
phase: B5.8
opened: 2026-12-26
depends-on: [1229, 1637]
governed-by: [0004, 0012, 0016, 0018, 0021, 0028, 0031, 0033, 0037, 0060, 0083, 0089, 0112, 0143, 0153, 0155, 0158, 0180, 0181, 0191, 0193, 0194, 0197, 0198, 0200, 0206, 0226, 0235, 0239, 0240, 0242, 0245, 0247, 0249, 0254, 0255, 0259, 0262, 0263, 0265, 0275, 0276, 0283, 0286, 0288, 0289, 0291, 0299, 0303, 0305, 0403, 0602, 0609, 0611, 0616, 0618, 0620, 0805, 0810]
writes:
  create:
    - Design.Core/Queries/PressedPins.cs
    - Design.Core/ShapeSteps/HingeShape.cs
    - Design.Core/ShapeSteps/LidPair.cs
    - Design.Tests/Lids/HingeTests.cs
    - Design.Tests/Queries/PressedPinTests.cs
    - docs/adr/0620-the-hinge-of-a-lid-with-a-bought-pin.md
    - tasks/TASK-1645-the-hinge-with-a-bought-pin.md
  modify:
    - Design.Core/Commands/CreateLidCommandHandler.cs
    - Design.Core/Commands/CutForLidCommand.cs
    - Design.Core/Commands/CutForLidCommandHandler.cs
    - Design.Core/Commands/SetLidCommand.cs
    - Design.Core/Commands/SetLidCommandHandler.cs
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/ShapeSteps/LidArms.cs
    - Design.Core/ShapeSteps/LidCutStep.cs
    - Design.Core/ShapeSteps/LidShape.cs
    - Design.Core/ShapeSteps/LidStep.cs
    - Design.Tests/Lids/LidTests.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Objects/ObjectFile.cs
    - Design.Tests/Objects/ObjectFileTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - docs/adr/0616-the-lid-that-slides-and-the-place-of-its-stop.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - eng/test-floor.txt
  delete:
    - Design.Tests/Queries/PlantedFaults/KnownFalseRefusalTests.cs
  forbid: []
---

## Context

Row B5.8 of `docs/design/order.md`. The good hinge box was "stuck", because its pin is larger than its hole. No command made a hinge.

## Goal

`CutForLid` makes the hinge box for a bought pin, and the order of assembly lets a pressed pin leave along its axis only (ADR-0620).

## Scope (in)

- The kind `hinge` in `CutForLid`, `CreateLid` and `SetLid`.
- The rule of the pressed pin in `CheckAssemblyOrder`.
- The six faults of the sheet, the balance of the lid as numbers, and the sizes of the bought parts at their limits.

## Scope (out)

- The word for what falls or stays closed by its weight (B11.15), the card in the window (B5.3) and the tilt (B5.7).
- The word of a pair near a round face (R-0200).

## Acceptance criteria

- [x] The good hinge box has a complete order, and it is free from 0 to 110 degrees.
- [x] The pin between two closed ends (2-F) is refused, and the answer names the pin.
- [x] The six faults of the sheet are refused.
- [x] No planted fault gets "good".
- [x] An old lid opens with the same design.

## Outcome

Status: Done · the commit that closes this task · v0.765

## Method

Mechanical: the samples of the saved file, the lists and the counts.
Judgement:  the ring that opens the hole for the pin, and the place of the axis.
Weakest:    the pin is the parent of the joint, because a round face of a later step gives no axis.
Self-review: I read the diff of each file. The read found that two sizes of the other kind had no test that refuses them; a test has them now.

## Progress

- 2026-12-26: opened on the branch `b5-8-hinge`. A judge with its own solids and formulas compares the hinge with random sizes and directions. Four planted faults
  on the word are caught. The tests did not see two of them first, so a head of 3.1 mm and a pin of 3.01 mm hold them now. A fifth one, one ring through two knuckles,
  changes no word: it opens only what is within 0.01 mm of the pin.
- 2026-12-26: the review found one high fault. The ring for the pin is 0.5 % larger than the pin, so a head of 60.2 mm on a pin of 60 mm left. Now such a head keeps
  the hole closed and the pin is stuck. Five heads of the review are a test.
- 2026-12-26: the quick check found two rules that the code broke: a file outside `ShapeSteps` named the type of a step, and a part of `CheckFits` kept the document. Both are corrected.
- 2026-12-26: the second look accepts the correction and ADR-0620, with no new finding. The row is closed.
