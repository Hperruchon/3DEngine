# MILESTONES 6 AND 7: DEVELOPER SHEET

Date: 2026-12-23. State: planned, checked again by a second agent. Nothing is built and nothing was run in the app.

**How to read this sheet**
- [A] = technical decision of the agent. You can reverse it. Write the reason if you do.
- [TASTE] = small choice with a recommended answer. It is in the list for the next big stop (section 8). Do not wait for it.
- "Next free" = take the next free ADR, TASK and version number. The boxes lane starts at the numbers of order.md section 4.
- Lengths are in mm. Forces are in N.
- The words are those of `annex.md`: bon, refusé, ça dépend, pas vérifié, périmé.
- If this sheet and `annex.md` disagree, `annex.md` wins, except where this sheet says "correction".

**Rules for both milestones**
1. The functions are the same on PC and phone.
2. Each act is possible by hand. The assistant never blocks an act.
3. Each text is in French in the language file (package W5). No text is in the code.
4. A slow check never blocks the drawing.
5. The worst fault is a false "bon". One false "bon" stops the merge.
6. A number of box 1 is test data. Do not write it in the code of a tool.
7. The drawing records use only + - x / and sqrt. No angle is stored.
8. A value past a limit by 0.000001 mm or less counts as on the limit (`annex.md`, section 4). Use this margin in each comparison and in each tie of this sheet. Without it, 7.6 - 2 x 3.2 gives 1.1999999999999993 and a correct part is refused.
9. Change the determinism probe one time, at the big stop. Collect the new steps until then.

---

# MILESTONE 6: REPEAT AND MIRROR

## 6.1 What he can do

He taps a flat side, chooses "Répéter", and sees the ribs immediately. The box changes from 100 to 140 mm. The spaces between the ribs stay equal, the two ends stay equal, and no rib enters an opening. He can mirror a part, or draw one half and complete it.

## 6.2 The whole tool, in parts

| Function | Part |
|---|---|
| Pattern of whole bodies: line, grid, axis | exists (AddPattern). Keep it |
| Raised rib, in a line, on a flat face, follows the size | 1 |
| Change or remove the ribs later | 1 |
| Stop at an opening | 1 |
| Sunk groove, hole | 2 |
| Grid on a face | 2 |
| Leave out one copy with a tap | 2 |
| Mirror a body as a new part | 3 |
| Draw one half and complete it | 3 |
| Around an axis on a round side, along a whole outline | 4 |
| A sketch as the repeated shape, ready motifs | 5, after box 1 |
| Along a free curve or a free form | after milestone 9 |

Box 1 needs part 1 only. Parts 2 and 3 belong to the milestone. Do part 4 only if part 3 is green.

## 6.3 Why a new step

- An instance of a body cannot be joined to another body: `E-INSTANCE-CONSUMED` (ADR-0262, items 2 and 3).
- `AddPattern` has a fixed step, so it does not follow a size change (ADR-0263).
- The best model in the repository is `Hole` (ADR-0198). It names a face, makes its tool again at each rebuild, and makes a new body.
- The model for "change it later" is `SetBoxSize` (ADR-0245). The last valid change wins.

## 6.4 The records

All records go in `Engine.Core/Commands`. They hold what the person typed, never a calculated place. Schema version 1.

**`RepeatShape`**

| Field | Meaning |
|---|---|
| `bodyId`, `featureId`, `element`, `itemId`? | the body and the face, as in `Hole` |
| `shape` | `rib` or `groove`. Part 2 adds `hole`. Part 5 adds `sketch` |
| `section` | `rectangle`. Part 2 adds `triangle`, `trapezoid`, and `round` with 8 facets |
| `width`, `height` | sizes of one copy. For a groove, `height` is the depth |
| `directionX/Y/Z` | direction of the row, in the frame of the body |
| `mode` | `spacing` (default), `count` or `fixed` |
| `pitch`, `count`? | wish from the start of one copy to the start of the next, and number of copies |
| `margin` | free length at both ends of the row |
| `marginLow`, `marginHigh` | free length at the two ends of each copy. Default 0 |
| `clearance` | distance to an opening. Default = `width` |
| `pitch2`, `count2`, `skip` (part 2) | second direction, and a text list of the copies left out |

- The client calculates the direction from a tapped edge. If he taps no edge, the row goes along the longest straight edge of the face. The copies then go along the other direction. [A]
- The engine projects the direction on the face. It refuses a direction that is square to the face.
- `skip` is a text list with commas, as the references of `AddRequirement`. In a row its items are numbers of copies: `2,5`. In a grid they are pairs, first direction then second direction: `2:3,4:1`. The numbers are the `i` of section 6.5: **the first copy is 0**. All copies left out: refused with `E-REPEAT-VALUE-INVALID`. A number that no copy has after a size change does nothing, and the message `W-REPEAT-CUT` names it.
- "Low" and "high" follow the second direction e2 of section 6.5. On two opposite sides, e2 points up on one side and down on the other side. The client exchanges the two values where e2 points down, so « Bas » is always the lower end. [A]

**`SetRepeat`**: `repeatId` and the same values. The last `SetRepeat` in effect wins.

**`RemoveFeature`**: `featureId`. The step stays in the history and adds nothing. The body takes the shape that it had before the step. Later steps run again. Use the same mechanism as the remove command of milestone 3.

**`MirrorBody`** (part 3): `bodyId`, `mode` = `new` or `joined`, and one plane: a datum, a face name, or an origin plane `xy`, `xz` or `yz`. **`SetMirror`** changes the plane. To remove a `joined` mirror, use `RemoveFeature`. For `new`, use `RemoveBody`.

**Decisions to write**: one ADR for the repeat and one for the mirror, in the same commit as the code. Each ADR names the files outside `Engine.Core/Commands` that it changes, as ADR-0076 item 6 and ADR-0245 item 4 did.

**Codes to register**

| Code | When |
|---|---|
| `E-REPEAT-FACE-NOT-FOUND` | the face does not exist |
| `E-REPEAT-FACE-CURVED` | the face is not flat |
| `E-REPEAT-VALUE-INVALID` | a size is zero or less, the wish is not larger than the width, or the direction is square to the face |
| `E-REPEAT-NO-ROOM` | the usable length is less than one width, or a fixed row does not enter, or the copies of the count mode would touch |
| `E-REPEAT-TOO-MANY` | more than 1000 copies (the limit of `PatternSteps.MostCopies`) |
| `E-REPEAT-NOT-WHOLE` | a copy touches another shape, or a groove goes through |
| `E-REPEAT-NOT-FOUND`, `E-REPEAT-ID-IN-USE` | `SetRepeat` names a wrong step, or the id is used |
| `E-MIRROR-PLANE`, `E-MIRROR-EMPTY` | no plane, or nothing to mirror |
| `E-MIRROR-APART` | `joined` would give more than one solid piece |
| `W-REPEAT-CUT` | some copies are cut or left out. The message gives the numbers |

Keep the existing codes for a mesh, a body with a fault and a failure of the backend, as `Hole` does. A lost face after a change freezes the step, as `Hole` does.

`SetRepeat` refuses values that are impossible on the present face. If a later size change makes the step impossible, do not refuse the size change. Keep the last good shape with the existing fault `W-FEATURE-SIZE-REBUILD-FAILED`. The verdict becomes "pas vérifié".

## 6.5 The calculation

Put the row in one pure function with no dependency: `Engine.Kernel/RepeatLayout.cs`. Other programs can use it.

**The row.** L = length of the face along the direction. U = L - 2 x margin. w = width. p = wish.

1. If U < w: refuse with `E-REPEAT-NO-ROOM`.
2. Spacing mode: k = floor((U - w) / p + 1/2). A tie goes up.
3. If k = 0: one copy, in the middle of the face.
4. If k > 0: real pitch q = (U - w) / k. There are k + 1 copies. Copy i starts at margin + i x q.
5. If q is not larger than w, use k - 1 and go to step 3. Copies then never touch.
6. Count mode: k = count - 1, then steps 3 and 4. Refuse if q is not larger than w.
7. Fixed mode: the pitch and the count stay. The row is centred. Refuse if (count - 1) x p + w > U.

The real pitch differs from the wish by at most 1/(2k): 50 percent with one interval, 10 percent with 5, 5 percent with 10. Always show the real space.

Calculate with `Rational`. Round one time, at the end.

**Openings.** For each copy:
1. Take the strip of the copy on the outline of the face. The outline is that of the solid before the step.
2. Make the strip wider by `clearance` on both sides, for the openings only.
3. Collect the blocked heights. Keep the free pieces.
4. At an opening, take off `clearance`. At an edge of the face, take off `marginLow` or `marginHigh`.
5. Drop a piece shorter than 2 x w. [A] A shorter piece looks like a dot and not like a rib.
6. Count the copies that are cut and the copies that are left out. Send `W-REPEAT-CUT`.

A copy continues after an opening. A second repeat on the same face sees the first ribs as openings.

**The frame.** n = exact normal of the face plane. e1 = direction projected on the plane, exactly. e2 = n x e1. For each axis, one factor = the double 1 / sqrt(e . e), read as a `Rational`. Each prism then has exact corners, also on a turned body.

