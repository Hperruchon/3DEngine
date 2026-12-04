# The measure of the robot parts (P0.209)

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

- Date: 2026-12-04. TASK-0514, phase P0.209. Written under the standing order of 2026-12-04 (the session of the queue).
- Status: the questions of section 5 wait for the owner. Register entry R-0091 holds them.

## 1 The question

Row P0.209 asks for the measure of the STL files of the two robots of the owner before the rows K26, K27, P22a and K28. ADR-0207
item 5 says that the session proposes a new row only if a pair of the robots stays above the limit, and that the owner decides it.
The row also says: if more than 20 % of the files do not close a solid, the owner gives a new export, because anti-objective 13
forbids shape healing.

## 2 How the session made the numbers

- The files: `SIXpackCults3D.zip` (folder `SIXpack/STL`, 7 files) and `Spiderbot+-+Open+Source+FPV+Hexapod+Robotics+Platform+.zip`
  (17 files), in the folder `Downloads` of the owner. A third archive only holds the first one. The session copied the STL files
  into a temporary folder, one folder for each robot. The archives did not change, and no file enters the repository.
- The probe: `Engine.Tests/Assembly/RobotPartsProbeTests.cs`, with the setting `ENGINE_ROBOT_FILES` on that folder. One run on
  2026-12-04, a Debug build on the computer of the owner, took 3 min 25 s. The run used a filter on the probe, so no other
  test ran at the same time. Continuous integration skips the probe. On a computer with the setting, a full `dotnet test` runs
  one test more than `eng/test-floor.txt` gives, and it takes about 3.5 min more.
- For each file the probe imports it with `ImportStl` and runs `CheckInterference` on the file and on a box of 1 mm at 100 m.
  That check builds the exact solid of the file and gives the gap with little work. "Work" is the count of tests of ADR-0206
  item 3, and a refused check gives no work ("-"). "Allocated" is the bytes that the process allocated during the check, not
  the peak of the memory. For a file that the check refuses as open, the probe also builds the solid of the triangles of the
  file in the kernel and gives the message of the kernel.
- Each part stays at the position of its file. So a pair of the probe is not a pair of the assembled robot, and the robot has
  one copy of each file, not six legs.
- The edges of the files: a Node script of the session counts the triangles with two equal points, the edges with one triangle
  and the edges with more than two triangles. It is not in the repository.

## 3 The facts

### 3.1 The SIXpack

| File | Triangles | Shells | Box low (mm) | Box high (mm) | Origin in box | Check with a far box | Work | Time (ms) | Allocated (MB) |
|---|---:|---:|---|---|---|---|---:|---:|---:|
| Body.stl | 8196 | 1 | (-65.44, -7.5, -44.84) | (65.56, 28.01, 44.84) | yes | 1 apart | 574 | 1241 | 346.0 |
| CapLeft.stl | 622 | 1 | (29.86, 19.47, -27.24) | (65.56, 44.04, -7.5) | no | 1 apart | 1940 | 102 | 39.7 |
| CapRight.stl | 622 | 1 | (29.86, -44.04, -27.24) | (65.56, -19.47, -7.5) | no | 1 apart | 838 | 78 | 30.3 |
| Head.stl | 1130 | 1 | (-21.5, -15.1, -7.5) | (8, 15.1, 3.5) | yes | 1 apart | 254 | 108 | 40.7 |
| LegOuterPart.stl | 938 | 1 | (-59.35, -22.51, -6) | (11.35, 2.68, 8.6) | yes | 1 apart | 562 | 109 | 43.4 |
| LegUPart.stl | 2344 | 1 | (-8.49, -4.5, -8.5) | (34, 35, 8.5) | yes | 1 apart | 460 | 211 | 86.0 |
| Lid.stl | 1704 | 1 | (-61, -1.5, -20.5) | (45.13, 28.01, 20.5) | yes | 1 apart | 636 | 130 | 59.2 |

1. **Each SIXpack file closes a solid of one shell.** The script finds no triangle with two equal points, no free edge and no
   edge with more than two triangles. The 7 files hold 15,556 triangles.
2. **The files are near the place of the parts in the robot.** The boxes of the body, the caps, the head and the lid touch or
   share a volume. The probe does not say which overlap is a fit of the design and which is a fault of the export.
3. **Each pair gets a class.** Of the 21 pairs, 10 are apart and 11 share a volume. The greatest work of one pair is 22,442
   tests (Head × Lid, apart, 3.5 s).

