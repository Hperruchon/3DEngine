---
id: 0803
title: The app can calculate the voltages and the currents of a circuit
status: Done
phase: S5.2
opened: 2026-12-25
depends-on: [0802]
governed-by: [0275, 0289, 0290, 0291, 0292, 0400]
writes:
  create:
    - tasks/TASK-0803-the-solver-of-a-circuit.md
    - Design.Electric/Circuit.cs
    - Design.Electric/CircuitChecks.cs
    - Design.Electric/CircuitGraph.cs
    - Design.Electric/CircuitIsland.cs
    - Design.Electric/CircuitSolver.cs
    - Design.Electric/Wire.cs
    - Design.Tests/Electric/CircuitSolverTests.cs
  modify:
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/sheets/electronique.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
---

# TASK-0803 — The app can calculate the voltages and the currents of a circuit

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The row S5.2 of `docs/design/order.md`. The rows S5.3 and S5.4 put the motors, the fuse and the heat on this solver.

## Goal

`CircuitSolver.Solve` gives each voltage and each current of a circuit, or a state that says why no number exists.

## Scope (in)

- A circuit as numbers: conductors, sources, and loads with a resistance, a constant current or a constant power.
- A load with no way back, a load with no source, a voltage that falls.
- The comparison with a limit, two sources on one plus net, and the resistance of a wire at its temperature.

## Scope (out)

- A motor that turns, a regulator, the lowest and the highest voltage, a missing number: S5.3.
- A fuse, a short circuit, heat, battery time, signals: S5.4.
- The other checks of section 4.1 of the sheet, and each saved data: S5.6.

## Acceptance criteria

- [x] The cases `ELE-01` to `ELE-05`, `ELE-08`, `ELE-10` and `ELE-17` pass, and no planted answer of these files passes.
- [x] One wire counted, a wrong sign of a source, and the last value of the loop after a collapse each make a test fail.

## Progress

- 2026-12-25: the solver passes the eight cases, and six planted faults of six make a test fail.
- 2026-12-25: the review of another agent gave 1 high, 2 medium and 4 low findings. All are corrected. Fifteen planted faults of fifteen make a test fail.
- 2026-12-25: `main` at v0.658 is in the branch. Four lists had a conflict, and each one keeps the lines of the two sides.
- 2026-12-25: the second review read the correction only. Its two medium and two low findings are corrected. Nineteen planted faults of nineteen make a test
  fail.
- 2026-12-25: the task is done.

## Outcome
Status: Done · commits 78afca60 and 442ba652, and the commit that closes this task · v0.659

## Method
Mechanical: the lists of the known cases, of the readers and of the counts.
Judgement:  the elimination exchanges no rows, because its pivots then prove that the voltage is stable. The plan asked for a partial pivot. A loop that does
not settle is "not verified", because it proves nothing.
Weakest:    a circuit that keeps less than one millionth of its stiffness gets "collapse" also when a voltage exists. It is less than 1E-12 below
the largest power, so no real circuit is there.
Self-review: a fresh agent read each line, wrote its own solver in Node.js and compared 60,000 random circuits: no wrong "solved". It found 1 high, 2 medium
and 4 low findings, and its second review of the correction found 2 medium and 2 low ones. All are corrected.
