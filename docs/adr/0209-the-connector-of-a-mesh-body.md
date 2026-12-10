---
id: 0209
title: The connector of a mesh body is a frame from a mode and nine numbers in the frame of the body
status: Amended
topic: Contracts, assembly
date: 2026-12-04
supersedes: []
superseded-by: []
amends: ['0083', '0157', '0193']
amended-by: ['0228']
affects:
  - Engine.Core/Commands/AddJointCommand.cs
  - Engine.Core/Commands/AddJointCommandHandler.cs
  - Engine.Core/Commands/PlaceByConnectorsCommand.cs
  - Engine.Core/Commands/PlaceByConnectorsCommandHandler.cs
  - Engine.Core/Commands/JointResults.cs
  - Engine.Core/Commands/JointTree.cs
  - Engine.Core/Determinism/CrossPlatformProbe.cs
enforced-by: Engine.Tests/Commands/MeshConnectorTests.cs
notes: Phase K26, TASK-0515. The owner answered the four questions of the session with the recommended option on 2026-12-04.
---

# ADR-0209 — The connector of a mesh body is a frame from a mode and nine numbers in the frame of the body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A joint (ADR-0193) and the command `PlaceByConnectors` (ADR-0194 item 4) connect two bodies by two connectors. A connector names
a face of its body or a datum on its body (ADR-0193 item 2). A mesh body of an STL file has no face, and it takes no datum
(`E-MESH-UNSUPPORTED`, ADR-0083 item 4). So a part of a robot that comes as an STL file cannot have a joint.

On 2026-12-04 the owner made the two hexapod robots the test case of the joints (ADR-0207). ADR-0207 item 4 (the answer Q3 A)
decided the form: a frame in the frame of the body, from an origin, a normal and a point for the direction U, or from three
points on the rim of a hole, with + − × ÷ and sqrt only; the command records the input numbers and no angle; no face is fitted
to the triangles (anti-objective 9). It left four questions to the ADR of K26. The session asked them, and the owner took the
recommended option for each one:

| Question | Answer of the owner |
| --- | --- |
| Q1 The record | No new field. `JointConnector` keeps `Face`, `DatumId` and `Frame`. A connector with no face and no datum is a frame from numbers, on a mesh body only. |
| Q2 The parameters | Each side of `AddJoint` and of `PlaceByConnectors` takes a mode, "frame" or "rim", and nine numbers. |
| Q3 The zero of the angle | For "rim", U goes from the centre of the circle to the first point. For "frame", U goes to the given point, less its part along the normal. |
| Q4 The flip | No new field. The order of the rim points (the right-hand rule) or the sign of the normal gives the direction. A pin gives one side in the other order. |

The record `JointConnector` is in `Engine.Contracts`, and its fields do not change. A connector with `Face` and `DatumId` both
null is a new meaning of the record, so this ADR comes with the change, as `CLAUDE.md` requires.

## Decision

1. **The frame is in the frame of the body (Q1 A).** The numbers of a mesh connector are in the frame of the body, which is the
   frame of the coordinates of the STL file, with no placement. The record holds `JointConnector(null, null, frame)`. So the
   frame has the same bits at each placement of the body, as the frame of a plane face (ADR-0193 item 2). The frame follows each
   later `PlaceBody`. A client that picks a point in the Document applies the inverse placement of the body to it.
2. **The fields of a side (Q2 A).** Each side of `AddJoint` and of `PlaceByConnectors` takes `parentMesh` or `childMesh`, a
   string, and the nine numbers `parentX1`, `parentY1`, `parentZ1` to `parentZ3`, or `childX1` to `childZ3`. Each number has the
   unit kind `length`; a scale of the unit does not change a normal, because the engine divides it by its length. The fields are
   optional, so `SchemaVersion` stays 1, and the log does not write an absent field, so an old log keeps its bytes. A side with a
   mode or a number is a mesh connector. The command refuses it with `E-JOINT-CONNECTOR-INVALID` when:
   - the side also names a face or a datum;
   - the body is not a mesh body;
   - the mode is not "frame" or "rim";
   - a number is absent or not finite;
   - the numbers give no frame (item 3).
   A side on a mesh body with no mode, no number, no face and no datum is refused with the same code, and the message names the
   mode and the nine numbers.
