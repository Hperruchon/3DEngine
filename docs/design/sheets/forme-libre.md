# Sheet: milestones 9 and 10. Free form, imported STL, text and patterns

State: checked on 2026-12-23 against the repository at d617d28f (v0.622). Planning only. Each decision below is a decision of the agent and is reversible, except where the text names the owner.

## 0. The idea in one line

The final body is `((F ∪ K) − V) ∪ A`.

| Letter | Meaning | Kind |
| --- | --- | --- |
| F | the free solid: a smooth cage or an imported STL | mesh |
| K | matter to keep around a void | mesh or exact |
| V | all exact voids together (cavity, slot, holes) | exact solid |
| A | all exact added matter together | exact solid |

- A cut by a tool T gives `V := V ∪ T` and `A := A − T`.
- A union with U gives `A := A ∪ U`.
- An intersection is refused in part 1.
- The owned exact kernel makes V and A. Manifold makes only the last one to three booleans.
- A pull changes F only. So the inside, the slot and the gap keep their numbers by construction.
- The free surface never enters the exact kernel. A skin has up to 100,000 triangles.

**The part is the mesh.** The screen, the STL file, the volume, the walls and the gap all read one mesh. The app never judges an ideal surface that nobody prints. The number `e` tells how far the facets are from the ideal smooth form. It is information, not a condition.

## 1. What the person can do after milestone 9

1. Open box 1.
2. Touch « Libérer l'extérieur ». The box does not change. Points appear.
3. Pull a point, an edge, a face, or any place of the skin.
4. The inside, the slot and the gap do not move.
5. At release the app calculates the walls again. It answers with one of the five words and shows the place.

## 2. The whole tool, then the order

A tool is defined whole and then built in parts. P1 = milestone 9, first part. P2 = end of milestone 9. P3 = milestone 10. P4 = later.

**« Tirer la forme » (the cage)**

- P1: free a box or a cylinder; select a point, an edge, a loop, a face or several; drag along the normal, in the plane of the view, or on one axis; type a value; grab the skin anywhere; « Pli »; symmetry; « Garder la matière »; go back to the exact form.
- P2: ready forms (box, cylinder, ball, ring); add a loop; pull faces out as an arm; remove a face or a loop; turn and scale the selection; free an extruded polygon.
- P3: « Plier », « Tordre », « Effiler »; read and write the cage as OBJ, for Blender.
- P4: bridge, flatten, align, weld points; a hollow that follows the skin; « Casser l'arête » between a free face and an exact face.

**« Reprendre un modèle » (imported STL)**

- P3: repair, scale, cut by a plane, drill, subtract, add, lighten.
- P4: free the skin of an imported STL. It is never automatic.

**« Habiller »**

- P3: text and patterns on a plane face, then on a cylinder and on a free face.
- P4: a black and white picture; any font file.

The sculpting brush stays in Blender. The owner decided this.

## 3. The surface

### 3.1 Method and masks

Method: Catmull-Clark subdivision, own code. Reason: it accepts any closed cage and needs only + − × /. Refused: NURBS and T-splines (`docs/limits.md`, "a general calculation of surfaces"), distance fields (they lose exact edges), the smooth functions of Manifold (they do not give our creases).

Write each sum as `v + Σ w (p − v)`. Reason: a flat face then stays flat bit for bit.

| Item | Rule |
| --- | --- |
| Face point | mean of the corners |
| Edge point, smooth | `a + ((b−a) + (f1−a) + (f2−a)) / 4` |
| Edge point, crease | `a + (b−a) / 2` |
| Vertex with 0 or 1 crease, N edges | `v + (Σ(e−v) + Σ(f−v)) / N²` |
| Vertex with 2 creases | `v + ((e1−v) + (e2−v)) / 8` |
| Vertex with more than 2 creases | does not move |
| Limit, smooth | `v + (4Σ(e−v) + Σ(q−v)) / (N(N+5))`, q = opposite corner of each face |
| Limit, 1 sharp edge | no short mask: the rules above, 100 times on the ring of the point (ADR-0872) |
| Limit, 2 creases | `v + ((e1−v) + (e2−v)) / 6` |
| Limit, corner | v |

- A crease value is 0, 1, 2, 3, 4 or 255 (sharp). One step takes 1 from a value of 1 to 4.
- For values 1 to 4: refine to `M = max(L, largest value)`, take the limit there, keep the vertices of level L with the faces of level L. A limit mask taken too early gives an error of 0.054 on the unit cube.
- Normal for drawing: the sum of the cross products of the triangles at the vertex, divided by its length.
- Order of each sum: edge index, then face index, in the order of creation. This keeps the same bits on each platform.
- A new face starts at the old corner, then the new point of the next edge, the point of the face, the new point of the edge before. A four-sided face gives the triangles (0,1,2) and (0,2,3). A cage face has 3 to 64 corners.
- Each vertex keeps its index for life. A new point goes to the end. The index of a removed point is never used again.

### 3.2 The level rule R1

The decision record names this rule R1. It never changes, because a replay must give the same mesh. A better rule gets a new name and a new field.

1. `dev(L)` = the largest distance from a limit point of level L+1 to the triangles of its own parent face at level L. For a point on an edge, take the nearer of its two faces.
2. `e(L) = c × dev(L)`. The factor c depends on the largest number of edges at one cage point. The number of corners of a face does not change it (measured to 64 corners, ADR-0872).

| Edges at one point | Factor c | Largest measured |
| --- | --- | --- |
| up to 4 | 1.5 | 1.39 |
| 5 to 8 | 2.25 | 2.11 |
| 9 or more | 3 | 2.94 |

3. Start at L = 2. Stop at the first level with `e ≤ 0.01 mm` (the global length value of ADR-0225), or at the last level with at most 100,000 triangles.
4. Count of triangles = `2 × (sum of the corners of all faces) × 4^(L−1)`.

Reason for 100,000: it is the first round number that lets a freed cylinder reach level 4 (65,536 triangles). The STL file is then 5 MB. It is a start value. The factors come from tests, so the app says « écart estimé ».

A cage has at most 12,500 face corners (3,125 four-sided faces). Level 2 then still fits.

### 3.3 Free a box or a cylinder

**Box.** A grid of 2 × 2 × 2 cells: 26 points, 24 faces. The 12 edges have crease 255. The free box is equal to the exact box.

**Cylinder.**

- 8 points around for a radius up to 17.35 mm, 16 points up to 310 mm. The radius error is then at most 0.01 mm. It is 0.00064 mm for 16 points and a radius of 20 mm.
- Radius of the control points = radius / 0.9018493 (8 points) or / 0.9745952 (16 points).
- The 16 directions are each fourth point of the circle of 64 points (ADR-0040).
- 7 rings. The two rims have crease 255.
- Each end is a grid, not one face: 2 × 2 cells for 8 points, 4 × 4 cells for 16 points. Inner points are at −1/2, 0 and +1/2 of the control radius on each axis (only 0 for 8 points). The middle of the +x side of the grid is the first direction. Result: at most 4 edges at a point, and the end can be pulled.
- Faces: 56 with 8 points, 128 with 16 points.
- The inner points of an end appear only when the person touches that end.
- The command stores the count around. A new size never changes it. If the new radius passes the limit above, the app shows the radius error.
- Today the engine draws a cylinder with 64 flat sides. The freed cylinder is smooth, and its volume grows by at most 0.16 %. The app says it once.

