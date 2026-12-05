---
id: 0211
title: The URDF export of the joints of a part, with a base link, lengths in metres and the print mesh of each link
status: Accepted
topic: Assembly, simulation, export
date: 2026-12-05
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Engine.Core/Export/UrdfExport.cs
  - Engine.Core/DiagnosticCodes.cs
  - Engine.Api.Http/Endpoints/ExportEndpoint.cs
  - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Engine.Api.Http/EngineSurface.cs
  - Engine.Cli/Cli.cs
enforced-by: Engine.Tests/Export/UrdfExportTests.cs
notes: Phase P22a, TASK-0518. The owner answered the four questions of P22a with the recommended option on 2026-12-05. Items 4, 5 and 7 hold choices of the session that the owner can change.
---

# ADR-0211 — The URDF export of the joints of a part, with a base link, lengths in metres and the print mesh of each link

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0207 decided that the engine computes the geometry and the kinematics of a motion, and that a free external program
computes its physics (item 1). MuJoCo comes first, and the owner runs it by hand (item 8). An export file has the same bytes on
each platform, and each angle comes from `MeasureCurve.Angle` (item 9). Row P22a of `docs/roadmap.md` asks for a URDF export
of the bodies and the joints, kinematic first. URDF (Unified Robot Description Format) is the XML file of links and joints that
free simulators read.

ADR-0207 left four questions open: the surface of the export, the unit of the numbers, the mass, and the root of the tree. The
session asked them on 2026-12-05, and the owner took the recommended option for each.

A joint of a part (ADR-0193) places its child at `parent · frame(parent connector) · motion(value) · flip · frame(child
connector)⁻¹`. A pivot turns about the normal of the parent connector, and a slider moves along it. A URDF joint puts its
motion last: the child link is at `parent link · origin · motion(q)`. So the link of a body cannot be the frame of the body.

## Decision

1. **The file is presentation.** It never enters a command, an event, the Document or the log (anti-objective 5). The engine
   starts no simulator (ADR-0207 item 1). The export reads the Document and changes nothing.
2. **Lengths in metres, and each mesh in millimetres with a scale (the answer 2 of the owner).** Each length of the file is in
   metres and each angle in radians. Each mesh is the STL file of the print export in millimetres, with `scale="0.001 0.001
   0.001"`. A number is the shortest decimal text of the double, with the decimal point moved by three places for a length.
   So the move is exact. The text has no exponent, because a reader of URDF can refuse one.
3. **A base link and a fixed joint to each root (the answer 4 of the owner).** The file has the empty link `base` at the frame
   of the part. A body that a tight joint with a live parent holds (`JointTree.HolderOf`) is a link. The body at the top of
   its chain of holders is a root, and a fixed joint `base-{root}` goes from `base` to it, with the placement of the root as
   its origin. A loose joint holds nothing (ADR-0194 item 2), so it is not in the file, and its child is a link only if it is
   a root. A body that no joint holds and that is not a root is not in the file. A Document with no held body gives
   `E-EXPORT-URDF-INVALID`.
4. **The joints (a choice of the session).** The value 0 of the file is the value of each joint in the Document, so a
   simulator starts at the pose of the engine, and the value 0 is always in the limits. The link of a held body is the frame of
   the parent connector after the motion of the joint. So:
   - the origin of a joint is `inLink(parent) · frame(parent connector) · motion(value)`, where `inLink` of a held body is
     `flip · frame(child connector)⁻¹` and `inLink` of a root is the identity;
   - the axis is `0 0 1` for each joint, the normal of the parent connector;
   - a fixed joint is `fixed`, a slider is `prismatic`, a pivot with limits is `revolute` and a pivot with no limits is
     `continuous`;
   - a value q of the file is the value of the engine less the value at the export: a turn by q more, or a distance of q more;
   - the lower limit of a pivot is minus the counterclockwise turn from its lower value to its value, and the upper limit is
     the counterclockwise turn from its value to its upper value (ADR-0193 item 5). Each turn back is exact, as in
     `JointTree.InLimits`, and rounds once to doubles, so two limits on one direction with other lengths give nearly a
     whole turn and not 0;
   - the limits of a slider are its limit distances less its distance, in metres. A slider with no limits gives
     `E-EXPORT-URDF-INVALID`, because a prismatic joint of URDF needs them;
   - `effort` and `velocity` are `0`, because the engine computes no force and no time (ADR-0207 item 1);
   - a placement or a limit that gives a number that is not finite gives `E-EXPORT-URDF-INVALID`.
   The turn of an origin is written as roll, pitch and yaw, with the turn `Rz(yaw) · Ry(pitch) · Rx(roll)`. Each angle comes
   from `MeasureCurve.Angle` and is in (-π, π]. When the square of the cosine of the pitch is below 1e-16, the turn is at a
   quarter turn about y, the yaw is 0 and the roll takes the rest. The error of each branch near that limit is about 1e-8
   radians.
