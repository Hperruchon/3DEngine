---
id: 0157
title: The assembly track has shared foundations, the checks and the preview of a proposal come before the joints, and the model of a move waits for a measure
status: Amended
topic: Assembly, agent
date: 2026-11-15
supersedes: []
superseded-by: []
amends: ['0126']
amended-by: ['0162', '0191', '0193', '0207', '0209', '0237', '0239', '0288']
affects:
  - docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md
enforced-by: Engine.Tests/Governance/TaskGovernanceGateTests.cs
notes: Governance only. Each phase opens its own ADR when it changes the Document or the contract.
---

# ADR-0157 — The assembly track has shared foundations, the checks and the preview of a proposal come before the joints, and the model of a move waits for a measure

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0126 put assemblies with joints and their geometric checks on the roadmap after P10c, with the tilting support of a light
as the reference case, and gave an order: K10, P11 and P13, R23, K11, K12, P14, K13, P12, R24, then K14.

On 2026-11-15 the owner asked for a design file on the design of assemblies and the work with an agent, for four families of
assemblies: a modular furniture, a fixed mount with screws, a moving mechanism and a multi-level assembly.
`e4ded768:docs/proposals/2026-11-15-assembly-and-agent-design.md` is that file. `e4ded768:docs/proposals/2026-11-15-plasticity-features.md`
compares the product page of Plasticity with the engine. Five facts of the two files shape this record:

- Each of the sixteen needs of the design file occurs in three families or more. So the work is a small set of shared
  foundations, and not one feature for each family.
- No query gives a distance between two bodies, an overlap, a volume or a mass. The dimension overlay of the window reads the
  meshes of the desktop (ADR-0056 item 1), so an agent cannot ask for the same number.
- The accept of a proposal applies its commands one after the other and stops at the first failure, and "the commands before
  it stay applied" (ADR-0092 item 6). The window shows no result before the accept. The owner answered "B until S9 is done,
  then A" to the preview of a proposal (S11) on 2026-11-10, and S9 shipped as R18i.
- A pivot has a gap of zero between its two parts. The check of a travel of ADR-0126 item 4 needs a gap at each sample, so
  it cannot pass at the pivot.
- A `Rotate` makes a new body, and the owned kernel reads the nine doubles of a turn exactly (ADR-0112 item 5). The design
  file deduces that many turns of one body make its numbers longer and change its shape by a very small amount. No test
  measured this.

On 2026-11-15 the owner answered each decision of the design file in the chat: option A for A1 and A3 to A15, and option C
for A2. The owner accepted the order of the features of the Plasticity file.

## Decision

1. **The scope and its stages (A1).** The assembly track has three stages, each after the one before it: the bodies of one
   part Document with groups (ADR-0126 item 2); then instances of a body inside one Document; then the resolution of the part
   references of an assembly Document (ADR-0071 item 7, row P8b). Three rules hold from the first stage, so that a later
   stage rewrites no log:
   - a record that names a part names it by the identity of its first feature, resolved through the chain of consumers, as
     a datum does (ADR-0059 item 3);
   - a reference to another file is a source at a fixed version, and only a command changes it (ADR-0071 item 3);
   - a group is rigid by default.
2. **The model of a move waits for a measure (A2, option C).** ADR-0126 item 3 stays in force: a move is a `Rotate`. K10
   measures 150 turns of the arm of the reference case: the time of a rebuild and of a replay, the size of the numbers of
   the body, and the change of one length. The ADR of P11.0 then decides between `Rotate` commands and a placement as data
   with the value of a joint in the log. Register entry R-0070 holds the question.
3. **Constraints (A3).** A part has connectors, and a joint connects two connectors. The joints make a kinematic tree with
   one parent for each part. The engine computes each place from the tree with `+ - * /` only. The placement by the joints needs
   no solver. A joint that closes a loop is refused with a diagnostic code. The first kinds are fixed, revolute and slider. The
   calculation of motion is separate, and we write it ourselves (ADR-0288 item 5).
4. **A connector (A4).** A connector is a named datum of a body, or an implicit frame that a query gives from the faces of
   the body: the centre and the normal of a plane face, and the axis of a cylinder face.
5. **Intended contacts (A5).** The Document holds each pair of parts whose contact or overlap is intended. A joint declares
   its two parts as such a pair. A check does not report a declared pair as a fault, and the check of a travel exempts it.
   This amends ADR-0126 item 4.
6. **A mesh body in a check (A6).** A check accepts a mesh body. Its result then says that it is exact for the mesh only.
7. **The class of a result (A7).** Each result of a check states one class: guaranteed from the nominal geometry; depends on
   data that the Document holds; or a physical test only. The rule of a gap is a requirement (P13) with a value of the
   process, and its result has the class "depends on data".
8. **The preview of a proposal (A8).** The host runs the commands of a proposal on a second Document, a fork of the first at
   a stated version, and changes neither the first Document nor its log. The dry run gives the outcome of each command and
   four differences: the bodies, the state of the solver of each changed sketch, the measures, and the checks that change
   state. The ADR of P15 gives the design of the fork.
9. **A Document that changed before the accept (A9).** The accept runs the dry run again on the Document as it is. When
   the result equals the result that the person saw, the accept applies. When it differs, the window shows the new preview
   and the person answers again.
10. **The accept (A10).** The accept applies each command or none. One proposal is one step of undo. The ADR of P16 amends
    ADR-0092 items 4 and 6 and ADR-0130 item 4, and gives the group of steps in the history (ADR-0031).
