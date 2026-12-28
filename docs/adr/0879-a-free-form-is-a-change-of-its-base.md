---
id: 0879
title: A free form is a change of the step that makes its base
status: Amended
topic: Contracts, geometry, free form
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0028']
amended-by: ['0891']
enforced-by: Design.Tests/FreeForm/FreeFormCommandTests.cs
notes: TASK-1740. Amends ADR-0028 item 6 - a free form changes the kind of its body.
---

# ADR-0879 — A free form is a change of the step that makes its base

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context
A box or a cylinder must become a smooth form that a person pulls (`docs/design/sheets/forme-libre.md`, sections 3.3 and 8).
The saved file must keep each old project as it is. A skin that crosses itself must never look like a good body.

## Decision
1. Four commands exist: `FreeBase`, `UnfreeBase`, `MoveCagePoints` and `SetCageCrease`. They edit the step that made the base, as `SetBoxSize` does.
   The body keeps its identifier. `GetCage` reads the cage.
2. The log is the only record. It holds the counts of cells, the movements in mm, the mirror and the creases. The cage and the skin
   are calculated from it. The saved file has no new field, and no command stores an angle or a triangle.
3. The number of a point is its place in the start grid. This numbering, rule R1 and the order of the sums do not change after the first saved log.
4. The counts never change with the size. A movement is an offset from the start place, so it stays after a new size.
5. A free body has the kind of a mesh. This amends ADR-0028 item 6: `FreeBase` and `UnfreeBase` change the kind of the body.
6. A command is refused when the skin has a part with no area, crosses or touches itself, or holds no volume. The test of a pair of triangles
   uses a separating plane. If the plane does not decide, exact arithmetic decides. If the work limit stops the test, the command is refused as "not verified".
7. A new size that spoils the skin is accepted. The body keeps its last good form and shows a fault, as each other step does.
8. Only a box or a cylinder that no later shape step uses becomes free. A datum, a joint, a fit, an instance or a strength question
   can use it: it then has a fault or says "not verified". Each exact step after it is refused with the reason until B9.4.
9. No check gives "good" for a free body. It gives "not verified" or an error with the reason until B9.5.

## Consequences
- `UnfreeBase` forgets the cage. An undo gives it back.
- The event `body.changed` does not give the new kind. The window of B9.6 must read the body again.
- A free body stops the zone checks of a project also when it is far from the zone. This is safe, and B9.5 can make it more exact.
- The kernel gets no new surface.
- Refused: a record of the cage in the Document. It would add a second truth beside the log, and a new part of the saved file.
