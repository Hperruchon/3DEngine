---
id: 1689
title: The wiring picture and its exports
status: Active
phase: S5.16
opened: 2026-12-26
depends-on: [1681]
governed-by: [0289, 0614, 0813, 0824]
writes:
  create:
    - tasks/TASK-1689-the-wiring-picture-and-its-exports.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Queries/**
    - Design.Core/Wiring/**
    - Design.Tests/Wiring/**
  modify:
    - tasks/TASK-1689-the-wiring-picture-and-its-exports.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Wiring/**
    - Design.Tests/**
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
---

# TASK-1689 — The wiring picture and its exports

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.16 of `docs/design/order.md`. The project gives the steps of the wiring, one step for each wire, as pictures (PDF and SVG) and as a list (CSV). A line break inside a number is corrected first.

## Scope (out)

- The colours of the insulation in the 3D scene, and the picture of a plug as it looks in reality.

## Acceptance criteria

- [x] No line of the window breaks inside a number, or between a number and its unit.
- [ ] Case 35: the 16 steps in their order, the list before the first power, and the range of each voltage.
- [ ] Case 18: the picture shows a connector from the side of the wire, also when its sheet gives the other side.
- [ ] Two readers that see only the pictures write the given list of connections.

## Progress

- 2026-12-26: The window makes its own line breaks for a text with a number.

## Outcome

Status: Active

## Method

- Mechanical: one table for the line breaks.
