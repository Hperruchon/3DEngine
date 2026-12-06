# The constraints of an assembly, the context that the person shares, and an update of the roadmap

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

Planning session, 2026-12-05. Status: answered. On 2026-12-05 the owner answered "All A" to Q1 to Q7. A first record of
that answer (ADR-0210, P0.213, TASK-0516) on the branch `owner-review-2026-12-04` was not merged, and `main` uses those
numbers for other work. Later on 2026-12-05 the owner kept the joint at the current place, and answered "All A" to C1 to C6
of `docs/proposals/2026-12-05-the-constraints-of-an-assembly.md`. That proposal replaces J3 to J5, item 3 of the unmerged
record and the rows P11c, P11d and R38. ADR-0213 (P0.217, TASK-0523) records both answers, and `docs/roadmap.md` holds the
rows. In this text, ADR-0210 and P0.213 name the unmerged record, which P0.217 replaces. Five points changed between this
text and the first record. The fourth point no longer applies, because the closing joint is gone. In the fifth point P23
now comes after R38b:

- K26 was done at v0.498, for a mesh body only, before the answer. The connector from numbers on each body (J2) goes into
  P11c, and not into a wider K26.
- P17 was done (TASK-0439). The rule "propose first" is the new row P17b, and not a wider P17.
- Q5 A and Q6 A got the rows R41 and K30, which section 5.1 does not name.
- A closing joint of P11d is a fixed joint only. Q3 A speaks of each joint that closes a loop; the other kinds wait for a
  need (ADR-0210 item 3). This is a judgement of the session, and the owner can change it.
- The order adds three dependencies that section 5.1 does not give: P23 comes after P11d, P25 after P23, and R41 after
  P25, so the rows after R37 have one order. This is a judgement of the session.

## 1. The sources

- The review of the owner on the PC: `docs/proposals/2026-12-04-owner-review-pc.md`, with its map to the repository.
- Two remarks of the owner of 2026-12-05:
  - "review the concept of fixed joint compared to normal way to use a constraint";
  - "the way to see a piece is my way of saying me selecting a piece", and the person can show a selection through the
    message system, as an action or an interaction.
- The ADRs that this session read: ADR-0007, ADR-0026 item 6, ADR-0092, ADR-0100, ADR-0101, ADR-0157 items 3 to 7,
  ADR-0174 item 3, ADR-0193, ADR-0194 and ADR-0197.
- The roadmap at `e9b89c01` (v0.497): the rows P11 to P24, R34 to R37, K18 and K26 to K29, and the section "Order".

The review of the phone has not arrived. The goldfish review of the whole list comes after it, and this proposal is part of
that list.

## 2. The joint of the engine and the constraint of a usual CAD tool

### 2.1 Three models

The computer-aided design (CAD) tools use three models for an assembly. The text below gives the known
behaviour of the tools. This session did not verify their current versions.

| Model | Examples | How a relation is made | Loops | Status |
|---|---|---|---|---|
| Constraints and a solver | SolidWorks mates, Inventor constraints | Many relations between two faces or edges: coincident, concentric, parallel, distance, angle. A numeric solver finds each place. | Yes. A redundant relation that agrees is accepted. | The solver gives under, fully or over defined. One part is "fixed". |
| Joints between two frames | Fusion 360 joints, Onshape mates | One joint between two frames (connectors), with a kind: rigid, revolute, slider. A frame can have an offset and a turn. | Fusion: limited. Onshape: yes, with a solver. | Each kind removes a known set of degrees of freedom. One part is "grounded". |
| A tree of joints, no solver | This engine (ADR-0157 item 3, ADR-0193) | A joint snaps the child onto the parent by the two connector frames. | No. A loop is refused (`E-JOINT-LOOP`). | No status today. |

Each of the three tools also has a relation that keeps the place that a part has now: "Lock" in SolidWorks, "As-built joint"
and "Rigid group" in Fusion 360, "Group" in Onshape. The person places the parts first, and the relation then holds them.

### 2.2 What the engine has

