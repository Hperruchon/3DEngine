---
id: 0510
title: The layout test checks each tool of the ring by its target with no skip, and each fault is corrected
status: Done
phase: P0.207
opened: 2026-12-04
depends-on: [0506]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0081, 0082, 0083, 0084, 0086, 0087, 0088, 0093, 0095, 0097, 0098, 0099, 0101, 0108, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0122, 0130, 0131, 0132, 0135, 0139, 0141, 0148, 0149, 0152, 0163, 0172, 0174, 0184, 0199, 0202]
writes:
  create:
    - tasks/TASK-0510-each-tool-of-the-ring-by-its-target.md
  modify:
    - tasks/TASK-0510-each-tool-of-the-ring-by-its-target.md
    - 3DEngine.App/Ui/DesktopUi.Image.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - 3DEngine.App/Ui/DesktopUi.Rows.cs
    - 3DEngine.ImageTests/ResponsiveLayoutTests.cs
    - 3DEngine.ImageTests/ProposalPortraitTests.cs
    - docs/adr/0113-the-layout-at-each-phone-size-and-small-window.md
    - docs/adr/0131-the-rows-under-the-part-on-a-portrait-display.md
    - docs/adr/0172-the-layout-of-small-windows-and-of-each-state.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - 3DEngine.Core/**
---

# TASK-0510 — The layout test checks each tool of the ring by its target with no skip, and each fault is corrected

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Register entry R-0079 (TASK-0469) found that `Faults` in `ResponsiveLayoutTests` skipped each item in the columns of a panel
and below it, a tool of the ring too, and read the middle of a label, not the target of its tap (ADR-0116 item 1). On
2026-11-30 the owner answered "Fix it" (P0.205, TASK-0506): a task makes `Faults` check each tool of the ring by its target
with no skip, and corrects each fault or records it in an ADR. Row P0.207 holds the work.

## Goal

`Faults` checks each tool of the ring by its target of a tap, with no skip, at each size of the list and of a resize, and the
layout has no fault.

## Scope (in)

1. `Faults` reads each tool of the ring by its target: the target is in the display and meets no window and no rows. A tool
   that a proposal hides has no target (finding V186) and is not checked. A ring of a sketch takes a tap on its whole band
   (ADR-0086), so its target is the box of its label.
2. The correction of each fault that the new check finds, recorded in ADR-0113 items 1 and 5, ADR-0131 item 1 and ADR-0172
   item 4.
3. The register, the roadmap and the ledger.

## Scope (out)

- The scale of the user interface on the phone (R-0059).
- The size of the moved labels of the ring of the part at 640 by 360: this task did not measure it again.

## Acceptance criteria

- [x] `Faults` checks each tool of the ring by its target with no skip under a panel.
- [x] No fault at each size of the list and of a resize, in each state.
- [x] An injection in each correction makes a named test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner answered "Fix it". The way of each correction is a choice of the session that the owner can change; the ADRs record
them:

- While a proposal waits on a portrait display, the rows show only where they have room above the ring, the first rows too
  (ADR-0131 item 1). This is option A of the study of 2026-11-28 in a smaller form: the rows hide only when they have no room.
  Option B (rows that scroll above the ring) has no room at 360 by 560.
- A window below the centre also moves the ring of the part, and the move up or down reads only the windows in the columns of a
  target (ADR-0113 item 5). With the old rule of the move, the ring at 844 by 390 turned 1.30 radians to clear 2 to 17 pixels.
- A landscape ring of a body keeps its centre and turns its span down until no target meets a window (ADR-0113 item 5). At 640
  by 360 with a selected face, each tool that can leave the ring had left, so no tool could leave for room.
- The open images end 12 pixels left of the ring on a landscape display, as the rows (ADR-0172 item 4).
- The window of the row of a cut gets the width of the row in this frame: a window that fits its content read the last frame
  and was narrower than its list for one frame after the turn of the ring.

## Outcome

Status: Done · commit (the merge of the branch p0207-ring-faults) · v0.491

## Method

Mechanical: the loop of the tools of the ring in `Faults`; the narrow images, as the rows of ADR-0172 item 1.
Judgement:  the rows that hide while a proposal waits; the turn of the ring of a body; the move of the ring of the part that reads
            the columns of a target, which also changes the place of the ring at 640 by 360.
Weakest:    the frames of the tests are the first three frames; a layout that needs a fourth frame to settle shows a fault there.

## Progress

- 2026-12-04: the new check of `Faults` found 9 cases: Proposal at 360 by 560 to 512 by 560 and at 360 by 640 (Hide, Focus and
  Dimensions under the rows), Hidden and SixSegments at 844 by 390 (the target of "Show hidden" on the status line), Face at 640
  by 360 (the target of Move under the path line and the command line), and ImagesOpen at 640 by 360 and at 712 and 720 by 560
  (tools under the images). Each correction is in the ADRs above.
- 2026-12-04: the injections, each in the code of one correction: the first rows that always show (6 tests, among them
  `Each_Size_Of_A_Resize_From_The_Minimum_Keeps_Each_Control_Free(Proposal)` and `The_Rows_Stay_Under_The_Sheet`), a move of the ring
  of the part for a window of the top left only (`The_Ring_Of_The_Part_Moves_Away_From_The_Windows_Of_The_Top_Left` at 844 by 390),
  a move that reads each window (the same test at 640 by 360 and 844 by 390), no turn of the ring of a body
  (`Each_Control_Stays_In_The_Display_And_Free_For_A_Tap(640, 360)`), images that do not narrow
  (`Each_Size_Of_A_Resize_From_The_Minimum_Keeps_Each_Control_Free(ImagesOpen)`), and a window of a cut that fits its content
  (`Each_Control_Stays_In_The_Display_And_Free_For_A_Tap(640, 360)`). Each named test failed, with no compile error.
- 2026-12-04: run 47234031424 of `b0b74205` passed on each job. Closed at v0.491.
