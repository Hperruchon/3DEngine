---
id: 0305
title: No word "good" for a shape that a check cannot judge
status: Accepted
topic: Geometry, assembly, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0200', '0250', '0252', '0256', '0264', '0283', '0401']
amended-by: []
affects:
  - Design.Core/Exact/LengthTolerance.cs
  - Design.Core/Queries/AxisCylinder.cs
  - Design.Core/Queries/CheckAssemblyOrderQuery.cs
  - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
  - Design.Core/Queries/CheckScrewsQuery.cs
  - Design.Core/Queries/CheckScrewsQueryHandler.cs
  - Design.Core/Queries/CheckToolAccessQuery.cs
  - Design.Core/Queries/CheckToolAccessQueryHandler.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Core/Queries/PinchedPlaces.cs
  - Design.Core/Queries/PinchedSlide.cs
  - Design.Core/Queries/PrismPassage.cs
  - Design.Core/Queries/ScrewWay.cs
  - Design.Core/Queries/ToolWay.cs
  - Design.Core/Queries/UnreadBodies.cs
  - Design.Tests/Queries/PlantedFaults/BadObjectsTests.cs
  - Design.Tests/Queries/PlantedFaults/RightWordJudgeTests.cs
  - Design.Tests/Queries/CheckAssemblyOrderTests.cs
  - Design.Tests/Queries/CheckScrewsTests.cs
  - Design.Tests/Queries/CheckWallsAndGapsTests.cs
  - Design.Tests/Queries/WallAndGapLimitsTests.cs
enforced-by: Design.Tests/Queries/PlantedFaults/BadObjectsTests.cs
notes: Row B1.5, TASK-0667. RightWordJudgeTests compares each rule with a second method. Another agent reviewed it (ADR-0289).
---

# ADR-0305 — No word "good" for a shape that a check cannot judge

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The row P0.275 kept each wrong word of the checks in a test with a mark. Eight bad objects had the word "good": a thin wedge, two blocks that hold by an
edge, a screw with a tenth of a turn, a head and a shank in the material beside the axis, two tools that cannot come, and a lid that is pinched between two walls.
One good object had the word "refused": a block that lies on another one, because of the rounding of a number.

This decision removes the nine marks. It takes the small rule. A check that cannot judge a shape says "undecided", which is "not verified" for a person. The rows
B5.1 to B5.11 can calculate more.

## Decision

1. **A body with no wall is undecided (amends ADR-0252 item 3 and ADR-0401 item 4).** A body with no pair of opposite faces has no measured wall. A complete
   search does not change this. A wall passes only with a measured thickness.
2. **The material that goes down to nothing (amends ADR-0250 item 3 and ADR-0252 item 3).** The answer of a body is not complete in three cases, so a wall
   above its limit is undecided and a wall below it still fails.
   1. Two faces meet at an edge of 60 degrees of material or less. This is the angle of ADR-0299 item 2.
   2. The solid holds by an edge or by a point only. Near each place of a sound solid, the faces make one closed fan and each edge has two faces. Another
      picture is a pinched place. The search looks at each corner, at each place where an edge meets a corner or an edge of another face, and in the middle
      between these places. It has its own limit of 20 million units of work. Above this limit the answer is not complete.
   3. Two faces of the material have a distance of 0.01 mm or less. This is the value of ADR-0225 for a contact. An example is a notch whose tip is 0.005 mm
      above the other side.
3. **The space of a screw (amends ADR-0256 items 3, 5 and 6).**
   1. The thread holds with one whole turn, the pitch P, or more in one hole. Less is refused. The turns of two holes, or of two parts of one hole, do not
      add up. A part counts only where the wall goes completely around the axis. Where a tapped hole is open on a side, the thread is undecided.
   2. A face that enters the space of a head above the seat blocks the head, also beside the axis. A face that enters the space of the shank is an `overlap`.
      The wall of a hole on the axis is no obstacle in its own span. A tapped hole keeps this room one turn before and after it, for the cone of the thread.
   3. Only a round face that turns to the axis is a hole. A round face that turns outward is no hole.
   4. The head or the shank of another screw in the space of this screw makes the word undecided. The check reads each cylinder as a prism of 16 sides around
      it, which is at most 3% wider. Two screws that nearly touch can thus be undecided, and two screws that cross are never "good".
