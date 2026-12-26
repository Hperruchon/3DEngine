---
id: 1700
title: The column of the program
status: Done
phase: S6.1
opened: 2026-12-26
depends-on: [0834]
governed-by: [0289, 0614, 0808, 0824, 0854]
writes:
  create:
    - tasks/TASK-1700-the-column-of-the-program.md
    - docs/adr/0854-the-conditions-the-trials-and-the-orders-that-wait.md
    - Client.App/**
    - Design.Contracts/Mechanics/**
    - Design.Core/**
    - Design.Tests/Mechanics/MotionConditionsTests.cs
    - testdata/projects/**
  modify:
    - tasks/TASK-1700-the-column-of-the-program.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Api.Http/**
    - Design.Contracts/**
    - Design.Core/**
    - Design.Mechanics/**
    - Design.Tests/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
    - testdata/projects/**
---

# TASK-1700 — The column of the program

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S6.1 of `docs/design/order.md`. The space Animer has the column « Programmer »: the full list of orders and four folded lines.

## Acceptance criteria

- [x] Undo, redo, save and open keep the conditions, the trials and the orders. An old project keeps its bytes.
- [x] The leg of three steps lasts 2.4 s, and the other known answers of the orders pass.
- [x] The closed column keeps the line « Actifs : … ».
- [x] A condition that the calculation does not count never gives "good".

## Progress

- 2026-12-26: the records, the commands, the orders that wait and switch, the column, the kept project, and pictures.

## Outcome

Status: Done · the commit that closes this task · v0.845

## Method

- Mechanical: `MotionConditionsTests`, `OrdersToolTests`, `OldProjectTests` with a new kept project.
- Weakest: a trial has no numbers on another computer.

Self-review: friction factors of 1 changed the key of a result, and a wait for a sensor with no maximum had no question. Both corrected.