**The solid.** Make one tool of separate closed prisms, 8 corners and 12 triangles each. Do one boolean operation.
- Rib: the tool starts at height / 8 inside the body. Union.
- Groove: the tool starts at height / 8 outside the body. Subtract.

**Two checks before the step is accepted.** Both are exact.
1. Volume: the change of the volume is equal to the sum of the exact volumes of the prisms above the face, calculated from their own corners. Do not compare with width x height x length: the record holds doubles, and the factor of each axis is rounded, so a correct part would be refused (case REP-19).
2. Whole faces: each top of a rib and each floor of a groove exists, with its full area width x length.

Check 1 alone is not sufficient. A groove exactly as deep as the wall has the right volume, but the wall is a slot. Check 2 finds it. If a check fails: `E-REPEAT-NOT-WHOLE`, with the place.

**Names of the faces:** `FaceTag(commandId, "r{i}/{piece}/top")`, then `side-a`, `side-b`, `end-a`, `end-b`. For a groove, `bottom` replaces `top`. i counts from the first end and starts at 0. The piece counts from the low end and starts at 0.

**Defaults** [TASTE]

| Value | Default | Reason |
|---|---|---|
| width | 1.2 | three lines of a 0.4 nozzle |
| height | 0.8 | two lines |
| wish | 4.8 | four widths |
| margin | wall thickness if known, else 3 widths | the end rib stays on the solid corner |
| ends of a rib | 0 | a rib that starts above the plate hangs in the air |

**Mirror: the points.** p' = p - 2 x (n . p - d) / (n . n) x n. Reverse the order of the points of each polygon. Without this the volume is negative.
- The exact shape: reflect the polygons of the kernel.
- The shape of the backend: do not send the kernel polygons. After a boolean, one long edge can meet two short edges, and `ISolidMeshOps.CreateSolid` needs each edge in exactly two triangles. Take the triangles of the backend (`ITessellationOps.Tessellate`), join the corners that are equal bit for bit, reflect them, reverse each triangle, then call `CreateSolid`.
- `KernelSolid.Rotate` refuses a reflection (`KernelSolid.cs:331`). Keep this. Add a separate function `Mirror`.

**Mirror, mode `new`.** The copy is an instance with a reflection.
- Its `Source` is the source body. Its placement never holds a reflection. The reflection is in the shape.
- Body turn R, offset t, document plane with normal m: the new shape is the source reflected through its own origin with the normal (R transposed) x m. The new turn is R. The new offset is t reflected in the document plane.
- Its geometry key is `GeometryKeys.Derive(mirror command id, geometry key of the source)`.
- The present `InstanceFollow` reads records only and copies the key of the source. Change it: for a mirrored copy it calculates the new key. The bus then makes the reflected solid if the backend does not hold it, in the same commit, through `RecordingBackend`. If this fails: keep the last key and set the fault `W-FEATURE-REBUILD-FAILED` (it exists; add this command to its text in docs/diagnostics.md).
- A step that consumes the copy is refused, as for an instance. `MakeIndependent` gives it its own shape.
- It is a different part. It gets its own STL file. Never write "à faire 2 fois" for a part and its mirror.

**Mirror, mode `joined`.** Union of the body and its reflection in one step. A corner at 0.000001 mm or less from the plane keeps its coordinates, so the halves meet with no thin gap. The result must be one shell. If not: `E-MIRROR-APART`, and offer "Nouvelle pièce".

**Part 4.** Along an outline: length L by `sqrt`, closed row, k = floor(L / p + 1/2), k copies. Around an axis: the client sends the quaternion of one step.

## 6.6 What changes in the other answers

- After the step, the answers for gaps, travel and walls become "périmé" and run again.
- A groove can make a wall too thin. In box 1, 1.6 mm stays behind the groove of the lid. A groove deeper than 0.4 goes below 1.2.
- A rib narrower than the typed wall limit is refused by the wall check.
- A rib can stop the movement of another part. The travel check finds it.

## 6.7 The screens

**PC.** He selects a flat face. "Répéter" is on the ring. A card opens near the face. He can move it, or dock it at the right or at the bottom (Q69). Fields: Forme, Largeur, Hauteur, Sens, Espacement voulu, Marge. Under "Plus": Mode, Bas, Haut, Distance aux ouvertures. The ribs show in cyan before "Créer". Amber is for a proposal of the agent. The pointer can drag the space and the height.

**Phone.** The same card is at the bottom, with the height of `screens.md` 5.2. It has one line with three values and a number pad. Each target is at least 48 dp.

**Later change.** A tap on a rib, or on its line in the history, opens the same card.

Use the card of milestone 2 (row B2.3). The place of "Répéter" is in screens.md section 2.2.

| State | Text |
|---|---|
| Empty | « Touche une face plate, puis choisis Répéter. » |
| Ready | « 22 nervures, 3,50 mm entre deux. » |
| One rib | « 1 nervure au milieu : la place manque pour deux. » |
| Above 1 s | « Calcul : 0,8 s sur 2 s. » and « Arrêter » (`screens.md` 2.5) |
| Done | « 22 nervures posées. » |
| Followed | « La boîte a grandi : 30 nervures au lieu de 22, 3,59 mm entre deux. » |
| Cut | « 2 nervures s’arrêtent avant l’ouverture. » |
| No room | « Refusé : il faut au moins 1,2 mm de place, il y en a 0,6. » |
| Wish too small | « Refusé : l’espacement doit être plus grand que la largeur. » |
| Not flat | « Refusé : cette face est courbe. Choisis une face plate. » |
| Touches | « Refusé : une nervure entre dans une autre forme, ici. » |
| Goes through | « Refusé : la rainure traverse la paroi, ici. » |
| Wall | « Refusé : il reste 0,8 mm de paroi, la limite est 1,2. » |
| Wall not finished | « Pas vérifié : le contrôle de la paroi n’a pas fini. » |
| Changed | « Périmé : la boîte a changé, nouveau calcul en cours. » |
| Lost face | « La face des nervures n’existe plus. Touche la nouvelle face, ou supprime les nervures. » |
| Mirror | « Choisis le plan du miroir. » « Nouvelle pièce » « Compléter la moitié » |
| Two pieces | « Refusé : la moitié ne touche pas le plan. Choisis Nouvelle pièce. » |

## 6.8 Limits, speed, stop rule

- Limits of part 1: flat faces, 1000 copies, no imported STL face, no rounded rib ends.
- Speed target [A]: 60 ribs in less than 1 s on the PC and less than 10 s on the phone. These are the limits of `annex.md` for "no sign" and "in the background". Nothing is measured. Package M6-2 measures first.
- If it is too slow: build the result directly. Cut the face in strips and add sides and tops. Keep the two checks.
- Stop rule: two failures, then a fresh agent one time, then park. Fallback: raised rectangular ribs on one flat face, spacing mode, stop at openings.

---

# MILESTONE 7: READY TO MAKE

## 7.1 What he can do

He says how each part is made, and from what. The app answers for each gap, each wall and the plate, and names the value that decides. He gets one STL and one STEP for each part, one sheet and one picture. The app never drives a printer. A free printing program only receives a file.

## 7.2 The whole tool, in parts

| Function | Part |
|---|---|
| Process and material with a source for each value | 1 |
| Second answer for each gap, with the making | 1 |
| Heights rounded to the layers | 1 |
| Plate, height, face on the plate | 1 |
| "Bloquer la rotation", with bought parts | 1 |
| The catch calculated again with the making | 1 |
| STL and STEP for each part, sheet, "périmé" | 1 |
| Picture | 2 |
| Measuring piece, never mandatory | 3 |
| Surfaces with nothing under them (information) | 3 |
| Share button of the phone, 3MF, bending, laser, wood joints | later |

Supports, filling, speed, weight and time stay in the printing program.

## 7.3 The records

A process and a material are data sheets of the common store: **`DataSheetRecord`** in `Engine.Contracts/Data/`, with the family `process` or `material` (`registry.md` 3.3). B2.1 makes the record and the store. Each value is a **`DataValue`** (`registry.md` 3.1). This milestone adds sheets and no record for a sheet.

One table in the code gives the known names, with unit and permitted range:
- Process: `gradeBestInside`, `gradeBestOutside`, `gradeWorstInside`, `gradeWorstOutside` (6 to 14), or measured `insideLow`, `insideHigh`, `outsideLow`, `outsideHigh` (mm). Then `firstLayer`, `layer`, `line`, `minWall`, `lipDrop` (how far a lip with nothing under it goes down, mm; no starting sheet has it), `plateX`, `plateY`, `plateZ`, `cornerX`, `cornerY`.
- Material: `density`, `colour`, and the strength names of the calculation lane.

A missing value stays missing. A typed value wins over the default of the process.

**`MakingRecord`** (`registry.md` section 4): B2.1 makes it with `MaterialId`? and `Filling`?. B7.1 adds `ProcessId`? and `Down`?. It is a separate record in the Document. Its key is the origin of the body, as for `IntendedContactRecord`. Reason: a field on `BodyRecord` would be lost at each later cut, or each command would have to copy it.
- A union keeps a field only when both parts have the same value. If not, the field becomes empty and the app says it.
- An instance uses the record of its source, unless it has its own.

