# Printed circuit board: sheet for the developer agent

Repository read at the repository, main d617d28f, v0.622. Each decision here is reversible unless a line says "owner". Lane: calculation (TASK-0800 and up, ADR-0400 and up). Read main first and take the next free numbers. "Our" means the app.

## 1. Purpose and place in the order
The person goes from the connection list to a board: diagram, placement in the 3D box, copper, checks, files for a maker, first power-up sheet. It is step 11 of the plan, after the first machine, which uses bought cards.

**Needs before the first package:** W0 (rules), W5 (texts outside the code), electronics steps 1 to 3 (connection list, item sheets, board as a part in the box), the answer card of Q69. New data in saved files is allowed (Q71 A) with two conditions: all test projects open with the same drawing, and another agent reviewed the change.

**Input.** The board block wants plain data only:
- nets: name, voltage low/high, current low/high (RMS), kind (supply, ground, signal), and optional speed or rise time;
- pins: item, pin number, role, permitted voltage low/high;
- wire size at each connector.

If the connection list has other names, write one adapter in `Design.Core`. Change nothing else.

## 2. The whole tool
| Part | Functions | Milestone |
|---|---|---|
| Diagram | symbols of the connection list, move a symbol, show one net, same list as the board | P1 |
| Footprints | our sheets, source and state of each value, pin order proof, own footprint typed by hand | P1 |
| Place | drag, type x/y, quarter turn, side, lock, missing-connection lines, 3D view in the box | P1 |
| Track | draw by points at 45 or 90 degrees, width from the current, change width, move a point, delete | P1 |
| Check | rules of section 6, answer card, go to the place, corrections on demand | P1 |
| Files | Gerber, drill, parts list, positions, 1:1 paper, blank card, power-up sheet | P1 |
| KiCad out and judge | write a KiCad board; KiCad checks it in our tests only | P1 |
| Two layers | vias, second side, plane, power zone, spokes, neck check, heat map | P2 |
| Finish a connection | route one connection as a proposal, then "Tracer tout" one by one | P2 |
| KiCad in | read a KiCad board, show it, compare, propose the changes | P3 |
| Robot board | modules, servo connectors, power zone, connector current | P3 |
| Not planned | bare processor, USB, radio, paired fast lines, more than 2 layers, buried vias, equal lengths, mains, several boards on one panel. Use KiCad | none |

## 3. Architecture
- **New block `Design.Boards`** (working name). It references only `Design.Values`, and no package. In `DependencyDirectionGateTests.cs` it gets its own rule: one permitted reference. Plain data in, plain data out. It holds shapes, gaps, joints, heat, planes, router, writers and readers of files. Reason: other programs can use it. `Design.Core` references it.
- Records live in `Design.Contracts/Boards/`. Commands live in `Design.Core/Commands/`. The window lives in `Client.App`, shared by PC and phone.
- **Who owns what.** The CAD body owns outline, thickness and mounting holes. The board owns copper, pads, pad holes and printed text. Pad holes are not cut in the body: hundreds of holes make the 3D slow and give no better fit. The 3D view shows the copper as an image on the plate (pattern of ADR-0045) and the parts as simple bodies.
- No code of `Design.*` starts a program. Only a Node.js script in `eng/` starts KiCad, on the development PC.

### Plate, outline and frame
- The person chooses one flat face of a plate drawn in the app. This face is the side of the parts ("dessus").
- The board uses the frame of this face: origin and axes u, v of ADR-0051 item 3. For an extruded plate it is the frame of its sketch. For a box it is the centre of the face. So the parts stay in place when the plate grows.
- `Design.Core` reads the loops of the face. The outer loop is the outline. A round inner loop is a mounting hole with no copper. Another inner loop is a cut-out. Only lines and arcs are accepted.
- The plate must have one constant thickness. An imported mesh, a body with a fault or a thickness that changes gives `E-BOARD-OUTLINE` with the reason.
- Files move the origin to the lower left corner of the limits of the outline. All files of one pack use this one origin.

### Numbers
- Inside the block: whole **half-nanometres** in `long`, so the radius of an odd width stays whole. KiCad and Gerber 3.6 use 1 nm. Commands carry millimetres. A value must be a multiple of 0.000001 mm (accept a difference of 0.001 nm), if not `E-BOARD-GRID`. The window rounds to its grid before it sends.
- Board limit 200 x 200 mm. Reason: at 0.05 mm this is 16 million cells for each layer, 32 MB for two layers at one byte. Measure on the phone, then change it if necessary.
- The largest cross product is 3.2e17 and fits in `long`. Its square needs 117 bits, so use `Int128`. "Gap at least c" is then exact, with no square root and no tolerance.
- No Pow, Log, Sin, Cos. For x^1.15: write the fraction of the exponent in 30 binary digits, take `Math.Sqrt` 30 times, multiply where the digit is 1. Calculated error: at most 5.6e-9 for x from 0.5 to 20000.
- Rotation of a part: `quarterTurns` 0 to 3. It is exact and stores no angle.

### One shape type
Each copper shape = a convex core of 1, 2 or 4 points + a radius. Round pad = 1 point. Oval pad or track segment = 2 points. Rectangle or rounded rectangle = 4 points.
- One gap function serves all. If the projection falls inside the segment, compare `cross^2 >= R^2 * len^2`. If not, compare the squared distance to the end point. R = required gap + r1 + r2. If two cores cross or one holds the other, the gap is negative.
- Outline arcs become chords with an error of at most 0.001 mm, always towards the smaller gap: chords inside the board for a convex arc, tangents for a concave arc. Middle points come from `sqrt`. Round holes stay exact discs.
- To find near pairs, put the shapes in square buckets of 2 mm. Above 20,000 shapes the answer is "pas vérifié", with the count.

### Joint rule
Two shapes of one net are **joined** only in these cases:
1. the centre of a track end, a via or a pad lies inside the other shape (exact test);
2. the centre lines of two tracks cross.

Two shapes that only touch are **not** joined. The answer is "Refusé. Ce joint est trop mince." Reason: a graze of 0.001 mm is copper on the screen and an open line on the real board. Two shapes of different nets that touch are always a short circuit.

### Text in copper and in print
Write our own single-line font: A to Z, É, È, À, Ç, 0 to 9, + - . / ( ) µ Ω. Each letter is made of lines at 0, 45 and 90 degrees on a grid of 4 x 6. We draw it ourselves; copy no font. Text below is mirrored, so that a person reads it from below. The app prints alone: outline of each part, its name, a dot at pin 1, + and -. A piece of printed line nearer than 0.15 mm to a mask opening is left out.

## 4. Data to save (one decision text)
Lists travel as text, as `AddGroup.memberIds` and `CheckPoses.poses` already do. The binder refuses arrays (`ParameterBinder.cs:152`). Do not open that decision.

| Record | Fields |
|---|---|
| `BoardRecord` | Id, Name, PlateFace (DatumReference), Layers 1 or 2, CopperThickness 0.035 or 0.070, MakerSheetId (optional, a data sheet of the family `board-maker`; empty: `CheckBoard` uses the sheet « Prudent »), MaxRise, AirLow, AirHigh (both optional), PostMaterial (optional) |
| `DataSheetRecord`, family `footprint` | The fields and the members of `registry.md` 3.3, with `pads[]`. The size of the body, the height above and the length below are in `values[]`, each with its state and its source. The proof of the pin order is a `PinOrderRecord` |
| `BoardPartRecord` | Id, BoardId, ComponentId, FootprintSheetId, X, Y, QuarterTurns, Side, Locked |
| `BoardTrackRecord` | Id, BoardId, NetId, Width, Points (x, y, layer), ViaHole, ViaPad. Two successive points at one place on two layers = one via |
| `BoardPlaneRecord` | Id, BoardId, NetId, Layer, Contour (empty = whole board), Gap, MinNeck, SpokeWidth |
| `BoardTextRecord` | Id, BoardId, Layer, X, Y, Height, Text |
| `SymbolPlaceRecord` | ComponentId, X, Y (diagram only) |

- One track command holds one connection with its vias, so one undo removes it. A change of width in the middle = a second track.
- A pad is one object of `pads[]` in the JSON of the sheet, with the names number, role, shape, x, y, w, h, radius, hole, plated, layers, maskW, maskH, pasteW, pasteH. An empty mask size means pad + 0.05 mm on each side. An empty paste size means the pad for a surface part and nothing for a hole.
- `AddDataSheet` holds a copy of the whole footprint, so a replay never depends on a new library.

**Commands.** AddBoard, SetBoard, RemoveBoard, ConfirmPinOrder (the command of `electronique`), AddDataSheet for a footprint, PlaceBoardPart, MoveBoardPart, RemoveBoardPart, AddBoardTrack, SetBoardTrack, RemoveBoardTrack, AddBoardPlane, SetBoardPlane, RemoveBoardPlane, AddBoardText, RemoveBoardText, SetSymbolPlace.

**Queries.** GetBoards, GetBoard (geometry, nets, missing connections), CheckBoard, ProposeBoardConnection, GetBoardFiles (names, sizes, state, points that are refused), ReadKicadBoard (asset id, at most 16 MiB, limit of `AssetStore.cs:15`).

**Bytes of the files** leave as the sheet files do today: a writer in `Design.Core/Export/`, a route `GET /export/board`, the line `export board` of the CLI, and the save dialog of the window.

**Codes to register.** E-BOARD-NOT-FOUND, E-BOARD-INVALID, E-BOARD-OUTLINE, E-BOARD-GRID, E-BOARD-NET, E-BOARD-FOOTPRINT, E-BOARD-VOLTAGE, E-EXPORT-BOARD-REFUSED, E-KICAD-VERSION, E-KICAD-READ.

**Refusals of a command.** Unknown net or footprint, point outside the board, second layer or via on a one-layer board, width zero, a move that changes nothing, a track on a net above 30 V. A gap that is too small is NOT refused. The person can draw it and the check shows it.

**Connection list changed.** If a net or a part disappears, its copper stays. It is marked "Refusé, liaison supprimée" with [Retirer ces pistes]. Nothing is removed alone.

**Results** are never in the drawing. A result stores the SHA-256 of its inputs: board, footprints, connection list, maker sheet, currents, air, and the box parts that the height check used. Another fingerprint makes it "périmé".

