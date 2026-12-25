---
id: 0219
title: The phone keeps its document through the background, the picker and the Back key
status: Accepted
topic: Clients, platform
date: 2026-12-06
supersedes: []
superseded-by: []
amends: ['0073', '0079']
amended-by: []
affects:
  - 3DEngine.Android/**
  - 3DEngine.App/NativeThreeDEngine.cs
  - 3DEngine.App/WindowDispatch.cs
  - 3DEngine.App/PhoneLifecycle.cs
  - eng/android/smoke-emulator.sh
enforced-by: 3DEngine.ImageTests/PhoneLifecycleTests.cs
---

# ADR-0219 — The phone keeps its document through the background, the picker and the Back key

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The review of the phone of 2026-12-06 (`e4ded768:docs/proposals/2026-12-06-owner-review-phone.md`) found two faults on the S23 Ultra:

- **B1.** After the picker of "Import STL..." or the Home key, the app stayed black (R-0096). The log gave "the surface of
  the window is lost" just after `onResume()`, and then no line "in the foreground again".
- **B2.** After the Back key, each new start from the launcher failed with "SDL: failed to create window: Android activity
  has been destroyed", in the same process (R-0088).

The owner answered Q1 A: row R46 makes the phone keep its document in the three cases, with a test on the emulator.

The program uses SDL 3.5.0 (`ppy.SDL3-CS` 2026.1002.1; the native library names `SDL-3.5.0-ea7a2da`). This session read the
source of SDL at commit `ea7a2da`. The repository does not hold it. These facts of the source explain B1 and B2:

1. `Android_SendLifecycleEvent` (`src/core/android/SDL_android.c`) removes a queued pause when a resume comes, and sends
   neither. When the thread of the program does not read the pause before the person comes back, the program gets no
   background event and no foreground event. Android destroyed the surface all the same, so the next frame gives
   `VK_ERROR_SURFACE_LOST_KHR`. The session then waited for `SDL_EVENT_DID_ENTER_FOREGROUND` (ADR-0073 item 3), which
   never came. This is the probable cause of B1. Nobody saw the queue on a device.
2. `Android_OnDestroy` (`src/video/android/SDL_androidevents.c`) sets `Android_Destroyed`. Only `Android_InitEvents` clears
   it, and only after `Android_QuitEvents`, which runs when the events of SDL end. The phone never ended SDL. So after the
   first destroy of the activity, `Android_CreateWindow` refused each later window of the process with "Android activity
   has been destroyed". This is the cause of B2 and of R-0088.
3. `onNativeSurfaceCreated` sets the window property `SDL_PROP_WINDOW_ANDROID_WINDOW_POINTER`, and
   `onNativeSurfaceDestroyed` clears it. So the program can read if its window has a surface of Android now.

The hang of R34 after "Save as..." (branch `r34-phone-project-files`, not merged) also ended with "the surface of the window
is lost", so it probably has the cause of B1.

The options for B1:

- **A.** The next engine starts when the window has a surface again and no background event is open. A foreground event is
  not necessary.
- **B.** The engine makes a new surface and a new swapchain in place after a loss (option B of ADR-0073).

A keeps the path of ADR-0073 item 3 and needs no new path in the Vulkan layer. **Recommended: A.**

The options for the document after a destroy of the activity:

- **A.** A session that ends at the destroy of its activity keeps its document in the process, and the next session of the
  process takes it.
- **B.** The activity catches the Back key and moves its task to the background, so Back does not destroy it.

A also covers a destroy that the person does not cause, as R-0088 shows. B leaves that case. **Recommended: A.**

## Decision

1. **The wait for the next engine (B1).** After the engine ends, the session waits for its next engine (`EngineWait` in
   `PhoneLifecycle.cs`). The wait ends with a new engine when no background event is open and the window has a surface of
   Android (`SDL_PROP_WINDOW_ANDROID_WINDOW_POINTER` is not null). A background event opens the wait, and a foreground event
   closes it. A wait after a background event starts open. A wait after a lost surface does not, because the events of that
   background can be gone (Context, fact 1). A quit or a stale turn ends the session, as before (ADR-0079 item 4).
2. **The document after a destroy (B2).** A session that ends because its activity is destroyed (a quit, or a stale turn)
   keeps its host, its files of the phone and its store of assets in the process (`PhoneHost.s_kept`). The next session
   takes them after it holds the window (ADR-0079 item 4) and after its own window exists, so the earlier session stored them
   first, and a window that fails leaves them for the next session. The home screen and the import that waits pass with the
   files. Each document of the process has a number, and the log of each engine names it. A session that ends with an
   exception disposes its host.
3. **The end of SDL.** At its end, each session disposes its window and then calls `SDL_Quit`, before it gives up the window.
   The next window starts the events of SDL again, and `Android_Destroyed` is false again (Context, fact 2). The flag of a
   new start of the activity (ADR-0079 item 1) is a static of SDL, and `SDL_Quit` keeps it. `SDL_Quit` removes each other
   hint, so a session sets its hint and the flags of the test only after it holds the window. After a start with NEW_TASK and
   CLEAR_TASK, Android creates the new activity before it stops and destroys the old one. SDL keeps the state of its life cycle
   in statics of `SDLActivity`, so the callbacks of the old activity reach the session of the new one. The `onDestroy` of SDL
   queued a destroy for the events of SDL and destroyed the mutexes of the new create (run 47711192286: "failed to create
   window"). The `onStop` of the old activity paused SDL after the new session started (run 47712817236), and the
   `surfaceDestroyed` of its surface paused the earlier session (run 47712828799); a paused session waits for a resume, and
   none came. So SDL belongs to the newest activity from its create. Each callback of the life cycle of a stale activity runs
   the callback of SDL with `mBrokenLibraries` true, which skips its native work, and gets back the flag and the state that
   SDL set before it read the flag. The surface of a stale activity skips the work of SDL. The engine of a stale session ends
   at its next frame, so the session gives up the window. A session that SDL paused in the background waits for a resume with
   no time limit, and the create of SDL sends none. So, when SDL is paused, the create of a new activity resumes SDL before
   the create of SDL, which makes a new semaphore for the events of the life cycle.
4. **The test on the emulator.** The extra "picker" of the activity opens the picker of "Import STL..." after the first
   frame, as a tap does. `eng/android/smoke-emulator.sh` then cancels the picker with Back, presses the Home key and starts
   the activity with the intent of the first start, and then starts it with the flags NEW_TASK and CLEAR_TASK, so Android
   destroys the activity and creates a new one in the same process. Then it presses the Home key and starts the activity
   with the same flags again, for a destroy in the background. After each return the engine must draw document 1, in
   the same process, with no "failed to create window". A failure fails the job. The test does not use the Back key: the
   program keeps the keyboard of Android open, and the keyboard takes each Back key (runs 47706918490 and 47707800000; B4,
   row R14g). The setting "Don't keep activities" did not destroy the activity on the emulator (run 47708799780).
5. **The amendments.** This record amends ADR-0073 item 3: a new engine needs a surface and no open background event, not a
   foreground event. It amends ADR-0079 item 3: a new start of the activity in the same process keeps the document of the
   session that ran.
6. **The choices of the session.** The owner can change each one. Back keeps the behaviour of Android, which can destroy
   the activity (B2) or move its task to the background; item 2 keeps the document in both cases. The document lives in the
   process only, so it is lost when Android ends the process; row R34 gives the file. The extra "picker" is a hook for the
   test, as "probe" and "measure" are.

## Consequences

**Good:** the picker, the Home key and the Back key no longer end the work of a person on the phone while the process
lives. A destroy of the activity by Android, as in R-0088, keeps the document too. The job of the emulator proves the three
cases at each run.

**Bad:** the causes come from the source of SDL, not from a device. The emulator runs Vulkan in software, and the S23 Ultra
can give another order of events. The selection, the open pad and the camera still go at each return (ADR-0073). While the
keyboard is open, the Back key closes only the keyboard, so the emulator tests a destroy by a new start and not by Back.
Android can end the process in the background, and the document then goes. The resume at the create covers an order that
no run gave: on the emulator Android destroyed the activity in the background before the new create (run 47714998998). The test needs the first frame, which the
emulator can fail to draw (ADR-0061 item 3); the job then gives a warning and does not test the life cycle.

**Next:** the owner repeats the three cases on the S23 Ultra (R-0097). Row R34 takes this record before its merge, and its
hang after "Save as..." is checked again.

## History

- 2026-12-06 · TASK-0528 · The record, with the recommended options as choices of the session (rules of the run of R46 to R48).
- 2026-12-06 · TASK-0528 · Items 2 and 3: the take after the window, the hint after the hold of the window, and the destroy
  of a stale activity that leaves the events of SDL (run 47711192286; findings D1, D6 and D7 of the codebase review of
  2026-12-06).
- 2026-12-06 · TASK-0528 · Item 3: each callback of a stale activity and of its surface leaves SDL, and the engine of a
  stale session ends at its next frame; the create resumes a paused earlier session; the test adds a destroy in the
  background (runs 47712817236 and 47712828799).
- 2026-12-13 · TASK-0551 · The code of this decision for the actions and the armed taps of the window moves from
  `NativeThreeDEngine.cs` to `WindowDispatch.cs` (ADR-0238), and the affects field names the new file. No decision changes.
