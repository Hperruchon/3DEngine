---
id: 1717
title: The end of the ribs, the repeats and the mirrors
status: Active
phase: B6.8
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0316, 0606, 0614, 0617, 0824]
writes:
  create:
    - tasks/TASK-1717-end-of-ribs.md
    - Design.Tests/Scenarios/RibsSetTests.cs
    - Client.App.Tests/MockUpTasksTests.cs
  modify:
    - docs/**
    - tasks/TASK-1717-end-of-ribs.md
    - Design.Tests/Scenarios/**
    - eng/scenario-run/**
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1717 — The end of the ribs, the repeats and the mirrors
## Goal
Row B6.8. A fresh agent judges the ribs, the repeats and the mirrors with ten faulty parts and five good parts of its own.
Out of scope: a correction of the product code, and the skipped row B6.7.
## Acceptance criteria
- [x] Ten faulty parts: zero "good".
- [x] The good parts are accepted, and one of them has 72 ribs. Its time is measured.
- [x] The good parts are the same after undo, redo, save and open (REP-15).
- [x] The five tasks of the mock-up: each one has a test, or this file says why not.
## Method
- The answers come from the design sheet and from a calculation by hand. The agent did not read the code of the checks or the expected words of the old cases.
- Commit 1528f5c09 freezes the answers. No run came before it.
- Score as frozen: right word 10 of 10, right place 9 of 10, "good" on a fault 0 of 10, good parts 5 of 5.
- Two expected answers changed after the run. The ribs into the shelf: the message gives the foot of the first rib, not the shelf.
  The plate that becomes too short: the engine refuses to measure a body with a fault, so the case reads its box, not its volume.
- Local Debug runs on the PC: one step with 72 ribs took 230 to 298 ms. The sheet asks for less than 1 s for 60 ribs. No run on the phone.
- Tasks 1, 2 and 5 of the mock-up have parts in StartSheetTests, HollowToolTests, LidCardTests, FunctionToolTests and CheckListTests.
  No window test corrects a gap (task 2). The making list (task 5) is in milestone 7. Task 4 waits for row C9.
- Task 3 is the new chain in MockUpTasksTests. The write set grew for it: Design.Tests cannot hold a window test.
- Open fault, not corrected: a box 100 x 60 x 30 is hollowed by 2.4 with the inside size kept. `GetFaces` names its outside faces,
  but `GetFaceAt` answers E-DATUM-FACE-NOT-FOUND. A tap on that wall thus makes no ribs, and task 3 is not possible by hand there.
  The test makes the ribs by a command and holds the present refusal.
- The first form of MockUpTasksTests had no DearImGui collection, and a run with StartSheetTests stopped forever. The class has it now.
  The seven window classes pass together, 86 tests in 34 s. `DeviceCollectionTests` holds this rule.
Self-review: the diff holds tests and documents only. The test of task 3 must change when the open fault is corrected.
## Outcome
Status: Active
