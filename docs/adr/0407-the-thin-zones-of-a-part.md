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
4. **A zone that is not clean stays in the list with its reason, and with no number.** The reasons are `not-rectangle` (also for a hole), `partly-held`, `steps`, `sloped`, `thin-holder` and `loose-holder` (item 13). When a sloped
   face crosses the zone, `thinnest` is null: a number there would look sure.
5. **The bend is a low and a high side, for a force on the whole face.** The app does not know if an edge can turn. The low side has held edges, one fifth of the resting bend.
   The high side of a panel has edges that turn freely, with the shear and with the bend of the holders (item 13). The high side of a bridge is item 11. Only a panel and a
   bridge have a bend. A tongue has the reason
   `check-bending`. A plate, a corner and a wall have `no-law`.
6. **A law stops at its range.** The short side of a panel has at least 10 h, and a bridge at least 5 h (A7). The high side of the bend is at most h / 2: above it, the plate also carries as a skin.
   Outside, the reasons are `thickness` and `large-bend`.
7. **The force along a bar is also a low and a high side.** The low side has one held end and one end that moves to the side, also for a bridge: the material that joins its
   holders can give way. The held end also turns with its holder, and this makes the low side lower. The high side has two held ends. If the
   shortening is above the limit of the material, the reason is `material-first`. Only a tongue and a bridge have this force.
8. **The sizes that are made can differ from the drawing.** The errors and the unknown filling have the same rules as in ADR-0803. No material and no force are also reasons.
9. **The query gives no word "good".** It has no limit to compare with. A word comes with the saved question of a later row.
10. **`complete` is false when the body needs too much work.** The list can then miss a zone. An empty list with `complete` false does not say that the body has no thin zone.
    The search and the last filter each have their own limit. A zone that the filter did not compare leaves the list, so it gets no number.
11. **The high side of a bridge is an arm with one free end.** The other holder can hang on a long or thin link. Such a link only adds stiffness to an arm that is held at
    its other end, so the arm with a free end is the limit for each link: F L^3 / (8 E I), and 1.1 of it for the root and the shear. This is the largest movement of the end
    under the center of the force. A link that is not in the center can also twist a wide arm, and one corner then moves more than the free arm: 1.13 times at a width of L, 1.41 times at
    2 L. The high side has a term for this. The holder adds its bend for the whole force and its turn under the arm. One holder is
    still at its two ends and does not turn there. The movement of this holder with the whole part is not in the numbers: `holder-moves` in `notCounted` says this.
12. **A wide holder bends as a narrower one.** Only one fifth of its span counts as its width, and its bend counts 1.2 times. The series of a plate with a load on its free
    edge gives less than this for four widths, from 1/5 to 2.25 spans.

13. **A panel has a bend only when thick material goes round it, with its four corners.** This ring has one height for the four sides and the corners, at least 2 h, and it touches
    the panel. Without it the reason is `loose-holder`. One side of the ring is still and does not turn, for example because its two corners are held on their full height. The other side can hang on the
    two sides beside it, so the high side adds the bend of these two bars as arms. This is a trial and not a proof.

## Consequences

**Good:** box 1 gives four walls, one floor, one lid and two arms, each with its held sides. The thinnest one is the wall of `CheckWallsAndGaps`. Each limit comes from the sheet or from
the law, and none from box 1.

**Good:** 420 random bodies in bricks with 27 nodes stay inside the two sides. The largest truth is 0.32 of the high side of a panel and 0.84 of the high side of a bridge. The holders of a
panel had random widths from h / 2, random heights, and ends that only one side holds. Those of a bridge had no link, one link or two links. 30,000 random springs for each of
three widths also stay below the high side of a bridge. For a panel this is a trial and not a proof.

**Bad:** a bridge that two solid walls hold has a high side of more than 50 times the bend with two held ends. The query does not know that both walls are stiff.

**Bad:** the range does not contain the truth when the support is another one. A bridge of 40 x 40 x 2 with a holder of 4 x 6 that is held at one end only moves 0.939 mm at 1 N, and
its high side is 0.565 mm. A tray of 60 x 60 x 2 with a ring of 3 x 16 that is held below one corner moves 0.371 mm, and its high side is 0.034 mm. Most of this is the movement of the
whole part.

**Good:** a judge made about 48,000 random plates and heaps of blocks. No clean zone had a false held side.

**Bad:** the lid and its arms have no number, because the lid itself holds the arms with its own thickness. The walls of a box have none too. Row S8 calculates them.

**Bad:** a zone with a round corner is `not-rectangle` or `sloped`. A round wall is not in the list, and a wedge is not in it.

## Rejected

- **A rule that measures the link between two holders.** A first form compared the section of the link with the zone. It left out the length and the twist of the link, and the truth
  was up to 4 times the high side.
- **A word or a number for a plate with two adjacent or three held sides.** The sheet has no law and no case for them.
- **The middle of the low and high sides as "the" bend.** It looks sure, and for a panel the two sides differ by 5 or more.
- **Zones from the smallest wall of `CheckWallsAndGaps`.** It gives one place and no held sides.

## History

- 2026-12-26 · TASK-0820 · Written. The review by another agent decides (ADR-0289).
- 2026-12-26 · TASK-0820 · The review refused items 2, 5 and 7. A free block at the end of a bar counted as a holder, and a wide holder was too stiff. Items 11 and 12 are new, and
  items 2, 7 and 10 are corrected.
- 2026-12-26 · TASK-0820 · The second look refused items 5, 10 and 11: a soft link gave a bend that was too small, and a search that stopped lost its zones. The three items are
  corrected and item 13 is new. The rule that measures the link is removed.
- 2026-12-26 · TASK-0820 · The third look accepted the decision. Items 11 and 13 say now that the support is still and does not turn, and item 13 says that it is a trial. No law
  changed.