**Pulls** are saved as an offset in mm for each point, from the start grid. After a new size, each pull keeps its mm.

**Box with rounds on its outside edges.** Freeing is refused, with one button. The button removes these rounds and gives each edge the Pli with the nearest measured radius. Example: on the upright edges of a plain block, Pli 3 measures 2.97 mm, so it replaces a round of 3 mm. On box 1 the radius is at most 2.4 at the back, because 2.97 leaves a wall of about 1.03 for at least 1.2. Rounds between two exact faces stay.

**Ready forms and the tools of part P2 (row B9.9)**

- **Ball.** The cage is a cube of 2 × 2 × 2 cells (26 points, 24 faces, no crease), with each point on its own direction from the centre. Distance of the points = radius × 1.1146108 (8 corners), × 1.2072533 (12 middles of an edge), × 1.2354628 (6 middles of a face). The 26 limit points are then on the ball, and the largest radius error is 0.26 %. The app says « Boule libre : écart de {x} mm avec une boule exacte ».
- **Ring.** 16 points around the axis and 8 around the tube, no crease. With f16 = 0.9746265 and f8 = 0.9023689: distance to the axis = (R + r/f8 × cos) / f16, height = r/f8 × sin. The cosines and sines are those of the circle of 64 points (ADR-0040).
- **Pull faces out** (`ExtrudeCageFaces`). Each point of the outline of the chosen faces gives one new point, moved by dx, dy, dz. The chosen faces take the new points. Each edge of the outline gives one new face with four sides. An old edge keeps its crease. A new edge has crease 0. New points take the next free indexes, in the order of the points of the face.
- **Add a loop** (`SplitCageLoop`). The loop goes through the opposite edges of the faces with four sides, and stops at a face with another count. The new point is on the straight line of the cage edge. A sharp edge gives two sharp edges. The skin changes on a cage that was pulled. The app shows the largest change before the person accepts: « La peau bouge de {x} mm ».
- **Remove** (`RemoveCageItems`). An edge that goes joins its two faces. A point that keeps two edges goes too, and its index is never used again. A cage that is no longer closed is refused with `E-CAGE-INVALID`.

### 3.4 The skin follows the finger

- Each limit vertex j has a weight `w_j` for the selection. Calculate all weights once at the press.
- Preview position = `S0_j + w_j × delta`. This is exact, because the surface is linear in the points.
- The point must move by `delta / w` so that the skin follows the finger.
- w = 4/9 for a regular point, 2/3 for the middle of a sharp edge, 1 for a sharp corner.
- The value on the screen is the movement of the skin. « Détails » gives the movement of the point.

**During the drag** the screen shows the last final mesh. Each free vertex moves by its own weight. A vertex that a boolean made takes the weight at its place in its source triangle. Exact faces stay still. So the openings stay open. Small steps can show at the rim of an opening until release. At release the app makes the true mesh.

**Grab the skin.** Use the place in the cage face, from 0 to 1 in both directions:

| Place | What moves | Movement of the points for 1 mm of skin |
| --- | --- | --- |
| within 1/4 of a corner | 1 point | at most 2.67 mm |
| within 1/4 of a side | the 2 points of that edge | about 1.71 mm at the middle of the edge |
| elsewhere | the 4 points of the face | 1.09 to 1.16 mm |

The app shows the selection at the press. The choice « Point | Bord | Face » overrides this rule.

**Symmetry.** The mirror plane is the middle plane of the start grid. Pairs of points come from the index of the grid. A point on the plane loses its movement across the plane. If a point and its mirror are both selected, use the mean of the two movements. The field accepts several axes. At the start it is on, for the shorter horizontal axis.

### 3.5 Exact zones: how each step enters the formula

The **reference body** is the exact part with no pull. The kernel builds it as today.

| Step | Rule |
| --- | --- |
| Subtract, Hole | the tool goes to V |
| Union | the tool goes to A |
| each other step (hollow, slide, catch, round between exact faces) | `V := V ∪ (before − after)` and `A := (A − (before − after)) ∪ (after − before)`, from the reference bodies |

- A rib or a boss that stands on a freed face is refused in part 1. A button removes it. The person puts it back with « Habiller » in milestone 10. Reason: the skin can bury it or leave it in the air.
- A freed body as the tool of another body is refused in part 1.

**Openings.** An opening on an outside plane must stay open when the skin moves out.

1. Take each plane face of the reference body, in the order x, y, z, then low side, high side.
2. Take the polygons of V on this plane.
3. Extrude them outward by `D = (largest coordinate of the final mesh F beyond the plane) + 1 mm`.
4. Add the result to V. The next face reads this larger V. So a slot that opens at an edge stays open at the corner too.

Use the final mesh F, after a bend or a twist, and not the cage. For a round hole in the side of a cylinder, extend the tool along its axis. A ball, cone or ring that opens on the outside is refused in part 1.

### 3.6 « Garder la matière » (K)

- K is the tool of the step, made larger by t in each direction, then cut by the reference body.
- For a box tool, K is a larger box, and it is exact.
- For another convex tool, K is the hull of the tool points moved by the 8 corners of a cube of half side t (`manifold_hull_pts`). At a slanted face K can be thicker than t, never thinner.
- A tool that is not convex is refused.
- Start value of t: the wall before the pull. Behind the slot of box 1 it is 1.60 mm.
- K goes in before the voids, so it never fills a slot.
- K leaves a visible ledge. In case C16 the ledge is 0.56 mm. The app says it before the person accepts.

### 3.7 Are the exact zones whole?

Manifold gives for each final triangle its source mesh and its source face (`manifold_reserve_ids`, `run_original_id`, `run_index`, `face_id`). Map each group back to a plane of the kernel.

For each exact face:

1. Each vertex is at most 1e-7 mm from its plane. Otherwise: stop rule of section 12.
2. Compare the area now with the area before.

| Result | Answer |
| --- | --- |
| loss ≤ 0.000001 mm × perimeter | whole |
| larger loss, and the face does not reach a freed face | refusé, « zone entamée », with the place |
| larger loss, and the face opens on a freed face | see « useful depth » |
| the part has two or more pieces | refusé, with the place of the smaller piece |

**Useful depth.** A hole or a slot that opens on a freed face can become shorter. Measure along its axis from its end to each vertex of its rim, and keep the smallest value. If it is shorter by more than 0.001 mm, the answer is « ça dépend ». The missing value is « profondeur utile ». When the person types it, the answer becomes bon or refusé. The app does not ask again.

### 3.8 Walls

Rule W replaces item 3 of ADR-0250 for each body made of facets, and for an imported STL. Exact bodies keep the rule of B1.2 (`registry.md` 6).

A segment from a on piece P to b on piece Q is a wall when it starts into the matter, ends from the matter, crosses no other piece, and one of these is true:

1. **Facing each other.** `nP · nQ < −0.70711`: the two faces make an angle below 45°.
2. **Nearest place.** Each piece that touches a has its nearest point to b at a, within 1e-9 mm. The same is true for b. Which point to test, and which pair is never split: `registry.md` 6, `CheckWallsAndGaps`, clause (2).

Value:

- The length of the segment.
- If only condition 1 is true, and neither end is on a sharp edge (the normals turn by more than 30° there): length divided by `sqrt((1 − nP·nQ) / 2)`. This is the ball that touches both faces. Without it, a good plate of 1.25 mm with a round end measures 1.155 mm.
- Two faces that share an edge with an interior angle below 45°: the wall is 0, named « bord fin ». Reason: at 45° the band thinner than the limit is 1.2 times as wide as the limit. Above 45° it is an ordinary edge.

