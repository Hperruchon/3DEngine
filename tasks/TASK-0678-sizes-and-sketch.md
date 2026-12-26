---
id: 0678
title: The sizes on the part and the sketch in the new window
status: Active
phase: B2.12
opened: 2026-12-26
depends-on: [0677]
governed-by: [0082, 0105, 0120, 0308, 0800, 0802]
writes:
  create:
    - Client.App.Tests/SizeLabelsTests.cs
    - Client.App/Window/SizeLabels.cs
    - tasks/TASK-0678-sizes-and-sketch.md
  modify:
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/DimensionLabelsTests.cs
    - Client.App.Tests/DimensionLineTests.cs
    - Client.App.Tests/EdgeValueTests.cs
    - Client.App.Tests/FlatViewValuesTests.cs
    - Client.App.Tests/FreeSizeTests.cs
    - Client.App.Tests/MessageLanguageTests.cs
    - Client.App.Tests/MixImageTests.cs
    - Client.App.Tests/NumericPadUiTests.cs
    - Client.App.Tests/PendingChipTests.cs
    - Client.App.Tests/PrimitiveSizeUiTests.cs
    - Client.App.Tests/SheetValueTests.cs
    - Client.App.Tests/SketchValueTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App.Tests/TypedValueTests.cs
    - Client.App.Tests/WindowDispatchTests.cs
    - Client.App/EdgeValues.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Overlay.cs
    - Client.App/Ui/WindowUi.Pad.cs
    - Client.App/Ui/WindowUi.Preview.cs
    - Client.App/Ui/WindowUi.Proposal.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/Ui/WindowUi.Values.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/CommandField.cs
    - Client.App/Window/JointControls.cs
    - Client.App/Window/WindowFrame.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
  forbid:
    - testdata/**
---

# TASK-0678: The sizes on the part and the sketch in the new window

## Motivation

The labels of the sizes and the window of the sketch were in the old window (row B2.12, `docs/design/screens.md` 2.2).

## Scope (in)

- `Window/SizeLabels.cs` draws each size, reads a press on it and opens its pad. `WindowUi.Values.cs` leaves.

## Scope (out)

- The rows of the details of a part (B2.11, B2.15) and the proposal (B2.13).

## Acceptance criteria

- Each size that `PartSizes` lists for a plate and a disc has a label on PC and phone, and its pad gives the same command.
- A label does not cover another label. It leaves the part when another place is free.

## Outcome

Status: Active

## Method

Weakest: no person tried it with a finger on a real phone. The pictures of the PC and the phone were looked at.

Self-review: the sizes were compared with the list of the sizes of the part, and not with one example. That list showed that
a round part had no label for its height.

## Progress

- 2026-12-26: the sizes, with their tests and pictures.
