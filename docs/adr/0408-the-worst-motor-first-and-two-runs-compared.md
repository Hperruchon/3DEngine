---
id: 0408
title: The worst motor of a motion is first, a late motor has its own runs, and two runs can be compared
status: Accepted
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Mechanics/SeveralMotorsTests.cs
notes: Row S4.3, TASK-0823. ResultComparisonTests and RunsEndpointTests hold item 4. Another agent reviews it, because it changes a calculation (ADR-0614).
---

# ADR-0408 — The worst motor of a motion is first, a late motor has its own runs, and two runs can be compared

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckMotion` judges each motor (ADR-0815). Its lines had the order of the joints, and no line said when a motor is at its limit. The leg of the case MOT-25 has two motors, and its
knee is 9 degrees late. The query answered after 4.8 minutes with "not verified" in place of "refused". There were two reasons. Each run had to be exact to 0.0001 rad, also for a
lag of 9 degrees. And the late knee was in the run that checks the hip.

An agent that changes a motor reads two results, and it had to compare each number itself.

## Decision

1. **The order of the lines.** The worst word is first: refused, not verified, depends, good. Between two motors with the same word, the first one uses more of its limit in its worst
   run: the part of its effort at that speed, or the part of its effort with no end, when the sheet gives one. If this is equal, the motor that fails first is first. The word of a motor alone gives its
   place, so a motor that is only "depends" because of another one is after it.
2. **The instants.** The line of a motor gives the instant of its worst moment, with the middle values. When a run asks more than the motor gives at its speed, the line also gives
   the first instant of this. A motor that only passes a limit of its gears, or its effort with no end, does not have this second instant. The
   efforts of the wanted motion give these instants, and not the late motion. A motion that repeats a move gives the first instant.
3. **A late motor has its own runs.** In these runs, each other joint does what its order says, as ADR-0815 item 3 says. The motors that have room are together in one run, which
   checks the program. The first calculation of a late motor is exact to 1000 times the gap, the next one to 30 times, and the last one to the gap. Only "refused" can come
   before the last one, and it needs a lag above its limit by the whole margin of that calculation. The last change of a lag is not its error: the review found a real error 30 times
   larger. The line gives this change with its true name. A motor that is not real in the run of the others has its own run for its check.
4. **Two runs.** `GET /runs/{id}?against={other}` adds `changes`: the word, the lines and the numbers of the other run (`before`) and of this run (`after`), with the change of each
   number. A line goes with the line of the same name, and a number with the number of the same name and unit. A thing that one result does not have is null, and never 0. The
   limits that only one result leaves out are in `notCountedBefore` and `notCountedNow`. Nothing says which result is better. Two runs of two queries, or a run with no result, give
   `E-API-RUN-COMPARE`. This works for each query with a long form.

## Alternatives considered

- **A query `CompareMotions` with two motions.** Refused: it calculates again what the runs have, and it cannot compare the same motion before and after another motor.
- **A word for the better result.** Refused: a motor can be better and a contact worse. The person decides.
- **The motor that fails first in time is first.** Refused as the first rule: a motor that is 2 % too weak at the start would hide one that is ten times too weak.
- **A comparison with a result in a file.** Later: S6.1 keeps a test with a name, and it can use the same class.

## Consequences

Good: an agent reads the weak motor in the first line, with its instant. It sees what another motor changes with one request. The leg of case 25 takes 36 s in place of 4.8 minutes in a debug build.

Bad: the error of the last calculation can also be a little larger than its margin. The second look found one machine of 531, near a known bad one, with 1.6 times the margin. It is
"refused" in place of "depends" in a band of 0.0034 degree at the limit. This is older than this decision. The correction belongs in `SettledMotion.cs`: more than one small change before it stops.
The lag of a very late motor is less exact than before. A lag above its limit by less than the margin gives "depends". Each late motor has its own runs, so many late motors take the sum of their times. The
host keeps the last 32 runs only, so an older run cannot be compared. A comparison after a new motor with a new identifier shows two lines: use `SetMotor`, which keeps the identifier.

Next: S3.9 and S4.4 show the first line on the card. S6.1 compares two kept tests.

## History

- 2026-12-26 · TASK-0823 · Written.
- 2026-12-26 · TASK-1686 · The false last calculation is corrected, on the safe side. More than one small change does not help: the known machine has five. One more run with other instants
  gives an estimate of the error, and the line shows it in place of the last change. A late motor can still have a larger error (R-0710), and it never has "good". So the band of "depends" at a limit is wider.
