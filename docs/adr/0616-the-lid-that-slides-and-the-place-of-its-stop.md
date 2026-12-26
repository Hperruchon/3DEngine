---
id: 0616
title: The lid that slides is made from its box, and the travel gives the place of its stop
status: Amended
topic: Contracts, geometry, assembly
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0239']
amended-by: ['0620']
affects:
  - Design.Core/Commands/CutForLidCommand.cs
  - Design.Core/Commands/RemoveFeatureCommandHandler.cs
  - Design.Core/Commands/CutForLidCommandHandler.cs
  - Design.Core/Commands/CreateLidCommand.cs
  - Design.Core/Commands/CreateLidCommandHandler.cs
  - Design.Core/Commands/SetLidCommand.cs
  - Design.Core/Commands/SetLidCommandHandler.cs
  - Design.Core/ShapeSteps/LidShape.cs
  - Design.Core/ShapeSteps/LidPair.cs
  - Design.Core/ShapeSteps/LidCutStep.cs
  - Design.Core/ShapeSteps/LidStep.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Features/Regeneration.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Queries/GetFeaturesQuery.cs
  - Design.Core/ShapeSteps/HollowShape.cs
  - Design.Core/ShapeSteps/ShapeStep.cs
  - Design.Tests/Lids/LidTests.cs
enforced-by: Design.Tests/Lids/LidTests.cs
notes: Row B5.2, TASK-1225. It adds three commands. No old project changes.
---

# ADR-0616 — The lid that slides is made from its box, and the travel gives the place of its stop

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A box and its lid were two drawn parts. When the box became longer, each part and each gap had to be drawn again. `docs/design/registry.md` gives the names of three
commands for a lid. `CheckTravel` gave the first sample with an overlap, so the place of a stop was right to 1 mm only (ADR-0239 item 2).

## Decision

1. **`CutForLid` (amended by ADR-0620 item 3: the kind `hinge`).** One step makes the walls, the groove and the opening of the lid. It consumes the body. It stores the inputs only: the kind, the open face, the direction
   in the frame of the body, five sizes, the function of the gap, and two optional differences. Only the kind `slide` exists. A later row adds its kind and its optional fields.
2. **The shape.** The body must be a whole box that `HollowBody` made hollow with one open face, with no other step than moves. The space and the floor stay. `wallSide`
   replaces the thickness of the side walls, and the groove and the lip make the box higher. So a larger size makes the outside larger. The step takes three boxes away from
   one block: the space, the groove and the opening. It uses only the boolean and the box of `docs/limits.md`, and exact rational numbers.
3. **The names and the refusals.** A face that stays on its plane keeps its name. Each other face has the identifier of the cut: `+x` to `-z`, `groove±x` to `groove±z`, and
   `opening±x` to `opening±z`. So a new size changes no name. `E-LID-INVALID` refuses a wrong body or a wrong value. `E-LID-NO-ROOM` refuses sizes with no gap, no wall, or
   a lid that falls through. `E-LID-NOT-FOUND` refuses an absent cut, or a box that a later step moved, joined or removed.
4. **`CreateLid`.** The lid is a body of its own. It consumes nothing and reads the cut. It goes from the end of the groove to the front face of the box. Its width is the groove
   less the middle of the range of the function. It lies on the floor of the groove, in the middle.
5. **The lid follows.** A step can read the numbers of a step that is not its operand (`ShapeStep.Reads`). When the box or the cut changes, the rebuild makes the lid again. The
   joint of the lid names a face on both sides, `groove-x` and `-x`. A joint `asPlaced` stores fixed numbers for the child, and the lid would leave its place. The limits of
   the joint do not change.
6. **`SetLid`.** It gives each value of the cut again. A refused value changes nothing. `E-FEATURE-NOT-REMOVABLE` refuses a new value that takes out a face that a
   joint, a fit or a requirement names. `GetFeatures` gives the values in effect.
7. **The place of the stop.** This amends ADR-0239 item 2. When a sample has an overlap, the travel halves the step before it, down to 0.0001 mm. It gives the end of the last
   half that has the overlap. In a half, each overlap of the pair counts, because a stop starts with no thickness. When the clear sample already shares a thin layer, only an
   overlap thicker than the global length value counts. A thin overlap whose mean thickness does not grow in the next 0.05 mm is a layer too, and the search goes on after it. The words `free` and `contact` never come from the halving, and `samples` does not
   count it. The place of the first contact of the sweep is the last sample, so an overlap just before it is found.

## Alternatives rejected

- **One command for the cut, the lid, the gaps and the joint.** The person could not change one of them alone. One undo of the group already removes all.
- **A lid that is a copy of numbers.** It does not follow the box.
- **A box with rounds or holes.** The faces and the names of the groove then depend on each round. The order "lid first" gives the same box.
- **An exact first overlap for a joint pair.** Its faces touch along the way, and the sweep of ADR-0196 takes that contact as an event.

## Consequences

Good:

- One new length changes the box, the lid and the joint, and the gap stays.
- A lid that stops at half is refused with the place, to 0.001 mm.

Bad:

- An overlap that starts and ends between two samples, at most 1 mm apart, is still not found.
- With a thin layer along the way, the place can be wrong: up to 0.05 mm early when the stop comes just after the start of the layer, and late with a large layer. The kernel
  gives the mean thickness of the whole overlap, so a layer of 20 mm by 22 mm and a stop of 2 mm by 2 mm gave 0.58 mm. The place is never later than the sample that found it.
- The upper limit of the joint must be changed by hand after a longer box.

## History

- 2026-12-25 · TASK-1225 · Accepted. Amends ADR-0239 item 2.
- 2026-12-26 · TASK-1645 · ADR-0620 amends item 1: the kind `hinge` with its seven sizes, and the five sizes of the slide are optional in the command.
