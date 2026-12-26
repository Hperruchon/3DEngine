---
id: 1681
title: The list of connections, the ready-made cable and « Corriger »
status: Done
phase: S5.10
opened: 2026-12-26
depends-on: [1679]
governed-by: [0289, 0614, 0812, 0824]
writes:
  create:
    - tasks/TASK-1681-the-list-of-connections-and-correct.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Wiring/**
    - Design.Tests/Wiring/**
  modify:
    - tasks/TASK-1681-the-list-of-connections-and-correct.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Wiring/**
    - Design.Electric/**
    - Design.Tests/Electric/ProtectionTests.cs
    - Design.Tests/Wiring/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
---

# TASK-1681 — The list of connections, the ready-made cable and « Corriger »

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.10 of `docs/design/order.md`. The tool « Câbler » lists the connections, connects a ready-made cable, and proposes corrections on request. Finding E294 is corrected first.

## Scope (out)

- The slower motion of « Corriger » (E7), and the wiring picture (E4).

## Acceptance criteria

- [x] E294: exchanged sides or a negative current never give "good".
- [x] Cases 9, 13, 20 and 27 show the right word at the right place in the window.
- [x] « Corriger » shows at most three corrections, each with its words before and after. None adds a refusal.

## Progress

- 2026-12-26: E294 is corrected in the pins, the fuse and the heat of a wire, and also in two more tests of the fuse with the same fault.
- 2026-12-26: The review found a false "good" in the short circuit of a fuse: rounding put a current between two rows of the table. It and four smaller findings are corrected, and each input is in the table.
- 2026-12-26: The check has a word for each wire behind a fuse, for the place of the fuse, and for the current of all pins of a card.
- 2026-12-26: The review of the words of the fuse found four false "good" (a second fuse, a shared minus wire, a near wire with no sheet, a pin that is input and output). They and the smaller findings are corrected, with each input in a table.
- 2026-12-26: The second look found no false "good". Its three false "refused" (a second plus pin, a wire with a missing length) are corrected, with two more inputs.
- 2026-12-26: The window has the list with its count of refused connections, the ready-made cable, and « Corriger » with a thicker wire, one wire for each motor and another fuse.

- 2026-12-26: The documents say what the window does now.

## Outcome

Status: Done · the commit that closes this task · v0.816

## Method

- Mechanical: one table holds the inputs of E294 and the same numbers in order. One planted fault: the direction of a current is forgotten, and the table fails.
- Pictures: 18, at three sizes. The list, a wire that depends and the corrections were looked at.
- Weakest: « Corriger » knows three kinds of correction. Case 9 has none of them, and the page says so. The library has no sheet of a ready-made cable.
- Not verified: the real phone.
Self-review: read the whole diff. The window calculates no word: each word of a correction comes from `CheckElectric` on a copy. The line of a short circuit now says "no wire joins plus and minus directly", so it does not disagree with the line of the fuse.
