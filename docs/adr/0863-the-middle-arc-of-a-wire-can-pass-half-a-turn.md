---
id: 0863
title: The middle arc of a wire can turn by more than half a turn
status: Accepted
topic: Calculation, queries
date: 2026-12-27
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Electric/MovingWireTests.cs
notes: TASK-1714, R-0715. The owner can change item 1 later.
---

# ADR-0863 — The middle arc of a wire can turn by more than half a turn

## Context
`CheckWireMotion` says "good" when a shape of arcs exists with a radius of at least two times the limit of the wire.
The search missed true shapes. For clamps at (0, -40) and (40, 0), the second one turned by 90 degrees, and 95 mm of wire, it found 1.4 mm.
The best radius is 22.05 mm, and its middle arc turns by more than half a turn.

## Decision
1. The search has one more family: three arcs whose middle arc turns by half a turn to 300 degrees. The end arcs turn by at most half a turn.
2. In this family, the end centers are at least two radii apart. A nearer pair makes a wire that crosses itself.
   In each family, a wire that crosses itself is no proof of "good". The proof of a travel shows that the parts stay apart at each angle.
   The shown radius and the word "refused" do not test the crossing. For "refused", a crossing shape can only remove a refusal.
3. A turn below zero is no shape. Before, the code read it as almost a full turn.
4. The search looks on both sides of the place where the length turns. It also looks for the radius of a shape with no end part.
5. The proof of a travel goes down to parts of a quarter of a degree, not of half a degree.

## Reason
The factor of two between these arcs and the natural shape of the wire holds with the new family. In 2454 random shapes, the worst factor was 1.631.
This is a measurement and not a mathematical proof, as before (section 4.15 of the sheet).

## Consequences
- Some answers "it depends" become "good": 364 good travels before and 580 now, in 1600 random ones. No good one has only crossing shapes.
- The proof loses about 46 of these travels that have a shape with no crossing. They stay "it depends", because the parts come near each other.
- One travel takes about 20 ms in place of 15 ms. One search takes 1.4 ms in place of 2.4 ms.
- A travel that is good with no reserve at one angle stays "it depends".

## Other choice
Name the case in `docs/limits.md` and keep "it depends". A good wire then has no right word.
