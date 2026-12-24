---
id: 0291
title: Four lanes work at the same time, two for each list of rows
status: Accepted
topic: Process, run
date: 2026-12-24
supersedes: []
superseded-by: []
amends: ['0289']
amended-by: []
affects:
  - docs/design/lane/**
  - eng/lane/**
enforced-by: Engine.Tests/Pipeline/LaneToolTests.cs
notes: Phase P0.294, TASK-0646. The owner, 2026-12-24 - « 4 files ».
---

# ADR-0291 — Four lanes work at the same time, two for each list of rows

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-24 the owner said that the work is slow for the resources that he has, and he asked for four lanes in place of two. With
two lanes, one session does the rows of the boxes one after the other, although many of these rows do not need each other.

## Decision

1. The lanes are B, B2, S and S2. The first letter gives the list: B and B2 take the rows of the boxes, S and S2 those of the
   calculation. The order of each list does not change.
2. Each lane takes the next free row of its list. The rules of ADR-0289 item 4 stay: the needs are on main, and no other lane holds
   the shared files. A row of a block that no other lane has open goes first, because two rows of one block often change the same
   files. If no such row is free, the lane takes a row beside the other one.
3. Each lane has its own worktree, its own numbers of tasks, decisions, repairs and register entries
   (`docs/design/order.md`, section 4). A scheduled task of the Claude app starts a lane again. The owner permitted those of the
   lanes B and S (Q82). The tasks of the lanes B2 and S2 wait for his permission. Without them, a person starts these lanes.
4. Before a session starts a row, it compares its files with the task file of each open branch. The letters hold only the
   shared groups of files, and two lanes of one list can still need one file with no letter.
5. The lanes B2 and S2 start in the evening of 2026-12-24. The first date was 2026-12-27, when his weekly quantity of use starts
   again. The owner changed it: « je veux surtout accelerer la depense de token ce soir, en travaillant sur plus de chose ».

## Alternatives considered

- **Three lanes.** In the play of the 338 rows, two lanes need 190 steps, three need 132 (two of them for the boxes)
  and four need 108.
- **Six lanes.** 101 steps. The longest chain of needs has 45 rows, and most of the waits come from the files of the window
  (letter U). Two more sessions cost more than they give.
- **A third and a fourth list.** The rows then need a new order and new needs between the lists. The two lists stay near the two
  subjects that the owner accepted.

## Consequences

**Good:** the play of the rows is about 40 percent shorter. A lane that waits for the owner or for a file does not stop its list.

**Bad:** four sessions use the quantity of use of the owner about two times faster. More branches are open at the same time, so more
merges meet a list that another lane changed. A review of the code starts after 9 counted rows (before: 12), because three other
lanes merge rows while it runs. The play counts one step for each row, and a real row can be longer or shorter.

## History

- 2026-12-24 · TASK-0646 · Accepted, from the words of the owner of 2026-12-24.
