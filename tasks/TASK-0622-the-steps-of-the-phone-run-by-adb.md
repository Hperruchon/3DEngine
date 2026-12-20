---
id: 0622
title: The steps of the phone that waited run by adb on the S23 Ultra
status: Done
phase: P0.254
opened: 2026-12-20
depends-on: [0621]
governed-by: []
writes:
  create:
    - tasks/TASK-0622-the-steps-of-the-phone-run-by-adb.md
  modify:
    - tasks/TASK-0622-the-steps-of-the-phone-run-by-adb.md
    - tasks/TASK-0621-the-relaunch-of-the-phone-holds.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - 3DEngine.Android/**
---

# TASK-0622 — The steps of the phone that waited run by adb on the S23 Ultra

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding V29 of the codebase review of 2026-10-28: steps 1 to 7, 9, 11 and 12 of `docs/android-test-sheet.md` had no run on a
phone. Finding V250 of the codebase review of 2026-12-20: no run on a device showed "Back to the document" after a destroy of the
activity. Finding V144 of the codebase review of 2026-11-08 (b): the cause of V141 was inferred. On 2026-12-20 the owner asked for
the findings that the phone can close ("1 and 2 and prepare 3"). The owner said on 2026-12-19 that a check that a picture decides
is the work of the session.

## Goal

Each of these steps has a result from the S23 Ultra, read by screenshot and log.

## Scope (in)

1. Steps 1 to 7, 9, 11 and 12 of the test sheet, driven with `adb shell input` on the APK of v0.604.
2. The path of V250: the home screen of "Start", a destroy of the activity, and a new start.

## Scope (out)

- The pinch of step 6: `adb shell input` gives one pointer only. It stays with the owner.
- A change of the program of the phone.

## Acceptance criteria

- [x] Each step has a result and the lines of the log that decide it.
- [x] A step whose result differs from the sheet has a register entry.
- [x] The write-set check and `eng/repo-gates` pass, and continuous integration passes on the branch.

## Outcome

- Steps 1, 2, 3, 4, 5, 7 and 11 pass. Step 4 shows Move, Hide, Remove, Focus and "Cut with" on the ring of the body; Rename is
  under the dots. Step 11: the phone uses the navigation with three buttons, and Undo and Redo are above its bar.
- Step 6 passes for one finger: the camera turns and the hole shows. The pinch has no run.
- Step 12 passes, with each line of the sheet: 384 by 823 units at a scale of 3.75; 300 frames with a box and a cylinder at a
  render median of 1.4 ms; an octahedron of 297992 triangles up in 176 ms; its edges in 913 ms (2316 edges); 300 frames with the
  octahedron at 1.6 ms; "measure ends".
- Step 9 does not agree with the sheet. A close from the list of recent apps destroys the activity, but the process stays, and
  a new start takes the same document ("the session takes document 2 of the earlier session"). Only a stop of the process gives
  a new document. The sheet dates from before ADR-0219 item 2. Register entry R-0104 asks the owner which result is correct.
- V250 is fixed: on the home screen of "Start", Back destroyed the activity ("the session keeps document 2"); the new start
  showed "Back to the document", and a tap on it gave the same box.
- V144 is fixed: ADR-0079 item 5 already calls the cause inferred, and 100 relaunches (TASK-0621) gave no crash.

## Method

The setting "Do not keep activities" (`always_finish_activities`) did not destroy the activity at the picker on this phone, so
the run used the Back key of the system on the home screen. The setting was removed after the run.

Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: the steps on the S23 Ultra (serial R3CW30FFPCP), R-0104, entry v0.606. Records the green runs of TASK-0621. Closed at v0.606.
- 2026-12-20: run 50618758996 of the branch (`83e26bde`) passed at attempt 1; merged to `main` at `e7fd8eb7` (TASK-0623).
