---
id: 1213
title: The answers and the good files of box 1 and of the hinge box
status: Active
phase: B5.0
opened: 2026-12-25
depends-on: [1610, 1212]
governed-by: [0289, 0291, 0298, 0299, 0303]
writes:
  create:
    - tasks/TASK-1213-the-good-files-of-the-first-boxes.md
    - Design.Tests/Objects/**
    - Design.Tests/Mechanics/Cases/DAT-106.json
    - Design.Tests/Mechanics/Cases/DAT-107.json
    - Design.Tests/Mechanics/Cases/DAT-108.json
    - Design.Tests/Mechanics/Cases/DAT-109.json
    - Design.Tests/Mechanics/Cases/DAT-110.json
  modify:
    - tasks/TASK-1213-the-good-files-of-the-first-boxes.md
    - Design.Tests/Objects/**
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Mechanics/CatchTests.cs
    - Design.Tests/Mechanics/Cases/**
    - Design.Tests/Queries/PlantedFaults/PlantedObjects.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/lane/order.template.md
    - docs/design/objects.md
    - docs/design/order.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Kernel/**
---

# TASK-1213 — The answers and the good files of box 1 and of the hinge box

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B5.0 of `docs/design/order.md`. The rows B5.1 to B5.11 write the code that judges these objects. The sizes and the answers come from
`docs/design/objects.md`, sections 3, 4 and 5. No later row can change them.

## Goal

The two objects exist as files that the program of today can make, each number has its formula, and each word that is not "good" today is written
with the row that removes it.

## Scope (in)

- `box-1.json`, `hinge-box.json` and `thick-bar.json`: the steps, the functions, the answers and the planted faults of set 1.
- DAT-106 to DAT-110: the catch of `objects.md` 3.2 and 3.4 with the sizes of the made part.
- `today.json`: what the program says today, and the row that changes it.
- The tests that make each file with commands and compare it.

## Scope (out)

- A change of a check. A good file that a check refuses or does not verify stays so, and `today.json` says it.
- The second set of faults and box 2: the rows B5.1 and later.

## Acceptance criteria

- [x] A second agent calculated each size and each answer again, with no number of this task in its prompt.
- [x] The good file of box 1 says "Rempli à fond".
- [x] Each good file runs through the five checks of today (gap, wall, screw, tool, order) and through the travel.
- [x] No check refuses a good file. Each "not verified", "undecided" and stop has its number and its row in `today.json`.
- [x] Each planted fault gets the word of its answer today, or it names the row that brings this word. No fault is "free" or "complete".
- [x] DAT-106 to DAT-110 pass in the calculation of the catch.
- [x] A bar of 10 mm filled at 10 % gives "not verified" and no number.

## Outcome

The ledger entry of B5.0 in `docs/CURRENT-STATE.md` holds the result.

Differences with `objects.md`, corrected there: the lid touches the table at 160.10 degrees (160.11), the moment that holds the open box is
1,421 g mm (1,432). The pair "lower face" of box 1 has no function of its own, because a pair of faces has one function (ADR-0298, item 2).

## Method

Two calculations for each number: this task, and an agent that saw the text of the plan only.

Mechanical: the sizes, the volumes, the gaps, the walls, the catch, the lines of today.
Judgement:  the row that removes a line when no row names it. The round faces near a pair, the two edge contacts, the tipping of the open box,
the balance of the lid, the open box turned over, the bag and the sizes of a bought part go to B5.8, whose "Done when" is the complete hinge box.
Weakest:    the lines of the travel. Both good files stop at a contact today, so their travel proves nothing before B5.5 and B5.11.
Self-review: another agent calculated 2-C, DAT-107 and most other numbers again, and they agree. It found no high, four medium and four low findings. All
are corrected: a tolerance that refused a right angle, answers of the sheet that were missing, lines that a fault removes, and sizes that no test read.

## Progress

- 2026-12-25: opened on the branch `b5-0-answers`. The three files, their tests and the five cases of the catch are written.
- 2026-12-25: rebased on v0.700. Six planted errors in the files each made a test fail. The lists and the ledger entry are written.
- 2026-12-25: the findings of the review are corrected. A wrong "gone" line and a wrong range of the tightening each made a test fail.
- 2026-12-25: the quick check found a short path in `docs/INDEX.md`. It is corrected.
