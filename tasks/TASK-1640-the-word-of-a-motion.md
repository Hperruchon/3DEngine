---
id: 1640
title: The word of a motion
status: Done
phase: S3.6
opened: 2026-12-26
depends-on: [1627, 1629, 1631]
governed-by: [0004, 0007, 0013, 0016, 0018, 0019, 0028, 0029, 0033, 0037, 0060, 0072, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0276, 0288, 0289, 0291, 0292, 0298, 0299, 0301, 0302, 0304, 0401, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0616, 0800, 0801, 0805, 0807, 0808, 0809, 0810, 0812, 0813, 0815]
writes:
  create:
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionContact.cs
    - Design.Core/Mechanics/MotionOrders.cs
    - Design.Core/Queries/CheckMotionQuery.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - docs/adr/0815-the-word-of-a-motion.md
    - tasks/TASK-1640-the-word-of-a-motion.md
  modify:
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/RunsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/Analysis/CalculationRunner.cs
    - Design.Core/Analysis/ICalculationHandler.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Mechanics/Machine.cs
    - Design.Core/Mechanics/MachineDrives.cs
    - Design.Core/Mechanics/MachineReading.cs
    - Design.Core/Mechanics/MotionInputs.cs
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Mechanics/Motors/EffortInTime.cs
    - Design.Mechanics/Motors/FollowedOrder.cs
    - Design.Mechanics/Motors/MotorLoad.cs
    - Design.Mechanics/Motors/Transmission.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Http/RunsEndpointTests.cs
    - Design.Tests/Mechanics/MachineReaderTests.cs
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - Design.Tests/Mechanics/MotorTests.cs
    - Design.Tests/Mechanics/MotorWordTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0605-the-results-beside-the-project-and-the-one-runner.md
    - docs/adr/0808-the-motion-and-its-orders.md
    - docs/adr/0809-the-machine-of-a-motion.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  delete: []
  forbid: []
---

## Context

Row S3.6 of `docs/design/order.md`. A project kept a motion, but nobody could ask if its motors are strong enough.

## Goal

`CheckMotion` gives a word for each motor, each spring and the contact on the way, and it never says "good" when a value is missing (ADR-0815).

## Scope (in)

- The query with its short and its long form, its five codes, and the word of the kept answer in `GET /runs/{id}`.
- The findings E295, E296 and E300 to E303 of the review.

## Scope (out)

- The floor (S7.12), the air (S3.11), the current (S6.5), the window (S3.7) and the proposals (S3.10).

## Acceptance criteria

- [x] The case 45: a strong motor is good, and the body on the way is refused with its place and its instant.
- [x] A calculation stops in less than 0.2 s.
- [x] An agent finds a weak motor with `POST /runs`.
- [x] No planted fault gets "good".

## Outcome

Status: Done · the commit that closes this task · v0.756

## Method

Mechanical: the texts, the codes, the lists and the counts.
Judgement:  the lines of a machine that is not good, the spread of a sheet with no sides, and the limits of the contact.
Weakest:    a motor that is really late on a stiff machine takes up to half a minute on the PC.
Self-review: I read the diff of each file. The read found that a stepper got the word of a motor with a straight line; it is now "not verified".

## Progress

- 2026-12-26: opened on the branch `s3-6-motion`. A judge with the formulas of a slider compares the word of 250 random motors. Five planted faults on the word: the
  first tests did not see three of them (a play with no permitted gap, the friction, a supposed limit), so three new lines of a test hold them now.
- 2026-12-26: the reviewer found two false words "good" and two small faults, and they are corrected. A limit from a current or a part of the blocked effort did not
  use the low side of the sheet. The contact did not see a body between two places when two joints turn in opposite ways. The time of a protection now has its two sides.
  A test reads `W-MOTION-RESULT-NOT-SAVED` in a run.
- 2026-12-26: the second look has no finding. Rebased on v0.755. `volts` declares its unit, and the gates of the write and of a body with a fault cover `CheckMotion`: the contact line names the body and is not verified. Closed.
