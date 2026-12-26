---
id: 1672
title: An outside judge for the motion on the floor
status: Done
phase: S7.11
opened: 2026-12-26
depends-on: [1624, 1652]
governed-by: [0289, 0402, 0600, 0605, 0815, 0824]
writes:
  create:
    - Design.Tests/Mechanics/OutsideGroundCase.cs
    - Design.Tests/Mechanics/OutsideGroundTests.cs
    - eng/judges/cases/ground/**
    - tasks/TASK-1672-an-outside-judge-on-the-floor.md
  modify:
    - docs/**
    - eng/mujoco-judge/**
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Mechanics/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

# TASK-1672 — An outside judge for the motion on the floor

## Goal

MuJoCo judges our motion on the floor (section 8 of the sheet). Its numbers are in the repository, and MuJoCo does not run in a test.

## Scope

One free body on one flat floor: falls, bounces, slides, rolls and tilts of balls, boxes, a disc, a cylinder and a table on three feet.
Left out: the stops, the springs, the losses and the ranges (S7.20 and S7.14 change them now), and the motors and the walk.
The push of the floor is compared through the speeds. A motion for which our run gives no number is not compared.

## Acceptance

1. Each motion agrees with MuJoCo within 5 % of the largest move and of the largest speed. The test refuses numbers of an older case.
2. The judge is sure: with half of the step and of the softness, its numbers move by a third of this margin or less.
3. Where the two differ, the closed formula decides, and the register has the question.

## Progress

- 2026-12-26: the program has the mode `ground`, and 16 motions agree. The largest difference is 0.56 of the margin (the table, 2.8 %). No code of the engine changed.
- 2026-12-26: two findings went to the register: MuJoCo misses the closed formula in a bounce with much friction (R-0706), and one box on a corner gets no number (R-0707).

## Outcome

Status: Done · the commit that closes this task · v0.798

## Method

Mechanical: 16 motions against MuJoCo, and the closed formula of a ball that slides in its bounce, at three frictions.
Judgement: the softness of the judge, and the choice to leave out a bounce with a friction above 0.1.
Weakest: a box that lands flat is compared with no friction only. With friction our run says "it depends".
Self-review: the first judge had one softness for the push and the friction, and its doubt did not show its error; the closed formula showed it.
