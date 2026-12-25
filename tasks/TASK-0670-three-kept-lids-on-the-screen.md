---
id: 0670
title: Three kept lids go from the scenario to the words on the screen
status: Done
phase: B1.7
opened: 2026-12-25
depends-on: [0669]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0107, 0108, 0113, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0131, 0138, 0140, 0163, 0166, 0167, 0168, 0184, 0187, 0199, 0205, 0206, 0217, 0218, 0221, 0232, 0240, 0243, 0244, 0245, 0246, 0257, 0267, 0268, 0275, 0289, 0291, 0306, 0601, 0800, 0802]
writes:
  create:
    - tasks/TASK-0670-three-kept-lids-on-the-screen.md
    - Client.App.Tests/KeptLidTests.cs
    - Design.Tests/Assembly/LidCase.cs
  modify:
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/AnswerCard.cs
    - Client.App/Window/CheckList.cs
    - Client.App.Tests/FaceArmTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/FunctionToolTests.cs
    - Design.Tests/Scenarios/ScenarioFixtures.cs
    - Design.Tests/Scenarios/ScenarioHarness.cs
    - Design.Tests/Scenarios/ScenarioHarnessTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0244-one-harness-takes-the-builder-of-a-scenario-and-its-criteria.md
    - docs/android-test-sheet.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/roadmap.md
    - eng/scenario-run/ScenarioRun.csproj
    - eng/test-floor.txt
    - tasks/TASK-0670-three-kept-lids-on-the-screen.md
    - Client.App.Tests/KeptLidTests.cs
    - Design.Tests/Assembly/LidCase.cs
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - testdata/**
---

# TASK-0670 — Three kept lids go from the scenario to the words on the screen

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B1.7 of `docs/design/order.md`, and annex 4, "Done when". The check of the gaps and its window exist, but no test went from one kept object to the
words that a person reads.

## Goal

A good lid, a lid that rubs and a pair with no function each give their word, from the kept scenario to the screen, on the size of the PC and of the phone.

## Scope (in)

- The three lids in the harness and in the tests of the window, one new kind of criterion, and the pictures.
- The missing test of `FaceArm.cs`, and the correction of what the pictures show.

## Scope (out)

- The run on the phone: "Pas essayé sur le téléphone". The French texts of the old window files.

## Acceptance criteria

- [x] The three scenarios pass in the harness, and each wrong line fails.
- [x] The window gives the exact French words of each lid on the two sizes.
- [x] On the two sizes, no card covers the counts.

## Method

Eight planted faults each made a test fail: the wait of a new card, the free place of the counts, the end of the question at "Ça tient ?", three parts of the criterion,
the width of the lid that rubs, and one French word.

Mechanical: the builders of the lid. Judgement: the free place is the counts only, because the open lines close at a touch.

Weakest: the lid has two builders, one for the harness and one for the window, because two gates refuse a shared file. Each side holds the gaps 0.33 and
0.10 mm, so a change of one side only makes one of its tests fail. Also, the tests press the true window code with no person and no phone.

Self-review: another agent reviewed the diff and calculated the two cases again. A lid of 62.87 mm has a gap of 0.33 mm, good. A lid of 63.10 mm has
0.10 mm, too tight by 0.04 mm. It found no false "good", no critical and no high finding. One medium and three low findings are corrected: a new card
docked because it read the old place of the counts; two limits of small and lying phones are now in the ledger; and ADR-0244 has the right number of fixtures.

## Progress

- 2026-12-25: opened on the branch `b1-7-pictures`, from main at v0.693. No phone was on the cable.
- 2026-12-25: the review by another agent, and its corrections. Done at v0.694.
