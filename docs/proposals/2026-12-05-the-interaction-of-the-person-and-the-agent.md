# The interaction of the person and the agent in the window: one model

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

TASK-0521 (P0.215) wrote this proposal on 2026-12-05 from the research report
`docs/proposals/2026-12-05-research-ai-interaction.md`. It changes nothing yet. Each row waits for the answers of the owner,
and each row that changes the surface or the window opens its own ADR.

**Recorded.** The owner took A for Q1 to Q5 (2026-12-05 and 2026-12-06). ADR-0214 (TASK-0522) records the answers and the
corrections of section 6, and `docs/roadmap.md` has the rows P26, R43 and P27.

**What the owner must read:** section 1 (the model, five lines), section 3 (four questions), section 6 (the second
check and Q5), and the boards of the canvas
`https://claude.ai/artifact/AXEMteBuKJYc35eeCb2uSW`. Each board draws the window of today, from the image test
`preview-changed-1280x720.png`, with one change. Nothing on a board is built.

## Context

The owner wants the loop "understand the target, propose a change, preview it, validate it, accept it, and keep an editable
assembly" (`docs/proposals/2026-12-04-owner-review-pc.md`, "Final assessment", on the unmerged branch `constraints-record`).
The preview and the accept exist (ADR-0185, ADR-0187, ADR-0188). A planning session asked how to stop direct changes of an
agent (row P17b, options A, B and C), and the owner asked for research first, so that the interaction is planned as a whole.

## 1 The model: one door, two answers, two pointers, visible effects

1. **One door.** While the desktop host runs, an agent changes the Document of the person only with a proposal. Each query
   stays free. A development session can start the desktop with a start option that opens the second door; the top bar then
   says so. *Why:* the rule "propose first" exists in text only and agents broke it; a mechanical rule holds (`CLAUDE.md`,
   "Method"). A frequent confirmation gets ignored, so the door is one decision at the start, not one at each command
   (report 3.1).
2. **Two answers.** The person accepts, or rejects with a reason. To revise, the person rejects with "wrong value" or "wrong
   approach" and a text, and the agent sends a new proposal. *Why:* no shipped tool in the survey records a reason, and the
   reason lets the next proposal answer the cause (report 3.3). An edit of a value in the window is better, but it needs a new
   key for the preview (section 4), so it comes later.
3. **Two pointers.** The person points with the selection, which the agent reads (P23). The agent points with targets and with
   a question that has no command (R39). Both rows exist on `constraints-record` and do not change. *Why:* both partners need
   evidence of one referent (Clark and Brennan; report 3.4).
4. **Visible effects.** Accept names the consequence. A body that goes has its own outline. The panel says what the preview did
   not check. *Why:* an effect that is cheap to check reduces over-reliance; a text of reasons does not (report 3.6). The owner
   review asks that a check is not "presented as proof" (item 1).
5. **One linear undo.** A proposal stays one step of undo (ADR-0188). The window does not yet show who made each step; that
   needs a list of steps, which does not exist (section 4).

## 2 The changes

"Size" has the unit of the column "Size" of `docs/roadmap.md`.

| # | Change | Board | Row | Size | Needs `constraints-record` |
|---|---|---|---|---|---|
| 1 | The desktop host refuses the routes that change the Document or its file, unless it started with the start option | 1 and 1b | P17b, changed text | 1 | yes, P17b is there |
| 2 | Reject opens five reasons and takes a free text; the closed proposal gives the agent `answer` | 2 | P26, new | 1 | no |
| 3 | Accept names the consequence; a body that goes has a dotted outline and the word "goes"; the panel says what the preview did not check | 4 | R43, new | 1 | no |

Boards 3, 5 and 6 show later work: an edit of a value (R42), the pointers of P23 and R39 as ADR-0212 item 8 of `constraints-record` decided them, and
a list of steps with the actor (R44).

### The rows