- `AddJoint` (ADR-0193 item 3) computes child = parent · frame(parent connector) · motion · flip · frame(child connector)⁻¹.
  So a joint always moves the child onto the connector frames. A fixed joint that keeps the layout needs two connectors
  whose frames already agree.
- A connector is a face (the centre of its area and its normal) or a named datum (ADR-0193 item 2). A datum gives an offset,
  but the person must make the datum first.
- A body has one parent joint at most, and a loop is refused (ADR-0193 item 6).
- A loose joint places nothing (ADR-0194 item 1). `PlaceByConnectors` snaps one time and records no joint (ADR-0194 item 4).
- No body is grounded. Each body with no parent joint is a root, and `PlaceBody` moves it.

### 2.3 The gaps of the concept

1. **One command does two things.** A joint of the engine says where the child goes and how it can move. In the usual tools
   the person places a part, and the relation then keeps it. The review asks for the second way: "fix its panels together,
   and retain the exact arrangement".
2. **A frame comes from a face.** The centre of a face is often not the point of the relation. The review asks for "connector
   offsets and orientation". Row K26 already gives a connector from numbers (an origin, a normal and a point for U), but
   for a mesh body only.
3. **A real assembly has loops.** A shelf board is held by the left side and by the right side. The tree takes one of the two
   joints and refuses the other. So "the current shelf remains only partially constrained" is a result of the tree.
4. **No ground and no status.** The person cannot say "this body does not move", and the engine does not say which body is
   free.

### 2.4 The proposal: keep the tree, add four things

The tree with no solver stays. It gives the same bits on each platform with `+ - * /` and `sqrt` only (`CLAUDE.md`,
determinism rules). A numeric solver iterates and stops at a tolerance, and its result depends on the order of its steps. The
tree also gives an exact status with no solver, because each joint kind removes a known set of degrees of freedom.

1. **J1, a joint at the current place.** `AddJoint` takes an option, for example `keepPlace`. The engine then computes the
   frame of the child connector from the placements now: frame(child) = child⁻¹ · parent · frame(parent) · motion · flip.
   This uses `Placements.Compose` and `Placements.Inverse` (ADR-0191 item 6), so the operations are the same as today. Nothing
   moves. The kinds fixed, pivot and slider all take it: for a pivot, the axis is the normal of the parent connector, and the
   value now is the zero of the turn. The record must say that the child frame is derived, so this is a change of
   `JointRecord` and needs an ADR.
2. **J2, a connector from numbers on each body.** Row K26 gives a frame from an origin, a normal and a point for a mesh body.
   The same frame on a native body gives the offset and the orientation that the review asks for. Row K26 can take each body
   with no more work than a test for each kind of body.
3. **J3, the ground.** A command `SetGround` (a body, true or false). A grounded body refuses `PlaceBody` and
   `PlaceByConnectors`, and a joint cannot make it a child. It is a change of the Document, so it needs an ADR.
4. **J4, the status.** A query `GetAssemblyStatus` gives for each body one of four words, with the joints that cause it:
   - `grounded`: the body has the ground;
   - `fixed`: a chain of tight fixed joints holds the body to a grounded body;
   - `moves`: the chain has a pivot or a slider, so the body moves by those joint values only;
   - `free`: the chain ends at a root with no ground, or it has a loose joint.

   The count is exact: a fixed joint removes 6 degrees of freedom, a pivot or a slider removes 5, a loose joint removes 0. The
   query is read only, so it changes no record.
5. **J5, a joint that closes a loop is a check.** Today the engine refuses it. With J5 the engine keeps it as a closing
   joint. It does not place a body. A query compares the two placements of the child: by the tree and by the closing joint.
   The result is `holds` or `broken`, with the distance in millimetres and the cosine of the turn between the two. So the
   engine explains a conflict with numbers and with no solver. The tolerance of `holds` is a question (Q3).

