---
id: 0245
title: The size of a box or a cylinder, and the checks after its rebuild
status: Amended
topic: Feature graph, window, assembly
date: 2026-12-15
supersedes: []
superseded-by: []
amends: ['0054', '0229']
amended-by: ['0609']
affects:
  - Design.Core/Commands/SetBoxSizeCommand.cs
  - Design.Core/Commands/SetBoxSizeCommandHandler.cs
  - Design.Core/Commands/SetCylinderSizeCommand.cs
  - Design.Core/Commands/SetCylinderSizeCommandHandler.cs
  - Design.Core/Commands/PrimitiveSize.cs
  - Design.Core/Commands/CreateCylinderCommandHandler.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/Regeneration.cs
  - Design.Core/Sketch/FeatureGraph.cs
  - Design.Core/Queries/GetFeaturesQuery.cs
  - Design.Core/Queries/GetFeaturesQueryHandler.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Client.App/SizeNote.cs
  - Client.App/OverlapCheck.cs
  - Client.App/BodyActions.cs
  - Client.App/StepTexts.cs
  - Client.App/WindowDispatch.cs
  - Client.App/SessionScreen.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Fixed.cs
  - Client.App/Ui/WindowUi.Pad.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Window/WindowAction.cs
  - Design.Tests/Commands/PrimitiveSizeTests.cs
  - Client.App.Tests/PrimitiveSizeUiTests.cs
  - Design.Core/ShapeSteps/**
enforced-by: Design.Tests/Commands/PrimitiveSizeTests.cs
notes: P12. The owner answered four questions on 2026-12-15, each with the recommended option.
---

# ADR-0245 — The size of a box or a cylinder, and the checks after its rebuild

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P12 is the parametric loop of capability 3 of `e4ded768:docs/proposals/2026-11-12-assembly-with-ai.md`. Its acceptance: "A change of
the diameter of the collar of the knob rebuilds the part and runs the checks again, with no STL and no manual history". K10
found the edits that are missing: the size of a box and the size of a cylinder. Until this record, no command changed a box or
a cylinder after its create. The regeneration of ADR-0055 rebuilds a chain only after an edit of a sketch or of the distance of
an extrude (ADR-0037, ADR-0049).

The collar of the knob of the lamp (K10b, `Design.Tests/Assembly/LampSupportCase.cs`) is a cylinder of 12 mm that a `Rotate` and
a `Translate` move and two `Union` join to the shaft and to the head. So the collar is not a live body, and the history arc shows
at most six steps of a body (ADR-0104 item 1), so it can hide the collar.

On 2026-12-15 the owner said "Start P12" and answered four questions, each with the recommended option:

- **Q1 A.** Two commands, `SetBoxSize` and `SetCylinderSize`, as the fields of `CreateBox` and `CreateCylinder`. Each rebuilds
  the chain as `SetExtrudeDistance` does, and a rebuild that fails gives a fault and not a refusal. A cone, a sphere and a
  torus come later.
- **Q2 A.** The person reaches the box or the cylinder from a selected face: the face names the feature that made it, live or
  consumed. The ring gets "Size", and the pad shows the values of that feature.
- **Q3 A.** The checks of the assembly run again as before, after each change of the bodies (ADR-0229 item 3). After an edit of
  a size, the status line says what changed, for example "Size set · 1 new overlap" with the pair. Nothing new goes into the
  Document.
- **Q4 A.** The pad of a cylinder shows the diameter. The command records the radius, which is half of the diameter.

## Decision

1. **The commands (Q1 A).** `SetBoxSize { boxId: guid, sizeX: number, sizeY: number, sizeZ: number }` and `SetCylinderSize {
   cylinderId: guid, radius: number, height: number }`, schema version 1. Each length has the unit kind `length`. The output is
   the identifier of the box or of the cylinder, which is also the handle of its body. The command records numbers and no
   solid.
2. **The refusals.**
   - `E-GEOM-INVALID-PARAM`: a size that is not finite or not greater than zero, as `CreateBox` and `CreateCylinder` refuse it.
   - `E-FEATURE-SIZE-NOT-FOUND`: no `CreateBox` (for `SetBoxSize`) or `CreateCylinder` (for `SetCylinderSize`) in effect has
     the identifier. A box or a cylinder that a later command consumed is in effect. An undone create is not.
   - `E-FEATURE-SIZE-ID-IN-USE`: a live command has the identifier of a command that the log holds. The rebuild takes the
     identifier of its command for its keys, as for `SetExtrudeDistance` (ADR-0049 item 2). An open of a file and a replay of
     a log apply each entry.
3. **The size in effect and the rebuild.** The size of a box or of a cylinder is the size of the last `SetBoxSize` or
   `SetCylinderSize` in effect for it, else the size of its create. `FeatureList.Creator` gives the create with the size in
   effect, so each reader of a creator reads it: the solid of the owned kernel, the frame of a datum on a face, the curve of a
   side, the mass and the cut. The command runs the regeneration of ADR-0055 with the create after the edit. The box or the
   cylinder makes its solid again with the functions of its create handler, under the key of the step
   (`GeometryKeys.Derive`), and each step of its chain after it runs again: `Translate`, `Rotate`, `Subtract`, `Union`,
   `Intersect` and `Hole`, each in the placement of its step. The live body at the end of the chain takes the new key. The
   planes read the size after the edit, so a datum on a face of the box, and a sketch on that datum, follow the new size. Each
   extrude keeps its sketch and its distance in effect.
4. **The exception to the rule of a new command.** `CLAUDE.md` says that a new command changes no file outside
   `Design.Core/Commands/` and `Design.Core/Hosting/HandlerCatalog.cs` (ADR-0016). An edit of a creator also changes the
   readers of the creators: `FeatureList`, `FeatureGraph` (the graph of the state after an edit, `FeatureGraph.With`),
   `Regeneration` and `GetFeatures`. ADR-0076 item 6 gives the same kind of exception. No host names the command, and
   `DispatchSurfaceGateTests` does not change.
5. **A failure, an undo and a redo.** When a step of the chain fails, or the backend cannot make the box or the cylinder, the
   body at the end of the chain keeps its last solid and gets the fault `W-FEATURE-SIZE-REBUILD-FAILED`. The command applies; it
   is not refused. A later edit whose rebuild succeeds clears the fault. The step records the body records before and after,
   so an undo and a redo are a swap of records, as for `SetExtrudeDistance` (ADR-0049 item 6).
6. **The query (amends ADR-0054 item 5).** Each row of `GetFeatures` gains `values`: for a box, `sizeX`, `sizeY` and `sizeZ`;
   for a cylinder, `radius` and `height`; the size in effect, with the names of the parameters of the two commands. For each
   other feature it is null. A client that does not know the field reads the other fields as before.
7. **The window (Q2 A, Q4 A).** The host gives the selected face the box or the cylinder that made it, from the feature of its
   reference (`FaceLine.Primitive`); the kind of a feature never changes, so the host asks `GetFeatures` one time for each
   feature. When the selected face comes from a box or a cylinder, live or consumed, the ring of the selected body and the
   command line have "Set size", whose short text on the ring is "Size". A tap opens the pad with the size in effect: "x", "y"
   and "z" for a box; "diameter" and "height" for a cylinder. The apply of a cylinder sends half of the diameter as the radius.
   A rejection stays on the pad, as for the distance (ADR-0032 item 8). The text of the step is "Size = 12 x 22 x 32" or
   "Diameter = 20, height = 5".
8. **What the edit changed (Q3 A, amends ADR-0229 item 1).** The check of the overlaps keeps the pairs whose overlap is a fault,
   not only their count. When an edit of a size applies, the note of the edit (`SizeNote`) keeps the pairs of the last check that
   ended. When the first check that started after the edit ends, the status line gives, after the state, "Size set" and what
   changed: "1 new overlap: Knob and Bracket" (at most two pairs by name, then the count of the others), "1 overlap gone", or
   "no new overlap"; and "overlaps not checked" when that check did not end. The note stays until the next check ends. A check
   that did not end before the edit counts as no overlap. The note is presentation (ADR-0007): nothing enters the Document.
9. **Determinism.** The commands record numbers. The rebuild calls the same functions as the create handlers, and the window
   divides the diameter by 2, which is exact. Nothing that writes to the log calls a transcendental function.
10. **Saved files.** No field of an existing command changes. A file with the new commands does not open in an engine before
    v0.542, which does not know them.
11. **The codes.** The three codes of items 2 and 5 are in the subsystem `FEATURE`.
12. **Finding V247 (TASK-0558).** The turn of the pad "Turn" (ADR-0202 item 2) starts from the placement of the body in the
    session at the apply (`GetBodyInfo`), not from the placement that the scene took from the last event. So a `PlaceBody` of an
    agent that commits after the update of the scene is not written over. This task changes `WindowDispatch.cs`, the file of
    the finding.

## Consequences

- The collar of the knob gets a new diameter in one command, with no STL and no manual history, and the knob rebuilds. The
  check of the assembly then reads the new knob: a collar of 50 mm overlaps the plate of the bracket.
- A cone, a sphere and a torus have no edit of their size yet. A later task adds one command for each, with the same rebuild.
- A drag of a face does not change a size yet; row R29 gives it (ADR-0157 item 15).
- The note of item 8 names the overlaps only. A new failed feature shows in the count of the state, as before.
- The proposal of an agent with a new size shows no named value in the window (`ProposedValues` knows the distance and the
  values of a sketch only).

## Alternatives considered

- **One command `SetPrimitiveSize` for each primitive.** Wider, but its fields depend on the kind, and the refusals are less
  clear.
- **One command `SetFeatureValue { featureId, name, value }`.** It fits a pad of one number and the drag of R29, but it is a new
  generic shape that the owner did not choose.
- **The history arc as the way to the collar.** Simpler, but a deep part can hide the node of the collar.
- **A list of checks in the Document.** Each check runs again after each rebuild, with a row in the panel. Bigger, and it
  overlaps the requirements of P13b.
- **The radius in the pad.** It is the field of the command, but a person and a drawing give the diameter of a collar.

## History

- 2026-12-15 · TASK-0558 · Accepted with the four answers of the owner of 2026-12-15. Amends ADR-0054 item 5 and ADR-0229
  item 1. Corrects finding V247.
- 2026-12-24 · TASK-0645 · The test of the collar on the lamp is gone (ADR-0290 item 3). `PrimitiveSizeTests` holds the same rules on small bodies:
  the rebuild of the end of the chain, and the check of a pair with the new size.
- 2026-12-25 · TASK-1203 · The code of the steps is in `Design.Core/ShapeSteps/` (ADR-0602), so `affects` names it. No item changes.
- 2026-12-25 · TASK-1214 · ADR-0609 amends item 6: `values` also gives the size of a chamfer and of a round. Its item 5 uses items 3 and 5 for three more commands.
- 2026-12-25 · TASK-1219 · ADR-0606 items 11 and 12 use the same items for `SetRepeat`: `values` also gives the numbers of a row of ribs.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
