---
id: 0278
title: The result of a query is a reference type, so a failed query gives no value
status: Accepted
topic: Queries, contracts
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Engine.Contracts/QueryResult.cs
  - Engine.Core/QueryBus.cs
  - Engine.Core/DocumentSession.cs
  - Engine.Core/Preview/PreviewDifferences.cs
  - Engine.Cli/JsonRenderer.cs
enforced-by: Engine.Tests/Queries/QueryResultShapeTests.cs
notes: Phase P0.250, TASK-0618. Finding E13 of the codebase review of 2026-10-04 (R-0028). The owner, 2026-12-20, Q4 A.
---

# ADR-0278 — The result of a query is a reference type, so a failed query gives no value

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`QueryResult<T>` has the member `T? Result`. For a reference type, `T?` is a nullable reference, the bus gives null for a failed
query, and the nullable analysis makes a caller check the value before a read. For a value type, `T?` in an open generic type
is `T` itself, so the bus gives `default(T)`. A failed `GetBoundingBox` read as `Query<Aabb>` gave a box of zeros with the
error, and a caller that did not read `Error` used the zeros (finding E13 of the codebase review of 2026-10-04, R-0028). Each
`Engine.*` project builds with `Nullable` on and each warning as an error.

The owner chose on 2026-12-20 (answer Q4 A) that `QueryResult` gives no value when it has an error, so the compiler makes each
caller check. This is a change of the public shape of `Engine.Contracts`; the answer of the owner approves it.

## Decision

1. **The constraint.** `QueryResult<T>` has the constraint `where T : class`, and so has each generic method that gives one:
   `QueryBus.Query`, `QueryBus.Begin`, `DocumentSession.Query` and `JsonRenderer.WriteQueryResult`. A query with a result of a
   value type does not compile.
2. **A result of a value type.** A caller of a query whose result is a value type, as `GetBoundingBox`, asks for `object` and
   reads the value with a pattern or a cast: `result.Result is Aabb box`. A failed query gives null. The handlers, the wire and
   the JSON of the hosts do not change: the result of `GetBoundingBox` is still an `Aabb`.

## Alternatives considered

- **A method `TryGetResult` in place of `Result`.** It also forces a check, but the JSON of the hosts reads the public members
  of the record, so `Result` must stay, and each of about 300 callers would change.
- **`Aabb` as a class.** `Aabb` is a value of each backend and of many records; a class changes its equality of `default` and
  each `Aabb?` in the code.
- **A check at run time.** The bus could throw for a value type, but the compiler finds each caller before a test runs.

## Consequences

**Good:** a failed query gives null for each result type, and the compiler refuses a read of `Result` with no check, except
where a caller writes `!` or a cast.

**Bad:** a caller of `GetBoundingBox` writes `Query<object>` and a cast or a pattern. About 45 callers in the tests and two in
the code changed.

## History

- 2026-12-20 · TASK-0618 · Accepted, by the answer Q4 A of the owner.
