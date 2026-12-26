---
id: 0820
title: The app lists the thin zones of a part, and says how far a plate bends and when a bar buckles
status: Active
phase: S4.2
opened: 2026-12-26
depends-on: [1617]
governed-by: [0004, 0013, 0016, 0018, 0019, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0276, 0288, 0289, 0290, 0291, 0292, 0298, 0299, 0301, 0302, 0304, 0401, 0404, 0405, 0406, 0407, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0614, 0616, 0801, 0803, 0805, 0807, 0808, 0810, 0812, 0813, 0814, 0815]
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
    - Design.Mechanics/Bars/HeldBar.cs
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

- [x] STR-21 and STR-22 pass, and their planted errors fail.
- [x] Box 1 gives four walls, one floor, one lid and two arms, each with its held edges.
- [x] The thinnest wall of `CheckWallsAndGaps` is in the list.
- [x] A zone outside a law has a reason and no number.

## Progress

- 2026-12-26: The row is open.
- 2026-12-26: The laws, the list of zones, the query, their tests and ADR-0407 exist. The review by another agent is next.
- 2026-12-26: The review refused ADR-0407. One critical, one high, two medium and one low finding are corrected: a free block as a holder, a wide holder that is too stiff,
  a contact of 0.002 mm, a search with no limit, and `notCounted` in the guide. The second look is next.
- 2026-12-26: The second look found one high and one medium finding. The high side of a bridge is now an arm with one free end, a panel needs a ring of thick material, and a
  search that stops keeps its zones. The third look is next.
- 2026-12-26: Main at v0.757 is in the branch. There are 123 commands and 55 queries, counted in the code.
- 2026-12-26: The third look accepted ADR-0407, with two medium findings and one low finding. Each of the three small terms of the holders has a test now. The documents say which
  support the numbers suppose.
- 2026-12-26: `main` at v0.759 was taken in. The conflicts were in the ledger, the two pages of `docs/fr/` and the test floor.
- 2026-12-26: `main` at v0.760 was taken in, with two repairs of tests that failed by chance (P0.516, P0.517). The conflict was in the ledger.

## Outcome

Status: Done · the commit that closes this task · v0.760

## Method

Self-review: another agent looked three times. The first look found 1 critical, 1 high, 2 medium and 1 low finding. The second look found 1 high and 1 medium finding.
The third look found 2 medium and 1 low finding. All are corrected, and the reviewer accepted ADR-0407 at the third look. The corrections of the third look had no further look.
A judge with its own model of blocks compared the list on 48,000 random bodies, each in one of three turns. It found one false held side beside an arm, and it is corrected: that
side is now `partly-held`. The second way for the plates is finite differences at five ratios. Five faults were planted and each one failed a test: a holder of 1.2 h,
no `partly-held`, a series with no sign, a low side of 1/2, and a tongue with the ends of a bridge.
After the second look, the seven bodies with a soft link failed on the old code with the numbers of the review, and they pass now. The judge for the new high sides is 420 random
bodies in bricks with 27 nodes, and random springs in `PlateTests`.
A floor with 2,500 pockets stops after 17 seconds with `complete` false and 334 MB.
After the third look, each of three terms was set to 0 in turn, and one test failed each time: the ring of a panel, the bend of the holder of a bridge, and the turn of the
holder in the low side of the buckling force. The truth of the holder comes from bricks with 27 nodes. The same bricks give 0.283 mm for the tray where the review has 0.280 mm.
