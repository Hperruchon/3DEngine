---
id: 0198
title: The command Hole makes a round hole of a diameter and a depth, blind or through, on a plane face at a point, as one step of the log
status: Accepted
topic: Kernel, commands
date: 2026-11-29
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Commands/HoleCommand.cs
  - Design.Core/Commands/HoleCommandHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/KernelProjection.cs
  - Design.Core/Features/Regeneration.cs
  - Design.Core/Sketch/DatumResolver.cs
  - Design.Core/Sketch/FaceGone.cs
  - Design.Core/Queries/CutMass.cs
  - Design.Core/Determinism/CrossPlatformProbe.cs
  - Design.Kernel/KernelSolid.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Commands/HoleCommandTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Design.Tests/ReplayDeterminism/CrossPlatformHashTests.cs
  - Design.Core/ShapeSteps/**
enforced-by: Design.Tests/Commands/HoleCommandTests.cs
notes: Phase K23, TASK-0496. No change of Design.Contracts. The open choices were answered by the standing order of 2026-11-28 with the recommended option.
---

# ADR-0198 — The command Hole makes a round hole of a diameter and a depth, blind or through, on a plane face at a point, as one step of the log

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K23 of `docs/roadmap.md` asks for a hole command. The lamp case of K10b (`Design.Tests/Assembly/LampSupportCase.cs`) makes
each hole by a `Subtract` of a cylinder. `CreateCylinder` centres the cylinder on the origin (ADR-0076), so each hole needs a
`Translate` or a `Rotate` of the cylinder first, and a blind hole needs a move that the client computes from the face. The log
then holds three or four steps for one hole, and no step says "hole". A new command is a new record of the log (ADR-0016), so
this ADR comes in the same commit as the command. The row also asks if the thread of a hole waits for P19, the screw.

The engine has the parts already: the owned kernel gives the exact plane of each face (ADR-0058), GetConnectors gives the
centre and the outward normal of a plane face (ADR-0183), the backend makes a prism of a circle (`IExtrudeOps`, ADR-0076) and a
subtract (`IBooleanOps`). So the command needs no change of `Design.Contracts`, and the standing order of 2026-11-28 answered
each open choice with the recommended option.

## Decision

1. **The record.** `Hole` (schema version 1) records `bodyId`; the face `featureId`, `element` and the optional `itemId`, as
   GetFaces and GetConnectors name a face; the point `x`, `y`, `z` in the Document; the `diameter`; and the optional `depth`. A
   depth gives a blind hole with a flat bottom. No depth gives a hole through the body. The command consumes the body and makes
   one new body, as a `Subtract` does (ADR-0021); the handle of the new body is the identifier of the command (ADR-0012 item 4).
   The record holds the inputs only: the engine computes the tool at each apply, replay and rebuild.
2. **The refusals, in this order.** A diameter that is not finite and above zero, a depth that is given and not finite and above
   zero, or a point that is not finite: `E-GEOM-INVALID-PARAM`. A body that is not live: `E-GEOM-BODY-NOT-FOUND`. A mesh body:
   `E-MESH-UNSUPPORTED`. A body with a fault: `E-GEOM-BODY-FAULTED`. A body that the owned kernel cannot build:
   `E-GEOM-FACES-FAILED`. A face that the solid does not have: `E-HOLE-FACE-NOT-FOUND` (new). A face whose pieces are on more than
   one plane: `E-HOLE-FACE-CURVED` (new). A point that is not on the face: `E-HOLE-POINT-OFF-FACE` (new, item 3). Then the backend
   must have `IExtrudeOps` and `IBooleanOps`: `E-GEOM-CAP-MISSING`. So a bad reference has the same code on each backend.
3. **The point and the tool.** The point goes into the frame of the body by the inverse of the placement of the body (ADR-0191),
   and then to its exact projection on the plane `n · p = d` of the face, in rational numbers. The command accepts a point at
   most 1e-6 mm from the plane whose projection is in a piece of the face or on its border. The axis of the hole is the outward
   unit normal of the face, as GetConnectors computes it, with the opposite direction. The axis U of the circle starts from the
   axis of the Document with the smallest part of the normal, and V completes a right-handed frame. The tool starts one eighth
   of the diameter outside the face, so its end is not on the plane of the face. A blind tool ends at the depth below the face.
   A through tool ends one eighth of the diameter past the vertex of the body that is farthest below the face; a body with no
   volume below the face gives `E-HOLE-FACE-NOT-FOUND`. Each step on doubles uses `+ - * /` and `Math.Sqrt` only (`CLAUDE.md`,
   determinism rules 1 to 4).
4. **The faces.** The tool is the cylinder of ADR-0076 with the circle of 64 vertices of ADR-0040, turned onto the frame of the
   hole and moved, in the owned kernel (`KernelSolid.Retagged` gives the names). The new faces of the body are `wall`, the side
   of the hole, and `bottom`, the flat end of a blind hole, each with the feature of the hole. The end outside the body has the
   name `top` and is never a face of the result. The walk of the curves gives `wall` the curve of a cylinder, so a view draws the
   circle of the hole (ADR-0143).
5. **The result.** The owned kernel subtracts the tool from the solid of the body, as the step of a boolean that it keeps
   (ADR-0059 item 2); a hole that removes the whole body leaves no solid and gives `E-GEOM-NATIVE-OP`. The backend extrudes the
   tool under a key of the step (ADR-0037 item 3) and subtracts it; a throw of the backend gives `E-GEOM-NATIVE-OP`. The body and
   the tool are in the frame of the body, so the new body keeps the placement, the name, the visibility and the role of the
   body. A datum on a face that the hole removes gets a fault, as after a `Subtract`. In the chains of the feature list and of
   the datums, a hole is a cut of its body, as the first body of a boolean.
6. **The rebuild.** A rebuild (ADR-0055) runs a hole again when its body changes. The tool comes from the solid of the body in
   the state after the edit, with no check of the point: the hole starts at the projection of the point on the plane of the face
   in that state, so it follows a face that moves along its normal, and a through hole follows the new thickness. A face that the
   edit removes, or that becomes curved, gives the fault of the rebuild.
7. **The measures.** `GetMassProperties` takes the tool of a hole as a cylinder of the true circle, as for a `Subtract` of a
   cylinder (ADR-0180 items 14 and 20): its volume holds π, and a hole and a second hole on the same axis make one group, as a
   counterbore.
8. **The proof of the platforms.** The determinism probe (ADR-0074) holds a box turned and placed by general quaternions, with a
   blind hole and a through hole. So the runners compare the bits of the frame of each tool and of each cut.
9. **The thread waits for P19.** A hole has no thread and no class. The screw of P19 and the check of K18 give the class of a hole
   (clearance or tapped) from its diameter and a table, so the hole stays one geometry. A drill point, a counterbore and a
   countersink are not parts of this command: a counterbore is two holes on one axis.

## Alternatives considered

- **The point in two coordinates on the face.** A face of a box or of an extrude has no origin that a client sees, and
  GetConnectors and GetFaceAt give points in the Document. The projection of item 3 gives the same result for a face that moves
  along its normal.
- **The four steps of K10b in one command, as a macro.** The log then holds no step of a hole, and a rebuild of a moved face
  does not move the cylinder.
- **A tool that starts on the face.** The end of the tool and the face are then one plane only when the doubles of the frame are
  exact, which a turned face does not give, so the kernel can keep a sliver.
- **A thread in the record now.** No reader of a thread exists before P19 and K18.

## Consequences

**Good:**
- One step makes a hole, blind or through, on each plane face, also on a turned or placed body.
- The hole has its own face names, its curve, and the measure of the true circle.

**Bad:**
- A version of the app before K23 refuses a file that holds `Hole`.
- The margin of one eighth of the diameter outside the face also cuts material above the face within that distance, for
  example a wall of a step next to the hole.
- A rebuild does not check the point, so a face that shrinks can leave the hole outside the face.
- `CreateDatum` on `wall` or `bottom` is refused with `E-DATUM-REFERENCE-INVALID`, because the datums resolve the faces of the
  commands of a primitive and of an extrude only. A later row can add it.

## History

- 2026-11-29 · TASK-0496 · The record, Accepted: the standing order of 2026-11-28 answered the open choices with the recommended
  option.
- 2026-11-29 · TASK-0502 · Finding E263 of the codebase review of 2026-11-29, answer Q1 A of the owner: the code follows item 7.
  The axis of the measure of a hole is the exact normal of its face, scaled to the height of the tool, so a hole on a turned body
  has the volume of the true circle. Until TASK-0502 the axis was the unit of the normal in doubles, which was not parallel to a
  turned face, and the measure took the facets.
- 2026-12-25 · TASK-1203 · The code of the steps is in `Design.Core/ShapeSteps/` (ADR-0602), so `affects` names it. No item changes.
- 2026-12-25 · TASK-0662 · The rule of a datum on a face that a cut removes is in `Design.Core/Sketch/FaceGone.cs`, because `ChamferEdges` uses it too. No item changes.
