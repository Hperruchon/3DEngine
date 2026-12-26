---
id: 0410
title: CheckMotion gives the voltage of each motor that has a wire, with the weakest and the strongest motor
status: Amended
topic: Calculation, electricity
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0815']
amended-by: ['0411']
enforced-by: Design.Tests/Mechanics/CheckMotionSupplyTests.cs
notes: Row S6.5, TASK-0826. MotorSupplyTests holds the cases ELE-41 to ELE-44, ELE-46 and ELE-50. Another agent reviews it, because it can say "good" (ADR-0824).
---

# ADR-0410 — CheckMotion gives the voltage of each motor that has a wire, with the weakest and the strongest motor

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckMotion` uses the voltage of the sheet of a motor (ADR-0815). `CheckElectric` gives the voltages for motors that are blocked (ADR-0813). A thin wire or an empty battery can make a
motor late in a motion that is good at the voltage of the sheet. No program said it.

## Decision

1. **The line.** Each motor whose electric part has a wire gets the line `supply of the motor`. It gives the voltage of the motor and the voltage that its motion needs at the worst instant, this
   instant, the highest current, and the two ends of the mean current. The key of a kept answer reads the wiring too.
2. **Good.** All motors of the circuit are weak: 10 % less torque and speed, and 10 % more blocked current than the worst side of the sheet. Each one has its highest effort and takes its whole current.
   The wires are hot. The battery is empty, then full. A supply has its lowest voltage. Each motor must have enough voltage at each instant.
   For its need, each choice of the least and the most torque, speed, friction and blocked current counts.
3. **Refused.** The strongest motor alone, with its lowest effort, cold wires and the highest voltage of a supply, does not have enough at one instant. A battery becomes empty, so the empty
   one is a proof. The line also gives the lowest voltage of the battery that works.
4. **Depends.** Each other failure, and each of these: a voltage outside the rows of the sheet, a source at its largest current, a voltage below the lowest one of the motor, a motor that sends current
   back to a source that does not take it, a supposed number, and a circuit with no order: a loop, or two sources that use a wire in two directions.
5. **Not verified.** A motor behind a regulator, a machine on the floor, a circuit with another motor whose effort nobody knows, a wire with no sheet or no length, a source with no
   largest current, a motor with no lowest voltage in its sheet, and a voltage that falls.
6. **The free current helps a motor that brakes.** It is the friction of the motor, so it is against the speed. The code of S5.3 had it against the torque. The expected answer ELE-41 has this rule,
   and two agents calculated it before the code. For a motor that drives, nothing changes.
7. **The instants** are those of the efforts of ADR-0815, with one on each side of each change of an order. A low margin gets a closer look.
8. **Speed.** The circuit is solved one time for each motor and each load of constant power. Each instant then uses these numbers.
9. **The order of the input.** The solver takes the wires and the loads in the order of their nets, so another order of the same nets gives the same bits. A project has one order: the one of its log.

With no wire, the words do not change, and `notCounted` says that the voltage of the sheet counts.

## Why two motors are enough

This holds for a circuit with an order (section 4.5 of the sheet), where each conductor has its current in one direction. More current then never raises a voltage.

A motor that drives passes at one voltage when its torque divided by its blocked torque, plus its speed divided by its free speed, is at most 1. The free current is not in this sum. The two limits
rise with the voltage, and a sheet that says something else is not used. So the worst motor is the weak one at the lowest voltage, and the voltage is lowest when each motor takes its most. A motor that brakes is different: its friction helps it, so the one with no friction can be the
worst. The need thus takes each choice. 400 random machines with motors between the two ends agree, and one half of them lower a load.

## Consequences

Good: an agent finds a wire that is too thin, with its instant, in the same answer as the efforts.

Bad: a real driver takes less current than this calculation, so "depends" comes a little too early. The heat of the wires is the one of blocked motors, which is more than the real one.

Next: S6.6 shows the line. ADR-0411 adds the fuse, the heat and the battery time with the motion.

## History

- 2026-12-26 · TASK-0826 · Written.
- 2026-12-26 · TASK-0828 · Item 2: when one motor of a circuit is late or a fuse can open, no other motor of the circuit is "good" (ADR-0411). Item 1: the least current of a motor uses each choice of its sheet.
