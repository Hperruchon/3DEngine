---
id: 0814
title: A project keeps the question of a catch, and the check reads the catch on the two solids
status: Amended
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: ['0816']
affects:
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Contracts/Strength/StrengthCheckRecord.cs
  - Design.Core/Commands/AddStrengthCheckCommand.cs
  - Design.Core/Commands/RemoveStrengthCheckCommand.cs
  - Design.Core/Commands/SetStrengthCheckCommand.cs
  - Design.Core/Commands/StrengthCheckResults.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/HistoryKinds/StrengthCheckKind.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Mechanics/SurfaceFriction.cs
  - Design.Core/Queries/CatchAnswer.cs
  - Design.Core/Queries/CatchReading.cs
  - Design.Core/Queries/CatchShape.cs
  - Design.Core/Queries/CheckCatchQuery.cs
  - Design.Core/Queries/CheckCatchQueryHandler.cs
  - Design.Core/Queries/GetStrengthChecksQuery.cs
  - Design.Core/Queries/GetStrengthChecksQueryHandler.cs
  - Design.Core/Queries/LidCatch.cs
  - Design.Tests/Http/EventPayloadSchemaTests.cs
  - Design.Tests/Lids/CatchInputsTests.cs
  - Design.Tests/Lids/CheckCatchTests.cs
  - Design.Tests/Lids/StrengthCheckCommandTests.cs
enforced-by: Design.Tests/Lids/CheckCatchTests.cs
notes: Row B5.6, TASK-1639. It adds one record to Design.Contracts, so another agent reviews it (ADR-0289).
---

# ADR-0814 — A project keeps the question of a catch, and the check reads the catch on the two solids

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A lid can have two arms with hooks (ADR-0618), and the law of these arms exists (row S1.3). No query says if the arms hold the lid. A person can change a lid after
its lid step: a hole can cut an arm. So the numbers of the step do not prove the catch.

## Decision

1. **Record.** A `StrengthCheckRecord` is a saved question: a name, a kind, the lid, the box, and the mass of the things that the lid carries. It keeps no answer.
   The only kind now is `catch`. The two bodies are named by the identifier of their first step, so a later cut keeps the question. The other fields of the plan (a step, held faces,
   forces, ends) come with their first reader, as added fields that can be absent.
2. **Commands.** `AddStrengthCheck`, `SetStrengthCheck` and `RemoveStrengthCheck`. A set gives each value again. An unknown kind, a missing body, the same body twice and a load outside 0 to
   1,000,000 g are refused. If a body leaves the project, the question stays, and its answer is "not-verified".
3. **List.** `GetStrengthChecks` gives the questions and the two live bodies of each one.
4. **Answer.** `CheckCatch` reads one question. It has five lines: `falls`, `opens`, `breaks`, `contents` and `gap`. Each line has a word, the value that decides, and its numbers with a
   low and a high side. The word of the answer is the worst one. The result can be kept (ADR-0605).
5. **The two real solids.** The check finds the arms, the slits, the hooks, the notches and the bumps on the solids. It measures them with cuts on the axes of the lid. A form
   that is not the one of the law gives "not-verified" with its reason: an arm in pieces, two sides that differ, a hook that does not close or is thinner than 1.2 mm, a lid that the box does not hold. The law
   of the held end needs a full plate behind the two arms: over the whole width of the lid, to a depth of three arm widths and of a quarter of this width. A slot there gives "not-verified".
   The notch of the finger can be there. It takes at most a third of the thickness, from one face, and it is not nearer than one arm width behind the arm. With the whole zone as thin as
   this, our plane calculation gives at most 0.99 of the softness of the law. It does not let the plate bend out of its plane, because the two grooves hold the lid. A bump that
   the play can hide gives "depends". A lid with no catch, or with bumps and nothing that bends, is "refused". The way out comes from the lid step. For another lid it is the farther limit
   of the slider.
6. **Sizes.** Each size has the largest errors of its process. With no process the check takes IT14, and `unverified` says it. The word of `falls` and of `contents` is never better than the
   word of the gap. A person who names no filling gets "depends" at best. Layers that are not in the plane of the bend give "not-verified".
   The stretch of the arm keeps the factor 1.3 of the law. The factor 1.4 of a bar with one round corner is for a given force. Here the overlap is given, and the held end that gives way
   makes the largest factor 1.29.
7. **Friction.** The friction comes from the data sheet of the pair in the project. With none, it comes from the library, and `unverified` names it.
8. **Out of date.** The key of a kept result holds each value that the check reads: also the role of the two bodies, their declared contact, and the bodies that hold each
   face of a function. A name changes nothing. Each function of a gap in the project is in the key, so a change of
   another gap also makes the result out of date. This is the safe side.

## Consequences

- One hole through an arm takes the word "good" away.
- The word is "depends" for most boxes with a real printer: the errors of its sizes are larger than the margin of the play.
- A repeated shake, the age of the plastic and the heat are not in the word. `notCounted` names them.
- An old project has no such record and opens with the same bytes.

## Alternatives

- **Read the numbers of the lid step.** Rejected: a later cut changes the solid and not these numbers, so the word would be a false "good".
- **Keep the answer in the project.** Rejected: ADR-0605 keeps results outside the design, with a key that says when they are old.
- **Refuse a question when a body leaves.** Rejected: the person loses the question and does not see why.

## History

- 2026-12-26 · TASK-1639 · Written during the run (ADR-0289). Another agent accepts it after two looks, with the notch of the finger in item 5.
