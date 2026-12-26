---
id: 1690
title: Draw a path by hand
status: Active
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
    - Design.Tests/Electric/Cases/**
---

# TASK-1690 — Draw a path by hand

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.15 of `docs/design/order.md`. A person draws the path of a wire in the 3D scene, with a finger or with a mouse. The wiring notice of S5.16 also gets the sentences that two readers asked for.

## Scope (out)

- A wire through a joint that moves (row S6.4), and a path with no plug place at its two ends.

## Acceptance criteria

- [x] The notice says where the power of an address step comes from, which end stays free, the size of the wire, the fuse, and what to measure.
- [ ] A path through two holes by touch only.

## Progress

- 2026-12-26: The notice says what the project knows about the power, the wires, the fuse and the order of the pins.

## Outcome

Status: Active

## Method

- Mechanical: the test of the notice reads the new sentences in the table.