**Commands:** B7.1 adds one: `SetBodyProcess`. `AddDataSheet`, `SetDataValue`, `RemoveDataValue`, `RemoveDataSheet` and `SetBodyMaterial` exist since B2.1. They change no shape.
**Query:** `CheckMaking(bodyIds?, processId?)`, made at B7.2.
**Codes:** B7.1 adds `E-MAKING-DOWN-INVALID`. The codes `E-DATA-...` and `E-MAKING-BODY-NOT-FOUND` exist since B2.1. Do not use `E-SHEET`: the drawing sheets own this family.
**Decisions to write:** one ADR for the two fields, one for the calculation, one for the files. The fields are new optional data, so an agent can accept them alone (F1, answered yes).

**Starting sheets,** copied into the project when he chooses one:

| Sheet | Content |
|---|---|
| Impression de bureau, sans mesure | best IT9, worst IT14 (range of the plan), first layer 0.20, layer empty, wall 1.2 |
| Impression avec ta mesure | the four measured values |
| Usinage précis | hole IT7, outside IT6 |
| Usinage courant | best ISO 2768 fine, worst ISO 2768 medium |
| Acheté | minimum and maximum of the seller |
| Autre | empty |

**Plates:** 256 x 256 x 250 with a closed corner of 18 x 28 (P1S, 0.4 nozzle). 180 x 180 x 180 (A1 mini). 250 x 210 x 220 (MK4). Or typed. The last two have no closed corner in their profile. The facts were read in public profiles under AGPL-3.0. Type the numbers again. Copy no file.

## 7.4 The gap with the making

Each answer shows two numbers: the drawn gap, and the worst case of the making.

- g = drawn gap. e = half of the class width of a size.
- The band of both sizes is the band of the slot or hole width, as in `annex.md`, section 5.
- Interval = g - (ea + eb) to g + (ea + eb). This plain sum is the worst case.
- A bought part gives its minimum and maximum. Use them. Use no class for it.
- Two parts can have two processes.

| Answer | Rule |
|---|---|
| Bon | the interval of the worst class is in the range. The limits are included |
| Refusé | even the interval of the best class does not stay in the range |
| Ça dépend | between the two. Name the size and the tolerance that decide |
| Pas vérifié | a value is missing, no function, the function « Serrer » (below), a size above 250 mm in another class than H11/c11, a size above 500 mm, or a tilted gap (except the two slopes of a slanted lip, B8.4) |
| Pas choisie | the part has no process |

**« Serrer »** (`press`). Before milestone 11 the answer is always "pas vérifié", because the hold is not calculated yet (`objects.md` 5.2). The app writes the interval, and it does not compare it with the range. Reason: the row "Refusé" would refuse the good hinge box with no proof. Its pin has the range -0.004 to 0.012, and the interval is -0.0155 to 0.0235 with IT9 and -0.033 to 0.041 with IT11.

**The value that decides.** margin = min(g - minimum, maximum - g). Each of the two sizes must stay within margin / 2. For the sides of box 1: 0.19 / 2 = 0.095 mm. If one part is bought, all the margin is for the other part.

**With his measure.** Interval = g + insideLow - outsideHigh to g + insideHigh - outsideLow.
- "Refusé" only if the mean gap is out of the range. Else "bon" or "ça dépend".
- Permitted drawn gap = minimum - (insideLow - outsideHigh) to maximum - (insideHigh - outsideLow). If this is empty, the app asks for more measures.
- The app proposes the middle. It never changes the drawing without a yes.

**On "refusé"**, the app offers three ways: a wider function, a rework such as a drill, or another process. He can keep the part. The file then carries the warning.

## 7.5 Heights and layers

A printed height is a whole number of layers. F = first layer. h = layer. For a height z above the plate:

P(z) = F + h x floor((z - F) / h + 1/2), for z of F or more. For z < F: F if z is at least F / 2, else 0.

- At a tie (within 0.000001 mm of the layer middle), use both values. Calculate the tie with `Rational`. A binary number gives a wrong layer here: the first version of this sheet had this fault at 0.08.
- Use this rule when the gap is along the build direction.
- z starts at the lowest point of each part, on its chosen face.
- The rule is for fixed layers. The answer says "couches fixes".
- If no layer is typed: calculate 0.08, 0.12, 0.16, 0.20, 0.24 and 0.28. Name the layers that work.
- A tilted part: "pas vérifié", except the two slopes of a slanted lip (B8.4).

**The face on the plate.** If he chose no face, the app calculates a start face:
1. Candidates: the flat faces that have the whole part on one side of their plane.
2. Take the smallest area that hangs (rule of section 7.7).
3. If equal: take the largest area on the plate.
4. If equal: take the face that is down in the drawing.

Each answer names the face. One tap changes it. This serves the calculation and the STL file. The supports and the final position stay in the printing program. If no face is a candidate, the height answers are "pas vérifié".

**Box 1.** The box stands on its floor. Only the lips hang: 428.56 mm2 with the two bumps of the catch, 431.36 mm2 without them. The lid lies on its lower face. Nothing is below it, because the two bumps are in the groove of the box. Groove from 32.40 to 34.92, lid 2.40, drawn gap 0.12, range 0.06 to 0.18, first layer 0.20:

| Layer | Printed gap | With IT11 (0.06 in total) | Answer |
|---|---|---|---|
| 0.08 | 0.04, 0.12 or 0.20 | -0.02 to 0.26 | ça dépend |
| 0.12 | 0.16 | 0.10 to 0.22 | no |
| 0.16 | 0.12 | 0.06 to 0.18 | yes |
| 0.20 | 0.20 | 0.14 to 0.26 | no |
| 0.24 | 0.28 | 0.22 to 0.34 | no |
| 0.28 | 0.08 | 0.02 to 0.14 | no |

At 0.20, with a first layer of 0.20, each printed gap is 0 or 0.20. No drawn groove can work. The app says this. It proposes 0.16 or a wider range. At 0.16, each groove height from 2.44 to 2.59 gives 0.12.

Both faces of the lid give 2.44 and a gap of 0.12 at layers of 0.16. The answer still names the face.

A function such as "Precise Z height" of a printing program corrects only the last layers. Do not count on it.

**The lip of box 1: two lines.** The lip is 1.6 mm wide with nothing under it, so its first layer can go down. The app does not know by how much.
1. The line of the gap uses the widths and the layers only. It can be "bon" (the table above, at 0.16 with IT11).
2. A second line « Affaissement de la lèvre » has the word **"pas vérifié"** until the value `lipDrop` is typed or measured. It names what is permitted: at 0.16 with IT11, 0.06 mm before the lid rubs. Take the typed or measured drop off both ends of the gap. A drop of 0 gives "bon". A drop above 0 and up to 0.12 gives "ça dépend"; above 0.06 the text adds that the lid can rub. A drop above 0.12 gives "refusé": the widest gap is then below 0.06, so the best side also fails.

So the whole answer is never "bon" with a table process. This agrees with the list of the lines "pas vérifié" in `objects.md` 4.2. The second line appears when the upper face of a gap is a surface in the air (rule of section 7.7), so **B7.2 makes the test of section 7.7** and B7.10 adds the marks in the view only. Box 1 stays as it is.

**Option « lèvre en biais à 45° » (row B8.4).** For a box that must get "bon" with no measured value. The app proposes it on the line « Affaissement de la lèvre », with « Mettre la lèvre en biais ». An own program checked the numbers on the sizes of box 1.
- **What changes in the box.** The lower face of the two side lips is a slope, from (y 1.6, z 35.05) to (y 3.2, z 36.75): 1.7 up for 1.6 across. This is a little more than 45 degrees, so the rounding of a double never changes the answer of section 7.7. The top of the box goes from 37.32 to 38.15. The lip at the back disappears: a slope there would push the lid out. The bumps go up to the start of the slope.
- **What changes in the lid.** Two ribs on the top of its full front part, x 62.4 to 106.4. Section in y-z: (1.765, 34.80), (1.765, 34.895), (2.805, 36.0), (4.055, 36.0), (4.055, 34.80). Their outer face is parallel to the slope. They touch before the arms do: 0.33 for 0.425. The lid weighs 0.1859 N.
- **What does not change.** The arms, slits, hooks, bump and side play. The hook and the bump keep their full height, because the law of `objects.md` 3.3 takes the full thickness of the arm. So the slope starts above the lid, not in its thickness.
- **The gap of the slopes.** Measure the two gaps along the common normal, left and right (0.2262 each). Their sum does not change when the lid moves sideways. Gap in height = sum / (2 |n.z|), with |n.z| = 1.6 / √(1.6² + 1.7²): 0.33. The function is "Glisser large" at the width of the lid: 0.14 to 0.52.
- **With the making.** A printed slope is a stair: count half a layer for each of the two slopes, and half a layer for the floor of the groove when it is not on a layer. IT11 on both widths adds 0.101. So the option is "bon" at layers of 0.08 with the floor of the groove on a layer (first layer 0.20: 32.36 or 32.44, not 32.40): 0.149 to 0.511. The slope, the bumps and the top of the box move by the same amount, so the gap stays 0.33. At 0.16 it is "ça dépend": 0.069 to 0.591, and the lid still does not rub. The app names the layer that gives "bon", and it moves the floor of the groove only with his yes.
- **The push on the arms.** With the box upside down, the weight lies on the ribs, and a part of it on the ends of the arms. The slope then bends each arm by 0.016 mm (0.041 when the filling is not known). Take this off the low overlap. The hold is 0.482 N, 2.59 times the weight: bon when he prints full. Sure contents 14 g: all of it on the ends of the arms, with the full push and the full pull together (a load on the ends of the arms bends them more than a spread load). Filling not known: 0.173 N, 0.93 times: ça dépend, as before. Opening 12.41 N.
- **The field.** `lipRise?` of `CutForLid` and `SetLid`, a JSON number of the kind `length`, in mm: here 1.7. Absent = flat lip. It is added data: an old project does not change.
- **Then the line « Affaissement de la lèvre » is absent**, because no face of the gap is a surface in the air. With the start sheet of a desktop printer the line of the gap stays "ça dépend", as each gap of the lid.

