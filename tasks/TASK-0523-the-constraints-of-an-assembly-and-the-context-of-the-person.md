---
id: 0523
title: The record of the answers of 2026-12-05 on the constraints of an assembly and the context of the person, in an ADR and the roadmap
status: Active
phase: P0.217
opened: 2026-12-05
depends-on: [0522]
governed-by: [0213]
writes:
  create:
    - tasks/TASK-0523-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/adr/0213-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/proposals/2026-12-04-owner-review-pc.md
    - docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md
    - docs/proposals/2026-12-05-the-constraints-of-an-assembly.md
    - docs/proposals/2026-12-05-research-constraint-issues.md
    - docs/proposals/2026-12-06-goldfish-review-of-the-roadmap.md
    - docs/proposals/2026-12-06-owner-review-phone.md
  modify:
    - docs/android-test-sheet.md
    - tasks/TASK-0523-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/adr/0213-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md
    - docs/proposals/2026-12-05-the-constraints-of-an-assembly.md
    - docs/proposals/2026-12-04-owner-review-pc.md
    - docs/adr/0214-the-interaction-of-the-person-and-the-agent.md
    - docs/adr/README.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Android/**
---

# TASK-0523 — The record of the answers of 2026-12-05 on the constraints of an assembly and the context of the person, in an ADR and the roadmap

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the owner gave a review of the sessions on the PC with the shelf and the lamp bracket. On 2026-12-05 a planning
session wrote two proposals and the owner answered them:

- `docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md`, Q1 to Q7: "All A".
- The joint at the current place: kept (research question Q9 A, then "Yes, confirm J1").
- `docs/proposals/2026-12-05-the-constraints-of-an-assembly.md`, C1 to C6: "All A".
- A requirement: the view shows each constraint, so a body that only rests on another looks different from a body that a
  constraint holds.

A first record of Q1 to Q7 (P0.213, TASK-0516, ADR-0210, v0.499) was made on the branch `owner-review-2026-12-04` and not
merged. A second record (P0.214, TASK-0520, ADR-0212, v0.503) was made on the branch `constraints-record` and not merged.
Other work took the numbers on `main`, except P0.214, which stays unused. This task makes the record from `main` after the record of the interaction
(ADR-0214, v0.505), and row P17b takes the text of ADR-0214 items 1 and 2.

## Goal

An ADR and the roadmap hold the answers, so that a later session finds the decision in the repository and not in a
transcript.

## Scope (in)

- The four proposals: the review of the owner as the owner gave it, with its map; the first proposal; the constraint
  proposal; the research report.
- ADR-0213: the decision, and the ADR that each new row amends when it is built.
- `docs/roadmap.md`: the rows P0.217, P11c, P11d, P11e, P17b, P23, P25, R38, R38b, R39, R40, R41 and K30, and a paragraph of
  the order.
- `docs/adr/README.md`: the row of ADR-0213.
- The map of the review of the owner: its line on item 3 said that the agent has no rule "propose first". The guide has the
  rule since P17 (TASK-0439, 2026-11-21). This task corrects the line (`CLAUDE.md`, "Stop and ask": a false statement).

## Scope (out)

- Code. Each row opens its own ADR when it changes the Document, the contract or the surface.
- The amendments of the earlier ADRs (ADR-0213 item 12).
- The review of the phone and the goldfish review of the whole list. They come later.
- The branches `owner-review-2026-12-04` and `constraints-record`. They stay unmerged.

## Acceptance criteria

- [x] ADR-0213 records Q1 A to Q7 A, the joint at the current place and C1 A to C6 A, and names the ADR that each row
  amends.
- [x] The roadmap holds each new row with its dependency, and the section "Order" gives the next rows.
- [x] Each proposal says that it is answered.
- [x] A review agent that did not write the change reviewed the diff, and the block "Method" of this task has its line
  "Self-review:".

## Outcome

Status: Done · commit (the merge of the branch constraints-record-b) · v0.511

## Method

Mechanical: the rows and the order of the proposals in the roadmap; the index of the ADRs; the copy of the proposals from the
branch `owner-review-2026-12-04` (`f0661d98`) and of the research report from `998cc0be`.
Judgement:  that P11c and R38 come after P17b, which joins the section "Order" of the roadmap (P0.216) with item 11 of
            ADR-0213;
            that R38b comes after P11e and P23 after R38b, so the rows after R37 have one order; that no register entry is needed, because no
            question of the owner stays open (the proofs of P11d are work of that row); that the research report enters
            the repository as the source of the ADR.
Weakest:    no gate holds the decision itself; the rows hold it when they are built. The closed forms of P11d are checked on
            paper only. The behaviour of the other CAD tools comes from their own pages and from the research agents.
Self-review: first review (2026-12-05, of the record as ADR-0212 and v0.503): a review agent that did not write the change
            read the staged diff. It found two must-fix points: the ledger
            missed the failed Windows job of run 47557626922, and ADR-0212 item 2 said that a resize moves the child
            today. It found six should-fix points: P11e must amend ADR-0157 item 5 and handle R-0093; item 10 and row K30
            gave two classes; the ADR did not say what happened to Q1 A and Q3 A; row R37 kept the old order; the first
            proposal named ADR-0210 as if it were on main. This task corrected each one, and five nits: C2 A in item 11,
            CAD at its first use, "P0.213" in the first proposal, the order of P23 in that proposal, and the targets of
            the guide in P23. It kept "Done at v0.503" in the row, as the earlier records do.
            Second review (2026-12-06, of the rebuild from `main`): a new review agent read the staged diff. It found two
            must-fix points: the R37 branch cites ADR-0213, and this line described the first review with the new numbers.
            It found five should-fix points: the main run had ended; P0.214 stays unused on `main`; row P0.217 named the
            old base; the map quoted words that the guide does not hold and said that ADR-0214 enforces the rule now; and
            files on `main` cite ADR-0212 of `constraints-record`. This task corrected each one, and three nits: item 11
            cites the section "Order", row P17b no longer gives the targets of P23, and a progress line keeps ADR-0212.
            It kept `governed-by: [0213]`: the gate takes the ADRs whose `affects` meets the write set, and ADR-0214 is not one.
            Third review (2026-12-06, of the record of G1 A to G12 A): a new review agent read the staged diff. It found one
            high point: R43 waited for P13a, which was late in the other lane, so the lane of the agent stalled; P13a now
            comes second. It found four medium points: row R43 lacked its link to P13a; ADR-0213 item 5 gave the length to
            P11d; the map cited ADR-0214 item 1; and the plan that K33 closes R-0093 came from the session, not from the
            owner, with no line in the register. This task corrected each one: the register gets a progress line on
            R-0092 and R-0093, and the owner confirms K33. It corrected nine low points and three words of the language.
            Fourth review (2026-12-06, of the review of the phone and its map): a new review agent read the staged diff. It
            found one high point: B7 and part of B8 are the decided behaviour of ADR-0124 items 1 and 3; the map now says
            so. It found five medium points: R-0088 claimed the same steps as its first case; "each return" claimed more
            than two tries; three sizes for one control; the evidence outside the repository; and new scope in P11c1 with
            no question. This task corrected each one: the text gives two of two tries and 2.2 mm, the review names where
            the screenshots stay, and P11c1 becomes question Q6. It corrected ten low points and the language.
            Fifth review (2026-12-06, of the record of Q1 A to Q6 A): a new review agent read the staged diff. It found two
            high points: R46 cited ADR-0079 as the keeper of the document, but its item 3 loses the document, so R46 now
            amends it; and the scale alone gives 44 dp, so R47 now makes each touch target at least 48 units. It found six
            medium points: R48 and R49 added work that the answers did not hold; R49 needed P11c1; P11c1 did not name
            ADR-0212; the phone run still named R-0088; and the history of the order had no paragraph. This task corrected
            each one, and eight low points.
            Sixth change (2026-12-06, the words of the twenty-first objective): the session reviewed its own diff, because the
            change is 20 lines. The objective gate refused each citation of the new number before the charter holds it, so the
            text names it "the twenty-first objective" until P0.219. The words in ADR-0213 item 16 and row P0.219 are option A.

## Progress

- 2026-12-05: the owner answered C1 to C6 "All A" in the planning session. The branch `constraints-record` starts from
  `main` at v0.502 (`f69339a3`), as TASK-0520, ADR-0212 and v0.503.
- 2026-12-05: a review agent read the staged diff; this task corrected its findings (block "Method").
- 2026-12-05: commit `bd0cdffc`. Then the owner added the requirement to see each constraint in the view: ADR-0212 item 13
  (now ADR-0213) and row R38.
- 2026-12-05: run 47566938427 of `19a821aa` on `constraints-record` passed each of its 7 jobs.
- 2026-12-06: R36 took TASK-0520, ADR-0212 and v0.503 on `main`, and the record of the interaction took TASK-0521, TASK-0522,
  ADR-0214, v0.504 and v0.505. The branch `constraints-record-b` starts from `main` at `efae18b9` and renumbers the record to
  TASK-0523, ADR-0213, P0.217 and v0.506. Row P17b takes the text of ADR-0214. No file on `main` uses ADR-0213. The local branch
  `r37-sixpack-wip` (`6080b21d`) cites "ADR-0213" in `Engine.Tests/Assembly/SixpackScenarioTests.cs`; R37 must renumber
  those citations before its merge.
- 2026-12-06: a second review agent read the rebuilt diff; this task corrected its findings (block "Method").
- 2026-12-06: the owner chose to keep this branch open while the review of the roadmap goes on, and to merge once at the
  end. Run 47650147509 of `3d339724` passed each of its 7 jobs. Five review agents with no earlier context read the
  roadmap against the charter; `docs/proposals/2026-12-06-goldfish-review-of-the-roadmap.md` holds their findings as
  questions G1 to G12 for the owner.
- 2026-12-06: the owner answered "All A for G1-G5" after a drawing of each question; the review file records it. The rows
  change when G6 to G12 have answers.
- 2026-12-06: `main` merged K28 step 2 (TASK-0524, ADR-0215, v0.507) and R37 (TASK-0525, ADR-0216, v0.508, row K31). This
  branch merges `main` at `b0d7c4d7`: the ADR index keeps ADR-0213 before ADR-0214 to ADR-0216, row R37 takes the text of
  `main` (Done), K30 and K31 are both kept, and the ledger entry of this task moves after v0.508 as v0.509. R37 cites no
  ADR-0213 on `main`.
- 2026-12-06: the owner answered "All A for G6-G12" after a drawing of each question. This task records G1 A to G12 A in
  one step: ADR-0213 item 14 (which amends ADR-0214 items 1 and 5), the new rows K32, K33, P11c1, P11c2, P11d1, P11d2, P13a,
  P13b, K30a, K30b, P28, P29, R45, P0.215, P0.216, P0.218 and P0.219, the missing lines of "Shipped", the section "Order"
  with its lists, the section "History of the order", and the column of rows in the map of the review of the owner. `main`
  finished R37 before the answers, so G5 A, G8 A, G11 A and G12 item 7 A use the next rows.
- 2026-12-06: a third review agent read the staged diff; this task corrected its findings (block "Method").
- 2026-12-06: the owner confirmed that row K33 closes R-0093 ("Yes, K33 closes it"). The roadmap, ADR-0213 item 14, the
  register, the review file and the entry v0.509 record it.
- 2026-12-06: the owner answered "A for R-0092 and R-0095". Both entries move to the section "Accepted compromises" of the
  register, and leave the list "Waiting for the owner" of the roadmap. Open entries: 13 of 15.
- 2026-12-06: on the order "Yes, run it", the planning session ran the review of the phone on the S23 Ultra through `adb`
  (`main` 91027fcf). The owner said "Commit and map it". The review file maps each fault: new entry R-0096, progress lines of
  R-0088 and R-0059, row R14g, step 1 of the test sheet, and Q1 to Q6 in "Waiting for the owner".
- 2026-12-06: a fourth review agent read the staged diff; this task corrected its findings (block "Method").
- 2026-12-06: the owner answered "All A for Q1-Q6" of the review of the phone. ADR-0213 item 15 and the roadmap record them:
  rows R46 to R49 in the section "Order", and additions to K32 and P11c1.
- 2026-12-06: a fifth review agent read the staged diff; this task corrected its findings (block "Method").
- 2026-12-06: the owner chose the words of the twenty-first objective (answer A). ADR-0213 item 16 and row P0.219 hold
  them, and P0.219 goes into the list "Now".
- 2026-12-06: the owner said "Merge it to main". `main` took v0.509 (P26) and v0.510 (R43), so the branch merged `main`
  at `9033170f` and the record became v0.511. P26 and R43 leave the lane of the agent, and "Shipped" gets their lines.
- 2026-12-06: run 47698753506 of `11a755b8` passed each of its 7 jobs in attempt 1, with the comparison of the
  determinism hashes. Closed at v0.511.