5. **The mesh of a link (a choice of the session).** A body with the role print has the mesh `meshes/{id}.stl`, the file that
   `GET /export/stl?bodyId={id}` gives (ADR-0197 item 3). The triangles of that file have the placement of the body in the
   Document. So the origin of the mesh is `inLink(body) · placement(body)⁻¹`. The file writes the same mesh in `<visual>` and in
   `<collision>`, because a simulator can discard the visual element. A body with another role, for example a servo with the
   role context (ADR-0207 item 13), gives a link with no mesh.
6. **The surface (the answer 1 of the owner).** `engine export urdf <document.3de> <folder>` writes `robot.urdf` and
   `meshes/{id}.stl` for each link to print, through `StlExport.Part`, as `engine export print` writes its folder. A mesh that
   the check of the print export refuses gives its reason in `refused` and the exit code 1, and the verb writes no file,
   because a URDF file that names a mesh that is not there, or an older mesh, does not load or loads the wrong part.
   `GET /export/urdf` gives the file with the type `application/xml`. A client takes each mesh from `GET /export/stl?bodyId=`.
   The name of a link and of a joint is its identifier, so each name is unique and a valid XML attribute.
7. **The element `<mujoco>` (a choice of the session).** The file holds `<mujoco><compiler meshdir="meshes/"
   strippath="true" fusestatic="false"/></mujoco>`. MuJoCo reads this element and other readers of URDF do not. MuJoCo then
   takes each mesh from the folder `meshes` and keeps each link as a body, so the pose of each link stays visible.
8. **No mass (the answer 3 of the owner).** The file has no `<inertial>` element. P22b adds the mass when the first simulator
   run shows that the simulator needs it. If MuJoCo does not load the file in the run of the owner, a small task adds a value.
9. **The same bytes on each platform (ADR-0207 item 9).** Each number comes from + − × ÷ and sqrt, and each angle from
   `MeasureCurve.Angle`. The lines end with one line feed, and the text is UTF-8 with no byte order mark. A test holds the hash
   of the file of one scene, and continuous integration runs it on three platforms.

## Consequences

**Good:** An agent gives a person one folder that a free simulator loads. The forward kinematics of the file give the places of
the engine within 1e-6 m at ten sets of joint values, for a file made at values that are not zero (`UrdfExportTests`). A
simulator starts at the pose of the engine. The export adds no field to the contract and no command.

**Bad:**

- MuJoCo takes `effort` as the range of the force of the joint (`actuatorfrcrange`), so the value 0 can stop a motor of the
  simulator. A person who adds a motor must set it. R37 shows if the export must take a value.
- A link with no mesh and no mass, as a servo with the role context, can make MuJoCo refuse the file. Item 8 gives the path.
- The names of the links are identifiers, so a person reads the names of the bodies in the engine and not in the file.
- The acceptance of P22a in MuJoCo stays a run by hand of the owner. The test reads the file as a simulator reads it, but it
  is not a simulator.

**Next:** K28 (a sequence of poses), then R36 and R37, where the owner loads the SIXpack in MuJoCo.

## History

- 2026-12-05 · TASK-0518 · The owner answered the four questions of P22a with the recommended option.
