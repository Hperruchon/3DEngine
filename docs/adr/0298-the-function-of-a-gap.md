---
id: 0298
title: The function of a gap is a record of the Document, and its range comes from one table
status: Accepted
topic: Contracts, assembly, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Contracts/Requirements/RequirementRecord.cs
  - Design.Contracts/Fits/**
  - Design.Values/FitTable.cs
  - Design.Core/Commands/AddFitCommand.cs
  - Design.Core/Commands/AddFitCommandHandler.cs
  - Design.Core/Commands/SetFitCommand.cs
  - Design.Core/Commands/SetFitCommandHandler.cs
  - Design.Core/Commands/RemoveFitCommand.cs
  - Design.Core/Commands/RemoveFitCommandHandler.cs
  - Design.Core/Commands/FitResults.cs
  - Design.Core/HistoryKinds/FitKind.cs
  - Design.Core/Queries/GetFitsQuery.cs
  - Design.Core/Queries/GetFitsQueryHandler.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Tests/Fits/*.cs
  - Design.Core/Queries/CheckFitsQuery.cs
enforced-by: Design.Tests/Fits/FitTableTests.cs
notes: Row B1.1, TASK-0659. FitCommandTests holds items 1 to 4. It adds a record to Design.Contracts, so another agent reviewed and accepted it (ADR-0289).
---

# ADR-0298 — The function of a gap is a record of the Document, and its range comes from one table

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A gap is right or wrong only for a use: a lid that slides needs another gap than a pin that turns. The app does not know this use, so
its check compares each gap with one number. `docs/design/annex.md`, sections 4 and 5, gives ten functions and their ranges.

## Decision

1. **The record.** `FitRecord` holds the function, two faces, two optional opposite faces, and the optional typed limits with their
   source. It is a kind of record of ADR-0297 with the word `fit`. It is not the intended contact of ADR-0254, which says
   that a touch is no fault. It holds no gap and no verdict.
2. **The commands.** `AddFit`, `SetFit` and `RemoveFit`. `SetFit` gives each field again. `faces` is one text with 2 or 4 names, in
   the order A, B, opposite A, opposite B. A command is refused when a face is on no live body, when A and B are on one body, when an
   opposite face is on another body than its face, or when another function has the same pair of faces. It is also refused when a name
   is on two live bodies, because a copy has the face names of its source, and when a body that can have the face has a fault. The app
   never chooses in silence. A function takes the identifier of its command, so a known identifier is refused. A `SetFit` that changes
   nothing is refused. A `SetFit` that keeps the four faces does not look for them again.
3. **The typed limits.** `rest` takes no limit and two faces. `never-touch` takes a minimum above 0. `lock-turn` takes a minimum and a
   maximum. Each other function takes both or none, and typed limits replace the table. Only `press` takes a limit below 0.
   A source needs a typed limit and has at most 200 characters.
4. **The query.** `GetFits` gives each record and the class of the standard that gives its range. It gives no gap: `CheckFits` (row
   B1.2) gives the gap and the verdict. A record stays when a face goes away, and `CheckFits` then answers "not verified".
5. **The table.** `FitTable` in `Design.Values` holds the cells of ISO 286-1:1988 in whole micrometres. A range includes its upper
   size, and 0.000001 mm past an edge is on the edge. A size with no value gives no range: "not verified". Above 250 mm only
   H11/c11 has values, and above 500 mm no class has one. A size of 0 or less is refused.
6. **The word of a gap with two limits.** `FitRange.VerdictOf` gives the word when the parts have the limits of the drawing or of a
   catalogue: both ends inside is `good`, both ends outside is `refused`, one end outside is `depends`. A missing side or an unconfirmed
   value is `not-verified`. A guess is `depends`. The word is for the range only: `CheckFits` looks for
   an overlap in one place, and it answers "not verified" for a `press` in its range, because nothing calculates the hold yet.

The document file holds commands, so an old project opens with the same design.

## Alternatives considered

- **A function as a field of the intended contact.** A contact names two bodies and not two faces, and one pair of bodies can have
  several functions.
- **The body in each name of a face.** It permits a function on a copy. The text of `faces` can get it later with no change of a saved
  project, so it waits for the first object that needs it.
- **A command that accepts a face that does not exist.** An error of typing then gives "not verified" with no reason at the time of the
  error.

## Consequences

**Good:** the rows B1.2 to B1.7 read one record and one table. A test compares each cell with the file that was read in the standard.

**Bad:** a function on a body that has a copy is refused, for example one of four equal feet. If the copy comes after the function, the
name is on two bodies: `CheckFits` must then answer "not verified". The list of the dependants of a body (ADR-0246) does not name a
function, as it does not name a screw or a contact.

## History

- 2026-12-25 · TASK-0659 · Written, and accepted by another agent after corrections.
- 2026-12-25 · TASK-0660 · `CheckFits` (ADR-0299) reads the record and the table.
- 2026-12-25 · TASK-0671 · No change of a decision. The comment of `RequirementRecord.cs` cites it, so `affects` names the file (ADR-0307 item 1).
