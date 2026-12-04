# The queue, the robots, and the objectives for motion simulation and FEM

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

- Date: 2026-12-04. The owner asked in the chat to "check the queued list of work and how to formulate next objectives to
  be able to simulate assembly with motion or maybe fem", and answered Q3 A: the two hexapod robots of the owner
  (Spiderbot V6 and SIXpack) become the test case after K24. TASK-0509 (P0.208) holds this file.
- State of the repository: `origin/main` at v0.489 (`8828a72e`).
- Method: three independent planning agents (product first, charter first, risk first) wrote a proposal each. A judge
  agent scored them, checked in the files each claim on which they disagreed, and wrote this merged plan.
- Status: for decision. Each sentence for `docs/CHARTER.md` is a proposal: nothing in the charter changes without the
  owner. The roadmap holds the four rows of Q3 A (K24 also for mesh bodies, and the new rows K26, K28 and P22a) and the order of
  2026-12-04. The other rows of the table "New rows" wait for the answers to the questions below.
- FEM is the finite element method. URDF is the Unified Robot Description Format, an XML file of links and joints.

## The judgement of the three proposals

The judge scored the three proposals from 1 (weak) to 5 (strong). The judge read main at 8828a72e on 2026-12-04 and wrote no file.

| Proposal | Charter agreement | Smallest useful slices | Evidence | Main defect that the judge found |
|---|---|---|---|---|
| Product first | 4 | 3 | 4 | The rows `CreateMeshDatum` and K29 conflict with records. A datum does not follow a `PlaceBody` (ADR-0193, section "Bad"). The proposal calls the bound "per pair", but the code adds the work of all pairs. |
| Charter first | 5 | 3 | 5 | Its rows are large (2–3 evenings each). It found the 20-objective gate and the gap in the literal text of anti-objective 15. |
| Risk first | 3 | 5 | 4 | A twenty-first objective breaks the gate. The id P0.208 is already in use by TASK-0509. It names `bracket.stl` only, but `testdata/stl/` holds `bracket.stl` and `bracket-damaged.stl`. |

The proposals disagreed on these claims. The judge checked each one in the files:

- **The bound is a sum over all pairs of one check.** `CheckInterferenceQueryHandler.cs` adds `parts[i].Pieces * parts[j].Pieces` for each pair and then compares the sum with `WorkLimit = 100_000`. A full SIXpack has about 17 bodies and 136 pairs. Body × LegUPart alone is 8,196 × 2,344 = 19,211,424 products for one leg, and about 115 million for six legs. The risk-first proposal is correct.
- **A box tree does not remove the exact boolean.** When the boxes of a pair share a volume, `Check` calls `PlanarBoolean.Intersect` (line 162). The risk-first proposal is correct.
- **A twenty-first objective is not possible without a gate change.** `ObjectiveReferenceGateTests.The_Charter_Numbers_Each_Objective_From_1_To_20` reads the section "The twenty objectives". The charter-first proposal is correct.
- **The connector form.** `JointConnector(DatumReference? Face, Guid? DatumId, DatumFrame Frame)` keeps its frame in the frame of the body. `AddJoint` reads the frame one time, so the frame follows each placement (ADR-0193 item 2). A datum does not follow a `PlaceBody` (ADR-0193, section "Bad"). So a connector frame that `AddJoint` takes as numbers is simpler than a datum on a mesh body. Its record shape does not change, but the meaning of the field changes, so its ADR comes in the same commit. ADR-0157 item 4 also needs an amendment.
- **The review gate on main still applies.** `CLAUDE.md` on main says that a review is due after more than four product milestones. The last ledger entry says "2 product milestones and 5 entries" since v0.484. So TASK-0509 must merge first. The charter-first proposal is correct.
- **`CheckTravel` refuses each Document that holds a mesh body.** It calls `MeasureTarget.SolidOf` also for each body that does not move. `CheckEnvelope` also refuses a mesh body.
- **The free row ids.** Main has no K26 to K30, P22 to P24, R36, R37 or P0.209 to P0.210. P21 and K25 are shipped. TASK-0509 holds `phase: P0.208`.

## The queue today

