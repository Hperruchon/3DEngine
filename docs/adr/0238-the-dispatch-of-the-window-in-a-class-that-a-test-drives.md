---
id: 0238
title: The dispatch of the window is in a class that a test drives
status: Accepted
topic: Desktop, tests
date: 2026-12-13
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - 3DEngine.App/WindowDispatch.cs
  - 3DEngine.App/NativeThreeDEngine.cs
  - 3DEngine.App/SceneRenderer.cs
  - 3DEngine.App/SessionBodies.cs
  - 3DEngine.ImageTests/WindowDispatchTests.cs
  - 3DEngine.ImageTests/SheetAddTests.cs
enforced-by: 3DEngine.ImageTests/WindowDispatchTests.cs
notes: P0.221. Finding V246 (medium) of the codebase review of 2026-12-13; the owner took the recommended scope and seam on 2026-12-13.
---

# ADR-0238 — The dispatch of the window is in a class that a test drives

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`NativeThreeDEngine` is the render loop of the desktop and of the phone. It needs a window and a swapchain, so no test
constructs it. Until this task it also held the dispatch of each action of the panel (a switch of about 70 kinds of
`PanelAction`) and the flow of the armed taps of the scene: a sketch on a face, "Snap", "Joint", "Fix here" and "Face on
face".

Finding V246 of the codebase review of 2026-12-06 said that no test runs the code of the host for "Turn", "Snap" and "Joint".
The codebase review of 2026-12-13 found it worse: nine tasks added host paths that no test runs. A probe removed eleven of
them, and each test passed. The probe removed the dispatch and the send of "Fix here" and "Face on face", the send of a joint as
placed and its look-up of the parent face, the home view, the way back of "Start", the close of the home screen, the
structure tree and the count of the overlaps.

On 2026-12-13 the owner chose a task of its own for V246 (P0.221), and took two recommended options:

- Scope "Actions and taps": the switch of the actions of the panel and the armed taps move to one class. The reads of the
  frame (the structure tree and the count of the overlaps) stay in the host.
- Seam "Real state, small port": the class uses the real `BodyActions`, the real arms and the real scene of the bodies, and one
  small interface for the effects of the window. A test uses a real session and a fake of that interface.

## Decision

1. **The dispatch (scope "Actions and taps").** The new class `WindowDispatch` holds:
   - `Apply`: the switch of the actions of the panel and the actions of the window of the sketch (`ApplySketch`);
   - `TakeTap`: the armed taps of a sketch on a face, "Snap", "Joint" and "Face on face", in the order of the host before this
     task;
   - the helpers of these two paths: the pick, the arms, the send of a joint, the turn of a body, the sketch on a face, the
     frame of the camera on the bodies, the import of an STL file and the new part.

   The arms of "Snap", "Joint" and "Face on face", the accept that runs and the state of the last accept, the cards and the
   shown preview, the waiting export of a sheet and the lifted sketch move into the dispatch. The frame reads them there.
   `NativeThreeDEngine` makes one `WindowDispatch` in `Initialize` from its own parts, so the frame and the dispatch use one
   state. `ApplyPanel` keeps the take of the actions from the panel and the hold of an accept, and gives the actions to
   `Apply`. The loop of the intents gives each intent to `TakeTap` after the turn handle, the gizmo and the image.
2. **The seam (seam "Real state, small port").** The dispatch uses three small types:
   - `IWindowScene`: the live bodies, the pick bodies, the placement, the pivot, the key and the box of a body, the box of
     all bodies and the box of a sheet. `SceneRenderer` and `SessionBodies` implement it.
   - `IWindowPort`: the size of the window, the camera of the host now and the dialogs of the system (`IFileDialogs`). The
     camera is a property, because the host replaces its camera when a scene loads.
   - `MessageLine`: the line of the document, one text that the host and the dispatch both write.

   Each other part is the real object of the host, given in one record `WindowParts`.
3. **The tests.** `WindowDispatchTests` builds a real session, `SessionBodies` on a Vulkan device with no window, the real
   `DesktopUi` and a fake port. Each test sends an action or a tap and reads the command in the log of the Document, the line
   of the document, or the effect on the port. The tests cover "Fix here", "Face on face", a joint as placed, "Turn", "Snap",
   a held tap, a create action, "Home", "Back to the document", "Home view" and "Import STL...". `SheetAddTests` reads the text
   of `WindowDispatch.cs` after the text of the frame, so the check of the queue of the sheet (finding V196) holds for the moved
   actions.

## Alternatives considered

- **Move each frame read too.** The structure tree and the count of the overlaps also move, and the frame of the host becomes
  a function of a record. This is a larger change of the frame, and the owner chose the smaller scope.
- **A fake of each part.** The dispatch takes an interface for each part, and a test gives fakes. The test then checks the call
  to a fake and not the command in the log, so a wrong argument to `BodyActions` still passes.
- **Test the host with a window.** A test makes `NativeThreeDEngine` with a hidden window. Continuous integration has no
  display on macOS and Windows, and the frame needs a swapchain.

## Consequences

**Good:** a removed or wrong path of an action or an armed tap makes a named test fail. The class holds no GPU object, so a
later action gets a test with the same fixture.

**Bad:** `SessionBodies` needs a Vulkan device to bring the meshes in, so the tests of the taps use `[VulkanImageFact]` and run
on Linux in continuous integration and on each computer with a Vulkan loader. The test of the actions with no tap is a plain
`[Fact]`. The forward from the host to the dispatch (one call in `ApplyPanel` and one call in the loop of the intents) has no
test, because no test constructs the host.

**Next:** the structure tree and the count of the overlaps stay in the frame of the host with no test (V246, the reads of the
frame). `TurnBody` still sends an absolute `PlaceBody` (V247), now in `WindowDispatch.cs`.

## History

- 2026-12-13 · TASK-0551 · Accepted: the answers "Actions and taps" and "Real state, small port" of the owner of 2026-12-13.
  Corrects finding V246 for the actions and the armed taps.
