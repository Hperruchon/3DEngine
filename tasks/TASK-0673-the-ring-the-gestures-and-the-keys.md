---
id: 0673
title: A long press opens the ring, and the keys follow the tools
status: Done
phase: B2.8
opened: 2026-12-25
depends-on: [0672]
governed-by: [0007, 0009, 0017, 0019, 0022, 0023, 0025, 0026, 0027, 0029, 0030, 0032, 0034, 0038, 0041, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0096, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0145, 0148, 0149, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0184, 0186, 0187, 0188, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0247, 0249, 0257, 0260, 0261, 0266, 0268, 0275, 0288, 0289, 0291, 0292, 0306, 0307, 0308, 0309, 0401, 0601, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/CollisionTests.cs
    - Client.App.Tests/CommandRun.cs
    - Client.App.Tests/FieldKeysTests.cs
    - Client.App.Tests/GestureFadeTests.cs
    - Client.App.Tests/HiddenChipTests.cs
    - Client.App.Tests/JointControlsTests.cs
    - Client.App.Tests/PlaceControlsTests.cs
    - Client.App.Tests/RemoveCardTests.cs
    - Client.App/Window/FieldKeys.cs
    - Client.App/Window/HiddenChip.cs
    - Client.App/Window/JointControls.cs
    - Client.App/Window/PlaceControls.cs
    - Client.App/Window/RemoveCard.cs
    - Client.App/Window/ToolRing.cs
    - docs/adr/0309-the-ring-the-gestures-and-the-keys.md
    - tasks/TASK-0673-the-ring-the-gestures-and-the-keys.md
  modify:
    - Client.App.Tests/AcceptConsequenceTests.cs
    - Client.App.Tests/AgentForkWindowTests.cs
    - Client.App.Tests/AgentRouteWindowTests.cs
    - Client.App.Tests/AnswerCardTests.cs
    - Client.App.Tests/BarHand.cs
    - Client.App.Tests/BendingToolTests.cs
    - Client.App.Tests/BodyActionsTests.cs
    - Client.App.Tests/BodyFocusTests.cs
    - Client.App.Tests/BodyPlaceTests.cs
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/CornerRingLabelsTests.cs
    - Client.App.Tests/DimensionLabelsTests.cs
    - Client.App.Tests/DimensionOverlayTests.cs
    - Client.App.Tests/DocumentPathTests.cs
    - Client.App.Tests/EdgeValueTests.cs
    - Client.App.Tests/FaceSelectionTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/FlatViewControlsTests.cs
    - Client.App.Tests/FlatViewLinesTests.cs
    - Client.App.Tests/FontTests.cs
    - Client.App.Tests/FrameFreePartWindowTests.cs
    - Client.App.Tests/HistoryArcTests.cs
    - Client.App.Tests/JointTurnTests.cs
    - Client.App.Tests/MeshToolTests.cs
    - Client.App.Tests/MessageLanguageTests.cs
    - Client.App.Tests/MixImageTests.cs
    - Client.App.Tests/NumericPadUiTests.cs
    - Client.App.Tests/PersonContextWindowTests.cs
    - Client.App.Tests/PhoneTargetTests.cs
    - Client.App.Tests/PrimitiveSizeUiTests.cs
    - Client.App.Tests/ProposalArcTests.cs
    - Client.App.Tests/ProposalCaptionTests.cs
    - Client.App.Tests/ProposalPlaceTests.cs
    - Client.App.Tests/ProposalPortraitTests.cs
    - Client.App.Tests/ProposalPreviewWindowTests.cs
    - Client.App.Tests/ProposalWindowTests.cs
    - Client.App.Tests/RejectReasonTests.cs
    - Client.App.Tests/RemoveBodyUiTests.cs
    - Client.App.Tests/ResponsiveLayoutTests.cs
    - Client.App.Tests/RingDimensionsTests.cs
    - Client.App.Tests/RingImageTests.cs
    - Client.App.Tests/RingShortcutTests.cs
    - Client.App.Tests/RingTapTests.cs
    - Client.App.Tests/RingToolsTests.cs
    - Client.App.Tests/RingTurnTests.cs
    - Client.App.Tests/SectionViewTests.cs
    - Client.App.Tests/ShelfLoopWindowTests.cs
    - Client.App.Tests/SketchLiftImageTests.cs
    - Client.App.Tests/SketchRenderTests.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.App.Tests/WindowDispatchTests.cs
    - Client.App.Tests/WindowUiTests.cs
    - Client.App/BodyActions.cs
    - Client.App/DeviceSettings.cs
    - Client.App/FitCard.cs
    - Client.App/FitChecks.cs
    - Client.App/HistorySteps.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/TurnHandle.cs
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.History.cs
    - Client.App/Ui/WindowUi.Image.cs
    - Client.App/Ui/WindowUi.Joint.cs
    - Client.App/Ui/WindowUi.Orbit.cs
    - Client.App/Ui/WindowUi.Overlay.cs
    - Client.App/Ui/WindowUi.Part.cs
    - Client.App/Ui/WindowUi.Place.cs
    - Client.App/Ui/WindowUi.Preview.cs
    - Client.App/Ui/WindowUi.Proposal.cs
    - Client.App/Ui/WindowUi.Remove.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/Ui/WindowUi.Section.cs
    - Client.App/Ui/WindowUi.Sketch.cs
    - Client.App/Ui/WindowUi.Views.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/AnswerCard.cs
    - Client.App/Window/AssemblyMarks.cs
    - Client.App/Window/SpaceBar.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/ViewControls.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Core.Tests/GizmoTests.cs
    - Client.Core.Tests/IntentParityTests.cs
    - Client.Core.Tests/SdlInputTests.cs
    - Client.Core/Gizmo/TranslateGizmo.cs
    - Client.Core/Input/InputSamples.cs
    - Client.Core/Input/IntentMachine.cs
    - Client.Core/Input/Intents.cs
    - Client.Vulkan/SdlInput.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - docs/CURRENT-STATE.md
    - docs/adr/0026-intent-layer.md
    - docs/adr/0029-selection-and-hide-gestures.md
    - docs/adr/0081-the-tool-ring-of-the-redesign.md
    - docs/adr/0086-the-tools-of-the-sketch-on-the-ring.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/0095-the-look-of-the-orbit-ring.md
    - docs/adr/0104-the-history-arc.md
    - docs/adr/0108-the-look-of-the-render.md
    - docs/adr/0116-the-ring-takes-a-tap-only-on-its-labels.md
    - docs/adr/0119-the-ring-and-the-history-arc-as-in-the-render.md
    - docs/adr/0120-the-sketch-as-in-the-render.md
    - docs/adr/0122-dimensions-is-a-segment-of-the-ring.md
    - docs/adr/0123-the-sketch-that-made-a-body-is-found-along-the-first-input.md
    - docs/adr/0125-each-dimension-says-what-it-measures.md
    - docs/adr/0130-the-proposal-in-the-window-as-in-the-render.md
    - docs/adr/0132-the-labels-of-the-corner-ring.md
    - docs/adr/0138-the-controls-of-the-flat-views.md
    - docs/adr/0166-the-lines-of-the-sheet-in-a-flat-view.md
    - docs/adr/0172-the-layout-of-small-windows-and-of-each-state.md
    - docs/adr/0174-the-tools-of-the-part-on-the-ring-and-a-structure-view.md
    - docs/adr/0178-show-hidden-on-the-ring-of-the-part-and-the-path-line.md
    - docs/adr/0184-the-section-view.md
    - docs/adr/0199-a-joint-in-the-window.md
    - docs/adr/0202-the-turn-and-the-snap-of-a-body-in-the-window.md
    - docs/adr/0205-project-files-on-the-phone.md
    - docs/adr/0212-the-mesh-tools-of-the-window.md
    - docs/adr/0222-start-and-the-home-view.md
    - docs/adr/0228-a-joint-as-placed.md
    - docs/adr/0233-fix-here-and-face-on-face.md
    - docs/adr/0240-the-gizmo-of-a-held-body-and-its-status.md
    - docs/adr/0241-a-drag-of-a-held-body-along-its-free-motions.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0261-a-ring-that-turns.md
    - docs/adr/0268-export-step-from-the-window.md
    - docs/adr/0306-the-function-of-a-gap-in-the-window.md
    - docs/adr/0601-the-answer-card.md
    - docs/adr/0800-the-texts-of-the-window-are-in-language-files.md
    - docs/adr/README.md
    - docs/android-test-sheet.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - testdata/**
---

# TASK-0673 — A long press opens the ring, and the keys follow the tools

## Motivation

Row B2.8 of `docs/design/order.md`. `docs/design/screens.md`, sections 2.2 and 3.1 to 3.3, gives the content, and the mock-up is the model.

## Scope (in)

- `ToolRing.cs`, `JointControls.cs`, `PlaceControls.cs`, `RemoveCard.cs`, `HiddenChip.cs` and `FieldKeys.cs`, with their place in the frame.
- The collision that warns, "Arrêter au contact", "C'est voulu" and "Signaler de nouveau". The eye of each part, and one part alone.
- The end of six older files: the rings, the arc of the steps, and the older cards of a joint, a place and a removal.

## Scope (out)

- The command field. Its hints stay in English, because row B2.9 replaces `WindowUi.Command.cs`. The commands that this row moved are in the two languages.
- The rows of values of a body: row B2.12. The steps of a body: row B2.18.
- `WindowUi.Ring.cs` stays, with 120 lines, for the start of a tool by its name and the panel of a sketch.
- "Arrêter au contact" for a slider and for a free pull. The app has no calculation of their first contact.
- The turn and the zoom by arrows, plus and minus stay as before.

## Acceptance criteria

- [x] A test fails when one tool has two directions.
- [x] A collision warns and does not stop, and the switch stops a pivot at the first new contact.
- [x] A hidden part leaves a sign, and each line of the parts has an eye.
- [x] The buttons of a joint never cover each other on the two sizes.
- [x] No old ring lies over a selected part.

## Outcome

Status: Done · the commit that closes this task · v0.716

## Method

Mechanical: the lists of the gates, and the tests of the older ring that left with it. Judgement: which pull can stop at a contact, and that a kept pair says
"pas vérifié" and not "bon".

Weakest: the times of a long press and of two taps, which no finger tried on a phone.

Self-review: the pictures of the two sizes were read. On the phone, the wrap of the card of a check can break a number after its comma. It stays open.
No other agent reviewed the row (the owner, 2026-12-25: a window row needs none).

## Progress

- 2026-12-25: opened on the branch `b2-8-ring`, from main at v0.705. The pieces, their tests, ADR-0309 and the documents.
