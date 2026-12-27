---
id: 0881
title: A fixing is one record that names its pieces of hardware and its holes
status: Accepted
topic: Contracts, assembly
date: 2026-12-27
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Commands/FasteningTests.cs
notes: Row B11.6, TASK-1743. Information is only added to the saved files. An old project keeps its bytes and its answers.
---

# ADR-0881 — A fixing is one record that names its pieces of hardware and its holes

## Context

A screw, its nut, its washers and its holes must change together. A group of commands gives one undo, but no link after it.
`GroupRecord` (P18) holds bodies only, and it makes them rigid. Thus no present record can hold a fixing.

## Decision

1. `FasteningRecord` has an id, a hold, the body under the head, the body that holds, the pieces and the holes. The hold is `direct` or `through`.
2. `SetHole` changes the diameter and the depth of a `Hole`, and the body follows. A hole of a fixing is a usual `Hole`.
3. `AddFastening` is refused if the pieces and the holes do not make the fixing. A `direct` fixing has one screw and no nut, and its thread hole is
   0.70 to 0.85 of the screw. A `through` fixing has one screw and one nut. Each other hole goes through and is wider than the screw. All pieces have
   the size of the screw. The hole of the other body is under the seat of the screw and of the nut, and is open to the screw. A sheet with no value refuses.
4. `SetFastening` changes the hold and the holes, with the same judge. `SetHardware` is refused if the fixing does not fit after it.
5. `RemoveFastening` removes the record only. `RemoveHardware` and `RemoveFeature` refuse a piece or a hole that a fixing names.
   One group of commands places, changes or removes the whole fixing: all or nothing, and one undo.
6. `GetFastenings` calculates the fault at each read, and names what is not judged: the common axis, the thread length, the free length, the offset, the side of a washer, the strength.
   `SetHole` on a hole of a fixing, and `RemoveBody` on its body, give the warning `W-FASTENING-NOT-JUDGED`.

## Alternatives

- `CutForHardware` of the plan. A round step is a `Hole` now. B11.7 can add this command for the pocket of a nut.
- One command that makes all. It would copy four commands, and the group already gives all or nothing.
- The holes grow with the screw. A larger hole can cut a thin wall without a word.
- The asked force, the stay and the opening of the plan. Nothing reads them now. An optional field costs nothing later.

## Consequences

- `SetHole` alone can make a fixing that does not fit, because a group needs this step. The warning says it, and `GetFastenings` gives the fault.
- A change of the pieces of a fixing is a remove and an add in one group.
