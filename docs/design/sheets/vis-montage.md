# Milestone 11 and the assembly simulator

Units: mm, N, MPa. "Repository" = `main` at d617d28f (v0.622), read and not run. **[HIS]** = answer of the owner. **[R]** = decided by an agent, reversible, with its reason. Nothing is built. Code starts only after his "feu vert".

## 0. Place

| Before this milestone | What it must give |
|---|---|
| Milestone 1 | the known false "bon" become "pas vérifié" |
| Milestone 2 | functions of faces and gaps |
| Milestone 5 | 5a speed, 5b slide, 5c bar formula, small material record and clip, 5d pin, 5e lid held by a clip |
| Milestone 7 | material and process sheets, "bloquer la rotation", one STL for each part |

Milestone 11 has three parts:
- **11A** real bought parts, holes, hold, list to buy.
- **11B** true order of assembly.
- **11C** play it, instructions.

11A comes first: a screw that is not a real volume cannot be a step. The robot arm (section 11) comes later. The answers Q71 to Q74 are all yes, so an agent adds optional data to the saved files alone, with one decision text (ADR) in the same commit.

## 1. What the person gets

- 11A: he chooses a real part. One action makes the holes in both parts. The app says if it holds, with which length, and gives the list to buy.
- 11B: three questions. "Est-ce que ça se monte ?", "Est-ce pénible ?", "Qu'est-ce qui tombe si je le retourne ?". Each answer names the part, the step and the reason.
- 11C: he plays the assembly forward and back, and prints or shares the instructions.

End test: the clamp is assembled with its instructions only. The app gives its answer without this test.

## 2. The whole tool, then its order

**F (first).** Screws ISO 4762, 7380-1, 10642, 4017; nuts 4032; washers 7089; pins 2338; inserts M2 to M6; thread-forming screws 3 and 4; bearings 608, 623, 624, 625, 626; hexagon keys 2936; a sheet written by the person. Fix two parts: direct, captured nut, insert, through. Hold low and high. List to buy with missing pieces. Base; groups found by the app or given; order inside a group. Straight moves: six ways, then faces, edges, holes, oblique. Two moves found by the app. Any path drawn by the person is checked.

**L (later, still in milestone 11).** Bearing seat with two shoulders. Pin hole pressed or sliding. Turn, screw movement, clip and press as steps. What falls. Room for key, spanner, driver and hand. Effort. Player, exploded view, pages. Project file with its STL files.

**X (after).** Three moves or more found alone. Wear, creep, vibration. Glued, welded or soldered steps: named "pas vérifié". Robot arm on the screen.

A tool that serves only the clamp or only box 1 is refused in review.

## 3. Words

| Word | Meaning |
|---|---|
| bon | calculated for the worst case, nothing skipped |
| refusé | a proof, or a typed value or a named rule is not met. "No path found" is never a proof |
| ça dépend | the low and the high value give two answers; the card names the value that decides |
| pas vérifié | the card names what is missing |
| périmé | an input changed; the old answer stays in grey |

Effort is a second answer: facile, pénible with reasons, ça dépend, pas vérifié. It never changes the first answer. The whole takes the worst step, in the order refusé, pas vérifié, ça dépend, bon.

Before "pas vérifié", the developer must try a low and a high value. Wear, creep, vibration and a real accident go in the line « Pas compté » (`screens.md` 2.4). They are "pas vérifié" only when the person asks about them.

## 4. Data

Each new field is optional. One ADR for each commit that changes `Design.Contracts`.

### 4.1 Sheets

One small JSON file for each family, in `Design.Values/Library/fastener/` and `Design.Values/Library/tool/`. [R: JSON, so another program and the person can add one.]

Header: the fields of `DataSheetRecord` (`registry.md` 3.3): id, family, standard, edition, readOn, link, licence. Each value has min, max and one of the states of `registry.md` 3.1. In this section:
- `standard`: read in the standard or its free sample, or two independent tables that agree ("two tables" is written beside it);
- `sheet`: read on the sheet of the maker;
- `unconfirmed`: one table or memory. If it decides an answer, the answer is "pas vérifié". An unconfirmed value decides when the word would change without it;
- `chosen`: calculated by the project with a reason, on the safe side.

Rules: type facts by hand. Copy no text and no drawing of a standard. Import no whole table. The reader checks min ≤ max, corners ≥ 1.10 x smallest flats, head > shank, lengths rising. It refuses a bad sheet with its line.

**ISO 4762 (`standard`, sample of 2004)**

| | head smooth / knurled max | head min | bearing face min | head height max | key | key depth min | pitch |
|---|---|---|---|---|---|---|---|
| M3 | 5.50 / 5.68 | 5.32 | 5.07 | 3 | 2.5 | 1.3 | 0.5 |
| M4 | 7.00 / 7.22 | 6.78 | 6.53 | 4 | 3 | 2 | 0.7 |
| M5 | 8.50 / 8.72 | 8.28 | 8.03 | 5 | 4 | 2.5 | 0.8 |
| M6 | 10.00 / 10.22 | 9.78 | 9.38 | 6 | 5 | 3 | 1 |

Length limits (`standard`): 6: 5.76–6.24; 8: 7.71–8.29; 10: 9.71–10.29; 12: 11.65–12.35; 16: 15.65–16.35; 20: 19.58–20.42; 25: 24.58–25.42; 30: 29.58–30.42; 35: 34.5–35.5; 40: 39.5–40.5; 45: 44.5–45.5; 50: 49.5–50.5; 55: 54.4–55.6; 60: 59.4–60.6. The sheet lists only these lengths; `ScrewTable` accepts any length today.

**ISO 4032 (`standard`, sample of 1999)**

| | flats max / min | corners min | height max / min | bearing face min |
|---|---|---|---|---|
| M3 | 5.50 / 5.32 | 6.01 | 2.4 / 2.15 | 4.6 |
| M4 | 7.00 / 6.78 | 7.66 | 3.2 / 2.9 | 5.9 |
| M5 | 8.00 / 7.78 | 8.79 | 4.7 / 4.4 | 6.9 |
| M6 | 10.00 / 9.78 | 11.05 | 5.2 / 4.9 | 8.9 |

**ISO 2936 keys (`standard`, sample of 2001)**, short / long arm, at most: 2: 18 / 52; 2.5: 20.5 / 58.5; 3: 23 / 66; 4: 29 / 74; 5: 33 / 85.

**ISO 7089 washers (`standard`, two tables)**, hole / outside / thickness: M3 3.2 / 7 / 0.55; M4 4.3 / 9 / 0.9; M5 5.3 / 10 / 1.1; M6 6.4 / 12 / 1.8. Smallest outside 6.64, 8.64, 9.64, 11.57: `unconfirmed` (calculated with IT14).

**ISO 273 clearance holes (`standard`, two tables)**, fine / medium / coarse: M3 3.2 / 3.4 / 3.6; M4 4.3 / 4.5 / 4.8; M5 5.3 / 5.5 / 5.8; M6 6.4 / 6.6 / 7.

**ISO 7380-1 heads (`standard`, two tables, one is `ScrewTable.cs`)**: 5.7 x 1.65; 7.6 x 2.2; 9.5 x 2.75; 10.5 x 3.3. Key / depth (`standard`, ISO 7380-1:2022 read): 2 / 1.04; 2.5 / 1.3; 3 / 1.56; 4 / 2.08.

**ISO 10642**: the seat uses the theoretical head of `ScrewTable.cs` (6.72, 8.96, 11.2, 13.44), which is larger than the real head, so the seat is safe. Key / smallest depth (`unconfirmed`, one table, edition 2020; the edition of 2013 gives 1.5 and 1.9): 2 / 1.1; 2.5 / 1.4; 3 / 1.75; 4 / 2.2.

**ISO 4017**, flats and head height: M3 5.5, 2.2; M4 7, 3; M5 8, 3.74; M6 10, 4.24 (`unconfirmed`, one open table).

**Thread-forming screws (`sheet`)**: size 3: head 5.6 x 2.1, core 1.66, drive TX10, depth 1 to 1.3. Size 4: head 7.5 x 2.6, core 2.17, drive TX20, depth 1.25 to 1.7. The sheet gives the largest head only. **Smallest head: 5.30 for size 3 and 7.14 for size 4**, calculated with IT14, state `chosen`, reason "largest size less IT14". The hold uses the smallest head. The sheet gives no pitch and no length limits. [R: use the wide limits ±0.75 up to 10 and ±0.9 up to 18, so a "bon" stays true. Leave the pitch empty.]