| Pair at the position of the files | Result | Work | Time (ms) | Allocated (MB) |
|---|---|---:|---:|---:|
| Body.stl × CapLeft.stl | 1 overlapping | 5443 | 4422 | 3079.7 |
| Body.stl × CapRight.stl | 1 apart | 10399 | 970 | 460.9 |
| Body.stl × Head.stl | 1 overlapping | 12659 | 16213 | 13305.9 |
| Body.stl × LegOuterPart.stl | 1 overlapping | 10230 | 11580 | 8861.0 |
| Body.stl × LegUPart.stl | 1 overlapping | 14828 | 15685 | 12059.7 |
| Body.stl × Lid.stl | 1 overlapping | 14690 | 24774 | 18590.3 |
| CapLeft.stl × CapRight.stl | 1 apart | 206 | 81 | 49.3 |
| CapLeft.stl × Head.stl | 1 apart | 4426 | 205 | 99.2 |
| CapLeft.stl × LegOuterPart.stl | 1 apart | 8323 | 368 | 165.8 |
| CapLeft.stl × LegUPart.stl | 1 overlapping | 1463 | 628 | 478.3 |
| CapLeft.stl × Lid.stl | 1 overlapping | 2589 | 1011 | 772.4 |
| CapRight.stl × Head.stl | 1 apart | 13744 | 559 | 238.9 |
| CapRight.stl × LegOuterPart.stl | 1 apart | 7133 | 284 | 133.6 |
| CapRight.stl × LegUPart.stl | 1 apart | 17066 | 775 | 317.6 |
| CapRight.stl × Lid.stl | 1 apart | 6254 | 303 | 142.1 |
| Head.stl × LegOuterPart.stl | 1 overlapping | 2348 | 1597 | 1404.3 |
| Head.stl × LegUPart.stl | 1 overlapping | 5664 | 2508 | 2027.6 |
| Head.stl × Lid.stl | 1 apart | 22442 | 3514 | 2998.6 |
| LegOuterPart.stl × LegUPart.stl | 1 overlapping | 3512 | 1490 | 1324.1 |
| LegOuterPart.stl × Lid.stl | 1 apart | 11078 | 2319 | 2005.4 |
| LegUPart.stl × Lid.stl | 1 overlapping | 4810 | 3232 | 2748.2 |

4. **One check of the 7 files is refused.** The 21 pairs need 179,307 tests together, above the limit of 150,000. The check gave
   `E-CHECK-WORK-LIMIT` after 83.4 s, and it allocated 62 GB. No pair alone is above the limit.
5. **A test of an overlap costs much more than ADR-0206 measured.** ADR-0206 item 3 measured from 30 to 80 µs for one test, so one
   check at the limit takes about 12 s. Here a pair that shares a volume takes from 0.39 to 1.69 ms for one test. Body × Lid
   needs 14,690 tests in 24.8 s. A pair that is apart takes from 40 to 209 µs for one test. The exception is CapLeft × CapRight,
   with 206 tests in 81 ms. At 1.69 ms one check at the limit takes about 4 min. So the work count of an exact intersection of
   two meshes is not near the time. No time decides a result, so a replay and each platform still give the same answer
   (ADR-0173 item 4).
6. **The allocations are large.** Body × Lid allocated 18.6 GB in 24.8 s. The check holds no more than one pair at a time, so the
   peak is smaller, but the probe does not measure the peak.

### 3.2 The Spiderbot V6

| File | Triangles | Shells | Origin in box | Check with a far box | Triangles with two equal points | Edges with more than two triangles |
|---|---:|---:|---|---|---:|---:|
| Spiderbot_V6_SSC32Uservo_board_holder.stl | 1658 | 1 | no | E-MESH-UNSUPPORTED ("has no plane") | 22 | 0 |
| Spiderbot_V6_TPU_tibia_grip_sock.stl | 1324 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_body.stl | 48970 | 8 | no | E-CHECK-WORK-LIMIT (piece limit) | 20 | 27 |
| Spiderbot_V6_body_circuit_bracket.stl | 18264 | 1 | no | E-MESH-UNSUPPORTED ("has no plane") | 2 | 0 |
| Spiderbot_V6_body_cover.stl | 29776 | 3 | no | E-MESH-UNSUPPORTED ("has no plane") | 90 | 2 |
| Spiderbot_V6_coxa.stl | 3586 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_coxa_swivel connector.stl | 2262 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_femur.stl | 3374 | 1 | no | E-MESH-UNSUPPORTED ("has no plane") | 4 | 2 |
| Spiderbot_V6_femur_cover.stl | 1602 | 1 | no | E-MESH-UNSUPPORTED ("has no plane") | 6 | 1 |
| Spiderbot_V6_femur_pin.stl | 2494 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_lighhtbar_mount.stl | 1586 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_pin_extra_large.stl | 1834 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_pin_large_tight.stl | 1238 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_pin_small.stl | 920 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_screw_cover_coxa.stl | 366 | 1 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_tibia.stl | 2084 | 2 | no | 1 apart | 0 | 0 |
| Spiderbot_V6_voltage_regulator_holder.stl | 1620 | 1 | no | 1 apart | 0 | 1 |

