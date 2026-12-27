---
id: 1735
title: Each drawn part has its plain colour
status: Done
phase: B18.2
opened: 2026-12-27
depends-on: [1734]
governed-by: [0289, 0614, 0824, 0838, 0874]
writes:
  create:
    - Client.App/Look/ShownColour.cs
    - Client.App.Tests/LookImageTests.cs
    - Client.App.Tests/ShownColourTests.cs
    - tasks/TASK-1735-the-colour-on-each-drawn-part.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Client.App/SceneRenderer.cs
    - Client.App/SessionBodies.cs
    - Client.Core/Rendering/DrawList.cs
    - Client.Core.Tests/PushConstantInterfaceTests.cs
    - Client.Vulkan/**
    - docs/fr/choix-faits-sans-toi.md
  forbid: []
---

# TASK-1735 — Each drawn part has its plain colour

## Goal

The picture shows the colour of each part, and the signs of the app stay clear above it.

## Acceptance criteria

- [x] COL-5 passes on the offscreen target, also for a selected part and a section.
- [x] COL-6 passes: a colour near a sign draws darker, and the project keeps the chosen colour.
- [x] The present picture tests are unchanged for a project with no look.
- [x] The picture with a look is not slower than without a look, off screen. The frame time in the window (16.7 ms) is measured in the row B18.3, TASK-1742.

## Method

The colour is in `sun.frag` and not in `mesh.frag`: only the depth pipeline uses `mesh.frag`, and it writes no colour.
The frame time of the window and of the phone was not measured. Off screen, with 41 parts, 1440 x 900, the reading of the pixels and a busy PC,
the median was 34 and 38 ms with no look and 29 ms with a look: the colour does not make a frame slower.
Self-review: the first picture test looked at a face in the shade of the sun, which is darker than COL-5. The test now looks from above.
The bent shape of the load view keeps the usual colour, because its bands have a meaning.

## Outcome

Status: Done · the commit that closes this task · v0.876
