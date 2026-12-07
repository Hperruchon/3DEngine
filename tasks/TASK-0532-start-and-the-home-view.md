---
id: 0532
title: The control of the home screen is "Start", the net of the views has a home view, and the home screen goes back
status: Done
phase: R48
opened: 2026-12-06
depends-on: [0531]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0089, 0092, 0093, 0094, 0096, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0119, 0120, 0122, 0124, 0127, 0128, 0129, 0130, 0133, 0135, 0136, 0137, 0138, 0139, 0140, 0145, 0150, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0178, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222]
writes:
  create:
    - tasks/TASK-0532-start-and-the-home-view.md
    - docs/adr/0222-start-and-the-home-view.md
    - 3DEngine.ImageTests/StartAndHomeViewTests.cs
  modify:
    - tasks/TASK-0532-start-and-the-home-view.md
    - docs/adr/0222-start-and-the-home-view.md
    - 3DEngine.ImageTests/StartAndHomeViewTests.cs
    - 3DEngine.App/Ui/DesktopUi.Home.cs
    - 3DEngine.App/Ui/DesktopUi.Views.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Fixed.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.App/AcceptHold.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/SessionScene.cs
    - 3DEngine.ImageTests/FlatViewControlsTests.cs
    - 3DEngine.ImageTests/FixedControlsTests.cs
    - 3DEngine.ImageTests/FixedStatusTests.cs
    - 3DEngine.ImageTests/HiddenBodiesTests.cs
    - 3DEngine.ImageTests/PhoneTargetTests.cs
    - 3DEngine.ImageTests/ProposalArcTests.cs
    - 3DEngine.ImageTests/StlOpenTests.cs
    - eng/test-floor.txt
    - docs/adr/0083-the-mesh-body-and-the-stl-import.md
    - docs/adr/0127-the-fixed-controls-and-the-status-as-in-the-render.md
    - docs/adr/0138-the-controls-of-the-flat-views.md
    - docs/adr/README.md
    - docs/android-test-sheet.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0532 — The control of the home screen is "Start", the net of the views has a home view, and the home screen goes back

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R48 of `docs/roadmap.md`. The review of the phone of 2026-12-06 (`docs/proposals/2026-12-06-owner-review-phone.md`)
found B5: the control "Home" opens the home screen, not a home view, and the home screen has no way back to the document.
The review of the owner on the PC asks for a home view (item 8). The owner answered Q3 A (ADR-0213 item 15). On 2026-12-06
the owner ordered a session to do R46, R47 and R48 in that order.

## Goal

The control of the home screen says what it does, the net of the views gives the view of a new document, and the home
screen goes back to the document.

## Scope (in)

1. The word "Start" for the control and the command of the home screen (ADR-0222 item 1).
2. The home view in the net of the views and in the command line (item 2).
3. "Back to the document" on the home screen that "Start" opens (item 3).
4. `StartAndHomeViewTests`, and the tests that named "Home" (item 4).
5. ADR-0222, the history of ADR-0083, ADR-0127 and ADR-0138, the test sheet, the register, the roadmap and the ledger.

## Scope (out)

- A key for the home view.
- The Back key of the phone on the home screen (ADR-0219).

## Acceptance criteria

- [x] The control and the command of the home screen say "Start", and no control or command says "Home" for it.
- [x] A tap on "Home" in the net of the views gives the view of a new document (yaw 135, pitch 30) with no flat view.
- [x] The home screen that "Start" opens goes back to the document; the home screen at the start has no way back.
- [x] A clean build with 0 warnings, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and
      `eng/repo-gates` pass, and continuous integration passes.
- [ ] The owner checks "Start", the home view and the way back on the S23 Ultra (R-0097; this criterion does not hold the
      merge).

## Decisions

The owner decided the row (Q3 A). The session chose the word "Start", the home view in the cell of "3D", the way back with
the words "Back to the document", and no key for the home view (ADR-0222 item 5). The owner can change them.

## Outcome

Status: Done · commit (the merge of the branch r48-start-and-home-view-b) · v0.516

## Method

Mechanical: the word of the control and of the command, the cell of the net, the camera of a new document, and the way back.
Judgement:  the word "Start", the home view in the cell of "3D" after a fifth row failed the layout test at 640 by 360, the
            way back with the words "Back to the document", and no key for the home view.
Weakest:    no device ran "Start", the home view or the way back; the owner checks them on the S23 Ultra (R-0097). V246 and
            V247 stay open: this task changes one call in `NativeThreeDEngine.cs`, not the flow of the arms.
Self-review: the session read its own diff before the close: each place that said "Home" for the home screen, the camera of
            the home view against `SessionScene`, and the way back on the home screen at the start. It found no fault.

## Progress

- 2026-12-06: a fifth row of the net for the home view failed the layout test at 640 by 360, so the home view takes the
  cell of "3D" (ADR-0222, Context).
- 2026-12-06: five injections, each restored from its saved text, made a named test fail: the word "Home", the way back
  on each home screen, the home view in a flat view, the cell of the 3D view, and no command "Home view".
- 2026-12-06: the branch merged the close of R47 (`4a6faeee`, v0.515), which holds `main` at `29d07114` (the codebase
  review, v0.514). The counts of `eng/test-floor.txt` had a conflict; each count is the sum of the two changes.
- 2026-12-06: run 47720033426 of `0c70983e` passed each of its 7 jobs in attempt 1. Closed at v0.516.
