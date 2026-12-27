---
id: 0415
title: A turn at a speed is a place in time, so a pivot can turn until its sensor touches and get a word
status: Accepted
topic: Calculation
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0815']
amended-by: []
enforced-by: Design.Tests/Mechanics/MotionSensorTests.cs
notes: Row S6.11, TASK-0839. No new form of the saved file. Another agent reviews it (ADR-0289).
---

# ADR-0415 — A turn at a speed is a place in time, so a pivot can turn until its sensor touches and get a word

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A project can keep the orders "turn at a speed", "wait for the sensor" and "stop" since ADR-0808 and ADR-0855. The
calculation refused the first one with "not done yet". So « Arrête quand le capteur touche » had no word.

## Decision

1. A turn is a wanted place in time. The speed changes evenly during the time of the order, it stays during the waits, and
   it changes evenly to zero during the time of "stop". The motor follows this place, as it follows the place of a move.
2. The touch of the sensor gives the instant of the stop, by the rules of ADR-0855.
3. A turn and its stop each need their time. With no time, the word is "not verified".
4. A turn past a limit of the joint is "refused", also when the joint comes back before the end.
5. When the sensor does not touch, the list stops at the maximum of the wait and the word is "refused". If the joint
   passes its limit before that, there is no motion to calculate, and the reason stays the sensor.
6. A turn with no stop, a move that starts before the stop, and a released motor stay "not verified".
7. The window plays a turn that waits for a sensor with the longest wait, and it shows no place past the limit. Only the
   calculation refuses such a turn, and each move after it until a "go to", because the sensor can touch earlier.

## Alternatives considered

- A motor that keeps a speed, with no wanted place. Rejected: nobody knows its lag or where the joint is, so the contacts
  and the place after the stop have no word.
- One new order "go to a place and stop when the sensor touches". Rejected for now: it changes the form of the saved
  orders. A slider needs it, because "turn at a speed" is only for a pivot.

## Consequences

- The numbers of the method of `CheckMotion` and of `CheckStrength` go up by one. Each kept result is out of date one time.
- « Arrête quand le capteur touche » exists for a pivot only.

## History

- 2026-12-27 · TASK-0839 · Written.
