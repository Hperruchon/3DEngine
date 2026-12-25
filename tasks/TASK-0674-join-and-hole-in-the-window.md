---
id: 0674
title: « Join » and « Hole » in the new window
status: Done
phase: B2.5
opened: 2026-12-25
depends-on: [0673]
governed-by: [0073, 0131, 0308, 0309]
writes:
  create:
    - Client.App.Tests/JoinHoleTests.cs
    - Client.App/PartArms.cs
    - tasks/TASK-0674-join-and-hole-in-the-window.md
  modify:
    - Client.App.Tests/BodyOriginTests.cs
    - Client.App/FaceArm.cs
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - docs/adr/0073-the-phone-cuts-and-keeps-its-document.md
    - docs/adr/0099-the-rows-of-a-selected-body-take-the-place-of-the-panel.md
    - docs/adr/0131-the-rows-under-the-part-on-a-portrait-display.md
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/CommandLineTests.cs
    - Client.App.Tests/CutUiTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.App.Tests/WindowUiTests.cs
    - Client.App/BodyActions.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Pad.cs
    - Client.App/Ui/WindowUi.Panel.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Core/Input/InputSamples.cs
    - Client.Vulkan/SdlInput.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - testdata/**
---

# TASK-0674 — « Join » and « Hole » in the new window

## Motivation

Row B2.5 of `docs/design/order.md`. `docs/design/screens.md`, section 2.2, gives the two tools.

## Scope (in)

- The tool « Join » (union, cut, common part): a card with the three ways, then one touch on the other part.
- The tool « Hole »: one touch on a plane face, then the diameter and the depth. A depth of 0 goes through. The key is T.
- The older row « Cut with » and its test file leave the window.

## Scope (out)

- A hole that snaps to a centre, and a hole by numbers in the window.
- A view that moves the parts above the card of « Join » on the phone.

## Acceptance criteria

- [x] Touch and mouse send `UnionCommand` and `HoleCommand`, with the values that the agent sends.
- [x] The three ways of « Join » give `Union`, `Subtract` and `Intersect`.
- [x] A hole takes the point of the face also on a moved part.

## Outcome

Status: Done · the commit that closes this task · v0.723

## Method

Weakest: on the phone, the card of « Join » lies over a part of the scene. Nobody tried the two tools on a phone or started the app by hand.

Self-review: the four pictures of the two sizes were read.

Review by another agent: four findings, all corrected. The sketch arm ended too late. A hole went elsewhere after a move of the part. The arms of « Join » and « Hole » outlived their part or a sketch. A part inside another part took no touch, so a choice in a list now gives it. A second look found that this choice could write during an accept, and that the line of « Hole » stayed; both are corrected.

## Progress

- 2026-12-25: opened on the branch `b2-5-join`, from main at v0.716. The two tools, their tests and the documents.
