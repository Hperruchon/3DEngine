# The interaction of the person and the agent in the window: one model

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

TASK-0521 (P0.215) wrote this proposal on 2026-12-05 from the research report
`docs/proposals/2026-12-05-research-ai-interaction.md`. It changes nothing yet. Each row waits for the answers of the owner,
and each row that changes the surface or the window opens its own ADR.

The mockups are a design canvas on claude.ai: `https://claude.ai/artifact/AXEMteBuKJYc35eeCb2uSW`. Each board draws the window
of today, from the image test `preview-changed-1280x720.png`, with one change. Nothing on a board is built.

## Context

The owner wants the loop "understand the target, propose a change, preview it, validate it, accept it, and keep an editable
assembly" (`docs/proposals/2026-12-04-owner-review-pc.md`, "Final assessment"). The preview and the accept exist (ADR-0185,
ADR-0187, ADR-0188). A planning session asked how to stop direct changes of an agent (row P17b, options A, B and C), and the
owner asked for research first, so that the interaction is planned as a whole.

## 1 The model: one door, three answers, two pointers, one history

1. **One door.** While the window shows the Document of a person, an agent changes the Document only with a proposal. Each
   query stays free. The person can open a second door for one session with the setting "Agent: changes directly"; each
   direct change then shows a notice with Undo. *Why:* undo is a better safety net than a warning that people learn to ignore
   (report 3.1), and the level of autonomy must be one visible control (Amershi et al. G17).
2. **One proposal, one decision, three answers.** A proposal carries one intent. The person answers with Accept, with Reject
   and a reason, or with an edit of a value and then "Accept edited". No part of a proposal is accepted alone: the reason "Too
   much at once" asks the agent to split it. *Why:* a later command names the body of an earlier command, so a free part accept
   is not well defined (report 3.3), and a reason lets the next proposal answer the cause.
3. **Two pointers.** The person points with the selection, which the agent reads (P23). The agent points with targets and with
   a question that has no command (R39). The preview marks every body that will change, not only the named one. *Why:* both
   partners need evidence of one referent (Clark and Brennan), and the change can touch more than the named piece (DirectGPT;
   report 3.4).
4. **Effects, not persuasion.** The panel shows what changes and what the checks prove and do not check. Accept names the
   consequence. A value that the agent guessed is marked. *Why:* a text of reasons raises acceptance whether the AI is right or
   wrong; an effect that is cheap to check reduces over-reliance (report 3.6).
5. **One history.** Each step of undo names its actor: You, Agent, or Agent direct. Undo stays linear, and a step of the agent
   is its whole proposal (ADR-0188). *Why:* the person must see who changed what (report 3.5); a selective undo needs rules for
   each command and comes later.

The model does not add a chat to the window, a part accept, a selective undo, a set of alternatives, or a forcing step. The
report lists them as candidates C6, C11, C12 and C13.

## 2 The changes

| # | Change | Board of the canvas | Row | Size |
|---|---|---|---|---|
| 1 | The desktop host refuses `POST /commands` while its window is open, unless the setting "Agent: changes directly" is on. With the setting on, a notice names each direct change, with Undo, Show and "Propose only from now" | 1 and 1b | P17b, changed | 1–2 |
| 2 | Reject opens five reason chips and takes a free text; the closed proposal gives the agent `answer` | 2 | P26, new | 1 |
| 3 | Each number of a command line is a chip that the person edits with the numeric pad; the fork runs again; the agent reads `edits`. The agent can mark a value as assumed, and the chip shows it | 3 | R42, new | 2 |
| 4 | Accept names the consequence; a body that goes has a dotted outline and the word "goes"; the panel says what the checks prove and do not check | 4 | R43, new | 1–2 |
| 5 | The context message and the targets, as ADR-0212 item 8 decided, plus two details: the agent names the context that it read, and "No" with a new selection answers a question | 5 | P23 and R39, changed | no change of size |
| 6 | The steps of undo show the actor, from the group of an accepted proposal, and a tap on a step shows its bodies in amber | 6 | R43, with change 4 | in R43 |

### The rows

These are the texts that the roadmap would get after the answers. P17b, P23 and R39 are on the unmerged branch
`constraints-record`; this proposal changes their text only.

- **P17b (changed).** One door for an agent. While the desktop host has a window, `POST /commands` gives a refusal with a new
  code that tells the agent to send `POST /proposals`, unless the person turned on "Agent: changes directly" in the top bar.
  The setting is a state of the host session: it starts off at each start of the window and is never in the Document. With
  the setting on, each command of the surface is a group of its own, and the window shows a notice with Undo. The program
  `engine-api-http` has no window and does not change. Section 1 of the guide gives the refusal. Its ADR amends ADR-0092
  item 2 and says how the setting meets condition 4 of ADR-0007. Acceptance: an agent that sends `POST /commands` to the
  desktop gets the refusal, and with the setting on the person undoes the change from the notice.
- **P26 (new).** A reason with a reject. The window gives five reasons (wrong piece, wrong value, wrong approach, too much at
  once, not now) and a free text of at most 280 characters from the command line. A rejected proposal gives `answer` with the
  reason and the text, and "No reason" stays one tap. Its ADR amends ADR-0092 items 4 and 6. After P17b.
