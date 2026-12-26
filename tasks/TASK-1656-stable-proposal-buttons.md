---
id: 1656
title: The buttons keep their place during a new preview
status: Done
phase: P0.524
opened: 2026-12-26
depends-on: []
governed-by: [0310]
writes:
  create:
    - tasks/TASK-1656-stable-proposal-buttons.md
  modify:
    - Client.App/Window/ProposalPanel.cs
    - Client.App.Tests/ProposalPanelTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - CLAUDE.md
---

## Context
R-0301. A warning can move the buttons under a finger while the preview changes.

## Goal
Keep each button in its place when the warning changes on the same proposal with details closed.

## Scope (in)
- The position of the card, the warning in `DrawCard`, the test of the buttons and the close of R-0301.

## Scope (out)
- The calculation of the preview and the decision to accept a proposal.

## Acceptance criteria
- [x] With the details open or closed, all three buttons stay in place and in view at 1440 × 900 and 384 × 823.
- [x] The test checks the full text of the four counts and a long error before and after each update.
- [x] The code that keeps one line fails both tests on the computer.
- [x] The build and the 81 tests of the proposal and its preview pass locally.

## Progress
- 2026-12-26: the old code moved each button up 26 pixels on the computer. The phone case passed.
- 2026-12-26: with one line kept, the four counts moved all buttons down 20 pixels on the computer. The error moved them down 40 pixels.
- 2026-12-26: the phone cases passed. The card now grows upwards. A warning taller than the space above the buttons scrolls.
- 2026-12-26: the review by Claude opened the details, the default on a computer: the three computer cases failed. The card now always stands on its bottom edge.

## Outcome
Status: Done · the commit that closes this task · v0.777

## Method
Mechanical: compare the rectangles of all three buttons before, during and after the update.
Judgement: the first draw chooses the place at the real height. After it, the bottom edge stays. To reserve the maximum height put the card over the part.
Weakest: nobody looked at the card on a screen. If the card that grows finds no free room above, it takes another place and its buttons move. A warning of two or more lines moves the switch of the details.
Self-review: another agent reviewed the diff and corrected it before the commit.
