---
id: 1734
title: The record of a look, its command and its query
status: Done
phase: B18.1
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824, 0874]
writes:
  create:
    - Design.Contracts/Look/LookRecord.cs
    - Design.Core/Commands/LookResults.cs
    - Design.Core/Commands/SetBodyLook*.cs
    - Design.Core/HistoryKinds/Look*.cs
    - Design.Core/Queries/GetLooks*.cs
    - Design.Tests/Look/LookTests.cs
    - testdata/projects/looks.*
    - docs/adr/0874-the-look-of-a-part.md
    - tasks/TASK-1734-the-look-of-a-part.md
  modify:
    - testdata/projects/README.md
    - Client.App/**
    - Client.App.Tests/JoinHoleTests.cs
    - Design.Api.Http/Endpoints/**
    - Design.Core/**
    - Design.Tests/**
    - docs/**
  forbid: []
---

# TASK-1734 — The record of a look, its command and its query

## Goal

A part has a colour and a texture that an undo, a save and an agent see, and that change no answer.

## Acceptance criteria

- [x] COL-1 to COL-4 and COL-10 pass.
- [x] A project with no look keeps its bytes, and the schema stays 1.
- [x] The app says one line when a union does not keep a colour or a pattern.

## Method

Self-review: the first form refused the same look again, and the group of COL-10 failed. Now that look is applied and changes nothing.
The case of the kept result, 0 out of date, is in `CalculationRunnerTests`.

## Outcome

Status: Done · the commit that closes this task · v0.875
