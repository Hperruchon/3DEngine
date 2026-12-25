---
id: 0614
title: The gates of the repository and the slowest tests of the engine run on Linux only
status: Done
phase: P0.247
opened: 2026-12-20
depends-on: [0613]
governed-by: [0173, 0180, 0182, 0206, 0225, 0244, 0245, 0267, 0273, 0275]
writes:
  create:
    - tasks/TASK-0614-some-tests-run-on-linux-only.md
    - docs/adr/0275-some-tests-run-on-linux-only.md
    - Design.Tests/OneSystem.cs
    - Design.Tests/Governance/OneSystemListTests.cs
  modify:
    - tasks/TASK-0614-some-tests-run-on-linux-only.md
    - tasks/TASK-0613-the-cache-of-the-bus-in-adr-0006.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - .github/workflows/ci.yml
    - Design.Tests/Pipeline/TestStepTests.cs
    - Design.Tests/Diagnostics/DiagnosticsRegistryGateTests.cs
    - Design.Tests/Assembly/BookcaseScenarioTests.cs
    - Design.Tests/Commands/PrimitiveSizeTests.cs
    - Design.Tests/Drawing/SectionCutTests.cs
    - Design.Tests/Http/PoseSequenceTests.cs
    - Design.Tests/Queries/CheckInterferenceQueryTests.cs
    - Design.Tests/Queries/MeasureQueryTests.cs
    - Design.Tests/Scenarios/ScenarioHarnessTests.cs
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-0614 — The gates of the repository and the slowest tests of the engine run on Linux only

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner asked on 2026-12-19 why the pipeline takes so long. The session measured the runs and offered two changes, and the
owner took Q1 A on 2026-12-20: both. ADR-0275 records them.

## Goal

The jobs of Windows and macOS finish sooner, and a session waits less after a merge.

## Scope (in)

1. The filter of the step "Test" off Linux, the trait on eight members, and `OneSystem`.
2. `OneSystemListTests`, and the change of `TestStepTests` for the one use of the system.
3. The two counts of `Design.Tests` in the test floor.
4. ADR-0275, with the rule of the wait of a session (item 4).

## Scope (out)

- Faster slow tests: ADR-0275 names them as a later choice.

## Acceptance criteria

- [x] Off Linux the step runs no gate of the repository and no member of `OneSystem`; on Linux it runs each test.
- [x] With a trait removed, or with the filter removed from `ci.yml`, `OneSystemListTests` fails.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes, and the
      jobs of Windows and macOS are shorter than in run 50535868171.

## Outcome

Status: Done · v0.598

## Method

Mechanical: the trait on eight members, one filter, two counts.
Judgement:  the members are the tests above 30 seconds and the gates that read files; the determinism hash keeps the compare
            of each system.
Weakest:    the count off Linux, 1799, comes from a local run on Windows; the run of the pipeline confirms it on two systems.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: the filter, the trait, the list test, two injections (a trait removed, the filter removed: both tests of
  `OneSystemListTests` failed), ADR-0275, entry v0.598. Records the green run of TASK-0613. Closed at v0.598.
- 2026-12-20: run 50558492655 of the branch (`3733614e`) passed on each job at attempt 1: the job of Windows took 3.1
  minutes and the job of macOS 4.4, against 6.3 and 7.0 in run 50535868171. Entry v0.599 records it; the merge `70728a98`
  changed nothing of the tree, so the session did not wait for its run (ADR-0275 item 4), and the next entry records it.
