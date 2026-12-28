---
id: 1762
title: The ball and the turning slide are two new kinds of joint
status: Done
phase: S11.2
opened: 2026-12-28
depends-on: []
governed-by: [0193, 0231, 0893]
removed-tests: [Design.Tests.Queries.GetConnectorsQueryTests 1]
writes:
  create:
    - Design.Core/Queries/SphereMouth.cs
    - Design.Tests/Joints/BallAndTurningSlideTests.cs
    - docs/adr/0893-the-ball-and-the-turning-slide.md
    - tasks/TASK-1762-two-new-kinds-of-joint.md
  modify:
    - Design.Tests/Http/ProposalAcceptTests.cs
    - Client.App/BodyActions.cs
    - Client.App/ConstraintCard.cs
    - Client.App/ConstraintMarks.cs
    - Client.App/ConstraintTree.cs
    - Client.App/JointGizmo.cs
    - Client.App/LidPlan.Read.cs
    - Client.App/LidPlan.cs
    - Client.App/PreviewTexts.cs
    - Client.App/SessionDrives.cs
    - Client.App/SessionMotion.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/TurnHandle.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/DriveTool.cs
    - Client.App/Window/JointControls.cs
    - Client.App/WindowDispatch.WireTravel.cs
    - Design.Contracts/Joints/JointRecord.cs
    - Design.Core/Commands/AddJointCommand.cs
    - Design.Core/Commands/AddJointCommandHandler.cs
    - Design.Core/Commands/JointFollow.cs
    - Design.Core/Commands/JointKinds.cs
    - Design.Core/Commands/JointResults.cs
    - Design.Core/Commands/JointTree.cs
    - Design.Core/Commands/MechanicsResults.cs
    - Design.Core/Commands/ParentPass.cs
    - Design.Core/Commands/PlaceByConnectorsCommandHandler.cs
    - Design.Core/Commands/SetJointLimitsCommand.cs
    - Design.Core/Commands/SetJointLimitsCommandHandler.cs
    - Design.Core/Commands/SetJointValueCommand.cs
    - Design.Core/Commands/SetJointValueCommandHandler.cs
    - Design.Core/Data/OrderText.cs
    - Design.Core/Export/UrdfExport.cs
    - Design.Core/Mechanics/Machine.cs
    - Design.Core/Mechanics/MachineDrives.cs
    - Design.Core/Mechanics/MachineReader.cs
    - Design.Core/Mechanics/MachineTree.cs
    - Design.Core/Mechanics/SensorSettings.cs
    - Design.Core/Mechanics/TransmissionKinds.cs
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Design.Core/Queries/CheckPosesQueryHandler.cs
    - Design.Core/Queries/CheckTravelQueryHandler.cs
    - Design.Core/Queries/GetConnectorsQuery.cs
    - Design.Core/Queries/GetConnectorsQueryHandler.cs
    - Design.Core/Queries/GetFreeMotionsQueryHandler.cs
    - Design.Core/Queries/GetMotorsQueryHandler.cs
    - Design.Core/Queries/GetSpringsQueryHandler.cs
    - Design.Core/Queries/GetTransmissionsQueryHandler.cs
    - Design.Core/Wiring/WireMotion.cs
    - Design.Core/Wiring/WireSection.cs
    - Design.Tests/Joints/JointKindTests.cs
    - Design.Tests/Queries/GetConnectorsQueryTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/0231-the-planar-joint-and-the-free-motions.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/diagnostics.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Core/FreeForm/**
    - Design.Tests/Assembly/Cases/**
    - Design.Tests/Joints/Cases/**
---

# TASK-1762 — The ball and the turning slide are two new kinds of joint

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

A project holds a ball and a turning slide: their record, commands, place, limits, connectors and free motions.

## Acceptance criteria

- [x] JNT-1 to JNT-10 and JNT-24 pass.
- [x] Each kept old project opens with the same design and keeps its bytes (`OldProjectTests`).
- [x] `CheckPoses`, `CheckEnvelope`, `CheckTravel` and the URDF export refuse the two kinds and name the joint.
- [x] 2000 random turns agree with a second calculation by matrices and angles.

## Progress

- 2026-12-28 · Two planted faults in the limit of the ball: the tests found each one.
- 2026-12-28 · Limit: a joint on a sphere of many flat pieces takes seconds, because the engine reads the faces of the two bodies again.

## Outcome

Status: Done · the commit that closes this task · v0.912

## Method

Self-review: the diff was read file by file. Each place that decides by the kind names the two kinds, by `JointKinds.Of`. Another agent reviewed the code and the ADR: one low finding, the temporary marks, now in ADR-0893.
