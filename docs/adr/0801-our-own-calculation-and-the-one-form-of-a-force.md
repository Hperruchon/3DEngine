---
id: 0801
title: Our own calculation has one module, and each force has one form
status: Accepted
topic: Calculation, simulation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Mechanics/**
enforced-by: Design.Tests/Governance/DependencyDirectionGateTests.cs
notes: Phase S1.1, TASK-1612. DeterminismCallGateTests holds the operations of item 1. ForceSourceTests shows item 7.
---

# ADR-0801 — Our own calculation has one module, and each force has one form

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0288 says that we write the simulation ourselves. Its item 9 leaves open the module, its references and its formats. The rows S1 to S8 of
`docs/design/order.md` add the bars, the motion, the ground and the strength of a whole part. Each one makes or reads forces. The air comes
later, and it must enter with no rewrite (`docs/limits.md`).

The plan had three texts for the form of a force. Each one described the push on one body alone. A spring between two moving parts, a motor on
a leg and a contact between two parts need more: the second part gets the opposite push. The step also needs the stiffness of a spring
(`docs/design/sheets/pieces-reliees.md`, section 3.7), and no text gave it a place.

## Decision

1. **The module.** `Design.Mechanics` holds our own calculation: motion, ground, bars, whole parts and later the air. It gets numbers and gives
   numbers. It uses `+`, `-`, `*`, `/`, the square root and comparisons only.
2. **Its references.** It references `Design.Values` only, and no package. `Design.Core` references it (ADR-0295 item 2). The caller in
   `Design.Core` turns the units of the drawing into the units of item 9.
3. **One form.** `ForceRecord` is the only form of a force on a body, for each cause. The table gives each cause.

   | Cause | Who calculates it | Body, and the body that pushes |
   |---|---|---|
   | Weight | the step, one time, as the acceleration of the base | the part, no other body |
   | Load, push | a source | the part, no other body |
   | Spring or damper between two points | a source | the first part, the second part |
   | Spring of a joint, motor, dry friction, stop | the step | the child of the joint, its parent |
   | Reaction of a joint: what holds the two parts together | the step | the child of the joint, its parent |
   | Contact with the floor or with a part | the calculation of the ground | the part, no other body or the second part |
   | Air, water, wind | a source that reads the medium | the part, no other body |

   The step writes its own efforts in the same form, for the results. The reaction of a joint does not hold the motor, the spring, the friction
   or the stop of this joint: each one has its own record. So the sum of the records of a part counts each effort one time. A source never
   gives the weight, for the same reason.
4. **The fields.** The body, the body that pushes, the point in the frame of the body, the force and the moment in the world, the stiffness, two
   dampings, the source and the status. The body that pushes gets the opposite force and the opposite moment at the same place. So no force between
   two parts can lose its opposite. The force of a spring is along its line, so the motion is right with one point. The strength of the second
   part (S8.8) reads the other end of the spring from the spring that `Source` names. The status is a state
   of ADR-0295 item 3. A source that has no value for this instant writes the status "unknown". It never extends its table, and the answer is
   then "not verified".
5. **The source.** `IForceSource` gives a force that follows from the time, the places and the speeds. To evaluate a source changes nothing, so
   the step can do it many times. A source can have a memory, and the step keeps it. A source holds the numbers of one run. The low and the high
   side of a number are two runs. The interface does not fix the method of the step.
6. **The bodies.** `BodyMotion` gives the place, the turn, the speed and the turn speed of each body in the world, also of the held body. The
   caller chooses the frame of a body. A propeller or a wheel on a motor is a body, so its turn speed is in this list.
7. **The place of the air.** `IMedium` gives the density, the viscosity and the velocity of the medium at a point. With no medium,
   the step gives a medium whose numbers are 0. Before the drones, the only number of the air is the high estimate of S3.11. The calculation of the
   air waits for the start of the drones (`docs/limits.md`). It then enters as a source, with no change of the step.
8. **The stiffness and the damping.** They say how the force changes with the place and with the speed, relative to the body that pushes. They
   are symmetric, and they are never negative in a direction. A part of a force that pushes away stays in the force alone. They keep the step
   stable. The force is complete without them, so the step does not add a spring or a damper a second time (`pieces-reliees`, section 3.7).
9. **The units.** This form uses m, kg, s, N, N.m and rad. The laws of the bars and of the whole part take mm, N and MPa from the caller
   (`docs/design/registry.md`, section 10.3).

## Alternatives considered

- **One record for each of the two bodies.** A source can then forget one record. The step cannot know that the two records depend on each
  other, and a stiff spring between two moving parts loses its stability.
- **A parameter "low, typical, high" for each evaluation.** One source can have several uncertain numbers, and the plan moves each one alone
  (`pieces-reliees`, section 3.13). One parameter cannot say which number moves.
- **A motor, a friction or a contact as a source.** Their effort depends on the other efforts of the same step. A source does not know them, and
  friction calculated from the last pass gives a false result (`pieces-reliees`, section 3.9).
- **The spring of a joint as a source.** A turn of 370 degrees and a turn of 10 degrees give the same place. Only the number of the joint knows
  the full turns.

## Consequences

**Good:** a new kind of force changes no step, no result and no window. The opposite push is always there.

**Bad:** a record has ten fields, and most forces leave three of them empty. No program uses the module on the day of this record. The list of ADR-0292
names S3.6: its query `CheckMotion` is the first program that calls the step. The shock has no place here: it has no force at an instant, so the ground keeps its impulse.

**Next:** S2.4 writes the step and moves a body with the wind of `ForceSourceTests`. It also shows that a source with a memory gives the same
bits after a restore. S7.0 decides the method of the ground.

## History

- 2026-12-25 · TASK-1612 · Accepted during the run (ADR-0289), after the review of another agent.
