---
id: 0821
title: The test of the accept waits for the new preview
status: Done
phase: P0.516
opened: 2026-12-26
depends-on: []
governed-by: [0025, 0092, 0107, 0108, 0111, 0114, 0122, 0130, 0133, 0134, 0135, 0136, 0139, 0141, 0152, 0188, 0217, 0228, 0233]
writes:
  create:
    - tasks/TASK-0821-the-accept-waits-for-the-preview.md
  modify:
    - Client.App.Tests/ProposalPanelTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
  delete: []
  forbid:
    - Client.App/**
    - Design.Core/**
---

# TASK-0821 — The test of the accept waits for the new preview

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The run 51904091131 of `main` failed on Linux. `The_Person_Works_While_A_Proposal_Waits_And_Then_Accepts` on a computer found no
item `Proposal:accept`. The same test failed one time on a PC with Windows, on the branch of S4.2.

The test changes the drawing by hand, and then it presses « Accepter » at once. The new preview can arrive between the look and the press.
The warning line leaves the card then, and the buttons move 26 pixels. The press goes to « Changer », and the card stays open with no « Accepter ».

## Goal

The test presses only when the new preview is on the card, as the other tests of this class do.

## Scope (in)

- One test, and one entry of the register for the buttons that move.

## Scope (out)

- The code of the window. The lanes of the boxes hold it.

## Acceptance criteria

- [x] A probe shows that the old middle of « Accepter » is on « Changer » after the new preview.
- [x] The test waits for the preview, and it has no second path that depends on the time.
- [x] The quick check passes.

## Progress

- 2026-12-26: the probe measured the places in 12 windows, and the test has its wait. The class then ran 20 times, four at the same time, and this test passed each time.

## Outcome
Status: Done · the commit that closes this task · v0.759

## Method
Mechanical: the wait, the register, the ledger.
Judgement:  the second path of the test left. `ProposalPreviewWindowTests` and `ProposalAcceptTests` hold the accept whose result changed.
Weakest:    the fault depends on the time, so the runs of `main` after the merge are the proof on the other systems.
Self-review: read again. No other reviewer, because no calculation changes.
