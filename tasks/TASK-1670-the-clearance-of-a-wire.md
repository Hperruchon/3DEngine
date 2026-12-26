---
id: 1670
title: The clearance of the path of a wire
status: Done
phase: S5.14
opened: 2026-12-26
depends-on: [1669]
governed-by: [0289, 0614, 0824, 0828, 0834]
writes:
  create:
    - tasks/TASK-1670-the-clearance-of-a-wire.md
    - Design.Core/**
    - Design.Tests/Wiring/WireClearanceTests.cs
  modify:
    - tasks/TASK-1670-the-clearance-of-a-wire.md
    - Client.App/Texts/fr.json
    - Design.Core/**
    - Design.Tests/Wiring/WireClearanceTests.cs
    - Design.Tests/Wiring/WirePathTests.cs
    - Design.Tests/Wiring/PlugAccessTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Electric/Cases/**
---

# TASK-1670 — The clearance of the path of a wire

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.14 of `docs/design/order.md`. A check says if the wire of a path and its plug pass between the bodies. ADR-0834, items 5 to 7, gives the rules.

## Scope (out)

- The other wires, the hand of the person, and the window (S5.8).

## Acceptance criteria

- [x] Case 34 has its answers, and the plug of case 29 passes the hole of 12 mm and not the hole of 10 mm.
- [x] A mesh part is counted, or the word is "not-verified".

## Progress

- 2026-12-26: The calculation, its query and its tests are written.
- 2026-12-26: Another agent reviewed S5.13 and S5.14 and accepts ADR-0834. Its four findings are corrected, each with a test: a very small turn, the tip of a cone, a cable that is too short, and
  a new path for one wire of two. Its second look, at the correction only, has no finding.
- 2026-12-26: Two French texts of S5.13 had a straight apostrophe. They are corrected.

## Outcome

Status: Done

## Method

- Mechanical: case 34, each word, and 60 random boxes against points on the true arc. Two planted faults fail: the radius of the wire, and the depth of a round face.
- Weakest: the way of the plug. It is one direct way or one of 26 moves from the side, so "depends" is frequent in a narrow place.

Self-review: a missing number, an unread body and a search that is too long never give "good".