**Inserts.** No common rule exists: an insert always has a maker and a model. ruthex RX, long model (`sheet`), hole / wall min / length: M3 4.0 / 1.6 / 5.7; M4 5.6 / 2.1 / 8.1; M5 6.4 / 2.6 / 9.5; M6 8.0 / 3.3 / 12.7. Albany County, M3 to M6 (`sheet`): holes 4.0, 5.3, 6.4, 7.6; walls 0.95, 1.25, 1.45, 1.55. An insert with no model: "pas vérifié".

**Bearings**, bore x outside x width (`sheet`): 608 8 x 22 x 7; 623 3 x 10 x 4; 624 4 x 13 x 5; 625 5 x 16 x 5; 626 6 x 19 x 6.

**ISO 2338 pins (`standard`, sample of 1997)**: diameter m6 or h8. Chamfer 0.5, 0.63, 0.8, 1.2, 1.6, 2, 2.5 for 3, 4, 5, 6, 8, 10, 12. Length ±0.25 up to 10, ±0.5 up to 50, ±0.75 up to 200. Limits of m6: `faits-a-confirmer` 3.1, row 23.

### 4.2 HardwareRecord (`Design.Contracts/Fasteners/HardwareRecord.cs`)

Id; Kind (screw, nut, washer, insert, pin, bearing; row B15.8 adds `wood-screw` and `dowel`); SheetId; Size; Length (optional); BodyId; Hole and Seat (`DatumReference`, as in `ScrewRecord`); Offset along the axis; TurnX, TurnY, TurnZ (the direction of one hexagon corner in the frame of the body, never an angle); Flip.

- BodyId is the identity of the first body of its chain (`BodyRecord.Origin`), as ADR-0255 item 1 does for a screw. So a later cut keeps the hardware.
- The place is calculated at each read from the faces. The hardware moves with its body: the clamp screw moves with its knob.
- The Document holds each used sheet once: `DataSheetRecord` (`registry.md` 3.3), named by `SheetId`. The record keeps the hash (SHA-256) of its text. An update of the app never changes an old project. RemoveHardware leaves the sheet; only the Undo of the step that brought it removes it.
- Hardware stays data with a calculated volume, with no body [HIS, Q5 A of 2026-12-18].
- `ScrewRecord` and AddScrew stay for old files. The new queries read both.
- New role `bought` in `BodyRecord.Roles`: a motor or a magnet drawn by the person. It is not printed and it is counted.

### 4.3 FasteningRecord

Id; Hold (direct, nut, insert, through); HeadBodyId; HoldBodyId; HardwareIds; CutIds; AskedN (optional); Stays (short or months); OpenedOften; values typed by the person.

### 4.4 AssemblyPlanRecord

Id; BaseBodyId; BaseBy; ordered Steps. A step has Id, BodyIds, HardwareIds, Segments, JointValues, Down (direction), ToolSheet (optional), Note, By (person, app, assistant). A segment is:
- `move`: direction and distance;
- `turn`: axis point, axis direction, quaternion;
- `screw`: axis, pitch, length.

Answers never enter the log. Each answer has a stamp: the hash of shapes, places, hardware, joints, plan, material and process. Another stamp = périmé.

### 4.5 On the device only

Tools that he owns; width of the hand (default 91); speed of the player; place of the card.

### 4.6 "Projet complet"

One file with the document and `assets/<sha256>`. [R] It is a ZIP file with no compression, names in order, one fixed date. The own writer of row B7.6 makes it, because the .NET writer can record the operating system and change the bytes. The .NET reader opens it. The phone shares this file when the project has an STL file.

**Rules for opening.** The file can come from another person, so nothing in it is trusted.

