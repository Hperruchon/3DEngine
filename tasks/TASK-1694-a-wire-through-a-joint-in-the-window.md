---
id: 1694
title: A wire through a joint, in the window
status: Done
phase: S6.4
opened: 2026-12-26
depends-on: [0833, 1690]
governed-by: [0289, 0414, 0614, 0813, 0824]
writes:
  create:
    - tasks/TASK-1694-a-wire-through-a-joint-in-the-window.md
    - Client.App/**
    - Client.App.Tests/**
  modify:
    - docs/**
    - tasks/TASK-1694-a-wire-through-a-joint-in-the-window.md
    - Client.App/**
    - Client.App.Tests/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1694 — A wire through a joint, in the window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S6.4 of `docs/design/order.md`. The page « Dessiner le chemin » shows the answer of `CheckWireMotion` (S6.3) and moves the parts with the wire.

## Scope (out)

- The real shape of a loose wire, and its life. The calculation does not change.

## Acceptance criteria

- [x] Case ELE-38 at 1440 x 900, 384 x 823 and 360 x 640: the sentence gives the angle and the missing length.
- [x] The line of the wire moves along the travel.

## Progress

- 2026-12-26: The page says what is wrong and at which angle, takes the free length, and plays the travel.

## Outcome

Status: Done · the commit that closes this task · v0.836

## Method

- Mechanical: `WireTravelTests` types the length of the case, touches the sentence and plays the travel at three sizes.
- Pictures: the refused place and the travel, at the three sizes. The first ones showed a part that did not turn. A point of a path keeps the first id of its part, and a joint names the present id. This is corrected.
- Found: after a move of the second part, a drag of a point in the window put its points on the first part (S5.15). This is corrected.
- The gate of the pieces of the window refused a class in two files, so the code of the travel is in `WiringTool.cs`.
- Weakest: between two clamps, the wire shows as a straight line. Nobody knows how a loose wire hangs.
- Not verified: the real phone. The three cases take more than one second on a busy PC, because the calculation of S6.3 takes 0.4 to 0.9 seconds.
Self-review: the diff was read. No calculation of a word changed, so no planted fault and no reviewer.
