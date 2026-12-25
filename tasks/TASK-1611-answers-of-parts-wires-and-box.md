---
id: 1611
title: The expected answers of parts, wires and box
status: Done
phase: S5.0
opened: 2026-12-25
depends-on: [0644]
governed-by: [0275, 0289, 0291]
writes:
  create:
    - tasks/TASK-1611-answers-of-parts-wires-and-box.md
    - Engine.Tests/Electric/Cases/**
  modify:
    - tasks/TASK-1611-answers-of-parts-wires-and-box.md
    - Engine.Tests/Electric/Cases/**
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/register.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/design/lane/done.json
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-1611 — The expected answers of parts, wires and box

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S5.0 of `docs/design/order.md`, and package 3 (EL-02) of `docs/design/sheets/electronique.md`. Another agent writes the code of the
electric calculation later, in rows S5.2 to S5.16. He must meet these answers, and he cannot change them.

## Goal

Each case has its answer, with the formula that gives it, before the code exists. The owner decided on 2026-12-25 that a case that a
known formula can check needs one calculation only.

## Scope (in)

- Cases 1 to 35 and 45 to 49 of `docs/design/sheets/electronique.md`.
- Cases DAT-114, DAT-115 and DAT-119 of `docs/design/sheets/faits-a-confirmer.md`.
- For each answer: the inputs, the number or the word, the tolerance, and how a person calculates it again by hand.
- For each planted error: the wrong answer that it gives.

## Scope (out)

- Cases 36 to 44 and 50. Row S6.0 writes them.
- The code and its tests. Rows S5.2 to S5.16 write them.

## Acceptance criteria

- [x] Each case of the row has its file.
- [x] Each number has its formula beside it, and each file says in "checked" if there are two sets of numbers or one.
- [x] Each place where the sheet is not clear is written in its case, with the reading that was taken.

## Progress

- 2026-12-25: opened on the branch `s5-0-answers`.
- 2026-12-25: the first calculation of the 43 cases.
- 2026-12-25: each file says how its answers were checked. The 24 networks of ELE-16 were solved again with a second program.
- 2026-12-25: the four findings of the review are corrected.
- 2026-12-25: main at v0.641 is merged.
- 2026-12-25: the ledger entry v0.642, the roadmap, the index and the pages of the owner.
- 2026-12-25: done. The four parts of the gates pass.

## Outcome

See the ledger entry v0.642. The details:

- `Engine.Tests/Electric/Cases/` has 43 files: `ELE-01` to `ELE-35`, `ELE-45` to `ELE-49`, `DAT-114`, `DAT-115` and `DAT-119`. They hold
  176 numbers, 72 words, 16 lists and properties, 24 networks with their lowest and highest voltage, and 56 planted errors. No code reads them yet.
- The proof "Two sets of numbers agree" is there for 152 numbers: the number of the sheet, and the calculation of this task, which did not use
  the programs of the sheet. 24 numbers have one set, because the sheet does not give them. They are one line of arithmetic each.
- ELE-16 has one set, from one agent. The sign rule and a search of all choices agree, and a second program solved the same networks again
  (9,216 choices, largest difference 5e-12 V). A second agent started and stopped at a limit of use, with no result.
- In four places the last digit of the sheet is different: ELE-23 (42.38 C, sheet 42.3), ELE-24 (207.8 C, sheet 207.5, and 79.26 C, sheet 78.8)
  and ELE-31 (1.329 W, sheet 1.32). The word does not change.

Findings for the rows that write the code:

- The sign rule of 4.5 needs a limit for a current of zero. Without it, up to 5 % of the networks of one kind do not settle (ELE-16).
- The sheet has no case for section 1.2, the absent fuse: 8.4 V / 0.14 ohm = 60 A.
- A fuse of ATOF at 135 % has a time from 0.75 s to 600 s. No case tests the wire with this fuse (DAT-114).
- ELE-45, part 2, needs the motion of ELE-41 (row S6.0). Its file gives the three numbers of the deciding instant.
- ELE-46 has a property and no number. The first correct run gives the number.

Choices, each in "readings" of its file, with the reading that gives fewer results "bon":

- ELE-18: with the pin order minus, plus, signal, the crossed cable removes the minus wire. With plus and minus on pins 1 and 3 it gives
  -6.0 V. The file has both variants.
- ELE-22 to ELE-24: the sheet does not give the emissivity of its correlation. The files use 0.9.
- ELE-29: the plug of 11.3 mm in the hole of 10 mm is "refused", also when the plug is removable.
- ELE-30 and ELE-35: the sheet gives no length of the plug and no machine. The files define them.
- DAT-115: at 20 C the word is "depends". The sheet says "permitted", which this task reads as "not refused".

## Method

Mechanical: the arithmetic of 4.2 to 4.12, and the form of the files.
Judgement:  the choices of the list above, and the definition of the networks of ELE-16 and of the machine of ELE-35.
Weakest:    ELE-16 has one agent and no program from outside. A person or another agent can solve one network of the file by hand.
Self-review: the author compared each number with the sheet by a script, evaluated the written formulas by a second script, and solved the
networks of ELE-16 again. This changed the text of ELE-16 and ELE-31. One review by another agent found no wrong number, 2 medium and 2 low
findings, all corrected: a word "good" in ELE-22 and in ELE-26 that the inputs do not prove, and a planted error in ELE-18 and in ELE-06 that
could not fail. A script now shows that each planted error names an answer of its file and differs from it.
