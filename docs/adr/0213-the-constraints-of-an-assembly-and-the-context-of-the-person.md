---
id: 0213
title: The constraints of an assembly are a joint at the current place and a face-on-face constraint, with several parents later, and the person sends the context of the selection as a message of the session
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
  - docs/proposals/2026-12-05-the-constraints-of-an-assembly.md
  - docs/proposals/2026-12-05-research-constraint-issues.md
enforced-by: Engine.Tests/Governance/TaskGovernanceGateTests.cs
notes: Phase P0.217, TASK-0523. The owner answered "All A" to Q1 to Q7 of the first proposal, kept the joint at the current place (research question Q9 A, then "Yes, confirm J1"), and answered "All A" to C1 to C6 of the constraint proposal, all on 2026-12-05. Governance only. Each row opens its own ADR when it changes the Document, the contract or the surface, and that ADR amends the earlier ADRs that item 12 names.
---

# ADR-0213 — The constraints of an assembly are a joint at the current place and a face-on-face constraint, with several parents later, and the person sends the context of the selection as a message of the session

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the owner gave a review of the sessions on the PC with the shelf and the lamp bracket
(`docs/proposals/2026-12-04-owner-review-pc.md`). The review asks for eight capabilities. Its main request is the loop
"understand the target, propose a change, preview it, validate it, accept it, and keep an editable assembly".

On 2026-12-05 the owner asked to compare the fixed joint of the engine with the usual use of a constraint in a computer-aided design (CAD) tool, and
to let the agent know which piece the person selected. A planning session wrote
`docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md` with the questions Q1 to Q7, and the owner answered
"All A". A record of that answer was made on the branch `owner-review-2026-12-04` and not merged.

