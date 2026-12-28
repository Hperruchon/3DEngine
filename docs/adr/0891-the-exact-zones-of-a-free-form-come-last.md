---
id: 0891
title: The exact zones of a free form come last, and a check finds each lost face
status: Accepted
topic: Contracts, geometry, free form
date: 2026-12-28
supersedes: []
superseded-by: []
amends: ['0879']
amended-by: []
enforced-by: Design.Tests/FreeForm/UnfreedZoneTests.cs
notes: TASK-1760. Amends ADR-0879 item 8 - a cut, a hole and a union can follow a free base.
---

# ADR-0891 — The exact zones of a free form come last, and a check finds each lost face

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context
A free form must keep the exact faces of its cuts (`docs/design/sheets/forme-libre.md`, sections 3.5 to 3.7).
A pull can go through such a face or cut the part in two. The part must then never look good.

## Decision
1. The part is `((F + K) - V) + A`. F is the free skin, K is the kept matter, V holds the exact cuts and A holds the exact added matter.
   The exact kernel makes K, V and A. Manifold joins them to the mesh last, in this order. A row of steps gives the same part at each rebuild.
2. A cut, a hole and a union can follow a free base, and a base that has them can become free. This amends ADR-0879 item 8.
   Each other step after a free base stays refused with its reason.
3. A cut that opens on the free base is made longer at its opening, straight outward. An opening that is not straight is refused.
   Added matter that touches or leaves the free base is refused.
4. After the join, each exact face is found again and compared with its expected face. A vertex that is more than 1e-7 mm from its plane, a second piece
   or a lost part of a face gives a refusal with a place. One case is accepted: a cut that is shorter at its open end.
   It gives `W-FREE-FACE-GONE` and "it depends", with the useful depth. When later matter fills a part of a cut, no depth is known.
5. `KeepMatter` records a thickness around one convex cut in the log. `GetUnfreedZones` gives each zone, its word and the ledge of a thickness to try.
   K comes from planes that move out by the thickness, not from a rounded skin. So the matter is never thinner than the thickness.
6. A pull that gives a refusal is refused. A new size that gives a refusal keeps the last good form with a fault (ADR-0879 item 7).

## Consequences
- The saved file has no new field. The log has one new command name, so an older version of the app does not open a project that uses it.
- No old project changes: a step after a free base was refused before.
- The checks of walls, clearance and mass still say "not verified" (B9.5).