**Decision texts.** (A) the block, its numbers and shapes; (B) records, commands, owner of the outline. S5.1 owns the change of ADR-0118, also for the board (`registry.md` 15.3); (C) maker files and the exit "quand même"; (D) KiCad exchange and the judge in tests.

## 5. Diagram and library
**Diagram.** Symbols: resistor (rectangle), capacitor, LED, diode, battery, motor, switch, fuse, connector, and a box with pins for the rest. A net with two pins = one line, horizontal, vertical, horizontal. A net with more pins, a supply or a ground = the same name label at each pin. No line is stored. To connect two pins, the diagram calls the command of electronics step 2.

**Library.** Draw each footprint from the data sheet of the part. Do not copy the KiCad libraries: their licence (CC-BY-SA 4.0 with an exception for designs) follows a redistributed collection. Do not take code of the KiCad footprint generator (GPLv3).

First set: LED 5 mm, axial resistor at 10.16 mm, pin rows 2.54 mm (1 x 2 to 2 x 20), servo connector 3 pins at 2.50 mm, screw terminal 5.08 mm, 0805 and 1206 parts, radial capacitor, DRV8871 in HSOP-8, "module" (two pin rows and a body).

**Hole size** = largest diagonal of the lead + 0.15 mm, then up to the next 0.1 mm. Reason: the function is "entrer facilement" (at least 0.06 mm), and the maker can make the hole 0.08 mm smaller, so at least 0.07 mm stays.

| Lead | Largest diagonal | Hole | Pad (one layer) | Gap in the smallest hole |
|---|---|---|---|---|
| Pin row 0.66 square | 0.933 | 1.1 | 2.0 | 0.087 |
| LED 0.55 square | 0.778 | 1.0 | 1.9 | 0.142 |
| Resistor 0.65 round | 0.650 | 0.8 | 1.7 | 0.070 |

**DRV8871** (sheet SLVSCY9B): 1 GND, 2 IN2, 3 IN1, 4 ILIM, 5 VM, 6 OUT1, 7 PGND, 8 OUT2, heat pad to ground. Pads 1.55 x 0.6, pitch 1.27, rows 5.4 apart. Heat pad copper 2.95 x 4.9, mask and paste 2.71 x 3.40. Height at most 1.7 mm.

**Pin order.** Each footprint with more than one role needs a proof with a date: page of the sheet, photo, voltmeter, or "Je confirme" by the person. Without proof the point is "pas vérifié".

## 6. Checks
Maker values, in millimetres. "Prudent" is the default and takes the stricter value of the two makers read on 2026-12-23.

| Limit | JLCPCB | AISLER 2 layers | Prudent |
|---|---|---|---|
| Track | 0.10 | 0.20 | 0.20 |
| Gap | 0.10 | 0.15 | 0.15 |
| Ring, bare hole | 0.45 | - | 0.45 |
| Ring, plated part / via | 0.20 | 0.30 / 0.20 | 0.30 / 0.20 |
| Part hole | - | 0.5 to 5.6 | 0.5 to 5.6 |
| Via hole | - | 0.30 to 0.45 | 0.30 to 0.45 |
| Bare hole, smallest | - | 0.5 | 0.5 |
| Copper to edge | 0.2 | 0.30 | 0.30 |
| Hole to hole | 0.45 | 0.30 | 0.45 |
| Bare hole to copper | 0.2 | 0.25 | 0.25 |
| Mask bridge | 0.10 | 0.10 | 0.10 |
| Text height / line / to opening | 1.0 / 0.15 / 0.15 | 0.8 / 0.15 / 0.125 | 1.0 / 0.15 / 0.15 |

The making stays "pas choisie" until the person chooses.

| Check | Limit and its reason |
|---|---|
| Missing connection, short circuit, thin joint | exact, joint rule of section 3 |
| Gap between nets | default 0.30 = two times 0.15. Never below the voltage gap: 0.13 to 15 V, 0.25 from 16 to 30 V (bare pads). This table comes from one third-party copy, so its state is `unconfirmed`: above 15 V the line is "pas vérifié" until a second free table agrees. Up to 15 V the gap of the maker is larger and decides. Between 15 and 16 V the gap is 0.25. A gap below the one of the maker is refusé at each voltage |
| Copper to a metal screw head or metal post | 0.30 from the head disc of each screw of the CAD (M3 head: 5.5 mm) |
| Voltage | above 30 V refused, mains always refused |
| Supply range of each pin | the net must stay inside the range of the sheet, low and high |
| Track heat, chip heat, heat at the posts | below |
| Plane | each pad joined by a neck of at least MinNeck (0.25); lonely copper is named |
| Parts | bodies do not overlap; no pad under another body on the same side |
| Height | above and below, with the functions "overlap" and "ne jamais toucher" of the box. Board thickness ±10 %, outline ±0.2, leads 2.5 mm below by default |
| Connector | faces its opening (electronics step 3) |
| Connector current | RMS at most the value for its wire. The RMS value has its high side: 1.1 x a rated current with no tolerance (`registry.md` 11.3). Servo connector 5264: 3.0, 2.5, 2.0, 1.5 A for AWG 22, 24, 26, 28. These four limits have one source, state `unconfirmed`: the line is "pas vérifié" for each wire |
| Fast signal | below |
| Pin order | proof present |

### Track heat
`dT = 215.3 * I^2 / (W^1.15 * T)`, W and T in thousandths of an inch (0.0254 mm), I in RMS amperes. Source: Brooks and Adam 2015, fitted on 2 oz and 3 oz copper, outside layers.
- The maker can change a width by 20 %. Take a change of at most 0.2 mm.
- **High** = 1.3 x formula with the narrow track and the thin copper (30 µm for 35, 60 µm for 70, as in the heat map). 1.3 is the FR4 ratio of the same paper (Table 5-1). The current also takes its high side.
- **Low** = 0.35 x formula with the wide track and the thick copper (40 µm for 35, 80 µm for 70, as in the heat map). 0.35 is the best case of the same table (a plane inside the board).
- Limit: 10 °C. Reason: with air at 40 °C the track is at 50 °C, and the PLA of the box softens from 54 °C. The person can change it.
- Bon also needs: high value of the air + high rise at most the low softening value of each material that touches the board. For PLA this value is 54 °C.
- Bon if high is at most the limit. Refusé if low is above. Ça dépend between.
- **Width from the current**: W from the formula with 1.3 and the thin copper; divide by 0.8 if W is at most 0.8 mm, else add 0.2 mm; then up to the next 0.05 mm.

| Current (RMS) | 35 µm | 70 µm |
|---|---|---|
| 0.65 A | 0.25 | 0.20 (maker) |
| 1 A | 0.50 | 0.30 |
| 1.95 A | 1.50 | 0.90 |
| 2 A | 1.55 | 0.95 |
| 2.13 A | 1.70 | 1.05 |
| 2.145 A | 1.75 | 1.05 |
| 3 A | 2.90 | 1.70 |
| 7.8 A | 14.40 | 8.00 |
| 8.58 A | 16.95 | 9.40 |
| 10 A | 22.05 | 12.20 |

- **Short neck** at a chip pad: extra rise at most `rho * J^2 * L^2 / (8 * k)`, the case with no cooling. rho = 1.724e-8 x 1.25, k = 390. J uses the narrow neck and the thin copper, because this is a high value. Use the smaller of (this bound + the wide track) and the long-track formula. The same bound serves a via (length = thickness, section = pi * (d * p + p^2), p = 0.018 mm). The copper p comes from the maker sheet. 0.018 has one source, state `unconfirmed`: until the maker sheet gives p, the line of the via is "pas vérifié".
- Use two vias or more for each power change of layer. Heat does not ask it. One bad via must not open the power.
- Resistance goes back to the connection list as a wire with low and high.

### Heat map (chips, posts, whole board)
Cut the board in squares of 1 mm, then 0.5 mm, on two faces. Each square gives heat to its neighbours, to the other face and to the air. Solve with the conjugate gradient method, in a fixed order, with + - * / sqrt only.

| | High (hot) case | Low (cool) case |
|---|---|---|
| Air exchange, each face | 8 W/m²K (radiation 5.7 + still air 2.6) | 25 W/m²K (free air on a small hot board gives 22 to 23) |
| Copper | only in full squares, 30 µm for 35 | in each touched square, 40 µm for 35 |
| Plate | 0.3 W/mK | 0.9 W/mK along the plate, 0.3 through |
| Power of a chip | I² x hot maximum R + idle current x voltage + switching | I² x typical R |
| Extra cooling | none | 0.005 W/K for each wire, 0.01 W/K for each screw, 25 W/m²K on the outside of each part body |

- Copper conducts 390 W/mK. A via of 0.3 mm = 1/228 W/K. Copper at 40 µm in the cool case covers plating.
- The heat of a chip enters under its heat pad. Chip = mean of the map there + P x the value "junction to bottom" of the sheet. A chip with no heat pad: heat enters at its pads, and the value "junction to board" is used.
- If the sheet gives no hot resistance, use 2 x the maximum at 25 °C and write "supposé".
- **DRV8871**: hot maximum 1.11 ohm (610 + 500 mohm, hot limits of the car version of the same chip); typical 0.565 ohm; idle 10 mA; switching 0.08 W/A at 12.6 V and 25 kHz.
- **Air**: the value that the person typed. Else: room 20 to 35 °C + total power x box resistance, with box resistance = (1/h + wall/k) / outside area and h from 25 to 8. For box 1 (0.027 m², wall 2.4 mm) this is 2.2 to 5.3 °C/W.
- **Posts**: temperature of the map at each screw or post, on the face that the post touches: the highest square between the edge of the hole and the edge of the post. The centre of the hole has no plate, and its value is too low. Compare it with the softening value of the material (PLA: 54 for bon, 57 for refusé, `registry.md` 12.1). The app names what decides, for example: "La matière des pieds. En PETG, refais le calcul."
- A calculated temperature above the limit of the chip is shown as "plus de 150 °C", because the chip cuts itself off. Do not show 400 °C.
- Speed: 300 x 300 mm at 0.5 mm took 9 s in Node.js on the PC. Show the 1 mm answer first.

