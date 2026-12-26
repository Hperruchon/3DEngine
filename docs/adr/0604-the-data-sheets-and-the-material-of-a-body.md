---
id: 0604
title: A project keeps its own data sheets, and the material and the filling of each body
status: Amended
topic: Contracts, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0060', '0287', '0297']
amended-by: ['0610', '0805', '0807', '0812']
affects:
  - Design.Contracts/Data/**
  - Design.Contracts/Making/**
  - Design.Contracts/Schema/FieldSchema.cs
  - Design.Values/DecimalText.cs
  - Design.Values/ValueState.cs
  - Design.Values/Library/**
  - Design.Core/Data/**
  - Design.Core/Commands/AddDataSheetCommand.cs
  - Design.Core/Commands/AddDataSheetCommandHandler.cs
  - Design.Core/Commands/SetDataValueCommand.cs
  - Design.Core/Commands/SetDataValueCommandHandler.cs
  - Design.Core/Commands/RemoveDataValueCommand.cs
  - Design.Core/Commands/RemoveDataValueCommandHandler.cs
  - Design.Core/Commands/RemoveDataSheetCommand.cs
  - Design.Core/Commands/RemoveDataSheetCommandHandler.cs
  - Design.Core/Commands/SetBodyMaterialCommand.cs
  - Design.Core/Commands/SetBodyMaterialCommandHandler.cs
  - Design.Core/Commands/DataSheetResults.cs
  - Design.Core/Commands/MakingResults.cs
  - Design.Core/HistoryKinds/DataSheetKind.cs
  - Design.Core/HistoryKinds/MakingKind.cs
  - Design.Core/HistoryKinds/MakingFollow.cs
  - Design.Core/HistoryKinds/RecordKind.cs
  - Design.Core/HistoryKinds/StepFollow.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Core/Queries/GetDataSheetsQuery.cs
  - Design.Core/Queries/GetDataSheetsQueryHandler.cs
  - Design.Core/Queries/GetMakingQuery.cs
  - Design.Core/Queries/GetMakingQueryHandler.cs
  - Design.Core/Queries/GetLibraryQuery.cs
  - Design.Core/Queries/GetLibraryQueryHandler.cs
  - Design.Tests/Data/*.cs
  - Design.Tests/Making/*.cs
enforced-by: Design.Tests/Data/DataSheetTests.cs
notes: Row B2.1, TASK-1205. MakingTests holds items 5 and 6, and SheetLibraryTests holds items 9 to 12 (row B5.4, TASK-1207). It adds records to Design.Contracts, so another agent reviewed and accepted it (ADR-0289).
---

# ADR-0604 — A project keeps its own data sheets, and the material and the filling of each body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A calculation of mass or of strength needs numbers of a material. Two sources can disagree, some numbers are not known, and a sheet
gets corrections. The answer for an old project must not change when the app gets a newer sheet.

## Decision

1. **A value.** `DataValue` holds a key, `Low`, `Value`, `High` or a text, a unit, an optional condition, a state, a source and an optional
   date. Each number is a decimal text, and it comes back as typed. A missing member is null and never 0. The nine words of the state are in
   `ValueStates`, from the weakest to the strongest.
2. **A data sheet.** `DataSheetRecord` holds the complete JSON text of a sheet in the project. The text never changes, and a correction is a new
   version. So a newer sheet changes no old project. `Hash` is the SHA-256 of the canonical text: members in the order of their
   names, no space, no empty text, the shortest text of each number. The events give the record without its text.
3. **The commands.** `AddDataSheet` refuses a sheet that the project has, and another text with the same family, key and version.
   `SetDataValue` keeps a value of the person beside the text, in `Changes`. With a condition, it replaces the value with the same
   condition. With no condition, it replaces each value of its key in the text, and a typed value with a condition stays. Each of the nine states is
   permitted, because a person can type a value from a standard. One sheet has at most 100 typed values. `RemoveDataValue` names the key and the condition, and the value of the text is
   in effect again. `RemoveDataSheet` is refused while a body uses the sheet. `GetDataSheets` gives each record and its values in effect.
   A sheet that a motor, a spring or a transmission uses is refused also (ADR-0807 item 4).
4. **What a sheet can hold.** `DataSheetText` refuses each member that it does not know, more than 64 KiB, and a text that is not JSON. A
   refusal of a value names its line and its key. `DataKeys` is the closed list of the keys of a family with their dimension. The
   families `material` and `surface-pair` have keys now. Another family, and the members `tables` and `shape`, are refused until the row that
   needs them. A value needs a source. Only the state `unknown` has no number. A density, a stiffness or a strength of 0 is refused, because 0
   is the usual sign of a missing number. An open of a project reads the text again, so a later row can only make these rules wider.
   The families `component`, `spring` and `transmission` have keys since ADR-0807.
5. **The making of a body.** `MakingRecord` holds the origin of the body, its material and its filling. The filling is `full`, or a percent
   from 0 to 100 as typed. `100` is not `full`: a slicer at 100 percent can leave gaps. No field has a default.
6. **What a step does to it.** `SetBodyMaterial` gives the two fields again, and an absent field is not known. A hole, a cut, a size and a
   move keep the record. A union or an intersection keeps a field only when the two bodies have the same value. A body that goes takes its
   record with it. An instance uses the record of its source until it has its own. With two absent fields, it uses the source again. A copy
   of an instance has the same source, so it uses the record of this source and not that of the instance. `MakeIndependent` copies what the instance used. `MakingFollow`
   makes these changes in the same step, so one Undo reverses all. A body has one record at most, so its first value also gives
   `making.changed`, and there is no `making.created`. `GetMaking` gives the fields of each live body, the body that they come from, and the values of
   each material in use.
7. **The units.** The vocabulary of ADR-0060 item 2 gets 17 kinds: `mass` (g), `force` (N), `ratio` (no unit), `pressure` (MPa),
   `density` (kg/m3), `inertia` (kg.m2), `time` (s), `torque` (N.m), `speed` (mm/s), `turn-speed` (1/min), `acceleration` (m/s2),
   `temperature` (degrees Celsius), `voltage` (V), `current` (A), `resistance` (ohm), `charge` (Ah) and `power` (W).
8. **The errors.** Six codes `E-DATA-*` and `E-MAKING-BODY-NOT-FOUND` (`docs/diagnostics.md`).
9. **The library.** The sheets of the app are the files `Design.Values/Library/<family>/<key>.json`, embedded in the assembly. `GetLibrary` gives
   each sheet with its text, its hash and its values. `AddDataSheet` takes this text, so the project has its own copy. The text has the same line
   ends on each system, because it goes into the log. `SheetLibrary` reads the files with `Assembly.GetManifestResourceStream`. This method is
   reflection, and the gate of the determinism refuses reflection, because it can call a method that no source names. This method gives bytes and
   calls no code. So the gate permits this one method in this one file, and it refuses each other use of reflection there.
10. **The values of a print.** A sheet of a printed material has values with the condition `full` and values with the condition `part`, a filling of
   25 % or more. `GetMaking` gives the condition that is for each body, and only when the sheet has such a value. A calculation uses the values with this condition
   or with none. A filling that is not known uses `part`, because its low sides are weaker than those of `full`. But it can be below 25 %, so
   a part thicker than 2.4 mm is then never "good", and the answer names the filling (`docs/design/registry.md`, section 12.1). The row of each
   check holds this limit. A typed filling below 25 % uses no value of `part`, because no measure exists.
   `Missing` says why a value is absent: no material ("Il manque la matière"), an empty sheet, a filling below 25 %, or no value for this filling.
   No other value takes the place of a missing one.
11. **The friction** of two surfaces is a sheet of the family `surface-pair`, and not a value of one material. The key is the two names in
   alphabetical order: `pla+pla`. A body cannot have such a sheet as its material.
12. **A calculated low side.** The source of a value `published` with a low side holds the count of the samples and the deviation, and the value has its
   mean. The friction is the exception: its source gives the two ends of its results. A test calculates the low side
   again, and it refuses a mean, or a mean less one deviation, as a low side.

The document file holds commands, so an old project opens with the same design. The file, the fork and the preview are generic since ADR-0297, so
this row changes none of them.

## What changes in ADR-0297

`RecordKind` gets two properties. `IdField` is the field that names the record in the events. `OneForEachThing` is true for a record that is the
one value of a thing: a command can create it again after a removal, and its creation gives the event `<name>.changed`.

## Alternatives considered

- **A number of the machine for each value.** 1.10 then comes back as 1.1, and the person does not see what he typed.
- **A link to a sheet of the app.** A new version of the app then changes the answer of an old project.
- **The material as a field of `BodyRecord`.** Each step makes a new body, so each command must then copy it.
- **The deviation in the condition of a value.** Then the condition is not `part`, and a typed value with the condition `part` does not replace it.
- **The sheets as texts in the C# code.** The gate then needs no exception, but the plan and the later rows read and write JSON files.
- **A union that keeps the material of the first body.** The answer can then be "good" for the wrong matter.

## Consequences

**Good:** each calculation reads one form of value. A test compares the reader with the cases of B2.0.

**Bad:** a union of two materials loses its material, and the person gives it again. The preview of a proposal does not show a change of a
material or of a sheet, as for a function of a gap. An instance whose source is gone has no known making.

## History

- 2026-12-25 · TASK-1205 · Written, and accepted by another agent on four conditions: items 3, 4 and 6 are more exact, and
  `docs/limits.md` names the gap of the preview.
- 2026-12-25 · TASK-1207 · Item 9 has the library in place of its wait. Items 10 to 12 are new, and item 4 has a second family. Another agent
  accepted them on three conditions, which are met: the limit of a filling that is not known, a sheet with no value for a filling, and the study with no mean.
- 2026-12-25 · TASK-1216 · Amended by ADR-0610: the family `process`, its list `errors`, and the fields `ProcessId` and `Down`.
- 2026-12-25 · TASK-1626 · Amended by ADR-0807: the families `component`, `spring` and `transmission`, and a sheet that they use cannot leave.
- 2026-12-26 · TASK-1634 · Amended by ADR-0812: the other kinds of the family `component`, and the lists of its sheet.
