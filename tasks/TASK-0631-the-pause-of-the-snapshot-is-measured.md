---
id: 0631
title: The pause of the snapshot of a new subscriber is measured, and the snapshot stays under the lock
status: Done
phase: P0.263
opened: 2026-12-20
depends-on: [0630]
governed-by: []
writes:
  create:
    - tasks/TASK-0631-the-pause-of-the-snapshot-is-measured.md
  modify:
    - tasks/TASK-0630-a-prism-in-a-passage-before-the-sweeps.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0631 — The pause of the snapshot of a new subscriber is measured, and the snapshot stays under the lock

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding P1 of the codebase review of 2026-09-23 (R-0027): a new subscriber builds the full snapshot while it holds the lock of
the broadcaster, which each commit needs (`Engine.Api.Http/WebSockets/EventBroadcaster.cs`, `AttachAndPrime`). The pause grows
with the count of bodies. Answer 6 of the owner on 2026-12-20 (TASK-0624): A, measure it on a large scene first, and move the
snapshot out of the lock only if the pause is long.

## Goal

A measure of the pause, and a decision from it.

## Scope

In: a measure of `SnapshotProjector.Project` on Documents of 100, 1,000 and 5,000 bodies, and the close of R-0027.

Out: a change of `EventBroadcaster`, because the pause is short.

## Acceptance criteria

- [x] The time of the snapshot is measured for 100, 1,000 and 5,000 bodies, in a Release build.
- [x] The decision and the numbers are in the ledger and in R-0027.

## Outcome

See the ledger entry v0.615.

## Method

A test program that was not kept made a `DocumentSession` with N boxes (N = 100, 1,000, 5,000), and timed `Project` seven times in
a read of the session, with `Stopwatch`. It gave the median and the largest time. `Project` reads the records of the Document only
(bodies, sketches, images, datums, references), not the meshes, so the size of a body does not change the time; the count of
bodies does.

Self-review: the numbers come from one computer (the computer of the owner, Windows, x64). The largest time of each series is the
first call, which includes the compile of the code at run time.

## Progress

- 2026-12-20: opened from answer 6 of TASK-0624, measured, and closed at v0.615.
- 2026-12-20: run 50628319859 of the branch (`560ada9e`) passed at attempt 1; merged to `main` at `301d0989` (TASK-0632).