Verdict: bon when the wall ≥ limit − 0.000001 mm, else refusé. With no limit from the person or from milestone 7: show the value and answer pas vérifié. When the search stops at its work limit: pas vérifié.

Always check all exact zones, not only the place under the finger. If the rounded value looks equal to the limit, show more digits, up to six.

Search: doubles, a tree of boxes, best first. Use + − × / and sqrt only.

### 3.9 Gap and contact

Keep the worst answer of these two:

1. The exact pair check on the reference bodies. It is valid only if the zones are whole.
2. The final mesh against the other body, by the mesh route « Crossings » (ADR-0210). Count only pieces whose boxes are nearer than the gap that the person asks.

If one check stops at its work limit: pas vérifié.

The catch of box 1 is two arms in the lid and two bumps on the side walls of the groove (objects.md section 3). The bumps are exact zones, like the groove. After each pull, run the catch check of milestone 5 again on the final mesh.

### 3.10 Volume, mass and the place for air

Volume = signed sum of the final triangles. It is exact for the mesh. The mass uses the material of milestone 7. A closed mesh, its normals and `e` are all that a later air calculation needs. Build nothing else for air now.

### 3.11 A skin that crosses itself

Test at release, on the mesh F, with the tree of boxes.

- Two triangles with no common vertex must not meet.
- With one common vertex, the opposite edge of one must not cross the other.
- With one common edge, the two must not lie on each other.

A crossing gives refusé with the place. The work limit gives pas vérifié.

## 4. Rounds

- A free edge becomes round with « Pli ». The app shows the measured radius `r = d / (1/sin(angle/2) − 1)`, where d is the distance from the old edge to the skin of level 6.
- For two equal cells of length a at 90°:

| Pli | 0 | 1 | 2 | 3 | 4 | Vif |
| --- | --- | --- | --- | --- | --- | --- |
| radius / a | 0.569 | 0.285 | 0.142 | 0.071 | 0.036 | 0 |

- A round or chamfer between an exact face and a free face is refused in P1 to P3. Between two exact faces it follows milestone 3.
- P4, « Casser l'arête »: prisms along the edge line. An overlap at a corner is refused.

## 5. STEP export

- Exact faces stay true planes. They stay true cylinders where both rims are whole circles on exact planes (ADR-0270).
- The free part is one plane face for each triangle. One triangle takes about 975 bytes.
- Use the highest level with at most 20,000 free triangles, about 20 MB. Start value.
- This mesh can differ from the mesh of the STL file. So run the zone check and the wall check again on it before writing. If one is worse, say it and ask before writing.
- Write the count of facets and the estimated distance in the message and in the description of the file.
- Smooth patches in STEP need a general trimming calculation. `docs/limits.md` refuses it ("a general calculation of surfaces").

## 6. Imported STL

**Repair.** The command « Rendre solide » is never silent. It gives a count for each step.

1. Join points with the same bits.
2. Join points nearer than a distance. The start value is 0.
3. Remove triangles with no area and double triangles.
4. Turn wrong triangles: walk over the edges, then use the sign of the volume of each shell. An inner shell stays a cavity.
5. Close holes with a simple rim (ear clipping). Refuse a rim that crosses itself.
6. Join closed shells that overlap (a union), and count them.

Test: each edge has two triangles in opposite directions, the volume is above zero, and no shell crosses itself (section 3.11). Otherwise refusé, with the count of open edges and one place. The file and the first body stay as they were.

**Scale.** The app writes « mm (supposé) ». Buttons: ×1, ×10, ×25,4, ×1000, or a free value. Show the size before and after.

**Then** cut, drill, subtract and add use section 0 with F = this mesh and e = 0. The app says « exact pour les facettes du fichier ».

**Hole on a free or imported face.** Two choices: along the view axis nearest to x, y or z, or along the normal of the touched triangle. The tool starts at the outside box of F, so it never stops in a fold. The depth counts from the touched point.

**« Alléger ».**

- Own code: collapse of edges by quadric error. Only + − × / and sqrt.
- Never open an edge. Never turn a triangle by more than 90°.
- The result is a new asset with the hash of the source, the count of triangles and the largest distance. A replay reads the asset and does not calculate again.
- Distance: measure in both directions. Vertices alone give a value that is too small. For each triangle, use the smallest « largest distance of its three corners to one target triangle » as an upper value. Split until upper − lower ≤ 0.001 mm. Show the upper value.

## 7. Text, patterns, bends

**Letters.** Instrument Sans (OFL licence) is in the app already. At the first use, the project keeps this font file as an asset. So a later app with another font opens the same drawing. Own reader for cmap, glyf, loca, hmtx and head, weight 400. A curve has `n = ceil(sqrt(|P0 − 2P1 + P2| / 0.04))` segments, so the error is at most 0.01 mm. A letter with a hole is an outer prism minus an inner prism. A missing letter is refused and named.

**Plane face.** Raised: prisms go to A and start 0.1 mm inside the part, so they never touch by a face only. Engraved: prisms go to V.

**Cylinder or free face.** P is the prism of the text along one direction. `F_h` is the skin moved by h along its normals.

- Raised: `F ∪ (P ∩ F_h)`. Engraved: `F − (P − F_(−h))`.
- Conditions: each moved triangle keeps its side; each moved vertex is at least `h − e` from F; the text crosses no sharp edge; no place faces away.
- Show the stretch `1 / cos(angle)` in percent before the person accepts.
- On an imported STL, text is allowed on a plane zone only.

**Minimum line.** The width of a stroke and of a gap between two letters goes through rule W and the gap check.

**Patterns.** Dots, lines, hexagons, diamonds, waves. Fields: pitch, size, height, angle, margin. Whole items only.

**Bend, twist, taper.** They act on the refined points of F, before the exact zones. The record holds a cosine, a sine and whole turns, never an angle. A fraction of an angle comes from 30 half angles with sqrt. The error is 2.4e-9 rad for 150°. One part of a turn is at most 90°.

## 8. Data and commands

Only inputs are saved. Each step has a command to set it and one to remove it. Undo takes one command.

**P1**

| Command | Fields |
| --- | --- |
| FreeBase | featureId, cellsX, cellsY, cellsZ. For a cylinder: cellsX = count around, cellsY = 0, cellsZ = rings − 1 |
| UnfreeBase | featureId. The offsets go away; an undo gives them back |
| MoveCagePoints | featureId, points "3,8,9", dx, dy, dz, mirror (text: "", "x", "y", "xy") |
| SetCageCrease | featureId, edges "3:8,8:9", crease |
| KeepMatter | featureId, stepId, thickness. The value 0 removes it |

**P2**: CreateFreeBody {cage, bodyName}, where cage is a text of lines « v x y z », « f i j k l », « c i j s »; SplitCageLoop {featureId, edge, fraction}; ExtrudeCageFaces {featureId, faces, dx, dy, dz}; RemoveCageItems {featureId, faces, edges}; ReplaceCage {featureId, cage}.

