---
id: 1768
title: Colours in the STEP export
status: Done
phase: B18.5
opened: 2026-12-28
depends-on: []
governed-by: [0070, 0874, 0884, 0898]
writes:
  create:
    - tasks/TASK-1768-colours-in-the-step-export.md
    - docs/adr/0898-colours-in-the-step-export.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/adr/0070-step-export-of-the-owned-kernel.md
    - docs/design/lane/done.json
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - Design.Core/Export/StepExport.cs
    - Client.App/ProjectFiles.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App.Tests/ProjectPathTests.cs
    - Design.Tests/Export/StepSampleFilesTests.cs
    - Design.Tests/Look/Cases/COL-9.json
    - eng/step-reader/check.js
---

# TASK-1768 — Colours in the STEP export

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The STEP file holds the colour of each part (ADR-0898).

## Acceptance criteria

- [x] The second reader reads a file of a known colour. It gives linear values, and `check.js` converts them.
- [x] A sample with a colour and an instance gives #4f7fe8 on both solids. COL-9 gives the three numbers in the file.
- [x] Each sample with no colour has the same text as before, except the random identifiers.
- [x] A texture does not go into the file, and the window says it.

## Method

Self-review: the diff was read; a wrong colour in the list makes `check.js` fail. The text keys are in order.

## Outcome

Status: Done · the commit that closes this task · v0.916