7. **6 of the 17 files do not give a solid (35 %).** The check refuses 5 files as open meshes (29 %) and the body by the count
   of pieces. Both numbers are above the limit of 20 % of row P0.209. Each of the 5 open files holds triangles with two equal
   points, and no file has a free edge. The body also holds 20 such triangles.
8. **The cause of each open file is a triangle of zero area, not a hole.** For each of the 5 files the kernel gives "The face
   'mesh' has no plane." `KernelSolid.Closed` (`Engine.Kernel/KernelSolid.cs`) throws it for a triangle whose Newell normal is
   zero. `MeshSolid` of `CheckInterferenceQueryHandler` catches it and gives `E-MESH-UNSUPPORTED` with the message "do not close
   a solid", which is false for these files. The probe builds the solid from the triangles of the file, and the check reads the
   triangles of the backend. So the kernel message is strong evidence, but the probe does not read the message of the check.
9. **The body is above the count of pieces.** It has 48,970 triangles, and the limit of one check is 40,000 pieces (ADR-0206
   item 4). Each pair with the body and the check of the 17 files are refused before any solid. The 17 files hold 122,958
   triangles.
10. **The files lie on a print bed.** No box holds the origin of its file, and each pair of two files that give a solid is apart
    (55 pairs). The other 81 pairs are refused: 64 by an open file, and 17 by the count of pieces. These are the 16 pairs with
    the body and `body_circuit_bracket` × `body_cover`, which hold 48,040 triangles together.
11. **One file with an edge of three or more triangles gives a solid.** `voltage_regulator_holder` has one such edge, and the check
    accepts it. The probe does not show why.

## 4 What the numbers mean for the next rows

- **K26 (a connector on a mesh body)** can start on the SIXpack: each file gives a solid, and the boxes give the frame of each part.
- **K27 (the class of a mesh pair without the boolean)** is the row that fact 5 needs. Its measure, SIXpack Body × LegUPart, is in
  table 3.1: 14,828 tests in 15.7 s today.
- **K28 (a sequence of poses)** checks the whole robot at each pose. Today one check of the 7 files, with one copy of each part,
  is refused after 83.4 s. A robot with six legs has more pairs. So K28 needs K27 first, as its row says.
- **The Spiderbot** comes after R37 (ADR-0207 item 3). It needs a new export or a decision on fact 8, and a decision on fact 9.

## 5 The questions for the owner

1. **Q1 (the Spiderbot files).** **A (recommended):** you give a new export of the Spiderbot files with no triangle of zero area,
   before the Spiderbot work after R37, as row P0.209 says. **B:** the check omits a triangle of zero area before the solid. This
   changes no volume, but it changes the triangles of a file. So an ADR must first decide if it is shape healing
   (anti-objective 13).
2. **Q2 (the message).** **A (recommended):** a small P0 task corrects the message of `E-MESH-UNSUPPORTED` in the check, so that a
   triangle with no plane gets its own message with its index. The code and its meaning do not change. **B:** keep the message.
3. **Q3 (the Spiderbot body).** **A (recommended):** no change now; the Spiderbot is measured again with the new export after R37,
   and the limit of pieces is decided then. **B:** a larger count of pieces now, with a new measure of the time of one check.
4. **Q4 (the time of an overlap).** **A (recommended):** no new row; K27 takes fact 5 as its measure, and its acceptance adds that
   one check of the 7 SIXpack files gives a class for each pair within the limit and in less than 12 s. **B:** a new row before K27
   gives a test of an exact intersection of two meshes a larger weight, so that one check at the limit stays near 12 s. The check
   of the 7 files is then refused sooner.

## 6 Out of this document

- The STEP files of the SIXpack: the probe reads the STL files only. K26 can read the exact axes of the holes from them.
- The servos (ADR-0207 item 13) and the six copies of a leg.
- A Release build: each time here is from a Debug build, as the times of ADR-0206 are.
