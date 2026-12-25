---
id: 0267
title: An agent script builds three modules of a bookcase by connectors, checks them, and proposes a wider module
status: Accepted
topic: Assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Engine.Tests/Assembly/BookcaseModuleCase.cs
  - Engine.Tests/Assembly/BookcaseScenarioTests.cs
  - Engine.Tests/Scenarios/ScenarioFixtures.cs
  - Engine.Tests/Scenarios/ScenarioHarnessTests.cs
  - eng/scenario-run/ScenarioRun.csproj
enforced-by: Engine.Tests/Assembly/BookcaseScenarioTests.cs
notes: Row R28, TASK-0583. ADR-0157 item 12 asks for the scenario. The session took the recommended option of each choice in the loop of the owner of 2026-12-18.
---

# ADR-0267 — An agent script builds three modules of a bookcase by connectors, checks them, and proposes a wider module

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0157 item 12 asks for the end-to-end scenario of the bookcase: the agent places the panels of a module by connectors, uses one
module several times, checks the gaps and the screws, and proposes a change of a width. Section 13 of
`e4ded768:docs/proposals/2026-11-15-assembly-and-agent-design.md` gives the criteria C1 to C11. Each part exists now: the connectors
(ADR-0194), the holes and screws (ADR-0198, ADR-0256), the requirements (ADR-0226, ADR-0253), the patterns (ADR-0263) and the
preview and accept of a proposal (ADR-0185, ADR-0188). No code of the engine changes.

## Decision

1. **The agent is a script.** `BookcaseModuleCase` sends commands and reads queries through a `DocumentSession`, as a client of
   the surface does. From a brief (an inside width of 600, a depth of 300, a height of 700, panels of 18 and a back of 6, a pitch of
   700) it makes four boxes, places the two sides on the ends of the shelf and the back on its rear face with
   `PlaceByConnectors`, makes a clearance hole in the back and a tapped hole in the shelf, adds an M5 screw, adds the rule of a gap
   of 10 mm and the load of a shelf with the status "to-verify", and makes a linear pattern of three of each panel. That is 16
   commands and 12 panels.
2. **The change of a width is a proposal.** The agent reads the placement of each side with `GetBodyInfo` and proposes one group:
   `SetBoxSize` of the shelf and of the back, and a `PlaceBody` of each of the six sides outward by half of the change. The copies
   follow the size of their source, but a copy keeps the placement that its pattern gave, so each side needs its own move. The
   screw is on the axis of the module, so a new width keeps it in its holes.
3. **The criteria.** Until TASK-0645 `BookcaseScenarioTests` proved each criterion below. Now `ProposalAcceptTests`,
   `ProposalPreviewTests` and `RequirementTests` hold C3, C6 and C7 on small bodies, and `BookcaseScenarioTests` proves the others:
   C1 (16 commands), C4 (a shelf 1 mm too long gives six overlaps, and the clean case none), C5 (each pair has the class
   `Guaranteed`, the rule of a gap `DependsOnData`, and the load "to-verify"), C9 (66 pairs in less than 30 s) and C11 (the load has
   its own record). C3: each panel, the screw and the requirement keep their identifiers and resolve. C6: the boxes of the preview are
   the boxes after the accept. C7: a change with no effect lets the accept apply, and a change with an effect holds it. The scenario `bookcase-modules` of the harness proves C2 with a save and an open, and
   continuous integration runs it on three operating systems. C8 and C10 are criteria of the window; this row does not prove them.

## Alternatives considered

- **The 19 bodies of the case of the owner.** They are volumes and panels from a file of the window, with no connector and no
  screw. A module of four panels shows each step of the brief, and three copies show the reuse.
- **A language model as the agent.** It is the real case, but a test cannot run it in continuous integration. The script gives the
  same commands and queries; R45 runs a real agent in the window.
- **A screw on each module.** A copy of a pattern is a body with no screw, and a screw on a copy needs a hole of its own. The
  screw of the first module proves the check.

## Consequences

**Good:** the scenario runs in each build, and `eng/scenario-run -- bookcase-modules` prints its criteria.

**Bad:**
- A copy keeps its placement, so a change of a width moves each side of each copy, one command each.
- The physical load test of a shelf waits for the owner; the scenario records the requirement only.

## History

- 2026-12-18 · TASK-0583 · Accepted.
- 2026-12-24 · TASK-0645 · Item 3: the two slow tests of the proposals are gone (ADR-0290 item 3).
