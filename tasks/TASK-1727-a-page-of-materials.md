---
id: 1727
title: A page of materials that a person can read, compare and complete
status: Done
phase: P0.548
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1727-a-page-of-materials.md
    - Client.App/Window/MaterialsTool.cs
    - Client.App/WindowDispatch.Materials.cs
    - Client.App.Tests/MaterialsToolTests.cs
  modify:
    - Client.App/**
    - Client.App.Tests/**
    - Design.Values/Library/material/**
    - Design.Core/Mechanics/SurfaceFriction.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - eng/test-floor.txt
    - eng/quick-check/slow-tests.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
---

# TASK-1727 — A page of materials that a person can read, compare and complete

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The window showed only the names of the materials. A person must find a material, read its numbers and their source, compare, give it to a part, and add his own.

## Acceptance criteria

- [x] The page opens from the material of a part in « Fabriquer », and from the tool « Matières » with no part selected.
- [x] The list has families and a search. A sheet shows each number with its unit, or « inconnu », and its source on demand.
- [x] Two or three materials are side by side, with a bar for each number and no colour that judges.
- [x] A person gives a material to the selected part, and makes his own. What he does not type stays unknown.

## Progress

- 2026-12-27 · The page, its second entrance and its tests. Enter in a search field also ended the next field: `AppWindow` now gives each key release to the library.
- 2026-12-27 · With the sheets of P0.549 and P0.550 (31 materials): the family says « Plastique », because some of its materials are plates and bars.
- 2026-12-27 · The governance gates found built text keys, units with no text and a piece that used another piece: each key is now whole in the code.

## Outcome

Status: Done · the commit that closes this task · v0.878

## Method

Self-review: the diff was read file by file. The page adds no command and no rule that says "good".
