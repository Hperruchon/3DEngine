# The constraints of an assembly: a face-on-face constraint first, several parents later

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

Planning session, 2026-12-05. Status: answered. The second version answered a goldfish review. The third version adds the
joint at the current place, which the owner kept on 2026-12-05. On 2026-12-05 the owner answered "All A" to C1 to C6 of
section 7. ADR-0213 (P0.217, TASK-0523) records the decision. The owner then added a requirement: the view shows each
constraint (ADR-0213 item 13, row R38). The record on the branch `owner-review-2026-12-04` stays unmerged.

Abbreviations: DOF (degree of freedom), DAG (directed acyclic graph), ADR (architecture decision record).

## 1. Where this proposal stands

- On 2026-12-05 the owner answered "All A" to `docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md`. A record
  of that answer is on the branch `owner-review-2026-12-04`, as ADR-0210, the rows P11c and P11d, and P0.213. It is not merged.
- After that answer the owner doubted the fixed joint of that record: "a cool virtual tool but not so practical in reality".
  The feature is named "constraint" (French: "contrainte"). A person often defines a constraint before the physical means
  exist ("I need to be able to rotate if I want a wheel turning").
- The doubt was not a rejection. On 2026-12-05 the owner kept J1, the joint at the current place (item 2 of the record), first
  in the research session (its question Q9, answer A) and then in this session ("Yes, confirm J1"). The doubt was that J1
  alone is not enough: a person also needs constraints on real faces. Section 4.0 gives J1, and sections 4.1 to 4.3 give the
  rest.
- So this proposal keeps item 2 of that record (J1) and J2 (a connector from numbers on each body). It replaces J3 to J5 of
  item 1, the lead sentence of item 1 ("a kinematic tree"), item 3, the line of P11c in item 8, and the rows P11c, P11d and
  R38. The other rows and answers do not change. The numbers P0.213, TASK-0516,
  ADR-0210 and v0.499 are now taken on `main` by other work, so the rewrite of the record takes new numbers.

## 2. The sources

- The review of the owner on the PC, item 1 (`docs/proposals/2026-12-04-owner-review-pc.md`).
- Four goldfish reviewers on the first proposal, and four on this one (design, scope, readiness, source accuracy). Each read
  the files with no earlier context.
- A research report, `docs/proposals/2026-12-05-research-constraint-issues.md`, on the local branch
  `claude/constraint-research-2026-12-05`. It is not in this branch. Revision 1 (`16a663a5`) had 13 high findings in a goldfish
  review; revision 2 (`61d0c1c4`) answers them, and `998cc0be` records the answer Q9 A. Its section 8 lists the sources that
  nobody opened. This proposal cites it only where a reviewer confirmed the point.
- Two web pages that this session read: the Onshape page "Onshape assemblies for SOLIDWORKS users" (one mate for each pair of
  parts, where SolidWorks users make about 2.5 mates for each pair; the vendor's own number) and the SolidWorks help on mates
  ("Aligned" and "Anti-Aligned"; "adding mates never fixes earlier mate problems").

## 3. The fault, and the cause that the reviewers found

Today a joint snaps the frame of one face onto the frame of another (ADR-0193 item 3). A `fixed` joint fixes the 6 DOF at the
centre of each face, so it moves a board that the person placed well.

The goldfish reviewers found the real cause. The value of a joint, `JointValue(Cos, Sin, Distance)`
(`Engine.Contracts/Joints/JointRecord.cs`), holds one turn and one distance. A joint has nowhere to keep "where the child is
along the face". So the engine computes the place again from the frames alone, at each move of the parent (`JointTree.Child`,
`JointTree.Below`).

## 4. The model

### 4.0 The joint at the current place (J1, kept by the owner)

- `AddJoint` takes an option that keeps the placement of the child, for each kind: fixed, pivot and slider (item 2 of the
  record). The engine computes the frame of the child connector from the current placements, so nothing moves. The value of
  the joint is then its zero.
- Its use: "lock it where it is". A person places a board by hand, and the joint keeps the arrangement when the assembly
  moves. Fusion 360 has the same tool, the "as-built joint" (research report, section 2.7 and question Q9).
- The structure view shows the kind with the words "as placed": "Fixed as placed", "Pivot as placed", "Slider as placed".
  The words tell the person that the place comes from the hand. A pivot or a slider as placed still moves.
- **Its limit.** The joint stores an offset in the frame of the parent connector, not the reason for the place. The origin of
  that frame is the centre of the area of the face (ADR-0193 item 2). Example: a shelf that J1 fixes at the top of the left
  side, and the person makes the side 100 mm taller.
  - Today the shelf stays at the old height, because a joint reads its frames one time (R-0083).
  - After section 4.4 the frame follows the face. The centre of the face goes up 50 mm, so the shelf goes up 50 mm, not
    100 mm. A `planar` with its stored free values does the same.
  - So no constraint of steps 1 and 2 knows "at the top". A relation to the top face does: a second `planar` in step 2, or a
    connector on a named edge (section 4.4).
