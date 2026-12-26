---
id: 0313
title: The size of a cone and of a sphere
status: Accepted
topic: Feature graph, window
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0245']
amended-by: []
enforced-by: Design.Tests/Commands/PrimitiveSizeTests.cs
notes: Row B2.16.
---

# ADR-0313 — The size of a cone and of a sphere

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0245 gives a new size to a box and to a cylinder. A cone and a sphere kept the size of their create. To change one, a person
had to remove it and each step after it.

## Decision

1. Two commands change the size. `SetConeSize` has `coneId`, `radius` and `height`. `SetSphereSize` has `sphereId` and `radius`.
   They follow items 2, 3 and 5 of ADR-0245, with the same codes: the identifiers, the undo, the rebuild and its fault.
2. The history gives `values` for a cone and for a sphere. The window, the field for an order and the agent read them there.
3. A rebuild makes the mesh again with the function that the create uses. So the changed body is equal to a new body of that size.
4. The window shows the diameter, as for a cylinder (ADR-0245 item 7).

## Alternatives considered

- **One command for each shape with a radius.** Rejected: a sphere has no height, so a field would have no meaning.
- **Scale the present mesh.** Rejected: a scale adds a rounding at each edit, and the result would depend on the edits before.

## Consequences

- An old project opens with the same design: no saved command changes.
- A torus keeps the size of its create. A drag of a face changes no cone and no sphere.
