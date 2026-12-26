---
id: 0834
title: A project keeps the drawn path of a wire, and its length is the length of the wire
status: Accepted
topic: Contracts, calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0813']
amended-by: []
enforced-by: Design.Tests/Wiring/WireClearanceTests.cs
notes: Rows S5.13 and S5.14, TASK-1669 and TASK-1670. `Design.Tests/Wiring/WirePathTests.cs` holds items 1 to 4. It adds one record to Design.Contracts, so another agent reviews it (ADR-0289).
---

# ADR-0834 — The path of a wire

## Context

A person typed the length of each wire. A drawn path gives this length, and a check can say if the wire passes (cases 32 to 34 of `electronique`, sheet 4.12).

## Decision

1. **Record.** `WirePathRecord` has the wires (`ConnectionIds`: the id of a wire, or the id of a cable), the points, the bend radius and the slack. A point has the origin id of a body, its place in the
   frame of this body, and says if a clamp holds the wire there. A path is a line. It is not a solid, and no export has it.
2. **Commands.** `SetWirePath` makes or replaces the path of its wires. All of them join the same two components. Two pins that touch have no path. A corner with no room for its arc is refused.
   A new path for only some of the wires of a path is refused, because the others would lose it.
   `RemoveWirePath` removes a path. A path leaves with its last wire, and the answer names it.
3. **Follow.** A point is in the frame of a body, so it follows each new place of the body. A step that moves the shape in its body, or that puts the body in another one, moves the
   point in the same step, so one Undo reverses both. When a body is absent, its point stays in the record and the length is not known.
4. **Length.** Straight parts, with an arc at each corner. The radius is the typed one, then `bendRadius` of the sheet, then 10 times the diameter; the largest one of the wires counts. The length to
   cut adds 10 mm at each end, or the typed slack, and goes up to the next 5 mm. `CheckElectric` takes this length and not the typed one, also when nobody knows it. A cable was bought
   with its length, so the longer of its two lengths counts.
5. **Clearance.** `CheckWirePath` measures from the line to each body. An arc is cut in parts of at most 11.25 degrees, and 0.00482 of its radius is taken away. A body in the wire is
   `refused`. A round face or an arc that can be in the wire is `depends`. A contact is permitted. A body with no closed shape near the wire is `not-verified`.
6. **The two parts of the wire.** The line must start in its plug and go straight out of it. From there, the shape of its own part is rough, so a contact is `depends`. An outer edge that turns by more
   than 45 degrees, or the tip of a cone, nearer than one diameter, is `depends`. So is a cable that is shorter than the line, or that has no typed length. A typed bend radius below the one of item 4 is `depends`.
7. **The plug goes along the wire.** One of the two plugs must pass along the whole line, or along a line beside it with a sideways move of the wire. Near an arc, a ball around the plug must pass.
   If not, the word is `depends`, and never `refused`: another way can exist. The reason is `wire-then-plug` when a person can mount the plug after.

## Consequences

- An old project opens with the same design. A project with no path keeps the key of its electric check.
- "Good" does not say that a hand can put the wire there. Other wires are not in the check.
- An app before this decision does not open a project with a path.

## Alternatives

- **The points in the frame of the project.** Rejected: a part that moves would leave its wire behind.

## History

- 2026-12-26 · TASK-1669 · Written during the run (ADR-0289). TASK-1670 added items 5 to 7.
