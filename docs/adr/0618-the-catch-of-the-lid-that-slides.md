---
id: 0618
title: A lid that slides can have two arms that catch, and only a hook and its bump may overlap on the way
status: Accepted
topic: Contracts, geometry, assembly
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0200', '0239']
amended-by: []
affects:
  - Design.Core/Commands/CutForLidCommand.cs
  - Design.Core/Commands/CutForLidCommandHandler.cs
  - Design.Core/Commands/SetLidCommand.cs
  - Design.Core/Commands/SetLidCommandHandler.cs
  - Design.Core/ShapeSteps/LidArms.cs
  - Design.Core/ShapeSteps/LidShape.cs
  - Design.Core/ShapeSteps/LidCutStep.cs
  - Design.Core/ShapeSteps/LidStep.cs
  - Design.Core/ShapeSteps/ShapeStep.cs
  - Design.Core/Queries/LidCatch.cs
  - Design.Core/Queries/CheckTravelQuery.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Design.Core/Queries/CheckAssemblyOrderQuery.cs
  - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
  - Client.App/Texts/LidTexts.cs
  - Design.Tests/Lids/LidCatchTests.cs
enforced-by: Design.Tests/Lids/LidCatchTests.cs
notes: Row B5.5, TASK-1229. It adds nine optional fields to two commands and one optional field to two answers. No old project changes.
---

# ADR-0618 — A lid that slides can have two arms that catch, and only a hook and its bump may overlap on the way

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The lid of ADR-0616 slides out when the box turns over. `docs/design/objects.md`, section 3.2, gives the catch: two side arms in the lid, and one bump on each side of the
groove. The arms bend when the lid passes. The checks move rigid bodies, so they said that this lid is stuck.

## Decision

1. **The fields.** `CutForLid` and `SetLid` get `catch` (`none` or `arms`) and eight sizes: `armLength`, `armWidth`, `slitWidth`, `hookLength`, `notchLength`, `notchDepth`,
   `bumpHeight` and `bumpCrest`. An absent `catch` is `none`. It writes nothing, and the design is the one of ADR-0616. The eight sizes are required with `arms` and refused
   with `none`.
2. **The lid.** From the inner end of the lid, each arm has its hook, its notch and its length. The slit is on the inner side of the arm and ends in a round with the width of
   the arm. `arms` also makes the notch for the finger, 10 by 20 by 0.8 mm, at 2.4 mm from the front. Its sizes are fixed.
3. **The box.** Each bump is a part of the wall that the groove leaves, with a slope of 45 degrees on two sides. It is in the middle of the notch of the closed lid. The wall
   behind the bump keeps its thickness.
4. **The refusals.** A bump with no hook, and arms with no slit (the fault K-B), get `E-LID-INVALID` with the reason. `E-LID-NO-ROOM` refuses an arm (measured at the notch), a hook or a
   plate under the finger under 1.2 mm, a slit narrower than the bump and 0.6 mm, a bump that does not fit in its notch, and a lid with no room for the arms or for the finger.
5. **The names.** The faces of the bumps have the identifier of the cut, `bump+y/crest` for example. The faces of the slits, of the notches and of the finger have the
   identifier of the lid.
6. **The checks.** This amends ADR-0239 item 2 and ADR-0200 item 3. When a lid with a catch goes along its own way, `CheckTravel` and `CheckAssemblyOrder` do this:
   - The lid with its slits filled goes against the box without its two bumps, and against each other body.
   - The lid without one hook goes against the bump of this hook.
   - Only the hook and its own bump are left out. Their overlap is measured alone, on the two real solids, in the place where they are. It must be at most 1.125 mm.
   - The answer gives `catches`: for each hook, the length before the touch and the depth of the overlap.
7. **No catch in doubt.** The checks use the drawn, rigid bodies when one of these is true: an overlap is over 1.125 mm; another step adds material in the place of an arm or
   of its slit; a body that goes with the lid (by a group or by fixed joints) is in this place or touches the arm; or the hook and the bump overlap at the start or at the end. Then the bump stops the lid. In the order of
   assembly, each other body in this place at the start has the same effect, even one that can leave first. A copy or a mirror of a lid or of its box has no catch for the
   checks, so its bump stops it too.
8. **The words.** `free` and `pass` with `catches` say that the shape lets the lid pass. They do not say that the arms hold the lid or stay whole. That is the row B5.6. It must
   read the real solid of the arm, which another step can cut, and it must say that the catch holds nothing when fewer than two hooks touch their bump. The card says that a
   lid with no catch can fall.

## Alternatives rejected

- **The pair of the lid and the box is left out of the overlap.** Then each other overlap of the two bodies is hidden too.
- **Bent arms in the travel.** The checks have no bent shape. The law of the bar in B5.6 gives the stretch.
- **A tongue in the front or a clip.** `docs/design/objects.md`, section 2, calculates them again and refuses them.
- **A code for a catch over 1.125 mm.** The overlap depends on the place of the lid, so the travel gives it.

## Consequences

Good:

- A moved hook, a second part at the same place and a filled slit are still a contact, with the place.
- A longer box keeps the arms, the hooks and the bumps in line.

Bad:

- Two slits, each 57 mm long and 1.6 mm wide in box 1, are visible, and a small part can fall through them.
- The arms are along the way of a slide only. The rim has its own row (B5.13).
- The order of assembly can say "stuck" for a lid whose arm is held by a part that can leave first.
- A lid that turns, a joint that is not a slider, or a copy of the lid and its box gets no catch.

## History

- 2026-12-26 · TASK-1229 · Accepted. Amends ADR-0200 item 3 and ADR-0239 item 2.
