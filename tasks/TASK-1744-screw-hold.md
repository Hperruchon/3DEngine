---
id: 1744
title: The check of a screw gives the force that it holds, with a low and a high side
status: Done
phase: B11.5
opened: 2026-12-27
depends-on: []
governed-by: [0255, 0256, 0289, 0614, 0824, 0873, 0875, 0882]
writes:
  create:
    - tasks/TASK-1744-screw-hold.md
    - docs/adr/0882-the-force-that-a-screw-holds.md
    - Design.Core/Fasteners/ScrewHold.cs
    - Design.Tests/Queries/ScrewHoldTests.cs
  modify:
    - eng/test-floor.txt
    - docs/**
    - tasks/TASK-1744-screw-hold.md
    - Design.Core/Queries/CheckScrews*.cs
    - Design.Tests/Queries/**
    - Design.Tests/Governance/unused-known-cases.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1744 — The check of a screw gives the force that it holds, with a low and a high side
## Goal
`CheckScrews` gives the hold of a screw straight in plastic, the weakest mode, and what it could not verify.
Out of scope: hardware (B11.4), the asked force and the load for months (B11.6), the nut and the insert in a design (B11.7), the window (B11.18).
## Acceptance criteria
- [x] C16, C17, C18, C19 and C33 of `vis-montage` give their expected numbers and words.
- [x] A missing, unconfirmed or typical value gives no low side, and so never "good".
- [x] The answer names the weakest mode, or no mode when no force is known.
## Method
- ADR-0882 has the rules and the limits.
- Judge outside the repository: a separate calculation on 300,000 random joints. No difference in a force or a word.
- 19 typed values at the edges, through the query. They found one fault: a mode with no known force was named. It is corrected with a test.
- Two planted faults: no factor 0.66, and no boss mode. The tests caught both.
- One review by another agent. It calculated C16 and C18 again with the same numbers. It found three faults, and each input is a test:
  a false "pass" with material under the tip in a second hole or body, the same with a sheet of the owner, and a high side too low with two plates.
- A second look at the correction found three more faults, each now a test that fails on the old code: another screw under the tip,
  a plate in the slot of a lid, and an own sheet with the key `6082-t6`. No review followed this last correction.
Self-review: a hold exists only for a screw that passes. A new doubt changes a `pass` to `undecided` only. No record and no code changes.
## Outcome
Status: Done · the commit that closes this task · v0.893
