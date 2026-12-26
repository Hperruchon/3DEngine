---
id: 0831
title: A print has the stiffness of its layers, and an unknown print direction gives the worst answer
status: Accepted
topic: Calculation, strength
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Mechanics/Solids/LayersTests.cs
---

# ADR-0831 — A print has the stiffness of its layers, and an unknown print direction gives the worst answer

## Context

A print is less stiff and less strong through its layers (`docs/design/sheets/resistance.md`, sections B5 and B6). The person does not always
know how the part lies on the plate. A look at some directions can miss the worst one.

## Decision

1. A known direction uses the nine numbers of the material, turned into the frame of the part. Numbers that no material can have are refused.
2. An unknown direction uses the softest even material: it gives way at least as much as the print under each stress and in each direction.
   So the loads do at least the work of the worst direction. This is no proof for the movement of each single point.
3. The strength is a part of 1, and the largest of two numbers: the stress against the strength in the layer, and the pull through the layers with the slip
   between them. The squares of the last two are added. A push through the layers counts as a pull. Both choices are on the careful side.
4. With an unknown direction, the strength uses the exact largest value over all directions, in closed form.
5. A strength that nobody knows or confirmed gives no number, thus never "good". The factor 0.66 of section B6 applies, except to a strength that the
   person typed or measured on his own object.

## Consequences

**Good:** the answer does not depend on a list of directions. An even material keeps its old numbers.

**Bad:** an unknown direction makes a part 2 to 5 % softer than its worst direction. A part that is only pushed gets a use that is too high.
The stresses of the softest material are not the stresses of the print, and row S8.10 must say so on the card.

**Next:** S8.10 takes the numbers from the library and gives the word.
