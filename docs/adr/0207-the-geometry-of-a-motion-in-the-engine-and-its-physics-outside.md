---
id: 0207
title: The geometry and the physics of a motion, and the two hexapod robots as validation cases
status: Amended
topic: Assembly, simulation
date: 2026-12-04
supersedes: []
superseded-by: []
amends: ['0126', '0157']
amended-by: ['0288', '0600']
affects:
  - docs/CHARTER.md
enforced-by: Design.Tests/Governance/ObjectiveReferenceGateTests.cs
notes: Phase P0.210, TASK-0511. The owner answered "Q1-Q13 all A" on 2026-12-04. Governance only. Each row opens its own ADR when it changes the Document or the contract.
---

# ADR-0207 — The geometry and the physics of a motion, and the two hexapod robots as validation cases

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the owner asked if the application can make the parts of two hexapod robots, assemble them with the
correct joints, and simulate or test their motion. The robots are the Spiderbot V6 and the SIXpack. Their STL files are
in the folder of the owner and not in the repository. The owner then asked how to write the next objectives for a
simulation of an assembly in motion, and maybe for the finite element method (FEM).

The charter did not give a clear answer:

- Objective 11 names "the geometric checks of their motion", but it does not say if "motion" includes forces and time.
- Objective 16 calls simulation a long-term ambition, and it gives no path to it.
- Anti-objective 15 names fluid dynamics, a mesh generator and molecular dynamics. It does not name the dynamics of
  rigid bodies or finite elements. An agent must infer them, and a rule that an agent must infer is a rule that an agent
  will break. Read literally, "No mesh generator" also refuses the tessellation that exists today.
- The engine knows nothing about processes (`CLAUDE.md`), so it cannot start a simulator.

A planning session wrote the proposal `e4ded768:docs/proposals/2026-12-04-queue-motion-and-fem.md` with its questions Q1 to Q13.
The owner answered "Q1-Q13 all A" on 2026-12-04.

## Decision

1. **We write the geometry, the kinematics and the physics of a motion ourselves (ADR-0288 item 4).** Until 2026-12-23 this item
   gave the physics to a free external program (Q7 A), and the name of this file still says so. No other program calculates a
   result of a simulation in the app. Until the first package of motion ships, the engine computes no force, no time, no dynamics
   and no stress. The engine still writes an export file in an open format, for a person or another program. Code of `Design.*`
   starts no external program.
   In this sentence `Design.*` means the engine code of `CLAUDE.md`, which "knows nothing about processes":
   `Design.Contracts`, `Design.Core`, `Design.Kernel` and `Design.Geometry.Manifold`. A client (`Design.Cli`), a host
   (`Design.Api.Http.Server`) and the tests (`Design.Tests`, which start `git` and `node` today) are not engine code. This
   is the reading of the session, and the owner can change it.
   The result of a simulation stays outside the log (promise 1 of `docs/CHARTER.md`). The first package of motion and the first
   package of strength each write their own decision before their code. This amends ADR-0126 item 1.
2. **The robot files stay outside the repository (Q1 A).** A setting names their folder. A test that needs them skips when
   the folder is absent, and a skip is not evidence, so each measure goes into the ledger entry of its task.
3. **The SIXpack is the first case (Q2 A).** It has 12 joints, and its STEP files give the exact axes of the holes. The
   Spiderbot V6 follows after R37.
4. **A connector on a mesh body is a frame in the frame of the body (Q3 A).** `AddJoint` and `PlaceByConnectors` take it
   as numbers: an origin, a normal and a point for the direction U, or three points on the rim of a hole. The engine
   computes the centre and the normal of the circle with + − × ÷ and sqrt only, and the command records the input
   numbers and no angle. The frame follows each `PlaceBody` with no new record. No face is fitted to the triangles
   (anti-objective 9). The ADR of K26 gives the fields, the zero of the angle and the flip of ADR-0193 item 3.