**P3**: SolidFromMesh {bodyId, scale, weldDistance, repairs}; Hole gets optional directionX, directionY, directionZ and the element "free"; AddFaceText {bodyId, featureId, element, itemId, x, y, z, direction, cosine, sine, text, fontHash, height, depth, raised}; AddFacePattern {the same place fields, kind, pitch, size, depth, margin, raised}; DeformBase {featureId, kind, axis, from, to, cosine, sine, turns, scale}; SetFaceText, SetFacePattern and SetDeform change these steps; RemoveFeature (B3.4) removes them. ImportStl gets optional sourceHash and deviation.

- The lists are comma texts, as AddGroup.memberIds is today. Reason: the field description has no nested arrays.
- FreeBase, MoveCagePoints and SetCageCrease change the creator and keep the handle of the body, as SetBoxSize does (ADR-0245). Bodies that depend on it are built again.
- An instance and each copy of a pattern follow the freed source. MakeIndependent freezes the cage too.
- The Document gets `FreeFormRecord {FeatureId, StartCells, Offsets, Creases, Keep, Deforms}`. BodyRecord gets an optional `SurfaceForm` with the value null or "facets". The owner allowed new optional data (71 A) with two conditions: all test projects open with the same drawing, and another agent reviews the change.
- New backend capability: `IProvenanceOps.Trace(handle)` gives positions, indices, and for each triangle the source and the face.
- New queries: GetCage, GetUnfreedZones. CheckWallsAndGaps gives basis "Bounds" for these bodies. GetFaces gives the exact faces and one face "free".
- New codes, in docs/diagnostics.md: E-CAGE-INVALID, E-CAGE-ITEM-NOT-FOUND, E-CAGE-LIMIT, E-FREE-UNSUPPORTED, W-FREE-FACE-GONE, E-MESH-REPAIR-FAILED, E-FACETEXT-GLYPH-MISSING, E-FACETEXT-TOO-CURVED, E-EXPORT-FACET-LIMIT.
- Four decision records: D1 free form with exact zones last; D2 wall and gap on facets; D3 repair and cut of a mesh; D4 text, patterns and bends. Take the next free number at the start of the task.

## 9. Screens

One space for all. A tool opens a bar. A tool with no slot goes to « Plus » (`screens.md` 4.6). The ring and the command line give it also.

**PC.** Cage points 14 units wide, thin lines, a padlock on exact zones. Bar: « Point | Bord | Face », « Pli : Rond 1 2 3 4 Vif », « Symétrie », « Garder la matière », « Ajouter une boucle » (P2), « Terminé ». Esc stops, Ctrl+Z undoes, a digit opens the pad. « Plusieurs », or Shift and click, adds to the selection.

**Phone.** At most four tools and « Plus », no scroll: « Point | Bord | Face », « Pli », « Symétrie », « Terminé », « Plus ». « Garder la matière » and « Ajouter une boucle » are in « Plus ». Targets of 48 units (ADR-0221). A new mode « Cage » has its own gestures:

| Gesture | Action |
| --- | --- |
| one finger on a point or on selected skin | moves it |
| one finger elsewhere | turns the view |
| two fingers | move and zoom |
| long press | opens the ring, as everywhere. The button « Plusieurs » adds to the selection |
| two-finger tap | nothing in this mode |
| three-finger tap | undo, as everywhere |

- The drag is relative: the point does not jump under the finger. The value is 56 units above the finger.
- When several points are nearer than 48 units, the point nearest to the eye wins, and a small list « Quel point ? » appears.
- Colours: cyan = selected, amber = proposal of the assistant, padlock and outline = exact. No new colour. Each result has its word.
- The answer opens in a card near the part. The person can move it and dock it at the right or at the bottom. It never covers the place that it names, and each device remembers it.
- During a drag the old answer says « périmé ». One release = one command = one undo.
- Each act is also a command for the assistant. The assistant proposes; it never blocks the hand.

**Texts (in the language file, French first)**

- « Choisis une boîte ou un cylindre, puis touche « Libérer l'extérieur ». »
- « Ouvre un fichier STL pour le couper, le percer ou l'habiller. »
- « Calcul : {s} s sur {total} s. » ; « Arrêter » ; « Calcul arrêté. La forme d'avant est gardée. »
- « Bon : la paroi la plus fine fait {x} mm. Il en faut {limite} mm. »
- « Refusé : il reste {x} mm de matière derrière {zone}. Il en faut {limite} mm. » + « Voir l'endroit », « Garder la matière ici », « Annuler le dernier geste »
- « Refusé : {zone} n'a plus toute sa matière. »
- « Refusé : ce bord est trop fin. »
- « Refusé : la peau se traverse ici. »
- « Ça dépend : {zone} fait {x} mm de profondeur au lieu de {y} mm. Quelle profondeur te faut-il ? »
- « Pas vérifié : {raison}. » ; « Pas vérifié : donne l'épaisseur minimale. »
- « Périmé : la forme a changé après ce contrôle. » + « Recalculer »
- « Zone exacte. Change sa cote pour la déplacer. »
- « Cette pièce a des arrondis sur ses bords extérieurs. Les remplacer par un pli de {r} mm ? »
- « Le cylindre libre est vraiment rond. Son volume augmente de {p} %. »
- « La matière gardée dépassera de {d} mm. »
- « Pas d'arrondi entre une face exacte et une face libre pour l'instant. Utilise le pli. »
- « Une nervure est posée sur cette face. L'enlever pour libérer la forme ? »
- « Les trous et les faces plates restent exacts. La forme libre devient {n} facettes. Écart estimé : {e} mm. »
- « Réparé sur une copie : {n} trous fermés, {m} triangles retournés. Ton fichier n'a pas changé. »
- « Impossible de fermer cette forme : {n} bords ouverts. Voir le premier ? »
- « Au bord, les lettres sont étirées de {p} %. »
- « Le relief de {h} mm ne tient pas dans ce creux. Essaie moins de {r} mm. »
- « Le plan 2D ne sait pas encore montrer une forme libre. »
- « Ce repère était sur une face devenue libre. Choisis une face exacte. »

## 10. Limits, said openly

- One freed base for each part. A datum, a sketch and a joint sit on exact faces only.
- No intersection, no 2D sheet of a free body, no fractional crease.
- If a rebuild fails after a new size, the last good form stays, the fault shows, and the verdict is pas vérifié.

## 11. Speed

Measured in Node.js on this PC only: 13,312 four-sided faces in about 20 ms, 53,248 in about 100 ms. The wall search of my test, with no tree, takes 0.1 s at level 4 and 0.7 s at level 5. Booleans and the phone are not measured. All work after the release runs beside the drawing thread and can be stopped.

## 12. Stop rules and other ways

| If | Then |
| --- | --- |
| a planted fault gets bon | stop the milestone |
| Manifold moves an exact vertex by more than 1e-7 mm | set a lower tolerance and one source number for each tool. If that fails: keep the exact numbers of the kernel, and refuse STEP for free bodies |
| the wall check fails two times | ship the pull, with pas vérifié on walls |
| the cylinder fails | ship the box only |
| text on a curved face fails | plane faces only |
| the repair of holes fails | closed files only, with the count of open edges |

Milestone 10 waits for boxes stop 2 (row B8.2). It waits for no print (Q78). Milestone 9 does not wait. Packages 1 to 6 need no window and no phone, so an agent can do them while the owner is absent.

## 13. Rules of the repository to change

