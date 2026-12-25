---
id: 0297
title: One description for each kind of record
status: Amended
topic: Contracts, history
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0012', '0021', '0028', '0033', '0045', '0051', '0071', '0153', '0235', '0281']
amended-by: ['0604']
affects:
  - Design.Contracts/IDesignRecord.cs
  - Design.Contracts/IDocumentView.cs
  - Design.Contracts/Document.cs
  - Design.Contracts/BodyRecord.cs
  - Design.Contracts/Handlers/ICommandHandler.cs
  - Design.Core/CommandBus.cs
  - Design.Core/StepHistory.cs
  - Design.Core/DocumentSession.cs
  - Design.Core/Hosting/DesignHosting.cs
  - Design.Core/HistoryKinds/**
  - Design.Core/Preview/DocumentFork.cs
  - Design.Tests/History/RecordKindsTests.cs
enforced-by: Design.Tests/History/RecordKindsTests.cs
notes: Phase P0.287, TASK-0657. It changes ICommandHandler.cs, so another agent reviewed and accepted it (ADR-0289, CLAUDE.md section "Stop and ask").
---

# ADR-0297 — One description for each kind of record

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The design holds eleven kinds of record: body, sketch, image, datum, reference, sheet, joint, requirement, group, contact and screw.
Each kind had its own members in about fifteen places: three lists of a result, three lists of a step, a check, three events, an undo and
a redo. A new kind changed each of these places, and one that an author forgot gave a wrong Undo with no error. The plan adds more than
twenty kinds (`docs/design/registry.md`, section 4).

## Decision

1. **A record.** Each record type has the interface `IDesignRecord`, which gives its `Id`. The type of the record is the name of its kind.
   The JSON of a record does not change.
2. **The Document.** It holds the records of each kind in one store, and `IDocumentView.Records<T>()` reads one kind. The eleven named
   collections stay and read the same store. Its internal write methods are `AddRecord`, `RemoveRecord` and `ReplaceRecord`, in place of
   the methods of each kind. Only `CommandBus.cs` calls them.
3. **The result of a handler.** `CommandHandlerResult.Changes` is one list of `RecordChange`: created, removed or changed. It takes the
   place of the 25 lists. The named parameters of `CommandHandlerResult.Success` stay as a short form for the eleven kinds, so the
   handlers do not change. A new kind gets no parameter: its handler uses `changes`.
4. **The description.** `Design.Core/HistoryKinds/` has one class for each kind. It gives the word of the events, their fields, what a
   command may do (remove, change), what a change must keep, and when two records are the same for a preview. It also gives the field
   that names the record in the events, and if the record is the one value of a thing (ADR-0604). The history holds
   for each change the record before it and after it, so an Undo exchanges the two.
5. **The list.** `RecordKinds.All` has one line for each description. The order of the lines is the order of the events in a step, so
   a new kind goes to the end. A test fails when a record type has no line, and when one of the first eleven lines moves.
6. **The fork and the preview.** A fork copies the records of each kind before and after the commands. `RecordDifferences` gives what
   the commands add, remove and change in one kind. The bodies, the sketches and the limits of a preview come from it.
7. **What follows in a step.** The origin of a body, the instances, the joints, and the two tables of the feature list know their
   kinds. They leave `CommandBus.cs` and go to `HistoryKinds/StepFollow.cs`, which the bus calls. It writes nothing in the Document.
8. **The document file does not change.** It holds the commands and no record. So a new kind needs nothing there, and no byte
   and no hash of an old project changes.

## Alternatives considered

- **A generated source for each kind.** It gives the same speed, but each reader then looks for code that is not in the repository.
- **A change of each handler to the list `changes`.** It removes the named parameters of `Success`, but it changes about 60 files of
  other rows, and no function gains.
- **A scan of the assembly for the descriptions.** `DeterminismCallGateTests` refuses reflection in this project, and an order that
  nobody reads gives the order of the events.
- **A generic preview for the window now.** No screen shows a requirement or a group of a proposal. `RecordDifferences` is ready for the
  row that shows one.

## Consequences

**Good:** for the bus, the history, the file, the fork and the differences, a new kind needs its record, one description and one line. Its
events also need their lines in `SchemaEventsEndpoint.cs`, which is the public list for an agent, and a test fails when one is absent. `CommandBus.cs` has about 600 lines in place of 1,559, and no kind
in it.

**Bad:** a record goes through `IDesignRecord`, so a cast takes the place of a type that the compiler checked. The list of a handler
can now name a change that the old form could not express, such as a changed group. The bus refuses it at the call and not the
compiler. A kind whose record holds a list compares it by reference in `RecordDifferences`, until its description gives `Same`; only the
sketches need it now.

## History

- 2026-12-25 · TASK-0657 · Written, and accepted by another agent after corrections.
- 2026-12-25 · TASK-1205 · Amended by ADR-0604: item 4 gets `IdField` and `OneForEachThing`.
