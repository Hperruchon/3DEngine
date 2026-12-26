---
id: 0849
title: A rigid machine that slides on the floor can be "good", when each friction, bounce and order of the shocks gives the same answer
status: Accepted
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0843']
amended-by: []
enforced-by: Design.Tests/Mechanics/CheckMotionGroundTests.cs
notes: Row S7.23, TASK-1692. Another agent reviews it, because it makes a "good" possible (ADR-0824).
---

# ADR-0849 — A rigid machine that slides on the floor can be "good", when each friction, bounce and order of the shocks gives the same answer

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A machine that slips or lands was "it depends" at best (ADR-0843, item 5). One run has one friction, one bounce and one order of the shocks, and another one can give another motion.

## Decision

1. **Who can be "good".** A machine that nobody holds, that starts on the floor, and that has no spring and no joint that moves. The motion has a gap. The friction and the bounce of the floor are known.
2. **The runs.** One run has the middle of each value. Two runs have the ends of each value alone: height, two turns, each friction, each other range. Two runs have the ends of all the frictions together. 60 runs start at
   random places in the ranges. The lowest friction is divided by 1.2 when its state is only "published". `BounceRuns` repeats all of it for each bounce.
3. **The answer.** Each run gives the room to each limit: the gap less the longest way of a corner of each body or of a contact, the height above the floor of the bodies that start higher, the distance to the other objects, and the border of the feet at the end. The word
   is "good" only if the smallest room is larger than ten times its error, plus all that the values change. The error is the change with the step and with the order of the shocks.
4. **The tested range.** Mass ratio 100, friction 0 to 1.5, shock 4.43 m/s, 40 contact points (sheet `sol-chocs-marche.md`, section 6.9). Outside it, the word stays "it depends".
5. **A machine with motors that slides or walks** stays "it depends". Nobody calculates the effort of its motors on a floor where it moves, and a motor that is too weak changes the motion (R-0711).
6. **A held machine that presses on the floor** stays "it depends", for the reason of ADR-0843, item 6.

## Alternatives considered

- **The word of the 60 runs of a fall.** Refused: 60 random starts can miss the end of a range. The ends run too.
- **"Good" for a walk, with the efforts of the held machine.** Refused: a slip and a shock change the effort, so it can be a false "good".

## Consequences

Good: a part that slides a little on a slope has a sure answer. 170 random slides agree with the closed form, with no false "good".
Bad: many true cases stay "it depends": a gap below about two slips, a landing that bounces, and a high body that rocks (R-0709). A "good" costs more than 60 runs.

## History

- 2026-12-26 · TASK-1692 · Written.
