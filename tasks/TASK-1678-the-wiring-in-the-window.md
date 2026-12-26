---
id: 1678
title: The wiring in the window
status: Done
phase: S5.8
opened: 2026-12-26
depends-on: [1670]
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1678-the-wiring-in-the-window.md
    - Client.App/**
    - Client.App.Tests/WiringToolTests.cs
  modify:
    - tasks/TASK-1678-the-wiring-in-the-window.md
    - Client.App/**
    - Client.App.Tests/**
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1678 — The wiring in the window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.8 of `docs/design/order.md`. The tool « Câbler » of the space « Assembler » adds an electric part, connects two pins, and shows the answer with its reason in plain words.

## Scope (out)

- The ready-made cable, the list of the connections, the conditions and « Corriger » (S5.10). A path that the person draws.

## Acceptance criteria

- [x] A person makes case 2 by hand, and each part and each wire has its word.
- [x] Each state has its picture on the PC, 384 x 823 and 360 x 640.

## Progress

- 2026-12-26: The tool, its texts and its tests are written. The pictures are looked at: an English text of the empty pad and an unclear sentence for an open circuit are corrected.
- 2026-12-26: The full window tests found four old lists of the tools with no « Câbler »: they have it now. On a phone with no part in the hand it comes first, because it can act.
- 2026-12-26: The gates found five faults of form, and they are corrected: a piece of the window uses no other piece, and « mm » and « ohm » come from the language files.

## Outcome

Status: Done · the commit that closes this task · v0.807

## Method

- Mechanical: the tests press each control of the window. The window calculates nothing: it asks `CheckElectric`, `CheckPlugAccess` and `CheckWirePath`.
- Weakest: the names of the sheets of the library are in the language of the maker.

Self-review: the first form gave « Bon » to the minus wire of a wrong circuit. A wire now holds each line of its two ends, and a test holds the word.
