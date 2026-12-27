---
id: 1723
title: The lip of a lid that slides can be slanted, so nothing hangs in the print
status: Done
phase: B8.4
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0616, 0618, 0816, 0869]
writes:
  create:
    - tasks/TASK-1723-a-slanted-lip.md
    - docs/adr/0869-a-slanted-lip-lies-on-its-slope.md
    - Design.Core/Queries/PrintedSlopes.cs
    - Design.Tests/Lids/SlopedLipTests.cs
  modify:
    - Client.App.Tests/LidPlanTests.cs
    - Client.App.Tests/MakingPageTests.cs
    - Client.App/LidArm.cs
    - Client.App/LidPlan.Read.cs
    - Client.App/LidPlan.cs
    - Client.App/MakingChecks.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Window/WindowAction.cs
    - Client.App/WindowDispatch.Lid.cs
    - Client.App/WindowDispatch.cs
    - Design.Core/Commands/CutForLidCommand.cs
    - Design.Core/Commands/CutForLidCommandHandler.cs
    - Design.Core/Commands/SetLidCommand.cs
    - Design.Core/Commands/SetLidCommandHandler.cs
    - Design.Core/Queries/CatchAnswer.cs
    - Design.Core/Queries/CatchShape.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/CheckMakingQuery.cs
    - Design.Core/Queries/CheckMakingQueryHandler.cs
    - Design.Core/Queries/MeasuredGap.cs
    - Design.Core/Queries/PrintedHeights.cs
    - Design.Core/ShapeSteps/LidArms.cs
    - Design.Core/ShapeSteps/LidCutStep.cs
    - Design.Core/ShapeSteps/LidPair.cs
    - Design.Core/ShapeSteps/LidShape.cs
    - Design.Tests/Lids/LidTests.cs
    - docs/adr/0616-the-lid-that-slides-and-the-place-of-its-stop.md
    - docs/adr/0618-the-catch-of-the-lid-that-slides.md
    - docs/adr/0816-the-layers-of-a-printed-part.md
    - docs/adr/README.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/limits.md
    - eng/quick-check/slow-tests.txt
    - docs/design/lane/done.json
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Mechanics/**
---

# TASK-1723 — The slanted lip

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row B8.4: the option « lèvre en biais à 45° » of the lid that slides. Nothing hangs in the print, and the box 1 does not change.

## Acceptance criteria

- [x] Nothing hangs on the sizes of the box 1, and the line of the lip is absent, not "good".
- [x] The gap is 0.2262 along the normal and 0.33 in height. With layers of 0.08 mm, IT9 is good and IT11 depends (M7-29).
- [x] The catch keeps its sizes. Its hold counts the push of the slope: 0.482 N, 2.59 times, 14 g of sure contents.

## Progress

- 2026-12-27 · The field, the shape, the gap, the print, the hold, the window and the documents.

## Outcome

Status: Done · the commit that closes this task · v0.867

## Method

Self-review: no new command and no new code. An absent `lipRise` gives the flat lip. `Bars/Catch.cs` and the case files do not change.

Two planted faults made `SlopedLipTests` fail: half of the effect of the widths on the gap, and a hold without the push of the slope.
A separate small calculation compared the drawn gap on 60 random sizes. It agreed on the 34 sizes that a lid can have, to 2e-14.

Another agent (`engine-review`) read the diff and calculated the gap and the hold of M7-29 again by hand. It has no finding and accepts ADR-0869.
It ran no program. It saw no test of the refusals of the ribs: too low, too high and no room.
A flat lid with a raised grip can now have the reason "arm-shape" in place of "box-shape". At three heights both are "not verified".