- The new charter (v0.623) holds no list for the kernel and no anti-objectives. The limits are in `docs/limits.md`. No row of milestones 9 and 10 changes the charter.
- `docs/limits.md`, "The geometry": the closed list of five surfaces does not change. The ADR of decision D1 says « a free form is a mesh beside the kernel, never a new exact surface », and B9.3 adds this sentence under the list.
- `docs/limits.md`, table "Refused": the lines on several radii and rounds on a free form, on a general calculation of surfaces, and on a tolerance for each face do not change. The decisions D1 and D3 say that they respect them. A repair of an imported mesh is permitted there already, on a copy and with a report.
- ADR-0250 items 3, 4 and 6 (rule W, doubles, basis "Facets"). ADR-0083 item 4. ADR-0076 item 6. ADR-0245 items 3, 4 and 6. ADR-0206 item 4 (count pieces after the tree). ADR-0070 item 3. ADR-0058 item 4 (GetFaces). ADR-0198 item 1 (direction). ADR-0026 item 3 (mode Cage). ADR-0091 (font as an asset). ADR-0074: change the probe once, at big stop 3.
- docs/diagnostics.md: nine codes. docs/roadmap.md: 17 rows.
- Finding C3 of the council: Manifold turns contraction off in its own CMake file (`-ffp-contract=off`, or `/fp:precise` for MSVC). Close it after the build log shows it.

## 14. Choices for the next big stop (recommended answer in use)

1. Six steps of Pli, each with its measured radius.
2. Symmetry is on at the start, with a visible switch.
3. Exact zones have a padlock and an outline.
4. The value on the screen is the movement of the skin.
5. The start grid is 2 × 2 × 2.
6. The letters use the font of the app.
7. Text on a curved face is projected straight, and the app shows the stretch.
8. The owner pulls box 2 himself. The agent also prepares a version with the long sides 8 mm rounder.

## 15. Sources and licences

- OpenSubdiv, catmarkScheme.h: masks read again today. Its header names its own LICENSE file. Formulas only, no code.
- Loop and Schaefer, MSR-TR-2007-44: read by the first agent, not opened again.
- Patent US6222553B1, « Hybrid subdivision in computer graphics »: Google Patents shows it as expired, with the date 2017-08-04, and says this is an assumption. This is not legal advice.
- Manifold 3.5.2, Apache 2.0: CMakeLists.txt, manifoldc.h and boolean_result.cpp read again today.
- Garland and Heckbert 1997: seen as a search result only. The developer derives the formula again.
- Instrument Sans: OFL.

## 16. Weak points that remain

- Nobody has measured if the clean-up step of Manifold moves or removes an exact vertex. Its source copies kept vertices with no change, then simplifies. Package 1 measures it first.
- The factors of section 3.2 come from tests on 9 counts of edges and 5 forms, not from a proof.
- Rule W reads a round end up to 1 % too thin with 64 facets, and 3.5 % with 16 facets. The error is on the safe side.
- The time on the phone is unknown.

