---
id: 1648
title: The word of a machine at rest on the floor
status: Done
phase: S7.12
opened: 2026-12-26
depends-on: [1640, 1646]
governed-by: [0275, 0289, 0291, 0292, 0614, 0801, 0805, 0809, 0810, 0815, 0818]
writes:
  create:
    - Design.Core/Mechanics/StanceCheck.cs
    - Design.Core/Mechanics/StanceReader.cs
    - Design.Core/Queries/CheckStanceQuery.cs
    - Design.Core/Queries/CheckStanceQueryHandler.cs
    - Design.Mechanics/Ground/StandPlaces.cs
    - Design.Tests/Mechanics/CheckStanceTests.cs
    - docs/adr/0818-the-word-of-a-machine-at-rest.md
    - tasks/TASK-1648-check-stance.md
  modify:
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Mechanics/Ground/FrictionRuns.cs
    - Design.Mechanics/Ground/LoadDivision.cs
    - Design.Mechanics/Ground/MachineStand.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0809-the-machine-of-a-motion.md
    - docs/adr/0815-the-word-of-a-motion.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/lane/packages-s.js
    - docs/design/order.md
    - docs/design/registry.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
The blocks of the ground exist (S7.5 to S7.10), and no program used them. A person asks "does it stand?" before each other question.

## Goal
One query gives the answer for a machine at rest: the word, the limit and the reason in the first sentence.

## Scope (in)
- `CheckStance` on real bodies, joints, motors, masses, feet and floor of a project (ADR-0818).
- The range of the risk with 60 runs, when a small change of the start can change the word.

## Scope (out)
- The ground in `CheckMotion`: row S7.18, new. It has K48, E296 (`PushAnswer`), the shocks, two parts that touch, the slices, the parallel runs and the cancel.
- The window: S7.13.

## Acceptance criteria
- [x] "Good" needs a proof for each mass in its range and each small change of the start.
- [x] A floor that nobody knows gives "it depends" with the friction that the machine needs (K46).
- [x] A thing that is not known gives "not verified", also when the numbers say that the machine falls.
- [x] The first line is a sentence for a person, and each run with no number is named.
- [x] Another agent reviewed the range.

## Progress
- 2026-12-26: the code exists. A judge pushes 24 random machines with its own calculation and finds the same words: 6 stand, 16 fall and 2 depend.
- 2026-12-26: five planted faults on the words, each caught: an unknown that a fall hides, no change of the start, a supposed friction that counts as measured, a
  near body that is forgotten, and one mass only for the effort of a joint. The third one passed first, so a test was added.
- 2026-12-26: the ground in `CheckMotion` is too large for the same row. It is the row S7.18, and S7.15 and S8.8 now need S7.18.
- 2026-12-26: the reviewer calculated the box and the arm again: the same numbers. It found one false "it stands" (a joined body with the role "excluded", 90 kg) and three
  false "it falls" or "it does not hold" (a support beside a weak motor, a joint with no motor, a ball with a low mass centre). They are corrected, and each input is a test.
- 2026-12-26: the second look accepts the decision. Its two last findings are corrected: a wheel rolls only across its axis, so a machine that tips to the side of its
  wheels falls, and the line of a weak motor says that another line can change it.

## Outcome
Status: Done · the commit that closes this task · v0.770

## Method
Mechanical: the documents, the line of the catalog and the list of the code that waits.
Judgement:  the start changes by 0.1 mm and 0.1 degree. A body within 1 mm that no joint holds stops the word.
Weakest:    the push is at the mass centre only. The query says so in `notCounted`.
Self-review: the diff was read before the review. No agent read the last correction (the wheels and one sentence); its two inputs are tests.