**The catch.** The app calculates it again with the made sizes: side play, bump, arm width and lid thickness, low and high. The law and the sizes are in objects.md section 3. Low stiffness 893 MPa when the filling is not known, 2360 when he prints full. "Bon" needs a hold of at least 1.2 times the weight:

| Making | Lowest hold, filling not known, N | Lowest hold printed full, N | Opening, at most, N | Stretch, at most | Answer |
|---|---|---|---|---|---|
| drawing only | 0.188 | 0.498 | 12.41 | 0.453 % | ça dépend, the filling decides; printed full: bon |
| IT9 | 0.291 | 0.768 | 9.11 | 0.392 % | bon |
| IT11 | 0.252 | 0.666 | 10.10 | 0.402 % | bon |
| layers 0.16, IT11 (lid 2.44 thick) | 0.256 | 0.677 | 10.27 | 0.402 % | bon |
| IT14 | 0.084 | 0.221 | 13.23 | 0.453 % | ça dépend; printed full: bon for the hold, but the line is never better than its gap |

The weight of the lid is 0.1836 N. Limits: 22.2 N to open, 0.465 % of stretch. No print is necessary for this answer. With the sheet "Impression de bureau, sans mesure" the gap of the lid is also "ça dépend".

## 7.6 The plate

- Height above `plateZ`: refusé.
- Straight, in both directions, with the closed corner: bon if (p <= X - cx and q <= Y) or (p <= X and q <= Y - cy).
- Straight, but only the corner stops it: ça dépend. The answer names the corner, because a setting of the machine can free it.
- Turned (p >= q, plate a >= b, p > a, q <= b): it enters if b >= (2pqa + (p² - q²) x sqrt(p² + q² - a²)) / (p² + q²). Then "ça dépend : tourne la pièce".
- Else refusé, if the outline of the part is a rectangle.
- If the outline is not a rectangle: try 128 turns with c = (1 - t²) / (1 + t²) and s = 2t / (1 + t²). If none enters: ça dépend.

The answer says "sans bordure autour". The border is a setting of the printing program.

Correction of `annex.md`: "257 mm is refused on 256" is true only if the width is above 105.04 mm. Use 257 x 120.

## 7.7 Walls and surfaces in the air

- Walls: `CheckPrintMeasures` with `minWall`. The typed limit of a requirement wins.
- If the check is not complete: pas vérifié.
- If it finds no opposite side (thickness `null`): pas vérifié. B1.5 already gives this word in the query. `CheckMaking` repeats it.
- Surface in the air (information only): n . b < 0 and 2 x (n . b)² > n . n, and not on the plate. This is the 45 degree rule with no angle. n is the normal of the face, b is the direction away from the plate. B7.2 makes this function in `Engine.Making`, because the line of the lip needs it (7.5).

## 7.8 "Bloquer la rotation" and the bit handle

This function is for a shaft with flat sides in a pocket of the same form.
- He taps one side of the shaft and one side of the pocket. The app finds the opposite sides and the other pairs.
- Each pair of opposite sides must be in the range. One pair out of the range: refusé.
- Different number of sides, or axes not in line: pas vérifié.
- A shaft that is bought uses its minimum and maximum. The range is typed, with its source.
- Information, not a verdict: the turn that stays free on each side.

**Handle.** Pocket drawn 6.419. Bit 6.292 to 6.350. Range 0.040 to 0.156. Drawn gap 0.069 to 0.127.

| Making of the pocket | Gap | Answer |
|---|---|---|
| IT10 | 0.040 to 0.156 | bon |
| IT11 | 0.024 to 0.172 | refusé: the interval goes out of the range on both sides, and this making has one class only |
| printing IT9 to IT14 | 0.051 to 0.145, then -0.111 to 0.307 | ça dépend: the pocket needs ±0.029 |
| precise machining IT7 | 0.0615 to 0.1345 | bon |
| pocket 6.74 (fault) | 0.39 to 0.45 | refusé |

For this function, "refusé" needs the whole interval out of the range. A part of the interval in the range gives "ça dépend" (`objects.md` 10.4, `registry.md` 11.3).

Free turn in the range: 0.6 to 2.6 degrees on each side.

The other objects of this milestone: the hinge box, and the rail. The rail of 440 is refused on a plate of 256. Its halves of 220 and 230 are bon.

## 7.9 The files

**One part, one file.** Instances of one body: one file and "à faire 2 fois". A mirrored copy: its own file.

- STL: on its chosen face, lowest point at 0. Binary, millimetres.
- STEP: in its place in the drawing, so that the parts fit together in another program. Use the internal form of `StepExport` with the curves of `KernelProjection.Curves`. The public list form writes facets for a round hole. An imported STL body gives an STL file only, and the sheet says so.
- Name: `<projet>_<pièce>_v<n>.stl`. n = `Document.Version`. It never goes down, because an undo adds one (ADR-0031).
- One fixed table changes the Latin-1 letters and œ to simple letters. Each other sign becomes `-`. A reserved name of Windows gets `piece-` in front. Two equal names: the second gets `-2`. At most 100 signs.
- A refused part is exported with `_refuse` in its name.
- STL header: the present text first, then `; v57; ` and 8 signs of the fingerprint. This is 58 of 80 signs with a version of five figures. `StlExportTests.cs:58` stays green.
- An open mesh: this file is not made. The other files are made.
- `<projet>_v<n>_fiche.txt`: parts, counts, process, material, face on the plate, layer that works, each answer, what is not verified, and the sources.

**Périmé.** Keep a small list on the device, not in the project: part, geometry key, making values, and SHA-256 of the triangles. If the key and the values are equal: à jour. If not, calculate the SHA-256 in the background and compare it. A new name does not make a file périmé.

**PC.** "Tous les fichiers…" opens a folder dialog. **Phone.** One .zip file through the save dialog. The installed window library is 3.5.0, and the folder dialog of Android comes in 3.6.0. The Android program has no share code today, so sharing is a later part.

**Command line and HTTP:** `engine export make <document.3de> <folder>`, and one HTTP route with the body id, as for the present exports.

**Picture.** PNG, 1920 x 1080, from a saved view (row B7.13), with its light and its shadow, no controls. [TASTE] Move the PNG writer from `3DEngine.ImageTests/Png.cs` to `3DEngine.Core/Imaging`. Do not compare the pixels between systems.

## 7.10 The small measuring piece

It is never mandatory. No answer waits for it.
- Five tongues and five slots of 10 mm, in two directions. Up to 20 of each.
- For each group: interval = mean difference ± (k x s + c). s = standard deviation. c = 0.03, the error of a simple calliper. [A] It has no source, so he can type his own.
- k for 95 percent of the parts with 95 percent confidence: 5: 5.094. 6: 4.423. 7: 4.013. 8: 3.736. 9: 3.535. 10: 3.382. 12: 3.163. 15: 2.955. 20: 2.752.
- Five and five are often not sufficient. With s = 0.016 the interval is 0.44 wide, and box 1 permits 0.38. With ten and ten it is 0.32. The app says « Encore 5 mesures de chaque ».
- Valid for one machine, one filament, one nozzle and one layer height.
- Above 50 mm: ça dépend, until one long measure exists. [A] The shrink of a long part is not in a piece of 10 mm.

## 7.11 The screens

**PC.** The page "Fabriquer" has one line for each part: Pièce, Procédé, Matière, Plateau, Jeux, Paroi. The answer opens in the card near the part. The card can move, and dock at the right or at the bottom. Then "Récupérer les fichiers".
**Phone.** One card for each part. He swipes from one to the next.

| State | Text |
|---|---|
| No process | « Choisis comment tu fabriques cette pièce. Sans choix, l’app vérifie le dessin seul. » |
| Running | « Vérification en cours… 3 pièces sur 5 » |
| Bon | « Bon : dessiné 0,33 mm. Une fois fabriqué, entre 0,31 et 0,35. Il faut 0,14 à 0,52. » |
| Ça dépend | « Ça dépend : ton imprimante doit tenir ±0,09 mm sur chaque cote. » |
| Layer | « Refusé avec des couches fixes de 0,20 : le jeu devient 0,20 mm, il faut 0,18 au plus. Essaie 0,16. » |
| No groove works | « Avec 0,20, aucune hauteur de rainure ne convient. » |
| Face | « Calculé avec le couvercle posé sur sa face du dessus. Changer » |
| Refusé | « Refusé : même une très bonne imprimante ne tient pas ce jeu. » |
| Plate | « Refusé : 257 × 120 mm pour un plateau de 256 × 256. » |
| Turned | « Ça dépend : la pièce passe seulement de travers. Tourne-la dans ton programme d’impression. » |
| Corner | « Ça dépend : le coin réservé de la machine gêne. » |
| Missing | « Pas vérifié : il manque la matière. » |
| Wall | « Pas vérifié : pas de paroi mesurable ici. » |
| Air | « À savoir : 1,6 mm dans le vide sous cette lèvre. » |
| Lip | « Pas vérifié : l’affaissement de la lèvre. Le couvercle passe si elle descend de 0,06 mm au plus. » |
| Old file | « Périmé : la pièce a changé depuis ces fichiers. » |
| Open mesh | « Couvercle : fichier non créé, la forme n’est pas fermée ici. Les autres pièces sont prêtes. » |
| Done | « 2 pièces, version 57. Elles sont dans Boîte-Atelier. » |
| No access | « Impossible d’écrire ici. Choisis un autre dossier. » |

