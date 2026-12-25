---
id: 0809
title: One solver finds the pushes of all contacts, stops and motors at one instant
status: Done
phase: S7.1
opened: 2026-12-25
depends-on: [0808]
governed-by: [0275, 0289, 0290, 0291, 0292, 0402, 0801]
writes:
  create:
    - tasks/TASK-0809-the-pushes-of-the-ground.md
    - Design.Mechanics/Ground/ContactSolver.cs
    - Design.Mechanics/Ground/LinearSystem.cs
    - Design.Tests/Mechanics/Ground/ContactLaw.cs
    - Design.Tests/Mechanics/Ground/ContactSolverTests.cs
    - Design.Tests/Mechanics/Ground/RandomShocks.cs
    - Design.Tests/Mechanics/Ground/TouchingBodies.cs
  modify:
    - tasks/TASK-0809-the-pushes-of-the-ground.md
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0292-a-gate-finds-what-nobody-uses.md
    - docs/design/lane/done.json
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/long-cases/LongCases.csproj
    - eng/long-cases/Program.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0809 — One solver finds the pushes of all contacts, stops and motors at one instant

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S7.1 of `docs/design/order.md`, the first code of the ground. ADR-0402 and section 6.2 of `docs/design/sheets/sol-chocs-marche.md` give the method.

## Goal

`Design.Mechanics` finds the pushes that follow the law of a hard contact, or it says that it has none.

## Scope

In: contacts with friction, one-sided rows (a stop, a wire), bounded rows (dry friction, a motor), the scale, the loop, the Newton finish and the error. The gate of the unused code
does not count `eng/long-cases` as a user, because this program judges the code as a test does.

Out: the step in time (S7.2), the shapes (S7.3), the bounce of a shock and its two starts (S7.9).

## Acceptance criteria

- [x] The case GND-09 passes.
- [x] The case GND-19 passes: at most 10 of 30,000 shocks have no solution, and each one says so. The pipeline runs 500, and `eng/long-cases` runs all.
- [x] A second program reads the law again from the speeds.
- [x] Another agent reviewed the change.

## Progress

- 2026-12-25: opened, with the solver and its tests. The solver leaves the same four shocks with no solution as the program of the agent who wrote the cases.
- 2026-12-25: a measure on 300,000 shocks took one rule of the sheet out. The solver is shorter, and 18 shocks have no solution in place of 38.
- 2026-12-25: the review found 1 critical, 2 high, 1 medium and some low findings. With no friction the floor could pull, a part that rises straight up had no answer, and a
  limit that is not a number was accepted. All are corrected. A second weight of the loop solves each of the 24,001 machines with legs of the reviewer, and it
  leaves 7 of 300,000 shocks.
- 2026-12-25: the second look accepts the solver. The long case now fails when one of the 30,000 shocks has no solution, so it holds the second weight.

## Outcome
Status: Done · the commit that closes this task · v0.681

## Method
Mechanical: a second program reads the law from the speeds, and it shares no line with the solver. A fixed hash holds the bits on each system.
Judgement:  the two weights of the loop come from a measure on shocks, random machines and machines with six legs, and not from a proof.
Weakest:    a few machines have no answer, and nobody knows if a right answer exists for them. The solver says so each time.
Self-review: an agent that did not write the code read the solver and then its correction. It found a floor that pulls, which no test of the author saw.
