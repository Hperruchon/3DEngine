# B17.1 to B17.4: turned shapes, swept shapes, joined outlines, sketch tools, named sizes

Date: 2026-12-24 (draft of 2026-12-23, checked and corrected). State: plan only. No app code exists for this sheet.
Repository read: the repository, main, commit d617d28f, v0.622.

How to read this sheet:
- [REPO] = read in the repository. [CALC] = calculated by a script, not by the app. [TASTE] = small choice, taken here, shown at the next big stop. [START] = start value, to be measured and then fixed.
- `registry.md` wins for a name. `screens.md` wins for the window. `order.md` wins for a row number.
- The rows B17.8 to B17.19 are confirmed in `order.md`. B17.5 to B17.7 are not used: colour, STEP and joints are the blocks B18, B19 and S11. No label has a letter: the gate refuses it.
- Lengths are in mm. Volumes are in mm3.
- Geometry that enters the log or the solid uses only + - * / sqrt and comparisons. No sine, no cosine, no fused multiply-add.

---

## 0. What the engine has today [REPO]

| Thing | State | Place |
|---|---|---|
| Sketch | Points, lines, circles, arcs, constraints, references. No free curve. A line of a reference is a construction line. A person cannot make one | `Design.Contracts/Sketch/SketchRecord.cs`, ADR-0052 item 6 |
| Solver | Newton with the smallest move, tolerance 1e-9, at most 50 steps | `Design.Core/Sketch/SketchSolver.cs` |
| Constraints | 14 kinds. `tangent` compares a distance with a radius | `Design.Core/Sketch/SketchConstraints.cs:33` |
| Profile | One closed loop of lines and arcs, or one circle alone. Any other line makes it invalid | `Design.Core/Sketch/SketchProfile.cs`, ADR-0040 item 1 |
| Curves | 64 straight steps for a full turn (`StepCosine` 0.9951) | `SketchProfile.cs`, ADR-0040 item 2 |
| Shapes from a sketch | Extrude only | `ExtrudeCommand`, `SetExtrudeDistance` |
| Other round shapes | Cylinder, cone, sphere, torus | ADR-0076, ADR-0089 |
| Owned kernel | Flat faces, exact fractions, names of faces | `Design.Kernel/KernelSolid.cs`, `Brep.cs` |
| Boolean, transform | Manifold | `IBooleanOps`, `ITransformOps` |
| Planes for a sketch | Three origin planes, or a flat face. No plane at a distance | `CreateDatumCommand.cs`, `DatumRecord.cs` |
| Formula | In the client only. The log holds the number | ADR-0032 items 1 and 2 |
| STEP | Flat faces, and cylinder bands | `Design.Core/Export/StepExport.cs`, ADR-0270, 0271, 0272 |
| Group of commands | All or nothing, one undo | `DocumentSession.ApplyGroup` |

**Exact, and made of facets.** The design of a cylinder is exact: axis and radius. Its solid is 64 flat strips. This sheet keeps that rule.

| Shape | Design | Solid, screen, STL |
|---|---|---|
| Turn a line | plane, cylinder or cone, exact | 64 strips for a full turn |
| Turn an arc | sphere or torus, exact | 64 strips x the steps of the arc |
| Sweep on a line | plane or cylinder, exact | flat pieces |
| Sweep on an arc | as a turned shape, exact | flat pieces |
| Join two outlines | flat when the four corners are in one plane | else triangles, at most 0.01 from the ideal surface |
| Free curve | cubic pieces, exact formula | straight steps, at most 0.01 from the curve |

Turned and swept shapes stay in the closed list of five surfaces. The joined shape and the free curve leave the lists. They need an ADR before their code.

---

## 1. Rows and order

| Row | Content | Needs |
|---|---|---|
| B17.0 | Expected answers, by another agent, before the code | P0.272 |
| B17.18 | Named sizes: reader of formulas | P0.280, B17.0 |
| B17.4 | Named sizes: values, formulas, links | B17.18, B8.2 |
| B17.15 | Named sizes: change in one gesture, window | B17.4, B2.3 |
| B17.3 | Sketch: smooth link and slot | B8.2, B2.10, B17.0 |
| B17.12 | Sketch: cut and extend | B17.3 |
| B17.13 | Sketch: offset | B17.12 |
| B17.19 | Sketch: construction line | B8.2, B17.0 |
| B17.17 | One question for all steps that read a sketch | B10.6 |
| B17.1 | Révolution: full turn | B17.17, B17.19, B17.0 |
| B17.8 | Révolution: part of a turn, change, window | B17.1, B2.3, B2.7 |
| B17.9 | True curves of turned shapes in the checks and in STEP | B17.8, B9.5, B9.8 |
| B17.2 | Balayage: path of lines and arcs | B17.8, B17.0 |
| B17.10 | Balayage: window, true volume, STEP | B17.2, B17.9 |
| B17.11 | Raccorder: two outlines, and a plane at a distance | B17.2, B10.1 |
| B17.14 | Sketch: free curve | B17.12, B10.1 |
| B17.16 | Stop: the agent makes four objects with the window only | all rows that are not parked |

`order.md` puts B17.3 after B17.2. Nothing in B17.3 reads B17.2. This sheet recommended the named sizes, the slot and the cut directly after boxes stop 2. Decided in `order.md` 1: after B11, so that the four visits stay sufficient. `order.md` section 8 gives the order of the rows.

**Each package also does this, in the same commit:**
- it adds its names to `docs/design/registry.md`, else `RegistryNamesGateTests` fails;
- it adds its codes to `docs/diagnostics.md` and `DiagnosticCodes.cs`;
- it names its events in its ADR and in `SchemaEventsEndpoint.cs`;
- its ADR names the test that holds the decision;
- a new `Set...` of a step adds its name to the text of `W-FEATURE-REBUILD-FAILED`;
- it takes the locks of `order.md` section 5, and it adds at most 5 s of tests on Linux.

**Stop rule for each row.** Two failures of the same proof: a fresh agent tries once. Then the row is parked, and the package says what stays. Never loosen an expected number to make a test pass.

---

# PART A. RÉVOLUTION (B17.17, B17.19, B17.1, B17.8, B17.9)

## A1. What the person gets

He draws half of a knob, a jar, a wheel or a funnel. He touches the line of the axis. The app turns the outline and shows the volume. He can turn it fully or for a part of a turn. He can change the angle or the sketch later.

## A2. The whole tool

| Part | Now | Later, and why |
|---|---|---|
| Full turn around a line of the sketch or an axis of the plane | B17.1 | |
| Outline away from the axis: tube, ring | B17.19 + B17.1 | |
| Part of a turn: forward, back, middle | B17.8 | |
| Add to a part, or cut a part | B17.8, with a group: `RevolveSketch` + `Union` or `Subtract` | |
| Change of the angle, the axis, the sketch | B17.8 | |
| Two different angles, one on each side | no | rare; « Milieu » covers most needs |
| Outline with a hole inside | no | the profile is one loop. The letters (B10.3) add several loops. Use them then |
| Axis = edge of another part | no | a reference line of the sketch gives it, if the edge is in the plane |
| Helix, thread | no | bought screws and inserts cover the first objects |

Similar tools: Onshape (full, one direction, symmetric, two directions), FreeCAD (construction line or sketch axis, symmetric, two angles), SolveSpace (an outline that crosses the axis fails).

## A3. Data and commands

Names checked: none exists in the repository or in the registry.

| Command | Fields | Notes |
|---|---|---|
| `SetSketchConstruction` | sketchId (guid), itemId (guid), construction (boolean) | a line, an arc or a circle becomes a help line, or a normal one again |
| `RevolveSketch` | sketchId (guid), axis (string), cosine? (unit cosine), sine? (unit sine), place? (string), bodyName? | the id of the command is the id of the step and of the body |
| `SetRevolve` | revolveId, axis, cosine?, sine?, place? | all fields each time |
| `RemoveFeature` | exists after block B3 | |

**Construction line.** `SketchRecord.Construction` = optional list of ids, empty in old files. The solver uses these items as today. `SketchProfile` leaves them out. A deleted item leaves the list. A line of a reference is always a construction line, and the command refuses it: `E-SKETCH-CONSTRUCTION-INVALID`. If the item is a side of a turned or extruded outline, the outline opens: the step follows the present rule for a bad profile. This changes `Design.Contracts`: ADR in the same commit.

**Turn.**
- `axis` = `line:<lineId>`, `u` or `v`. The line is a side of the outline, a construction line or a reference line. `u` and `v` are the axes of the sketch plane through its origin.
- No cosine and no sine = full turn. One without the other = refused.
- |cosine² + sine² − 1| ≤ 1e-9, as for `angle` in ADR-0033. The handler divides the pair by its length. cosine 1 and sine 0 is refused: it is 0 degrees.
- `place` = `forward` (default), `back`, `middle`. For a full turn it must be empty.
- The client converts degrees into the pair. The window shows degrees again.
- Direction: right hand around the axis. A line goes from its start to its end.

No new record for the turn. The step is in the log, as `Extrude`. Events: `body.created`, `body.changed`, as today.

| Code | When |
|---|---|
| `E-REVOLVE-AXIS` | line not found, or shorter than 0.01 |
| `E-REVOLVE-TURN` | bad pair, or 0 degrees, or a place with a full turn |
| `E-REVOLVE-CROSSES` | the outline is on both sides of the axis. The message gives the item |
| `E-REVOLVE-TOUCHES` | the outline touches the axis in one point only, or a point is nearer than 0.01 but not on it. The message gives the distance |
| `E-REVOLVE-TOO-MANY` | more than 20,000 pieces |
| `E-REVOLVE-NOT-FOUND` | `SetRevolve` with an unknown id |

`E-SKETCH-PROFILE-INVALID` [REPO] stays the code for a sketch that is not solved or has no loop.

## A4. Calculation

**Step 1. Coordinates along and away from the axis.** The profile is the polygon of `SketchProfile.FindWithItems`. The axis has a point K and a direction D in the plane. For each point P, with exact fractions:

```
E = D turned by 90° in the plane, on the side of the outline
a = (P − K)·D / (D·D)          position along the axis, in units of D
d = (P − K)·E / (D·D)          distance from the axis, in units of |D|
```

The side of the outline = the sign of d for the point with the greatest |d|. The distance in mm is d·|D|. Compare squares: no square root is needed for a test.

**Step 2. Put near values together.** The solver stops at 1e-9, so a point on the axis is not exactly on it.
- Distance ≤ 0.000001 mm: the point goes on the axis (d = 0).
- Distance between 0.000001 and 0.01 mm: refuse. Test also the nearest point of an arc: |distance of the centre − radius|, if this point is on the arc.
- A line whose two ends have a distance that differs by ≤ 0.000001 mm: both take the value of the first end. It is then a true cylinder. The same for `a`: it is then a true flat ring.
- A run of such lines takes the value of its first point in the order of the loop.

