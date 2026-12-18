---
id: 0576
title: The word "goes" on a body that a proposal removes moves up past each text and control of the proposal that it meets
status: Done
phase: P0.224
opened: 2026-12-18
depends-on: [0527]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0187, 0188, 0218, 0246, 0247, 0249, 0260]
writes:
  create:
    - tasks/TASK-0576-the-word-goes-avoids-the-proposal.md
    - docs/adr/0260-the-word-goes-avoids-the-proposal.md
  modify:
    - tasks/TASK-0576-the-word-goes-avoids-the-proposal.md
    - tasks/TASK-0575-getjoints-names-each-unresolved-joint.md
    - docs/adr/0260-the-word-goes-avoids-the-proposal.md
    - docs/adr/0218-the-consequence-on-accept.md
    - docs/adr/README.md
    - docs/register.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - 3DEngine.App/Ui/DesktopUi.Preview.cs
    - 3DEngine.ImageTests/AcceptConsequenceTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0576 — The word "goes" on a body that a proposal removes moves up past each text and control of the proposal that it meets

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Register entry R-0102: in the run of example 4 of R45, the word "goes" covered a part of the summary of the proposal. The loop of
the owner of 2026-12-18 takes an open entry with a task exit when no row is free.

## Goal

The summary and the controls of a proposal stay readable when a body that goes is under them.

## Scope (in)

1. The free place of the word (ADR-0260 item 1).

## Scope (out)

- The place of the summary and of the arc.

## Acceptance criteria

- [x] A word whose first place meets the summary meets no text or control of the proposal, at 1280 x 720 and at 360 x 640, and
      the free place goes up, or down when up passes the top (`AcceptConsequenceTests.The_Word_Goes_Does_Not_Cover_The_Proposal`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.560

## Method

Mechanical: the rectangles of the proposal as obstacles, as the placement of the block of the arc uses the chips.
Judgement:  move the word, not the summary (ADR-0260).
Weakest:    the session did not look at a running window.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after P0.223. The free place, one window test at two sizes, ADR-0260 (amends ADR-0218 item 3) and ledger
  entry v0.560. Three injections, each restored, made the test fail: no move, no move down, and no obstacle. Closes R-0102.
  Records the green run of TASK-0575. Closed at v0.560.
- 2026-12-18: attempt 2 of run 50353976435 of the branch (`2c512648`) passed on each job; attempt 1 lost its macOS
  runner. TASK-0577 records it.
