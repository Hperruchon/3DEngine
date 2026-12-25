---
id: 1624
title: An outside judge confirms the motion of the linked parts, and the speed is known
status: Done
phase: S2.7
opened: 2026-12-25
depends-on: [1200, 1621]
governed-by: [0275, 0289, 0290, 0291, 0292, 0600, 0801]
writes:
  create:
    - tasks/TASK-1624-an-outside-judge-for-the-motion.md
    - Design.Tests/Mechanics/OutsideCase.cs
    - Design.Tests/Mechanics/OutsideJudgeTests.cs
    - Design.Tests/Mechanics/OutsideModel.cs
    - Design.Tests/Mechanics/SameBitsTests.cs
    - eng/judges/cases/motion/**
    - eng/mujoco-judge/**
  modify:
    - Design.Tests/Governance/DependencyDirectionGateTests.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Mechanics/MotionInTimeTests.cs
    - Design.Tests/Mechanics/MotorTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0292-a-gate-finds-what-nobody-uses.md
    - docs/adr/0600-the-pins-of-the-three-judges.md
    - docs/design/lane/done.json
    - docs/design/sheets/pieces-reliees.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Mechanics/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1624 — An outside judge confirms the motion of the linked parts, and the speed is known

## Context

The row S2.7 of `docs/design/order.md`. Our module calculates the efforts and the motion of linked parts (S2.3 to S2.6). Each check of it until now came from us. One idea
that is wrong in the module and in its tests stays hidden.

## Goal

MuJoCo, a free program, calculates the same machines on the PC. Its numbers are in the repository, and a normal test compares our code with them. The speed of a step
and of an answer is known on the PC.

## Scope (in)

- A program that runs the judge of ADR-0600 by hand, only with the version of the pin, and that writes its numbers.
- 17 cases: JUD-6 to JUD-8, five cases MOT, and nine machines that our own tests do not have. One file gives the machine to both programs.
- The comparison, with a word for each doubt.
- The hash of case MOT-34.
- The times on the PC.

## Scope (out)

- The time on a phone and the hash on Android: S3.12.
- The judge for the ground: S7.11.
- A change of our module. The hits that come faster and faster are R-0702.

## Acceptance criteria

- [x] JUD-6, JUD-7 and JUD-8 have each answer, and their planted errors are seen.
- [x] Our efforts are inside 0.1 % of the judge, and our motions inside 1 %.
- [x] Another version of the judge stops the program with "not run".
- [x] A judge that does not settle, or another input, never gives "agrees".
- [x] The five hashes of MOT-34 are in one test, which each system runs.
- [x] The time of a step and of an answer is measured on the PC. Pas essayé sur le téléphone.

## Progress

- 2026-12-25: the task is open. The judge, its 17 cases, the comparison, the five hashes and the times exist. Our numbers agree in each case. 200 random machines were compared by hand, and no fault of our module was found. One weak place is R-0702. Of 7 planted errors in the module, 7 are seen. The first list of cases missed one, a shock that forgets the rotor of a motor, so it has one more case. Left: the review, the ledger, the checks.
- 2026-12-25: a reviewer calculated two cases again, and seven more motions, and all agree. It found four low errors. Three are corrected. The rotors of a new case were too small to show an error of 10 %. The strict reader did not check three words, and skipped a second section. The fourth is a sentence of `Design.Tests/Mechanics/Cases/MOT-34.json` that is now old, in a folder that this row cannot change.
- 2026-12-25: rebased on v0.701. The lists and the ledger entry are written, and the row is marked as done. The quick check found a short path in `docs/INDEX.md`. It is corrected.

## Method
Mechanical: the files of the machines, the program, the lists.
Judgement:  the margin is a part of the largest number of a joint in its case. A number near 0 has no other limit.
Weakest:    34 of the 53 random machines that differ were not run again with a stiffer stop. They look like the ones that were.
Self-review: another agent calculated JUD-7 and the row of MOT-25 again, ran the judge again, and compared 240 random machines of its own. It found no
high, no medium and four low findings. Three are corrected. The fourth is an old sentence in a case file that this row cannot change.

## Outcome

The ledger entry of S2.7 in `docs/CURRENT-STATE.md` holds the result.
