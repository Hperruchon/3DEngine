---
id: 1698
title: The English texts and five small corrections
status: Done
phase: P0.279
opened: 2026-12-26
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1698-english-texts-and-small-corrections.md
  modify:
    - docs/**
    - tasks/TASK-1698-english-texts-and-small-corrections.md
    - Client.App/**
    - Client.App.Tests/**
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - docs/reviews/**
---

# TASK-1698 — The English texts and five small corrections

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row P0.279 of `docs/design/order.md`. The English texts of the window are correct and clear. Five small corrections go with it.

## Scope (out)

- The French texts. The order of the keys. The reviews.

## Acceptance criteria

- [x] Each English text was read against its French text. The wrong and unclear texts are corrected.
- [x] A missing text makes a test fail. `WindowTextGateTests` already holds this, so the task adds no test.
- [x] T226: the group `@design` of `slow-tests.txt` has `Design.Values`.
- [x] The comments of `Theme.cs`, `WindowFrame.cs` and `WindowAction.cs` do not speak of the old window.
- [x] `docs/design/objects.md` gives 2.23 for case 4-C.

## Progress

- 2026-12-26: 115 English texts changed. The window uses "part" for "body" and "Touch" for "Tap". 11 test files follow.

## Outcome

Status: Done · the commit that closes this task · v0.841

## Method

- T228 stays open. The build of the phone project adds 76 seconds on a first build, and 56 seconds after a change in `Client.App`. The limit is one minute.
- V258 stays open. Its correction changes more than ten lines, in the interface `IDocumentFiles` and in its tests.
- The times come from one busy PC.
Self-review: the diff of `en.json` changes values only, with no new key and no new order.