3. **The frame of each mode (Q3 A).** Each step uses `+ - * /`, `sqrt` and comparisons only (`CLAUDE.md`, determinism rules 1
   to 4), in a fixed order, in `JointTree.MeshFrame` and `JointTree.RimFrame`. A direction is divided by its largest part
   before its length, so a very large or a very small direction gives a unit direction with no overflow. Two directions whose
   sine is at most 1e-6 count as one line: decimal numbers on one line leave a rounding remainder, and a frame from that
   remainder is noise. The test compares the square of the sine with 1e-12, with no root.
   - "frame": the origin is p1 = (x1, y1, z1). The normal is p2 = (x2, y2, z2) divided by its length. U is p3 − p1, less its part
     along the normal, divided by its length. V = normal × U. The frame is refused when the normal is zero, when p3 − p1 is on
     the line of the normal or nearly on it, or when a result is not finite.
   - "rim": three points p1, p2 and p3 on the rim of a hole. With a = p2 − p1, b = p3 − p1 and m = a × b, the centre of the circle
     is c = p1 + (|a|² (b × m) + |b|² (m × a)) / (2 m · m). The normal is m divided by its length. U is p1 − c, less its part along
     the normal, divided by its length. V = normal × U. The frame is refused when two points are the same, when a and b are on
     one line or nearly on it, or when a result is not finite. The points (1, 0, 0), (0, 1, 0) and (−1, 0, 0) give the centre
     (0, 0, 0), the normal +z and U = +x.
   No face is fitted to the triangles, so the numbers need not be on the mesh (anti-objective 9).
4. **The zero of the angle and the flip (Q3 A, Q4 A).** The place of the child is the place of ADR-0193 item 3, with no change:
   child = parent · frame(parent) · motion · flip · frame(child)⁻¹, and the flip is a half turn about U. So the zero of a pivot
   is U of each connector, and the rim of the child meets the rim of the parent with the two normals opposite. The order of the
   rim points gives the direction of the normal by the right-hand rule. In the mode "frame", the sign of the normal gives it.
   Two rims that meet, as two faces that meet, give their points in opposite turns. A pin that goes through a hole in the same
   direction gives its points in the other order. Then the child turns a half turn about U.
5. **The proof on each platform.** The probe of the determinism hash (`CrossPlatformProbe.Import`) imports the bracket a second
   time and puts it on a pivot with a rim of three general points on the first bracket and a frame on the second. The four
   platforms compare the bits of the placed triangles of the second bracket. The hash of the probe changes. Step 10 of
   `docs/android-test-sheet.md` gives the new hash, and the phone gives no proof of it until the owner runs that step (R-0090).
6. **The amendments.** This ADR amends:
   - ADR-0193 item 2: a connector names a face, a datum, or, on a mesh body, a frame from a mode and nine numbers;
   - ADR-0157 item 4: a connector is a named datum, an implicit frame of a face, or a frame from numbers on a mesh body;
   - ADR-0083 item 4: a mesh body permits a connector of a joint and of `PlaceByConnectors` by this ADR, and nothing else of
     the list changes. A face connector and a datum on a mesh body stay refused.

## Consequences

- A part of a robot from an STL file can have a joint and can be placed by connectors. The SIXpack (R37) and row R36, which
  picks the three points in the window, can start.
- The record keeps its fields, so a client that reads a joint reads a mesh connector with no change; a client that shows the
  face of a connector shows nothing for a mesh connector.
- A client gives numbers and not a pick: a wrong point gives a wrong frame, and the engine does not check that the points are
  on the mesh. R36 gives the pick in the window.
- The hash of the probe changes (item 5).

## History

- 2026-12-04 · TASK-0515 · Accepted: the four answers of the owner, the fields, the two modes and the probe. A review agent found
  that decimal points on one line gave a frame from a rounding remainder; item 3 now gives the limit of a sine of 1e-6 and the
  division by the largest part.
- 2026-12-10 · TASK-0540 · Amended by ADR-0228: item 2, the modes take each body, native or mesh.
