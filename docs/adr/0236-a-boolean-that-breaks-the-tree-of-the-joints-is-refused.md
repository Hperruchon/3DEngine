---
id: 0236
title: A boolean that would break the tree of the joints is refused
status: Amended
topic: Assembly, joints
date: 2026-12-13
supersedes: []
superseded-by: []
amends: ['0227']
amended-by: ['0237']
affects:
  - Engine.Core/DiagnosticCodes.cs
  - Engine.Core/Commands/JointFollow.cs
  - Engine.Core/Commands/BooleanStep.cs
  - Engine.Core/Commands/SubtractCommandHandler.cs
  - Engine.Core/Commands/AddJointCommandHandler.cs
  - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Engine.Tests/Commands/BooleanJointTests.cs
enforced-by: Engine.Tests/Commands/BooleanJointTests.cs
notes: P0.220. Finding E271 (high) and E272 (low) of the codebase review of 2026-12-13; the owner took the recommended option of Q1 on 2026-12-13.
---

# ADR-0236 — A boolean that would break the tree of the joints is refused

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0193 item 6 gives each body one parent joint and no loop of joints. `AddJoint` refuses a second parent with
`E-JOINT-PARENT-IN-USE` and a loop with `E-JOINT-LOOP`, and a rigid `AddGroup` refuses a held member with
`E-GROUP-MEMBER-HELD` (ADR-0235 item 3).

ADR-0227 item 1 (K32) gives each joint the body at the end of the chain of consumers of its two bodies, after each command. A
`Union`, an `Intersect` and a `Subtract` consume two bodies and make one body. So the follow can give the result the parent
joints of both operands, or make a joint whose parent is under its child. Finding E271 of the codebase review of 2026-12-13
showed three cases with the native backend:

- Two sliders from one side to two boards, then a union of the boards: the result was the child of two joints, and each
  `SetJointValue` moved it to the value of the last command while the other joint kept its own value.
- A rigid group of a side and two boards, then a union of the boards: the result was the child of two fixed joints.
- A slider from a base to a bracket, a fixed joint from the bracket to a pin, then a cut of the pin from the base: the joints
  became a loop, and a `SetJointValue` of the slider moved the base, which was a root.

A `Hole` and a move consume one body and make one body, so the follow keeps the tree of the joints as it was.

Finding E272 of the same review: the joints of a group have identifiers that `GeometryKeys.Derive` makes (ADR-0235 item 4),
which the log does not hold, so an `AddJoint` with such an identifier reached the bus, which threw in place of a refusal.

On 2026-12-13 the owner took the recommended option of Q1 of the review: refuse such a boolean with a code, and name the joint
to remove first.

## Decision

1. **The check of a boolean (Q1 A, amends ADR-0227 item 1).** Before the backend, `Union`, `Intersect` and `Subtract` compute
   the joints after the follow: each end of each joint goes to the end of its chain of consumers, and the two operands go to
   one body. A joint whose two ends are then one body keeps its record and places nothing, as ADR-0227 item 1 says, and the
   check skips it. The step is refused when the one body is the child of two joints, or when its parent joint has the one body
   on the chain of its parents (a loop). The check reads the joints in the order of the log (`JointTree.LogOrder`), so the
   second parent joint in that order is the joint to remove. The check is on each backend, so a refusal has the same code on
   the native backend and on the backend in memory.
2. **The code and the message.** The refusal has the new code `E-JOINT-FOLLOW-CONFLICT` in the namespace `JOINT`. Its message
   names the joint to remove first and, for two parents, the other joint. A joint of a group is named with its group, so the
   person can remove the group with `RemoveGroup` (ADR-0235 item 6) or the joint with `RemoveJoint`.
3. **An identifier of a joint (finding E272).** `AddJoint` refuses with `E-JOINT-ID-IN-USE` an identifier that the log holds
   or that a joint of the Document has.

## Alternatives considered

- **Leave the joint on its old body (Q1 B).** The boolean applies, and each joint that would break the rule keeps the
  consumed body, where it places nothing. The joints stay a tree, but a joint that the person made stops working with no
  refusal.
- **Wait for P11d2 (Q1 C).** P11d2 permits several parents of a body, and only a loop is refused now. Two joints of different
  values on one body still disagree until P11d2 decides how several parents place a body.

## Consequences

**Good:** the follow cannot give the Document a tree of joints that `AddJoint` would refuse, so each joint gives one place to
its child and a root does not move. The person sees which joint to remove. A confused agent that reuses the identifier of a
joint of a group gets a refusal, not a fault of the bus.

**Bad:** a union of two members of a rigid group needs a `RemoveGroup` first, so the group goes and the result has no joint
of the group. A cut of a pin that a joint holds needs a `RemoveJoint` first. The consequence of ADR-0235 about a member whose
body a boolean consumed into the body of another member now applies only to a group that is not rigid.

**Next:** P11d2 decides several parents of a body. If it permits them, it amends item 1 for the case of two parents, and the
check of a loop stays.

## History

- 2026-12-13 · TASK-0549 · Accepted: the answer Q1 A of the owner of 2026-12-13 to the codebase review of 2026-12-13. Amends
  ADR-0227 item 1. Corrects findings E271 and E272.
- 2026-12-13 · TASK-0550 · Amended by ADR-0237 item 1: a result whose later parent joint is planar is taken. A later parent
  joint of another kind and a loop stay refused.