### Plane
- Painter order, on screen and in the file: 1. plane dark, 2. gaps clear, 3. spokes, tracks and pads dark. The Gerber text recommends it. So no polygon boolean is necessary.
- **Is each pad really joined?** A disc with the diameter of MinNeck must travel from pad to pad, on a grid with step h. **Proved** if a path of 4-neighbours exists whose centres are at least MinNeck/2 + h/2 from each border. **Cut** if no path of 8-neighbours exists with MinNeck/2 - h*sqrt(2)/2.
- First h = 0.05 mm. If neither answer comes, put a window of 2 x 2 mm on each undecided place with h = 0.0125, then 0.0025 mm. A fine cell joins a coarse cell if the two centres are at most 0.025 mm apart. At most 200 windows.
- This decides each neck except from 0.245 to 0.255 mm. There the text is "Ça dépend. Ce passage fait 0,25 mm à 0,005 près." It never gives a false "bon".
- For current, search the largest disc that passes between source and load. Use its diameter as the track width over the whole way. This is the safe side.
- Spokes: four of 0.5 mm for a pad that a person solders. The heat pad of a chip joins the plane directly, with vias. The mask covers these vias below.

### Fast signal
A signal goes 141 mm in 1 ns on the board.
1. Rise time known, and length at most rise x 141 / 6: bon.
2. No clock line, and half a bit lasts at least 20 round trips (40 x length / 141 ns): bon. Reason: even with a loss of 18 % at each trip, 2 % of the echo stays. Example: 1 Mbit/s servo line, 200 mm: 500 ns against 56.74 ns.
3. Speed unknown: "Pas vérifié. Donne la vitesse de ce signal."
4. Clock, USB, radio: "Pas vérifié", with the reason. This rule goes before rule 1, also for a clock with a known rise time.

## 7. Finish one connection (no general auto-router)
A* search on a grid of 0.25 mm, 8 directions, two layers, for ONE connection.
- The grid starts at the centre of the first pad. The goal is each node inside the target shape. A last checked segment goes to its centre.
- Whole-number costs: 408 straight, 577 diagonal (577/408 = 1.41422), via = 20 straight steps, turn = 1 straight step. The direction is part of the search state.
- Ties: lowest cost, then x, y, layer, direction. Same result on each device.
- The largest board has 801 x 801 x 2 x 8 = 10,265,616 states, 51 MB at 5 bytes. No other limit is necessary.
- The path becomes an orange proposal. "Garder" writes one AddBoardTrack. "Tracer tout" repeats it, shortest first, and never removes a track of the person. The normal check runs again on the result.
- No path: "Je n'ai pas trouvé de chemin. Ce n'est pas la preuve qu'il n'y en a pas."
- Reason for no general auto-router: large work, hard to understand for the person, and the known free one is GPL.

## 8. Files
**Maker pack** (one zip, stored with no compression and a fixed time, so the same board gives the same bytes): `cuivre-dessus.gbr`, `cuivre-dessous.gbr`, `vernis-dessus.gbr`, `vernis-dessous.gbr`, `pate-dessus.gbr`, `pate-dessous.gbr`, `texte-dessus.gbr`, `texte-dessous.gbr`, `contour.gbr`, `trous-metallises.drl`, `trous-nus.drl`, `pieces.csv`, `positions.csv`, `lis-moi.txt`. A file with no content is not written.
- **Gerber**: `%FSLAX36Y36*%`, `%MOMM*%`, layer attributes X2, no creation date, pads as flashes, planes as regions, all layers seen from the top. Contour closed, `Profile,NP`. Mask files hold the openings and have **negative** file polarity. Paste files use `Paste,Top` or `Paste,Bot`.
- **Drill**: XNC 2021.11, METRIC, decimal, `G05` after the header, finished diameters. Plated and bare holes are never in one file.
- **Parts list**: `Designator, Quantity, Value, Footprint, Maker part`.
- **Positions**: `Designator, Mid X, Mid Y, Layer, Rotation`, mm, anticlockwise. The zero angle differs between makers. `lis-moi` and the screen say to compare with the picture of the maker.
- **lis-moi.txt**: number of layers, size, thickness, copper, side of the parts, list of points that are refused or not verified.
- **One layer**: copper is `Copper,L1,Bot` and each hole is bare. The specification has no example of this case. So write "DESSOUS" in copper, readable only from below. Smaller fallback: order a two-layer board and use only its underside.
- Do not write IPC-2581 or ODB++. Their terms are not known to us.
- **An independent reader** of Gerber and XNC, written by another agent from the specification, reads the pack again before it is given. It paints the layers and compares nets, holes and area with the board.
- **Refused points.** If a check is "refusé", a pin order has no proof or the result is "périmé", the app shows the list first. The person can then press [Récupérer quand même]. The zip name then contains `REFUSE`. The assistant never presses it. Reason: "Refusé" does not block him, but a wrong board costs money.
- Add to `THIRD-PARTY-NOTICES.md` that Gerber is a trademark of Ucamco. Do not extend the format. Never send a board to an online viewer without asking: the drawing leaves the PC.

**1:1 paper**: PDF with holes, outline and a line of 50 mm to measure. **Blank card**: the plate, printable, with the simple bodies of the parts.

**First power-up sheet**: eyes; ohmmeter between + and - with no battery; polarity with a voltmeter; supply with a limited current. Each line shows the calculated low and high. The answer of the person is saved with a date. The app never says "ça marche".

## 9. KiCad
- **Write** `.kicad_pcb` in the format of KiCad 9 (`version 20241229`). KiCad 10 opens it. Generator = our name, never "pcbnew". Position x + 100, 100 - y, because y goes down there. The id of each object is our Guid.
- **Layer numbers** (KiCad 9): F.Cu 0, F.Mask 1, B.Cu 2, B.Mask 3, F.SilkS 5, B.SilkS 7, F.Paste 13, B.Paste 15, Edge.Cuts 25, B.CrtYd 29, F.CrtYd 31, B.Fab 33, F.Fab 35. KiCad has an even number of copper layers, so a one-layer board = F.Cu empty.
- **Project file** `.kicad_pro`: our limits in `board.design_settings.rules` (min_clearance, min_track_width, min_copper_edge_clearance, min_hole_clearance, min_hole_to_hole, min_through_hole_diameter, min_via_annular_width, min_via_diameter, min_text_height, min_text_thickness) and in `net_settings.classes[0]`. In `rule_severities`, ignore lib_footprint_issues, lib_footprint_mismatch, missing_courtyard: they speak about the library of KiCad.
- **Read** versions 20241229 and 20260206 only, the two releases. A test version between them is refused with a clear text. Nets come by number and name in 9, and by name only in 10: accept both. Limits: 16 MiB, 64 levels of brackets. Unknown words are counted and shown.
- A KiCad board is read only in our app. Copper belongs to KiCad. Differences of outline, holes and connectors come as orange proposals. Nothing is applied silently.
- **Judge**: `eng/kicad-judge/run.js` calls `kicad-cli pcb drc --format json --severity-all --exit-code-violations --refill-zones`. Exit 0 = no fault, 5 = faults. Commit the numbers and the KiCad version, never a KiCad file. If KiCad is absent, the script says "absent" and fails.
- KiCad is GPL. Take no code, no file and no message definitions. Its names of checks are facts and can be used.
- `.kicad_sch` comes last. The board alone already holds the nets.
- KiCad has no official Android app. The tool for fine boards is on the PC only.

## 10. Screens
Entry: space "Assembler", tool "Circuit" (in Plus and in Câbler). The board opens as a page, like the sheet page. Three views of one thing: **Schéma**, **Tracé**, **Dans la boîte**. Cyan = in hand, orange = proposal of the assistant. Copper above = pale gold, full. Copper below = blue-grey, hatched. The pattern also gives the difference, not only the colour.

**PC**: page in the full width, ring on the object, bar of tools below, wheel to zoom, one key to change the layer. The answer card opens near the object. The person can move it and dock it at the right or at the bottom.

**Phone**: same functions. The app reads and writes the KiCad file on both devices and starts KiCad on none. One finger touches or draws, two fingers move and zoom. Drawing is by touches: pad, points, pad. A magnifier above the finger shows the point. A target of 48 dp is 7.62 mm: pins at 2.54 mm need zoom 3 (52 x 24 mm visible) and pins at 1.27 mm need zoom 6 (26 x 12 mm). The touch takes the nearest pad, so a smaller zoom also works. "Terminé" is the main button.

| State | Text |
|---|---|
| Empty, no board | Pas encore de circuit. Choisis une plaque de ta boîte, ou crée-en une. [Choisir une plaque] [Créer une plaque] |
| Empty, no list | Il faut d'abord dire ce qui est relié. [Ouvrir les branchements] |
| Plate refused | Cette plaque n'est pas plate, ou son épaisseur change. Choisis-en une autre. |
| Parts not placed | 3 pièces à poser. Touche une pièce, puis le circuit. |
| Connections left | Il reste 2 branchements à tracer. |
| Running over 1 s | « Calcul : 0,8 s sur 2 s. » (`screens.md` 2.5) |
| Running over 10 s | Le calcul continue. Tu peux dessiner. [Arrêter] |
| Bon | Bon. Tout est relié et les distances sont respectées. Calculé, pas mesuré. |
| Refusé, gap | Refusé. Ces deux pistes sont à 0,18 mm. Il faut 0,30 mm. [Voir] [Corriger] |
| Refusé, joint | Refusé. Ce joint est trop mince. Prolonge la piste jusque dans la pastille. [Voir] |
| Refusé, heat | Refusé. Avec 10 A, cette piste chauffe de plus de 120 °C. Largeur conseillée : 22,05 mm, ou une zone de cuivre. |
| Refusé, supply | Refusé. La batterie pleine donne 8,4 V. Ce moteur accepte 7,4 V au plus. |
| Ça dépend, chip | Ça dépend de l'air dans la boîte. À 1 A, la puce sera entre 60 °C et plus de 150 °C. Sa limite est 150 °C. |
| Ça dépend, posts | Ça dépend. Les pieds en PLA peuvent chauffer jusqu'à 89 °C. Le PLA ramollit entre 54 et 57 °C. |
| Pas vérifié, pins | Pas vérifié. L'ordre des broches de J1 n'est pas confirmé. [Voir] [Je confirme] |
| Pas vérifié, fast | Pas vérifié. Donne la vitesse de ce signal. |
| Périmé | Périmé. La boîte a changé depuis ce résultat. [Recalculer] |
| Making not chosen | Fabrication : pas choisie. [Choisir un fabricant] |
| Files refused | 1 point refusé, 1 pas vérifié. [Voir] [Récupérer quand même] |
| Files ready | Fichiers prêts. Compare l'image du fabricant avec celle-ci avant de payer. |
| Above 30 V | L'app ne dessine pas de circuit au-dessus de 30 V. |
| KiCad too new | Ce fichier vient d'une version de KiCad que je ne connais pas encore. Je ne l'ouvre pas à moitié. |
| KiCad, unknown parts | Circuit ouvert. 4 éléments ne sont pas compris, donc pas vérifiés. |
| Error | Le calcul s'est arrêté ici : [lieu]. Ton dessin n'a pas changé. [Recalculer] |

