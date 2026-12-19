---
id: 0603
title: The install of the STEP reader has one more attempt after a fault of the npm registry
status: Done
phase: P0.236
opened: 2026-12-19
depends-on: [0602]
governed-by: [0173, 0273]
writes:
  create:
    - tasks/TASK-0603-the-step-reader-install-retries.md
  modify:
    - tasks/TASK-0603-the-step-reader-install-retries.md
    - tasks/TASK-0602-codebase-review-2026-12-19-b.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - .github/workflows/ci.yml
    - Engine.Tests/Pipeline/TestStepTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0603 — The install of the STEP reader has one more attempt after a fault of the npm registry

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T220 (low) of the codebase review of 2026-12-19 (b): the step "Read the STEP files with Open CASCADE" installs its package
from the npm registry in each job "Gate". The workflow of the re-run re-runs a lost runner and a known fault of the service of
artifacts only, so a fault of the registry gave a red run that a person had to re-run.

## Goal

One fault of the npm registry does not make a run red.

## Scope (in)

1. The install has one more attempt after 30 s, with a warning; a second fault stays red.
2. A test of the text of the step.

## Scope (out)

- A cache of the package (the other option of the review): a retry needs no new action and no key.

## Acceptance criteria

- [x] The test reads two installs at most, joined by `||`, before the reader, with no condition on the step.
- [x] With the old step the test fails.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.587

## Method

Mechanical: the test reads the workflow as text, as the other tests of `TestStepTests` do.
Judgement:  one retry, not a cache (Scope (out)).
Weakest:    no run tests the retry itself; the registry gave no fault in the range.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after the review of 2026-12-19 (b) for finding T220. The change, the test and ledger entry v0.587. Records
  the green run of TASK-0602. Closed at v0.587.
- 2026-12-19: run 50504179770 of the branch (`5e7bd143`) passed on each job at attempt 1. Entry v0.588 records it; the run of
  the merge on `main` follows in the next entry.
