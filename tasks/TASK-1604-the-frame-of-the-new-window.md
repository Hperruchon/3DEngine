---
id: 1604
title: The frame of the new window, its first piece, and the gate that stops the growth of the old window
status: Done
phase: P0.289
opened: 2026-12-25
depends-on: [1603]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0178, 0184, 0186, 0187, 0188, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266, 0268, 0275, 0289, 0291, 0800, 0802]
writes:
  create:
    - tasks/TASK-1604-the-frame-of-the-new-window.md
    - docs/adr/0802-the-pieces-of-the-window.md
    - Client.App/Window/WindowFrame.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/AssemblyMarks.cs
    - Client.App.Tests/AssemblyMarksTests.cs
    - Design.Tests/Governance/WindowPiecesGateTests.cs
    - Design.Tests/Governance/window-old-files.txt
  modify:
    - tasks/TASK-1604-the-frame-of-the-new-window.md
    - docs/adr/0802-the-pieces-of-the-window.md
    - Client.App/Window/WindowFrame.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/AssemblyMarks.cs
    - Client.App.Tests/AssemblyMarksTests.cs
    - Design.Tests/Governance/WindowPiecesGateTests.cs
    - Design.Tests/Governance/window-old-files.txt
    - Client.App/Ui/PanelAction.cs
    - Client.App/Ui/WindowUi.Screws.cs
    - Client.App.Tests/DocumentPathTests.cs
    - Client.App.Tests/FaceArmTests.cs
    - Client.App.Tests/HiddenBodiesTests.cs
    - Client.App.Tests/NumericPadUiTests.cs
    - Client.App.Tests/ProposalArcTests.cs
    - Client.App.Tests/RingDimensionsTests.cs
    - Client.App.Tests/RingToolsTests.cs
    - Client.App.Tests/RowDensityTests.cs
    - Client.App.Tests/SectionViewTests.cs
    - Client.App.Tests/SheetExportTests.cs
    - Client.App.Tests/ShowHiddenTests.cs
    - Client.App.Tests/SketchRenderTests.cs
    - Client.App.Tests/SketchWindowUiTests.cs
    - Client.App/AcceptHold.cs
    - Client.App/FaceArm.cs
    - Client.App/Ui/WindowUi.Pad.cs
    - Client.App/Ui/WindowUi.Part.cs
    - Client.App/Ui/WindowUi.Proposal.cs
    - Client.App/Ui/WindowUi.Sketch.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/WindowDispatch.cs
    - Client.App/Ui/WindowUi.Overlay.cs
    - Client.App/Ui/WindowUi.Constraints.cs
    - Client.App/Ui/Theme.cs
    - Client.App/SessionScreen.cs
    - Client.App.Tests/ScrewMarksTests.cs
    - Design.Tests/Governance/UiLibraryGateTests.cs
    - Design.Tests/Governance/WindowTextGateTests.cs
    - eng/test-floor.txt
    - docs/adr/0027-text-and-panels.md
    - docs/adr/0073-the-phone-cuts-and-keeps-its-document.md
    - docs/adr/0075-a-second-tap-selects-the-face.md
    - docs/adr/0076-the-cylinder.md
    - docs/adr/0077-a-tap-near-an-edge-selects-the-edge.md
    - docs/adr/0082-the-values-on-the-edges-of-the-redesign.md
    - docs/adr/0083-the-mesh-body-and-the-stl-import.md
    - docs/adr/0089-the-cone-the-sphere-and-the-torus-are-closed-meshes.md
    - docs/adr/0100-a-path-line-from-the-document-to-the-selection.md
    - docs/adr/0101-a-focus-on-one-body.md
    - docs/adr/0102-a-project-in-any-folder.md
    - docs/adr/0120-the-sketch-as-in-the-render.md
    - docs/adr/0137-the-flat-views-of-the-camera.md
    - docs/adr/0167-add-a-view-to-a-sheet-from-the-window.md
    - docs/adr/0168-the-sheet-page.md
    - docs/adr/0170-export-a-sheet-from-the-window.md
    - docs/adr/0171-the-section-action-of-the-sheet-page.md
    - docs/adr/0176-put-a-value-on-a-sheet-from-the-window.md
    - docs/adr/0199-a-joint-in-the-window.md
    - docs/adr/0202-the-turn-and-the-snap-of-a-body-in-the-window.md
    - docs/adr/0205-project-files-on-the-phone.md
    - docs/adr/0212-the-mesh-tools-of-the-window.md
    - docs/adr/0222-start-and-the-home-view.md
    - docs/adr/0233-fix-here-and-face-on-face.md
    - docs/adr/0238-the-dispatch-of-the-window-in-a-class-that-a-test-drives.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0257-the-window-draws-each-screw.md
    - docs/adr/0266-drag-a-face-to-change-its-value.md
    - docs/adr/0268-export-step-from-the-window.md
    - docs/adr/README.md
    - docs/templates.md
    - docs/INDEX.md
    - docs/design/lane/leaves.js
    - docs/design/lane/packages-b.js
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
  forbid:
    - Design.Core/**
    - Design.Contracts/**
---

# TASK-1604 — The frame of the new window, its first piece, and the gate that stops the growth of the old window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.289 of `docs/design/order.md`, and its section 5.1. The class `WindowUi` has 28 files that share their fields.

## Goal

New code of the window is a separate piece, and the old window only becomes shorter.

## Scope

In: the frame, the first piece (the lines of the screws), the new name of the actions, and the gates.

Out: each other screen of the old window. The rows of section 5.1 replace them.

## Acceptance criteria

- [x] One small piece is replaced, and its old code is gone.
- [x] A `WindowUi*` file that becomes longer or gets a new method fails a test. A line that calls a piece passes.
- [x] The drawing library in a file outside `Ui/` and `Window/` fails.
- [x] A piece that reads the state of another piece fails a test.
- [x] The pictures of the tests are the same before and after, but for the pictures that also differ between two runs of one build.

## Outcome

Status: Done · see the ledger entry v0.653

## Method

Mechanical: the new name of the actions, in 21 source files and 28 records.
Judgement: the first piece is the drawing of the screws, because it has one state and no input. The pieces keep the namespace
`Client.App.Ui`, because `Client.App.Window` would hide the class `Window` of `Client.Vulkan`. The gate reads types, so it also finds a piece that
another one reaches through the frame.
Weakest: a state in a static class of `Client.App`, outside the two folders, passes the gate. ADR-0802 says it.

Pictures: 75 before and 75 after. At least 68 are the same byte for byte in each run. The 7 others also differ between two
runs of the old build, at the same places. The phone was not started: its sizes are in the picture tests, and the emulator runs after the merge.

Self-review: another agent planted 13 faults and accepted ADR-0802 on condition of its medium corrections. It gave 0 critical, 0 high, 5 medium
and 7 low findings. Corrected: a piece cannot use the old window, `Client.App/Ui/` gets no new file, the files of the frame and of the actions hold
no other state, the total of the lines has a limit, and the ADR says where shared drawing goes. Not corrected: `enforced-by` of ADR-0257
still names one test only, because the field holds one name; its `affects` names the other. The agent did not read the corrections, because no
finding was critical or high.

## Progress

- 2026-12-25: done at v0.653.

- 2026-12-25: the findings of the review are corrected.
- 2026-12-25: the frame, the piece `AssemblyMarks` and the gates work. The desktop shows its window.
- 2026-12-25: the actions of the window have their new name and their new folder.
- 2026-12-25: a picture test of the screws passes on the old code.
- 2026-12-25: opened on the branch `p0289-window-frame`.