All texts are entries of the language file.

## 11. Milestones
**P1. One layer, a LED and a resistor.** Board 40 x 20 x 1.6 mm, 5 V supply, 3 nets, 6 pads, coordinates in case 4. No screw: it lies on posts of 5 mm in a pocket of 41 x 21 mm (gap 0.4 to 0.6 mm on each side with the maker tolerance). The person places, draws, checks and takes the files, on PC and phone. Proof: cases 1 to 11, 23 to 26, KiCad finds 0 fault, the independent reader finds the same 3 nets. He sees it at the next big stop and can draw it alone. An order is his choice and his money.
*Stop rule:* if drawing by touch fails in two different ways, keep placement and "Terminé" on the phone, and drawing by points on the PC. Write it as a gap.

**P2. Two layers, a motor driver.** Board 30 x 25 x 1.6 mm, supply 12 V ±5 %, motor 0.65 A RMS, limit resistor 30 kohm. Proof: cases 12 to 19 and 27 to 31. Calculated layout, origin lower left:

| Part | Pads |
|---|---|
| U1 DRV8871, centre (15, 13) | left x 12.3: 1 GND y 14.905, 2 IN2 13.635, 3 IN1 12.365, 4 ILIM 11.095; right x 17.7: 5 VM 11.095, 6 OUT1 12.365, 7 PGND 13.635, 8 OUT2 14.905; heat pad GND with six vias 0.3/0.7 at x 14.35 and 15.65, y 11.7, 13, 14.3 |
| J1 supply, hole 1.2, pad 2.4 | GND (12, 4.5), +12V (17.08, 4.5) |
| J2 motor, hole 1.2, pad 2.4 | OUT1 (25, 10.46), OUT2 (25, 15.54) |
| J3 orders, hole 1.1, pad 1.7 | IN2 (2.5, 15.54), IN1 (2.5, 13), GND (2.5, 10.46) |
| C2 47 µF 35 V, hole 0.8, pad 1.4 | + (23.75, 3.8), GND (26.25, 3.8) |
| C1 0.1 µF 0805, pads 1.0 x 1.3 | +12V (18.7, 9.65), GND (16.8, 9.65) |
| R1 30 kohm 0805, pads 1.0 x 1.3 | ILIM (11.15, 9.65), GND (9.25, 9.65) |
| Bare holes 3.2 | (3.5, 3.5), (3.5, 21.5), (26.5, 21.5) |

| Net | Width | Points on the top side |
|---|---|---|
| +12V | 1.5 | (17.08, 4.5) (17.78, 3.8) (23.75, 3.8); and (17.08, 4.5) (18.7, 6.12) (18.7, 9.65) |
| +12V | 0.6 | (18.7, 9.65) (18.7, 10.095) (17.7, 11.095) |
| OUT1 | 0.6 then 1.5 | (17.7, 12.365) (20.5, 12.365); then (22.405, 10.46) (25, 10.46) |
| OUT2 | 0.6 then 1.5 | (17.7, 14.905) (20.5, 14.905); then (21.135, 15.54) (25, 15.54) |
| GND | 0.6 | (17.7, 13.635) (15, 13.635); and (12.3, 14.905) (15, 14.905) |
| GND | 0.5 | (9.25, 9.65) to a via (7.8, 9.65); and (16.8, 9.65) to a via (15.1, 9.65) |
| ILIM | 0.3 | (12.3, 11.095) (11.15, 9.945) (11.15, 9.65) |
| IN1 | 0.3 | (12.3, 12.365) (9, 12.365) (8.365, 13) (2.5, 13) |
| IN2 | 0.3 | (12.3, 13.635) (9, 13.635) (7.095, 15.54) (2.5, 15.54) |

Below: one ground plane, gap 0.30.
*Stop rule:* if the router is not finished after two methods, keep drawing by hand. The board does not need it.

**P3. The small robot.** Board 100 x 70 mm for the second test robot of the walk (`sol-chocs-marche`, six legs with two joints): 12 servos. Each of the 4 connectors feeds 3 servos, in this order: leg 1 joint 1, leg 1 joint 2, leg 2 joint 1, leg 2 joint 2, and so on. Currents: the RMS value of each servo in the motion K28 (`electronique`, EL-21), and the rated current x 1.1 as the high side. The board holds modules, not bare chips. The plan does not fix the battery. Use the battery of the robot sheet if it names one. If not, use a 2-cell LiFePO4 battery (5.0 to 7.3 V), inside the 4 to 7.4 V of the servo. A full 2-cell lithium-ion battery (8.4 V) is refused. The 5 V module must raise and lower the voltage. Reading of KiCad files comes here. Proof: cases 20 to 22 and 32. Body sizes are "supposé" until each sheet is read:

| Body | Limits x, y (mm) |
|---|---|
| Battery connector | 1-15, 13-41 |
| Fuse | 16-36, 31-39 |
| Switch connector | 14-24.16, 42-50.2 |
| Large capacitor | 20-30, 19-29 |
| Controller module | 40-95, 21-49 |
| 5 V module | 40-57, 50.5-62.5 |
| Servo line adapter | 60-80, 50-62 |
| Position sensor | 42-57, 8.5-18.5 |
| 4 servo connectors (3 servos each) | 10-20, 63-69; 80-90, 63-69; 10-20, 1-7; 80-90, 1-7 |
| 6 foot contacts | 22-30, 31-39 and 70-78 at y 63-69; the same three at y 1-7 |
| M3 holes | (4, 4), (96, 4), (4, 66), (96, 66) |

Smallest distance between bodies: 1.0 mm. Screw heads: 3.25 mm from each body. Power zone 13 mm wide, in copper of 70 µm. In 35 µm it is "ça dépend" (case 20).
*Stop rule:* if our rules cannot check a necessary part, it goes to a module or to KiCad.

**Fallback for the whole topic:** if P1 is parked, keep the board as a part of the box and write a KiCad start file (outline, holes, connectors, nets). The person draws the copper in KiCad on the PC. PCB0 to PCB4b and PCB11 already give this.

## 12. What the app never says
That a board works, that a battery is safe, that a maker accepts the files, that a radio or USB line is correct. It says "calculé, pas mesuré".

## 13. Repository lines to change
1. `docs/limits.md`, "Opened since 2026-12-22": electricity is in the plan (done in `main`). Row S9.1 writes the limits of the board there: at most two layers and 30 V; more layers, USB, radio and mains stay out. Q52 opened this subject.
2. `docs/limits.md`, "The rules of construction" (each domain keeps its own model; the app starts no external program): no change. Cite it in text A.
3. `Design.Tests/Governance/DeterminismCallGateTests.cs:41-42`: add `Design.Boards`.
4. `Design.Tests/Governance/DependencyDirectionGateTests.cs:1219` and `:1259`: add it; `:1205`: no package. It references only `Design.Values`, and no package. It gets its own rule: one permitted reference.
5. `Design.Tests/Governance/BuiltAssemblyReferenceTests.cs:45` and `:53`: add it to the two lists.
6. `Design.Tests/Hosting/DocumentWriteGateTests.cs:44`: add it to the list.
7. ADR-0118 (lines 22, 44, 70) and ADR-0162:92 say that electrical schematics stay out. S5.1 owns the change of ADR-0118, also for the board (`registry.md` 15.3). ADR-0162 stays.
8. `CLAUDE.md`, "Authority diagram": no change. The sentence of P0.280 already names the calculation blocks.
9. `Design.Core/Hosting/ParameterBinder.cs:152`: no change.
10. `Design.Contracts/Schema/FieldSchema.cs:20`: the records need Length only. For temperature and current use the kinds that B2.1 adds.
11. `Design.Contracts/Document.cs`: new optional collections.
12. `docs/diagnostics.md`: the ten codes, in the same change.
13. `docs/CURRENT-STATE.md:9768-9769` repeats the old statement. Correct it with a new entry.
14. A codebase review is due after more than 30 product milestones (`CodebaseReviewGateTests.cs`, ADR-0823). Plan one before PCB20.

## 14. Choices for the next big stop
1. Name "Circuit", with the views "Schéma", "Tracé", "Dans la boîte".
2. Copper above in pale gold, copper below in blue-grey with hatching.
3. Gap of 0.30 mm by default.
4. Track limit of 10 °C.
5. Quarter turns only. 45 degrees can come later.
6. Board of at most 200 x 200 mm.
7. No general auto-router.
8. Refused files need a second touch and carry the word REFUSE.
9. Default maker sheet "Prudent", with no name of a maker.
10. Bought modules for the controller, the 5 V supply and the position sensor.
11. The driver chip is hard to solder with an iron. Recommended: hand soldering for level 1; assembly by the maker or a bought module for level 2.
12. KiCad 9 format for the files we write.
13. KiCad runs on the development PC only. The "feu vert" message holds one line with version, checksum and folder outside the repository. The download waits for his yes to that line. S9.15 installs it.
14. The KiCad diagram file comes last.
15. A 2-cell LiFePO4 battery as the reference of the robot board.

