---
id: 1610
title: The expected answers of the bars, the catch and the own motion
status: Done
phase: S1.0
opened: 2026-12-25
depends-on: [0644]
governed-by: [0289, 0291]
writes:
  create:
    - tasks/TASK-1610-answers-of-the-bars-and-the-motion.md
    - Design.Tests/Mechanics/Cases/**
  modify:
    - tasks/TASK-1610-answers-of-the-bars-and-the-motion.md
    - Design.Tests/Mechanics/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/register.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/design/lane/done.json
    - docs/design/objects.md
    - docs/design/registry.md
    - docs/design/sheets/resistance.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1610 — The expected answers of the bars, the catch and the own motion

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S1.0 of `docs/design/order.md`. Another agent writes the code of our own calculation later, in the rows S1.2 to S4.4, B5.4 and
B5.10. He must meet these answers, and he cannot change them.

## Goal

Each number and each word that these rows must meet is in `Design.Tests/Mechanics/Cases/`, with its formula or its rule. The owner decided
on 2026-12-25 that a case that a known formula or MuJoCo can check needs one calculation only.

## Scope (in)

- Cases 1 to 50 and 15b of `docs/design/sheets/pieces-reliees.md` (`MOT-`).
- Cases 1 to 22 of `docs/design/sheets/resistance.md` (`STR-`), and the tables of the side arms in `docs/design/objects.md`, section 3
  (`STR-ARM-SIZES`, `STR-ARM-ERRORS`, `STR-ARM-LIMITS`).
- Cases A1, A9 and A13 of `docs/design/sheets/autres-fabrications-et-air.md` (`AIR-`).
- Cases DAT-101 to DAT-105 and DAT-111 of `docs/design/sheets/faits-a-confirmer.md`.
- The rule A5 and cases 15 and 20 of `docs/design/sheets/resistance.md`, and section 3.8 of `docs/design/objects.md`: the factor of the stretch
  for a round of radius h, and the low side of the clip.
- For each case: the inputs, the answer, its tolerance, how a person calculates it again, and at least one planted error.

## Scope (out)

- The code and the tests that read these files. The rows above write them.
- Cases 23 to 41 of `resistance` (row S8.0), the part of level 5 of case 22 (row S8.12), and the good files of the boxes (row B5.0).

## Acceptance criteria

- [x] Each case of the row has its file, and each file names the rows that use it.
- [x] No code of the app was read.
- [x] A second agent calculated the side arms of box 1 with its own program.
- [x] Each planted error is outside the tolerance, or gives another word, in its own file.
- [x] Each place where the sheet is not clear is written in its case, with the reading that was taken.

## Progress

- 2026-12-25: opened.
- 2026-12-25: a second agent calculated the motion, and another one the bars and the side arms, each with its own programs.
- 2026-12-25: the first calculation, the comparison by a script, and the 85 files.
- 2026-12-25: a review by another agent. Seven findings are corrected, and one is a note for row S3.5. The reviewer accepted the corrections.
- 2026-12-25: on `main` at v0.646, with the new names. The ledger entry v0.647.
- 2026-12-25: the four parts of the gates pass on this PC. No build of the app and no quick check: only JSON and texts change.

## Outcome

`Design.Tests/Mechanics/Cases/` has 85 files: 51 `MOT-`, 25 `STR-`, 3 `AIR-` and 6 `DAT-`. They hold 351 numbers, 76 words, 19 properties and
182 planted errors. No code reads them yet. The row S1.0 names this folder, also for the `DAT-` cases, as S5.0 did for its own `DAT-` cases.
`docs/design/registry.md`, section 14.4, names the folder `Data` for this prefix.

How each group was checked:

| Group | Way |
|---|---|
| `MOT-01` to `MOT-19`, `MOT-22` to `MOT-29`, `MOT-31` to `MOT-33`, `MOT-35` to `MOT-37`, `MOT-39`, `MOT-40`, `MOT-46`, `MOT-48` to `MOT-50` | Two agents, each with its own programs. The numbers agree. The lag of the knee in `MOT-25` has one agent and two programs. |
| `MOT-21` | Two agents. They agree, and both differ from the sheet. |
| `MOT-30` | The angles: two agents. The step counts: one agent. |
| `MOT-20`, `MOT-41`, `MOT-42` | One agent. `MOT-20` and `MOT-41`: two methods that agree. `MOT-42`: one program, and a formula for the three lags. |
| `MOT-43`, `MOT-45`, `MOT-47` | One agent, one formula. |
| `MOT-34`, `MOT-38`, `MOT-44`, `DAT-104`, `DAT-111` | A rule or a value of a data sheet. |
| `STR-01` to `STR-19`, `STR-21`, `STR-22`, `STR-ARM-*`, `DAT-105` | Two agents. The two clips of `STR-15` follow rule A5, and the review found the same numbers. |
| `STR-20` | The answers are the values of the law. The notes give the calculated values that the law must cover: two agents for the extra length and the radius h, one agent for the radius 0.5 h. CalculiX judges them in row S8.13. |
| `AIR-*`, `DAT-101` to `DAT-103` | Two agents. The known shapes of `AIR-13` have one agent. |

Seven answers differ from the sheet. Each has `"differs": true`:

- `MOT-21`, two answers: -0.32761 and 0.06803 rad. The sheet gives -0.31242 and 0.08960. Its numbers come only with the servo as a box of
  45.2 x 24.7 mm. Its text says "a point", and the answer follows the text.
- `MOT-25`: the peak at the hip is 0.50507 and not 0.5053 N.m, for the same reason.
- `STR-20`: the factor of the stretch for a round of radius h is 1.3 and not 1.1. The calculated values are 1.126 to 1.146 from L/h 10 to 40.
  So 1.1 can give a false "good". Rule A5 and case 20 of `resistance` get the corrected text in the same commit.
- `STR-15`, three answers for the clip 10 x 2.4 x 10: the lowest stretch is 3.71 % (undercut 2.0) and 2.65 % (undercut 1.5), and the lowest
  opening is 25.09 N. The sheet gives at least 3.9 %, 2.8 to 3.1 % and 26.7 N. Rule A5 has a force x 0.9, and these numbers did not have it.
  No word changes.

Notes for other rows:

- B5.10: `docs/design/registry.md`, section 12.2, had a copy of the old stretch, 3.9 %. The session of lane B, which owns the line, corrected it to 3.7 %.
- S3.5: the planted error "old result shown as new" of the common rules is in no file. It needs the store of the results. Row S3.5 must plant it.
- S2.7: `MOT-34` does not say what goes into the hash. Row S2.7 must write it.
- S8.13: the extra length of a held end is 0.409 to 0.431 h in two calculations, and 0.354 to 0.376 h in the sheet. The cause is not known. The
  law 0.5 h stays above both. The notes of `STR-20` give each value.
- S8.13: the softness of the real root of the side arm is 1.301 where the bump touches the hook, and 1.436 at the free end. The sheet expects
  1.46 to 1.53. The law 1.619 stays above, also with the pull of the opening (1.514). Case 41 must name the place of the force.
- Not complete in the sheet, so the case uses a value of this task: `MOT-30` (pendulum, start, time, limit), `MOT-43` (place of the held bar,
  mass of the base), `MOT-45` (time, rotor, effort with no end), `MOT-46` (motor), `MOT-47` (time), `AIR-13` (three known shapes).
- `MOT-38` has no curve and `MOT-44` has no machine. The programmer makes them in the test.
- Some planted errors of the sheet do not show in their case: the ratio of the steps in cases with a constant acceleration, the exchange of the
  two efficiencies in `MOT-10`, a stop that pulls in `MOT-22`, and gravity 9.8 in the share of `MOT-23`. The files say it.
- `MOT-42`: the three lags exist only when a third of the time falls inside a step.
- `STR-04`: the friction of the weight changes the opening by 0.56 %. The tolerance is 0.4 % there, not 0.5 %.

The choices for the owner are in `docs/fr/choix-faits-sans-toi.md`.

## Review

One review by another agent, with its own calculations. It found no wrong number behind a word "good". Seven findings are corrected, and
the last one waits for row S3.5:

- High: `STR-20` gave calculated values as answers, but row S1.2 has the laws of a bar only. The answers are now 0.5 h, 1.3 and 1.3.
- High: the factor 1.1 of rule A5 is not safe. The reviewer found 1.128, 1.142 and 1.146 with its own elements. The factor is 1.3 for each radius.
- Medium: `STR-14` had no radius at the root. It now has at least 0.5 h, and a sharp corner gives "depends".
- Medium: `STR-ARM-LIMITS` gave calculated softnesses as answers. The answer is now the law, 1.6189. The softnesses are notes for row S8.13.
- Low: `MOT-25` and `MOT-26` did not say that both sides of each corner of the motion are calculated.
- Low: `MOT-21` had the box of the servo as a planted error. It now has the friction forgotten.
- Low: `STR-15` had no full formula, and its stretch was 4.00 %. That value counted the shear two times and left out the force x 0.9 of rule A5.
  The answers are now 3.713 %, 2.652 % and 25.09 N. No word changes.
- Low: the planted error "old result shown as new" had no row. It is now a note for S3.5.

The same reviewer checked the corrections on 2026-12-25. It accepted `STR-20`, `STR-14`, `STR-ARM-LIMITS` and the changes of the sheet. It asked
for the force x 0.9 in `STR-15`, and gave the three numbers. This task calculated them again and found the same.

## Method

Mechanical: the formulas, the form of the files, and the script that tests each planted error.
Judgement:  the readings in "readings" of each file, and the tolerance where the sheet gives none.
Weakest:    the extra length in the notes of `STR-20` differs from the sheet for a cause that is not known, and no program from outside judged it.
Self-review: a script compared the numbers with the results of the other agents and with each digit of the sheet. Another script read the files
again. It found one planted error that could not fail (`MOT-45`), now corrected. Two injected faults made it fail. It passed again on
the 85 files after the corrections of the review.
