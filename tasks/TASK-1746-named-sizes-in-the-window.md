---
id: 1746
title: Named sizes change in one gesture, and the person sees each part before
status: Done
phase: B17.15
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824, 0878]
writes:
  create:
    - tasks/TASK-1746-named-sizes-in-the-window.md
    - Design.Core/Queries/ProposeNamedSizeChangeQuery.cs
    - Design.Core/Queries/ProposeNamedSizeChangeQueryHandler.cs
    - Client.App/Window/NamedSizes.cs
    - Client.App/WindowDispatch.NamedSizes.cs
    - Client.App.Tests/NamedSizesTests.cs
  modify:
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Sizes/SizeFields.cs
    - Design.Tests/Sizes/NamedSizeTests.cs
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
    - docs/**
  forbid:
    - Design.Contracts/**
---

# TASK-1746 — Named sizes change in one gesture, and the person sees each part before

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Only the agent could use the named sizes. A person must change one in the window, and see each part that changes before the change.

## Acceptance criteria

- [x] SIZE-1, SIZE-2 and SIZE-11 pass. The preview names each part that changes and each new fault, and it changes nothing.
- [x] « Appliquer » changes the named size and its parts, and one undo gives all back.
- [x] The page has its pictures at 1440x900, 384x823, 823x384 and 360x640.
- [x] The time of a change with 12 links is measured on the PC. The phone is not measured.

## Progress

- 2026-12-27 · The query, the page, the tests, the pictures and the documents are written.
- 2026-12-27 · A refusal comes from its code, with a full text in both languages (window text gate).

## Outcome

Status: Done · the commit that closes this task · v0.895

## Method

Self-review: the preview text said that the change was done before it was; it now says that the part will keep its last good shape.