- **P17b (changed text).** One door for an agent. The desktop host gives the surface a write policy, as it gives the Host
  filter: while the policy is on, `POST /commands`, `POST /document/open` and `POST /document/save` give HTTP 409 with the error
  envelope and a new code that tells the agent to send `POST /proposals`. `PUT /assets` stays open, because an asset changes
  nothing until a command uses it. Each query, each export and each route of the proposals stays open. The desktop starts with
  the policy on, also on the home screen. A start option of the desktop turns it off for one run, and the top bar then shows
  "AGENT CHANGES DIRECTLY". `engine-api-http` sets no policy and does not change. The window still applies the commands of the
  person, so the ADR amends ADR-0019 item 2 ("No privileged lane") and ADR-0092 item 2, and changes section 1 of the guide. The
  policy is a state of the host, not of the client, so ADR-0007 does not apply to it. No group, no mark and no change of the
  log. Acceptance: an agent that sends `POST /commands` to the desktop gets the refusal and the code, and the Document does not
  change; with the start option the same command applies.
- **P26 (new).** A reason with a reject. Reject opens a panel of reasons: "Wrong piece", "Wrong value", "Wrong approach",
  "Split it", "Not now", and "No reason". A tap on a reason, or Enter after a text in the command line, rejects. A reason and a
  text can go together. "No reason" or Escape rejects with none, so a reject is two taps. The closed proposal gives
  `answer`: `reason` is one of `wrong-target`, `wrong-value`, `wrong-approach`, `split`, `later`, or null; `text` is at most
  280 characters, or null. "Not now" closes the proposal as `rejected`, as each other reason does. The guide gets the meaning
  of each reason, for example "split: send the same change as smaller proposals". Its ADR amends ADR-0092 items 4 and 6, and
  `IProposalDesk.Reject` takes the reason and the text. Acceptance: the person rejects with "Wrong value" and the text "keep
  70", and `GET /proposals/{id}` gives both.
- **R43 (new).** The consequence on Accept. From the shown preview:
  - N, the count of pairs in `checks` whose state after has `fault` true and whose state before has not;
  - M, the count of bodies in `bodies.removed`;
  - K, the count of pairs in the state `limit`.

  The Accept says "Accept", then "· N new faults", "· M bodies go" and "· K not checked" for each count above 0, in that order,
  with "1 new fault" and "1 body goes" for one. While the panel says "updating", the Accept shows no count. In "Both" a body
  that goes has a dotted grey outline and the word "goes". The panel ends with the fixed line "Not checked: strength,
  supports, the order of assembly". Its ADR amends ADR-0187 items 4 to 6 and ADR-0092 item 7, and the task checks the longest
  label against the rule of ADR-0136 (no word of Accept on a target of a tool). Acceptance: a proposal that removes the back
  panel and makes one overlap shows "Accept · 1 new fault · 1 body goes" and the outline.

### What the three rows need

- No change of `Engine.Contracts` and no change of the log. `answer` is a member of the proposal of the surface
  (`Engine.Api.Http`), as the proposal itself is (ADR-0092 item 1).
- One new diagnostic code, for the refusal of P17b. Its task registers it in `docs/diagnostics.md`.
- The window reaches the queue through `IProposalDesk` (`3DEngine.App/NativeThreeDEngine.cs` line 1374), as Accept and Reject
  do today. The host can tell a command of the surface from a command of the window: the window applies through its session,
  and the surface through `CommandsEndpoint.Handle`.
- No change of the replay: a refusal applies nothing.

## 3 Questions for the owner

"A" is the recommendation for each question.

**Q1. The door of an agent.**
- A: The desktop host refuses the routes that change the Document (P17b above), with a start option for a development run that
  the top bar names (boards 1 and 1b).
- B: As A, with no start option.
- C: No refusal; a notice with Undo after each direct change.
- D: No refusal; the host turns each direct command into a proposal, accepts it alone when its preview adds no fault, and
  queues it when the preview adds one.

