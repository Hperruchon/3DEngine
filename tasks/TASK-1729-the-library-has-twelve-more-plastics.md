---
id: 1729
title: The library has twelve more plastics
status: Done
phase: P0.550
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0604, 0610, 0614, 0824]
writes:
  create:
    - tasks/TASK-1729-the-library-has-twelve-more-plastics.md
    - Design.Values/Library/material/*.json
  modify:
    - eng/test-floor.txt
    - tasks/TASK-1729-the-library-has-twelve-more-plastics.md
    - Design.Values/Library/SheetLibrary.cs
    - Client.App.Tests/MakingPageTests.cs
    - docs/**
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1729 — The library has twelve more plastics

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The library of the app had three plastics. Add the data sheets of seven printed plastics and of five plastics in plates and bars.
Out of scope: a new key, a calculation, and the metals and woods.

## Acceptance criteria

- [x] Printed: ABS, ASA, TPU 95A, PC, PA6 with carbon fibre, tough PLA, PETG with carbon fibre.
- [x] Plates and bars: POM-C, PMMA, PA6, PC, PE-HD.
- [x] Each number has its source, its link, its date and its condition. A number that no source gives is absent.
- [x] A project takes each sheet (`SheetLibraryTests`).

## Progress

- 2026-12-27 · Each number was read a second time against its source.
- 2026-12-27 · The list of the materials is now longer than the page of a phone. The page already scrolls, and its test now moves it.

## Outcome

Status: Done · the commit that closes this task · v0.880

## Method

Self-review: only data and the list of the names changed. No sheet has `strainMany`, so `CheckBending` and `CheckCatch` do not say
"good" with it. `strainBreak` is the stretch at break of the tension test. The two calculations read only its high side, to say "not good".
A typical value of a plate has no low and no high. The PA6 with fibre has its wet numbers as low sides.
