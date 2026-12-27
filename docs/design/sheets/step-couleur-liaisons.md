# Sheet: colour of a part, opening a STEP file, ball joint and turning slide (blocks B18, B19, S11)

State of the repository read: main `d617d28f`, v0.622. Read only. No app code was written.
Marks: [REPO] = read in the repository. [PLAN] = `order.md`, `registry.md` or `screens.md`. [NEW] = this sheet proposes it. [CALC] = calculated by a script, and calculated again by a second script of another agent, unless the text says something else.

## 0. How to read this sheet

- Three subjects, three independent parts: 1 colour, 2 STEP, 3 joints. One part can be parked and the two others go on.
- Row names: the blocks **B18** (colour), **B19** (STEP) and **S11** (joints) of `order.md`. The old numbers B17.5, B17.6 and B17.7 are not used. B19.11 is open: he said A on 2026-12-24 (Q76). Task, ADR and version numbers are "next free".
- Case names: `COL-`, `STP-`, `JNT-`. The answers go to `Design.Tests/Look/Cases/`, `Design.Tests/Import/Cases/` and `Design.Tests/Joints/Cases/`. Another agent writes them first (rows `.0`). The folders `Look` and `Joints` are new.
- Authority: names, places and gestures follow `screens.md`. Data names follow `registry.md`. Section 6 lists what this sheet asks these files to add.
- New names enter `registry.md` in the same commit as the code, or `RegistryNamesGateTests` fails.

---

# PART 1. COLOUR OR TEXTURE OF A PART

## 1.1 What the person gets

1. He touches a part, opens « Couleur » (Assembler, « Plus », palette icon), and touches a colour. The part takes it. Two parts of the same shape can have two colours, because an instance has its own look.
2. He touches « Couleurs » in the top bar (phone: ⋯ menu). Each part gets a different colour at once. Nothing changes in the project. A second touch goes back.
3. The colour never changes a calculation, a weight or an answer.
4. The assistant does the same with the same command.

## 1.2 Whole tool, in parts

| Part | Content | When |
|---|---|---|
| 1 | Own colour of a part and of an instance, view « Couleurs », copy to the same parts, back to the usual colour, by hand and by the assistant | First part |
| 2 | Six textures: rayures, points, damier, grille, bois, métal brossé | First part, last row |
| 3 | Colour in the STEP file that the app writes and reads | First part |
| 4 | Usual colour of the material (a data sheet can hold it) | When the sheet has the field. No new screen |
| 5 | Matt or shiny, transparent, one face of a part, own picture on a part | Later. Not needed to tell parts apart |

Similar apps: Fusion and SolidWorks separate the look from the material. Onshape gives a colour to a part or to an instance (general knowledge). The STEP practice says the same: a colour on a node of the assembly wins over the colour of the shape (source W3).

## 1.3 Data and command

**`LookRecord`** [NEW], in `Design.Contracts/Look/LookRecord.cs`:
- `BodyId`: the origin of the body (`BodyRecord.Origin`, as `MakingRecord`). For an instance: its own id.
- `Colour?`: text `#rrggbb`, small letters.
- `Texture?`: `stripes`, `dots`, `checks`, `grid`, `wood`, `brushed`. Empty = plain.

**Command `SetBodyLook`** {`bodyId`, `colour?`, `texture?`}. It replaces both fields. Both empty: the record is removed. One undo.
**Events**: `look.changed`, `look.removed` (one value for each part, so no `created`). Register them in `Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs`.
**Query `GetLooks`** {}: for each live body: `bodyId`, `colour`, `texture`, `from` = `own`, `source`, `material` or `usual`.
**Codes**: `I-LOOK-DROPPED` (after a union: the message names the two parts and the field that became empty). `E-LOOK-INVALID` (the colour is not `#` and six hexadecimal digits, or the texture is not in the list; the message names the value). Capital letters in the colour are accepted and stored small. A body that does not exist: `DiagnosticCodes.GeomBodyNotFound`. New subsystem token `LOOK` in `docs/diagnostics.md:8`.

**Rules of the record** (same model as `MakingRecord`):
- Hole, cut, size, turn, move, placement: the look stays.
- Union of two parts: a field stays only if both parts have the same value. If not, it becomes empty, the command gives the code `I-LOOK-DROPPED`, and the app says « Les deux couleurs étaient différentes, la pièce reprend la couleur habituelle ».
- Instance: it shows the look of its source until it has its own.
- `MakeIndependent`: the new part keeps the look that it shows.
- Remove a part: the record goes away with it. Undo brings it back.
- A look is **never** in the key of a result (B2.2 store, S3.5). So no answer becomes « périmé ».
- Saved file: a new optional list. A project with no colour gives the same bytes as today. Schema version stays 1. One ADR.

## 1.4 Which colour is drawn

Order, first that exists wins:
1. View « Couleurs » is on: colour of the palette by part.
2. Own look. 3. Look of the source (instance). 4. Usual colour of the material. 5. Usual colour of today: (0.55, 0.65, 0.80) [REPO `mesh.frag`].

**Load view** (violet scale): it replaces all part colours while it is open. Then the colours come back.

**The part in hand.** Today a selected part has a transparent fill and no solid draw [REPO `SceneRenderer.cs`, ADR-0109 item 3]. So the person would not see the colour that he chooses. While the card « Couleur » is open, the part stays solid with its true colour, and only its outline is cyan.

**Reserved colours** (`screens.md` C40: a verdict colour or amber is never a fill of a part). The record keeps the exact colour that he chose, or that a file gives. Only the picture moves it:
- Distance = OKLab distance between the colour and each of the four signs: cyan #30eaff, amber #ffa040, green #7fe3a1, red #ff8d84.
- Start with the colour itself. While the distance is below 0.10, lower the lightness L by one more step of 0.01, cut to the limits of the screen, round to 8 bits, and measure the distance again on the **8-bit colour**.
- Results [CALC]: #ffa040 is shown as #dd800e (10 steps). #ff8d84 as #d96b63 (11). #7fe3a1 as #5ec282 (10). #30eaff as #00c6da (11). #ff0000 does not move.
- On a grid of 140,608 colours, each result is at 0.10 or more, with at most 20 steps. A limit of 100 steps stops the loop.
- The card says « Montré un peu plus foncé : cette couleur est réservée aux signes de l'app ».
- This is a drawing step, outside the log, so cube roots are permitted. It lives in `Client.App`, not in `Design.*`.
- The light on a face can bring a colour nearer to a sign (Rose to 0.091, Jaune to 0.095) [CALC]. This is accepted, because each sign also has an icon and a word.

**Why 0.10**: the nearest colour of the new palette to a sign is Rose at 0.102 [CALC]. So the palette never moves.

## 1.5 The palette

The colours of the mock-up do not all fit: #b5d65a is at 0.081 of the green sign, #9a6fe0 at 0.050 of the violet scale [CALC]. New palette, in this order:

| No | Name | Colour | Smallest distance to the colours before it, worst of normal sight and two kinds of colour blindness |
|---|---|---|---|
| 1 | Bleu | #4f7fe8 | - |
| 2 | Jaune | #f0d53c | 0.390 |
| 3 | Olive | #5f6f3a | 0.250 |
| 4 | Rose | #f0a8d0 | 0.184 |
| 5 | Blanc | #eceff2 | 0.137 |
| 6 | Brun | #b98a5e | 0.121 |
| 7 | Prune | #c65a9e | 0.118 |

Bleu and Blanc are at 0.073 and 0.075 of the violet scale. This is accepted, because the load view replaces all part colours. Colour blindness is calculated with the matrices of Machado and others, 2009, severity 1.0, on linear RGB, with the result cut to 0..1. Another method gives other numbers (Viénot 1999: 0.115 in place of 0.118). An eighth colour falls to 0.058 (number of the first script only), so the palette stops at 7. After 7 parts, the texture changes: 7 plain, 7 rayures, 7 points, 7 damier = 28 different parts. Part 29 starts again, and the parts tree still names each part.

**Numbers of the parts in the view « Couleurs »**: in the order of creation, each part takes the lowest free number. It keeps the number while the project is open, also when another part is deleted. A new part takes the lowest free number.

## 1.6 Drawing

**Plain colour (B18.2)**
- `DrawRecord(MeshId, ModelView)` is in `Client.Core/Rendering/DrawList.cs`. It gains an optional `Fill` with one packed colour. Default = the usual colour, so `SceneWalker` and each other caller stay unchanged. `SceneRenderer` gives the fill by mesh id. An instance has its own mesh id [REPO].
- The fill goes in the second push constant range: offset 128, 16 bytes, as `RenderPipeline.TintOffset` [REPO]. The highlight pipeline already uses 144 bytes on the phone.
- Four floats: r, g, b from 0 to 1, and 1.
- **Trap 1.** The depth pipeline also uses `mesh.frag` (`SceneRenderer.cs:118`) and has one push constant range. Each pipeline that uses `mesh.frag` must get the second range. The caps of the section view also use it, and take the fill of their part.
- Colour on the screen = colour × light, light = 0.35 + 0.65·|n·l| as today. The offscreen target is `R8G8B8A8Unorm` with no other conversion [REPO], so a formula gives the pixel.

**Textures (B18.4)**
- **Trap 2.** The vertices of a mesh are in the axes of the project, around the centre of its box (`SessionBodies.cs:367`). They do not know the turn of the part. A texture that reads them would slide when the part turns or is cut.
- So a textured part gets a second vertex stream: three floats for each vertex = the position in the frame of the body (inverse of `Placements.Of`). It is made in `SessionBodies.AddMesh`, only when the part has a texture.
- Own shaders `mesh-texture.vert` and `mesh-texture.frag`, own pipeline. The vertex shader writes `invariant gl_Position` with the same formula as `mesh.vert`, so the depth is the same.
- Push constant at offset 128, four floats: x = colour packed as r·65536 + g·256 + b (below 2^24, so exact in a float); y = texture number 1 to 6 plus 8 times the axis (0, 1, 2); z = step in mm; w = 0.
- Axis = longest side of the box in the frame of the body; equal sides: the first. Step = longest side / 12, between 1.5 and 20 mm. When one step is smaller than 4 pixels, the texture fades to plain. Dark parts = colour × 0.72.
- Formulas, with q = position / step and u, v = the two coordinates across the largest part of the face normal: rayures: dark if fract((qx+qy+qz)·0.55) is between 0.25 and 0.75. Points: dark in a circle of 0.27 in each square of (u, v). Damier: dark if floor(u) + floor(v) is odd. Grille: dark if |fract(u) − 0.5| or |fract(v) − 0.5| is above 0.43. Bois: rings around the axis. Métal brossé: fine lines along the axis.
- **Formulas of Bois and Métal brossé** (from `mock-up/index.html`, search `float texT`). They have no sharp limit. They give a number k, and the colour is colour × (1 − 0.62·k): the darkest place is colour × 0.66. a = the unit vector of the axis. s = q·a (dot product). t = q − s·a.
  - h(p) = fract(43758.5453 · sin(12.9898·px + 78.233·py + 37.719·pz)).
  - n(p) = the mean of h at the 8 whole corners around p, with the weights of f = fract(p), after f becomes f²·(3 − 2f) on each coordinate.
  - Bois: r = 2.2·length(1·tx + 0.9, 1.13·ty + 0.9, 0.9·tz + 0.9) + 2.4·n(0.5·q − 0.35·s·a). Then k = 0.42 · smoothstep(0.15, 0.95, |sin(2.2·r)|) · (0.7 + 0.6·n(9·t + 0.6·s·a)).
  - Métal brossé: k = 0.5·n(22·t + 0.35·s·a).
  - In the mock-up, each coordinate of q also has + 0.137. These formulas are in the shader only, and nothing of them goes in the Document.

`compile.js` writes the `.spv` files and `shaders.lock`. `Client.Core.Tests/ShaderSourceTests.cs` checks them.

## 1.7 Window

**Card « Couleur »** (one « Réglage » card, docks right on PC, bottom on phone):
- Title « Couleur de {pièce} ». Two rows: 7 colours, then « Uni » and 6 textures. Each chip 48 on the phone: 7 × 48 + 6 × 2 = 348, so it fits in 360. PC: 30. Until B18.4 the second row is absent, not grey.
- Under the colours: « Autre couleur » (strip of hues, light, and a typed value).
- Line: « Rien ne change dans la matière, ni dans le poids. »
- Three buttons at most: « Copier sur les {n} pièces pareilles » (only if n > 0), « Couleur habituelle » (only if it has a look), « Terminé ».
- Several parts selected: title « Couleur de {n} pièces », one group, one undo. If their colours differ, the card says « Plusieurs ».
- The chosen chip has an outline and a check sign, not only a colour.
- If the view « Couleurs » is on when he chooses a colour, the view goes off and a short notice says « Je reviens à tes couleurs, pour que tu voies ton choix ».

