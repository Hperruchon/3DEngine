---
id: 1224
title: CheckMaking says if each part goes on the plate of its printer, and if its thinnest wall is thick enough
status: Done
phase: B7.4
opened: 2026-12-25
depends-on: [1221]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0213, 0239, 0240, 0242, 0247, 0250, 0252, 0253, 0254, 0259, 0275, 0276, 0287, 0288, 0289, 0290, 0291, 0299, 0302, 0305, 0307, 0401, 0403, 0604, 0610, 0613, 0614, 0615, 0807]
writes:
  create:
    - Design.Core/Queries/PartChecks.cs
    - Design.Making/PlatePosition.cs
    - Design.Making/PrinterPlate.cs
    - Design.Tests/Making/PlateAndWallTests.cs
    - Design.Tests/Making/PrinterPlateTests.cs
    - docs/adr/0615-the-plate-and-the-wall-of-each-part.md
    - tasks/TASK-1224-the-plate-and-the-wall-of-each-part.md
  modify:
    - Design.Core/Data/DataKeys.cs
    - Design.Core/Queries/CheckMakingQuery.cs
    - Design.Core/Queries/CheckMakingQueryHandler.cs
    - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
    - Design.Core/Queries/MadePart.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Objects/ObjectFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0213-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/adr/0250-the-print-measures-of-the-geometry.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Making/Cases/**
    - Design.Tests/Data/Cases/**
    - testdata/**
---

# TASK-1224 — CheckMaking says if each part goes on the plate of its printer, and if its thinnest wall is thick enough

## Context

The row B7.4 of `docs/design/order.md`. `CheckMaking` gives a word for the gaps only (B7.2).

## Goal

A person or an agent sees before the print if a part is too large for the printer, or too thin.

## Scope (in)

- The position of a part on the plate, the word of the plate with its closed corner, and the word of the wall.
- The line "both parts on a plate of 256 x 256" of box 1.
- The decision ADR-0615.

## Scope (out)

- The surfaces in the air: B7.10. The page in the window: B7.7. The other ways to make a part: B15.3.

## Acceptance criteria

- [x] M7-10, M7-11, M7-12, M7-21 and M7-24 give their answers.
- [x] The rail of 440 is refused, and its two halves are accepted.
- [x] No word "good" exists when a value is absent, guessed or not confirmed.
- [x] The rule of a part at an angle agrees with a search of 4501 angles for 20000 rectangles.
- [x] Five planted faults in the calculation each make a test fail.

## Progress

- 2026-12-25: the code, the tests, the decision and the documents exist. The review is next.
- 2026-12-25: the review found four errors, and each one is corrected with a test. A slanted top of a round bar gave a false `good` (high). A tip beside a round
  cut gave a false `refused` (medium). ADR-0615 item 7 now agrees with ADR-0307 (medium). A line that is `depends` names the absent corner (low).
- 2026-12-25: the second look found that a torus stopped the query (high, from the correction), and that a corner near a round cut still gave a false `refused`
  (medium). Both are corrected with a test.

## Outcome

Status: Done · the commit that closes this task · v0.726

## Method
Mechanical: the documents and the lists.
Judgement:  the word is about the size only. An outline that is no rectangle is refused by a proof only, and never because a search found nothing.
Weakest:    the plate of a printer is a number that a person types. The library gives it for each printer, and the app cannot know which one is on the table.
Self-review: the diff was read again. The tests found that a line did not name the absent corner, and it now does.
