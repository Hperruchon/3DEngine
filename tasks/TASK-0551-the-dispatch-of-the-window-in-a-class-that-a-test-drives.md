---
id: 0551
title: The dispatch of the window in a class that a test drives
status: Done
phase: P0.221
opened: 2026-12-13
depends-on: [0550]
governed-by: [0007, 0019, 0025, 0029, 0031, 0043, 0072, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0109, 0110, 0111, 0114, 0116, 0120, 0121, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0186, 0187, 0188, 0191, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0227, 0228, 0229, 0232, 0233, 0234, 0235, 0238]
writes:
  create:
    - tasks/TASK-0551-the-dispatch-of-the-window-in-a-class-that-a-test-drives.md
    - docs/adr/0238-the-dispatch-of-the-window-in-a-class-that-a-test-drives.md
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine.ImageTests/WindowDispatchTests.cs
  modify:
    - tasks/TASK-0551-the-dispatch-of-the-window-in-a-class-that-a-test-drives.md
    - docs/adr/0238-the-dispatch-of-the-window-in-a-class-that-a-test-drives.md
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine.ImageTests/WindowDispatchTests.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/SceneRenderer.cs
    - 3DEngine.App/SessionBodies.cs
    - 3DEngine.ImageTests/SheetAddTests.cs
    - docs/adr/README.md
    - docs/adr/0083-the-mesh-body-and-the-stl-import.md
    - docs/adr/0085-the-sketch-under-its-body.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/0100-a-path-line-from-the-document-to-the-selection.md
    - docs/adr/0101-a-focus-on-one-body.md
    - docs/adr/0102-a-project-in-any-folder.md
    - docs/adr/0127-the-fixed-controls-and-the-status-as-in-the-render.md
    - docs/adr/0129-the-findings-of-the-review-of-2026-11-14.md
    - docs/adr/0130-the-proposal-in-the-window-as-in-the-render.md
    - docs/adr/0137-the-flat-views-of-the-camera.md
    - docs/adr/0140-frame-in-the-free-part-of-the-scene.md
    - docs/adr/0167-add-a-view-to-a-sheet-from-the-window.md
    - docs/adr/0168-the-sheet-page.md
    - docs/adr/0170-export-a-sheet-from-the-window.md
    - docs/adr/0171-the-section-action-of-the-sheet-page.md
    - docs/adr/0176-put-a-value-on-a-sheet-from-the-window.md
    - docs/adr/0188-the-accept-after-a-preview-and-the-group-in-the-log.md
    - docs/adr/0199-a-joint-in-the-window.md
    - docs/adr/0202-the-turn-and-the-snap-of-a-body-in-the-window.md
    - docs/adr/0212-the-mesh-tools-of-the-window.md
    - docs/adr/0219-the-phone-keeps-its-document.md
    - docs/adr/0222-start-and-the-home-view.md
    - docs/adr/0228-a-joint-as-placed.md
    - docs/adr/0233-fix-here-and-face-on-face.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0551 — The dispatch of the window in a class that a test drives

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding V246 (medium) of the codebase review of 2026-12-13: nine tasks added paths to `NativeThreeDEngine.cs` that no test
runs, and a probe removed eleven of them with no failed test. No test constructs `NativeThreeDEngine`, because it needs a
window and a swapchain. On 2026-12-13 the owner chose a task of its own for V246 (P0.221) before the next product row. On
2026-12-13 the owner said "Start P0.221", and took the scope "Actions and taps" and the seam "Real state, small port".

## Goal

A removed or wrong path of an action of the panel or of an armed tap of the window makes a named test fail.

## Scope (in)

1. The class `WindowDispatch` with the switch of the actions, the actions of the sketch and the armed taps, and the types
   `IWindowScene`, `IWindowPort`, `MessageLine` and `WindowParts` (ADR-0238 items 1 and 2).
2. The host makes one dispatch and forwards to it.
3. `WindowDispatchTests`, and `SheetAddTests` reads the new file too (ADR-0238 item 3).
4. ADR-0238, the affects fields of the 24 ADRs whose citations move to the new file, and row P0.221 of the roadmap.

## Scope (out)

- The reads of the frame: the structure tree and the count of the overlaps (V246, the rest).
- The absolute `PlaceBody` of `TurnBody` (V247) and the box function of `DimensionOverlay.cs` (V248).
- Each change of behaviour. The moved code does the same as before.

## Acceptance criteria

- [x] "Fix here", "Face on face" and a joint as placed reach `AddJoint` in the log with the right kind, bodies and faces.
- [x] "Turn" reaches `PlaceBody`, and "Snap" reaches `PlaceByConnectors`.
- [x] A tap while an accept runs sends nothing and ends the arm; the key Escape ends an arm.
- [x] A create action reaches its command; "Home", "Back to the document", "Home view" and "Import STL..." act on the
      document files, the panel, the camera and the port.
- [x] An injection in each moved path makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49168188424).

## Decisions

The owner took the scope "Actions and taps" and the seam "Real state, small port" on 2026-12-13 (ADR-0238, "Context"). The
session chose the names of the types, the camera as a property of the port, and the record of the parts. The owner can change
these choices.

## Method

Mechanical: the move of the code (a script cut each region at its comments and renamed the fields), the affects fields and
            the history lines of 24 ADRs, the index of the ADRs and the count of the tests.
Judgement:  the border between the dispatch and the frame, the three small types, and the scene of the tests.
Weakest:    the forward from the host to the dispatch has no test; the tests of the taps need a Vulkan device.
Self-review: I read the whole diff before the commit. The moved code is the text of the host with its fields renamed, and
             the build found each reference that the move missed. The checks of null for the time before `Initialize` go from
             the moved code, because the dispatch exists only after `Initialize`, and the host keeps its own checks. The armed
             taps keep their order and their place after the turn handle, the gizmo and the image. The port gives the camera as
             a property, because `LoadScene` replaces the camera of the host.

## Progress

- 2026-12-13: opened. The owner took the scope "Actions and taps" and the seam "Real state, small port".
- 2026-12-13: run 49168188424 of `baa09479` passed each of its 7 jobs in attempt 1. Done at v0.535.