Round a permitted tolerance down in the text: 0.095 becomes 0,09. Each calculated number has the mark « calculé, pas mesuré ».

## 7.12 Stop rule

Two failures, then a fresh agent one time, then park. Fallback: two printing sheets, the second gap answer with the layers, the straight plate, one STL for each part, and the text sheet.

---

# 8. SMALL CHOICES FOR THE NEXT BIG STOP

Each choice has its recommended answer in the code. He changes it if he wants.
1. Look of the ribs: 1.2 wide, 0.8 high, 4.8 from one to the next, over the full height.
2. When the size changes, the number changes and the spacing stays near the wish.
3. A rib stops 1.2 mm before an opening and continues after it.
4. A refused part can be exported, with `_refuse` in its name.
5. The number in the file name is the number of steps.
6. PC: a folder. Phone: one .zip.
7. STL on the chosen face. STEP in its place in the drawing.
8. The app proposes a start face for the print.
9. Surfaces in the air are information, not a refusal.
10. The app proposes a corrected gap. It never changes the drawing without a yes.
11. Without a measure, a desktop printer is between IT9 and IT14.
12. Measuring piece: five and five.
13. Picture: 1920 x 1080, from a saved view, with its light.
14. 3MF: not now.

# 9. TEXTS OF THE REPOSITORY THAT CHANGE

The new charter is in force since v0.623 (his answer to Q72). It has no list of materials and no list of operations. The lists are in `docs/limits.md`. No row of these two milestones changes the charter.
- ADR-0213 (line 144) and ADR-0250 (lines 29 and 109): the face on the plate now serves the calculation and the file. Surfaces in the air are information. Supports and final position stay in the printing program.
- `docs/limits.md`, "The geometry", operations: a closed list of six. The ADR of B6.6 says that "transform" includes a mirror, and B6.6 adds the word "(also a mirror)" to this line. The materials for making are not in a list of limits, so nothing changes for them.
- ADR-0263 (line 58): add a link to `RepeatShape`. ADR-0262 (line 65) stays, with an addition for a mirrored copy.
- ADR-0191 item 1 and ADR-0112 (line 85) stay. The reflection is in the shape, not in the placement.
- ADR-0197 items 3, 5 and 6: face down, French letters, version in the name. 3MF stays for later.
- ADR-0048 (lines 31 and 32): the start of the header stays.
- ADR-0070 (line 69) and ADR-0268 (lines 40 and 41): the STEP of the whole project still refuses at the first bad body. The export of each part is an addition.
- `CLAUDE.md`, section "Stop and ask", "You must change the public shape of `Engine.Contracts/**`": an ADR goes in the same commit. Section "Method", "A new command changes no host": the ADR names each file outside `Commands` that the command changes.
- `docs/roadmap.md`, "Waiting for the owner", "The mirrored STL files": `MirrorBody` can later close this row.
- `docs/diagnostics.md`: the codes of sections 6.4 and 7.3.
- Annex 2, section 10: "257 mm" becomes "257 x 120 mm".

# 10. WEAK POINTS

- Nothing is built. The speed is unknown, first on the phone.
- The range IT9 to IT14 comes from the plan. The study of 2026 was read by its summary only. If IT9 is too strict as the best class, the app can refuse too much. It cannot give a false "bon" from this value. If a printer is worse than IT14, a "bon" could be false, so the sheet names the class.
- The layer rule was read in one program, for fixed layers. The first layer of 0.20 comes from a profile. The app shows it and he can type his own.
- How much the lip goes down is not known.
- The calliper value of 0.03 and the limit of 50 mm have no source.
- The ISO tables come from secondary pages. Package M7-0 confirms the 117 values in two public tables that do not copy each other.
- The number in the file name grows fast.
- The query of milestone 1 and the common card do not exist in the code yet. Rows B1.x and B2.3 build them.
- The sizes for the finger are decided: 48 on the phone (`screens.md` 4.5). He accepted the mock-up on 2026-12-24 (Q80).

# 11. SOURCES

- Layer rule and machine facts: source and profiles of BambuStudio, AGPL-3.0. Rule and facts only, no code and no file copied.
- Class widths IT6 to IT14: Wikipedia, "IT Grade", CC BY-SA. 117 values up to 500 mm.
- ISO 2768: amesweb page. 30 to 120 mm: fine ±0.15, medium ±0.3. No licence stated. Values typed again.
- Factor k: NIST engineering statistics handbook, page prc263. US public domain. Its example 2.217 is found again.
- Folder dialog of Android: public SDL forum page of May 2026.
- Study on printed classes: DOI 10.1155/mdp2/7177386, CC BY 4.0, summary only.
- Names of the functions: help pages of Fusion, Onshape and FreeCAD. Ideas only.

