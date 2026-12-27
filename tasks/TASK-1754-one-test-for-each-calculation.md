---
id: 1754
title: One test asks each calculation, and takes each fact away
status: Done
phase: P0.560
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824, 0884]
writes:
  create:
    - tasks/TASK-1754-one-test-for-each-calculation.md
    - Design.Tests/Analysis/EachCalculationTests.cs
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Design.Tests/Mechanics/CheckStanceTests.cs
    - Design.Tests/Queries/CheckBendingTests.cs
    - Design.Tests/Wiring/BoxHeatTests.cs
    - Design.Tests/Wiring/PlugAccessTests.cs
    - Design.Tests/Wiring/WireClearanceTests.cs
    - Design.Tests/Wiring/WireMotionTests.cs
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Client.App/**
    - Client.App.Tests/**
---

# TASK-1754 — One test asks each calculation, and takes each fact away

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

A new calculation gets the common checks with no test code (ADR-0884).

## Acceptance criteria

- [x] The test finds each calculation in the list of the queries and its arguments in the open design.
- [x] The same question gives the same bits. A moved design and a free part far away keep the answers.
- [x] A fact that is not known, or a wide interval, never gives a good word that a value refuses.
- [x] Each number has a unit. Each word that is not good has a reason. Each code is registered.
- [x] A calculation that no design brings to "good" fails by its name.

## Progress

- 2026-12-27 · 61 cases on 12 designs pass in 58 s. Three planted faults (stance, plug, bending) were found, then removed.
- 2026-12-27 · Limits: one fact at a time, no turn about the vertical axis, no `CheckStrength`, 18 optional arguments not given (listed).

## Outcome

Status: Done · the commit that closes this task · v0.902

## Method

Self-review: the diff changes no product file. Six test classes give their small designs to the new test (`internal`).
