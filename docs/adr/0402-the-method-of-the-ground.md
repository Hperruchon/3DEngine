---
id: 0402
title: The ground is a hard contact, and it says when it has no answer
status: Accepted
topic: Calculation, motion
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Mechanics/Ground/**
  - Design.Tests/Mechanics/Cases/Ground/**
  - Design.Tests/Mechanics/GroundCaseTests.cs
  - Design.Tests/Governance/DependencyDirectionGateTests.cs
  - eng/long-cases/**
enforced-by: Design.Tests/Mechanics/GroundCaseTests.cs
notes: Phase S7.0, TASK-0808. The rows S7.1 to S7.10 write the code, and the cases hold it.
---

# ADR-0402 — The ground is a hard contact, and it says when it has no answer

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The app must say if a machine stands, slips, tips or falls (`docs/design/sheets/sol-chocs-marche.md`). ADR-0801 leaves the method of the ground to this
record. The usual simulators make the floor a little soft. Their programs are fast and never fail. But a held block then creeps: 5.9 mm in 10 s in our
trial. A soft floor also needs a stiffness that nobody can measure.

A contact with friction can have more than one right answer, and some have none. So a method also needs a rule for the case with no answer.

## Decision

1. **The law.** A contact pushes and never pulls. Two bodies do not go into each other. The friction is at most the coefficient times the push, in each
   direction the same (a round cone). A contact that slips has its friction against the slip. A pair of surfaces can have two coefficients. A contact
   that holds uses the one of the start of the slip. A contact that slips or lands uses the smaller one as its low side.
2. **The level of speed.** The step finds the pushes of all contacts, joint stops, wires and motors in one system. A shock is one push with no
   duration, so it has no force at an instant (ADR-0801). A shock never adds energy: the return has the guard of the sheet, section 6.5.
3. **The solver.** The loop and the Newton finish of the sheet, section 6.2. The error is a speed. The solver aims for 1e-9 m/s and accepts 1e-7 m/s,
   which is 0.001 mm in 10 s.
4. **No answer is an answer.** Above this error the step is halved, three times at most. Then the run stops with `W-MOTION-NOT-SOLVED`, and the word is
   "not verified". It never goes on in silence. The limits on events, tests and steps do the same.
5. **The shapes.** A ball, a cylinder and a rim keep their true round form. A part keeps its real faces, edges and corners. No part is cut into convex
   pieces, because the joint between two pieces stops a corner that slides.
6. **Several right answers.** The solver starts from the pushes of the last step, so the same project gives the same answer. A shock can still have more
   than one right answer. It is then solved from two starts. When the two speeds differ, the run goes on with each one, as for the order of the shocks
   (section 6.5), and two different words give "depends".
7. **The word "good".** All conditions of section 6.9 of the sheet are true. An unknown friction runs at seven values, and at more values where the word
   changes. A friction that nobody typed or measured never gives "good" alone.
8. **The cases come first.** Another agent wrote them, and the code cannot change them. MuJoCo is a judge from outside for some of them (S7.11). The
   formula decides when the two differ.
9. **The long cases.** `eng/long-cases` runs the cases that take more than 5 s, on the PC, before the merge of their row and at each stop. The pipeline
   runs a part of each one. The ledger gives the numbers, the time and the commit.

## Alternatives considered

- **A soft contact, as MuJoCo.** It always gives a number. But a held block creeps, and its stiffness has no source.
- **A pyramid in place of the round cone.** It gives a simpler system. But the direction of the slip is wrong: 0.193 to 0.223 m/s for 0.277 m/s in case 11.
- **Contact by contact, many times.** It is simple. But a heavy part on a light one needs thousands of passes, and the pushes are then still wrong.
- **MuJoCo in the app.** It is an external component, and the charter keeps external programs as judges only.

## Consequences

**Good:** a held part does not move. Each answer has an error that a test can read.

**Bad:**
- The method is slower than a soft contact, and nobody measured it on a phone. S7.16 does it.
- Six of 30,000 hard random shocks had no answer in the trial. The app says "not verified" for them.
- A floor that is really soft, as a carpet, is not in this method.
- In a trial, 123 of 7,980 random shocks changed their speed by more than 1 % with another start of the solver. So a shock costs two solves.

**Next:** S7.1 writes the solver. Its two cases are K9 and K19.

## History

- 2026-12-25 · TASK-0808 · Written.
