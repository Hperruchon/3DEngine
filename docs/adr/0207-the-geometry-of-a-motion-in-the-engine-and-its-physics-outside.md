---
id: 0207
title: The geometry of a motion in the engine, its physics in a free external program, and the two hexapod robots as validation cases
status: Accepted
topic: Assembly, simulation
date: 2026-12-04
supersedes: []
superseded-by: []
amends: ['0126', '0157']
amended-by: []
affects:
  - docs/CHARTER.md
  - docs/proposals/2026-12-04-queue-motion-and-fem.md
enforced-by: Engine.Tests/Governance/ObjectiveReferenceGateTests.cs
notes: Phase P0.210, TASK-0511. The owner answered "Q1-Q13 all A" on 2026-12-04. Governance only. Each row opens its own ADR when it changes the Document or the contract.
---

# ADR-0207 — The geometry of a motion in the engine, its physics in a free external program, and the two hexapod robots as validation cases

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

A planning session wrote the proposal `docs/proposals/2026-12-04-queue-motion-and-fem.md` with its questions Q1 to Q13.
The owner answered "Q1-Q13 all A" on 2026-12-04.

## Decision

1. **The engine computes the geometry and the kinematics of a motion. A free external program computes its physics
   (Q7 A).** The engine computes no force, no time, no dynamics and no stress. It writes an export file in an open
   format. A client or a host runs the free program outside the engine. Code of `Engine.*` starts no external program.
   In this sentence `Engine.*` means the engine code of `CLAUDE.md`, which "knows nothing about processes":
   `Engine.Contracts`, `Engine.Core`, `Engine.Kernel` and `Engine.Geometry.Manifold`. A client (`Engine.Cli`), a host
   (`Engine.Api.Http.Server`) and the tests (`Engine.Tests`, which start `git` and `node` today) are not engine code. This
   is the reading of the session, and the owner can change it.
   The result of the program stays outside the log (anti-objective 5). `docs/CHARTER.md` records this in objective 11,
   objective 16, the non-goal "Simulation and analysis" and anti-objective 15, with the words of items 1 to 4 of section
   "Objectives for motion simulation and FEM" of the proposal. This amends ADR-0126 item 1, which decided the earlier words.
2. **The robot files stay outside the repository (Q1 A).** A setting names their folder. A test that needs them skips when
   the folder is absent, and a skip is not evidence, so each measure goes into `docs/proposals/`.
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
8. **MuJoCo comes first (Q8 A).** The owner runs its program `simulate` by hand, because it is a binary and needs no
   Python. An optional PyBullet job on the Linux runner can follow. A download needs the approval of the owner, with a
   pinned version and a checksum.
9. **An export file has the same bytes on each platform of the pipeline (Q9 A).** Each angle comes from
   `MeasureCurve.Angle` (+ − × ÷ and sqrt), never from `Math.Atan2` (determinism rule 1), and a test proves the bytes.
10. **The static balance of a pose and the torque at a joint stay a non-goal (Q10 A)** until R37 shows a need.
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
    - the export file loads in a free program with no edit by hand, and a number proves the result;
    - a replay gives the same export bytes on each platform of the pipeline.
15. **The validation cases (amends ADR-0157 item 12).** The SIXpack and then the Spiderbot V6 are the cases of a
    mechanism with many joints and of a mesh body in an assembly. The tilting support of a light and the bookcase stay
    cases.

The proposal gives the rows of this decision: P0.209, K26, K27, P22a, K28, R36, R37, P22b, K29, K14.0 and P24.
`docs/roadmap.md` holds them with their order.

## Consequences

**Good:** A request for a solver now has a clear answer from anti-objective 15. An agent does not infer it. The robots
give one end-to-end case for a mesh body, a joint, a check and an export. A free simulator gives the physics with no
solver of our own.

**Bad:** The engine cannot show a simulated motion or a field of stress. A person must run a second program and compare
the result by hand until P24 records a run. The robot files are not in the repository, so the pipeline cannot run the real
scenario. The proof of a simulator result stays local until a free simulator runs in a job.

**Next:** P0.211 (findings C1 and C2 of the council, before the next product phase), then P0.209 (the measure of the
robots) and K26.

## History

- 2026-12-04 · TASK-0511 · The owner answered "Q1-Q13 all A". The charter and the roadmap record the answers.
