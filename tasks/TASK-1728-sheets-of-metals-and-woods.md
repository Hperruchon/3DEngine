---
id: 1728
title: The library has thirteen more sheets of metals and wood panels
status: Done
phase: P0.549
opened: 2026-12-27
depends-on: []
governed-by: [0604, 0614, 0824]
writes:
  create:
    - tasks/TASK-1728-sheets-of-metals-and-woods.md
    - Design.Values/Library/material/304.json
    - Design.Values/Library/material/316l.json
    - Design.Values/Library/material/42crmo4-qt.json
    - Design.Values/Library/material/5754-h22.json
    - Design.Values/Library/material/6060-t66.json
    - Design.Values/Library/material/7075-t6.json
    - Design.Values/Library/material/birch-plywood-18.json
    - Design.Values/Library/material/c45-n.json
    - Design.Values/Library/material/cu-etp-r240.json
    - Design.Values/Library/material/cuzn39pb3-r430.json
    - Design.Values/Library/material/mdf-18.json
    - Design.Values/Library/material/s355jr.json
    - Design.Values/Library/material/ti-6al-4v.json
  modify:
    - Client.App.Tests/MakingPageTests.cs
    - Design.Values/Library/SheetLibrary.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1728 — The library has thirteen more sheets of metals and wood panels

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The library had two metals and one wood. A person finds the metals and the wood panels that a maker uses most.

## Acceptance criteria

- [x] Eleven metals and two wood panels have a sheet, with the kind `metal` or `wood`.
- [x] Each number has its source, its date and its condition. A number that no opened page gives is absent.
- [x] A smallest value of a page is in `low`. A typical value is in `value` only.
- [x] A project takes each sheet (`SheetLibraryTests`).

## Progress

- 2026-12-27 · `strainBreak` has no `high`: the calculations read only its high side, as the stretch at which the part is broken.
- 2026-12-27 · The list of materials is now longer than the page « Fabriquer », which scrolls. Its test takes the first sheet.
- 2026-12-27 · The strengths of the panels have the condition `short load`, because they do not have the factors of a long load.

## Outcome

Status: Done · the commit that closes this task · v0.879

## Method

Self-review: each number was read a second time against its page. No calculation changes. No sheet has `strainMany`, so
`CheckBending` and the catch still answer that a value is missing. The side contraction is absent for 6060, 5754, the brass
and the two panels. The expansion is absent for the two panels.
