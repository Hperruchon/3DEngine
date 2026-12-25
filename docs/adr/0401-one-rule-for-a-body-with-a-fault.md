---
id: 0401
title: One rule for a body with a fault, and a check that did not look does not pass
status: Accepted
topic: Queries, geometry
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0037', '0048', '0197', '0252', '0253', '0256', '0264']
amended-by: []
affects:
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
cannot be refused later.

## Decision

1. **A step keeps the fault.** A body that a step makes from the bodies that it consumes takes the fault of the first of them that has one. The bus
   gives it, for each command. The next rebuild of the new body removes the fault, or gives a new one.
2. **A check does not pass over a body.** A check that needs the exact solid of a body refuses a body with a fault with `E-GEOM-BODY-FAULTED`. The
   check of a screw and the check of its tool look at each body. There, a body with no exact solid gives "undecided", and the answer names it.
   - An STL model counts only when its box can be where the screw or the tool is. Its triangles give its true box.
   - A body with a fault always counts, because nobody knows its present shape.
   - A fault that the check sees stays "fail". No thread is a "fail" only when the check read each body.
3. **An export of triangles refuses a body with a fault** with `E-GEOM-BODY-FAULTED`. The file of the whole project is refused. The print export
   refuses this part, and it writes the other parts.
4. **No wall and a search that stopped give "undecided".** A body with no wall passes only when the search is complete.
5. **A length on a limit is good.** A wall or a gap of `CheckWallsAndGaps` that is at most 0.000001 mm below its limit passes, as in `CheckFits`.
6. **A check that measured nothing is "undecided"**, for example the gap of one body.
7. **An excluded body has no check of its walls and gaps**, unless the query names the body.

## Alternatives considered

- **Refuse a step on a body with a fault.** It is clear for the person. But an old project with such a step does not open then.
- **Write the fault in each command.** The four commands did not do it. The next command can forget it too.
- **"Undecided" for each project with an STL model.** It is simpler. But a robot holds many STL models, and no screw of it would pass.

## Consequences

**Good:** the window, the checks and the exports say the same thing about a body with a fault. A new check with no line in the test fails the test.

**Bad:**
- One body with a fault makes each screw of the project "undecided" until the person repairs it.
- An old project with a step on such a body shows a fault that it did not show before. Its shape does not change.
- A command that needs the exact solid refused such a body before too, because the owned kernel does not build it. One case differs: the backend
  fails and the owned kernel does not. No known project has it.
- The pair check still judges a mix of pairs that touch and pairs that are apart as before (row B1.4).

## History

- 2026-12-25 · TASK-0807 · Written.