## 15. Sources
- Plan and rules: `plan.md`, sections « L’électronique, aussi par petits cas » and « L’ordre proposé »; `annex.md`; `r11.txt`.
- Track heat: Brooks and Adam 2015, Eq. 3-2 and Table 5-1. PDF read.
- Gerber Layer Format 2026.05 and XNC 2021.11, Ucamco, all rights reserved. PDF read. https://www.ucamco.com/en/gerber
- DRV8871 sheet SLVSCY9B, Texas Instruments. PDF read. Hot resistance 610 and 500 mohm: car version Q1, read in its sheet (`faits-a-confirmer` 3.1, row 42).
- Makers: https://jlcpcb.com/capabilities/pcb-capabilities and https://community.aisler.net/t/2-layer-1-6mm-hasl-design-rules/3735. Read as extracts.
- Position file: https://jlcpcb.com/help/article/pick-place-file-for-pcb-assembly. Extract.
- KiCad: https://docs.kicad.org/10.0/en/cli/cli.html, https://dev-docs.kicad.org/en/file-formats/sexpr-pcb/, source branches 9.0 and 10.0 (GPL, names and versions only). Libraries: https://www.kicad.org/libraries/license/ (CC-BY-SA 4.0 with an exception).
- Servo: https://docs.waveshare.com/ST3215_Servo: 4 to 7.4 V, 0.65 A rated, 2.5 A blocked, 1 Mbit/s.
- Voltage table IPC-2221C and hole classes IPC-2222: third-party copies. The standards are paid and were not read.

## 16. What is still weak
1. No KiCad, viewer or maker read the files.
2. The one-layer Gerber case is my reading of the specification.
3. The track formula was fitted on 70 and 105 µm copper. Its use at 35 µm is an extension. Real copper can have up to 29 % more resistance.
4. The air values 8 and 25 W/m²K come from radiation and still-air formulas, not from a measure. The bracket for a small board stays wide.
5. The cooling by wires, screws and part bodies is an estimate. It can only move the limit of "refusé", never create a "bon".
6. Two servo sheets disagree on the rated current (0.65 A, or 1.0 to 1.2 A). With 1.2 A a connector of three servos takes 3.6 A, more than it accepts. Read the sheet of the bought servo.
7. The pin order of the servo connector is read in the maker sheet (`faits-a-confirmer` 3.1, row 5). Its current, 3.0 A, comes from a search result only.
8. Drawing with a finger at this scale has no study behind it. No time was measured on the phone.
9. The switching heat of the driver uses the dead time of the sheet, because rise and fall times are not in its table.

