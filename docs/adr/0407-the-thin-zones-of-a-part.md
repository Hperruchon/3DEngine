---
id: 0407
title: The app lists the thin zones of a part, and gives a number only when a law covers the zone
status: Accepted
topic: Calculation, strength
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Queries/GetThinZones*
  - Design.Core/Queries/ThinZones.cs
  - Design.Mechanics/Bars/Plate.cs
enforced-by: Design.Tests/Queries/GetThinZonesTests.cs
notes: Phase S4.2, TASK-0820. PlateTests holds items 5 to 8.
---

# ADR-0407 — The app lists the thin zones of a part, and gives a number only when a law covers the zone

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckBending` judges one bar that a person shows (ADR-0803). Nobody can ask "which parts of this body are thin, and what holds them?". The sheet
`docs/design/sheets/resistance.md` (A2 and A7) has the laws, but it does not say how to find a zone. It also does not say what to answer beside a law.

## Decision

1. **A zone lies between two flat faces that look away from each other, with only material between them.** The distance is the thickness h. The corners of the solid cut the plane of
   the zone into cells, and one line through each cell gives the material there. A zone is at least 3 h long (A7) and does not pass through itself.
2. **A side is held when the material next to it is at least 2 h thick (A5).** If not, the side is free. The material must touch the side on the least height that a face of h can
   have after it is made (ADR-0803). A smaller contact is `partly-held`. The kinds are `plate` (no held side), `tongue` (one), `bridge` (two opposite),
   `corner` (two adjacent), `wall` (three) and `panel` (four).
3. **An arm in the plane of a zone is its own zone.** It has two free sides, it is at least 2 times as long as wide (ADR-0803), and the part that holds it is at least 2 times as wide.
   The plate beside it then has a side that is held in part.
4. **A zone that is not clean stays in the list with its reason, and with no number.** The reasons are `not-rectangle` (also for a hole), `partly-held`, `steps`, `sloped`, `thin-holder` and `loose-holder` (item 11). When a sloped
   face crosses the zone, `thinnest` is null: a number there would look sure.
5. **The bend is a low and a high side, for a force on the whole face.** The app does not know if an edge can turn. The low side has held edges, one fifth of the resting bend.
   The high side has edges that turn freely, with the shear and with the bend of the holders. Only a panel and a bridge have a bend. A tongue has the reason
   `check-bending`. A plate, a corner and a wall have `no-law`.
6. **A law stops at its range.** The short side of a panel has at least 10 h, and a bridge at least 5 h (A7). The high side of the bend is at most h / 2: above it, the plate also carries as a skin.
   Outside, the reasons are `thickness` and `large-bend`.
7. **The force along a bar is also a low and a high side.** The low side has one held end and one end that moves to the side, also for a bridge: the material that joins its
   holders can give way. The high side has two held ends. If the
   shortening is above the limit of the material, the reason is `material-first`. Only a tongue and a bridge have this force.
8. **The sizes that are made can differ from the drawing.** The errors and the unknown filling have the same rules as in ADR-0803. No material and no force are also reasons.
9. **The query gives no word "good".** It has no limit to compare with. A word comes with the saved question of a later row.
10. **`complete` is false when the body needs too much work.** The list can then miss a zone. The limit covers the cells, the search and the joined holders.
11. **A bridge or a panel has numbers only when thick material joins all its holders outside the zone.** If not, a holder can be a free block at the end of a bar, and the
    reason is `loose-holder`. A column of material must be able to move from each holder to each other one. It is H high and W along and across. H is 2, 4 or 8 h, and W is
    at least h and at least 10 b h^3 / H^3, where b is the width of the zone. The material is then at least 10 times as stiff as the zone. A slope counts as air.
12. **A wide holder bends as a narrower one.** Only one fifth of its span counts as its width, and its bend counts 1.2 times. The series of a plate with a load on its free
    edge gives less than this for four widths, from 1/5 to 2.25 spans.

## Consequences

**Good:** box 1 gives four walls, one floor, one lid and two arms, each with its held sides. The thinnest one is the wall of `CheckWallsAndGaps`. Each limit comes from the sheet or from
the law, and none from box 1.

**Good:** a judge made about 48,000 random plates and heaps of blocks. No clean zone had a false held side.

**Bad:** the lid and its arms have no number, because the lid itself holds the arms with its own thickness. The walls of a box have none too. Row S8 calculates them.

**Bad:** a wall between two blocks that only the ground joins is `loose-holder`. The app does not know the ground in this query.

**Bad:** a zone with a round corner is `not-rectangle` or `sloped`. A round wall is not in the list, and a wedge is not in it.

## Rejected

- **A word or a number for a plate with two adjacent or three held sides.** The sheet has no law and no case for them.
- **The middle of the low and high sides as "the" bend.** It looks sure, and for a panel the two sides differ by 5 or more.
- **Zones from the smallest wall of `CheckWallsAndGaps`.** It gives one place and no held sides.

## History

- 2026-12-26 · TASK-0820 · Written. The review by another agent decides (ADR-0289).
- 2026-12-26 · TASK-0820 · The review refused items 2, 5 and 7. A free block at the end of a bar counted as a holder, and a wide holder was too stiff. Items 11 and 12 are new, and
  items 2, 7 and 10 are corrected.
