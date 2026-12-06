---
id: 0528
title: The phone keeps its document through the background, the picker and the Back key
status: Done
phase: R46
opened: 2026-12-06
depends-on: [0523]
governed-by: [0007, 0019, 0025, 0029, 0061, 0072, 0073, 0074, 0075, 0076, 0077, 0079, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0204, 0208, 0212, 0217, 0218, 0219, 0220]
writes:
  create:
    - tasks/TASK-0528-the-phone-keeps-its-document.md
    - docs/adr/0219-the-phone-keeps-its-document.md
  modify:
    - tasks/TASK-0528-the-phone-keeps-its-document.md
    - docs/adr/0219-the-phone-keeps-its-document.md
    - 3DEngine.Android/MainActivity.cs
    - 3DEngine.Android/PhoneHost.cs
    - 3DEngine.App/PhoneLifecycle.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.ImageTests/PhoneLifecycleTests.cs
    - eng/android/smoke-emulator.sh
    - eng/test-floor.txt
    - docs/adr/0073-the-phone-cuts-and-keeps-its-document.md
    - docs/adr/0079-the-activity-may-start-again.md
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

# TASK-0528 — The phone keeps its document through the background, the picker and the Back key

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R46 of `docs/roadmap.md`. The review of the phone of 2026-12-06 (`docs/proposals/2026-12-06-owner-review-phone.md`)
found B1: after the picker or the Home key the app stayed black (R-0096), and B2: after Back each new start failed with
"failed to create window" (R-0088). The owner answered Q1 A (ADR-0213 item 15). On 2026-12-06 the owner ordered a session
to do R46, R47 and R48 in that order.

## Goal

After the picker, the Home key and the Back key, the phone shows the same document again, in the same process.

## Scope (in)

1. The wait for the next engine ends when the window has a surface again (ADR-0219 item 1).
2. A session that ends at the destroy of its activity keeps its document for the next session (item 2).
3. Each session ends SDL after its window (item 3).
4. The extra "picker" and the steps of the life cycle in the test of the emulator (item 4).
5. ADR-0219, the history of ADR-0073 and ADR-0079, the test sheet, the register, the roadmap and the ledger.

## Scope (out)

- A project file on the phone (row R34).
- The selection, the open pad and the camera after a return (ADR-0073).
- A new surface in place, in the Vulkan layer (option B of ADR-0219).

## Acceptance criteria

- [x] On the emulator, after the picker and after the Home key, the engine draws document 1 again.
- [x] On the emulator, after Back, a start from the launcher draws document 1, in the same process, with no "failed to
      create window". The keyboard takes each Back on the emulator (B4), so a start with CLEAR_TASK destroys the activity
      in its place (Progress).
- [x] The tests of `EngineWait` and of the source of the host pass.
- [x] A clean build with 0 warnings, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and
      `eng/repo-gates` pass, and continuous integration passes.
- [ ] The owner repeats the three cases on the S23 Ultra (R-0097; this criterion does not hold the merge).

## Decisions

The owner decided the row (Q1 A). The session chose the condition of a surface for the next engine, the document in the
process after a destroy, `SDL_Quit` at the end of each session, the Back key of Android with no override, and the extra
"picker" for the test (ADR-0219 item 6). The owner can change them.

## Outcome

Status: Done · commit (the merge of the branch r46-phone-keeps-document) · v0.512

## Method

Mechanical: the life cycle of ADR-0073 and ADR-0079, the turns of the sessions, the job of the emulator.
Judgement:  a surface and no open background event, not a foreground event, start the next engine; the process keeps the
            document of a destroyed activity; `SDL_Quit` after each window.
Weakest:    the emulator destroys the activity with a start that clears its task, not with Back, because the keyboard takes
            each Back (B4); the owner repeats Back on the S23 Ultra (R-0097). The resume at the create covers an order that
            no run gave (ADR-0219, Consequences).
Self-review: the session read its own diff of the code before the close. It found no fault. The text of R-0097 still named
            the Back key as a proof of the emulator; it is corrected. After runs 47711192286, 47712817236 and 47712828799
            the session read each callback of SDLActivity and SDLSurface that a stale activity can call, and found the
            paused session in the background; `d16065b9` corrects it.

## Progress

- 2026-12-06: no phone on the cable and no local emulator, so the job of the emulator in continuous integration is the proof
  on a device. The session read the source of SDL 3.5.0 at `ea7a2da` for the causes (ADR-0219, Context).
