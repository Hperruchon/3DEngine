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
enforced-by: Design.Tests/Pipeline/LaneToolTests.cs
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
6. **Fast, and no work two times.** On 2026-12-25 the owner asked how to be fast, do much and make nothing two times, and he
   accepted five rules (`docs/design/order.md`, section 2, "Fast"): the rows that open the way go first; the answers are written for
   the first four blocks with work only, and the tool holds it; two agents calculate only the answers on gaps, contacts and lids;
   small rows that change the same files go together; and no task or check runs that is not strictly necessary. Another agent still reviews each change before its merge.
   The number of blocks was three until the evening of 2026-12-25. The blocks B3 and B4 then had one row left each, and both rows
   waited for the window (B2.8). They kept two of the three places, so the answers of B5 waited, and with them all the code of B5.
   With four, one block more can start, and the answers are still near their code.
   On 2026-12-25 the owner also freed far answers by name (« on augmente la cadence », then « oui »). B7.0 has no end. B9.0, B10.0,
   B17.0, S8.0, S9.0 and S10.0 are free until his weekly quantity of use starts again, on 2026-12-27 at 09:00 UTC. The tool holds
   the list (`FREED_ANSWERS`). These rows only fill an empty place: each other free row of the list goes first. Only the owner adds a name.
7. **A row waits only for what it uses.** On 2026-12-25 the owner asked if work can go forward while the window is made. The commands
   that change and remove a chamfer and a round are now a row of their own (B3.5), so B6.3 does not wait for the window. The typed mass
   (S3.1) waits for the inertia of a shape (S2.2) and not for the judge of the motion (S2.7). S3.2 and S3.3 still wait for this judge.

## Alternatives considered

- **Two calculations of each answer** (the rule until 2026-12-25). In the plan, a second agent found 24 wrong numbers of 1456. MuJoCo,
  CalculiX or a known formula finds most errors of this kind later, so the second calculation stays where no other judge exists.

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
lanes merge rows while it runs. A wrong answer with one calculation can stay until its judge runs. The play counts one step for each row, and a real row can be longer or shorter.

## History

- 2026-12-24 · TASK-0646 · Accepted, from the words of the owner of 2026-12-24.
- 2026-12-25 · TASK-0652 · Item 6: five rules to be fast, from the words of the owner of 2026-12-25.
- 2026-12-25 · TASK-1212 · Item 6: the answers are written for four blocks in place of three, and the owner freed seven far answers. Item 7.
