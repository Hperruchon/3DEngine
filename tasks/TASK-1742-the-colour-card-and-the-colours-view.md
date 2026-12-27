---
id: 1742
title: The card Couleur and the view Couleurs
status: Done
phase: B18.3
opened: 2026-12-27
depends-on: [1735]
governed-by: [0289, 0614, 0824, 0838, 0874]
writes:
  create:
    - Client.App.Tests/ColourCardTests.cs
    - Client.App/Look/PartPalette.cs
    - Client.App/Window/ColourCard.cs
    - Client.App/WindowDispatch.Colour.cs
    - tasks/TASK-1742-the-colour-card-and-the-colours-view.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Client.App.Tests/BarHand.cs
    - Client.App.Tests/LookImageTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/Look/ShownColour.cs
    - Client.App/SceneRenderer.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/AppWindow.cs
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/CameraAndLight.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/ViewControls.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.CameraLight.cs
    - Client.App/WindowDispatch.cs
    - Design.Core/Queries/GetLooksQuery.cs
    - Design.Core/Queries/GetLooksQueryHandler.cs
    - docs/design/registry.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/limits.md
    - eng/quick-check/slow-tests.txt
  forbid: []
---

# TASK-1742 — The card « Couleur » and the view « Couleurs »

## Goal

A person selects a part, chooses a colour, sees it at once, and can undo it or go back to the colour of the material.

## Acceptance criteria

- [x] COL-7 passes. COL-8 passes with 7 parts and plain colours; the view « Couleurs » writes nothing in the project.
- [x] The part of COL-5 that waited: the selected part shows its colour while its card is open.
- [x] The copy to the same parts is one undo.
- [x] Pictures at 1440 x 900, 384 x 823, 823 x 384 and 360 x 640. Each target is 48 on the phone.
- [x] A faulty part keeps its sign and its sentence: colour is never the only sign.
- [x] Moved from B18.2: the frame time stays under 16.7 ms in the window of a release build, with seven coloured parts, with and without looks.

## Method

`GetLooks` gives also the body that an instance repeats. The card uses it to find the same parts.
On a small screen the card is shorter, and the camera moves the parts to the free place.
Frame time, 300 frames each, medians. Without looks first: 4.9 and 4.3 ms, then with looks 2.3 and 1.8 ms.
With looks first: 4.9 ms, then without looks 2.0 ms. The second measure is always the faster one, thus the order makes the difference.
The PC was busy (a game was open). Each 95th percentile is under 6.5 ms. This proves the limit, and not the cost of a look.
The temporary code of the measure is removed. The helpers of a card moved to Theme: a piece never uses another piece.
Self-review: the first card hid the part at the small sizes. The card is now shorter and the camera frames the free place.
Limits: one part at a time. Part 8 of the view has the colour of part 1 until B18.4. No try on a real phone.
Nobody looked at a picture of the proposal of `SetBodyLook` by the assistant.

## Outcome

Status: Done · the commit that closes this task · v0.882
