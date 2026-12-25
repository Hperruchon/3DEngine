---
id: 0255
title: A screw is data of the Document on the axis of a hole and the plane of its seat, with a table of ISO metric sizes and heads
status: Accepted
topic: Contracts, assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Contracts/Fasteners/ScrewRecord.cs
  - Design.Contracts/Document.cs
  - Design.Contracts/Handlers/ICommandHandler.cs
  - Design.Core/CommandBus.cs
  - Design.Core/StepHistory.cs
  - Design.Core/Fasteners/ScrewTable.cs
  - Design.Core/Fasteners/ScrewPlace.cs
  - Design.Core/Commands/AddScrewCommand.cs
  - Design.Core/Commands/AddScrewCommandHandler.cs
  - Design.Core/Commands/RemoveScrewCommand.cs
  - Design.Core/Commands/RemoveScrewCommandHandler.cs
  - Design.Core/Queries/GetScrewsQuery.cs
  - Design.Core/Queries/GetScrewsQueryHandler.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Commands/ScrewTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Design.Core/HistoryKinds/ScrewKind.cs
enforced-by: Design.Tests/Commands/ScrewTests.cs
notes: Row P19, TASK-0571. The owner took the recommended option A of Q3, Q4 and Q5 on 2026-12-18 ("All a"); ADR-0254 gives the questions.
---

# ADR-0255 — A screw is data of the Document on the axis of a hole and the plane of its seat, with a table of ISO metric sizes and heads

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P19 asks for a screw as data in the Document: a standard, a size, a pitch, a length and a head, on an axis (ADR-0157). Row
K18 then checks a screw: the bodies that its axis crosses, the class of each hole, the engagement, the seat and the tip. A new
record changes the public shape of `Design.Contracts`, so the session asked the owner on 2026-12-18 (ADR-0254, Context). The
owner answered "All a":

- Q3 A: a screw sits on the axis of a cylinder face (a hole), and the face of the seat of the head gives its place on the axis.
- Q4 A: the table is ISO metric coarse M2 to M12, with the heads ISO 4762, ISO 7380 and ISO 10642.
- Q5 A: a screw is data only, with no body. The window draws it.

The engine gives the axis of a hole wall as a curve of the design (`KernelProjection.Curves`, ADR-0198 item 4) through the cuts
and the moves of a body. `GetConnectors` gives a cylinder axis only for a body of one creator and its moves
(`MeasureCurve.Whole`), so it gives no axis for a hole in a plate. The session found this while it wrote the first test.

## Decision

1. **The record (Q5 A).** `ScrewRecord` holds the size, the length, the standard of the head, the identity of the body, the face
   of the hole and the face of the seat. It holds no place and makes no body. The identity is the first body of the chain of
   consumers, as for a member of a group (ADR-0235 item 1), so the screw stays after a later command consumes the body.
2. **The commands and the events.** `AddScrew` adds a screw and takes the identifier of its command; `RemoveScrew` removes it. The
   bus treats the screws with the rule of the intended contacts (ADR-0254 item 3): the events `screw.created` (the whole record)
   and `screw.removed` come after the contact events, and an Undo and a Redo move a screw. The codes are `E-SCREW-ID-IN-USE`,
   `E-SCREW-NOT-FOUND` and `E-SCREW-INVALID`.
3. **The table (Q4 A).** `ScrewTable` gives each size M2, M2.5, M3, M4, M5, M6, M8, M10 and M12 with its nominal diameter and its
   coarse pitch (ISO 261), and for each head standard the maximum head diameter dk and the maximum head height k: ISO 4762 (plain
   head) from M2, ISO 7380-1 and ISO 10642 (theoretical dk) from M3, because those standards start at M3. The length is the
   nominal length: under the head for ISO 4762 and ISO 7380, and the whole screw for ISO 10642. A length must be above 0 (above
   k for ISO 10642) and at most 300 mm. The table accepts any length in that range; a later row can hold the preferred lengths.
4. **The place (Q3 A).** The hole is a face whose curve of the design is a cylinder (the wall of a `Hole`, the side of an extruded
   circle or of a cylinder); the seat is a plane face of the same body, at a right angle to the axis with 1 - |cos| at most 1e-6.
   The engine computes the place at each read, from the faces of the live body: the origin is where the axis meets the plane of
   the seat, and the normal is the direction of the shank, against the outward normal of the seat. The tip is at the length
   along the normal. For ISO 10642 the seat is the face that the top of the head is flush with. The computation uses only
   `+`, `-`, `*`, `/` and the square root of a unit vector.
5. **The query.** `GetScrews` gives each screw in the order of the log, with the live body, the values of the table, the frame in
   the Document, the diameter of the hole now, and a fault text when no place can be computed now.
6. **The drawing (Q5 A).** The window draws a screw from `GetScrews`. A new row, R51, holds it, because this row changes no client.

## Alternatives considered

- **Q3 B: a screw on a datum axis, or on a joint.** It needs a datum for each hole.
- **Q5 B: a screw as a body.** It adds faces to each check and to each export, and a change of the size rebuilds a body.
- **The place in the record, in the frame of the body.** A `Translate` puts the shape of the body in its place (ADR-0191 item 6),
  so a frame in the frame of the body would stay behind after a move.
- **The axis from `GetConnectors`.** It gives no axis for the wall of a hole (Context). A change of `MeasureCurve.Whole` touches
  each measure of a curve, so this row reads `KernelProjection.Curves` directly.
- **The axis from the facets of the wall.** A fit to facets is not the design (anti-objective 9).
- **A seat on another body.** Q3 names the face of the seat; a screw with its hole and its seat on one body is the case of each
  example. A later row can take a seat on a second body.

## Consequences

**Good:** the Document holds its screws, a screw follows its body, and K18 can read the table, the axis and the tip.

**Bad:**
- `Design.Contracts` changes: a new record, two lists of `CommandHandlerResult` and a list of the Document. Each host that reads
  the events gets two more kinds.
- The values of the table come from public data sheets of the standards (Westfield Fasteners, Boellhoff and Engineers Edge),
  not from the purchased standards. ISO 7380-1:2022 and ISO 10642:2026 are newer editions. A check against the purchased
  standards is open.
- No client shows a screw until row R51.

## History

- 2026-12-18 · TASK-0571 · Accepted with the answers "All a" of the owner of 2026-12-18 (Q3 to Q5).
- 2026-12-25 · TASK-0657 · No change of a decision. The code moved from the command bus to `Design.Core/HistoryKinds`, so `affects` names it.
