---
id: 1731
title: The library has the sheets of the screws, nuts, washers, inserts and hexagon keys
status: Done
phase: B11.2
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0604, 0614, 0824, 0873]
writes:
  create:
    - tasks/TASK-1731-screws-and-tools.md
    - docs/adr/0873-the-sheets-of-screws-and-tools.md
    - Design.Values/Library/fastener/**
    - Design.Values/Library/tool/**
    - Design.Core/Data/FastenerRules.cs
    - Design.Tests/Data/FastenerSheetTests.cs
  modify:
    - docs/**
    - tasks/TASK-1731-screws-and-tools.md
    - Design.Values/Design.Values.csproj
    - Design.Values/Library/SheetLibrary.cs
    - Design.Contracts/Data/DataSheetRecord.cs
    - Design.Core/Data/DataKeys.cs
    - Design.Core/Data/DataSheetText.cs
    - Design.Tests/Data/DataSheetTests.cs
  forbid:
    - Design.Core/Fasteners/**
---

# TASK-1731 — The library has the sheets of the screws, nuts, washers, inserts and hexagon keys
## Goal
Give the families `fastener` and `tool` with the confirmed numbers of `vis-montage`, section 4.1.
Out of scope: the bearings, the pins, the wood screws, the screwdriver, the hand, the window, and `ScrewTable` (row B11.3).
## Acceptance criteria
- [x] Five bad sheets are refused: low above high, corners, head, lengths, and an insert with no maker. The four with a wrong value name its line.
- [x] DAT-117: the depth 1.75 of the countersunk screw M5 has the state `unconfirmed`.
- [x] DAT-118: the two makers have their own holes and walls. A sheet of an insert with no maker and no model is refused.
## Method
- The numbers come only from section 4.1. A second typing in the test compares the main tables. All the others were compared by eye.
- No calculation reads the new sheets now, so the word "not verified" of DAT-117 and DAT-118 is shown by the state and by the refusal.
Self-review: the diff changes no check that says "good" and no saved form. `SetDataValue` does not pass the new rules (ADR-0873).
## Outcome
Status: Done · the commit that closes this task · v0.868
