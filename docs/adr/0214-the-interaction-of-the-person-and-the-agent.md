---
id: 0214
title: The interaction of the person and the agent in the window - one door, a reason with a reject, the consequence on Accept, and a draft for a long task
status: Amended
topic: Agent, window
date: 2026-12-06
supersedes: []
superseded-by: []
amends: []
amended-by: ['0213', '0215', '0223']
affects:
  - docs/adr/0214-the-interaction-of-the-person-and-the-agent.md
enforced-by: Engine.Tests/Governance/TaskGovernanceGateTests.cs
notes: Phase P0.216, TASK-0522. The owner took A for Q1 to Q4 on 2026-12-05 and A for Q5 on 2026-12-06. Governance only. Each row opens its own ADR when it changes the surface or the window.
---

# ADR-0214 — The interaction of the person and the agent in the window: one door, a reason with a reject, the consequence on Accept, and a draft for a long task

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

An agent reaches the Document of a person through the surface of the desktop host (ADR-0019). It can propose a change
(ADR-0092), the window shows the preview on a fork (ADR-0185, ADR-0187), and the accept compares the result with the
preview that the person saw (ADR-0188). But an agent can also change the Document directly with `POST /commands`. The
guide for an agent says "propose first" (`docs/guides/agent-loop.md`, section 1), and agents broke that rule: a rule in text
only is a rule that an agent will break (`CLAUDE.md`, "Method").

The person can answer a proposal only with Accept or Reject, with no reason. The Accept looks the same for each proposal. A
proposal holds at most 16 commands (`MostCommands` in `Engine.Api.Http/Proposals.cs`), and the queue holds at most 8
(`MostOpen`), so a long task of an agent becomes many small proposals.

TASK-0521 wrote a research report (`e4ded768:docs/proposals/2026-12-05-research-ai-interaction.md`) and one model
(`e4ded768:docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md`). Two facts remove the obvious alternative,
"the agent acts and the person undoes", which most products of 2026 use (report, section 8.1):

- The undo of this engine is linear. Persons edit while the agent works (31.8 % of turns in one study, report section 8.2).
  Under "act, then undo", the edits of the person get stuck under the steps of the agent.
- Approval decays with use, and the attention of a reviewer is a budget (report, section 8.2). A confirmation at each
  command gets ignored; a decision at the start of a run and a confirmation that changes with the consequence do not.

The owner answered Q1 to Q4 "all A" on 2026-12-05 and asked for a check against the latest work. The check (report, sections
8 and 9; proposal, section 6) corrected Q3 A and Q4 A and asked Q5. The owner took Q5 A on 2026-12-06 and said "Yes, record
them".

## Decision

1. **One door (Q1 A, row P17b).** The desktop host gives the surface a write policy, as it gives the Host filter. While the
   policy is on, `POST /commands`, `POST /document/open` and `POST /document/save` give HTTP 409 with the error envelope and a
   new code that tells the agent to send `POST /proposals`. `PUT /assets`, each query, each export and each route of the
   proposals stay open. The desktop starts with the policy on. A start option of the desktop turns it off for one run, and
   the top bar then shows "AGENT CHANGES DIRECTLY". `engine-api-http` sets no policy. The policy adds no group, no mark and
   no change of the log. The ADR of P17b amends ADR-0019 item 2 and ADR-0092 item 2, registers the code, and says how the
   policy agrees with the charter line "No consumer has a privilege": the commands, the queries and the events stay the same
   for each consumer, and the host decides who may commit without a review. The owner accepts that text with the ADR.
2. **An edit of the person is intent (the second check).** The guide for an agent says: an edit of the person while a
   proposal waits is intent; the agent builds on it and never proposes to revert it. P17b writes it into the guide.
3. **A reason with a reject (Q2 A, row P26).** Reject opens five reasons and "No reason": "Wrong piece", "Wrong value",
   "Wrong approach", "Split it" and "Not now". A text of at most 280 characters can go with a reason. The closed proposal
   gives `answer`: `reason` is one of `wrong-target`, `wrong-value`, `wrong-approach`, `split`, `later`, or null; `text` is
   the text or null. A reject costs two taps. An agent ignores a value of `reason` that it does not know, so a later value
   can come.
