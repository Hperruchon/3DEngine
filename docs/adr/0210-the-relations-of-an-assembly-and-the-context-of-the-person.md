---
id: 0210
title: The relations of an assembly stay a tree with no solver, and the person sends the context of the selection as a message of the session
status: Accepted
topic: Assembly, agent
date: 2026-12-05
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - docs/proposals/2026-12-04-owner-review-pc.md
  - docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md
enforced-by: Engine.Tests/Governance/TaskGovernanceGateTests.cs
notes: Phase P0.213, TASK-0516. The owner answered "All A" to Q1 to Q7 of the proposal on 2026-12-05. Governance only. Each row opens its own ADR when it changes the Document, the contract or the surface, and that ADR amends the earlier ADRs that item 8 names.
---

# ADR-0210 — The relations of an assembly stay a tree with no solver, and the person sends the context of the selection as a message of the session

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the owner gave a review of the sessions on the PC with the shelf and the lamp bracket
(`docs/proposals/2026-12-04-owner-review-pc.md`). The review asks for eight capabilities and gives priorities. Its main
request is the loop "understand the target, propose a change, preview it, validate it, accept it, and keep an editable
assembly".

On 2026-12-05 the owner asked two more things:

- to compare the fixed joint of the engine with the usual use of a constraint in a CAD tool;
- to let the agent know which piece the person selected, through the message system of the application.

The planning session wrote `docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md` with the questions Q1 to
Q7. It found these facts in the repository:

- `AddJoint` always moves the child onto the frames of the two connectors (ADR-0193 item 3). A joint that keeps the layout
  needs two connectors whose frames already agree.
- A body has one parent joint at most, and a joint that closes a loop is refused (ADR-0193 item 6, ADR-0157 item 3). A shelf
  board that the left side and the right side hold is a loop.
- No body is grounded, and no query gives the status of an assembly.
- The selection, the focus, the view and the active tool are states of the client (ADR-0007, ADR-0026 item 6, ADR-0100,
  ADR-0101). No message carries them to the agent. ADR-0007 puts a shared selection after V2.
- The preview of a proposal exists (ADR-0185, ADR-0187, ADR-0188), and the guide of the agent describes it
  (`docs/guides/agent-loop.md`). The sessions of the review did not use it.

On 2026-12-05 the owner answered "All A".

## Decision

1. **The model of a relation (Q1 A).** The joints of a part stay a kinematic tree with no solver (ADR-0157 item 3). The tree
   gives the same bits on each platform, and it gives an exact status, because each kind of joint removes a known number of
   degrees of freedom. The engine gets five additions:
   - J1, a joint at the current place (item 2);
   - J2, a connector from numbers on each body: the modes "frame" and "rim" of ADR-0209 take a native body too;
   - J3, the ground: a command grounds a body or frees it, and a grounded body does not move;
   - J4, the status: a query gives each body the word `grounded`, `fixed`, `moves` or `free`, with the joints that cause it;
   - J5, a joint that closes a loop is a check (item 3).
2. **A joint at the current place (Q2 A).** `AddJoint` takes an option that keeps the placement of the child, for each kind:
   fixed, pivot and slider. The engine computes the frame of the child connector as
   child⁻¹ · parent · frame(parent connector) · motion · flip, with `Placements.Compose` and `Placements.Inverse`
   (`Engine.Core/Placements.cs`), and nothing moves. The value of the joint now is its zero: the identity turn of a pivot and
   the distance 0 of a slider. The record says that the frame of the child is derived. There is no new kind "lock".
3. **A joint that closes a loop (Q3 A).** A fixed joint that closes a loop stays in the Document as a closing joint, and it
   places no body. The status compares the placement of its child by the tree with its placement by the closing joint. It
   says `holds` when the distance is at most 0.001 mm and the cosine of the turn between the two is above 1 − 1e-9.
   Otherwise it says `broken`, with the distance and the cosine. The other kinds of a closing joint wait for a need.
