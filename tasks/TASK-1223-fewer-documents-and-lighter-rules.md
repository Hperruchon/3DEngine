---
id: 1223
title: Fewer documents and lighter rules
status: Done
phase: P0.508
opened: 2026-12-25
depends-on: []
governed-by: [0055, 0118, 0126, 0173, 0207, 0247, 0288, 0289, 0291, 0293, 0614]
writes:
  create:
    - tasks/TASK-1223-fewer-documents-and-lighter-rules.md
    - docs/adr/0614-fewer-documents-and-lighter-rules.md
  modify:
    - CLAUDE.md
    - Design.Tests/Governance/CodebaseReviewGateTests.cs
    - Design.Tests/Governance/ObjectiveReferenceGateTests.cs
    - Design.Tests/Governance/ProjectNamesGateTests.cs
    - Design.Tests/Pipeline/CloseToolTests.cs
    - docs/CHARTER.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0288-the-charter-in-ten-promises-and-our-own-simulation.md
    - docs/adr/0290-a-merge-waits-for-the-quick-check-of-the-pc.md
    - docs/adr/README.md
    - docs/design/README.md
    - docs/design/lane/order.template.md
    - docs/design/lane/packages-b.js
    - docs/design/lane/packages-s.js
    - docs/design/order.md
    - docs/design/registry.md
    - docs/design/screens.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/glossary.md
    - docs/guides/r45-the-shelf-with-the-agent.md
    - docs/limits.md
    - docs/register.md
    - docs/templates.md
    - eng/lane/close.js
  delete:
    - Design.Tests/Governance/ShippedGateTests.cs
    - docs/charter-numbers.md
    - docs/demo-stl-test-sheet.md
    - docs/design/plan.md
    - docs/design/review-2026-12-24.md
    - docs/roadmap.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1223 — Fewer documents and lighter rules

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Each row cost many lines in many documents, a review and planted faults. The owner decided lighter rules on 2026-12-25.

## Goal

ADR-0614 is in force.

## Scope (in)

- Five documents leave. The index has one line for each folder. The links, the gates and the rules of the run agree.

## Scope (out)

- A change of the promises, of an old record, or of the app.

## Acceptance criteria

- [x] What was open only in the roadmap has a new place.
- [x] The review gate fails for a late review and for a wrong heading.

## Moved from the roadmap

- The stage: `docs/fr/ou-on-en-est.md` already holds it.
- "Waiting for the owner", the mirrored STL files: `docs/fr/ou-on-en-est.md`. The register has 14 entries of 15, so it gets no entry.
- K29, R42 with R44, and P24: three rows of `docs/limits.md`.
- The changed probe needs the phone: `docs/templates.md`, section 4.
- P22b, the inertia in the URDF file: one row of `docs/limits.md`.
- K14.0, K14, R24 and K22 need nothing: rows of `docs/design/order.md` replace them, or K29 above holds them.

## Outcome
Status: Done · the commit that closes this task · v0.715

## Method
Mechanical: the links, the gates, the index. Two injected faults in the review gate, on the real ledger.
Judgement: what was open only in the roadmap.
Weakest: the sheets still name the removed files; `docs/design/README.md` says that these names are old.
Self-review: the diff was read. Another agent reviewed the diff: one medium and three low findings, all corrected (the lane of a session with no lane, a phase with an unknown form, the inertia limit, row B8.3).
