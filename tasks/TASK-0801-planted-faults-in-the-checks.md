---
id: 0801
title: Each false answer of the present checks has a test that names it
status: Active
phase: P0.275
opened: 2026-12-25
depends-on: [0800]
governed-by: [0275, 0289, 0290, 0291]
writes:
  create:
    - tasks/TASK-0801-planted-faults-in-the-checks.md
    - Engine.Tests/Queries/PlantedFaults/**
  modify:
    - tasks/TASK-0801-planted-faults-in-the-checks.md
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/register.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/design/lane/done.json
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
---

# TASK-0801 — Each false answer of the present checks has a test that names it

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.275 of `docs/design/order.md`, and W3 of `docs/design/annex.md`, section 3. The page of the owner names three known faults of the
checks. No list says if there are more. Milestone 1 corrects the checks, and the row B1.5 must bring this list to zero.

## Goal

The list of the false answers of the five checks (gap, wall, screw, tool, order) is complete enough to correct them.

## Scope (in)

- At least two planted faults for each check. An agent that did not read the checks writes each fault and its true answer first.
- The good objects of `docs/design/objects.md`, sections 3, 4 and 5, through each check.
- One case above each fixed limit of a calculation: poses, sweep, contact, triangles and exact cuts.
- A fault that passes is a test with the mark "known false pass". A good object that is refused is a test with the mark "known false refusal".

## Scope (out)

- The correction of a check. The rows B1.2 to B1.5 and later rows do it.

## Acceptance criteria

- [ ] The faults and their true answers existed before the first run.
- [ ] Each marked test fails when the check gives the true answer, so a correction must remove the mark.
- [ ] Each case above a limit says if the answer is "not checked" and names its limit.

## Progress

- 2026-12-25: opened on the branch `p0275-planted-faults`.
