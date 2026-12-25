---
id: 0805
title: A person can type the mass of a body, and GetInertia gives the mass with its two sides, its centre and its inertia
status: Amended
topic: Contracts, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0604']
amended-by: ['0610']
affects:
  - Design.Contracts/Making/MakingRecord.cs
  - Design.Core/Commands/SetBodyMassCommand.cs
  - Design.Core/Commands/SetBodyMassCommandHandler.cs
  - Design.Core/Commands/SetBodyMaterialCommandHandler.cs
  - Design.Core/Commands/MakingResults.cs
  - Design.Core/Data/DataValues.cs
  - Design.Core/HistoryKinds/MakingFollow.cs
  - Design.Core/HistoryKinds/MakingKind.cs
  - Design.Core/Queries/GetInertiaQuery.cs
  - Design.Core/Queries/GetInertiaQueryHandler.cs
  - Design.Core/Queries/GetMakingQuery.cs
  - Design.Core/Queries/GetMakingQueryHandler.cs
  - Design.Core/Queries/ShapeMoments.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Tests/Making/BodyMassTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
enforced-by: Design.Tests/Making/BodyMassTests.cs
notes: Row S3.1, TASK-1622. It adds two optional fields to MakingRecord, so another agent reviewed and accepted it (ADR-0289).
---

# ADR-0805 — A person can type the mass of a body, and GetInertia gives the mass with its two sides, its centre and its inertia

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The calculation of a motion needs the mass, the centre and the inertia of each body. A material and a filling give a mass, but a print has holes
inside, so its true mass is lower than that of the full solid. A scale gives a better number. A number that is not sure must say so.

`docs/design/sheets/pieces-reliees.md`, section 3.4, gives the formulas. `docs/design/registry.md`, section 5, gives the rules of `MakingRecord`.

## Decision

1. **The typed mass.** `MakingRecord` gets `Mass`, a `DataValue` in g. `SetBodyMass` gives it: `mass`, `massLow` and `massHigh` are decimal texts, with a
   `state` and a `source`. The rules are those of a value of a data sheet (ADR-0604 item 4): above 0, in order, with a source. The state `unknown`
   is refused. A command with no field removes the mass. A record with no material, no filling and no mass leaves. An instance with no record of
   its own first takes the material and the filling of its source, because its new record replaces them. The refusals are
   `E-MAKING-BODY-NOT-FOUND` and `E-MAKING-MASS-INVALID`.
2. **When the mass is the one of another shape.** `MakingRecord` also gets `MassGeometry`, the geometry key of the body at the time of the command.
   A body with another key, or with a fault of its own, changed after its mass was typed.
   - A move gives a new key to the same shape, so `MakingFollow` gives this key to the record, and also to the records of the instances.
     A body with a fault shows its last good shape, so a move then gives no key.
   - `SetBodyMaterial` that changes a known material or a known filling removes `MassGeometry`. The first material and the first filling do not.
     An instance with no record of its own first takes the typed mass of its source.
   - A union and an intersection have no typed mass, because the two bodies can share matter.
   - A mass typed again takes the present shape, also with the same numbers.
3. **The answer of `GetInertia`.** It takes a `bodyId`. The masses are in g.
   - `massFrom` is `typed`, `calculated` or `not-verified`. `massLow`, `mass` and `massHigh` are the low side, the typical number and the high side.
   - `state` and `source` are those of the typed mass or of the density.
   - `centre` is in mm, in the axes of the document, for the body at its place.
   - `inertiaLow`, `inertia` and `inertiaHigh` are the matrix for each mass, in kg.m2. The point is the centre of mass. The axes are parallel to the
     axes of the document. `xx` is the sum of m (y² + z²). `xy`, `xz` and `yz` are **minus** the sum of m x y, m x z and m y z.
   - `reasons` says what is not known. Only an empty list says that each number is sure.
     A state `supposed` or weaker gives a reason too.
   - The low side of a print holds when each place has at least the typed filling. With a filling that is not `full`, `inertiaHigh` of a typed mass is
     no limit, because the matter is more in the walls. A volume from facets can be a little too small.
   - `shapeError` says why the shape has no centre and no inertia. Numbers that are not finite are absent, with the reason `the shape has no inertia`. A typed mass stays in the answer.
4. **The mass.** The first that exists wins.
   - The typed mass. After a change of item 2 it stays with its numbers, its state becomes `supposed`, and `reasons` says it. The calculated mass
     does not take its place.
   - The density of the full material times the volume. With the filling `full`, the three numbers are those of the density. With a percent, the high
     side is the full mass, the low side is the percent of the full mass, and there is no typical number. With no filling, the low side is 0.
   - No material, no density or no volume: `not-verified`, with no number.
   - A low side that nobody gave is 0, because no mass is below 0. `reasons` says it. A high side that nobody gave stays absent.
5. **The volume and the inertia.** The volume is the one of `GetMassProperties` when the design has a closed form, or the exact sum of the
   facets. The centre and the inertia come from the exact sum of the facets, so a round face gives the reason `a round face counts as flat facets`.
   They suppose the same matter at each place. A filling that is not `full` thus gives a reason too, also with a typed mass.
6. **The calculation.** The numbers are copied in the serial section, and the sums run after it (ADR-0276). The query gives no verdict of a
   check: `massFrom` is `not-verified` and is not a code.

## Alternatives considered

- **The volume at the time of the weighing, in `Condition`.** `docs/design/registry.md` had this rule. A hole at another place keeps the volume and changes the
  inertia, a move can change the last digit of a volume, and an open STL file has no volume. The geometry key has none of these faults.
- **No number after a change.** It hides the number of the person. The state `supposed` already prevents a "good".
- **The calculated mass after a change.** The answer would then go from a weighed number to another one, with no word to the person.
- **The typical mass of a print between the two sides.** Nobody measured this number.

## Consequences

**Good:** a weighed print gives a mass with no material, and an answer always says from where its number comes. An old project keeps its bytes and its design,
because no old command changed.

**Bad:** a change that gives the same shape again, with other commands, still asks for the mass again. A filling does not move the centre, and `reasons` only
says that it can.

**Next:** S3.6 uses the two sides in the check of a motion. A window for the mass comes with its row.

## History

- 2026-12-25 · TASK-1622 · Accepted during the run (ADR-0289), after the review of another agent.
- 2026-12-25 · TASK-1216 · Amended by ADR-0610: an instance also follows a turn of its source, and it finds its source by its identity.