| Row | Decision | Reason |
|---|---|---|
| TASK-0509 (P0.208) | Keep, first | It records Q1 A, Q2 A and Q3 A. Without its new review rule, the review gate stops the third product milestone after the next one. Its write set forbids `docs/CHARTER.md`, so a separate row changes the charter. |
| P0.207 | Keep, window lane | The owner ordered it (roadmap.md:1287). It changes only the layout test (R-0079, due 2027-05-25). It does not block the engine lanes. |
| K24 | Keep and split it into K24a and K24b | The owner chose "Join tiles + box tree" on 2026-11-30, and on 2026-12-04 the owner asked for the box tree also for mesh bodies. The tree helps each body. The tile join helps only bodies that booleans made. |
| K12 (umbrella) | Merge into K24b | K12a and K12b are shipped. Only the travel of the lamp case is open, and it waits for the bound. |
| R34, R35 | Keep, phone lane | They are independent. They need the owner at the phone. |
| R24 | Postpone until after R37 | The robots become the test case after K24 (Q3 A). The lamp case stays a regression test (`LampSupportCaseTests`). See Q6 for the alternative. |
| P12 | Postpone until after R24 | A mesh body takes no edit (ADR-0083 item 4), so P12 gives nothing to the robots. |
| P13 | Postpone | The export takes a density as a parameter. P13 comes before the record of an external run (P24). |
| K14 | Keep. Change its text after P0.210 | Its method must follow the new anti-objective 15. A row K14.0 (an ADR only) decides it after R37. |
| P18 | Postpone | A fixed joint already holds a cover or a pin on its part. |
| P20, K21 | Postpone | Six `ImportStl` commands of one asset give six bodies (`ImportStlCommandHandler.cs`, code read, not run). Instances save memory and block nothing. |
| P19, K18, K20, R28 | Postpone | They serve the furniture case and the screws, not a hexapod. |
| K22, R29, P8b | No change | Each waits for its own decision (ADR-0157 item 11). |
| Objective 13, track V | No change now | About 100,000 triangles is not a very large scene. Q11 asks the owner. |
| Close | None | The judge found no pending row that is false or done. |

## Proposed order

The order uses three lanes: engine check, joints and export, and window or phone. Fetch main before each merge. Take the next free ADR number at the merge (ADR-0205 is in use on the phone branch).

