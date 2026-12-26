---
id: 1229
title: The catch of the lid that slides
status: Done
phase: B5.5
opened: 2026-12-26
depends-on: [1225]
governed-by: [0004, 0007, 0012, 0016, 0018, 0019, 0021, 0025, 0028, 0029, 0031, 0033, 0037, 0060, 0072, 0083, 0089, 0112, 0143, 0153, 0155, 0158, 0180, 0181, 0191, 0193, 0194, 0195, 0196, 0197, 0198, 0200, 0206, 0226, 0231, 0235, 0237, 0239, 0240, 0242, 0245, 0247, 0249, 0254, 0255, 0259, 0262, 0263, 0265, 0275, 0276, 0283, 0286, 0288, 0289, 0290, 0291, 0292, 0305, 0404, 0405, 0602, 0606, 0609, 0611, 0616, 0617, 0618, 0800, 0805, 0807, 0810]
writes:
  create:
    - Client.App.Tests/LidTextsTests.cs
    - Client.App/Texts/LidTexts.cs
    - Design.Core/Queries/LidCatch.cs
    - Design.Core/ShapeSteps/LidArms.cs
    - Design.Tests/Lids/LidCatchTests.cs
    - docs/adr/0618-the-catch-of-the-lid-that-slides.md
    - tasks/TASK-1229-the-catch-of-the-lid-that-slides.md
  modify:
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Core/Commands/CutForLidCommand.cs
    - Design.Core/Commands/CutForLidCommandHandler.cs
    - Design.Core/Commands/SetLidCommand.cs
    - Design.Core/Commands/SetLidCommandHandler.cs
    - Design.Core/Queries/CheckAssemblyOrderQuery.cs
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Core/Queries/CheckTravelQuery.cs
    - Design.Core/Queries/CheckTravelQueryHandler.cs
    - Design.Core/ShapeSteps/LidCutStep.cs
    - Design.Core/ShapeSteps/LidShape.cs
    - Design.Core/ShapeSteps/LidStep.cs
    - Design.Core/ShapeSteps/ShapeStep.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Lids/LidTests.cs
    - Design.Tests/Mechanics/CatchTests.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Objects/ObjectFile.cs
    - Design.Tests/Objects/ObjectFileTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - docs/adr/0239-the-overlap-of-a-joint-pair-is-a-fault.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/sheets/resistance.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  delete: []
  forbid: []
---

# TASK-1229 — The catch of the lid that slides

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B5.5 of `docs/design/order.md`. B5.2 made the lid that slides, and it can fall. The good file of box 1 has a drawn catch.

## Goal

A lid that slides can have two arms with a hook, its box gets the two bumps, and the checks know that only a hook and its bump overlap on the way.

## Scope (in)

- Nine optional fields of `CutForLid` and `SetLid` for the catch.
- `CheckTravel` and `CheckAssemblyOrder` move the lid against the box without its bumps, then measure each hook against its bump.
- The sentence of the card of a lid with no catch.

## Scope (out)

- The force and the word of the catch (B5.6), the window (B5.3), the hinge (B5.8), the clip (B5.10) and `lipRise` (B8.4).

## Acceptance criteria

- [x] The sizes and the volumes are those of `objects.md` 3.2, within 0.01 mm.
- [x] `CheckWallsAndGaps` gives 1.6 for the box with its two bumps and for the lid.
- [x] Only a hook and its bump may overlap, at most 1.125 mm. A moved hook and a second part at the same place are a contact.
- [x] A bump with no hook in front of it is refused, and K-B is refused.
- [x] A lid with no catch keeps its shape, and the card says that it can fall.

## Outcome

Status: Done · the commit that closes this task · v0.742

## Method

Mechanical: the texts, the lists and the counts.
Judgement:  which part of the lid is a hook after another step cut it, and that a bump with no hook gives a refusal and no free way.
Weakest:    the catch has a shape but no force. B5.6 gives the word.
Self-review: I read the diff of each file. I removed a second reading of the arms, and the comment of `CatchTests` now says which test measures the volume.
             Another agent reviewed the change and the first correction, and it accepts ADR-0618 with the correction of the fixed joints.

## Progress

- 2026-12-26: opened on the branch `b5-5-catch`. The shape, the two checks and their tests are written. A second calculation in the tests gives the touch and
  the overlap for six random catches in the six directions. Five planted faults on the calculation: four made a test fail at once, and the limit of 1.125 mm did not.
  A new test at 1.12 and 1.13 mm holds it, and the same fault now makes it fail.
- 2026-12-26: another agent reviewed the change. It found no hidden contact in 168 random cases. One high finding is corrected with two tests: a content of the box or
  a part beside the box made the lid "stuck". A lid that is a copy or a mirror has no catch for the checks, and ADR-0618 and the limits now say it.
- 2026-12-26: the quick check found a question about the type of a step outside `ShapeSteps`, and two French texts with a wrong space. Both are corrected.
  After the rebase on v0.736, the floor of the tests is counted again.
- 2026-12-26: the reviewer looked at the correction on 168 random blocks: no hidden contact, and the high finding is closed. One medium finding: the order of assembly
  knew the groups and not the fixed joints, so a plate that a joint fixes on an arm gave "pass". It now follows the fixed joints, and the test of the plate holds it.
- 2026-12-26: closed at v0.742, after a rebase on v0.741.