The owner then doubted the joint of that record: "a cool virtual tool but not so practical in reality". The feature is a
"constraint" (French: "contrainte"), and a person often defines a constraint before the physical means exist ("I need to be
able to rotate if I want a wheel turning"). A research session wrote `docs/proposals/2026-12-05-research-constraint-issues.md`
on the known problems of assembly constraints and the solutions that people proposed. The planning session wrote
`docs/proposals/2026-12-05-the-constraints-of-an-assembly.md` with the questions C1 to C6. Goldfish reviewers with no
earlier context checked each proposal.

The planning session found these facts in the repository:

- `AddJoint` always moves the child onto the frames of the two connectors (ADR-0193 item 3).
- The value of a joint, `JointValue(Cos, Sin, Distance)`, holds one turn and one distance. A joint has nowhere to keep the
  place of the child along a face.
- A body has one parent joint at most. A second parent gives `E-JOINT-PARENT-IN-USE`, and a loop gives `E-JOINT-LOOP`
  (ADR-0193 item 6). A shelf board on the left side and on the back has two parents.
- An intended pair of a joint clears the fault of an overlap (ADR-0182 item 5, ADR-0194 item 3), and `CheckTravel` exempts
  the pair (ADR-0195 item 2). A contact is never a fault.
- A joint reads its frames one time, and a joint of a consumed body places nothing (register entry R-0083).
- The selection, the focus, the view and the active tool are states of the client (ADR-0007, ADR-0100, ADR-0101). No message
  carries them to the agent.

The owner kept the joint at the current place (research question Q9 A, then "Yes, confirm J1" in the planning session), and
answered "All A" to C1 to C6. Then the owner added a requirement: "how do we distinguish a piece just laying on top of
another and one that is set with rule on it?"

## Decision

1. **The constraints of an assembly.** The word for the person is "constraint". In the Document a constraint is a joint of
   ADR-0193, with these additions:
   - J1, a joint at the current place (item 2);
   - J2, a connector from numbers on each body: the modes of a mesh frame of ADR-0209 take a native body too;
   - the kind `planar`, a face on a face, with one parent (item 3);
   - several parents for `planar` constraints (item 4);
   - the free motions of each body (items 3 and 4).

   Q1 A (no solver in the engine) and Q2 A stay. C1 A to C6 A replace J3 (the ground), J4 (the status words) and J5, and
   Q3 A (a closing joint as a check with a tolerance). A body with no constraint keeps its placement, which is the role of a
   ground. A command for a ground waits for a need. A
   constraint can exist before its physical means: a `pivot` on a datum axis says "this wheel turns about this line" before a
   hole or an axle exists.
2. **A joint at the current place (Q2 A, research Q9 A).** `AddJoint` takes an option that keeps the placement of the child,
   for each kind: fixed, pivot and slider. The engine computes the frame of the child connector as
   child⁻¹ · parent · frame(parent connector) · motion · flip, with `Placements.Compose` and `Placements.Inverse`
   (`Engine.Core/Placements.cs`), and nothing moves. The value of the joint is then its zero. The window shows the kind with
   the words "as placed": "Fixed as placed", "Pivot as placed", "Slider as placed". The joint stores an offset in the frame of
   the parent connector, whose origin is the centre of the area of the face (ADR-0193 item 2), and not the reason for the
   place. Today a resize of the parent moves nothing, because a joint reads its frames one time (R-0083). After item 7 the
   child follows that centre, not "the top" of the face. No constraint of items 2 to 4 knows "at the top".
3. **The kind `planar`, step 1 (C1 A).** A face of the child on a face of the parent. It fixes the distance along the normal
   and two tilts, and it leaves two moves along the face and one turn about the normal.
   - The record stores the three free values in the frame of the parent connector: two distances and a turn as a cosine and a
     sine (determinism rule 2). `AddJoint` sets them from the current place of the child, so nothing moves at the creation.
   - An offset along the normal is a fourth value, 0 by default.
   - The record stores the alignment, the normals opposite or the same. The default is "opposite", so the logs of P11a and
     P11b keep their bytes.
   - `planar` takes no limits until a case needs them.
   - A drag of the child along the face is a `SetJointValue` of the free values, not a `PlaceBody`.
   - A query gives the free motions of each body from the kinds on its path to the root. In a tree each kind removes a known
     number of degrees of freedom, so the count is exact.
   - Each switch on the kind of a joint decides `planar`, because today an unknown kind falls into the branch of a slider. The
     probe of the determinism hash gets a step for J1 and for `planar`.
4. **Several parents, step 2 (C2 A, C6 A).** A body can take `planar` constraints from several parents.
   - The constraints make a directed graph of bodies with no cycle. One pass places each body after all its live parents, with
     the order of the log for a tie. A cycle stays refused.
   - The placing set of a body is chosen in the order of the log: a constraint that fixes a degree of freedom that is still
     free places; a constraint on degrees of freedom that are already fixed is a check. The stored free values do not fix a
     degree of freedom in this rule.
   - Each degree of freedom that stays free takes its value from the first constraint in the order of the log: the engine
     projects the place that the first constraint gives onto the set that the other constraints allow, with a closed form.
   - A failed check does not refuse the edit that caused it. The constraint gets a fault state, and the body keeps the place
     that its placing set gives.
   - The turn and the translation have a closed form for `planar` constraints. Another combination is refused with a code that
     names the case.
   - The pass gives the status: each body is free, partly fixed or fixed, with the names of its free motions; each constraint
     places, holds or fails.
   - A sequence of closed forms, each with one unknown body, is not a solver in the sense of ADR-0157 item 3. The charter
     non-goal "A solver for a closed loop of joints" does not change.
   - The task of P11d proves the closed forms and the projection, with tests, before its ADR.
5. **Parallel and redundant (C3 A).** One function decides "parallel" and "redundant" for the placement and for the status,
   so the two never disagree. For two directions its limit is the global length tolerance of the charter divided by a
   reference length that the ADR of P11d states.
6. **The overlap of a joint pair (C4 A).** An overlap of the two bodies of a joint is a fault again, and `CheckTravel` no
   longer exempts it. A constraint then cannot hide a part that goes into another part. A contact stays no fault. A Document
   that has such an overlap today starts to report a fault. A joined contact at a turned pose can give a small overlap from
   the rounding of the placements (R-0093), so the task of P11e decides a rule for it before a contact becomes a fault.
7. **References that follow an edit (C5 A).** A connector as a query that each rebuild evaluates again, the names of edges and
   of the pieces of a split face, and a repair command get a proposal of their own later. Register entry R-0083 stays open.
8. **The context of the person (Q4 A).** At each change of the selection, the window sends its host one message. The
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
9. **The project files (Q5 A).** "Open project..." shows project files only, and "Import..." takes an STL file. This reverses
   P0.137, the order of the owner of 2026-11-09 (ADR-0106), when row R41 is built.
10. **The print checks (Q6 A).** The thinnest wall of a body and the smallest gap between two bodies become checks, after P13,
    in row K30. Each measure has the class "guaranteed from the nominal geometry", and the pass or the fail against a limit
    of a requirement of P13 has the class "depends on data" (ADR-0157 item 7). The print orientation and the
    supports depend on the printer, and they stay outside the roadmap.
11. **The order (Q7 A, C1 A, C2 A).** Before R37: P26, R43, P27 and P17b, as the section "Order" of the roadmap orders them
    (P0.216), then P11c and R38. After R37: P11d, P11e, R38b, P23, R39, P25 and R41, with the
    shelf from start to end as the second scenario of the person and the agent. K30 comes after P13. R40 has no place in the
    order yet. `docs/roadmap.md`, section "Order", holds the full order.
12. **The amendments.** This record amends no ADR now, because no code changes yet. Each row amends the earlier ADR in the
    task that builds it:
    - P11c amends ADR-0193 items 1 to 6 and ADR-0209 item 2;
    - P11d amends ADR-0193 item 6 and ADR-0157 item 3, and gives a rule to `SetJointValue`, `PlaceBody`, `PlaceByConnectors`,
      the loose state (ADR-0194) and the travel checks (ADR-0195, ADR-0196) for a body with several parents;
    - P11e amends ADR-0157 item 5, ADR-0182 item 5, ADR-0194 item 3 and ADR-0195 item 2;
    - P17b takes the text of ADR-0214 items 1 and 2 (one door for an agent, and an edit of the person is intent);
    - P23 amends ADR-0007 (the shared selection after V2) and ADR-0092 item 2 (from 1 to 16 commands);
    - R41 amends ADR-0106.

    Until each row is built, the earlier ADR stays in force, so the ADRs and the code agree.
13. **The constraints in the view (the owner, 2026-12-05).** A person must see in the view which body a constraint holds,
    with no selection. So a body that only rests on another body looks different from a body that a constraint holds.
    - The view draws a mark of the kind of each constraint on the connector of its child, and outlines the face or the frame
      of its parent connector. "As placed" has a mark of its own.
    - A body that no constraint holds has no mark.
    - A selected body shows its free motions as arrows.
    - A switch of the view hides the marks. The marks are on when the Document has a constraint.
    - The marks are presentation. They never enter the Document, a command or the log.

    Row R38 builds them with P11c, before R37. Its task gives the form of each mark.

## Alternatives considered

- **A numeric solver, as in SolidWorks mates or Onshape (Q1 B).** It accepts loops and redundant relations, but it iterates
  and stops at a tolerance, so its result can change with the order of its steps and with the platform. It also breaks
  ADR-0157 item 3.
- **The joint at the current place only, with a closing joint as a check (the first record).** The owner doubted it: a
  person also needs constraints on real faces, and a drag along a face.
- **Joints for motion only, and a record of the physical means (welded, bolted, rests on) that places nothing.** The owner
  said that the means were context, not a rule: a constraint can exist before its means.
- **One parent for each body forever (C2 B).** A shelf board on the left side and on the back stays partly fixed.
- **An exact zero for "parallel" (C3 B).** The normals come from placements in doubles, so two faces that a person sees as
  parallel can fail the test.
- **Keep the exemption of a joint pair (C4 B).** A constraint can hide a part that goes into another part.
- **Plan the references that follow an edit now (C5 B).** It is a large kernel project, and a reviewer found that it can make
  hidden loops through the geometry.
- **Project the last placement of the body (C6 B).** The result then depends on the history of moves, not only on the
  constraints.
- **A message only on an action of the ring (Q4 B), or no message (Q4 C).** The person forgets the action, or the agent
  cannot know what "this piece" is.
- **Keep "Project or STL" first (Q5 B).** The review found the open confusing.
- **No print check (Q6 B), or all of item 6 of the review (Q6 C).** An estimate that depends on the printer is not a result
  of the geometry.
- **All the rows of the review before R37 (Q7 B, C1 B).** It moves the robot back by many rows.

## Consequences

**Good:** A layout that a person placed becomes an assembly with no move. The view shows which body a constraint holds. A board can slide along the face that holds it. A
shelf board can take its place from several neighbours later, with no solver. A constraint can no longer hide an overlap. The
agent knows what the person selected, and the person sees what the agent means before an accept. No message changes the log,
so a replay does not change.

**Bad:**
- No constraint follows a resize of its parent until the proposal of item 7. A joint at the current place keeps its offset
  from the centre of the face.
- Several parents accept only `planar` constraints, and a person meets a refusal for another combination.
- The closed forms of item 4 are checked on paper only.
- Documents with an overlap of a joint pair start to report a fault after P11e.
- The context message is a new member of the surface, and an agent of an earlier version does not read it.
- The phone has no HTTP surface (ADR-0092 item 8), so it sends no context.
- Components and subassemblies still wait (the decision of 2026-11-08).

**Next:** P26, R43, P27 and P17b (ADR-0214), then P11c and R38, before R37.

## History

- 2026-12-05 · TASK-0523 · The owner answered "All A" to Q1 to Q7, kept the joint at the current place, and answered "All A"
  to C1 to C6. The roadmap records the rows and the order. The owner added item 13, the constraints in the view.
- 2026-12-06 · TASK-0523 · The record was first written as ADR-0212 (TASK-0520, P0.214, v0.503) on the branch
  `constraints-record`. R36 took ADR-0212, TASK-0520 and v0.503 on `main`, so the record took new numbers from `main` after ADR-0214.
  P0.214 stays unused.
