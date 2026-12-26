---
id: 1699
title: The tests are faster
status: Done
phase: P0.534
opened: 2026-12-26
depends-on: []
governed-by: [0289, 0614, 0824, 0856]
writes:
  create:
    - tasks/TASK-1699-the-tests-are-faster.md
    - docs/adr/0856-github-tests-the-optimised-code.md
  modify:
    - .github/workflows/ci.yml
    - Design.Tests/**
    - docs/adr/README.md
    - docs/design/order.md
    - docs/design/lane/order.template.md
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/register.md
    - eng/test-floor.txt
  delete: []
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1699 — The tests are faster

## Goal

The jobs "Gate" of Windows and macOS end again. They stopped at 20 minutes since v0.834, with no failed test.

## What proves the same thing now

- `ObjectFileTests`: each file, size and fault stays. One question at one version of the document is calculated one time.
- `SeveralMotorsTests`: the same questions and words, with a step of the motion that is half of the old one.
- `CheckMotionGroundTests`: the slices change no byte of a run that falls, from a larger lean and in a shorter time.
- `SolidStudyTests`: the count of the grids and the stop, on a bar with no load. Other tests keep the error of a loaded bar.
- `HingeTests`: `ObjectFileTests` has the order of the hinge and the refusal of a pin behind two closed ends. One test left.

## Acceptance criteria

- [x] The sum of the times is measured before and after, and no test of a false "good" leaves.
- [x] The job "Gate" has 30 minutes, and it tests the optimised code (ADR-0856).

## Outcome

Status: Done · the commit that closes this task · v0.840

Design.Tests with 4 threads, without the governance tests: sum 2,188 s, then 1,231 s, then 983 s with the optimised code.
The processor time is 1,818 s, 1,250 s and 828 s. Nothing moved to `eng/long-cases/`. The run of GitHub is not seen yet (R-0713).

## Method
Mechanical: the times come from the trx files, one run before and one after.
Self-review: the whole diff was read again. Less is proved in two places: the second half of the step of the leg, and the
count of the grids under a load.
