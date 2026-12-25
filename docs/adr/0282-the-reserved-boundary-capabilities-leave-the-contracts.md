---
id: 0282
title: The reserved markers IBRepOps and IFeatureIdMap leave Design.Contracts
status: Accepted
topic: Boundary, geometry, contracts
date: 2026-12-20
supersedes: []
superseded-by: []
amends: ['0001', '0012']
amended-by: []
affects:
  - Design.Contracts/Geometry/**
  - Design.Tests/Geometry/InProcessMeshBackendTests.cs
  - Design.Tests/Geometry/ManifoldGeometryBackendTests.cs
enforced-by: Design.Tests/Geometry/InProcessMeshBackendTests.cs
notes: Phase P0.261, TASK-0629. Finding C1 (R-0027); the owner, 2026-12-20, answer 4 A.
---

# ADR-0282 — The reserved markers IBRepOps and IFeatureIdMap leave Design.Contracts

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0001 item 2 reserved two capability interfaces for a backend of boundary representation: `IBRepOps` and `IFeatureIdMap`.
Each is an empty interface in `Design.Contracts/Geometry/`. No backend implements them, no handler asks for them, and ADR-0001
says that their shape is not frozen. Since then the owned kernel (ADR-0057) gives the faces of a body, and a STEP reader of another
vendor runs in the pipeline only (ADR-0273). Finding C1 (R-0027): the two markers reserve OpenCascade and fillets in the public
contract with no implementation. The owner answered A on 2026-12-20 (TASK-0624): remove both, with an ADR.

## Decision

1. `Design.Contracts/Geometry/IBRepOps.cs` and `Design.Contracts/Geometry/IFeatureIdMap.cs` go. This is a change of the public
   shape of `Design.Contracts`: two public types are removed. No code of the solution names them, except two tests that asked
   each backend for them and got null; those tests go too.
2. A backend that adds a boundary representation adds its capability interfaces in the task that implements them, with an ADR.
3. The flags `BRep` and `FaceIds` of `BackendCapabilities` stay: they are values that a backend declares, and a saved document
   does not hold them.

## Alternatives considered

- Keep the markers, as ADR-0001 says. They promise a shape that nobody designed, and each review counts them.

## Consequences

- ADR-0001 item 2 and ADR-0012 name the two markers as removed. The glossary and `docs/INDEX.md` no longer name them.
- No saved document, command or event changes, because no command used the markers.

## History

- 2026-12-20 · TASK-0629 · Created.
