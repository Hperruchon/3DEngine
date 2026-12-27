---
id: 1741
title: Manifold keeps the exact points of a free form that it cuts
status: Done
phase: B9.1
opened: 2026-12-27
depends-on: []
governed-by: [0018, 0289, 0614, 0824, 0880]
writes:
  create:
    - tasks/TASK-1741-measure-manifold.md
    - docs/adr/0880-a-free-form-is-a-mesh-beside-the-kernel.md
    - Design.Contracts/Geometry/IProvenanceOps.cs
    - Design.Tests/Geometry/ManifoldProvenanceTests.cs
  modify:
    - docs/**
    - tasks/TASK-1741-measure-manifold.md
    - Design.Geometry.Manifold/**
    - Design.Core/Determinism/CrossPlatformProbe.cs
    - Design.Core/Geometry/RecordingBackend.cs
    - Design.Tests/Commands/ReleaseOnFailureTests.cs
  forbid:
    - Client.App/**
---

# TASK-1741 — Manifold keeps the exact points of a free form that it cuts
## Goal
Measure decision D1 of the sheet `forme-libre`, then keep only the code that it needs.
Out of scope: the smooth surface (B9.2), the hull of « Garder la matière », a command and a window.
## Acceptance criteria
- [x] 200 random cuts of a skin keep each exact corner within 1e-7 mm. The measured move is 0.
- [x] ADR-0880 holds the measured values and the decision.
- [x] One test calls each new function. It passes on Windows.
- [x] The probe of the platforms makes the same calls, so GitHub compares them on Linux, on macOS and on the emulator after the merge. No result of these systems exists before the merge.
- [x] The settings of the native library show that contraction is off. The log of its build was not read.
## Method
- The measure is a program outside the repository. Its numbers are in the ADR.
- `CrossPlatformProbe` is not in the files of the row. It is the only way to the emulator, so the write set has it.
- The public contracts get one new interface. No saved form changes.
- No planted fault: no calculation of this task says "good".
Self-review: the diff adds one capability, six reads and one copy of Manifold. A mesh with no complete list of sources throws.
## Outcome
Status: Done · the commit that closes this task · v0.877
