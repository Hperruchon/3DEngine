---
id: 0256
title: The check of a screw reads the line of its axis through each body, with the holes on the axis and the material on it
status: Amended
topic: Queries, assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: ['0401', '0305']
affects:
  - Design.Core/Queries/CheckScrewsQuery.cs
  - Design.Core/Queries/CheckScrewsQueryHandler.cs
  - Design.Core/Fasteners/ScrewTable.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Tests/Queries/CheckScrewsTests.cs
enforced-by: Design.Tests/Queries/CheckScrewsTests.cs
notes: Row K18, TASK-0572. The session took the recommended option of each choice in the loop of the owner of 2026-12-18.
---

# ADR-0256 — The check of a screw reads the line of its axis through each body, with the holes on the axis and the material on it

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K18 asks for the check of a screw of P19 (ADR-0255): each body that its axis crosses, the class of each hole from a table
(clearance, tapped or overlap), the length of engagement, the seat of the head, and a tip that reaches the end of a blind hole.
The owner ordered on 2026-12-18 that the session takes the recommended option of each design choice and records the options.
The query changes no record of `Design.Contracts`.

## Decision

1. **The query.** `CheckScrews` checks each screw of the Document, or the screw of the parameter `screwId`
   (`E-SCREW-NOT-FOUND` when it is not in the Document). A screw with no place now (ADR-0255 item 5) gives the outcome
   `undecided` and its fault. Along the axis, the distance t starts at the origin of the screw. The shank is from 0 to the
   length; for ISO 10642 it is from k to the length, because the head is under the seat. The head is from -k to 0 for the other
   heads.
2. **The holes on the axis.** For each live body, each cylinder of the design of the body (`KernelProjection.Curves`) whose axis
   is parallel to the axis of the screw (1 - |cos| at most 1e-6) and at most 1e-3 mm from it is a hole on the axis. Its span is
   the smallest and the largest t of the vertices of its faces in the solid, so a cut of the wall shortens it. The part of the
   shank in the span is a crossing of the body with the class of the hole.
3. **The classes (the table; ADR-0305 item 3 adds the space beside the axis).** A hole at least the fine clearance hole of ISO 273 (M2 2.2 to M12 13) is `clearance`. A hole from
   d - 1.5 P to d - 0.5 P, about the tap drill d - P, is `tapped`. Each other hole is `overlap`. The line in the material of a
   body, with no hole, is an `overlap` with no diameter. The engine finds the material with the exact crossings of the line with
   the convex pieces of the solid: a piece that the line meets in it or on its border gives a crossing, the side of its normal
   says if the line enters or leaves, and the same crossing of two pieces counts one time.
4. **The tip.** Material of a body that starts where a hole of the same body ends (within 1e-6 mm) is the bottom of a blind hole.
   When the shank reaches it, `TipBlocked` is true. That material is not also an overlap.
5. **The head (amended by ADR-0305 item 3).** `HeadSeated` is true when the hole of the screw is smaller than the head diameter dk and no body has material on
   the axis in the span of the head. For a countersunk head, no body has material in its cone (TASK-1231, ADR-0305).
6. **The outcome (amended by ADR-0305 item 3: one whole turn in one hole, not each engagement above zero).** `pass` when the head is seated, the tip is free, no crossing is an overlap and the engagement (the length of
   the shank in tapped holes) is above zero; `fail` otherwise. A body that the check cannot read gives `undecided` in place of `pass`
   (ADR-0401 item 2).

## Alternatives considered

- **A boolean of a cylinder of the screw with each body.** It finds a thread that cuts the wall of a clearance hole, but it is
  slow and gives a volume, not a class. The class from the diameter of the hole on the axis gives the same answer for each
  round hole.
- **A minimum engagement as a requirement (for example 1.5 d in plastic).** No requirement asks for it yet. The engagement is in
  the result, so a later row can compare it with a requirement, as ADR-0252 does for a wall.
- **The holes from `GetConnectors`.** It gives no axis for the wall of a hole (ADR-0255, Context).
- **The medium series of ISO 273 for a clearance hole.** The fine series accepts more printed holes, and a smaller hole is a
  fault of the overlap class only below it.

## Consequences

**Good:** an agent can check each screw of an assembly with one query, with the class, the engagement and the faults.

**Bad:**
- The query reads no mesh body and no body with a fault. It names each one that can be in the way of the screw (ADR-0401 item 2).
- The check reads the axis line only. A thread that cuts the wall of a hole that is not on the axis, or a head that cuts a body
  beside the axis, gives no fault.
- The values of ISO 273 come from data sheets, not from the purchased standard.
- A cylinder that crosses the axis at a right angle and whose base is on the axis would pass the test of distance; the test of
  the parallel axis refuses it. No test of the suite makes such a cylinder.

## History

- 2026-12-18 · TASK-0572 · Accepted.
- 2026-12-25 · TASK-0807 · ADR-0401 amends item 6: a body that the check cannot read gives `undecided`.
- 2026-12-25 · TASK-0667 · ADR-0305 amends items 3, 5 and 6: one whole turn in one hole, and the space of the head and of the shank beside the axis.
- 2026-12-26 · TASK-1231 · Item 5: the cone of a countersunk head.
