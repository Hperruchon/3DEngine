---
id: 0875
title: The check of a screw reads the real sizes from the sheets, on the side that is worst
status: Amended
topic: Queries, assembly
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0255', '0256', '0873']
amended-by: ['0882']
enforced-by: Design.Tests/Queries/RealScrewSizesTests.cs
notes: Row B11.3, TASK-1736. No new field, no new code. Some old projects with screws get another answer.
---

# ADR-0875 — The check of a screw reads the real sizes from the sheets, on the side that is worst

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`ScrewTable` gave one nominal number for each size. A real screw has limits, so that number can say "good" for a screw that does not fit. The sheets of ADR-0873 give the limits. `d` is the diameter of the screw.

## Decision

1. The sizes M3 to M6 come from the sheets. The sheet of the project comes first, then the sheet of the library. `ScrewTable` keeps only the sizes that have no sheet.
2. Each size is taken on its worst side: the largest head for the space, the smallest face under the head, and the shortest and the longest screw.
3. A hole of 1.05 d or more, just before the tapped hole of the same body, is a counterbore. It is free and it does not hold.
4. The thread must hold on 2 d in one body with the shortest screw. If the longest screw also holds on less, the answer is `fail` in PLA and PETG and `undecided` in another material.
   Between the two, the answer is `undecided`. The engagement in the result is the length of the shortest screw.
5. A thread in the piece under the head, with another piece or a gap after it, is `fail`. A hole that is wider than the smallest face under the head is never `pass`.
6. A doubt never gives `pass`. The answer is `undecided` with its reason for a missing size, an `unconfirmed` size and a typed size that breaks a rule or is smaller than the nominal head. A `fail` stays `fail`.
7. `SetDataValue` does not refuse a typed size. Two sizes that depend on each other are typed one after the other, so a refusal can block a correct change.

## Alternatives
- **Keep the nominal size when a sheet has a hole.** The old answers stay, but the check says "good" with a number that nobody confirmed.
- **Ask 2 d in plastic only.** A body with no material then gives "good" with one turn of thread.

## Consequences
- Button heads, countersunk heads, the sizes M2, M2.5, M8 and more, and the lengths that are not in the sheet never give `pass`. Their sheets are missing or not confirmed.
- 2 d is accepted in each material, also in wood. The free 0.6 d under the tip is not asked. ADR-0882 changes both.
- Other typed sizes that break no rule are believed, also a smooth head: M4 from 7.00 to 7.22 mm.
- `CheckAssemblyOrder` uses this check. It also becomes `undecided`, and it gives the reason of the screw.

## History
- 2026-12-27 · TASK-1736 · Accepted for row B11.3.
- 2026-12-27 · TASK-1744 · ADR-0882 amends the consequences: wood, and the free space under the tip.
