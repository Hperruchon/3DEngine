---
id: 0804
title: Each load and each wire of a circuit gets a word that holds for each value inside its sides
status: Done
phase: S5.3
opened: 2026-12-25
depends-on: [0803]
governed-by: [0275, 0289, 0290, 0291, 0292, 0400]
writes:
  create:
    - tasks/TASK-0804-the-words-of-a-circuit.md
    - Design.Electric/CarefulVoltages.cs
    - Design.Electric/CircuitExtremes.cs
    - Design.Electric/CircuitLines.cs
    - Design.Electric/CircuitPaths.cs
    - Design.Electric/CircuitRange.cs
    - Design.Electric/MissingNumber.cs
    - Design.Electric/MotorRow.cs
    - Design.Tests/Electric/CircuitLinesTests.cs
    - Design.Tests/Electric/ElectricCase.cs
  modify:
    - Design.Electric/Circuit.cs
    - Design.Electric/CircuitChecks.cs
    - Design.Electric/CircuitGraph.cs
    - Design.Electric/CircuitIsland.cs
    - Design.Electric/CircuitSolver.cs
    - Design.Tests/Electric/CircuitSolverTests.cs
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

# TASK-0804 — Each load and each wire of a circuit gets a word that holds for each value inside its sides

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The row S5.3 of `docs/design/order.md`. The solver of S5.2 gives the voltages for exact numbers. A real battery, contact or motor has a low and a
high side, and motors can be blocked together or alone.

## Goal

`CircuitLines` gives the word of each load and of each conductor, with the numbers that prove it.

## Scope (in)

- The lowest and the highest voltage of a load over each choice inside the sides, and the largest current of a conductor.
- The words of section 4.6: all motors blocked, one motor blocked.
- The constants of a motor from its sheet, its spread of 10 %, and a motor that turns behind its driver.
- The limit of a number that is missing, and the limit of 30 V.

## Scope (out)

- The regulator with its efficiency, and the numbers from a data sheet: S5.6 makes the elements of the circuit.
- The motion, a motor between two rows of its sheet, and braking: S6.5.
- A fuse, heat, battery time, signals: S5.4.

## Acceptance criteria

- [x] The cases `ELE-06`, `07`, `09`, `11` to `16`, `45`, `47` and `49` pass, and no planted answer of these files passes.
- [x] No choice inside the sides goes past the lowest or the highest voltage, in 1,600 random machines with 150 choices each.
- [x] The time for 200 nets is measured on the PC.

## Progress

- 2026-12-25: a first form followed the signs of the sheet only. In 1 of 9,600 random machines with loads of constant power, a choice was 6 mV below its
  answer. The search now uses a proven limit for these loads.
- 2026-12-25: with no constant power, the answer equals the best of all choices: 14,052 loads, 10,195,884 circuits, at most 1.6E-14 V of difference. With
  constant power: 2,808,052 circuits, no choice past the answer. The program of this search is not in the repository.
- 2026-12-25: twenty-one planted faults of twenty-one make a test fail.
- 2026-12-25: the review of another agent found 2 critical, 2 high, 3 medium and 3 low findings. The rule of the signs stopped too early, and it took the
  current of each load as positive. A new method replaces it: the side of each number follows from the shape of the circuit, or each choice is tried.
- 2026-12-25: a program with each choice judged the words of small machines: 19,954,132 circuits, no false "good" and no false "refused". One word was
  wrong beside a load that is refused itself. A small form of this program is a test.
- 2026-12-25: forty-two planted faults of forty-two make a test fail.
- 2026-12-25: the second review judged 209 million circuits of its own and found 4 medium and 3 low findings. All are corrected. With two sources, a shared
  minus can lift above the plus of a small pack, and the order of the island is then false. A test of this case also showed that the order was
  decided too late.
- 2026-12-25: fifty-four planted faults: fifty-three make a test fail. For the last one, a pin on the wrong side, another rule gives the same answer.
- 2026-12-25: `main` at v0.663 is in the branch. Two lists had a conflict, and each one keeps the lines of the two sides.
- 2026-12-25: the task is done.

## Outcome
Status: Done · commits 53f6dbd6, a8423937 and 2a9fe8a6, and the commit that closes this task · v0.664

## Method
Mechanical: the lists of the known cases, of the readers and of the counts.
Judgement:  the side of each number follows from the shape of the circuit, and not from the sign of a change as the sheet said. "Refused" needs a proof:
the end of a battery is one, and an unknown contact is none.
Weakest:    a machine with two packs, a loop and more than ten open numbers gets "not verified". The careful limit covers one source only.
`CheckElectric` (S5.6) shows how often this comes.
Self-review: a fresh agent wrote its own solver and searched for false words. First review: 2 critical, 2 high, 3 medium and 3 low findings. The method was
replaced. Second review: 4 medium and 3 low findings. All are corrected. No review followed the last correction, because it had no high finding. The search
with each choice ran on the final code.
