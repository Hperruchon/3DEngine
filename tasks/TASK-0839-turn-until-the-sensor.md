---
id: 0839
title: A pivot turns until its sensor touches, then it stops, and the motion gets its word
status: Done
phase: S6.11
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0290, 0614, 0808, 0815, 0824, 0855, 0415]
writes:
  create:
    - tasks/TASK-0839-turn-until-the-sensor.md
    - docs/adr/0415-a-turn-is-a-place-in-time.md
  modify:
    - docs/adr/**
    - docs/design/lane/packages-s.js
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/CURRENT-STATE.md
    - docs/limits.md
    - docs/register.md
    - docs/fr/**
    - Design.Mechanics/Motors/JointOrder.cs
    - Design.Core/Mechanics/MotionOrders.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Core/Queries/CheckStrengthQueryHandler.cs
    - Client.App/MotionCourse.cs
    - Client.App/MotionCard.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - Client.App.Tests/OrderWordsTests.cs
    - Client.App.Tests/MotionCardTests.cs
    - Design.Tests/Mechanics/MotionSensorTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0839 — A pivot turns until its sensor touches, then it stops, and the motion gets its word

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The machines stop 2 (S6.8) promises « Arrête quand le capteur touche ». The project keeps these orders already, but `CheckMotion` answered "not done yet".
The stop needs a frozen commit that has the function, so this row is cut from S6.8.

## Goal

A person writes « tourne à 90 °/s en 0,2 s », « attends Butée, au plus 2 s » and « arrête en 0,2 s », and the card gives the word of this motion.

## Scope (out)

- A slider that stops at its sensor: the form of the saved orders has no such order.
- A released motor, and a turn with no stop.
- The page, the probe and the second set of faults of S6.8.

## Acceptance criteria

- [x] An arm that turns, waits for its sensor and stops in time is good, and its place is the one calculated by hand.
- [x] No touch in time, a stop past the limit of the joint, and a motor that is too weak are refused.
- [x] A turn with no stop or with no time is not verified, and the card says what to add.
- [x] The window plays a turn that waits for a sensor.

## Progress

- 2026-12-27 · S6.8 was opened, then cut: the function comes first. `JointOrder.Times` left, because nobody used it.
- 2026-12-27 · Two planted errors, each found by the case table: with no check of the limits, a turn past the stop was "good"; with a wrong place at the end of the turn, the places by hand did not agree.
- 2026-12-27 · A motor of 60 deg/s for a turn at 90 deg/s is refused too. The calculation takes 16 s, so this case is not in the tests. A strong motor that is a little too slow takes 34 s with a
  normal move also, and gets no "good" (`docs/limits.md` has this time).
- 2026-12-27 · `main` taken in at v0.893. Conflicts in the list of the decisions, the choices of the owner page and the test counts: both sides stay.

## Outcome

Status: Done · the commit that closes this task · v0.894

## Method

- Judgement: a turn is a place in time (ADR-0415), and the row is cut from S6.8, because the stop needs a frozen commit that has the function.
- Weakest: the window before the calculation. It does not know when a sensor touches, so after such a turn it refuses no move until a "go to". The calculation judges the list.
- Self-review: a fresh agent read the changed calculation and the course of the window, and it judged without the tests. It found no false "good". It found two medium findings and one low to medium
  finding in the window: a move after the turn, a sensor in another line of a group, and a joint that changes its speed. It found two low findings in `TurnTo`: the rest inside a change of
  direction was a planned end, and a speed that is almost zero gave an exception. The five are corrected, and each input is a case of a test. It did not read `MotionGround.cs` whole.
