---
id: 0805
title: A fuse, a wire, a battery and a signal get a word that rests on their sheet
status: Done
phase: S5.4
opened: 2026-12-25
depends-on: [0804]
governed-by: [0275, 0289, 0290, 0291, 0292, 0400]
writes:
  create:
    - tasks/TASK-0805-protection-heat-battery-signals.md
    - Design.Electric/Battery.cs
    - Design.Electric/CurrentCycle.cs
    - Design.Electric/Fuse.cs
    - Design.Electric/Signals.cs
    - Design.Electric/WireHeat.cs
    - Design.Tests/Electric/ProtectionTests.cs
  modify:
    - Design.Electric/CircuitChecks.cs
    - Design.Electric/CircuitExtremes.cs
    - Design.Electric/CircuitLines.cs
    - Design.Electric/CircuitPaths.cs
    - Design.Electric/CircuitRange.cs
    - Design.Electric/MotorRow.cs
    - Design.Electric/Wire.cs
    - Design.Tests/Electric/CircuitLinesTests.cs
    - Design.Tests/Electric/ElectricCase.cs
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

# TASK-0805 — A fuse, a wire, a battery and a signal get a word that rests on their sheet

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The row S5.4 of `docs/design/order.md`. The solver and the words of S5.2 and S5.3 give the voltages and the currents. A wire can still burn, and
a signal can still be wrong.

## Goal

`Design.Electric` says if a fuse protects its wire, how hot a wire gets, how long a battery holds and if a signal is read.

## Scope (in)

- The six tests of a fuse, a source that needs one, and its distance from the source.
- The two currents of a short circuit, and the time that a wire supports it.
- The low and the high temperature of a wire in still air, alone or in a bundle.
- The time of a battery, and the two means of a current.
- The levels of a signal, the currents of the pins, the addresses of a bus.

## Scope (out)

- The heat of a closed box: S5.12.
- The saved data and the query that call these functions: S5.5 and S5.6.
- The picture of a connector in `ELE-18`: S5.16.
- The published law of the heat in `ELE-22` to `ELE-24`. It judges the range from outside, and the app does not hold it.

## Acceptance criteria

- [x] The cases `ELE-18` to `ELE-28`, `ELE-48`, `DAT-114`, `DAT-115` and `DAT-119` pass, and no planted answer of these files passes.
- [x] The checks of `ELE-24` stay inside the range, so the heat keeps its words.

## Progress

- 2026-12-25: the fifteen cases pass, and thirty-nine planted faults of thirty-nine make a test fail.
- 2026-12-25: a program compared the two currents of a short circuit with 26 million circuits, and none was outside. Its first runs found four gaps in
  this calculation: a fault between two plus wires, a constant power while its voltage falls, a card beside the wire, and a motor that sends
  its current back.
- 2026-12-25: the review of another agent found 4 high, 5 medium and 1 low finding. All are corrected. A supply has a current limit, a fault can be at each place
  of a cable, a long part of a cycle heats a thin wire as a constant current, and "refused" needs a proof for each current.
- 2026-12-25: with these parts, 18,965,097 circuits gave no current outside of the two limits. The program found four more gaps before that: a card at the
  end of the cable, a motor that lifts its neighbours, and two in its own questions. The word of a fuse had no false answer in 1,680,000
  random cases. Sixty-five planted faults of sixty-five make a test fail.
- 2026-12-25: a reader of the codebase review found four faults in this module: exchanged sides gave a false "good", a motor that turns the other way
  needed a negative voltage, a motor row could not be printed, and a source of -48 V was "good". They are corrected here.
- 2026-12-25: the second review found 2 high, 4 medium and 1 low finding in the correction. Peaks that follow each other add, and the low temperature uses the
  mean heat. The heat of a cycle follows the copper and its insulation as two masses.
- 2026-12-25: `main` at v0.672 is in the branch. The third review found 3 high, 2 medium and 2 low findings. All are corrected:
  - The rule for the peaks of a fuse forgot the heat at each short pause. The new rule never forgets it, and it needs no model of the fuse. 888,695
    good cycles of random fuses stayed below the heat that melts them.
  - The lowest current of a fuse at the source was too high with a cable or with a motor that turns. It left the code, because the wire that starts at
    the source has the same current.
  - A wire between two motors in series had "0 A at most". It has no known limit now. 9,268,019 more circuits gave no current outside of the limits.
  - Warm air counts for the peaks, and the worst insulation is looked at in nine places.
- 2026-12-25: `main` at v0.674 is in the branch. The reviewer found 1 high, 2 medium and 1 low finding in this correction. All are corrected: a table that starts
  above 110 % proves only the rating, a braking motor heats the fuse too, a damaged number is refused, and a circuit with a load anywhere else than between
  its two sides has the wide limit of all sources. 18,611,323 circuits and 856,484 good cycles gave no false answer.

## Outcome
Status: Done · the commit that closes this task · v0.676

## Method
Mechanical: the expected answers of S5.0, which nobody changed. Two programs judge the currents with each choice, and the fuse with random chains of heat.
Judgement:  the word "good" for the peaks of a fuse rests on a proof with one condition: a past current counts less than a present one.
Weakest:    the law of the heat is for still air from 0 to 70 °C. No test measured a real wire or a real fuse. A real fuse gets hotter with its own resistance, and the
table of the maker holds this only for a constant current.
Self-review: an agent that did not write the code read the row and each correction, five times. The last look accepts the result.
