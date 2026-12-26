---
id: 0818
title: A solid with slanted and round faces cuts the bricks of the calculation
status: Done
phase: S8.4
opened: 2026-12-26
depends-on: [0816]
governed-by: [0007, 0019, 0029, 0072, 0275, 0288, 0289, 0290, 0291, 0292, 0402, 0404, 0405, 0614, 0800, 0801]
writes:
  create:
    - tasks/TASK-0818-cut-bricks-of-a-pulled-drawing.md
    - docs/adr/0405-a-brick-that-a-solid-cuts.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
  modify:
    - tasks/TASK-0818-cut-bricks-of-a-pulled-drawing.md
    - docs/adr/0405-a-brick-that-a-solid-cuts.md
    - docs/adr/README.md
    - docs/design/sheets/resistance.md
    - docs/design/lane/packages-s.js
    - docs/design/order.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
    - Client.App/Texts/SolidTexts.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/long-cases/**
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0818 — A solid with slanted and round faces cuts the bricks of the calculation

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S8.4 of `docs/design/order.md`, section B3 of `docs/design/sheets/resistance.md`. The answers are the files `SOL-25`, `SOL-26`, `SOL-28`, `SOL-29` and `SOL-31` of row S8.0.

## Goal

`Design.Mechanics/Solid/` calculates a drawing that is pulled along one direction, with any turn in the grid. Its faces cut the bricks. Two walls with a gap never pull on each other.

## Scope

In: the cut of the bricks, the exact weights, the pieces of a brick, the nodes of each piece, and the small bricks that follow a fuller one.

Out: a solid that is not one pulled drawing (S8.5), the bar of case 29 with a turn in three directions (S8.5), the highest stress (S8.6), an outside program (S8.13).

## Acceptance criteria

- [x] The cases 25, 26, 28, 29 in the plane and 31 pass.
- [x] They pass when a brick is small below 0.2 and below 0.4. The rule of case 29 on the difference between two turns holds with 0.2, the limit of ADR-0405, and not with 0.4 (0.23 % for 0.2 %).
- [x] Planted faults each make a test fail.

## Progress

- 2026-12-26: opened.
- 2026-12-26: the five cases pass. A judge on 60 bars and 40 tubes chose the limit 0.2 of a small brick (ADR-0405).
- 2026-12-26: 650 random solids with an even stress, and 150 pairs of walls with a gap. No wrong number, and five are refused because a wall is too thin for its bricks.
- 2026-12-26: five planted faults: one node for each place, each small brick with its own root, wrong weights, each side linked, and one piece for each brick. Each fails in two tests or more.
- 2026-12-26: the review found four high faults. Two are corrected: an end face with a hole stopped the calculation, and a side that leans across a line lost its area.
  The two others are a fin and a neck that are thinner than a brick. ADR-0405 item 8 and `docs/limits.md` say it, and row S8.5 must find them. A false refusal of a ring in one brick is corrected too.
- 2026-12-26: the second look accepted ADR-0405. It found that the first repair of the lost side could count a wall inside the part as surface. The repair is gone.
  The calculation now adds up the surface and the volume before and after the cuts, and it gives no number when they differ. Three points alone on a drawing are refused.
- 2026-12-26: `main` taken in at v0.737. The test floor had a conflict, and the counts of both sides are added.

## Outcome

Status: Done · the commit that closes this task · v0.738

## Method

Self-review: another agent read the calculation three times and judged it with its own programs and shapes. The first look found four high faults, the second one two
more in a correction, and the third one closed them. The second one accepted ADR-0405. A fin and a neck thinner than a brick stay: they are stated, and row S8.5 has them.
- The answers of the cases are not changed. Two agents had calculated them in row S8.0.
- The new tests of the corrections fail on the code before them.
- Not verified: an outside program (row S8.13), and the other systems before the run of GitHub on `main`.
