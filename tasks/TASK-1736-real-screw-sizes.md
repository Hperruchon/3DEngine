---
id: 1736
title: The check of a screw reads the real sizes from the sheets
status: Done
phase: B11.3
opened: 2026-12-27
depends-on: []
governed-by: [0255, 0256, 0289, 0305, 0614, 0824, 0873, 0875]
writes:
  create:
    - tasks/TASK-1736-real-screw-sizes.md
    - docs/adr/0875-the-real-sizes-of-a-screw.md
    - Design.Core/Fasteners/ScrewSizes.cs
    - Design.Tests/Queries/RealScrewSizesTests.cs
  modify:
    - eng/test-floor.txt
    - docs/**
    - tasks/TASK-1736-real-screw-sizes.md
    - Design.Core/Data/FastenerRules.cs
    - Design.Core/Fasteners/ScrewTable.cs
    - Design.Core/Queries/CheckScrews*.cs
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Core/Queries/ScrewWay.cs
    - Design.Tests/Assembly/BookcaseScenarioTests.cs
    - Design.Tests/Queries/**
  forbid:
    - Design.Contracts/**
---

# TASK-1736 — The check of a screw reads the real sizes from the sheets
## Goal
`CheckScrews` reads the sheets of TASK-1731 (its branch is the base). What `ScrewTable` duplicated goes away.
Out of scope: the records (B11.4), wood and the free space under the tip (B11.5), and the sheets of the sizes that have none.
## Acceptance criteria
- [x] C14, C15 and C25 of `vis-montage` give their expected numbers and words.
- [x] An unconfirmed size, a missing size and a typed size that breaks a rule never give `pass`: the answer is `undecided` with its reason.
- [x] The sizes M3 to M6 are in one place only, the sheets.
## Method
- ADR-0875 has the rules. An old project opens the same; ADR-0875 and the French page say which answers change.
- Judge: a separate closed formula, with the limits read from the files, on 380 random screws. No difference.
- Four planted faults, one for each new way to say `pass`. The tests caught each one.
- The new test found one false `pass`: a typed length of 12.9 to 13 mm for the length 12. It is corrected.
- Review by another agent: a false `pass` with a typed height of 0.5 mm, a wrong reason in `CheckAssemblyOrder`, and a `fail` with an unread body. A second look found a false `pass` with a typed face wider than the smallest head. All are corrected with a test.
Self-review: a doubt changes only a `pass`, and a `fail` stays. `Design.Contracts` does not change.
## Outcome
Status: Done · the commit that closes this task · v0.886
