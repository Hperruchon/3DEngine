---
id: 0261
title: A ring of a body with no room for each tool turns, so a swipe along it shows the tools that the small ring leaves out
status: Amended
topic: Clients, rendering
date: 2026-12-18
supersedes: []
superseded-by: []
amends: ['0119', '0122', '0202']
amended-by: ['0309']
affects:
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App.Tests/ToolRingTests.cs
  - Client.App/Window/ToolRing.cs
enforced-by: Client.App.Tests/ToolRingTests.cs
notes: Row R50, TASK-0577. The owner asked for the row on 2026-12-16 (ADR-0246 item 8). The session took the recommended option of each choice in the loop of the owner of 2026-12-18.
---

# ADR-0261 — A ring of a body with no room for each tool turns, so a swipe along it shows the tools that the small ring leaves out

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A small ring of a body takes tools out: "Face on face", "Fix here", "Joint", "Snap" and "Turn" (ADR-0202 item 1, ADR-0212 item 1,
ADR-0233 item 1), then "Rename", "Edit sketch" and "Dimensions" on a landscape display (ADR-0119 item 2, ADR-0122 item 1), and
"Remove" takes the place of "Dimensions" (ADR-0246 item 8). On a phone the ring of a box then has four segments, and the person
finds the other tools only in the command line. The owner asked on 2026-12-16 for a ring that turns (row R50).

## Decision

1. **The cycle (amends ADR-0119 item 2, ADR-0122 item 1 and ADR-0202 item 1).** The rules of those items still give the count
   of segments and the tools of a ring with no turn, so a ring keeps the layout that it had before R50. When the rules take a tool
   out, the ring turns: its cycle is the tools that the rules keep, in their order, then the tools that they take out, in the order
   of the whole ring. The ring shows its count of segments from the turn on, around the end of the cycle. A new cycle, for example
   of another body or of a new selected face, starts with no turn. The ring of a part and the ring of a sketch take no tool out, so
   they do not turn. A portrait ring has no "Rename" (ADR-0131 item 1).
2. **The swipe.** A press on the target of a tool and a release on the band of the ring, 24 pixels inside or outside it at most,
   turn the ring by the count of segments between them, the nearest whole number, so the tools follow the pointer. Less than half
   a segment gives no turn. A swipe gives no tool, because the press and the release are on two tools or off the targets.
3. **The mark.** A ring that turns shows three dots 8 pixels inside its inner radius at the end of its last segment, in the ink
   of the labels. Past the end of the segments they would leave the display on the corner ring of a phone.

## Alternatives considered

- **Narrower segments for each tool.** A phone ring then has targets under 48 pixels, against ADR-0027 item 6.
- **A ring in the order of the large window, from its start.** The tools that a small ring shows with no turn would change, and
  "Remove" or "Move" could leave the first view.
- **A button "More".** It takes one segment of a ring that has no room.
- **The mouse wheel over the ring.** The wheel also moves the camera; the swipe works with a mouse and with a finger.

## Consequences

**Good:** on a phone each tool of the ring of a large window, less "Rename", is on the ring of a body, and "Dimensions" comes back.

**Bad:**
- The person must find the swipe; the three dots are the only mark.
- The plates of the dimensions do not keep away from the dots.
- The order of the tools on a small ring differs from the order on a large ring after the first turn.

## History

- 2026-12-18 · TASK-0577 · Accepted. Amends ADR-0119 item 2, ADR-0122 item 1 and ADR-0202 item 1.
- 2026-12-25 · TASK-0673 · ADR-0309 item 2 amends it: each tool has one direction, so the ring does not turn.
