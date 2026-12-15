---
id: 0557
title: One harness takes the builder of a scenario and its criteria as data
status: Done
phase: P28
opened: 2026-12-15
depends-on: [0556]
governed-by: [0206, 0216, 0244]
writes:
  create:
    - tasks/TASK-0557-one-harness-takes-the-builder-of-a-scenario-and-its-criteria.md
    - docs/adr/0244-one-harness-takes-the-builder-of-a-scenario-and-its-criteria.md
    - Engine.Tests/Scenarios/ScenarioHarness.cs
    - Engine.Tests/Scenarios/ScenarioFixtures.cs
    - Engine.Tests/Scenarios/ScenarioReport.cs
    - Engine.Tests/Scenarios/ScenarioHarnessTests.cs
    - Engine.Tests/Assembly/SixpackCase.cs
    - eng/scenario-run/Program.cs
    - eng/scenario-run/ScenarioRun.csproj
  modify:
    - tasks/TASK-0557-one-harness-takes-the-builder-of-a-scenario-and-its-criteria.md
    - docs/adr/0244-one-harness-takes-the-builder-of-a-scenario-and-its-criteria.md
    - docs/adr/README.md
    - docs/adr/0206-the-pair-check-of-bodies-with-holes.md
    - docs/adr/0216-the-sixpack-from-start-to-end.md
    - Engine.Tests/Scenarios/ScenarioHarness.cs
    - Engine.Tests/Scenarios/ScenarioFixtures.cs
    - Engine.Tests/Scenarios/ScenarioReport.cs
    - Engine.Tests/Scenarios/ScenarioHarnessTests.cs
    - Engine.Tests/Assembly/SixpackCase.cs
    - Engine.Tests/Assembly/BookcaseCaseTests.cs
    - Engine.Tests/Assembly/LampSupportCaseTests.cs
    - Engine.Tests/Assembly/SixpackScenarioTests.cs
    - Engine.Tests/Assembly/RobotPartsProbeTests.cs
    - Engine.Tests/Governance/DependencyDirectionGateTests.cs
    - Engine.Tests/Hosting/DispatchSurfaceGateTests.cs
    - Engine.Tests/EventSinkContractTests.cs
    - eng/scenario-run/Program.cs
    - eng/scenario-run/ScenarioRun.csproj
    - 3DEngine.sln
    - docs/INDEX.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Api.Http/**
    - 3DEngine.App/**
---

# TASK-0557 — One harness takes the builder of a scenario and its criteria as data

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The review of the roadmap of 2026-12-06 (G12 item 5 A, ADR-0213 item 14) asks for one harness for the scenarios, so the shelf,
the lamp and the SIXpack are fixtures. Row P28 comes before R45. On 2026-12-15 the owner said "start" and answered four
questions (ADR-0244, "Context").

## Goal

A scenario is a builder and a list of criteria as data, and one harness checks each criterion for the tests and for a program
of the owner.

## Scope (in)

1. The harness, the kinds of criteria and the outcomes (ADR-0244 items 1 and 2).
2. The program `eng/scenario-run` and its report (item 3).
3. The fixtures of the bookcase, the lamp and the SIXpack; the tables move out of their test classes (item 4).

## Scope (out)

- A scenario of R45 or of the Spiderbot. Each later row adds its own fixture.
- A change of a builder, a table or a special test.
- A run of the SIXpack fixture in continuous integration: the robot files are not in the repository.

## Acceptance criteria

- [x] The bookcase and the lamp meet each criterion of their tables, the save and the open included.
- [x] Each kind of criterion passes on true data and fails on wrong data with a detail; an overlap is a fault unless it is
      intended; a builder that fails gives one failed outcome.
- [x] The report gives one line for each criterion and the exit codes 0, 1 and 2; the program compiles the harness of the tests.
- [x] The program is a headless client for the dependency gate, the dispatch surface and the sink of events.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49530690402).

## Decisions

The owner took the four answers of ADR-0244, "Context", on 2026-12-15. The session chose: the names of the kinds of criteria;
the order "save and open last"; the exit code 2 for a wrong use; the name "sixpack" and the names U0 to U5, Leg0 to Leg5,
HipServo0 to HipServo5 and KneeServo0 to KneeServo5 of the bodies of the SIXpack. The owner can change these choices.

## Method

Mechanical: the move of the tables and of the builder of the SIXpack; the lists of the gates; the solution entry.
Judgement:  the harness gives outcomes and does not assert, so the program and the tests use one harness; a criterion of the
            SIXpack checks the Document as built with `CheckPoses` and one empty pose.
Weakest:    the SIXpack fixture did not run: the robot files of the owner are not on this computer, and continuous integration
            skips it.
Self-review: the diff of the harness, the fixtures, the report, the program, the moves and the gates. Two injections were
            not caught at first (a tolerance on the minimum only, a count of joints that takes more); the task added a wrong
            maximum bound and a Document with one joint. The fork test kept its call through `SixpackScenarioTests.Build`, so
            this task does not change `AgentForkTests.cs`, the file of the open finding T211.

## Progress

- 2026-12-15: opened. The owner said "start" and answered four questions.
- 2026-12-15: run 49530690402 of `5d3b3bcf` passed each of its 7 jobs in attempt 1. Done at v0.541.
