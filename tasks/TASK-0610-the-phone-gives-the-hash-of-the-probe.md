---
id: 0610
title: The phone gives the hash of the current probe
status: Done
phase: P0.243
opened: 2026-12-19
depends-on: [0609]
governed-by: []
writes:
  create:
    - tasks/TASK-0610-the-phone-gives-the-hash-of-the-probe.md
  modify:
    - tasks/TASK-0610-the-phone-gives-the-hash-of-the-probe.md
    - tasks/TASK-0609-the-tile-join-reads-the-token.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0610 — The phone gives the hash of the current probe

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0208 item 3: a person proves android-arm64 with the reference phone, by step 10 of `docs/android-test-sheet.md`, and the
ledger records the date and the hash. R-0090 held the missing proof. The owner chose the run on 2026-12-19 and put the S23 Ultra
on the cable of this computer.

## Goal

The ledger records a run of the current probe on the S23 Ultra, and R-0090 closes.

## Scope (in)

1. Build the APK of `main` at v0.593, install it on the phone with `adb`, and run step 10.
2. Compare the hash with the hash of the runners.
3. Close R-0090, and remove the run from the list "Waiting for the owner".

## Scope (out)

- Steps 1 to 9 and 11 to 16 of the sheet: they need a person at the screen. R-0097 and finding V29 keep them.

## Acceptance criteria

- [x] The log of the phone gives the line "3DEngine: determinism" with the hash of the desktop runners.
- [x] R-0090 is closed, and the order no longer waits for the run.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.594

## Method

Mechanical: `adb shell am start ... --ez probe true`, then `adb logcat -d`, then a compare of two strings.
Judgement:  a run started by `adb` is step 10 as the sheet writes it; the owner allowed the computer on the phone for it.
Weakest:    one run on one phone; a later change of the probe needs a new run.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: the APK of `main` at `cf230ae8` (v0.593) on the S23 Ultra (SM-S918B, Android 17), installed with `adb install -r`.
  At 20:26:17 local time the log gave "3DEngine: determinism 3a9275e9f3e22cd82145ed5fdd19f41a38c07d7478e63aedf53a5bfb12de963d",
  the hash of the job that compares the runners in run 50515212909. Entry v0.594. Records the green run of TASK-0609.  Closed at v0.594.
- 2026-12-19: run 50530022049 of the branch (`34ea0c73`) passed on each job at attempt 1. Entry v0.595 records it, and run
  50530854635 of the merge `6e3567ca` on `main`.
