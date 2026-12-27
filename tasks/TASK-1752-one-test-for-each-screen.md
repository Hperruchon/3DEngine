---
id: 1752
title: One test opens each screen of the window, and Back closes the camera card and the colour card
status: Done
phase: P0.558
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824, 0884]
writes:
  create:
    - tasks/TASK-1752-one-test-for-each-screen.md
    - Client.App.Tests/EachScreenTests.cs
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Client.App.Tests/OldProjectWindowTests.cs
    - Client.App.Tests/ResponsiveLayoutTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/Window/ColourCard.cs
    - Client.App/Window/PartFold.cs
    - Client.App/Window/WindowFrame.cs
    - docs/fr/choix-faits-sans-toi.md
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/**
---

# TASK-1752 — One test opens each screen of the window, and Back closes the camera card and the colour card

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The owner asked for this on 2026-12-27. A new tool, page or card gets the common checks with no new test code.

## Acceptance criteria

- [x] One theory reads the command list of the window. Each case opens a screen, draws it, measures it and closes it.
- [x] The settings are a phone and a desktop, French and English, an empty document and kept projects.
- [x] A refusal of a command shows as a text, and the window continues.
- [x] A piece of `Client.App/Window/` that no case reaches fails by its name, or has a reason in a list of 19 names.
- [x] The class runs in less than 60 seconds.

## Progress

- 2026-12-27 · Faults found and corrected: Back did not close the camera card and the colour card. On a phone, the colour chips and the name of a part were smaller than a finger.
- 2026-12-27 · Injection, removed after: the old way Back and the old gap of the chips: 2 cases fail. A piece that nobody draws: the check of the pieces names it.
- 2026-12-27 · Injection, removed after: a new card with its command gets its cases with no change of the test. They find its small button and that Back does not close it.
- 2026-12-27 · Limit: the check "opening writes nothing" had no injection. The class runs again 438 of the 4,782 lines that the deleted tests alone ran.

## Outcome

Status: Done · the commit that closes this task · v0.899

## Method

Self-review: the diff was read again. The injections were restored from saved copies.