**Step 3. Test the side.** All d ≥ 0 after step 2, else `E-REVOLVE-CROSSES`. The points with d = 0 must be the ends of whole lines that lie on the axis. A single point = `E-REVOLVE-TOUCHES`. Two separate runs on the axis are correct: they enclose an empty space (TURN-9).

**Step 4. Directions of the turn.** U_0 = (1, 0). Each next one is the previous one turned by a small angle, as `SketchProfile.Turn` does. The small angle comes from repeated halves:

```
half of (c, s):  c' = ± sqrt((1 + c)/2),  s' = sqrt((1 − c)/2)     c' < 0 only when s < 0
```

A full turn starts with the half (−1, 0). Halve until c ≥ 0.9951. The count is a power of two.

| Angle | 360 | 270 | 180 | 100 | 90 | 30 | 5 |
|---|---|---|---|---|---|---|---|
| Steps [CALC] | 64 | 64 | 32 | 32 | 16 | 8 | 1 |

For a part, the last direction is exactly the pair of the command. `back` starts at the pair with −sine. `middle` starts at minus one half angle.

**Step 5. Points in space.**

```
X(j, i) = K3 + a_i·D3 + d_i·(x_j·E3 + y_j·F3)       U_j = (x_j, y_j)
F3 = (D3 × E3) / |D|,  with |D| one double
```

All products are exact fractions. The two short sides of a strip are d_1·(U_{j+1} − U_j) and d_2·(U_{j+1} − U_j) in the frame E3, F3. They are parallel, so the strip is exactly flat, also when F3 has a rounding error.

**Step 6. Pieces.** For each step j and each side i:
- both ends on the axis: no piece;
- one end on the axis: one triangle;
- else one flat piece with four corners.

For a part of a turn, add two flat ends: the outline at U_0 and at the last U.

**Step 7. Two solids from one source.** Make the `KernelSolid` first. Round its points to doubles. Send these triangles to `ISolidMeshOps.CreateSolid`, as `SolidMesh.Create` does. So the names and the solid never disagree. Do not use `manifold_revolve`: ADR-0089 did not choose it, and nobody verified if it uses a sine.

**Volume for the person** (Pappus). Volume = area of the true outline x distance of its centre from the axis x sweep. `MeasureCurve.Profile` gives the area and the centre. Sweep = 2π, or the own angle of `MeasureCurve` for the pair. This function has an arctangent from sqrt and a series, and no sine. The number never enters the log. The facets give:

```
full turn, outline of lines:  V_facets / V_true = 64·sin(2π/64)/(2π) = 0.998394
```

**Limit.** At most 20,000 pieces [START], half of `PieceLimit` 40,000 (`CheckInterferenceQueryHandler.cs:161`). With 64 steps this is 312 sides. Reason: a check of two such parts must still fit.

## A5. Names of the faces after a change

| Face | Name | A sketch can lie on it |
|---|---|---|
| Side made by a line or an arc | `side` + id of the line or arc | only when flat (line square to the axis) |
| First end, last end | `start`, `end` | yes |
| Line on the axis | no face | no |

- Change of a size or an angle: all names stay.
- Full turn becomes a part: `start` and `end` appear. The other way: they go, and a sketch on them gets the existing fault of `FaceGone`.
- A turn of 180 degrees with a side on the axis: `start` and `end` lie in one plane and share an edge. They stay two faces, because their names differ.
- A square line that tilts: its face becomes a cone. A datum on it gets a fault with a reason.
- A failed rebuild keeps the last good solid with a fault and a warning, as today (`Regeneration.cs`). A check on a body with a fault is "pas vérifié".

`Brep.Of` joins pieces with the same plane AND the same name. So the 64 strips of a flat ring become one face with a hole.

## A6. Wall and gap on turned shapes (B17.9)

**The problem.** A tube 8 to 10 has a wall of 2.000 in the design. Its facets have (10 − 8)·cos(π/64) = 1.997591 [CALC]. A limit of 2.0 must not give a false "refusé", and never a false "bon".

**Wall, rule.** For a turned body with no other cut, full turn:
- `design` = the wall in the half plane, between sides of the outline that face each other, with lines and arcs. Add the mirror of the outline when matter crosses the axis. Reason: the nearest points of two surfaces around one axis can always be turned into one half plane.
- `facets` = the wall that `CheckWallsAndGaps` finds today. This is the wall in the STL file.
- `high` = design. `low` = **the smaller of the two**. Reason: between two arcs that bite into the shape, the facets add material, and the facet wall can be larger than the true one.
- low ≥ limit: bon. high < limit: refusé. Between: « ça dépend », with both numbers.
- If the facet search is not complete (`Complete` = false [REPO]): never bon.
- For a part of a turn, add the wall between the two ends to the search: it comes from the facets, which are exact there.

**Gap, rule.** Each round face has a deviation. For a turned line: `s = 0.0012258·r`, with r the greatest distance from the axis. For a turned arc, two parts: around the axis `0.0012258·r`, and along the outline `0.0012258·radius of the arc`. The constant covers the widest permitted step: 1 - sqrt((1 + 0.9951) / 2) = 0.00122575 (corrected on 2026-12-27; 0.0012045 was too small).
- A part that is **convex** (matter inside the curve) has facets inside the true shape. It goes in `v`.
- A part that is **hollow** (a hole, a groove) has facets outside the true limit. It goes in `h`.
- One face can have a part in each: the inner side of a ring made from a circle.
- For each body, v = greatest convex part around + greatest convex part along. The same for h.

```
gap_facets − (v_A + v_B)  ≤  gap_true  ≤  gap_facets + (h_A + h_B)
```

Proof: each point of the true body is at most v from the facet body, and each point of the facet body is at most h from the true body. This holds for all positions, also for axes that do not agree.

| Case [CALC] | Facets | Low | High | True |
|---|---|---|---|---|
| Shaft 9.9 in hole 10, turned half a step | 0.087955 | 0.076030 | 0.100000 | 0.1 |
| Two shafts of radius 10, side by side, both turned half a step | 0.124091 | 0.100000 | 0.124091 | 0.1 |

The second line shows why BOTH bodies count. With the correction of one shaft only, the low value is 0.112045: a false "bon" for a limit of 0.11.

**After a boolean.**
- `Union`: the rule stays true. Use the greatest v and h of the parts.
- `Subtract` and `Intersect`: the rule stays true when each cutting plane is square to the axis of the round face, or contains this axis, and each other face is farther than s. Test it exactly.
- Another cut near a round face: "pas vérifié", with the reason « coupe en biais sur une face ronde ». Do not say it before the two tests above.

**Work limit.** 150,000 tests (`CheckInterferenceQueryHandler.cs:155`), and 100,000 for the sweep of a motion (`ExactSweep.cs:15`; only B5.1 changes it). When it is reached: "pas vérifié", « trop de facettes ».

**Curves that the checks know.** `SideCurveKind` has Cylinder, Cone, Sphere (`ViewEdges.cs`). B17.9 adds:
- `Top` (optional) to `SideCurve`: a cone cut at both ends. `MeasureCurve.Surface` and `RevolvedDistance` already have this form.
- `Torus` with a second radius. The distance between two tori has no short formula: use the interval above.

## A7. STEP and STL (B17.9)

- STL: the triangles of the solid. No change.
- STEP, B17.1: flat faces and cylinder bands, which exist today. A cone, a sphere or a torus is written as flat pieces. The export says it: « 1 face courbe est écrite en facettes ». `StepExport.Write` gives bytes only today [REPO], so B17.1 changes it: it gives the bytes and the count of round faces that became facets. The window, the command line and `/export/step` show this count.
- STEP, B17.9: `CONICAL_SURFACE` (position, radius ≥ 0, half angle), `SPHERICAL_SURFACE` (position, radius), `TOROIDAL_SURFACE` (position, two radii). The half angle is an `atan` in the export. It never enters the log. It uses the own function of `MeasureCurve`, so the bytes are the same on each system.
- `StepRings` needs a band whose two borders belong to two OTHER flat faces (ADR-0270 item 2). A cone beside a cylinder shares a circle with another band. New rule: a border is a circle in one plane square to the axis, and both neighbours use the same `CIRCLE` and the same start point.
- A sphere that touches the axis has a border of no length at the pole. First form: cut the sphere in two halves by its seam. Second form: one `VERTEX_LOOP`. Take the first form that the judge program reads. If neither works: facets, and the text.
- A closed empty space inside (TURN-9): its faces stay facets, as `StepRings` leaves them out today. The text says it.
- Proof: the judge program of the pipeline (`eng/step-reader/check.js`, OCCT). It cannot say what kind a surface has: it gives triangles only, and it accepts 0.5 % today [REPO]. A file of 64 facets differs from the true round shape by 0.16 % only, so the judge of today does not see it. New rule, two checks:
  1. The judge cuts the round faces with an angle of 0.02 rad (`angularDeflection`), and accepts 0.02 % of the **true** volume. Its own triangles then cost 0.007 % on a cylinder and about 0.013 % on a sphere. 64 facets (0.16 %) fail. If a good file fails, halve the angle. Never accept more than 0.05 %.
  2. `Design.Tests/Export/StepSampleFilesTests.cs` counts `CYLINDRICAL_SURFACE`, `CONICAL_SURFACE`, `SPHERICAL_SURFACE` and `TOROIDAL_SURFACE` in the text of the file, as it does for cylinders today.
  - The limit of 0.5 % stays for the samples that hold no new surface, so the old samples do not change.
  - Planted error: a cone written as facets with no text. The two checks must fail.

## A8. Window (B17.8)

Place: bar « Dessiner », then « Plus », then « Révolution ». The icon exists in the mock-up. The tool is not drawn before B17.8.

PC:
1. He selects an outline, or a sketch is active and solved. He clicks « Révolution ».
2. The app proposes an axis: a construction line first; else the longest line of the outline that has the whole outline on one side. The line is cyan. He can touch another line, or an axis of the plane.
3. Card « Réglage », with the size of `screens.md` 5.2, near the part: « Angle », a choice « Avant / Arrière / Milieu », the volume, and the button « Créer ».
4. The shape is shown in cyan. The app runs the command on a copy (`DocumentFork`). The window calculates no geometry.
5. « Créer » sends the command. Later, a tap on the turned face and a digit, or the size action of the ring, opens the same card. « Appliquer » sends `SetRevolve`. A double click isolates the part, so it does not open the card.

Phone: the same card at the bottom, with the height of `screens.md` 5.2, value line 48, number pad 4 x 48. A line of the axis has a touch zone of 48. The part moves up so that the card does not hide it.

Help line: in « Plus » of a sketch, « Trait d'aide » changes the touched line. It is dashed.

