---
id: 0611
title: The order of assembly looks for the first shared volume of a move
status: Accepted
topic: Kernel, queries, assembly
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0196', '0200', '0206', '0283']
amended-by: []
affects:
  - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
  - Design.Core/Queries/ExactSweep.cs
  - Design.Core/Queries/PrismPassage.cs
  - Design.Tests/Queries/OrderSweepTests.cs
  - Design.Tests/Queries/CheckAssemblyOrderTests.cs
  - Design.Tests/Queries/PlantedFaults/CalculationLimitTests.cs
enforced-by: Design.Tests/Queries/OrderSweepTests.cs
notes: Row B5.1, TASK-1217. No change of Design.Contracts, of a record or of an old project. The travel of a slider does not change.
---

# ADR-0611 — The order of assembly looks for the first shared volume of a move

This decision uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckAssemblyOrder` asks one question for each pair of parts and each of the six directions: at which distance does the move of the one go into the other
(ADR-0200 item 4). The first way found each distance at which the two bodies touch, then made an exact intersection between each two of them. A box with a lid
in a groove has thousands of such distances. The good box 1 needed 59,714,976 tests, and the limit is 100,000. So the query gave no answer for the first
object that a person must print, and a higher limit alone cannot help.

## Decision

1. **The faces, the corners and the edges of a joined body.** The order reads the joined tiles of ADR-0206 item 1. It holds each corner and each edge one time.
2. **A box around each face, corner and edge.** The boxes are doubles, rounded away from the solid at each step. A face, corner or edge whose box the swept box of the
   other does not meet is not tested. The filter can only keep too much, so it changes no answer. 1,000 tests of two boxes count as one test.
3. **The entry.** On a line along the move, a shared volume starts where a tile of the moving body that looks along the way reaches a tile of the other body that
   looks against it. So the smallest distance over the pairs of these tiles that cover a common area is the first possible shared volume. No earlier place
   needs a look.
   1. At the entry the program looks between the two next events. A place less than 1e-12 mm after the entry is rounding. A short proof with the
      two bodies says "shared volume", or the exact intersection of ADR-0200 item 4 decides, with the layer of rounding of ADR-0305 item 6.
   2. When the look at the start is a rounding, or when the next intervals hold only roundings, the program takes the full list of events and looks in
      each interval, as before. A layer of rounding never hides a later stop.
   3. The answer is the start of the interval, as before.
4. **Three counts, each with its limit.** The rule of the prism (ADR-0283) has 100,000 tests. The search of the entries and of the events has 200,000. The
   intersections have 100,000, and one intersection counts one test and the pairs of faces whose boxes meet. Above one of them the query gives
   `E-CHECK-WORK-LIMIT` and no order. The limits give about five seconds at most on the PC of the project for the hinge box. The travel
   of a slider keeps its way, its count and its limit `ExactSweep.SweepLimit`.
5. **One calculation for a pair.** The move of a past q along `+x` is the move of q past a along `-x`. The query calculates it one time.

The rule of the prism of ADR-0283 looks first if the column shares a volume with the other body and the prism does not. Then the rule does not apply, and
no intersection is made. The answer is the same as before.

## Alternatives rejected

- **A higher limit alone.** Sixty million tests are more than ten minutes on the PC.
- **No event for an edge between two tiles of one plane.** Measured on box 1, on the rounds and on the hinge box, this rule removed nothing after item 1.
- **Doubles for the entry too.** A word would depend on a rounding. The boxes only choose what the exact numbers test.
- **The stop at the entry with no look.** A layer that only the rounding makes would stop a lid that slides (ADR-0305 item 6).
- **A lid with no catch, so that box 1 says "complete" now.** The catch must bend, and row B5.5 judges it. Until then the order says "fail" for the lid.

## Consequences

**Good:** the sharp box 1, the box with rounds and the hinge box with 13 bodies get an answer. The search was about 24 times faster than the first way on small
random bodies, with the same words. On bodies moved by 1e-16 to 1e-10 mm, a layer of rounding can stop a move that was free before (3 of 9,000 stops). The reverse
did not occur.

**Bad:** the check of the hinge box takes four to seven seconds on a loaded PC. The query now says "fail" for the good box 1, because a stiff catch stops its lid,
until row B5.5. It says "fail" for the good hinge box, because its pin is pressed in, until row B5.8. Before, the query said nothing for them.
A distance of a stop can differ from the first way by about 2e-11 mm, to either side.

## History

- 2026-12-25 · TASK-1217 · Written.
