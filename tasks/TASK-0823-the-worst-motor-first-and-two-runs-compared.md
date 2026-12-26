---
id: 0823
title: The worst motor of a motion is first, with its instant, and two runs can be compared
status: Done
phase: S4.3
opened: 2026-12-26
depends-on: [1640]
governed-by: [0004, 0013, 0015, 0016, 0018, 0019, 0028, 0033, 0037, 0060, 0083, 0114, 0153, 0155, 0158, 0166, 0179, 0188, 0193, 0195, 0197, 0198, 0200, 0201, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0247, 0252, 0254, 0255, 0259, 0262, 0265, 0275, 0288, 0289, 0290, 0291, 0298, 0301, 0401, 0408, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0614, 0616, 0801, 0805, 0807, 0808, 0810, 0812, 0813, 0814, 0815]
writes:
  create:
    - tasks/TASK-0823-the-worst-motor-first-and-two-runs-compared.md
    - Design.Core/Persistence/ResultComparison.cs
    - Design.Tests/Mechanics/SeveralMotorsTests.cs
    - Design.Tests/Persistence/ResultComparisonTests.cs
    - docs/adr/0408-the-worst-motor-first-and-two-runs-compared.md
  modify:
    - tasks/TASK-0823-the-worst-motor-first-and-two-runs-compared.md
    - Design.Api.Http/Endpoints/RunsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Mechanics/Motors/MotorLoad.cs
    - Design.Tests/Http/RunsEndpointTests.cs
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - Design.Tests/Mechanics/MotorTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0605-the-results-beside-the-project-and-the-one-runner.md
    - docs/adr/0815-the-word-of-a-motion.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0823 — The worst motor of a motion is first, with its instant, and two runs can be compared

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S4.3 of `docs/design/order.md`. `CheckMotion` judges each motor, but its lines have the order of the joints, and no line says when a motor is at its limit. No program compares
two runs, so an agent that changes a motor must compare each number itself.

## Goal

A machine with several motors gives its worst motor first, with the instant. An agent compares the result of a run with the result of an earlier run.

## Scope (in)

- The instant of the worst moment of a motor, and the first instant at which the motion asks more than the motor has.
- The order of the lines of the motors in `CheckMotion`.
- The leg of the case MOT-25 through the commands of an agent.
- `GET /runs/{id}?against={other}`: the words and the numbers before and after.

## Scope (out)

- The card in the window: S3.9 and S4.4. A kept test (`MotionTrialRecord`): S6.1. A motor that moves another joint through a transmission: it stays "not verified".

## Acceptance criteria

- [x] The leg of the case MOT-25 is refused at 2.4 s, and the knee is its first line, with its instant.
- [x] Two motors with the same word have the more loaded one first, in each order of the joints.
- [x] The comparison gives each word and each number before and after, and it never says that a missing number is 0.

## Progress

- 2026-12-26: The row is open.
- 2026-12-26: The first run of the leg took 4.8 minutes and gave "not verified". A late motor now has its own runs. The code, the tests and ADR-0408 exist. The review is next.
- 2026-12-26: `main` at v0.763 was taken in, with no conflict. The review found one high, three medium and one low finding. All are corrected.
- 2026-12-26: Two gates asked for the code in the register and for two files in the decision. `main` at v0.766 is taken in, with a conflict in the page of the choices: the lines of the two rows stay. The second look goes on.
- 2026-12-26: The second look accepted ADR-0408. The quick check passes.

## Outcome

Status: Done · the commit that closes this task · v0.767

## Method

Self-review: another agent looked at the diff. It found no false "good", one high, three medium and one low finding: a less exact calculation refused a motor near its limit, the
last change of a lag had the name "possible error", a self check passed with a motor that was not real, a sheet with no rated effort gave a wrong first motor, and two texts promised
an instant that is not always there. All are corrected. Its cases are tests, except the texts. The second look read the correction,
tried 910 random machines, and accepted ADR-0408. It left one low finding, older than this row, which is in the ledger and in ADR-0408.
Eight faults were planted, and each one fails a test: the order of the motors (two), a late joint in the run of the others, an instant with no search, an absent number as 0, the small change as
the error, a rated effort of 1 N.m, and a run that throws in place of the own run of a motor. The first run of two of them was not caught, so two tests are new.
120 random motors were compared with the formula by hand: 48 good, 42 "depends", 30 refused, and no word disagrees.
