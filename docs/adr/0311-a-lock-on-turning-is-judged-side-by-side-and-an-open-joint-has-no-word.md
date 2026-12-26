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
3. **The corners.** The gap at the corners is not counted, and the answer says so.
4. **The making.** `CheckMaking` judges each pair with the errors of the two parts, and it keeps the worst.
5. **The open joint.** When a joint between the two bodies is not at its start, a gap that is too wide or too tight is "not verified", with the reason `joint open`.
   An overlap stays refused. At the start of the joint, each fault stays refused.

## Alternatives considered

- **Move the parts to the start of the joint for the check.** It gives a word for an open lid. It needs a second place of each part in the check. A later row can add it.
- **Judge one pair of sides.** A pocket that is not regular then gets a false "good".

## Consequences

- An open lid must be closed to read its gap.
- The free turn in degrees is not shown.
