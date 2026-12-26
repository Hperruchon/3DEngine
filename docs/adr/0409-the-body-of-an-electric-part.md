---
id: 0409
title: The sheet of an electric part has its shape, and the app gives the commands of its body
status: Amended
topic: Contracts, geometry, export
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0812']
amended-by: ['0828']
enforced-by: Design.Tests/Components/ComponentBodyTests.cs
notes: Row S5.11, TASK-0825. ComponentSheetTests holds item 1, and LibraryPartsTests item 5. The text of a data sheet is in the saved files, so another agent reviews it (ADR-0614).
---

# ADR-0409 — The sheet of an electric part has its shape, and the app gives the commands of its body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

An electric part can name a body (ADR-0812 item 4), but nothing makes this body. The print export takes each body with the role `print` (ADR-0197), and a new body
has this role. A battery that a person drew would thus be a file to print.

## Decision

1. **Shape.** The sheet of a component can have the list `shape`, with 40 forms at most. A `box` has its centre and three sizes. A `cylinder` has its centre, an axis (`x`, `y` or
   `z`), a diameter and a height. A `hole` has an axis, a diameter and the two coordinates across this axis: it goes through all the part. Each number is in mm, in the frame
   of the part. Each form has a state and a source. A form with a missing number is refused, and a size that is not known has no form.
2. **Query.** `GetComponentBodySteps` gives the commands that make the body, in the form of the envelopes of a proposal. It applies nothing. The commands exist already: box,
   cylinder, turn, move, union, cut, name, role and `SetComponentBody`. The host applies them as one group, which is one step of undo.
3. **No guess.** A sheet with no shape gives the refusal `E-COMPONENT-INVALID`. The person can draw a body.
4. **Role and real shape.** The last commands give the body the role `context`, so no print export holds it. Row B11.4 brings the role `bought`. With `bodyId`, the query gives the
   commands that put a living body in the place, with the same role. The pins and the wires stay. The old body stays too with its own role, and the answer names it.
5. **Library.** A sheet of the library has a shape only when the maker prints the sizes and two agents read the same numbers. The shape is the outside block, and
   its source says what is not in it.

## Consequences

- An old project opens with the same design. A sheet with no shape keeps its hash.
- A version of the app before this decision refuses a project whose sheet has a shape.
- `SetComponentBody` and `AddComponent` alone do not change the role. An old log thus gives the same project. A body that gets its place in this way can still
  be printed, and so can the old body after a change. The guide of the agent says it.
- The mass of a machine counts the bodies with the role `print` only (`MachineReader`). The mass of an electric part with the role `context` is thus not in it, and the answer names this
  body. Row B11.4 decides it for the role `bought`.
- The app does not check that the forms touch, or that a hole meets the part. A hole that misses the part changes nothing.
- A proposal holds 16 commands. A shape with more commands goes through the fork (ADR-0220).
- A clearance with such a block is a clearance with the block. An ear, a cable or a plug that the maker does not size is not in it.

## Alternatives

- **One new command that makes the body.** Rejected: a new kind of step in the log, for a result that the present commands give.
- **The print export leaves out each body of an electric part.** Rejected: a union keeps the origin of its first body, so a part to print could leave the export with no word.
- **The query removes the old body.** Rejected: this body can be a drawing of the person.

## History

- 2026-12-26 · TASK-0825 · Written during the run (ADR-0289).
