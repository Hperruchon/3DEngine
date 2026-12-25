---
id: 0661
title: The app says if the gap of a hole and its shaft is good, with the true radius
status: Done
phase: B1.3
opened: 2026-12-25
depends-on: [0658, 0660]
governed-by: [0004, 0012, 0016, 0018, 0021, 0028, 0031, 0033, 0037, 0060, 0239, 0240, 0242, 0247, 0259, 0275, 0276, 0288, 0289, 0290, 0291, 0292, 0298, 0299]
writes:
  create:
    - tasks/TASK-0661-the-gap-of-a-hole-and-its-shaft.md
    - Design.Core/Queries/RoundGap.cs
    - Design.Core/Queries/HiddenParts.cs
    - Design.Tests/Fits/RoundFitsTests.cs
  modify:
    - tasks/TASK-0661-the-gap-of-a-hole-and-its-shaft.md
    - Design.Core/Commands/FitResults.cs
    - Design.Core/Queries/CheckFitsQuery.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/FlatGap.cs
    - Design.Tests/Fits/CheckFitsTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0299-the-check-of-a-gap-and-what-is-a-wall.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Fits/Cases/**
    - Design.Contracts/**
    - testdata/**
---

# TASK-0661 — The app says if the gap of a hole and its shaft is good, with the true radius

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B1.3 of `docs/design/order.md`. `CheckFits` answers "round face" for a hole and its shaft. The facets of a radius of 15 mm are 0.018 mm inside
the circle, which is as large as a fine gap.

## Goal

`CheckFits` gives the gap and the word of a hole and its shaft with the radius of their steps.

## Scope (in)

- Two cylinders on one axis, each function that takes two faces, and the reasons of "not verified".
- A nearer place, an overlap from the facets, and a part that the facets hide.

## Scope (out)

- A ball in a cup (S11.4). The gap in the whole turn. A pair with no function (B1.4). The window (B1.6).

## Acceptance criteria

- [x] Each case of this row in `round.json` and `not-verified.json` gives its answer, and its planted error fails.
- [x] With a radius of 15 mm, the facet error of 0.018 mm is not in the answer.

## Outcome

`CheckFits` gives the gap and the word of a hole and its shaft with the radius of their steps. "Good" also needs that no step hides a part behind the
facets of the hole. The author of the project sees three choices in `docs/fr/choix-faits-sans-toi.md`.

## Method

The cases were written before the code, and no case changed. Twenty-five planted faults of the code made a test fail, and each case refuses the answer of
its planted error. The first run of these faults read the wrong output and found nothing. It was no proof, so the run was made again.

Mechanical: the radius, the common axis and the whole turn. Judgement: the steps that can hide a part, and the word "not verified" when one does.

Weakest: `HiddenParts`. It knows the steps of today. A new step that makes a shape in another way must be read there.

Self-review: another agent read the diff and calculated FIT-13, FIT-16 and FIT-34 by itself; the numbers agree. It found 3 critical, 3 high and 3 medium
findings. A second look at the correction found one more critical and two high findings. Each one is corrected with a test. It accepts item 8 of ADR-0299.
It accepts the code on the condition that its three last forms are "not verified", each with a test. This is so. There was no third look.

## Progress

- 2026-12-25: opened on the branch `b1-3-round`, from main at v0.663. The gap of two round faces, item 8 of ADR-0299, and the cases of this row.
- 2026-12-25: the review found four ways to a false good word and two wrong refusals. The class `HiddenParts` and the walls correct them, each with a test.
- 2026-12-25: the second look accepted item 8 of ADR-0299 and found three more ways to a false good word. They are the arc of a sketch, a cut in
  the tool of a tool, and a tool that has the hole of another body beside it. Each one has its correction and its test.
- 2026-12-25: the planted faults, the ledger, the roadmap and the pages of the owner. Done at v0.668.
