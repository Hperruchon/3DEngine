---
id: 0886
title: The tests are checked by their names, and no file holds their number
status: Accepted
topic: Pipeline
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0275', '0290']
amended-by: []
enforced-by: Design.Tests/Pipeline/QuickCheckTests.cs
notes: P0.556, TASK-1750. The owner ordered it on 2026-12-27.
---

# ADR-0886 — The tests are checked by their names, and no file holds their number

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context
`eng/test-floor.txt` held the exact number of the tests of each project. Each merge changed it by hand, and two branches were in conflict on it. A new number could hide a test that disappeared, and the check gave no name.

## Decision
1. `eng/count-tests.js` is the one check, on the PC and on GitHub. The file of the numbers is deleted.
2. **Each test ran.** `ran <folder>` compares the test methods of the source with the results that the run wrote. A method that did not run fails by its name. The only exceptions are the filter of the gates and the tests that need files of the owner, and on the PC also the slow tests that the change does not touch. A project that ran no test fails, and so does a skipped test.
3. **No test disappears without a word.** `gone <base>` compares the test methods of the base with those of the change, with Git and without a build. A method that is renamed in its class, or moved with the same body, is not absent.
4. The word is one field of the task file: `removed-tests: [Design.Tests.Making 12, Design.Tests.X.YTests 3]`. Each item is the start of a full name and the number of its absent methods. The tool prints the exact line. On the PC the number is exact. On GitHub it is a maximum, because the range there can be a part of the task.

## Alternatives
- Update the number automatically. A test that disappears then changes the number, and nobody sees it.
- A list of the names of all the tests in a file. Each merge changes it, as before.

## Consequences
- A new test, or a test that stays, asks for nothing.
- A row of data that leaves a theory is not a method: the check does not see it. The old number saw it.
- Two facts that become one theory need the field.
- The names come from the text of the source, with the standard indentation. On 2026-12-27 they agreed with `--list-tests` in three projects.

## History
- 2026-12-27 · TASK-1750 · Accepted, by the order of the owner of 2026-12-27.
