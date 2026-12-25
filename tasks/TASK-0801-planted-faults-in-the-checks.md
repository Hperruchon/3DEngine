---
id: 0801
title: Each false answer of the present checks has a test that names it
status: Done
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

- [x] The faults and their true answers existed before the first run (commit e3f41c8f).
- [x] Each marked test fails when the check gives the true answer, so a correction must remove the mark. The pressed pin needs its
  function `press` first (B5.8).
- [x] Each case above a limit says if the answer is "not checked" and names its limit.

## The planted faults, written before the first run

The agent wrote this list after it read the queries and their results, and before it read a handler. A wall limit is 1.2 mm. The gap of a lid
is 0.14 to 0.52 for the two sides together, thus at least 0.07 for one side (`objects.md` 4.2). "Never bon" means refusé or pas vérifié.

| Fault | Object | True answer | Answer of today, read after the list |
|---|---|---|---|
| W1 | Box 1 with a groove 2.8 deep in a wall of 3.2 (fault 1-D) | refusé, wall 0.4 | refused, 0.4 |
| W2 | A wedge: a triangle 40 wide and 0.8 high, 40 long. It is nowhere thicker than 0.8 | refusé, or never bon | **"pass"**, wall 40 |
| W3 | Two blocks of 10 that hold together by one edge only | refusé, wall 0 | **"pass"**, wall 10 |
| W4 | A round hole of 5 whose side is 0.3 from the outside | refusé, wall 0.3 | refused, 0.3 |
| G1 | Lid of 63.20 in a groove of 63.20 (fault 1-A) | refusé, gap 0 | **"pass"** |
| G2 | Lid of 62.40 (fault 1-B) | refusé, gap 0.80 for at most 0.52 | **"pass"** |
| G3 | Lid of 63.25 | refusé, overlap | Pair check: refused. Print measures: **"pass"** |
| G4 | Pin of 3.00 in a lid knuckle with a hole of 3.00 (fault 2-E) | refusé, gap 0 | **"pass"** |
| G5 | Lid of 63.10 | refusé, 0.05 for at least 0.07 on a side | **"pass"** |
| S1 | The clearance hole of the top plate stops 0.5 before the lower plate | refusé | refused, the tip is blocked |
| S2 | An M5 screw enters its tapped hole by 0.5 only, less than one turn (pitch 0.8) | never bon | **"pass"** |
| S3 | A wall stands 3.5 from the axis. The head of an M5 has a radius of 4.25, so it enters the wall by 0.75 | refusé | **"pass"** |
| S4 | A bar stands 1.0 from the axis, beside it. The shank has a radius of 2.5, so it enters the bar by 1.5 | refusé | **"pass"** |
| T1 | A head in a round well of 9, and a tool of 12 | refusé | refused |
| T2 | A screw in a closed room. The tool has its place above the head, but no opening lets it in | never bon | **"pass"** |
| O1 | Box 1 with its front wall up to z 37.32 (fault 1-C) | refusé, enclosed | refused, no direction is free |
| O2 | Box 1 with a rib under the lid (fault 1-E) | refusé, rib against the front wall | not checked: 582,912 tests for 100,000 |
| O3 | A plate slides under a roof, then a screw of 20 must enter through 8 of free height | never bon | not checked: 11,975,616 tests for 100,000. With a roof in one piece with the plate and a loose block: **"pass"** |
| O4 | Lid of 63.20 in a groove of 63.20: it is pinched | never bon | refused, but by a rounding only. With exact numbers (63.25 in 63.25): **"pass"** |
| O5 | Both knuckles closed outside by 1 (fault 2-F) | refusé, pin enclosed | not checked: 152,064 products for 100,000 |

The good objects are box 1 with no catch, box 1 with its catch, and the hinge box.

Three faults came from the code of the checks, after the list. S5: a screw goes through an STL cube with no hole. T3: the tool starts in full
material. T4: an STL cube stands above the head. Each one gives "pass".

## The good objects

The volumes agree with `objects.md`: box with its bumps 52,119.70, lid with its catch 15,089.67 (15,089.51 with a true circle), base of the
hinge box 39,637.67 (39,638.11) and its lid 15,612.83 (15,613.19).

| Object | Gap | Wall (at least 1.2) | Order |
|---|---|---|---|
| Box 1, no catch, lids 62.68, 62.87 and 63.06 | contact, no fault | 1.6 and 2.4 | not checked: 158,976 tests |
| Box 1 with its catch | contact, no fault | **refused**: 0.4 at a bump, 0.128 at the end of a slit | not checked: 83,334,240 tests |
| Hinge box with its pin, no bits | contact, no fault. Pin and lid 0.056 | 2.00 and 1.94 | not checked: 149,952 products |
| One bit in its pocket | contact with the floor, 2.0 to the roof | 3.6 | not checked: 8,310,528 tests |
| Pressed pin in one knuckle of the base | contact, no fault | - | **refused** at once |
| Block of 0.8 that rests on a block | contact | - | **refused** at once, by a rounding |

No object of these sections has a screw, so the screw check and the tool check do not run on them.

## Progress

- 2026-12-25: opened on the branch `p0275-planted-faults`.
- 2026-12-25: the paths have the new names of the projects. The list of the planted faults and their true answers exists. No handler was read and no check was run.
- 2026-12-25: 27 tests hold the known false passes, the known false refusals and the limits. The records of v0.651 exist.
- 2026-12-25: a fresh agent reviewed the change. Its findings are corrected: one more false pass (the order does not know the screws), one row, and the comments.

## Outcome
Status: Done · v0.651

## Method
Mechanical: the objects come from the coordinates of `objects.md`, and each answer of today comes from a run of the present check.
Judgement:  a good object that gets no answer because of a limit has the mark "known false refusal", as row B1.5 expects with the number B5.1.
            A fault that the check refuses, or does not check, has no new test: an older test holds the same rule.
Weakest:    the pressed pin. It fails only when row B5.8 gives the pair its function `press`. The hinge box with its ten bits, and its travel from
            0 to 110 degrees, did not run: they need more than one second, and the travel is not one of the five checks.
Self-review: a fresh agent calculated each object again and found the sizes right. It found 2 high, 4 medium and 5 low findings. Corrected: a
            false pass that no test held (the order does not know the screws), the condition of the pressed pin, the row of the pin with no
            gap, and the comments and notes. Three partial duplicates stay: they are other queries, or they add the name of the limit. It read
            the correction of the two high findings a second time.