4. **The consequence on Accept (Q3 A, corrected; row R43).** From the shown preview: N, the new faults; M, the bodies that
   go; K, the pairs in the state `limit`. Accept says "· N new faults", "· M bodies go" and "· K not checked" for each count
   above 0. While the panel says "updating", Accept shows no count. In "Both" a body that goes has a dotted grey outline and
   the word "goes". The fixed list of what the preview never checks (strength, supports, the order of assembly) is in the
   header of the panel and in the guide, not on Accept, because a line that never changes gets ignored.
5. **A draft for a long task (Q5 A, row P27).** An agent opens a proposal as a draft, adds commands with a new route
   (`POST /proposals/{id}/commands`, with a bound such as 256), and marks it ready. While the agent works, the window shows
   an indicator "AGENT IS WORKING · n commands" and does not dim the tools. The preview on the fork runs again at each commit
   of the person, and a command that no longer applies shows to the agent as `failedIndex`. When the agent marks the draft
   ready, the draft freezes, and the arc, the preview and the label of item 4 appear. The accept stays one `ApplyGroup` and
   one step of undo. A ready draft does not change, so the accept keeps the key of the version (ADR-0188 item 6). The ADR of
   P27 amends ADR-0092 items 2, 3 and 7 and ADR-0185 items 2 and 3.
6. **The order (Q4 A, corrected).** P26 and R43 come first, from `main`. P17b comes after the merge of the branch
   `constraints-record`, which holds the row. P17b and P27 come before R37. R37 sends its long task as a draft of P27; it
   does not send proposals of at most 16 commands, and it does not use the start option of item 1.
7. **Later, with no row now.** An edit of a value before the accept (R42), which needs a revision in the key of the preview
   and of the accept. A list of the steps of undo (R44), with each step marked "proposed by the agent, accepted by the
   person" and its reason, and "restore to before the steps of the agent". A second step only when the preview adds a fault
   or removes a body, with a measure of the time to accept and of the share of rejects. An event that tells the agent which
   of its target bodies the person changed. A set of variants that the person chooses from.
8. **Not taken.** A host that accepts a clean direct change alone (Q1 D): "no fault" does not mean "the right value". A part
   accept of a proposal. A chat in the window. A revision key now: a ready draft does not change.

## Consequences

**Good:** the rule "propose first" becomes mechanical, and a development run keeps a named way around it. The person can
tell the agent why a proposal is wrong, and the Accept shows the consequence only when there is one. A long task becomes one
decision of the person, with the tools of the person active while the agent works. No change of `Engine.Contracts`, of the
log or of the replay.

**Bad:** R37 waits for P17b and P27, and P17b waits for the merge of `constraints-record`. A draft lives in the memory of the
queue (ADR-0092 item 1), so a draft is lost when the desktop closes. A query of the agent on its own draft needs a fork that
lives on, which ADR-0185 item 5 does not allow; until a row allows it, the agent reads the `failedIndex` and the checks of the
preview only. A long draft is one large step of undo until R44 shows the steps inside a group. The window gets a right that
the agent does not have on the desktop, and the charter text must say so.

**Next:** the rows P26, R43 and P27 in `docs/roadmap.md`, and the order. The new text of P17b when `constraints-record`
merges. R-0094 closes. On 2026-12-06 the owner confirmed that R37 waits for P17b and P27 ("Yes, R37 waits").

## History

- 2026-12-06 · TASK-0522 · Records the answers Q1 A to Q5 A and the corrections of the second check.
- 2026-12-06 · TASK-0524 · Amended by ADR-0215 item 6: the owner answered "Finish now", so K28 step 2 and R37 come before P26,
  R43, P27 and P17b, and R37 does not wait for P17b and P27 (item 6).
- 2026-12-06 · TASK-0523 · Amended by ADR-0213 item 14 (G2 A): the fork of the agent of row P27 replaces the draft of item
  5, and row P17b sends the commands of an agent to its fork in place of the refusal of item 1. Item 2 stays.
- 2026-12-07 · TASK-0533 · Amended by ADR-0223: row P17b sends `POST /commands` of the desktop to the fork of the agent in place
  of the refusal of item 1, refuses an open and a save of an agent with `E-API-PERSON-ONLY`, and keeps the start option and
  "AGENT CHANGES DIRECTLY". The guide has the rule of item 2.
