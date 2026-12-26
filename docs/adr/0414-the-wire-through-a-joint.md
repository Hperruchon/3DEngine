---
id: 0414
title: A wire through a joint is good only with its free length and a proof for the whole travel
status: Accepted
topic: Calculation, queries, electricity
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Wiring/WireMotionTests.cs
notes: Row S6.3, TASK-0833. Another agent reviews it, because it can say "good" (ADR-0824). `Design.Tests/Electric/MovingWireTests.cs` holds cases ELE-37 to ELE-40.
---

# ADR-0414 — The wire through a joint

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Sheet `electronique`, 4.15, gives the rules for the length, the bend and the tube. It does not say from where the free length comes, and the drawn path does not hold it. It also does not say what decides between two poses.

## Decision

1. **The free length is a value of the question.** `CheckWireMotion` takes `freeLength`. With no value, it takes the straight distances of the drawn points. This length is a supposition: the answer is then "depends" at best and never "refused".
2. **A section goes from clamp to clamp.** The two ends of the path are clamps too. The clamp holds the wire along the line that the person drew before it on the same body. With no such line, the bend is "not verified".
3. **The whole travel, not samples.** The largest distance comes from a formula, at a pose of the travel. For the tube and the bend, a range of angles is free only by a bound that covers each angle in it. If not, it is cut in two parts, down to a limit. What stays without a proof is "depends".
4. **"Refused" needs a real pose.** The wire is too short, or the shortest path with the smallest radius is longer than the wire at one angle. The second one needs clamps in one plane and four radii apart.
5. **No body has an exemption.** The two bodies of the joint count too. A clamp that lies on its body gives "depends" with the name of the body. "Good" needs clamps that stand off.
6. **One joint.** Several joints in one section give "not verified". Another joint of the project that can move gives "depends", because nobody knows its pose.
7. **The life of the wire is always "unknown".** The twist is compared only with a sheet that has `twistMax`.

## Alternatives considered

- **A saved free length in the path.** Refused now: it changes the saved files, and the question works without it.
- **The drawn length as the real one.** Refused: nobody cuts a wire at this length, so a false "good" is possible.
- **Samples of the travel.** Refused: the worst pose can be between two samples.

## Consequences

Good: a word "good" covers each angle of the travel.

Bad: the rule of the bend looks at each angle alone. It supposes that a wire can keep its gentle shape from one angle to the next. A search on 2,717 travels found no wire that bends below the limit, and this is not a proof. The rule is careful. Approximately one good travel in eight gets "depends" for its bend. A robot with several joints never gets "good".

## History

- 2026-12-26 · TASK-0833 · Written.
