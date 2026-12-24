---
id: 0640
title: Rules and tools of the run
status: Active
phase: P0.271
opened: 2026-12-24
depends-on: [0638]
governed-by: [0288]
writes:
  create:
    - tasks/TASK-0640-rules-and-tools-of-the-run.md
    - eng/lane/lane.js
    - eng/lane/restart.js
    - docs/design/order.md
    - docs/design/lane/**
    - docs/fr/choix-faits-sans-toi.md
    - docs/adr/0289-the-go-of-the-owner-and-the-rules-of-the-run.md
  modify:
    - tasks/TASK-0640-rules-and-tools-of-the-run.md
    - CLAUDE.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/README.md
    - docs/adr/0288-the-charter-in-ten-promises-and-our-own-simulation.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/roadmap.md
    - docs/templates.md
    - Engine.Tests/Governance/CodebaseReviewGateTests.cs
    - eng/lane/lane.js
    - eng/lane/restart.js
    - docs/design/order.md
    - docs/design/lane/**
    - docs/fr/choix-faits-sans-toi.md
    - docs/adr/0289-the-go-of-the-owner-and-the-rules-of-the-run.md
  forbid:
    - Engine.Core/**
    - Engine.Contracts/**
    - Engine.Kernel/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Core/**
---

# TASK-0640 — Rules and tools of the run

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-24 the owner said that the plan is finished and gave the go. The plan gives 338 rows in two lanes.
Two sessions work at the same time, and a scheduled task starts a session again after a stop.
The repository does not hold the order of the rows, and no tool keeps two sessions out of the same lane.

## Goal

A fresh session reads only the repository and finds the next free row of its lane, the rules of the run and the stops.

## Scope

In: the order of the rows and its data, the tool of the lanes, the program that the scheduled task runs, the rules in
`CLAUDE.md` and in `docs/templates.md`, the page of the choices that an agent made for the owner, one ADR.

Out: each code of the app, the rename of the projects (P0.286), the plan pages and the mock-up (P0.272), the judges (P0.282).

## Acceptance criteria

- [ ] `node eng/lane/lane.js next B` prints the next free row of lane B.
- [ ] A second session takes a lane: the first session fails at `node eng/lane/lane.js mine`.
- [ ] `restart.js` starts no session for a lane that has a live lock or a waiting file, and still starts the other lane.
- [ ] `lane.js next` holds a row that needs a stop row until `visits.json` names that stop.
- [ ] `B1.1` counts as a product milestone for the review gate, and `B1.0` does not. One planted fault makes the gate fail.
- [ ] `CLAUDE.md` gives the date of the go, the file of the order and the two exceptions to the permanent ledger entry.
- [ ] `docs/design/` holds no private path and no name of the owner.
- [ ] `dotnet test` and `eng/repo-gates` pass.

## Outcome

Open.

## Method

Open.

## Progress

- 2026-12-24: opened on the branch `p0271-run-rules`, after the go of the owner.
