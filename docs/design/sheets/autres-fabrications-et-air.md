# SHEET: MILESTONE 15 (OTHER WAYS TO MAKE) AND THE PLACE FOR AIR

State: repository the repository, main d617d28f, v0.622, read only. Nothing was built. Each technical choice is by the agent, has a reason, and is reversible, unless marked [HIS].

## 0. How to use this sheet

- Milestone 15 starts after milestone 7 (records of material and process) and big stop 3. Wood also uses the material sheets of milestone 7, and milestone 11 for screws. Air is in the calculation lane (`Engine.Mechanics`, C0 to C9).
- Milestones 7 and 11 create records first. Use THEIR names. The names below serve only if they have none. Read the last entry of `docs/CURRENT-STATE.md` first.
- [HIS] Words: bon, refusé, ça dépend, pas vérifié, périmé. "Refusé" needs a proof. The worst fault is a false "bon". The gap comes from the function (ISO 286); the process gives only the error. Calculate with a low and a high value before "pas vérifié".
- [HIS] New optional data in saved files: the agent adds it alone (Q71). The new charter is in force (Q72). Air: no calculation now, a place now, its own step at the start of the drones (Q67).

# PART 1. OTHER WAYS TO MAKE

## 1. What the person gets

For each part he chooses a process and a material. He gets two answers: "Faisable ?" and "Le jeu tient ?". The app shows the place, the measured value, the limit, the source and one or more corrections. It gives the files for the workshop. The drawing never changes with the process. Each part has its own process: a printed lid on a wooden box works. Strength is not here (milestone 12), but the grain and the process are inputs of that check.

## 2. The whole tool, then the order

| Family | Whole role | First part | Later |
|---|---|---|---|
| Flat cut (laser, water jet, router) | recognise a plate; holes, bridges, corners, sheet size; clean DXF | all of it | nesting of many shapes, tabs drawn by the app, engraving |
| Wood | boards, grain, humidity, saw and drill list, screws, dowels, cut plan | boards, grain, cut list, cut plan, drill list, screws near an edge | mortise, dovetail, router joints, plywood layers |
| Milling, 3 axes | inside corners, reach, narrow places, thin walls, holes, set-ups, holding | these rules with straight tools | threads, 5 axes, surface finish, tool holder |
| Bent sheet | same thickness, radius, flange, hole near a bend, flat length, flat DXF | bends with parallel axes | tray with 4 sides, corner relief, bend order |
| Moulding | draft, wall, ribs, undercut | place only: "pas vérifié" | after a real need |
| Many parts | equal parts as one line, checks that stay fast | group, count, measure | very large scenes |

Order: 15a block and flat cut (smallest rules, one clear file), 15b wood (the plan asks for the test PLA to wood), 15c milling, 15d bent sheet, 15f many parts, 15e proof. 15c, 15d and 15f do not depend on each other.

**No machine control now.** No G-code, no tool path. Reasons: the app knows no machine, tool, clamp or cutting speed; a wrong path can break a tool or hurt a person; shops ask for DXF, STEP and a drawing, and make the path. Open it again only when he owns a machine and names it. Its place exists: one more output file of a process.

## 3. The block

Project `Engine.Making` (made in row B7.2): one project reference, Engine.Values, no package, plain records in and out. Reason: his charter names "fabrication" as a block that another program can use alone. If milestone 7 already made such a block for printing, put the new families there; printing is then the family "print". `Engine.Core` references it and holds the reader of the shape (`Engine.Core/Queries/`). In the same decision text and the same commit, change `Engine.Tests/Governance/DependencyDirectionGateTests.cs:1219`, its class list (near :1259), its list of projects with no package, `DeterminismCallGateTests.cs:41`, and `3DEngine.sln`.

```csharp
public interface IMakingRules {
  string Family { get; }                       // "print", "flat", "wood", "milling", "bend"
  IReadOnlyList<MakingNeed> Needs { get; }     // each value key that the rules read, with its unit
  IReadOnlyList<MakingFinding> Check(MakingShape shape, MakingChoice choice, IWork work, CancellationToken ct);
}
```

- `MakingShape`: plain numbers of the shape. `Box`, `Volume`, `Lumps`; `Faces[]` (tag, kind plane | cylinder | cone | sphere | other, normal or axis, true radius, concave or not); `InsideCorners[]` (two face tags, radius or 0, depth); `Holes[]` (tag, axis, diameter, depth, through); `Plate` or null (axis, thickness, contours of lines and arcs, outside and inside); `Reach` and `Bends`, filled only for the families that need them. Lengths are doubles in mm. Exact tests stay in the reader.
- `MakingChoice`: process values, material, stock, grain, tools.
- `IWork`: `bool Add(long)`, false at the limit. Engine.Core adapts its own counter, because `NearestPoints.WorkCount` is internal.
- `MakingFinding(Rule, Verdict, FaceTags, Points, MeasuredLow, MeasuredHigh, LimitLow, LimitHigh, Unit, SourceIndex, DecidingKey, Args)`. No sentence inside: the client makes the text from its language file.
- A new process of a known family = one JSON file, no code. A new family = one class + one JSON file + its cases.
- An unknown family gives one finding "pas vérifié", never an empty list.

## 4. Data and commands

**Process sheet** (JSON in `Engine.Values/Library/process/`; the person copies one and changes it):
- `format`, `id`, `version`, `family`, `name` (language key), `source`, `readOn`.
- `values[]`: `key`, `low`, `high`, `unit`, `condition`, `kind` (loi | norme | minimum garanti | recommandé | étude | typique | supposé), `state` (publié | atelier | mesuré | tapé | à confirmer), `source`.
- `errors[]`: `feature` (outside | inside | hole | thickness | depth | bendToEdge | angle), `sizeFrom`, `sizeTo`, `low` = best half width, `high` = worst half width, `kind`, `source`. A size through a sheet or a board has the error of the stock thickness, not of the cut.
- `files[]`: cut-dxf, step, sheet-pdf, cut-list, drill-list.

A limit has two keys, `<name>.cannot` and `<name>.advised` (section 6). A physical value has one key with `low` and `high`. The keys:

| Family | Keys |
|---|---|
| flat | thicknessList, sheetLength, sheetWidth, partSmallest, partLargest, openingRatio, opening, bridgeRatio, bridge, insideRadius, kerf |
| wood | shrinkTangential, shrinkRadial, shrinkAlong, spreadLow, spreadHigh, density, moistureLow, moistureHigh, sawWidth, tools |
| milling | hole, holeDepth, cornerDepth, pocketDepth, wallMetal, wallPlastic, smallestTool, viceOpening, viceHeight |
| bend | radiusList, k, deduction, dieWidth, flange, angle, channelRatio |

**Stock**: `AddStock(id, materialId, kind sheet|board, length, width, thicknessNominal, thicknessLow, thicknessHigh, grainAlongLength, count or null)`, `SetStock`, `RemoveStock` (refused if a part uses it).

**On the part**: `SetBodyMaterial`, `SetBodyProcess`, `SetBodyStock` (registry.md), `SetGrainDirection(bodyId, x, y, z)` or empty. The grain is three numbers in the frame of the body, never an angle. The command refuses a zero or a not finite length, and stores the typed numbers.

**The making and the grain follow the part as its role does.** Translate, Hole, Subtract, MakeIndependent and each boolean copy them from the first body (`BooleanStep.cs:83`, `HoleCommandHandler.cs:136`, `SubtractCommandHandler.cs:142`, `MakeIndependentCommandHandler.cs:56`, `TranslateCommandHandler.cs:125`). A `Rotate` turns the shape in its own frame (`RotateCommandHandler.cs`, near :129), so it turns the grain with the same matrix. A PlaceBody changes nothing. A Union of two parts with another grain or another material empties the value and says it: "pas vérifié". An instance uses the values of its source until it has its own.

**Wood screw**: `HardwareRecord` with the kind `wood-screw`, and the fields diameter, length, headDiameter, headHeight, seat, point, pilotDiameter or null. A dowel is the kind `dowel`. The record comes from B11.4. The assembly order and the tool checks read it as a screw.

**Dowel**: `AddHardware` with the kind `dowel` and the fields of `HardwareRecord`: data only. The depths are in the two `Hole` steps. The window proposes the two `Hole` commands and the dowel together in one group; one accept.

**Queries** (they never change anything): `CheckMaking(bodyIds?, processId?)`, `CompareMaking(bodyId)`, `GetFlatPattern(bodyId)`, `GetCutList()`, `GetCutPlan(stockId, sawWidth)`, `GetDrillList(bodyId)`. Long ones use `ISplitQueryHandler` (ADR-0276).

**Saved**: choice, copy of the values, stock, grain, wood screws, dowels. **Never saved**: findings, plans, files. So an old project gives the same answer on another device. With a newer sheet in the library: "Une fiche plus récente existe"; nothing changes alone.

**Decision texts to write**: the block and its records; the cutting DXF; the wood records; the flat pattern.

**Codes for `docs/diagnostics.md`** (new): `E-MAKING-GRAIN-INVALID`, `E-STOCK-INVALID`, `E-STOCK-NOT-FOUND`, `E-STOCK-IN-USE`, `E-EXPORT-NOT-FLAT`, `E-EXPORT-FLAT-OVERLAP`. A bad sheet gives `E-DATA-...` (B2.1). A bad wood screw or dowel gives `E-HARDWARE-INVALID` (B11.4).