- So J1 and `planar` (section 4.1) do two different things. J1 fixes the 6 DOF in one action: "keep this place". `planar`
  fixes 3 DOF and leaves a drag along the face: "keep this face on that face". Both come in P11c.

### 4.1 Step 1: a face-on-face constraint that keeps its values

- A new kind `planar`: a face of the child on a face of the parent. It fixes 3 DOF: the distance along the normal and two
  tilts. It leaves 3 DOF free: two moves along the face and one turn about the normal.
- **The record stores the three free values**: two distances along the face and a turn (a cosine and a sine, determinism rule
  2), in the frame of the parent connector. `AddJoint` sets them from the current place of the child. So nothing moves at the
  creation, and a later move of the parent carries the child with it and keeps the relation. This is the acceptance case of the
  review: "Moving the assembly should preserve all internal relationships".
- An offset along the normal is a fourth value, 0 by default. So "18 mm from the floor" is a `planar` with an offset of 18 mm.
- The record stores the alignment (the normals opposite, or the same) as a field. The default is "opposite", so the logs of
  P11a and P11b keep their bytes. A flipped board is then not a special case.
- A drag of the child along the face is a `SetJointValue` of the free values, not a `PlaceBody`.
- The connector stays as today: a face, a datum, or a mesh frame (ADR-0193 item 2, ADR-0209). J2 of the record adds one
  change: the modes of a mesh frame take a native body too (ADR-0209 item 2). No edge and no stored point: the names of an
  edge and of a split face are work of a later row (section 4.4).
- `planar` takes no limits (ADR-0193 item 5) until a case needs them.
- One parent for each body, as today. A shelf board with a `planar` to the left side keeps its place. A query gives the free
  motions of each body from the kinds on its path to the root; in a tree each kind removes a known number of DOF, so the
  count is exact. The board shows three free motions until step 2.
- A constraint can exist before its physical means. A `pivot` on a datum axis says "this wheel turns about this line" before a
  hole or an axle exists.
- `cylindrical` (a pin in a hole, 2 free DOF) waits until a case needs it.

Each kind of the switch statements needs a decision, because today an unknown kind falls into the branch of a slider
(`JointResults.Value`, `JointTree.Motion`, `JointResults.InLimits`, `CheckTravelQueryHandler`, `CheckEnvelopeQueryHandler`).
The probe of the determinism hash gets a step for `planar` (ADR-0193 item 3).

### 4.2 Step 2: several parents, for planar constraints only

- A body can take `planar` constraints from several parents. Example: a shelf board on the left side, on the back, and at a
  distance from the floor.
- The constraints make a DAG of bodies. One placement pass places each body after all its live parents (Kahn's algorithm, with
  the order of the log for a tie). The walk of today (`JointTree.Subtree`, a breadth-first walk with one parent) cannot do it.
  `ParentOf`, `TightParentOf` and `HolderOf` change too.
- The placing set of a body is chosen in the order of the log: each constraint that fixes a DOF that is still free places;
  each constraint on DOF that are already fixed is a check. The ADR states this rule, so the result does not depend on a
  choice of the engine.
- A failed check does not refuse the edit that caused it. The constraint gets a fault state, as a datum gets
  `W-DATUM-REFERENCE-FAILED`, and the body keeps the place that its placing set gives.
- The rotation and the translation have a closed form for planar constraints (Gram-Schmidt on two pairs of directions, and
  the solution of three planes). A reviewer checked the formulas by hand. Other combinations are refused with a code that names
  the case.
- The status comes from the same pass: each body is free, partly fixed or fixed, with the names of its free motions, and each
  constraint places, holds, or fails. One function decides "parallel" and "redundant" for the placement and for the status, so
  the two never disagree. The engine already has a threshold of this kind in the sketch solver (`PivotRatio = 1e-12`,
  `Engine.Core/Sketch/SketchSolver.cs`).
- Each existing feature gets a rule: `SetJointValue` on a DOF that another parent fixes, the travel checks (ADR-0195, ADR-0196)
  for a body with a parent outside the moving set, `PlaceBody`, `PlaceByConnectors`, and a loose constraint among several
  parents.

### 4.3 Contact in the pair check

Today `CheckInterference` gives the class of each pair, and a contact is never a fault (ADR-0182 item 5). The intended mark of
a joint pair removes the fault of an overlap (ADR-0194 item 3), and `CheckTravel` exempts the whole pair (ADR-0195 item 2).
The proposal: an overlap of a joint pair is a fault again. Then a constraint cannot hide a part that goes into another part.
Documents that have such an overlap today will start to report a fault.

### 4.4 Later, in its own proposal: references that follow an edit

