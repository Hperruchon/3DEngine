---
id: 1643
title: A kept project holds each kind of record
status: Done
phase: P0.515
opened: 2026-12-26
depends-on: [800]
governed-by: [0297, 0288, 0290]
writes:
  create:
    - tasks/TASK-1643-a-kept-project-for-each-kind-of-record.md
    - testdata/projects/machine-and-electrics.3de
    - testdata/projects/machine-and-electrics.json
  modify:
    - Design.Tests/Persistence/OldProjectTests.cs
    - testdata/projects/README.md
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  delete: []
  forbid:
    - Client.App/**
    - Design.Core/**
---

# TASK-1643 — A kept project holds each kind of record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E289 of `docs/reviews/2026-12-26-b-codebase-review.md`: the kept old projects hold no motion, floor, contact shape, mirror, lid or electric part.

## Goal

A change of the saved form of a kind of record shows on a kept project.

## Scope (in)

- One new project that the commands of v0.751 wrote, with its design.
- A test that fails when no kept project holds a kind of record.

## Scope (out)

- Each existing kept project, the form of the saved files and the code of the program.

## Acceptance criteria

- [x] The new project opens with its stored design, as the other projects do.
- [x] A test names each kind of record that no kept project holds. A list of exceptions gives a reason for each one. The list is empty.
- [x] A changed value in the new project and a removed kind each make a test fail.
- [x] The quick check passes.

## Progress

- 2026-12-26: the project was written by a temporary test that is not in the repository, then the two tests were proved by two planted faults.

## Outcome
Status: Done · the commit that closes this task · v0.753

## Method
Mechanical: the project file, its design, the lines of the README and the floor.
Judgement: the new test reads the stored designs and builds no solid, because the open of each project takes more than one second.
Weakest: a map in the test names the member of each kind. The mirror and the lid are no kind of record, so no test requires them.
Self-review: read again. No other reviewer, because no calculation and no saved form change.