## 5. Reading the shape

Source: `KernelSolid`, `Brep`, and the true curves (`KernelProjection.Curves`, `Engine.Core/Features/KernelProjection.cs:399`). The solid has flat facets; a facet whose tag has a Cylinder curve is a round face with the TRUE radius. Never measure a radius on facets.

- **Plate**: try each flat face, largest first; its normal is the axis. It is a plate when each face is (a) flat on one of exactly two planes at right angles to the axis, (b) flat and parallel to the axis, or (c) a cylinder with a parallel axis. Exact tests. Holes are permitted. `PrismPassage.PrismOf` takes only convex prisms: reuse the idea, not the function.
- **Contours**: the loops of the top face; neighbour edges whose side face has the same round tag become one arc. A flat side has no tolerance: two flat sides stay two lines.
- **Inside corner**: an edge where the material turns more than 180 degrees, or a round concave face. **Hole**: a full round concave face; diameter, depth, through or not.
- **Cone, ball**: not a plate; a countersunk hole is a finding of its own.
- **Not readable** (STL, free form, no exact solid): "pas vérifié" with the reason, never skipped. `CheckToolAccessQueryHandler` skips such a body today with no word; do not copy that.

## 6. How a verdict is made

**Two thresholds.** `cannot` = a: below it the process cannot (a law), or the chosen sheet does not accept it. `advised` = b: above it the result is guaranteed or recommended. x < a: refusé. a <= x < b: ça dépend. x >= b: bon. The limit itself is inside. No a: never "refusé". No b, or b only 'typique' or 'supposé': never "bon". Neither: "pas vérifié", and name the value. One published value that a shop states as its limit is both a and b.
A refusal by a law says "Refusé". A refusal by a sheet names it: "Refusé : cet atelier demande..." or "Refusé : ce guide demande...". Another shop can accept the part, and "Comparer" shows it.

**The gap.** g = drawn total gap; Elow, Ehigh = sums of the best and of the worst half errors of the two sizes. Bon: [g-Ehigh, g+Ehigh] is inside the range. Refusé: [g-Elow, g+Elow] is not inside. Else ça dépend, and name the error that decides. Elow unknown, 'typique' or 'supposé' counts as 0: it proves nothing. It proves a refusal when it is a law, a standard, a study, the statement of the chosen shop, or typed by him. Ehigh unknown or 'typique': no "bon".

**Two kinds of doubt.** An unknown (which machine?) can have either value: use the rule above. A thing that WILL happen (winter and summer, a warm motor) must be good at both ends: calculate the gap at each end (g + change of the slot - change of the inner part, low and high), then use the rule. One bad end is "refusé" only if he typed or confirmed the climate. With a proposed climate it is "ça dépend de l'humidité".

**Result of a part**: one refusé gives refusé. Else a rule that did not run gives pas vérifié. Else ça dépend. Else bon. The card always shows the number of each.

**Correction for hand work**: "Ajuste la deuxième pièce sur la première". The error of the first size leaves the sum; he types the final error.

## 7. 15a, flat cut

| Rule | Test | Starting value and source |
|---|---|---|
| Plate | section 5 | geometry, right-angle cut only. Not a plate: refusé, faces marked. Countersunk hole: "découpe, puis perce" |
| Thickness | in the list of the shop | router 3.0 to 12.7 mm, water jet 1.0 to 57 mm (service pages); laser 0.381 to 19.05 mm, à confirmer |
| Size | contour in the sheet, straight or a quarter turn | stock |
| Smallest opening | smallest inside width | laser 50 % of the thickness; router 3.175 mm; water jet 1.778 mm (shop pages) |
| Bridge | smallest material between two contours, or between a contour and the edge | laser 50 % of the thickness (blog of the shop), state `unconfirmed`: pas vérifié (rows 45 and 46 of `faits-a-confirmer` 3.1). A limit that the person types gives bon or refusé. The same page advises 1 to 1.5 times the thickness: show it as advice. Router and water jet: no value read, so pas vérifié |
| Inside corner | radius >= tool radius | laser about the kerf; router 1.6 mm; water jet 0.813 mm |
| Router tab | 4.76 mm wide, half the thickness; 10.16 mm of free edge | told in the notice, not drawn |
| Error | each size | laser 0.127 mm "most materials", router 0.127 mm, water jet 0.229 mm (blog and service pages), half widths. The shop does not state a best value: Elow = 0 |

Smallest width: smallest distance between two non-neighbour pieces (line or arc), with true centres, only + - x / sqrt.

**Kerf** (width burnt by the beam, often 0.18 to 0.25 mm, search results only): the file keeps the drawn size, because the shop corrects it (its own page says so). Two corrections make parts that do not enter (M9). Option "Je découpe moi-même", off by default: shift by half of a typed kerf, outward for the outside, inward for holes; the file name ends with `-trait-0,20`. Slanted edge of a thick cut: "pas compté", 0.10 to 0.21 mm on 6 mm for 1 to 2 degrees.

**Corner relief**: "Dégager les coins". Circle of tool radius R, centre at R/√2 along each side, so it passes through the corner. Shown before the accept. Existing cylinder and subtract commands in one proposal.

**DXF for cutting**, new file `Engine.Core/Export/CutDxfExport.cs`. The present `DxfExport.cs` is a drawing (frame, texts, open lines, paper scale): a shop refuses it. New file: AC1009, mm, scale 1, lower left at 0,0, one CLOSED POLYLINE (group 70 = 1) with bulges for each contour, one CIRCLE for a full hole, one layer CUT, nothing else. Reuse `CircleArc`, `Bulge`, `N` of `DxfExport`. Do not reuse its constant `CutLayer`: there it means the line of a section. Before writing: contours closed, no crossing. Two separate lumps: two files. The app shows "120 x 80 mm" to compare with the preview of the shop.
Entry points: `Engine.Cli/Cli.cs:229` (`export cut <document> <file> --body <id>`), route `/export/cut-dxf?bodyId=` in `ExportEndpoint.cs` and `Engine.Api.Http/EngineSurface.cs` (near :174), `DialogPurpose` (next value 8) in `3DEngine.App/ProjectFiles.cs`.

## 8. 15b, wood

**Boards.** massif (grain) and panneau (plywood). The real thickness is not the nominal one: birch "18 mm" = 17.1 to 18.1 mm (one maker). One calliper reading replaces both.

**Cuts.** Straight from edge to edge: saw. Inside opening or curve: jigsaw or router; if he did not say that he has one: ça dépend, not refusé.

**Humidity.** S(M) = S0(30-M)/30, S0 from green to dry as a fraction, M in % below 30 (Wood Handbook, public). ΔL = L[(1-S0(30-M2)/30)/(1-S0(30-M1)/30) - 1]. Beech 5.5 % radial, 11.9 % tangential; Sitka spruce 4.3 and 7.5 %. Spread 15 %: low x 0.7, high x 1.3 (two spreads). Along the grain 0.1 to 0.2 %; young or reaction wood can reach 2 %: "pas compté". Across: low = radial x 0.7, high = tangential x 1.3; if he says how the board was sawn, the one value x 0.7 and x 1.3. Direction with cosine c to the grain: S = c² along + (1-c²) across.
Panel in its plane: low = along, high = across; bon only if both ends are good. One study gives 0.15 % for sheathing plywood from 30 to 90 % relative humidity (search extract, à confirmer): open the study, then it can replace the wide range.
Climate "Intérieur chauffé" = 6 to 12 %. It is about 30 to 65 % relative humidity at 21 °C (Wood Handbook, table 3-4: 6.2 and 12.0). He confirms with one tap. A proposed climate never gives "bon" nor "refusé". Two parts of the same wood in the same direction share the same M.

**Screws near an edge** (Eurocode 5 table, softwood up to 420 kg/m3, d < 5 mm; screws up to 6 mm follow the nail rules):

| | no pilot hole | pilot hole |
|---|---|---|
| end, not loaded / loaded | 10d / 15d | 7d / 12d |
| edge, not loaded | 5d | 3d |
| between, along the grain | 10d | 5d |

From 420 to 500 kg/m3 with no pilot: 15d / 20d at the end, 7d at the edge. Above 500 kg/m3 or d > 6 mm: a pilot hole is necessary. Pilot at most 0.8d. Inside the table: bon for the distance. Below: "ça dépend, le bois peut fendre", NEVER refusé (the table is for buildings). Pull-out from the end of the grain: pas vérifié.

**Dowels.** Sum of the two depths less than the dowel length: refusé, proof. Hole wider than the board or that comes out: refusé. Strength of glue: pas vérifié.

**Cut list.** Name, count, length, width, thickness, material, grain, edge finish; equal parts on one line; PDF and CSV.

**Cut plan.** Cuts from edge to edge. The saw width is typed; no hidden value. Add it to each part and to the sheet, then place. Three part orders x three ways to split the rest, then a local improvement that stops after a fixed COUNT of tries, never after a time (same plan on each device). A part with a grain never turns. Lower bound = total area / sheet, rounded up. Equal: "Le minimum, c'est prouvé." Above: "Peut-être pas le minimum." A part moved by hand is accepted if it overlaps nothing. Published heuristics, own code.

