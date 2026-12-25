---
id: 0287
title: Each number of the outputs of a command and of the result of a query declares its unit, and the vocabulary gets volume
status: Amended
topic: Contracts, clients
date: 2026-12-20
supersedes: []
superseded-by: []
amends: ['0060']
amended-by: ['0604']
affects:
  - Design.Contracts/Schema/FieldSchema.cs
  - Design.Core/Commands/CalibrateImageCommandHandler.cs
  - Design.Core/Queries/GetBoundingBoxQueryHandler.cs
  - Design.Core/Queries/GetTessellationQueryHandler.cs
  - Design.Core/Queries/GetBodyInfoQueryHandler.cs
  - Design.Core/Queries/GetSketchQueryHandler.cs
  - Design.Core/Queries/GetSheetQueryHandler.cs
  - Design.Core/Queries/GetMassPropertiesQueryHandler.cs
  - Design.Core/Queries/GetDistanceQueryHandler.cs
  - Design.Core/Queries/GetAngleQueryHandler.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Tests/Http/SchemaEndpointGateTests.cs
enforced-by: Design.Tests/Http/SchemaEndpointGateTests.cs
notes: Phase P0.267, TASK-0635. Register entry R-0053; the owner chose this exit on 2026-11-09 (TASK-0317).
---

# ADR-0287 — Each number of the outputs of a command and of the result of a query declares its unit, and the vocabulary gets volume

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

R-0053: since ADR-0060 each number parameter declares its unit kind, but item 7 left out the outputs of a command and the result
of a query. `CalibrateImage` gave `scale` and `GetBoundingBox` gave six lengths with no stated meaning. Some later queries
(`CheckTravel`, `CheckPoses`, `CheckEnvelope`) declared units on their results with no rule. On 2026-11-09 the owner chose the
exit "an ADR gives the units of results and outputs", with the change of `Design.Contracts` that it needs.

## Decision

1. **Volume.** The vocabulary of ADR-0060 item 2 gets `volume`: a volume in the cube of the length unit of the document, as the
   volume of `GetMassProperties`. `UnitKinds.Volume` holds the name. This is the only change of `Design.Contracts`.
2. **The rule.** Each `number` and each `integer` field of `Outputs` of a registered command and of `Result` of a registered
   query declares `Unit` or `UnitBy`, as a parameter does (ADR-0060 item 6). The gate
   `Each_Number_Of_An_Output_Or_A_Result_Declares_One_Unit_Of_The_Vocabulary` holds it.
3. **The units of today.** 19 fields get a unit: `CalibrateImage.scale` scale; the six fields of `GetBoundingBox`,
   `GetBodyInfo.distance` and `GetDistance.distance` length; `GetTessellation.vertexCount`, `triangleCount`,
   `GetSketch.freedom` and `CheckWallsAndGaps.contacts` count; `GetMassProperties.volume` volume; `GetAngle.cosine` and `sine`
   cosine and sine; `GetSheet.width` and `height` length, in millimetres of the paper, as the parameters `x` and `y` of a view
   on a sheet already declare.
4. **Out of this record.** A number inside an object or an array of a result, as the areas of `GetFaces`. It needs the nested
   schema that ADR-0013 defers, and the exit of R-0053 permits the rule without it. A client still holds those meanings.
5. **Metadata only**, as ADR-0060 item 5: nothing enters the log, a document file or a replay, and the schema version of no
   command or query changes. The schema endpoints write the unit of a result as they write the unit of a parameter.

## Alternatives considered

- The nested schema now. It changes `FieldSchema` and each handler that gives an object or an array; no client asks for it.
- Length for the volume, with a note. A client would show a volume in millimetres.

## Consequences

- A new number of an output or a result fails the gate until it declares a unit.
- The paper of a sheet keeps "length" for millimetres of the paper, as its parameters did before this record.

## History

- 2026-12-20 · TASK-0635 · Accepted.
- 2026-12-25 · TASK-1205 · Amended by ADR-0604: item 7 there adds 17 kinds to the vocabulary of item 1.
