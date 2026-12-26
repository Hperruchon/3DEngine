---
id: 0620
title: A lid can turn on a bought pin, and a pressed pin does not stop a move along its axis
status: Accepted
topic: Contracts, geometry, assembly
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0200', '0616']
amended-by: []
affects:
  - Design.Core/Queries/PressedPins.cs
  - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
  - Design.Core/Queries/CheckFitsQueryHandler.cs
  - Design.Core/Commands/CutForLidCommand.cs
  - Design.Core/Commands/CutForLidCommandHandler.cs
  - Design.Core/Commands/CreateLidCommandHandler.cs
  - Design.Core/Commands/SetLidCommand.cs
  - Design.Core/Commands/SetLidCommandHandler.cs
  - Design.Core/ShapeSteps/HingeShape.cs
  - Design.Core/ShapeSteps/LidPair.cs
  - Design.Core/ShapeSteps/LidShape.cs
  - Design.Core/ShapeSteps/LidArms.cs
  - Design.Core/ShapeSteps/LidCutStep.cs
  - Design.Core/ShapeSteps/LidStep.cs
  - Design.Tests/Lids/HingeTests.cs
  - Design.Tests/Queries/PressedPinTests.cs
enforced-by: Design.Tests/Lids/HingeTests.cs
notes: Row B5.8, TASK-1645. It adds seven optional fields to two commands, and five fields of the slide become optional. No new kind of record and no new code.
---

# ADR-0620 — A lid can turn on a bought pin, and a pressed pin does not stop a move along its axis

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CutForLid` made one kind of lid, the lid that slides. `docs/design/annex.md`, section 9, asks for the hinge box: a box, a lid and a bought pin of 3 mm that is
pressed into the box. The pin is larger than its hole, so the two solids overlap. `CheckAssemblyOrder` said that this good box is stuck.

## Decision

1. **A pressed pin (amends ADR-0200 item 3).** A pair of round faces with the function `press` does not stop a move along its axis, when the check of the functions gives
   the drawn tightening as in its range. The axis must be an axis of the Document. The pair stops each other move. A pair with no function, with another function or with
   a wrong tightening keeps its overlap, and it stops each move.
2. **The pin at the size of the hole.** For this move the hole gets the size of the pin, and only on the length of its own wall. A head, a closed end, the material
   between two knuckles and each other hole keep their size. The facets of a round face need a space of 0.5 % around the pin. When the pin has a head, or the hole a smaller
   edge, inside this space, the hole stays closed and the pin is stuck.
3. **The kind `hinge` (amends ADR-0616 item 1).** `CutForLid` and `SetLid` take `pinDiameter`, `pinLength`, `knuckleDiameter`, `knuckleWidth`, `knuckleCount`, `lidHeight` and
   `wall`. The five sizes of the slide become optional. Each kind needs its own sizes, and a size of the other kind is refused. The body is a whole box, hollow or not. The box
   keeps its outside. The direction gives the side of the hinge. The lid is a cap of the same outside, and its difference of length goes to the side with no hinge.
4. **The axis.** It is at the height of the rim, at the radius of a knuckle plus 0.5 mm from the side of the box. An arm at 45 degrees holds each knuckle, so it prints
   with no support.
5. **The two holes.** The sheet of a bought pin is the class h8. Each hole takes the middle of the range of its function for the middle of this pin. Both limits
   of the pin must also be in the range. For a pin of 3 mm the holes are 2.989 mm (`press`) and 3.113 mm (`turn-wide`). A wall of less than 1.2 mm around a hole is refused.
6. **The knuckles.** The count is odd, 3 or more, and the box has one more than the lid. The box has the typed width. The lid fills the slots less the gap of the function.
7. **The names.** The faces of the hinge have the identifier of the cut in the box, and of the lid in the lid: `slope`, `round`, `flat`, `hole`, and `knuckleN-` and `knuckleN+`
   for the ends. The round faces are known as cylinders, so `AddFit` and `CheckFits` read them. A new size changes no name.

The pin is a body that the person adds. The functions and the joint are commands that the agent or the card sends after the lid.

## Alternatives rejected

- **Make the pin smaller.** A smaller pin has a smaller head, and it goes through each other tight hole. A stuck pin would then be free.
- **Each pair with `press` leaves in each direction.** The pin would go through the side of the knuckle.
- **One command for each kind of lid.** The command and its record exist, and a second pair of commands repeats their rules.
- **A pin that the hinge makes.** The person buys the pin, and a change of the lid would then remove a body with its own functions.

## Consequences

Good:

- The good hinge box has a complete order, and it turns from 0 to 110 degrees with no contact.
- A pin between two closed ends is refused, and the answer names the pin.
- An old project has no new field, so it opens with the same design and the same bytes.

Bad:

- The hole of the box cannot be the parent of a joint, because the kernel gives no axis to a round face that a later step makes. The pin is the parent.
- The check does not say how strong the pin holds, and no check says that the weight keeps the lid closed (row B11.15).
- A pin with a head less than about 1 % larger than itself is stuck, also when it can leave on the other side.
- A pin whose axis is not an axis of the Document keeps its overlap, and it is "stuck".

## History

- 2026-12-26 · TASK-1645 · Accepted. Amends ADR-0200 item 3 and ADR-0616 item 1.