**Drill list.** For each board: face, distance to two edges, diameter, depth.

## 9. 15c, milling with 3 axes

Directions: normals of the flat faces and axes of the holes, both ways, at most 40; more: pas vérifié. The direction d points from the part to the tool. Work on the convex pieces of `KernelSolid.Polygons`, one at a time.

1. **Reach** from direction d, n = outward normal of the piece. n.d > 0: the piece pushed along d out of the box shares no volume with the part. Wall (n.d = 0): a slab as thick as the tool beside the wall, pushed along d, shares no volume. n.d < 0: not reached. Exact boolean and `ExactSweep` (limit 100,000: measure first).
2. **Set-ups** = smallest set of directions that reaches all faces, 1 to 6. The face that holds the part needs its own set-up. More than 4: ça dépend, "beaucoup de retournements".
3. **Sharp inside edge** between A and B: possible only if a reachable direction is the normal of A or of B. Else it needs a radius. Radius 0: refusé au fraisage (law: a round tool).
4. **Corner radius r, depth p**: r >= p/3 bon (guide, recommended); p/(2r) above 30 refusé by the guide; between: ça dépend.
5. **Pocket**: depth at most 4 x width: bon; more: ça dépend. Width below the smallest tool of the sheet: refusé by this shop.
6. **Holes**: diameter below 0.05 refusé by the guide, from 2.5 bon, between ça dépend. Depth 4d bon, to 40d ça dépend, more refusé by the guide. A drilled blind hole ends in a cone: say it.
7. **Thin wall**: metal a 0.5, b 0.8; plastic a 1.0, b 1.5 (guide).
8. **Face that no direction reaches**: ça dépend, "outil spécial". Closed hollow with no opening: refusé, proof.
9. **Holding**: two parallel flat faces, distance and height. No typed vice: pas vérifié, "donne l'ouverture et la hauteur de ton étau".
10. **Error**: IT6 best, IT8 worst when the shop promises it. The guide gives 0.1 typical and 0.02 feasible: at most ça dépend.

Files: STEP (exists, AP214, `Engine.Core/Export/StepExport.cs`) and the PDF sheet.

## 10. 15d, bent sheet

Read: pairs of parallel faces at the same distance T; pairs of cylinders with one axis and radii R and R+T. Bend axes parallel at first. The part is drawn with one extrusion of an L or U profile: no new shape operation.

A is the turn of the sheet. BA = A(R+KT); setback S = (R+T)tan(A/2); BD = 2S - BA; flat = sum of outside lengths - sum of BD. tan(A/2) = sin A/(1+cos A). 90 degrees: A = π/2. Other turn: own series with + - x / sqrt, same bits everywhere, never stored. K 0.30 to 0.50 when the shop gives nothing: calculate both. A BD typed by the shop wins.

Rules: R in the list of the shop; flange >= its minimum; hole edge to bend centre >= half of the lower tool width, measured on the flat; U base at least 2 x flange; turn at most 130 degrees. Error of the shop: 1 degree for a bend up to 610 mm; bend to edge 0.381 mm, plus 0.381 mm for each more bend. A flat contour that crosses itself: refusé, proof. Bend order: pas vérifié.

File: flat DXF, layer CUT + layer BEND dashed at each bend centre, + STEP + table (turn, side, radius).

## 11. 15f, many parts

Equal parts = instances (`AddInstance`, `AddPattern`, ADR-0262, ADR-0265) or equal shape, material and process: one check, one line, one file with its count. Measure the bookcase scenario (ADR-0267, `Engine.Tests/Assembly/BookcaseModuleCase.cs`, `Brief.Modules`) with 1, 10, 100 and 1000 modules on PC and phone, and write the numbers. The limit is the speed rule of the run (1 s, 10 s, cancel), not a count of parts. Over the work limit: "pas vérifié", with the number of parts not checked. Very large scenes stay closed (his charter).

## 12. Screens

Space "Fabriquer". The card opens near the part; he moves it or docks it right or bottom [HIS, Q69]; the place is kept on each device; it never hides the marked place.
**PC**: card = process, material, stock, the two answers, findings (worst first). A click turns the view and marks the place. "Comparer" = table of processes for this part. Cut plan = own view, zoom, drag or arrow keys.
**Phone**: card at the bottom, one line when closed ("Laser : refusé (1)"), 48 dp targets, "Comparer" as a list, one sheet per screen. Same functions, test at 360 x 640. Word and sign, never colour alone.
**Files on the phone**: today `ProjectFiles` exists only when `HasFolder` is true (`3DEngine.App/NativeThreeDEngine.cs:118`, `PhoneFiles.cs:123`). If an earlier milestone gave the phone an export of STL or STEP, use its way. Else add one implementation of `IFileDialogs` in `3DEngine.Android` that opens the "create a document" screen of Android and writes the bytes there. No new permission. Not tried on a device.

| State | Text |
|---|---|
| Vide | Choisis une fabrication pour savoir si cette pièce est faisable. |
| Calcul (> 1 s) | « Calcul : 0,8 s sur 2 s. » (`screens.md` 2.5) |
| Long (> 10 s) | Le calcul continue. Tu peux dessiner. · Arrêter |
| Erreur | Le contrôle s'est arrêté. Ton dessin n'a pas changé. · Recalculer |
| STL | Pas vérifié : cette pièce vient d'un fichier STL. L'app ne lit pas ses trous et ses coins. |
| Valeur | Pas vérifié : il manque l'épaisseur de ta lame. · Taper la valeur |
| Moulage | Pas vérifié : l'app ne sait pas encore contrôler un moulage. |
| Périmé | Périmé : la pièce a changé depuis ce contrôle. (calculated again alone) |
| Bon | Bon : 14 points vérifiés. (only when all ran) |

| Finding | Text |
|---|---|
| Trou trop petit | Refusé : trou de 2 mm. Cet atelier demande au moins 3 mm pour une tôle de 6 mm. |
| Coin vif | Refusé au fraisage : un outil rond laisse un arrondi ici. · Arrondir · Dégager le coin |
| Creux profond | Ça dépend : 30 mm de profondeur pour un arrondi de 2,5 mm. Demande à l'atelier, ou arrondis à 10 mm. |
| Pas une plaque | Refusé en découpe seule : cette face est penchée. |
| Jeu | Ça dépend : jeu de 0,08 à 0,58 mm. Il faut 0,14 à 0,52. La précision de l'atelier décide. |
| Bois, climat proposé | Ça dépend de l'humidité : à 12 %, la pièce gonfle de 0,25 à 1,09 mm et le jeu devient trop petit. · Tourner le fil |
| Bois, climat confirmé | Refusé : à 12 % d'humidité, la pièce gonfle de 0,25 à 1,09 mm. · Tourner le fil |
| Vis près du bord | Ça dépend : à 14 mm du bout, le bois peut fendre. Perce avant, ou prends une vis plus fine. |
| Cheville | Refusé : cheville de 30 mm, trous de 29 mm au total. |
| Plan de coupe | 2 planches. Le minimum, c'est prouvé. |
| Pliage | Longueur à plat : 62,2 à 62,7 mm. Le chiffre de l'atelier donnera une seule valeur. |

By hand: every value can be typed, every correction refused, every process changed. A refused part can still be exported; the file name and the card keep the warning. The assistant uses the same commands and only proposes.

## 13. Limits, stop rule, fallback

Findings of a plate below 1 s; milling reach in the background with cancel. Not counted, and written on the card: heat bending of a thin cut sheet, springback, tool bending, surface finish, price, glue, warp of a board.
**Stop rule**: one planted fault with "bon": do not merge. The plate reader fails one case: stop 15a.
**Fallback**: 15a: one extrusion plus through holes, all else pas vérifié. 15b: list with no plan, plus the area bound. 15c: corners and holes only, never "bon" for the whole part. 15d: one bend and a typed BD. 15f: count and list only. The milestone passes with 15a, 15b, 15e, 15f.
**Proof**: one object goes from PLA to wood; drawing commands and geometry keys are identical, only `SetBodyMaterial` and `SetBodyProcess` (and the grain) are added, and the answers change.

# PART 2. THE PLACE FOR AIR

## 14. The interface, inside C0 (no air calculation)

C0 has one general record of a force. Give it these fields; air, water, magnets and wind then need no rewrite:

```csharp
public interface IForceSource {
  string Id { get; }
  int StateSize { get; }   // 0 = no memory; the first sources have 0
  void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Bound bound, ReadOnlySpan<double> state, IForceSink sink);
  void Advance(double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state);
}
// BodyMotion: index, position, quaternion, velocity of the centre, turn rate, in the world, SI
// ForceRecord: its fields are in registry.md, section 2
// IMedium.At(point, time): density kg/m3, viscosity Pa.s, velocity of the medium m/s
// Bound: Low, Nominal, High
```

- `Evaluate` changes nothing: the step may call it many times in one step, also at half of a step. `Advance` runs one time for each accepted step. The interface does not fix the method of the step.
- v(point) = v_centre + ω x r. u = v_air(point) - v(point). The force has the direction of u. Write this sign one time (A9).
- The state is saved, restored and set to zero with the simulation: a replay gives the same movement.
- Low and high = two whole simulations. The result can be worse between them: say "deux calculs, pas une garantie".
- `damping` = -dF/dv, positive when it resists. A simple step can use v' = v + hF/(m + h·damping): stable for a force in v². Without it, h must stay below m/(c·v). `turnDamping` is the same for a propeller torque.
- The motor reads the torque at its shaft, so a propeller loads the motor.
- Later, an optional pressure for each triangle feeds the FEM; its sum must equal the force record.
- First source: none. In tests only: a constant wind force, written in the test project. It proves that a new kind of source changes nothing in C2, C3 or the window.

