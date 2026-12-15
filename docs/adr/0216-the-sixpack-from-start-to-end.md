---
id: 0216
title: The SIXpack from start to end - the arrangement from the STEP files, the walk of the firmware, the limits of the walk and the URDF file
status: Accepted
topic: Assembly, agent, simulation
date: 2026-12-06
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Engine.Tests/Assembly/SixpackScenarioTests.cs
  - Engine.Tests/Assembly/SixpackCase.cs
enforced-by: Engine.Tests/Assembly/SixpackScenarioTests.cs
notes: Phase R37, TASK-0525. The owner took the recommended option of the four questions of R37 on 2026-12-06 and confirmed the picture of the arrangement ("Arrangement correct"). Items 3 to 6 hold choices of the session that the owner can change.
---

# ADR-0216 — The SIXpack from start to end: the arrangement from the STEP files, the walk of the firmware, the limits of the walk and the URDF file

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R37 is the first robot of the owner from start to end (ADR-0207 items 3, 12, 13 and 14): an agent builds the SIXpack with
commands, checks a gait of its firmware with K28, proposes a change that the person accepts, and exports the URDF file of
P22a. The owner runs MuJoCo outside the engine. The files are the seven STL files and the STEP files of the SIXpack, and the
firmware `SIXpackAccesPoint.ino`; the setting `ENGINE_ROBOT_FILES` names their folder (ADR-0207 item 2), so the scenario runs on
the computer of the owner and skips in continuous integration.

The owner answered the four questions of R37 with the recommended option on 2026-12-06:

- Q1: the session derives the arrangement from the holes and the pockets of the STEP files, and shows a picture first.
- Q2: each servo is a box of the size of its pocket, with the class "estimated".
- Q3: the gait is "Walk forward" of the firmware: four steps, a step of 40 degrees and a lift of 40 degrees, with the
  channels in the order of the firmware.
- Q4: the session chooses the change, and the person accepts it in the window.

The owner confirmed the picture of the arrangement on 2026-12-06 ("Arrangement correct").

## Decision

1. **The arrangement.** The STL files keep their frames. The body is turned by 90 degrees about x, so its y axis is the z axis
   of the Document. Each hip servo stands upside down in its notch, with its shaft 5.15 mm from the middle of its two tab holes
   and its horn at y -11 of the body. The U bracket stands on the horn, and the leg turns in the U about the knee axis, 34 mm
   below the horn. At the zero of the knee the blade points out and 60 degrees down. The caps sit on the front hips. The head
   is not in the scenario. `SixpackScenarioTests.cs` holds each number with its source.
2. **The servo boxes.** Each servo is a box of 23.0 × 22.7 × 12.5 mm with the role "context": the pocket in plan, and a height
   that is an estimate. A fixed joint holds each box: the hip box on the body, the knee box in the pocket of the leg.
3. **The walk.** Leg k of the firmware has the step channel 2k and the lift channel 2k + 1. The firmware adds its correction to
   the hips 0, 1, 4 and 5 and not to 2 and 3, so legs 2 and 3 are the middle legs; it mirrors the step channels 2, 6 and 10, so
   legs 1, 3 and 5 are on one side. The front is +x. The order of the legs is front +z, front -z, middle +z, middle -z, rear +z,
   rear -z, and the tripods are legs 0, 3 and 4, then legs 1, 2 and 5. A positive step moves the foot to the front, so the hip of
   a leg on the side +z takes the opposite turn. A lift is a turn of the knee of -40 degrees. The five poses are the rest and
   the four targets of the firmware.
4. **The check.** `CheckPoses` (ADR-0215) checks the five poses with a margin of 5 mm. Three contacts are intended: the lid in
   the body, and each cap on its front hip servo, because the cap wraps the servo and the box is an estimate. On the files of
   the owner each pose has no fault and no pair above the limit. The closest pair is the U bracket of leg 0 and the leg of
   leg 2 at step 3, at 0.88 mm, where leg 2 swings to the front; each other pair of a pose is at 2 mm or more. A pose is not the
   path, so the scenario also checks that pair along the swing of leg 2, lifted, from -40 to 40 degrees in steps of 5 degrees,
   with `bodyIds` for the two bodies: the gap is 7.76 mm at the start, 2.61 mm at 10 degrees, and 0.88 mm at the end.
5. **The change.** The walk is free at each pose, so the agent proposes to record the travel that the check covered as the
   limits of the twelve joints: each hip from -40 to 40 degrees, each knee from -40 to 0 degrees. No command changes the limits
   of a joint, so each joint is removed and added again with the same connectors, the same value and the limits. A proposal
   holds at most 16 commands, so the hips and the knees are two proposals. The person reads each preview and accepts it with
   the version of that preview (ADR-0188 item 6). With the limits, the URDF file gives each joint the type `revolute` and its
   range, and a travel check of a joint has a range to turn through (ADR-0195; for a mesh body after K29).
6. **The URDF file.** The agent reads `GET /export/urdf` and the mesh of each link from `GET /export/stl?bodyId=`. When the
   setting `ENGINE_ROBOT_EXPORT` names a folder, the test writes the file and the folder `meshes` there. The owner runs MuJoCo
   on that folder, and the result is a note in TASK-0525 until P24 exists.

## Alternatives considered

- **A change of a placement for more clearance.** No pair of the walk is a fault, and the parts are STL files of the owner,
  which the engine cannot edit. A move of a part away from the printed design is not a change that the owner can print.
- **The limits in one proposal of 24 commands.** The queue refuses a proposal of more than 16 commands (ADR-0092 item 2). A draft
  of P27 removes that limit later (ADR-0214 item 5).
- **The intermediate poses of a swing.** The firmware lifts a tripod before it turns the hips, so a lifted leg passes poses
  between the targets. Each pose of the SIXpack costs about 40 s (R-0095), so the walk has the five targets only.

## Consequences

**Good:** the SIXpack goes from the files of the owner to a URDF file with commands, one query and two proposals. The walk of the firmware is free at its five targets and along the swing of its
closest pair. The URDF file has twelve revolute joints with their limits, and the owner can run MuJoCo on it.

**Bad:** the answer is of the five poses, and not of the path between them. The servo boxes are estimates. The two bodies of
a joint are not checked, so a contact of a U bracket and its own leg at a large turn of the knee does not show (R-0093). One
check of the walk holds the Document for some minutes (R-0095). The smallest gap of the walk is 0.88 mm, and the tolerance of
a print can close it. The swing samples one leg and one pair. The lid and the caps are not in the URDF file, because no joint
holds them (ADR-0211 item 3).

**Next:** the owner runs MuJoCo on the exported folder. Row K31 gives a command that changes the limits of a joint, the gap of
item 5. After R37: P26, R43, P27 and P17b (ADR-0215 item 6), then the
Spiderbot V6, P22b, K29, K14.0 and R24 (ADR-0207).

## History

- 2026-12-06 · TASK-0525 · Accepted. The owner answered Q1 to Q4 with the recommended option and confirmed the arrangement.
- 2026-12-15 · TASK-0557 · The arrangement and the builder moved into `Engine.Tests/Assembly/SixpackCase.cs`, so the scenario
  harness and its program compile them (ADR-0244 item 4). No change of the decision.
