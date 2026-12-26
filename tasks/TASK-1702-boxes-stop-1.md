---
id: 1702
title: Boxes stop 1, the second set of the two boxes
status: Done
phase: B5.9
opened: 2026-12-26
depends-on: []
governed-by: [0289, 0614, 0618, 0824]
writes:
  create:
    - tasks/TASK-1702-boxes-stop-1.md
    - docs/fr/arret-boites-1.md
    - docs/fr/images/**
    - Design.Tests/Objects/Cases/box-1-set-2.json
    - Design.Tests/Objects/Cases/hinge-box-set-2.json
    - Design.Tests/Scenarios/SecondSet.cs
    - Design.Tests/Scenarios/SecondSetTests.cs
  modify:
    - docs/**
    - tasks/TASK-1702-boxes-stop-1.md
    - Design.Tests/Objects/ObjectFile.cs
    - Design.Tests/Scenarios/**
    - eng/scenario-run/**
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1702 — Boxes stop 1, the second set of the two boxes

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row B5.9. A fresh agent writes a second set of faults for the two boxes, runs it on the frozen code of 8d74732b (v0.844), and writes the page of the stop.

## Scope (out)

- A correction of the product code. The real phone. A change of `CrossPlatformProbe.cs`: lock H asks for the real phone.

## Acceptance criteria

- [x] Each box has one good version and six faults with other numbers. The answers were written before the first run.
- [x] The set ran, and its result is written as it is. **The stop does not pass**: a good object is refused, and one has an extra "pas vérifié" (R-0201).
- [x] The kept old projects open with the same design.
- [x] The page has the score, the pictures at two sizes and what is not verified.

## Method

- The answers are the git blobs 466e02aa (`box-1-set-2.json`) and 1370bf25 (`hinge-box-set-2.json`). They did not change after the first run.
- The judge `SecondSet.cs` changed after the first run: it rounds to 6 decimals, and for an order it names only the parts that block. No answer became softer: a wrong word, part or number still fails.
- `eng/scenario-run box-1-set-2`, `box-1-set-2 --commands` and `hinge-box-set-2` give the full lists, with exit code 1.

Self-review: the diff has no product code. The four numbers that differ with `--commands` come from another lid shape; no hand calculation confirms them.

## Outcome

Status: Done · the commit that closes this task · v0.852
