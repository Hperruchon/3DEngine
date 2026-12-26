---
id: 0812
title: A project keeps its electric parts, and a motor and its electric part have one data sheet
status: Amended
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0604', '0807']
amended-by: ['0813']
affects:
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Contracts/Components/ComponentRecord.cs
  - Design.Contracts/Mechanics/MotorRecord.cs
  - Design.Core/Commands/AddComponentCommand.cs
  - Design.Core/Commands/AddComponentCommandHandler.cs
  - Design.Core/Commands/AddMotorCommand.cs
  - Design.Core/Commands/ComponentResults.cs
  - Design.Core/Commands/MechanicsResults.cs
  - Design.Core/Commands/RemoveComponentCommand.cs
  - Design.Core/Commands/RemoveComponentCommandHandler.cs
  - Design.Core/Commands/RenameComponentCommand.cs
  - Design.Core/Commands/RenameComponentCommandHandler.cs
  - Design.Core/Commands/SetComponentBodyCommand.cs
  - Design.Core/Commands/SetComponentBodyCommandHandler.cs
  - Design.Core/Commands/SetComponentSettingCommand.cs
  - Design.Core/Commands/SetComponentSettingCommandHandler.cs
  - Design.Core/Commands/SetComponentSheetCommand.cs
  - Design.Core/Commands/SetComponentSheetCommandHandler.cs
  - Design.Core/Commands/SetMotorCommand.cs
  - Design.Core/Commands/SetMotorCommandHandler.cs
  - Design.Core/Data/ComponentParts.cs
  - Design.Core/Data/DataKeys.cs
  - Design.Core/Data/DataSheetText.cs
  - Design.Core/Data/SheetParts.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/HistoryKinds/ComponentKind.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Queries/GetComponentsQuery.cs
  - Design.Core/Queries/GetComponentsQueryHandler.cs
  - Design.Core/Queries/MechanicsWords.cs
  - Design.Tests/Components/ComponentRecordTests.cs
  - Design.Tests/Components/ComponentSheetTests.cs
  - Design.Tests/Http/EventPayloadSchemaTests.cs
enforced-by: Design.Tests/Components/ComponentRecordTests.cs
notes: Row S5.5, TASK-1634. It adds one record and one optional field to Design.Contracts, so another agent reviews it (ADR-0289).
---

# ADR-0812 — A project keeps its electric parts, and a motor and its electric part have one data sheet

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The calculations of a battery, a driver, a wire and a plug exist (S5.1 to S5.4), but a project cannot keep an electric part. A motor already has a data
sheet of the family `component` (ADR-0807). A second place for its current or its voltage would let two answers of one project disagree.

## Decision

1. **Record.** A `ComponentRecord` is one electric part: its name, its data sheet of the family `component`, its body if it has one, and its settings. Two
   parts can have one name, one sheet or one body. Six commands make, change and remove it.
2. **Settings.** `address` is a whole number from 0 to 1023. `rowVolts` is a voltage above 0. `jumper` is a short text. They belong to this part, and the
   sheet belongs to each part of its model. A setting that the part cannot have is not refused here: a wrong circuit is a word of a check (S5.6), not an error.
   The settings of a sensor come with S6.2.
3. **One sheet for a motor.** A `MotorRecord` can name its part in `ComponentId`. The two then always name the same sheet: `AddMotor` and `SetMotor`
   refuse another one, and `SetComponentSheet` changes the two in one step. `SetMotor` with no `componentId` keeps the part while the project has it. A part moves one joint at most. A sheet that is not of a motor, a servo or a stepper is
   refused for a motor. The numbers of a motor keep their keys and their place. When the part leaves, the motor stays and its answer is "not-verified".
   A motor from before this decision has no part and stays as it was.
4. **Body.** The record keeps the origin of its body. It thus follows each edit of this body. When the body leaves, the part stays, and `GetComponents`
   says that its body is absent. A copy, a mirror and an independent copy are bodies with no electric part: one part that the person bought does not become two.
   A union keeps the origin of its first body, so the part of the second body has no body after it.
5. **Sheet.** Eleven kinds join the three kinds of a motor: `battery`, `supply`, `regulator`, `driver`, `card`, `sensor`, `switch`, `fuse`, `wire`,
   `cable` and `connector`. Each kind has its own list of keys. A sheet can have the lists `connectors`, `pins`, `links` and `tables`, with 120 pins at most. An unknown
   member, kind, key, role or pin is refused with its name. A number needs a state and a source, as each value of ADR-0604. A number that is absent stays
   absent, and no typical one takes its place. A table is for a fuse only. A line of these lists has no command: a new version of the sheet and `SetComponentSheet` change it.
   A cable says its pins in `links` or in the text `pinMap`, and not in the two. Two keys that contradict each other, such as an empty battery with more volts than a
   full one, are not refused: S5.6 must answer "not-verified" for them.
   The members of the shape are refused until S5.11 and S5.12, and the parts of a board until S9.5, because nothing reads them.
6. **Question.** `GetComponents` gives each part, its sheet with the lists, its living body and its motor. It gives no word: the word comes with S5.6.

## Consequences

- An old project opens with the same design, and its file keeps its bytes. The commands write `componentId` only when a motor has one.
- The key of a motion (ADR-0808) already reads the sheet of the motor. A part that leaves changes the key too.
- A list of parts to buy (S5.11) can count the records, because a copy makes no part with no word.

## Alternatives

- **The motor loses its sheet, and only the part has one.** Rejected: each project of S3.2 would need a change.
- **The part leaves with its body, or a copy makes a new part.** Rejected: wires would leave with no word, and the list to buy would grow with no order.
- **One free list of keys for each kind.** Rejected: a wrong key would be a number that no check reads.

## History

- 2026-12-26 · TASK-1634 · Written during the run (ADR-0289), and accepted by another agent. Its review changed item 3 (`SetMotor` keeps the part) and item 5 (`pinMap`, the addresses).
- 2026-12-26 · TASK-1635 · ADR-0813 amends item 1: `RemoveComponent` also removes the connections of the part and names them.