A makes the rule mechanical and keeps a way for the sessions that drive the desktop for a picture or a test. B is simpler, but
each such session must then accept its own changes by hand. C lets the agent change first and the person find it later; a
notice after each of many commands gets ignored. D keeps the agent fast and checked, but each command costs one replay of the
log on the fork (about 1 s for 21 entries in K28, more for a longer log), and "no fault" is a policy that must be visible.

**Q2. A reason with a reject.**
- A: Five reasons, a free text, and "No reason", given to the agent on the closed proposal (P26, board 2).
- B: A free text only.
- C: No reason, as today.

A costs one tap more than today and lets the agent tell "wrong value" from "wrong approach", which a study recommends (Salerno
et al. 2026, abstract only). B needs typing, which is slow on a touch display (objective 9 of the charter).

**Q3. The consequence before the accept.**
- A: The label of Accept, the outline of a body that goes, and the line "Not checked" (R43, board 4).
- B: The outline and the line only.
- C: Nothing, as today.

A makes each accept look different when the consequence differs, which resists habituation (Vance et al.), and it shows the
pairs that the preview did not check. The transfer of that study from security warnings to CAD is an inference of this report.

**Q4. The order.**
- A: P26 and R43 now, from `main`, because they do not need `constraints-record`. P17b right after that branch merges, before
  R37. R37 then sends its changes as proposals of at most 16 commands, or runs with the start option of Q1 A.
- B: All three after R37.
- C: P17b first, and P26 and R43 after R37.

## 4 What the model leaves for later, and why

These are defaults. The owner can overrule each one.

- **An edit of a value before the accept (R42, board 3).** The research supports it (Claude Code, Figma Make, CADAM), and it is
  the "revise" of the owner review. It is not ready: the window and the queue match the preview that the person saw by the
  version of the Document only (`Engine.Api.Http/Proposals.cs` lines 139 and 219, `3DEngine.App/NativeThreeDEngine.cs` line
  791), and an edit does not change that version. So R42 needs a revision of each proposal in the key of the preview and of the
  accept, which amends ADR-0185 items 5 and 7 and ADR-0188 items 6 and 9. It also needs a list of the parameters that a person
  can edit: a quaternion and a pair of a cosine and a sine change together, and the client computes them from an angle
  (determinism rule 2). Values that the agent marks as assumed belong to the same row.
- **The actor in the steps of undo (R44, board 6).** The window has no list of steps: it shows one item, "Undo: text"
  (`3DEngine.App/Ui/DesktopUi.Fixed.cs`). A list, the bodies of each step, and a mark "Agent" from `groupId` are a row of their
  own. A mark of a direct command of the surface needs a record of the host by command identifier, for the session only.
- **A part of a proposal.** No part accept. "Split it" asks the agent to send smaller proposals. A set of commands that holds
  each command that it names is well defined and could get a second preview later.
- **A chat in the window.** No. The chat stays in the client of the agent.
- **A second step for a risky proposal.** No. The label of R43 names the consequence instead.
- **A set of alternatives, and a review list of accepted steps that nobody checked.** Ideas 6 and 7 of the report. Each needs a
  proposal of its own.
- **Notes for the session that opens P23 and R39.** The pointing usually comes before the words "this piece" (Oviatt et al.
  1997), so the agent must use the context of the time of the message; a proposal can name the context that it read, and the
  window can say when the selection changed after it. On a question, "No" followed by a new selection and "Yes" can answer with
  the right piece. These notes change no row now.

## 5 What the review changed

Five reviewers with no earlier context read the first version (TASK-0521, Progress). Their main findings changed this
proposal:

- The first P17b made each direct command a group of its own, with a notice and a mark "Agent direct". That gives `groupId` a
  new meaning (ADR-0188 item 1), refuses an `Undo` of the agent (ADR-0188 item 4), and cannot tell a direct command from a
  proposal after an open. The setting is now a start option, with no group, no notice and no mark.
- The first P17b refused only `POST /commands`; `POST /document/open` and `POST /document/save` also change the Document of the
  person or its file.
- The first R42 said that ADR-0188 item 6 did not change. It does, because the accept matches the preview by the version of the
  Document only. R42 moved to section 4.