# CASES
- Rule for all cases: symmetry is off unless the case says so. Tolerance is 1e-9 mm for exact numbers and 0.001 for others, unless given. Box 1 is without the catch. Another agent writes these answers before the code.
- C1 Unit cube from -1 to 1, all edges smooth. Limit corner 0.5; middle of a face 68/81 = 0.839506; middle of an edge 0.609568. Tolerance 1e-14. Fault: weight 3 instead of 4 for the edges.
- C2 Same cube, volumes of levels 1 to 7: 2.046944, 2.452582, 2.576957, 2.609473, 2.617678, 2.619733, 2.620248; extrapolated 2.62042 (tolerance 1e-5). Fault: weights for 4 edges at a corner with 3 edges.
- C3 Box 106.4 x 66.4 x 37.32, 12 edges at 255: volume 263,664.3072; each face stays on its plane bit for bit. Fault: sums not written as differences.
- C4 Unit cube with sharp top and bottom rims: volumes of levels 4 to 6: 5.413547, 5.420052, 5.421680; extrapolated 244/45 = 5.422222. Fault: 1/8 instead of 1/6 in the limit.
- C5 Unit cube with crease 1, 2, 3, 4: point on the diagonal 5/6, 11/12, 23/24, 47/48 (1e-12); volumes 6.29484, 7.53686, 7.87961, 7.96933 (1e-4). Fault: limit taken too early, error 0.054.
- C6 Freed cylinder of diameter 40, length 120, 16 points around, end grid 4 x 4: radius error at most 0.00064; at most 4 edges at a point; level 3 (16,384 triangles) with e = 0.009; volume of the mesh 150,735.25 (tolerance 0.1; the ideal surface gives 150,795.8). With 8 points the radius error is 0.0115. Fault: control radius 20 instead of 20.5213.
- C7 Box 1, middle point of the +y side by +18: skin +8.000, y = 41.200; level 5, 49,152 triangles, e = 0.009. The volume is the volume of the mesh (section 0): added 12,404.06; box 52,112.64 to 64,516.70 (tolerance 0.1). The ideal surface gives 12,408.90: this number is not the answer. Fault: the point moves by 8 and the skin by 3.56.
- C8 Exact zones after C7: slot planes y = -31.6 and 31.6, z = 32.4 and 34.92, end x = 51.6; inside 100 x 60 x 30; gap 0.165 on each side and 0.12 in height; all bit for bit. Faults: the slot moves with the skin; the slot moves by 0.001.
- C9 Push -2, limit 1.2: skin -0.889; wall of the cavity 2.311; behind the slot 1.2541 at z = 32.32 (level 4, e = 0.004). Answer: bon. Fault: the wall rule of v0.624, which gives 0.100 at the outside edge and a false refuse.
- C10 Push -2.5: skin -1.111; cavity 2.089; slot 1.1671 at z = 32.30. Answer: refuse, and the text names the slot. Fault: a check only under the finger.
- C11 Near the limit of 1.2: push -2.30 gives 1.2019, bon; push -2.32 gives 1.1984, refuse. The screen shows enough digits, so it never writes '1,20 < 1,20'. Fault: rounding before the comparison.
- C12 Push -8: the skin reaches y = 29.644, below the inner face y = 30. On the mesh, 227.13 mm2 of the 3,000 mm2 of the inner face are lost (about 228 on the ideal surface). The slot keeps 0.219. The first opening is at push -7.2. Answer: refuse, zone entamee. Fault: the check looks at another place and says bon.
- C13 Middle of the top by +9: skin +4.000; the opening of 60 mm and the slot stay open. Fault: tools not extended.
- C14 Front top edge moved by 3 in -x and in +z: no matter in the region x < -53.2 and z > 37.32 above the opening. Fault: each opening extended alone.
- C15 After C7, length 146.4: skin still y = 41.200; level 5; volume of F 379,853.460; voids 295,682.227; part 84,171.233 (tolerance 0.1). Undo and redo give the same hash. Fault: pulls saved as places.
- C16 C10 with KeepMatter 1.6: wall behind the slot 1.600, plane y = 33.2, bon; the ledge is 0.56 at z = 30.8. With 1.2: plane y = 32.8, and the wall is on the limit, bon. Fault: K added after the voids, so it fills the slot.
- C17 Handle of diameter 40, length 120, waist of radius 15 at x = 60 (control ring 12.5/20): volume of the mesh before the pockets 133,625.6 (tolerance 0.1; the ideal surface gives 133,640.5); wall over the pockets 6.032, at x = 89 where they start, between the pockets at least 2.50: bon with limit 1.2. Level 4, 65,536 triangles, e = 0.0105.
- C18 Six pockets only, no recess. Waist at x = 100, corner of the hexagon pocket at 13.7470 from the axis: waist diameter 30.0 gives 1.2514, bon; 29.8 gives 1.1514, refuse (tolerance 0.001). Fault: pocket measured on its flats, which gives 1.65. With the recess of 34 (x 115 to 120), the waist 30.0 leaves 1.0997 there: refuse.
- C19 STEP of C7: exact planes stay planes, at most 20,000 free triangles (level 4, e = 0.034), eng/step-reader reads one closed solid, its volume equals the mesh within 1e-6 relative. The wall check runs again on this mesh. Fault: the message says 'exact' for the free part.
- C20 Cube of 20 (8,000), one corner at the origin: top triangle missing 6,666.667, repaired 8,000; top triangle turned 5,333.333, repaired 8,000; all turned -8,000, repaired 8,000; a double and a flat triangle removed and counted. Fault: a repair with no report.
- C21 Ball of radius 20 with a hole of diameter 8 through its centre: length of the hole wall 39.1918; matter left 31,519.94 of 33,510.32 for true curves; the 64 facets of the hole have 0.998394 of the area of the circle. Fault: the hole stops at the first skin.
- C22 Cube of 1,200 triangles lightened to 12: distance 0 in both directions. Second form: a flat plate with a 1 mm bump between vertices of the result; the answer must be 1.000. Faults: one direction only; distance at vertices only.
- C23 Curve (0,0) (5,8) (10,0): 20 segments, area 26.6000 against 26.6667 true. An I of 2 x 10 raised by 0.8: 16.0 mm3; engraved by 0.6: 12.0. A square O of 10 x 10 with a hole of 6 x 6, raised by 0.8: 51.2. Faults: O filled; text in the mirror.
- C24 Strip of 10 x 10 raised by 0.8 on a cylinder of radius 20: 80.824 mm3, stretch 1.0328 (3.3 percent); engraved by 0.6: 60.664. Fault: flat top, which gives 101.03.
- C25 Hollow of radius 2: relief 2.5 refused, 1.5 accepted. Fault: a moved triangle that turns over is accepted.
- C26 Bar 10 x 10 x 100. Bend of 90 degrees: middle radius 63.6620, outer arc length 107.8540, inner arc length 92.1460, volume 10,000 (9,998.996 with 8 x 8 x 64 cells). Twist: 10,000 for the true form (same cells: 9,988.771 with all side diagonals up along the twist, 10,009.222 with all against it, 9,998.996 with mirrored or alternate diagonals). Taper to one half: 5,833.333. Fault: angle taken in degrees.
- C27 9 x 5 dots of diameter 2, height 0.6, 64 facets: 84.6868 (84.8230 for true circles). Fault: half dots kept at the margin.
- C28 The hash of C7, C10, C16, C17 and C33 is the same in a unit test on Windows, Linux, macOS and the emulator (row B9.10). B10.1 adds the hash of C20 and B10.4 adds the hash of C24, in the same test. The real phone is seen at B10.6, which changes the probe one time. Fault: one FMA call.
- C29 After one more pull, the old answer says perime at once. Fault: the old 'bon' stays.
- C30 Wall rule on thin forms, limit 1.2. Cut wedge with an end of 1 mm: 30 degrees gives 1.000, refuse; 46 degrees gives no wall there. Sharp wedge of 30 degrees gives 0, refuse; 60 degrees gives an ordinary edge. Plate of 1.25 with a round end of 64 facets gives 1.2378, bon. Box of 10 with a chamfer of 1 gives 10.000. Faults: only nearest places counted (the cut wedge passes); no correction for a round end (the good plate gets 1.1548 and a refuse).
- C31 End of the cylinder of C6: centre point +9 gives skin +4.000. The rim does not move. Fault: one 16-sided face on the end, with no point to pull.
- C32 C7 with symmetry on y: both sides +8.000, level 5, added volume of the mesh 24,808.11 (tolerance 0.1). A point on the mirror plane keeps no movement across it. Fault: the two movements add.
- C33 Blind hole of diameter 8, depth 10, on the middle of the +y side of a solid block with the outside sizes of box 1, then push -2: useful depth 9.1185. Answer: ca depend, with the field 'profondeur utile'. The value 9 gives bon, the value 9.5 gives refuse. Fault: answer bon with depth 10.
- C34 STL with two closed cubes of 20, moved by 10: repaired volume 12,000 with '1 forme reunie'. A shell that crosses itself: refuse with the place. Fault: 16,000 and bon.
- C35 Plain block (not box 1) with rounds of 3 mm on the four upright edges: freeing is refused, the button gives Pli 3, measured radius 2.97 on level 6 (the mesh of rule R1, level 5, gives 3.07 and the same Pli). Fault: the rounds stay in V and cut the new skin.
- C36 A project with text, opened by an app with another font file: same hash. Fault: the text reads the font of the app.
- C37 Free ball of radius 20 (section 3.3): 26 points, 24 faces, level 5, 49,152 triangles, e = 0.005. Limit points between 19.948 and 20.000 from the centre. Volume of the mesh 33,363.00 (tolerance 0.1). The exact ball has 33,510.32. Fault: all points at one distance.
- C38 Free ring, R = 30, r = 10: 128 points, 128 faces, level 4, 65,536 triangles, e = 0.009. Distance of the limit points to the circle of the tube between 9.986 and 10.002. Volume of the mesh 59,111.60 (tolerance 0.1). The exact ring has 59,217.63. Fault: the factor f16 left out.
- C39 Arm. Cube of 60 with 3 × 3 × 3 cells (56 points, 54 faces, 12 edges at 255 = 36 cage edges). Pull the middle face of the +x side out by 20 along x, two times: 64 points, 62 faces, at most 5 edges at a point, so factor 2.25. New points 56 to 59 at x = 50, then 60 to 63 at x = 70. Limit of the tip at x = 68.395. The error stays above 0.01, so the level is the last one under 100,000 triangles: level 4, 31,744 triangles, e = 0.120, volume 228,129.30 (tolerance 0.1). Then remove the four edges of the loop at x = 50: the points 56 to 59 go, 60 to 63 keep their numbers, 29,696 triangles, volume 229,361.49. The next new point is 64. Faults: the points 60 to 63 get the numbers 56 to 59; new edges get crease 255.
- C40 Loop. On the freed box with no pull, a loop at 0.5 of the edge from the side −x to the middle: 34 points, 32 faces, volume 263,664.3072 with no change. The same loop after C7: level 5, 65,536 triangles, added volume 13,645.91 in place of 12,404.06 (tolerance 0.1), and the skin at the pulled point goes from 8.000 to 9.000. The app shows this change before the person accepts. Fault: the loop is added with no word on the change.

