---
id: 0870
title: « Fabriquer » takes the filling, the plate and two limits, and the catch reads the filling of the box
status: Accepted
topic: Checks, window
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0814']
amended-by: []
enforced-by: Design.Tests/Lids/CheckCatchTests.cs
notes: Row P0.547, TASK-1726. No new command, no new field and no new code.
---

# ADR-0870 — « Fabriquer » takes the filling, the plate and two limits, and the catch reads the filling of the box

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A person could not give each word of the sheet of box 1 (TASK-1722). The window had no field for the filling of a part, for the plate, or for the smallest wall and gap.
The catch said "good" with a box of unknown filling, but the wall of the box carries the force of the catch.

## Decision

1. The catch is not "good" when the filling of the box is not known, is below 25 %, or has no value in its sheet. The line "falls" says "depends". The project keeps its content.
2. The fields use commands that exist: `SetBodyMaterial`, `SetDataValue`, `AddRequirement` and `RemoveRequirement`.
3. An empty field means "not verified", or "your measure" for the plate. The app proposes no value. A limit of zero is refused, because each part would pass it.
4. The plate and its corner belong to the sheet of the process. All the parts with this process share them.
5. A smallest wall belongs to a part. An old limit stays when another part needs it or when it was not typed here. The largest limit decides.
6. The smallest gap is for the whole project, also for a part that is not printed. An excluded part does not count. An estimated limit gives "not verified". The record has no mark for it, so its text in French or in English tells it. A mark would change the saved files.
7. A typed limit has the status `measured` and the source « tapé dans Fabriquer ».

## Consequences

- An old project whose box has no filling changes from « Bon » to « Ça dépend » on the line of the hold. One field gives the word back.
- The answer on the card of the catch gives one filling to the box and to the lid, also when the box had another one. The question names both parts, and undo gives the old value back.
- Parts that touch give « Pas vérifié » for the smallest gap (ADR-0299, item 1).
- A person cannot make a typed value empty again, except with undo.
- The error of the printer has no field. So the catch says « Ça dépend » as soon as a part has a printer that nobody measured.
- Not taken: a new page, or a filling of the box that is assumed from the lid.