- The first R43 showed the actor in a list of steps that does not exist. The list moved to R44 in section 4, and R43 got a
  rule for each count of its label.
- Eight questions became four. The other choices are defaults in section 4.

## 6 After the answers: the second check

On 2026-12-05 the owner took A for Q1 to Q4 and asked if this is the most interesting model after the latest work. Section 8
of the report gives the facts of a second search. Section 9 gives the judgement of three reviewers with no earlier context.

**The result.** The door, the reasons and the visible consequence are right, and they protect the edits of the person better
than the products of 2026, which act first and rely on a linear undo. Two parts are too small: the unit of review for a long
task, and the attention of the person. These changes keep each A answer:

1. **Q3 A, corrected.** The line "Not checked: strength, supports, the order of assembly" leaves the decision path, because a
   line that never changes habituates. The guide and the header of the panel hold it. The label of Accept shows "K not checked"
   only when K is above 0.
2. **P17b, one more rule in the guide.** An edit of the person while a proposal waits is intent. The agent builds on it and
   never proposes to revert it.
3. **Q4 A, corrected.** R37 does not send proposals of at most 16 commands, and it does not use the start option. It uses the
   unit of Q5. The row of Q5 comes before R37.
4. **The charter.** P17b gives the window a right that the agent does not have on the desktop. The charter says "No consumer
   has a privilege" (`docs/CHARTER.md`, "Mission"). The ADR of P17b must say how the two agree: the commands, the queries and
   the events stay the same for each consumer, and the host decides who may commit without a review. The owner decides that
   text.

**Q5. The unit of review for a long task.** "A" is the recommendation.

- A: **A draft (new row P27).** The agent opens a proposal as a draft, adds commands to it with a new route
  (`POST /proposals/{id}/commands`, a bound such as 256), and marks it ready. While the agent works, the window shows a small
  indicator "AGENT IS WORKING · n commands" and does not dim the tools. The preview on the fork runs again at each commit of
  the person, and a command that no longer applies shows as `failedIndex` to the agent. When the agent marks the draft ready,
  the draft freezes, and the arc, the preview and the label of R43 appear. The accept stays one `ApplyGroup` and one step of
  undo. Because a ready draft does not change, the accept keeps the key of the version (ADR-0188 item 6).
- B: **A stack.** A proposal names the proposal under it, its fork replays the ones under it first, and the person accepts a
  part of the stack from the bottom. Each layer is one step of undo. A reject of a layer fails each layer above it.
- C: **As today.** Proposals of at most 16 commands, or the start option for a long task.

A gives one decision for one task, which is the size that 8.2 asks for, and it does not change the key of the accept. B keeps
one step of undo for each layer, but each layer still asks for a decision. C keeps the flood or the second door.

What A costs and leaves open: it amends ADR-0092 items 2, 3 and 7 and ADR-0185 items 2 and 3. The queue lives in memory
(ADR-0092 item 1), so a draft is lost when the desktop closes. A query of the agent on its own draft needs a fork that lives
on, which ADR-0185 item 5 does not allow; until a row allows it, the agent reads the `failedIndex` and the checks of the
preview only. A long draft is one large step of undo; R44 must show the steps inside a group.

**The answer.** On 2026-12-06 the owner took Q5 A: a draft (row P27). The corrections 1 to 4 above stand as defaults, as
section 4 says of each default.

**Later, with no answer needed now.**

- R43b: a second step only when the preview adds a fault or removes a body, and a count of the time to accept and of the
  share of rejects, to measure habituation. After R43 and after a measure.
- An event that tells the agent which of its target bodies the person changed after the post. After P23.
- A set of variants that the person chooses from with "1 of 3". It can make R42 smaller.
- R44 marks each step "proposed by the agent, accepted by the person" with the reason, and offers "restore to before the
  steps of the agent".
- Not taken: option D of Q1, because "no fault" does not mean "the right value"; a revision key now, because a ready draft
  does not change (the design review asked for it).
