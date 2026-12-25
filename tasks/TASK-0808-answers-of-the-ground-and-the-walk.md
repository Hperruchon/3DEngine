---
id: 0808
title: The expected answers of the ground, the shocks and the walk exist before their code
status: Done
phase: S7.0
opened: 2026-12-25
depends-on: [1612]
governed-by: [0244, 0275, 0289, 0290, 0291, 0294, 0402]
writes:
  create:
    - tasks/TASK-0808-answers-of-the-ground-and-the-walk.md
    - Design.Tests/Mechanics/Cases/Ground/**
    - Design.Tests/Mechanics/GroundCaseTests.cs
    - docs/adr/0402-the-method-of-the-ground.md
    - eng/long-cases/Program.cs
    - eng/long-cases/LongCases.csproj
  modify:
    - tasks/TASK-0808-answers-of-the-ground-and-the-walk.md
    - 3DEngine.sln
    - Design.Tests/Governance/DependencyDirectionGateTests.cs
    - Design.Tests/Mechanics/Cases/Ground/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/README.md
    - docs/adr/0402-the-method-of-the-ground.md
    - docs/design/lane/done.json
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Mechanics/**
---

# TASK-0808 — The expected answers of the ground, the shocks and the walk exist before their code

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S7.0 of `docs/design/order.md`: the cases K1 to K51 of `docs/design/sheets/sol-chocs-marche.md` and the case DAT-113 of `faits-a-confirmer.md`. The rows
S7.1 to S7.15 write the code later. They must meet these answers, and they cannot change them.

## Goal

Each case has one file, with its complete inputs, its answers, their tolerance, how a person calculates each one, and the wrong answers of the planted
errors. ADR-0402 gives the method. The program `eng/long-cases` exists.

## Scope

In: the 50 files of `Design.Tests/Mechanics/Cases/Ground/`, one test of their form, ADR-0402, and `eng/long-cases` with one empty case.

Out: K49, which left the sheet. K50, which compares with real throws and needs a licence for the data. All code of the ground.

## Acceptance criteria

- [x] Each case of the row has its file.
- [x] A second agent calculated the numbers with its own program, and it did not see the first ones.
- [x] The inputs of the Hertz values of K36 come from a source, and the two values are calculated again.
- [x] `eng/long-cases` runs one empty case and prints the time, the memory and the commit.
- [x] Each place where the sheet is not clear is in the notes of its case.

## Progress

- 2026-12-25: opened, with the files of the first agent, ADR-0402 and the program.
- 2026-12-25: the second agent agrees on 208 of 209 numbers and on 43 of 45 words. The last number had two digits too few in its file. The two words are those of
  `GND-31`, and the file keeps the ones of the sheet.

## Outcome
Status: Done · the commit that closes this task · v0.679

## Method
Mechanical: a script compared the two sets of numbers. A test reads each file, and each planted error must miss its answer.
Judgement:  the inputs that the sheet does not give (a block, a start angle, the motors of the last machine) are choices of the files, and each file says so.
Weakest:    five limits come from the sheet, and no calculation proves them yet: the throws of the cubes, the thin wall, and the slices of a run.
Self-review: a third agent read the decision, the new rule of the bounce and the program. The ledger gives its findings.