## 15. What the app says before the drones

Item « air » in the line « Pas compté : ... » of every result of movement.

**A simple high estimate (A0b):**
F = ½ρu²(2.1·S/2 + Cf·S) + 3πμuL + ρ(S/2)√(S/2)(g+|a|), Cf = 1.328/√Re + 0.01, Re = ρuL/μ. At u = 0 only the last term stays.
S = whole surface of the part (sum of the triangles), L = diagonal of its box, u = largest speed of one of its points in the air, a = its acceleration. Only + - x / sqrt.

Reasons: S/2 is never smaller than the shadow of a closed body in any direction. 2.1 is the highest value of the shape table used. The friction term covers a thin plate along the wind. The third term covers small and slow parts. The last term covers the displaced air and the air that the part drags along. 0.01 is 'supposé': about two times the smooth plate at Re 5x10^5. The seen area times 2.1 alone is NOT high: it forgets friction, slow parts and side force.
Tried against known shapes: the estimate is 1.75 times the ball or more from Re 0.01 to 10^6, 1.91 times a long cylinder or more at six speeds, 1.64 times a square plate across the wind, 15 times or more a thin plate along the wind.

Run the check with no air, then with F in the direction of u, then in two directions at right angles, both ways. Same answer: "Air : estimation haute, la réponse ne change pas." Different: "Ça dépend : l'air peut changer la réponse." Work limit: pas vérifié. No percent limit is needed. It is an estimate, not a proof. It never turns a refusé into a bon. Not covered, so "pas compté": a wing with flaps, a propeller, two parts very near.

Density: ρ = p/(287.05 T). "Intérieur" 20 °C, or typed. Low and high: 1000 m at 35 °C, and 0 °C at 1030 hPa. Viscosity 1.81x10^-5 Pa.s.

## 16. A1, thrust of a propeller (first step of the drones; needs C4)

Table from a sheet or a measure: (rpm, CT, CP) or (rpm, thrust N, power W). n = rpm/60; T = CT ρ n² D⁴; P = CP ρ n³ D⁵; Q = P/(2πn); J = V/(nD); efficiency = J·CT/CP. Reason: a measured table is nearer to the truth than an early calculation, and small.
Record `Propeller`: diameter, turn direction, rows, J of the rows (0 = at rest), source, state (mesuré, calculé par le fabricant, tapé), density of the test. Linear inside the table. Outside: pas vérifié, never extrapolate.
Check of a sheet: ideal power Pi = T^1.5/√(2ρA), written T√T. P below Pi at rest: "Refusé : cette fiche donne plus que ce que la physique permet." A calculated maker table gives at most ça dépend.
Two ways, one at a time: (a) the propeller is a turning part: thrust on it, torque against its turn; the frame feels the motor through the joint. (b) not simulated: thrust and torque on the frame, "effet gyroscopique : pas compté".
In movement: a table with J > 0 is needed, else "Poussée connue à l'arrêt seulement. En vol : pas vérifié."
"Décolle ?": bon when the lowest total thrust is above the weight, refusé when the highest is below, else ça dépend; at the speed that the motor really reaches. Near the ground, between two propellers, side wind: pas vérifié.

## 17. A2, drag of simple shapes

F = ½ρ|u|u C A for ball, disc or plate facing the air, cube, cylinder along the air, long cylinder across.
Ball: C = 24/Re + 2.6(Re/5)/(1+(Re/5)^1.52) + 0.411(Re/263000)^-7.94/(1+(Re/263000)^-8) + 0.25(Re/10⁶)/(1+Re/10⁶) (Morrison), smooth ball, to Re 10⁶. It uses powers, which are forbidden in the log-path projects. Use a table of C·Re with 32 rows for each decade, linear between rows: error at most 0.32 % to Re 2x10⁵ (8 rows give 5.3 %). A script writes the table; the code reads it with + - x / only.
From Re 2x10⁵ to 10⁶ the value falls suddenly: low 0.07, high 0.5: ça dépend (the formula itself goes down to 0.090).
Others: table with low and high, above Re 10⁴ and below 102 m/s (0.3 of the speed of sound at 15 °C, density error 4.4 %). A missing low is 0. Any other shape, or a shape at an angle, keeps section 15.

## 18. A3, the full calculation, decided at the start of the drones

| Way | Gives | Weak point |
|---|---|---|
| Blade slices | design of a propeller, fast on a phone | one study finds 15 to 20 % more than a finer calculation; bad when slow |
| **Lattice Boltzmann (proposed)** | air around any shape, no mesh generator, only + - x /, suits a graphics card | very many cells; the thin layer at the wall needs a model |
| Finite volumes | the common way | needs a good mesh and a large solver |

Proposal: slices for a first propeller, then our own lattice Boltzmann on the PC; the phone shows the result. Known size: ball at Re 3700, 94.6 million cells with refinement = 7.2 GB; without it 20.7 billion = 1.57 TB (19 numbers of 4 bytes, one copy). A small blade is near Re 80,000 (chord 20 mm, estimate): harder. So it is not built now.
Gate: write A14 and A15 first in the test project with both ways, compare error and time, decide in one text. A judge program such as OpenFOAM (GPL) is a new external component: ask him then, not now. Ladder: channel, moving lid, cylinder Re 20, cylinder Re 100, ball Re 100 to 3700, measured propeller. Halve the cell each time and show the change.
**Stop rule**: a failed step stops the ladder; the app keeps A1 and A2 and writes "pas vérifié". **Fallback**: sheet, measure, low and high. This is enough for "décolle ?".

| Air state | Text |
|---|---|
| Vide | « air » dans la ligne « Pas compté : … ». Aucune ligne à part. |
| Estimation | Air : estimation haute, la réponse ne change pas. |
| Ça dépend | Ça dépend : l'air peut changer la réponse. |
| Calcul | Calcul de l'air en cours · Arrêter |
| Erreur | Le calcul de l'air s'est arrêté. Le reste du résultat est gardé, sans l'air. |
| Pas vérifié | En vol : pas vérifié. Cette fiche donne la poussée à l'arrêt. |
| Périmé | Périmé : l'hélice a changé depuis ce calcul. |

PC: the line opens a small table (thrust, power, density, source). Phone: the same table at the bottom. Both can be typed.

## 19. Texts and gates to change

- `docs/CHARTER.md`: the new charter is in force since v0.623, and no line of it fights this sheet. The limits are in `docs/limits.md`: "Calculation of air" waits for the start of the drones (row A3 reads it again). The rule "a result of a simulation never enters the log" stays: findings, plans and air results stay outside the log.
- The six operations: no change. The flat pattern is a result, not an operation.
- ADR-0197 item 3: keep the stored word 'print', show "pièce à fabriquer". The print export takes only parts whose process is a print or not chosen.
- ADR-0252 item 4: corrected at milestone 1, do not reuse.
- ADR-0255 item 3: metric only; the wood screw is a kind of `HardwareRecord`.
- ADR-0264: the result must name the skipped bodies.
- ADR-0160 and `docs/roadmap.md`, row P10b: the DXF of a sheet is a drawing, not a cutting file.
- ADR-0207 item 1: replaced by Q66 at v0.623. It does not name the air yet. The decision of row S1.1 names it (Q67).
- Gates: `DependencyDirectionGateTests.cs:1219` and its lists, `DeterminismCallGateTests.cs:41`, for `Engine.Making` and `Engine.Mechanics`.
- `RequirementRecord.cs`: add no m/s and no W.
- `docs/diagnostics.md`: the codes of section 4.
- Plan: order 15a to 15f, and "l'app n'envoie aucun ordre à une machine".

## 20. Choices for the next big stop (the recommended answer is taken)

1. Order 15a to 15f.
2. No machine control until he owns a machine and names it.
3. The file keeps the drawn size; "Je découpe moi-même" is off.
4. Words "Faisable ?", "Le jeu tient ?", "pièce à fabriquer".
5. A screw near an edge is never refusé.
6. Starting sheets: one laser shop, one router, one 3-axis guide, one birch panel, beech, C24 spruce, each marked "exemple, à remplacer par ton atelier".
7. Climate "Intérieur chauffé", 6 to 12 %, confirmed with one tap.
8. The saw width is always asked.
9. The line "Air" is always visible, short and grey.
10. Air: slices, then our own lattice Boltzmann, decided at the drones after a trial.

## 21. Sources and what is weak

