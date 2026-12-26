---
id: 0681
title: The history and the marks of joints and screws in the new window
status: Done
phase: B2.18
opened: 2026-12-26
depends-on: [0680]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0190, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0237, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266, 0268, 0275, 0288, 0289, 0291, 0292, 0307, 0308, 0309, 0601, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/HistoryListTests.cs
    - Client.App/Window/HistoryList.cs
    - tasks/TASK-0681-history-in-the-window.md
  modify:
    - Client.App.Tests/AssemblyMarksTests.cs
    - Client.App.Tests/ConstraintViewTests.cs
    - Client.App.Tests/FixedStatusTests.cs
    - Client.App.Tests/GroupRowTests.cs
    - Client.App.Tests/HomeStateCollectionTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/HistorySteps.cs
    - Client.App/SessionScreen.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/AssemblyMarks.cs
    - Client.App/Window/PartsList.cs
    - Client.App/Window/ViewControls.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-old-files.txt
    - docs/CURRENT-STATE.md
    - docs/adr/0232-the-constraints-in-the-view.md
    - docs/adr/0235-groups-of-bodies.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  delete:
    - Client.App/Ui/WindowUi.Constraints.cs
  forbid:
    - testdata/**
---

# TASK-0681: The history and the marks of joints and screws in the new window

## Motivation

The window showed no step after the older ring left (row B2.18, `docs/design/screens.md` 2.3 and 2.4). The marks of the constraints were in a file of the older window.

## Scope (in)

- `HistoryList.cs` is « Histoire »: each step in effect, the last one first. It is under the parts on a PC, and in the ⋯ menu of a phone.
- `HistorySteps.Project` and `OfProject` find the part or the sketch of each step.
- `AssemblyMarks.cs` draws the marks of joints, constraints and screws. One switch hides them. `WindowUi.Constraints.cs` leaves.

## Scope (out)

- The sheet and the section (row B2.14), and the rest of the older window (row B2.15).

## Acceptance criteria

- Each step of each kept project shows with a text, and a press shows its part or opens its sketch.
- Each command has a text, and the list finds each thing that a command names.
- The marks show and hide, on a PC and on a phone.
- On a phone the list stays in the lower half, and it closes after a press.

## Outcome

Status: Done · the commit that closes this task · v0.754

## Method

- The test finds the steps in effect a second way, from the undo and the redo of the log. A list of the commands comes from the code, so a new command cannot stay without a text.
- No planted fault and no reviewer: no calculation, no gap and no form of a saved project changes (ADR-0614).
- Pictures on a PC and on a phone in French, seen by the agent.

Self-review: the diff was read before the merge. The first run found a step with no text (`NoOp`), a sheet above the middle of a phone, and « Vues » outside the menu of a phone on its side. Each one is corrected.
