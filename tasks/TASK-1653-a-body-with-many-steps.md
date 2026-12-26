---
id: 1653
title: A body with many steps, and the rebuild of an independent copy
status: Done
phase: P0.521
opened: 2026-12-26
depends-on: []
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0054, 0055, 0058, 0059, 0060, 0076, 0083, 0089, 0112, 0143, 0180, 0181, 0185, 0191, 0198, 0245, 0246, 0262, 0263, 0265, 0275, 0286, 0299, 0304, 0602, 0607, 0608, 0609, 0616, 0617, 0618, 0620, 0814]
writes:
  create:
    - Design.Core/Features/DeepWalk.cs
    - Design.Tests/Features/LongChainTests.cs
    - docs/adr/0822-a-long-walk-continues-on-a-new-stack.md
    - tasks/TASK-1653-a-body-with-many-steps.md
  modify:
    - Design.Core/Features/KernelProjection.cs
    - Design.Core/Features/Regeneration.cs
    - Design.Core/Queries/CutMass.cs
    - Design.Core/Queries/HiddenParts.cs
    - Design.Core/Queries/LidCatch.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/LidShape.cs
    - Design.Tests/Commands/MakeIndependentTests.cs
    - Design.Tests/Features/KernelWalkTests.cs
    - Design.Tests/Governance/DeterminismCallGateTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0811-parallel-runs-give-the-same-bytes.md
    - docs/adr/README.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - CLAUDE.md
---

## Context
R-0106 and R-0108. A long chain of steps stopped the program. A Union that holds an independent copy could not rebuild.

## Goal
A body with thousands of steps gives its answers. A body that holds an independent copy follows its other part.

## Scope (in)
- `DeepWalk`: a walk over the steps of a body continues on a new stack after each 32 steps.
- Its calls in each walk that calls itself: the exact solid, the curves, the placement, the rebuild, the mass, the hidden parts, the catch, the hollow, the lid.
- The tests of an independent copy in a Union, a Cut and a common part.

## Scope (out)
- A change of a calculation, of the shape of a body or of a saved form.
- A limit on the number of steps.

## Acceptance criteria
- [x] A Union, a Cut and a common part with an independent copy follow the new size of their other part. The triangles agree with the exact solid.
- [x] A chain of 3000 moves takes a new size, and a hole after it has its mass.
- [x] Each kept project opens with the same design.

## Progress
- 2026-12-26: R-0108 has no fault now. The commit b546fbb1 of 2026-12-25 (ADR-0609, item 7) corrected it. With its rebuild made to fail again, the 12 new
  cases fail.
- 2026-12-26: R-0106, measured before the repair: 700 moves of a box passed, and 1500 stopped the program in the rebuild. With the repair, 5000 pass.
- 2026-12-26: each of the seven files was put back to its direct call, one at a time. The test program stopped each time.
- 2026-12-26: the first quick check failed: `DeterminismCallGateTests` refuses a new thread in the log path (ADR-0811). ADR-0822 gives the reason, and the list
  names `DeepWalk.cs` for `Thread` only. The gate still refuses `Thread` in another file and `Task.Run` in this one.

## Outcome
Status: Done · the commit that closes this task · v0.774

## Method
Mechanical: the calls of `DeepWalk`.
Judgement:  a new stack in place of a list. The steps keep their code, so no answer can change. A list needs a second form of each step.
Weakest:    the chains of the tests are moves, and one hole. 32 steps of another kind take more of the stack, and nobody measured each kind.
Self-review: the diff was read before the commit. No lock is held around a walk, so a new thread cannot wait for its caller.
