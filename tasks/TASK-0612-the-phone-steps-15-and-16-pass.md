---
id: 0612
title: Steps 15 and 16 of the phone pass on the S23 Ultra, and R-0097 closes
status: Done
phase: P0.245
opened: 2026-12-19
depends-on: [0611]
governed-by: []
writes:
  create:
    - tasks/TASK-0612-the-phone-steps-15-and-16-pass.md
  modify:
    - tasks/TASK-0612-the-phone-steps-15-and-16-pass.md
    - tasks/TASK-0611-the-home-screen-keeps-its-way-back.md
    - docs/register.md
    - docs/roadmap.md
    - docs/android-test-sheet.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0612 — Steps 15 and 16 of the phone pass on the S23 Ultra, and R-0097 closes

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

R-0097 asks for steps 8, 13, 14, 15 and 16 of `docs/android-test-sheet.md` on the S23 Ultra. TASK-0611 recorded steps 8, 13
and 14. The owner ran steps 15 and 16 on 2026-12-19 with the APK of TASK-0611, without the cable, and said that the session
must do a check like step 15 itself.

## Goal

R-0097 closes, and the test sheet says which checks the session does through `adb`.

## Scope (in)

1. The result of steps 15 and 16, and the close of R-0097.
2. A paragraph in section 3 of the test sheet: a check that a picture decides is the work of the session.

## Scope (out)

- A script that does step 15 through `adb`: a later run of the sheet can add it when it needs it.

## Acceptance criteria

- [x] R-0097 is closed with the result of the owner, and the order no longer waits for a run of the phone.
- [x] Section 3 of the test sheet gives the rule of the owner and the commands of `adb`.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.596

## Method

Mechanical: the register, the roadmap and the sheet change; no code changes.
Judgement:  the rule of the owner goes in the sheet, so that the next run of the sheet reads it.
Weakest:    the owner measured step 15 and gave no number; the record says "pass".
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: the owner reported "step 15, it works" and "step 16 it works". Entry v0.596. Records the green runs of TASK-0611.
  Closed at v0.596.
- 2026-12-20: run 50542804476 of the branch (`bbb24e9b`) passed on each job at attempt 1, and run 50543486148 of the merge
  `8948aed1` on `main`. Entry v0.597 records them.
