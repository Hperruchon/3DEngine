---
id: 0060
title: The unit kind of each number parameter in the command schema
status: Amended
topic: Contracts, clients
date: 2026-11-05
supersedes: []
superseded-by: []
amends: ['0013']
amended-by: ['0071', '0112', '0226', '0287', '0604']
affects:
  - Design.Contracts/Schema/**
  - Design.Core/Commands/**
  - Design.Core/Queries/**
  - Design.Api.Http/Schema/**
enforced-by: Design.Tests/Http/SchemaEndpointGateTests.cs
---

# ADR-0060 — The unit kind of each number parameter in the command schema

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A client builds a command from `/schema/commands` (ADR-0013, ADR-0016). `FieldSchema` gives a type and "required"
only, so a number has no stated meaning. A client cannot show `mm` beside a length, and it cannot open an angle pad. It
cannot know that `value` and `secondValue` of an angle constraint are a cosine and a sine (determinism rule 2, ADR-0033
item 3). Each client holds these meanings in its own code: `Client.Desktop/Ui/WindowUi.cs` holds the names of the pad
fields and `CosineAndSine`. An agent and the module declarations of the desktop redesign must copy them again.

The meaning of a number is design truth, because it decides what the log records. So it belongs in the engine schema,
not in a client file. The symbol of a unit does not: the header of the document holds the length unit (P8e).

In `AddSketchConstraint` the meaning of `value` and `secondValue` depends on `kind`
(`Design.Core/Sketch/SketchConstraints.cs`). A fixed unit on the field cannot describe it. One command for each kind
would change the log of each saved document, and the project does not rewrite the log.

The owner asked for this record on 2026-11-05, from the module-declaration proposal of the desktop redesign. On the
same date the owner chose `constraint-value` for `SetSketchConstraintValue`, `scale` as its own unit kind, and
`pixel` for the points of `CalibrateImage`.

## Decision

1. **Two members.** `FieldSchema` gets two optional members, and the existing calls stay valid:
   `FieldSchema(string Type, bool Required = false, string? Unit = null, UnitByField? UnitBy = null)` and
   `UnitByField(string Field, IReadOnlyDictionary<string, string> Units)`. `UnitKinds` in the same file holds the
   names of the vocabulary as constants, so a wrong name in a handler is a compile error.
2. **The vocabulary.**
   - `length`: a length in the length unit of the document.
   - `pixel`: a position or a size on an image, in pixels (ADR-0045 item 5).
   - `scale`: a length for one pixel of an image (ADR-0045 item 1). Its value follows the length unit of the document.
   - `cosine` and `sine`: the two numbers of an angle. A client shows a pair as one angle in degrees, and the client
     computes the cosine and the sine.
   - `sign`: −1 or 1.
   - `constraint-value`: see item 4.
   - `direction`: a component of a direction, with no unit (E141, TASK-0192).
   - `count`: a count of items, with no unit, as the version of a reference of an assembly (ADR-0071 item 3).
   - `quaternion`: a component of the quaternion of a turn, with no unit. A client shows the four components of one
     command as one turn (ADR-0112 item 2).
   - `requirement-value`: the value of a requirement, in the unit that its parameter `unit` gives (ADR-0226 item 3).

   ADR-0287 item 1 adds `volume`. ADR-0604 item 7 adds 17 kinds with their unit, for the calculations. One of them is `ratio`, a
   number with no unit.
3. **A unit that follows a kind.** `UnitBy` names a `string` parameter of the same command and gives the unit for
   each of its values. `AddSketchConstraint.value`: distance, radius and fixed give `length`; tangent gives `sign`;
   angle gives `cosine`. `AddSketchConstraint.secondValue`: fixed gives `length`; angle gives `sine`. A kind that is
   not in the map takes no value.
4. **The edit of a value.** `SetSketchConstraintValue` has no `kind` parameter. Its `value` and `secondValue` declare
   `constraint-value`: the client reads the kind of the constraint from `GetSketch` and uses the map of
   `AddSketchConstraint`.
5. **Metadata only.** `ParameterBinder` converts no value. Nothing new enters the log, a document file or a replay. The
   `SchemaVersion` of a command does not change. The schema endpoints write `unit` and `unitBy` only when a field
   declares them, so a field with no unit keeps its form of ADR-0013.
6. **The rule.** Each `number` and each `integer` parameter of a registered command or query declares `Unit` or
   `UnitBy`, not both (T140 and E141, TASK-0192). Each unit is in the vocabulary. `UnitBy.Field` names a `string`
   parameter of the same command, and its map is not empty. A field that is not a number or an integer declares no unit.
   The list of the vocabulary in the code equals item 2.
7. **Out of this record.** The units of query results and of command outputs. They need the nested schema that
   ADR-0013 defers.

## Consequences

- One source for the meaning of each number. Clients and agents can stop to hold tables of units in code. The module
  declarations of the desktop redesign name no unit. An agent knows from the schema that an angle enters as a cosine
  and a sine.
- `FieldSchema` grows two members, a change of `Design.Contracts`. 25 number parameters in 11 command handlers declare
  a unit (count of 2026-11-05).
- `UnitBy` is a second rule that a reader must learn. `constraint-value` depends on a query and not on the command
  alone.
- A new number parameter of a command fails the gate until it declares a unit, and a new unit fails it until this
  record names it.

## History

- 2026-11-05 · TASK-0186 · Accepted from the draft of the module-declaration proposal, with the three choices of the
  owner of 2026-11-05.
- 2026-11-05 · TASK-0192 · Findings T140 and E141 of the codebase review of 2026-11-05 (b): item 6 reads each
  integer parameter and the parameters of queries, `pixel` names a size too, and item 2 adds `direction` for the
  normal of `GetFaceAt`. Q3 A, answered by the standing order of 2026-11-05.
- 2026-11-06 · TASK-0202 · ADR-0071 amends item 2: the vocabulary adds `count` for the version of `AddPartReference`.
- 2026-11-10 · TASK-0335 · ADR-0112 item 2 amends item 2: the vocabulary adds `quaternion` for the four numbers of `Rotate`.
- 2026-12-09 · TASK-0538 · ADR-0226 item 3 amends item 2: the vocabulary adds `requirement-value` for the value of
  `AddRequirement`.
- 2026-12-20 · TASK-0635 · Amended by ADR-0287: item 2 gets volume, and item 7 is replaced: outputs and results declare units (R-0053).
- 2026-12-25 · TASK-1205 · ADR-0604 item 7 amends item 2: the vocabulary adds 17 kinds, from `mass` to `power`.
