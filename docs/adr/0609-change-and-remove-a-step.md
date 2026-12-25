---
id: 0609
title: Change a chamfer or a round, and remove a step
status: Accepted
topic: Geometry, commands
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0054', '0245', '0265']
amended-by: []
affects:
  - Design.Core/Commands/EdgeCutChange.cs
  - Design.Core/Commands/FaceReaders.cs
  - Design.Core/Commands/PrimitiveSize.cs
  - Design.Core/Commands/RemoveFeatureCommand.cs
  - Design.Core/Commands/RemoveFeatureCommandHandler.cs
  - Design.Core/Commands/SetChamferCommand.cs
  - Design.Core/Commands/SetChamferCommandHandler.cs
  - Design.Core/Commands/SetRoundCommand.cs
  - Design.Core/Commands/SetRoundCommandHandler.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/Regeneration.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Queries/CutMass.cs
  - Design.Core/Queries/GetFeaturesQuery.cs
  - Design.Core/Queries/GetFeaturesQueryHandler.cs
  - Design.Core/Queries/HiddenParts.cs
  - Design.Core/ShapeSteps/**
  - Design.Core/Sketch/FeatureGraph.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Features/ShapeStepTests.cs
  - Design.Tests/Rounds/EditTests.cs
enforced-by: Design.Tests/Rounds/EditTests.cs
notes: Row B3.5, TASK-1214. Three new commands, so no old project changes. No change of Design.Contracts.
---

# ADR-0609 — Change a chamfer or a round, and remove a step

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`ChamferEdges` and `RoundEdges` cut edges (ADR-0301, ADR-0304). Nobody can change the size or the list of the edges after the command, and only an undo takes a
step away. The window of B3.4 adds or takes out one edge with one tap. A repeat needs the same removal (B6.3). The answers were written before the code
(`Design.Tests/Rounds/Cases/edits.json`).

## Decision

1. **The change.** `SetChamfer` takes `chamferId`, `edges` and `size`. `SetRound` takes `roundId`, `edges` and `radius`. Each command holds the whole new state
   of the step, so a tap that adds one edge sends the full list. The new state obeys each law of the first command, on the body before the step. A state that cannot be is
   refused with the code and the reason of the first command, and the step keeps its edges and its size. An empty list is refused: `RemoveFeature` does this work.
2. **The query (amends ADR-0054 item 5 and ADR-0245 item 6).** `GetFeatures` gives in `values` the size in effect of a chamfer (`size`) and of a round (`radius`).
   The new field `edges` gives the edges in effect of these two steps, and null for each other one. A client reads the list there before it changes one edge.
3. **The removal.** `RemoveFeature` takes `featureId`. The step stays in the history and adds nothing, and its state in `GetFeatures` is `removed`. The body keeps its
   identifier. The later steps run again on the body without the step. A step can leave when it changes the form of one body in its place: `Hole`,
   `ChamferEdges`, `RoundEdges`, `RepeatShape` and `HollowBody`. The class of the step says so (`ShapeStep.Removable`), so a new step has its answer in its class. A removed
   step is not in effect: a second removal and a change of it give `E-FEATURE-NOT-FOUND`. An undo gives the step again.
4. **A step that others read.** `E-FEATURE-NOT-REMOVABLE` refuses the removal, and its message names the reader, in these conditions:
   - a live step names a face of the feature, for example a `Hole` on the floor of a `HollowBody`;
   - a joint, a screw, a fit or a requirement names a face of the feature.

   Without the refusal, the reader would point at nothing. The same code refuses a step that makes a body (`RemoveBody` does this work), a move, a step of two
   bodies and a copy. A later step that reads no face of the feature does not stop the removal. The refusal looks at the name only. So it also stops for a reader
   on a body of `MakeIndependent`, which keeps its own copy of the face.
   `SetChamfer` and `SetRound` obey the same rule for one edge. When a joint, a screw, a fit or a requirement names the face of an edge that leaves the list, or the ball of
   a corner that opens, the change is refused with the same code. A record has no fault that says that its face is gone. A later step has one, so item 5 applies to it.
   A name that is no face of the step before the change loses nothing, so it stops no change. When the body lost an edge of the step, the faces of the step are not
   known. Then each name with an item that the new list does not make stops the change.
5. **A later step that cannot follow (extends ADR-0245 items 3 and 5).** The three commands use the rebuild of `SetBoxSize`. When a later step fails, the command applies, the body
   keeps its last solid and gets its fault. So no removal hides a fault, and no word of a check comes from an old form. The codes are those of `SetExtrudeDistance`:
   `E-FEATURE-ID-IN-USE`, `E-FEATURE-NOT-FOUND` and `W-FEATURE-REBUILD-FAILED`, because the codes of the family `FEATURE-SIZE` name a box and a cylinder.
6. **The repair.** A step that a new size made impossible accepts a smaller size, fewer edges, or its removal. When an earlier step has the fault and the
   body before the step does not exist, `SetChamfer` and `SetRound` refuse with `E-GEOM-FACES-FAILED`, and the message says to repair the earlier step first. `RemoveFeature` still applies.
7. **A step after `MakeIndependent` (extends ADR-0265 item 2).** Before this decision, no edit could rebuild a body after a `MakeIndependent` step: the body got a fault. Now
   the rebuild makes the solid of the state before that step again: the sketches, the frames, the distances, the sizes and the removed steps of that time. An edit of the
   source does not change this solid. So a chamfer on such a body changes and leaves as on each other body, and `SetBoxSize` of a tool on it works too.

## Alternatives rejected

- **A command that adds one edge and a command that takes one edge out.** Two more commands, and a replay must then add up the taps to find the list.
- **A removal that takes the readers with it.** One command would then remove a screw or a requirement with no word to the person.
- **A removal that leaves each reader with a fault.** The body then keeps its last solid, which still shows the removed step. The person asked for the
  opposite, and only an undo repairs it.
- **An empty list of edges as a removal.** Two ways for one act, and the list of a removed step has no meaning.
- **A command that changes a removed step back.** An undo does this work now. A command can come later, and no saved form stops it.

## Consequences

**Good:** the size, the edges and the presence of a step can change at any time, and the later steps follow. B6.3 removes a repeat with no new command.

**Bad:** two radii at one corner stay impossible, as in ADR-0304. A person must remove the reader first, one at a time, because the message names one reader.
The list of the steps in the window of today shows a removed step as each other step. B3.4 and B2.18 bring the window.

## History

- 2026-12-25 · TASK-1214 · Written.
- 2026-12-25 · TASK-1219 · ADR-0606 item 11 uses the rule of item 4 for a face that a new row of ribs takes out. No item changes.
