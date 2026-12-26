---
id: 0683
title: The old window leaves
status: Done
phase: B2.15
opened: 2026-12-26
depends-on: [0682]
governed-by: [0007, 0009, 0019, 0022, 0023, 0025, 0027, 0029, 0030, 0032, 0034, 0043, 0056, 0061, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0085, 0086, 0089, 0091, 0092, 0098, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0109, 0110, 0111, 0113, 0114, 0115, 0116, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0145, 0146, 0148, 0149, 0150, 0151, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0184, 0186, 0187, 0188, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0237, 0238, 0240, 0241, 0243, 0245, 0246, 0247, 0249, 0257, 0260, 0261, 0266, 0268, 0275, 0284, 0288, 0289, 0290, 0291, 0292, 0306, 0307, 0308, 0309, 0401, 0601, 0614, 0619, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/AppWindowTests.cs
    - Client.App.Tests/EdgeValueNamesTests.cs
    - Client.App.Tests/LinePaperTests.cs
    - Client.App.Tests/NumberPadTests.cs
    - Client.App.Tests/OldProjectWindowTests.cs
    - Client.App.Tests/OuterSizesTests.cs
    - Client.App.Tests/PartFoldTests.cs
    - Client.App.Tests/SceneMarksTests.cs
    - Client.App.Tests/SizeLabelsSeen.cs
    - Client.App.Tests/SketchWindowTests.cs
    - Client.App.Tests/WindowCommandsTests.cs
    - Client.App.Tests/WindowMeasures.cs
    - Client.App/Ui/AppWindow.cs
    - Client.App/Ui/LibraryContext.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/LinePaper.cs
    - Client.App/Window/NumberPad.cs
    - Client.App/Window/OuterSizes.cs
    - Client.App/Window/PartFold.cs
    - Client.App/Window/SceneMarks.cs
    - tasks/TASK-0683-old-window-leaves.md
  modify:
    - Client.App.Tests/AcceptConsequenceTests.cs
    - Client.App.Tests/AgentForkWindowTests.cs
    - Client.App.Tests/AgentRouteWindowTests.cs
    - Client.App.Tests/AnswerCardTests.cs
    - Client.App.Tests/AssemblyMarksTests.cs
    - Client.App.Tests/BarHand.cs
    - Client.App.Tests/BendingToolTests.cs
    - Client.App.Tests/BodyFocusTests.cs
    - Client.App.Tests/BodyPlaceTests.cs
    - Client.App.Tests/ChainReferenceTests.cs
    - Client.App.Tests/CheckListTests.cs
    - Client.App.Tests/CommandLineTests.cs
    - Client.App.Tests/CommandRun.cs
    - Client.App.Tests/ConstraintViewTests.cs
    - Client.App.Tests/ContourImageTests.cs
    - Client.App.Tests/CurveImageTests.cs
    - Client.App.Tests/DesktopDocumentTests.cs
    - Client.App.Tests/DesktopFormsTests.cs
    - Client.App.Tests/DimensionImageTests.cs
    - Client.App.Tests/DimensionKindTests.cs
    - Client.App.Tests/DimensionLineTests.cs
    - Client.App.Tests/DimensionOverlayTests.cs
    - Client.App.Tests/DrawingPageTests.cs
    - Client.App.Tests/EdgeSelectionTests.cs
    - Client.App.Tests/EdgeValueImageTests.cs
    - Client.App.Tests/EdgeValueTests.cs
    - Client.App.Tests/FaceArmTests.cs
    - Client.App.Tests/FaceSelectionTests.cs
    - Client.App.Tests/FieldKeysTests.cs
    - Client.App.Tests/FileMessagesTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/FixedStatusTests.cs
    - Client.App.Tests/FlatViewWindowTests.cs
    - Client.App.Tests/FocusClickTests.cs
    - Client.App.Tests/FontTests.cs
    - Client.App.Tests/FrameFreePartWindowTests.cs
    - Client.App.Tests/FreeSizeTests.cs
    - Client.App.Tests/GroundImageTests.cs
    - Client.App.Tests/GroundPixels.cs
    - Client.App.Tests/GroupRowTests.cs
    - Client.App.Tests/HiddenChipTests.cs
    - Client.App.Tests/HistoryArcTests.cs
    - Client.App.Tests/ImageControlsTests.cs
    - Client.App.Tests/JoinHoleTests.cs
    - Client.App.Tests/JointTurnTests.cs
    - Client.App.Tests/KeptWorkTests.cs
    - Client.App.Tests/MeshToolTests.cs
    - Client.App.Tests/MessageLanguageTests.cs
    - Client.App.Tests/MixImageTests.cs
    - Client.App.Tests/PanelImageTests.cs
    - Client.App.Tests/PartsListTests.cs
    - Client.App.Tests/PendingChipTests.cs
    - Client.App.Tests/PersonContextWindowTests.cs
    - Client.App.Tests/PhoneTargetTests.cs
    - Client.App.Tests/PrimitiveSizeUiTests.cs
    - Client.App.Tests/ProjectPathTests.cs
    - Client.App.Tests/ProposalPanelTests.cs
    - Client.App.Tests/ProposalPreviewWindowTests.cs
    - Client.App.Tests/ProposedSheetTests.cs
    - Client.App.Tests/QuestionLanguageTests.cs
    - Client.App.Tests/RemoveCardTests.cs
    - Client.App.Tests/ResponsiveLayoutTests.cs
    - Client.App.Tests/RingToolsTests.cs
    - Client.App.Tests/SectionControlsTests.cs
    - Client.App.Tests/SectionViewTests.cs
    - Client.App.Tests/SheetAddTests.cs
    - Client.App.Tests/SheetExportTests.cs
    - Client.App.Tests/SheetPageTests.cs
    - Client.App.Tests/SheetSectionPageTests.cs
    - Client.App.Tests/SheetTitlePageTests.cs
    - Client.App.Tests/SheetValueTests.cs
    - Client.App.Tests/ShelfLoopWindowTests.cs
    - Client.App.Tests/SizeLabelsTests.cs
    - Client.App.Tests/SketchControlsTests.cs
    - Client.App.Tests/SketchGapUiTests.cs
    - Client.App.Tests/SketchLiftImageTests.cs
    - Client.App.Tests/SketchOverlayTests.cs
    - Client.App.Tests/SketchRenderTests.cs
    - Client.App.Tests/SketchValueTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/StartAndHomeViewTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App.Tests/StlOpenTests.cs
    - Client.App.Tests/ThemeTests.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.App.Tests/TopBarTests.cs
    - Client.App.Tests/TypedValueTests.cs
    - Client.App.Tests/ViewControlsTests.cs
    - Client.App.Tests/WindowDispatchTests.cs
    - Client.App/BodyActions.cs
    - Client.App/DimensionOverlay.cs
    - Client.App/EdgeValues.cs
    - Client.App/FaceDrag.cs
    - Client.App/FaceOverlay.cs
    - Client.App/HistorySteps.cs
    - Client.App/OrderRun.cs
    - Client.App/PartSizes.cs
    - Client.App/ProjectFiles.cs
    - Client.App/SceneRenderer.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Window/AnswerCard.cs
    - Client.App/Window/DrawingPage.cs
    - Client.App/Window/FileMessages.cs
    - Client.App/Window/HistoryList.cs
    - Client.App/Window/PartsList.cs
    - Client.App/Window/SectionControls.cs
    - Client.App/Window/SizeLabels.cs
    - Client.App/Window/TopBar.cs
    - Client.App/Window/ViewControls.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.Sheet.cs
    - Client.App/WindowDispatch.cs
    - Client.Core.Tests/DimensionsTests.cs
    - Client.Core/Measuring/Dimensions.cs
    - Client.Desktop/DesktopHost.cs
    - Design.Tests/Governance/AffectsCitationGateTests.cs
    - Design.Tests/Governance/UiLibraryGateTests.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/WindowPiecesGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - README.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0027-text-and-panels.md
    - docs/adr/0034-sketch-tools.md
    - docs/adr/0080-the-fixed-controls-of-the-redesign.md
    - docs/adr/0081-the-tool-ring-of-the-redesign.md
    - docs/adr/0082-the-values-on-the-edges-of-the-redesign.md
    - docs/adr/0086-the-tools-of-the-sketch-on-the-ring.md
    - docs/adr/0091-the-fonts-of-the-redesign.md
    - docs/adr/0098-the-command-line.md
    - docs/adr/0100-a-path-line-from-the-document-to-the-selection.md
    - docs/adr/0108-the-look-of-the-render.md
    - docs/adr/0113-the-layout-at-each-phone-size-and-small-window.md
    - docs/adr/0120-the-sketch-as-in-the-render.md
    - docs/adr/0123-the-sketch-that-made-a-body-is-found-along-the-first-input.md
    - docs/adr/0124-the-selection-after-a-hide-and-the-hidden-bodies-in-the-status-line.md
    - docs/adr/0125-each-dimension-says-what-it-measures.md
    - docs/adr/0127-the-fixed-controls-and-the-status-as-in-the-render.md
    - docs/adr/0129-the-findings-of-the-review-of-2026-11-14.md
    - docs/adr/0135-the-arc-of-a-proposal-on-a-portrait-display.md
    - docs/adr/0163-the-desktop-window-resizes-and-maximizes.md
    - docs/adr/0166-the-lines-of-the-sheet-in-a-flat-view.md
    - docs/adr/0172-the-layout-of-small-windows-and-of-each-state.md
    - docs/adr/0174-the-tools-of-the-part-on-the-ring-and-a-structure-view.md
    - docs/adr/0176-put-a-value-on-a-sheet-from-the-window.md
    - docs/adr/0221-the-scale-and-the-targets-of-the-phone.md
    - docs/adr/0229-the-status-line-counts-the-overlaps.md
    - docs/adr/0234-the-kind-of-each-dimension.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0307-the-walls-in-the-one-list-of-the-checks.md
    - docs/adr/0308-the-five-spaces-of-the-window.md
    - docs/adr/0800-the-texts-of-the-window-are-in-language-files.md
    - docs/adr/0802-the-pieces-of-the-window.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/screens.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/glossary.md
    - docs/images/window.png
    - docs/limits.md
    - docs/templates.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  delete:
    - Client.App.Tests/BodyRowsImageTests.cs
    - Client.App.Tests/BodyRowsRenderTests.cs
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/DimensionLabelsTests.cs
    - Client.App.Tests/FlatViewLinesTests.cs
    - Client.App.Tests/NumericPadUiTests.cs
    - Client.App.Tests/SketchWindowUiTests.cs
    - Client.App.Tests/WindowUiTests.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Density.cs
    - Client.App/Ui/WindowUi.Fixed.cs
    - Client.App/Ui/WindowUi.Overlay.cs
    - Client.App/Ui/WindowUi.Pad.cs
    - Client.App/Ui/WindowUi.Panel.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/Ui/WindowUi.Views.cs
    - Client.App/Ui/WindowUi.cs
    - Design.Tests/Governance/window-old-files.txt
    - docs/adr/0084-the-rows-of-the-selected-body.md
    - docs/adr/0087-constrain-on-the-ring-of-a-sketch.md
    - docs/adr/0088-the-window-of-a-sketch-beside-its-ring.md
    - docs/adr/0093-the-layout-of-the-mix-has-no-panel-chrome.md
    - docs/adr/0095-the-look-of-the-orbit-ring.md
    - docs/adr/0097-the-rows-of-a-sketch-take-the-place-of-the-panel.md
    - docs/adr/0099-the-rows-of-a-selected-body-take-the-place-of-the-panel.md
    - docs/adr/0117-the-rows-of-a-body-as-in-the-render.md
    - docs/adr/0131-the-rows-under-the-part-on-a-portrait-display.md
    - docs/adr/0175-compact-rows-of-the-structure-view.md
    - docs/adr/0178-show-hidden-on-the-ring-of-the-part-and-the-path-line.md
  forbid:
    - testdata/**
---

# TASK-0683: The old window leaves

## Motivation

The files `Client.App/Ui/WindowUi*.cs` held the last functions of the old window (row B2.15, the last row of milestone 2).

## Scope (in)

Each function of the old window has its new place in this list.

| Function of the old window | Its place now |
|---|---|
| Pad of the numbers, its keys and its unit | `Window/NumberPad.cs` |
| Marks of a sketch, a face, a target and a plate | `Window/SceneMarks.cs` |
| Outer sizes of the selected part | `Window/OuterSizes.cs` |
| Paper and scale of the hidden and visible lines | `Window/LinePaper.cs` |
| Name, rename, state, fault and "Made from" of the selected part | `Window/PartFold.cs`, closed until a press. The reason of a fault shows under the pointer too |
| Values of the selected part | The sizes on the part, and in words in the open fold |
| "Hidden too", and the text of a face, an edge and a size | The open fold |
| Message of the document | `Window/TopBar.cs` (B2.7) |
| Values that a proposal changes | `Window/ProposalView.cs` and `Window/SizeLabels.cs` (B2.13) |
| Commands of the parts, the views and the values | `Ui/WindowCommands.cs` |
| Input, frame, actions, free part of the scene | `Ui/AppWindow.cs` |
| Fonts, atlas, style and input of Dear ImGui | `Ui/LibraryContext.cs` |
| "Compact rows" and "Touch rows" | They leave: `docs/design/order.md` gives one height, 30 on the PC and the finger size on a phone |
| "Now, then the proposed value" in the rows | The size on the part shows both (B2.13) |
| Export with no question for an existing file | A question: Replace, Choose another name, Back (V262) |
| Texts of the sizes and of the faces in English | The two language files |

## Scope (out)

- The five tasks whole (row B6.8).

## Acceptance criteria

- No file `WindowUi*` is left, and each function of the list above has a test in its new place.
- Proof B of `docs/design/annex.md`, section 6, passes.
- An export of STL, STEP or a drawing asks before it replaces a file that the person did not name (finding V262).

## Outcome

Status: Done · the commit that closes this task · v0.764

## Method

- The functions left in small commits, each one with green tests of the window.
- The test of the keys of the old pad (its need for a height) left with the old layout; `NumberPadTests` judges the new one on each display size.
- No planted fault: no calculation changes (ADR-0614).

Self-review: I read the whole diff against v0.763 and compared each member of the old files with the list above. The gate of the pieces found
one real fault, `OuterSizes` that read `SizeLabels`; it is corrected. The pictures of both old projects were looked at on both sizes.
The review (engine-review, one look) gave one medium and four low findings; the ledger says which ones are corrected.
