---
id: 0197
title: A body has a role, print, context or excluded, and the print export gives one checked STL file for each part to print
status: Amended
topic: Contracts, export, assembly
date: 2026-11-28
supersedes: []
superseded-by: []
amends: ['0048']
amended-by: ['0401', '0817']
affects:
  - Design.Contracts/BodyRecord.cs
  - Design.Core/Commands/SetBodyRoleCommand.cs
  - Design.Core/Commands/SetBodyRoleCommandHandler.cs
  - Design.Core/Commands/BooleanStep.cs
  - Design.Core/Commands/SubtractCommandHandler.cs
  - Design.Core/Commands/RotateCommandHandler.cs
  - Design.Core/Commands/TranslateCommandHandler.cs
  - Design.Core/CommandBus.cs
  - Design.Core/Export/StlExport.cs
  - Design.Core/Queries/GetBodyInfoQuery.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/ExportEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Api.Http/WebSockets/WireMessage.cs
  - Design.Cli/Cli.cs
  - Design.Tests/Export/PrintExportTests.cs
  - Design.Tests/Http/HttpBodyNameScenarioTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
enforced-by: Design.Tests/Export/PrintExportTests.cs
notes: Phase P14, TASK-0494. The owner answered "P14, all A" for Q1 to Q5 on 2026-11-28 (e4ded768:docs/proposals/2026-11-28-the-role-of-a-body-and-the-print-export.md).
---

# ADR-0197 — A body has a role, print, context or excluded, and the print export gives one checked STL file for each part to print

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0126 items 6 and 7 ask for the role of a body (a part to print, a context volume, or excluded from an envelope) and for a print
export: one STL file for each chosen part, in millimetres, after a check that its mesh is closed and has no degenerate triangle.
The role is a new field of `BodyRecord`, so it changes the public shape of `Design.Contracts`. The proposal
`e4ded768:docs/proposals/2026-11-28-the-role-of-a-body-and-the-print-export.md` gave the facts and the questions Q1 to Q5, and the owner
answered "P14, all A" on 2026-11-28.

## Decision

1. **The role (Q1 A and Q2 A).** `BodyRecord` has the optional field `Role`: `print`, `context` or `excluded`, and null for
   `print`, so each log of before gives the same records. `print` is a part to print. `context` is a volume that the design must
   clear and that is not printed. `excluded` is a body that the envelope of K13 does not take and that is not printed.
2. **The command and the surface.** `SetBodyRole` (`bodyId`, `role`) is one step, as a visibility is (ADR-0028); the record
   stores null for `print`, and a role that the body has already is applied. A role that is not one of the three gives
   `E-VAL-BODY-ROLE-INVALID` (new). The new body of a `Translate`, a `Rotate` and a boolean keeps the role of its operand, as it
   keeps its name. `body.created`, `body.changed`, the snapshot of `/events`, `GetBodyInfo` and `GetBodies` give the member `role`,
   `print` for a record with no role.
3. **The print export (Q3 A; amends ADR-0048).** `StlExport.Print` gives one binary STL file for each live body with the role
   `print`, in the order of the log, in millimetres, with its placement. The command line writes the files into a folder:
   `design export print <document.3de> <folder>` gives `{ folder, files, refused, warnings }`, and the exit code 1 when a part is
   refused. The route `/export/stl?bodyId=<id>` gives the file of one part to print, so an agent asks for each part; a body with
   another role gives `E-EXPORT-NOT-PRINT` (new) and HTTP 422, and a body that is not live HTTP 404. With no `bodyId` the route
   gives each live body in one file with no check, as before.
4. **The check of a mesh (Q4 A).** Before it writes the file of a part, the export checks the triangles on the coordinates that
   the file holds, the floats of each vertex, in exact numbers: a triangle with two equal vertices or an exact area of zero gives
   `E-EXPORT-MESH-DEGENERATE` (new); a directed edge that is in more than one triangle, or whose reverse is in no triangle, and a
   mesh with no triangle, give `E-EXPORT-MESH-OPEN` (new). The part is refused, and the other parts are written. A part with a
   fault is refused with `E-GEOM-BODY-FAULTED` (ADR-0401 item 3).
5. **The names of the files.** The name of the body, when it has only letters and digits of ASCII, spaces, dashes, underscores
   and dots, starts with a letter or a digit, does not end with a dot or a space, and no other part to print has the same name
   with no regard to case; else the identifier of the body. So a file has the same name on each platform.
6. **The order (Q5 A).** P14 is the role, the command and the export with its check, with this ADR and a test of each rule
   (`Design.Tests/Export/PrintExportTests.cs`). The 3MF export is a later row.

## Alternatives considered

- **A list of roles beside the bodies (Q1 B).** Each reader of a body then reads two lists.
- **Two marks, print and envelope (Q2 B).** ADR-0126 item 6 names three roles, and a body that is both printed and out of the
  envelope has no case yet.
- **One ZIP archive (Q3 B).** A ZIP needs a new format of the surface and of the command line for no gain to an agent.
- **A refusal of the whole export (Q4 B).** One bad part then hides each good one.

## Consequences

**Good:** a person or an agent marks the context of an assembly, and gets one checked STL file for each part to print.

**Bad:**
- A version of the app before P14 refuses a file that holds `SetBodyRole`.
- Each event of a body has the new member `role`, so its bytes change also for a body with no role. The log does not change.
- The check reads each triangle once more for each part, and a part whose floats merge two vertices is refused, also when its
  doubles are a closed mesh.

## History

- 2026-11-28 · TASK-0494 · The record, Accepted: the answers "P14, all A" of the owner for Q1 to Q5. Amends ADR-0048.
- 2026-11-29 · TASK-0498 · Findings E256 and E260 of the third codebase review of 2026-11-28. Item 4: the check of a mesh refuses
  a vertex that a float does not hold with `E-EXPORT-RANGE`, so the other parts are written. Item 5: a name whose part before the
  first dot is a reserved name of Windows (CON, PRN, AUX, NUL, COM0 to COM9 and LPT0 to LPT9, with no regard to case), and a name
  that is the identifier of another part, are not the name of a file. Item 2: the standing order of 2026-11-28 answered Q1 of the
  review with A, so a union or an intersection of two bodies with two roles takes the role of the first operand, as it takes its
  name, with no message.
- 2026-12-25 · TASK-0807 · ADR-0401 amends item 4: a part with a fault is refused.
- 2026-12-26 · TASK-1647 · Amended by ADR-0817: the files to make the parts give the STL of a body with a fault, with `_refuse` in its name.