- **R42 (new).** An edit of a value before the accept. Each number in a command line of the proposal is a chip; a tap opens the
  numeric pad, and Apply replaces that parameter in the envelope, binds it again, and starts a new preview. The proposal gives
  `edits` (the index of the command, the parameter, the value of the agent and the value of the person). `POST /proposals`
  takes an optional list of assumed values, and the window draws them with a dashed chip and a question mark. The accept
  compares with the preview of the edited proposal (ADR-0188 item 6 does not change). After P26.
- **R43 (new).** The consequence and the actor. Accept says the consequence of the preview: "Accept · 1 overlap", "Accept ·
  2 bodies go", or "Accept" when nothing in the checks changes to a fault. In "Both" a body that goes has a dotted grey outline
  and the word "goes". The panel adds "What the checks prove" and "Not checked" from the class of each result (ADR-0157
  item 7). The steps of undo show "Agent" for a group of a proposal, "Agent direct" for a command of the surface with the
  setting on, and "You" for the others; a tap on a step draws its bodies in amber. The summary of a step after an open waits
  for Q5. After P17b.
- **P23 (changed text).** Add: the context message has a sequence number. A proposal can name the sequence of the context that
  the agent read, and the window says "The selection changed after the agent read it" when the selection is newer.
- **R39 (changed text).** Add: on a question with targets, the person can tap "No", select the right piece and tap "Yes"; the
  answer gives the new selection.

### What each change needs

- No change of `Engine.Contracts` and no change of the log, except Q5 B. The new members are members of the surface
  (`Engine.Api.Http`), as the proposal itself is (ADR-0092 item 1).
- New diagnostic codes: one for the refusal of P17b, and one for an edit that does not bind in R42. Each task registers its
  code in `docs/diagnostics.md`.
- The authority diagram holds. The window reaches the queue of the host through `IProposalDesk`, as Accept and Reject do today
  (`3DEngine.App/NativeThreeDEngine.cs`). No client reads the internal state of another client.
- No change of the replay: a refusal applies nothing, and an edit changes a proposal before it enters the log.

## 3 Questions for the owner

"A" is the recommendation for each question.

**Q1. The door of an agent.**
- A: The desktop host refuses `POST /commands` while its window is open. A setting "Agent: changes directly" opens it for one
  session, and each direct change then shows a notice with Undo (boards 1 and 1b).
- B: No refusal. Each direct change shows the notice with Undo.
- C: Text only, as today (guide section 1).

A makes the rule mechanical (`CLAUDE.md`, "A rule in text only is a rule that an agent will break") and keeps a fast way for a
run that the person trusts. B lets an agent change the Document first and lets the person find it later.

**Q2. A reason with a reject.**
- A: Five reason chips and a free text, given to the agent on the closed proposal (board 2).
- B: A free text only.
- C: No reason, as today.

A costs one tap and lets the agent tell "wrong value" from "wrong approach".

**Q3. An edit before the accept.**
- A: The person edits each number of the proposal, the preview runs again, and the agent can mark assumed values (board 3).
- B: The edit of numbers only, with no assumed values.
- C: No edit. The person rejects with a reason, and the agent sends a new proposal.

A answers "revise" of the owner review (item 3) without a round trip to the agent. A study found that edited plans were slightly
worse on average, so the fork checks the edited proposal as it checks the first one.

**Q4. A part of a proposal.**
- A: No part accept. The reason "Too much at once" asks the agent to split; the queue holds 8 proposals.
- B: Accept the first k commands, with a second preview of that prefix.
- C: A switch on each command.

C is not well defined when a later command names a body of an earlier command. B is possible later.

**Q5. The actor in the steps of undo.**
- A: The window marks each step from the group of the log; the summary shows in the session only (board 6).
- B: As A, and a new optional member of the log keeps the summary and the actor after an open. This changes
  `Engine.Contracts` and needs an ADR.
- C: No mark.

A needs no change of the log. B is the complete record, at the cost of a change of the file format.

**Q6. A chat in the window.**
- A: No chat. The chat stays in the client of the agent, and the command line takes the text of a reason.
- B: A chat panel in the window.

B is a large change of scope, and the research shows no need for it before the loop works.

**Q7. A second step for a risky proposal.**
- A: No second step. Accept names the consequence, so two accepts seldom look the same (board 4).
- B: A proposal whose checks add a fault needs a second tap.
- C: The person says what they expect to change before the preview shows.

B and C reduce over-reliance in studies, but people like them least, and they slow each accept.

**Q8. The order.**
- A: P17b and P26 before R37, because each is small and stops the bypass now. R43 and R42 come after R37, with P23 and R39.
- B: All after R37.
- C: All before R37.

## 4 What this proposal does not cover

- The phone has no HTTP surface (ADR-0092 item 8), so no change here reaches the phone.
- A selective undo of one agent step, a set of alternatives, and a review list of unchecked steps are ideas of the report
  (section 5). Each needs its own proposal.
- The time of the research: the sources are from 1980 to 2026, and several of 2026 are not yet peer reviewed.