4. **The context of the person (Q4 A).** At each change of the selection, the window sends its host one message. The
   message holds:
   - the path of the selection (the body, the face and the edge, with the identifiers of the Document);
   - the focus and the hidden bodies;
   - the direction of the view and the active tool;
   - the open proposal.

   The host keeps the last message only, and no history. It puts a copy on the event stream, and an agent reads it at
   `GET /context`. The message never enters the Document, a command or the log, as a proposal does not (ADR-0092 item 1). The
   selection stays a state of the client: the message is a copy that the client sends, and no client reads the state of
   another client. A proposal can name targets (bodies, faces or edges), and the window draws them in the amber of a
   proposal. A proposal with targets and no command is a question, and its accept means "yes, this one". The phone has no
   HTTP surface (ADR-0092 item 8), so it sends no message.
5. **The project files (Q5 A).** "Open project..." shows project files only, and "Import..." takes an STL file. This reverses
   P0.137, the order of the owner of 2026-11-09 (ADR-0106), when row R41 is built.
6. **The print checks (Q6 A).** The thinnest wall of a body and the smallest gap between two bodies become checks of the
   class "guaranteed from the nominal geometry" (ADR-0157 item 7), after P13, in row K30. The print orientation and the
   supports depend on the printer, and they stay outside the roadmap.
7. **The order (Q7 A).** The rows that the shelf and the robot both need come before R37: P17b, P11c and R38. The other rows
   come after R37, with the shelf from start to end as the second scenario of the person and the agent: P11d, P23, R39, P25
   and R41. K30 comes after P13. R40 has no place in the order yet. `docs/roadmap.md`, section "Order", holds the full order.
8. **The amendments.** This record amends no ADR now, because no code changes yet. Each row amends the earlier ADR in the
   task that builds it:
   - P11c amends ADR-0193 items 2, 3 and 6, and ADR-0209 item 2;
   - P11d amends ADR-0193 item 6 and ADR-0157 item 3;
   - P23 amends ADR-0007 (the shared selection after V2) and ADR-0092 item 2 (from 1 to 16 commands);
   - R41 amends ADR-0106.

   Until each row is built, the earlier ADR stays in force, so the ADRs and the code agree.

## Alternatives considered

- **A numeric solver, as in SolidWorks mates or Onshape (Q1 B).** It accepts loops and redundant relations, but it iterates
  and stops at a tolerance, so its result can change with the order of its steps and with the platform. It also breaks
  ADR-0157 item 3.
- **No change (Q1 C).** A shelf that a person placed by hand cannot become a fixed assembly without a move.
- **A new kind "lock" for a fixed joint only (Q2 B).** A pivot of a robot part that arrives at its place then needs the snap
  of today.
- **The refusal of a loop (Q3 B).** The shelf stays partly constrained.
- **A message only on an action of the ring (Q4 B), or no message (Q4 C).** The person forgets the action, or the agent
  cannot know what "this piece" is.
- **Keep "Project or STL" first (Q5 B).** The review found the open confusing.
- **No print check (Q6 B), or all of item 6 of the review (Q6 C).** An estimate that depends on the printer is not a result
  of the geometry.
- **All the rows of the review before R37 (Q7 B).** It moves the robot back by about eight rows.

## Consequences

**Good:** A layout that a person placed becomes an assembly with no move. The engine explains a conflict with numbers and
with no solver. The agent knows what the person selected, and the person sees what the agent means before an accept. No
message changes the log, so a replay does not change.

**Bad:**
- A closing joint is a check and not a driver. A move of a body in a loop does not move the other side of the loop.
- The context message is a new member of the surface, and an agent of an earlier version does not read it.
- The phone has no HTTP surface (ADR-0092 item 8), so it sends no context.
- Components and subassemblies still wait (the decision of 2026-11-08).

**Next:** P17b, then P11c and R38, before K27.

## History

- 2026-12-05 · TASK-0516 · The owner answered "All A" to Q1 to Q7. The roadmap records the rows and the order.
