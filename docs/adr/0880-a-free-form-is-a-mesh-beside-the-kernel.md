---
id: 0880
title: A free form is a mesh beside the kernel, and the kernel keeps the exact planes
status: Accepted
topic: Geometry
date: 2026-12-27
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Geometry/ManifoldProvenanceTests.cs
notes: Row B9.1, TASK-1741, decision D1 of the sheet forme-libre. A new capability in Design.Contracts. No new field of a saved file.
---

# ADR-0880 — A free form is a mesh beside the kernel, and the kernel keeps the exact planes
This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context
Milestone 9 cuts a smooth skin with exact tools. D1 asks if Manifold 3.5.2 keeps the exact points. The limit is 1e-7 mm.

## Measure
A program outside the repository made random skins of about 60 x 44 x 30 mm. Two to five boxes and cylinders cut or join each one. A tool can be turned. Two tools can share one plane. The runs are on one Windows PC.

| Cuts | Most triangles | Corners of the tools | Largest move of a corner | Largest distance to the plane of a face | Median time | Longest time |
|---|---|---|---|---|---|---|
| 200 | 15 180 | 12 947 | 0 (same bits) | 7.9e-13 mm | 25 ms | 113 ms |
| 200 | 20 336 | 13 122 | 0 (same bits) | 1.6e-12 mm | 62 ms | 268 ms |
| 20 | 97 442 | 952 | 0 (same bits) | 2.0e-13 mm | 336 ms | 733 ms |

- Each triangle had a known source and a known face. The program did not judge the 182 corners that are on or near another surface.
- `manifold_set_tolerance` at 1e-6 loses the source of the faces.
- The source of Manifold sets `-ffp-contract=off`, and `/fp:precise` on Windows. In the osx-arm64 library, the 50 fused instructions are all in the 2D part.
  The android-arm64 library also has 50, but its symbols do not say where. The log of the build was not read.

## Decision
1. D1 is accepted. A free form is a mesh beside the kernel, never a new exact surface. The exact zones keep their planes in the kernel.
2. `IProvenanceOps` gives the source and the face of each triangle. `MarkSource` makes a tool one source, because two moved copies have one number.
3. No code calls `manifold_set_tolerance` on a free form.
4. D1 keeps the refusals of the plan: no round on a free form, no general surface calculation and no tolerance for one face.
5. A source number is not stored, because it changes from run to run.

## Consequences
- `CrossPlatformProbe` makes the same calls, so its hash compares them on the three systems and on the emulator. That hash changes one time.
- Not taken: `manifold_reserve_ids`, because `MarkSource` is sufficient, and `manifold_hull_pts`, which waits for the row of « Garder la matière ».
- STEP for a free form stays possible. The fallback of section 12 of the sheet is not necessary.
