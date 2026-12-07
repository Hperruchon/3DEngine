---
id: 0534
title: The charter gets the twenty-first objective, the work of a person with an agent, and the gate checks each citation
status: Done
phase: P0.219
opened: 2026-12-07
depends-on: [0523]
governed-by: [0055, 0118, 0126, 0207]
writes:
  create:
    - tasks/TASK-0534-the-objective-of-the-work-with-an-agent.md
  modify:
    - tasks/TASK-0534-the-objective-of-the-work-with-an-agent.md
    - docs/CHARTER.md
    - docs/glossary.md
    - docs/INDEX.md
    - Engine.Tests/Governance/ObjectiveReferenceGateTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0534 — The charter gets the twenty-first objective, the work of a person with an agent, and the gate checks each citation

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.219 of `docs/roadmap.md`. ADR-0213 item 16 holds the decision of the owner; the gate of the task files asks
for the ADRs whose affects include the charter, so the field governed-by does not name it. The review of the roadmap of 2026-12-06 found that the work of a person with an agent has
no objective (G12 item 9). The owner took A, and on 2026-12-06 chose the words of the twenty-first objective (ADR-0213
item 16). Until this task the section "Order" of the roadmap said "No objective yet" for P17b, P23 and R39.

`ObjectiveReferenceGateTests` checks a citation "objective 11", but not a citation in the plural, as "Objectives 9 and
11". Most citations of the section "Order" are in the plural, so the gate did not check them.

## Goal

The charter holds the twenty-first objective with the words of the owner, and the gate checks each citation of an objective
and each line of the list "Next".

## Scope (in)

1. `docs/CHARTER.md`: the heading "The twenty-one objectives", the section "The work with an agent" after objective 20, and
   objective 21 with the words of ADR-0213 item 16.
2. `docs/glossary.md` and `docs/INDEX.md`: "twenty-one".
3. `ObjectiveReferenceGateTests`: the count 21; a citation in the plural ("Objectives 9 and 11", "objectives 5, 12",
   "Objectives 17 to 20") gives each of its numbers to the check; each line of the list "Next" of the section "Order" cites
   an objective or says "Track 0".
4. `docs/roadmap.md`: each "No objective yet" becomes "Objective 21".

## Scope (out)

- A change to another objective or to an anti-objective. The words "in a host that draws" keep anti-objective 7 true.
- The rows of the sections "Parked" and "Dropped": they have no place in the order, so they need no objective now.
- A new ADR: ADR-0213 item 16 holds the decision of the owner.

## Acceptance criteria

- [x] The charter numbers each objective from 1 to 21, and objective 21 has the words of the owner.
- [x] An injection of a citation in the plural with a number that the charter does not define makes the gate fail.
- [x] An injection of "No objective yet" in the list "Next" makes the gate fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided the words (ADR-0213 item 16, answer A). The session chose the words of the heading of the section, the
form of a citation in the plural that the gate reads, and "Track 0" as the mark of a row with no objective. The owner can
change these choices.

## Outcome

Status: Done · commit (the merge of the branch p0219-agent-objective-b) · v0.518

## Method

Mechanical: the heading, the count and the words of objective 21 in the charter, the glossary and the index; "Objective 21"
            for P23 and R39; the number TASK-0534 after P17b took TASK-0533 and v0.517.
Judgement:  the pattern of a citation in the plural; "Track 0" as the mark of a row of track 0; the done rows R47, R48 and
            P0.219 leave the list "Now".
Weakest:    the gate checks each number of a citation, not that a row cites the correct objective; that stays a judgement.
Self-review: the session read its own diff before the close: the words of objective 21 against ADR-0213 item 16, the
            pattern on each plural citation of the repository, and the lines of continuation of the list "Next". The run
            of the tests found two faults in this task file, which the session corrected (Progress).

## Progress

- 2026-12-07: opened. The charter holds objective 21, and the gate reads a citation in the plural and the list "Next".
  The new pattern found a citation of a number that the charter does not define in an acceptance criterion of this
  task, so the criterion now gives no number. Three injections, each restored from its saved text, made the named test fail:
  the number 23 after the objective 8 of P29, in the plural, "No objective yet" for P17b, and the charter with no number
  21. The old pattern finds no citation in that plural text.
- 2026-12-07: P17b merged to `main` at v0.517 with the number TASK-0533 while this task ran as TASK-0533 on
  `p0219-agent-objective`. This task is now TASK-0534 on `p0219-agent-objective-b`, from `c1e02a9f`. P17b left the list
  "Next", so the second injection now puts "No objective yet" for P23 and R39; the three injections made the named test fail
  again, and each file was restored from its saved text. The old branch stays unmerged.
- 2026-12-07: run 47768226873 of `3f87ed51` passed each of its 7 jobs in attempt 1. Closed at v0.518.