5. **The order inside K24 (Q4 A) is overtaken.** K24 shipped the tree of boxes and the join of tiles together at v0.492
   (ADR-0206), before the answer. A closed mesh body takes the same path. The measure of P0.209 checks the robot parts. The
   session proposes a new row only if a pair of the robots stays above the limit, and the owner decides it.
6. **A sequence of poses uses the preview of a proposal first (Q5 A).** Step 1 of K28 adds no engine code. An agent sends
   one proposal of `SetJointValue` commands for each pose to the fork preview (ADR-0185) and reads the checks. Step 2 adds
   the query `CheckPoses` only if the measure of step 1 shows that step 1 is too slow. Each result says that it checks the
   poses and not the path between two poses.
7. **R24, P12 and P13 come after R37 (Q6 A).** The lamp case of K10b stays a regression test.
8. **A free program checks our numbers, only in our tests (ADR-0288 item 4).** MuJoCo checks the motion (Q8 A), CalculiX the
   strength of a part, and KiCad the electric board. ADR-0600 gives their pinned versions, their checksums and the rules of a run. The
   owner permitted these three versions on 2026-12-24. Another program or another version needs his approval.
9. **An export file has the same bytes on each platform of the pipeline (Q9 A).** Each angle comes from
   `MeasureCurve.Angle` (+ − × ÷ and sqrt), never from `Math.Atan2` (determinism rule 1), and a test proves the bytes.
10. **The static balance of a pose and the torque at a joint are open (ADR-0288 item 4).** Our own calculation of motion gives them.
    Until 2026-12-23 they were a non-goal (Q10 A).
11. **Objective 13 (very large scenes) and track V stay directions with no new row (Q11 A).** The roadmap says so.
12. **The legs of the Spiderbot are serial chains, and the owner gives mirrored STL files for the legs of the other side
    (Q12 A).** No command adds a reflection (ADR-0191 item 1). If a leg holds a closed linkage, the case stops and the
    owner decides, because P11 refuses a loop.
13. **The servos enter the case as native boxes of the size of their datasheet, with the role "context" (Q13 A),** so
    that the checks see them.
14. **A row of motion or of load is done when each of these conditions holds** (item 7 of the same section of the
    proposal). Item 7 had no question number, and the session took the answer "all A" to cover it:
    - an agent does the scenario with commands and queries only;
    - each result states its class (ADR-0157 item 7);
    - for a row of an export, the export file loads in a free program with no edit by hand, and a number proves the result;
    - for a row of our own calculation, the cases with a known answer pass, and a free program checks the numbers in our tests
      (ADR-0288 item 4);
    - a replay gives the same export bytes on each platform of the pipeline.
15. **The validation cases (amends ADR-0157 item 12).** The SIXpack and then the Spiderbot V6 are the cases of a
    mechanism with many joints and of a mesh body in an assembly. The tilting support of a light and the bookcase stay
    cases.

The proposal gives the rows of this decision: P0.209, K26, K27, P22a, K28, R36, R37, P22b, K29, K14.0 and P24.
`docs/roadmap.md` holds them with their order.

## Consequences

**Good:** The robots give one end-to-end case for a mesh body, a joint, a check and an export. The physics is our own, so a
licence does not stop the work.

**Bad:** Our own physics is a large work (ADR-0288). Until its first package ships, the engine cannot show a simulated motion or a
field of stress. The robot files are not in the repository, so the pipeline cannot run the real scenario.

**Next:** P0.211 (findings C1 and C2 of the council, before the next product phase), then P0.209 (the measure of the
robots) and K26.

## History

- 2026-12-04 · TASK-0511 · The owner answered "Q1-Q13 all A". The charter and the roadmap record the answers.
- 2026-12-23 · TASK-0638 · ADR-0288 amends items 1, 8, 10 and 14: we write the physics ourselves, and a free program only checks
  our numbers in our tests (the answers of the owner to questions 50 and 66). The title changes with item 1.
- 2026-12-24 · TASK-1200 · ADR-0600 amends item 8: it names the three programs and their pins.
- 2026-12-25 · TASK-0653 · Item 2 names the ledger, because the folder of the proposals left (ADR-0293).