| State | Text in the app |
|---|---|
| No outline | « Choisis d'abord un contour fermé. » |
| No axis | « Touche la ligne qui sert d'axe. » |
| No line can be an axis | « Il faut une ligne pour l'axe. Trace un trait, puis touche Trait d'aide. » |
| Ready | « Révolution : 360°, 26,8 cm³ » |
| Crosses | « Le contour passe des deux côtés de l'axe. Garde un seul côté. » |
| Touches in one point | « Le contour touche l'axe en un seul point. La pièce tiendrait par un point sans épaisseur. » |
| Too near | « Un point est à 0,005 mm de l'axe. Pose-le sur l'axe, ou écarte-le de 0,01 mm au moins. » |
| Angle 0 | « L'angle doit être plus grand que 0. » |
| Too many facets | « Cette forme demande trop de facettes. Simplifie le contour. » |
| Rebuild failed | « La forme n'a pas suivi le dernier changement. Voici la dernière forme correcte. » |

---

# PART B. BALAYAGE (B17.2, B17.10)

## B1. What the person gets

He draws the path of a handle, a hook, a frame or a gutter. He draws the outline. The outline follows the path and keeps its size.

## B2. The whole tool

| Part | Now | Later, and why |
|---|---|---|
| Path of lines and arcs in one plane, open or closed | B17.2 | |
| Sharp corner between two lines (mitre) | B17.2 | |
| Smooth bends by arcs | B17.2 | |
| Outline turned by an angle | B17.2 | |
| Hollow pipe | two sweeps and `Subtract` | a second loop needs the several loops of B10.3 |
| Rounded corner without an arc in the path | no | he adds the arc in the path |
| Path in space | no | it needs a frame with no twist in space ("double reflection"). It can use + − x ÷ and sqrt only, so it can enter later |
| Twist, change of size on the way | no | « Raccorder » covers the change of size on a straight way |
| Path with a branch | no | FreeCAD also refuses it. Two sweeps and « Réunir » |
| Path on a free curve | no | after B17.14, with the steps of the curve |

## B3. Data and commands

| Command | Fields |
|---|---|
| `SweepSketch` | sketchId, pathId, startPointId, place, cosine?, sine?, bodyName? |
| `SetSweep` | sweepId, startPointId, place, cosine?, sine? |

- `sketchId` = sketch of the outline. `pathId` = sketch of the path. They are two different sketches. Construction items of the path are left out.
- `startPointId` = a point of the path sketch. Open path: one of its two ends. Closed path: any of its corners.
- `place` = `path`: the origin of the outline sketch goes to the start point. Its u axis goes to the left of the travel, its v axis along the normal of the path plane. `place` = `drawn`: the outline stays where it is.
- `drawn` needs: the start point in the plane of the outline (≤ 0.000001 mm), and the first direction of the path square to this plane (|cross product of unit vectors| ≤ 0.000001). Closed path: only `path`.
- cosine, sine: turn of the outline around the travel. Only with `path`. None = no turn. The pair follows the rule of A3.

Codes: `E-SWEEP-PATH` (not one chain of lines and arcs, a branch, an arc with no smooth joint), `E-SWEEP-START` (rule of `drawn`, bad pair or bad start point), `E-SWEEP-TIGHT` (bend too tight; gives the radius and the reach), `E-SWEEP-SHORT` (a line is too short between two corners; gives both lengths), `E-SWEEP-SHARP` (corner turns back too much), `E-SWEEP-CROSSES` (the path meets itself), `E-SWEEP-TOO-MANY`, `E-SWEEP-NOT-FOUND`.

`FeatureGraph` and the cycle test `DatumResolver.DependsOn` must know that a sweep reads TWO sketches.

## B4. Calculation

An outline point has p = distance to the left of the travel, q = height along the plane normal.

**On a line** with left unit normal n: point = K + p·n + q·N.

**Corner between two lines.** The new point is the exact crossing of the two shifted lines (n1, n2 not of length 1):

```
X·n1 = K·n1 + p·|n1|     X·n2 = K·n2 + p·|n2|       two equations, exact fractions
shift along the line = p·tan(θ/2) = p·sinθ/(1 + cosθ)
```

Refuse with `E-SWEEP-SHARP` when 1 + cosθ < 0.1, so a turn above 154.16°. Reason: there the point of the corner is about 4.5 times the half width away.

**Arc of the path**, radius R, centre C. The same directions U_j as part A. The point is C + U_j·(R − p) when the path turns left, C + U_j·(R + p) when it turns right. All p use the same U_j, so each piece is exactly flat.

**Joint of a line and an arc, or of two arcs.** The directions must agree: |cross product| ≤ 0.000001 and same way. Else `E-SWEEP-PATH`: « Ajoute la contrainte Lisse ». The ring uses the normal of the line. With the small error of the solver, the first and last pieces of an arc are not exactly flat. An exact test decides: flat = one piece, else two triangles, cut on the shorter diagonal (tie: first corner).

**Refusals, in this order:**
1. Arc: R − reach < 0.01 mm. Reach = greatest distance of the outline to the inner side.
2. Line: for each outline point, length − shift at its start − shift at its end < 0.01 mm. Use the sign of p: in a Z path the two shifts have opposite signs and cancel.
3. The band of the path (left border at the greatest p, right border at the smallest p, and two ends) must be a simple outline in the plane. Use the exact crossing test `SketchProfile.Meet`: it is private today, and the package makes it internal. Closed path: two simple loops that do not meet.

Test 3 is careful: it can refuse a correct shape with a stepped outline. It can never accept a bad one.

**True volume** = area of the outline x length of the way of its centre. On a line: length minus the shifts of the centre. On an arc: angle x (R ∓ p of the centre).

**Limit:** 20,000 pieces [START].

## B5. Faces

Name = `side` + `GeometryKeys.Derive(outline item, path item)`. Ends: `start`, `end`. Closed path: no ends. A longer line or another radius keeps all names. A line that is cut in two keeps the name on the part that keeps its id (part D). `start`, `end`, and the sides made by a line on a line are flat: a sketch can lie on them. A circle outline or a circle path has one item, and its id is used.

## B6. Checks and export

- Each side is a plane, a cylinder, a cone, a sphere part or a torus part. B17.10 uses the table of B17.9.
- Interval: the rule of A6, with r = R + reach for a bend and the radius of a round outline along it. Bend R 10 with reach 2: 0.014455. Round outline of radius 2: 0.002409 more.
- STEP in B17.2: flat pieces and existing cylinders. B17.10: true surfaces. Between a round outline and a corner the border is an ellipse. It is in the list of curves.
- If the judge program does not accept the ellipse: facets for this shape only, and the app says it.

## B7. Window (B17.10)

« Dessiner » > « Plus » > « Balayage ». Two touches: outline, then path. If one sketch is closed and the other open, the app knows which is which. A dot shows the start. He touches the other end to change it. The card has a choice « Au début du chemin / Où il est », « Tourner », the volume, and « Créer ».

| State | Text |
|---|---|
| First touch | « Touche le contour. » |
| Second touch | « Touche le chemin. » |
| Not square | « Le contour doit être d'équerre avec le début du chemin. » + button « Mettre au début » |
| Tight | « Virage trop serré : rayon 1,5 mm, il faut plus de 2 mm. » + « Voir » |
| Short | « Ce trait est trop court entre ses deux coins : 3 mm, il faut plus de 4 mm. » |
| Corner of line and arc | « Ce coin n'est pas lisse. Ajoute Lisse. » |
| Sharp | « Ce coin se replie trop. Ouvre l'angle, ou mets un arc. » |
| Crosses | « Le chemin se recoupe pour cette largeur. » |
| Branch | « Le chemin a une branche. Fais deux balayages, puis Réunir. » |

« Voir » moves the view to the bad place and colours it.

---

# PART C. RACCORDER (B17.11)

## C1. What the person gets

He has a square opening and a round pipe. The app makes the shape between them. Examples: funnel, foot, vacuum adapter, lamp shade.

## C2. The whole tool

| Part | Now | Later, and why |
|---|---|---|
| Two outlines in two parallel planes, straight sides | B17.11 | |
| Plane at a distance from another plane | B17.11 | it does not exist today, and this tool is useless without it |
| Choice of the corner that meets the first corner | B17.11 | |
| Three outlines or more | no | several joins, then « Réunir » |
| Planes that are not parallel | no | the crossing rules are not simple. First objects do not need it |
| Smooth ends, guide lines, centre line | no | needs free surfaces. The limits refuse a general calculation of surfaces |
| Hollow | two joins and `Subtract` | `HollowBody` does not accept this shape. The app says so |

## C3. Data and commands

| Command | Fields |
|---|---|
| `LoftSketches` | sketchIds (`a,b`), match (`points`, `rays`), shift (integer), bodyName? |
| `SetLoft` | loftId, match, shift |
| `CreateDatum` [REPO: featureId, element, itemId, name] | gains offset? (length). `featureId` also accepts one of the three origin planes, with element `plane` |

`DatumReference` gains `Offset` (optional, default 0). The plane moves along its normal. The version stays 1. ADR in the same commit. The distance of a plane cannot change later in this row: that needs a `SetDatum`, which does not exist. He makes a new plane.

Codes: `E-LOFT-OUTLINES` (not two different solved outlines), `E-LOFT-PLANES` (planes not parallel within 0.000001, or nearer than 0.01), `E-LOFT-MATCH` (`points` with another number of corners; `rays` with a centre that does not see the whole outline; shift outside its range), `E-LOFT-CROSSES` (the shape crosses itself, or the test hit its limit), `E-LOFT-TOO-MANY` (twist above 163.84 mm, or more than 20,000 pieces), `E-LOFT-NOT-FOUND`.

## C4. Calculation

1. **Same way round.** Express both loops in the frame of the first plane. Reverse the second when its normal is opposite.
2. **Which corners meet.**
   - `points`: both have the same number n ≥ 3 of sides made of lines. Corner k meets corner k + shift, with shift from 0 to n − 1. The app proposes the shift with the smallest sum of squared distances. Tie: the smallest shift.
   - `rays`: from the centre of area of each outline, in all directions of the corners of both outlines. Needs: the centre is strictly on the left of each side of its outline (exact cross products). Sort by half plane, then by cross product. No angle is calculated. Shift must be 0.
   - The window proposes `points` for two outlines of lines with the same count, else `rays`.
3. **Strips.** The strip between corners k and k+1 is flat when its four corners are in one plane (exact test). Then it is one piece.
4. **Strips that are not flat.** The ideal surface is straight in both directions. With `T = |A_k + B_{k+1} − A_{k+1} − B_k|`, two triangles differ from it by at most T/4. Cut into m layers and n parts across: error ≤ T/(4·m·n). Choose m = ceil(sqrt(T_max/0.04)) for the whole shape, then n = ceil(T/(0.04·m)) for each strip. Both at most 64. This is possible up to T = 163.84 mm. Above: `E-LOFT-TOO-MANY`.
5. **Closed skin.** Two neighbour strips share the same m points on their common edge. A flat strip beside a cut strip lists these points on its border too. The two ends list the added points of the strips.
6. **Diagonal** of a small piece: the shorter one. Tie: from its first corner.
7. **Crossing.** For two outlines whose matched corners go round their centre in the same order, each level is again a simple outline. The handler tests this at each layer with the exact crossing test. A crossing refuses. A work limit also refuses: never keep a shape that was not checked. `Crossing` of `CheckInterferenceQueryHandler` does not do this: it tests only the shells of a mesh body against each other.

