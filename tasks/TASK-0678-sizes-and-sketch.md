---
id: 0678
title: The sizes on the part and the sketch in the new window
status: Done
phase: B2.12
opened: 2026-12-26
depends-on: [0677]
governed-by: [0007, 0009, 0019, 0023, 0025, 0027, 0029, 0030, 0032, 0034, 0041, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0146, 0148, 0149, 0150, 0151, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0184, 0186, 0187, 0188, 0190, 0199, 0202, 0205, 0206, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0244, 0245, 0246, 0247, 0249, 0257, 0260, 0261, 0266, 0267, 0268, 0288, 0292, 0306, 0307, 0308, 0309, 0601, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/SizeLabelsTests.cs
    - Client.App.Tests/SketchControlsTests.cs
    - Client.App/Window/SizeLabels.cs
    - Client.App/Window/SketchControls.cs
    - tasks/TASK-0678-sizes-and-sketch.md
  modify:
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/CommandLineTests.cs
    - Client.App.Tests/DesktopFormsTests.cs
    - Client.App.Tests/DimensionLabelsTests.cs
    - Client.App.Tests/DimensionLineTests.cs
    - Client.App.Tests/EdgeValueTests.cs
    - Client.App.Tests/FixedStatusTests.cs
    - Client.App.Tests/FlatViewValuesTests.cs
    - Client.App.Tests/FreeSizeTests.cs
    - Client.App.Tests/MessageLanguageTests.cs
    - Client.App.Tests/MixImageTests.cs
    - Client.App.Tests/NumericPadUiTests.cs
    - Client.App.Tests/PendingChipTests.cs
    - Client.App.Tests/PrimitiveSizeUiTests.cs
    - Client.App.Tests/ResponsiveLayoutTests.cs
    - Client.App.Tests/SheetValueTests.cs
    - Client.App.Tests/SketchGapUiTests.cs
    - Client.App.Tests/SketchLiftImageTests.cs
    - Client.App.Tests/SketchRenderTests.cs
    - Client.App.Tests/SketchValueTests.cs
    - Client.App.Tests/SketchWindowUiTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.App.Tests/TypedValueTests.cs
    - Client.App.Tests/WindowDispatchTests.cs
    - Client.App/EdgeValues.cs
    - Client.App/ProposedValues.cs
    - Client.App/SessionScreen.cs
    - Client.App/SketchActions.cs
    - Client.App/SketchValues.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Overlay.cs
    - Client.App/Ui/WindowUi.Pad.cs
    - Client.App/Ui/WindowUi.Panel.cs
    - Client.App/Ui/WindowUi.Preview.cs
    - Client.App/Ui/WindowUi.Proposal.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/Ui/WindowUi.Sketch.cs
    - Client.App/Ui/WindowUi.Values.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/CommandField.cs
    - Client.App/Window/JointControls.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Core/Sketching/SketchTool.cs
    - Design.Tests/Assembly/LidCase.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - Design.Tests/Scenarios/ScenarioFixtures.cs
    - docs/CURRENT-STATE.md
    - docs/android-test-sheet.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - testdata/**
---

# TASK-0678: The sizes on the part and the sketch in the new window

## Motivation

The labels of the sizes and the window of the sketch were in the old window (row B2.12, `docs/design/screens.md` 2.2).

## Scope (in)

- `Window/SizeLabels.cs` draws each size, reads a press on it and opens its pad. `WindowUi.Values.cs` leaves.
- `Window/SketchControls.cs` has the tools of the sketch, the list of its constraints and its pads. `WindowUi.Sketch.cs` leaves.
- « Percer »: a hole and the end of the circle in one group, so in one undo.

## Scope (out)

- The rows of the details of a part (B2.11, B2.15) and the proposal (B2.13).

## Acceptance criteria

- Each size that `PartSizes` lists for a plate and a disc has a label on PC and phone, and its pad gives the same command.
- A label does not cover another label. It leaves the part when another place is free.
- With a sketch in hand the bar has the tools of `screens.md` 2.2 on PC and phone.
- « Percer » makes a hole of a circle on a part, and one undo gives the circle back (`SketchControlsTests`, scenario `circle-drilled`).

## Outcome

Status: Done · the commit that closes this task · v0.746

## Method

Weakest: no person tried it with a finger on a real phone. The pictures of the PC and the phone were looked at.

Self-review: the sizes were compared with the list of the sizes of the part, and not with one example. That list showed that
a round part had no label for its height. The pictures showed a label of the drawing that the edge of the phone cut, and a
size that covered its circle: both are corrected. `Theme.Refusal` draws the reason of a refusal outside `Window/`, because the gate of the texts
follows the arguments of a reason to names of files.

## Progress

- 2026-12-26: the sizes, with their tests and pictures.
- 2026-12-26: the sketch and « Percer », with their tests, their scenario and pictures.