**The acceptance example of the review, with J1 to J5.** The person places the shelf by hand. The person grounds the back
panel (J3). The person adds a fixed joint at the current place from the back panel to each side, and from the left side to
each board (J1). The person adds a closing fixed joint from the right side to each board (J5). The status says `fixed` for
each body and `holds` for each closing joint (J4). A `PlaceBody` of the back panel is refused, because the panel is grounded.
After the person removes the ground, a `PlaceBody` of the back panel moves each body and keeps each relation (ADR-0193 item 6).

**The robot.** The same rows help R37. The SIXpack files arrive at their places, so the agent adds its 12 joints with J1, and
nothing moves. A pivot at the current place needs only its axis, which K26 gives from three points on the rim of a hole.

## 3. The selection as a message of the session

### 3.1 The channels today

| Direction | Channel | Where |
|---|---|---|
| Agent to person | A proposal: `POST /proposals`, and the person accepts or rejects in the window | ADR-0092, ADR-0185, ADR-0187, ADR-0188 |
| Person to agent | A command of the person: the agent reads its event on `/events` | ADR-0008, ADR-0019 |
| Person to agent | The text of the chat, outside the app | No ADR |

The selection, the focus, the view and the active tool are states of the client (ADR-0007, ADR-0026 item 6, ADR-0100
item 1, ADR-0101 item 1). No message carries them. ADR-0007 puts "shared selection" after V2. So the agent cannot know what
"this piece" is.

### 3.2 The proposal

The idea of the owner fits the system: the act of the person becomes a message, as the act of the agent is a proposal.

1. **S1, the context message.** When the person selects, the window sends one message to its host. The message holds the
   path of the selection (the body, the face and the edge, with the identifiers of the Document), the focus, the hidden
   bodies, the direction of the view, the active tool and the open proposal. The host keeps the last message only and puts a
   copy on the event stream. An agent reads it with `GET /context`.
   - It never enters the Document, a command or the log, as a proposal does not (ADR-0092 item 1). A replay does not change.
   - The selection stays a state of the client. The message is a copy that the client sends. No client reads the state of
     another client.
   - The phone has no HTTP surface (ADR-0019), so it sends no message.
2. **S2, the target of the agent.** A proposal can name targets: bodies, faces or edges. The window draws each target with the
   amber of a proposal. A proposal with targets and no command is a question: "Is this the piece?". Accept means yes.
   Today a proposal needs 1 to 16 commands (ADR-0092 item 2), so S2 amends ADR-0092.

With S1 and S2 the example of the review works. The person selects a panel and says "remove this" in the chat. The agent reads
the context and finds the body. The agent posts a proposal with that body as target, and the window shows the target and the
result before the accept.

**A choice (Q4).** S1 can send a message at each change of the selection, or only when the person asks with an action of the
ring, for example "Show the agent". Each change is natural in a conversation, because the person does not do a second act. An
action of the ring is more explicit, but the person forgets it. The proposal recommends each change, with one rule: the host
keeps the last message and no history.

## 4. The other items of the review

| Item | Proposal | Row |
|---|---|---|
| 2. Structure | The structure view shows the tree of the joints: a child under its parent, the ground mark and the status word of J4. Components and subassemblies still wait (the decision of 2026-11-08). | New R row |
| 2. Remove a body | A command `RemoveBody` that refuses a body that a joint, a datum or a sketch uses, and a query that lists them. With S2, the agent proposes the removal and the preview shows each dependant. | New P row |
| 2. Warnings | After each step, the window says when a body becomes `free` (J4). | In the R row of the structure |
| 3. Preview | It exists (R25, P16). The guide of the agent (row P17, open) gets the rule: each change of a design goes through `POST /proposals` and its preview. | P17, wider text |
| 5. Can it be built | No change. K18 stays after P19. | None |
| 6. Print | The export checks a closed mesh now (ADR-0197). Wall thickness and the smallest gap are measures of the geometry, so they can be checks with the class "guaranteed" (ADR-0157 item 7). Orientation and supports depend on the printer. | A question (Q6) |
| 7. Project files | P0.137 (the order of the owner of 2026-11-09) made "Open project..." show "Project or STL" first. The review found the open confusing. | A question (Q5) |
| 8. Dimensions | Each dimension says what it measures: outside size, opening, thickness or spacing. | New R row, later |