11. **The order (A11).** This amends ADR-0126 item 8, and ADR-0162 item 19 amends this item. After P10c:
    - P0.162; R30g beside R30a, R30b and R30c; then R30h; then R30d, R30e, R30f and R30i;
    - K10;
    - K15, K16, R26, then K11 and P17;
    - P15, P16 and R25;
    - K17, P11 (P11.0 first), P18, R23 and R27, with P13 at the same time as P11;
    - K12, P14, K13, P12, then R24;
    - P20, K21, P19, K18, then R28;
    - K19, K20, K22, R29 and P8b, each on its own decision; K14 after R24, as before.
12. **The validation cases and the criteria (A12).** The tilting support of a light is the case of the fixed mount and of
    the mechanism. The bookcase `Bibliotheque120` of the owner is the case of the furniture, and of the multi-level assembly
    as modules. The owner gives the sizes. The hexapod robot SIXpack, and then the Spiderbot V6, are the cases of a mechanism
    with many joints and of a mesh body in an assembly (ADR-0207). Each end-to-end row (R24, R28) uses the criteria C1 to
    C11. R37 uses them where they fit. A case passes when a test proves the line:
    - C1: the agent builds the case from a text brief with the commands only.
    - C2: a replay is the same on each platform.
    - C3: after a change of a size, each joint, connector and requirement resolves, or it says "lost".
    - C4: a planted defect is found, and a clean case has no finding.
    - C5: each result states its class: guaranteed, dependent on data, or physical.
    - C6: the hash of the preview is the hash after the accept.
    - C7: a proposal that is not current asks again only when its result differs.
    - C8: each number that the window shows comes from a query.
    - C9: the time of a full check and the growth of the log for each move stay small.
    - C10: a person places a part exactly with few taps, and one undo takes back one proposal.
    - C11: the physical test has its own record, a requirement "to verify physically" with its result.
13. **The agent (A13, A15).** The first picture for an agent is the SVG of a view (P10a), which each host can give. A
    rendered picture on the desktop host can follow. A guide for an agent comes first (P17); a server of the Model Context
    Protocol (MCP) that wraps the HTTP surface can follow.
14. **The advanced checks (A14).** After the base: an order of assembly along the six axis directions and the screw axes
    (K19), and the access of a tool as a cylinder on the screw axis (K20). No general path planner.
15. **The features from the Plasticity file.** Union and intersection (K16); the section view (R26); the drag of a face as a
    change of the value that owns the face (R29); linear and grid patterns (K21); the flat chamfer of one edge (K22); the
    snap of a body to a body (R27). The rounds and the chamfers that meet in a square corner are open, with one radius for each
    step (ADR-0288 item 7). A STEP import has no row; a 3MF export stays in row P14.
16. **No code in this record.** The record changes ADR-0126, the roadmap, the register and the index of the ADRs. Each phase
    opens its task at its start, and its ADR when it changes the Document or the contract.

## Consequences

**Good:** an agent gets numbers and checks before it gets joints, so the first product rows of the track serve each
family. One fork serves the preview, the accept, the travel and the order search. A person accepts what the preview showed.

**Bad:** the track is longer: 19 new rows, and the joints come later than in ADR-0126. The model of a move stays open until
K10 measures it, so the estimate of P11 can change. The estimates of the new rows come from a read of the code and of the
documentation of other tools, not from a measure.

**A limit:** the field `affects` names this record only. `AffectsCitationGateTests` refuses a code file that cites this
record and is not in that field. So the code of a later phase cites the ADR of its phase, or its task adds the path to
`affects` with a line of history.

**Next:** register entry R-0070 (the model of a move and the sizes of the two cases; the owner chose one entry on
2026-11-15, because the register held 14 of its 15 entries). Row K10 opens the first task after P10c.

## History

- 2026-11-15 · TASK-0394 · The record, from the answers of the owner of 2026-11-15 to A1 to A15 of the design file.
- 2026-11-15 · TASK-0394 · Shipped at v0.379.
- 2026-11-18 · TASK-0403 · Amended by ADR-0162: P0.162 and the slices R30a to R30i of the 2D views come after P10c and before K10 (the answer of the owner of 2026-11-18 to Q19).
- 2026-11-28 · TASK-0474 · ADR-0191 amends item 2: the measure of K10a decided the model of a move: a placement as data, set by `PlaceBody`.
- 2026-11-28 · TASK-0479 · ADR-0193 amends items 3 and 4: the joints of P11a, a pivot for the revolute kind, a connector on a face or a datum with its frame in the frame of its body, and the place of each child from the tree.
- 2026-12-04 · TASK-0511 · ADR-0207 amends item 12: the two hexapod robots of the owner are validation cases (the answers Q1 A to Q13 A).
- 2026-12-04 · TASK-0515 · ADR-0209 amends item 4: a connector can also be a frame from a mode and nine numbers on a mesh body.
- 2026-12-13 · TASK-0550 · ADR-0237 amends item 3: a body can have several parent joints, the first of any kind and each later
  one planar. A loop stays refused.
- 2026-12-14 · TASK-0552 · ADR-0239 amends item 5: a joint no longer declares an intended pair of the checks. A contact of its
  two bodies is no fault, and their overlap is a fault (row P11e).
- 2026-12-23 · TASK-0638 · ADR-0288 amends items 3 and 15: the calculation of motion is our own, apart from the placement by the
  joints, and the rounds are open.
- 2026-12-25 · TASK-0653 · Item 12 holds the text of the criteria C1 to C11, because the design file left (ADR-0293). Their meaning does
  not change.
