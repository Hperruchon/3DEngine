---
id: 0412
title: The sheet of a stepper has its curve, and a stepper follows its order or loses its place
status: Accepted
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0812', '0815']
amended-by: []
enforced-by: Design.Tests/Mechanics/CheckMotionTests.cs
notes: Row S6.9, TASK-0829. Another agent reviews it, because it can say "good" (ADR-0824). ComponentSheetTests holds item 1, and MotorWordTests holds the case MOT-38.
---

# ADR-0412 — The sheet of a stepper has its curve, and a stepper follows its order or loses its place

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A stepper turns by steps. It follows its order exactly below its curve of torque and speed. Above this curve it loses steps, and no part of the machine knows it. ADR-0812 permitted a table for a fuse
only, so the word of a stepper was always "not verified".

## Decision

1. **The table.** The sheet of a stepper has the table `curve`, one time for each voltage. `condition` is the voltage, such as "24 V", and "24.0 V" is the same one. The columns are `speed` and `torque`, at the output of the motor.
   The first speed is 0, the speeds rise and the torques never rise. When the maker shows a torque that rises, the sheet has the lowest torque up to that speed. The last torque can be above 0.
2. **No late stepper.** A stepper follows its order or loses its place. The curve is its limit when it pushes and also when it brakes. Above the last speed of the curve, nobody knows the torque, so the
   word is "not verified".
3. **The margin.** Above the curve, the word is "refused". A maker gives one line with no tolerance, so the low side is 10 % below the curve. Between the two, the word is "depends".
4. **One step counts.** The load can hold a stepper back by up to one step with no loss of its place. The play of the joint thus has one full step more. With no `step` in the sheet, the word is "depends".
   The step is at the output. With gears, the step of the bare motor is longer, so it only makes the word stricter.
5. **The current.** The driver gives the same current for each effort. So a sheet with no rated torque takes its curve as the effort with no end. `notCounted` names the resonance and the setting of the
   driver, also at rest. A protection that cuts at a current gives "not verified".
6. **No gears.** With `gearRatio` 1, the sheet of a stepper needs no `gearLimit`. No other motor changes.
7. **One voltage, one motor.** When the sheet of any motor has the calculated voltage two times, with two texts, its word is "not verified". Before, the first line gave the word, and a false "good" was possible.
8. **What stays "not verified".** A stepper on a floor, in `CheckStance` and in its circuit. Each one says its reason. Nobody calculates what a driver takes for its stepper, so nothing in the circuit
   of this driver is "good", also in `CheckElectric` and also when the project has no motor record for the stepper (ADR-0813 item 9).

## Alternatives considered

- **The curve as values with a speed in their condition.** Refused: a condition is one voltage, and a line of several points is a table.
- **The torque at rest and one maximum speed.** Refused: the torque falls much before this speed, so a false "good" is possible.

## Consequences

Good: a person knows before the purchase if a stepper keeps its place.

Bad: the resonance can make a real stepper lose steps below its curve. The answer says that it does not count it.

An old project opens with the same design. Its stepper stays "not verified" until its sheet has a curve.

## History

- 2026-12-26 · TASK-0829 · Written.