## 5. The update of the roadmap

### 5.1 New rows and changed rows

| Row | Content | Needs |
|---|---|---|
| P0.213 | Record the answers of this proposal: the rows below, the order, and the amendments that each answer needs. | The answers |
| P17 (wider) | The guide of the agent: read, measure, propose with targets, preview, check. Each change of a design goes through a proposal. | Q7 |
| K26 (wider) | A connector from numbers on each body, native or mesh (J2). | Q1 |
| P11c | A joint at the current place (J1), the ground (J3) and `GetAssemblyStatus` (J4). Its ADR amends ADR-0193 items 3 and 6. | Q1, Q2 |
| R38 | The structure view shows the tree of the joints, the ground and the status; the ring gets "Fix here" (a fixed joint at the current place) and "Ground". | P11c |
| P11d | A joint that closes a loop is a check (J5). Its ADR amends ADR-0193 item 6 and ADR-0157 item 3. | Q3 |
| P23 | The context message and the targets of a proposal (S1, S2), on the surface. Its ADR amends ADR-0007 and ADR-0092. | Q4 |
| R39 | The window sends the context message and draws the targets. | P23 |
| P25 | `RemoveBody` and the query of its dependants. | P11c |
| R40 | The kind of each dimension. | None |

The numbers are free at `e9b89c01`. A parallel session can take a number first, so the task of P0.213 checks them again
before its commit.

### 5.2 The order

The order of 2026-12-04 is: K26, K27, P22a, K28, R36, R37, then the Spiderbot V6, P22b, K29, K14.0, R24, P12 and P13.

The proposal puts the rows that both the review and the robot need before R37, and the other rows after R37:

1. P0.213 (records the answers).
2. P17, wider. It is text only, and each later agent session uses it.
3. K26, wider.
4. P11c, then R38.
5. K27, P22a, K28 and R36, as before.
6. R37, the SIXpack. It adds its joints with J1 and shows the status of J4.
7. P11d, P23, R39 and P25: the shelf from start to end becomes the second scenario of the person and the agent.
8. The Spiderbot V6, P22b, K29, K14.0, R24, P12 and P13, as before. R40 has no place in the order yet.

The alternative is all the rows of the review before R37. It gives the person the whole loop earlier, but it moves the robot
back by about eight rows.

## 6. The questions for the owner

Each question has a recommended answer. "A" is the recommendation.

- **Q1. The model of a relation.** A: keep the tree with no solver, and add J1 to J5. B: add a numeric solver as in the usual
  tools. C: no change.
- **Q2. A joint at the current place.** A: an option of `AddJoint` for each kind. B: a new kind "lock" for fixed joints only.
- **Q3. A joint that closes a loop.** A: a check with a tolerance of 0.001 mm and a cosine above 1 − 1e-9, and the status
  `broken` beyond it. B: keep the refusal of today.
- **Q4. The context message.** A: the window sends a message at each change of the selection, and the host keeps the last
  one. B: only an action of the ring sends it. C: no message; the selection stays private to the window.
- **Q5. P0.137.** A: "Open project..." shows project files only, and "Import..." takes the STL files. B: keep "Project or
  STL" first.
- **Q6. Print checks.** A: wall thickness and the smallest gap become checks of the class "guaranteed" after P13;
  orientation and supports stay outside the roadmap. B: no print check. C: all of item 6 of the review.
- **Q7. The order.** A: the order of section 5.2. B: all the rows of the review before R37.

## 7. What this session did not verify

- The behaviour of SolidWorks, Fusion 360 and Onshape comes from general knowledge, not from their current versions.
- The formula of J1 is algebra on the formula of ADR-0193 item 3. No test ran it.
- The cause of the confusion of item 7 is probable, not proven. Nobody ran the window for this proposal.
- The cost of each new row is not estimated.
