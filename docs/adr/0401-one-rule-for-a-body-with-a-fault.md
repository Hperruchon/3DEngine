---
id: 0401
title: One rule for a body with a fault, and a check that did not look does not pass
status: Amended
topic: Queries, geometry
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0037', '0048', '0197', '0252', '0253', '0256', '0264']
amended-by: ['0305', '0403', '0817']
affects:
  - Design.Core/Queries/GapLimit.cs
  - Design.Core/BodyFaults.cs
  - Client.App/BodyActions.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Core/HistoryKinds/StepFollow.cs
  - Design.Core/Queries/UnreadBodies.cs
  - Design.Core/Queries/CheckScrewsQueryHandler.cs
  - Design.Core/Queries/CheckToolAccessQueryHandler.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Core/Export/StlExport.cs
  - Design.Tests/Queries/BodyWithAFaultTests.cs
enforced-by: Design.Tests/Queries/BodyWithAFaultTests.cs
notes: Phase P0.501, TASK-0807. Findings E277 to E280, E282, E283 and E286 of the codebase review of 2026-12-25.
---

# ADR-0401 — One rule for a body with a fault, and a check that did not look does not pass

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

An edit can break a body. The body then keeps its last solid and gets a fault (ADR-0037 item 6). Each command, check and export had its own rule
for such a body. The review of 2026-12-25 found four false answers:

- a `Translate` made a new body with no fault, so the window said "correct";
- the check of a screw passed over the body and said "pass";
- the print export wrote the old solid;
- the check of the walls said "pass" when its search stopped before the end.

Promise 9 of the charter says: nothing in silence. An old project must open. An open applies each step again, so a step that the engine accepted
cannot be refused later (ADR-0037, Context). An old project can hold a joint, a hole or an independent copy on a body that a step made from a body with a
fault.

## Decision

1. **A step says that its body comes from a body with a fault.** When a step consumes a body with a fault, each body that it makes gets the fault
   `W-GEOM-OPERAND-FAULTED` (new). The bus gives it, for each command. The window, the queries and the events show it as each other fault. The
   next rebuild of the new body removes it, or gives the body its own fault.
   - This fault says one thing: the triangles of the body are older than the design.
   - No command refuses a body for this fault, and the owned kernel still builds its exact solid from the log, or says that it cannot. So each step
     that was accepted before is accepted now.
   - A body whose own rebuild failed has its own fault, as before (ADR-0037 item 6). `BodyFaults.OwnFault` gives this one, and each command and the
     owned kernel read it.
2. **A check does not pass over a body.** A check that needs the exact solid of a body gives no word when there is none: `E-GEOM-BODY-FAULTED` for a
   body with its own fault, `E-GEOM-FACES-FAILED` when the owned kernel cannot build the body. The check of a screw and the check of its tool look
   at each body. There, a body with no exact solid gives "undecided", and the answer names it.
   - An STL model, or an instance of one, counts only when its box can be where the screw or the tool is. Its triangles give its true box.
   - Each other body with no exact solid always counts, because nobody knows its present shape.
   - A fault that the check sees stays "fail". No thread is a "fail" only when the check read each body.
3. **An export of triangles refuses a body with a fault**, its own or the one of item 1, with `E-GEOM-BODY-FAULTED`. The file of the whole project is refused. The print export
   refuses this part, and it writes the other parts.
4. **No wall gives "undecided".** ADR-0305 item 1 amends this item: a complete search with no wall is undecided too.
5. **A length on a limit is good.** A wall or a gap of `CheckWallsAndGaps` that is at most 0.000001 mm below its limit passes, as in `CheckFits`.
6. **A check that measured nothing is "undecided"**, for example the gap of one body.
7. **An excluded body has no check of its walls and gaps**, unless the query names the body.

## Alternatives considered

- **Refuse a step on a body with a fault.** It is clear for the person. But an old project with such a step does not open then.
- **Give the new body the fault itself.** It needs no new code. But a hole, a joint, a function and `MakeIndependent` refuse a body with this fault.
  A review found two old projects that do not open then.
- **Write the fault in each command.** The four commands did not do it. The next command can forget it too.
- **"Undecided" for each project with an STL model.** It is simpler. But a robot holds many STL models, and no screw of it would pass.

## Consequences

**Good:** a check judges the design, and the window and the exports judge the triangles. Each one says when it cannot. A new check with no line in the
test fails the test.

**Bad:**
- One body with a fault and no exact solid makes each screw of the project "undecided" until the person repairs it.
- A body from `MakeIndependent` never has a rebuild. If its source had a fault then, it keeps the new fault for good.
- An old project with a step on such a body shows a fault that it did not show before. Its steps and its shape do not change.
- The union of a part with an independent copy never builds again (a known fault). So each body made from it keeps the new fault, and no STL file takes
  it.
- The pair check still judges a mix of pairs that touch and pairs that are apart as before (row B1.4).

## History

- 2026-12-25 · TASK-0807 · Written.
- 2026-12-25 · TASK-0667 · ADR-0305 amends item 4: a body with no wall is undecided, also when the search is complete.
- 2026-12-25 · TASK-0811 · Amended by ADR-0403: the tolerance and the excluded body are now in `CheckInterference` and `CheckFits` too.
- 2026-12-26 · TASK-1647 · Amended by ADR-0817: the files to make the parts give the STL of a body with a fault, with `_refuse` in its name.
