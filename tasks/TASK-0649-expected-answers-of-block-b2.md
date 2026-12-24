---
id: 0649
title: The expected answers of block B2 exist before its code
status: Active
phase: B2.0
opened: 2026-12-25
depends-on: [0644]
governed-by: []
writes:
  create:
    - tasks/TASK-0649-expected-answers-of-block-b2.md
    - Engine.Tests/Data/Cases/**
  modify:
    - tasks/TASK-0649-expected-answers-of-block-b2.md
    - Engine.Tests/Data/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0649 — The expected answers of block B2 exist before its code

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The row B2.0 of `docs/design/order.md` asks for the answers before the code (section 2, step 8). The programmer of B2.1 and B2.4
cannot change them.

## Goal

The list of the units, five bad data sheets and the wall of 1.0 mm have answers that two agents calculated from the plan.

## Scope

In: the case files in `Engine.Tests/Data/Cases/`, and the units that the table of `docs/design/registry.md` 10.2 does not have.

Out: each program. The rows B2.1 and B2.4 write the tests that read these files.

## Acceptance criteria

- [ ] Each key of `docs/design/registry.md` 3.3 and 12.1 has a unit of the table.
- [ ] Each bad sheet has its code, its line and its key.
- [ ] The thin wall has its size, its places and its word.
- [ ] A second agent calculated each answer again and did not see these numbers.

## Progress

- 2026-12-25: opened on the branch `b2-0-answers`. The first agent wrote its answers.