**Read again for this version**: Wood Handbook ch. 3 (US public); Eurocode 5 guide of the University of Galway; pages of one shop, sendcutsend.com (sheet cutting, bending, bend table, blog on tolerances, router and water jet services); hubs CNC guide; UIUC propeller files (static and 4014 rpm); featflow benchmark pages (Re 20 and Re 100); the ball formula in a second public text (263,000 in both places; its last term is an older form, less than 1 % away below Re 2x10^5); the repository lines above. Web pages were read as extracts.
**From the draft, not opened again**: Riga Ply sheet, ISO 286 table, APC (calculated tables), NASA Glenn, volupe.com (second hand, White), Drake, MuJoCo and RotorS (Apache-2.0, ideas only), Ghia 1982 (second hand), arXiv 1608.06915, Jylänki packing (public domain, no code copied), OpenFOAM GPL, SU2 LGPL 2.1, OpenLB GPL 2 (search results).
**Licences**: UIUC states no licence: do not ship the database, use the few rows of the cases and cite them.
**Weak**:
- Milestone 7 does not exist yet: its record names win.
- The limits come from one American shop and one guide. The laser thickness range is not found on a page.
- No independent measure of saw accuracy. A saw maker claims 0.1 mm, one supplier 0.2 mm.
- Kerf and edge slope come from search results. American beech and Sitka spruce, not European wood.
- No metric primary source for pilot holes and furniture. ISO 9013, DIN 68100 and DIN 68150 not read (paid).
- The milling reach test was not tried on real parts: try it early on the box with ribs.
- The bend row 5052 of 0.063 in does not agree with its own K. The steel row of 0.059 in was read with two values.
- The ball low 0.07 and the 0.01 of friction must be confirmed. The propeller spread 2.7 % comes from a search result.
- A18 is not ready: the real blade shape is missing. Lattice Boltzmann is a judgement.
- The save screen on the phone was not tried. The parallel sheets were not compared.

