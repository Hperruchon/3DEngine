---
id: 0884
title: A common behaviour is tested at its common mechanism
status: Accepted
topic: Process, run
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0802', '0824']
amended-by: []
enforced-by: Design.Tests/Governance/CodebaseReviewGateTests.cs
---

# ADR-0884 — A common behaviour is tested at its common mechanism

## Context

At v0.895 the repository had 122,084 lines of application code and 125,611 lines of tests. The tests took 38 % of the tokens, the code
23 %. The owner ordered a new strategy on 2026-12-27.

## Decision

This replaces item 1 of ADR-0824, and the test file of each piece of ADR-0802 item 1.

1. A common behaviour is tested one time, at its common mechanism. Each use of the mechanism gets this protection with no new test code.
2. These changes need no new test and no word about it: a standard command, query, parameter, registration, encoding, route or button,
   a simple data type, a property with no logic, a text, a colour, an icon, a refactoring, a document.
3. A specific test is for a new proof: geometry, physics, a word that a calculation gives, a new common mechanism, a rule of the domain,
   old files, loss of data. A general property that holds for many cases is better than one test for each case.
4. The expected result comes from an independent source: exact mathematics, reference data or another program. A test of a declaration
   does not take its expected result from that declaration. A thing that is absent from a list must make a common test fail.
5. For a fault: see if a test finds it, then add a case to a table, then make the mechanism better, and only then write a new test.
6. There is no number of tests to reach and no limit of lines. Each important line of an acceptance is checked, by a present test when one
   is sufficient.
7. An old test leaves when its protection is somewhere else, or when it protects nothing. A measure shows it, not a guess.
8. The same test written again is a sign that a mechanism is missing.

## Consequences

**Good:** a standard function costs no test, and one better mechanism protects each function.
**Bad:** a fault in a common mechanism reaches each function, so its own test must be strong.

## History

- 2026-12-27 · TASK-1751 · The record is written.
