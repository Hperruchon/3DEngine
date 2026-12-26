---
id: 0680
title: The proposal of the assistant and its preview in the new window
status: Done
phase: B2.13
opened: 2026-12-26
depends-on: [0679]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0148, 0149, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0178, 0184, 0186, 0187, 0188, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0247, 0249, 0257, 0260, 0261, 0266, 0268, 0275, 0288, 0289, 0290, 0291, 0292, 0306, 0307, 0308, 0309, 0310, 0601, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/AcceptHoldTests.cs
    - Client.App.Tests/ProposalPanelTests.cs
    - Client.App.Tests/ProposalViewTests.cs
    - Client.App/PreviewTexts.cs
    - Client.App/ProposalCard.cs
    - Client.App/Window/ProposalPanel.cs
    - Client.App/Window/ProposalView.cs
    - docs/adr/0310-the-proposal-is-a-card-near-the-part.md
    - tasks/TASK-0680-proposal-in-the-window.md
  modify:
    - Client.App.Tests/AcceptConsequenceTests.cs
    - Client.App.Tests/AgentForkWindowTests.cs
    - Client.App.Tests/AgentRouteWindowTests.cs
    - Client.App.Tests/BarHand.cs
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/DimensionLabelsTests.cs
    - Client.App.Tests/MixImageTests.cs
    - Client.App.Tests/PendingChipTests.cs
    - Client.App.Tests/PersonContextWindowTests.cs
    - Client.App.Tests/ProposalPreviewWindowTests.cs
    - Client.App.Tests/ProposedSheetTests.cs
    - Client.App.Tests/RemoveCardTests.cs
    - Client.App.Tests/ResponsiveLayoutTests.cs
    - Client.App.Tests/ShelfLoopWindowTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App.Tests/WindowFrameTests.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Fixed.cs
    - Client.App/Ui/WindowUi.Overlay.cs
    - Client.App/Ui/WindowUi.Panel.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/Ui/WindowUi.SheetPage.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - docs/CURRENT-STATE.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/0107-the-arc-of-a-proposal-is-in-the-free-room.md
    - docs/adr/0108-the-look-of-the-render.md
    - docs/adr/0110-a-proposal-shows-each-value-on-its-chip.md
    - docs/adr/0111-a-proposal-takes-its-own-taps-and-commands.md
    - docs/adr/0113-the-layout-at-each-phone-size-and-small-window.md
    - docs/adr/0114-the-findings-of-the-review-of-2026-11-10.md
    - docs/adr/0115-the-values-as-in-the-render.md
    - docs/adr/0122-dimensions-is-a-segment-of-the-ring.md
    - docs/adr/0129-the-findings-of-the-review-of-2026-11-14.md
    - docs/adr/0130-the-proposal-in-the-window-as-in-the-render.md
    - docs/adr/0131-the-rows-under-the-part-on-a-portrait-display.md
    - docs/adr/0133-the-caption-of-a-proposal-on-its-arc.md
    - docs/adr/0134-the-arc-of-a-proposal-right-of-the-rows.md
    - docs/adr/0135-the-arc-of-a-proposal-on-a-portrait-display.md
    - docs/adr/0136-the-arc-ends-before-the-tools-and-the-caption-wraps.md
    - docs/adr/0139-a-sketch-leaves-a-flat-view-and-no-tool-hides-under-the-arc.md
    - docs/adr/0141-the-scale-and-the-depth-of-a-flat-view.md
    - docs/adr/0152-the-arc-on-a-small-landscape-display.md
    - docs/adr/0177-the-proposal-of-the-agent-on-the-sheet-page.md
    - docs/adr/0187-the-preview-of-a-proposal-in-the-window.md
    - docs/adr/0188-the-accept-after-a-preview-and-the-group-in-the-log.md
    - docs/adr/0217-a-reason-with-a-reject.md
    - docs/adr/0218-the-consequence-on-accept.md
    - docs/adr/0220-the-fork-of-the-agent.md
    - docs/adr/0223-the-route-of-an-agent-to-its-fork.md
    - docs/adr/0228-a-joint-as-placed.md
    - docs/adr/0233-fix-here-and-face-on-face.md
    - docs/adr/0243-the-window-sends-the-context-and-draws-the-targets.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0247-the-shelf-with-the-person-and-the-agent.md
    - docs/adr/0249-a-change-of-the-limits-of-a-joint.md
    - docs/adr/0260-the-word-goes-avoids-the-proposal.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  delete:
    - Client.App.Tests/ProposalArcTests.cs
    - Client.App.Tests/ProposalCaptionTests.cs
    - Client.App.Tests/ProposalPlaceTests.cs
    - Client.App.Tests/ProposalPortraitTests.cs
    - Client.App.Tests/ProposalWindowTests.cs
    - Client.App.Tests/RejectReasonTests.cs
    - Client.App.Tests/WaitingWordTests.cs
    - Client.App/Ui/WindowUi.Preview.cs
    - Client.App/Ui/WindowUi.Proposal.cs
  forbid:
    - testdata/**
---

# TASK-0680: The proposal of the assistant and its preview in the new window

## Motivation

The older window drew a proposal as an arc around the part, in English. A card could cover "Accept" (row B2.13, `docs/design/screens.md` 2.3 and 2.4).

## Scope (in)

- `ProposalPanel.cs` is the card: accept, refuse, ask a change, fold, and the sentence after the answer.
- `ProposalView.cs` is the view before, after or both. `PreviewTexts.cs` gives the changes in words, in both languages.
- `ProposalCard` has its own file. The arc, its words and its tests leave.

## Scope (out)

- The ideas beside the part (row B16.15) and the history (row B2.18).
- A new size of a removed part (register entry R-0501).

## Acceptance criteria

- A person accepts, refuses and asks a change with a mouse and with a finger.
- A person edits a part while a proposal waits, then accepts. An edit that makes the proposal impossible changes nothing at the accept, and the card says it.
- No card covers "Accepter" (finding V254).
- The four examples of R45 pass again.

## Outcome

Status: Done · the commit that closes this task · v0.752

## Method

Weakest: no person tried the card with a finger on a real phone. The pictures of the PC and the phone were looked at, in French.

Self-review: the tests asked each case of the row, and two faults came out. On a phone on its side the card had no room, because it kept clear of a command field that is at
the top. A folded card hid the switch while the view showed one state only: now it shows both.
