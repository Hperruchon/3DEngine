---
id: 1675
title: Light and shadow in the drawing
status: Done
phase: B7.12
opened: 2026-12-26
depends-on: []
governed-by: [0017, 0022, 0186, 0838]
writes:
  create:
    - tasks/TASK-1675-light-and-shadow-in-the-drawing.md
    - docs/adr/0838-the-sun-its-shadow-and-the-light-of-the-sky.md
    - Client.App/SunLight.cs
    - Client.App.Tests/SunShadowTests.cs
    - Client.Vulkan/FrameClock.cs
    - Client.Vulkan/SunShadow.cs
    - Client.Vulkan/Shaders/floor.vert
    - Client.Vulkan/Shaders/floor.vert.spv
    - Client.Vulkan/Shaders/sun.frag
    - Client.Vulkan/Shaders/sun.frag.spv
  modify:
    - Client.App/SceneRenderer.cs
    - Client.App/SessionScreen.cs
    - Client.App/Ui/Theme.cs
    - Client.App.Tests/FirstDemonstrationImageTests.cs
    - Client.App.Tests/GroundPixels.cs
    - Client.App.Tests/ImageQuadImageTests.cs
    - Client.App.Tests/ProposalPreviewWindowTests.cs
    - Client.Vulkan/DepthBuffer.cs
    - Client.Vulkan/DrawListExecutor.cs
    - Client.Vulkan/GroundPipeline.cs
    - Client.Vulkan/RenderPipeline.cs
    - Client.Vulkan/Shaders/shaders.lock
    - docs/adr/README.md
    - docs/CURRENT-STATE.md
    - docs/limits.md
    - docs/register.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  delete: []
  forbid: []
---

# TASK-1675 — Light and shadow in the drawing

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Acceptance criteria

- [x] A block of 20 with the sun at 45 degrees has a shadow of 20, within 2 pixels. A flat face in the sun has one colour, the one of before.
- [x] The marks keep their colour, and a frame over 16 ms makes the shadow wait. The time on the phone is not measured (R-0127).

## Outcome

Status: Done · the commit that closes this task · v0.803

## Method

Mechanical: the draws of the parts use `sun.frag` in the place of `mesh.frag`. The marks and the edges do not change. `SunLight.cs` holds the light.
Weakest: nobody measured the phone, and the look was judged by the agent on 16 pictures of the PC.
Self-review: I read the diff, and I looked at each picture: no band, no spot, and no shadow away from its part.

## Progress

- 2026-12-26: the light, the shadow, the rule of a slow card and their tests are written.