| State | Text |
|---|---|
| No part selected | « Touche une pièce » |
| Copy done | « {n} pièces ont la même couleur » |
| Union with two colours | text of 1.3 |

**« Pièces pareilles »** = all instances of the same source, and the source. It writes one `SetBodyLook` for each, in one group (`DocumentSession.ApplyGroup`).

**Assistant**: « mets le couvercle en bleu » → `SetBodyLook`. It is a proposal like the others. A proposal draws the change as an amber outline, never as an amber fill. A proposal holds 16 commands (`Proposals.MostCommands`); for more parts the assistant uses its fork.

## 1.8 STEP export

`Design.Core/Export/StepExport.cs` writes no colour today [REPO]. Add for each solid that has a look with a colour (own or from its source): `STYLED_ITEM` → `PRESENTATION_STYLE_ASSIGNMENT` → `SURFACE_STYLE_USAGE(.BOTH.)` → `SURFACE_SIDE_STYLE` → `SURFACE_STYLE_FILL_AREA` → `FILL_AREA_STYLE` → `FILL_AREA_STYLE_COLOUR` → `COLOUR_RGB`, all in one `MECHANICAL_DESIGN_GEOMETRIC_PRESENTATION_REPRESENTATION` (source W3). Each number = value / 255 with 9 decimals. The file gets the saved colour, not the shown one. A file with no look keeps the same bytes as today. Textures do not go in the file, and the export says it. STL has no colour.

## 1.9 Stop rule

- Stop if a test shows that a look changes one answer, one hash of a result or the bytes of a project with no look.
- Frame time: the scene of the phone test stays under 16.7 ms (one picture at 60 Hz) if it was under it before. If the textures break this, keep plain colours.

---

# PART 2. OPEN A STEP FILE

## 2.1 What the person gets

He opens a STEP file, for example the model of a servo from its maker. Each part arrives at its place, at its true size, with its name and its colour. Simple shapes are true solids: he can measure, cut, drill and check them. A shape that the app does not read completely is shown, measured as a mesh, and named. Nothing is left out in silence.

## 2.2 What the repository has today [REPO]

