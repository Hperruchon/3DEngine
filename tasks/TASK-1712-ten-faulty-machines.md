---
id: 1712
title: Ten faulty machines and three good ones
status: Active
phase: S6.7
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1712-ten-faulty-machines.md
    - Design.Tests/Scenarios/Machines/**
    - Design.Tests/Scenarios/FaultyMachines.cs
    - Design.Tests/Scenarios/FaultyMachinesTests.cs
  modify:
    - docs/**
    - tasks/TASK-1712-ten-faulty-machines.md
    - Design.Tests/Scenarios/Machines/**
    - Design.Tests/Scenarios/FaultyMachines.cs
    - Design.Tests/Scenarios/FaultyMachinesTests.cs
    - eng/scenario-run/Program.cs
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1712 — Ten faulty machines and three good ones

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S6.7. A fresh agent writes thirteen machines with sensors, moving wires and electricity, with the right word and the place of each fault. Then it runs them.

## Scope (out)

- A correction of the calculations.

## Acceptance criteria

- [ ] The answers are committed before the first question to the program.
- [ ] Each fault is found with the right word and place, no fault is "good", and each good machine is accepted.

## Method

- Self-review: the frozen commit holds the machines, the expected answers and the judge. Only the commands ran, to see that each machine can be made.
