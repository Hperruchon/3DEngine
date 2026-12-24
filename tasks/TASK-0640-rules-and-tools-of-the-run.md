---
id: 0640
title: Rules and tools of the run
status: Done
phase: P0.271
opened: 2026-12-24
depends-on: [0638]
governed-by: [0173, 0275, 0289]
writes:
  create:
    - tasks/TASK-0640-rules-and-tools-of-the-run.md
    - eng/lane/lane.js
    - eng/lane/restart.js
    - eng/lane/store.js
    - Engine.Tests/Pipeline/LaneToolTests.cs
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
    - docs/roadmap.md
    - docs/templates.md
    - Engine.Tests/Governance/CodebaseReviewGateTests.cs
    - Engine.Tests/Pipeline/LaneToolTests.cs
    - eng/test-floor.txt
    - eng/lane/lane.js
    - eng/lane/restart.js
    - eng/lane/store.js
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

- [x] `node eng/lane/lane.js next B` prints the next free row of lane B.
- [x] A second session takes a lane: the first session fails at `node eng/lane/lane.js mine`.
- [x] `restart.js` starts no session for a lane that has a live lock or a waiting file, and still starts the other lane.
- [x] `lane.js next` holds a row that needs a stop row until `visits.json` names that stop.
- [x] `B1.1` counts as a product milestone for the review gate, and `B1.0` does not. One planted fault makes the gate fail.
- [x] `CLAUDE.md` gives the date of the go, the file of the order and the two exceptions to the permanent ledger entry.
- [x] `docs/design/` holds no private path and no name of the owner.
- [x] `dotnet test` and `eng/repo-gates` pass.

## Outcome

See the ledger entry v0.625.

## Method

Each rule of the tool has a test, and a planted fault in a copy made the test fail. The copies ran at the same time, so the files
of the repository did not change.

Self-review: another agent with no explanation reviewed the change and gave 22 findings: 3 high, 8 medium and 11 low. The three
high ones and the eight medium ones are corrected. Of the low ones, the texts, the fixed list of the stops, the corrupt files and
the tests of the data are corrected. Two stay as they are: the tool does not know if a sheet exists or how many entries the
register has, which section 2 of the order now says, and the folder of the judges on the PC is in the text that the owner accepted.

## Progress

- 2026-12-24: opened on the branch `p0271-run-rules`, after the go of the owner.
- 2026-12-24: the tool was written again after the review, and the task closed at v0.625.
