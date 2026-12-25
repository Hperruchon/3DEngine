---
id: 0657
title: One description for each kind of record
status: Done
phase: P0.287
opened: 2026-12-25
depends-on: [0656, 0800]
governed-by: [0004, 0006, 0007, 0008, 0013, 0015, 0016, 0019, 0020, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0051, 0054, 0071, 0072, 0076, 0083, 0089, 0112, 0153, 0155, 0158, 0159, 0160, 0161, 0164, 0165, 0167, 0169, 0179, 0181, 0185, 0187, 0188, 0190, 0191, 0193, 0194, 0197, 0198, 0199, 0204, 0206, 0220, 0226, 0227, 0228, 0231, 0232, 0235, 0245, 0246, 0247, 0249, 0254, 0255, 0258, 0262, 0263, 0264, 0265, 0275, 0276, 0277, 0278, 0279, 0281, 0286, 0289, 0290, 0291, 0296, 0297]
writes:
  create:
    - tasks/TASK-0657-one-description-for-each-kind-of-record.md
    - docs/adr/0297-one-description-for-each-kind-of-record.md
    - Design.Contracts/IDesignRecord.cs
    - Design.Core/HistoryKinds/*.cs
    - Design.Tests/History/NoteKind.cs
    - Design.Tests/History/RecordKindsTests.cs
  modify:
    - tasks/TASK-0657-one-description-for-each-kind-of-record.md
    - Design.Contracts/BodyRecord.cs
    - Design.Contracts/Assembly/PartReference.cs
    - Design.Contracts/Document.cs
    - Design.Contracts/IDocumentView.cs
    - Design.Contracts/Drawing/SheetRecord.cs
    - Design.Contracts/Fasteners/ScrewRecord.cs
    - Design.Contracts/Groups/GroupRecord.cs
    - Design.Contracts/Handlers/ICommandHandler.cs
    - Design.Contracts/Images/ImageRecord.cs
    - Design.Contracts/Joints/JointRecord.cs
    - Design.Contracts/Requirements/IntendedContactRecord.cs
    - Design.Contracts/Requirements/RequirementRecord.cs
    - Design.Contracts/Sketch/DatumRecord.cs
    - Design.Contracts/Sketch/SketchRecord.cs
    - Design.Core/CommandBus.cs
    - Design.Core/DocumentSession.cs
    - Design.Core/SectionView.cs
    - Design.Core/StepHistory.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/Hosting/DesignHosting.cs
    - Design.Core/Preview/DocumentFork.cs
    - Design.Core/Preview/PreviewDifferences.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Client.App/SessionJoints.cs
    - Client.App/SessionSheets.cs
    - Design.Tests/Drawing/SheetDimensionTests.cs
    - Design.Tests/Drawing/SheetViewTests.cs
    - Design.Tests/Export/DxfExportTests.cs
    - Design.Tests/Export/PdfExportTests.cs
    - Design.Tests/Export/StlExportTests.cs
    - Design.Tests/Export/SvgExportTests.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Sketch/SketchReferenceTests.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - docs/adr/0012-geometry-backend-wiring.md
    - docs/adr/0021-operand-consumption.md
    - docs/adr/0028-body-name-and-visibility.md
    - docs/adr/0033-sketch-model.md
    - docs/adr/0045-image-on-a-datum.md
    - docs/adr/0051-references-and-datum-on-a-face.md
    - docs/adr/0071-container-model.md
    - docs/adr/0153-the-sheet-in-the-document.md
    - docs/adr/0235-groups-of-bodies.md
    - docs/adr/0276-the-long-checks-run-after-the-serial-section.md
    - docs/adr/0281-the-session-owns-its-command-bus.md
    - docs/adr/0179-the-title-block-of-a-sheet.md
    - docs/adr/0191-the-placement-of-a-body.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/0194-the-loose-state-the-intended-pairs-and-the-snap-by-connectors.md
    - docs/adr/0226-a-requirement-in-the-document.md
    - docs/adr/0227-a-joint-follows-an-edit.md
    - docs/adr/0231-the-planar-joint-and-the-free-motions.md
    - docs/adr/0232-the-constraints-in-the-view.md
    - docs/adr/0254-assumptions-and-intended-contacts.md
    - docs/adr/0255-a-screw-as-data.md
    - docs/adr/0262-an-instance-of-a-body.md
    - docs/adr/0286-a-frozen-body-reads-the-sketch-at-its-step.md
    - docs/adr/README.md
    - docs/CURRENT-STATE.md
    - docs/roadmap.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Core/Commands/**
    - Design.Core/Persistence/**
    - testdata/**
---

# TASK-0657 — One description for each kind of record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.287 of `docs/design/order.md`. The plan adds more than twenty kinds of record (`docs/design/registry.md`, section 4). Before this task,
a new kind changed about fifteen places of the command bus, and one that an author forgot gave a wrong Undo with no error.

## Goal

A new kind of record needs its record, one description and one line in a list.

## Scope (in)

- ADR-0297: the interface of a record, the list of the changes of a handler, the eleven descriptions and their list.
- The command bus, the history, the fork and the differences of a preview read the descriptions.

## Scope (out)

- The handlers of the commands and the document file. They do not change.
- A preview of the requirements, the groups or the sheets in the window.

## Acceptance criteria

- [x] The eleven kinds use the descriptions, and `CommandBus.cs` names no kind.
- [x] A kind that exists only in a test works with one file and one line: undo, redo, save, open, fork and preview.
- [x] One kind left out of the list fails a test.
- [x] Each old project gives the same drawing, bytes and hash.
- [x] The time of a command does not grow by more than 5 %.

## Outcome

Status: Done · v0.656. See the ledger entry v0.656.

## Method

Mechanical: each of the eleven descriptions holds the rules and the event fields that the bus had.
Judgement: the named parameters of `CommandHandlerResult.Success` stay, so no handler changes (ADR-0297, item 3). The parts of a step that know a
body or a joint go to `StepFollow.cs`. The write set holds more files than the row: the eleven records, the readers of the old members, and the ADRs.
Weakest: `StepFollow.After`, which merges the follow of the instances and the joints into the step. The old projects with joints and undo hold it.
The equality of a record with a list, other than a sketch, is by reference in `RecordDifferences`. No preview reads these kinds now.

Self-review: another agent read the diff one time and compared it with the old bus. It found no critical and no high finding, 2 medium and 5 low ones, and
it accepts ADR-0297 after corrections. Each finding is corrected: the times are measured, a test holds the events of `/schema/events`, a test holds the order
of the events of one step, a record that is not live stops the follow, and false names and one count are right.

## Progress

- 2026-12-25: opened on the branch `p0287-history-kinds`, from main at v0.649. The times of v0.649 were measured before the first change.
- 2026-12-25: the descriptions, the general list, the tests and ADR-0297.
- 2026-12-25: the review of another agent is corrected, and the times are measured.
- 2026-12-25: the quick check passed on the last content, and the determinism hash is the one of v0.649. Done at v0.656.
