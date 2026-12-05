---
id: 0518
title: The URDF export of the joints of a part
status: Done
phase: P22a
opened: 2026-12-05
depends-on: [0515, 0516]
governed-by: [0002, 0004, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0030, 0031, 0033, 0037, 0048, 0060, 0083, 0092, 0114, 0153, 0155, 0158, 0159, 0160, 0161, 0166, 0179, 0185, 0188, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0204, 0209, 0211]
writes:
  create:
    - tasks/TASK-0518-the-urdf-export-of-the-joints-of-a-part.md
    - docs/adr/0211-the-urdf-export-of-the-joints-of-a-part.md
    - Engine.Core/Export/UrdfExport.cs
    - Engine.Tests/Export/UrdfExportTests.cs
  modify:
    - tasks/TASK-0518-the-urdf-export-of-the-joints-of-a-part.md
    - Engine.Core/Commands/JointTree.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Api.Http/Endpoints/ExportEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Api.Http/EngineSurface.cs
    - Engine.Cli/Cli.cs
    - Engine.Cli/Usage.cs
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0518 — The URDF export of the joints of a part

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P22a of `docs/roadmap.md`: a URDF export of the bodies and the joints, kinematic first (ADR-0207). URDF (Unified Robot
Description Format) is the XML file of links and joints that free simulators read. ADR-0207 left four questions open. On
2026-12-05 the owner took the recommended option for each: a folder from the command line and one file for each route; lengths
in metres and each mesh in millimetres with a scale; no mass; a base link with a fixed joint to each root.

## Goal

An agent or a person gets one folder, `robot.urdf` and `meshes/*.stl`, that a free simulator loads, and the poses of its links
equal the poses of the engine.

## Scope (in)

1. `Engine.Core/Export/UrdfExport.cs`: the file from the Document (ADR-0211 items 1 to 5, 7 to 9).
2. The route `GET /export/urdf` and the verb `engine export urdf <document.3de> <folder>` (ADR-0211 item 6).
3. The new code `E-EXPORT-URDF-INVALID`, registered in `DiagnosticCodes`, the schema list and `docs/diagnostics.md`.
4. Tests, the agent guide, the ADR and its index.

## Scope (out)

- The mass and the inertia of a link: P22b.
- A run of a simulator: the owner runs MuJoCo by hand (ADR-0207 item 8). Code of `Engine.*` starts no program.
- A name of a body in the file: the names are identifiers (ADR-0211 item 6).

## Acceptance criteria

- [x] At ten sets of joint values, the forward kinematics of the file give the place of each mesh point of the engine within
      1e-6 m (`The_Kinematics_Of_The_File_Give_The_Places_Of_The_Engine_At_Ten_Joint_Values`).
- [x] A test holds the hash of the file of one scene, and continuous integration passes it on each platform.
- [x] A Document with no held body and a slider with no limits give `E-EXPORT-URDF-INVALID`; a loose joint is not written.
- [x] An injection into each rule of the export makes a test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner made the decisions of ADR-0211 items 2, 3, 6 and 8 (the four answers of 2026-12-05). The session chose the frame of a
link, the convention of the angles and the branch at a quarter turn of the pitch (item 4), the mesh origin and the collision
element (item 5), and the element `<mujoco>` (item 7). The owner can change these choices.


## Outcome

Status: Done · commit (the merge of the branch p22a-urdf-export) · v0.501

## Method

Mechanical: the route, the verb and the tests as the print export of TASK-0494; the diagnostic code in its three places.
Judgement:  the frame of a link; the value 0 of a joint at its value in the Document; the exact turn of the limits; the
            element <mujoco>; no file when a mesh is refused.
Weakest:    no simulator loaded the file; the owner runs MuJoCo by hand, and effort="0" or a link with no mass can stop the run.
Self-review: the session read its own staged diff (Progress); it corrected the comment of the new code and the list of files
            of the verb. A review agent with no context found six faults before the commit, and the task corrected each.

## Progress

- 2026-12-05: the export, the route, the verb, the code and 16 tests. The kinematics test passed at the first run: the largest
  distance is below 1e-6 m at ten sets of values of a revolute, a prismatic and a continuous joint on a turned root.
- 2026-12-05: 16 injections, each restored from its saved text, and each made a test fail with no compile error: the sign of an
  angle, the branch at a quarter turn, the flip, the mesh origin, the upper limit, the metres of a slider, the type
  continuous, a loose joint as a holder, a mesh for a body with the role context, the leading zeros of a number, the origin of
  a root, the frame of a parent in its link, the refusal of a slider with no limits, the route, the meshes of the verb and the
  code of no joint. The first run of three of them did not compile (`if (false)` gives a warning, and the build treats each
  warning as an error), so the session wrote them again with a condition that compiles.
- 2026-12-05: a web read of the MuJoCo documentation (XML reference, section `compiler`, and the modeling guide, section URDF)
  found that MuJoCo reads a `<mujoco>` element in a URDF file and that `effort` becomes `actuatorfrcrange`. It did not find
  the URDF default of `strippath`, so item 7 sets it.
- 2026-12-05: a review agent with no context read the diff and the code. It found no fault in the frames, the angles or the
  axis. It found these faults, and the session corrected each:
  - the value 0 of the file was the value 0 of the engine, which can be outside the limits, so a simulator starts with a
    jump. Now the origin of a joint holds the motion of its value in the Document, and the limits go from that value;
  - the kinematics test made the file at the value 0 of each joint, so it could not see the fault above. Now the scene has
    values that are not zero at the export, and a body to print on the fixed joint;
  - `engine export urdf` wrote `robot.urdf` when a mesh was refused, so the file named a mesh that was not there. Now the
    verb writes no file, and a test holds it;
  - a placement that is not finite gave `E-EXPORT-RANGE`, a code with another meaning. Now it gives `E-EXPORT-URDF-INVALID`;
  - the turn of the limits in doubles gave 0 for two limits on one direction with other lengths, where the engine allows
    nearly a whole turn. Now the turn back is exact, as in `JointTree.InLimits`, and a test holds the case of the review;
  - a limit that is not finite threw in `Number`. Now the export refuses it;
  - the text of ADR-0211 items 3, 4 and 6.
  The 20 injections of the new rules each made a test fail with no compile error.
- 2026-12-05: the session read its own staged diff. It corrected the comment of `E-EXPORT-URDF-INVALID` in `DiagnosticCodes`
  and in the schema list, which did not name a number that is not finite, and the list of files of the verb, which it wrote
  again so that a reader sees the condition.
- 2026-12-05: run 47555211002 of `5724507b` passed on each job. Closed at v0.501.
