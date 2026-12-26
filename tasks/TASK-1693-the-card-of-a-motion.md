---
id: 1693
title: The window plays a motion and shows the word of its calculation on a card
status: Done
phase: S3.9
opened: 2026-12-26
depends-on: [1687]
governed-by: [0815, 0824, 0007]
writes:
  create:
    - tasks/TASK-1693-the-card-of-a-motion.md
    - Client.App/**
    - Client.App.Tests/**
  modify:
    - Client.App/**
    - Client.App.Tests/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Core/**
    - Design.Contracts/**
---

## Goal
In « Animer », a person plays a motion and reads on a card if the motors follow the orders.

## Scope (in)
- « Jouer » asks `CheckMotion`. The card of the window shows its word, one line for each motor, and what is not counted.
- The states: it calculates, with « Arrêter »; the answer; an old answer after a change of the project.
## Scope (out)
- The curve and the calculated motion beside the asked one: the calculation keeps no point of them.
- The proposals of S3.10.

## Acceptance criteria
- [x] Pictures on four sizes: 1440 x 900, 384 x 823, 823 x 384 and 360 x 640.
- [x] The card never hides the part or the play key.
- [x] Permitted by the row: a card with no curve.
## Progress
- 2026-12-26: the card, its texts in two languages, its tests and the pictures are there. Then: the scroll bar of an earlier frame cut a short answer; corrected.
## Outcome
Status: Done · the commit that closes this task · v0.834
## Method
Self-review: a reason that the window does not know gives "pas vérifié" in the card, and an old answer never shows its old word.
Weakest: no real phone ran it, and no long calculation of a real machine ran in the window.