1. Only the method "stored" (0) is read. An entry with compression, a password or two parts is refused.
2. At most 1000 entries. Names: exactly one document, and `assets/` with 64 small hexadecimal digits. Each other name is refused, also `..`, a full path and `\`. Two equal names are refused, also when only the capitals differ.
3. Limits: 64 MiB for the document, 16 MiB for an asset (ADR-0044 item 6), 256 MiB for all [R]. **The app counts the bytes that it reads.** It does not believe the sizes that the file writes about itself. It stops at the limit.
4. The hash of each asset is calculated again and must be equal to its name.
5. The app reads the file two times. The first time it checks all and keeps nothing but the document. The second time it reads each asset again, checks its hash again and writes it into the project folder. So a refused file leaves no file there and does not change the open project. The phone first copies the shared file into the cache folder of the app, with the same limit for all, and removes it after.

## 5. Commands and queries

**Commands.** AddHardware, SetHardware, RemoveHardware. CutForHardware, SetCutForHardware. AddFastening, SetFastening, RemoveFastening. AddAssemblyPlan, SetAssemblyPlan, SetAssemblyStep, RemoveAssemblyPlan. SetBodyRole accepts `bought`.

**A fixing is a group of steps, not one large command.** [R] Order: CutForHardware on the head part, CutForHardware on the holding part, one AddHardware for each piece, AddFastening (record only). `DocumentSession.ApplyGroup` applies all or none, and one Undo reverses all (ADR-0188 items 3 and 5). Reason: a command that consumes two bodies and makes two would break the present code. `CommandBus.cs:424-431` gives each new body the origin of the first consumed body, and `KernelProjection.End` gives one result for each consuming command.

- CutForHardware works as `Hole` does (`Design.Core/Commands/HoleCommandHandler.cs`): one body in, one body out, name, place and role kept. Its form is a list of coaxial steps, each round or hexagonal, with a diameter or flats, a start and an end. So one command makes clearance, head seat, nut pocket, insert hole and bearing seat.
- A nut pocket that opens on the side is the same form plus a straight slot.
- SetCutForHardware rebuilds in the way of SetBoxSize (`Design.Core/Commands/PrimitiveSize.cs`, `Regeneration.Run`). A rebuild that fails keeps the last good shape, shows the fault and gives "pas vérifié".
- When the Document does not have the sheet, the same group starts with one `AddDataSheet` (at most 64 KiB, `registry.md` section 1 item 4). AddHardware then names it by `SheetId`. It never carries the text of a sheet.

**Queries.** GetLibrary, GetHardware, GetFastenings, GetShoppingList. CheckScrews gains engagementLow, engagementHigh, needed, rule, holdLowN, holdHighN, weakest, askedN, safeTorque, skipped. CheckAssemblyOrder keeps complete, steps and stuck, and gains verdict, base, baseBy, groups, segments, poseMoves, leastGap, freeWidth, effort, reasons, tool, proof (closedCavity, enclosed, none), notVerified, stamp. `complete` becomes false when a group holds a stuck part: this is a new meaning, so its ADR says it. CheckAssemblyPlan checks a given plan with no search. CheckToolAccess gains the tool sheet, the step, the free sector and the obstacle. CheckFalls is new. Update `Design.Tests/Queries/QueryResultShapeTests.cs`.

**Codes** to register in `docs/diagnostics.md`: E-HARDWARE-ID-IN-USE, -NOT-FOUND, -INVALID; E-CUT-INVALID, E-CUT-NOT-FOUND; E-FASTENING-ID-IN-USE, -NOT-FOUND, -INVALID; E-PLAN-ID-IN-USE, -NOT-FOUND, -INVALID; E-CHECK-TOOL-INVALID. A bad sheet gives the codes `E-DATA-...` of row B2.1. The prefix E-SHEET is taken by the drawing sheet.

## 6. Calculation

### 6.1 Holes

- Clearance and head seat = the function "entrer facilement", with the LARGEST head. An M4 seat must be larger than 7.22 after the making.
- Nut pocket, flats = largest nut + the middle of the range H11/c11: M3 5.645, M4 7.17, M5 8.17, M6 10.17. After the making, the smallest pocket must exceed the largest flats, and the largest pocket must stay under the smallest corners. The M6 nut can turn by 1.73 to 6.98 degrees in it. Depth = nut height max + gap. It opens inside or on the side.
- Direct screw, rule of the maker: hole 0.70 to 0.85 d; boss at least 2 d; engagement at least 2 d; counterbore 1.05 d wide and 0.4 d deep, not counted as engagement; 0.6 d free under the tip. For PC: boss 2.5 d, engagement 2.2 d. Size 3 default: hole 2.4, boss 6, engagement 6. PLA and PETG are not in the maker table, so the card says "règle du fabricant pour d'autres plastiques".
- A metric screw straight in plastic uses the same hold formula and also needs 2 d. The app first proposes a screw for plastic, a nut or an insert.
- Insert M3: hole 4.0, boss 7.2, depth = length + 1 [R: place for the melted plastic]. M4: boss 9.8.
- Bearing 608: shaft shoulder 10 to 10.5 bon; 10.5 to 12.1 "ça dépend du fabricant"; above 12.1 refusé, it rubs the outer ring; under 10 refusé. Housing shoulder at most 20. Corner radius at most 0.3.

### 6.2 Length

Use the limits of the length, not its name. Engagement = length − part under the head − washer − counterbore. Propose the shortest length that is good at both limits. With a nut, the tip must pass it by one pitch [R: the first turn is not full]. Needed = the typed value; if none, 2 d in plastic, or the full nut or insert.

Example, screw 3, lid 3, counterbore 1.2, hole 12.4 deep, 6 asked:

| Name | Engagement, wide limits | Answer |
|---|---|---|
| 8 | 3.05 to 4.55 | refusé |
| 10 | 5.05 to 6.55 | ça dépend de la longueur réelle, not proposed |
| 12 | 6.90 to 8.70, 2.5 free | bon |
| 16 | the tip can reach 13.9 | refusé, it can touch the bottom |

### 6.3 Hold

Low = the smallest of all modes. High = the smallest of the modes that free the screw, so without "the head sinks".

| Mode | Area |
|---|---|
| Thread or insert shear | π d L |
| Boss torn across | π/4 (boss² − hole²) |
| Lid pulled through | π x head or washer x lid thickness |
| Nut punched out | π x bearing face x solid thickness |
| Head, washer or nut sinks | π/4 (face² − hole²), low value only |
| Metal screw | its section x 400 MPa, low value only |

- Shear factor: low 0.45, high 1/√3. Published factors 0.489, 0.501 and 0.548; 0.45 is 8 % under the lowest.
- PLA: low 28 x 0.66 = 18.48 MPa, high 39 MPa. 28 = 31 − 3, 39 = 35 + 4 (maker sheet). 0.66: published printed ABS parts broke 34 % under the calculation. When the print direction is known: across the layers 28 to 34, along them 31 to 39, with the same 0.66 on the low value.
- Only solid plastic counts in the low value: walls and skins. The filling counts 0 in the low value and 1 in the high value.
- Asked force ≤ low: bon. Above high: refusé. Between: ça dépend. With no asked force: show both numbers.
- Say always "calculé, pas mesuré", for a short load at room temperature. A load that stays for months: pas vérifié, no value was found.

| Case | Low | High | Weakest at the low value |
|---|---|---|---|
| Screw 3, 6 in, hole 2.4, boss 6, lid 3, washer 7 | 438.9 | 926.3 | boss |
| The same, no washer | 239.9 | 926.3 | the head sinks: "mets une rondelle" |
| Screw 4, 8 in, hole 3.2, boss 8, lid 3, washer 9 | 677.2 | 1646.7 | lid (boss at the high value) |
| Clamp nut M6, 14 solid, hole 6.4 | 555 | — | the nut sinks; punch only from 3255 |
| Clamp nut, skin of 0.8 only | 186 | — | punch |

- Washer: its smallest outside is `unconfirmed` (`faits-a-confirmer` 3.1, row 24). Without it, the low value is the one of the head alone: 239.9 for the screw 3, and 446.0 for the screw 4 (head 7.14, lid hole 4.5). So a force between this value and the low value of the table gives "pas vérifié", never "bon". It gives "bon" when row 24 is confirmed, or when the person types the smallest outside. The high values use the largest outside, which is `standard`, so "refusé" does not change.
- Insert: maker value; if none, the published range of the same size (301 to 1080 N for M4 in PLA+) gives "ça dépend"; never "bon" from it.
- Safe torque = low hold x pitch / 2π, only for a nut or an insert, and only in "Détail". Clamp M6: 0.08 N·m. Above it the answer depends on friction.

### 6.4 Order

Block `Design.AssemblyPlanning` [R: name]. It references `Design.Kernel` for exact fractions and `Design.Values` for the states of a value, and nothing else (`registry.md` section 2). It receives the answers of a pair through the interface `IPairMotion` (stop, free intervals, turn stop, distance). `Design.Core` implements it with `ExactSweep`, `PrismPassage` and the travel check. The handler stays in `Design.Core/Queries/`.

1. Take apart, then read in reverse. Judge clip, press, thread and glue as an insertion.
2. Base: declared by the person, else proposed with "proposé par l'app" (largest volume; a tie goes to the first in the log). It never moves.
3. For each direction, make a graph "i is stopped by j". Find its strong components (Tarjan, order of the log), then close each set. Try single parts first, then the smallest set.
4. Solve the inside of the set alone, then the rest. A group of the person also gets an order inside, and a reason to hold together: screw, clip, press, hinge, or "à tenir à la main", which counts hands.
5. No return in the search is necessary for straight moves when each step may choose its joint positions: fewer parts never block more.
6. At most 64 directions [R]. If the limit is reached, the answer is pas vérifié.
7. Joint positions: the drawn one first, then both ends of the joint. The movement of the joint between two steps is checked with the parts present at that moment. If it fails, try the next position.
8. Fast rules: `PrismPassage`, and "round in round" (two design cylinders on one axis, the smaller inside the larger). Equal radii = zero gap.

### 6.5 Movements

- **Straight**: any exact direction. `ExactSweep` already accepts one; only its caller has six.
- **Two moves**: move by t along n1, then leave along n2. For each pair of polygons, the values of t where contact along n2 starts or ends are the ends of a small exact linear problem. Between two such values, test the middle with the present `Stop` along n2. Take the first free interval wider than zero, use its middle, and store its width. Clamp nut: free from 6 to 35.8.
- **Turn**: the cells of row B5.11 (`TravelCells.cs`, method in `annex.md` 9, "Travel of a hinge"), with the parts that are present at this step. At the limit of the cells the step is "pas vérifié", with the range that is done. The app itself tries only a turn about the axis of a round face, a hardware or a pivot that both parts share, followed by one straight move. The person draws each other turn.
- **Screw movement**: slide of the round volume. Turns = length / pitch. Overlap is excused only in the thread ring. One side turns and the other is blocked.
- **By hand**: any number of segments, each checked.

### 6.6 Zero gap

Collect the unit normals of the faces that slide in contact. If a positive combination of them is zero, the part is pinched. Floor only: free. Floor and one wall: free. Lid 63.20 in 63.20: pinched. Three faces at 120 degrees: pinched. A function asks for a gap: refusé. No function: pas vérifié, "jeu nul: choisis une fonction". A declared press, thread or clip is excused at its place only.

### 6.7 Proof of "refusé"

1. Closed cavity: the free space around the part has no way out and is smaller than the part needs.
2. Small movements. For each corner p, wall normal n and gap g: n·(t + ω × p) ≤ g + |p| W²/2, with W² = 3Θ². Solve the twelve largest movements (exact simplex, Bland's rule). All strictly inside the test box: enclosed.
   - Test box: for each axis, T = m x the largest gap of that axis, with m = 1.1, 1.25, 1.5, 2.5, 5. Θ = 2 x the smallest T / largest |p|, then a half and a double of it.
   - A wall counts only if it is solid in the whole reachable place of the point. Per axis this place is T + Θ x (sum of the other two |p|) + |p| W²/2. Make this box, cut it at the wall plane, and subtract the obstacle with `PlanarBoolean.Subtract`. The result must be empty.
   - Take the wall plane from the polygon itself. Do not calculate it as p + g: rounding leaves a thin slice and the proof fails.
   - A round part ignores its own turn and uses its true radius.
3. Else pas vérifié, with the first obstacle in each direction.

Limit: the play along an axis must be smaller than the wall behind it. Box 1 with a closed front is proved up to 1.0 mm of play and not at 1.5 mm. A nut laid in during a print pause is not calculated, and the card says it.

### 6.8 Worst case

First the largest part in the smallest hole. Also the smallest part when a contact changes. All good: bon. Some good: ça dépend du jeu. None: refusé with a proof, else pas vérifié.

### 6.9 STL files

Triangles with the present box tree, margin 0.01. Under the margin, an open file, or a file not checked: a line in `notVerified`. No "bon" while this list has a line.

### 6.10 Tool and hand

- A tool is a stepped round volume. It must first fit the head. It is tested at its own step, with only the parts present then.
- Room above a head = arm − socket depth. M4: 21 short, 64 long. M6: 30 and 82.
- Free sector for a key: at least 60 degrees. For a spanner: 30 when it is turned over.
- Sector = 360 − 2 acos(w/R). Compare cosines; never call acos.
- Finger 32, closed hand 95 x 125, two fingers = object + 50. Too small changes the effort only, never the first answer.

### 6.11 Weight, and what falls

- It slides when tan θ > friction (PLA on PLA 0.12 to 0.38: 6.84 and 20.81 degrees). It tips when its centre is outside the support. Between low and high: ça dépend. The result adds hands; it never says impossible.
- Hands of a step = parts held + part that enters + tool.
- **CheckFalls**: put each of the six sides down in turn. A part with a free way down and no hold falls. A clip holds when its lowest push is at least 1.2 times the weight. Box 1 printed full: at least 0.498 N for 0.184 N, so the lid stays. Filling not known: 0.188 N, ça dépend. The number comes from CheckCatch. Without the catch it falls. Clamp, open and turned over: the pad falls from the tip.

### 6.12 "Pénible"

No total score. A list of counted reasons:
- push above 45 N (mean that people accepted for a repeated push of the index: 44.9); above 82 N "ça dépend de la personne" (mean largest push of the women tested: 81.6);
- three hands or more; the object is turned over; a hidden place; a change of tool;
- more than 40 gestures [taste]. Gestures = turns x gestures for one turn: 2 for a knob or a driver, 360 / usable sector rounded up for a key, 12 for a spanner turned over. 40 = 20 turns by hand.

### 6.13 Clip and press

- Clip and catch: call the functions of `Design.Mechanics` (row S1.3). The side arms of box 1 use the law of objects.md section 3.3. A clip on a thick wall uses the clip law of `resistance`. There is no own formula here. The planning block does not reference `Design.Mechanics`: `Design.Core` (`CheckAssemblyOrderQueryHandler.cs`) calls it and gives the push, the bend and the hold to the block through `IPairMotion`. Overlap is excused only at the bump and only up to the calculated bend. Box 1: hold at least 0.498 N printed full and 0.188 N with a filling that is not known, opening at most 12.41 N, stretch at most 0.453 % (objects.md section 3).
- Press: p = δE / (d (k + ν)), F = μ p π d L. Pin 3 in a ring of 8, 8 long, tightness 0 to 0.012: 0 to 196.5 N, "ça dépend du serrage obtenu". The friction of steel on PLA was not found; the PLA on PLA range is used and shown as an assumption.

## 7. Screens

Use the frozen mock-up and screens.md section 2.2 for the place of each tool. The card is near the part. He moves it, or docks it at the right or at the bottom [HIS]. It never hides the part that it names. Test at 360 x 640. French first, texts outside the code. Corrections only on demand [HIS].

- "Fixer": two parts, one place, three ways, the hold, "Créer".
- "Catalogue": search, family, size, length, source.
- "Liste d'achat": copy, CSV, print, share.
- "Montage": previous, play, next. On the phone the same buttons, or a tap on the rail: a swipe turns the view (`screens.md` C33).
- "Notice": one step for one picture, A4 PDF.
- Player: only checked movements. A movement not checked is dashed. The exploded view uses the same directions.

| State | Text |
|---|---|
| Nothing chosen | Choisis deux pièces à fixer. |
| Empty list | Rien à acheter pour l'instant. |
| One part | Il faut au moins deux pièces pour un ordre de montage. |
| After 1 s | « Calcul 2 sur 7. » + Arrêter (`screens.md` 2.5) |
| After 10 s | « Le calcul continue. Tu peux dessiner. » + Arrêter |
| Stopped | Calcul arrêté. Aucune réponse. |
| Fault | Le calcul a échoué sur {pièce}. Ton projet n'a pas changé. |
| Changed | Périmé: {pièce} a changé. + Recalculer |
| Limit | Pas vérifié: trop de formes à comparer ({n} sur {limite}). |
| Good | Ça se monte, en {n} étapes. |
| Easy | Facile à monter. |
| Hard | Pénible à l'étape {n}: {raison}. |
| No path | Pas vérifié: aucun chemin trouvé pour {pièce}. Trace-le, ou change la forme. |
| Proof | Refusé: {pièce} est enfermée par {autre}. |
| Zero gap | Jeu nul entre {a} et {b}: choisis une fonction. |
| Group | Assemble {a} et {b} d'abord, puis pose l'ensemble. |
| Joint | Ouvre d'abord {liaison} à {x} mm. |
| Hidden screw | Mets la vis d'abord: {pièce} la cachera. |
| Short | La vis prend sur {x} mm: il faut {y} mm. |
| Long | La vis touche le fond: prends {l} mm. |
| Hold | Lâche entre {bas} et {haut} N. Calculé, pas mesuré. |
| Between | Ça dépend de la tenue du plastique: tu demandes {f} N. |
| Head sinks | La tête peut s'enfoncer à {f} N: mets une rondelle. |
| Months | Pas vérifié: un effort qui reste des mois. |
| Pocket | L'écrou peut tourner dans son logement: il faut moins de {e}. |
| Clearance | La vis mord dans {pièce}: trou {x}, il faut {y} au moins. |
| Head | La tête peut faire {x}: le trou fait {y}. |
| Forgotten | Pas vérifié: {n} vis ne sont pas dans l'ordre. |
| STL | Pas vérifié: {fichier} est ouvert. |
| Missing | Il manque {n} {pièce}. |
| Tool | La clé ne passe pas: {pièce} gêne à {x} mm. |
| Hands | Il faut {n} mains. |
| Turns | {n} tours à la main. |
| Falls | {pièce} tombe si tu retournes l'objet. |
| Step | Étape {n} non vérifiée. |

## 8. Speed

Measure first (B11.1): median of five runs, PC and phone. The limit becomes the largest count that ends in 10 s on the phone. Until then keep `SweepLimit` = 100,000. Count work, never time, so each device gives the same answer. Calculate again only the pairs that changed. Long checks use `ISplitQueryHandler`. Checks use exact fractions; only the player may use sine and cosine.

## 9. False "bon" that must disappear

| Today | Corrected by |
|---|---|
| Lid with no gap | 6.6, B11.12 |
| Stuck part hidden in a group | 6.4, B11.9 |
| Screw that holds by a hair (engagement > 0 passes) | B11.3, B11.5 |
| Screw absent from the order | B11.13 |
| STL or body with no solid skipped | B11.3, B11.13, B11.14 |
| Knurled head 10.22 in a hole of 10.10 | B11.3 |
| Head that cuts a body beside its axis | B11.3 |
| Counterbore counted as hold | B11.3 |
| Boss or lid that breaks before the thread; strength without its spread | B11.5 |
| Tool tested with later parts, or that does not fit the head | B11.14 |
| Joint moved through a part between two steps | B11.11 |

## 10. Limits that the app says

Curved paths; three moves or more found alone; soft parts other than the clip; cables; glue; wear; creep; the real strength of one person.

## 11. The arm, later

Same plan, never another order. Answers: "le bras peut", "le bras ne peut pas: {raison}", pas vérifié. Inputs: opening of the gripper, its volume, reach by 200 fixed steps of damped least squares, then a position error ≤ 0.01. No position found = pas vérifié. Load = mass x 9.81 x lever: 0.1 kg at 0.3 m = 0.294 N·m. Place error must stay ≤ chamfer + gap / 2: 1 + 0.165 = 1.165. A screw step needs a turning tool. First case: error 7 mm, no; 1.0 after a correction, yes. Forces come from track S. To buy an arm is a question of that day.

## 12. Stop rule

Two failed designs, or a planted error that still gives "bon": write it, keep "pas vérifié", take the next package. If a package does not end in one session, cut it at the last green test. The rest takes the next free number (B11.23 and up); never a letter after the point, because the review gate does not count it. After 15 counted packages one codebase review is due, so it falls inside this milestone.

Smallest useful set: B11.2 to B11.5, B11.8, B11.9, B11.12, B11.13, B11.17. Cut first: turn, oblique found alone, exploded view, second insert maker. Never cut: the `notVerified` list, the order inside a group, the zero-gap rule.

## 13. Rules and tests to change

- `DependencyDirectionGateTests.cs:1214-1219`: Design.Core may also reference Design.AssemblyPlanning. P0.280 already amended ADR-0058 item 1.
- Fixed lists: `DeterminismCallGateTests.cs:41-42`, `DocumentWriteGateTests.cs:43-44`, `Design.Tests/Governance/BuiltAssemblyReferenceTests.cs`, `eng/android/check-platforms.js`.
- ADR-0200 (order), ADR-0255 (screws as data), ADR-0256 (screw check), ADR-0264 (tool), ADR-0283 (passage), ADR-0197 (roles), ADR-0044 (STL outside the file), ADR-0207 (own simulation, answered by Q66 and written by W0a).
- `CheckAssemblyOrderTests.cs`: three expected answers change. Plate and block with zero gap (:97-112): same steps, verdict pas vérifié. Block in a closed void in one group (:114-140): refusé, closedCavity. Pin in its hole (:187-210): the base is the plate. Write the reason in the ledger.
- The review gate counts B and S after W0b.
- The plan sentence "un clip restera pas vérifié" is replaced by his answer 70.
- The page Matières says that a typical value never gives "bon". Annex 2 replaces it: a low and a high value that agree give a firm answer. The low value here also takes the factor 0.66.

## 14. Choices for the next big stop (small taste, recommended answer taken)

First way proposed: captured nut; insert when "souvent démonté". Player: 2 s for a step. It shows the assembly first, with a button "Démonter". One step for one picture, A4, one colour. Exact count, with the option "+ 1 de rechange". Pénible above 20 turns by hand. Default hand 91 mm. Names "Fixer" and "Montage". First arm: small, open plans, screen only.

## 15. Sources

Read again for this check: [ISO 4762 sample](https://cdn.standards.iteh.ai/samples/34460/06335046afaf46fb8e84d91a3eda001d/ISO-4762-2004.pdf), [ISO 4032 sample](https://cdn.standards.iteh.ai/samples/26382/0f8d850e82f741f5b13e5ed78b236426/ISO-4032-1999.pdf), [ISO 2936 sample](https://cdn.standards.iteh.ai/samples/29090/080c7c518b534653b3445e6c9b77c85b/ISO-2936-2001.pdf) (all rights reserved: facts only); [thread-forming screws](https://westfieldfasteners.co.uk/Standards/ThreadForming-TXPan30.pdf) (maker sheet, no licence given); [open screw tables](https://github.com/gumyr/bd_warehouse) (Apache-2.0); [screw withdrawal in PLA+, Uysal 2024](https://dergipark.org.tr/en/download/article-file/4239092) (licence not found); [nuts and inserts in PLA+](https://www.mdpi.com/2076-3417/14/12/5172) (CC BY 4.0); [finger forces, Nussbaum and Johnson 2002](https://stacks.cdc.gov/view/cdc/191577/cdc_191577_DS1.pdf) (all rights reserved); [printed ABS parts](https://par.nsf.gov/servlets/purl/10291825) (author copy).

Not opened again: [second insert study](https://www.mdpi.com/2504-4494/7/1/42) (CC BY 4.0); [Latombe and Wilson 1995](https://digital.library.unt.edu/ark:/67531/metadc792498/m2/1/high_res_d/90199.pdf); [Wilson](https://www.osti.gov/biblio/434422); MIL-STD-1472F for hand openings (revision H of 2020 is newer); [ASAP](https://arxiv.org/abs/2309.16909) (MIT); [Assemble Them All](https://arxiv.org/abs/2211.03977) (code MIT, part of the data non-commercial); [Fabrica](https://arxiv.org/abs/2506.05168); [assembly instructions, Stanford](https://graphics.stanford.edu/papers/assembly_instructions). The insert maker refused the reader (HTTP 429).

## 16. Weak points

- The program was read, not run. The prototypes are small Node.js scripts with boxes.
- Two moves and the reachable box were not tried on round shapes.
- No source gives a direct screw in PLA or PETG. The factor 0.45 rests on one study that used the maker value of 63 MPa. The factor 0.66 comes from ABS.
- "The head sinks" uses the tension strength as a low value for pressure. It is careful, not measured.
- ISO 4017, 7089 and 273 were not read in the standard. Inserts, washers' smallest outside and some key depths are `unconfirmed`.
- Creep, vibration and heat are not calculated.
- The effort limits come from 24 students of 18 to 31 years; 45 N is a mean, so half of them accept less.
- The speed is unknown until B11.1.
- The records of milestones 2, 5 and 7 do not exist yet, so names can change.
- The four sizes are in objects.md sections 5, 7 and 8.

# CASES
- C1 Two moves, clamp nut. Set-up: lower arm z 0 to 20, pocket flats 10.17, floor at 14, upper arm at 55, nut 10.00 x 5.2. Answer: one move gives 0.085 sideways, 0 down, 35.8 up. Two moves: free from 6 to 35.8 up, then sideways (nut 4.9: 36.1). Class bon. Tolerance 0.0001. Plant: accept an interval of width zero.
- C2 Joint positions, clamp pad. Closed (tip 53, pad 50 to 55): up 0, stuck. Open by 30 (tip 23, pad 20 to 25): up 3 to 30, then sideways. Class bon with 'Ouvre d'abord à 30 mm'. Plant 1: remove the limits of the joint, answer pas vérifié and never refusé. Plant 2: a part that blocks the jaw between the two positions, the step must fail.
- C3 Group. A = [0..20,0..10,0..6]+[15..20,0..5,6..10]+[20..25,0..5,6..10]; B = [20..40,0..10,0..6]+[20..25,5..10,6..10]+[15..20,5..10,6..10]; tray inside -1..41 x -1..11, walls 20 high. Answer: A and B leave upward together, then A leaves along -x. Class bon, text 'Assemble A et B d'abord'. Plant: no base declared.
- C4 Closed cavity. Cube 40 with a closed hole of 20, block of 18, given as one group. Answer refusé, closedCavity. Plant 1: skip the order inside the group. Plant 2: an opening of 19 on one side gives bon.
- C5 Proof with the real groove of box 1. Lid 104.8 x 62.87 x 2.4, 0.165 at each side, 0.12 above, lip from 30 to 33.2, side wall 31.6 to 33.2, end walls 1.6. Front closed with 0.2, 0.3, 0.5 or 1.0 of play: refusé, enclosed, first test box (front 0.2: 0.22 / 0.182 / 0.132 mm and 0.0043 rad). Front play 1.5: pas vérifié. Plants: open front must not be proved; a lip that covers only 0.1 must not be proved.
- C6 Pin 3 x 30, 0.05 around, 0.1 at each end, both ends closed: refusé, enclosed; largest movements 0.1012 along and 0.0512 across, tilt 0.0034. One end open: bon. Plant: forget that a round pin turns freely about its own axis.
- C7 Block 18 in a cube hole of 20 (1 mm of play): the small movements give no proof, the closed cavity gives refusé. Plant: say refusé with no proof.
- C8 Zero gap. Sum of weights: floor only 0; floor and one wall 0; lid 63.20 in 63.20 gives 2; three faces at 120 degrees give 3. Class pas vérifié with no function, refusé when a gap is asked. Plant: the present touch rule, which lets the lid slide.
- C9 Good lid 62.87 x 2.4 in 63.20 x 2.52: gaps 0.33 and 0.12, bon. Plant: lid 63.20 must not give bon.
- C10 Oblique. Slot along (3,0,4), square to (4,0,-3), 20 deep, closed at both sides in y. The block leaves after 12 along x and 16 along z. Class bon. Plant: only six directions, answer pas vérifié and never refusé.
- C11 Turn. Bar 20 x 4 in a square hole of half side 10.1: contact at 3.3588 degrees; safe advance stops at 3.3228 after 29 samples. Half side 10.2: turns freely, least gap 0.0020, 614 samples for a quarter turn. Tolerance 0.001 mm. Plant: fixed steps of 5 degrees.
- C12 Screw movement, clamp, pitch 1, nut floor at 14. Jaw open: tip 23, 9 turns, the tip passes the nut top (19.2) by 3.8. Jaw closed: tip 53, 39 turns. Travel in use 30 turns. Plant: pitch 0.8 gives 11.25 and 48.75.
- C13 Nut pocket M6. 10.17: enters, and can turn by 1.73 degrees (sharp corners, 10.00) to 6.98 (corners 11.05). 11.20: refusé, larger than the smallest corners 11.05. Plant: use a perfect hexagon of 11.547, which would stop at 15.92 degrees and give a false bon.
- C14 Largest head. M4 seat 7.10: refusé, the knurled head can be 7.22. M6 seat 10.10: refusé, 10.22. Overlap 0.12 in both. Plant: smooth heads only.
- C15 Length. Screw 3, lid 3, counterbore 1.2, hole 12.4 deep, 6 asked. Wide limits: 8 gives 3.05 to 4.55 refusé; 10 gives 5.05 to 6.55 ça dépend; 12 gives 6.90 to 8.70 with 2.5 free, bon; 16 can reach 13.9, it touches the bottom. With the limits of ISO 4762: 3.51 to 4.09, 5.51 to 6.09, 7.45 to 8.15 with 3.05 free, and 13.35. Same answers. Plants: names of lengths only; counterbore counted as hold.
- C16 Hold, screw 3, 6 in, hole 2.4, boss 6, solid PLA, lid 3, washer 7 (at least 6.64), hole 3.4. Thread 470.3 to 1273.3, boss 438.9 to 926.3, lid 520.4 to 1485.5, washer sinks from 472.1. Hold 438.9 to 926.3 N. Asked 400 pas vérifié: only the washer makes it good, and its smallest outside 6.64 is `unconfirmed` (row 24 of `faits-a-confirmer` 3.1). When row 24 is confirmed, or when the person types 6.64: 400 bon. Asked 700 ça dépend, 1000 refusé: the smallest outside of the washer does not change these two. No washer: low 239.9 with the smallest head 5.30, asked 400 ça dépend with 'mets une rondelle'. Tolerance 0.1 N. Plants: mean strength; boss forgotten; radius for diameter; filling counted as solid; state of the washer not read, which gives a false bon at 400.
- C17 Published screw withdrawal, 3.5 in 10 mm: 96.82, 99.12 and 108.41 MPa (force / (diameter x length)), divided by π and by a maker strength of 63, give the factors 0.489, 0.501 and 0.548. Each must lie between 0.45 and 0.577. Plant: factor 0.6 for the low value.
- C18 Clamp nut M6, face 8.9, hole 6.4. 14 mm solid: sinks from 555 N, punched out from 3255 N. Asked 100 N: bon. Skin of 0.8 only: low 186 N, asked 100 bon, asked 300 ça dépend. Plants: use the hexagon as the pressed area; count the filling.
- C19 Published M4 nut placed after the print, 8 mm above it: 435, 594 and 885 N at 10, 20 and 40 % filling. The low value of the app (123 N for a skin of 0.8) must be under each, the high value over each. Plant: solid plastic in the low value of the punch alone (1233 N) must fail the test.
- C20 Catch of box 1, rempli à fond: hold 0.4981 N, opening 12.41 N, closing 15.04 N, stretch 0.453 % for 0.465 %, lid 0.1836 N: tient. Filling not named: hold 0.1885 N, ça dépend. Planted errors: objects.md section 3.7. Published clip 32.5 N, friction 0.6, ramp 30 degrees: 58.5 N. A ramp of 85 degrees locks (limit 83.16 at friction 0.12, 69.19 at 0.38). Plants: double bump; ramp 85.
- C21 Press fit, pin 3 in a ring of 8, 8 long, PLA (E 2910, ν 0.37 to 0.43), tightness 0 to 0.012: at most 6.858 MPa, 0 to 196.5 N, ça dépend du serrage obtenu. Plant: tightness on the radius taken as on the diameter.
- C22 Key room. M4: 21 short, 64 long. M6: 30 and 82. Shelf 10 above an M4 head: refusé for the key. Wall 10 from the axis, arm 66: free sector 197.43 degrees. Three walls at 10: 17.43, refusé. Plants: test with parts that come later; a 2.5 key on a socket of 3.
- C23 Rail with its hidden screws: the order puts the screws before the part that hides them, 'Mets la vis d'abord'. Plant: forget the screws, the answer must be pas vérifié, '4 vis ne sont pas dans l'ordre'.
- C24 List to buy: rail 4 screws, two rails 8, pattern 3 x 4 gives 12. Clamp 1 screw M6 x 60 and 1 nut M6. Plant: remove the nut from the project, 'Il manque 1 écrou M6'.
- C25 Clearance of the clamp screw: hole 5.0 refusé, 'La vis mord'; at least 6.4. Plant: compare only the axis line of the screw.
- C26 Whole good clamp: no alarm, opens 0 to 30. Order: nut (sideways, then down 6), screw 9 turns with the jaw open, pad (sideways, then down 3). Effort facile. Line 'le patin tombe si tu le retournes ouvert'. Plant: start with the jaw closed.
- C27 Weight. Plate 100 x 40 x 5 in PLA, 24.8 g, support ends at 45, centre at 50: 1.216 N·mm, it tips. Mass 20 g: 0.981 N·mm. Slides from 6.84 (0.12) to 20.81 degrees (0.38): 5 degrees tient, 15 ça dépend, 25 glisse. Plant: friction read as degrees.
- C28 STL. Least distance 0.02: checked. 0.005: pas vérifié. One triangle removed: 'Pas vérifié: le fichier est ouvert'. Plant: skip the file, the list notVerified must still have a line.
- C29 Same bytes for the plan, the answers, the PDF and the complete project on Windows, Linux, macOS and the phone. Plant: one call of Math.Acos in the block, the gate must fail.
- C30 Arm: chamfer 1 and gap 0.33 permit an error of 1.165. Error 7 no, 1.0 yes. No chamfer: 0.165. Load 0.1 kg at 0.3 m: 0.294 N·m. Plant: gap not divided by two.
- C31 Push with a finger: 45 N facile, 60 N pénible, 100 N ça dépend de la personne. The first answer (possible) does not change. Plant: refusé because of effort.
- C32 What falls. Box 1 with its catch, rempli à fond: nothing. Without the catch, opening down: the lid. Clamp open and turned over: the pad. Open hinge box turned over: the bits. Plant: no catch, the lid must fall. A bump of 0.05 must answer ça dépend.
- C33 Safe torque, clamp nut M6, low hold 555.2 N, pitch 1: 88 N·mm, shown as 0.08 N·m (rounded to the safe side). Work check: 2π x torque = force x pitch. Shown only in 'Détail'. Plant: diameter used as pitch.
- C35 Complete project from another person. A good file opens. Refused, with no file written and the open project unchanged: a compressed entry (1 GB of zeros in 1 MB); 1001 entries; two entries with one name; two names that differ only by a capital; a name with '..'; an entry that says 1 MB and holds 17 MB; a total of 257 MB; a wrong hash; two documents. Memory during each refusal: at most 100 MB more than before. Plants: believe the size in the header; write each asset before the last check.
- C34 Fixing as a group. Two parts, each with its own joint to a third part. Create the fixing, then one Undo, then Redo: both parts, both joints and the hardware come back equal. The joint of the second part still names the second part. Plant: one command that consumes both bodies; the joint of the second part then follows the first part and the test must fail.

# PACKAGES
1. B11.0 Answers and faults. Record Q64 to Q74 as they touch this milestone and the false 'bon' of section 9. Files: docs only. Needs: W0a, W0b, W0c, milestone 7. Proof: `eng/repo-gates` passes; a fresh agent names B11.1 from the repository only.
2. B11.1 Measure the work. Count and time the order check on box 1, hinge box, clamp, rail and a rounded box; median of five, PC and phone. Files: Design.Tests/Queries/AssemblyOrderWorkTests.cs (new; PairCheckWorkTests.cs exists already and stays), eng/scenario-run, a table in docs. Needs: 5a. Proof: the table exists, with one number for the limit that ends in 10 s on the phone.
3. B11.2 Families `fastener` and `tool` of Design.Values/Library: reader, self-check, the sheets of section 4.1. The value, the project and the store of sheets come from P0.280 and B2.1. Files: Design.Values, DependencyDirectionGateTests, DeterminismCallGateTests, BuiltAssemblyReferenceTests, DocumentWriteGateTests, eng/android/check-platforms.js, THIRD-PARTY-NOTICES.md, one ADR. Needs: B11.0. Proof: each value of the tables read back; five planted bad sheets refused with their line.
4. B11.3 Real sizes in CheckScrews: largest head, bearing faces, length limits, counterbore not counted, head as a volume, list skipped. Files: Design.Core/Fasteners/ScrewTable.cs, Design.Core/Queries/CheckScrewsQueryHandler.cs, tests, ADR that amends 0256. Needs: B11.2. Proof: C14, C15, C25 with their plants.
5. B11.4 Hardware as data: HardwareRecord, the used DataSheetRecord, AddHardware, SetHardware, RemoveHardware, GetHardware, GetLibrary, role bought, events, Undo, save and open. The sheets come by AddDataSheet of B2.1. Files: Design.Contracts/Fasteners, Design.Contracts/BodyRecord.cs, Design.Core/Commands, Design.Core/Hosting/HandlerCatalog.cs, Design.Core/Persistence/DocumentFile.cs, docs/diagnostics.md, one ADR. Needs: B11.2. Proof: replay equal; an old file with AddScrew opens and counts its screws; a newer sheet does not change an old project.
6. B11.5 Hold: the six modes, low and high, weakest, asked force, safe torque. Files: Design.Core/Fasteners/ScrewHold.cs (new), CheckScrewsQueryHandler.cs, tests, one ADR. Needs: B11.3, material sheets of milestone 7. Proof: C16 to C19 and C33 with their plants.
7. B11.6 Fixing as a group: CutForHardware with round steps, SetCutForHardware, AddFastening, SetFastening, RemoveFastening, GetFastenings; kinds direct and through. Files: Design.Contracts/Fasteners, Design.Core/Commands, Design.Core/Features/{Regeneration,KernelProjection,FeatureList}.cs, diagnostics, one ADR. Needs: B11.4. Proof: C34; a size change of the lid moves the fixing; no half fixing after a refusal.
8. B11.7 Hexagonal steps and side slot: nut pocket, insert hole, bearing seat with two shoulders, pin hole pressed or sliding. Files: as B11.6. Needs: B11.6, 'bloquer la rotation' of milestone 7. Proof: C13; bearing 608 with shoulders 9.9, 10.3, 11 and 12.5 gives refusé, bon, ça dépend, refusé.
9. B11.8 List to buy: exact count through groups, instances and patterns, missing pieces, bought bodies, CSV. Files: Design.Core/Queries/GetShoppingListQueryHandler.cs, tests, one ADR (amends ADR-0262, 0263 and 0267: the hardware of each copy counts). Needs: B11.4. Proof: C24.
10. B11.9 Block Design.AssemblyPlanning: IPairMotion, base, graph for each direction, groups, order inside a group, verdict words. Files: new project and the fixed lists of B11.2, CheckAssemblyOrderQueryHandler.cs, CheckAssemblyOrderTests.cs, QueryResultShapeTests.cs, ADR that amends 0200. Needs: B11.1. Proof: C3, C4; the three changed answers have their reason in the ledger.
11. B11.10 Oblique directions from faces, edges and holes, and two moves. Files: Design.Core/Queries/{ExactSweep,TwoMoves}.cs, planning block, tests. Needs: B11.9. Proof: C1, C10, and one round nut and one rounded block beside the boxes.
12. B11.11 Joint positions with the checked movement between them, turn, screw movement. Files: planning block, TravelCells.cs, CheckTravelQueryHandler.cs shared parts, tests. Needs: B11.10, B5.11. Proof: C2, C11, C12.
13. B11.12 Zero gap and proofs: normals, exact simplex, reachable box, closed cavity, worst sizes. Files: planning block, Design.Core/Queries, tests, one ADR. Needs: B11.9, functions of milestone 2. Proof: C5 to C9 with exact fractions; the simplex gives the same result on the three systems of the pipeline (Windows, Linux, macOS). Android: at B11.22, the row that changes the probe.
14. B11.13 Hardware and STL files in the order, notVerified, stamp and périmé. Files: CheckAssemblyOrderQueryHandler.cs, PrismPassage.cs (round in round), tests, ADR that amends 0200 and 0283. Needs: B11.4, B11.9. Proof: C23, C28; no bon while notVerified has a line.
15. B11.14 Tool and hand: stepped volumes, fit with the head, step by step, free sector. Files: CheckToolAccessQueryHandler.cs, tests, ADR that amends 0264. Needs: B11.13. Proof: C22, C23.
16. B11.15 Effort, weight and what falls: reasons, hands, gestures, CheckFalls. Files: Design.Core/Queries/{Effort,CheckFallsQueryHandler}.cs, HandlerCatalog.cs, tests, one ADR. Needs: B11.13, the catch of milestone 5. Proof: C27, C31, C32.
17. B11.16 Clip and press as steps, with the permitted overlap. Files: planning block (IPairMotion), Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs (it calls the functions of Design.Mechanics), tests. Needs: B11.15, S1.3. Proof: C20, C21.
18. B11.17 Plan of the person: AssemblyPlanRecord, four commands, CheckAssemblyPlan, any number of segments. The four commands are AddAssemblyPlan, SetAssemblyPlan, SetAssemblyStep and RemoveAssemblyPlan. Files: Design.Contracts/Assembly, Design.Core/Commands, Queries, DocumentFile.cs, diagnostics, one ADR. Needs: B11.9. Proof: the clamp written by hand is accepted; the same plan with two steps exchanged is refused at the right step.
19. B11.18 Windows Fixer, Catalogue, Liste d'achat. Files: Client.App/Ui/WindowUi.{Screws,Card,Ring,Command,Values}.cs, new WindowUi.Fasten.cs, Window/WindowAction.cs (before P0.289: Ui/PanelAction.cs), ScrewMarks.cs, text file in French. Needs: B11.5 to B11.8, W5. Proof: each text of section 7 seen in an image test, PC and 360 x 640; the card never covers the named part; whole path by command line too.
20. B11.19 Window Montage and player: previous, play, next, checked movements only, dashed when not checked, 'Détail'. Files: WindowUi.Assembly.cs (new), SceneRenderer.cs. Needs: B11.13, B11.17, B11.18. Proof: the shown place at each step equals the plan to 0.001; Arrêter works during a long calculation.
21. B11.20 Exploded view and instructions: one step for one picture, A4 PDF and SVG. Files: Client.App/SheetPage.cs, Design.Core/Export/{PdfExport,SvgExport}.cs, Design.Core/Drawing, one ADR. Needs: B11.19. Proof: 3 steps for the clamp, list to buy on the first page, same bytes on each system.
22. B11.21 Complete project with its STL files: the ZIP writer of row B7.6, .NET reader, limits, phone share. Files: Design.Core/Persistence, Design.Core/Assets/AssetStore.cs, Client.App/{ProjectFiles,PhoneFiles}.cs, ADR that amends 0044. Needs: B7.6. Proof: same bytes on the three systems of the pipeline (Windows, Linux, macOS), and on Android at B11.22; C35 with its plants.
23. B11.22 Proof of the milestone. All cases C1 to C35, the good clamp and its planted faults, five test objects, PC and phone, determinism probe changed one time. Files: Design.Tests/Scenarios, docs. Needs: all. Proof: no false bon, no false refusé, each 'pas vérifié' names its reason; the instructions of the clamp are ready to share.
24. ARM.1 (later) The arm on the screen: gripper volume, reach, load, place error, answer for each step. Needs: B11.22 and track S. Proof: C30.
25. ARM.2 (later) Two arms or a turning tool for a screw step. Needs: ARM.1. A purchase is a question for him on that day.

# RULES TO CHANGE
- docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md, item 14 'No general path planner' and 'a tool as a cylinder': amend to 'two moves found, any path checked, stepped tool'.
- docs/adr/0200-the-order-of-assembly-along-the-axes.md:45 (item 1, groups with no order inside), :50 (item 2, six directions, no turn), :53 (item 3, the last part is the base), :59 (item 4, a touch stops nothing: keep for the path, add the zero gap rule), :67 (item 5, limit).
- docs/adr/0207-the-geometry-of-a-motion-in-the-engine-and-its-physics-outside.md, item 1 (no force), item 8 (outside simulator) and item 10 (static balance): changed by his answer 66. Row P0.270 did it (v0.623). No row of this milestone changes them.
- docs/adr/0235-groups-of-bodies.md:71 and :82: a group must have an order inside and a reason to hold together when the order uses it.
- docs/adr/0254-assumptions-and-intended-contacts.md:84, item 4: an intended contact does not excuse a zero gap in the order.
- docs/adr/0255-a-screw-as-data.md:56 (item 1), :63 (item 3, smooth head only, any length) and :76 (item 6): hardware record, sheets, largest head, length limits. Q5 A (data, no body) stays.
- docs/adr/0256-the-check-of-a-screw.md:43 (item 3, a 5.0 hole for M6 is 'tapped' without a declared hold), :50 (item 5), :52 (item 6, engagement above zero passes) and the 'Bad' list of its Consequences (no mesh, axis line only).
- docs/adr/0262-an-instance-of-a-body.md:52, docs/adr/0263-a-pattern-of-a-body.md:37 and docs/adr/0267-the-bookcase-scenario.md, 'A copy of a pattern is a body with no screw': the list to buy and the order must count the hardware of each copy.
- docs/adr/0264-the-access-of-a-tool.md:34 (item 1, one cylinder), :39 (item 2, meshes skipped) and :44 (item 3, the state is a pose; add a step of the plan).
- docs/adr/0283-a-prism-in-a-passage-before-the-sweeps.md:42 and :45: add the 'round in round' rule beside it.
- docs/adr/0197-the-role-of-a-body-and-the-print-export.md:50, item 1, and Design.Contracts/BodyRecord.cs:49 (Roles): add the role 'bought'.
- docs/adr/0044-asset-store.md:52, item 6: a document file does not carry its assets; add the form that carries them.
- docs/adr/0058-*.md, item 1 ("The reference"), and Design.Tests/Governance/DependencyDirectionGateTests.cs:1214-1219 (Design.Core references only two projects): add Design.AssemblyPlanning; the block list near :1259 needs their class.
- Design.Tests/Governance/DeterminismCallGateTests.cs:41-42, Design.Tests/Hosting/DocumentWriteGateTests.cs:43-44, BuiltAssemblyReferenceTests.cs:45 and :53, eng/android/check-platforms.js:26: fixed lists of projects or records that must learn the new ones.
- docs/limits.md, table "Opened since 2026-12-22", line "Our own simulation": his answer 66 is there. The old lines 197 to 273 of the charter do not exist any more (v0.623). No row of this milestone changes the charter.
- Design.Core/Queries/ExactSweep.cs:15, SweepLimit 100,000: change only with the measure of B11.1.
- Design.Tests/Queries/CheckAssemblyOrderTests.cs:97-112 (zero gap complete), :114-140 (sealed block complete in a group), :187-210 (round pin stuck at 0): the three expected answers change; write why in the ledger.
- docs/diagnostics.md:115-121 and :141-143: add the new codes; do not change the old meanings.
- Design.Tests/Governance/CodebaseReviewGateTests.cs, expression `ProductPhase`: no change; plan one codebase review inside the 22 packages.
- docs/roadmap.md, section "Order": add the rows of track B for milestone 11; today it has no pending row for the assembly.
- Plan file sim.md:139 ('Un clip restera pas vérifié'): replaced by his answer 70. The clip is calculated; wear is in the line « Pas compté ».

# CHOICES
- Which hold the app proposes first. Recommended: the captured nut, because it needs no special tool; the insert when the person says 'souvent démonté'. Look again when the photos of his tools are there.
- Speed of the player. Recommended: 2 seconds for each step, with a button to go faster or slower.
- Direction in which the assembly is shown first. Recommended: assembling, with a button 'Démonter'.
- Instruction page. Recommended: one step on one picture, A4, black and white with one colour for the part that moves.
- Spare screws in the list to buy. Recommended: exact count, with an optional line '+ 1 de rechange'.
- From how many turns by hand the app says 'pénible'. Recommended: more than 20.
- Hand size by default. Recommended: a large hand (91 mm wide), so that the warning is on the safe side; the person can change it on his device.
- Name of the window. Recommended: 'Montage', with 'Fixer' for the tool that adds screws.
- First arm drawn on the screen later. Recommended: a small open arm with a free licence, on the screen only, no purchase.

# SOURCES
- ISO 4762 heads smooth and knurled, key, depth, length limits: public sample of the 2004 edition, https://cdn.standards.iteh.ai/samples/34460/06335046afaf46fb8e84d91a3eda001d/ISO-4762-2004.pdf. Read (Table 1). Facts only; the text is under copyright.
- Hex key arms: public sample ISO 2936:2001, https://cdn.standards.iteh.ai/samples/29090/080c7c518b534653b3445e6c9b77c85b/ISO-2936-2001.pdf. Read. The 2014 edition was not read.
- ISO 4032 nut sizes: two tables that agree. Search result only; the norm itself was not read.
- ISO 4017, ISO 7089, ISO 273, preferred lengths, bearings, inserts of two makers (hole, wall, length): open tables of bd_warehouse, https://github.com/gumyr/bd_warehouse, licence Apache-2.0 (licence read). Read as text for a cross-check; nothing copied into the project.
- Insert pages of the two makers: not read, the servers refused (HTTP 429).
- Thread-forming screws in plastic (hole 0.70 to 0.85 d, boss 2 d, hold 2 d, table 1.7 to 2.5 d): https://westfieldfasteners.co.uk/Standards/ThreadForming-TXPan30.pdf. Read. A second maker gives the same factors: extract.
- Screw pulled out of printed PLA+ at 100 % filling, 96.82, 99.12 and 108.41 MPa: Uysal 2024, https://dergipark.org.tr/en/download/article-file/4239092. Read by text extraction; licence not checked. Factors 0.489, 0.501, 0.548: calculated.
- Nuts and inserts M4 in printed PLA+ at 10, 20 and 40 % filling: https://www.mdpi.com/2076-3417/14/12/5172, CC BY. Extract.
- Wall of 2.4 mm around an insert: https://www.mdpi.com/2504-4494/7/1/42, CC BY 4.0. Extract.
- Blocking graph, connected sets, answers yes, no and maybe with tolerances, largest material is not always the worst case: Latombe and Wilson 1995, SAND94-3124, https://digital.library.unt.edu/ark:/67531/metadc792498/m2/1/high_res_d/90199.pdf, approved for public release. Read by text extraction.
- Tool volumes in an assembly plan: Wilson, SAND95-2423, https://www.osti.gov/biblio/434422. Extract.
- Finger push: Nussbaum and Johnson 2002, https://stacks.cdc.gov/view/cdc/191577/cdc_191577_DS1.pdf. Read. 24 students from 18 to 31 years.
- Openings for a hand: MIL-STD-1472F, US government document. Extract. Revision H of 2020 is current and was not read. Hand width 91 mm: search result only.
- Other assembly planners, for ideas only, no code copied: ASAP https://arxiv.org/abs/2309.16909 (MIT), Assemble Them All https://arxiv.org/abs/2211.03977 (code MIT, part of the data not commercial), Fabrica https://arxiv.org/abs/2506.05168. Extract.
- Assembly instructions, one step on one picture: Agrawala and others 2003, https://graphics.stanford.edu/papers/assembly_instructions. Extract.
- Small open arm, about 7 mm of place error before correction and under 1 mm after: earlier research of this plan. Extract.
- The order has six directions, groups with no order inside, meshes refused: Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs:41-42, :112, :164, and docs/adr/0200-*.md:45-72. Read.
- A sweep along any rational direction exists: Design.Core/Queries/ExactSweep.cs:15-75. Read.
- The safe turn and the box tree exist: Design.Core/Queries/CheckTravelQueryHandler.cs. Read.
- A screw passes with any hold above zero, meshes skipped silently: Design.Core/Queries/CheckScrewsQueryHandler.cs:87-121, docs/adr/0256-*.md:52. Read.
- The tool is one cylinder and meshes are skipped silently: Design.Core/Queries/CheckToolAccessQueryHandler.cs:81-118, docs/adr/0264-*.md:34. Read.
- The table holds the smooth head only: Design.Core/Fasteners/ScrewTable.cs, docs/adr/0255-*.md:63-67. Read.
- A project file does not carry its STL files: docs/adr/0044-asset-store.md:52-54. Read.
- All numbers of the cases: Node.js scripts plan.js, enclose.js, enclose2.js, numbers.js, more.js and last.js in the planning folder work/asm, not part of the repository. Calculated and run on this PC.

# VERIFIED BY THE CHECKER
- Calculated again with my own script (work/asm/check.js): hold of the screws 3 and 4 in each mode, clamp nut, M4 nut, lengths with two sets of limits, nut play, clip, press, weight, key room, turns, arm, published factors.
- Run: the prototypes of the draft (plan.js, enclose.js, enclose2.js, numbers.js, more.js, last.js). Their arithmetic is right; the inputs that were wrong are listed in falseFacts and blocking.
- Run: corrected clamp (work/asm/clamp.js). Pad at tip 53: stuck. Pad at tip 23: free from 3 to 30, then sideways.
- Run: new proof with the reachable box on the groove of box 1, a loose block and a pin (work/asm/prove.js and aniso.js), with their plants. Floating-point numbers and boxes only, not the exact kernel.
- Opened again and read: samples of ISO 4762 (2004), ISO 4032 (1999), ISO 2936 (2001); the maker sheet of the thread-forming screws; Nussbaum and Johnson 2002 (44.9 N, 81.6 N, 24 persons of 18 to 31 years).
- Opened again as extracted text or through a reading tool: Uysal 2024 (63 MPa comes from the maker), the nut and insert study (PLA+, 8 mm above the nut, CC BY 4.0), the ABS study (34 % and 27 % lower), the open tables of bd_warehouse for ISO 4762, 7380-1, 10642, 7089 and 4017.
- Repository read at d617d28f, clean, nothing changed: CommandBus.cs:424-431, FeatureGraph.cs, JointFollow.cs:144-145, PatternSteps.cs, PrimitiveSize.cs, HoleCommandHandler.cs, ScrewRecord, ScrewTable.cs, CheckAssemblyOrderTests.cs:97-140 and 187-210, DependencyDirectionGateTests.cs:1214-1219, ADR-0188 items 3 to 5, ADR-0255 items 1 to 6, diagnostics.md:103-112 and 141-143, the regular expression of the review gate.
- Not verified: nothing was built or run in the program. Not opened again: Latombe and Wilson, Wilson, ASAP, Assemble Them All, Fabrica, the Stanford page, MIL-STD-1472F, the second insert study, the bearing maker pages.
- Not verified: insert sizes (maker site refused, HTTP 429), ISO 2338 sizes, smallest outside of washers, key depths of ISO 7380-1 and 10642 (one table only), pitch and length limits of the thread-forming screws.
- From memory, not checked: the .NET ZIP writer records the operating system. The decision for an own writer removes the risk.
- Not tried: two moves and the proof on round shapes; speed on the PC and on the phone. B11.1, B11.10 and B11.12 contain these proofs.