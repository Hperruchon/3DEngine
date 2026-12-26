---
id: 0311
title: A lock on turning is judged side by side, and an open joint has no word
status: Accepted
topic: Fits
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Fits/LockTurnTests.cs
notes: Phase B7.5, TASK-0686. It also closes R-0502.
---

# ADR-0311 — A lock on turning is judged side by side, and an open joint has no word

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The function `lock-turn` had no calculation: each pocket with flat sides was "not verified". An open lid left its rim, so the title said "Refusé" for a good design (R-0502).

## Decision

1. **The pairs.** The shaft and the pocket must be convex, on one axis, with the same even number of flat sides, at least 4. Each two opposite sides of the shaft are
   judged with the two sides of the pocket. The worst pair gives the word. Another shape is "not verified".
2. **The turn.** Gaps in the range do not prove that the shaft is held. The shaft must not turn in the widest pocket that the range permits. If it can, there is no "good".
   `CheckMaking` does this again with the smallest made shaft and the largest made pocket. A size from the height of the layers is "not verified".
3. **The corners.** The gap at the corners is not counted, and the answer says so.
4. **The making.** `CheckMaking` judges each pair with the errors of the two parts, and it keeps the worst.
5. **The open joint.** When a joint between the two bodies is not at its start, a gap has no word, good or bad: it is "not verified", with the reason `joint open`.
   An overlap stays refused, also when it is on one pair of sides only. At the start of the joint, each fault stays refused.

## Alternatives considered

- **Move the parts to the start of the joint for the check.** It gives a word for an open lid. It needs a second place of each part in the check. A later row can add it.
- **Judge one pair of sides.** A pocket that is not regular then gets a false "good".

## Consequences

- An open lid must be closed to read its gap. An axis or a pivot that is moved must go back to its start.
- The free turn in degrees is not shown.

## History

- 2026-12-26 · TASK-1668 · Item 5: a joint is between the two bodies when it is on a chain of joints between them. A body that no joint places is on the ground (R-0503).
