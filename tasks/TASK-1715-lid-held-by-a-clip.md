---
id: 1715
title: A lid that holds only by a clip has its shape, its forces and its place in the list
status: Done
phase: B5.10
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0318, 0614, 0618, 0864]
writes:
  create:
    - tasks/TASK-1715-lid-held-by-a-clip.md
    - docs/adr/0864-a-clip-is-a-rim-lid-with-two-arms.md
    - Design.Core/Queries/LidClipReading.cs
    - Design.Core/ShapeSteps/LidClip.cs
    - Design.Tests/Lids/ClipTests.cs
  modify:
    - Client.App.Tests/CatchToolTests.cs
    - Client.App.Tests/LidCardTests.cs
    - Client.App.Tests/RimCardTests.cs
    - Client.App/CatchCard.cs
    - Client.App/CatchChecks.cs
    - Client.App/LidArm.cs
    - Client.App/LidPlan.Read.cs
    - Client.App/LidPlan.Rim.cs
    - Client.App/LidPlan.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/WindowDispatch.Catch.cs
    - Design.Core/Commands/CutForLidCommand.cs
    - Design.Core/Queries/CatchAnswer.cs
    - Design.Core/Queries/CatchReading.cs
    - Design.Core/ShapeSteps/LidPair.cs
    - Design.Core/ShapeSteps/LidShape.cs
    - Design.Core/ShapeSteps/RimShape.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Lids/CatchInputsTests.cs
    - Design.Tests/Lids/CheckCatchTests.cs
    - docs/adr/0318-the-lid-that-is-put-on.md
    - docs/adr/README.md
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/limits.md
    - docs/register.md
    - docs/design/lane/done.json
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Mechanics/**
---

# TASK-1715 — A lid held by a clip

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row B5.10: the closing "clip" has its sizes, its opening and closing force (low and high), and its place in the list of closings.

## Acceptance criteria

- [x] The card and the answer give the opening and the closing force, low and high.
- [x] The drawn clip 10 x 2.4 x 10 with an undercut of 2.0 is refused. The force refuses it. "It breaks" for exact sizes is STR-15 in `CatchTests`.

## Progress

- 2026-12-27 · The step, the answer, the card, the texts and the documents.

## Outcome

Status: Done · the commit that closes this task · v0.860

## Method

Self-review: no new field, no new code and no change of `Catch.cs`. A lid that is printed flat stays "not verified".

Two planted faults made `ClipTests` fail: the high force of one clip in the place of two, and a quarter of the play in the place of half.
An agent with fresh eyes calculated both drawn clips again. It found no false "good". Its one low finding asks to say in the ledger that the drawn 10 mm clip is refused by the force, and that its line "breaks" is "depends".
The check of the bar below the window uses the drawn sizes, not the made ones. It is a limit of the model at 1 % and gives no word of force.
