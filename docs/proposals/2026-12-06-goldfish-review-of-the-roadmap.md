# A review of the pending roadmap with no earlier context

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

On 2026-12-06 the owner asked for a "goldfish" review of the whole list against the long-term goals. Five review agents with
no earlier context read `docs/CHARTER.md`, `docs/roadmap.md` of the branch `constraints-record-b` (commit `3d339724`) and
`docs/proposals/2026-12-04-owner-review-pc.md`. Each agent had one lens: scope, design, readiness, contradictions, and a
reader who was not in the planning sessions. The agents edited no file. This document merges their findings into questions
for the owner. It changes nothing yet.

"A" is the recommendation for each question. The planning session checked each fact that a question uses (section 3).

**Read first.** The agents read the order of this branch: R37 after P26, R43, P27, P17b, P11c and R38. On 2026-12-06 a note
from another session said that the owner told the queue session "Finish now" for K28 step 2 and R37. If that is correct, R37
comes first, and the findings on the place of R37 change. Questions G3 and G5 say where.

## 0 The answers of the owner

- 2026-12-06: "All A for G1-G5", after a drawing that showed each question today and with answer A.
- 2026-12-06: "All A for G6-G12", after a drawing of each question as the person sees it.
- The same day, before the answers changed a row, `main` merged K28 step 2 (v0.507) and R37 (v0.508) on the order "Finish
  now" of the owner (ADR-0215 item 6). So R37 does not split (G5), `RemoveBody` comes early in the lane of the agent (G8),
  and P27, not R37, measures the time of a preview at each commit of the person (G12 item 7). R37 did not close R-0092 and
  R-0093 (G11): row K33 closes R-0093, and R-0092 waits for the owner.
- 2026-12-06: the owner confirmed that row K33 closes R-0093: "Yes, K33 closes it".
- 2026-12-06: the owner answered "A for R-0092 and R-0095": the register accepts the cost of both entries.
- 2026-12-06: the owner chose the words of the twenty-first objective for G12 item 9 (answer A). ADR-0213 item 16 and row
  P0.219 hold them.
- TASK-0523 records all the answers in one step: ADR-0213 item 14, the rows of `docs/roadmap.md`, and its section "Order".
  G2 A amends ADR-0214 items 1 and 5.

## 1 What the five reviews agree on

- The plan serves the charter in most places. No solver, the closed forms, the rows that wait for a measure (K28 step 2, K29,
  P22b) and the context that never enters the log are right. Do not change them.
