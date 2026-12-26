---
id: 1697
title: The card of a motion names the air, and the air can take away the word "good"
status: Done
phase: S3.11
opened: 2026-12-26
depends-on: [1693]
governed-by: [0801, 0815, 0824, 0853]
writes:
  create:
    - Design.Mechanics/Air/**
    - Design.Tests/Mechanics/AirTests.cs
    - docs/adr/0853-the-air-of-a-motion-has-a-high-estimate.md
    - tasks/TASK-1697-the-air-in-the-answer-of-a-motion.md
  modify:
    - eng/test-floor.txt
    - Client.App/MotionCard.cs
    - Client.App/Texts/**
    - Design.Core/Mechanics/**
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Mechanics/Motion/LinkedParts.cs
    - Design.Mechanics/Motors/FollowedOrder.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionSupplyTests.cs
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - docs/**
    - eng/**
  forbid:
    - Design.Contracts/**
---

## Goal

The card of a motion names the air as not counted, with a high estimate of its force. If that force can change the answer,
the word is "it depends".

## Scope (in)

The high estimate of the force, its effort on the joints, the comparison in `CheckMotion`, and the item of the card.

## Scope (out)

A real calculation of the air, a wing, a propeller, and the push on a whole machine on a floor.

## Acceptance criteria

- [x] The numbers of AIR-01 and AIR-13 come from the case files and agree.
- [x] A second way (finite differences on 60 random trees) shows that the four pushes are high enough.
- [x] A motor whose "good" the air can change gets "it depends". A stronger motor keeps "good".

## Progress

- 2026-12-26: the code, the tests and the documents are complete. The review starts.
- 2026-12-26: the review gave three findings, and each one is corrected. A shared supply could stay "good", because no push
  is the worst one for two motors: 1.05 A was "good" and is "it depends". The card said "does not change the answer" when a
  line was not good. A part with no shape had a false reason. No input is known that reaches the last two.
- 2026-12-26: the second look accepts this correction and the ADR. The main session asked that the speed and the
  acceleration of the runs decide too. A run that is faster than its order now takes away the word "good".

- 2026-12-26: the words of a machine on a floor stay, and R-0712 holds this limit.
- 2026-12-26: the reviewer accepts the last correction and decision 7. One low finding: the guard for a run faster than
  its order changes no word today. It stays as a second guard, and the code and the ADR say so.

## Outcome

Status: Done · the commit that closes this task · v0.844

## Method

Self-review: two planted faults (the comparison of the air, the acceleration of the orders) made three tests fail.
Weakest: the four pushes stand in place of the six directions of the sheet.
