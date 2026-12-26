---
id: 0239
title: The overlap of a joint pair is a fault
status: Amended
topic: Assembly, checks
date: 2026-12-14
supersedes: []
superseded-by: []
amends: ['0157', '0182', '0194', '0195', '0196', '0210', '0215']
amended-by: ['0616', '0618', '0619']
affects:
  - Design.Core/Queries/CheckInterferenceQuery.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/Queries/CheckPosesQuery.cs
  - Design.Core/Queries/CheckPosesQueryHandler.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Client.App/OverlapCheck.cs
  - docs/guides/agent-loop.md
  - Design.Tests/Commands/JointStateTests.cs
  - Design.Tests/Queries/CheckTravelTests.cs
  - Design.Tests/Queries/CheckSlideTests.cs
  - Design.Tests/Queries/CheckPosesTests.cs
  - Design.Tests/Queries/MeshCrossingsTests.cs
  - Client.App.Tests/OverlapStatusTests.cs
enforced-by: Design.Tests/Queries/CheckTravelTests.cs
notes: P11e. ADR-0213 item 6 (the owner, 2026-12-05, C4 A). The owner took the recommended option for the travel, for the crossings and for the parameter on 2026-12-14.
---

# ADR-0239 — The overlap of a joint pair is a fault

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0157 item 5 made each joint declare its two bodies as an intended pair, and ADR-0194 item 3 built it. `CheckInterference`
gave no fault for an overlap of the pair, `CheckPoses` did not check the pair, and `CheckTravel` exempted it (ADR-0195
item 2). So a constraint could hide a part that goes into another part. The shelf of P11c1 shows it: a board that a
`PlaceBody` turned into a side, and a fixed joint "as placed", gave no overlap in the status line.

ADR-0213 item 6 (the owner, 2026-12-05, C4 A) decides that an overlap of the two bodies of a joint is a fault again, that
`CheckTravel` no longer exempts the pair, and that a contact stays no fault. ADR-0225 (K33) gives the class of a contact from
the global length value of 0.01 mm, so the rounding of the placements at a turned pose gives `Touching` and no fault.

A trial of this task removed the exemption and nothing else. Seventeen tests failed. Ten of them were travels and slides:
the two bodies of the moved joint touch at their connectors, so their contact stopped each travel at its lower limit. Register
entry R-0098 holds the other open case: the joined pairs of the SIXpack are meshes whose triangles cross, so the check gives
`Overlapping` with the basis `Crossings` and no thickness (ADR-0210 item 2, ADR-0225 item 3).

The owner answered three questions on 2026-12-14, each with the recommended option:

- Travel, "Overlap at samples": a contact of a joint pair does not stop the travel; an overlap thicker than 0.01 mm at a sample
  stops it; between two samples no point moves more than 1 mm; the other pairs keep the exact first contact.
- Crossings, "No fault, marked": a joint pair whose class comes from crossings keeps `Overlapping` and `Crossings`, with no
  fault. A native pair, or a mesh pair with a measured overlap, is a fault.
- Parameter, "Keep it": a pair of the parameter `intendedPairs` keeps its exemption. A client declares an overlap that it
  intends there. A joint declares a contact only.

## Decision

1. **The pair check.** A joint of the Document, tight or loose, no longer makes its two bodies an intended pair of
   `CheckInterference`. `intended` is true only for a pair of the parameter `intendedPairs`. `fault` is true for a pair that
   overlaps and is not intended, so an overlap of a joint pair is a fault. A contact is not a fault (ADR-0225 items 2 and 3).
   The status line of the window counts each fault, so the shelf of P11c1 shows its overlap. This amends ADR-0157 item 5,
   ADR-0182 item 5 and ADR-0194 item 3.