- The loop of the final assessment of the owner ("understand the target, propose, preview, validate, accept, keep an editable
  assembly") has no row and no acceptance. Nothing can mark it as done.
- The joints do not survive an edit, and the plan adds more meaning to them before it decides how they follow an edit.
- The proposal does three jobs: a decision of the person, a "what if" check of the agent, and the workspace of the agent.
- The order puts the robot before four of the "Essential" and "High" needs of the owner, and several "After" links have no
  technical reason.
- The roadmap breaks its own rule: eight finished phases have no line in "Shipped", and the current order is the last
  sentence of a list item of 180 lines.

## 2 Questions for the owner

### G1. When does a joint start to follow an edit? (design 1, contradictions 2; high)

Today `AddJoint` reads the frame of each connector one time. A new distance of an extrude does not move the child. A
`Translate`, a `Rotate` or a boolean consumes its body and makes a new body with no joint (R-0083). So a "Fix here" joint of
P11c is lost at the first move of its body. ADR-0157 item 1 already gave the rule for a record that names a part: the identity
of its first feature, through the chain of consumers, as a datum does. ADR-0213 item 7 puts the fix in a later proposal with
no row, and R-0083 is due on 2027-05-27. Each new kind and each parent rule of P11c, P11d and R38b raises the cost of that fix,
and the fix can change what an old log replays to.

- A: A new row before P11c. Its ADR names the bodies of a joint through the chain of consumers, as a datum does, and reads the
  connector frames again at each rebuild, as a step of the regeneration of P8d2. P11c and P11d use it.
- B: The same row after R37 and before P11d.
- C: Keep R-0083 open until its due date.

### G2. How does an agent work on the desktop? (design 3, contradictions 1, scope 4, readiness 3; high)

This question opens again a part of the answers of 2026-12-05 (ADR-0214). Today an agent checks a pose with "post a proposal,
read the preview, withdraw it" (`docs/guides/agent-loop.md`, "A sequence of poses"), so each check shows the person an Accept.
P27 adds a draft, but "a query of the agent on its own draft needs a fork that lives on, which ADR-0185 item 5 does not allow"
(ADR-0214). P17b refuses the direct door and needs new charter text for "No consumer has a privilege" (`docs/CHARTER.md`).
The fork already exists: a second `DocumentSession` with its own backend (ADR-0185).

- A: One row designs a fork that lives on for the agent. The agent sends normal commands and queries to its fork at full
  speed, and reads its own checks. Its log since the base is the proposal, and only Accept changes the Document of the person.
  It replaces P27, and P17b becomes the route of the agent to its fork. The charter line stays true.
- B: Keep P17b and P27. P27 opens a draft only with `"draft": true`, and a post without it works as today. A query that only
  previews (K28 step 2, `CheckPoses`) does the "what if" checks with no Accept.
- C: Keep the rows as they are.

### G3. Does the shelf loop come before the second robot? (scope 1, 3 and 7, readiness 2; high)

The newest order: P26, R43, P27, P17b, P11c and R38, then R37, then P11d, P11e, R38b, P23, R39, P25 and R41, then the
Spiderbot V6. The owner marked as "Essential" the constraint status and an explicit removal, and as "High" the shared selection
and a clear project opening. All four come after R37. Four links have no technical reason: P11c "After P17b", P23 "After
R38b", P25 "After P23" and R41 "After P25". R41 is one evening. If "Finish now" holds, R37 is already first.

- A: Change those four links to order preferences. Run P11c and R38 in a lane beside P26, R43, P27 and P17b. Do R41 now. Put
  the shelf rows (P11d, R38b, P23, R39, P25, R41) and P12 before the Spiderbot V6. The Spiderbot is a measure only, unless R37
  finds a gap that only it shows.
- B: Move only R41 to the front.
- C: Keep the order.

### G4. What marks the end of the loop of the owner? (scope 2, reader 4, readiness 1; high)

"The shelf from start to end as the second scenario" is a sentence in the order, with no row, no acceptance and no size. The
four acceptance examples of the review of the owner are spread over P11c, P25, R39 and R43.

- A: A new row, "the shelf with the person and the agent". Its acceptance is the four examples of the review. It closes only
  after the owner runs it in the window. It comes after R41.
- B: Use R28 (the bookcase from start to end) and give it a place.
- C: Keep the sentence.

### G5. Do the large rows split? (readiness 4 and 8, design 9; high)

- P11c holds J1 for three kinds, J2, the new kind `planar` with five stored values, a drag, a query of free motions, probe
  steps and an ADR, in 2 evenings. About eleven files switch on the kind of a joint. `UrdfExport` ends with `_ => "fixed"`, so
  a `planar` joint exports as fixed with no message.
- R37 holds 7 STL files, 12 joints, a gait, a proposal, the URDF export and a run in MuJoCo, in 1 to 2 evenings, with no pass
  line for each step.

- A: Split both. P11c1 is J1 and J2 (about 1 evening; acceptance: fix the panels of the shelf, nothing moves). P11c2 is
  `planar` and the query of free motions, with a rule for each consumer: the URDF export, CheckTravel and CheckEnvelope refuse
  `planar` with a code. R37 gets four steps, each with a pass line. If "Finish now" holds, the R37 session decides its steps.
- B: Keep one row each, list the rules, and size them again.
- C: Keep them as they are.

### G6. Is the record of `planar` fixed before its rule for several parents is proved? (design 2; high)

P11c stores the free values of `planar` from the current place. ADR-0213 item 4 says that under P11d "the stored free values
do not fix a degree of freedom", and the closed forms are checked on paper only. A log is permanent (`CLAUDE.md`: "Add a
property now if a later change must rewrite the log").

- A: Run the proof of P11d (the closed forms and the projection, tests only, no contract change) before P11c2, and shape the
  record from its result.
- B: Ship the record as a "one parent" version, and add a new record for P11d.
- C: Keep the order.

### G7. Where is the rule of a tolerance decided? (design 5, readiness 10; medium)

The rounding of the placements gives `Overlapping` 1.6e-13 mm³ or `Apart` 2.2e-15 mm for a joined contact (R-0093). P11d
adds a tolerance for "parallel" and "redundant", P11e makes an overlap of a joint pair a fault, P13 adds intended contacts,
and K30 adds the smallest gap. The charter allows one global length value and refuses a tolerance on an entity.

- A: One ADR before P11c2: one function from the global length value for the contact class, "parallel" and "redundant", and
  the meaning of an intended contact. P11d, P11e, P13 and K30 cite it.
- B: P11e decides it, as planned.
- C: Accept the noise.

### G8. What does `RemoveBody` do with dependants? (contradictions 4, design 8, readiness 11; medium)

P25 refuses a body with dependants. But a joint whose parent is not live already places nothing (ADR-0193), and the charter
names an unresolved reference as a normal state of a rebuild. The owner asked to show the dependants and to let the person
resolve them. The acceptance of R43 uses "a proposal that removes the back panel", and no command removes a body before P25.

- A: `RemoveBody` and a query of the dependants of a body come before R37, from the engine part of P25. A removal turns each
  dependant into an unresolved reference, and the preview and R43 show it before Accept. The acceptance of R43 uses a
  `Subtract` that consumes the back panel until then.
- B: Refuse, as planned, and change only the acceptance of R43.
- C: Refuse in the engine, and the window offers "remove with dependants" as one proposal.

### G9. Where do the component tree and the screw access go? (design 7, contradictions 5, readiness 9; medium)

The owner rated "Component tree, explicit removal, dependency feedback" as "Essential". P18 (groups of bodies, rigid by
default) and K18 (the access of a screw) are in no recent order paragraph. The map of the review says "K18 first". P11d builds a
graph of bodies; a group must enter that graph later.

- A: P18 before P11d, as named groups whose rigidity is "Fix here" joints to their first member. The ADR of P11d says how a
  constraint names a group. K18 gets a place after P19.
- B: P18 after the shelf rows; K18 "no date".
- C: Record both as directions with no date.

### G10. How is the roadmap kept readable? (reader 1, 2, 7, 8 and 10, scope 9 and 10, design 11; high for a reader)

"Shipped" has no line for K26, K27, P0.213, P22a, K28 step 1, R36, P0.215 and P0.216, and P0.215 and P0.216 have no row. The
section "Order" says "The next rows" nine times, and its rules 2 to 4 describe work that is done. R40, R34, P18, K18 and R28
have no place and no reason.

- A: At the top of "Order", three short lists: "Next" (one line for each row: what the owner gets, the objective, the reason
  for its place), "Parked" (with a reason) and "Dropped". Move the dated history to a section "History of the order". Add the
  missing lines of "Shipped" and a gate that fails when a row says "Done at" and has no line in "Shipped".
- B: Correct the lines by hand, and add only the list "Next".
- C: Keep it as it is.

### G11. The due dates of the register (readiness 5; medium)

R-0088 is due on 2027-01-02, R-0090 on 2027-01-03, and R-0092 and R-0093 on 2027-01-04. A due date that passes fails the
build. R-0092 and R-0093 close only through R37.

- A: If R37 comes now ("Finish now"), it closes R-0092 and R-0093. Plan the run of the phone for R-0090 after P11c1, and look
  at R-0088 in the same run.
- B: Extend the four entries one time.
- C: Do nothing now.

### G12. Smaller placements (scope 5, 6, 8, 11 and 12, contradictions 3, 6, 7 and 9, design 4, 6, 10 and 12, reader 5, 6, 11 and 12)

Each item has the answer A, B (keep as planned) or C (drop or wait). "A" for each:

1. P12 (the checks run again after a rebuild) goes into the shelf group, before the Spiderbot.
2. A thin P13 (a requirement with a value, a unit, references and a status) comes before R43 and P11e; K30 splits into the
   measures now and the limits after P13; K30 states the bodies that it covers.
3. P24 leaves the roadmap until a real run of an external program needs a record.
4. R40 derives the kind of a dimension from the pair of faces at read time, with R38.
5. A scenario harness takes a builder and its criteria as data, so the shelf, the lamp and the SIXpack are fixtures.
6. The proposal queue moves to the session layer of the host, so the phone can show proposals; R34 and R41 share one ADR.
7. R37 gets a measured limit for the time of a preview at each commit of the person; a fork from a checkpoint is built only if
   R37 passes it.
8. Each row that changes the probe ends with the hash of the phone (step 10 of the test sheet).
9. The charter gets an objective for the work of the person with an agent, and each pending row cites its objectives.
10. The map of the review of the owner gets a column with the rows that answer each item.
11. "Order" starts with a list "Waiting for the owner" (the MuJoCo run, the mirrored STL files, the checks on the phone).

## 3 What the planning session checked

Each fact below was read on disk on 2026-12-06, on `constraints-record-b`:

- R-0083 (`docs/register.md`): a `Translate`, a `Rotate` or a boolean consumes its body and makes a new body with no joint;
  due 2027-05-27.
- ADR-0157 item 1: a record that names a part names it by the identity of its first feature, through the chain of consumers.
- `Engine.Core/Export/UrdfExport.cs`: the type of a joint ends with `_ => "fixed"`.
- `docs/guides/agent-loop.md`, "A sequence of poses": post, read the preview, withdraw; at most 8 proposals are open.
- `Engine.Api.Http/Proposals.cs`: `MostOpen = 8`, `MostCommands = 16`.
- ADR-0214, "Bad": "R37 waits for P17b and P27", and the quoted sentence on a fork that lives on.
- `docs/CHARTER.md`: "No consumer has a privilege", and the non-goal "A solver for a closed loop of joints".
- `docs/roadmap.md`: the four "After" links of G3; R43 "removes the back panel"; R40 "No place in the order yet"; no line in
  "Shipped" for the eight phases of G10; "The next rows" nine times in "Order".
- `docs/register.md`: the due dates of G11.

Not checked: the count of eleven files that switch on the kind of a joint, the sizes in evenings, and the note on "Finish now".