# CASES
- Rule for all: write these cases before the code, by another agent. Tolerance is 0.000001 mm if no other value is given. Each planted error must make its case fail.
- The answers of milestone 6 are in `Engine.Tests/Repeat/Cases/repeat.json` (row B6.0). M6-1 to M6-21 are REP-1 to REP-21. REP-22 to REP-31 are new cases for the rules that had none. The field "row" of a case names the row that proves it. If a number below disagrees with the file, the file wins.
- M6-1. Face 106.4 x 37.32, margin 3.2, width 1.2, height 0.8, wish 4.8: 22 ribs, pitch 4.704762, space 3.504762, first at 3.2, last end at 103.2.
- M6-2. Face 146.4: 30 ribs, pitch 4.786207, space 3.586207, both ends 3.2. Planted error: old places kept, right end 43.2.
- M6-3. Added volume 788.1984 mm3 (22 ribs) and 1074.816 mm3 (30 ribs), exact. Tool 886.7232, hidden part 98.5248. Planted error: tool volume counted in full.
- M6-4. Face 66.4: 13 ribs, pitch 4.9. Face 96.4: 20 ribs, pitch 4.673684. Face 86.4: 17 ribs, pitch 4.925.
- M6-5. Count mode, 22 ribs on 146.4: pitch 6.609524, space 5.409524. Fixed mode, 22 x 4.8 on 106.4: needs 102, has 100, refused. Fixed mode, 20 x 4.8: row 92.4, from 7.0 to 99.4.
- M6-6. Opening 10 x 10 in the centre of the face of M6-1, clearance 1.2: ribs 10 and 11 cut in two pieces of 12.46. Total length 796.24. Volume 764.3904. Message: 2 ribs cut. Planted error: clearance forgotten.
- M6-7. Small faces: 7.0 refused (0.6 for 1.2). 7.6 gives one rib at 3.2. 9.9 gives one rib at 4.35. 10.0 gives two ribs, pitch 2.4. 12.4 gives two ribs, pitch 4.8. 14.8 is a tie and gives three ribs, pitch 3.6. 14.799 gives two ribs, pitch 7.199. Planted errors: plain binary comparison refuses 7.6; the old rule gives two ribs that touch at 8.8.
- M6-8. Largest difference between real and wished pitch, when step 5 of the row does not act: 50 percent with 1 interval, 10 percent with 5, 5 percent with 10. The screen shows the real space.
- M6-9. Groove 0.8 deep in a wall of 1.6, limit 1.2: 0.8 stays, refused. Groove 0.4 deep: 1.2 stays, accepted. Planted error: thickness measured beside the groove, 2.4.
- M6-10. Point (5, 1, 3) in the plane x + 2y + 2z = 9: (37/9, -7/9, 11/9), exact. Two times: (5, 1, 3).
- M6-11. Tetrahedron 4, 5, 6: volume 20. Mirrored with no change of the order: -20. This is the planted error.
- M6-12. Half 50 x 40 x 10, joined: 100 x 40 x 10, volume 40000, one shell. The same half at 1 mm from the plane: E-MIRROR-APART.
- M6-13. Outline 106.4 x 66.4 with corners of 4: 338.7327 for the true curve, 338.7226 with 64 facets, 71 copies at 4.7707.
- M6-14. Seven steps of 1/7 turn come back to the start. Tolerance 1e-12 on each part of the quaternion.
- M6-15. Old projects: same bodies and same hash. The new steps: same result on Windows, Linux, macOS and the phone, after save, open, undo and redo.
- M6-16. Front of box 1, 66.4 wide, groove from 32.40: 13 ribs, each 31.2 high, volume 389.376. Four sides of box 1: 70 ribs, volume 2431.5264. No rib enters the slot of the lid.
- M6-17. Groove 1.6 deep in a wall of 1.6: the volume check passes (71.6544 mm3 for one groove of 37.32), the floor check fails. Must be E-REPEAT-NOT-WHOLE. Planted error: volume check alone.
- M6-18. Rib 1.0 wide with a wall limit of 1.2: refused by the wall check. Rib 1.2 wide: accepted, also when its calculated width is 1.1999999999.
- M6-19. Body turned by the quaternion (1, 2, 3, 4), not normalised: the ribs of M6-1 pass the volume check of section 6.5, with no tolerance between its two sides. The added volume is 788.1984 within 0.000001 mm3.
- M6-20. Mirrored copy as a new part: the source changes from 50 to 70, the copy changes to 70. Its key is not the key of the source. A cut on the copy is refused. Planted error: copy keeps the key of the source, so it is not mirrored.
- M6-21. Second row of ribs on the same face: it stops at the first ribs. RemoveFeature gives back the volume of the box exactly.
- M7-1. Sides of box 1, 63.20 and 62.87, IT11: 0.140 to 0.520. Bon, limits included.
- M7-2. Same sides, printing sheet: best 0.256 to 0.404, worst -0.410 to 1.070. Ça dépend, ±0.095 for each size. With IT12 for best and worst: 0.030 to 0.630, refused.
- M7-3. Same sides, precise machining: 0.3055 to 0.3545. Bon.
- M7-4. Drawn gap 0.05: best -0.024 to 0.124. Refused.
- M7-5. Hole 10, shaft 9.983, H7/g6: machining 0.005 to 0.029, bon. Printing best -0.019 to 0.053, refused. Hole 10, shaft 9.83, H11/c11: machining 0.158 to 0.182, bon. Printing best 0.134 to 0.206, worst -0.190 to 0.530, ça dépend. Planted error: the two sizes use two different bands.
- M7-6. Sides with ISO 2768: medium -0.27 to 0.93, fine 0.03 to 0.63. Refused.
- M7-7. Hole by machining IT7, lid by printing IT9 to IT14: 0.278 to 0.382, then -0.055 to 0.715. Ça dépend, and the lid decides.
- M7-8. Layers, box 1, lid on its lower face, first layer 0.20: 0.08 gives 0.04, 0.12 or 0.20; 0.12 gives 0.16; 0.16 gives 0.12; 0.20 gives 0.20; 0.24 gives 0.28; 0.28 gives 0.08. Only 0.16 is in the range with IT11. Planted error: tie calculated with binary numbers, 0.20 to 0.36 at 0.08.
- M7-9. Ties: height 20.1 with layers of 0.20 gives 20.0 or 20.2. Height 2.1 gives 2.0 or 2.2.
- M7-10. Plate 256 x 256 with corner 18 x 28. Bon: 106.4 x 66.4, 146.4 x 66.4, 256 x 238, 220 x 40, 230 x 40. Ça dépend with the corner named: 256 x 239 and 256 x 256.
- M7-11. Turned on 256 x 256: 257 x 100 needs 248.593, enters. 257 x 107 needs 258.731, refused. 257 x 120 needs 274.676, refused. Width limit at 257: 105.039. 300 x 20 needs 190.270 and 342 x 20 needs 255.945, enter. 345 x 20 needs 260.167, refused. 440 x 40 needs 400.35, refused. 20000 random rectangles agree with a search by small turns.
- M7-12. Height 250 on a limit of 250: bon. 250.001: refused.
- M7-13. Tongues 10.04, 10.06, 10.05, 10.07, 10.03. Slots 9.94, 9.96, 9.95, 9.93, 9.97. c = 0.03: s 0.01581, outside -0.0605 to 0.1605, inside -0.1605 to 0.0605. Drawn 0.33 becomes 0.0089 to 0.4511. No drawn gap works (0.4611 to 0.3989 is empty): the app asks for more measures.
- M7-14. The same values two times (ten and ten): s 0.01491, outside -0.0304 to 0.1304. Drawn 0.33 becomes 0.0692 to 0.3908. Drawn gaps from 0.4008 to 0.4592 work. Drawn 0.43 becomes 0.1692 to 0.4908, bon.
- M7-15. Factor k: 43 values, 90 percent of the parts, 99 percent confidence: 2.217, as in the NIST example.
- M7-16. Hanging surface, plate direction down: (0,0,-1) yes, (1,0,-1) no, (1,0,-1.01) yes, (3,0,-4) yes, (1,0,0) no. Block 20 x 20 with a ledge of 5 on two opposite sides: 200 mm2. Box 1 on its floor: 428.56 mm2 with the two bumps of the catch, 431.36 mm2 without them.
- M7-17. Names: Boîte gives Boite. Œuf à coque gives Oeuf a coque. Couvercle n°2 gives a name with simple letters only. con gives piece-con. ../x cannot leave the folder. Two parts named Pied give Pied and Pied-2.
- M7-18. A new name for the part: files stay à jour. A new size: périmé. Undo: à jour again.
- M7-19. A refused part is exported with _refuse. One open mesh and four good parts: four files and one reason.
- M7-20. No process: pas choisie. No material: pas vérifié with its name. Box 1 on its floor, IT11, layers 0.16, first layer 0.20, no typed value for the lip: the line of the gap in height is bon (0.06 to 0.18), the line « Affaissement de la lèvre » is pas vérifié and names 0.06, the whole is pas vérifié. Typed 0: bon. Typed 0.05: ça dépend. Typed 0.07: ça dépend. Typed 0.13: refusé. Planted error: the second line is left out, and the whole becomes bon.
- M7-21. Box 10 x 20 x 30 on its face of 10 x 30: height 20, lowest point 0, volume 6000.
- M7-22. Handle pocket 6.419, bit 6.292 to 6.350, range 0.040 to 0.156: drawn 0.069 to 0.127. IT10 bon (0.040 to 0.156). IT11 refused (0.024 to 0.172). Printing sheet ça dépend, ±0.029 on the pocket. Pocket 6.74 refused, 0.39 to 0.45. Planted error: a class used for the bought bit.
- M7-23. Catch of objects.md section 3, made sizes, filling not known: IT9 0.291 N, IT11 0.252 N, IT11 with layers 0.16 0.256 N: bon, at least 1.37 times the weight. IT14 0.084 N for a lid of 0.1836 N: ça dépend. Printed full: 0.768, 0.666, 0.677 and 0.221 N. Tolerance 1 percent. Planted error: E 1245 gives 0.405, 0.351, 0.357 and 0.117 N.
- M7-24. A body with no opposite sides (tetrahedron): wall answer pas vérifié. Planted error: the 'pass' of v0.624.
- M7-25. Lid on its lower face and lid on its top face, layers 0.16: 2.44 thick and gap 0.12 in both. The answer names the face. Planted error: a lid of 2.40 with a gap of 0.16.
- M7-26. STEP file of one part with a round hole: it holds a true cylinder. Planted error: the list form with empty curves.
- M7-27. First part, at B7.1: a part has a process. Then a hole, a union and a size change: the process is still there. Second part, at B7.6 and only if B6.6 is Done: its mirrored copy has its own STL file and no 'à faire 2 fois'.
- M7-28. Layers of 0.20 with a first layer of 0.20, lid 2.40: each groove height from 2.40 to 2.80 gives a gap of 0 or a multiple of 0.20. The app says that no height works. At 0.16, each height from 2.44 to 2.59 gives 0.12.
- M7-29. Option « lèvre en biais à 45° » (row B8.4) on the sizes of box 1: surface in the air 0 mm2, gap along the normal 0.2262 on each side, 0.33 in height. Lid moved 0.10 to one side: 0.1534 and 0.2990, still 0.33 in height. IT11, first layer 0.20, floor of the groove on a layer: layers of 0.08 give 0.149 to 0.511, bon; layers of 0.16 give 0.069 to 0.591, ça dépend. Hold 0.482 N printed full, 0.173 N filling not known. The line of the lip is absent. Planted errors: a rise of 1.5 for 1.6 (hangs: 335.36 mm2 seen from above); the gap of one side only; the push on the arms forgotten (0.498 N); the stair of the layers forgotten (0.229 to 0.431, a false "bon" at 0.16).
- M7-30. Pin of the hinge box, function `press`: bought pin 2.986 to 3.000, printed hole 2.989, range -0.004 to 0.012. Drawn tightening -0.003 to 0.011. The answer is pas vérifié, and the app writes -0.0155 to 0.0235 with IT9 and -0.033 to 0.041 with IT11. Planted error: the row "Refusé" of 7.4 is used for this function, and the good hinge box is refused.

