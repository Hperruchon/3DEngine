---
id: 0672
title: The window has five spaces, one bar of tools and "Plus"
status: Done
phase: B2.7
opened: 2026-12-25
depends-on: [0671]
governed-by: [0007, 0017, 0019, 0022, 0023, 0025, 0027, 0029, 0030, 0031, 0032, 0034, 0061, 0072, 0073, 0075, 0076, 0077, 0078, 0079, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0109, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0121, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0145, 0148, 0149, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0178, 0184, 0186, 0187, 0188, 0191, 0199, 0202, 0204, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0227, 0228, 0229, 0232, 0233, 0234, 0235, 0237, 0238, 0239, 0240, 0241, 0243, 0245, 0246, 0247, 0249, 0251, 0257, 0260, 0261, 0266, 0268, 0275, 0288, 0289, 0291, 0292, 0306, 0307, 0308, 0401, 0601, 0605, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/BarHand.cs
    - Client.App.Tests/PartsListTests.cs
    - Client.App.Tests/SpaceBarTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/TopBarTests.cs
    - Client.App.Tests/ViewControlsTests.cs
    - Client.App.Tests/WindowFrameTests.cs
    - Client.App/Window/PartsList.cs
    - Client.App/Window/SpaceBar.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/TopBar.cs
    - Client.App/Window/ViewControls.cs
    - docs/adr/0308-the-five-spaces-of-the-window.md
    - tasks/TASK-0672-the-five-spaces-of-the-window.md
  modify:
    - Client.Android/PhoneHost.cs
    - Client.App.Tests/AcceptConsequenceTests.cs
    - Client.App.Tests/AgentForkWindowTests.cs
    - Client.App.Tests/AgentRouteWindowTests.cs
    - Client.App.Tests/AssemblyMarksTests.cs
    - Client.App.Tests/BodyFocusTests.cs
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/CommandLineTests.cs
    - Client.App.Tests/ConstraintViewTests.cs
    - Client.App.Tests/CutUiTests.cs
    - Client.App.Tests/DesktopDocumentTests.cs
    - Client.App.Tests/DesktopFormsTests.cs
    - Client.App.Tests/DimensionImageTests.cs
    - Client.App.Tests/DimensionOverlayTests.cs
    - Client.App.Tests/DocumentPathTests.cs
    - Client.App.Tests/FaceArmTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/FixedControlsTests.cs
    - Client.App.Tests/FixedStatusImageTests.cs
    - Client.App.Tests/FixedStatusTests.cs
    - Client.App.Tests/FlatViewControlsTests.cs
    - Client.App.Tests/FlatViewLinesTests.cs
    - Client.App.Tests/FocusClickTests.cs
    - Client.App.Tests/FontTests.cs
    - Client.App.Tests/GroupRowTests.cs
    - Client.App.Tests/HiddenBodiesTests.cs
    - Client.App.Tests/HistoryArcTests.cs
    - Client.App.Tests/MessageLanguageTests.cs
    - Client.App.Tests/MixImageTests.cs
    - Client.App.Tests/NumericPadUiTests.cs
    - Client.App.Tests/OverlapStatusTests.cs
    - Client.App.Tests/PanelImageTests.cs
    - Client.App.Tests/PartRingTests.cs
    - Client.App.Tests/PhoneTargetTests.cs
    - Client.App.Tests/PrimitiveSizeUiTests.cs
    - Client.App.Tests/ProjectPathTests.cs
    - Client.App.Tests/ProposalArcTests.cs
    - Client.App.Tests/ProposalCaptionTests.cs
    - Client.App.Tests/ProposalPlaceTests.cs
    - Client.App.Tests/ProposalPortraitTests.cs
    - Client.App.Tests/ProposalPreviewWindowTests.cs
    - Client.App.Tests/ProposalWindowTests.cs
    - Client.App.Tests/ProposedSheetTests.cs
    - Client.App.Tests/RejectReasonTests.cs
    - Client.App.Tests/RemoveBodyUiTests.cs
    - Client.App.Tests/ResponsiveLayoutTests.cs
    - Client.App.Tests/RingImageTests.cs
    - Client.App.Tests/RingToolsTests.cs
    - Client.App.Tests/RowDensityTests.cs
    - Client.App.Tests/SectionViewTests.cs
    - Client.App.Tests/SheetAddTests.cs
    - Client.App.Tests/SheetPageTests.cs
    - Client.App.Tests/ShelfLoopWindowTests.cs
    - Client.App.Tests/ShowHiddenTests.cs
    - Client.App.Tests/SketchLiftImageTests.cs
    - Client.App.Tests/SketchWindowUiTests.cs
    - Client.App.Tests/StlOpenTests.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.App.Tests/WaitingWordTests.cs
    - Client.App.Tests/WindowUiTests.cs
    - Client.App/AcceptHold.cs
    - Client.App/BodyActions.cs
    - Client.App/DependantTexts.cs
    - Client.App/DeviceSettings.cs
    - Client.App/SessionBodies.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Constraints.cs
    - Client.App/Ui/WindowUi.Density.cs
    - Client.App/Ui/WindowUi.Fixed.cs
    - Client.App/Ui/WindowUi.History.cs
    - Client.App/Ui/WindowUi.Home.cs
    - Client.App/Ui/WindowUi.Image.cs
    - Client.App/Ui/WindowUi.Orbit.cs
    - Client.App/Ui/WindowUi.Pad.cs
    - Client.App/Ui/WindowUi.Panel.cs
    - Client.App/Ui/WindowUi.Part.cs
    - Client.App/Ui/WindowUi.Preview.cs
    - Client.App/Ui/WindowUi.Proposal.cs
    - Client.App/Ui/WindowUi.Remove.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/Ui/WindowUi.Sheet.cs
    - Client.App/Ui/WindowUi.SheetPage.cs
    - Client.App/Ui/WindowUi.Sketch.cs
    - Client.App/Ui/WindowUi.Views.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/CheckList.cs
    - Client.App/Window/FunctionTool.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Core.Tests/SdlInputTests.cs
    - Client.Vulkan/SdlInput.cs
    - Design.Tests/Governance/WindowTextGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - docs/CURRENT-STATE.md
    - docs/adr/0080-the-fixed-controls-of-the-redesign.md
    - docs/adr/0093-the-layout-of-the-mix-has-no-panel-chrome.md
    - docs/adr/0098-the-command-line.md
    - docs/adr/0100-a-path-line-from-the-document-to-the-selection.md
    - docs/adr/0124-the-selection-after-a-hide-and-the-hidden-bodies-in-the-status-line.md
    - docs/adr/0127-the-fixed-controls-and-the-status-as-in-the-render.md
    - docs/adr/0138-the-controls-of-the-flat-views.md
    - docs/adr/0174-the-tools-of-the-part-on-the-ring-and-a-structure-view.md
    - docs/adr/0175-compact-rows-of-the-structure-view.md
    - docs/adr/0178-show-hidden-on-the-ring-of-the-part-and-the-path-line.md
    - docs/adr/0229-the-status-line-counts-the-overlaps.md
    - docs/adr/0307-the-walls-in-the-one-list-of-the-checks.md
    - docs/adr/README.md
    - docs/android-test-sheet.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - testdata/**
---

# TASK-0672 — The window has five spaces, one bar of tools and "Plus"

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B2.7 of `docs/design/order.md`, and `docs/design/screens.md`, sections 2.1, 2.2, 2.4 and 4.6. The owner accepted the mock-up in `docs/design/mock-up/`.
He waits for this window before he tries the app. The older window has its tools on a ring in the middle of the view, and no space.

## Goal

A person sees five spaces, the tools of the space in one bar, and each other tool under "Plus". Back of Android closes one thing at a time.

## Scope (in)

- The four pieces of the row, `SpaceTools.cs` for the one home of each command, and their place in the frame.
- The end of the old parts that they replace: `WindowUi.Fixed.cs`, `WindowUi.Panel.cs`, `WindowUi.Part.cs` and `WindowUi.Views.cs` lose what the pieces draw.
- Back of Android, in `SdlInput.cs` and `PhoneHost.cs`.
- One fault of `WindowTextGateTests.cs` that refused a correct piece.

## Scope (out)

- The ring, the gestures, the keys Ctrl+1 to 5 and the eye of each line: row B2.8.
- The tools of the pages that the app does not have. They are not drawn.
- The other old parts. They stay, with their English names, until their rows. The run on the phone.

## Acceptance criteria

- [x] The change of space runs as a window test on the size of the PC and on the sizes of the phone.
- [x] Each command that the window offers has one home, and no tool is drawn empty.
- [x] No name of a bar is cut, and each place of a phone is at least 48 by 48.
- [x] Back and Escape close one thing at a time, then go to Dessiner.

## Method

Nine planted faults each made a test fail: six places on a phone; Back that does not go to Dessiner; Back that leaves "Plus" open; a command with no home; a
space that does not open its list; a French name that is too long; a tool that waits and is bright, in the bar and in "Plus"; and Back of Android that gives no key.
The corrections of the review have seven more: Back that closes a menu and the parts together; Back that closes a question and the space; Escape in a field that
changes the space; the false reason of "Plan coté"; a top bar that is silent about what is not verified; a control that waits and is bright; and five places on a
small phone on its side.
The bright tool passed at first, so `A_Tool_That_Waits_Is_Dim` is new.

The gate of the texts followed each call of `Say` when it did not know the type of one value. It thus blamed a correct piece. It now follows the values of
that call only, and two new cases show that it still refuses a text in the code.

Mechanical: the texts, and the tests of the older window that now press a tool of a bar. Judgement: the space of each command that the pages do not name.

Weakest: a selected part on a phone has the old rows and the old ring over it, in English, until rows B2.8 and B2.12.

Self-review: the pictures of the four sizes were read at a low scale. The review of another agent found no critical and no high
fault, six medium and two low ones. All eight are corrected, and each one of the code has a test.

## Progress

- 2026-12-25: opened on the branch `b2-7-spaces`, from main at v0.696.
- 2026-12-25: the pieces of the spaces, the bars and the lists, with their tests and ADR-0308.
- 2026-12-25: the documents, and the eight corrections of the review.
- 2026-12-25: rebased on v0.703. The row ships at v0.705.
