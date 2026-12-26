---
id: 0820
title: The app lists the thin zones of a part, and says how far a plate bends and when a bar buckles
status: Active
phase: S4.2
opened: 2026-12-26
depends-on: [1202, 1617]
governed-by: [0004, 0007, 0013, 0016, 0019, 0025, 0028, 0029, 0057, 0058, 0072, 0131, 0250, 0275, 0276, 0288, 0289, 0290, 0291, 0292, 0295, 0302, 0604, 0614, 0800, 0801, 0802, 0803]
writes:
  create:
    - tasks/TASK-0820-the-thin-zones-of-a-part.md
    - Design.Core/Queries/GetThinZonesQuery.cs
    - Design.Core/Queries/GetThinZonesQueryHandler.cs
    - Design.Core/Queries/ThinZones.cs
    - Design.Mechanics/Bars/Plate.cs
    - Design.Tests/Mechanics/PlateTests.cs
    - Design.Tests/Queries/GetThinZonesTests.cs
    - docs/adr/0407-the-thin-zones-of-a-part.md
  modify:
    - tasks/TASK-0820-the-thin-zones-of-a-part.md
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CheckBendingQueryHandler.cs
    - Design.Mechanics/Bars/Bar.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0276-the-long-checks-run-after-the-serial-section.md
    - docs/adr/0803-the-bar-in-a-solid-and-the-check-of-its-bending.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/resistance.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Data/Cases/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0820 — The app lists the thin zones of a part, and says how far a plate bends and when a bar buckles

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S4.2 of `docs/design/order.md`. `CheckBending` judges one thin bar with one held end. No query finds the walls, the floor and the arms of a part.

## Goal

An agent asks for the thin zones of a body, and gets each one with its faces, its kind, its sizes, and its bend and buckling force when a law covers it.

## Scope (in)

- The laws of a plate on four edges, of a bar on two supports and of a bar in compression: `Design.Mechanics/Bars/Plate.cs`.
- The list of the thin zones of a solid, with the held edges of each one: tongue, bridge, wall, panel.
- The query `GetThinZones`, outside the serial section (ADR-0276).

## Scope (out)

- The window: no lane B file changes. A plate with three held edges and a compressed plate: S8.12. A saved question: B5.6.

## Acceptance criteria

- [ ] STR-21 and STR-22 pass, and their planted errors fail.
- [ ] Box 1 gives four walls, one floor, one lid and two arms, each with its held edges.
- [ ] The thinnest wall of `CheckWallsAndGaps` is in the list.
- [ ] A zone outside a law has a reason and no number.

## Progress

- 2026-12-26: The row is open.

## Outcome

Open.

## Method

Self-review: open.
