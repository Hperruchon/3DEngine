---
id: 0573
title: The window draws each screw as lines of two cylinders over the view, with the marks of the constraints
status: Done
phase: R51
opened: 2026-12-18
depends-on: [0572]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0257]
writes:
  create:
    - tasks/TASK-0573-the-window-draws-each-screw.md
    - 3DEngine.App/ScrewMarks.cs
    - 3DEngine.App/Ui/DesktopUi.Screws.cs
    - 3DEngine.ImageTests/ScrewMarksTests.cs
    - docs/adr/0257-the-window-draws-each-screw.md
  modify:
    - tasks/TASK-0573-the-window-draws-each-screw.md
    - tasks/TASK-0572-the-check-of-a-screw.md
    - docs/adr/0257-the-window-draws-each-screw.md
    - docs/CURRENT-STATE.md
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - docs/adr/README.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0573 — The window draws each screw as lines of two cylinders over the view, with the marks of the constraints

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R51, which P19 added for the answer Q5 A of the owner of 2026-12-18: a screw is data, and the window draws it.

## Goal

The person sees each screw of the Document in the view.

## Scope (in)

1. The lines of each screw (ADR-0257 item 1).
2. The switch "Constraints" for the lines (item 2).
3. The read off the frame thread (item 3).

## Scope (out)

- A mesh of a screw and a depth test.
- A tool to add a screw in the window.

## Acceptance criteria

- [x] A screw is two cylinders of lines in the window, and a screw with no place has none
      (`ScrewMarksTests.A_Screw_Is_Two_Cylinders_Of_Lines`).
- [x] The window draws the lines, the switch hides them, and the read runs one time for each key
      (`ScrewMarksTests.The_Window_Draws_The_Lines_Of_The_Screws`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.557

## Method

Mechanical: the cache and the overlay in the form of the marks of the constraints (ADR-0232).
Judgement:  lines in place of a mesh, and the switch "Constraints" for both (ADR-0257).
Weakest:    the session did not look at a running window.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after K18 (v0.556). The lines, the switch, the read, three tests, ADR-0257 and ledger entry v0.557. Seven
  injections, each restored, made a named test of `ScrewMarksTests` fail: no head, the tip at the start, a screw with no place
  drawn, a read in each frame, the lines drawn with the switch off (after the test got the tap on the switch), and no count of
  the drawn lines. The list "Next" now holds only rows that wait for the owner or a measure. Records the green run of
  TASK-0572. Closed at v0.557.
- 2026-12-18: run 50336144301 of the branch (`9a7b97da`) passed on each job. TASK-0574 records it.
