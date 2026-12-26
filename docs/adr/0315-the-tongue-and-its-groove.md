---
id: 0315
title: The tongue and its groove
status: Accepted
topic: Contracts, geometry, commands
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Lids/TongueTests.cs
notes: Row B5.12, TASK-0693. It adds three commands. No old project changes, and no change of Design.Contracts.
---

# ADR-0315 — The tongue and its groove

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Two printed parts need a tongue and a groove to stay in line. A person can draw them, but the drawing does not follow a new size. A second agent wrote the volumes and the gaps before the
code (`Design.Tests/Lids/Cases/tongue.json`).

## Decision

1. **Two steps.** `AddTongue` records `bodyId`, `edges`, `thickness` and `height`. `CutTongueGroove` records `tongueId`, `bodyId` and `gapFunction`, and it reads the sizes from the
   tongue. `SetTongue` records `tongueId` and the two sizes. It checks each groove of the tongue before it changes something. A tongue whose body was moved, joined or removed takes no new groove.
2. **The edges.** Each edge is outer, straight, square and along an axis of the body. The edges have one common plane, the rim. For one edge, the rim is the narrower of its two faces.
3. **The place.** The tongue starts at the chosen edge and goes over the wall by its thickness. Two edges that meet close the corner.
4. **The foot.** The tongue needs 0.8 mm of full material under it, and free space above the rim.
5. **The gap.** It is the middle of the range of the function in the table of the gaps, for the size of the opening. Half goes to each side, and the top gets the larger half. The record
   holds the function and not the number, so the gap follows the size.
6. **The other part.** It touches the tongue in its closed place and does not go into the wall under it. It can be turned in quarters.
7. **The least wall.** 0.8 mm of material stays beside the groove and above the whole tongue. A side with no material at all is an open groove, which is permitted; an open top is refused. The message of a
   refusal holds the place in the frame of the Document. A later size that breaks this law gives the step a fault with the same message.
   `SetTongue` also judges the two parts after their later cuts, moves, unions and intersections, in their present place, and it refuses a groove that a later union fills. A step that the check cannot follow, for example a part that cuts another body, or a joined mirror with a change after it, gives the warning
   `W-TONGUE-NOT-JUDGED`: the size is stored, and the card says "not verified" and not "good". A stored command opens without this judgement, so each old project opens as before. A cut that comes after the groove or the tongue gets no judgement itself: its author is not stopped.
8. **The shared step.** The two steps add or cut blocks with the exact kernel. The faces of the groove carry the names of the faces of the tongue that they receive.

## Alternatives considered

- **One command for the two parts.** A tongue with no groove, or two grooves, would need another command. One undo unit already removes the two.
- **A gap as a number in the record.** It would not follow a longer box, and « le jeu » would be right for the first size only.
- **Round and sloped edges.** The thickness of the wall has no simple exact measure there. The app refuses them.

## Consequences

**Good:** the tongue and the groove follow each size of the box. No old file changes.

**Bad:** a tongue is not removable in the middle of the history. The thickness across a corner of the groove is not measured. A version of the app before this row refuses a file that holds one of these commands.

## History

- 2026-12-26 · TASK-0693 · Written.
- 2026-12-26 · TASK-1704 · Item 7: the judgement goes through moves and unions, and a step that it cannot follow gives a warning (finding E308).
