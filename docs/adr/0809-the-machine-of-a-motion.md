---
id: 0809
title: The machine of a motion names each thing that its numbers do not show
status: Accepted
topic: Calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Mechanics/Machine.cs
  - Design.Core/Mechanics/MachineDrives.cs
  - Design.Core/Mechanics/MachineReach.cs
  - Design.Core/Mechanics/MachineReader.cs
  - Design.Core/Mechanics/MachineTree.cs
enforced-by: Design.Tests/Mechanics/MachineReaderTests.cs
notes: Row S3.4, TASK-1629. Another agent reviewed and accepted it (ADR-0289).
---

# ADR-0809 — The machine of a motion names each thing that its numbers do not show

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The calculation of motion takes parts, masses, joints and motors. A project also holds things that this form cannot show: a loose joint, a loop, a mass that
nobody knows, or a load that nobody joined. If the reader leaves one out with no word, the answer can be a false "good".

## Decision

1. **The tree.** `MachineReader` starts at the held bodies and follows each tight joint in its two directions. Part 0 is the ground, and a fixed joint ties
   each held body to it. The frame of each part is the frame of the project at the present place.
2. **The names.** `Machine.Findings` names each thing that the numbers do not show, with the best word that it permits. `Machine.Best` is the worst
   of these words, and no answer can be above it.
   - `not-verified`: a loop, a joint that is loose or waits, a joint that lost a body, a value outside its stops, a mass that nobody knows, a thing that is gone,
     joined bodies that can move and are not held, a motor or an order on a joint that
     is not in the tree, and a spring whose free place is as near or nearer to its pivot one full turn away.
   - `depends`: a body that can still slide on its face, a mass or a sheet that is only supposed or has no side, a mass with no typical value, a moving body that does not count in the mass,
     and a spring on a pivot with no stops.
   - A loose joint has no effect only when the tree already holds its two bodies in place.
   - A later joint has no effect when its two bodies are one piece and it agrees with their places.
3. **A body that no tight joint holds.** It is `not-verified` until the reader proves that no moving part can touch it. The proof is a ball about the first joint that moves the part. The
   ball holds each place of the part with no stop, so it is too large. Past it, the body is listed and changes nothing.
4. **The drives.** A value that a sheet does not know is null, and a finding names it. It never becomes 0.
   - Each limit that can stop or break a motor comes with the numbers. An absent gear limit has its name, and an absent limit of a spring too. The reader does not name another absent limit of a motor,
     because the maker does not give it. It names a limit that the sheet writes as unknown.
   - A value for one voltage is only for that voltage. A sheet is `not-verified` when it has such a value and a voltage without it, or a part of the line of a motor.
5. **The turn of the stops.** The record of a pivot keeps no full turn. The stops hold 0 when a turn of them does. Stops of 0 and 360 degrees start at 0. Otherwise the low stop is above
   -180 and at most 180 degrees. The free place of a spring keeps the full turns that the person typed. It is `not-verified` when it is
   as near or nearer to the stops one full turn away. This starts at half of the part of the turn that is outside the stops: with stops of -90 and 90
   degrees, a free place of 190 has its name.
   - Stops that a person typed as 350 and 370 read as -10 and 10. A free place typed as 5 is then taken as 5, with no word. The person must type the
     stops and the free place in the same turn.

## Alternatives considered

- **Refuse a project that has one of these things.** Refused: the person gets no number and does not see what to correct.
- **Use the drawn boxes at the present place for item 3.** Refused: a load near the travel of an arm would be "too far away".
- **Hold the first body when nobody holds one.** Refused: it is a guess, and the torque depends on it.

## Consequences

Good: a later row takes `Best` and the names, and it cannot forget a thing.

Bad: a free body near the machine gives "pas vérifié", also when it is really out of the way. The person must join it, hold it, or move it away.
A real collision along the path is a later row.

Next: S3.5 keeps the result. S3.6 calculates the motion with its orders and gives the word. S7.5 adds the floor.

## History

- 2026-12-25 · TASK-1629 · Accepted during the run (ADR-0289), after three looks of another agent and their corrections.
