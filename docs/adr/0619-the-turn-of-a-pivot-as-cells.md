---
id: 0619
title: The travel of a pivot is cells of the turn, and a range is free only by a proof
status: Accepted
topic: Kernel, queries, assembly
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0195', '0206', '0239']
amended-by: []
affects:
  - Design.Core/Queries/TravelCells.cs
  - Design.Core/Queries/CheckTravelQuery.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Client.App/TurnHandle.cs
  - Client.App.Tests/JointTurnTests.cs
  - Design.Tests/Queries/TravelCellsTests.cs
  - Design.Tests/Queries/CheckTravelTests.cs
enforced-by: Design.Tests/Queries/TravelCellsTests.cs
notes: Row B5.11, TASK-1637. It adds one optional field to one answer. No command, no saved project and no diagnostic code changes.
---

# ADR-0619 — The travel of a pivot is cells of the turn, and a range is free only by a proof

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckTravel` turned a hinge by steps as long as the smallest gap (ADR-0195 item 3). The knuckles of a hinge are 0.05 mm from each other, so the steps were very
small and the hinge box had no answer in minutes. The rim of its closed lid also touches the box, and this touch counted as a contact. `docs/design/annex.md`,
section 9, gives another method.

## Decision

1. **The start.** The exact overlap of each pair is tested at the lower limit first. A body completely inside another one has no face that meets, so the cells cannot see it.
   The two bodies of a joint are also tested at the upper limit.
2. **The rings.** A turn keeps each flat piece in a ring: its least and largest distance to the axis, and its range along the axis. Two pieces whose rings stay apart by
   more than the tolerance never meet, and they leave.
3. **The cells.** This amends ADR-0195 item 3. A cell is a range of the turn, tested at its middle for the pairs of pieces that are left. A pair is free in the cell when its
   gap is larger than the tolerance and the most that a point moves from the middle to an end. The other pairs go to the two halves of the cell. The lower half goes first, so
   the first contact is found first.
4. **The end of the cuts.** A pair with a gap above the tolerance is also free when the move in the cell is at most 1/16 of the tolerance. So "free" means a gap above 15/16 of the
   tolerance at each turn, and a contact has a gap of at most the tolerance.
5. **The bodies that may touch.** This amends ADR-0239 item 2 for a pivot.
   - Two bodies of a joint may touch at each turn. When two pieces cross deeper than a quarter of the global length value, 0.0025 mm, the exact overlap at that turn
     decides, as before. A thin one is tested again until a point moves at most 0.01 mm. The place is then found to 0.001 mm.
   - Two bodies can overlap when no two of their pieces cross, if their faces are in one plane. Two pieces of one ring are an example. So the exact overlap also decides
     each time that two pieces of the joint are nearer than 0.0025 mm, with at most 1 mm of travel between two tests. This is the step of ADR-0239 item 2.
   - Two other bodies may touch at a limit of the joint, as a closed lid on its box, if they go apart at once. The touch is permitted for at most 1 mm of travel of the
     farthest point. At the end of this part the gap is above the tolerance. In this part no two pieces may cross deeper than 0.0025 mm. The exact overlap must be thin at the
     limit and at each half of this part, down to 0.01 mm of travel. If one of these fails, the limit is a contact.
6. **The gap.** The gap of two flat convex pieces is a length along one direction that is sure to part them. A bad direction gives a gap that is too small, and never one that is
   too large. So a rounding or a bad case costs time, and it cannot give "free".
7. **The limits.** This amends ADR-0195 item 5 and ADR-0206 item 6. One travel has at most 100,000 cells and 1,000,000 distances. They are counts and not times, so each device
   gives the same answer. Above a limit, `free` is absent and `verifiedTo` gives the value up to which the travel is proved. A contact that was found stays a contact, and
   `verifiedTo` then says that an earlier one is possible after that value. The limit of 4096 samples is for the slider only. One exact overlap above its limit still refuses.

`samples` is the count of the cells and one.

## Alternatives rejected

- **A larger tolerance or a larger step.** A thin part can then pass with no word.
- **The exact time of each contact of two edges in a turn.** It needs the roots of a polynomial of degree four, and the rounding of each platform.
- **The touch at the start is always permitted.** A lid that slides along its box, or that goes into it slowly, would be free.
- **Only two pieces that cross show an overlap.** The review showed two bodies with faces in one plane that overlap while no piece crosses another one.
- **A time limit.** The same project would have another word on a slow device.

## Consequences

Good:

- The good hinge box is free from 0 to 110 degrees in less than one second on the PC.
- `TravelCells` can check another range of a turn, so S11.5 and B11.11 can use it.

Bad:

- The two bodies of a joint can overlap a little between two tests: up to a mean thickness of 0.02 mm, or a part of a body that is itself thinner than that. The answer
  can then be "free".
- When the two bodies of a joint have faces in one plane, an overlap that starts and ends in less than 1 mm of travel between two tests is not found.
- A lid whose near edge needs more than 1 mm of travel to leave its box has a contact at the limit, and it is not free.
- A lid that touches its box at a limit is free, and the answer does not name this touch. `CheckInterference` and `CheckFits` name it.
- Two wide round faces that turn on each other are slower than before: 15 s at a radius of 60 mm and 45 s at 200 mm on the PC, in a debug build. The steps took 4 s and 14 s.
- A travel with many round faces that stay at 0.01 mm from each other can reach a limit. Its word is then "not verified".

## History

- 2026-12-26 · TASK-1637 · Accepted. Amends ADR-0195 items 3 and 5, ADR-0206 item 6 and ADR-0239 item 2.