Why layers: a square 20 joined to a square 20 turned by 45°, height 30, `points`. With two triangles for each side the volume is 13,656.85 (or 8,000.00 with the other diagonal). The ideal is 10,828.43. With layers it is 10,835.50 [CALC].

**Volume.** Ideal: h/6·(A_bottom + 4·A_middle + A_top). It is exact for straight strips between parallel planes. For a round outline the "ideal" uses its 64 steps.

**Surface form.** All strips flat: exact. Else `BodyRecord.SurfaceForm` = `facets` (field of B10.1).

## C5. Faces

`side` + `Derive(item of A, item of B)`, `start` = first outline, `end` = second. In `rays` mode a side of A can meet two sides of B: two names, two faces. A change of size can change which sides meet. Then a name can go. A sketch or an edge on it gets its fault, never another face.

## C6. Checks and export

Interval: 0.01 in v and in h for a side that is not flat, plus 0.0012258·r for a round outline. STEP: triangles, at most 20,000 (rule of B9.8), and the app says « Cette forme est écrite en facettes ». STL: no change.

## C7. Window

« Dessiner » > « Plus » > « Raccorder ». Touch two outlines. The card shows « Décaler d'un coin » and « Créer ». A line shows which corner goes to which corner.

New plane: when he starts a sketch and touches a flat face or an origin plane, the card shows « Distance », default 0.

| State | Text |
|---|---|
| One outline | « Touche le second contour. » |
| Not parallel | « Les deux contours doivent être sur des plans parallèles. » |
| Same plane | « Les deux contours sont sur le même plan. Éloigne le second. » |
| No clear centre | « Ce contour a un creux. Coupe-le en deux formes simples. » |
| Crosses | « La forme se traverse elle-même. Décale d'un coin. » |
| Too twisted | « Les deux contours sont trop différents pour un seul raccord. » |
| Facets | « Côtés courbes : écart de 0,01 mm au plus. » |

---

# PART D. SKETCH TOOLS (B17.3, B17.12, B17.13, B17.14)

All are in « Plus » of the bar of a sketch. The 8 slots of `screens.md` do not change.

## D1. The smooth link: why a new constraint

`tangent` compares |distance of the centre to the line| with the radius. When the line and the arc already share a point, this error has no first-order change at the solution. The solver sees almost no information. An error of 1e-9 on the residual leaves an angle of about sqrt(2·1e-9/r). For r = 6 this is 0.00002 rad. Test with a copy of the method, not with the engine [CALC]:

| Constraint at a shared end | Steps of the solver | Angle error at the joint |
|---|---|---|
| `tangent` | 14 to 18 | about 0.00001 rad |
| new `smooth` | 2 to 3 | below 0.000000000001 rad |

With `tangent`, the count of free directions is also wrong in this test: 7 shown, 3 real, for a slot. The first step of B17.3 is to see both facts in the engine, before the ADR.

Add the kind `smooth`: items = two edges that share an end, no value. One of them is an arc, the other a line or an arc.

```
line and arc:  u · (C − P) = 0        P shared end, u unit direction of the line, C centre
two arcs:      cross(C1 − P, C2 − P) / (|C1 − P|·|C2 − P|) · min(r1, r2) = 0
```

Do not change the equation of `tangent`. An old file must give the same bits.

Side: the equation accepts a smooth joint and a joint that turns back. The start position decides. After the solve, test the sign: the two directions of travel must agree. If not, refuse with `E-SKETCH-CONSTRAINT-INVALID` and restore the sketch.

French word: « Lisse », in the list of « Contrainte ». In `AddSketchConstraint` the kind is `smooth`. ADR-0033 item 3 changes.

## D2. Slot (« Rainure »)

One gesture: first centre, second centre, width. The window sends ONE group of existing commands: 6 points, 2 lines, 2 arcs, 4 `smooth`, 1 `equal`, 1 `distance` between the centres, 1 `radius`.

Count [CALC]: 12 unknowns. Conditions: 2 for the ends of the arcs on their radius, 4 smooth, 1 equal, 1 distance, 1 radius = 9. 3 left: the place (2) and the direction (1). He can add « Horizontal ».

Radius = width / 2. Total length = distance + width. The value has a choice « Entre centres » / « Longueur totale » [TASTE: « Longueur totale » first, because a caliper measures it].