2. **The travel.** `CheckTravel` no longer exempts a pair of the two bodies of a joint. Such a pair has no gap in the travel,
   because its bodies touch at their connectors. At each sample the travel tests its overlap: an overlap whose mean thickness
   is above the global length value (ADR-0225 item 3) stops the travel at that sample, with the gap 0 and the two bodies. Its
   contact does not stop it.
   - For a pivot, the step of the conservative advance also keeps the chord of each step, times the radius, at most
     `JointStep`, 1 mm, when the travel has a joint pair. So no point turns more than 1 mm between two samples.
     ADR-0619 item 5 replaces this step: the cells test each place where two pieces of the pair cross deeper than 0.0025 mm.
   - For a slider, a joint pair gives no event of the sweep. The travel tests it at samples from the lower distance, at most
     1 mm apart, up to the first contact of the sweep. `samples` gives the count of these samples, at least 1.

   Each other pair keeps the exact first contact of ADR-0195 and ADR-0196. The answer for a joint pair is the first sample
   with an overlap, not the exact start of the overlap. This amends ADR-0195 item 2 and ADR-0196 items 1 and 3.
   ADR-0616 item 7 amends this item: the travel halves the step before that sample, and gives the start of the overlap to 0.001 mm.
   ADR-0618 item 6 amends this item: the hook of a lid goes past its bump, and nothing else of the two bodies.
3. **A joint pair of meshes that cross.** A joint pair whose class comes from the crossings of a mesh body keeps the class
   `Overlapping` and the basis `Crossings`, with `fault` false. The crossings give no thickness, and the triangles of two meshes
   that a joint puts in contact cross from the rounding of their files. So the 22 joined pairs of the SIXpack give no fault, as
   before. A joint pair of meshes whose overlap the geometry measures, as a mesh inside a mesh, is a fault. This amends
   ADR-0210 item 2 and closes R-0098.
4. **The poses.** `CheckPoses` checks a joint pair as each other pair, with the rule of item 3. It does not check a pair of
   `intendedPairs`, and the count `intended` counts those pairs only. On the SIXpack, each pose checks the 22 joined pairs that
   it did not check before. This amends ADR-0215 item 3.
5. **The contract.** No field, no parameter and no event changes. The values change: `intended` and `fault` of a joint pair,
   the counts of a pose, and the samples and the stop of a travel. Each computation uses `+ - * /` and `sqrt` only, in the order
   of the Document, so each platform gives the same answer (CLAUDE.md, determinism rules 1 to 4).

## Consequences

- A Document whose joint hides an overlap now reports a fault. The shelf of P11c1 is one such Document.
- A travel of a joint pair is sampled: a thin overlap that starts and ends between two samples is not found. Each
  point moves at most 1 mm between two samples, so the overlap that a sample does not see is at most about 1 mm deep.
- A travel with a joint pair takes more samples. The pivot of the tests turns its far corner on an arc of about 17.6 mm, and
  the travel takes at least 19 samples. A travel whose joint pair needs more than 4,096 samples is refused (ADR-0195 item 5).
- A joint pair of meshes that cross can hide a deep overlap of meshes. The answer keeps the class `Overlapping` and the basis
  `Crossings`, so a reader sees it.
- The note of the turn handle says "touches" for the stop of a joint pair too, because the answer has the gap 0 for both.
- `CheckPoses` on the SIXpack does more work for each pose (R-0095). This task did not measure it, because the robot files are
  not on this computer.

## History

- 2026-12-14 · TASK-0552 · Accepted: the answers "Overlap at samples", "No fault, marked" and "Keep it" of the owner of
  2026-12-14. Amends ADR-0157 item 5, ADR-0182 item 5, ADR-0194 item 3, ADR-0195 item 2, ADR-0196 items 1 and 3, ADR-0210
  item 2 and ADR-0215 item 3. Closes R-0098.
- 2026-12-25 · TASK-1225 · Amended by ADR-0616: item 2, the place of the overlap.
- 2026-12-26 · TASK-1229 · Amended by ADR-0618: item 2, the hook of a lid and its bump.
- 2026-12-26 · TASK-1637 · Amended by ADR-0619: item 2, the joint pair of a pivot.
