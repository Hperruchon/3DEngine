---
id: TASK-1687
title: The space « Animer », the play bar and the one list « Ordres »
status: Active
phase: S3.8
opened: 2026-12-26
depends-on: [1682, 1627]
governed-by: [0289, 0614, 0808, 0824]
writes:
  create:
    - tasks/TASK-1687-animate-space.md
  modify:
    - tasks/TASK-1687-animate-space.md
    - Client.App/**
    - Client.App.Tests/**
    - Client.Core/Input/InputSamples.cs
    - Client.Vulkan/SdlInput.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
    - eng/test-floor.txt
---

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The space « Animer » has a play bar and one list « Ordres ». A person types an order, waits, pulls a part and undoes.

## Acceptance criteria

- [x] The hand, the typed text and the agent give the same stored orders.
- [x] Each fault of `screens.md` 6.4 that names S3.8 has its test.
- [x] The motion plays with no change of the project, and the parts come back to their place.
- [x] The space works at 1440 x 900, 384 x 823 and 360 x 640.

## Progress

- The reader and the writer of the lines, the list, the play bar.
- The pull by hand: it writes the typed line, and the same reader makes the order.
- The tests found that a press on a line of the list was lost on a phone: the sheet moved under the finger. The sheet now keeps its place until the end of the press.
- Control and K, a space and a digit open the list at its field in this space.

## Outcome

Status: Active

## Method

Self-review: the diff was read again after the pictures. A finger press that moved the sheet, a list that did not show its new line, and a cut text on the phone were corrected.

- The row calculates no word « bon ». It has no planted fault and no second reader (ADR-0824).