# PACKAGES
1. 1. Measure Manifold, decision D1. Files: docs/adr, Design.Geometry.Manifold/Native/ManifoldNative.cs, ManifoldGeometryBackend.cs, new Design.Contracts/Geometry/IProvenanceOps.cs, Design.Tests/Geometry. Add the calls reserve_ids, as_original, run_index, run_original_id, face_id, hull_pts, set_tolerance. Needs milestones 2 and 5. First step: one small test calls each new function on Windows, Linux, macOS and the emulator, before other work. (The library for Linux in the repository has all of them; the others were not looked at.) If one is missing on one system: D1 = the exact numbers of the kernel, section 12. Done when: 200 random cuts of a skin keep each exact vertex within 1e-7 mm, D1 holds the measured value, and the build log shows contraction off.
2. 2. Expected answers, by another agent. Row B10.0 writes the answers of cases C20 to C27, C34 and C36. Files: Design.Tests/FreeForm/Cases/, docs. Cases C1 to C19, C28 to C33, C35 and C37 to C40. The folder of the answers is in 'forbid' for the developer. Done when each answer has its calculation and its planted fault.
3. 3. Smooth surface. New folder Design.Core/FreeForm: Cage, CageRefiner, CageLimit, CageDeviation, rule R1. Done when C1 to C6 and the factor table for 3 to 24 edges pass.
4. 4. Free, pull and crease. Files: Design.Core/Commands (FreeBase, UnfreeBase, MoveCagePoints, SetCageCrease), Hosting/HandlerCatalog.cs, Features (FeatureList, Regeneration, KernelProjection), Document/BodyRecord, Persistence, docs/diagnostics.md. Needs 3. Done when C3, C7, C15, C31, C32, C35 pass and all test projects open with the same drawing.
5. 5. Exact zones last. New MixedShape in Design.Core/FreeForm; BooleanStep, the handlers of Subtract, Union and Hole; KeepMatter; GetUnfreedZones; crossing test. Needs 1 and 4. Done when C8, C12, C13, C14, C16, C33 pass.
6. 6. Walls, gap and mass, decision D2. Files: Design.Core/Queries (CheckWallsAndGaps, CheckInterference, NearestPoints, GetMassProperties, CutMass, GetFaces, GetFaceAt, MeasureTarget). Needs 5, and the limit record of milestone 7 or test data. Done when C9 to C12, C17, C18, C29, C30 pass and no planted fault gets bon. Packages 1 to 6 need no window.
7. 7. PC tool. Files: Client.App/Ui (WindowUi.Ring, Command, Card, Overlay, new WindowUi.Cage), new CageDrag, SceneRenderer, SessionBodies; Client.Core input, gizmo and picking; the language file. Needs 6. The owner accepted the mock-up on 2026-12-24 (Q80). Done when a scripted run frees, pulls, types a value, reads the card, docks it and undoes.
8. 8. Phone tool. Files: PhoneMeasure.cs, WindowUi.Pad, IntentMachine.cs (mode Cage), docs/android-test-sheet.md. Needs 7. Done when the same run passes by adb with screenshots, and the time of one release is written down.
9. 9. Export. Files: Design.Core/Export (StepExport, StepRings, StlExport), eng/step-reader, one ADR (amends ADR-0070 item 3). Needs 6. Done when C19 passes.
10. 10. More forms and arms (the P2 commands). Files: Design.Core/FreeForm, Commands, Client.App/Ui/WindowUi.Cage. Needs 6 and 7. Done when C37 to C40 pass.
11. 11. Proof of milestone 9. Files: Design.Tests/Scenarios, eng/scenario-run. Needs 7 to 9; package 10 only if it is Done. Done when the first sentence of C28 passes. The probe (CrossPlatformProbe.cs) changes at big stop 3 only.
12. 12. Imported STL as a solid, decision D3. Files: Design.Core/Import (MeshRepair, SolidFromMesh), Hole direction, StlOpening.cs, WindowUi.Place. Starts after boxes stop 2 (row B8.2). Done when C20, C21, C34 pass, and the hash of C20 is in the test of C28.
13. 13. Lighten. New Design.Core/Import/MeshReduction, Assets, ImportStl. Needs 12. Done when C22 passes and a file of 300,000 triangles goes to 50,000 with its upper distance shown.
14. 14. Text and patterns on plane faces, decision D4. New Design.Core/Outlines (font reader). Needs milestone 6. Done when C23, C27, C36 and the letters é, è, ç, à, œ pass.
15. 15. Text and patterns on cylinders and free faces. New OffsetSkin. Needs 6 and 14. Done when C24 and C25 pass, and the hash of C24 is in the test of C28.
16. 16. Bend, twist, taper, and OBJ. New Deform and CageObj in Design.Core/FreeForm. Needs 5. Done when C26 passes and a cage goes to OBJ and back with the same bits.
17. 17. Box 2 and big stop 3. The agent prepares one version with rounder long sides; the owner pulls his own. Pass rules: zero false bon, zero good object refused, both devices.

# RULES TO CHANGE
- docs/limits.md, "The geometry", line "Surfaces, a closed list of five": B9.3 adds that a free form is a mesh beside the kernel, never a sixth surface of it, and that exact zones stay in the kernel.
- docs/limits.md, table "Refused" (several radii at one corner and rounds on a free form; a general calculation of surfaces; a tolerance for each face, edge or point): no change. The new decisions must say that they respect them: no NURBS, no general intersector, no round between a free and an exact face. The last line already permits a repair that the app names and that keeps the original.
- The old lines 170 to 263 of the charter do not exist any more (v0.623). Do not look for them.
- docs/adr/0083-the-mesh-body-and-the-stl-import.md:133 (item 4, a mesh body can only be viewed and exported): amend for SolidFromMesh; line 143 (item 6, 300,000 triangles): no change.
- docs/adr/0076-the-cylinder.md:117 (item 6) and docs/adr/0245:86 and :104 (size in effect, values of GetFeatures): the free state is one more value in effect of a creator, with the same exception for FeatureList, Regeneration, KernelProjection.
- docs/adr/0250-the-print-measures-of-the-geometry.md:48 and :74 (exact rationals, basis Guaranteed): add the basis Bounds with a low and a high value for a free body.
- docs/adr/0206 line 88 (40,000 pieces before the solids): for a free body, count the pieces that remain after the tree of boxes.
- docs/adr/0070-step-export-of-the-owned-kernel.md:69 (refusal of a body that the kernel does not give): amend for exact planes plus facets with a written deviation.
- docs/adr/0058-the-engine-reads-the-owned-kernel.md, item 3 ("The refusals", GetFaces): add the entry free and the exact faces of a freed body.
- docs/adr/0074 (probe of determinism): new shapes in the probe, one change of the expected hash per big stop.
- docs/adr/0091 (fonts of the interface): the font Instrument Sans is also a source of outlines for shapes, so Engine code needs it as a shared resource and its hash goes in the command.
- docs/adr/0198 (Hole needs a plane face): optional direction for a free or an imported face.
- docs/diagnostics.md: the nine new codes of the sheet, in the same change as the code that raises them.
- docs/roadmap.md: rows for the 17 packages; in docs/fr/ou-on-en-est.md the sentence « Le dessin avec des cotes et la forme libre iront ensemble, sur la même pièce » stays true.
- e4ded768:docs/proposals/2026-12-04-architecture-council.md:97 to 103 (finding C3): Manifold 3.5.2 already turns contraction off in its own CMakeLists.txt, lines 194 and 231 to 237; close the finding after a check of the real build log.

# CHOICES
- Softness of an edge (Pli): recommended six steps, Rond, 1, 2, 3, 4, Vif, with the measured radius shown. Other option: a free slider.
- Symmetry: recommended on at the start, with a visible switch.
- Exact zones: recommended a padlock and an outline, with no new colour, because cyan already means selected and amber means a proposal of the assistant.
- Value during a pull: recommended the movement of the skin, not of the point of the cage.
- Start grid of a freed box: recommended 2 x 2 x 2 cells, 26 points, because it is easy to touch on the phone. More points come with Ajouter une boucle.
- Font of the text on a part: recommended the font that the app already holds. Other font files come later.
- Text on a curved face: recommended projected straight, with the stretch shown. Other option later: text that wraps around.
- Outer look of box 2: recommended that he pulls it himself at big stop 3; the agent prepares a version with the two long sides swollen by 8 mm for the tests.

