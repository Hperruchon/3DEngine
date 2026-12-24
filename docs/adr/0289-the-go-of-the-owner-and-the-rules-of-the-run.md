---
id: 0289
title: The go of the owner, the two lanes with their locks, and the decisions that another agent accepts during the run
status: Amended
topic: Process, run
date: 2026-12-24
supersedes: []
superseded-by: []
amends: ['0288']
amended-by: ['0291']
affects:
  - eng/lane/**
  - docs/design/order.md
  - docs/design/lane/**
enforced-by: Engine.Tests/Pipeline/LaneToolTests.cs
notes: Phase P0.271, TASK-0640; items 2, 3, 4 and 6 of P0.291, TASK-0642. The owner gave the go on 2026-12-24. Governance only.
---

# ADR-0289 — The go of the owner, the two lanes with their locks, and the decisions that another agent accepts during the run

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0288, item 10, forbade each code of the app until the owner said that the whole plan is finished. On 2026-12-24 he read
the complete plan, said that it is good, and gave the go. The plan holds 338 rows. One session cannot do them in a useful
time, and the owner is absent for most of the run.

Three rules of the repository would stop such a run. The workflow gave the first `Ready` task to each session, so two sessions
would take the same task. The owner accepted each new decision, and about 96 rows write a decision. The review gate counted
phases of the tracks R, K, V and P only, so no row of the plan would ever make a review due.

A lock in a file of the repository does not work, because each session has its own worktree and its own branch. The common git
folder is the one place that each worktree of one clone shares.

## Decision

1. **The go.** The code of the app can start (amends ADR-0288 item 10). `docs/design/order.md` is the order of work: the rows,
   their needs, the shared files, the stops and the rules of the run. Its section 3 holds the text that the owner accepted.
2. **Two lists, four lanes (ADR-0291).** One list holds the rows of the boxes, for the lanes B and B2. The other list holds the
   rows of the calculation, for the lanes S and S2. One lane has one worktree and one live session. The tool keeps the folder of each lane, and it refuses a session in another folder. The
   scheduled task names the worktree of its lane, so `due` brings a lane back from a wrong folder. If a lane of
   each list needs the same shared files, the lane of the boxes goes first.
3. **Locks.** `eng/lane/lane.js` keeps the locks in the folder `lanes` of the common git folder. A session takes its lane and gets
   a session number. It writes the time again at least each 20 minutes. A lock whose time is more than 45 minutes from now is
   dead, and another session can take it. A session whose number is not in the lock stops at once and changes nothing. A session
   that holds a lane can take the locks `merge`, `review` and `plan`, and its lane and these locks get their new time together. A
   session that lost the lock `merge` keeps its lane, and it does not merge. Each command reads and writes the files of the locks
   alone, so two sessions cannot take one lock at the same time.
4. **The next row.** `docs/design/lane/done.json` holds the rows that are Done. A task adds its row in its branch, and the tool
   reads the list of `origin/main`. The worktrees share this name, so they see each merge at once, and a merge that is taken
   back leaves the list. `lane.js next` gives the first row of the list that is not on main, not open and not parked, whose needs
   are on main, and whose shared files no other lane holds. A row of a block that no other lane has open goes before the others. `lane.js start` opens the row, and it checks the same rule
   again. An open row holds its shared files until `merged` or `leave`, also when its session stopped: its branch still exists.
   A lane with no row left in its list takes a row of the other list. Row P0.286 changes each file, so it runs alone, and no other row starts
   when its needs are on main. A repair has no line in the order: `lane.js start` takes its number and the letters of its shared
   files. A repair of a red main waits for no row, because no row merges while main is red, and one lane at a time
   makes it. A row whose work waits in a branch stays in its lane, and the tool keeps the name of the branch.
   `docs/design/lane/parked-rows.json` holds the rows that wait for the key of the owner or for his own wish. A row that failed
   two times is in the folder of the locks, where each lane sees it.
5. **A stop row and the visit of the owner are two facts.** A stop row is Done when its page is merged. A row that needs a stop
   row waits until the file `visits.json` in the folder of the locks names that stop. The session that gets the answer of the
   owner writes it, with the date and his words.
6. **The restart.** Each lane has a scheduled task in the Claude app of the PC, which starts a session each 30 minutes. The
   session goes to the worktree of its lane and runs `lane.js due` first. This command takes the lane and prints a session number,
   or it says that no session is necessary now. No session is necessary while a session holds the lane, and while the lane waits
   with no free row, except one session each 24 hours. A session that did not give its lane back gets 20 minutes more to show that
   it lives, and again 20 minutes when the PC slept between two looks. The tasks are settings of the app and not files of the
   repository. The owner permitted the two tasks on 2026-12-24 (Q82), and he can switch them off or delete them. No task puts the
   PC to sleep or wakes it.
7. **Decisions during the run.** Another agent accepts a new or changed decision, on three conditions: it breaks no promise of
   the charter, each old project opens with the same design, and it adds no external component. The owner alone still decides
   when the form of the saved files, the result of an old design or the role of the agent changes, except the three changes
   that section 3 of the order names. When two decisions disagree, or a decision and the code disagree, the session takes the
   choice that gives fewer results "bon". Each such choice goes in `docs/fr/choix-faits-sans-toi.md`, and the owner can take
   back each one.
8. **The review.** A row of the order counts as a product milestone for the review gate, for example `B1.1` or `S10.9`. A row
   that ends in `.0` holds expected answers and does not count. The limit stays 15. A lane starts the review when 12 are
   counted.
9. **The ledger.** An entry of the ledger is permanent, with two exceptions that the owner gave on 2026-12-24: the rename of
   row P0.286 changes old names in old entries, and a cleaning row removes old entries. Git keeps each one.

## Alternatives considered

- **One session for all rows.** Refused: the order shows that the two lanes are independent for most of the run.
- **A lock in a file of the repository.** Refused: a session sees it only after a fetch, and a merge is necessary to take it.
- **A lock with no time limit.** Refused: a session that stops at a usage limit would hold its lane for ever.
- **A scheduled task of Windows that starts the program of Claude.** Refused after a look at the PC: that program is not signed
  in, and the name of its folder changes at each update of the app.
- **The owner accepts each decision.** Refused by the owner: he lends this right for the time of the run, with three conditions.

## Consequences

**Good:** a fresh session reads the repository only and finds its next row. Two sessions do not take one lane. The run goes on
when the owner is absent, and each choice made for him is on one page.

**Bad:** the locks are files of one PC, so a second clone on another computer does not see them. A session that crashes holds its
lane for 45 minutes and two looks of the scheduled task, and its open rows until the next session of its lane. The lock is a rule
between sessions: nothing stops a session that does not run `mine`. The three conditions of item 7 need judgement, and a wrong
judgement is found only at the next stop. The scheduled tasks are settings of one PC, so no test reads them. They run only while
the app is open. Each look uses a small part of the usage of the owner, also when no session is necessary.

**Next:** row P0.272 puts the plan, the sheets and the mock-up in `docs/design/`. Row P0.273 makes the test of the old
projects, which item 7 needs for a decision that adds saved data.

## History

- 2026-12-24 · TASK-0640 · Accepted, from the go of the owner of 2026-12-24.
- 2026-12-24 · TASK-0642 · Item 6: two scheduled tasks of the Claude app and `lane.js due` replace a scheduled task of Windows and
  its program, with the yes of the owner (Q82). Items 2, 3, 4 and 6, after three reviews by other agents: the folder of a
  lane, the list of main, the time of the other locks, the rows before P0.286, the repairs and the parked rows.
