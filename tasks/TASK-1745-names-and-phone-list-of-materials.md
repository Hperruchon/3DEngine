---
id: 1745
title: The names of the materials follow the language, and a phone shows more of them
status: Done
phase: P0.551
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1745-names-and-phone-list-of-materials.md
    - Client.App/MaterialNames.cs
  modify:
    - eng/test-floor.txt
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Client.App/**
    - Client.App.Tests/MaterialsToolTests.cs
    - Client.App.Tests/MakingPageTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/choix-faits-sans-toi.md
  forbid:
    - Design.Contracts/**
    - Design.Values/**
---

# TASK-1745 — The names of the materials follow the language, and a phone shows more of them

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The page « Matières » showed names that mix French and English. A phone showed about two materials. The page and the drawing tool had the same icon.

## Acceptance criteria

- [x] Each material of the library has its name in French and in English. A sheet that a person made keeps its name.
- [x] A phone of 360 by 640 shows four materials or more, each with a place of 44 pixels or more for a finger.
- [x] The tool « Matières » and the tool « Plan coté » have two different icons.

## Progress

- 2026-12-27 · The names are texts of the window, so no sheet changes: a project holds a copy of each sheet that it uses.
- 2026-12-27 · The list takes the whole height on a phone. The sheet of a material and the compare page keep the low height.

- GitHub (Windows, 2026-12-27): `The_Lip_That_Hangs_Is_Slanted_From_Its_Card` pressed a choice before the page had its processes. The test now waits for the page after each line that it opens.

## Outcome

Status: Done · the commit that closes this task · v0.888

## Method

Self-review: the diff was read file by file. No calculation changes. The pictures of 1440x900, 384x823 and 360x640 were read.
