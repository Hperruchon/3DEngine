---
id: 0500
title: The query CheckEnvelope gives the largest extent of the taken bodies beyond a reference face, over the travel of a joint
status: Done
phase: K13
opened: 2026-11-29
depends-on: [0498]
governed-by: [0004, 0013, 0016, 0018, 0019, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0191, 0193, 0194, 0195, 0197, 0198, 0201]
writes:
  create:
    - tasks/TASK-0500-the-envelope-beyond-a-reference-face.md
    - docs/adr/0201-the-envelope-beyond-a-reference-face.md
    - Engine.Core/Queries/CheckEnvelopeQuery.cs
    - Engine.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Engine.Tests/Queries/CheckEnvelopeTests.cs
  modify:
    - tasks/TASK-0500-the-envelope-beyond-a-reference-face.md
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/guides/agent-loop.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
---

# TASK-0500 — The query CheckEnvelope gives the largest extent of the taken bodies beyond a reference face, over the travel of a joint

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K13: the envelope, a query that gives the extent below a reference face over the travel and names the bodies that the roles
exclude. K12 (the travel) and P14 (the roles) are on `main`. The owner started the lanes on 2026-11-28, and the document lane of
the coordinating session runs K13. The query changes nothing, so it needs no change of `Engine.Contracts`.

## Goal

An agent asks one query for the largest extent of the taken bodies beyond a plane face, over the travel of a pivot or a slider,
and gets the body and the value of the joint that reach it, and the excluded bodies.

## Scope (in)

1. ADR-0201: the reference, the travel in a closed form, the answer, the roles, the curved faces and the refusals.
2. `CheckEnvelope` and `EnvelopeInfo`, its handler and its entry in `HandlerCatalog`.
3. The code `E-CHECK-ENVELOPE-INVALID` in the code, the surface and `docs/diagnostics.md`.
4. Tests of a pivot inside and at the end of its travel, a slider, the roles and the refusals.
5. A line of `docs/guides/agent-loop.md`.

## Scope (out)

- The travel of two joints at one time.
- A margin for the facets of a curved face (ADR-0201 item 5).
- The case of the lamp support with the new query: K24 must first make its pair check fast enough.

## Acceptance criteria

- [x] ADR-0201 and the query are in one commit, with a test of each rule.
- [x] No change of `Engine.Contracts`.
- [x] The new code is in `docs/diagnostics.md`.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · commit (the merge of the branch k13-envelope) · v0.481

## Method

Mechanical: the depth of a vertex at three placements of the joint, and the order of two turns in rational numbers.
Judgement:  "below" as the outward normal of the face, the taken roles, and no margin for a curved face.
Weakest:    the extent of a curved body can be below the true extent by about 0.0012 r; no test has a curved body in the travel.

## Progress

- 2026-11-29: opened under the standing order of 2026-11-28. ADR-0201, the query, the code `E-CHECK-ENVELOPE-INVALID`, and 6
  tests in `Engine.Tests/Queries/CheckEnvelopeTests.cs`. Ledger v0.481.
- 2026-11-29: the coordinating session merges K13 before R23, so K13 takes v0.481.
- 2026-11-29: run 46205246886 of `947ed5e0` passed on each job. Closed at v0.481.
