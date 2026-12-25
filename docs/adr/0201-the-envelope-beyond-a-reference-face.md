---
id: 0201
title: The query CheckEnvelope gives the largest extent of the taken bodies beyond a reference face, over the travel of a joint
status: Amended
topic: Kernel, queries, assembly
date: 2026-11-29
supersedes: []
superseded-by: []
amends: []
amended-by: ['0807']
affects:
  - Design.Core/Queries/CheckEnvelopeQuery.cs
  - Design.Core/Queries/CheckEnvelopeQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Queries/CheckEnvelopeTests.cs
enforced-by: Design.Tests/Queries/CheckEnvelopeTests.cs
notes: Phase K13, TASK-0500. The standing order of the owner of 2026-11-28 answers the choices of this ADR with the recommended option; no change of Design.Contracts.
---

# ADR-0201 — The query CheckEnvelope gives the largest extent of the taken bodies beyond a reference face, over the travel of a joint

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K13: "a query gives the extent below a reference face over the travel, and names the bodies that the roles exclude". The
case of the lamp support (`e4ded768:docs/proposals/2026-11-12-assembly-with-ai.md`) asks that the mount stays within 60 mm under the
crossbar, with the housing and the cable excluded. P14 gave the roles (ADR-0197): `print`, `context` and `excluded`, and
`excluded` is a body that the envelope does not take. K12 gave the travel of a pivot and of a slider (ADR-0195, ADR-0196).
The query reads the Document and changes nothing, so it needs no change of `Design.Contracts`, and the standing order of
2026-11-28 answers its choices with the recommended option.

## Decision

1. **The reference.** The query `CheckEnvelope` takes `bodyId`, `featureId`, `element` and an optional `itemId`: a plane face of
   a live body, as `GetConnectors` names it, with its centre and its outward unit normal. "Below the face" is along the outward
   normal: the crossbar of the case has its lower face as the reference. The extent is the largest distance of a vertex of a
   taken body beyond the plane of the face, along that normal. The face is on its plane, so the extent is at least 0.
2. **The travel.** An optional `jointId` names a pivot or a slider with limits. The query moves the child of the joint and each
   body under it through tight joints in memory, from the lower to the upper limit; the other bodies stay. The body of the
   reference must not move with the joint. A solid of the owned kernel is a polyhedron, so the largest distance is at a vertex.
   - A vertex that a pivot turns is at the distance A + B c + C s for the turn (c, s) from the lower limit. The placements of
     the joint at 0, 90 and 180 degrees from the lower limit give A, B and C, so the query assumes no sign of the turn. The
     largest value on the travel is at the lower limit, at the upper limit, or A + sqrt(B² + C²) at the turn of the direction
     (B, C) when the travel holds that turn. The order of that turn and of the upper limit is in exact numbers, as
     `JointTree.InLimits` orders a value (ADR-0193 item 5, History).
   - A vertex that a slider moves is at a distance that is linear in the distance of the slider, so the ends give its largest
     value.
   Each step uses `+ - * /` and `sqrt` only, so each platform gives the same answer.
   The answer names in `waitingJoints` each joint that waits at a moving body, because the check does not use it (ADR-0807 item 6).
   It names in `transmissions` each transmission that would move another joint.
3. **The answer.** `extent` in millimetres; `bodyId`, the body that reaches it, or the reference body for an extent of 0;
   `value`, the value of the joint at which that body reaches it, or null for a body that does not move; `normal`, the outward
   normal of the reference; `jointId`; `taken`, the count of the taken bodies; and `excluded`, each live body with the role
   `excluded`, in the order of the log.
4. **The roles (ADR-0197 item 1).** The taken bodies are each live body with the role `print` or `context`: a context body is a
   volume of the assembly, as the lamp. A body with the role `excluded` is named in `excluded` and not taken.
5. **Curved faces.** The solid of a body is the polyhedron of the owned kernel, and a circle of the design has 64 vertices on the
   circle. So the extent of a curved body can be below its true extent by at most r (1 - cos(π / 64)), about 0.0012 r for a radius
   r. The answer does not add this margin.
6. **The refusals.** A reference that is not a face of the body or is not a plane, a joint that is not a pivot or a slider with
   limits, and a reference body that moves with the joint give `E-CHECK-ENVELOPE-INVALID` (new). A body that is not live gives
   `E-GEOM-BODY-NOT-FOUND`, and a joint that does not exist `E-JOINT-NOT-FOUND`.

## Alternatives considered

- **Samples of the travel, as `CheckTravel` takes them.** A sample misses the largest extent between two samples, and the
  closed form of item 2 gives it with no step.
- **A margin for each curved face.** The true curves of a body are in `KernelProjection` for some features only; a margin for
  each body is a later change, when a case needs an extent within 0.0012 r.
- **The box of each body (`GetBoundingBox`).** A box of a turned body is larger than the body, so the extent is too large.

## Consequences

**Good:** an agent asks one query for the extent of the case of the lamp under the crossbar, over the travel of the pivot, with
the housing and the cable excluded, and gets the body and the turn that reach it.

**Bad:**
- The extent of a curved body can be below the true extent by about 0.0012 r (item 5).
- The query reads each vertex of each taken body three times for a pivot, and the cost grows with the count of the vertices.
- The query names one joint; the travel of two joints at one time is a later row.

## History

- 2026-11-29 · TASK-0500 · The record, Accepted under the standing order of the owner of 2026-11-28.
- 2026-11-29 · TASK-0502 · Finding E265 of the codebase review of 2026-11-29: a body with the role `excluded` that moves with
  the joint is not taken and needs no solid (item 4), and a moving mesh body or body with a fault gets the code of the measure
  queries, `E-MESH-UNSUPPORTED` or `E-GEOM-BODY-FAULTED` (item 6).
- 2026-12-25 · TASK-1626 · Amended by ADR-0807: the answer names the joints that wait.
