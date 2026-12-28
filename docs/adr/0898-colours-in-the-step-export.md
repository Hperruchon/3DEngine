---
id: 0898
title: The STEP export holds the colour of each part
status: Accepted
topic: Kernel, persistence, clients
date: 2026-12-28
supersedes: []
superseded-by: []
amends: [0070]
amended-by: []
enforced-by: Design.Tests/Export/StepSampleFilesTests.cs
notes: Row B18.5, TASK-1768. No change of a contract or of a saved file.
---

# ADR-0898 — The STEP export holds the colour of each part

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A part can have a colour (ADR-0874). The STEP file of ADR-0070 holds no colour.

## Decision

1. Each solid of a body with a saved colour has one `STYLED_ITEM` with a `COLOUR_RGB`. Each number is the value divided by 255, with 9 decimals.
2. The colour is that of the part, or that of its source for an instance. The colour of a material and the colour of a view are not in the file.
3. No texture goes into the file. The window says it in the line of the export.
4. A file with no colour has the same bytes as before.
5. The reader of continuous integration (`eng/step-reader/check.js`) reads the colour of a sample. It converts the linear values of Open CASCADE to sRGB.

## Consequences

**Good:** another program of design shows each part in its colour.

**Bad:** a part that has only the colour of its material looks coloured in the window and not in the file. The HTTP route and the command line write no line about a texture.
