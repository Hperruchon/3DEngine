---
id: 0611
title: The home screen of Start keeps its way back after a destroy of the activity of the phone
status: Done
phase: P0.244
opened: 2026-12-19
depends-on: [0610]
governed-by: [0007, 0019, 0025, 0029, 0072, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266, 0268]
writes:
  create:
    - tasks/TASK-0611-the-home-screen-keeps-its-way-back.md
  modify:
    - tasks/TASK-0611-the-home-screen-keeps-its-way-back.md
    - tasks/TASK-0610-the-phone-gives-the-hash-of-the-probe.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - docs/adr/0222-start-and-the-home-view.md
    - eng/test-floor.txt
    - 3DEngine.App/ISessionHost.cs
    - 3DEngine.App/PhoneFiles.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine/DesktopDocument.cs
    - 3DEngine.ImageTests/StartAndHomeViewTests.cs
    - 3DEngine.ImageTests/WindowDispatchTests.cs
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0611 — The home screen of Start keeps its way back after a destroy of the activity of the phone

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

R-0097 asks for steps 8, 13 and 14 of `docs/android-test-sheet.md` on the S23 Ultra. The owner ran them on 2026-12-19 with
the APK of v0.594, and the session read the log through `adb`. In step 13 Android destroyed the activity at the open of the
picker of an STL file. After Back in the picker, the new engine showed the home screen of a first start, with no "Back to the
document" (ADR-0222 item 3). The document was still there, but the person had no way back to it.

## Goal

The home screen that "Start" opened keeps "Back to the document" in a new engine of the same files.

## Scope (in)

1. `IDocumentFiles.HomeBack`, which `PhoneFiles` and `DesktopDocument` keep; "Start" sets it.
2. `NativeThreeDEngine.ShowStartHome` gives the way back from it.
3. A test, and the record of the run of the phone.

## Scope (out)

- Steps 15 and 16 of the sheet (rows R47 and R48): they stay in R-0097.

## Acceptance criteria

- [x] A new engine of files whose home screen came from "Start" shows "Back to the document"; at a first start it shows none.
- [x] With `HomeBack` removed from the start of the engine, the test fails.
- [x] On the S23 Ultra, steps 8, 13 and 14 pass, and the corrected APK shows the way back after Back in the picker.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.595

## Method

Mechanical: the test makes two `DesktopUi` on one `PhoneFiles`, as two engines of one document.
Judgement:  a flag in the files of the host, not a test of the log of the document; an empty new part also has a way back.
Weakest:    in the run of the corrected APK, Android did not destroy the activity at the picker, so the phone saw the way back
            of the same engine; the test proves the new engine.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: the owner ran steps 8, 13 and 14 on the S23 Ultra. Step 8: document 2 after Home, in the same process. Step 14:
  "the session keeps document 5" and "the session takes document 5", and no "failed to create window". Step 13: the import
  of a picked file passed, and after Back the home screen had no way back. The correction, the test, one injection, and a
  run of the corrected APK. Entry v0.595. Records the green run of TASK-0610. Closed at v0.595.
- 2026-12-19: run 50534133674 of the branch (`bce0883c`) failed on the gate of Windows and of macOS: the new test runs there
  too, so the count of `3DEngine.ImageTests` off Linux is 1137, not 1136. The test floor gets it. Closed again at v0.595.
- 2026-12-19: run 50535051341 of the branch (`8c339ebe`) passed on each job at attempt 1, and run 50535868171 of the merge
  `c09d4501` on `main`. Entry v0.596 records them, and the failed run 50534133674.
