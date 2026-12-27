---
id: 1738
title: The reader of the formulas of the named sizes
status: Done
phase: B17.18
opened: 2026-12-27
depends-on: [1732]
governed-by: [0289, 0295, 0824]
writes:
  create:
    - tasks/TASK-1738-size-formula-reader.md
    - Design.Values/SizeFormula.cs
    - Design.Values/Fraction.cs
    - Design.Tests/Sizes/SizeFormulaTests.cs
  modify:
    - tasks/TASK-1738-size-formula-reader.md
    - Design.Values/**
    - Design.Core/DiagnosticCodes.cs
    - Client.App/Texts/**
    - eng/quick-check/readers.txt
    - docs/**
  forbid:
    - Design.Contracts/**
    - Design.Tests/Sizes/Cases/**
---

# TASK-1738 — The reader of the formulas of the named sizes
## Goal
Read a formula, with exact fractions, names, units and limits. Out of scope: the commands, the saved sizes and the window (B17.4).
## Acceptance criteria
- [x] SIZE-3 to SIZE-6 give the values, the codes and the names of the files.
- [x] SIZE-15: more than 512 bits and 65 characters are refused. The 201 sizes of a project belong to B17.4.
- [x] A bad text gives a fault with a code and a position, and never an exception.
- [x] The code uses whole numbers only, so the bits are the same on each platform. The test runs on each system.
## Method
- `Client.Core/Numeric/Expression.cs` stays. It reads a sum in the number pad, in doubles, with `sqrt` and `pi`, which are no
  fractions. Its formula is not kept. It has no names, units, `min` or `max`. It is also on the render side, which has no link with `Design.*`.
- `Design.Kernel.Rational` is not used: `Design.Values` references no project (ADR-0295). `Units.Round` gives the nearest double.
- The sheet gave no code for 7/2 in a count. The code is `E-NAMEDSIZE-COUNT`, because the units are correct and the text is readable.
- Each size is calculated one time, before the formula that uses it. A formula uses 200 sizes at most. So the depth and the time have a limit.
- An id in braces counts as one character: the person sees a name. The caller compares the names (capitals, Form C): B17.4 has the list.
Self-review: the diff has only the files of the row. The limits, a lone surrogate, 64 parentheses and an empty text have a case.
- Two planted faults failed the test: the French comma read as a separator, and a sum that ignores the units. `UnusedGateTests` asks for no line: it counts a call `Read` that it cannot bind as a use. A line would fail the gate. B17.4 is the user.
## Outcome
Status: Done · the commit that closes this task · v0.872
