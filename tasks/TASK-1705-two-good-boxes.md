---
id: 1705
title: The two good boxes of the boxes stop 1
status: Done
phase: P0.536
opened: 2026-12-26
depends-on: []
governed-by: [0200, 0239, 0289, 0614, 0618, 0824, 0859]
writes:
  create:
    - tasks/TASK-1705-two-good-boxes.md
    - docs/adr/0859-a-shallow-passage-is-not-verified.md
    - Design.Core/Queries/ShallowPassage.cs
    - Design.Tests/Queries/ShallowPassageTests.cs
  modify:
    - docs/**
    - Design.Core/Queries/**
    - Design.Tests/**
    - Client.App/TurnHandle.cs
    - Client.App/Texts/**
    - Client.App.Tests/JointTurnTests.cs
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1705 — The two good boxes of the boxes stop 1

## Goal
Correct the two wrong answers on good boxes that R-0201 gives. A drawn catch is "not verified", and a far round face raises no doubt.
## Scope (out)
- To understand a drawn catch. The new second set with new numbers. A change of an expected answer, except four lines of the drawn good box 1.
## Acceptance criteria
- [x] The way out and the order of the drawn good box 1 are "not-verified", with the reason. Fault 1-E gives 82 mm.
- [x] A deeper, longer or tight overlap, and a wall after a passage, stay "refused" with their own distance (`ShallowPassageTests`).
- [x] The gap of the bits is "good" with the far knuckle. A near round post keeps "not-verified" (`CheckFitsTests`).
- [x] The committed faults keep their word: set 1, set 2, `CheckTravel`, `CheckAssemblyOrder` and the lid tests.
## Method
- The two wrong answers were seen first with `eng/scenario-run`. After the change, set 2 has no wrong answer in the two boxes.
- With `--commands`, the box keeps its four old differences: three of the lid shape and the touch way.
- A slow judge of cells and 1,100 random sliding boxes: the order agrees each time. The travel missed two overlaps shorter than 1 mm. True circles and 660 pockets: no false "good".
- A lid pressed from two sides became "not-verified" in set 1 (K-B). Item 2e of ADR-0859 corrects it.
- Planted faults: no need of air for a squeezed body, and no depth for the round face. Three cases failed.
Self-review: the first form of the rule changed catches from the lid tool. `SameCut` keeps them on ADR-0618. The reviewer found a false "good" of the order: a sweep past its limit opened a way. The known stop now stays, and an overlap at rest needs no sweep (`A_Limit_Of_The_Sweeps_Never_Opens_A_Way`).
## Outcome
Status: Done · the commit that closes this task · v0.853
