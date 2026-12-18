---
id: 0583
title: An agent script builds three modules of a bookcase by connectors, checks them, and proposes a wider module
status: Done
phase: R28
opened: 2026-12-18
depends-on: [0578, 0572]
governed-by: [0206, 0244, 0267]
writes:
  create:
    - tasks/TASK-0583-the-bookcase-scenario.md
    - docs/adr/0267-the-bookcase-scenario.md
    - Engine.Tests/Assembly/BookcaseModuleCase.cs
    - Engine.Tests/Assembly/BookcaseScenarioTests.cs
  modify:
    - tasks/TASK-0583-the-bookcase-scenario.md
    - tasks/TASK-0582-drag-a-face-to-change-its-value.md
    - docs/adr/0267-the-bookcase-scenario.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - eng/scenario-run/ScenarioRun.csproj
    - Engine.Tests/Scenarios/ScenarioFixtures.cs
    - Engine.Tests/Scenarios/ScenarioHarnessTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0583 — An agent script builds three modules of a bookcase by connectors, checks them, and proposes a wider module

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R28 comes after P20 (instances, TASK-0578 and TASK-0581) and K18 (the check of a screw, TASK-0572). ADR-0157 item 12 asks
for the end-to-end scenario of the bookcase with the criteria C1 to C11 of the design file of 2026-11-15, section 13. The loop of
the owner of 2026-12-18 lets the session take the recommended option of each choice.

## Goal

One test shows that the engine does the work of the bookcase from a brief to an accepted change, with commands and queries only.

## Scope (in)

1. The agent script `BookcaseModuleCase`: the module by connectors, the screw, the requirements, the patterns, and the proposal of
   a new width (ADR-0267 items 1 and 2).
2. The tests of the criteria C1 to C7, C9 and C11, and the scenario `bookcase-modules` of the harness for C2 (item 3).

## Scope (out)

- The window: C8 (parity of the numbers of the window) and C10 (the taps of a person).
- The physical load test of a shelf of the owner (C11 gives its record only).
- A language model as the agent.

## Acceptance criteria

- [x] C1, C5, C9 and C11: `BookcaseScenarioTests.The_Agent_Builds_Three_Modules_From_The_Brief_With_Commands_Only`.
- [x] C4: `A_Seeded_Shelf_One_Millimetre_Too_Long_Is_Found`.
- [x] C3, C6 and one Undo: `The_Proposal_Of_A_Wider_Module_Previews_Its_Result_And_Keeps_Each_Reference`.
- [x] C7: `A_Stale_Proposal_Asks_Again_Only_When_Its_Result_Differs`.
- [x] C2: `ScenarioHarnessTests.The_Bookcase_Modules_Meet_Each_Criterion` and `eng/scenario-run -- bookcase-modules`.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.567

## Method

Mechanical: the builder in the form of `BookcaseCase`, and the scenario in the form of the lamp.
Judgement:  a module of four panels in place of the 19 panels of the case of the owner, and screws on the first module only
            (ADR-0267).
Weakest:    the agent is a script, not a language model.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after R29. The agent script, five tests, five injections, ADR-0267 and ledger entry v0.567. Records the
  green run of TASK-0582. Closed at v0.567.
- 2026-12-18: run 50393283612 of the branch (`a82fd3dc`) passed on each job at attempt 2. Entry v0.568 records it.