1. **P0.208 (TASK-0509).** Merge the record of Q1 A to Q3 A and the new review rule. Every later row needs it.
2. **P0.207**, window lane, at the same time as rows 3 to 5.
3. **P0.209, the measure of the robots.** No change to `Engine.*`. It decides the rest. Do SIXpack first. Stop rule: if more than 20 % of the files do not close a solid, ask the owner for a re-export, because anti-objective 13 forbids shape healing.
4. **K24a, the box tree with a running count**, engine-check lane. It works on the pieces of a solid and on the triangles of a mesh. Stop rule: if crossbar × knob of the lamp is not below 1 s (9.2 s today), stop and ask the owner.
5. **K26, a connector on a mesh body**, joints lane, at the same time as K24a. The two write sets do not meet. No joint can hold an STL part before this row.
6. **P0.210, the charter record.** It has no code and the owner must accept each sentence. Only P22 and K14.0 wait for it.
7. **K24b, the tile join and the lamp bound.** Build the join only if a lamp pair is still above the bound after K24a. Otherwise, close K24b with the measure only. This also closes the lamp travel of K12.
8. **K27, the class of a mesh pair without the exact boolean.** It removes the wall of about 130 µs for each product on overlapping mesh pairs, as for a pin in its hole.
9. **P22a, the kinematic URDF export.** It needs K26 and P0.210. Its acceptance is a number: in a free simulator, the pose of each link equals the engine pose within 1e-6 m at ten joint values.
10. **K28, a sequence of poses on a preview copy.** It needs K26 and K27. Step 1 uses the existing fork preview (the owner's wording). Step 2 adds a query `CheckPoses` only if the measure of step 1 is too slow.
11. **R36, the mesh tools in the window.** It needs K26. It gives Turn and Snap for a mesh body, a datum from three picked points, and the turn handle on a mesh child.
12. **R37, the SIXpack scenario from start to end.** It needs K28, P22a and R36. After it comes the Spiderbot V6, then P22b (mass), K29 (travel and envelope of a mesh, only if R37 shows the need), K14.0 and R24.

Sunday is 2026-12-06. A realistic result by Sunday is rows 1 to 5, and row 6 if the owner answers. The total for rows 3 to 12 is about 14 to 20 evenings. These estimates come from similar rows, not from a measure.

## New rows

| Id | Text | Evenings | After | ADR needed |
|---|---|---|---|---|
| P0.209 | The measure of the two robots. A probe in `Engine.Tests` reads a folder of STL files that a setting names. For each file it records: the triangles, the box, the shell count, closed or refused (`E-MESH-UNSUPPORTED`), the time and the memory of the exact solid, and the frame of the part. For each robot it records the products of each pair and the result of one full check (`E-CHECK-WORK-LIMIT` or a class). It makes six bodies from one asset with `ImportStl`. The files stay outside the repository unless Q1 permits a copy. The test skips when the folder is absent. A skip is not evidence, so the numbers go into `docs/proposals/`. This is not a product milestone. | 1 | P0.208 | No |
| K24a | Owner row (2) of 2026-12-04: the box tree of the pair check. The tree covers the pieces of each body: the pieces of a solid, or the triangles of a mesh body. It is built in a fixed order. The gap search and the overlap search test only the pairs whose boxes can give a better result. The bound becomes a count of the tests done, and the check stops at the limit with `E-CHECK-WORK-LIMIT`. A count gives the same result on each platform, and no time decides a result. A test compares the old search and the new search on the scenes of K11. A measure on the lamp case (K10b) and on SIXpack (P0.209) sets the limit. The ADR amends ADR-0182 item 8 and ADR-0188 item 8. `CheckTravel` and the preview use the same tree. | 2–3 | P0.209 | Yes |
| K24b | The tile join, then the lamp bound. Build the join only if a lamp pair is still above the bound after K24a. The check merges the convex pieces of a face that share an edge, in a copy. A test shows the same gap and the same overlap volume as the original pieces. Acceptance: `LampSupportCaseTests` gives the class of each of the 21 pairs, and the travel of the lamp pivot runs (K12). If K24a is sufficient, the row closes with the measure and no code. | 1–2 | K24a | Yes, only if it adds code |
| K26 | Owner row (1) of 2026-12-04: a connector on a mesh body. `AddJoint` and `PlaceByConnectors` take a third form of a connector: a frame in the frame of the body. The frame is either an origin, a normal and a point for the direction U, or three points on the rim of a hole. From the three points the engine computes the centre and the normal of the circle with + − × ÷ and sqrt only. The command records the input numbers and no angle. `JointConnector` keeps `Face` and `DatumId` null and holds the frame, so the frame follows each `PlaceBody`. No face is fitted to the triangles (anti-objective 9), and `GetFaces` still refuses a mesh body. The ADR names the zero of the angle and the flip of ADR-0193 item 3 for a pin through two parts. First test: a leg in assembled coordinates at value zero keeps each placement with the same bits. The ADR amends ADR-0193 item 2, ADR-0157 item 4 and ADR-0083 item 4. | 2 | P0.209 (beside K24a) | Yes, in the same commit (new meaning of a field) |
| P0.210 | The charter record for motion and external simulation. It holds the wording of section "Objectives for motion simulation and FEM" that the owner accepts. It also amends ADR-0157 item 12, so the two hexapods become validation cases. No code. | 1 | P0.208 and the owner's answer | Yes |
| K27 | The class of a mesh pair without the exact boolean. When the boxes of a pair share a volume and one body is a mesh, the class comes from exact crossings of triangles (rational numbers over a box tree) and one point-inside test for nesting. A mesh pair gets no overlap volume, and the result says so (`meshOnly` stays true). The bound is a count of tests. A differential test compares the class with `PlanarBoolean.Intersect` on `testdata/stl/bracket.stl` and on small closed meshes. Measure: SIXpack Body × LegUPart. | 2 | K24a | Yes (amends ADR-0182 items 8 and 10) |
| P22a | Owner row (4) of 2026-12-04: the URDF export, kinematic first. It writes one link for each live body that a joint holds and for the root. Each link has an STL mesh in the frame of its body with a scale of 0.001. Each joint is fixed, revolute (with limits), continuous (with no limits) or prismatic. The origins and the axes come from the connector frames. Each angle comes from `MeasureCurve.Angle` (+ − × ÷ and sqrt), and the export never calls `Math.Atan2` (determinism rule 1). The file never enters a command, an event, the Document or the log (anti-objective 5). The engine starts no simulator. Each surface gets it: the command line, HTTP and the desktop. Acceptance: in a free simulator the pose of each link equals the engine pose within 1e-6 m at ten joint values, and a replay gives the same export bytes on each platform of the pipeline. | 2 | K26, P0.210 | Yes |
| K28 | Owner row (3) of 2026-12-04: a sequence of poses on a preview copy, with an interference check at each pose. Step 1, with no new engine code: an agent sends one proposal of `SetJointValue` commands for each pose to the fork preview (ADR-0185), and reads the checks that change state. Record the time of one pose and of 20 poses in a guide section of `docs/guides/agent-loop.md`. Step 2, only if step 1 is too slow: the query `CheckPoses` takes a list of poses (a joint, then a cosine and a sine, or a distance). It places the bodies in memory with `JointTree`, as `CheckTravel` does, and it exempts the joint pairs. It gives the first pose with an overlap. It writes nothing (anti-objective 3). The result says that it checks the poses only, and not the path between two poses. The client converts the degrees of a gait table (determinism rule 2). | 1–3 | K26, K27 | Step 2 only |
| R36 | The mesh tools of the window. "Turn" and "Snap" for a mesh body that no joint holds, with one `PlaceBody` each (today `DesktopUi.Place.cs:22` excludes a mesh body). "Connector from 3 points" picks three points on the triangles and sends one K26 connector. The turn handle of R23 works on a joint whose child is a mesh body. | 2 | K26 | Yes |
| R37 | The SIXpack scenario from start to end. With commands only, an agent imports the STL files and places them. It adds the 12 joints and checks a gait from the firmware table with K28. It proposes a change, and the person accepts it. Then it exports the URDF of P22a. A person or a client script runs the free simulator outside the engine. The result of the simulator is a note in the task until P24 exists. The criteria C1 to C11 apply where they fit. Each gap that the scenario finds gets its own row. | 1–2 | K28, P22a, R36 | No |
| P22b | Mass in the export. `GetMassProperties` takes a closed mesh body: the volume, the centre and the six numbers of the inertia for a density of one, with + − × ÷ only. The result says "exact for the mesh only". The export takes a density parameter and writes an inertial element for each link. Build it only after the first simulator run shows that the simulator needs it. | 1–2 | P22a, R37 | Yes (amends ADR-0180) |
| K29 | `CheckTravel` and `CheckEnvelope` take a closed mesh body that moves or that does not move, with the pair check of K24a and K27. Build it only if R37 shows that the travel of one joint is necessary beside K28. | 1–2 | R37 | Yes (amends ADR-0195 and ADR-0201) |
| K14.0 | The ADR of the load check, with no code. It decides the method under the new anti-objective 15. Stage 1 is a closed formula for one section of a part. Stage 2 is an export of the load case for a free external FEM program. The export holds the STEP or STL file, the fixed faces and the loaded faces by identity, and the force. The result gets the class "depends on data" (ADR-0157 item 7). | 1 | P0.210, R37 | Yes |
| P24 | The record of a run of an external program. A command records the name and the version of the program, the SHA-256 of its input and of its result in the asset store (ADR-0044), and the requirement of P13 that the run answers, with a status. A client runs the program, and the engine starts no process. | to estimate | P13, R37 | Yes |

## Objectives for motion simulation and FEM

Each item is a **proposal for the owner**. Nothing in `docs/CHARTER.md` changes without the owner. Row P0.210 records the accepted text. A row needs no charter change when only ADR amendments are necessary: K24a, K26, K27 and K28 are already inside objective 11 ("the geometric checks of their motion") and ADR-0157 item 6 ("A check accepts a mesh body").

1. **Objective 11 (CHARTER.md:78-80).** Proposal: keep the text, and add at the end: "A body of an assembly is a native body or a mesh body of a file. A check of motion covers the travel of one joint and a sequence of poses of many joints. The engine computes no force and no time (the decision of the owner of 2026-12-04)."
   - Reason: this is a clarification. It stops a later reading of "motion" as "dynamics".
   - Recommended: A, accept.

2. **Objective 16 (CHARTER.md:89-90).** Proposal: replace it with: "16. Simulation is a long-term ambition. Examples are airflow over a car and molecular data. The engine computes no dynamics and no stress. It exports a mechanism or the load case of a part in an open format, and a free external program computes the result. That result stays outside the log (anti-objective 5). The first export gives the bodies and the joints of an assembly to a simulator of rigid bodies. A load check of a printed part follows the assembly work (ADR-0126)."
   - Reason: this gives the export its objective. It does not add a twenty-first objective, because the gate requires 20 objectives (`ObjectiveReferenceGateTests.cs`). It also gives the track rule of CHARTER.md:280-281 its track: P22a, P22b and K14.0.
   - Recommended: A, replace objective 16. Option B is a new, twenty-first objective, which also changes the gate and the heading "The twenty objectives".

3. **Anti-objective 15 (CHARTER.md:250-252).** Proposal: replace it with: "15. **No solver for fluid dynamics. No solver for the dynamics of rigid bodies or of contact. No solver for finite elements. No mesh generator for analysis. No engine for molecular dynamics.** Each one is the work of many hundreds of people, and each one exists as free software. A tessellation for the display or for an STL export is not a mesh generator for analysis. A small program of our own that teaches a method is correct. A program of our own that the engine depends on is not. Code of `Engine.*` starts no external program. The engine writes an export file, and a client or a host runs the free program."
   - Reason 1: the current text names neither rigid bodies nor finite elements. An agent must infer them, and a rule that an agent must infer is a rule that an agent will break.
   - Reason 2: "a program that the engine depends on" must say "of our own", because the engine depends on Manifold (CHARTER.md:150).
   - Reason 3: "No mesh generator" read literally conflicts with the tessellation that exists today.
   - Reason 4: `CLAUDE.md` already says that engine code knows nothing about processes.
   - Recommended: A, with the sentence "Code of `Engine.*` starts no external program". Option B leaves out that sentence, so a later ADR can put a solver behind a capability.

4. **Non-goal "Simulation and analysis" (CHARTER.md:184).** Proposal: replace the line with: "- Simulation and analysis in the engine, other than the geometric checks, the poses of a motion and the load check of ADR-0126. An export file for an external program is not a simulation." Add these lines, one item on each line:
   - "- A solver for a closed loop of joints."
   - "- A record in the Document of a run of an external program." (Row P24 removes this line when it starts.)
   - "- The result of an external program in the view: a played motion or a field on a body."
   - "- The static balance of a pose and the torque at a joint." (Q10 can move this to objective 11.)
   - Reason: a hexapod on the ground closes loops through the ground, and the engine has a tree only (ADR-0157 item 3).
   - Recommended: A, accept.

5. **Anti-objective 5 (CHARTER.md:214-216).** No change now. With row P24, add: "The reference holds the name and the version of the program, and the SHA-256 of its input and of its result. A replay does not need the bytes of the result."
   - Recommended: postpone to P24.

6. **Anti-objective 16 (CHARTER.md:256-258).** The text and the pipeline do not agree. The text names x64 and arm64 for each desktop system. The matrix of `ci.yml` is `[ubuntu-latest, windows-latest, macos-latest]`. The judge did not verify the architecture of each runner. Proposal: add "The pipeline proves the property on win-x64, linux-x64, osx-arm64 and android-arm64. No runner proves the other pairs now."
   - This is not part of the motion work.
   - Recommended: A, add the sentence. Option B adds runners.

7. **A rule of acceptance for each motion row and FEM row.** Put it in the roadmap preamble or in the ADR of P22a, not in the charter. Proposal: "A row of motion or of load is done when each of these conditions holds:
   - an agent does the scenario with commands and queries only;
   - each result states its class (ADR-0157 item 7);
   - the exported file loads in a free tool with no edit by hand, and a number proves the result;
   - a replay gives the same export bytes on each platform of the pipeline."
   - Recommended: A, accept.

## External programs

The judge made no web request and installed no program. The engine starts no program, and a client or the owner runs each one. So a GPL program does not change the MIT licence of the repository (`LICENSE`). This is a reading of the panel, not legal advice. Download a program only with the owner's approval, with a pinned version and checksum.

| Program | Use | Exchange format | Licence | Verified or assumed |
|---|---|---|---|---|
| MuJoCo (`simulate` viewer) | Rigid-body dynamics of the gait. A binary exists, so it needs no Python. | URDF in; MJCF later (MJCF takes a quaternion) | Apache-2.0 | One panel member read the MJCF mesh attributes `file`, `scale` and `maxhullvert` on the MuJoCo XML reference. The URDF import and the licence are assumed. |
| PyBullet / Bullet | Second simulator for the acceptance test. Possible optional CI job on Linux. | URDF + STL | zlib | Assumed. It needs Python, and the owner's computer has none. |
| Gazebo Sim | Alternative simulator | SDFormat; URDF by conversion | Apache-2.0 | Assumed. Weak on Windows (assumed). |
| Drake | Alternative simulator | URDF, SDFormat | BSD-3-Clause | Assumed |
| Webots | Alternative simulator | URDF via urdf2webots (Python) | Apache-2.0 | Assumed |
| FreeCAD (or another free CAD program) | The owner reads the exact hole axes in the SIXpack STEP files, and gives them as K26 numbers | STEP read only, outside the engine | LGPL | Assumed |
| Gmsh | Volume mesh for FEM, from STEP or a closed STL | STEP/STL in; `.msh` or Abaqus `.inp` out | GPL-2.0-or-later | One panel member verified the licence on gmsh.info on 2026-12-04. The judge did not verify it. The `.inp` output is assumed. |
| CalculiX | Static linear FEM solve | `.inp` in; `.frd` and `.dat` out | GPL-2.0 | Assumed |
| Elmer | Alternative FEM solver | Gmsh mesh via ElmerGrid | GPL / LGPL | Assumed |
| FEniCSx | Alternative FEM solver | Gmsh mesh via gmshio | LGPL-3.0 | Assumed. It needs Python. |
| ParaView | View of an FEM result | `.frd` via a converter, VTK | BSD-3-Clause | Assumed |

These parts of the engine are verified:
- The engine writes STL (`Engine.Core/Export/StlExport.cs`) and STEP AP214 for a native body (ADR-0070).
- The STEP export refuses a mesh body (`StepExport.cs`).
- A Document is in millimetres (ADR-0083).

## Risks

1. **The robot files do not close a solid.** The pair check refuses an open mesh and a mesh whose shells share a volume. Anti-objective 13 forbids repair. P0.209 measures this first. The fallback is a re-export by the owner, or the kinematic model only (K26 and P22a work without the check).
2. **The bound is a sum over the whole check.** A full SIXpack holds about 136 pairs. Even after K24a, one check of all bodies can stay above the limit. The limit must come from a measure (P0.209, K24a), never from a time (anti-objective 16).
3. **The exact boolean on overlapping mesh pairs.** It costs about 130 µs for each product (K24 proposal, not read by the judge). The box tree does not change it. K27 removes it for a mesh pair. Until K27, a pin in its hole can stay at the bound unless a joint declares the pair.
4. **The zero of a joint and the flip.** ADR-0193 item 3 flips the child connector. A pin through two parts has normals in the same direction. The ADR of K26 must name the zero of the angle and the direction U, or a gait does not repeat.
5. **CheckTravel and CheckEnvelope refuse each Document that holds a mesh body.** K28 must not depend on them. Otherwise the robot path silently becomes "no travel check".
6. **Poses are not a path.** K28 can pass while two legs cross between two poses. Each result must say so. K29 or a later slice adds the sampled path with the margin of ADR-0126 item 4.
7. **A fork for each pose is slow.** A fork replays the whole log and reads the STL assets each time. Step 1 of K28 measures this before step 2 adds code.
8. **The licence of the robot files.** They are probably designs of other people. Without permission they cannot go into an MIT repository, so CI cannot run the real scenario. A test that skips is not evidence.
9. **Mirror images.** A placement has no reflection (ADR-0191 item 1). If the Spiderbot left legs are mirror images of the one STL, they need mirrored files or a new command.
10. **Closed linkages.** If a leg is driven by a rod, the joints close a loop, and P11 refuses a loop. The panel inferred serial legs from the part names only.
11. **Simulator differences.** A simulator takes the convex hull of a mesh for contact, so a hull can fill a pin hole. Its contact is not the contact of K28. Without P22b a dynamic run has no correct mass.
12. **Scope creep toward dynamics.** Static balance and joint torque are near analysis. Without the owner's answer to Q10 they stay a non-goal.
13. **Parallel lanes.** Two sessions took the same numbers before. TASK-0508 and ADR-0205 are on the phone branch. The ids in this plan are provisional. Fetch main before each merge.
14. **The register.** It holds 11 of 15 entries. Put the open questions of this plan into rows and ADRs where possible, not into new entries.
15. **What the judge did not verify:**
    - the robot files, their counts and their licences;
    - the content of the branch k24-proposal;
    - the architecture of each CI runner;
    - each fact about an external program;
    - the behaviour of the window and the phone with about 100,000 triangles;
    - that `AddJoint` and `SetJointValue` accept a mesh body once a connector exists.

## Questions for the owner

Q1. Where are the robot files, and can they go into the repository?
- A (recommended): keep them outside the repository. A setting names the folder, and the measures go into `docs/proposals/`.
- B: put them in `testdata/` with their licence text in `THIRD-PARTY-NOTICES.md`, only if their licence permits a copy.

Q2. Which robot is the first case?
- A (recommended): SIXpack. It has 12 joints, Body has 8,196 triangles, and its STEP files give the exact hole axes.
- B: Spiderbot V6 first.
- C: both at the same time.

Q3. What form does a connector on a mesh body take (K26)?
- A (recommended): a frame in the frame of the body, given to `AddJoint` as numbers or as three points on a hole rim. It follows each `PlaceBody` with no new record.
- B: a named datum on a mesh body (`CreateDatum` changes). This changes more, and the ADR must decide that the datum follows its body, because a datum does not follow a `PlaceBody` today.
- C: an automatic fit of a cylinder. Not recommended: anti-objective 9 refuses it.

Q4. What is the order inside K24?
- A (recommended): K24a first. It is the box tree for solids and meshes, with a running count as the bound. Then K24b, the tile join, only if a lamp pair is still above the bound.
- B: build both as one row, as chosen on 2026-11-30.

Q5. How does the sequence of poses work (K28)?
- A (recommended): step 1 uses the fork preview with one proposal for each pose, as you wrote. Step 2 adds the query `CheckPoses` only if the measure shows that it is too slow.
- B: build `CheckPoses` now.
- C: a gait as a record of the Document, with its own ADR.

Q6. What happens to the lamp end point R24?
- A (recommended): postpone R24, P12 and P13 until after R37. K24b closes the lamp checks, and the lamp stays a regression test.
- B: trim R24 to the travel, the envelope and one proposal, 1 evening after K24b, and move the physical load result to P13.

Q7. Do you accept the charter wording of section "Objectives for motion simulation and FEM", items 1 to 4?
- A (recommended): all items as written, with the sentence "Code of `Engine.*` starts no external program" in anti-objective 15.
- B: all items, but without that sentence.
- C: change some items (name which).
- D: none now.

Q8. Which simulator comes first?
- A (recommended): MuJoCo `simulate` by hand. It is a binary and needs no Python. Then an optional PyBullet job on the Linux runner.
- B: PyBullet first. It needs Python on your computer.
- C: another program.

Q9. Must an export file have the same bytes on each platform?
- A (recommended): yes. The angles come from `MeasureCurve.Angle`, and a test proves it.
- B: no. An export is outside the replay.

Q10. Are the static balance of a pose and the static torque at a joint a geometric check of objective 11?
- A (recommended): not now. They stay a non-goal until R37 shows a need.
- B: yes. Add "The static balance of a pose is a geometric check" to objective 11, and add a row after K28.

Q11. Do objective 13 (very large scenes) and track V stay as directions with no row?
- A (recommended): yes, and the roadmap says so in one sentence.
- B: add a row now.

Q12. Are the Spiderbot legs mirror images, and are all legs serial chains?
- A: they are serial, and you give mirrored STL files.
- B: they are serial, and a new import with a reflection is needed (a new command and an ADR).
- C: a leg holds a closed linkage. This needs a new design, because P11 refuses a loop.

Q13. Do the servos enter the case as native boxes of the datasheet size, so that the checks see them?
- A (recommended): yes, with the role "context".
- B: no, only the printed parts.
