---
id: 0620
title: The tests of the judge hold a failed read of a test file and the steps of the workflow
status: Done
phase: P0.252
opened: 2026-12-20
depends-on: [0619]
governed-by: [0275]
writes:
  create:
    - tasks/TASK-0620-the-tests-of-the-judge-hold-each-step.md
  modify:
    - tasks/TASK-0620-the-tests-of-the-judge-hold-each-step.md
    - tasks/TASK-0619-a-read-of-the-session-gets-a-view.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Tests/Governance/WriteSetJudgeTests.cs
  forbid:
    - eng/write-set-check/**
    - .github/workflows/**
---

# TASK-0620 — The tests of the judge hold a failed read of a test file and the steps of the workflow

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T37 of the codebase review of 2026-10-11 is open in part since TASK-0061: a failed read of a test file and the steps
of the workflow that build and run the judge have no test. A review agent turned the failure into a skip in
`eng/write-set-check/Judge.cs`, and each test of the judge passed. The codebase review of 2026-12-20 lists T37 as one of the
four open medium findings.

## Goal

A skip in place of the failed read, or a change of a step of the workflow that runs the judge, fails a test.

## Scope (in)

1. A test of the judge for a failed read of a changed file under `Engine.Tests/`, by `ls-tree` and by `show`.
2. A test that reads `.github/workflows/ci.yml` for the steps that build and run the judge.

## Scope (out)

- The judge and the workflow: they do not change.
- The part of finding T32 on `main` (a green later push to `main` hides a red earlier push).

## Acceptance criteria

- [x] A skip in place of the failed read fails the test of the failed read.
- [x] A change of the arguments of the judge in the workflow fails the test of the steps.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes on the
      branch.

## Outcome

T37 is fixed. Two injections failed the new tests: the skip of the review in `Judge.cs` (both cases of the failed read), and
`--strict` out of the step of `main` (the test of the steps).

## Method

Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: three tests, two injections, entry v0.604. Records the green run of TASK-0619. Run 50565690680 failed: the floor off
  Linux counted the new tests, which run on Linux only; corrected. Closed at v0.604.
- 2026-12-20: run 50566424377 of the branch (`e6ce19b5`) passed at attempt 1; merged to `main` at `db58a5ec` (TASK-0621).
