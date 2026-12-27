---
id: 0837
title: A kind of a joint that the code does not know stops at each place
status: Done
phase: S11.1
opened: 2026-12-27
depends-on: []
governed-by: [0193, 0231, 0237, 0289, 0290, 0614, 0807, 0824]
writes:
  create:
    - tasks/TASK-0837-no-silent-default-for-a-kind.md
    - Design.Core/Commands/JointKinds.cs
    - Design.Tests/Joints/JointKindTests.cs
    - Client.App.Tests/JointKindTests.cs
  modify:
    - Design.Core/Commands/AddJointCommandHandler.cs
    - Design.Core/Commands/JointFollow.cs
    - Design.Core/Commands/JointResults.cs
    - Design.Core/Commands/JointTree.cs
    - Design.Core/Commands/MechanicsResults.cs
    - Design.Core/Commands/ParentPass.cs
    - Design.Core/Commands/SetJointLimitsCommandHandler.cs
    - Design.Core/Commands/SetJointValueCommandHandler.cs
    - Design.Core/Data/OrderText.cs
    - Design.Core/Export/UrdfExport.cs
    - Design.Core/Mechanics/MachineDrives.cs
    - Design.Core/Mechanics/MachineReader.cs
    - Design.Core/Mechanics/MachineTree.cs
    - Design.Core/Mechanics/GroundScene.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionContact.cs
    - Design.Core/Mechanics/MotionGround.cs
    - Design.Core/Mechanics/MotionOrders.cs
    - Design.Core/Mechanics/StanceCheck.cs
    - Design.Core/Queries/CheckStrengthQueryHandler.cs
    - Design.Core/Mechanics/SensorSettings.cs
    - Design.Core/Mechanics/TransmissionKinds.cs
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Design.Core/Queries/CheckPosesQueryHandler.cs
    - Design.Core/Queries/CheckTravelQueryHandler.cs
    - Design.Core/Queries/GetFreeMotionsQueryHandler.cs
    - Design.Core/Queries/GetMotorsQueryHandler.cs
    - Design.Core/Queries/GetSpringsQueryHandler.cs
    - Design.Core/Queries/GetTransmissionsQueryHandler.cs
    - Design.Core/Wiring/WireMotion.cs
    - Design.Core/Wiring/WireSection.cs
    - Client.App/BodyActions.cs
    - Client.App/ConstraintCard.cs
    - Client.App/ConstraintMarks.cs
    - Client.App/ConstraintTree.cs
    - Client.App/JointGizmo.cs
    - Client.App/LidPlan.cs
    - Client.App/LidPlan.Read.cs
    - Client.App/PreviewTexts.cs
    - Client.App/SessionDrives.cs
    - Client.App/SessionMotion.cs
    - Client.App/TurnHandle.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/DriveTool.cs
    - Client.App/Window/JointControls.cs
    - Client.App/WindowDispatch.WireTravel.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - Design.Mechanics/**
    - Design.Tests/Joints/Cases/**
---

# TASK-0837 — A kind of a joint that the code does not know stops at each place

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The two new kinds of S11.2 cannot pass a check in silence. Today an unknown kind is inside each limit, has no free motion, or counts as a slider or as a fixed joint.

## Acceptance criteria

- [x] A search of the day gives the places that decide on a kind (case JNT-09, "readings"). A test does this search again, so a new silent place fails.
- [x] A kind that does not exist throws at each place (JNT-09, c).
- [x] Each kind of `JointRecord.Kinds` has its answer or a clear refusal at each place (JNT-09, d).
- [x] The behaviour of today does not change.

## Progress

- 2026-12-27 · Branch opened. The search finds the places in `Design.Core` and in `Client.App`.
- 2026-12-27 · `JointKinds.Of` takes one answer for each kind, so a new kind in it stops the compiler at each place that did not decide. The search of the day found 26 files in
  `Design.Core` and 15 in `Client.App`. 25 and 15 of them change.
- 2026-12-27 · `Design.Core/Queries/CatchReading.cs` stays as it is, because the open branch of B8.1 changes it. It looks for sliders, and each other kind gives "several joints", so a doubt.
- 2026-12-27 · Two planted errors, a silent default in `GetFreeMotions` and in `JointTree.InLimits`: four tests failed. Restored from a saved copy.
- 2026-12-27 · Review: the motion reads its own list of kinds (`JointKind` of `Design.Mechanics`), and each kind that is not a pivot counted as a slider at eight places. A second form of
  `JointKinds.Of` takes this list, seven more files use it, and the search of the test reads both lists.
- 2026-12-27 · Merge of `main` (v0.880): the counts of `eng/test-floor.txt` were in conflict. The counts of `main` plus 36 and 10 tests stay.

## Outcome

Status: Done · the commit that closes this task · v0.881

## Method

Self-review: a fresh agent (engine-review) read each changed line with no tests. No wrong answer for the four kinds. One medium finding (the list of kinds of the motion) and one low finding
(six imports with no use) are corrected. The text gate cannot follow `JointKinds` in a key of a text, so `ConstraintCard` keeps a `switch` whose last line throws.