Refuse: width ≤ 0.01; distance between centres ≤ 0.01 (then « C'est un cercle. »).

The group is built by a function in `Design.Core/Sketch/SketchShapes.cs`, not in the window. The query `ProposeSketchShape` {sketchId, shape `slot`, x1, y1, x2, y2, width} gives it as `steps`, also to the agent.

## D3. Cut and extend (« Couper », « Prolonger »)

He touches the piece that must go. The app cuts to the nearest crossing on each side. If there is no crossing, the whole line goes. FreeCAD does the same.

| New thing | Fields | Reason |
|---|---|---|
| Command `SetSketchEdgeEnds` | sketchId, itemId, startId, endId | the line or arc KEEPS its id, so the face keeps its name |
| Query `ProposeSketchCut` | sketchId, itemId, x, y | gives the steps, and what will be lost |
| Query `ProposeSketchExtend` | sketchId, itemId, x, y | to the first edge met, from the end nearest to x, y |

Result: `steps` = a list of commands in the form that a proposal uses today (`ProposalsEndpoint.cs`), and `lost` = the constraints that go. The window sends `steps` with `ApplyGroup`. The assistant sends them as a proposal.

Crossings:
- line and line: exact fraction;
- line and circle: t = (−B ± sqrt(B² − A·C)) / A, with A = d·d, B = f·d, C = f·f − r², f = start − centre;
- circle and circle: on the line of the centres at (D² + r1² − r2²)/(2D), then ± sqrt(r1² − that²).

A crossing on an arc counts only if it lies on the arc. A touch (distance to the circle within 1e-9) is one crossing. Two crossings nearer than 0.01 count as one.

Result:
- **An end goes:** a new point at the crossing, `pointOn` the cutting edge, then `SetSketchEdgeEnds`. Only then is an old point deleted that nothing uses: deletion of a point takes its lines with it.
- **The middle goes:** the longer part keeps the id. Tie: the part with the old start. The other part is a new line with a new id, with two `pointOn` on the first line. For an arc, the new part has the same centre point.
- **A circle is cut:** it becomes an arc with a new id. The face loses its name. The app says it before.
- **Constraints:** those on points stay. `equal` and `midpoint` of the cut line go, and `lost` names them. `distance` of the whole line (one item) becomes a `distance` between its two old points if both stay; else it goes.

Codes: `E-SKETCH-CUT-NONE` (extend: no edge is met), `E-SKETCH-EDGE-ENDS-INVALID` (equal ends, points not in this sketch, line shorter than 0.01, arc ends at different radii after the solve).

A free curve cannot be cut in this version: « Une courbe libre ne se coupe pas encore. Mets un point à cet endroit. »

## D4. Offset (« Décaler »)

He touches an outline and types 2, with a side. The app makes a parallel copy.

| Query | Fields | Result |
|---|---|---|
| `ProposeSketchOffset` | sketchId, items (`id,id`), distance (length, + to the outside of a loop or to the left of a chain), corners (`sharp`, `round`) | `steps`, `largest` (greatest possible distance), `lost` |

The log holds only existing commands and `smooth`.

- Line: moved by d along its normal. Links: `parallel`, and `distance` d from one end of the copy to the source line. `distance` has no sign: the start position decides the side, so the new points start at their exact place.
- Arc: same centre point, radius r + d or r − d.
- Corner of two lines: the crossing of the moved lines. With `round` and an outside corner: an arc with its centre at the old corner.
- Joint that was smooth: `smooth`. Circle: same centre, `radius` r ± d.
- A link that the others already give is left out. First test of the row: the solver accepts the copy, and its freedom is 0.

The copy follows the source when the source changes. All its `distance` values can use one named size.

**Greatest distance to the inside:** for each line with length L between two corners, L / (tan(θ1/2) + tan(θ2/2)), when the sum is above 0; for arcs: r. Take the smallest. Rectangle 40 x 20: 10. Trapezoid 60/40 with height 20: 10 [CALC]. Then the exact crossing test on the result. If it fails, find the greatest good distance by 40 halvings, and say « environ ».

At or above the greatest distance: `E-SKETCH-OFFSET-TOO-FAR`. The app does not remove small edges by itself. Reason: a face that disappears would break names without a word.

A free curve has no offset in this version. The app says it.

## D5. Free curve (« Courbe libre »)

He places points. The curve goes through all of them.

**Record.** `SketchCurve(Id, Points, SmoothStart?, SmoothEnd?)`. `Points`: 2 to 64 ids. First = last: closed curve, with at least 3 different points. `SmoothStart` = id of the neighbour line or arc at the first point: the curve leaves in its direction. `SketchRecord.Curves` is an optional list, empty in old files. (The old code `E-SKETCH-CURVE-INVALID` is about circles and arcs. It does not change.)

**Commands.** `AddSketchCurve` {sketchId, points, smoothStart?, smoothEnd?}; `SetSketchCurve` {sketchId, curveId, and the same}. Deletion: `DeleteSketchItem`. Deletion of one of its points: the curve goes too, as a line does. To take away one point, the window sends `SetSketchCurve`, then deletes the point.

**Formula.** Centripetal Catmull-Rom, written as cubic pieces. For the piece from P1 to P2 with neighbours P0, P3:

```
h01 = sqrt(|P1 − P0|)   h12 = sqrt(|P2 − P1|)   h23 = sqrt(|P3 − P2|)
v1 = (P1−P0)/h01 − (P2−P0)/(h01+h12) + (P2−P1)/h12
v2 = (P2−P1)/h12 − (P3−P1)/(h12+h23) + (P3−P2)/h23
control points:  P1,  P1 + v1·h12/3,  P2 − v2·h12/3,  P2
```

Only + − x ÷ sqrt. Open end: P0 = 2·P1 − P2. Smooth end: v = u·|P2 − P1|/h12, with u the unit direction of the neighbour. Two points with free ends give a straight line.

Why this one: inside one piece it has no cusp and no loop (published result, and 0 loops in 20,000 random tests; the plain form gave 84 and 92 in two runs) [CALC]. One moved point changes four pieces at most. The direction is continuous. The curvature is not. [TASTE: local and predictable, rather than a little smoother.]

**Steps.** M = greater of |B0 − 2B1 + B2| and |B1 − 2B2 + B3|. n = ceil(sqrt(0.75·M/0.01)), from 1 to 64. Error ≤ 0.01. When n would be more than 64: `E-SKETCH-CURVE-TOO-LONG`: « Ajoute un point ».

Measured error in three cases: 0.0089, 0.0082, 0.0081 [CALC].

**True area**, for each cubic piece with control points a, b, c, d and [p q] = p.x·q.y − p.y·q.x:

```
area = ( 6[ab] + 3[ac] + [ad] + 3[bc] + 3[bd] + 6[cd] ) / 20
```

**Limits.** Points nearer than 0.01: refused. The curve crosses itself or another edge: the profile test refuses with the two items, as today. Constraints act on its points only.

**Solid.** Extrude, turn, sweep outline and join use the steps. `side` + id of the curve = ONE curved face. STEP: flat strips, said by the app. Checks: 0.01 in v and in h, and for a turned free curve also `0.0012258·r`. The volume shown uses the steps, unless the shape is an extrude.

Limits page: a fourth sketch curve, fixed degree 3, through its points, no list of knots. This is not the "general calculation of surfaces" that the limits refuse.

## D6. Window of the sketch tools

| Tool | Gesture | Texts |
|---|---|---|
| « Trait d'aide » | touch a line | « Ce trait sert de guide. Il ne fait pas partie de la forme. » |
| « Rainure » | touch, touch, type the width | « Touche le premier centre. », « Largeur », « Longueur totale » |
| « Couper » | touch the piece to remove; the piece turns grey first | « Touche ce que tu veux enlever. », « Ce cercle devient un arc. Le trou perd son nom : 1 esquisse posée dessus est à revoir. » |
| « Prolonger » | touch an end | « Rien à rencontrer dans cette direction. » |
| « Décaler » | touch the outline, type, side button | « Décalage », « Coins vifs », « Coins ronds », « 10 mm au plus pour ce contour. » |
| « Courbe libre » | touch points, « Terminé » | « Touche les points. Touche le premier pour fermer. », « La courbe se croise ici. » |

Phone: the same tools, touch zones of 48. While he drags a point, the value line shows x and y.

---

# PART E. NAMED SIZES (B17.18, B17.4, B17.15)

## E1. What the person gets

He writes « paroi = 3,2 » once. The box, the lid and the groove use it. He changes it to 4. Everything follows, with one undo.

## E2. The whole tool

| Part | Now | Later, and why |
|---|---|---|
| Named lengths, numbers | B17.4 | |
| Formulas with + − × ÷ ( ) min max | B17.18 | |
| Link to a length or count of a step or a sketch | B17.4 | |
| Shared by all parts of the project | B17.4 | |
| See what will change before the change | B17.15 | |
| Named angles | no | an angle is a cosine and a sine in the engine. It needs the own sine of S1.3 |
| Several versions of an object: S, M, L | no | next step: one list of values for each version. The record does not block it |
| Shared between two projects | no | copy the sizes by a file later |
| Link to a rule of the making (gap, least wall) | no | the making has its own data (B2.1). A formula can later read it |

Others: FreeCAD has sets of values and formulas, and refuses 2 mm + 4. Onshape has variables with a name and a type. SolveSpace has formulas in a size.

## E3. The main decision

**The geometry is the truth. The formula is a wish.** The log holds the NUMBER in each step, as ADR-0032 item 2 says. The formula is a text beside it. A replay never evaluates a formula. So an old file gives the same shape, also if the evaluator has a fault.

A link has a state that is calculated when it is read, never stored:
- « suit »: the number of the step = the value of the formula, same bits;
- « ne suit plus »: it is different.

A missed update is visible. It cannot give a false "bon", because all checks read the real shape.

## E4. Records

```
NamedSizeRecord(Id, Name, Formula, Kind)              Kind = length | number
SizeLinkRecord(TargetId, Field, Formula)              key = TargetId + Field
```

- Both are optional lists of the document. Old files have none.
- `Formula` is stored with a decimal point and a comma between arguments. A size is stored by its id: `{id}+2*{id2}`. A new name breaks nothing.
- `TargetId` = id of a step, or of a constraint of a sketch.
- Events: `named-size.created`, `.changed`, `.removed`; `size-link.changed`, `.removed`.

## E5. Commands and queries

| Name | Fields |
|---|---|
| `AddNamedSize` | name, kind, formula |
| `SetNamedSize` | namedSizeId, name, formula |
| `RemoveNamedSize` | namedSizeId, users (`refuse` default, `keep`) |
| `SetSizeFormula` | targetId, field, formula. Empty = remove the link, keep the number |
| `GetNamedSizes` (query) | gives id, name, formula as shown, value, kind, users, and links with their state |
| `ProposeNamedSizeChange` (query) | namedSizeId?, formula?. Gives `steps` and `changes` (thing, field, old, new). No `faults`: see E7 |

`users = keep`: each formula that used the size gets its formula in parentheses in place of the name. A fraction such as 1/3 stays exact.

The formula in a command holds names or `{id}`. The handler stores ids.

| Code | When |
|---|---|
| `E-NAMEDSIZE-NAME` | empty, too long, wrong sign, already used, reserved |
| `E-NAMEDSIZE-FORMULA` | cannot be read, unknown name, division by zero. Gives the position |
| `E-NAMEDSIZE-UNIT` | mm x mm in a length, a length in a count |
| `E-NAMEDSIZE-CIRCLE` | gives the chain « a → b → c → a » |
| `E-NAMEDSIZE-COUNT` | a count that is not whole, such as 7/2. Gives the number, 3.5 (row B17.18 chose the code) |
| `E-NAMEDSIZE-USED` | removal of a used size. Gives the users |
| `E-NAMEDSIZE-FIELD` | this field cannot have a formula |
| `E-NAMEDSIZE-LINKED` | a direct change of a linked field, with a number that is not the value of its formula |
| `E-NAMEDSIZE-LIMIT` | too many, or numbers too long |
| `E-NAMEDSIZE-NOT-FOUND` | unknown id |
| `W-NAMEDSIZE-NOT-FOLLOWED` | the size changed, and N links do not follow yet |

**`E-NAMEDSIZE-LINKED`** is one test in `CommandBus`, before the handler, after the test of missing fields. It is skipped when an entry of a log applies (`SketchResults.ApplyingEntry`). It compares each linked field with the PRESENT value of its formula. So a group with `SetNamedSize` first passes. The message says: remove the formula first, or change the size.

**What can have a formula.** One table in `Design.Core/Sizes/SizeFields.cs`:

| Target | Field | Command that sets it |
|---|---|---|
| constraint `distance`, `radius` | value | `SetSketchConstraintValue` |
| extrude | distance | `SetExtrudeDistance` |
| box | sizeX, sizeY, sizeZ | `SetBoxSize` |
| cylinder | radius, height | `SetCylinderSize` |
| chamfer, round, hollow, lid, repeat, if their rows are done | each length and count field | `SetChamfer`, `SetRound`, `SetHollow`, `SetLid`, `SetRepeat` |
| distance of a plane | none | only after a `SetDatum` exists |

A test reads the catalogue. Each command `Set…` with a field of unit `length` or `count` must be in the table, or in a list of exceptions with a reason. So a new tool cannot forget it. A command with several fields keeps the present value of the fields that have no formula.

## E6. Calculation

- **Numbers:** exact fractions of whole numbers (`BigInteger`). 3.2 is 32/10. At the end, the nearest double. So 0.1 + 0.2 gives 0.3 [CALC].
- **No sqrt and no pi** in a named formula: they are not exact fractions. The number pad of ADR-0032 keeps them for a typed value.
- **Units:** each part of a formula has a power of length. A name of kind length has 1, a number 0. + − min max need the same power. A bare number beside a length counts as mm. × adds the powers, ÷ subtracts them. The result of a length must have 1, or be a bare number. `place/jeu` is a number. `place*jeu` is refused as a length.
- **Counts:** the exact value must be whole. 7/2 is refused: « 3,5 n'est pas un nombre entier ». No silent rounding.
- **Circle:** follow the names. A name that is already open closes the circle. Refuse when the formula is written.
- **Order:** the first step is `SetNamedSize`. The others follow the order of the feature list.
- **Limits** [START]: 200 sizes, 1,000 links, 64 characters for a formula, 512 bits for each number.

**Names.** Letters of all languages, digits and `_`. The first sign is a letter. At most 32 signs. Two names that differ only by capital letters are the same. Reserved: `min`, `max`, `pi`, `sqrt`. « épaisseur » is accepted. Compare after Unicode form C.

**Typing.** In French: `2,5` is a number, `;` separates two arguments, `×` and `÷` are accepted. In English: `2.5` and `,`. Both give the same stored text.

## E7. The change in one gesture

1. `ProposeNamedSizeChange` reads the document. It calculates all values and makes the list of commands.
2. **The host runs these steps on a copy (`DocumentFork`)** and lists each part that would fail. The query does not do it: a query handler has no factory of backends, no log and no assets, and `docs/limits.md` says that a query changes no state and never replays. The window makes the copy as for each cyan preview (A8, step 4). The assistant applies the steps in its own working copy, and its proposal has the same preview.
3. The window shows the list. « Appliquer » sends `steps` with `ApplyGroup`: all or nothing, one undo.
4. A step that is accepted but gives a shape with a fault keeps today's rule: last good shape, warning, « pas vérifié ». The list says it before he accepts.

With no argument the query gives the steps that make all links follow again. This is the button « Recalculer ».

Each command rebuilds its followers. Ten links give ten rebuilds. Measure it on the phone. If one change takes more than 1 s for the box with lid: group the rebuilds in `Regeneration.Edit`, in a new row.

The assistant uses the same query. It proposes, the person accepts.

**Removal of a step that has a formula:** its links go with it, in the same command. Undo brings both back.

## E8. Window

« Cotes » is a button that is always visible on the PC. A touch opens the panel, with rows of 30. No column is open by default. Phone: « Cotes » in the menu ⋯, rows of 48.

A row: name, value, formula in grey, number of uses. Touch the number of uses: the parts are outlined.

In any value line: type `=` or touch « ƒ », and choose a name. The value line then shows « paroi = 3,2 ». A linked field has the small sign « ƒ ».

| State | Text |
|---|---|
| Empty panel | « Aucune cote nommée. Donne un nom à une cote pour la réutiliser. » |
| New | « Nom », « Valeur ou formule » |
| Before a change | « 4 cotes vont changer dans 2 pièces. » + list « Couvercle, largeur : 62,87 → 62,07 » + « Appliquer » |
| One part would fail | « Le couvercle ne se construit plus avec cette valeur. » + « Voir » |
| Number typed over a formula | « Cette cote suit « paroi ». Changer paroi, ou détacher ? » Buttons « Changer paroi », « Détacher » |
| Circle | « Boucle : a → b → c → a. Une cote ne peut pas dépendre d'elle-même. » |
| Used size | « paroi sert à 4 cotes. » Buttons « Garder les valeurs », « Fermer » |
| Does not follow | « 2 cotes ne suivent plus. » + « Recalculer » |
| Unit | « mm × mm donne une surface, pas une longueur. » |

« Annuler » means undo only, so a dialog closes with « Fermer ».

---

## 2. Places in the code that must learn the new steps

A new step that reads a sketch must be known where `ExtrudeCommand` or the kind "Extrude" is known today [REPO, found by search]:

- `Design.Core/Features/`: `FeatureList.cs` (:83, 135, 138, 142), `Dependants.cs:125`, `KernelProjection.cs` (solid, curves, placed form, design, frame), `Regeneration.cs` (`Edit` holds `ExtrudeCommand` in five functions).
- `Design.Core/Queries/`: `GetFeaturesQueryHandler.cs:64`, `MeasureCurve.cs`, `CutMass.cs:297`, `ProposeSheetDimensionsQueryHandler.cs:70`.
- `Design.Core/Sketch/`: `DatumResolver.cs`, `FaceFinder.cs:49`, `FeatureGraph.cs:40`, `SketchRebuild.cs`.
- `Design.Core/Commands/PrimitiveSize.cs:33`, `Design.Core/Hosting/HandlerCatalog.cs:56`.
- `Client.App/`: `SketchActions.cs:198`, `FaceDrag.cs:55`, `HistorySteps.cs:143`, `SessionScreen.cs` (:537, 923), `WindowDispatch.cs:800`, `Ui/WindowUi.Command.cs:184`, `Ui/WindowUi.Ring.cs:568`.

Row B17.17 replaces the tests on the sketch by one question, `ISketchFeature.SketchIds` (one id for extrude and turn, two for sweep and join). A place that needs the distance of an extrude keeps its own test. No behaviour change, all replays byte for byte the same. A test lists all commands with this property and checks that each place answers for them. B17.17 changes the engine files only. B17.8 and B17.10 change the app files.

Each new case in `KernelProjection.Solid` must be a method of its own, because of the size of the stack frame [REPO rule in the file].

## 3. Determinism

- New lines in `CrossPlatformProbe.cs` only at a stop row (B17.16): a jar, a part of a turn on a slanted plane, a rod with a bend, a square to a circle, a free curve, a slot.
- Before that, each row has a test that compares the exact bits of its points with a stored list. The pipeline runs it on its three systems.
- The formula evaluator uses whole numbers. The change to a double must be the correctly rounded one. Test 1/3, 0.3 and 106.4 on each platform.

## 4. Speed, to measure and to write in the ledger

No time is known today. Measure on the PC and on the reference phone, release build: jar of 192 strips; knob of 1,088 strips; rod of 1,280 pieces; square to circle of 2,400 pieces; a cut of a box by the knob; change of « place » with 10 links. If a cut takes more than 10 s on the phone, the row is not done: reduce the steps of the outline arc, never the 64 steps of the turn.

## 5. What to say when a tool is missing

| Wish | Text |
|---|---|
| Path in space | « Le chemin doit rester à plat pour le moment. Un chemin dans l'espace demande un autre calcul, prévu plus tard. » |
| Thread | « Pas de filetage dessiné. Utilise un insert ou une vis du commerce. » |
| Outline with a hole | « Un seul contour à la fois. Fais la forme pleine, puis Trou ou une découpe. » |
| Three outlines | « Raccorde deux par deux, puis Réunir. » |

## 6. The stop B17.16

The agent makes four objects with window commands only, on PC and phone, and shows the pictures:
1. A jar with a lid, from three named sizes.
2. A hook: rod with two bends, and a plate with two slots.
3. A funnel: circle to square, hollow by two joins and a cut.
4. A knob with a free curve outline.

For each: volume against the case, checks with their words, STL and STEP opened by the judge program, one change of a named size, one undo. Each lack becomes a row. The page shows the choices of section 8.

## 7. Texts of the plan and the repository that change

| Place | Change | Row |
|---|---|---|
| `docs/limits.md`, "Limits that the owner reads again" | remove the row "Turned shapes". "Revolve a sketch" is already in the list of operations | B17.1 |
| `docs/limits.md`, "The geometry", the lines "Surfaces", "Curves" and "Operations" | a joined shape or a free curve can have a side that is none of the five surfaces, marked `facets`; a free curve of fixed degree 3; operations: sweep, join | B17.2, B17.11, B17.14 |
| `docs/CHARTER.md` | no change: since v0.623 it holds no list of surfaces, curves or operations | - |
| `docs/roadmap.md`, row K7 | closed by B17.1 | B17.1 |
| ADR-0033 items 2 and 3 | kind `smooth`; construction items; item `curve` | B17.3, B17.19, B17.14 |
| ADR-0040 item 1 | construction items are left out; a free curve can be an edge, or a closed one a profile | B17.19, B17.14 |
| ADR-0032 item 2 | the log can hold the text of a formula beside the number. A replay never evaluates it | B17.4 |
| ADR-0051 items 1 and 4 | faces of the new steps; origin plane as reference; optional offset | B17.1, B17.11 |
| ADR-0270 item 2, ADR-0143 item 1 | shared circle between two bands; `Torus` and `Top` | B17.9 |
| `StepExport.cs` descriptions | one more text for other surfaces. A file with none of them keeps its bytes | B17.9 |
| `docs/diagnostics.md:8` | tokens `REVOLVE`, `SWEEP`, `LOFT`, `NAMEDSIZE` | each row |
| `registry.md` | all names of this sheet; areas `Features`, `Sketch`, `Sizes`; prefixes `TURN-`, `SWEEP-`, `LOFT-`, `SKT-`, `SIZE-` | P0.272 or B17.0 |
| `order.md` | the rows of section 1: done | - |
| `screens.md`, « Plus » of a sketch | « Rainure », « Couper », « Prolonger », « Décaler », « Courbe libre », « Trait d'aide ». « Lisse » joins « Contrainte »: done | - |

## 8. Choices shown at the next stop

[TASTE] The axis is proposed. Angle 360 by default. The slot asks for the total length first. A cut line keeps its name on its longer part. Offset with sharp corners by default. The free curve moves only near the moved point. The join shows a line between the first corners. The sign ƒ marks a linked field. A number typed over a formula asks first.

Not taste: 64 steps for a full turn. « Ça dépend » between the design and the facets. The log holds the number. No small edge goes away without a word. Flat path and parallel planes in the first version.

## 9. What is not proven

- No number comes from the app. B17.0 calculates all cases again.
- The solver test used a copy of the method. See it in the engine first.
- The offset copy has more conditions than unknowns. Not tested in the engine.
- The new test in `CommandBus` touches the heart of the engine. If the review refuses it, the state « ne suit plus » alone is enough and safe.
- The STEP form of a sphere at its pole is open. The judge program decides.
- The work limits can be too small for a knob in a tight hole. Then: « pas vérifié ».
- All times are unknown.
- A hollow funnel needs two joins and a cut. This is heavy for the person.
- `RoundEdges` and `ChamferEdges` on the new shapes follow the present rule: edges of two flat faces only.

## 10. Sources

| Source | State |
|---|---|
| Repository files named here, d617d28f | read |
| Plan files `order.md`, `registry.md`, `screens.md`, limits | read; they can still change |
| Planning scripts of the draft and of the check, not part of the repository (`turn.js`, `walls.js`, `rest.js`, `l4.js`, `last.js`) | run; volumes agree |
| Onshape help: revolve, loft | read through a page summary |
| Onshape help: sweep, variable, slot, offset, trim, spline | from the draft, not opened again |
| FreeCAD documentation on GitHub: PartDesign_Revolution, PartDesign_AdditivePipe, Sketcher_Trimming, Std_VarSet, Expressions | read through a page summary |
| FreeCAD: PartDesign_AdditiveLoft, Sketcher_Offset | from the draft, not opened again |
| SolveSpace reference manual | read through a page summary. Its tangent needs a shared end; it has construction lines |
| STEP Tools: conical, spherical, toroidal surface | read through a page summary |
| Yuksel and others, page on Catmull-Rom curves | page read through a summary, paper not read |
| Wang and others 2008, frames with no twist | abstract only, used for later work |

# CASES
- TURN-1. Rectangle 0..10 x 0..20, full turn around its side of 20. True volume 6283.185307. Facets 6273.096981. 64 strips and 128 triangles. Faces: 1 cylinder, 2 discs, no face on the axis. Planted error: 2 pi replaced by 64 x sin(2 pi/64) in the true volume.
- TURN-2. Rectangle 8..10 x 0..30, full turn. True 3392.920066. Facets 3387.472370. Facet wall 1.997591, design wall 2.000000. 4 faces. Planted error: the wall of the design read from the facets.
- TURN-3. Trapezoid 10 to 5, height 12, full turn. True 2199.114858. Facets 2195.583943. The slanted side is a cone cut at both ends. Planted error: cone with an apex.
- TURN-4. Half disc of radius 10 with its flat side on the axis. True 4188.790205. Facets 4171.995762. 1,920 strips and 128 triangles. Planted error: the arc closed by a point not on the axis.
- TURN-5. Circle of radius 3, centre at 12 from the axis `v`. True 2131.834551. Facets 2124.994270. 4,096 strips, one face. Planted error: a circle alone is refused.
- TURN-6. Tube 8..10 x 30, 90 degrees (cosine 0, sine 1). True 848.230016. Facets 846.868092. 16 steps. Faces `start` and `end` of 60 mm2 each. Planted error: last direction taken from the repeated turns, not from the command.
- TURN-7. The same, 270 degrees (cosine 0, sine -1). True 2544.690049. Facets 2542.391318. 64 steps. Planted error: sign lost in the half angle, which gives 90 degrees.
- TURN-8. The same, 100 degrees. True 942.477796. Facets 942.010588. 32 steps. `middle`: the two ends are mirror images in the plane of the sketch within 1e-9. Planted error: `middle` starts at 0.
- TURN-9. C-shaped outline (0,0)(10,0)(10,20)(0,20)(0,15)(5,15)(5,5)(0,5). True 5497.787144. Facets 5488.959858. 128 strips and 256 triangles. Two closed skins: a closed empty space inside. Accepted, with the notice of an empty space with no exit. STEP: the faces of the empty space stay facets, and the text says it. Planted error: two runs on the axis refused.
- TURN-10. Jar (0,0)(30,0)(30,60)(28,60)(28,2)(0,2). True 26791.502150. Facets 26748.485527. 192 strips and 128 triangles. Wall 2, floor 2. Planted error: a side on the axis gives a face.
- TURN-11. Knob: radius 12, height 15, edge rounded by an arc of 3. True 6648.346766. Facets 6636.895443. 1,088 strips and 128 triangles. Planted error: the true volume uses the steps of the arc.
- TURN-12. Rectangle -1..10: refused, `E-REVOLVE-CROSSES`, names the line. Planted error: absolute value of the distance.
- TURN-13. Triangle with one corner on the axis: refused, `E-REVOLVE-TOUCHES`. Circle that touches the axis: refused. Planted error: only the corners are tested, so the circle passes.
- TURN-14. Point at 0.005 from the axis: refused with 0.005. Point at 0.0000005: put on the axis, volume of TURN-1 within 1e-6 relative. Planted error: no snap, which leaves a hole of 0.000001.
- TURN-15. TURN-2 in a plane tilted 3-4-5: same volumes within 1e-9 relative. Each strip exactly flat with fractions. Same bits on all platforms.
- TURN-16. Cosine 1, sine 0: refused. Cosine without sine: refused. Pair (0.8, 0.7): refused. Pair (0.6, 0.8) with `place` middle: accepted. Full turn with a place: refused.
- TURN-17. Sketch on the flat ring of TURN-2, then height 30 to 40: the sketch follows. Then the top line is tilted: the sketch gets a fault and keeps its last place. Undo: no fault. Planted error: the name goes to another face.
- TURN-18. TURN-2, limit of wall: 1.9 gives bon; 2.0 gives ça dépend with 1.998 and 2.000; 2.1 gives refusé. Planted error: only the design wall is read, and 2.0 gives bon.
- TURN-19. Shaft 9.9 in hole 10, shaft turned by half a step. Facets 0.087955. Interval 0.076030 to 0.100000. Limit 0.07: bon. 0.09: ça dépend. 0.11: refusé. Planted error: the two corrections exchanged.
- TURN-20. Cone shell with parallel sides (10,0)(12,0)(7,10)(5,10). True volume 1068.141502, facets 1066.426487. Design wall 1.788854, not 2. Planted error: wall measured square to the axis.
- TURN-21. Outline of 313 lines, none on the axis, full turn: 20,032 pieces, refused. 312 lines: 19,968, accepted.
- TURN-22. STEP of TURN-1, 3, 4, 5, 10, 11 read by another program: one solid, true volume within 0.02 % with the judge at 0.02 rad (A7), right count of cylinders, cones, spheres, tori in the text of the file. First part, at B17.1: the count of facet faces and the text are present for 3, 4, 5, 11, and absent for 1 and 10. Planted errors: facets written with no text; the judge left at 0.5 %, which accepts 64 facets.
- TURN-23. Two shafts of radius 10, side by side, true gap 0.1, both turned by half a step. Facets 0.124091. Interval 0.100000 to 0.124091. Limit 0.09: bon. 0.11: ça dépend. 0.13: refusé. Planted error: the correction of one shaft only gives 0.112045, and 0.11 answers bon.
- TURN-24. TURN-2 with a line at 0 as the axis. Without `SetSketchConstruction`: `E-SKETCH-PROFILE-INVALID`. With it: volumes of TURN-2. A `distance` of 8 between the axis and the inner side becomes 7: true volume 2 pi x 8.5 x 3 x 30 = 4806.636760. Planted error: the construction line is still an edge.
- TURN-25. Shaft with a groove (arc of radius 3 that bites into it): the low value of the wall is never above the design wall, for 100 random grooves. Planted error: the facet wall alone is the low value.
- TURN-26. TURN-10 cut by a slanted plane that meets the round side: the gap answer is pas vérifié with its reason. Cut by a plane square to the axis: the interval is used.
- TURN-27. TURN-1, 180 degrees: true 3141.592654, 32 steps. `start` and `end` lie in one plane and stay two faces of 200 mm2 each. Planted error: they become one face of 400.
- SWEEP-1. Outline 4 (left-right) x 2, centred, path 30, corner 90 degrees, 20. Volume 400 exactly. 8 flat sides. Planted error: corner ring square to the first line.
- SWEEP-2. The same outline moved 1 to the inner side. Volume 384 exactly. Planted error: length of the path in place of the length of the centre.
- SWEEP-3. Circle of radius 2, path 20, arc of radius 10 for 90 degrees, 30. True 825.710619. Facets 824.068427. 19 rings. Planted error: no ring at one joint.
- SWEEP-4. Outline 4 x 2 on the path of SWEEP-3. True 525.663706. Facets 525.461940. 72 flat pieces.
- SWEEP-5. SWEEP-3 with an error of 1e-10 on the points of the path: accepted, 1,024 flat pieces and 256 triangles, volume of SWEEP-3 within 1e-8. Closed solid. Planted error: strip declared flat with no test.
- SWEEP-6. Corner that turns by 53.13 degrees (3-4-5), lengths 40 and 75, outline 4 x 2. Volume 920 exactly.
- SWEEP-7. Z path 30, 3, 30 with half width 2, height 2: accepted, 504, shortest side 3. U path 30, 3, 30: refused, `E-SWEEP-SHORT`, 3 for 4. U path 30, 5, 30: accepted, 520, shortest side 1. Planted error: absolute value of p, which refuses the Z.
- SWEEP-8. Closed frame 100 x 60, outline 10 x 5 centred. Volume 16000 exactly, 16 flat sides, no ends. Planted error: two ends inside the frame.
- SWEEP-9. Closed triangle (0,0)(70,0)(31,47), outline 10 x 5 centred. Length 187.376479. Volume 9368.823949.
- SWEEP-10. Arc of radius 1.5 with reach 2: refused, both numbers in the text. Radius 2.005: refused. Radius 2.02: accepted.
- SWEEP-11. Path that crosses itself: refused. Two legs 3 apart with half width 2: refused. Planted error: only the middle line is tested.
- SWEEP-12. Turn of 150 degrees between two long lines: accepted. 155 degrees: refused, `E-SWEEP-SHARP`.
- SWEEP-13. `drawn` with the outline tilted 1 degree: refused, with the button. Line and arc joined with 1 degree of error: refused. Path with a branch: refused.
- SWEEP-14. Path line 30 changed to 50: all face names stay, a sketch on `end` follows. Planted error: the name uses the place in the list.
- LOFT-1. Square 20 to square 10, planes 30 apart. Volume 7000 exactly. 4 flat sides, 6 faces, exact.
- LOFT-2. Square 20 to circle of radius 8, height 30, `rays`. Ideal with 64 steps 8826.880690. With a true circle 8831.014777. Facets 8823.87 within 0.01, 6 layers, 2,400 pieces, `SurfaceForm` = `facets`. Planted error: one layer only, 8761.92.
- LOFT-3. Rectangle 40 x 20 to circle of radius 8, height 30. Ideal 13857.492014. Facets 13854.74 within 0.01. 68 directions, 10 layers, 4,720 pieces.
- LOFT-4. Square 20 to square 20 turned 45 degrees, height 30, `points`. Two shifts have the same sum: the smallest is taken. Ideal 10828.427125. Facets 10835.50 within 0.01, 20 layers, 3,200 pieces. Planted error: two triangles for each side, 13656.85 or 8000.00. The same outlines with `rays`: ideal 12242.640687, facets 12235.43 within 0.01.
- LOFT-5. LOFT-1 with the second outline drawn the other way round: same solid as LOFT-1. Planted error: a match turned by half a turn, volume 3000.
- LOFT-6. Square 20 to triangle (0,12)(-10,-6)(10,-6), height 20, `rays`. Ideal 5784.761905. Facets 5782.50 within 0.01.
- LOFT-7. L outline 30 x 30 x 10 (centre 11, 11) to a circle: refused, the centre does not see the whole outline. Planted error: test on the corners only.
- LOFT-8. Two outlines in one plane: refused. Planes tilted by 1 degree: refused.
- LOFT-9. LOFT-1 with a second plane at 40 in place of 30: 9333.333333. An old file with no offset: same planes, same bytes.
- LOFT-10. Circle 10 to circle 5, height 12: 64 flat sides, 2195.583943, the same number as TURN-3 in facets.
- LOFT-11. Twist of a strip T = 163 mm: accepted by the piece rule (64 layers). T = 165 mm: refused, `E-LOFT-TOO-MANY`. Planted error: the counts are cut at 64 with no refusal.
- SKT-1. Slot: centres 30 apart, radius 5. Area true 378.539816, facets 378.413712. Extrude 4: 1514.159265. Freedom 3. After radius 6 and distance 40: at most 5 solver steps, angle error at each joint below 1e-9. Planted error: `tangent` in place of `smooth`.
- SKT-2. Old file with `tangent`: byte for byte the same replay.
- SKT-3. `smooth` where the edges share no point: refused. Where the solution turns back: refused, and the sketch is unchanged.
- SKT-4. Line (-10,3) to (10,3), circle of radius 5 at the origin. Touch the middle: crossings at x = -4 and 4. Two parts of 6. The part with the old start keeps the id. Two `pointOn` on the circle.
- SKT-5. Circles of radius 5, centres 6 apart: crossings at (3, 4) and (3, -4).
- SKT-6. Line of an extruded outline cut at one end: the face keeps its name and its sketch. Circle cut: the app says before that the name goes. Planted error: delete and add in place of `SetSketchEdgeEnds`.
- SKT-7. Extend a line with nothing in front: refused, `E-SKETCH-CUT-NONE`.
- SKT-8. Offset of 40 x 20 by 3 to the outside: sharp 1196; round 1188.274334 (facets 1188.228936). To the inside: 476. Planted error: the start points on the wrong side, 476 in place of 1196.
- SKT-9. Greatest offset to the inside of 40 x 20: 10. 9.99 accepted, 10 refused. Trapezoid (0,0)(60,0)(50,20)(10,20): 10.
- SKT-10. Rounded rectangle 40 x 20 with radius 3 (792.274334). Offset 2 outside: 1034.539816, radius 5. Offset 2 inside: 575.141593, radius 1. Offset 3 inside: refused, the arcs go. Freedom of the copy: 0.
- SKT-11. Source rectangle 40 becomes 50: the copy follows. Planted error: copy with fixed points.
- SKT-12. Free curve (60,20)(45,26)(30,20)(15,14)(0,20) with lines to (0,0) and (60,0). Area 1200. 18 steps for each piece. Greatest gap 0.0089.
- SKT-13. Closed free curve through (20,0)(0,20)(-20,0)(0,-20). True area 1093.333333. Facets 1092.987392. 34 steps for each piece.
- SKT-14. Closed free curve through 8 points of a circle of radius 20. True area 1245.063009, facets 1244.500451. The circle has 1256.637061: the app must not call it a circle.
- SKT-15. 20,000 random groups of four points with a fixed seed: no loop inside a piece. Planted error: plain form, which gives loops (84 and 92 in two runs with other seeds).
- SKT-16. Free curve that crosses a line: refused with both names. Point deleted: the curve goes. `SetSketchCurve` with 4 of 5 points: the curve and its face name stay. Two points with free ends: a straight line.
- SKT-17. Old file with no `Curves` and no `Construction` list: opens, same drawing, same bytes when saved with no change.
- SIZE-1. place 100, paroi 3.2, jeu 0.33. exterieur = place + 2 x paroi = 106.4. rainure = 60 + 2 x 1.6 = 63.2. couvercle = rainure - jeu = 62.87. long = exterieur - 1.6 = 104.8. Each equals the nearest double of the decimal text.
- SIZE-2. place becomes 140: exterieur 146.4. Open test box (not box 1): (place + 2 x paroi) x 66.4 x 53.2 with room place x 60 x 50: 75855.872 becomes 97155.072. One undo gives 75855.872. Planted error: one undo for each step.
- SIZE-3. 0.1 + 0.2 = 0.3, same bits. c - 0.3 = 0. 1/3 x 3 = 1. Planted error: calculation in doubles.
- SIZE-4. a = b + 1, b = c x 2, c = a / 3: refused with `a, b, c, a`. d = d + 1: refused. Planted error: the test looks at the direct names only.
- SIZE-5. 5/(2-2): refused. place x paroi in a length: refused. place/jeu as a number: accepted. 7/2 in a count: refused with 3.5.
- SIZE-6. French `min(3,5;4)` and English `min(3.5,4)`: the same stored text, value 3.5. Planted error: comma read as a separator, value 3.
- SIZE-7. Rename paroi to épaisseur: no command on the geometry, all links follow.
- SIZE-8. Removal of a used size: refused, 4 users named. With `keep`: formulas hold (3.2), no shape changes. A size 1/3 used as x 3: the value stays 1.
- SIZE-9. Direct `SetExtrudeDistance` with another number on a linked field: refused. With the value of the formula: accepted. The same entry in a log: applied. Planted error: the rule also acts in a replay.
- SIZE-10. `SetNamedSize` sent alone by a program: accepted, warning, 4 links do not follow, visible in the panel. Recalculer: 0. Planted error: state stored, not calculated.
- SIZE-11. A value that makes one part impossible: the list of the window says it before (the copy of the host found it, not the query). After the accept: last good shape, warning, pas vérifié, never bon.
- SIZE-12. A step with a formula is removed: its link goes. Undo: both are back.
- SIZE-13. A new command `SetX` with a length field and no line in the table: the test fails.
- SIZE-14. File from another version of the evaluator with a different value: the shape is the same, links show « ne suit plus ».
- SIZE-15. A number of more than 512 bits: refused. 201 sizes: refused. 65 characters: refused.

# PACKAGES
- B17.0 Expected answers, by another agent, with its own program, before the code. Files [T]: `Design.Tests/Features/Cases/turn-*.json`, `sweep-*.json`, `loft-*.json`, `Design.Tests/Sketch/Cases/skt-*.json`, `Design.Tests/Sizes/Cases/size-*.json`; the three new areas and five prefixes in `docs/design/registry.md`. Needs: P0.272. Proof: each number found in two ways; each difference with this sheet is written. The folders are in `forbid` for the agent of the code.
- B17.18 Reader of formulas. Files: new `Design.Values/SizeFormula.cs`, `Design.Values/Fraction.cs`. No link with the document. Needs: P0.280, B17.0. Proof: SIZE-3 to 6 and the bits and characters of SIZE-15; same bits on all platforms. If it fails keep: nothing; the row stops, and B17.4 waits.
- B17.4 Named sizes, records and links. Files [D]: new `Design.Contracts/NamedSizeRecord.cs`, `SizeLinkRecord.cs`, new `Design.Core/Sizes/SizeTable.cs`, `SizeFields.cs`, four commands and handlers in `Design.Core/Commands/`, `GetNamedSizesQuery.cs` and handler, `CommandBus.cs`, `Document.cs`, `DocumentFile.cs`, `DocumentFork.cs`, `PreviewDifferences.cs`, `SchemaEventsEndpoint.cs`, codes, one ADR that amends ADR-0032 item 2. Needs: B17.18, B8.2. Proof: SIZE-7 to 10, 12 to 15; all test projects open with the same drawing. If it fails keep: named sizes with no link, as a list of values for the number pad.
- B17.15 Change in one gesture, and window. Files [U, D]: `ProposeNamedSizeChangeQuery.cs` and handler (steps and changes only), `HostedSession.cs` (the copy that finds the faults), new `WindowUi.Sizes.cs`, `WindowUi.Card.cs`, `WindowUi.Pad.cs`, language files. Needs: B17.4, B2.3. Proof: SIZE-1, 2, 11; pictures at 1440x900, 384x823, on its side, 360x640; time of a change with 10 links on PC and phone in the ledger. If it fails keep: change of one part at a time, with « Recalculer ».
- B17.3 Smooth link and slot. First step: see the behaviour of `tangent` at a shared end in the engine. Files [D, U]: `SketchConstraints.cs`, `SketchSolver.cs`, new `Design.Core/Sketch/SketchShapes.cs`, `ProposeSketchShapeQuery.cs` and handler, `WindowUi.Sketch.cs`, language files, ADR that amends ADR-0033 item 3. Needs: B8.2, B2.10, B17.0. Proof: SKT-1 to 3; the derivative test of `CircleArcTests.cs` with the new kind; all old replays the same. If it fails keep: no slot. The agent can still draw one with `tangent`.
- B17.12 Cut and extend. Files [D, U]: `SetSketchEdgeEndsCommand.cs` and handler, new `Design.Core/Sketch/EdgeCrossings.cs`, `ProposeSketchCutQuery.cs`, `ProposeSketchExtendQuery.cs` and handlers, `WindowUi.Sketch.cs`, language files, one ADR. Needs: B17.3. Proof: SKT-4 to 7. If it fails keep: cut at an end only.
- B17.13 Offset. First step: the solver accepts the copy, freedom 0. Files [D, U]: new `Design.Core/Sketch/SketchOffset.cs`, `ProposeSketchOffsetQuery.cs` and handler, `WindowUi.Sketch.cs`, language files. Needs: B17.12. Proof: SKT-8 to 11. If it fails keep: closed outlines of lines, and circles.
- B17.19 Construction line. Files [D, U]: `Design.Contracts/Sketch/SketchRecord.cs`, `SetSketchConstructionCommand.cs` and handler, `SketchModel.cs`, `SketchProfile.cs`, `MeasureCurve.cs`, `DatumResolver.cs`, `WindowUi.Sketch.cs`, language files, one ADR (amends 0033 item 2 and 0040 item 1). Needs: B8.2, B17.0. Proof: the sketch part of TURN-24, the `Construction` part of SKT-17; an extrude of a rectangle with a help line has the same bits as without it. If it fails keep: axis `u`, `v`, reference line or side of the outline, and the text says it.
- B17.17 One question for all steps that read a sketch. Files [D]: new `Design.Core/Features/ISketchFeature.cs`, and the engine files of section 2 of the sheet. Needs: B10.6. No behaviour change. Proof: all replays byte for byte the same; the drawing of all test projects is the same; a test names each command that reads a sketch. If it fails keep: the present tests, and add `RevolveSketch` by hand in each place.
- B17.1 Full turn. Files [D, X]: `RevolveSketchCommand.cs` and handler, new `Design.Core/Sketch/RevolveProfile.cs`, `Design.Kernel/KernelSolid.cs` (new method `Revolve`), `KernelProjection.cs`, `MeasureCurve.cs`, `DiagnosticCodes.cs`, `docs/diagnostics.md`, `HandlerCatalog.cs`, `StepExport.cs`, `ExportEndpoint.cs`, `Design.Cli/Cli.cs`, `Client.App/ProjectFiles.cs` (count of facet faces), one ADR, limits page. Needs: B17.0, B17.17, B17.19. Proof: TURN-1 to 5, 9 to 15, 21, 24, first part of 22; stored bits equal on three systems. If it fails keep: outlines made of lines only.
- B17.8 Part of a turn, change, window. Files [D, U]: `SetRevolveCommand.cs` and handler, `Regeneration.cs`, `DatumResolver.cs`, new `WindowUi.Revolve.cs`, `WindowUi.Card.cs`, `WindowUi.Command.cs`, `SketchActions.cs`, the app files of section 2, language files, text of `W-FEATURE-REBUILD-FAILED`. Needs: B17.1, B2.3, B2.7. Proof: TURN-6 to 8, 16, 17, 27; pictures on the four sizes; the same command on PC and phone. If it fails keep: full turn only, and the tool says it.
- B17.9 True curves in checks and STEP. Files [G, X]: `Drawing/ViewEdges.cs`, `Queries/MeasureCurve.cs`, `RevolvedDistance.cs`, `CheckWallsAndGapsQueryHandler.cs`, `CheckInterferenceQueryHandler.cs`, `Export/StepExport.cs`, `StepRings.cs`, `eng/step-reader/check.js`, `Design.Tests/Export/StepSampleFilesTests.cs`, ADR that amends ADR-0270 and ADR-0143. Needs: B17.8, B9.5, B9.8. Proof: TURN-18, 19, 20, 22, 23, 25, 26; old STEP files byte for byte the same. If it fails keep: the interval for the checks, and facets in STEP with the text. Each surface kind is separate: a failure of the torus does not stop the cone. Without the interval: « pas vérifié », never bon.
- B17.2 Sweep. Files [D]: `SweepSketchCommand.cs`, `SetSweepCommand.cs`, handlers, new `Design.Core/Sketch/SweepPath.cs`, `SketchProfile.cs` (`Meet` becomes internal), `KernelSolid.cs` (strips, shared with B17.1), `KernelProjection.cs`, `Regeneration.cs`, `FeatureGraph.cs`, `DatumResolver.cs`, codes, catalogue, one ADR, limits page. Needs: B17.8, B17.0. The path with arcs uses `smooth` of B17.3; if B17.3 is parked, a joint within 0.000001 is still accepted. Proof: SWEEP-1 to 14. If it fails keep: paths of lines only, or one line and one arc.
- B17.10 Window, true volume and STEP of the sweep. Files [U, X]: new `WindowUi.Sweep.cs`, `WindowUi.Card.cs`, `SketchActions.cs`, language files, `MeasureCurve.cs`, `StepExport.cs`, `eng/step-reader/check.js`, `Design.Tests/Export/StepSampleFilesTests.cs`. Needs: B17.2, B17.9. Proof: pictures; STEP of SWEEP-1, 3, 4, 8 passes the two checks of A7 (0.02 %, and the count of round faces). If it fails keep: facets in STEP with the text.
- B17.11 Join two outlines, and a plane at a distance. Files [D, U]: `LoftSketchesCommand.cs`, `SetLoftCommand.cs`, handlers, new `Design.Core/Sketch/OutlineMatch.cs`, `CreateDatumCommand.cs` and handler, `Design.Contracts/Sketch/DatumRecord.cs`, `DatumResolver.cs`, `Regeneration.cs`, `KernelProjection.cs`, new `WindowUi.Loft.cs`, card, language files, one ADR for the plane and one for the shape, limits page. Needs: B17.2, B10.1 (`SurfaceForm`). Proof: LOFT-1 to 11; old files open with the same drawing. If it fails keep: the plane at a distance, and `points` with flat sides only.
- B17.14 Free curve. Files [D, U]: `SketchRecord.cs`, `AddSketchCurveCommand.cs`, `SetSketchCurveCommand.cs`, handlers, new `Design.Core/Sketch/FreeCurve.cs`, `SketchModel.cs`, `SketchProfile.cs`, `MeasureCurve.cs`, `WindowUi.Sketch.cs`, language files, one ADR, limits page. Needs: B17.12, B10.1. Proof: SKT-12 to 17. If it fails keep: open curve with free ends.
- B17.16 Stop. Files [H, T]: `CrossPlatformProbe.cs`, `Design.Tests/Scenarios/`, pictures, page of the stop. Needs: all rows above that are not parked. Proof: the four objects of section 6, with window commands only, on PC and phone; probe hash on all platforms; codebase review if it is due. No new function in this row.