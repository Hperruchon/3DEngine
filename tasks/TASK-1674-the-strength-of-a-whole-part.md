---
id: 1674
title: The strength of a whole part is a question of the app
status: Done
phase: S8.10
opened: 2026-12-26
depends-on: [1673]
governed-by: [0406, 0605, 0814, 0824, 0831, 0832, 0837]
writes:
  create:
    - tasks/TASK-1674-the-strength-of-a-whole-part.md
    - docs/adr/0837-the-question-about-a-whole-part.md
    - Design.Core/Analysis/CalculationRefused.cs
    - Design.Core/Commands/StrengthFaces.cs
    - Design.Core/Mechanics/MotionOnPart.cs
    - Design.Core/Mechanics/WholePart.cs
    - Design.Core/Queries/CheckStrengthQuery.cs
    - Design.Core/Queries/CheckStrengthQueryHandler.cs
    - Design.Tests/Mechanics/CheckStrengthTests.cs
  modify:
    - Client.App/Texts/**
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Contracts/Strength/StrengthCheckRecord.cs
    - Design.Core/**
    - Design.Kernel/Brep.cs
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - Design.Tests/Mechanics/Solids/SolidStudyTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/**
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Mechanics/Cases/**
---

## Goal
A person or an agent asks how far a whole part bends and if it breaks, and both get the same file.

## Scope (in)
- The kind `whole` of a saved question, and the query `CheckStrength` with its long run and its kept result.
- The weight of the part, the forces of a person, and the forces of a motion.

## Scope (out)
- The highest stress (S8.6), the window (S8.11), the word "good" (S8.14).

## Acceptance criteria
- [x] The hand and an agent get the same file, and a changed input makes it out of date.
- [x] A stop, or a phone with too little memory, leaves the kept file as it was.
- [x] The bend is within 1 % of the formula of a bar, with its weight and with the forces of a motion.
- [x] Each missing input has its line, and no line says "good".

## Progress
- 2026-12-26: the question, the query, its tests and the documents.
- 2026-12-26: the review found four faults. The bend uses the worst of all instants, a stop ends the reading of the part, and two new lines tell a joint with no motor and a force on a held face.
- 2026-12-26: the second look found no false "good". Instants with the same loads are compared one time, and the comparison shows its progress.

## Outcome
Status: Done · the commit that closes this task · v0.820

## Method
Mechanical: `CheckStrengthTests`.
Judgement: the coarse grid only picks the worst instant. The bend and its error come from three grids at that instant.
Self-review: another agent found one grave, three medium and three low faults. All are corrected, and its second look found no false "good".
Weakest: the coarse grid can pick an instant that is near the worst one. No phone ran it.