# PACKAGES
1. Rule: the answers task goes first and another agent writes it. The programmer's task has the case files in `forbid`. Each package ends with the build, all the tests, the two gate programs, the ledger and the page 'où on en est'.
2. M6-0 Answers for milestone 6. Files: Engine.Tests/Repeat/Cases/ (new). Needs: nothing. Proof: a second agent calculates each number again; each planted error is listed.
3. M6-1 Row function. Files: Engine.Kernel/RepeatLayout.cs (new) and its tests. Needs: M6-0. Proof: M6-1, 2, 4, 5, 7, 8 and the outline part of M6-6.
4. M6-2 RepeatShape for a raised rib, and the speed. Files: Engine.Core/Commands/RepeatShapeCommand.cs and its handler (new), HandlerCatalog.cs, Features/FeatureList.cs, Features/FeatureGraph, Features/KernelProjection.cs, Features/Regeneration.cs, Queries/CutMass.cs, Sketch/DatumResolver.cs, DiagnosticCodes.cs, docs/diagnostics.md, ADR, Engine.Tests/Persistence/DocumentFileTests.cs, Engine.Tests/Hosting/DocumentWriteGateTests.cs. In KernelProjection, put the new case in a method of its own, because the recursive walk is near the limit of the stack. Needs: M6-1. Proof: M6-3, 6, 16, 17, 18, 19, and the time for 22 and 60 ribs on PC and phone, median of five.
5. M6-3 SetRepeat, rebuild, faults, undo, and RemoveFeature for a repeat. The command RemoveFeature exists since B3.4. Files: the same feature files, the GetFeatures query, ADR. Needs: M6-2 and row B3.4. Proof: M6-2 after a size change, M6-21, a lost face, no room after a size change, save and open.
6. M6-4 Card in the window. Files: 3DEngine.App/Ui/DesktopUi.Repeat.cs (new), the ring, the number pad, the history, the language file, 3DEngine.ImageTests. Needs: M6-3 and the common card (row B2.3). Proof: pictures of each state of section 6.7 on PC and phone size; the same command list by touch, mouse and agent.
7. M6-5 Groove, hole, grid, left-out copies. Files: as M6-2 and M6-4. Needs: M6-4. Proof: M6-9, M6-17; grid of 13 x 4 on 106.4 x 37.32 with a shape of 3 x 3 and a wish of 8, real pitch 8.0833 and 9.3067; `skip` = `0:0,12:3` leaves out two opposite corners, 50 shapes stay. Planted error: the count starts at 1, and `12:3` is another place.
8. M6-6 Mirror. Files: Engine.Kernel (function Mirror), Engine.Core/Commands/MirrorBodyCommand.cs and SetMirror (new), Commands/InstanceFollow.cs, CommandBus.cs, the feature files, the readers of an instance in KernelProjection, docs/limits.md (one word), ADR. Needs: M6-3. Proof: M6-10, 11, 12, 20.
9. M6-7 Outline and axis. It can wait. Files: RepeatLayout.cs, RepeatShape, card. Needs: M6-6 green. Proof: M6-13, 14.
10. M6-8 End of milestone 6. Files: Engine.Tests/Scenarios, eng/scenario-run. Needs: M6-4 and M6-6. Proof: a fresh agent plants ten faults and finds zero false bon; the five tasks of the mock-up run on PC and phone size; box 1 with 70 ribs; M6-15. The determinism probe changes only at the big stop.
11. M7-0 Answers for milestone 7. Files: Engine.Tests/Making/Cases/ (new). Needs: nothing. Proof: the 117 class widths agree in two public tables that do not copy each other; a cell that does not agree answers pas vérifié.
12. M7-1 SetBodyProcess, two fields, starting sheets. Files: the MakingRecord of B2.1 (fields ProcessId and Down), Engine.Core/Commands/SetBodyProcess (new, the only new command), HandlerCatalog.cs, Engine.Values/Library/process/, diagnostics, ADR. Needs: M7-0. Proof: M7-27, first part; an old file opens with no change; a missing value stays missing.
13. M7-2 Gap with the making, CheckMaking, and the test of a surface in the air (section 7.7). Files: Engine.Making (new project), Engine.Core/Queries/CheckMakingQuery (new), ADR. Needs: M7-1 and the functions of milestone 1. Proof: M7-1 to M7-7; the directions of M7-16; M7-20 with no process and no material; M7-30.
14. M7-3 Layers, start face, catch, line of the lip. Files: Engine.Making. Needs: M7-2 and the catch of milestone 5. Proof: M7-8, 9, 23, 25, 28, and the box of M7-20 (its gap needs the layers).
15. M7-4 Plate, position, walls. Files: Engine.Making, one ADR (amends ADR-0213 and ADR-0250: the face on the plate, and the overhang as information). Needs: M7-2. Proof: M7-10, 11, 12, 21, 24; the rail of 440 refused and its halves accepted.
16. M7-5 'Bloquer la rotation' and the bit handle. Files: Engine.Making, the query of row B1.2, the card. No new field: the record of row B1.1 already has the function `lock-turn` (`registry.md` 11.6). If a field of `FitRecord` must change, stop: the row then needs the lock D and one ADR. Needs: M7-2. Proof: M7-22; a pocket with a different number of sides gives pas vérifié.
17. M7-6 Files. Files: Engine.Core/Export/StlExport.cs, StepExport.cs, MakingSheetExport.cs (new), Engine.Cli/Cli.cs, Engine.Api.Http/Endpoints/ExportEndpoint.cs, 3DEngine.App/ProjectFiles.cs, PhoneFiles.cs, 3DEngine.Vulkan/Window.FileDialog.cs, ADR. Needs: M7-2 (a refused part), M7-3 (the face on the plate), row B2.6. A line of M7-4 or M7-5 that does not exist yet is "pas vérifié" in the sheet. Proof: M7-17, 18, 19, 21, 26, and the second part of M7-27; the header test stays green.
18. M7-7 Page 'Fabriquer'. Files: 3DEngine.App/Ui/DesktopUi.Making.cs (new), the language file, 3DEngine.ImageTests. Needs: M7-3, 4, 5, 6. Proof: pictures of each state of section 7.11 on PC and phone size; the file output task of the mock-up.
19. M7-8 Picture. Files: 3DEngine.ImageTests/Png.cs moves to 3DEngine.Core/Imaging, OffscreenTarget.cs is used, the page. Needs: M7-7 and row B7.13 (saved views with their light). Proof: one PNG of 1920 x 1080 opens in another program, with no controls on it. It equals the saved view, with its light and its shadow, within the limit of the picture tests.
20. M7-9 Measuring piece. Files: Engine.Making, the page. Needs: M7-6. Proof: M7-13, 14, 15; each answer works with no measure.
21. M7-10 Surfaces in the air: areas and marks. M7-2 already has the test of one face. Files: Engine.Making, marks in the view. Needs: M7-4. Proof: the areas of M7-16.
22. M7-11 End of milestone 7. Files: Engine.Tests/Scenarios. Needs: all of the above, except M7-9 and M7-10. Proof: a fresh agent plants ten faults (layer 0.20 on box 1, no process, closed corner, new name, old file, groove through a wall, lid gap at layers of 0.20, pocket 6.74, mirrored part counted two times, wall with no opposite side). Zero false bon. It gives milestone 8 the three smallest margins of box 1.
23. Option « lèvre en biais à 45° » (row B8.4, milestone 8). Files: the family step of B5.2 (field lipRise of CutForLid and SetLid), Engine.Making, the page, the language file, ADR. Needs: M7-3, M7-7, the catch of milestone 5. Proof: M7-29. If it fails, the lip stays flat. No other package needs it.

# RULES TO CHANGE
- docs/adr/0213-the-constraints-of-an-assembly-and-the-context-of-the-person.md:144: print orientation and supports stay outside the roadmap. New text: the face on the plate serves the calculation and the file; supports and the final position stay in the printing program.
- docs/adr/0250-the-print-measures-of-the-geometry.md:29 and :109: same sentence, plus the overhang. New text: the overhang is information, never a refusal.
- docs/limits.md, "The geometry", line "Operations, a closed list of six": a repeat is extrude and boolean, so it adds no operation. B6.6 writes that transform covers a mirror. The old lines 174 and 196 of the charter do not exist any more (v0.623).
- docs/adr/0263-a-pattern-of-a-body.md:58: a later edit of the count waits for a row. Add a link: RepeatShape and SetRepeat do it for a shape on a face; AddPattern stays as it is.
- docs/adr/0262-an-instance-of-a-body.md:65: a boolean of an instance is refused. It stays true. Add that a repeat on a face makes no instance.
- docs/adr/0191-the-placement-of-a-body.md, item 1 (line 68): a placement is a turn and an offset. It stays true. The ADR of MirrorBody must say that the reflection is in the shape.
- docs/adr/0112-a-command-turns-a-body.md:85 and Engine.Kernel/KernelSolid.cs:331-335: a map with a determinant of zero or less is refused. Keep it for Rotate; the mirror gets its own function.
- docs/adr/0197-the-role-of-a-body-and-the-print-export.md:58 (item 3), :68 (item 5) and :71 (item 6): placement of the drawing, names in ASCII only or the identifier, 3MF later. New: chosen face down, French letters changed to plain letters, version in the name. 3MF stays later.
- docs/adr/0048-stl-export.md:31-32 and Engine.Core/Export/StlExport.cs (constant Header): the header is one fixed text. New: the same start, then version and fingerprint. Engine.Tests/Export/StlExportTests.cs:58 compares the start and must stay green.
- docs/adr/0070-step-export-of-the-owned-kernel.md:69 (item 3) and docs/adr/0268-export-step-from-the-window.md:40-41: one bad body stops the whole STEP file. Keep it for the file of the whole project. Add the export for each part, where one bad part does not stop the others.
- CLAUDE.md, section "Stop and ask", "You must change the public shape of `Engine.Contracts/**`" (an ADR in the same commit): applies to the two new fields of MakingRecord. F1 (Q71 A) permits this added data.
- CLAUDE.md, section "Method", "A new command changes no host" (corrected by row P0.271): it permits the handler, the catalogue, the contract, the records, the tests and the documents. The ADR names each other file, as docs/adr/0076-the-cylinder.md:117 and docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md:95.
- docs/roadmap.md, "Waiting for the owner": the row of the mirrored STL files waits. MirrorBody on an imported STL can close this line later; it is not in these packages.
- docs/diagnostics.md: add each new code of the two milestones in the same change.
- Plan, annex 1, section 9 (an older planning file): "A part of 257 mm is refused on a plate of 256 mm" is true for a wide part only. Write 257 x 120 mm. A part of 257 x 100 mm fits when it is turned.

