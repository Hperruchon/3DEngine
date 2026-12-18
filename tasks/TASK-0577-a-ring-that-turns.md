---
id: 0577
title: A ring of a body with no room for each tool turns, so a swipe along it shows the tools that the small ring leaves out
status: Done
phase: R50
opened: 2026-12-18
depends-on: [0559]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0081, 0083, 0084, 0086, 0087, 0088, 0093, 0095, 0097, 0101, 0108, 0111, 0113, 0116, 0119, 0120, 0122, 0131, 0132, 0139, 0152, 0172, 0174, 0184, 0199, 0202, 0212, 0228, 0233, 0240, 0245, 0246, 0261]
writes:
  create:
    - tasks/TASK-0577-a-ring-that-turns.md
    - docs/adr/0261-a-ring-that-turns.md
    - 3DEngine.ImageTests/RingTurnTests.cs
  modify:
    - tasks/TASK-0577-a-ring-that-turns.md
    - tasks/TASK-0576-the-word-goes-avoids-the-proposal.md
    - docs/adr/0261-a-ring-that-turns.md
    - docs/adr/0119-the-ring-and-the-history-arc-as-in-the-render.md
    - docs/adr/0122-dimensions-is-a-segment-of-the-ring.md
    - docs/adr/0202-the-turn-and-the-snap-of-a-body-in-the-window.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0577 — A ring of a body with no room for each tool turns, so a swipe along it shows the tools that the small ring leaves out

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R50: the owner asked on 2026-12-16 for a ring that turns, because a small ring leaves tools out (ADR-0246 item 8). The
coordinator passed on the order of the loop of 2026-12-18: R50, then P20.

## Goal

On a phone the ring of a body reaches each tool of the ring of a large window.

## Scope (in)

1. The cycle of the tools (ADR-0261 item 1).
2. The swipe (item 2).
3. The mark of three dots (item 3).

## Scope (out)

- The ring of a part and the ring of a sketch, which take no tool out.
- "Rename" on a portrait ring (ADR-0131 item 1).

## Acceptance criteria

- [x] On a phone at 360 x 640 and 412 x 915 the cycle of the ring of a box holds each tool of the ring of a large window less
      "Rename"; with no turn the ring is the ring of before R50; a swipe turns it and gives no tool; "Dimensions" comes back and
      takes its tap; each target is at least 48 pixels (`RingTurnTests.A_Small_Ring_Turns_To_Each_Tool`).
- [x] The count of segments of a swipe is the nearest whole number (`RingTurnTests.The_Steps_Of_A_Swipe_Are_The_Nearest_Whole_Count`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.561

## Method

Mechanical: the window over the cycle, and the steps of a swipe from the angles of the press and the release.
Judgement:  the cycle starts with the tools of the small ring, so no ring changes with no turn (ADR-0261).
Weakest:    the session did not swipe on the phone; the tests send the pointer samples of a finger.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after P0.224. The cycle, the swipe, the dots, three tests, ADR-0261 (amends ADR-0119 item 2, ADR-0122 item 1
  and ADR-0202 item 1) and ledger entry v0.561. The dots first went past the last segment and left the display of a phone in
  `ResponsiveLayoutTests`, and their item "Ring:more" moved a plate of a dimension under the arc of a proposal in
  `DimensionLabelsTests`; they now sit inside the inner radius, with the item "Turn:more". Six injections, each restored, made a named test fail; the ledger entry names them.
  Records the green run of TASK-0576. Closed at v0.561.
- 2026-12-18: run 50359854614 of the branch (`bea5798b`) passed on each job. TASK-0578 records it.