4. **The way of a tool (amends ADR-0264 items 1 and 2).** The material on the axis blocks the tool also when no face is in its cylinder. When the place of the
   tool is free, the check looks for a straight way out: along the axis, or to the side in one of 16 directions. The way to the side starts at the place of the tool, or at
   the highest place that the tool reaches along the axis. With no such way the word is undecided and `fault` says why. The box of a body that the
   check cannot read is an obstacle on the way.
5. **The order of assembly has a word (amends ADR-0200 item 3).** The answer has two more fields, `outcome` and `fault`.
   1. A part that slides with a gap goes before a part that slides with none. A slide has no gap when no small move to the side opens all its contacts at the
      same time. A block in a V has a gap, because it can go up. A lid with the width of its groove has none.
   2. When a step has no gap, the order is undecided. The step stays in the answer, and `fault` names it. A person then gives the function of the two bodies, and `CheckFits` gives
      the word of the gap.
   3. The screws leave first, each one straight along its axis. The space of its head must be free of each body and of each other screw. When one screw has no such way, no
      place, or material in its own space, the order is undecided and `fault` names it. With no screw on the bodies this rule asks nothing.
   4. A part that no move takes out still gives `fail`. `complete` is true only with `pass`.
6. **The rounding of a place (amends ADR-0200 item 4 and ADR-0283).** Two bodies that touch can share a layer that only the rounding of the numbers makes. An
   overlap with a mean thickness of at most 1E-12 mm is a touch in this check. The mean thickness is two times the volume, divided by the area. The value of 0.01 mm of ADR-0225 is not
   used here, because it frees a pin that is pressed in its hole.

## Alternatives considered

- **Refuse a sharp edge or a pinched slide.** A knife is a good object, and a dovetail with no gap can slide after a print. The check does not know, so it does
  not refuse.
- **A limit for the length of the thread, such as 1.5 d.** No measure in the plan gives it for a printed part. One turn is the least length that makes a thread.
- **Each way of a tool, with turns.** It is a search of a path, for a word that is almost always "good". A real key that comes with a tilt is undecided now.
- **The gap of 0.2 mm for each slide.** The function of the two bodies gives the gap (ADR-0299). The order check does not choose one.

## Consequences

**Good:** no mark "known false pass" is left. A design with screws keeps its word "good" when each screw can come from outside at the end.

**Bad:** some good designs are "not verified" now.

- A wedge, a roof or a ramp with an edge of 60 degrees or less, at each limit of the wall.
- A drawn slide with no gap, until the two bodies have their gap.
- A tool that must come with a tilt, and a screw that a later part covers. The check does not look for an order with screws between the bodies.
- Two screws on one axis, head to head, when one is in the way of the other.
- A screw in a tapped hole that is open on a side, and two screws in one hole.
- A body with so many faces that the search of the pinched places passes its limit. A plate with nine holes uses less than a quarter of it.

The check of a screw reads the cone of a countersunk head since P0.512. Material in the cone gives "fail". Material that enters it by
1 % of the radius of the head or less gives "undecided". So does a round face beside the axis when its true surface can be in the cone. Only a round wall about the axis of
the screw holds the head. "undecided" is also the word when this wall is more than half a pitch away, when another face is nearer than it, and when the head goes a little
lower and the tip or the shank then meets material. Two bodies with round holes still pass the limit of the work of the
order check, and row B5.1 removes this.

## History

- 2026-12-25 · TASK-0667 · Written.
- 2026-12-26 · TASK-1231 · The cone of a countersunk head is a part of item 3 (P0.512), so the gap R-0111 closes.
