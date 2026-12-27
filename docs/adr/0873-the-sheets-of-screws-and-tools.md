---
id: 0873
title: The library has the sheets of the screws, nuts, washers, inserts and hexagon keys
status: Amended
topic: Contracts, calculation
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0604']
amended-by: ['0875']
enforced-by: Design.Tests/Data/FastenerSheetTests.cs
notes: Row B11.2, TASK-1731. Two new families of data sheets. No new field, no new code and no change of an old project.
---

# ADR-0873 — The library has the sheets of the screws, nuts, washers, inserts and hexagon keys

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A check of a screw needs its real sizes. `ScrewTable` has four sizes of three screws, with no source and no limits.
Section 4.1 of `docs/design/sheets/vis-montage.md` gives the confirmed numbers, and it asks for one file for each family.

## Decision

1. The families `fastener` and `tool` are new families of the data sheets of ADR-0604. They use the same reader.
2. One sheet holds one standard, or one model line of one maker. A sheet for a whole family cannot name its standard, its edition or its maker.
3. The condition of a value starts with the size: `M4`, `M4, fine`, `M6, edition 2013`. The condition of a length is the length that a person orders. The condition of a tool is the size of the key.
4. The kind of a fastener is `screw`, `nut`, `washer`, `insert` or `hole`. A sheet of the kind `hole` holds the clearance holes.
5. The reader refuses a sheet when one of these rules fails. It names the line of the value.
   - The smallest corners are at least 1.10 x the smallest flats of the same size.
   - The smallest head is larger than the diameter of the same size.
   - Each length of a screw is larger than the length before it.
   - A sheet of an insert has a maker and a model.
6. A number that has one table only has the state `unconfirmed`. A calculation must answer "not verified" for it.
7. There is no common insert. Two makers give two holes for M4, 5.6 mm and 5.3 mm.

## Consequences

- `ScrewTable` did not change in this row. ADR-0875 replaces its sizes M3 to M6.
- A value that a person types with `SetDataValue` does not pass the rules of item 5. The check of a screw runs them (ADR-0875 item 6).
- The bearings, the pins, the wood screws, the screwdriver and the hand have no sheet.
