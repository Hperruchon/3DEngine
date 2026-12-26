---
id: 1669
title: The drawn path of a wire and its length
status: Done
phase: S5.13
opened: 2026-12-26
depends-on: [1661]
governed-by: [0289, 0614, 0813, 0824, 0834]
writes:
  create:
    - tasks/TASK-1669-the-path-of-a-wire.md
    - docs/adr/0834-the-path-of-a-wire.md
    - Design.Contracts/Wiring/WirePathRecord.cs
    - Design.Core/**
    - Design.Tests/Wiring/WirePathTests.cs
    - testdata/projects/**
  modify:
    - tasks/TASK-1669-the-path-of-a-wire.md
    - Design.Core/**
    - Design.Api.Http/Endpoints/**
    - Client.App/StepTexts.cs
    - Client.App/Texts/**
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Persistence/**
    - Design.Tests/Hosting/**
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Electric/Cases/**
---

# TASK-1669 — The drawn path of a wire and its length

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.13 of `docs/design/order.md`. A project keeps the path of a wire, the path follows its parts, and its length goes to the electric check. ADR-0834 gives the rules.

## Scope (out)

- The clearance of the path (S5.14) and the window (S5.8).

## Acceptance criteria

- [x] Cases 32 and 33 have their answers.
- [x] A path follows its parts, and one Undo reverses the step and the path.
- [x] Old projects open with the same design, and a kept project holds a path.

## Progress

- 2026-12-26: The record, its commands, its query and its tests are written.
- 2026-12-26: The project `wire-and-its-path` holds a path.

## Outcome

Status: Done

## Method

- Mechanical: the two cases, the follow of each kind of step, a saved file, and the kept projects.
- Weakest: the choice of 10 times the diameter, which the sheet gives for each wire with no radius of its maker.

Self-review: no old file changes, and the key of the electric check changes only for a project with a path.
