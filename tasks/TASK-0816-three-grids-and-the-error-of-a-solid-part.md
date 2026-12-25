---
id: 0816
title: Three grids of a solid part give the error of its movement, or a reason
status: Done
phase: S8.3
opened: 2026-12-25
depends-on: [0814]
governed-by: [0007, 0019, 0025, 0029, 0072, 0275, 0288, 0289, 0290, 0291, 0292, 0402, 0404, 0614, 0800, 0801]
writes:
  create:
    - tasks/TASK-0816-three-grids-and-the-error-of-a-solid-part.md
    - docs/adr/0404-the-error-of-three-grids.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
  modify:
    - tasks/TASK-0816-three-grids-and-the-error-of-a-solid-part.md
    - docs/adr/0404-the-error-of-three-grids.md
    - docs/adr/README.md
    - docs/design/sheets/resistance.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
    - Client.App/Texts/SolidTexts.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - Client.App.Tests/SolidTextsTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/long-cases/**
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0816 — Three grids of a solid part give the error of its movement, or a reason

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S8.3 of `docs/design/order.md`, section B6 of `docs/design/sheets/resistance.md`. The answers are the file `SOL-36` of row S8.0.

## Goal

`Design.Mechanics/Solid/GridStudy.cs` takes one question on three grids. It gives the movement of the finest grid and its error, or one reason and no number.

## Scope

In: the cut of each brick in two, the check that the three questions are one part, the error of the movement (ADR-0404), one text for each new reason, and
the case SOL-36 in `eng/long-cases`.

Out: the error of a stress and the rule of 20 % (S8.6), the choice of the first grid (S8.4 and S8.5), the word "bon" (S8.10), an outside program (S8.13).

## Acceptance criteria

- [x] Two grids of the case 36 pass in the pipeline, and each grid passes in `eng/long-cases`. The error holds the movement with no grid error.
- [x] Grids that do not halve each brick, steps that grow, an order that is not credible, and a fault of one grid each give a reason and no number.
- [x] Planted faults each make a test fail.

## Progress

- 2026-12-25: opened.
- 2026-12-25: a judge on 4260 random plane parts and on random solid parts compared the rule of the sheet with others before the first commit. ADR-0404 gives the rule.
- 2026-12-25: five planted faults. Three passed at first: the arithmetic of the error had no direct test. It has one now, and each of the five fails.
- 2026-12-25: documents written. The review of ADR-0404 and of the code starts.
- 2026-12-26: the review found two high faults: a part that partly lifts from its support, and a support that ends near a line. Each gives a reason now.
- 2026-12-26: the second look closed the three findings, and ADR-0404 is accepted. Its two low findings are corrected: a gap that the grid cannot see, and a comment.
- 2026-12-26: `main` taken in at v0.731. The ledger, the two pages in French and the test floor had a conflict, and the work of both sides is kept.

## Outcome

Status: Done · the commit that closes this task · v0.732

## Method

Self-review: another agent read the calculation two times. It judged the error with a fourth grid and with its own solver. The first look found two high faults
and one low one: an error that was too small for a part that partly lifts from its support, and for a support that ends near a line, and places that were
not compared face by face. The second look read the correction, closed the three, and found two low ones, which are corrected in the texts.
- SOL-36 with all its grids ran on the code of the correction, in `eng/long-cases`. After it, only comments, texts and documents of this task changed.
- Not verified: an outside program (row S8.13), and the other systems before the run of GitHub on `main`.