Register entry R-0083 stays open: a joint reads its frames one time, and a joint of a consumed body places nothing. The cure
(a connector as a query that each rebuild evaluates again, names of edges and of the pieces of a split face, a repair command)
is a large kernel project. A reviewer found that it can also make hidden loops through the geometry, when a placement feeds a
shape. It needs its own proposal, before a model has many constraints on faces that later edits change.

## 5. The rows

They replace the rows P11c, P11d and R38 of the unmerged record.

| Row | Content | Before or after R37 |
|---|---|---|
| P11c | The joint at the current place (J1) for fixed, pivot and slider; the connector from numbers on a native body (J2); the kind `planar` with its stored free values, its offset and its alignment, one parent, no limits; `SetJointValue` drags the child along the face; a query of the free motions of each body in the tree; a step in the probe for each. It amends ADR-0193 items 1 to 6 and ADR-0209 item 2. | Before |
| R38 | The structure view lists the constraints of each body, with the words "as placed" for J1, and the free motions of the body; "Fix here" and "Face on face" on the ring of a body. | Before |
| P11d | Several parents for `planar` constraints, the placement pass, the placing set in the order of the log, a check for each other constraint, the fault state, and the status. It amends ADR-0193 item 6 and ADR-0157 item 3. | After |
| P11e | An overlap of a joint pair is a fault. It amends ADR-0182 item 5, ADR-0194 item 3 and ADR-0195 item 2. | After |
| R38b | A drag along the free motions, and the status on request in the window. | After P11d |

## 6. The issues that stay

1. **The reading of "no solver".** ADR-0157 item 3 says "No solver is in the engine". The charter non-goal says "A solver
   for a closed loop of joints". Step 2 reads "several parents in a DAG is not a closed loop, and a closed form is not a
   solver". The owner must confirm that reading (question C2).
2. **A tolerance for directions.** The charter has one global length tolerance. A test of two directions has no unit, so it
   needs a reference length or a threshold of its own (question C3).
3. **The limits of step 2.** A person will meet a refusal for a combination outside the planar case. The message must name the
   case.
4. **The ground.** The review asks to "ground a reference component". In this proposal a body with no constraint keeps its
   placement, which is the role of a ground. A command for it waits for a need.
5. **Unverified sources.** Many primary papers behind the research were not opened. An ADR cites only what its task opens.
6. **The open questions of the research report (its section 7).**
   - Q1 (is a sequence of closed forms a solver) is question C2.
   - Q2 (a kind of joint or a new record): this proposal takes a kind of `JointRecord`, option (a).
   - Q3 (rounding) is question C3. Its option (c), a decision on rational vectors, helps only for two faces of one body,
     whose normals come from the shape with no placement (ADR-0193 item 2). Across bodies the placements round in doubles,
     so it gives no more than an exact zero. Its option (d), parallel by the provenance of the faces, waits for section 4.4.
   - Q4 (read the parents one time or at each rebuild) and Q7 (the piece of a split face) are question C5.
   - Q5 (an edit of a parent makes a conflict): option (b), the fault state of section 4.2.
   - Q6 (where a partly fixed body goes): with one parent, the stored free values of section 4.1 give the place. With
     several parents it stays open. Each `planar` stores its own free values. If they count as fixed, the first constraint
     fixes all 6 DOF and each later one is only a check, so a move of the back gives a fault and does not move the shelf. If
     they do not count, a DOF that stays free has no value. Question C6 holds it.
   - Q8 (a one-sided contact): out of this proposal, after P11e.
   - Q9 is answered: J1 stays (section 4.0).

## 7. The questions for the owner

"A" is the recommendation.

- **C1. Step 1 before the robot.** A: P11c and R38 before R37, as section 5. B: after R37.
- **C2. Several parents.** A: P11d after R37, with the reading of section 6 item 1. B: no several parents; a body keeps one
  parent.
- **C3. "Parallel" and "redundant".** A: one shared function, with the charter length tolerance divided by a stated reference
  length for directions. B: an exact zero.
- **C4. Overlap of a joint pair.** A: a fault again (P11e). B: keep ADR-0194 item 3.
- **C5. References that follow an edit.** A: a later proposal of its own; R-0083 stays open. B: plan it now.
- **C6. The free DOF of a body with several parents (P11d).** In both options the stored free values do not fix a DOF in the
  rule of the placing set. A: each DOF that stays free takes its value from the first constraint in the order of the log. The
  engine projects the place that the first constraint gives onto the set that the other constraints allow, with the closed
  form t = t₁ − Nᵀ(N Nᵀ)⁻¹(N t₁ − c) of the research report (section 5.2). B: the engine projects the last placement of the
  body instead (option (a) of research question Q6). Nobody proved either form. The task of P11d proves the chosen one
  before its ADR.

## 8. What this session did not verify

- The closed forms of step 2 are checked on paper by one reviewer, with no test.
- The behaviour of Onshape and SolidWorks comes from their own pages. Nobody ran these tools.
- The cost of the placement pass with many bodies is not measured.
