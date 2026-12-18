---
id: 0259
title: GetJoints names each joint whose parent or child is not a live body as unresolved, and keeps the state of its record
status: Accepted
topic: Queries, assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: ['0193']
amended-by: []
affects:
  - Engine.Core/Queries/GetJointsQuery.cs
  - Engine.Core/Queries/GetJointsQueryHandler.cs
  - Engine.Tests/Commands/RemoveBodyTests.cs
  - docs/guides/agent-loop.md
enforced-by: Engine.Tests/Commands/RemoveBodyTests.cs
notes: Phase P0.223, TASK-0575. Closes register entry R-0101. The session took the recommended option in the loop of the owner of 2026-12-18.
---

# ADR-0259 — GetJoints names each joint whose parent or child is not a live body as unresolved, and keeps the state of its record

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`RemoveBody` keeps each joint at the removed body (ADR-0246 item 2). The joint gives no placement, because the tree reads only
the live bodies, and the window lists it under "Unresolved". In the run of R45 of 2026-12-17, `GetJoints` gave such a joint with
`"state": "tight"` and no other sign (register entry R-0101). An agent that reads only `GetJoints` then sees a tight joint.

## Decision

1. **The list.** The result of `GetJoints` gets the field `unresolved`: the identifier of each joint whose parent or child is not
   a live body, in the order of the joints. The record of each joint stays as it is, with the state of its record, because an
   Undo of the removal makes the joint resolved again with that state. The guide of the agent names the field.

## Alternatives considered

- **A third state "unresolved" in the record.** The state is a field of `Engine.Contracts` that `SetJointState` writes and the log
  keeps; a state that the query derives would change its meaning, and a saved document would need a migration.
- **A state in the result only.** A copy of each record with a changed state gives two records of one joint with different
  values. A separate list keeps one record.

## Consequences

**Good:** an agent sees in one query which joints hold and which joints wait for a body.

**Bad:** a client that reads only `joints` still sees the state of the record. The guide tells an agent to read `unresolved`.

## History

- 2026-12-18 · TASK-0575 · Accepted. Amends ADR-0193 item 7. Closes R-0101.