# CASES
- Format of each case: numbers, class of the answer, tolerance, and the error to put in the code to see the test fail.
- M1. Slot 63.2, lid 62.87, wanted gap 0.14 to 0.52. IT8 full width 0.046 (half 0.023 each), promised by the shop: gap 0.284 to 0.376, BON. Tolerance 0.001. Error: use the full width as the half (0.238 to 0.422).
- M2. Same pair, milling guide 0.1 each, 'typique': 0.13 to 0.53, ÇA DÉPEND. The largest sum of half errors that is bon is 0.19. Error: 'typique' gives bon; comparison widened by 0.02.
- M3. Same pair, laser 0.127 each, best value unknown = 0: 0.076 to 0.584, ÇA DÉPEND. Error: an unknown best value takes the worst one (refusé).
- M4. Same pair, print IT9 0.074 best and IT14 0.74 worst (full widths): 0.256 to 0.404 and -0.41 to 1.07, ÇA DÉPEND. Error: forget the second part (-0.04 to 0.70).
- M5. Same pair, sawn wood 0.2 best and 1.0 worst each. (a) value of a sheet, 'typique': ÇA DÉPEND. (b) typed by him: best -0.07 to 0.73, REFUSÉ. (c) second part adjusted, typed error 0.1: 0.23 to 0.43, BON. (d) a saw maker claims 0.1 each: 0.13 to 0.53, a claim, so ÇA DÉPEND. Error: worst used for the refusal; 'typique' used as a proof.
- M6. Printed lid (half errors 0.037 and 0.37) in a milled slot (0.023): best 0.27 to 0.39, worst -0.063 to 0.723, ÇA DÉPEND, and the print decides. Error: use the process of the first part for both.
- M7. Laser hole, sheet 6 mm, limit 3 mm: 2.0 and 2.999 refusé, 3.0 and 3.2 bon. Tolerance 1e-9. Error: radius for diameter.
- M8. Plate 120 x 80 x 6 with its corner at 0,0. Window 40 x 30 with sharp corners, x 40 to 80, y 25 to 55. Hole 2 at (20, 40), hole 6.5 at (100, 40). Volume 50,182.052 mm3, cut length 566.7035 mm, smallest bridge 16.75 mm. Laser: hole 2 refusé, bridge pas vérifié (the limit of 50 % of the thickness is `unconfirmed`, row 45 of `faits-a-confirmer`). Router: hole 2 and the 4 corners refusé, bridge pas vérifié (no value). Milling: 4 corners refusé, hole 2 ça dépend (0.05 to 2.5). Panel: window ça dépend. Second version, hole 6.5 moved: centre x 113.85 leaves 2.9 mm, and 113.75 leaves 3.0 mm. Laser: pas vérifié for the two. With a limit of 3.0 mm typed by the person: 2.9 refusé, 3.0 bon. Tolerance 1e-3 mm3, 1e-4 mm. Error: measure on facets; skip one corner; measure a bridge from the centre; use the unconfirmed 50 % for a bon.
- M9. Kerf 0.2 on the pair of M1: no correction 0.73; wrong side 1.13; corrected two times -0.07; correct 0.33. Tolerance 1e-9. Error: shift the outside and the holes the same way.
- M10. Corner relief R 3: centre 2.12132 along each side, 0.87868 past each wall, 5.13717 mm2 each, 4 corners in 6 mm = 123.292 mm3. Tolerance 1e-4 mm2. Error: centre at R in place of R/√2.
- M11. Plate M8 with relief R 1.6: centre 1.13137, area 1.46124 each, volume 50,146.982 mm3. The router then refuses only the hole 2. For milling 6 deep, R 2.0 is bon and 1.6 ça dépend. Error: relief on outside corners.
- M12. DXF of M8: 1 outside contour and 1 window, both closed (70 = 1), 2 CIRCLE, layer CUT only, 0 TEXT, box 120 x 80 at 0,0. A second reader written by another agent gives 8,363.675 mm2, tolerance 1e-3. Error: scale of the sheet; open contour; frame.
- M13. Milling corner, depth 30: r 0 refusé; 0.4 (ratio 37.5) refusé; 0.5 (30) ça dépend, limit included; 2.5, 3.75 and 9.99 ça dépend; 10 (depth/3) bon, limit included. Error: radius for diameter; use ratio 4 as 'bon' (3.75 then passes).
- M14. Set-ups: box 104 x 64 x 32 open on top = 2. With a hole through one side wall along X = 3. Holes in an X side and in a Y side = 4. Closed hollow refusé. T slot ça dépend. Exact count by hand. Error: +Z and -Z as one; forget the bottom face.
- M15. Material removed: block 212,992 mm3, part 32,992 mm3 (15.49 %), chips 180,000 mm3. Tolerance 1e-6 relative. Error: use the inside box as the part.
- M16. Beech lid 62.87 across the grain, slot in a printed part that does not move, 9 to 12 %. (a) board known as tangential: +0.8161 (0.5561 to 1.0907), gap -0.226 to -0.761. (b) sawing unknown: +0.2488 to +1.0907, gap 0.081 to -0.761, out of range at both ends. REFUSÉ if he confirmed 12 %, ÇA DÉPEND if the climate is only proposed. 9 to 6 % (tangential): gap 1.146, too wide. Along the grain: +0.0063 to +0.0126, gap 0.317 to 0.324, inside the range. After a Rotate of the lid by a quarter turn the answer is the same. Tolerance 1e-3. Error: ignore the grain; do not turn the grain with Rotate.
- M17. Beech, 300 mm, 6 to 12 %: tangential +7.891, radial +3.452, along +0.060 to +0.120. The short linear rule gives 7.140 and must fail at 0.01. Error: the short rule.
- M18. Panel '18', real 17.1 to 18.1, in a slot of 18.0: gap -0.1 to 0.9, ça dépend, 'mesure ton panneau'. Typed 17.6: 0.4 before the error of the slot. Error: use the nominal 18.
- M19. Bent L 40 + 25, T 1.5, R 1.2, 90 degrees: K 0.30: BA 2.5918, BD 2.8082, flat 62.1918. K 0.42: 2.8746, 2.5254, 62.4746. K 0.50: 3.0631, 2.3369, 62.6631. U 30 + 60 + 30: 114.3836, 114.9491, 115.3261. Tolerance 1e-4. Error: 65.0 with no correction; K = 1 gives 63.8412; K = 0 gives 61.485.
- M20. Public bend table read on 2026-12-23, inches, 90 degrees (thickness, K, bend deduction, radius). Mild steel: .030 .38 .0610 .045; .048 .38 .0860 .045; .059 .40 .1080 .063; .074 .40 .1290 .063; .104 .34 .1815 .063; .119 .38 .1955 .063; .135 .32 .2440 .100; .187 .36 .3225 .125; .250 .36 .4215 .150. Aluminium 5052: .040 .45 .062 .024; .063 .42 .096 .035; .080 .48 .116 .038; .090 .37 .142 .032; .100 .40 .191 .125; .125 .44 .216 .125; .187 .43 .356 .250; .250 .42 .442 .250. The formula is within 0.0035 in (0.088 mm) for all; the worst row is 5052 of .063 (its fitting K is 0.455); the other 16 are within 0.0020 in. Tolerance 0.004 in. Error: exchange R and T.
- M21. Turn with cosine 1/3: 1.2309594173407747 rad; T 2, R 2, K 0.45: BA 3.569782. 60 degrees (T 1.5, R 1.2, K 0.42): BA 1.9164, setback 1.5588, BD 1.2013. Tolerance 1e-12 rad, and the same bits on each system. Error: use 180 - A.
- M22. Hole near the bend of M19: bend centre at 38.596, 38.737 and 38.832 from the free edge; limit 5.99 (half of 0.472 in). Hole edge at 33: 5.60 to 5.83, refusé by this shop. At 32.5: 6.10 to 6.33, bon. Error: measure on the bent part.
- M23. Sheet 2500 x 1250, parts 500 x 312.5: saw 0 gives 20; saw 3 with a free turn 16; saw 3 with a fixed grain 12; area bound 19. Exact, full search of cuts from edge to edge, by two programs written apart. The app may find fewer than 16 and then says 'peut-être pas le minimum'. Error: forget the saw; turn a part with a grain.
- M24. Sheet 2500 x 1250, saw 3, no turn: 2 x (800 x 300), 3 x (764 x 300), 1 x (800 x 764). Area 1,778,800 mm2 = 56.92 %. Band of 764: the 800 x 764, then two rows of 300 (603 needed) with 800 + 3 + 764 = 1567 of 1697. The rest, a band of 483, holds the last 764 x 300. 1 sheet, proven. Error: write 'prouvé' above the bound.
- M25. Screw 4 mm in wood of 350 kg/m3, no pilot / pilot: end 40 / 28, edge 20 / 12, loaded end 60 / 48, between 40 / 20, pilot at most 3.2. At 30 mm from the end: ça dépend with no pilot, bon with a pilot. Beech above 500 kg/m3 with no pilot: ça dépend, 'perce avant', at each distance. Error: write refusé; use the edge value for the end; use the softwood column for beech.
- M26. Dowel 30, holes 14 + 15 = 29: refusé, 1 mm too long. 15.5 + 15.5 = 31: bon for the length. Error: compare each depth with half of the length.
- M27. Same object, PLA then wood: drawing commands and geometry keys identical; one SetBodyMaterial and one SetBodyProcess added (and one SetGrainDirection); at least one answer differs. Error: move a face by 0.01.
- M28. STL plate and free form: pas vérifié for each rule that needs edges, count of rules not run above 0, never bon. Moulding: one pas vérifié. Error: empty list; skipped body.
- M29. Making and grain after Translate, Rotate, Hole, Subtract, PlaceBody, undo, save and open: same process, and only Rotate turns the grain (quarter turn about Z: 1,0,0 becomes 0,1,0). Union of two grains: empty and pas vérifié. Error: copy the grain with no turn.
- M30. Ten equal parts as instances: one line '10', one check, one file. One of them with another process: two lines. Error: group by name.
- M31. Bookcase scenario of ADR-0267, 3 modules. Panel of 18: 3 shelves 600 x 300 and 6 sides 700 x 300, area 1,800,000 mm2 = 57.60 % of one sheet 2500 x 1250. Three rows with saw 3: 2106, 2106 and 1806 of 2500 long, 906 of 1250 wide: 1 sheet, proven. Panel of 6: 3 backs 700 x 636, 1,335,600 mm2 = 42.74 %, 1 sheet, proven. Drill list: shelf, rear edge, 300 from each end, middle of the thickness, diameter 4.2, depth 30; back, 318 and 350 from two edges, diameter 5.5, through. Error: count only the first module; forget the holes of the copies.
- A1. Density of the air: 1.2250 (standard), 1.2041 (20 °C), 1.0161 (89,875 Pa, 35 °C), 1.3137 (0 °C, 1030 hPa). Tolerance 1e-4. Error: °C in place of K.
- A2. Propeller D 0.254 at rest, 5960 rpm, CT 0.1278, CP 0.0520: 6.4297 N, 66.007 W, 0.10576 N.m, ideal power 46.273 W, ratio 0.7010, speed of the air 7.197 m/s. 2377 rpm (0.1059, 0.0431): 0.8475 N, 3.471 W. 6528 rpm (0.1299, 0.0531): 7.8404 N, 88.570 W. With a spread of 2.7 %: 6.26 to 6.60 N. Tolerance 1e-4 relative. Error: turns per minute for turns per second; radius for diameter.
- A3. Rows 4880 (0.1223, 0.0494) and 5147 (0.1237, 0.0500): 5000 rpm gives CT 0.122929, CP 0.049670, 4.3527 N, 37.23 W. 9000 rpm: pas vérifié (an extrapolation gives CT 0.1405). Error: extrapolate; hold the last row.
- A4. 5960 rpm in air of 1.0161: 5.333 N, 54.749 W, ratio 0.7010. From thin to dense air with the spread: 5.19 to 7.08 N. Error: correct the thrust and not the power.
- A5. At rest, 4029 rpm, CT 0.1158: 2.6624 N. At 4014 rpm: J 0.142 (CT 0.0994) = 2.413 m/s, 2.2683 N; J 0.438 (CT 0.0502, CP 0.0352) = 7.443 m/s, 1.1456 N, efficiency 0.6246. Zero thrust between J 0.612 (0.0083) and 0.647 (-0.0011): J 0.6429, 10.92 m/s. Tolerance 1e-3 relative. Error: use the thrust at rest in flight.
- A6. 2 kg on 4 propellers of A2: 4.905 N each, 5275.9 rpm (rows 5147 and 5417, CT 0.1237 and 0.1252, CP 0.0500 and 0.0508), 44.363 W each, 177.45 W in all. At 5960 rpm the lift is 2.622 kg, low 2.116, high 2.887: 2.0 kg bon, 2.5 ça dépend, 3.0 refusé. Error: weight with no 9.81.
- A7. Motor 0.3 N.m at rest, zero at 1000 rad/s, load k = 2.71499e-7 N.m per (rad/s)²: 635.038 rad/s, 6064.2 rpm, 0.10949 N.m, 6.6564 N. Tolerance 1e-6. Error: torque in the direction of the turn; k with turns per minute.
- A8. 4 equal propellers, 2 each way: total torque 0. One alone: 0.10576 N.m against its turn. Tolerance 1e-12. Error: add the reaction two times.
- A9. Disc of 0.1 m diameter, C 1.17: wind 10 m/s, disc still, 0.5628 N; disc at the same speed 0; disc at 5 m/s against the wind 1.2664; with it 0.1407. Tolerance 1e-4. Error: wrong sign.
- A10. Ball 40 mm, 2.7 g, C 0.47, from rest: final speed 8.5568 m/s; 4.43008, 6.98727, 8.38405 m/s at 0.5, 1 and 2 s; fall 1.16445, 4.10131, 12.01584 m. No air: 9.81 m/s and 4.905 m at 1 s. At half step the error is divided by about 2, 4 or 16 for a step of order 1, 2 or 4: use the order that C3 states. Trials: order 1, 1.76e-2, 8.89e-3, 4.47e-3 for 10, 5, 2.5 ms; order 2, 6.68e-3, 1.67e-3, 4.17e-4 for 100, 50, 25 ms; order 4, 2.36e-5, 1.40e-6, 8.53e-8 for the same steps (ratios 16.8 and 16.4). Error: v² for v|v|.
- A11. Same ball, C 0.39 to 0.47: final speed 8.557 to 9.394 m/s. Ball formula: 9.3332 m/s at Re 25,267, C 0.3951. The displaced air is 1.52 % of the weight: listed as not counted, or counted. The app shows a range, not one value. Error: one value with no doubt.
- A12. Water drop of 0.05 mm diameter: 0.07518 m/s, Re 0.254; the ball formula gives 1.0033 x 24/Re. Tolerance 1 %. Error: radius for diameter.
- A13. High estimate for a robot leg 150 x 30 x 20 mm, 0.2 kg: S 0.0162 m2, L 0.154272 m, air 1.225, a = 0. At 1 m/s 0.01943 N (0.99 % of 1.962 N). At 10 m/s 1.0649 N (54.3 %): run again, it can change the answer. In dense air (1.3137): 0.0208 and 1.142 N. The estimate must also stay above the known force of a ball from Re 0.01 to 10^6 (smallest ratio 1.751 at Re 0.01), a thin plate along the wind (ratio 15 or more), a square plate across it (1.64), and a long cylinder with C 58, 10.6, 2.8, 1.3 and 1.2 at Re 0.1, 1, 10, 100 and 10^4 (smallest 1.91). Tolerance 1e-3 relative. Error: seen area x 2.1 only (the thin plate and the slow ball then fail); forget the square.
- A14. Channel 0.41 m high, top speed 0.3, viscosity 0.001, density 1: mean speed 0.2, slope 0.014277 Pa/m, 0.031410 Pa over 2.2 m. The error is divided by about 4 at half cell. Error: wall in the wrong half cell.
- A15. Cylinder of diameter 0.1 at (0.2, 0.2) in the channel 2.2 x 0.41. Re 20 (top speed 0.3): drag coefficient 5.57953523, lift 0.010618948, pressure 0.11752017, force 0.01115907 N/m; tolerance 1 %. Re 100 (top speed 1.5): largest drag 3.2200, largest lift 0.9859, Strouhal 0.30188; tolerance 3 %. Error: use the top speed in the coefficient (2.25 times).
- A16. Moving lid at Re 100: speed -0.20581 in the centre, smallest -0.21090 at height 0.4531 (1982, grid 129 x 129); tolerance 1 %. Error: viscosity x 2.
- A17. Ball at Re 3700: published 0.355, 0.383, 0.394; ball formula 0.4094. Accept 0.355 to 0.41. Memory with refinement 7.2 GB, without 1.57 TB: the app must refuse to start when the memory is missing.
- A18. Last judge: the propeller of A2 and A5, at rest and at J 0.438, with an error announced before the run. Not ready: the real blade shape is missing. Error: tune on the same propeller.

