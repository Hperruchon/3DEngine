---
id: 1763
title: The assistant gets a picture of the part
status: Done
phase: P0.565
opened: 2026-12-28
depends-on: []
governed-by: [0019, 0030, 0185, 0289, 0614]
writes:
  create:
    - tasks/TASK-1763-picture-for-the-assistant.md
    - Design.Api.Http/Pictures.cs
    - Design.Api.Http/Endpoints/PictureEndpoint.cs
    - Design.Tests/Http/PictureTests.cs
    - Client.App.Tests/AssistantPictureTests.cs
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/guides/agent-loop.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - Client.App.Tests/AcceptConsequenceTests.cs
    - Client.App/SceneRenderer.cs
    - Client.App/SessionScreen.cs
    - Client.App/ViewPicture.cs
    - Client.Desktop/DesktopHost.cs
    - Design.Api.Http/DesignHost.cs
    - Design.Api.Http/DesignSurface.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/DiagnosticCodes.cs
  forbid:
    - Design.Contracts/**
    - Design.Core/FreeForm/**
---

# TASK-1763 — The assistant gets a picture of the part

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

`GET /picture` gives a PNG file of the 3D view (row B16.12). It goes before B16.2 because the owner said ok on 2026-12-27 at 23:03.

## Acceptance criteria

- [x] ACC-P1: the front picture of a box 100 x 50 x 20 has the ratio 5 to 1 within 1 pixel at each side. The camera does not move.
- [x] ACC-P2: no window gives 501, a minimised window gives 200, a late frame gives 503, and a width of 255 gives 400.
- [x] The bodies of a proposal are in amber outline. A closed, failed or incomplete preview is a refusal and no picture.

## Progress

- 2026-12-28 · Limit: the selection and a movement in progress are not in the picture. The meshes are made again for each picture.

## Outcome

Status: Done · the commit that closes this task · v0.910

## Method

Self-review: the diff was read. A test found that `view=front,top` gave the right view; the name must now be exact.
