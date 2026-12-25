---
id: 0290
title: A merge waits for the quick check of the PC, and GitHub runs each test after the merge
status: Amended
topic: Pipeline, run
date: 2026-12-24
supersedes: []
superseded-by: []
amends: ['0074', '0275', '0280']
amended-by: ['0614']
affects:
  - .github/workflows/ci.yml
  - eng/quick-check/**
  - eng/repo-gates/Program.cs
  - Design.Tests/OneSystem.cs
enforced-by: Design.Tests/Pipeline/QuickCheckTests.cs
notes: Phase P0.292, TASK-0643. The owner, 2026-12-24 - merge as soon as the quick tests pass on his PC.
---

# ADR-0290 — A merge waits for the quick check of the PC, and GitHub runs each test after the merge

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A task waited for the run of its branch on GitHub before its merge: about 7 minutes, and 15 minutes or more when GitHub gave no
macOS runner. Of 16 runs, 7 had no macOS runner at the first attempt. Each test ran at each merge, also a test of a thing that the
change could not touch. On 2026-12-24 the owner said that he sees no interest in such a test, and he decided: "fusion des que les
tests rapides passent sur mon pc".

Measures of 2026-12-24 on the computer of the owner: about 50 tests of 3802 took more than 60 % of the time of `Design.Tests` and
`Client.App.Tests`. 13 of these slow tests were gates that the program `eng/repo-gates` runs too. Two parts ran on one processor
of 28: the program of the gates (75 s) and the tests of the window (94 s).

## Decision

1. **The condition of a merge.** A task merges to `main` when the quick check passed on the PC with the newest `main` taken in, when
   the write-set check passed, and after the review of another agent when the change needs one (ADR-0614). It does not wait for GitHub.
2. **The quick check.** `node eng/quick-check/quick-check.js` builds, then it runs these parts at the same time: the gates of the
   repository in four parts, each test project that the change touches, and a comparison of the number of tests with
   `eng/test-floor.txt`. A test project is touched when it references a changed project, directly or through another project. A test
   that reads files of the repository as text runs when one of these files changes (`eng/quick-check/readers.txt`). A change of
   other documents runs the gates only. A file that no rule knows runs each test. A part that ran no test fails, and so does a part
   with a skipped test, except the tests that need files of the owner.
3. **The slow tests.** The owner removed the slow tests of the engine on 2026-12-24: « Enlève les test objectif pas sur que ca
   serve / Les test de fond pareil pas l'air utile sur le long term ». A small test of less than about one second holds each rule
   that would have no guard. A new test of the engine also takes less than about one second: it uses the smallest shapes that show
   the fault. `eng/quick-check/slow-tests.txt` lists the few tests that have no small form, and the tests of one tool, with the
   files that each one proves. The quick check runs such a test only when the change touches these files or the test itself.
4. **GitHub.** A push to `main` runs each test on each system. While one run goes on, only the newest push waits. A push to another
   branch starts no run, except a branch whose name starts with `ci/`, for a change that needs another system before its merge.
5. **A red run of `main`.** A real fault is repaired before the next merge, or the merge that made it is taken back.
6. **The version that the owner tries** at a stop is a commit of `main` whose complete run is green in each job.
7. **No gate runs two times in one run.** On Linux the step "Test" leaves out the gates that the job "Write set of the governing
   task" runs (amends ADR-0275 item 1). That job runs them also when its judge refused a commit.
8. **One base.** On `main` the judge, the range of the commits and the gates start at the same commit: the newest one whose job of
   the write set passed (amends ADR-0280). Before, the judge came from the tip before the push. A waiting run that a newer push
   replaced then let a new judge judge itself. So a new rule of the judge helps only after a run of `main` that holds it passed this
   job. A change that uses the new rule waits for this run.

## Alternatives considered

- **A shorter run on GitHub.** Two machines for the tests and a kept emulator save a few minutes. The missing macOS runner stays,
  and no merge waits for the run now.
- **A choice of the tests from the code that each one executes.** It is more exact. It needs one more external program and a new
  measure after each change.
- **The slow tests stay, for GitHub only.** This was the first choice of TASK-0643. The owner refused it (item 3).

## Consequences

**Good:** a check before a merge takes about one minute, and the gates are part of it. The lanes do not wait for a runner.

**Bad:** `main` can hold a fault of a slow test or of another system until its run ends, and one run can hold several merges. Then the
search reads the merges after the last green run. A small test holds the faults that somebody thought of: no test compares two
methods on a large shape now. The paths in the list of the slow tests need judgement: a wrong path hides a
fault until the run on GitHub. A run on `main` is the only proof on Linux, macOS and the phone.

## History

- 2026-12-24 · TASK-0643 · Accepted, from the words of the owner of 2026-12-24.
- 2026-12-24 · TASK-0645 · Item 3: the owner removed the slow tests of the engine, and small tests hold their rules.
- 2026-12-25 · TASK-1223 · Only some changes need another agent (ADR-0614).