# CHOICES
- Look of the ribs by default: 1.2 mm wide, 0.8 mm high, 4.8 mm from one to the next, full height. Recommended because 1.2 and 0.8 are three and two lines of a 0.4 nozzle. To show at the next big stop.
- When the box grows, the count changes and the space stays near the wish. The other two modes are behind "Plus".
- A rib stops before an opening and continues after it. The other way is to leave out the whole rib.
- A refused part can still be exported. Its file name ends with _refuse, because the name is the only thing that the printing program shows.
- The number in the file name is the count of steps of the project (v57). It never goes back. It is not a version that the person chooses.
- On the phone, all files come in one .zip. On the PC, they go in a folder.
- The STL lies on the face that the person chose. The STEP keeps the place of the drawing.
- The app shows areas with nothing under them as information only. Supports stay in the printing program, as he decided on 5 December.
- The app proposes a corrected drawn gap after a measure. It never corrects the file silently, so the printing program does not correct a second time.
- Desktop printing with no measure uses the classes IT9 (best) and IT14 (worst). The answer is then often "ça dépend", with the needed accuracy written.
- The measuring piece has 5 tongues and 5 slots. 10 values give a first answer, and the app says when more values help.
- Picture: 1920 x 1080, from a saved view, with its light, no controls.
- 3MF is not built now, because he said that STL or STEP is enough.

# SOURCES
- A pattern copies a whole body as instances with a fixed count; a later edit of the count has no row. docs/adr/0263-a-pattern-of-a-body.md:37-62. Read.
- Limit of 1000 copies. Engine.Core/Commands/PatternSteps.cs:11. Read (search of the line).
- A boolean of an instance is refused. docs/adr/0262-an-instance-of-a-body.md:65. Read.
- Hole is the model of a step on a face, and the places that a new step touches. Engine.Core/Commands/HoleCommand.cs, HoleCommandHandler.cs, Features/FeatureList.cs:84-183, KernelProjection.cs:211-773, Regeneration.cs:316-380. Read in parts.
- The change of a size of a step and the rebuild. docs/adr/0245, items 3 and 4 (lines 86 and 95). Read.
- The kernel refuses a map with a determinant of zero or less, so no mirror exists. Engine.Kernel/KernelSolid.cs:331-335. Read.
- Print export for each body, names in ASCII or the identifier, no version, placement of the drawing. Engine.Core/Export/StlExport.cs and docs/adr/0197, lines 58-72. Read.
- STEP can take a list of solids, so one part alone is possible. Engine.Core/Export/StepExport.cs:65-73. Read (signatures).
- An undo adds a step, so the count of steps never goes back. docs/adr/0031, lines 26-52, and Engine.Contracts/Document.cs:39. Read.
- Orientation and supports outside the roadmap. docs/adr/0213:144, docs/adr/0250:29 and :109. Read.
- A writer of PNG exists in the image tests only. 3DEngine.ImageTests/Png.cs:11-41. An off-screen target exists: 3DEngine.Vulkan/OffscreenTarget.cs. Read.
- Sizes of box 1, IT11 test process, plate, wall limit 1.2. `five/objets.txt`. Read.
- Plate 256 x 256, height 250 for the P1S with a 0.4 nozzle, closed corner 18 x 28; A1 mini 180 x 180 x 180; MK4 250 x 210 x 220. https://github.com/bambulab/BambuStudio (resources/profiles/BBL/machine) and https://github.com/SoftFever/OrcaSlicer (resources/profiles/Prusa/machine). Read in the files. BambuStudio is AGPL-3.0 (read from the site). Facts only, no file copied.
- Usual layers 0.08 to 0.28 and first layer 0.2. https://github.com/bambulab/BambuStudio, resources/profiles/BBL/process. Read in the files.
- A layer is cut at its middle, and layers stop when the middle passes the height. https://github.com/bambulab/BambuStudio, src/libslic3r/PrintObjectSlice.cpp:50 and Slicing.cpp:847-876. Read, for the rule only.
- Precise Z height corrects the last five layers; 20.1 mm gives 20.2 without it. https://www.orcaslicer.com/wiki/print_settings/quality/quality_settings_precision. Extract.
- 2.1 mm at 0.2 gives 2.2 mm. https://wiki.qidi3d.com/en/software/qidi-studio/print-settings/layer-height. Read since then: the page gives 0.4 for 0.5 and 2.2 for 2.1 at 0.2 (`faits-a-confirmer` 3.1, row 20).
- Desktop printing reaches IT9 to IT14; the deviation in mm stays about the same for different sizes; round shapes print too small. https://doi.org/10.1155/mdp2/7177386, CC BY 4.0. Summary only, read through the Crossref service; the full text was refused (403).
- Table IT5 to IT14 up to 500 mm. https://en.wikipedia.org/wiki/IT_Grade. Extract. The values of IT9, IT11 and IT14 agree with the test sheets.
- ISO 2768-1 fine and medium. https://amesweb.info/fits-tolerances/iso-2768-linear-dimensions-tolerances.aspx. Extract of a secondary page. A new edition ISO 2768:2026 exists: search result only.
- Tolerance factor and its example 2.217. https://itl.nist.gov/div898/handbook/prc/section2/prc263.htm. Extract; the table k(5) to k(20) is calculated, and the example gives the same 2.217.
- Other programs offer total length or spacing for a repeat. https://help.autodesk.com/cloudhelp/ENU/Fusion-Model/files/GUID-9622573F-06FA-462F-AFA7-97CD0C7AA0C9.htm and https://wiki.freecad.org/PartDesign_LinearPattern. Search result only.
- A motif on a face with an option that removes incomplete shapes at the edge and a distance to the edge. https://help.autodesk.com/cloudhelp/ENU/Fusion-Model/files/SLD-GEOMETRIC-PATTERN.htm. Extract.
- Other programs let the person leave out single copies. https://cad.onshape.com/help/Content/PartStudio/linear_pattern.htm. Search result only.
- The folder dialog on Android came to the window library with a change of 14 May 2026, marked for SDL 3.6.0. https://discourse.libsdl.org/t/sdl-android-add-support-for-folder-dialogs/67861. Extract.
- Usual gaps for PLA and PETG, given as starting points with no test data. https://www.sovol3d.com/blogs/news/fdm-3d-printing-tolerances-clearances-how-to-design-parts-that-fit. Extract. Not used for an answer of the app.
- Layouts, volumes, gaps, layers, plate, measuring piece, mirror. Scripts calc.js, make.js, more.js, last.js in the planning folder work/m67, not part of the repository. Calculated. The plate formula agreed with a scan of angles on 20000 random rectangles.

# VERIFIED BY THE CHECKER
- Calculated again with my own Node.js scripts (whole micrometres for the layers): rib rows, volumes, openings, printed heights, class intervals, plate, measuring piece, catch, mirror, hanging surfaces, header length. Scripts: planning folder work/m67/check (a.js, layers.js, b.js, c.js).
- The layer formula agrees with a loop that adds one layer at a time, 200000 random heights, zero difference.
- The turned plate formula agrees with a search by small turns, 20000 random rectangles, zero difference.
- The factor k: nine values and the NIST example 2.217 found again.
- The class widths IT6 to IT14 up to 500 mm (117 values): the draft table is equal to the Wikipedia table. Since then the 117 values were read in the standard (`faits-a-confirmer` 2.1).
- The catch: the first form (one tongue) was calculated here, then replaced. The numbers of the two side arms were calculated again on 2026-12-24 by another program, with the low stiffness 893 MPa.
- Repository read only, main at v0.622, nothing changed: Hole and its places, SetBoxSize, InstanceFollow, CommandBus (follow step), RecordingBackend, GeometryKeys, ISolidMeshOps, Tessellate, StlExport, StepExport, CheckPrintMeasures line 176, BodyRecord, IntendedContactRecord, the diagnostic codes, the PNG writer, the file dialogs, the phone files.
- The new code families E-REPEAT, E-MIRROR, E-DATA and E-MAKING are free in docs/diagnostics.md. E-SHEET is taken by the drawing sheets.
- The installed window library gives its version as 3.5.0 in the Windows and Android files. The source found gives 3.6.0 for the folder dialog of Android.
- Machine profiles read: P1S plate corner 18 x 28, A1 mini 180 x 180 x 180, MK4 250 x 210 with no closed corner.
- His answers to questions 64 to 74 were used. F1 to F4 have the answer yes (Q71 to Q74).
- Not verified: any speed, any real print, the full text of the printing study, how far a hanging lip goes down, the names that the calculation lane will give to its material record, and the licence of OrcaSlicer (not used).