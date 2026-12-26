---
id: 1690
title: Draw a path by hand
status: Done
phase: S5.15
opened: 2026-12-26
depends-on: [1689]
governed-by: [0289, 0614, 0813, 0824]
writes:
  create:
    - tasks/TASK-1690-draw-a-path-by-hand.md
    - Client.App/**
    - Client.App.Tests/**
  modify:
    - docs/**
    - tasks/TASK-1690-draw-a-path-by-hand.md
    - Client.App/**
    - Client.App.Tests/**
    - Client.Core/Input/**
    - Design.Core/Queries/**
    - Design.Core/Wiring/**
    - Design.Tests/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1690 — Draw a path by hand

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.15 of `docs/design/order.md`. A person draws the path of a wire in the 3D scene, with a finger or with a mouse. The wiring notice of S5.16 also gets the sentences that two readers asked for.

## Scope (out)

- A wire through a joint that moves (row S6.4), and a path with no plug place at its two ends.

## Acceptance criteria

- [x] The notice says where the power of an address step comes from, which end stays free, the size of the wire, the fuse, and what to measure.
- [x] A path through two holes by touch only.

## Progress

- 2026-12-26: The notice says what the project knows about the power, the wires, the fuse and the order of the pins.
- 2026-12-26: The page « Dessiner le chemin » draws, moves, clips and removes the points of a path.

## Outcome

Status: Done · the commit that closes this task · v0.830

## Method

- Mechanical: the test of the notice reads the new sentences in the table. `WirePathToolTests` draws the path with a finger at three sizes, and `CheckWirePath` is the judge.
- Pictures: the page with the drawn wire, for the PC and for two phones. The first pictures showed a straight wire with no line, and the answer of the way under other answers. Both are corrected.
- Found: the window looked for the path of a cable with the id of a wire, so a path that is refused did not show. The font of the window has no "²", so the notice writes "mm2". Both are corrected.
- Weakest: on a small phone the marks of two points almost touch, and a person must come nearer with two fingers.
- Not verified: the real phone. The tool puts one bend before and behind a hole. Two near holes then need a move of the points.
Self-review: the diff was read. The only choice for the owner is in his list. No calculation of a word changed, so no planted fault and no reviewer.
