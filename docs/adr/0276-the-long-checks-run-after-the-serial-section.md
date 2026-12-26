---
id: 0276
title: The long checks run their long part after the serial section of the session
status: Accepted
topic: Queries, session
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/DocumentSession.cs
  - Design.Core/QueryBus.cs
  - Design.Core/Queries/ISplitQueryHandler.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Design.Core/Queries/CheckPosesQueryHandler.cs
  - Design.Core/Commands/JointTree.cs
  - Design.Core/Queries/CheckFitsQueryHandler.cs
  - Design.Core/Analysis/ICalculationHandler.cs
  - Design.Core/Queries/GetWallRangeQueryHandler.cs
  - Design.Core/Queries/CheckBendingQueryHandler.cs
  - Design.Core/Queries/GetThinZonesQueryHandler.cs
enforced-by: Design.Tests/Queries/SplitQueryTests.cs
notes: Phase P0.248, TASK-0616. Finding E275 of the codebase review of 2026-12-18. The owner, 2026-12-20, Q2 A.
---

# ADR-0276 — The long checks run their long part after the serial section of the session

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`DocumentSession.Query` holds the serial section of the session while the handler of the query runs. The checks
`CheckInterference`, `CheckWallsAndGaps`, `CheckTravel` and `CheckPoses` can take many seconds: on the lamp support case
`CheckWallsAndGaps` took about 34 seconds (finding E275 of the codebase review of 2026-12-18). Each command of the person
waits for that time. On the desktop the query of an agent goes to its fork (ADR-0223), but a query from the program
`design-api-http`, from the command line or from the person holds the one session.

The owner chose on 2026-12-20 (answer Q2 A) that the long checks run on a copy of the Document outside the serial section, in
each host.

## Decision

1. **A query in two parts.** A handler can implement the internal interface `ISplitQueryHandler`. Its method `Begin` runs in the
   serial section: it reads the Document and the backend, and gives a function. The function runs the long part, and reads
   only what `Begin` copied: records, solids of the owned kernel, triangle lists and identifiers. A refusal in `Begin` is a
   function that gives the refusal (`SplitQuery.Done`).
2. **The bus.** `QueryBus.Begin` gives the function of a query: for a handler of two parts it calls `Begin`; each other handler
   runs whole in it. The version of the answer is the version that the section read. `QueryBus.Query` runs the two parts
   together, for a caller that holds no section.
3. **The session.** `DocumentSession.Query` calls `QueryBus.Begin` in the section, releases the section, and then runs the
   function. All hosts use this method, so each host gets the change.
4. **The four checks.** The part in the section of each check reads what it reads before this ADR, up to the solid or the
   triangles of each body and the count of the pieces. The joins of the tiles, the walls, the gaps, the pairs and the samples
   come after the section, in the method `Rest`. `CheckPoses` makes the part of each body at each placement of each pose in
   `Begin`; a body at the placement of its last part keeps that part. A refusal of a part stops `Begin`, and `Rest` gives it at
   its place in the order, so each refusal is the refusal before this ADR. `CheckTravel` places its samples with a copy of
   the order of the log, of the live bodies and of the joints (`JointTree.Subtree` on those copies).
5. **The proof.** `SplitQueryTests` holds that each of the four checks has two parts, that `Rest` and the closures of each
   handler keep no Document and no backend, that a command applies while the long part of a query runs, and that the pair
   check answers for the Document that its first part read.

## Alternatives considered

- **A copy of the whole Document.** `Document` holds its records only; the feature list and the placements of the steps of
  the joints are tables of the bus, keyed by the object of the Document (`FeatureList`, `StepFollow.PlacedBy`). A copy has
  none of them, so a solid of the copy can differ from the solid of the Document. The triangles of a mesh body are in the
  backend, which is not safe to read outside the section. So the copy is the part of the Document that the check reads, as
  the check reads it in the section.
- **A replay in a fork (ADR-0185).** It gives a whole Document with its own backend, but a replay of the whole log for each
  check costs more time than most checks.
- **A lower limit of the work.** It makes the wait shorter, but a command still waits.

## Consequences

**Good:** a command of the person waits only for the part of a check in the section: the list of the bodies and their solids.
The answer of a check is the answer for one version of the Document, as before (ADR-0008 section 6).

**Bad:** the answer of a check can be older than the Document when it comes; its `asOfDocumentVersion` says which version it
is. The part in the section still builds each solid that the cache of the kernel does not hold.

## History

- 2026-12-20 · TASK-0616 · Accepted, by the answer Q2 A of the owner.
- 2026-12-25 · TASK-0657 · No change of a decision. A name in the text: `StepFollow.PlacedBy` (ADR-0297 item 7).
- 2026-12-25 · TASK-0660 · `CheckFits` (ADR-0299) has the two parts too.
- 2026-12-25 · TASK-1206 · No change of a decision. The long form of a query (ADR-0605 item 1) has the same two parts, so the affects field names its file.
- 2026-12-25 · TASK-0663 · `GetWallRange` (ADR-0302) has the two parts too.
- 2026-12-25 · TASK-1617 · The query CheckBending (row S4.1) has the two parts of item 4.
- 2026-12-26 · TASK-0820 · The query GetThinZones (row S4.2) has the two parts of item 4.
