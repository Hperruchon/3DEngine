---
id: 0626
title: On main the judge of the write set starts at the last commit that it passed
status: Done
phase: P0.258
opened: 2026-12-20
depends-on: [0625]
governed-by: []
writes:
  create:
    - tasks/TASK-0626-on-main-the-judge-starts-at-the-last-green-judge.md
    - docs/adr/0280-on-main-the-judge-starts-at-the-last-green-judge.md
  modify:
    - tasks/TASK-0626-on-main-the-judge-starts-at-the-last-green-judge.md
    - tasks/TASK-0625-the-missing-tests-of-the-open-findings.md
    - .github/workflows/ci.yml
    - Design.Tests/Governance/WriteSetJudgeTests.cs
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0626 — On main the judge of the write set starts at the last commit that it passed

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T32 (medium) of the codebase review of 2026-10-09 stays open in part: on `main` the job of the write set judges the
commits of the push only, so a green later push hides a refused earlier push. Answer 1 of the owner on 2026-12-20 (TASK-0624).

## Goal

On `main` a commit that the judge refused stays in the range of each later push.

## Scope

In: the step of the job of the write set, its permission, the test of the lines of the step, and ADR-0280.

Out: a change of the judge program, and a list of accepted commits (ADR-0280, alternatives).

## Acceptance criteria

- [x] On `main` the base is the newest commit at or before the tip before the push whose job of the write set passed.
- [x] With no such run, or no list, the base is the tip before the push.
- [x] The job has `actions: read` and `contents: read` only.
- [x] `WriteSetJudgeTests` holds the lines, and fails with the old step.

## Outcome

See the ledger entry v0.610.

## Method

Read the step and the finding. Run the two calls of the interface of GitHub locally on the real list of runs: the base was
`4298815c`, the newest commit whose job passed, before the tip `5f9db334`, whose run was in progress.

Self-review: the step falls back to the old base on each error, so the change cannot make the job weaker than before.

## Progress

- 2026-12-20: opened from answer 1 of TASK-0624.
- 2026-12-20: the step, entry v0.610. Records the green run of TASK-0625. The first run on `main` after the merge must print the base of the range;
  the next ledger entry gives it.
- 2026-12-20: run 50622874017 of the branch (`86560580`) passed at attempt 1; merged to `main` at `09bd9f76` (TASK-0627).
