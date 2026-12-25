---
id: 0653
title: The old documents leave the repository
status: Active
phase: P0.285
opened: 2026-12-25
depends-on: [0644, 0648]
governed-by: [0157, 0162, 0207, 0213, 0214, 0247, 0275, 0288, 0289, 0291]
writes:
  create:
    - tasks/TASK-0653-the-old-documents-leave.md
    - docs/adr/0293-the-old-documents-leave.md
  modify:
    - tasks/**
    - docs/reviews/**
    - docs/proposals/**
    - docs/archive/**
    - docs/adr/**
    - docs/history-map-2026-11-26.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/charter-numbers.md
    - docs/design/lane/done.json
    - docs/design/sheets/forme-libre.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/r45-the-shelf-with-the-agent.md
    - docs/register.md
    - docs/roadmap.md
    - docs/templates.md
    - .ignore
    - CLAUDE.md
    - Engine.Tests/Governance/AdrGateTests.cs
    - Engine.Tests/Governance/CodebaseReviewGateTests.cs
    - Engine.Tests/Governance/ObjectiveReferenceGateTests.cs
    - Engine.Tests/Governance/TaskGovernanceGateTests.cs
    - Engine.Tests/Governance/WriteSetGateTests.cs
    - eng/test-floor.txt
  forbid:
    - docs/CHARTER.md
---

# TASK-0653 — The old documents leave the repository

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner said on 2026-12-24 that the old documents leave (`docs/design/order.md`, section 5.1). P0.286 changes names in each
file, so the old files leave first.

## Goal

The repository holds only the documents that somebody still uses, and `docs/INDEX.md` says where the others are.

## Scope

In: the row P0.285 of `docs/design/order.md`.

Out: the code of the app, the charter, and a decision that is still in force.

## Progress

- 2026-12-25: the task is open.