# CASES
- CASE 1, pad gap, level 1. J1: two round pads of 2.0 mm at (5, 11.27) and (5, 8.73). Answer: 0.540 mm, the smallest gap of the board. LED pads of 1.9 mm at (30, 11.27) and (30, 8.73): 0.640 mm. Next gap of the board: 1.290 mm. Class: formula. Tolerance: none, whole numbers. Errors to put in: radius used as diameter (1.540 at J1); gap of one net counted; 0.540001 must be refused and 0.540000 accepted.
- CASE 2, gap that needs a square root. Track 0.3 mm wide from (0,0) to (10,10), round pad 1.0 mm at (6,4). Answer: 0.7642136 mm; 0.764213 accepted, 0.764214 refused. Rectangle 2 x 1 mm at (6,4): 0.203553. Pad of 1.0 mm at (11,12), past the end of the track: 1.586068. Class: formula. Tolerance: none. Errors to put in: distance to the infinite line (0.057107 for the last pad); float in place of whole numbers.
- CASE 3, copper to edge, level 1. Board 40 x 20 mm. Nearest copper: left side of the J1 pads, 4.0 mm. Class: formula. No tolerance. Error to put in: edge measured from the centre (5.0).
- CASE 4, connections, level 1. Pads: J1.1 (5,11.27), J1.2 (5,8.73), R1.1 (12,15), R1.2 (22.16,15), D1.A (30,11.27), D1.K (30,8.73). Tracks of 0.5 mm: +5V (5,11.27) (5,14) (6,15) (12,15); LED_A (22.16,15) (29,15) (30,14) (30,11.27); GND (30,8.73) (30,6) (29,5) (6,5) (5,6) (5,8.73). Answer: 3 nets, 3 connections, 0 missing, 0 short. Lengths 10.144214, 10.984214, 31.288427 mm. Resistance 9.99, 10.82, 30.82 mohm at 20 °C. Remove GND: exactly 1 missing. Put R1.2 on net +5V: at least 1 short and 1 missing. Class: law. Tolerance 0.000001 mm on length, 0.01 mohm on resistance.
- CASE 5, copper area, level 1. Six pads alone: 2*pi*(1.0^2 + 0.95^2 + 0.85^2) = 16.4934 mm2 (formula). Pads and tracks painted together: 39.925 mm2 (converged at three resolutions: 39.9265, 39.9252, 39.9251). Tolerance 0.02 mm2. One track 1 x 10 mm with round ends: 10.7854 mm2. Errors to put in: square track ends (11.0); one flash forgotten.
- CASE 6, side and scale of the files, level 1. Copper limits seen from the top: x 4.0 to 30.95, y 4.75 to 15.85 mm. A mirrored file gives x 9.05 to 36.0. A file read in inches is 25.4 times larger. Expected text for J1.1: X5000000Y11270000D03*. Drill file of bare holes: T01C0.8, T02C1.0, T03C1.1, two holes each, and X5Y11.27 under T03. Counts: 6 flashes, 6 mask openings, 6 bare holes, 0 plated, no plated file, no paste file. The mask file has negative file polarity. Class: published format. No tolerance. Errors to put in: mirror the underside; swap 3.6 and 4.6 digits; bare holes in a plated file; another origin for the drill file; positive mask polarity.
- CASE 7, LED current. Supply 5 V ±5 %, resistor 330 ohm ±5 %, LED 2.0 V (1.8 to 2.2). Answer: 9.09 mA, from 7.36 to 11.01. Heat in the resistor 27.3 mW, from 18.8 to 38.0. Track heat at 11 mA in 0.5 mm: below 0.01 °C, so bon. Class: law. Tolerance 0.01 mA. The LED voltage range is a set value. Errors to put in: forget the LED voltage (15.2 mA); reverse the LED (0 mA).
- CASE 8, hole size. Pin 0.66 mm square: diagonal 0.9334. Hole 1.0 can be 0.92: refused. Hole 1.1 can be 1.02: gap 0.087, accepted. LED 0.55 square: hole 1.0, gap 0.142. Resistor 0.65 round: hole 0.8, gap 0.070. Class: formula. No tolerance. Errors to put in: use the side in place of the diagonal; use + 0.08 (the LED gets a hole of 0.9 and a gap of 0.042; the step of 0.1 hides this error for the two other leads).
- CASE 9, ring on one layer. Hole/pad 1.1/2.0, 1.0/1.9, 0.8/1.7: ring 0.450 mm, exactly the limit, accepted. Pad 1.999998 with hole 1.1: refused. The same pads with plated holes: limit 0.30, accepted. Error to put in: apply the plated limit to a one-layer board.
- CASE 10, height in the box, level 1. Inside height 20 mm, posts 5 mm, board 1.6 mm ±10 %, highest part 11.0 mm. Free height 2.40 mm, from 2.24 to 2.56: bon. Part of 13.5 mm: from -0.26 to +0.06, ça dépend, and the app names the thickness of the board. Part of 14 mm: from -0.76 to -0.44, refusé. Class: formula. Error to put in: forget the thickness of the board (4.0).
- CASE 11, pin order. The two pins of J1 are exchanged in the footprint and no proof is given. Answer: pas vérifié; the pack comes out only after 'Récupérer quand même', with REFUSE in its name. With a proof and pins still opposite to the connection list: refusé, one fault at J1. Class: law. Errors to put in: accept a footprint because the number of pins is right; let the assistant press the button.
- CASE 12, track heat, 35 µm copper, limit 10 °C, answers as formula / low / high. The high value uses 30 µm, the low value 40 µm. 1.42 A in 0.508 mm: 10.05 / 2.50 / 19.70. 1 A in 0.5: 5.08 / 1.26 / 9.95, bon. 2 A in 1.0: 9.15 / 2.27 / 17.94, ça dépend. 2 A in 1.2: 7.42 / 1.90 / 13.88, ça dépend. 2 A in 1.4: 6.21 / 1.63 / 11.25, ça dépend. 2 A in 1.55: 5.53 / 1.47 / 9.83, bon. 2.8 A in 0.508: 39.08 / 9.70 / 76.61, ça dépend. 10 A in 0.5: 507.6 / 126.1 / 995, refusé. 7.8 A in 13: high 11.25, ça dépend. Exact widths: 1 A 0.498, 2 A 1.530, 2.13 A 1.684, 3 A 2.892, 10 A 22.045 mm. Air: 1 A in 0.5 with air of 45 °C at most and PLA: 54.95, above 54, so ça dépend. Class: published formula. Tolerance 0.01 °C and 0.001 mm. Errors to put in: millimetres in place of thousandths of an inch; peak in place of RMS; exponent 1.0; 70 µm for a 35 µm board; 35 µm on the high side (2 A in 1.4 mm becomes a false bon, 9.65); 35 µm on the low side (2.8 A in 0.508 becomes a false refusé, 11.09); the tolerance of the maker forgotten (2 A in 1.4 mm becomes a false bon, 9.42); the air forgotten (the last line becomes a false bon).
- CASE 13, power with square roots only. 20^1.15 = 31.346170753. The method with 30 roots gives 31.346170701. Largest relative error from 0.5 to 20000: 5.6e-9. The bits must be equal on Windows, Linux, macOS and the phone. Class: formula. Error to put in: a call to Math.Pow must make the determinism gate fail.
- CASE 14, short neck and via. 2 A through 0.6 x 2 mm in 35 µm, taken as 0.48 mm and 30 µm: at most 0.533 °C more. Through 10 mm: 13.324. One via 0.3 mm, 18 µm, 1.6 mm long: 0.219 °C at 2 A, 5.468 at 10 A. Section of the via: 0.017982 mm2, equal to a track of 0.514 mm. The word of the via is pas vérifié while the maker sheet gives no copper for it; the number is tested with a made-up maker sheet of state `sheet`. Class: law with no cooling, so an upper bound. Tolerance 1 %. Errors to put in: L in place of L squared; the factor 8 forgotten; the drawn width and 35 µm (0.251).
- CASE 15, current limit of the driver. DRV8871, 30 kohm ±1 %: 2.13 A, from 1.95 to 2.32. 33 kohm: 1.94 A, from 1.77 to 2.11. Resistor below 15 kohm: refusé. With the motor blocked at 2.32 A, the tracks of 1.5 mm rise by 13.81 °C at most: ça dépend, named 'moteur bloqué'. Class: published formula. Tolerance 0.01 A. Error to put in: resistor in ohm in place of kohm.
- CASE 16, chip heat. (a) Example of the TI sheet: 0.8 A, 0.72 ohm, 48 °C/W, air 58 °C: 0.461 W and 80.1 °C (sheet: 80). Tolerance 0.5 °C. (b) Board of level 2, air 40 °C, limit 150 °C, step 0.5 mm. Total resistance 35.5 to 141.0 °C/W. 0.65 A: 48 to 131 °C, bon. 1 A: 60 to 226, ça dépend. 2.13 A: 131 to far above 150, ça dépend. Bon up to 0.71 A, refusé from 2.34 A. (c) Same board with a ground zone also above: 23.3 to 110.2 °C/W, bon up to 0.85 A, refusé from 2.89 A. Class: no single answer, a low and a high. Tolerance 8 % against a second program, and the high value must not rise when the step becomes finer. Errors to put in: 41.1 °C/W of the sheet alone (94 °C at 1 A, a false bon); the idle current forgotten.
- CASE 17, neck of the ground plane. Plane 20 x 10 mm, 0.30 mm from the edge, gap 0.25, minimum neck 0.25. A track of 0.5 mm goes up at x = 10 and leaves a neck n. n = 0, 0.10, 0.20: cut at step 0.05. n = 0.24, 0.245: cut at 0.0025. n = 0.249, 0.250, 0.251: not decided, text 'ça dépend'. n = 0.255, 0.26: joined at 0.0025. n = 0.30: joined at 0.0125. n = 0.35, 0.40: joined at 0.05. Copper before gaps: 182.36 mm2. Class: formula for the truth, converged for the grid. 'Joined' below 0.25 or 'cut' above 0.25 is a fault. Errors to put in: remove h/2 from the proof test; paint the gaps after the tracks.
- CASE 18, finish one connection. Grid 0.5 mm, (0,0) to (10,3), nothing in the way: 14 straight, 6 diagonal, 1 turn, cost 14*408 + 6*577 + 408 = 9582, length 11.242641 mm. Wall track 0.5 mm from (5,-4) to (5,4), distance 0.55 mm from its edge: grid 0.5 cost 11989, length 13.192388; grid 0.25 cost 22515, length 13.045942. A closed box round the target: 'no path found', never 'impossible'. Class: shortest path on the grid, by another program. Tolerance: none on cost, 0.000001 mm on length. Errors to put in: cut a corner (the wall does not show it; a round pad of 0.5 mm at (5.78, 4.72) beside the way (0,0) to (10,10) does: cost 12595, not 11540); order of ties from a hash table; the turn forgotten (9174).
- CASE 19, footprint HSOP-8 of the driver. Pads 1.55 x 0.6, pitch 1.27, rows 5.4 apart, heat pad 2.95. Gap pad to pad 0.670 mm, pad to heat pad 0.450 mm, mask bridge 0.570 mm between pads and 0.520 mm to the heat pad. All pass. Pin 2 = IN2, pin 3 = IN1. Class: formula from the sheet. Errors to put in: exchange IN1 and IN2; rows measured outside to outside.
- CASE 20, currents of the robot board. 12 servos at 7.4 V: at rest 1.8 A, rated 7.8 A, all blocked 30 A. One connector of 3 servos: 0.45, 1.95, 7.5 A. High side of the rated current, 10 %: connector 2.145 A, all 8.58 A. Widths come from the high current and the thin copper: 1.75 mm in 35 µm for a connector; for the power zone 16.95 mm in 35 µm or 9.40 mm in 70 µm. Zone of 13 mm: in 35 µm the high value is 13.61 °C, ça dépend; in 70 µm 6.81 °C, bon. Zone 13 x 60 mm: 2.27 mohm, 17.7 mV and 0.14 W at 7.8 A. Class: formula with values of a sheet. Tolerance 0.01 A and 0.01 mm. Errors to put in: the blocked currents added as a permanent current; 7.8 A as the high side.
- CASE 21, KiCad go and return. Level 1 board written, read again by our reader: 0 difference. J1.1 must be at (105, 88.73) in the file. J1 moved by 1 mm in the file: exactly 1 difference. J1 pins exchanged: exactly 1. Outline 41 mm wide: 1 proposal, nothing applied. Version 20990101 and version 20251028: refused with E-KICAD-VERSION. A file above 16 MiB or with 65 levels: refused, the app stays alive. Nets by number and by name are both read. Class: law. No tolerance. Errors to put in: y not reversed (111.27, a mirrored board); new ids at each export.
- CASE 22, KiCad as judge, tests on the PC only. Correct boards of levels 1, 2, 3: exit code 0. One planted fault for each board, exit code 5 and the expected type: gap 0.18 mm = clearance; removed track = unconnected_items; crossing nets = tracks_crossing or shorting_items; ring 0.10 = annular_width; copper at 0.05 mm from the edge = copper_edge_clearance; holes at 0.1 mm = hole_to_hole; open outline = invalid_outline. Our check must name the same place. Class: agreement of two programs. KiCad does not judge heat, height or pin order. Tolerance 0.001 mm on the gap. Error to put in: KiCad absent must fail, not pass.
- CASE 23, out of date. A result is bon. Then the box becomes 0.1 mm lower, or a current, the air or the maker sheet changes: périmé. Undo the change: the fingerprint is the same again and the result is valid again. Class: law. Error to put in: leave the maker sheet out of the fingerprint.
- CASE 24, whole-number limits. Two shapes in opposite corners of a 200 x 200 mm board, in half-nanometres: differences 400000000, cross product at most 3.2e17, its square 117 bits. Example with a cross product of 4e14 (10 mm and 10 mm at a right angle): its square 1.6e29 as a long gives -2139167968544686080. Class: formula. Error to put in: long in place of Int128 must give a failed test.
- CASE 25, joint rule. Pad of radius 1.0 mm, track 0.5 mm wide, distance from the track end to the pad centre. 1.000000: joined. 1.000001 and 1.250000: touches only, refusé 'joint trop mince'. 1.250001: apart, connection missing. Class: law. No tolerance. Error to put in: joined because the shapes touch (a false bon).
- CASE 26, voltage gap. Line `voltage`: 24 V with 0.20 or 0.25 mm: pas vérifié, « Distance pour cette tension : une seule source ». At 12 V the maker gap of 0.15 decides, state `sheet`. The rule itself is tested with a made-up table of state `standard`: at 24 V 0.20 refusé and 0.25 bon, at 12 V 0.13 passes. Net at 31 V: a track is refused with E-BOARD-VOLTAGE. Class: published table, third-party copy. No tolerance. Errors to put in: use 0.13 up to 30 V; a table of state `unconfirmed` that gives bon.
- CASE 27, layout of level 2 (table in section 11). Answer: 7 nets, 22 pads, 15 connections, 0 missing, 0 short. Smallest gap 0.450 mm (signal pads to heat pad), next 0.495. Copper to edge 1.65 mm. Holes: 17 plated (8 of 0.3, 2 of 0.8, 3 of 1.1, 4 of 1.2) and 3 bare of 3.2; nearest holes 1.0 mm apart. Copper to screw heads 2.20 mm. Bodies 0.275 mm apart at least. Remove the ground plane: exactly 5 missing connections. Class: formula. Tolerance 0.001 mm. Error to put in: the plane joins a pad of another net.
- CASE 28, ground plane of level 2. The strip between J3.1 and J3.2 is 0.24 mm wide, so it counts as cut. The plane still joins all its holes by other ways: one piece at step 0.1 and at 0.05 mm. Region area 652.5 mm2; all copper below 672.1; all copper above 92.7. Class: converged. Tolerance 0.5 mm2. Error to put in: call the whole plane cut because one strip is cut.
- CASE 29, heat map against exact answers. (a) Board 30 x 25 mm, 1 W spread evenly: 83.33 °C with 8 W/m2K on each face, 26.67 with 25. (b) Strip 100 x 5 mm, 35 µm copper on both faces, 0.5 W at one end, 8 W/m2K: hot end 152.48 °C, far end 27.44; the map gives 150.7, 151.6, 152.0 at steps 1, 0.5, 0.25. (c) Disc of 5 mm radius, 1 W, very large plate: centre 15.71, at 20 mm 5.50; the map at 0.5 mm gives 15.70 and 5.45. Heat out equals heat in to 1e-6. Class: law. Tolerance 1.5 % at 0.5 mm. Errors to put in: one face forgotten; heat lost at the edge.
- CASE 30, posts in PLA, board of level 2, air 40 °C. PLA softens from 54 to 57 °C. Bon needs at most 54. Refusé needs a low value above 57. Posts of 5.5 mm. Chip on, motor stopped: at most 50.5 °C, bon. 0.25 A: 57.9, ça dépend. 0.65 A: 40 to 94, ça dépend. The last bon current with 54 is 0.15 A (0.163 with a full plate at the holes). Class: low and high of the heat map. Tolerance 8 %. Errors to put in: check the chip only and say bon; 57 as the limit of bon; read the map at the centre of the hole (0.195 A, a false bon).
- CASE 31, signal speed. 1 Mbit/s line of 200 mm: half a bit 500 ns, 20 round trips 56.74 ns, bon. Rise time 2 ns, no clock: bon up to 47 mm. 200 mm needs a rise of 8.51 ns or more. Speed unknown: pas vérifié with the question on the speed. Clock line with a rise of 2 ns and 70 mm: pas vérifié. Class: law of travel time and a common rule. Tolerance 0.1 ns. Error to put in: send each signal to KiCad.
- CASE 32, supply and connector of the robot. Servo range 4 to 7.4 V. Battery 8.4 V full: refusé. 5.0 to 7.3 V: bon. 1.95 A (high 2.145) in a servo connector, with the present data: pas vérifié for each wire, because the limits have one source. The calculation is tested with a made-up sheet of state `sheet`: 3.0 and 2.5 A bon, 2.0 A ça dépend, 1.5 A refusé. Class: values of a sheet; wire limits from a search result. No tolerance. Errors to put in: compare the nominal 7.4 V only; use 3.0 A for each wire; 1.95 A as the high side; an `unconfirmed` limit that gives bon.
- CASE 33, metal screw head. M3 head 5.5 mm at (3.5, 3.5). Track 0.5 mm wide whose centre line is 3.299 mm away: refusé. 3.300 mm away (2.75 + 0.30 + 0.25): bon. A countersunk or plastic screw uses its own head disc or none. Class: formula. No tolerance. Error to put in: check the hole only.

