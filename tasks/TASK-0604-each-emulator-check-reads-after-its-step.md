---
id: 0604
title: Each check of the life cycle in the job of the emulator reads the log after its step
status: Done
phase: P0.237
opened: 2026-12-19
depends-on: [0603]
governed-by: [0074, 0173, 0208, 0219, 0221]
writes:
  create:
    - tasks/TASK-0604-each-emulator-check-reads-after-its-step.md
    - Engine.Tests/Pipeline/EmulatorLifeCycleTests.cs
  modify:
    - tasks/TASK-0604-each-emulator-check-reads-after-its-step.md
    - tasks/TASK-0603-the-step-reader-install-retries.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - eng/android/smoke-emulator.sh
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0604 — Each check of the life cycle in the job of the emulator reads the log after its step

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T215 (low) of the codebase review of 2026-12-06: in `eng/android/smoke-emulator.sh`, `wait_draw n` took the n-th line
"draws document" of the whole log, not a line after its step. If a return gave two engines, a later check could pass on a line
from before its step. The checks of "keeps", "takes" and "an earlier session waits" read the whole log.

## Goal

Each check of a step of the life cycle reads only the lines of the log after the start of its step.

## Scope (in)

1. A function `step` writes a line with the tag `3DEngineSmoke` to the log of Android before each step; `since_step` gives the
   lines after it.
2. `wait_draw` takes the first line "draws document" after the line of its step; the three checks of the session read
   `since_step`.
3. If the log lost the line of the step, the check reads the whole log, with a warning, as before.
4. A test of the text of the script.

## Scope (out)

- A change of the steps themselves or of their time limits.

## Acceptance criteria

- [x] The test needs a step before each wait after the start, no wait by number, and `since_step` in each check of the session.
- [x] With the old script each of the five tests fails.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes, with the
      job of the emulator.

## Outcome

Status: Done · v0.588

## Method

Mechanical: the test reads the script as text; the job of the emulator runs it.
Judgement:  a line in the log, not a count of lines, because Android can drop old lines of its buffer, and a count then goes
            down.
Weakest:    only the job of the emulator runs the script; the test checks its text, not its behaviour. The awk filter ran
            locally on a sample log.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.236 for finding T215. The change, the test and ledger entry v0.588. Records the green run of
  TASK-0603. Closed at v0.588.
- 2026-12-19: run 50505350122 of the branch (`0f87839b`) failed in the job of the emulator: with `pipefail` the pipe
  `since_step | grep -q` failed on SIGPIPE. The checks read a file now (`step_has`).
- 2026-12-19: run 50507137449 of the branch (`09f28ed6`) passed on each job at attempt 1, with the five steps of the life cycle
  in the job of the emulator. Entry v0.589 records it.
