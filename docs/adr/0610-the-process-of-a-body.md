---
id: 0610
title: A body has a process and a direction down, and the data sheets of the processes come with the app
status: Accepted
topic: Contracts, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0604', '0805']
amended-by: []
affects:
  - Design.Contracts/Making/BodyDirection.cs
  - Design.Contracts/Making/MakingRecord.cs
  - Design.Contracts/Data/DataSheetRecord.cs
  - Design.Values/Library/**
  - Design.Core/Commands/SetBodyProcessCommand.cs
  - Design.Core/Commands/SetBodyProcessCommandHandler.cs
  - Design.Core/Commands/SetBodyMaterialCommandHandler.cs
  - Design.Core/Data/DataKeys.cs
  - Design.Core/Data/DataSheetText.cs
  - Design.Core/Data/SizeError.cs
  - Design.Core/HistoryKinds/MakingFollow.cs
  - Design.Core/HistoryKinds/MakingKind.cs
  - Design.Core/Queries/GetMakingQuery.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Tests/Making/BodyProcessTests.cs
  - Design.Tests/Data/ProcessSheetTests.cs
enforced-by: Design.Tests/Making/BodyProcessTests.cs
notes: Row B7.1, TASK-1216. It adds two optional fields to MakingRecord, so another agent reviewed and accepted it (ADR-0289).
---

# ADR-0610 — A body has a process and a direction down, and the data sheets of the processes come with the app

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A print and a machined part of one drawing do not have the same size. A check of a gap needs to know how each part is made, and how wrong its sizes can
be. A print also needs its direction down, because the layers and the lower face depend on it. ADR-0604 gives a body its material and its filling only.

`docs/design/sheets/nervures-fabrication.md` gives the need, and `docs/design/registry.md` gives the names.

## Decision

1. **Two fields.** `MakingRecord` gets `ProcessId`, the id of a data sheet of the family `process`, and `Down`. `Down` is a `BodyDirection` with `X`, `Y`
   and `Z`: the direction that is down when the body is made, in the frame of the shape of the body. Each length above 0 is permitted. The numbers
   stay as typed, and the app does not divide them by their length. An absent field means "not chosen". An old project has neither.
2. **The command `SetBodyProcess`.** It takes `bodyId`, `processId` and the three numbers `downX`, `downY` and `downZ`.
   - It gives the two values again: an absent one is then not chosen. The material, the filling and the mass stay.
   - The three numbers come together. One absent number, a length of 0 or a length that is not finite gives `E-MAKING-DOWN-INVALID`.
   - A sheet of another family gives `E-DATA-SHEET-INVALID`. A command that changes nothing is refused.
   - An instance with no record of its own first takes each value that it uses, because its new record replaces the one of its source. `SetBodyMaterial`
     does the same for the process and the direction.
   - `RemoveDataSheet` refuses a sheet that a body has as its process.
3. **The family `process`.** Its keys are `gradeBestInside`, `gradeBestOutside`, `gradeWorstInside`, `gradeWorstOutside`, `insideLow`, `insideHigh`,
   `outsideLow`, `outsideHigh`, `firstLayer`, `layer`, `line`, `minWall`, `lipDrop`, `plateX`, `plateY`, `plateZ`, `cornerX` and `cornerY`. A grade is a
   whole number from 6 to 14, because the app has no width of another grade. A measured error can be below 0. B15.1 brings the keys of the
   other ways to make a part.
4. **The list `errors` of a process.** A line says how much a made size can be wrong: `feature`, `sizeFrom`, `sizeTo`, `low`, `high`, `unit`, `state`,
   `source` and `date`. `low` is the half width of the best parts, and `high` is the one of the worst parts. The line is for a size above `sizeFrom`, up to and with
   `sizeTo`. An absent end has no limit. Two lines of one feature for one size are refused, because nothing says which one is right. The list `files` waits
   for B15.1.
5. **What a step does.** `Down` is fixed to the matter of the part.
   - `PlaceBody` does not change `Down`, because the frame of the shape moves with the part.
   - `Rotate` makes the shape again in the frame of the project, so `Down` turns with the place of the body and then with the step.
   - A hole, a cut and a change of a size keep the frame and the two values.
   - A union and an intersection keep the process when the two parts have the same one. They keep the direction when the two are one direction in the
     project, compared with no tolerance. Else the field is empty, and `GetMaking` and the event of the step show it. The app does not choose.
   - An instance with a record of its own follows its source, so its own direction stays on the same matter. `MakingFollow` finds it by the identity of its
     source and not by its geometry key, because two bodies can have one key.
6. **The answer.** `GetMaking` gives `processId` and `down` for each body. Its list `processes` gives each process that a body uses, with its values in effect
   and its `errors`. No check reads them in this row.
7. **The data sheets of the app.** The numbers have the source and the date of its reading.
   - Processes: `desktop-print` (IT9 to IT14), `measured-print` (no error before the person measures), `precise-machining` (IT7 inside, IT6 outside), `common-machining`
     (ISO 2768-1, class fine for the best parts and class medium for the worst), `bought` and `other-process`. The last two have no number, so a
     later check that needs one is "pas vérifié".
   - Materials: `petg-basic`, `petg-hf`, `6082-t6`, `s235jr` and `c24`. There is no sheet "PETG", because the two PETG differ by one third.
   - A strength of `c24` already has the factors 0.60 and 1.3, for a load that stays. Two more keys would let a check forget them.
   - `strainMany` of a PETG has the factor 0.42 of the PLA study. This is our choice, and its state is `chosen`.
   - No sheet of a PETG has `sideContraction`, because its maker gives none. A check that needs it stays "pas vérifié".
   - The metals have the typical values of their maker with no low side and no high side, except the strengths.

## Alternatives considered

- **The direction in the frame of the project.** A turn of the part on the table of the assembly would then change how it is printed.
- **A face as the direction down.** A step can remove the face, and a part can be printed on an edge.
- **The process of the first part after a union.** The app would choose in the place of the person, and a check could then say "bon" with wrong errors.
- **A direction with a length of 1.** The division changes the last digits, so the numbers would not be those of the person.
- **A tolerance for the comparison of two directions.** Nobody gave one. An empty direction asks a question, and a wrong one does not.

## Consequences

**Good:** each later check of a gap has one place for the errors of a part. An old project keeps its bytes and its design, because no old command changed.

**Bad:** two parts that point to the same side can have a small difference in the numbers, and their union then asks for the direction again. A person changes an
error only with a new version of the sheet.

**Next:** B7.2 reads the errors for a gap. ADR-0617 gives the mirrored direction to a mirrored copy. B15.1 brings the other processes.

## History

- 2026-12-25 · TASK-1216 · Accepted during the run (ADR-0289), after the review of another agent.