- 2026-12-06: run 47706918490 drew document 1 after the picker and after the Home key ("the window has a surface again,
  with no foreground event of SDL"). Its first Back went to the keyboard of Android, so the test now presses Back again.
  The injection of the old wait (run 47706943608) failed at "after the picker", and the injection with no `SDL_Quit` (run
  47706947490) failed in `PhoneLifecycleTests`.
- 2026-12-06: run 47707800000 pressed Back three times, and each Back went to the keyboard of Android, which the program
  keeps open (B4). The test now destroys the activity with the setting "Don't keep activities" and the Home key.
- 2026-12-06: in run 47708799780 the setting "Don't keep activities" only stopped the activity. The test now starts the
  activity with NEW_TASK and CLEAR_TASK, which destroys it and creates a new one in the same process (R-0088).
- 2026-12-06: the branch merged `main` at `f8efdd68` (P27, v0.513). The list of the ADRs and the counts of the tests of
  `eng/test-floor.txt` had a conflict; the list holds both rows, and each count is the sum of the two changes.
- 2026-12-06: run 47709728245 of `7b286f7a` passed each of its 7 jobs in attempt 1. On the emulator, after the picker,
  the Home key and a start with CLEAR_TASK, the engine drew document 1 in process 3488, and the new session took document
  1 of the earlier session. The injection with no `SDL_Quit` (run 47709731610 of `94cf2287`) failed in
  `PhoneLifecycleTests` and on the emulator ("after the destroy: the engine drew no frame in 60 seconds").
- 2026-12-06: the self-review read the diff of the code and found no fault. Closed at v0.512.
- 2026-12-06: run 47711192286 of the close (`f74b4790`) failed on the emulator: "after the destroy: the engine drew no
  frame in 60 seconds". Android created the new activity before it destroyed the old one. The `onDestroy` of SDL of the old
  activity came after the new session took document 1, queued a destroy for the events of SDL and destroyed the mutexes of
  the new create, and the window of the new session failed with "Android activity has been destroyed". Document 1 was
  lost with it, because the session took it before its window (finding D1 of the codebase review of 2026-12-06). Run
  47709728245 passed only because the destroy came before the new window. The destroy of a stale activity now runs the
  `onDestroy` of SDL with `mBrokenLibraries` true, the session takes the document after its window, and the hint and the
  flags of the test come after the hold of the window (findings D6 and D7). The job of the emulator reads its log again 5
  seconds after the last draw (finding D5). `governed-by` gets ADR-0220 of P27, which the merge of `main` brought (finding
  D4). Four injections, each restored from its saved text, each made a test of `PhoneLifecycleTests` fail: the stale
  destroy that reaches SDL, the flag not given back, the take before the window, and the hint before the hold.
- 2026-12-06: runs 47712817236 and 47712828799 of `7046bca0` failed on the emulator in two other orders. In the first, the
  `onStop` of the old activity paused SDL after the new session started, and the new session waited for a resume that
  never came. In the second, the old engine drew on until the old surface was destroyed after the new session started; SDL
  paused, the old session waited for a resume inside the pump of SDL, and it kept the window, so the new session ended
  with "The window of an earlier session of this process stayed for 10 seconds". Each callback of the life cycle of a stale
  activity now runs with `mBrokenLibraries` true and gets back the state of SDL, its surface skips SDL, and the engine of a
  stale session ends at its next frame. Four injections, each restored from its saved text, each made a test of
  `PhoneLifecycleTests` fail: the stop that reaches SDL, the next state not given back, the lost surface that reaches SDL,
  and the engine that draws on.
- 2026-12-06: the self-review of that change found one more order. A create resets the thread of SDL and sends no resume, so
  a session that SDL paused in the background (the Home key, then a start with CLEAR_TASK) waited with no time limit and
  kept the window. The create now resumes SDL for it before `base.OnCreate`, because `nativeSetupJNI` there makes a new
  semaphore for the events of the life cycle. The job of the emulator adds this destroy in the background. Two injections
  made `A_Create_Resumes_A_Paused_Earlier_Session_Before_SDL_Starts_Again` fail: no resume, and the resume after the create.
- 2026-12-06: run 47714998998 of `d16065b9` passed each of its 7 jobs in attempt 1. On the emulator the engine drew document 1
  after the picker, the Home key, the destroy and the destroy in the background, in the same process. In the background
  Android destroyed the old activity before the new create, so the resume at the create came after the end of the earlier
  session and did no harm. Closed again at v0.512.