- **Export**: `StepExport.cs` (709 lines) and `StepRings.cs` (354). AP214, millimetre. One product, all solids in one representation, names with `\X2\` codes. Faces: plane and cylinder only. Edges: line and circle only. No colour, no assembly, no instance.
- **Test reader**: `Design.Tests/Export/StepReader.cs`, 312 lines. It reads only our own files, line by line. Its comment says that it is not an import. Do not reuse it: the new reader must be a second, independent reading.
- **Judge in CI**: `eng/step-reader/check.js` with occt-import-js 0.0.23, volume within 0.5 %. It reads the folder of `StepSampleFilesTests.cs`, 11 files.
- **STL import**: `ImportStl` {asset, name?}, kind `Mesh`, asset store with SHA-256 names, 16 MiB for one asset, 300,000 triangles, ADR-0083. The window opens an STL file in a new part document today (`StlOpening.cs`).
- **Kernel**: convex flat faces with exact rational corners. A circle is 64 points. The true radius is kept beside, in `SideCurve` (`Design.Core/Drawing/ViewEdges.cs:140`: Cylinder, Cone, Sphere). A torus has no `SideCurve`.
- `docs/limits.md`, table "Limits that the owner reads again", still has the line "STEP import" [REPO]. An agent does not build past a line of this file. So the first act of B19.1 changes this line: "Opened by the go of <date>" (`order.md` section 3, line "Limits").

## 2.3 Whole tool, in parts

| Part | Content | When |
|---|---|---|
| 1 | Own reader of the text. Units. Solids with flat, round, conical, spherical and ring faces, lines, circles, ellipses | First part |
| 2 | Assembly, instances, names, colours | First part |
| 3 | Incomplete shape: shown as a mesh, measured, named | First part |
| 4 | Free curves and free surfaces, turned into small facets with a stated distance | First part. He said yes on 2026-12-24 (Q76 A) |
| 5 | Read again a new version of the file and keep holes and joints | Later. A STEP file gives no stable names for its faces, so this is a study first |
| 6 | Notes and tolerances (PMI), facets of AP242, mirrored or scaled instances, IGES | Later. Counted and named now |

**Why an own reader and not a library.** Open CASCADE reads more, but it is a new large external component on Windows, Linux, macOS and Android, and shape healing alone has 93,110 lines there [new `limits.md`]. We need to read, not to repair in secret.

## 2.4 The path of a file

1. The person chooses a file. PC: dialog. Phone: file screen of Android. The first characters decide: `ISO-10303-21;` after spaces and a byte order mark = STEP. The extension does not decide.
2. The bytes go to the asset store (`AssetStore.Put`, 16 MiB, SHA-256). The original is kept.
3. **`StepOpening.Read(asset, scale, store, progress, cancel)`** [NEW], in `Design.Core/Import/`, outside the session. It gives a `StepReading`: products, solids, instances with places, names, colours, units, counts, what is left out.
4. For each different solid, it writes one **shape asset** in the store (2.5).
5. `StepOpening.Commands(reading)` gives the ready list of commands. The client sends them as one group (`DocumentSession.ApplyGroup`): one undo removes the whole file.
6. The report card opens.

**Why a shape asset.** The reader will improve. If a replay reads the STEP again, each improvement can change an old project. With a shape asset, the log names the finished shape by its hash, and a replay only loads it. An old project keeps its result with no old reader to keep.

**One command for one shape**: `ImportStep` {`asset`, `shape`, `name?`} → `bodyId`.
- `asset`: hash of the STEP file (source, never read at a replay). `shape`: hash of the shape asset.
- Closed shape: a solid of the owned kernel. Not closed: kind `Mesh`, as `ImportStl`.
- The other commands of the group exist: `PlaceBody`, `AddInstance`, `RenameBody`, plus `SetBodyLook` of part 1.

**Limits of a group** [REPO]: a proposal holds 16 commands (`Proposals.MostCommands`), a fork of the agent 256 (`AgentFork.MostCommands`), the session has no limit. So:
- The window and the command line open every file inside the limits of 2.6.
- The assistant opens a file with up to 256 commands through its fork. One part needs 3 or 4 commands, so this is 64 to 85 parts. Above: it says « Ouvre-le toi-même, il a trop de pièces pour moi » and the window does it.

**Doors**: route `POST /step-readings` {asset, scale?} (beside `PUT /assets`, no session), command line `step read` and `step import`, window direct. It is a route and not a query, because it writes assets.

## 2.5 The shape asset

JSON text, UTF-8, `format` = 1. Fields: `source`, `solid` (its number in the file), `scale`, `reader`, `closed`, `deviation` (mm, 0 if none), `vertices`, `faces`.
- The order of the fields, of the vertices (first use) and of the faces (order of the file) is fixed, and there is no white space. So the hash is the same on each system.
- A coordinate is a decimal text that comes back exact, or `"n/d"` for an exact fraction (2.8).
- A face: `item` (a Guid made from the first 16 bytes of SHA-256 of source + number of the face), `surface` (kind, base point, axis, radius), `pieces` (convex flat pieces as lists of vertex numbers).
- Tag in the kernel: `FaceTag(feature, "face", item)`.
- Limits: 16 MiB as each asset. 300,000 triangles to look at. 20,000 triangles to cut (same limit as the free form).
- The handler loads the shape at each apply and replay, and checks its hash, its format, and that each piece is flat, convex and closed with its neighbours. Missing or wrong: `E-STEP-ASSET`.
- `KernelProjection` has no access to the store. It gets the solid by the same door that B10.1 makes for `SolidFromMesh`: a cache by hash, filled by the handler.
- No tessellation enters the Document (determinism rule 6). The asset is a source, as an STL file is.

## 2.6 Reading the text (ISO 10303-21)

- Read bytes, not lines: one entity can take many lines, one line can hold many entities.
- Comments `/* */`, not inside a text and not nested. `$` = empty, `*` = derived, `.T.` `.F.` `.U.`, `.NAME.`, numbers, `#n`, lists, `KEYWORD(value)`, complex instance `#n=(A(..)B(..));`.
- Texts: `''`, `\\`, `\S\c` (code + 128), `\P.\` (page of the alphabet; only page A is read, another page: the character is replaced by `?` and counted), `\X\hh`, `\X2\...\X0\`, `\X4\...\X0\`, and UTF-8.
- References forward are permitted: first the table, then the links.
- Entities with a name that starts with `!`, and names that the reader does not know: kept, counted, not used.
- Sections: HEADER, DATA (one or more). ANCHOR, REFERENCE and SIGNATURE are skipped. A reference to another file is named: « Ce fichier renvoie à un autre fichier : {nom} ».
- Numbers: the .NET parser gives the nearest double, the same on each system. A number that is not finite: `E-STEP-SYNTAX`.
- **Limits**: 16 MiB, 400,000 entities, nesting 64, assembly depth 32, 500 instances, 20,000 faces in one solid. Each refusal names the limit and the count. No recursion without a counted depth. **The instances are counted while the tree is walked, and the walk stops at 501.** Reason: ten levels of ten instances are a file of a few kilobytes and 10,000,000,000 instances. A product that contains itself is refused before the walk (`E-STEP-REFERENCE`).
- **Speed**: the small Node.js reader of the first agent takes 0.23 s for 14.0 MB and 250,000 entities on this PC (not measured again). The app must show a sign after 1 s, a percent after 10 s, and stop in at most 0.5 s after « Arrêter ».

## 2.7 Units

- From the context of each representation, not one time for the file: `SI_UNIT` with prefix, or `CONVERSION_BASED_UNIT` (inch = 25.4 mm, degree). A file can mix units.
- Length factor to mm: `.MILLI.` 1, `.CENTI.` 10, no prefix 1000, `.MICRO.` 0.001, inch 25.4, foot 304.8. For a conversion unit, the factor of the file counts, not its name.
- Angle: radian, or the factor of the conversion entity. No angle unit: radian, with `W-STEP-UNIT-ASSUMED` only if the file has a cone.
- No length unit found: millimetre, `W-STEP-UNIT-ASSUMED`, and the card says « Unité absente, j'ai pris le millimètre » with « Corriger » (×1, ×10, ×25,4, ×1000).
- The factor is applied once, when the shape asset is written. A correction = a new reading, the old group undone, a new group.

## 2.8 From a face to flat pieces

**Entities read.** Solids: `MANIFOLD_SOLID_BREP`, `BREP_WITH_VOIDS`, `FACETED_BREP`, `SHELL_BASED_SURFACE_MODEL` (solid only if closed). Faces: `ADVANCED_FACE`, `FACE_SURFACE`. Bounds: `EDGE_LOOP`, `POLY_LOOP`, `VERTEX_LOOP`. Surfaces: `PLANE`, `CYLINDRICAL_SURFACE`, `CONICAL_SURFACE`, `SPHERICAL_SURFACE`, `TOROIDAL_SURFACE`, and `SURFACE_OF_LINEAR_EXTRUSION`, `SURFACE_OF_REVOLUTION` of a line or a circle when the result is one of these five (if not: a face that is not read). Curves: `LINE`, `CIRCLE`, `ELLIPSE`, `POLYLINE`, and `SURFACE_CURVE`, `SEAM_CURVE`, `INTERSECTION_CURVE` by their 3D curve. Later in part 4: `B_SPLINE_CURVE` and `B_SPLINE_SURFACE` families, also as complex instances with weights.

**Frame** `AXIS2_PLACEMENT_3D`: z = axis (default 0,0,1). x = reference − (reference·z) z, then unit length. y = z × x. Reference missing or parallel to z: take (1,0,0), or (0,1,0) if z is along x.

**Formulas** in the frame of the surface, a = turn, b = second parameter:
- Cylinder: (R cos a, R sin a, b).
- Cone: radius r(b) = R + b·tan(half angle). Take the radius at an edge from its points. Calculate the radius at each point of its edges also with the half angle, with the own sine and cosine (`SineCosine` of `Design.Values`). If the two differ by more than the accuracy written in the file (at most 0.01 mm), the face is not read and it is named. So a wrong unit of the angle is always found. If no circle edge gives the radius, the half angle gives it. The half angle is in the angle unit of the file.
- Sphere: (R cos b cos a, R cos b sin a, R sin b).
- Torus: ((R + r cos b) cos a, (R + r cos b) sin a, r sin b). A torus with r ≥ R crosses itself: a face that is not read.

**Direction of a face.** Four flags multiply: `same_sense` of the face, orientation of the bound, orientation of the oriented edge, `same_sense` of the edge curve. For a void, also the orientation of the shell. The face is on the left of its outer edge, seen from outside.

**Edge chains, so that no crack appears.**
1. Each edge of the file has one chain of points. Both faces use the same chain.
2. A circle uses the steps of the 64-point table of the app (ADR-0040), started at its first vertex. Its two ends are the vertices of the file.
3. Each round face cuts its outline by its own grid. Cylinder and cone: 64 steps around. Sphere: 64 around and 32 from pole to pole. Torus: 64 around the axis and 32 around the tube. The cut points on an edge go into the chain of the edge.
4. Only then the pieces are made. Between two lines of the grid, a piece of a cylinder or a cone is flat. A piece of a sphere or a torus becomes triangles.
5. No angle function: a point finds its place in the grid by the signs of cross products with the 64 directions.

**Exact corners (snap).** In a file, a corner is a rounded decimal, so it is almost never exactly on its flat faces: 0 of 24 tests for a turned box, with 15 significant digits or with 9, 7 or 3 decimals [CALC]. The kernel needs exact flat faces. Rule:
- Corner of three flat faces: exact intersection of the three planes, in fractions.
- Corner of two flat faces: exact nearest point on their line. Of one flat face: nearest point on it.
- Corner of more than three flat faces that do not meet exactly: cut the faces into triangles. A triangle is always flat.
- **Points of a chain on a flat face** are also moved to the exact plane. If not, a flat face with a round edge is not flat.
- **Strips of a cylinder**: each line of the grid is one exact line: one point in fractions and the axis direction in fractions, the same for all lines. The corners are the exact crossings of this line with the flat faces. Two parallel lines are always in one plane, so the strip is exactly flat.
- **Strips of a cone**: each line of the grid goes through one exact apex. Two lines through one point are always in one plane.
- If a strip ends on something that is not a flat face: triangles.
- The move of a point (its distance, not one coordinate) must be at most the accuracy written in the file (`UNCERTAINTY_MEASURE_WITH_UNIT`) and at most 0.01 mm (the touch distance of `registry.md` 11.5). No accuracy in the file: 0.01 mm. Above: triangles, and the distance goes to `deviation`.
- Result for a box 20 × 10 × 5 turned by the quaternion (1,2,3,4): 24 of 24 exact, move 9.4e-14 mm with 15 digits, 7.0e-7 with 7 decimals, 7.0e-3 with 3 decimals [CALC]. A fraction has up to 398 bits (numerator and denominator together) with 15 digits: measure the time of a cut before the row closes.

**A solid is closed when all are true**: each side of a piece is used once in each direction; the volume is above 0 (if all is turned the other way, turn all and say « Retourné »); no two pieces cross (`MeshCrossings`); each corner is at most 0.01 mm from its surfaces, or the distance is in `deviation`.

**Label.** Only flat faces, cylinders, cones and spheres, all snapped: `SurfaceForm` empty, true radius kept in `SideCurve`, as our own parts. A torus, a free surface or a larger distance: `SurfaceForm` = `facets` and `deviation` = the largest distance.
- Largest distance of a circle of 64: R(1 − cos(π/64)) = 0.0012045 R.
- Torus, 64 steps around and 32 steps of the tube: (R + r)(1 − cos(π/64)) + r(1 − cos(π/32)). So the tube of a torus uses 32 steps, and a sphere 32 steps from pole to pole.

**An answer with a facet shape.** The measured gap g is known only to ± d (sum of the distances of the two parts). Rule low and high: g − d ≥ limit → « bon ». g + d < limit → « refusé ». Else « ça dépend », with both numbers. Never « pas vérifié » only because of facets.

## 2.9 Free curves and free surfaces (part 4, open: Q76 A)

- **First act, the sentence of the charter**, in "Choix d’aujourd’hui" / "The choices of today", with a line in the table of changes. French: « Une surface libre qui vient d'un fichier d'un autre logiciel devient de petites facettes. L'app écrit la distance la plus grande avec la surface d'origine, et elle garde le fichier d'origine. » English: "A free surface that comes from a file of other software becomes small facets. The app writes the largest distance from the original surface, and it keeps the original file." No other sentence of the charter changes.
- Evaluate only: degree, knots, weights by the standard recursion with + − × ÷. No intersection of surfaces, no new surface, nothing kept as a free surface. Own code in `Design.Core/Import/StepFree.cs`.
- Cut into Bézier pieces, then halve until the distance is at most 0.02 mm. Reason: one tenth of a print gap of 0.2 mm.
- **Upper distance of a piece without weights**: largest distance between a control point and the same point of the bilinear patch of the four corners, plus |P00 − P10 − P01 + P11| / 4 for the diagonal. The surface stays inside its control points, so this is a true upper bound.
- With weights: halve until each control point is at most 0.02 mm from the planes of **both** triangles of the piece. A weight of 0 or below: the face is not read.
- More than 20,000 triangles for one solid at 0.02 mm: make a mesh to look at only, and say it. Never use coarser facets: the owner accepted 0.02 mm (Q76 A).
- Outline on the surface: the point is brought to (u, v) from the nearest grid point by Newton steps, at most 20. No convergence within 0.01 mm: the face is not read.
- Known answer: the dome z = 10 + 4(1 − x²/100)(1 − y²/100) on 20 × 20. With 32 × 32 cells: upper distance by the formula 0.015625 mm, real largest vertical distance 0.015141 mm, volume 4709.7229 for a true 4711.1111 [CALC]. In a test, the real distance is always at most the upper distance.

## 2.10 A shape that is not completely read

- A face that is not read is **not** filled and not guessed.
- The part is kind `Mesh`: seen, box, distance measured as a mesh, STL export of the parts that are closed only. Its outline is dashed.
- Card: « Forme incomplète : 1 surface sur 24 n'est pas lue (surface libre) ». Button « Voir » turns to the hole in the skin.
- Each check on this part: « pas vérifié », with « la forme de {pièce} est incomplète ». Reason: a low and high value does not exist for a missing face. One exception that is safe: if the faces that are read already touch another part, the answer is « refusé ».
- « Réparer » offers `SolidFromMesh` of B10.1 (fill flat holes, weld). It says what it did, and the part becomes `facets`.
- A cut on this part: the existing refusal `E-MESH-UNSUPPORTED`.
- One bad part does not stop the others.

## 2.11 Assembly, names, colours

- **Two ways to place a part**, both read: (a) `NEXT_ASSEMBLY_USAGE_OCCURRENCE` with `CONTEXT_DEPENDENT_SHAPE_REPRESENTATION`, `REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION`, `ITEM_DEFINED_TRANSFORMATION`; (b) `MAPPED_ITEM` with `REPRESENTATION_MAP` (source = `mapping_origin`, target = `mapping_target`).
- In way (a) the source frame is the item that belongs to the representation of the part, and the target the item of the assembly. Find it by its representation, not by its order in the entity, because files exchange the two.
- **Place** = frame(target) ∘ inverse(frame(source)), at each level, from the part up to the top. Lengths of each frame are first in mm with the unit of their own context.
- Known answer: source at (0,0,5), target at (10,20,30) with z = (1,0,0), x = (0,1,0): the point (1,2,3) goes to (8,21,32). In a sub-assembly placed at (100,0,0) with x = (0,1,0): (79,8,32) [CALC].
- The quaternion of `PlaceBody` comes from the matrix with `JointTree.Placement`, which uses no root.
- Same product used n times: one `ImportStep`, then n − 1 `AddInstance`. An instance has no joint.
- Mirrored or scaled instance (`CARTESIAN_TRANSFORMATION_OPERATOR_3D`): not placed, counted, named.
- A cycle of products: `E-STEP-REFERENCE`.
- **No joint is invented.** Parts stay where the file puts them. For each sub-assembly the card offers « Tenir ensemble » (`AddGroup`, exists).
- **Name**: name of the product, else name of the solid, else « Pièce {n} ». Same name twice: « {nom} 2 ».
- **Colour**: priority assembly node, component, solid, shell, face (source W3). `OVER_RIDING_STYLED_ITEM` gives a face another colour than its solid. `CONTEXT_DEPENDENT_OVER_RIDING_STYLED_ITEM` gives one instance its own colour; its list of relations names the instance. An empty style on a node changes nothing. A part takes one colour. If faces have several colours, take the colour with the largest area and say « 3 couleurs dans le fichier, j'en garde une ». Value = round(255 × number). Invisible items (`INVISIBILITY`): opened, hidden, counted.

## 2.12 Codes

`E-STEP-NOT-STEP` (first characters). `E-STEP-SYNTAX` (line and what was expected). `E-STEP-REFERENCE` (#n missing, wrong kind, cycle, number used twice). `E-STEP-EMPTY` (no shape; the message lists what the file holds). `E-STEP-TOO-LARGE` (limit and count). `E-STEP-ASSET` (asset or shape missing, wrong hash, wrong format). `E-STEP-SHAPE` (the shape does not hold together). `W-STEP-UNIT-ASSUMED`. `W-STEP-LEFT-OUT` (list with counts). New token `STEP` in `docs/diagnostics.md:8`. All in the same change. A file above 16 MiB gives the existing `E-ASSET-TOO-LARGE`.

## 2.13 Window

Tool « Reprendre un modèle » (today « (STL) » in `screens.md` 2.2): same place, same icon, now STL and STEP. The filter shows « Modèle (.step, .stp, .stl) ». No new `DialogPurpose`: the content decides. The new texts are in French.

| State | What he sees |
|---|---|
| Reading, 1 to 10 s | Sign and « Arrêter » |
| Reading, more than 10 s | Percent, the app stays usable |
| Done, all exact | Card « Modèle ouvert » : « 12 pièces, 3 pareilles », « 120 × 80 × 35 mm, unité lue dans le fichier », « Toutes les formes sont exactes » |
| Facets | « 1 pièce en petites facettes, à 0,02 mm près : {nom} » |
| Incomplete | text of 2.10 |
| Left out | « Laissé de côté : 2 croquis, 14 notes, 1 pièce en miroir » |
| No unit | text of 2.7 |
| Damaged | « Fichier abîmé à la ligne 5 : il s'arrête au milieu d'une liste. Rien n'a changé dans ton projet. » |
| Not a STEP file | « Ce n'est pas un fichier STEP. » |
| Too large | « Ce fichier est trop gros : 21 Mo, la limite est 16. Exporte moins de pièces à la fois. » |

Buttons of the card: « Terminé », « Voir », « Corriger ». The card never hides the part. After it opens, the view frames the new parts.
Phone: the same card at the bottom, at 384 × 823, on its side, and 360 × 640. The phone reads the same file with the same limits.
The start sheet of an empty project opens the file in this project. In a project with parts, the file is added at its own coordinates.
Assistant\: it reads the report as data and says the same lines. It never says « bon » for a part that is open.

## 2.14 Stop rule

- One case of a silent loss (a part, a face, a unit or a colour missing with no line in the card): stop and correct.
- One closed solid with a volume wrong by more than its stated distance permits (area of the skin × distance): stop.
- If the edge chains do not give closed solids for the 11 samples after two attempts: park, keep the reader of the text and the list of the content.
- Free surfaces: if the upper distance is not proved by the cases, keep « Forme incomplète ».

---

# PART 3. BALL JOINT AND TURNING SLIDE

## 3.1 What the person gets

- **« Pivot glissant »**: a part turns and slides on the same axis. Example: a shaft in a long bearing, a bayonet, a nut on a screw.
- **« Rotule »**: a part turns in all directions around one point. Example: a ball in a cup, the end of a rod, a lamp head.
- He places it by touching two parts, moves it by hand, sets how far it goes, and the app checks that nothing touches. The motion calculation knows both.

## 3.2 Whole tool, in parts

| Part | Content | When |
|---|---|---|
| 1 | Both kinds: place, move, limits, tree, marks, by hand and by assistant | First part |
| 2 | Checks: poses, envelope, travel, one path, order, gap of a ball in its cup | First part |
| 3 | Motion: both kinds in the tree, friction, stops, screw | First part |
| 4 | Motor on one freedom of a turning slide | First part |
| 5 | Order of a ball that changes its direction with time | Later |
| 6 | A rod with two balls that closes a loop | Refused, as all loops (`docs/limits.md`, "A general calculation of the loops of joints"). The second ball stays « en attente » |
| 7 | Both kinds in the URDF file | Later. Today a clear refusal |
| 8 | Gear, rack, cam, pin in a slot | Other rows |

Similar apps: Onshape has Cylindrical (turn + move) and Ball (three turns, limit = angle from the Z axis). MuJoCo has a ball; its range limits the whole turn, not the lean (sources W7, W9).

## 3.3 Data

In `Design.Contracts/Joints/JointRecord.cs`:
- `Ball = "ball"`, `TurningSlide = "turning-slide"`, added to `Kinds`.
- `JointValue` gains `Turn?` = `JointTurn(W, X, Y, Z)`, not written when empty. Only a ball uses it. Empty = no turn. The four numbers are a direction of length above 0, kept as given (as Cos and Sin of a pivot).
- `JointLimits` gains `TiltCos?` (cosine of the largest lean) and `Free?`: the freedom with no limit, `turn` or `travel`. Both not written when empty.
- What `Lower` and `Upper` hold. Turning slide: the turn and the distance; the half named by `Free` holds zero values and is not read. Ball: the own turn as Cos and Sin. Ball with a lean limit only: `Lower` and `Upper` are both the zero value and `Free` = `turn`.
- A turning slide uses `Cos`, `Sin`, `Distance` as they are.
- An old project keeps its bytes. Schema version stays 1. One ADR (amends ADR-0193 items 1, 4, 5 and ADR-0231 item 1).

**Commands** (names exist, new optional fields; the unit kinds quaternion and cosine exist in `FieldSchema.cs`):
- `AddJoint`: `kind` = `ball` or `turning-slide`; `qw, qx, qy, qz` (all four or none); `tiltCos`.
- `SetJointValue`: `qw, qx, qy, qz`. For a turning slide: `cos` with `sin`, `distance`, or all three; a part that is not given stays.
- `SetJointLimits`: `tiltCos`. For a turning slide, the four numbers of the turn and the two distances are two independent halves. At least one half, or `none`. The command replaces all limits.
- `alignment`: a ball takes `same` or `opposite`. Empty = `same` for a ball. `opposite` stays the default for each other kind. The handler writes the value into the record.
- An angle never enters a command. The window and the assistant send cosines and quaternions.

**Codes**: no new code. `E-JOINT-INVALID`, `E-JOINT-LIMIT`, `E-JOINT-CONNECTOR-INVALID` and `E-JOINT-KIND-UNSUPPORTED` gain the two kinds in their texts.

## 3.4 Placement

`Child = parent · frame(parent) · Motion · flip · inverse(frame(child))` stays [REPO `JointTree.cs`].
- Turning slide: `Motion` = turn(cos, sin) with Dz = Distance. The turn and the move are on one axis, so their order does not matter.
- Ball: `Motion` = the quaternion (W, X, Y, Z), no move. The centre of the ball stays on the centre of the cup, for every value.
- No root is needed: `Rotation.FromQuaternion` divides by the square of the length.

**Lean and own turn** of a ball, with n = w² + x² + y² + z²:
- cos(lean) = 1 − 2(x² + y²) / n.
- Own turn: cos = (w² − z²)/(w² + z²), sin = 2wz/(w² + z²). Not defined when w = z = 0 (lean of 180°).
- **Lean within the limit**: n(1 − TiltCos) ≥ 2(x² + y²) − 10⁻⁹·n, in exact fractions. No angle. Why the margin: without it, 343 of 716 whole-degree leans that are exactly at their limit are refused, because a double is rounded [CALC]. The margin is about 10⁻⁷ degree at 30°, and at most 0.0026° near 0°. 30.01° with a limit of 30° stays refused.
- **Own turn within its limits**: the rule of a pivot (`JointTree.InLimits`) with the pair v = (w² − z², 2wz). It is also inside when v is on a limit L within the rounding: (v × L)² ≤ 10⁻¹⁸·|v|²·|L|² and v·L > 0.
- The turn of a turning slide uses the rule of a pivot of today, with no change.
- A ball with a limit of its own turn must also have a lean limit with `TiltCos` > −1. Else `E-JOINT-INVALID`. `TiltCos` is between −1 and below 1.

**The numbers of the card**: lean t, direction p, own turn s. Quaternion = turn of t around (−sin p, cos p, 0), then turn of s around z of the ball:
w = cos(t/2)cos(s/2); z = cos(t/2)sin(s/2); x = −sin(t/2)·sin(p − s/2); y = sin(t/2)·cos(p − s/2).
The client calculates it. The command records the four numbers.

**Connectors.**
- `GetConnectors` gains the kind `Sphere`: centre and radius. Today a sphere face is `Curved` with no frame [REPO].
- Direction of the frame: if a circle ends the sphere face (mouth of the cup, neck of the ball), the normal of the plane of the largest circle, away from the sphere face. For more than half of a sphere this is from the centre to the centre of the circle; for a shallow cup it is the opposite (JNT-10). If no circle: z of the part. If the circle is through the centre: its normal, out of the material. The card « Direction » lets him touch a face or an axis instead.
- With `same`, the neck of the ball comes out of the mouth of the cup.
- By frame and nine numbers, by reference point, and `asPlaced`: as the other kinds.
- Turning slide: the connectors of a pivot (plane, side of a cylinder).

**Every place that decides on a kind must learn the two kinds.** Dangerous today, because an unknown kind passes in silence:
1. `JointTree.InLimits` (`JointTree.cs:317`): a kind that is not a pivot, a slider or planar returns true. **Each value passes its limits.** This is a false « bon ».
2. `JointResults.Value`: the default is a slider.
3. `JointResults.Limits` and `OutsideLimits`: the default is a slider.
4. `GetFreeMotionsQueryHandler.Motions`: `_ => []`, no freedom, so the part looks held.
On 2026-12-27 `JointTree.InLimits` and `GetFreeMotions` still have their silent default. The code has more places than the list below, for example in `Design.Core/Mechanics/`, `LidPlan`, `ConstraintCard`, `SessionDrives`, `DriveTool`, `JointControls` and `PlaceControls`. The three files `WindowUi.*` left. So S11.1 first searches for the names of the kinds and takes that list.
First row of the block (S11.1): these defaults throw, and one test reads each kind of `JointRecord.Kinds` at each place. Places in `Design.Core`: `AddJointCommandHandler`, `AddGroupCommandHandler`, `PlaceByConnectorsCommandHandler`, `JointFollow`, `JointResults`, `JointTree` (Motion, InLimits), `ParentPass`, `SetJointLimitsCommandHandler`, `SetJointValueCommandHandler`, `UrdfExport`, `CheckEnvelope`, `CheckPoses`, `CheckTravel`, `GetFreeMotions`. In the app: `BodyActions`, `ConstraintMarks`, `ConstraintTree`, `JointArm`, `JointGizmo`, `TurnHandle`, `WindowUi.Joint`, `WindowUi.Place`, `WindowUi.Preview`.

**Free motions**: turning slide = 1 turn + 1 move on the axis. Ball = 3 turns at the centre. `GetFreeMotions` and the parts tree say « tourne et glisse » and « tourne dans tous les sens ».

**Several parents** (ADR-0237): the first parent can be a ball or a turning slide. A later parent stays planar, and it checks.

## 3.5 Checks

**True gap of a ball.** R(cup) − R(ball) − distance of the centres. Measured on facets, a ball 5 in a cup 5.2 gives 0.1875 to 0.1995 when it turns, not 0.2. So the true radii of `SideCurve` must be used (rule of B1.3). A ball in a cup of the same joint is an intended contact.

**Does the ball stay in, does it go in?** Cup of radius Rs, lip at height h past the centre: opening radius a = √(Rs² − h²).
- a < Rb and h > 0: the ball is held. a ≥ Rb, or a mouth that is not past the centre (h ≤ 0): it falls out.
- A mouth that is not past the centre (h ≤ 0): the ball goes in with no force, and the next rules do not apply.
- To go in by force, the lip must stretch by Rb/a − 1, if the ball stays hard.
- Let e = the high value of the strain at break of the material (B5.4, `strainBreak`; PLA 3.127 %). **« refusé »** only when the lip is one full circle with no slot and Rb(1 − e) > a(1 + e): then even the smallest ball does not pass the largest lip. Each other case: **« ça dépend »**, with the number, because the bending of the lip is not calculated. Never « bon ».
- No force wanted: the order check refuses and names the size, and the assistant offers a cup in two parts.
- The opening is shown rounded down, the ball rounded up.

**`CheckPoses`**: a value can also be `jointId:cos:sin:distance` or `jointId:qw:qx:qy:qz`. The old forms stay. For a joint of these kinds, the number of fields must be the number of its kind; else `E-CHECK-POSE-INVALID`. Poses prove only their instants. The card never says that a movement between two poses is free.

**`CheckEnvelope`**, closed forms, + − × ÷ and square root only:
- Turning slide: envelope of the pivot, made longer by the travel on the axis.
- Ball with lean limit T: a point at distance r and angle a from the axis can reach each angle from a − T to a + T. Along the axis: r·cos(max(0, a − T)) down to r·cos(min(180°, a + T)). Across: r·sin of the angle of this band nearest to 90°. cos(a ± T) = cos a cos T ∓ sin a sin T, so no angle function is needed. With a limit of the own turn, this is an upper value and the answer says « au plus ».
- For the reference plane of the query, use the angle between the axis and the normal of the plane in the same way.
- No lean limit: the sphere of radius r.
- A round face adds its facet distance.

**`CheckTravel`**, two or three movements at the same time. Row B5.11 makes the cells for one turn (`TravelCells.cs`, method in `annex.md` 9, "Travel of a hinge"). S11.5 adds the other movements to the same file:
0. Join the triangles of each flat face into tiles. Keep a pair of tiles only when they can meet. Turning slide: the two rings around the axis, one made longer by the travel, come nearer than the tolerance. Ball: the two ranges of distance to the centre do.
1. Start with one cell: the whole range of the limits. A turn with no limit = one full turn. A travel with no limit: refused as today for a slider; the card asks for a limit. A ball with no lean limit: the same.
2. At the centre of the cell, look for an overlap and measure the smallest gap g. If the centre is outside the limits, take the nearest value inside. So a contact that is found is always inside the range.
3. Safe gap = g − d, d = facet distances of the round faces of the two parts (0.0012046 R for a cylinder and a cone, 0.002408 R for a ball, as `RoundGap.cs`; each one is rounded up). Reason: a shaft on 64 facets is smaller than the true shaft.
4. Largest move of any point in the cell: turning slide: chord 2ρ·sin(Δturn/4) + Δtravel/2 (ρ = largest distance to the axis; Δturn at most 360°). Ball: ρ·(half diagonal of the lean cell, in radians) + ρ₂·Δown turn/2 (ρ from the centre, ρ₂ from the axis of the ball). If the centre was moved in step 2: the whole diagonal.
5. Contact: g + d_in ≤ tolerance (0.01). An overlap is a negative g. d_in = facet distances of the **hollow** round faces only. Reason: a hole on 64 facets is smaller than the true hole, and an outside round face is smaller than the true one. So only this is a proof. Stop. Give the place.
   - Safe gap ≤ tolerance, but no contact by this rule: if the two faces are round on parallel axes, or one is round and the other is flat and parallel to its axis, or one is a ball and the other is flat (distance from the centre less R), take the gap of the true radii (S11.4) and d = 0. At most the tolerance: contact. Above it: go to step 6 with this gap.
   - Else this cell is « trop proche pour ce calcul ». Keep its place and go on with the other cells, because a contact can still be found. With no contact at the end the answer is « ça dépend » with this place. Never bon, and never refusé.
6. Move < safe gap − tolerance: the whole cell is free (with no tolerance here, a check at 1.5 mm calls a true gap of 1 mm free: JNT-13). A move of at most 1/16 of the tolerance is also enough, as in ADR-0619 item 4: "free" then means a gap above 15/16 of the tolerance. Else cut its largest side in two (lean: in four).
7. Limit of 100,000 cells. It is a count and not a time, so each device gives the same answer. Reached: « pas vérifié », with the part of the range that is done. The second limit of B5.11, 1,000,000 distances, holds here too. S11.5 measures JNT-14 on the phone. If it takes more than 60 s, lower the count. The check runs in the background with « Arrêter ».

**The two parts of the joint itself** (ADR-0239: their contact is not a fault, their overlap thicker than 0.01 mm is):
- **A round outside face that does not change its place is left out of the cells, against each face of the other part.** It is the sphere of a ball whose centre is the centre of the joint, or the round side of a shaft on the axis of a turning slide. Take the sphere whole and the side endless: the real face is a part of it, so the real gap is never smaller. This gap is the same for each value. Measure it one time, with the true radii. If it shows an overlap (a shaft in a blind hole, for example), keep this pair in the cells.
- Each other pair of faces of the two parts is tested, for example the neck of the ball and the lip of the cup.
- For the two parts of the joint a cell is free when the move ≤ safe gap + 0.01. With a gap of 0 and an overlap of at most 0.01, the move must be ≤ 0.01. An overlap thicker than 0.01 + d_in: contact, stop. The number 0.01 stays here when he asks for a larger tolerance.
- Two flat faces that stay in contact during the whole movement can pass the limit of cells. Then « pas vérifié ». Never a shortcut.

- Lean cells use the turn vector (lean × direction). The angle between two turns is at most the distance between their vectors, so step 4 is a true upper bound (known property, general knowledge). The sine and cosine of a cell centre come from `SineCosine`.
- If each face of the moving parts is round around the axis of the ball, the own turn changes nothing: skip it.
- Counts of the rough trial of the first agent: finger under a washer 63 to 3,699 cells; rod in a plate at 15°: 337 cells without own turn, 11,557 with it. So the limit of 4,096 samples of today is too low for a ball.

**One path** [NEW]: `CheckTravel` gets the optional parameter `path`: 2 to 20 values, separated by `|`. Turning slide: `cos:sin:distance|…`. Ball: `qw:qx:qy:qz|…`.
- Each step of a turning slide changes one freedom only: the turn, or the travel. Else `E-CHECK-TRAVEL-INVALID`.
- Turn step: the short way, checked as a pivot of today (conservative advance). An exact half turn has two short ways: refused, add a point. Travel step: the exact sweep of a slider. Ball step: the shortest turn from one value to the next, around one axis, with ρ.
- Facet distance and the rule for the two joined parts: as above.
- The answer is « Ce chemin passe. Les autres positions ne sont pas vérifiées. » Poses never give this answer.
- **Without a path, the answer speaks of the whole range.** A good bayonet touches somewhere in its whole range, so the card then offers « Vérifier un seul chemin ». He moves the part; each time he lets go, one point is added.

**Order of assembly**: the joint gives the directions to try first: turning slide = both ways of its axis, then turning (B11.11); ball = out of the mouth of the cup.

## 3.6 Motion (`Design.Mechanics`, after S3.12)

- **Turning slide**: 2 motion columns: turn about the axis, move along it. The state is turns + rest, and a distance.
- **Ball**: 3 motion columns: turns about x, y, z of the child connector. State = quaternion (4 numbers), speed = 3 numbers. So the counts of positions and speeds differ: never index one with the other.
- **Step of a ball**, order 2, only + − × ÷ and root. w starts at w_old. Repeat 2 times: c = (1, w·h/4) made unit; q_mid = q·c; w_new = w_old + h·I⁻¹(moment(q_mid) − w × I w); w = (w_old + w_new)/2. Then q_new = q·(1, w·h/2) made unit. This is the same form as the free body of `sol-chocs-marche`. Use one function.
- **Friction** of a ball: a moment of at most T, against the turn, the same in each direction. Stick: solve for w = 0; if the length of the moment is ≤ T it holds. Slide: length = T, found by halving on one number. T low and high, typed. No default: « Il manque le frottement ».
- « Est-ce que ça tient tout seul ? » = needed moment M at rest compared with T low and high: M ≤ T low → « bon »; M > T high → « refusé »; else « ça dépend ». One number alone: never « bon ».
- **Stops**: turning slide = two stops of the present kind. Ball = one stop on the lean, along the direction of the lean, plus two stops on the own turn. No rebound.
- **Motor**: no motor on a ball (`E-MOTOR-JOINT-KIND`). On a turning slide: `MotorRecord` and `SpringRecord` gain `Part?` = `turn` or `travel`. Without it: the same code, and the card asks « Il fait tourner, ou il fait glisser ? ».
- **Screw**: a `TransmissionRecord` with `Lead`, driver joint = driven joint = the turning slide (`pieces-reliees` permits the same joint). Free nut on a vertical screw with no loss (efficiency 1): a = g / (1 + J(2π/lead)²/m).
- **Orders** (S3.3): turning slide: one order for the turn, one for the travel. Ball: lean along one fixed direction. Direction that changes: later.
- **Loop**: a rod with a ball at each end. The rod already has a parent, so the second ball gives `E-JOINT-PARENT-IN-USE`. The window offers « Garder cette liaison en attente » (state `waiting` of S3.2). It places nothing, and the answer is « pas vérifié » for this loop.

## 3.7 Window

- Tool « Liaison » (key L, ring E of a part). After the two touches, the card proposes the kind: two ball faces → « Rotule ». Two cylinder sides → « Pivot », with « Pivot glissant » beside it. The list on the card: Fixe, Pivot, Glissière, Pivot glissant, Rotule. Icon, name, one line of help.
- **« Bouger »** (ring N of the joint; phone: drag the part).
  - Turning slide: an arc and an arrow, both always visible. Drag along the axis = slide, across = turn. The first 8 pixels decide, then it stays.
  - Ball: drag a point of the part. The part turns by the shortest way from the old direction to the new one. A small ring at the end of the axis = own turn. Two opposite directions: keep the last turn axis.
  - At a limit the part stops at the limit and slides along it. The limit turns white and a short notice says « Limite : 30° ».
- **Card**: turning slide « Tourne : 30° », « Glisse : 12 mm ». Ball « Penchée : 30° », « Vers : 90° », « Sur elle-même : 45° ».
- **« Limites »** (ring E of the joint): turning slide: two lines, each with its own switch. Ball: « Penche jusqu'à » with a cone drawn on the cup, and « Tourne sur elle-même de … à … ».
- Marks: turning slide = double arrow with a circle; ball = circle with a point.
- Colours: handle in cyan (his hand), proposal in amber outline.

| State | Text |
|---|---|
| Free | « Rien ne touche, dans toute la plage. Plus petit jeu mesuré : 1,34 mm » |
| Too close to decide | « Ça dépend. Trop proche pour ce calcul, à 180° et 10 mm » with « Voir » |
| Contact | « La tige touche la plaque à 18° » with « Voir » and « Corriger » |
| Several contacts possible | « Dans cette plage, le doigt touche la rondelle à 180° et 10 mm » with « Vérifier un seul chemin » |
| One path free | « Ce chemin passe. Les autres positions ne sont pas vérifiées » |
| Unknown | « Pas vérifié : 62 % de la plage est faite. Réduis les limites » |
| Ball too large for the cup, no force | « La boule ne passe pas : ouverture 9,95 mm, boule 10 mm » |
| Friction missing | « Il manque le frottement » |

The gap that is shown is the smallest **safe** gap that the check measured, rounded down. It is a measured value and not the smallest possible value. A "smallest gap" in the cases is the true value: a test measures at this exact place and accepts at most 0.05 below.
Assistant\: same commands. The guide `docs/guides/agent-loop.md` gets the two kinds, the formula of the quaternion, `path` and one example.

## 3.8 Stop rule

- One false « bon » in a travel with two movements: stop.
- If the check of a ball passes 100,000 cells for the rod and plate of JNT-14, keep « pas vérifié » and the check of one path.
- Motion of the ball: if the error of JNT-18 is not divided by about 4 when the step is halved, stop, and keep the ball as `waiting` in the motion.

---

# 4. EFFECTS ON THE REST

- `CheckInterference`, `CheckWallsAndGaps`, sheets and STL export: no change for colours and joints. For a STEP solid: as an own body. For an incomplete one: as an STL mesh.
- 30 places treat a mesh body apart at d617d28f [REPO]. 23 test the kind: 16 in `Design.Core` (for example `Commands/BooleanStep.cs:33`, `Queries/CheckInterferenceQueryHandler.cs:414`, `Export/StepExport.cs:39`) and 7 in the app. 6 name `ImportStlCommand` (`FeatureList.cs`, `Regeneration.cs` three times, `KernelProjection.cs:656`, `DatumResolver.cs`). One is `Client.App/HistorySteps.cs:113`. Each one must say if it takes a STEP solid. B19.5 makes the list again as a test.
- A project with STEP parts needs its assets. On another device: the ZIP of B11.21. Without it: `E-STEP-ASSET` and « Il manque le fichier d'origine de {pièce} ».
- The probe `CrossPlatformProbe.cs` changes only in rows that `order.md` permits: one STEP shape, one ball, one turning slide.

# 5. FAULTS TO PLANT (each case names its own; these are for the big stops)

Colour: look inside the key of a result; colour of the instance written on its source; view « Couleurs » that writes records; texture that stays still when the part turns. STEP: inch read as mm; one face turned; one face removed; unit of the parent used for the part; source and target exchanged; second colour lost with no line; free surface shown as exact. Joints: limits of a new kind ignored; two movements checked one after the other; lean read as whole turn; facet gap of the ball; neck and lip left out of the travel; poses used as proof of a path; own turn lost at a drag; gyroscopic term removed.

# 6. WHAT THIS SHEET ASKED THE PLAN FILES TO ADD (done on 2026-12-24)

- `order.md`: the blocks B18, B19, S11 with the packages of this sheet. The proof rows B19.12 and S11.8 can change `CrossPlatformProbe.cs`, one time each. Rows S11.4 and S11.5 use the lock G.
- `registry.md`: `LookRecord`, `SetBodyLook`, `GetLooks`, `look.*`, `E-LOOK-INVALID`, token `LOOK`; `ImportStep`, shape asset, route `POST /step-readings`, codes and token `STEP`; `JointValue.Turn`, `JointLimits.TiltCos` and `Free`, new fields of three joint commands, `Part?` of motor and spring; `Deviation?` (mm) beside `SurfaceForm` on `BodyRecord`; **two new value forms of `CheckPoses`** (the registry said "no change" before); parameter `path` of `CheckTravel`; connector kind `Sphere`; prefixes `COL`, `STP`, `JNT`; areas `Look`, `Import`, `Joints`.
- `screens.md`: « Reprendre un modèle » without « (STL) »; two kinds in « Liaison »; « Vérifier un seul chemin »; palette of 1.5; card « Couleur ».

# 7. SOURCES AND THEIR STATE

- Repository at d617d28f: read, the large files in part.
- W1 ISO 10303-21 edition 3, https://www.steptools.com/stds/step/IS_final_p21e3.html: first 100,000 characters read by extract, two times. Comments, text codes and sections confirmed. Complex instances: not read.
- W2 STEP guide for item definition, https://steptools.com/stds/smrl/data/modules/item_definition_structure/sys/f_guide.htm: read by extract, two times. Two ways to place a part confirmed.
- W3 CAx-IF, Model Styling and Organization 1.10, 1 August 2025, https://www.mbx-if.org/home/wp-content/uploads/2026/08/rec_prac_styling_org_v1.10.pdf: text of sections 4 and 5 read. Priority and instance colour confirmed.
- W4 https://www.steptools.com/docs/stp_aim/html/t_conical_surface.html and t_toroidal_surface.html: the first was read again. It gives the attributes. It does not name the unit of the half angle; the unit comes from the context of the file. The formulas of the surfaces are general knowledge.
- W5 https://github.com/kovacsv/occt-import-js: read by extract. LGPL-2.1, tree, names, colours. Test judge only.
- W6 https://arxiv.org/abs/2606.05515: abstract read. It does not give shares of the kinds of faces. The number 17 % of free edges is unconfirmed and is not used.
- W7 https://cad.onshape.com/help/Content/Assembly/ball_mate.htm: read. Three turns, limit from the Z axis. The page of the cylindrical mate was read by the first agent only.
- W8 Fusion help on joints, W10 swing and twist, W11 usual faults of STEP files: search result only.
- W9 https://mujoco.readthedocs.io/en/stable/XMLreference.html: read. Ball = unit quaternion, range = whole turn, no other turn joint in the same body.
- G1 general knowledge, not confirmed by a source: default axes of a STEP frame, control points contain the surface, colour blindness matrices, OKLab numbers, angle between two turns at most the distance of their turn vectors.
- Planning scripts of the two agents (col.js, stp.js, pla.js, jnt.js, mot.js, cells.js, more.js, snap2.js), not part of the repository.

# 8. WHAT IS WEAK

- No real STEP file from another program was opened. Real files are often worse. The proof needs two or three files that he brings.
- The common edge chains for sphere, torus and free faces are designed, not tried in code. This is the hardest part of the reader.
- The time of a cut with fractions of 398 bits is not measured.
- The door by which `KernelProjection` gets a solid from an asset does not exist. B10.1 makes it. If B10.1 chooses another way, B19.5 follows it.
- The counts of cells come from a rough trial, not from the engine. The time on the phone is not known.
- The palette, the shift of the reserved colours and the textures were calculated, never seen on a screen. He judges them at the next big stop.
- The friction of a printed ball changes much with the print and the wear. No value is given.

# CASES
- COL-1. Set, undo, save. Box A gets #4f7fe8. GetLooks gives A: #4f7fe8, from own. Undo: from usual. Redo, save, open: same. A project with no look has the same bytes as before the row. Planted error: the empty list of looks is written in each file.
- COL-2. Instance. A has an instance B. A is #4f7fe8: B shows #4f7fe8, from source. B gets #f0d53c: A stays #4f7fe8. B loses its look: from source again. Planted error: the look of B is written on the origin of A, so A becomes yellow.
- COL-3. The colour changes no answer. A gap check and a mass exist, and a stored motion result if S3.5 is Done. Change the colour and the texture. The answers have the same hash, none is stale. Planted error: the look is part of the key of the result.
- COL-4. Cut and union. A blue box with a new hole stays blue. Blue united with blue is blue. Blue united with yellow: colour empty, texture kept only if equal, one `I-LOOK-DROPPED` names the two parts, and one line says it. Blue united with blue: no code. Planted error: the first part wins in silence.
- COL-5. Pixel. A face that looks along +z, own colour #4f7fe8, light 0.9115145: the pixel is (72, 116, 211), each number within 1. With no look the pixel is (128, 151, 186). The same part selected with the card Couleur open keeps (72, 116, 211), and the section view and the depth of a selected part still draw. Planted errors: colour taken as linear light and converted again; the depth pipeline has no second push constant range.
- COL-6. Reserved colours, picture only, tested on the 8-bit colour. #ffa040 is shown #dd800e, #ff8d84 #d96b63, #7fe3a1 #5ec282, #30eaff #00c6da, #00f8b0 #00c985. Each is at 0.10 or more from each sign. #ff0000 and the 7 colours of the palette do not move. GetLooks still gives #ffa040. Planted errors: the moved colour is saved; the distance is tested before the rounding, so #ff8d84 gives #dc6e66 at 0.0997.
- COL-7. Palette. Order Bleu, Jaune, Olive, Rose, Blanc, Brun, Prune. Smallest OKLab distance between two of them, worst of normal sight, protan and deutan (Machado 2009, severity 1.0, linear RGB, result cut to 0..1): 0.118. Smallest distance to a sign colour: 0.102 (Rose and the red). Planted error: Sarcelle #2f9486 added; its distance to Prune for deutan is 0.031.
- COL-8. View Couleurs. 28 parts have 28 different pairs of colour and texture. Part 8 is Bleu with stripes. Part 3 is deleted: the others keep their pair, and the next new part takes pair 3. The document version does not change. Planted error: the number is the place in the list, so all parts after 3 change.
- COL-9. STEP export. #4f7fe8 gives COLOUR_RGB(0.309803922, 0.498039216, 0.909803922). Each of the 256 values comes back exact with 9 decimals and with 6. The second reader in CI finds the same colour, each number within 1 of 255. First read one file of a known colour with it, for example the colour (0.5, 0.25, 0.75). If it gives linear values, `eng/step-reader/check.js` converts them with the sRGB law, and the ADR says it. Planted error: cut to an integer in place of rounding with 6 decimals; 125 of 256 values are wrong.
- COL-10. Refusals. #4f7fe, red and the texture zebra each give E-LOOK-INVALID with the value in the message, and the document does not change. #4F7FE8 is accepted and stored #4f7fe8. Copy to 5 same parts: one undo removes the 5 colours. Planted error: 5 undos are needed.
- COL-11. The texture follows the part. A box 40 x 20 x 10 with checks. Turn it by 90 degrees about z with PlaceBody and turn the camera by the same 90 degrees: the picture is the same within 2 levels for each pixel. Drill a hole that changes the box of the part: the squares away from the hole do not move. Planted error: the texture reads the vertex of the mesh in the axes of the project.
- STP-1. Text reader. One file holds: a comment inside a text, a text with two quotes, an entity on two lines, two entities on one line, a complex unit entity, a typed value LENGTH_MEASURE(25.4), a reference to a later entity. Entity 2 has the name l'axe /* pas un commentaire */ and the numbers 1, -0.25, 3. Planted error: a reader line by line.
- STP-2. Texts. The word Pièce comes back from Pi\X2\00E8\X0\ce, from Pi\X\E8ce and from Pi\S\hce. \X4\0001F527\X0\ gives the code 1F527. Planted error: \S\ ignored gives Pihce.
- STP-3. Damaged files. A file cut in the middle of a list on line 5: E-STEP-SYNTAX, line 5. Number 1 used twice on line 5: E-STEP-REFERENCE. A file that starts with solid x: E-STEP-NOT-STEP. A file with two points and no shape: E-STEP-EMPTY. The document version does not change. Planted error: the reader keeps the part before the cut and says nothing.
- STP-4. Round trip of our 11 samples, exact in our kernel: box 1000; hollow box 7488; named box 1000 with the name Bracket l'été; cylinder R10 H20: true volume 6283.185307, with 64 sides 6273.096981; plate 40 x 30 x 10 with a hole of diameter 6: 11717.256661 and 11717.710636. The count of solids, faces and cylinders is the count of StepSampleFilesTests. Planted error: the inner shell of the hollow box is added, 8512.
- STP-5. Units. A cube of 1 inch: 16387.064 mm3. A cube of 0.02 metre: 8000 mm3. A hole of 0.25 inch: 6.35 mm. The same cube with no unit: 1 mm3, W-STEP-UNIT-ASSUMED, and the button x25,4 gives 16387.064 (the button at B19.9, the rest at B19.2 to B19.4). Planted error: the prefix is ignored, the cube of 0.02 m has 8e-6 mm3.
- STP-6. Mixed units. A part in inches has its origin at x = 2 in its own context, and an assembly in mm places it at x = 100. The origin is at 150.8 mm. Planted errors: 102 (unit of the part forgotten) and 2590.8 (all in inches).
- STP-7. Place. Source frame at (0,0,5) with the default axes. Target frame at (10,20,30), z = (1,0,0), x = (0,1,0). The point (1,2,3) goes to (8,21,32). The same file with the two items in the other order gives the same place. Planted error: source and target exchanged gives (-18,-27,-4).
- STP-8. Two levels. The assembly of STP-7 is in another one, placed at (100,0,0) with z = (0,0,1) and x = (0,1,0). The point goes to (79,8,32). The same case written with MAPPED_ITEM gives the same place. Planted error: the two levels in the other order, (8,118,31).
- STP-9. Exact corners. Box 20 x 10 x 5, turned by the quaternion (1,2,3,4) made unit, centre (31.7,-12.3,8.9), each plane given by the centre of its face, written with 15 significant digits, and with 9, 7 and 3 decimals. Before the snap 0 of 24 corner tests are exactly on a plane. After it 24 of 24. Largest move (distance) 9.38e-14, 7.03e-9, 7.03e-7 and 7.03e-3 mm. Volume 1000.0000000, 1000.0000001, 1000.0000100 and 1000.0999837. Planted error: the snap has no limit, and a corner moved by 0.5 mm in the file is accepted.
- STP-10. Closed or not. Cube from (0,0,0) to (10,10,10). The top face turned: 4 wrong sides, a signed sum of 333.33. The top face missing: 4 wrong sides, a sum of 666.67. Both are not solids (B19.3). The missing face gives kind Mesh and the line 1 surface sur 6 (B19.6). Planted error: the test looks only at the sign of the volume.
- STP-11. All faces of the cube turned the other way: the volume is -1000. The app turns all, gives 1000 and says Retourné. Planted error: a negative volume is stored.
- STP-12. Cone. Radius 10 to 6 on a height of 12, half angle 18.434948822922 degrees. True volume 2463.008640, with 64 sides 2459.054017. The radius at the top is 6. Each strip of the cone is exactly flat. Second file: the same cone cut by the slanted plane z = 9 + x/2, so its top edge is an ellipse from (6, 0, 12) to (-8.4, 0, 4.8). True volume 2017.516648, with 64 sides 2014.354505. Each of the two files is written two times: with the half angle in degrees, and in radians (0.321750554397). The four readings give two shapes. Planted error: the half angle in degrees is read as radians; the radius at the top becomes 15.28. The app must then say that the cone is not read, for both files.
- STP-13. Sphere R10, 64 steps around and 32 from pole to pole. True volume 4188.790205, with facets 4171.995762. Largest distance between a facet and the sphere 0.024047 mm. The measured diameter is 20 exactly, from the true radius (at B19.5). Planted error: the diameter comes from the facets.
- STP-14. Torus 10 and 3, 64 steps around and 32 on the tube. True volume 1776.528792, with facets 1762.301535. SurfaceForm is facets, deviation 0.030105 mm. Planted error: the label is exact.
- STP-15. Counter-sunk hole. Plate 20 x 20 x 5, hole of diameter 3.4, cone of 90 degrees up to diameter 6.4: height of the cone 1.5, true volume 1939.053103, with 64 sides 1939.150959. A gap to a screw uses the radius 1.7 (at B19.5). Planted error: the cone and the cylinder do not share the points of their common circle, so the solid is open.
- STP-16. A simple servo: block 40 x 20 x 36, two ears 7.5 x 20 x 2.5 with 4 holes of diameter 4, shaft of diameter 6 with height 4. True volume 29537.433629, with 64 sides 29537.453806. One solid and 4 cylinder holes (B19.4), that a screw finds (B19.5), with its name (B19.7) and its colour (B19.8). Planted error: one hole face has a wrong direction flag.
- STP-17. Free curve, part 4 only. A quarter of a circle R10 as a curve with weights: at 0.5 (7.0710678, 7.0710678), at 0.25 (9.2978830, 3.6809471), both at 10 from the centre. Planted error: the weights are ignored, (7.5, 7.5).
- STP-18. Free curve distance. The curve z = x²/100 for x from 0 to 10, cut in 1, 2, 4, 8, 16: largest distance 0.25, 0.0625, 0.015625, 0.00390625, 0.0009765625. The rule of 0.02 mm stops at 4. Planted error: the distance is measured at the cut points only and is 0.
- STP-19. Free surface. Block 20 x 20 with the top 10 + 4(1 - x²/100)(1 - y²/100). True volume 4711.111111. Cells 4, 8, 16, 32 on each side: volume 4625, 4689.0625, 4705.5664, 4709.7229. Upper distance by the formula of 2.9: 1.000000, 0.250000, 0.062500, 0.015625. Real largest vertical distance: 0.765625, 0.219727, 0.058655, 0.015141, always below the upper distance. The reader stops at 32, label facets, deviation 0.015625. Planted errors: it stops at 16 and says 0.02; the control points are taken as points on the surface, so the upper distance is only the real one.
- STP-20. Same file without part 4 of the tool: kind Mesh, Forme incomplète : 1 surface sur 6 n'est pas lue (surface libre). A gap check on it is pas vérifié. Another part that crosses one of the five read faces: refusé. Planted error: the hole is closed by a flat lid with no line.
- STP-21. Answer with facets. Limit 0.2 mm, distance 0.012. Measured gap 0.30: bon. 0.205: ça dépend, between 0.193 and 0.217. 0.18: refusé, because 0.192 is below 0.2. Planted error: 0.205 gives bon.
- STP-22. Assembly of 4 screws and a plate. One product of a screw is used 4 times: for the screw 1 ImportStep and 3 AddInstance, for the plate 1 ImportStep. 5 parts, names Vis M3, Vis M3 2, Vis M3 3, Vis M3 4. No joint. One undo removes all. A mirrored fifth screw is not placed and the report counts it (B19.7). The card says 1 pièce en miroir (B19.9). Planted error: the mirrored part is placed without its mirror.
- STP-23. Colours. Solid blue, assembly node red: the part is red. One instance of two with its own green (CONTEXT_DEPENDENT_OVER_RIDING_STYLED_ITEM): only this one is green. No style: usual colour. One face yellow of area 100 on a blue solid whose other faces have area 500: blue, and the card says 2 couleurs. Planted error: the last style in the file wins.
- STP-24. Limits. 400,001 entities, 65 nested lists, 33 levels, 501 instances: each gives E-STEP-TOO-LARGE with its count. A product that holds itself: E-STEP-REFERENCE. Ten levels of ten instances (a file of a few kB): E-STEP-TOO-LARGE with the text "more than 500", and not a count of 10,000,000,000. Each ends in less than 2 s and does not use more than the memory of a good file of 16 MiB. Planted errors: no depth limit, the app closes; the tree is built first and counted after.
- STP-25. Replay. Open a STEP file, drill it, save, open again with a reader whose results are changed by the test: the project has the same volume and the same hash, because it loads the shape asset. Remove the shape asset: E-STEP-ASSET with the name of the part, the other parts stay. Planted error: the replay reads the STEP file again.
- STP-26. The same file on Windows, Linux, macOS and the emulator gives shape assets with the same SHA-256 (B19.4). The real phone, Android arm64, at B19.12. Planted error: the platform sine in the cone.
- STP-27. Fuzz. 10,000 files made from a good one by removing or changing one byte (fixed seed). Each result is a code, or a reading whose report is different or whose shapes are equal, or a changed number that is a valid number. No crash, no solid that is not closed under the label solid. Planted error: a missing parenthesis is accepted.
- STP-28. Exact strips. The plate of STP-4 turned by the quaternion (1,2,3,4) made unit and written with 7 decimals. After the snap, each of the 64 strips of the hole and each flat face is exactly flat in fractions, the solid is closed, and the volume is 11717.7106 within 0.001. Planted error: only the corners of three flat faces are moved; the strips are then not flat and the kernel refuses them.
- JNT-1. Turning slide place, in the frame of the parent connector, before the flip. Turn 30 degrees, travel 12: the point (10,0,0) goes to (8.660254, 5, 12). Planted error: the kind falls in the default of a slider, the point is (10,0,12).
- JNT-2. Ball place, lean 30 towards 0: quaternion (0.965925826, 0, 0.258819045, 0), the point (0,0,50) goes to (25, 0, 43.301270). Towards 90: (0.965925826, -0.258819045, 0, 0), point (0, 25, 43.301270). Planted error: the direction is mirrored, y = -25.
- JNT-3. Ball with own turn. Lean 30 towards 90, own turn 45: quaternion (0.892399101, -0.239117618, 0.099045761, 0.369643811). (0,0,50) goes to (0, 25, 43.301270), (10,0,50) to (7.071068, 31.123724, 39.765736). cos(lean) 0.866025404, own turn (0.707106781, 0.707106781). Planted error: own turn first in the frame of the parent; (0,0,50) goes to (-17.677670, 17.677670, 43.301270).
- JNT-4. Not a unit quaternion. (1,2,3,4): (0,0,50) goes to (36.666667, 33.333333, 6.666667), cos(lean) = 2/15 = 0.133333, own turn (-0.882353, 0.470588). (0,0,0,0) is E-JOINT-INVALID. Planted error: no division by 30.
- JNT-5. The centre stays. For the values of JNT-2 to JNT-4 the centre of the ball is on the centre of the cup within 1e-12 mm. Planted error: the turn is made around the origin of the part.
- JNT-6. Lean is not whole turn. Lean limit 30, own turn free. Lean 25 with own turn 90 is accepted, although the whole turn is 92.685 degrees. Turn 20 about x then 20 about y: lean 27.990891, accepted. Turn 30 and 30: lean 41.409622, own turn -8.213211, refused with E-JOINT-LIMIT. Planted error: the whole turn is compared with 30.
- JNT-7. On the limit. For each whole lean from 1 to 179 degrees and four directions (0, 37, 90, 213), the value typed exactly at its limit is accepted: 716 of 716. Lean 30.01 and 30.0001 with limit 30: refused with E-JOINT-LIMIT. Own turn limits -45 to 45: 45 and -45 accepted, 46 refused. An own turn limit with no lean limit: E-JOINT-INVALID. Planted errors: exact comparison with no margin, which refuses 343 of 716 good values; a margin of 0.02 degree, which lets 30.01 pass.
- JNT-8. Turning slide limits are independent. Only the travel is limited, 0 to 20: Free is turn, each turn is accepted, travel 20.001 is refused with E-JOINT-LIMIT. Then only the turn: Free is travel. A pivot and a slider keep the bytes of their records. Planted errors: a missing half is read as 0 to 0; InLimits returns true for a kind that it does not know, so 20.001 passes.
- JNT-9. Free motions. Turning slide: 1 turn and 1 move on the same axis. Ball: 3 turns at the centre. A test reads each kind of JointRecord.Kinds at each place of section 3.4, and a kind that does not exist throws at each one. Planted error: a new kind gives an empty list, so the part looks held.
- JNT-10. Direction of the frame. A cup open to +x and a ball with its neck to -z: with same, the neck comes out along +x of the parent. A whole sphere with no circle takes z of the part. Planted error: opposite as default, the neck goes into the cup.
- JNT-11. True gap. Ball 5 in cup 5.2, centres together: 0.2 for each value. On facets the gap is 0.1995 at rest and 0.1875 at a lean and an own turn of 2.8125 degrees together. Limit 0.19. Answer: bon. Planted error: facets give a false refusé.
- JNT-12. Held and forced, small lip. Cup 5.2, lip 1.5 past the centre, full circle, PLA with a strain at break of 3.127 %. Opening radius 4.978956, diameter 9.957911, shown 9,95 mm. Ball 5 is held and does not pass without force: refused. The lip must stretch by 0.4227 %. Forced ball: 5 x 0.96873 = 4.8437 is below 4.978956 x 1.03127 = 5.1346, so ça dépend with 0,42 %. Planted error: bon because the stretch is below the strain at break.
- JNT-13. Two movements together. Finger of radius 1, its axis across the joint from radius 10 to 15, at height = travel. Washer: inner radius 12, outer 30, height 8 to 12, slot of 40 degrees centred on 90. Turn full, travel 0 to 6: free, smallest gap 1. Turn full, travel 0 to 20: contact, for example at 180 degrees and 10 mm. Turn 80 to 100, travel 0 to 20: free, smallest gap 1.083778. Planted error: the turn is checked at travel 0 (gap 7) and the travel at 90 degrees (gap 3.104); both are free, so a false bon.
- JNT-14. Rod and plate. Rod of radius 4, length 60 from the centre. Plate from height 20 to 24 with a hole of radius 12, not the parent of the joint. Largest lean 17.991946 degrees. Limit 15: free, true smallest gap 12 cos 15 - 24 sin 15 - 4 = 1.379453. The hole has 64 facets: the measured gap at this place is 1.3655 and the safe gap 1.346. The app shows the smallest safe gap that it measured, rounded down: from 1,34 to 1,37 mm. Limit 18: contact, the overlap is 0.0037 mm. Planted error: the plate is measured at its lower side; the largest lean becomes 21.09 and a limit of 20 gives a false bon.
- JNT-15. Envelope of a ball. Points (0,0,60) and (4,0,60), lean at most 15: across 15.529143 and 19.392846. Along the axis: from 57.955550 to 60 for the first, from 56.920273 to 60.133186 for the second. Planted error: 60·sin 15 for both points.
- JNT-16. Path of a bayonet. Same finger as JNT-13. Path 0:1:0|0:1:20|-1:0:20, so travel 0 to 20 at 90 degrees, then turn 90 to 180 at travel 20. The whole range is refused. This path passes, smallest gap 3.104 mm, with Les autres positions ne sont pas vérifiées. The path 0:1:0|0:1:10|-1:0:10 is refused. A step that changes turn and travel together: E-CHECK-TRAVEL-INVALID. An exact half turn: the same code. Planted errors: the answer of the range is given to the path; only the points of the path are tested, so a thin wall of 1 mm between two points is not seen.
- JNT-17. Poses. jointId:0.866025404:0.5:12 and jointId:1:2:3:4 are read. The old forms give the same results. Two numbers for a ball: E-CHECK-POSE-INVALID. Planted error: four numbers read as two pivots.
- JNT-18. Conical turn, motion. Thin rod 1 m, 1 kg, I about its end 1/3, about itself 5e-5, held by a ball at its end, lean 30, g 9.81. Speed 4.122374015 rad/s about the vertical, one round in 1.524166726 s. End error after one round with 64, 128, 256, 512 steps: 2.5197e-3, 6.3060e-4, 1.5769e-4, 3.9426e-5 m: divided by 4. The lean stays 30 within 1e-12. Planted errors, 256 steps: gyroscopic term removed, the lean goes from 30 to 14.158; turn in the frame of the world, the lean goes above 132.
- JNT-19. A ball in one plane is a pivot. The same rod released at 90 degrees: period 1.933334854 s. The end comes back within 1e-5 m with 256 steps (6.3e-6). The pivot of S2.4 gives the same period. Planted error: the state has 3 numbers and passes through a blocked place.
- JNT-20. Holds alone. Rod 0.5 kg, centre of mass 60 mm from the ball, lean 30: needed moment 0.14715 N·m. Friction 0.16 to 0.20: bon. 0.10 to 0.14: refusé. 0.14 to 0.16: ça dépend. 0.16 alone: ça dépend, because one number never gives bon. No friction typed: Il manque le frottement. Planted error: friction in x and y separately. With a lean towards 45 degrees each part is 0.10405, below 0.14, so 0.10 to 0.14 gives a false ça dépend and 0.12 to 0.14 a false bon.
- JNT-21. Turning slide in motion. Free fall with a turn of 3 rad/s: after 0.5 s 1.22625 m and 1.5 rad. As a screw, lead 2 mm, 0.5 kg, J 1e-5 kg·m², no loss (efficiency 1): acceleration 0.049447536 m/s², after 0.5 s 6.180942 mm and 3.090471 turns. Planted error: the inertia of the turn is forgotten, 1.22625 m.
- JNT-22. Motor. A motor on a ball: E-MOTOR-JOINT-KIND. On a turning slide with no Part: the same code. With turn: accepted, the travel stays free. Planted error: the motor holds both freedoms.
- JNT-23. Loop. A rod with a ball at each end between two held parts: the second ball is refused with E-JOINT-PARENT-IN-USE, because the rod already has a parent, or accepted as waiting. The motion says pas vérifié and names the ball. A joint whose child is above its parent gives E-JOINT-LOOP. Planted error: the waiting ball is ignored in silence and the answer is bon.
- JNT-24. Old project. Each test project with pivots, sliders and planar joints opens with the same bytes, the same places and the same hash. URDF of a project with a ball: E-JOINT-KIND-UNSUPPORTED with the name of the joint. Planted error: the ball is written as a fixed joint.
- JNT-25. The joined parts in the travel. Ball 5 in cup 5.2, same joint, lip 1.5 past the centre. The neck is a cylinder of radius 2 on the axis, and it ends 40 from the centre. The outside radius of the cup is 8. The inner edge of the lip has radius 4.978956 at height 1.5, so the neck touches it at a lean of 90 - atan(1.5/4.978956) - asin(2/5.2) = 50.61 degrees. Lean limit 45: free, the smallest gap neck to lip is 0.460, and the check ends below 10,000 cells (about 4,700 in the check of the plan). Limit 55: refusé, contact neck and lip. Planted errors: the pair of the joint is left out, a false bon at 55; the gap of 0.2 between the ball and the lip stays in the cells: about 70,000 cells here, and above the limit of 100,000 with a neck of 60.
- JNT-26. Facets of a shaft. A round shaft of radius 20 moves in a turning slide past a wall that is 20.02 mm from the axis and is not a part of the joint. The true gap is 0.02 mm. The measured gap on facets goes up to 0.044 mm, because the facet distance is 0.0241. Limit of the check 0.03: never bon. Limit 0.01: never refusé, because the true gap is 0.02; at one angle the facet gap is 0.0200 and the safe gap is -0.0041. Planted errors: the facet gap 0.044 gives a false bon at 0.03; the safe gap alone gives a false refusé at 0.01.
- JNT-27. Forced ball that cannot pass. Cup 5.2, lip 3 past the centre, full circle, same PLA. Opening radius 4.247352. Stretch 17.72 %. 5 x 0.96873 = 4.8437 is above 4.247352 x 1.03127 = 4.3802: refusé. The same cup with 4 slots: ça dépend. Planted error: refusé for the cup with slots, or bon for one of the two.

# PACKAGES
- B18.0 | Answers COL-1 to COL-11, by an agent that does not write the code | Needs: B5.9 | Files: Design.Tests/Look/Cases/ (new) | Done when: a second agent calculates the numbers again | If it fails, keep: -
- B18.1 | [D] LookRecord, SetBodyLook, GetLooks, events, code | Needs: B18.0, B2.1 | Files: Design.Contracts/Look/LookRecord.cs (new), Design.Contracts/Document.cs, Design.Core/Commands/SetBodyLookCommand.cs and SetBodyLookCommandHandler.cs (new), Design.Core/Hosting/HandlerCatalog.cs, Design.Core/Queries/GetLooksQuery.cs and GetLooksQueryHandler.cs (new), Design.Core/Persistence/DocumentFile.cs, Design.Core/Preview/DocumentFork.cs, Design.Core/StepHistory.cs, Design.Core/Preview/PreviewDifferences.cs, Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs, Design.Core/Commands/BooleanStep.cs (union of two looks), docs/diagnostics.md, docs/design/registry.md, docs/guides/agent-loop.md, one ADR | Done when: COL-1 to COL-4 and COL-10 pass (the motion result of COL-3 only if S3.5 is Done), all test projects open with the same drawing and the same bytes | If it fails, keep: the view of B18.3 with no saved colour
- B18.2 | [V] Plain colour for each drawn body | Needs: B18.1 | Files: Client.Core/Rendering/DrawList.cs (DrawRecord), Client.Vulkan/DrawListExecutor.cs, Client.Vulkan/RenderPipeline.cs (second range for each pipeline with mesh.frag, also the depth pipeline), Client.Vulkan/Shaders/mesh.frag with its .spv and shaders.lock from compile.js, Client.App/SceneRenderer.cs, Client.App/SessionBodies.cs, Client.App/Look/ShownColour.cs (new) | Done when: COL-5 and COL-6 pass on the offscreen target; the present picture tests are unchanged for a project with no look; pictures on PC and phone; frame time under 16.7 ms if it was before | If it fails, keep: the present single colour and the saved record
- B18.3 | [U] Card Couleur and view Couleurs, PC and phone, same tool for the assistant | Needs: B18.2, B2.3, B2.8, P0.278 | Files: Client.App/Ui/WindowUi.Card.cs, WindowUi.Command.cs, WindowUi.Panel.cs, Window/WindowAction.cs (before P0.289: Ui/PanelAction.cs), WindowDispatch.cs, Client.App/Look/PartPalette.cs (new) | Done when: COL-7 passes, and COL-8 with 7 parts and plain colours; pictures at 1440 x 900, 384 x 823, on its side, 360 x 640; each target 48 on the phone; copy to the same parts is one undo | If it fails, keep: the view Couleurs only
- B18.4 | [UV] Six textures | Needs: B18.3 | Files: Client.Vulkan/Shaders/mesh-texture.vert and mesh-texture.frag (new) with .spv and shaders.lock, Client.Vulkan/GpuMesh.cs (second stream), RenderPipeline.cs, DrawListExecutor.cs, Client.Core/Rendering/DrawList.cs, Client.App/SessionBodies.cs, SceneRenderer.cs, Ui/WindowUi.Card.cs | Done when: COL-8 with 28 parts and COL-11 pass; no flicker at a far view; frame time as B18.2 | If it fails, keep: plain colours, the parts after 7 start again
- B18.5 | [X] Colours in the STEP export | Needs: B18.1 | Files: Design.Core/Export/StepExport.cs, Design.Tests/Export/StepSampleFilesTests.cs, eng/step-reader/check.js, one ADR (amends ADR-0070) | First step: read one file of a known colour with the second reader (COL-9) | Done when: COL-9 passes, a file with no look has the same bytes, the second reader in CI gives the colour | If it fails, keep: export as today, with the line Les couleurs ne sont pas dans le fichier
- B19.0 | Answers STP-1 to STP-28, and the small STEP files written by hand | Needs: B10.6 and S3.12 (start of the machines) | Files: Design.Tests/Import/Cases/ (new), Design.Tests/Export/StepSampleFilesTests.cs | Done when: a second agent calculates again, and occt-import-js reads the good files in the pipeline with the same volumes within 0.5 %. StepSampleFilesTests copies the good files to the folder of STEP_SAMPLES_DIR and adds them to samples.json with their solids, faces and volumes; eng/step-reader/check.js reads this list | If it fails, keep: -
- WHAT A ROW PROVES. Before B19.5 a case proves the reading only: solids, faces by kind, volume, largest distance. The part of a case that needs the document is proved later: measure, gap and screw at B19.5, incomplete part at B19.6, names at B19.7, colours at B19.8, card and buttons at B19.9, phone at B19.12.
- B19.1 | First act: the line "STEP import" of docs/limits.md. Then the reader of the text: tokens, entities, texts, limits, stop | Needs: B19.0 | Files: docs/limits.md, Design.Core/Import/StepText.cs, StepTable.cs (new), docs/diagnostics.md, docs/design/registry.md | Done when: STP-1, STP-2, STP-3 and the counts of STP-24 pass; 14 MB under 2 s on the PC; stop in 0.5 s | If it fails, keep: nothing, park the block
- B19.2 | Units, products and list of the content | Needs: B19.1 | Files: Design.Core/Import/StepUnits.cs, StepReading.cs (new) | Done when: the factors of STP-5 and STP-6; the list of a file names each solid, its faces by kind, and what is left out | If it fails, keep: the text reader, and the refusal Je ne sais pas encore ouvrir ce fichier with its list
- B19.3 | Solids with flat faces, exact corners, shape asset | Needs: B19.2, B10.1 | Files: Design.Core/Import/StepSolid.cs, StepSnap.cs, ShapeAsset.cs (new) | Done when: STP-9, STP-11, the shape part of STP-10 and the flat samples of STP-4 pass; the time of 100 cuts on the box of STP-9 is measured and written in the ADR of B19.5 | If it fails, keep: triangles with no snap, label facets
- B19.4 | Round faces: cylinder, cone, sphere, torus, common edge chains, exact strips | Needs: B19.3, S1.3 | Files: Design.Core/Import/StepSurfaces.cs, StepEdges.cs (new) | Done when: all 11 samples of STP-4, the shape part of STP-12 to STP-16 and STP-28 pass, and STP-26 on the three systems and the emulator | If it fails, keep: flat faces and cylinders, the rest is incomplete and named
- B19.5 | [D] Command ImportStep, solid in the kernel, each place that treats a mesh apart | Needs: B19.4 | Files: Design.Core/Commands/ImportStepCommand.cs and ImportStepCommandHandler.cs (new), Design.Core/Hosting/HandlerCatalog.cs, Design.Core/Features/KernelProjection.cs, FeatureList.cs, Regeneration.cs, Design.Contracts/BodyRecord.cs (Deviation), Design.Core/Persistence/DocumentFile.cs, the 30 places of section 4, docs/diagnostics.md, one ADR (amends ADR-0070, 0083, 0157) | Done when: STP-21 and STP-25 pass, and the measure, the gap and the screw of STP-13, 15 and 16; a test lists each place that treats a mesh apart and what it does with a STEP solid | If it fails, keep: STEP parts as meshes to look at
- B19.6 | Incomplete shapes: mesh, name, repair | Needs: B19.5 | Files: Design.Core/Import/StepOpening.cs (new), MeshRepair of B10.1, checks that give pas vérifié | Done when: STP-10 and STP-20 pass, no lid is made without a question | If it fails, keep: the refusal of this part, named, and the others open
- B19.7 | Assembly, instances, names, group of commands | Needs: B19.6 | Files: Design.Core/Import/StepAssembly.cs (new), StepOpening.cs | Done when: STP-5 without its button, STP-6, STP-7, STP-8, STP-22 without its card pass in both forms of STEP, and the names of STP-16 | If it fails, keep: files with one part; an assembly is refused with its count of parts
- B19.8 | Colours of the file | Needs: B19.7, B18.1 | Files: Design.Core/Import/StepColours.cs (new) | Done when: STP-23 passes, and the colour of STP-16 | If it fails, keep: usual colour and the line Couleurs non lues
- B19.9 | [UX] Window, phone, route, command line, assistant | Needs: B19.7, P0.278, B2.3 | Files: Client.App/StlOpening.cs renamed ModelOpening.cs, ProjectFiles.cs, PhoneFiles.cs, SessionScreen.cs, Ui/WindowUi.Home.cs, Ui/WindowUi.Card.cs, Design.Api.Http/Endpoints/StepReadingsEndpoint.cs (new), DesignSurface.cs, Design.Cli/Cli.cs, Design.Cli/Usage.cs, docs/guides/agent-loop.md | Done when: each state of 2.13 has a picture on PC and phone; the button of STP-5 and the card of STP-22; the assistant opens STP-22 through its fork; one undo removes the file | If it fails, keep: command line only
- B19.10 | Damaged files, limits, memory | Needs: B19.9 | Files: Design.Tests/Import/, eng/step-fuzz/ (new) | Done when: STP-24 passes, and STP-27 with 200 files in the gate; the gate gets at most 5 s more; the 10,000 files of STP-27 run one time by hand with the program eng/step-fuzz, with a line in the ledger. No pipeline of the repository has a schedule, so nothing runs at night | If it fails, keep: lower limits, written in the card
- B19.11 | Free curves and free surfaces as facets. First act: the sentence of the charter (2.9) | Needs: B19.10 | Files: docs/fr/charte.md, docs/CHARTER.md, Design.Core/Import/StepFree.cs (new), docs/limits.md, one ADR | Done when: STP-17, STP-18, STP-19 pass; no intersection of surfaces in the code | If it fails, keep: Forme incomplète, named
- B19.12 | [TH] Proof of STEP. Second set of faults by a fresh agent, both devices, then files that he brings | Needs: B19.8, B19.10, B18.5, B11.21, B19.11 | Files: Design.Tests/Scenarios, eng/scenario-run, eng/step-reader/check.js, CrossPlatformProbe.cs only if order.md permits this row | Done when: our export goes out and in with the same volume, names and colours; zero silent loss; STP-26 on the phone; eng/step-fuzz one time more with another seed; a project with STEP parts opens on the phone by its ZIP | If it fails, keep: correct, then a new second set
- S11.0 | Answers JNT-1 to JNT-27 | Needs: S3.12 | Files: Design.Tests/Joints/Cases/ (new) | Done when: a second agent calculates again, first of all JNT-25 and JNT-26, which are new | If it fails, keep: -
- S11.1 | [JUG] No silent default for a kind | Needs: S11.0 | Files: each file of the list in 3.4, in Design.Core and in Client.App; change only the places that stay silent today (known: JointTree.InLimits, the defaults of JointResults, GetFreeMotionsQueryHandler.Motions, CheckPosesQueryHandler.cs:290-295); one test for each place of 3.4 | Done when: a test kind that does not exist fails at each place, not one place stays silent; behaviour of today unchanged | If it fails, keep: nothing. S11.2 does not start
- S11.2 | [DJ] The two kinds: record, commands, place, limits, connectors, free motions | Needs: S11.1 | Files: Design.Contracts/Joints/JointRecord.cs, Design.Core/Commands/AddJoint, SetJointValue, SetJointLimits commands and handlers, AddGroupCommandHandler.cs, PlaceByConnectorsCommandHandler.cs, JointResults.cs, JointTree.cs, JointFollow.cs, ParentPass.cs, Design.Core/Queries/GetConnectorsQuery.cs and handler, GetFreeMotionsQueryHandler.cs, UrdfExport.cs, Design.Core/Persistence/DocumentFile.cs, docs/diagnostics.md, docs/design/registry.md, one ADR. CheckPoses, CheckEnvelope and CheckTravel refuse the two kinds with E-JOINT-KIND-UNSUPPORTED until S11.4 and S11.5 | Done when: JNT-1 to JNT-10 and JNT-24 pass, old projects keep their bytes | If it fails, keep: the turning slide alone
- S11.3 | [U] Window: place, move, limits, marks, tree, on PC and phone | Needs: S11.2 | Files: Client.App/JointGizmo.cs, JointArm.cs, TurnHandle.cs, ConstraintMarks.cs, ConstraintTree.cs, BodyActions.cs, SessionJoints.cs, Ui/WindowUi.Joint.cs, WindowUi.Place.cs, WindowUi.Preview.cs, docs/guides/agent-loop.md | Done when: a ball and a turning slide are placed, moved to a limit and undone, by hand on both devices and by the assistant; pictures at the four sizes | If it fails, keep: values typed on the card
- S11.4 | [GJ] Poses, envelope, true gap of a ball, held or forced | Needs: S11.2, B1.3, B5.4 | Files: Design.Core/Queries/CheckPosesQueryHandler.cs, CheckEnvelopeQueryHandler.cs, CurvedDistance.cs, docs/design/registry.md, one ADR (amends ADR-0201, 0215) | Done when: JNT-11, JNT-12, JNT-15, JNT-17, JNT-27 pass | If it fails, keep: poses only
- S11.5 | [G] Travel with two and three movements, one path, directions for the order check | Needs: S11.4, S1.3, B5.1, B5.11, B11.11 | Files: Design.Core/Queries/CheckTravelQuery.cs, CheckTravelQueryHandler.cs, TravelCells.cs (made by B5.11), planning block of the order check, docs/diagnostics.md, one ADR (amends ADR-0195, 0196, 0239) | Done when: JNT-13, JNT-14, JNT-16, JNT-25, JNT-26 pass; a check above 1 s can be stopped; the time of JNT-14 on the phone is measured and is at most 60 s. No phone: write « pas essayé sur le téléphone », and the next stop row measures it | If it fails, keep: pas vérifié with the done part, and the check of one path
- S11.6 | [UD] Motion: turning slide, screw, motor on one freedom | Needs: S11.2, S3.6 | Files: Design.Mechanics/, Design.Core/Mechanics/, MotorRecord and SpringRecord in Design.Contracts/Mechanics/ (Part), Design.Core/Persistence/DocumentFile.cs, the motor card in Client.App/Ui | Done when: JNT-21, JNT-22 pass | If it fails, keep: the joint is waiting in the motion
- S11.7 | Motion: ball, friction, stop on the lean | Needs: S11.6, S2.7 (the judge MuJoCo) | Files: Design.Mechanics/ (one quaternion step, shared with S7.2), Design.Core/Mechanics/ | Done when: JNT-18, JNT-19, JNT-20, JNT-23 pass; the free motion agrees with MuJoCo in a test, not its range. If MuJoCo is absent: write 'not run', and the comparison with the formulas of JNT-18 and JNT-19 decides | If it fails, keep: the ball is waiting, the answer is pas vérifié
- S11.8 | [TH] Proof: a lamp head on a ball and a nut on a screw, with their faults, by a fresh agent | Needs: S11.3, S11.5, S11.7 | Files: Design.Tests/Scenarios, eng/scenario-run, docs/fr/ce-que-l-app-sait-faire.md, CrossPlatformProbe.cs only if order.md permits this row | Done when: zero false bon, zero good object refused, both devices | If it fails, keep: correct, then a new second set