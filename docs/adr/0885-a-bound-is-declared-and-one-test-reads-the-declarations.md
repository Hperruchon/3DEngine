---
id: 0885
title: A parameter declares its bound, and one test reads each declaration
status: Accepted
topic: Contracts, workflow
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0013']
amended-by: []
enforced-by: Design.Tests/Hosting/AllCommandsTests.cs
notes: P0.555, TASK-1749. Two optional members in FieldSchema. No new code, no change of a saved file.
---

# ADR-0885 — A parameter declares its bound, and one test reads each declaration

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context
Each handler declares its parameters, and tests repeated the same refusals and the same copy for each command. The bound of a size was hand code, so no test and no client could read it.

## Decision
1. `FieldSchema` has two optional members: `Above` (the value is larger) and `AtLeast` (the value is the same or larger). The schema endpoint writes them as `above` and `atLeast`. There is no "at most": no parameter needs it now.
2. `CommandBus` checks the bounds before the handler, one time for each command, with `E-GEOM-INVALID-PARAM` as before. A value that is not finite is refused. The message names the command, the parameter, the bound and the value.
3. `ParameterBinder` does not check a bound, because the opening of a log uses it. The replay goes through the bus, where the handler refused the same values before. So an old project gives the same design.
4. A hand check moves only when its bound and its code are equal. A bound that depends on another parameter or on the document stays in the handler, and so does a size with a code of its own.
5. `AllCommandsTests` finds the handlers and reads their declarations. A new command needs no line of test. The expected bounds come from the geometry: a length that has the name of a size is above zero. The table `OtherBounds` in the test holds each exception with its reason.

## What is still repeated
`Encode` and `Create` copy each parameter by hand: about 3,100 lines in 153 commands (1,600 and 1,490). The test compares each parameter through the log, and it found no fault in them.

A Roslyn source generator can write the two methods from the declaration. It keeps the fixed order, because the catalog stays by hand, and it works on Android, because it runs in the compiler. It removes at most these 3,100 lines. It adds a project, a set of rules for the names and types that differ, and code that a reader does not see. The advice is no for now: the test already finds a forgotten or an exchanged parameter. Look at it again when a fault of this type passes, or when the declaration changes for another reason.

## Alternatives
- The bound in `ParameterBinder`: the opening of an old log can then refuse an entry.
- Attributes on the records: a second declaration beside `FieldSchema`.

## Consequences
- The text of a refused size changes. Its code does not change, except for the next item.
- `CreateBox` accepted an infinite size in memory, and gave `E-IO-NOT-ENCODABLE` with a file. It now gives `E-GEOM-INVALID-PARAM`, as each other shape. A log cannot hold an infinite number, so no old project changes.
- When a command has two faults, the bound can now come before a fault of the document, such as a body that does not exist.
- A length whose name has no word of a size, such as a distance or a pitch, asks for no declaration.
- The bus does not check the bounds of a query. A query keeps its hand checks.
