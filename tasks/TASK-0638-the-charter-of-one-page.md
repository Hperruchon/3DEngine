---
id: 0638
title: The new charter of one page is in force, with its limits and the table of the old numbers
status: Done
phase: P0.270
opened: 2026-12-23
depends-on: [0637]
governed-by: [0055, 0118, 0126, 0207, 0275, 0288]
writes:
  create:
    - tasks/TASK-0638-the-charter-of-one-page.md
    - docs/adr/0288-the-charter-in-ten-promises-and-our-own-simulation.md
    - docs/charter-numbers.md
    - docs/fr/charte.md
    - docs/limits.md
  modify:
    - tasks/TASK-0638-the-charter-of-one-page.md
    - CLAUDE.md
    - Engine.Tests/Governance/ObjectiveReferenceGateTests.cs
    - Engine.Tests/Governance/SupportedPlatformsGateTests.cs
    - README.md
    - docs/CHARTER.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0058-the-engine-reads-the-owned-kernel.md
    - docs/adr/0118-the-2d-drawing-of-a-part.md
    - docs/adr/0126-assemblies-with-joints-and-geometric-checks.md
    - docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md
    - docs/adr/0207-the-geometry-of-a-motion-in-the-engine-and-its-physics-outside.md
    - docs/adr/0208-the-four-supported-platforms-of-a-replay.md
    - docs/adr/README.md
    - docs/fr/ou-on-en-est.md
    - docs/glossary.md
    - docs/register.md
    - docs/roadmap.md
    - docs/templates.md
    - eng/test-floor.txt
  forbid:
    - Engine.Core/**
    - Engine.Contracts/**
    - Engine.Kernel/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Core/**
    - 3DEngine.Vulkan/**
    - 3DEngine.Android/**
---

# TASK-0638 — The new charter of one page is in force, with its limits and the table of the old numbers

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-22 the owner validated a charter of one page, in French. On 2026-12-22 and 2026-12-23 his answers changed five places of
it. On 2026-12-23 he said that the agents can use the new charter now (his answer A to question 72).

## Goal

A session reads the charter that the owner validated, and each old citation still has a meaning.

## Scope

In:

- the charter in French and in English, the page of the limits, the table of the old numbers and the archive;
- the two gates that read the charter;
- the sentences that the new charter makes false, and ADR-0288 with the six records that it amends.

Out: each program, the rows of the new plan in the roadmap, and the old records.

## Acceptance criteria

- [x] `docs/fr/charte.md` holds the validated text word for word, with only the changes that the owner gave.
- [x] `docs/CHARTER.md` says the same in English, sentence by sentence.
- [x] `docs/charter-numbers.md` gives a new place, or a reason to leave, to each objective, each anti-objective and each other part.
- [x] The old charter is complete in the archive.
- [x] Each changed gate fails on a planted violation.
- [x] No file of a program changes.
- [x] `eng/repo-gates` passes.

## Outcome

See the ledger entry v0.623.

## Method

A script compares the French page with the validated text and the list of the changes, word for word. The words are equal. The
English text and the table of the old numbers come from a read of each line of the old charter.

The numbers of the commands and the queries come from `HandlerCatalog` and from the commands that `3DEngine.App` makes: 45 of 69
and 13 of 33.

Eighteen violations were planted, one at a time, and `eng/repo-gates` ran after each one. Each file then got its saved text back, and
the last run had no failure:

- `ObjectiveReferenceGateTests` failed for a row of the table that is gone (objective 15, anti-objective 16), a row with no state,
  an English charter with no promise 7, two promises that change places in French, a citation of an objective above 21, a citation
  of an anti-objective above 16, and a line of the list "Next" that cites an objective above 21.
- After the review, the same class failed for seven more: a promise above 10 in the glossary, in the table of the old numbers and in
  the French charter, a state with another word, a state "Changed" with no date, a line of the list "Next" that cites nothing, and
  a line of that list whose promise above 10 is on its next line. A control passed: a line of that list that cites promise 4.
- `SupportedPlatformsGateTests` failed for a fifth supported platform, for a page with no section "The platforms", and for a
  platform that nobody proves.
- When the row of an old number is gone, the check of the citations fails also. A row with no correct state counts as gone.

Two agents that did not write the change reviewed it. Their findings corrected the rule for later work in `docs/limits.md`, the
repair of a model, the frame of the rounds, the things that stay outside the log, two conditions of "Stop and ask", and the tests
that the page of the limits names. They also added ADR-0118 to the amended records and register entry R-0105.

Self-review: no gate compares the words of the French text and of the English text, so a person must read both after a change. No
gate holds the list of the 24 commands with no place in the window, so a change of the window can make it false. No gate checks that a section named as a
new place exists. The words of ADR-0288 and of the six amended records come from the answers of the owner, but he did not read them. The row P22b, the words "After
R24" of K22 and the run of MuJoCo in "Waiting for the owner" still follow the old plan. Register entry R-0105 holds them.

## Progress

- 2026-12-23: opened and closed at v0.623 on the branch `charter-in-force`.
- 2026-12-25: `docs/archive/charter-of-2026-09-20.md` left with TASK-0653, so it left the list `create`.