# SOURCES
- Milestones 9 and 10, levels A, B, C, exact zones last, STEP in facets accepted by the owner: older planning file plan.md lines 188-189, 235-252, 921-930, 1003-1005 and annex-1.md section 10. Read.
- Sizes of box 1, lid, slot and handle: five/objets.txt. Read. Volume of the box 52,112.64 mm3 calculated again and equal to the sheet (52.11 cm3).
- CreateSolid takes a closed mesh: Design.Contracts/Geometry/ISolidMeshOps.cs and Design.Geometry.Manifold/ManifoldGeometryBackend.cs:365. Read.
- A mesh body takes no part in a cut today: Design.Core/Commands/HoleCommandHandler.cs:92, BooleanStep.cs:33, SubtractCommandHandler.cs:77. Read.
- Edit of a box size reruns the steps after it: docs/adr/0245 line 86 and Design.Core/Commands/SetBoxSizeCommandHandler.cs. Read.
- Limits 300,000 triangles, 40,000 pieces, 150,000 tests, 16 MiB: Design.Core/Import/StlReader.cs:15, Queries/CheckInterferenceQueryHandler.cs:155 and 161, Assets/AssetStore.cs:15. Read.
- Global length value 0.01 mm: docs/adr/0225 lines 49-54. Read.
- Forbidden functions are scanned in Design.Contracts, Design.Core, Design.Geometry.Manifold, Design.Kernel: Design.Tests/Governance/DeterminismCallGateTests.cs. Read.
- Fonts in the app are under the OFL licence: docs/adr/0091 and Client.App/Assets/Fonts. Read.
- Touch targets of 48 dp: docs/adr/0221. Read. Gestures: docs/adr/0026 line 51 and ADR-0241 note at line 93. Read.
- Selected colour cyan: Client.App/Ui/Theme.cs:69. Read.
- STEP writer writes planes, lines and circles, uncertainty 1e-7: Design.Core/Export/StepExport.cs. Read.
- Subdivision rules, limit and crease masks: OpenSubdiv, https://github.com/PixarAnimationStudios/OpenSubdiv/blob/release/opensubdiv/sdc/catmarkScheme.h and crease.h, Tomorrow Open Source Technology License 1.0 (Apache 2.0 with another section 6). Read for the formulas; no code copied. The limit mask was also checked by convergence. Calculated.
- Crease values from 0 to 10 and their meaning: https://github.com/PixarAnimationStudios/OpenSubdiv/blob/release/documentation/subdivision_surfaces.rst. Extract.
- Limit position of an extraordinary point and cubic patches at regular points: Loop and Schaefer, Microsoft Research MSR-TR-2007-44. Extract.
- Patent US6222553B1 on semi-sharp creases, state expired, anticipated 2017-08-04: https://patents.google.com/patent/US6222553B1/en. Extract by a reading tool; Google says that this state is an assumption. Not legal advice.
- Manifold 3.5.2 (Apache 2.0) turns contraction off, CMakeLists.txt lines 194 and 231-237; run original ID and face ID in include/manifold/mesh.h; hull and ID functions in manifoldc.h; only new vertices collapse after a boolean, boolean_result.cpp:953 and comments of edge_op.cpp. https://github.com/elalish/manifold/tree/v3.5.2. Read.
- List of functions of a mature cage tool, used to define the whole tool: https://help.autodesk.com/cloudhelp/ENU/Fusion-Sculpt/files/FRM-MODIFY-TOOLS.htm. Extract.
- Reduction by quadric error, Garland and Heckbert 1997: https://www.cs.cmu.edu/~garland/quadrics/quadrics.html. Search result only.
- All numbers of the cases, levels, weights, walls, volumes, times in Node.js and bytes per STEP facet: own scripts in planning folder work/freeform (cc.js, a.js to g.js). Calculated.

# VERIFIED BY THE CHECKER
- Second program for the surface, written by me with another method (planning folder work/ffcheck/sd.js, c1.js): C1 to C5, C7, C13 and C15 give the numbers of the draft.
- Third program, by another agent, 2026-12-24: C2, C3, C6, C7, C9 to C12, C15, C17, C32, C33 and C37 to C40. The volumes of C7, C15, C17 and C32 were those of the ideal surface. They are now those of the mesh at the level of rule R1, as section 0 says.
- Wall rule (wall.js, wall2.js in the same folder): rule of today against rule W, on box 1 with pushes from 0 to -2.5 at levels 3 to 5, and on wedges, a plate with a round end and a chamfer. The box model of this test holds the pushed side, the cavity wall, the slot, the top and the bottom. It does not hold the other three sides.
- Factor of the skin error (tail2.js): 3, 4, 5, 6, 8, 16 and 24 edges at a point, on five forms each. Section 16 of the sheet says 9 counts; the full run covered these 7. The largest factor is 2.94.
- Freed cylinder with a grid on its ends (cyl.js): count of faces, at most 4 edges at a point, radius, volume, end pulled by +9 gives +4.000, waist of C17 and C18 on the facets of levels 3 and 4.
- Other numbers (c4.js): Pli radii, Pli 3 = 2.97 mm on the upright edges of box 1, grab factors, C12 area, C20, overlapping cubes, C21, C23, C24, C26, C27.
- By hand from the formula of the influence, not by a program: C16 ledge 0.56 mm and C33 useful depth 9.1185 mm.
- From the scripts of the draft, which I ran again but did not write a second time: the wall 2.506 of C17 (its wall over the pockets was 6.09, and B9.0 corrected it), the first opening at push -7.2 and the slot wall 0.219 of C12, 975 bytes for each STEP triangle, the error of the half angles, 9,998.996 of C26, 101.03 of C24.
- Not calculated by any program: C22 second form, C25, C30 answer for a real mesh with a tree, C35 and C36 as whole flows.
- Repository, read only, at d617d28f, clean and not changed: ADR-0250 items 1 to 7, ADR-0198 items 1 to 9, ADR-0057, ADR-0058, ADR-0089 item 6, ADR-0048, FeatureList.cs, IBooleanOps, IExtrudeOps, KernelSolid, GetMassProperties and CutMass, StlReader limit 300,000, CheckInterference limits 150,000 and 40,000, AddGroup.memberIds as a comma text.
- Web, read today through a summary tool: Manifold 3.5.2 CMakeLists.txt (contraction off for GCC and Clang, precise for MSVC, Apache 2.0), manifoldc.h (each function that package 1 needs exists), boolean_result.cpp (kept vertices are copied with no change, then a simplify step runs), OpenSubdiv catmarkScheme.h (limit weights agree with section 3.1), patent US6222553B1 (shown as expired).
- Not verified: speed of the booleans, speed on the phone, what the simplify step of Manifold does to exact vertices, how other CAD programs open a large STEP file, Garland and Heckbert 1997, Loop and Schaefer, the tool list of Fusion.
- Answers of the owner used: 64 to 70 as given with the task. Answers 71 to 74 come from the project memory and from a background note, not from the task text. If they are wrong, section 8 (optional data) and section 13 must change.