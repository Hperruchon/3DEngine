---
id: 0531
title: The window of the phone takes the scale of the display, and each target of the phone is at least 48 dp
status: Done
phase: R47
opened: 2026-12-06
depends-on: [0528]
governed-by: [0007, 0017, 0019, 0022, 0023, 0025, 0027, 0029, 0030, 0032, 0034, 0061, 0072, 0073, 0074, 0075, 0076, 0077, 0078, 0079, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0145, 0148, 0149, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0178, 0184, 0186, 0187, 0188, 0199, 0202, 0204, 0208, 0212, 0217, 0218, 0219, 0220, 0221]
writes:
  create:
    - tasks/TASK-0531-the-scale-and-the-targets-of-the-phone.md
    - docs/adr/0221-the-scale-and-the-targets-of-the-phone.md
    - 3DEngine.ImageTests/PhoneTargetTests.cs
  modify:
    - tasks/TASK-0531-the-scale-and-the-targets-of-the-phone.md
    - docs/adr/0221-the-scale-and-the-targets-of-the-phone.md
    - 3DEngine.ImageTests/PhoneTargetTests.cs
    - 3DEngine.Android/PhoneHost.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/PhoneMeasure.cs
    - 3DEngine.App/Ui/**
    - 3DEngine.Vulkan/Window.cs
    - 3DEngine.Vulkan/SdlInput.cs
    - 3DEngine.Tests/SdlInputTests.cs
    - 3DEngine.ImageTests/ResponsiveLayoutTests.cs
    - 3DEngine.ImageTests/TypedValueTests.cs
    - eng/android/smoke-emulator.sh
    - eng/test-floor.txt
    - docs/adr/0113-the-layout-at-each-phone-size-and-small-window.md
    - docs/adr/0175-compact-rows-of-the-structure-view.md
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

# TASK-0531 — The window of the phone takes the scale of the display, and each target of the phone is at least 48 dp

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R47 of `docs/roadmap.md`. The review of the phone of 2026-12-06 (`docs/proposals/2026-12-06-owner-review-phone.md`)
found B3: the controls of the phone are too small for a finger. Row R35 measured why (R-0059): SDL gives pixels on Android,
and the S23 Ultra has a scale of the display of 3.75, so a control of 44 units is about 2.2 mm. The owner answered Q2 A
(ADR-0213 item 15). On 2026-12-06 the owner ordered a session to do R46, R47 and R48 in that order.

## Goal

On a phone each control of the home screen, the ring and the pad is at least 48 dp, the text grows with the scale of the
display, and the desktop does not change.

## Scope (in)

1. The scale of the user interface in the window, the input and the phone host (ADR-0221 item 1).
2. The controls and the targets of 48 units on a phone (item 2), and the letters at the pixels of the display (item 3).
3. The densities on a phone (item 4) and the amendment of ADR-0113 item 7 (item 5).
4. `PhoneTargetTests`, the tests of the input, and the check of the scale in the job of the emulator (item 6).
5. ADR-0221, the history of ADR-0113 and ADR-0175, the test sheet, the register, the roadmap and the ledger.
6. The findings V245 and T212 of the codebase review of 2026-12-06, because this task changes their files: a comma is the
   decimal sign of the command line and of the calibration, and the layout test gets the states MeshBody and JointChoice.

## Scope (out)

- The form of each region on a phone (row R14g).
- A smaller text on a phone (ADR-0027 item 6).
- A change of the scale of the display while the program is in the foreground.

## Acceptance criteria

- [x] On a phone each control of the home screen, each target of a tool of the ring and each field and key of the pad is
      at least 48 units in each direction (`PhoneTargetTests`).
- [x] The layout rule of ADR-0113 item 1 holds for the interface of a phone at 384 by 823, 411 by 858, both in landscape,
      and 360 by 640.
- [x] The image tests of the desktop do not change.
- [x] The job of the emulator gives the scale 2.625 and the size 411 by 858 units.
- [x] A clean build with 0 warnings, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and
      `eng/repo-gates` pass, and continuous integration passes.
- [ ] The owner checks the size of the controls on the S23 Ultra (R-0097; this criterion does not hold the merge).

## Decisions

The owner decided the row (Q2 A). The session chose the scale of the display as the scale (option A of ADR-0221), the text
at 26 units, rows of 30 units for "Compact" on a phone, and the scale read at each time in the foreground (ADR-0221
item 7). The owner can change them.

## Outcome

Status: Done · commit (the merge of the branch r47-phone-targets) · v0.515

## Method

Mechanical: the scale in the window, the input and the phone host; the sizes of the controls with the flag `phone`; the
            states of the layout test; the comma of V245.
Judgement:  the scale of the display as the unit (option A of ADR-0221), the text at 26 units, rows of 30 units for "Compact"
            on a phone, and the scale read at each time in the foreground.
Weakest:    the emulator proves the scale 2.625, not the 3.75 of the S23 Ultra; the owner checks the controls on the phone
            (R-0097). V246 and V247 stay open: this task changes one call in `NativeThreeDEngine.cs`, not the flow of the arms.
Self-review: the session read its own diff before the close: the division of `Extent`, `SafeInsets` and the place of a
            mouse by one scale, the sizes that the flag `phone` changes, and the two states of the layout test. It found that
            the check of the ring of a mesh body asked for "Joint" at each size, but "Joint" leaves a ring that has no room
            (ADR-0212 item 1); the check now asks for no "Move".

## Progress

- 2026-12-06: no phone on the cable and no local emulator, so the job of the emulator in continuous integration is the proof
  on a device. Locally the 1082 image tests pass with no change of an image of the desktop.
- 2026-12-06: the branch merged `main` at `299e19f8` (R46, v0.512). The counts of `eng/test-floor.txt` had a conflict; each
  count is the sum of the two changes.
- 2026-12-06: V245 and T212 of the codebase review of 2026-12-06. Four injections, each restored from its saved text, each
  made a test fail: the command line and the calibration that refuse a comma (`TypedValueTests`), and a mesh body with Move
  and a choice of a joint that shows the tools (`ResponsiveLayoutTests`).
- 2026-12-06: run 47718714854 of `93a5b0a2` passed each of its 7 jobs in attempt 1. The job of the emulator gave "The scale of the user interface is 2.625, so the window is 411 by 858 units".
  Closed at v0.515.
- 2026-12-06: run 47719652034 of the close (`4a6faeee`) failed on the emulator: "after the Home key: the engine drew no
  frame in 60 seconds". Android paused the activity at the Home key but did not stop it in 3 seconds, so SDL did not pause,
  the same engine drew on, and the test waited for a new engine that did not come. The program was right; the step of the
  test was not tied to its event (finding T215). Each Home key of the test now waits up to 30 seconds for the stop of the
  activity. No local emulator, so only a run of the job proves the change.
- 2026-12-06: run 47720568065 of `008eb546` passed each of its 7 jobs in attempt 1. Closed again at v0.515.