# PACKAGES
1. 15-0 Answers first. First step: look for a second source for rows 45 and 46 of `faits-a-confirmer` 3.1 (laser bridge and thickness). Files: `Engine.Tests/Making/Cases/`. M1 to M31 as data by one agent, calculated again by a second agent. Needs milestone 7. The coding tasks must not write in this folder.
2. 15a-1 The block. Enlarge the project `Engine.Making`, made in row B7.2 (IMakingRules, MakingShape, MakingFinding, IWork, two thresholds, gap; the sheets are in `Engine.Values/Library/process/`); records in `Engine.Contracts`; commands SetBodyStock and SetGrainDirection; the carry in the Translate, Rotate, Hole, Subtract, MakeIndependent and boolean handlers; `DependencyDirectionGateTests.cs`, `DeterminismCallGateTests.cs`, `3DEngine.sln`, one decision text, `docs/diagnostics.md`. Needs 15-0. Proof: M1 to M6, M28, M29; a new JSON sheet in a test answers with no code; a planted project reference makes the gate fail.
3. 15a-2 Plate reader. File `Engine.Core/Queries/PlateReader.cs`. Needs 15a-1. Proof: contours, thickness, volume and cut length of M8; a slanted face, a countersunk hole, a turned body, two lumps, an STL.
4. 15a-3 Flat rules and the query. Files `Engine.Making/FlatRules.cs`, `Engine.Core/Queries/CheckMaking*.cs`, `Engine.Core/Hosting/HandlerCatalog.cs`. Needs 15a-2. Look for the page of the laser thickness range; else leave 'à confirmer'. Proof: M7, M8; below 1 s for 200 holes; cancel works.
5. 15a-4 Cutting DXF. Files `Engine.Core/Export/CutDxfExport.cs`, `Engine.Cli/Cli.cs`, `ExportEndpoint.cs`, `Engine.Api.Http/EngineSurface.cs`, tests, one new ADR for the form of the cutting file. It amends nothing: ADR-0160 stays, and the DXF of a sheet is a drawing. Needs 15a-2. Proof: M9, M12; the same bytes on three systems; open in a free CAD program that is already on the PC, else write 'pas essayé'.
6. 15a-5 Window. Files `3DEngine.App/Ui/DesktopUi.Making.cs`, `ProjectFiles.cs`, the language file, `3DEngine.Android` for the save screen if the phone still has none, `3DEngine.Tests`, `3DEngine.ImageTests`; the common card (row B2.3). Needs 15a-3 and 15a-4. Proof: 9 states on PC, 360 x 640 and 384 x 823; keyboard and finger; 'Comparer' shows three answers for M8; one DXF leaves the phone.
7. 15a-6 Corner relief. File `3DEngine.App/BodyActions.cs`, existing CreateCylinder and Subtract. Needs 15a-5. Proof: M10, M11; undo removes it; the finding turns to bon alone.
8. 15b-1 Boards, stock, movement of wood. Files in `Engine.Contracts`, commands AddStock, SetStock, RemoveStock, `Engine.Making/WoodRules.cs`. Needs 15a-1 and the material sheets of milestone 7. Proof: M5, M16, M17, M18.
9. 15b-2 Wood screws and dowels. Two new kinds of `HardwareRecord`, no new command; the assembly and tool checks read them. Needs 15b-1 and milestone 11. Proof: M25, M26; the metric screws of old projects do not change.
10. 15b-3 Cut list and drill list. Queries, CSV writer, reuse of the PDF writer. Needs 15b-1. Proof: M31 by hand numbers; the areas equal the model.
11. 15b-4 Cut plan. Files `Engine.Making/CutPlan.cs`, query GetCutPlan, its view. Needs 15b-3. Proof: M23, M24, M31; a full search as judge in the tests; the same plan on three systems and on the phone; 1000 random lists with no overlap.
12. 15c-1 Directions and set-ups. File `Engine.Core/Queries/MillingReach.cs` with ExactSweep and PlanarBoolean. Needs 15a-1. Start with the ribbed box, to learn the real cost. Proof: M14, M15; the work limit gives pas vérifié; cancel below 1 s.
13. 15c-2 Milling rules. File `Engine.Making/MillingRules.cs`. Needs 15c-1. Proof: M2, M8, M13; no typed vice gives pas vérifié.
14. 15d-1 Bent sheet reader and flat length. Files `Engine.Core/Queries/BendReader.cs`, `Engine.Making/FlatLength.cs` with its own arc function. Needs 15a-1. Proof: M19, M20, M21; a part with two thicknesses is refused.
15. 15d-2 Bend rules and flat DXF. Files `Engine.Making/BendRules.cs`, `CutDxfExport.cs` with the layer BEND. Needs 15d-1 and 15a-4. Proof: M22; a flat contour that crosses itself is refused; the box of the file equals the calculated length.
16. 15f Many parts. Grouping in CheckMaking and GetCutList, measure with `eng/scenario-run`. Needs 15a-3 and 15b-3. Proof: M30, M31; times for 1, 10, 100 and 1000 modules on PC and phone written in the ledger.
17. 15e Proof of the milestone. Files `Engine.Tests/Scenarios`, `docs/guides`. Needs 15a, 15b, 15f, and 15c and 15d if they passed. Proof: M27 on both devices; planted faults (small hole, thin bridge, sharp corner, grain across, saw forgotten, STL, wrong thickness, long dowel, kerf two times, grain not turned): zero false bon.
18. A0 Place for the air, inside C0. Files `Engine.Mechanics` and both gates. Needs W0. Proof: a wind source of the test project moves a body with no change in C2 and C3; a source with memory gives the same bits after a restore; A9.
19. A0b Line 'Air' and the high estimate. Files `Engine.Mechanics`, the card of C9. Needs C8 and C9. Proof: A1, A13 with its four known shapes; a case where the air changes the answer gives ça dépend.
20. A1 Propeller. File `Engine.Mechanics/Propeller.cs`, its record, a small form. Needs C4, C7, A0. Proof: A2 to A8.
21. A2 Drag of simple shapes. File `Engine.Mechanics/ShapeDrag.cs`, table of 32 rows for each decade. Needs A0. Proof: A9 to A12; the energy never grows in still air.
22. A3 Choice of the full calculation, at the start of the drones. Test project and one decision text. Needs A2. Proof: A14 and A15 with two methods at three cell sizes; then a new sheet for A16 to A18.

# RULES TO CHANGE
- docs/CHARTER.md: no change. A material is not a limit any more (v0.623).
- docs/limits.md, table "Limits that the owner reads again", line "Calculation of air": it stays until the start of the drones. Decision A3 can change it.
- docs/limits.md, "The geometry", operations, a closed list of six: NO change needed. The flat pattern is a calculated result, not a shape operation. Say it in the decision text.
- docs/limits.md, "The rules of construction": a result of a simulation never enters the log. Findings, cut plans and air results follow the same rule.
- docs/adr/0197-the-role-of-a-body-and-the-print-export.md:50-58: the role 'print' means a part to print. Keep the stored word (old projects), but show 'pièce à fabriquer', and let the print export take only parts whose process is a print or is not chosen. A new decision amends item 3.
- docs/adr/0252-the-limits-of-the-print-measures.md:55-58: a gap check with no item passes, and touching pairs are not judged. Milestone 1 corrects it. Milestone 15 must not reuse the old outcome.
- docs/adr/0255-a-screw-as-data.md:63 and Engine.Core/Fasteners/ScrewTable.cs: table of metric machine screws only. A new decision adds the wood screw as another kind, with no change of the old rows.
- docs/adr/0264-the-access-of-a-tool.md:39-44 and Engine.Core/Queries/CheckToolAccessQueryHandler.cs: a body with no exact solid is skipped with no word. The result must name the skipped bodies before milling reuses the method.
- docs/adr/0160-the-dxf-export-of-a-sheet.md and docs/roadmap.md, row P10b: the DXF of a sheet is announced for a laser cutter. It is a drawing with frame and texts, not a cutting file. The new decision says so, and the roadmap row gets a note.
- docs/adr/0207-the-geometry-of-a-motion-in-the-engine-and-its-physics-outside.md, item 1: since v0.623 it says that we write the physics ourselves (Q66). It does not name the air. The decision of row S1.1 names it (Q67).
- CLAUDE.md, section "Determinism rules", rules 1 and 2: stay. The bend turn is stored as cosine and sine, the grain as three numbers. The arc length needs our own function.
- Engine.Tests/Governance/DependencyDirectionGateTests.cs:1219 and :1259: B7.2 adds the project Engine.Making to the lists. Engine.Mechanics must enter the class lists (package C0).
- Engine.Tests/Governance/DeterminismCallGateTests.cs:41-42: add Engine.Mechanics (package C0). Power functions for the ball formula are then forbidden there: use our own.
- Engine.Contracts/Requirements/RequirementRecord.cs:26: units are mm, mm2, mm3, deg, g, N. Do not add m/s or W there; the air values have their own record.
- docs/diagnostics.md: add the new codes of section 4 of the sheet in the same change as their code.
- `docs/design/plan.md`, line "15. Autres fabrications et grands objets", and `docs/design/annex.md` section 11: add the order 15a to 15e, and the sentence that the app sends no command to a machine.

