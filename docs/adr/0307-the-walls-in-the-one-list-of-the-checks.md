---
id: 0307
title: The walls stand in the one list of the checks, with a limit that has a measure and a source
status: Amended
topic: Window, checks
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0084', '0100', '0108', '0117', '0226', '0252', '0306', '0403']
amended-by: ['0308']
affects:
  - Design.Contracts/Requirements/RequirementRecord.cs
  - Design.Core/Commands/AddRequirementCommand.cs
  - Design.Core/Commands/AddRequirementCommandHandler.cs
  - Design.Core/Commands/RequirementResults.cs
  - Design.Core/HistoryKinds/RequirementKind.cs
  - Design.Core/Queries/WallLimit.cs
  - Design.Core/Queries/CheckWallsAndGapsQuery.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Client.App/FitChecks.cs
  - Client.App/SessionScreen.cs
  - Client.App/WallChecks.cs
  - Client.App/Ui/WindowUi.Rows.cs
  - Client.App/Window/CheckList.cs
  - Client.App/Window/WindowAction.cs
enforced-by: Design.Tests/Queries/WallRequirementTests.cs
notes: Phase B2.4, TASK-0671. WallRequirementTests holds items 1 to 3, WallChecksTests holds items 4 to 7, and BodyRowsTests holds item 8.
---

# ADR-0307 — The walls stand in the one list of the checks, with a limit that has a measure and a source

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The window counted the gaps only (ADR-0306). `CheckWallsAndGaps` finds the thinnest wall and its two points, but a client had to name the requirement that
gives the limit. A limit of 1.2 mm in the project was thus not used by itself, and nothing said where 1.2 mm comes from. Annex 6 of the plan
asks for two optional fields and for one list of all the checks. It asks for "not verified" when no person gave a limit.

## Decision

1. **The record (amends ADR-0226 item 1).** A requirement gains `measure` and `source`, each optional. `measure` is `wall`: the value is the least
   thickness, in mm and above zero, and the references name bodies only. A gap has no measure, because its function gives its limits (ADR-0298).
   `source` has 1 to 200 characters and says where the value comes from. An older file has neither, and it opens with the same design.
2. **The engine selects the limits (amends ADR-0252 items 1 and 2).** With no named requirement, `CheckWallsAndGaps` uses each requirement with the measure
   `wall`. With no reference, it is for each printed body. With references, it is for these bodies and for the bodies that steps make from them. Each limit
   has its check, with its source. A limit of a wall is no limit of a gap.
3. **What can say "good".** An assumption, an estimate, a value that waits for its test and a value whose test failed are guesses. A wall never passes by a
   guess, but it can fail by one. Beside a round face, a wall passes only when the true round also passes, and fails only when the true
   round also fails (extends ADR-0403 item 1). Else it is "undecided". An STL body does not say which of its faces is round, so its wall never passes.
   A requirement with no measure, which a query names, keeps its older rule: its estimate can pass, and an STL body can pass. Only the rule of the round
   face is new for it, so a word "pass" or "fail" near the limit can become "undecided".
4. **One list (amends ADR-0306 item 2).** The title is "Contrôles :". The list holds the gaps and one line for each printed part, thus also for a
   project with one part. The refused lines come first, then those not verified, then the good ones. "Autres contrôles : pas lancés" stays.
   A screen that is too narrow for the title and the three words loses the title, and no word is cut.
5. **The line of a part.** The window asks one query for each printed part, off the thread of the frame, after the gaps. No count shows before the two end. It decides no word. With more than one
   limit, the line shows a refused one, else one with no answer, else the largest. With no limit it says "not verified" and gives the thickness.
6. **The card.** A touch on the line selects the part. The card gives the word, the wall, the limit and its source. The text of each card has 17 pixels.
7. **The marks.** The two points of the check, one on each face of the wall, show on the part. They are red when the wall is refused.
8. **No good word in the row of a part (amends ADR-0084 item 2, ADR-0100, ADR-0108 item 5 and ADR-0117 item 1).** "Extrude · correct" said that the last
   step has no fault, but it stood in green beside a refused part. The row keeps "failed", its code and "hidden".

## Alternatives considered

- **One query for all the parts.** One part that the app cannot read then takes the answer of each other part.
- **A limit of the app when the project has none.** The app would then say "good" by a value that nobody gave.
- **A new record for the limits.** Two records would hold one thing: ADR-0254 item 1 gives the precedent of a new field.
- **A field for the limit in the window.** Its place is in no page of the plan. The agent gives the limit.

## Consequences

- A project with no wall limit has one line "not verified" for each part, so its good count is not green before a person gives the limit.
- The window counts a wall and a gap in one number. The first words of a line say which one it is.

## History

- 2026-12-25 · TASK-0671 · Accepted: row B2.4. Shipped at v0.696.
- 2026-12-25 · TASK-0672 · Amended by ADR-0308: the list of the checks shows in Vérifier only.