# PACKAGES
1. Before the 'feu vert' (planning, no code): one page 'Circuit' in the mock-up, with the three views, PC and phone, and the states of section 10. Also one line in the 'feu vert' message on the KiCad download: version, checksum, folder outside the repository.
2. PCB0. Decision texts A (block and numbers) and B (records, commands, owner of the outline; nothing in ADR-0118, S5.1 owns it), and the empty module `Design.Boards`. Files: `Design.Boards/`, `3DEngine.sln`, `Design.Core/Design.Core.csproj`, `Design.Tests/Governance/DeterminismCallGateTests.cs`, `DependencyDirectionGateTests.cs`, `BuiltAssemblyReferenceTests.cs`, `Design.Tests/Hosting/DocumentWriteGateTests.cs`, `docs/adr/`. Needs: W0. Proof: a planted Math.Pow and a planted project reference in the new module each make a gate fail.
3. PCB1. Expected answers of P1, by another agent. Files: `Design.Tests/Boards/Cases/`. Needs: PCB0. Proof: cases 1 to 14, 19, 21 to 26 and 33 calculated again with a Node.js script of its own; two hand checks. The programmer does not change these files.
4. PCB2. Shapes, exact gap, joint rule, outline chords, buckets. Files: `Design.Boards/`, `Design.Tests/Boards/`. Needs: PCB1. Proof: cases 1 to 5, 9, 24, 25; each planted error fails.
5. PCB3. Footprint sheets and first library, hole rule, mask and paste, pin order proof. Files: `Design.Values/Library/footprint/*.json` (our own drawings), `Design.Tests/Boards/`. Needs: PCB2. Proof: cases 8, 19, and the word of case 11; each value has a source and a state; a fresh agent compares each footprint with the page of its sheet.
6. PCB4a. Records and commands for board and footprint, and the reader of the plate face. Files: `Design.Contracts/Boards/`, `Design.Contracts/Document.cs`, `Design.Core/Commands/`, `Design.Core/Hosting/HandlerCatalog.cs`, `Design.Core/Queries/`, the two schema endpoints of `Design.Api.Http`, `StepHistory.cs`, `DiagnosticCodes.cs`, `docs/diagnostics.md`, one ADR in the same commit. Each package with the files of PCB4a (PCB4b, PCB5, PCB16) also writes one ADR. Pattern: commit 4b72eccd (screws, 27 files). Needs: PCB3 and Q71 conditions (all test projects open with the same drawing, review by another agent). Proof: save, open, undo and redo give the same document; a plate that is not flat is refused with its reason.
7. PCB4b. Records and commands for parts and diagram places, and the adapter to the connection list. Same files as PCB4a. The list of kinds gets `resistor` (ohm, tolerance, wattsMax), `led` (voltsLow, voltsHigh, ampsMax), `capacitor` (farad, voltsMax) and `header`. Needs: PCB4a and electronics step 2. Proof: as PCB4a; a part removed from the list leaves its copper with the mark 'liaison supprimée'.
8. PCB5. Records and commands for tracks and printed text. Same files as PCB4a. Needs: PCB4b. Proof: case 4 through the commands; one undo removes one whole connection; an old file still opens.
9. PCB6. `CheckBoard`: rules of section 6 for one layer, maker sheets, five words, fingerprint. Files: `Design.Boards/`, `Design.Core/Queries/`. Needs: PCB5. Proof: cases 1 to 5, 8, 9, 25, 26, 33, the word of case 11, and case 23 for the current, the air and the maker sheet; each check that did not run is listed in the answer.
10. PCB7. Heat of tracks, width from the current, necks, resistance back to the connection list. The network of `Design.Electric` gets an LED: a fixed voltage drop, low and high, and no current in reverse. Files: `Design.Boards/`, `Design.Electric/`. Needs: PCB6. Proof: cases 7, 12, 13, 14.
11. PCB8a. Page of the board, read only: three views, layers, missing connections, zoom. Files: new `Client.App/BoardPage.cs`, `Ui/WindowUi.BoardPage.cs`; patterns `SheetPage.cs` and `Ui/WindowUi.SheetPage.cs`. Needs: PCB6, W5. Proof: pictures at PC size and phone size.
12. PCB8b. All states and their French texts, and the answer card. Files: as PCB8a and the language file. Needs: PCB8a. Proof: one picture for each state of section 10, on both sizes.
13. PCB9a. Place parts: drag, type x/y, turn, side, lock, undo. Files: `Client.App/BoardActions.cs`, `Ui/WindowUi.Ring.cs`, `Ui/WindowUi.Command.cs`. Needs: PCB8b. Proof: a script of touches places the three parts of level 1 on the PC and on the phone.
14. PCB9b. Draw tracks: points, width, move a point, magnifier. Files: as PCB9a. Needs: PCB9a. Proof: a script of touches draws the level 1 board on both devices, and the document equals case 4.
15. PCB10. Link with the box: simple bodies, height above and below, connector and opening, copper picture on the plate. Files: `Client.App/SessionImages.cs`, `Design.Core/Queries/`, the checks of the box. Needs: PCB9b and electronics step 3. Proof: case 10, and the box part of case 23: a change of the box makes the result périmé. A codebase review follows.
16. PCB11. Decision text D and the KiCad writer (board and project file). Files: `Design.Boards/Kicad/`, `Design.Core/Export/`. Needs: PCB6. Proof: position part of case 21; same bytes at each export.
17. PCB12. KiCad as judge. Files: `eng/kicad-judge/run.js`, committed numbers. Needs: PCB11 and the yes of the owner to the KiCad line of the 'feu vert' message. First step: install KiCad for the present user, from the checked file. Proof: case 22 for level 1. Without the yes: park this package only, and write that no other program judged the board.
18. PCB13a. Our single-line font, automatic print, copper text. Files: `Design.Boards/Text/`. Needs: PCB6. Proof: each letter has a line of 0.15 mm or more at a height of 1.0 mm; no print nearer than 0.15 mm to an opening; 'DESSOUS' reads from below.
19. PCB13b. Decision text C, Gerber and drill writer. Files: `Design.Boards/Maker/`, `THIRD-PARTY-NOTICES.md`. Needs: PCB13a. Proof: cases 5 and 6 on the text itself.
20. PCB14. Independent reader of Gerber and drill files, by another agent that reads only the published format. Files: `Design.Boards/MakerReader/`. Needs: PCB13b. Proof: finds 3 nets, 6 holes and 39.925 mm2; finds each planted error of case 6.
21. PCB15a. Maker pack, parts list, positions, lis-moi, refused state and 'Récupérer quand même'. Files: `Design.Core/Export/BoardExport.cs`, `Design.Api.Http/Endpoints/ExportEndpoint.cs`, `DesignSurface.cs`, `Design.Cli/Cli.cs`, `Client.App/SheetExports.cs` and `PhoneFiles.cs` as patterns. Needs: PCB13b, PCB14, PCB10. Proof: cases 11 and 23; the same board gives the same bytes; the pack saves on PC and phone.
22. PCB15b. 1:1 paper, blank card, first power-up sheet. Files: `Design.Core/Export/PdfExport.cs` as pattern, page. Needs: PCB15a. Proof: the line of 50 mm is 50 mm in the PDF; each line of the sheet shows a low and a high value.
23. SHOWN, NO STOP: P1. Review of two pages, pictures on PC and phone, score of cases 1 to 11 and 23 to 26. No board enters the cross-platform probe here. For the boards, only S10.9 changes the probe. The owner sees it on the page « où on en est ». He draws the LED board alone at the next big stop (S10.9). He decides if he orders it.
24. PCB16. Expected answers of P2 by another agent, then vias, second side, plane and power zone records, painter order. Files: as PCB4a and PCB5. Needs: P1. Proof: case 27; screen, Gerber reader and KiCad show the same copper.
25. PCB17. Neck search with fine windows, largest disc, lonely copper, spokes. Files: `Design.Boards/`. Needs: PCB16. Proof: cases 17 and 28; time and memory measured on the phone for the largest board. No phone: write 'pas essayé sur le téléphone', and the next stop row measures it.
26. PCB18a. Heat map of the board, low and high. Files: `Design.Boards/`. Needs: PCB16. Proof: case 29 against the exact answers, then cases 16 and 30.
27. PCB18b. Connector current by wire, supply range, voltage gap, signal speed, driver limit. Files: `Design.Boards/`. Needs: PCB16. Proof: cases 15, 20, 26, 31, 32.
28. PCB19. Finish one connection, then all, as proposals. Files: `Design.Boards/`, `Window/ProposalView.cs` (the preview of a proposal, made by B2.13). Needs: PCB17. Proof: case 18; same path on PC and phone; each result passes CheckBoard again.
29. PCB20. A codebase review, then the motor driver board drawn in the app with window commands only, KiCad judge, pictures. No new function; each lack becomes a package. Needs: PCB17 to PCB19. Proof: cases 12 to 19 and 27 to 31.
30. PCB21. KiCad reader and comparison with proposals. Files: `Design.Boards/Kicad/`, `ReadKicadBoard` query, page. Needs: PCB11, PCB16. Proof: case 21; files that are cut, too deep or too large are refused and the app stays alive.
31. PCB22. The robot board drawn in the app, with modules, inside the second test robot of the walk. Needs: PCB18a to PCB21, the currents of the calculated walk, and the sheets of the modules. Proof: cases 20 and 32, and CheckBoard; cases 21 and 22 only if PCB21 and PCB12 are done; list of what stays pas vérifié.
32. BIG STOP P3, 'la première carte'. Review, pictures, list of values that are only supposed. The owner decides on an order. After a real board, he can fill the power-up sheet. It is never mandatory.
33. PCB23, last and optional: write the diagram for KiCad (`.kicad_sch`) with a label on each pin. Proof: KiCad finds no difference between diagram and board.

