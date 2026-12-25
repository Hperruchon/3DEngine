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
    - Design.Tests/Queries/PlantedFaults/**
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
    - Design.Contracts/**
    - Design.Core/**
    - Design.Kernel/**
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

## The planted faults, written before the first run

The agent wrote this list after it read the queries and their results, and before it read a handler. A wall limit is 1.2 mm. The gap of a lid
is 0.14 to 0.52 for the two sides together, thus at least 0.07 for one side (`objects.md` 4.2). "Never bon" means refusé or pas vérifié.

| Fault | Object | True answer |
|---|---|---|
| W1 | Box 1 with a groove 2.8 deep in a wall of 3.2 (fault 1-D) | refusé, wall 0.4 |
| W2 | A wedge: a triangle 40 wide and 0.8 high, 40 long. It is nowhere thicker than 0.8 | refusé, or never bon |
| W3 | Two blocks of 10 that hold together by one edge only | refusé, wall 0 |
| W4 | A round hole of 5 whose side is 0.3 from the outside | refusé, wall 0.3 |
| G1 | Lid of 63.20 in a groove of 63.20 (fault 1-A) | refusé, gap 0 |
| G2 | Lid of 62.40 (fault 1-B) | refusé, gap 0.80 for at most 0.52 |
| G3 | Lid of 63.25 | refusé, overlap |
| G4 | Pin of 3.00 in a lid knuckle with a hole of 3.00 (fault 2-E) | refusé, gap 0 |
| G5 | Lid of 63.10 | refusé, 0.05 for at least 0.07 on a side |
| S1 | The clearance hole of the top plate stops 0.5 before the lower plate | refusé |
| S2 | An M5 screw enters its tapped hole by 0.5 only, less than one turn (pitch 0.8) | never bon |
| S3 | A wall stands 3.5 from the axis. The head of an M5 has a radius of 4.25, so it enters the wall by 0.75 | refusé |
| S4 | A bar stands 1.0 from the axis, beside it. The shank has a radius of 2.5, so it enters the bar by 1.5 | refusé |
| T1 | A head in a round well of 9, and a tool of 12 | refusé |
| T2 | A screw in a closed room. The tool has its place above the head, but no opening lets it in | never bon |
| O1 | Box 1 with its front wall up to z 37.32 (fault 1-C) | refusé, enclosed |
| O2 | Box 1 with a rib under the lid (fault 1-E) | refusé, rib against the front wall |
| O3 | A plate slides under a roof, then a screw of 20 must enter through 8 of free height | never bon |
| O4 | Lid of 63.20 in a groove of 63.20: it is pinched | never bon |
| O5 | Both knuckles closed outside by 1 (fault 2-F) | refusé, pin enclosed |

The good objects are box 1 with no catch, box 1 with its catch, and the hinge box.

## Progress

- 2026-12-25: opened on the branch `p0275-planted-faults`.
- 2026-12-25: the paths have the new names of the projects. The list of the planted faults and their true answers exists. No handler was read and no check was run.
