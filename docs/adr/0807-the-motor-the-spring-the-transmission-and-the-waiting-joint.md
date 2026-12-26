---
id: 0807
title: A project keeps a motor, a spring and a transmission on its joints, and a joint can wait
status: Amended
topic: Contracts, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0193', '0194', '0195', '0201', '0215', '0604']
amended-by: ['0812']
affects:
  - Client.App/TurnHandle.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Contracts/Data/DataSheetRecord.cs
  - Design.Contracts/Joints/JointRecord.cs
  - Design.Contracts/Mechanics/MotorRecord.cs
  - Design.Contracts/Mechanics/SpringRecord.cs
  - Design.Contracts/Mechanics/TransmissionRecord.cs
  - Design.Core/Commands/AddIntendedContactCommandHandler.cs
  - Design.Core/Commands/AddJointCommand.cs
  - Design.Core/Commands/AddJointCommandHandler.cs
  - Design.Core/Commands/AddMotorCommand.cs
  - Design.Core/Commands/AddMotorCommandHandler.cs
  - Design.Core/Commands/AddSpringCommand.cs
  - Design.Core/Commands/AddSpringCommandHandler.cs
  - Design.Core/Commands/AddTransmissionCommand.cs
  - Design.Core/Commands/AddTransmissionCommandHandler.cs
  - Design.Core/Commands/JointFollow.cs
  - Design.Core/Commands/JointResults.cs
  - Design.Core/Commands/JointTree.cs
  - Design.Core/Commands/MechanicsResults.cs
  - Design.Core/Commands/RemoveMotorCommand.cs
  - Design.Core/Commands/RemoveMotorCommandHandler.cs
  - Design.Core/Commands/RemoveSpringCommand.cs
  - Design.Core/Commands/RemoveSpringCommandHandler.cs
  - Design.Core/Commands/RemoveTransmissionCommand.cs
  - Design.Core/Commands/RemoveTransmissionCommandHandler.cs
  - Design.Core/Commands/SetJointStateCommandHandler.cs
  - Design.Core/Commands/SetMotorCommand.cs
  - Design.Core/Commands/SetMotorCommandHandler.cs
  - Design.Core/Commands/SetSpringCommand.cs
  - Design.Core/Commands/SetSpringCommandHandler.cs
  - Design.Core/Commands/SetTransmissionCommand.cs
  - Design.Core/Commands/SetTransmissionCommandHandler.cs
  - Design.Core/Data/DataKeys.cs
  - Design.Core/Data/DataSheetText.cs
  - Design.Core/Data/MechanicsValues.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/HistoryKinds/MechanicsFollow.cs
  - Design.Core/HistoryKinds/MotorKind.cs
  - Design.Core/HistoryKinds/SpringKind.cs
  - Design.Core/HistoryKinds/StepFollow.cs
  - Design.Core/HistoryKinds/TransmissionKind.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Queries/CheckEnvelopeQuery.cs
  - Design.Core/Queries/CheckEnvelopeQueryHandler.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/Queries/CheckPosesQuery.cs
  - Design.Core/Queries/CheckPosesQueryHandler.cs
  - Design.Core/Queries/CheckTravelQuery.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Design.Core/Queries/GetMotorsQuery.cs
  - Design.Core/Queries/GetMotorsQueryHandler.cs
  - Design.Core/Queries/GetSpringsQuery.cs
  - Design.Core/Queries/GetSpringsQueryHandler.cs
  - Design.Core/Queries/GetTransmissionsQuery.cs
  - Design.Core/Queries/GetTransmissionsQueryHandler.cs
  - Design.Core/Queries/MechanicsWords.cs
enforced-by: Design.Tests/Mechanics/MotorRecordTests.cs
notes: Row S3.2, TASK-1626. It adds records and one state, so another agent reviewed and accepted it (ADR-0289).
---

# ADR-0807 — A project keeps a motor, a spring and a transmission on its joints, and a joint can wait

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The calculation of a motion needs to know which motor, spring and transmission act on a joint. A project had no place for them.
A connecting rod closes a loop. The app cannot place a loop yet (S11), and `AddJoint` refused it. So a person could not
write the last joint of a rod at all.

## Decision

1. **Motor.** `MotorRecord` holds a joint, a data sheet and `Reverse`. The joint is a pivot or a slider, and it has one motor
   at most. The sheet has the family `component` and the kind `motor`, `servo` or `stepper`. S5.5 uses the same sheet and the same record.
2. **Spring.** `SpringRecord` holds a sheet, a joint and `FreePlace`: the value of the joint where the spring gives no effort.
   It is a decimal text, in degrees with the full turns for a pivot, and in mm for a slider. A joint can have several springs.
3. **Transmission.** `TransmissionRecord` holds a sheet, the driver joint and the driven joint. The driver is a pivot, or it is the driven
   joint when the motor of this joint acts through the transmission. A driven slider takes `Lead`, in mm for each turn. A driven pivot takes
   `RatioTop` and `RatioBottom`. The sign gives the sense. Two transmissions never move one joint, and a loop of transmissions is refused.
4. **Sheets and joints.** Each record names a sheet of the project by its identifier. A sheet in use cannot leave the project. When a joint
   leaves, its motor, its springs and its transmissions leave in the same step, and one Undo gives them back.
5. **Waiting.** `JointRecord.State` can be `waiting`. Such a joint keeps its two bodies, its axes and its value, and it places nothing. It is
   no parent joint and closes no loop. `SetJointState` makes it tight or loose, and then each rule of a joint applies again.
   The joint keeps its place in the log, so a later parent joint of the child must be planar. If not, the command is refused.
6. **Checks of a motion.** Each check ignores a waiting joint, and it names it in `waitingJoints` when one of its bodies moves. A
   travel with no contact then has no `free`, and a pose with no contact is `not-verified`. A contact that is found stays a contact.
   A check moves its own joints only, so it does not follow a transmission to another joint. It names each such transmission in
   `transmissions`, and it answers with the same `not-verified`. A pose that gives a value to each linked joint is checked as it is given.
   A check whose own joint waits is refused. The URDF export and the free motions use tight joints only, so they leave it out.
7. **Queries.** `GetMotors`, `GetSprings` and `GetTransmissions` give the records, the values in effect and one word. The word is `depends`
   or `not-verified`, never `good`: these queries do not know the motion. `reasons` names each missing value. A motor whose sheet names
   no exact model is `not-verified`, because two versions of one servo have other efforts (DAT-104).

## Alternatives considered

- **A joint with a kind "rod".** Refused: a rod is an ordinary pivot, and only its place is not calculated yet.
- **The values of the motor in the record.** Refused: S5.5 needs the same values, and two places can disagree.
- **`free` stays true when a joint waits.** Refused: the travel of a rod can be blocked by the part that the check did not move.

## Consequences

Good: a kept old project opens with the same design and the same bytes, because the change only adds record kinds and one word.
`State` of `AddJoint` is written only when it is given.

Bad: `free` of `CheckTravel` can be absent now. A client must read `waitingJoints` and `transmissions`.

Next: S3.6 calculates with these records. S5.5 adds the component of a motor. A spring between two points waits for a later row, because no
calculation takes it now. S5.7 brings the sheets of the other servos.

## History

- 2026-12-25 · TASK-1626 · Accepted during the run (ADR-0289), after the review of another agent.
- 2026-12-25 · TASK-1627 · `affects`: the pair check and the intended contact, which took a waiting joint for a joint pair (finding E305).
- 2026-12-26 · TASK-1634 · Amended by ADR-0812: a motor can name its electric part, and the two have one sheet.
