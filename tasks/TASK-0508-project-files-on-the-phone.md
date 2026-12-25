---
id: 0508
title: The phone opens and saves a project file through the document picker of Android
status: Done
phase: R34
opened: 2026-12-04
depends-on: [0316, 0505]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0061, 0072, 0073, 0075, 0076, 0077, 0078, 0079, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0137, 0138, 0140, 0150, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0178, 0184, 0187, 0188, 0199, 0202, 0204, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0242, 0243, 0245, 0246, 0251, 0257, 0266, 0268, 0275]
writes:
  create:
    - tasks/TASK-0508-project-files-on-the-phone.md
    - docs/adr/0205-project-files-on-the-phone.md
  modify:
    - tasks/TASK-0508-project-files-on-the-phone.md
    - docs/adr/0205-project-files-on-the-phone.md
    - 3DEngine.Android/PhoneHost.cs
    - 3DEngine.App/ISessionHost.cs
    - 3DEngine.App/LocalSessionHost.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/PhoneFiles.cs
    - 3DEngine.App/ProjectFiles.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Part.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine.App/StlOpening.cs
    - 3DEngine.Android/MainActivity.cs
    - 3DEngine.ImageTests/StlOpeningTests.cs
    - 3DEngine.ImageTests/PhoneFilesTests.cs
    - 3DEngine.ImageTests/DesktopDocumentTests.cs
    - 3DEngine.ImageTests/PhoneLifecycleTests.cs
    - docs/adr/0102-a-project-in-any-folder.md
    - docs/adr/README.md
    - docs/android-test-sheet.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - tasks/TASK-0636-the-reject-tap-is-not-reproduced.md
  forbid:
    - Engine.Contracts/**
    - Engine.Api.Http/**
    - Engine.Kernel/**
    - Engine.Core/**
    - 3DEngine.Core/**
---

# TASK-0508 — The phone opens and saves a project file through the document picker of Android

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R34 of the roadmap: "The phone opens and saves a project file through the document picker of Android, which gives a content
address and not a path (R-0056 …). The home screen of the phone gets 'Open project' and 'Save' as the desktop has them (P9g). Its
ADR decides how a content address takes the place of a folder." The owner opened a session for R35 and R34 on 2026-11-30 and does
the steps on the phone. The proposal `docs/proposals/2026-12-04-project-files-on-the-phone.md` gave four questions; the owner
answered "a a a a" on 2026-12-04. The branch starts from the branch of R35 at `05e59c15` (v0.490).

## Goal

A person opens a project file from a folder of the phone, changes it, saves it, closes the app, and opens it again with the change.

## Scope (in)

1. `PhoneFiles` gets a private folder of working files: an open copies a content address to a working file and checks it, and the
   next session holds the working file as its journal (ADR-0205 item 1).
2. "Save" in the file menu and in the command line for a document with an origin; "Save as..." to a content address
   (ADR-0205 item 2).
3. The phone host writes the working file to its origin at the background, at the end and before a change of document, and
   deletes the private folder at the start (ADR-0205 items 3 and 4).
4. "Export STL..." to a content address, and a content address keeps its name (ADR-0205 item 6).
5. Step 17 of the test sheet of the phone (step 13 on the branch of 2026-12-04; `main` took 13 to 16 before the merge), run on
   the S23 Ultra.

## Scope (out)

- A change of `Engine.Contracts`, of `Engine.Core`, of a command or of an event kind; no new diagnostic code.
- Recent projects on the phone (Q3 A), a check of a change on another device (Q4 A), a share sheet, and a folder as a project.
- The cause of R-0088 (four failed creates of the activity).

## Acceptance criteria

- [x] An open gives a working file with the content address as its origin, and the next session opens it (`PhoneFilesTests`).
- [x] A file that the check refuses leaves no working file and no request.
- [x] "Save as..." of a new part moves its journal to a working file and writes it to the address; "Save" writes later changes.
- [x] A failed write gives `E-IO-SAVE-FAILED` and keeps the origin.
- [x] The file menu holds "Save" only for a document with an origin (`DesktopDocumentTests`).
- [x] Step 17 passed on the S23 Ultra on 2026-12-21. The session ran it by adb, which the rule of the owner of 2026-12-19
  permits for a check that a screenshot and the log decide; the owner gave the phone for the run ("go").
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

ADR-0205 records the model and the answers of the owner. It amends ADR-0102 item 9.

- A working file, not a journal on the content address: a provider may not permit an append, and a write that fails in the middle
  of a commit can damage the file.
- The private folder goes at each start, because no list names its files (no recent projects).
- The write of the origin reads the journal in the serial section of the session, so no commit writes at the same time.

## Outcome

Status: Done at v0.621. The phone opens a project through the picker, saves it with "Save" and "Save as...", writes it at
the pause, at the background and at the end, and shows the name that the provider gives. R-0056 closed.

## Method

Mechanical: the default members of `IDocumentFiles`, the label and the action "Save", the content names, the counts of
`eng/test-floor.txt`.

Judgement: the model of the working file, the order of the write and the delete at a change of document, and the limit of 64 MiB
for a read.

Weakest: the tests give the content addresses as a store in memory; only the run of the owner shows the picker, the provider and
the permission of a content address after a new start of the process.

Self-review: I read the whole diff against `main` after the merge. Two points changed the code. The top bar read the name of
the origin at each frame, which asked the provider each time, so the name is read one time at the start of the session. A "Save"
from the menu and the write at the pause can come at the same time, so a lock in `PhoneFiles` makes each write serial. A
pause that comes during a change of document waits for the lock of the phone host and writes no disposed document.

## Progress

- 2026-12-04: opened from `05e59c15` (v0.490, the branch of R35); the proposal and its answers; `PhoneFiles`, the phone host and
  "Save"; 10 tests of `PhoneFilesTests` and one of `DesktopDocumentTests`. The injection of three faults (no delete of a refused
  working file, "Save" always in the menu, no "Save" in the line) made three named tests fail.
- 2026-12-21: merged `main` `b489d78b` into the branch (`r34-phone-files-b`). The conflicts kept the kept document of ADR-0219,
  the proposals of the session and the file menu of `main`. The run on the S23 Ultra found two gaps and fixed them: the downloads
  provider gives a number as the name (ADR-0205 item 9, a new test proved by injection), and the session saw the pause only at
  the return (item 11, the write at the pause). Item 10: a kept document keeps its working file. Step 17 passed.
- 2026-12-21: run 50800932662 of `0ae9db83` failed on two source tests of `PhoneLifecycleTests`; the test pins the write at
  the pause now, and the removal of the write makes it fail.
- 2026-12-25: `docs/proposals/2026-12-04-project-files-on-the-phone.md` left with TASK-0653, so it left the list `create`.
