---
id: 0292
title: A gate finds the code and the documents that nobody uses
status: Accepted
topic: Process, code
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Tests/Governance/UnusedGateTests.cs
  - Design.Tests/Governance/unused-known-cases.txt
enforced-by: Design.Tests/Governance/UnusedGateTests.cs
notes: Phase P0.284, TASK-0648. The owner, 2026-12-24 - no unused code and no unused document stays.
---

# ADR-0292 — A gate finds the code and the documents that nobody uses

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner said on 2026-12-24 that no unused code and no unused document stays (`docs/design/order.md`, section 5.1). The compiler
warns only for a private member with no use. A public or internal member with no use gives no warning. A search in the text finds a
name in a comment, and it does not separate two methods with one name.

## Decision

1. **An item** is a type, a method, a property or a field. The gate binds each name with the compiler. It follows the names from the
   start of each program.
2. **An item that no program uses fails the gate**, also when a test uses it. A test uses what the program uses. An item that only an
   unused item names is unused too.
3. An item of a test project or of a tool in `eng/` fails only when nobody uses it. The program `eng/long-cases` judges the code, as a test
   does (ADR-0402). So it is no user of the code.
4. **The list of the known cases** is `Design.Tests/Governance/unused-known-cases.txt`. It holds the code that only a test used on
   2026-12-25. It can only become shorter. The gate has its own copy of the first names, so a new name fails.
5. **One exception.** The line "name : used by row X" permits code that an open row of the plan will use. The gate refuses the line
   when the row is Done.
6. An item that not even a test uses is never a known case. It leaves in the task that finds it.
7. **Each document has a row in `docs/INDEX.md`.** A document is a Markdown file, or a `.txt` or `.html` file of `docs/`. The row gives its own path, or its folder for a folder below `docs/` and for `tasks/`. The row of
   a folder of code gives no row to a document in it.
8. `RequirementReference.Kinds` leaves `Design.Contracts`. No code read this list. No saved file and no message holds it, so
   each old project opens with the same design.

## Alternatives considered

- **A search in the text.** It found 11 names with no caller and 88 that only tests name. It cannot separate two methods with
  one name, and a comment hides an unused method.
- **Methods only.** A property that only a test reads is also code that no program uses.
- **A comparison of the list with `main`.** A run on `main` has nothing to compare with, and a copy with no history gives no answer.
- **A count of the known cases.** A task could remove one name and add another one with the same count.

## Consequences

**Good:** a task that replaces a thing cannot leave the old thing with no use. The list shows how much code exists only for a test.

**Bad:** a test cannot read the inside of a class through a member that only this test uses. It reads the result that the program
uses. The gate reads no package. So a member with a common name, such as `Name`, can pass when its type has a user. The gate does
not see a property that code only writes, a script, a constructor, an operator, an event, a value of an enumeration and a parameter
of a record. It calls code unused that only reflection calls. A property that only JSON reads takes the attribute `[JsonInclude]`.

**Next:** P0.286 changes names. It changes them in the list and in the copy of the gate, in the same commit. B2.15 removes the old
window, and the last names of the window leave the list.

## History

- 2026-12-25 · TASK-0648 · Accepted during the run (ADR-0289), after the review of another agent.
- 2026-12-25 · TASK-0809 · Item 3: `eng/long-cases` is no user of the code.
- 2026-12-25 · TASK-1624 · Item 3: `eng/mujoco-judge` is no user of the code either, for the same reason.