# RULES TO CHANGE
- `docs/limits.md`, "Opened since 2026-12-22": electricity is in the plan (done in `main`). Add the limits of the board there: at most two layers and 30 V, and what stays out: more layers, USB, radio, mains.
- `docs/limits.md`, "The rules of construction": no change. Each domain keeps its own model; `Design.Boards` respects it. Cite it in decision text A.
- The same part: the app starts no external program. The app starts no KiCad; only a script in `eng/` does.
- Design.Tests/Governance/DeterminismCallGateTests.cs:41-42: add `Design.Boards` to LogPathProjects.
- Design.Tests/Governance/DependencyDirectionGateTests.cs:1219: the exact list of references of Design.Core must accept `Design.Boards`; :1259: add it to the list Kernel; :1205: no package. It references only `Design.Values`, and no package. It gets its own rule: one permitted reference.
- Design.Tests/Governance/BuiltAssemblyReferenceTests.cs:45 and :53: add `Design.Boards` to the two lists.
- CLAUDE.md, section 'Authority diagram': no change. The sentence of P0.280 already names the calculation blocks.
- Design.Core/Hosting/ParameterBinder.cs:152 (ADR-0016 defers object and array): no change. Lists of points travel as text, as in `Design.Core/Commands/AddGroupCommandHandler.cs:28` and `Design.Core/Queries/CheckPosesQueryHandler.cs:32`.
- Design.Contracts/Schema/FieldSchema.cs:20 (UnitKinds): the board records need only Length. If the temperature and the current are command fields, use the kinds that B2.1 adds. Do not add a second set.
- Design.Contracts/Document.cs: new optional collections (Q71 A).
- THIRD-PARTY-NOTICES.md: add the notice on the Gerber trademark. No code of Ucamco or KiCad is included.
- docs/diagnostics.md: register the ten new codes in the same change.
- docs/templates.md (section 1, "An ADR agrees with the code", rule 2; section 2, "Before you start two agents") and docs/adr/README.md ("Adding an ADR", rule 2): already changed by P0.271; the board packages use the result.
- docs/CURRENT-STATE.md:9768-9769 repeats the old statement on schematics. An entry is permanent: correct it with a new entry.

# CHOICES
- Name of the tool on the screen: 'Circuit', with the views 'Schéma', 'Tracé' and 'Dans la boîte'. The word 'carte' is for the answer card only.
- Copper above in pale gold, full; copper below in blue-grey, hatched. Cyan and orange keep their meaning.
- Gap of 0.30 mm by default, two times the stricter of two makers. Smaller is possible after the choice of a maker.
- Limit of 10 degC of track heating, because the box in PLA softens from 54 degC and the air in the box is supposed at 40 degC.
- Quarter turns only for parts. 45 degrees can come later.
- Board of at most 200 x 200 mm.
- No general auto-router. One connection at a time, always a proposal.
- If a point is refused, not verified for the pin order, or out of date, the maker files come out only after the list was shown, and the name contains REFUSE. Working files always come out.
- Default maker sheet 'Prudent' with no name of a maker; the person chooses a real one later.
- Bought modules for the controller, the 5 V supply and the position sensor on the robot board.
- The driver chip has a pad under its body that is hard to solder with an iron. Recommended: hand soldering for level 1, assembly by the maker or a bought module for level 2 if he orders.
- Format of KiCad 9 for the files we write, so KiCad 9 and 10 both open them.
- KiCad runs only on the development PC and its numbers are committed. It does not run in each pipeline: the size of the official image is not known.
- The diagram file for KiCad comes last.

# SOURCES
- Plan levels 8 and 9 of electronics and step 11: `plan.md`, sections « L’électronique, aussi par petits cas » and « L’ordre proposé ». Read.
- Rules of the run, lanes, meaning of the words, W0 to W5, F1 to F4: `annex.md`. Read.
- Earlier decision (own tool for simple boards, KiCad for fine ones, outline owned by CAD) and first case values: r11.txt. Read.
- Charter statements on schematics: the charter of before v0.623, then `docs/limits.md` at v0.624. Read.
- Gate lists: Design.Tests/Governance/DeterminismCallGateTests.cs:41-42, DependencyDirectionGateTests.cs:1197, 1205, 1219, 1259, BuiltAssemblyReferenceTests.cs:45, 53. Read.
- Lists travel as text: Design.Core/Commands/AddGroupCommandHandler.cs:28, Design.Core/Queries/CheckPosesQueryHandler.cs:32, ParameterBinder.cs:152. Read.
- Pattern of an outside judge in the pipeline: docs/adr/0273, .github/workflows/ci.yml:194-206. Read.
- Track heating, dT = 215.3 I^2 W^-1.15 Th^-1.0, fitted on 2 oz and 3 oz data: Brooks and Adam 2015, 'Trace Currents and Temperatures Revisited', Eq. 3-2. PDF text read. Numbers calculated again.
- Gerber Layer Format Specification 2026.05, Ucamco (all rights reserved, trademark): format, attributes, layer names p.142, planes p.117-119, profile p.171. PDF text read. https://www.ucamco.com/en/gerber
- XNC Format Specification 2021.11, Ucamco. PDF text read.
- DRV8871 data sheet SLVSCY9B, Texas Instruments: pins, 565 mohm typical, 3.6 A, ITRIP formula, 41.1 degC/W, junction limit 150 degC, heat example 0.8 A to 80 degC, land pattern. PDF text read.
- KiCad 10 command line: drc options and exit codes 0 and 5. https://docs.kicad.org/10.0/en/cli/cli.html. Extract.
- KiCad board format: https://dev-docs.kicad.org/en/file-formats/sexpr-pcb/. Extract. Versions 20241229 (9.0) and 20260206 (10.0) from the source branches. Read.
- KiCad check names (67 types) from drc_item.cpp, branch 10.0, GPL. Names only, no code taken. Read. Default severities: https://docs.kicad.org/10.0/en/pcbnew/pcbnew.html. Extract.
- KiCad diagram format: https://dev-docs.kicad.org/en/file-formats/sexpr-schematic/. Extract; paper size and units are not on that page.
- KiCad library licence CC-BY-SA 4.0 with an exception for designs: https://www.kicad.org/libraries/license/. Read.
- Limits of a maker (tracks, rings, one layer with bare holes only, tolerances): https://jlcpcb.com/capabilities/pcb-capabilities. Extract, twice.
- Limits of a second maker: https://community.aisler.net/t/2-layer-1-6mm-hasl-design-rules/3735. Extract.
- Columns and direction of rotation of the position file: https://jlcpcb.com/help/article/pick-place-file-for-pcb-assembly. Extract.
- Distance for each voltage (IPC-2221C table 6-1): copy in docs.rs pcb-toolkit. Extract of a third-party copy. The standard is paid and was not read.
- Copper in a via: about 20 um average, 18 um at the thinnest point for class 2. Search result only (JLCPCB blog, Atlas PCB).
- Servo connector 5264, order ground, supply, signal: read in the maker sheet (`faits-a-confirmer` 3.1, row 5). 3.0 A for the 5263/5264 family with AWG 22 wire: search result only.
- Servo currents 0.15, 0.65 and 2.5 A at 7.4 V: from the earlier research files, not opened again. Another STS3215 sheet (C044) shows a rated current of 1.0 to 1.2 A: search result only.
- Wrong footprints and reversed connectors named as frequent causes of a new board: vendor blogs, search result only. The I-Connect007 survey of 2020 was opened and gives no numbers.
- No official KiCad on Android; an unofficial build exists: cnx-software.com, 2026-11-10. Read.
- Cases 1 to 20 and 24: calculated on 2026-12-23 with Node.js scripts in the scratch folder work/pcb (calc1.js, calc2.js, calc3.js).
- Phone view: 6.8 inch, 19.3:9 gives 156.5 x 73.0 mm; 48 dp = 7.62 mm. Calculated; the size of the screen is from memory.

# VERIFIED BY THE CHECKER
- Repository lines of the draft opened again: all correct (the charter of before v0.623; the three gate files; ParameterBinder.cs:152; AddGroupCommandHandler.cs:28; CheckPosesQueryHandler.cs:32; FieldSchema.cs:20; ci.yml:194-206; CURRENT-STATE.md:9768-9769; commit 4b72eccd).
- New repository facts read: DocumentWriteGateTests.cs:44, ADR-0051 item 3 (frame of a face), ADR-0118, ADR-0162:92, AssetStore.cs:15 (16 MiB), DesignSurface.cs export routes, SheetExports.cs, PhoneFiles.cs, ScrewRecord.cs and the head table, CodebaseReviewGateTests.cs:273 (15 milestones).
- Level 1 calculated again with exact whole numbers and the new holes and pads: gaps, edge, lengths, resistances, areas at three resolutions, limits of the files.
- Whole-number limits: largest cross product 3.2e17, square 117 bits, wrong sign shown with a long.
- Power by 30 square roots: largest relative error 5.6e-9 from 0.5 to 20000.
- Track heat, widths, necks and vias calculated again with the width tolerance of the maker.
- Heat map solver written in Node.js and tested against three exact answers (even plate, strip, disc) and the heat balance. Then used on the level 2 board, hot and cool cases, steps 1 and 0.5 mm.
- Level 2 layout: gaps, edges, holes, screw heads, bodies, joints with the centre rule, ground plane in one piece at two steps. All pass.
- Level 3 placement: 18 bodies, no overlap, 1.0 mm between the nearest, screw heads 3.25 mm from bodies. The body sizes are supposed. On 2026-12-24 two foot contacts were added for the six legs, and the battery connector is x 1 to 15: the text said 1 to 29, which crossed the fuse and the capacitor.
- On 2026-12-24 a second agent calculated the track heat, the widths, the neck and case 20 again with the thin copper of 30 or 60 µm on the high side.
- Neck of the plane tested for 13 widths with the fine window. No false answer.
- Router with the direction in the state: 9582, 11989, 22515, and no path for the closed box.
- Sources opened again: Gerber 2026.05, XNC 2021.11, Brooks and Adam 2015, DRV8871 sheet, JLCPCB and AISLER limits, KiCad CLI, versions and check names, KiCad library licence, ST3215 servo page.
- Search results or third-party copies only, not read in the original: IPC-2221C and IPC-2222 tables, wire limits and pin order of the servo connector, hot resistance of the car version of the driver, y direction in KiCad.
- Not done: no KiCad, viewer or maker read a file; no time measured on the phone; no physical test. All scripts are in planning folder work/pcb-check/. Nothing else was changed.