# CHOICES
- Order inside milestone 15: découpe à plat, bois, fraisage, tôle pliée, moulage later. Recommended: this order, because the first one is small and useful at once.
- No machine control and no tool path for now. Recommended: yes, until he owns a machine and names it.
- The cutting file keeps the drawn size; the workshop corrects the width of the beam. Recommended: yes; the option 'Je découpe moi-même' exists, off by default.
- Words shown: 'Faisable ?' and 'Le jeu tient ?' for the two answers; 'pièce à fabriquer' in place of 'pièce à imprimer'. Recommended: these words.
- A wood screw too near an edge gives 'ça dépend', never 'refusé'. Recommended: yes, the table is for buildings.
- Starting sheets: one laser shop, one router, one 3-axis milling guide, one birch panel, beech and C24 spruce. Recommended: these, each marked 'exemple, à remplacer par ton atelier'.
- Climate proposed for wood: 'Intérieur chauffé', 6 to 12 % humidity of the wood, to confirm with one tap. Recommended: this one.
- The cut plan asks for the width of the saw and gives no hidden value. Recommended: yes.
- Line 'Air' always visible in a result of movement. Recommended: yes, short and grey, with its word.
- Proposed method for the full calculation of air: slices for a propeller, then our own lattice Boltzmann on the PC. Decided only at the start of the drones, after a trial of two methods. A judge program for air needs his yes at that time.

# SOURCES
- No code for wood, laser, milling, bending or air in Engine.*: repository search at d617d28f: read
- The present DXF is a drawing of a sheet (release 12, mm header, frame, text and view layers): Engine.Core/Export/DxfExport.cs:9, :56, :62, :168-174: read
- True curves of round faces: Engine.Core/Features/KernelProjection.cs:399; Engine.Core/Drawing/ViewEdges.cs:140; Engine.Core/Export/StepRings.cs: read
- Convex prism only: Engine.Core/Queries/PrismPassage.cs:23-48: read
- Tool cylinder and skipped bodies: Engine.Core/Queries/CheckToolAccessQueryHandler.cs; docs/adr/0264: read
- Reference rule of Engine.Core and class list: Engine.Tests/Governance/DependencyDirectionGateTests.cs:1219, :1259; Engine.Tests/Governance/DeterminismCallGateTests.cs:41-42: read
- The limits on air, on the geometry and on results: docs/limits.md at v0.624: read
- Milestone 15 test, two tables, wood row counts humidity: `plan.md`, line "15. Autres fabrications et grands objets", and section « Les normes qui existent »: read. Gap ranges, words, general force record, Q67: `annex.md` sections 0, 2, 5, 11, 12: read. The annex says that most ISO cells still need a check
- IT values (IT8 0.046, IT9 0.074, IT14 0.74 for 50 to 80 mm): saved public table of ISO 286 (French PDF): read
- Milling guide (radius, depth 4 x, 30:1, walls, holes, 0.1 mm typical): https://www.hubs.com/knowledge-base/how-design-parts-cnc-machining/: extract
- Relief circle through the corner: hubs article on sharp corners: search result only; the formula R/√2 and the area: calculated
- Laser, router, water jet limits and file rules: https://sendcutsend.com/guidelines/sheet-cutting: extract. Bridge of 50 %: search result only
- Kerf 0.18 to 0.25 mm and edge slope 1 to 2 degrees: Pololu page: search result only
- Bend formula and table: https://sendcutsend.com/bending-calculator/ and https://sendcutsend.com/guidelines/bending: extract; 17 rows calculated again
- Birch panel thickness limits: Riga Ply data sheet (PDF): read
- Wood shrinkage formula 3-4, beech 5.5 / 11.9 %, Sitka spruce 4.3 / 7.5 %, along 0.1 to 0.2 %, spread 15 %: Wood Handbook, chapter 3, US Forest Products Laboratory (PDF): read
- Wood humidity 6 % at 30 % air humidity, 9 to 10 % at 50 %, 12 to 13 % at 70 %: Oregon State University extension: search result only
- Distances of nails and screws, pilot 0.8d, end grain: Design of timber structures, volume 2, Eurocode 5 guide hosted by the University of Galway, tables 10.2 and 10.6, section 10.6.1: read
- Wood cutting precision: CNC 0.2 mm and industry 1 mm (Plyco pages; the 1 mm: extract, the 0.2 mm: search result only); table saw 0.25 and rail saw 0.5 mm: forum, search result only
- Dowels of 6, 8, 10 mm, 30 mm long for boards of 12 to 14 mm: Wolfcraft page: search result only. DIN 68150-1 not read (paid)
- Packing methods: Jylänki, A Thousand Ways to Pack the Bin; code in the public domain (github.com/juj/RectangleBinPack): extract. No code copied
- Cut plan of 16 and 12 parts: calculated with two programs
- Propeller 10 x 4.7 at rest and in movement: UIUC propeller site, https://m-selig.ae.illinois.edu/props/volume-1/data/apcsf_10x4.7_static_kt0835.txt and file at 4014 rpm: read. No licence stated, a citation is asked: do not ship the database
- Maker tables of APC are calculated, not measured: APC site: extract
- Ideal thrust and power: NASA Glenn propeller page: extract; numbers calculated
- Copies of one small propeller differ from their mean by 2.5 to 2.7 %: search result only
- Ball formula: Morrison 2016, Michigan Technological University (PDF): read; the three powers were garbled. They match a 2013 exam sheet of the same author in a search result, but that sheet prints 236,000 in one place where 263,000 is expected
- Shape table (disc 1.17, cube 1.07, square bar 2.1, cylinder 1.2, above Re 10^4): volupe.com, which cites White, Fluid Mechanics, tables 7.2 and 7.3: extract, second hand. Flat plate 1.28: NASA Glenn: extract
- Force record with body, point, force and moment: Drake documentation: extract. Air forces with no memory, quadratic drag and derivatives: https://mujoco.readthedocs.io/en/stable/computation/fluid.html (Apache-2.0): extract
- Thrust, side drag and torque of a rotor in a robot simulator: RotorS source file gazebo_motor_model.cpp (Apache-2.0): extract
- Cylinder case Re 20 and Re 100: featflow DFG benchmark pages, TU Dortmund: extract
- Moving lid Re 100: transcription of Ghia 1982 in a public gist: extract, second hand
- Ball at Re 3700, 94.6 million and 20.7 billion cells: https://arxiv.org/pdf/1608.06915: read
- Slices 15 to 20 % above a finer calculation: Bergmann 2022: search result only (page refused)
- SU2 LGPL 2.1 and OpenLB GPL 2: search result only. OpenFOAM GPL: search result only
- All numbers of the cases: Node scripts m15.js, m15b.js, m15c.js, cut.js in planning folder work/m15/: calculated

# VERIFIED BY THE CHECKER
- Calculated again with my own scripts (chk1.js to chk4.js in planning folder work/m15/): gaps M1 to M6, M8, M9, M10, M11, M13, M15 to M17, M19 to M22; the cut plan M23 by a full search (20, 16, 12, bound 19); the areas of M24 and M31.
- Calculated again, air: A1 to A7, A9 to A15, the memory of A17, the hover speed 5275.90 rpm and 177.45 W of A6, the order 2 and order 4 steps of A10. The zero of A5 (10.92 m/s) and the plan of M24 are by hand.
- Tried by script: the new high estimate of the air against a ball from Re 0.01 to 10^6, a thin plate along the wind, a square plate across it and a long cylinder. It stayed above all of them. This is a trial on known shapes, not a proof for each shape.
- Counted by hand or by reason only: M14 (set-ups), M12 (content of the file), M18, M25, M26, A8. Not run: M27 to M30, which need the code.
- Repository lines opened at d617d28f: DxfExport.cs, StepExport.cs, KernelProjection.cs, ViewEdges.cs, PrismPassage.cs, ExactSweep.cs, CheckToolAccessQueryHandler.cs, ISplitQueryHandler.cs, both gates, the Rotate, Translate, Hole, Subtract, MakeIndependent and boolean handlers, BodyRecord.cs, ScrewRecord.cs, ScrewTable.cs, RequirementRecord.cs, Cli.cs, EngineSurface.cs, ProjectFiles.cs, NativeThreeDEngine.cs, PhoneFiles.cs, BookcaseModuleCase.cs, CHARTER.md, roadmap.md:1170, and the ADRs named in the sheet.
- Files opened again: the text of the Wood Handbook ch. 3 (formula, beech, spruce, spread, table 3-4) and of the Eurocode 5 guide (table 10.2).
- Web pages opened again as extracts: the shop pages for sheet cutting, bending, bend table, tolerances, router and water jet; the CNC guide; the UIUC propeller files; both featflow benchmark pages; the ball formula in a second text.
- Search results only, page not opened: kerf 0.18 to 0.25 mm, the shop corrects the kerf, plywood 0.15 %, saw accuracy 0.1 mm, propeller spread 2.7 %, licences of OpenFOAM, SU2 and OpenLB.
- Not opened again, from the draft: Riga Ply, ISO 286 table, APC, NASA Glenn, volupe.com, Ghia 1982, arXiv 1608.06915, Jylänki, Drake, MuJoCo, RotorS.
- Nothing was built, and no engine code or repository file was changed. The save screen on the phone was not tried on a device.