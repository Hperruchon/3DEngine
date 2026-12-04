---
id: 0513
title: The test of a pair above the bound of work of a preview gives a small bound, so no time decides it
status: Done
phase: P0.212
opened: 2026-12-04
depends-on: [0493, 0509]
governed-by: [0185, 0187, 0188]
writes:
  create:
    - tasks/TASK-0513-the-test-of-a-pair-at-the-limit-of-a-preview.md
  modify:
    - tasks/TASK-0513-the-test-of-a-pair-at-the-limit-of-a-preview.md
    - Engine.Tests/Http/ProposalPreviewTests.cs
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0513 — The test of a pair above the bound of work of a preview gives a small bound, so no time decides it

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the job "Gate on ubuntu-latest" of run 47293363263 (branch p0210-motion-record, documents only) failed on
`ProposalPreviewTests.A_Pair_Above_The_Bound_Of_Work_Has_The_State_Limit`: "No preview of the proposal ... came in 30 s". The
planning session reported it. Windows and macOS passed, and the run 47291323330 of `main` passed.

The cause is K24 (TASK-0493, ADR-0206 item 3). Until K24 a count of products refused two spheres of 3,968 triangles before any
work. Since K24 the check counts its tests as they run, so the preview of two spheres in the same place spends the whole bound
of 150,000 tests (about 15 million splits of the intersection) before the state limit. The test took 6 s on the computer of the
owner (a Debug build), and more than the limit of 60 s of the test on a Linux runner with the other tests. So a time decided the
test, against the rule of P0.173 (ADR-0173): no time decides a test. The message of the limit said "30 s", but the limit is 60 s.

## Goal

The test of the state limit of a pair of a preview does work that does not depend on `PreviewWork.Most`, and the message of
the limit of the wait gives the true limit.

## Scope (in)

1. `A_Pair_Above_The_Bound_Of_Work_Has_The_State_Limit` runs the fork of the preview with a bound of 1,000 tests, as the tests of
   the bound in `ProposalAcceptTests` do.
2. The helper `Preview` of `ProposalPreviewTests` gives the limit of its wait in its message from the same value.

## Scope (out)

- The value of the bound of a preview and of one check (ADR-0206 item 3): the owner can change it, and this task does not.
- The time of one check at its limit on a slow computer: a check at the bound takes about 12 s on the computer of the owner, so
  a host on a slower computer waits longer for a preview with a large pair.

## Acceptance criteria

- [x] The test of the state limit runs the fork with a bound of 1,000 tests, and an injection in the state of a pair makes it fail.
- [x] The message of the wait gives 60 s.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The test calls `DocumentFork.Run` with its bound, as `ProposalAcceptTests` does, and not the route of the queue of proposals.
The queue only copies the checks of the fork into the preview, and a seam of the bound in `Proposals` would be code for a test
only. This is a choice of the session that the owner can change.


## Outcome

Status: Done · commit (the merge of the branch p0212-limit-test) · v0.494

## Method

Mechanical: the call of `DocumentFork.Run` with a bound, as in `ProposalAcceptTests`; the limit of the wait from one value.
Judgement:  the test of the fork and not of the queue of proposals; the bound of 1,000 tests.
Weakest:    no test runs the public overload of `DocumentFork.Run` or the queue up to `PreviewWork.Most`, so a bound too large
            there has no test; a bound too small makes other preview tests fail.
Self-review: a review agent that did not write the change read the diff (Progress); the comment of the test is corrected, the
            open point of the bound is under "Weakest", and the gate gave the list of governed-by.

## Progress

- 2026-12-04: the test with the bound of 1,000 takes 1 to 2 s on the computer of the owner; with `PreviewWork.Most` it takes 6 s.
  The injection: the state limit of a refused pair mapped to the state refused (`PairState.Of` in `PreviewDifferences`) made
  `A_Pair_Above_The_Bound_Of_Work_Has_The_State_Limit` fail, with no compile error.
- 2026-12-04: a review agent that did not write the change read the diff. Its findings: the comment of the test named the bound
  of one check (ADR-0182 item 8) and not the bound of the preview (ADR-0188 item 8), corrected; no test now runs the public
  overload of `DocumentFork.Run` or the queue up to `PreviewWork.Most`, so a bound too large there has no test (recorded under
  "Weakest"); the branch p0210-motion-record also takes v0.494, and the planning session renumbers its entries if this task
  merges first; governed-by lacked ADR-0185, and the gate `TaskGovernanceGateTests` gave the list 0185, 0187 and 0188.
- 2026-12-04: run 47295339712 of `8c11bdb3` passed on each job. Closed at v0.494.
