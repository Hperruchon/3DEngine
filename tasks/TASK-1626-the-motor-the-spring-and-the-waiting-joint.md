---
id: 1626
title: A project keeps a motor, a spring and a transmission, and a joint can wait
status: Done
phase: S3.2
opened: 2026-12-25
depends-on: [1622, 1624]
governed-by: [0004, 0006, 0007, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0025, 0028, 0029, 0031, 0033, 0037, 0045, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0196, 0197, 0198, 0199, 0200, 0201, 0203, 0204, 0206, 0209, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0241, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0276, 0277, 0281, 0286, 0288, 0289, 0290, 0291, 0295, 0296, 0297, 0298, 0299, 0301, 0302, 0304, 0307, 0401, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0800, 0805, 0807]
writes:
  create:
    - Design.Contracts/Mechanics/MotorRecord.cs
    - Design.Contracts/Mechanics/SpringRecord.cs
    - Design.Contracts/Mechanics/TransmissionRecord.cs
    - Design.Core/Commands/AddMotorCommand.cs
    - Design.Core/Commands/AddMotorCommandHandler.cs
    - Design.Core/Commands/AddSpringCommand.cs
    - Design.Core/Commands/AddSpringCommandHandler.cs
    - Design.Core/Commands/AddTransmissionCommand.cs
    - Design.Core/Commands/AddTransmissionCommandHandler.cs
    - Design.Core/Commands/MechanicsResults.cs
    - Design.Core/Commands/RemoveMotorCommand.cs
    - Design.Core/Commands/RemoveMotorCommandHandler.cs
    - Design.Core/Commands/RemoveSpringCommand.cs
    - Design.Core/Commands/RemoveSpringCommandHandler.cs
    - Design.Core/Commands/RemoveTransmissionCommand.cs
    - Design.Core/Commands/RemoveTransmissionCommandHandler.cs
    - Design.Core/Commands/SetMotorCommand.cs
    - Design.Core/Commands/SetMotorCommandHandler.cs
    - Design.Core/Commands/SetSpringCommand.cs
    - Design.Core/Commands/SetSpringCommandHandler.cs
    - Design.Core/Commands/SetTransmissionCommand.cs
    - Design.Core/Commands/SetTransmissionCommandHandler.cs
    - Design.Core/Data/MechanicsValues.cs
    - Design.Core/HistoryKinds/MechanicsFollow.cs
    - Design.Core/HistoryKinds/MotorKind.cs
    - Design.Core/HistoryKinds/SpringKind.cs
    - Design.Core/HistoryKinds/TransmissionKind.cs
    - Design.Core/Queries/GetMotorsQuery.cs
    - Design.Core/Queries/GetMotorsQueryHandler.cs
    - Design.Core/Queries/GetSpringsQuery.cs
    - Design.Core/Queries/GetSpringsQueryHandler.cs
    - Design.Core/Queries/GetTransmissionsQuery.cs
    - Design.Core/Queries/GetTransmissionsQueryHandler.cs
    - Design.Core/Queries/MechanicsWords.cs
    - Design.Tests/Mechanics/MotorRecordTests.cs
    - Design.Tests/Mechanics/WaitingJointTests.cs
    - Design.Values/Library/component/sts3215-12v.json
    - Design.Values/Library/component/sts3215-7v4.json
    - Design.Values/Library/spring/other-spring.json
    - Design.Values/Library/transmission/other-transmission.json
    - docs/adr/0807-the-motor-the-spring-the-transmission-and-the-waiting-joint.md
    - tasks/TASK-1626-the-motor-the-spring-and-the-waiting-joint.md
  modify:
    - Client.App.Tests/JointTurnTests.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/TurnHandle.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Contracts/Data/DataSheetRecord.cs
    - Design.Contracts/Joints/JointRecord.cs
    - Design.Core/CommandBus.cs
    - Design.Core/Commands/AddJointCommand.cs
    - Design.Core/Commands/AddJointCommandHandler.cs
    - Design.Core/Commands/JointFollow.cs
    - Design.Core/Commands/JointResults.cs
    - Design.Core/Commands/JointTree.cs
    - Design.Core/Commands/RemoveDataSheetCommandHandler.cs
    - Design.Core/Commands/SetJointStateCommandHandler.cs
    - Design.Core/Data/DataKeys.cs
    - Design.Core/Data/DataSheetText.cs
    - Design.Core/Data/DataValues.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/RecordKinds.cs
    - Design.Core/HistoryKinds/StepFollow.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CheckEnvelopeQuery.cs
    - Design.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Design.Core/Queries/CheckPosesQuery.cs
    - Design.Core/Queries/CheckPosesQueryHandler.cs
    - Design.Core/Queries/CheckTravelQuery.cs
    - Design.Core/Queries/CheckTravelQueryHandler.cs
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Objects/ObjectFileTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - Design.Values/Design.Values.csproj
    - Design.Values/Library/SheetLibrary.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/0194-the-loose-state-the-intended-pairs-and-the-snap-by-connectors.md
    - docs/adr/0195-the-travel-of-a-pivot.md
    - docs/adr/0201-the-envelope-beyond-a-reference-face.md
    - docs/adr/0215-the-pair-check-of-a-sequence-of-poses.md
    - docs/adr/0604-the-data-sheets-and-the-material-of-a-body.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Mechanics/**
    - Design.Tests/Data/Cases/**
    - Design.Tests/Mechanics/Cases/**
    - testdata/**
---

# TASK-1626 — A project keeps a motor, a spring and a transmission, and a joint can wait

## Context

The row S3.2 of `docs/design/order.md`. The calculation of a motor exists (S2.6), but a project cannot say which motor moves a joint. A connecting rod
closes a loop, and `AddJoint` refused its last joint.

## Goal

A project keeps the motor, the springs and the transmissions of its joints, and it keeps a joint that waits. Each check of a motion says that it did not use this joint.

## Scope (in)

- Three records, nine commands and three queries (ADR-0807 items 1 to 4 and 7).
- The state `waiting` of a joint, in the three checks of a motion and in the window (items 5 and 6).
- The sheets of the STS3215 at 7.4 V and at 12 V, and an empty sheet for another spring and another transmission.

## Scope (out)

- The calculation with these records: S3.6. The component of a motor and its pins: S5.5. The sheets of the other servos: S5.7.
- A spring between two points: no calculation takes it now.
- The findings E300 to E303 of the last review, in `Design.Mechanics/Motors`: S3.6.

## Acceptance criteria

- [x] A connecting rod stays as a waiting joint after a save and an open. The travel check ignores it and says so.
- [x] DAT-104: a servo with no exact model is `not-verified`, and the C046 at 7.4 V gives its blocked effort.
- [x] The sheet at 12 V gives the row of the calculation of S2.6.
- [x] A second agent reads the 12 V numbers in the document of the maker.
- [x] Each kept old project opens with the same design and keeps its bytes.

## Progress

- 2026-12-25 — The records, the state, the sheets, the texts and the tests are written.
- 2026-12-25 — The review by another agent: no critical, two high and one medium finding. A planar joint that came back could silence a later pivot.
  A travel said "free" with a transmission to a joint that it did not move. A motor of a slider took a transmission of another joint. Each is
  corrected, with a test. The reviewer read each 12 V number in the document of the maker, and each agrees, so the sheet is confirmed.
- 2026-12-25 — The second look at the correction: no new finding, and ADR-0807 is accepted. The branch stands on v0.718.

## Outcome

Status: Done · the commit that closes this task · v0.719

## Method

- Mechanical: the commands, the queries and the documents. The gates hold them.
- Judgement: the word of each query, and a travel that has no answer when a joint waits.
- Weakest: the sheet at 7.4 V. Its document is a translated copy and names no exact model, so its word stays `not-verified`.

Self-review: five planted faults on the calculations each made a test fail: the exact model not asked, a free travel with a waiting joint, a loop of
transmissions, a value that is not confirmed, and the waiting joints not found.
