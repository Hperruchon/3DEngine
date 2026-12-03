---
id: 0505
title: The phone writes to its log the size of its window, the scale of the display, the frame times with the edge lines and the time of the upload of a large mesh
status: Done
phase: R35
opened: 2026-11-30
depends-on: [0227, 0333, 0336, 0345]
governed-by: [0007, 0019, 0025, 0029, 0031, 0043, 0061, 0072, 0073, 0075, 0076, 0077, 0078, 0079, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0109, 0110, 0111, 0114, 0116, 0120, 0121, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0186, 0187, 0188, 0191, 0199, 0202]
writes:
  create:
    - tasks/TASK-0505-the-phone-writes-its-window-and-frame-times.md
    - 3DEngine.App/PhoneMeasure.cs
    - 3DEngine.ImageTests/PhoneMeasureTests.cs
  modify:
    - tasks/TASK-0505-the-phone-writes-its-window-and-frame-times.md
    - 3DEngine.Android/PhoneHost.cs
    - 3DEngine.Android/MainActivity.cs
    - 3DEngine.App/SessionBodies.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/SceneRenderer.cs
    - docs/android-test-sheet.md
    - docs/adr/0109-the-edges-of-the-body.md
    - docs/adr/0113-the-layout-at-each-phone-size-and-small-window.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Api.Http/**
    - Engine.Kernel/**
    - Engine.Core/**
    - 3DEngine.Core/**
---

# TASK-0505 — The phone writes to its log the size of its window, the scale of the display, the frame times with the edge lines and the time of the upload of a large mesh

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R35 of the roadmap: "The phone writes to the log the size that its window gives and the scale of the display, and the time of
a frame with the edge lines and the time of the upload of a large mesh, so that one run on the S23 Ultra or on the emulator gives
the values of R-0059 and R-0061 … `docs/android-test-sheet.md` gets the step that reads them." The owner opened a session for
R35 and R34 on 2026-11-30 and does the steps on the phone. The branch starts from `0161b03b` (v0.487).

## Goal

One run of the app on the S23 Ultra gives the values that close R-0059 and R-0061, and ADR-0113 and ADR-0109 record them.

## Scope (in)

1. At the first frame of each time in the foreground, the phone writes the size of the window in the units of
   `SDL_GetWindowSize`, the size in pixels, the scale of the display and the density of the pixels.
2. With the extra "measure", the phone draws a box and a cylinder with the box selected (the case of ADR-0109 item 5), writes
   the median and the 95th percentile of the time in `Render` and of the frame interval over 300 frames, imports an octahedron
   of 297,992 triangles through the import of a chosen STL file, and writes the frame times again.
3. `SessionBodies` writes the time of the upload of a mesh whose edges come from the thread pool (ADR-0121), and the time of the
   search of its edges and of the second upload.
4. Step 12 of the test sheet of the phone reads the lines; the values of the owner go into ADR-0113 and ADR-0109, and R-0059 and
   R-0061 close or record what stays open.

## Scope (out)

- A change of `Engine.Contracts`, of `Engine.Core`, of a command or of an event kind; no new diagnostic code.
- A scale of the user interface for the phone (ADR-0113 item 7 asks for it if the size is in pixels); a later task does it.
- A lower limit of edges (ADR-0109 item 5), if the phone is too slow; a later task does it.
- Project files on the phone (row R34, TASK of its own).

## Acceptance criteria

- [x] The line of the window, the line of the frame times and the stages of the measure run have their exact text
  (`PhoneMeasureTests`).
- [x] The octahedron is below the limit of the STL reader, each normal points out, and the engine imports it as one mesh body.
- [x] A mesh above the count of the upload writes the line of its upload and the line of its search with its count of edges.
- [x] The owner ran step 12 on the S23 Ultra, and ADR-0113 and ADR-0109 hold the values.
- [ ] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

No ADR. The lines are a measure of the host, not a decision of the design: ADR-0074 item 3 gives the form of an extra of the
activity, and "measure" follows it. The values go into the history of ADR-0113 and ADR-0109, as R-0059 and R-0061 ask.

- The octahedron, not a sphere: its corners are whole numbers of steps, so the import merges the vertices of two faces with no
  tolerance, and its generator uses + − × ÷ only (determinism rule 1). Its twelve creases give feature edges.
- The time in `Render` and the frame interval both: the interval holds the wait for the display (FIFO or mailbox), and the time in
  `Render` shows the work of the CPU. On the S23 Ultra the two are the same within 0.1 ms, so the swapchain takes mailbox.
- The frames of the large mesh start when its edge lines are up (the stage `WaitLines`), not at its import.

## Outcome

Status: Done · commit (the merge of the branch r35-phone-log-values) · v0.490

## Method

Mechanical: the extra of the activity, the lines, the timers, the test sheet and the counts of `eng/test-floor.txt`.

Judgement: the case of the measure (the case of ADR-0109 item 5), the size of the large mesh (the limit of an STL file of the
engine, not one million triangles as on the desktop), and the method of the nearest rank.

Weakest: the frame times come from the clock of the program, not from the GPU; a frame that waits for the display shows that wait.

## Progress

- 2026-11-30: opened from `0161b03b` (v0.487); `PhoneMeasure`, the extra "measure", the lines of `SessionBodies`, 7 new tests.
- 2026-12-01: took `main` at `4a687346` (v0.488), with P0.205 (TASK-0506); the ledger entry of this task is v0.489.
- 2026-12-03: the first run on the S23 Ultra of the owner gave the window line and the measure, but the 300 frames of the
  octahedron started at its import, before the search of its edges (966 ms) was complete. Commit `66f003d9` waits for the lines;
  the injection of no wait made two named tests fail. In the same run four starts of the activity ended with "failed to create
  window"; R-0088 holds it.
- 2026-12-03: the second run gave the values. ADR-0113 item 7 and ADR-0109 item 5 record them; R-0059 stays open for a scale of
  the user interface, R-0061 is closed. Closed at v0.489.
- 2026-12-04: took `main` at `8828a72e` (v0.489), with P0.206 (TASK-0507), which took v0.489 first; this task is v0.490.
- 2026-12-04: the merge set the task Active (the write-set gate); closed again at v0.490.
