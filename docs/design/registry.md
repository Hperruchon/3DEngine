# One set of names, data and rules

Date: 2026-12-24. Repository read: `main` at d617d28f, v0.622. Section 2.1 was read at 0aceeba6, v0.624. Nothing was changed there. Since v0.622 these entered `main`: the new charter (v0.623, v0.624), and the rules, the order and the tool of the lanes (v0.625 to v0.627). They changed no code of the app.

This file is the authority for: commands, queries, events, records, diagnostic codes, projects, folders, data sheets, units, the words of an answer in the data, and the rules that combine them. `order.md` asks for "one list of names for the whole plan": this is that list.
`order.md` is the authority for: the numbers of the packages, their order, the lanes, the locks and the stops. Section 14 only gives the old names and the blocks of numbers.
`objects.md` is the authority for: the objects of the plan, their sizes, their numbers and their planted faults, also the catch of box 1.
`screens.md` is the authority for: names on the screen, places, gestures, colours, states, texts, the answer card.
If a sheet in `sheets/` or `five/` or the annex says something else on one of these points, the sheet is wrong. Most copies in this folder are corrected. Where one is not, this file wins. Section 17 gives the old name and the new name.
A sheet stays the authority for its method, its formulas, its cases and its proofs.

Marks: [REPO] exists today, read on disk. [NEW] does not exist, checked by a search of `*.cs`, `*.csproj`, `*.md`. [HIS] the owner decided. [AGENT] a reversible choice of this file. [RESERVED] the name is fixed here, and the detailed sheet of that milestone can still add fields.

## 1. Rules for names and forms

1. **Flat parameters.** `ParameterBinder.cs:152` [REPO] accepts string, number, integer, boolean, guid and datetime. It refuses an object and an array. Do not open this decision (ADR-0016).
2. **A list is one text.** Three forms only:
   - simple items: `a,b,c`. Example [REPO]: `AddGroup.memberIds`.
   - an item with parts: `a:b,c:d`. Example [REPO]: `CheckAssemblyOrder.groups`.
   - items that hold a list or decimal numbers: `|` between items, then `,` or `:` inside. Example [REPO]: `CheckPoses.poses`.
   No `;`, no `/`, no `-` between two indices.
3. **A name of a thing in a list** has the form that `AddRequirement.references` uses today [REPO, `RequirementResults.cs:68-70`]: `body:<id>`, `joint:<id>`, `face:<featureId>:<element>` or `face:<featureId>:<element>:<itemId>`. An edge is two faces, as `GetFaces` names it: `face:...,face:...`. A list of edges puts `|` between edges.
4. **A structure with levels is one JSON text**, at most 64 KiB. Only these fields use it: `AddDataSheet.sheet`, `AddMotion.orders`, `AddAssemblyPlan.steps`, `SetAssemblyStep.step`, and the cage of `CreateFreeBody` and `ReplaceCage` (lines of text, not JSON).
5. **Numbers.** A top-level number of a command or of a result is a JSON number with a unit kind (section 10). A number inside a JSON text is a decimal text with its unit text beside it. It comes back exactly as typed. One exception beside rule 6: `value`, `low` and `high` of `SetDataValue`, and `mass`, `massLow` and `massHigh` of `SetBodyMass`, are decimal texts. Reason: they become a `DataValue`, and a `DataValue` comes back exactly as typed.
6. **Angles.** Geometry keeps a cosine and a sine, a quaternion or a direction (CLAUDE.md, determinism rule 2). An angle that is an input of a calculation (order, free place of a spring) is a decimal text in degrees with its full turns. It places no geometry. Reason: 370 degrees is not 10 degrees. Package S3.3 writes this exception.
7. **Verbs of commands.** Things: `Add`, `Set`, `Remove`. Steps that make a shape: their own verb (`RepeatShape`, `RoundEdges`), then `Set...` to change the step, then the one general `RemoveFeature`. A thing with one value for a body or for the document has `Set...` only, and an empty value removes it. Exceptions that stay: `RemoveFloor`, `RemoveContactShape`, `UnfreeBase`, `DisconnectPins`.
8. **Verbs of queries.** `Get` reads. `Check` gives a verdict. `Propose` gives something to accept. `Compare` puts variants side by side. `ReadKicadBoard` reads a foreign file.
9. **Each record can be read by one query.** The sheets forgot this for motors, springs, transmissions, motions, stocks, dowels, strength checks and plans. Section 6 adds them.
10. **Version.** Each new command and query has schema version 1. A new optional field keeps version 1. Precedent [REPO]: `AddJoint.asPlaced`, `CheckInterference.gapRequirementId`.
11. **A step makes at most one new body.** It can consume several, as `Subtract` does today. `CommandBus.cs:424-431` [REPO] gives each new body the origin of the first consumed body, so two new bodies would have one origin. An action that needs more is a group: `DocumentSession.ApplyGroup` [REPO], one undo for all.
12. **The word "sheet" alone means the drawing sheet** (`SheetRecord`, `E-SHEET-*`) [REPO]. A sheet of values is a "data sheet": `DataSheetRecord`, `E-DATA-*`. The type name `SheetValue` is not used: `WindowUi.Pad.cs:253` [REPO] has a method with this name for the drawing sheet.
13. **One general word is not a code.** `E-SHAPE-INVALID`, `E-SURFACE-INVALID` and `E-TEXT-...` are too wide. A code names its thing.
14. **A change of `Design.Contracts` needs its ADR in the same commit** (`CLAUDE.md`, section "Stop and ask", first item). The owner accepted additions to saved data by an agent (Q71 A). Two conditions: all test projects open with the same drawing, and another agent reviewed.

## 2. Projects and folders

Since S5.1, `Design.Core` references exactly `Design.Contracts`, `Design.Kernel`, `Design.Values`, `Design.Mechanics` and `Design.Electric` (`DependencyDirectionGateTests.cs`) [REPO].

| Project | State | Package that makes it | References | Holds |
|---|---|---|---|---|
| `Design.Values` | [REPO] | P0.280 | none, no package | `DecimalText`, `Units` (one converter), `FitTable` (table of the gaps, B1.1), `SizeFormula` and `Fraction` (B17.18), `LowHigh`, `ValueState`, `Verdict`, `Verdicts.Worst`. Later `SineCosine` (S1.3) and `Library/` with its reader (B5.4) |
| `Design.Mechanics` | [REPO] | S1.1 | `Design.Values` | `Motion/`, `Ground/`, `Bars/`, `Solid/`, `Air/`, `IForceSource`, `ForceRecord`, `BodyMotion`, `IMedium` |
| `Design.AssemblyPlanning` | [NEW] | B11.9 | `Design.Kernel`, `Design.Values` | order of assembly, `IPairMotion` |
| `Design.Making` | [NEW] | B7.2 | `Design.Values` | the print rules first; from B15.1 the rules of flat, wood, milling and bend |
| `Design.Electric` | [REPO] | S5.1 | `Design.Values` | solver of circuits |
| `Design.Boards` | [NEW] | S9.1 | `Design.Values` | board rules, KiCad, maker files |

- No block references another block. `Design.Core` passes plain numbers between them.
- **Fields of `ForceRecord`** (S1.1), written only here: `body`, `against` (the body that pushes, or none), `point` (in the frame of the body), `force` (in the world), `moment` (in the world), `stiffness`, `damping` and `turnDamping` (symmetric 3x3, optional), `source`, `status`. S1.1 added `against` and `stiffness` (ADR-0801). The other texts cite this line.
- Reason for `Design.Values`: six sheets each made their own low and high value, their own words and their own rule for the worst word. Six copies of one rule drift, and one of them then gives a false "bon". A block stays usable alone, because `Design.Values` references nothing. [AGENT]
- `Design.Contracts` references none of these projects. It holds the saved form, as texts. `Design.Core` converts.
- P0.280 stays small: no library, no sine. Each part enters with its first use. `SineCosine` is here and not in `Design.Mechanics`, because the bend of a sheet needs the same function. S1.3 makes it with its proof (error below 1e-12, one fixed hash in a unit test on three systems; Android at S3.12): the tilt of the box needs it before S2.1.
- P0.280 is a new row, in the first lane, after P0.272. Two rows need it: B1.1 and S1.1. Reason: S1.2 and B1.2 both need `LowHigh` and `Verdict`, and both come before B2.1.
- B11.2 makes no project. It adds the family `fastener` to the library, with its reader and its first sheets.
- The readers of a shape for the making (`PlateReader`, `BendReader`, `MillingReach`) are in `Design.Core/Queries/`.
- Dropped: `Design.Catalogue`, `Design.Core/Making`, `Design.Mechanics.Tests`, `Design.Core/Components/Library/`, `Design.Making/Sheets/`, `Design.Boards/Library/`, `Design.Mechanics/Bars/LowHigh.cs`, `Design.Mechanics/Bars/Verdict.cs`, `Design.Core/Analysis/StrengthRunner.cs`.

**Folders of `Design.Contracts`** [NEW]: `Look`, `Fits`, `Data`, `Making`, `Strength`, `FreeForm`, `Mechanics`, `Components`, `Wiring`, `Boards`, `View`. Existing and used again [REPO]: `Fasteners`, `Assembly`, `Joints`, `Requirements`, `Groups`.

**Folders of `Design.Core`** [NEW]: `Sizes`, `Analysis`, `Mechanics`, `FreeForm`, `Outlines`, `Electric`, `Boards`. Existing [REPO]: `Import`, `Fasteners`, `Export`, `Persistence`, `Sketch`, `Features`. **Folders of `Design.Api.Http`** [NEW]: `Access`, `Mcp` (B16). The class `Design.Core/AppIdentity.cs` (B16.1) holds the name of the app one time.

**Expected answers**: `Design.Tests/<Area>/Cases/`, where Area is `Fits`, `Data`, `Rounds`, `Hollow`, `Objects`, `Repeat`, `Making`, `FreeForm`, `Assembly`, `Mechanics`, `Electric`, `Boards`, `Install`, `Access`, `Features`, `Sketch`, `Sizes`, `Look`, `Import` or `Joints`. This one folder is in `forbid` of the task that writes the code. The tests themselves stay one level up. A large area can have folders inside `Cases/`, for example `Mechanics/Cases/Ground/`. Dropped: `testdata/making`, `Design.Tests/Boards/Expected/`, `Design.Tests/Sheets/`.

**List to change for each new project**, in the package that makes it, all in one commit. This is the lock P of `order.md`:
1. `3DEngine.sln`, `Design.Core/Design.Core.csproj`.
2. `Design.Tests/Governance/DependencyDirectionGateTests.cs`: rule of a project with no reference (near 1193-1199), no package (1205-1212), exact list of `Design.Core` (1214-1220), class list (near 1259). Then the lists near 1319, 1373 and 1482, if the program that they name loads the block.
3. `Design.Tests/Governance/DeterminismCallGateTests.cs:41-42` (`LogPathProjects`).
4. `Design.Tests/Governance/BuiltAssemblyReferenceTests.cs:45` and `:53`.
5. `Design.Tests/Hosting/DocumentWriteGateTests.cs:43-44`.
6. `eng/android/check-platforms.js:20-27`.
7. `docs/INDEX.md`. `THIRD-PARTY-NOTICES.md` only if a text of another party enters.
8. `eng/android/check-apk.sh`, the list of the assemblies of the APK: in the first row whose code in `Design.Core` uses a type of the project. For `Design.Values` it is B1.2, or an earlier row that uses it. P0.280 did not add it: before the first use, the compiler can leave out the reference.
Proof each time: put `Math.Sin` in the new project and see the gate fail. Without the new name in the list, the gate passes and proves nothing.

### 2.1 Names that say what is done [HIS, 2026-12-24]

His rule: a name says what the project does, or the purpose of the class. No name of the app in it, no word of quality (Exact, Smart, Safe). The new names of this file follow it: `GetUnfreedZones`, `SurfaceForm`, `<name>.advised`. The present names `ExactSweep`, `Engine.Core/Exact/` and `Engine.Tests/Exact/` stay. Reason: there "exact" says that the calculation uses exact fractions, and his rule on the classes keeps their form. [AGENT] This plan uses the names of today until P0.286 is merged. Four readers without context read the list against the code at 0aceeba6. The review thread checked each fault that they found.

**Decided by him:**

| Today | New |
|---|---|
| `Engine.*`, with the new blocks of this plan (`Engine.Values` becomes `Design.Values`) | `Design.*`, the last words do not change |
| `3DEngine.Core`, `.Vulkan`, `.App`, `3DEngine`, `.Android` | `Client.Core`, `.Vulkan`, `.App`, `.Desktop`, `.Android` |

The rename is complete: code, tests, scripts, pipeline, plan and each document. The ledger may be rewritten for this rename only.

**The namespaces** [AGENT]: a namespace `ThreeDEngine.<X>` gets the name of its project, and the words after it do not change.

| Files of | Namespace today | New |
|---|---|---|
| `3DEngine.Core`, `.Vulkan`, `.Android` | `ThreeDEngine.Core`, `.Vulkan`, `.Android` | `Client.Core`, `.Vulkan`, `.Android` |
| `3DEngine.App` | `ThreeDEngine.Desktop`, `ThreeDEngine.Desktop.Ui` | `Client.App`, `Client.App.Ui` |
| `3DEngine` | `ThreeDEngine.Desktop` | `Client.Desktop` |
| the three test projects | `ThreeDEngine.Tests`, `.ImageTests`, `.VisionTests` | `Client.Core.Tests`, `Client.App.Tests`, `Client.OpenCv.Tests` |

The folder `Window/` uses the namespace `Client.App`, because no namespace has the name `Window`.

**The bare word `3DEngine`** [AGENT] changes only where it names the project or its folder: a path, a project file, the value of `--project`, a project reference. In a sentence and in a text of the program it is the name of the app, and it stays.

**Also decided by him, one "oui" for the three points:**

1. "Client" keeps one meaning. `HeadlessClients` in `DependencyDirectionGateTests.cs` becomes hosts, an agent on the stream becomes a subscriber, and `docs/glossary.md` gets the entry.
2. `NativeThreeDEngine` becomes `SessionScreen`: the host makes one for each session. `IThreeDEngine` leaves: it has one implementer and no consumer.
3. The word "engine" names the Design side only.

**The classes: each name keeps its form, only the word "Engine" is replaced** (he answered "mieux" to this rule on 2026-12-24):

| Today | New |
|---|---|
| `EngineHost`, `EngineHosting`, `EngineKit`, `EngineSurface` | `DesignHost`, `DesignHosting`, `DesignKit`, `DesignSurface` |
| `ServerEngine` | `ServerDesign` |
| `EngineWait` | `ScreenWait` |
| `DesktopEngineHost` | `DesktopHost` |
| `DesktopUi` | It left with row B2.15. `Client.App/Ui/AppWindow.cs` is the window |

**Also decided by him (one "oui" for these lines):**

- Programs: `engine` → `design`, `engine-api-http` → `design-api-http`.
- Settings keys `Engine:AssetFolder` and `Engine:DocumentFolder` → `Design:…`. An old settings file is still read.
- Native packages: `Engine.Geometry.Manifold.Native` → `Design.Geometry.Manifold.Native`, `Engine.Native.DearImGui` → `Client.Native.DearImGui`.
- The test projects are named after what they test.

**Names of the test projects** (decided by him on 2026-12-24): `Engine.Tests` → `Design.Tests`; `3DEngine.Tests` → `Client.Core.Tests`; `3DEngine.ImageTests` → `Client.App.Tests`; `3DEngine.VisionTests` → `Client.OpenCv.Tests`. No file moves to another project. `eng/test-floor.txt` and the `InternalsVisibleTo` lines follow.

**Never changed in P0.286:** `EntryCodec.Format` (`3dengine-document`), `.3de`, the data folders, the folder `<documents>/3DEngine`, the list of recent projects, the text in SVG, URDF, STL, STEP and PDF files, `org.threedengine.phone`, the activity name and the label of the phone, the text "3DEngine project (.3de)", the variables `ENGINE_*`, `3DEngine.sln` (several programs and tests find the root by it), the window title, the log prefix `3DEngine:` that the phone script reads. They are the name of the app, which is another question. B16.1 and B16.5 hold the risk for the photos.

**Traps of the step:**

1. A gate that looks for `Engine.` or `3DEngine.` finds nothing after the rename, and passes. At least these places: `DiagnosticsScanner.cs:267`, `DependencyDirectionGateTests.cs:1234`, `1235`, `1246` and `1567`, `eng/write-set-check/Judge.cs:78-98`, `150`, `151`, `376` and `443`, `DeterminismCallGateTests.cs:195`, `eng/repo-gates/DiscardedTasks.cs:20-29` (it keeps only files that exist). Each gets a planted fault after the rename, and must fail.
   These files also hold names of projects: `SupportedPlatformsGateTests.cs:136`, `TestAttributeGateTests.cs:27` and `31`, `UiLibraryGateTests.cs:21-26`, `MarkerGateTests.cs:131` and `159`, `KeptBooleanCollectionGateTests.cs:84-90`, `DocumentPathGateTests.cs:77`, `DocumentWriteGateTests.cs:41-44`, `BuiltAssemblyReferenceTests.cs:45-53`, `BackendSelectionTests.cs:137` and `182`, `NativePackageGateTests.cs:18-22`. Nobody checked which of them pass with an old name. The row checks each one, and plants a fault in each one that passes.
2. The pipeline builds two programs from `main`: the judge (`eng/write-set-check`) and `eng/repo-gates`. For the second one, the pipeline uses the judged commit when it changes a source of the gate program (`Judge.IsGateProgramSource`). So the old judge reads the rename commit. Way to do it, not tried yet: the three merges of row P0.286. Merge 1 teaches the judge, the gate program and the gates both names, and it renames the native packages (trap 4). Merge 2 renames. Merge 3 removes the old names. Conditions of merge 2:
   - The task file names each old path and each new path of a gate file exactly. Reason: the judge sees a rename as one deleted file and one new file.
   - Each commit that adds or removes a file under the folder of the contracts also changes a file under `docs/adr/` (`Judge.cs:376`).
   - `RepoGates.csproj`, `DiscardedTasks.cs:20-29` and `Program.cs:2` of `eng/repo-gates` hold names too.
   - A script proves that each renamed gate file is equal to the old file after the replacement of the names.
   With these conditions, the judge does not need merge 1 (read, not tried). The way of trap 4 needs it.
3. `3DEngine.Android` is not in `3DEngine.sln`: build it by its own command.
4. The two native packages come from the folder `nuget/` of the repository (`nuget.config`), not from a public site. Their two workflows build them under the new names, and the row commits the two files and the two references. Nothing is published outside. The line `dotnet nuget push` in `build-manifold-native.yml` stays a comment.
   - One merge cannot do this. A workflow pushes its package only in a run on `main`, and it never pushes one version two times.
   - Merge 1 gives the new names to the two packaging projects and to the two workflows. It also gives a new `package_version` in `eng/manifold-native/manifold-ref.txt` and in `eng/cimgui-native/cimgui-ref.txt`.
   - Wait for the two runs on `main`. Fetch the branches `native-package/<version>` and `native-package-cimgui/<version>`. Merge 2 commits the two files and the references.
   - Places with a name of a package: the two workflows, `Engine.Geometry.Manifold.csproj:21`, `3DEngine.Android.csproj:36`, `NativePackageGateTests.cs`, `SupportedPlatformsGateTests.cs:136`, `BackendSelectionTests.cs:182`, `DependencyDirectionGateTests.cs:1400`, `1612`, `1655` and `1656`, `eng/android/check-apk.sh:42`, `THIRD-PARTY-NOTICES.md`, and a comment in `nuget.config`.
   - Reserve way, read and not tried: take the native files out of the two present packages, and pack them again with `dotnet pack` of the two renamed projects, with the same versions. The binaries and their checksums stay. The checksums of the two packages change in `THIRD-PARTY-NOTICES.md`.
5. Names as text: `eng/android/check-apk.sh`, `eng/android/check-platforms.js`, `eng/test-floor.txt`, `.github/CODEOWNERS`, `ci.yml`, the tests that load an assembly or a source file by its name, each `InternalsVisibleTo` line (twelve in the project files, one attribute in `ManifoldGeometryBackend.cs:9`), the help text of the command line. Three tests start a program by its file name: `Engine.Tests/Cli/CliEncodingTests.cs:16` (`engine.dll`), `Engine.Tests/Http/HostGuardTests.cs:596` (`engine-api-http.dll`) and `3DEngine.ImageTests/DesktopDocumentTests.cs:253` (`3DEngine.dll`). `Engine.Tests/Pipeline/CrashReportTests.cs:15` holds the message of `Engine.Api.Http.Server/Program.cs:83`.
6. `.ignore` hides `tasks/` and `docs/reviews/` from ripgrep. A search for old names must read them too.
7. The gate "no old name" has a written list of permitted places, and a planted old name makes it fail.
8. `WriteSetGateTests` reads the `create` list of each present Done task, and it fails when a file of the list is absent. The row gives these lists the new paths.

A project and a namespace never have the name `Window`: `3DEngine.Vulkan` has a public class `Window`. The pieces of the new window have the folder `Window/`. The two pieces of B2.13 are `ProposalPanel` and `ProposalView`, because `ProposalCard` and `ProposalPreview` are types of today [REPO, `DesktopUi.Proposal.cs:1184`, `Proposals.Preview.cs:421`]. B2.13 moves the record `ProposalCard` to its own file before it deletes `DesktopUi.Proposal.cs`. A new type never ends with Helper, Manager, Utils, Common or Misc. The present class `Utils` of `3DEngine.Vulkan/Utils.cs` gets a name that says what it does. The first comment of a class says its purpose in one sentence.

## 3. One form for a value, one form for a data sheet

### 3.1 `DataValue` (`Design.Contracts/Data/DataValue.cs`, package B2.1)

| Field | Type | Meaning |
|---|---|---|
| `Key` | text | name from the closed list of its family |
| `Value` | decimal text or empty | the typical or only number |
| `Low`, `High` | decimal text or empty | the two sides. Guaranteed minimum = `Low`. Guaranteed maximum = `High` |
| `Text` | text or empty | a value that is not a number |
| `Unit` | text | from the list of section 10.2. "1" for a ratio |
| `Condition` | text or empty | example: `full`, `part`, `7.4 V`, `20 C` |
| `State` | text | one word of 3.2 |
| `Source` | text | address, page, or the reason |
| `Date` | text | yyyy-mm-dd |

A missing value is absent. It is never 0. `LowHigh` in `Design.Values` is the same thing as numbers: `Low?`, `Value?`, `High?`, `State`.

### 3.2 The states of a value: one list

| State | Meaning | Word on the screen | Can prove "bon" | Can prove "refusé" |
|---|---|---|---|---|
| `standard` | read in the standard, or two independent tables agree, or a law | norme | yes | yes |
| `sheet` | read in the sheet of the maker, or stated by the chosen shop | fiche | yes | yes |
| `published` | read in a study | étude | yes | yes |
| `measured` | measured on the real object of the person | mesuré | yes | yes |
| `typed` | the person states it for his object | écrit par toi | yes | yes |
| `chosen` | our value with a written reason | choisi | yes, only as a side `Low` or `High` | yes, only as a side |
| `supposed` | a guess of the person or of the app | supposé | no | no |
| `unconfirmed` | one table or memory; waits for a second reader | à confirmer | no: the word is "pas vérifié" | no: the word is "pas vérifié" |
| `unknown` | searched and not found | inconnu | no | no |

"Can prove" also needs the correct side: see 11.3.

| Old word | Sheet | New |
|---|---|---|
| fiche, mesuré, supposé, inconnu | `five/moteurs.txt`, circuit-imprime | `sheet`, `measured`, `supposed`, `unknown` |
| norm, crossed, maker, unconfirmed | vis-montage | `standard`, `standard`, `sheet`, `unconfirmed` |
| minimum, maximum, typical | nervures | not a state: `Low`, `High`, `Value` |
| measured, typed | nervures | the same |
| measured, sheet, standard, chosen | resistance | the same |
| measured, published, typed, guess | sol | `measured`, `published`, `typed`, `supposed` |
| bound min, typ, max | electronique | `Low`, `Value`, `High` |
| loi, norme, minimum garanti, recommandé, étude, typique, supposé | autres | `standard`, `standard`, `sheet` with `Low`, `sheet`, `published`, `sheet` with `Value` only, `supposed` |
| publié, atelier, mesuré, tapé, à confirmer | autres | `sheet` or `published`, `sheet`, `measured`, `typed`, `unconfirmed` |

### 3.3 `DataSheetRecord` (`Design.Contracts/Data/DataSheetRecord.cs`, package B2.1)

`Id` (identifier of the command), `Family`, `Key`, `Version`, `Name`, `Hash` (SHA-256 of the canonical text), `Text` (JSON), `Changes` (list of `DataValue` typed or measured by the person).

- The text never changes. A correction is a new version. The project keeps its copy, so a new library never changes an old project.
- A value in effect = the entry of `Changes` with the same key and condition, or with the same key and no condition, else the value of the text (ADR-0604 item 3).
- Canonical text: members in alphabetical order, shortest exact numbers. Two sheets with one hash are one sheet.
- At most 64 KiB for one sheet. Unknown members are refused.

Members of the JSON text: `format` (1), `family`, `kind`, `key`, `version`, `name`, `maker`, `reference`, `standard`, `edition`, `values[]` (form of 3.1), `tables[]` (`key`, `columns[]` with key and unit, `rows[]`, `state`, `source`), `sources[]` (`title`, `link`, `date`, `sha256`, `licence`, `readerA`, `readerB`), `shape`. Then the member of its family only.

| Family | Member of its own | Keys and content | Owner sheet | First sheets | Package |
|---|---|---|---|---|---|
| `material` | none | 12.1 | five/matieres, resistance | PLA Basic and "Autre" at B5.4; PETG Basic, PETG HF, C24, 6082 T6 and S235 at B7.1 | B5.4 |
| `process` | `errors[]`, `files[]` | nervures §7.3, autres §4 | nervures, autres | six starting sheets of nervures; later laser, router, water jet, milling, bend | B7.1, then B15.1 |
| `fastener` | none | vis-montage §4.1 | vis-montage | ISO 4762, 4032, 7089, 273, 7380-1, 10642, 4017, 2936, inserts, bearings, pins, wood screw | B11.2 |
| `tool` | none | vis-montage §4.1 (keys), §6 | vis-montage | hex keys, screwdrivers, hand | B11.2 |
| `component` | `connectors[]`, `pins[]`, `links[]`, at most 120 pins; `shape[]` with 40 forms at most (ADR-0409) | electronique §2.1 | electronique, `five/moteurs.txt` | `sts3215-7v4`, `sts3215-12v`, `sts3215-c046`, `xl330-m288` and 15 other parts (S5.7). A silicone wire AWG 22 and AWG 28 and a servo cable wait for a sheet that prints their numbers | S3.2 for a motor, S5.7 for the rest, S9.5 for the parts of a board |
| `spring` | none | stiffness, damping, free length, largest force | pieces-reliees | "Autre" | S3.2 |
| `transmission` | none | eta, etaBack, play | pieces-reliees | "Autre" | S3.2 |
| `surface-pair` | none | frictionLow..High as one value `friction`, one value `bounce` | sol | PLA on PLA at B5.4, then the pairs of sol §7 | B5.4, then S7.5 |
| `footprint` | `pads[]` | circuit-imprime §4 | circuit-imprime | first set of circuit-imprime §5 | S9.3 |
| `board-maker` | none | circuit-imprime §6 | circuit-imprime | two makers of circuit-imprime §6 | S9.7 |
| `propeller` | none | table speed, thrust, torque | autres | one 254 mm propeller of the cases | later |

- **A motor has one sheet** for mechanics and electricity: family `component`, kind `motor`, `servo` or `stepper`. The sheet of pieces-reliees and the sheet of electronique had two forms for one STS3215.
- **Never a mean in `Low`.** A value from a study with a deviation has `Value` = mean, `Low` and `High` = mean minus and plus k x deviation, with k for 95 % of the parts and 95 % confidence (n = 5: 4.203). `Source` holds n and the deviation, because `Condition` is `full` or `part` for a print (ADR-0604 item 12). One test of the library calculates `Low` again and refuses `Low` = `Value`. (`faits-a-confirmer` 3.2 A.)
- "PETG" is not a data sheet: two products of one maker differ by up to 1.8 in stiffness. A servo, an insert, a fuse and a coil have a maker and a model.
- A motor sheet is good for its voltage only. The voltage is in `Condition`. Another voltage makes the values `supposed`.
- The kinds of a component are the list of `electronique` 2.1. S9.5 adds four: `resistor` (ohm, tolerance, wattsMax), `led` (voltsLow, voltsHigh, ampsMax), `capacitor` (farad, voltsMax) and `header` (pins only). Before S9.5 they are refused.
- The key of a surface pair is the two surface names in alphabetical order with `+` between them: `pla+rubber`. The surface of a foot is `Surface` of its `ContactShapeRecord`. Without it: the family of its material (`pla`, `petg`, `steel`). No material and no field, or no sheet for the pair: friction 0 to 1.0. Never take the nearest pair.
- « Mon sol accroche assez » writes a value: the sheet `surface-pair` of this floor gets `friction` with Low = the necessary friction that the card shows, rounded up to 0.01, state `typed` (`AddDataSheet`, `SetDataValue`). It is never stored as yes or no.
- A limit of a process has two keys, `<name>.cannot` and `<name>.advised`. A physical value has one key with two sides. The exception is a component whose sheet gives two limits: the pairs `voltsLow` and `voltsHigh`, `ohmLow` and `ohmHigh`, `voltsOutLow` and `voltsOutHigh` stay two keys (`electronique` 3.2, and `led` above). The key with "Low" gives only `Low`, and the key with "High" gives only `High`. [AGENT]
- The library is `Design.Values/Library/<family>/<key>.json`, embedded. `GetLibrary` reads it, from B5.4 with the first sheets (ADR-0604 item 9). `AddDataSheet` copies one sheet into the project.
- Facts are typed again by hand. No text, drawing or whole table of a maker or of a standard is copied.

## 4. Records

"Origin" means: the record holds the identity of the first body of its chain (`BodyRecord.Origin`) [REPO, ADR-0227 item 5, used by ADR-0255 item 1 for screws]. So a later cut, hole or union keeps the record.

| Record | Fields | Event stem | Owner sheet | Package |
|---|---|---|---|---|
| `FitRecord` | Id, Function (11.6), FaceA, FaceB, OppositeA?, OppositeB?, Minimum?, Maximum?, Source? | `fit` | annex §4 | B1.1 |
| `NamedSizeRecord` | Id, Name, Formula, Kind (`length`, `number`) | `named-size` | plus-de-formes E4 | B17.4 |
| `SizeLinkRecord` | TargetId, Field, Formula. Key = TargetId + Field | `size-link` | plus-de-formes E4 | B17.4 |
| `LookRecord` | BodyId (origin, or the id of an instance), Colour? (`#rrggbb`), Texture? (`stripes`, `dots`, `checks`, `grid`, `wood`, `brushed`) | `look` | step-couleur-liaisons 1.3 | B18.1 |
| `SketchRecord` [REPO] | gains Construction? (list of ids), then the item `curve` | as today | plus-de-formes A3, D5 | B17.19, B17.14 |
| `DatumReference` [REPO] | gains Offset? | as today | plus-de-formes C3 | B17.11 |
| `SavedViewRecord` | Id, Name, Eye, Target, Up, Lens? (mm; empty = no perspective, with Height), LightDirection, LightForce, Shadow, FollowsBodyId? (origin; the other values are then for the part at rest, ADR-0852). Each direction is three numbers, never an angle | `saved-view` | `screens.md` 2.2 | B7.13 |
| `RequirementRecord` [REPO] | gains Measure? (`wall`; a gap has its function, ADR-0307), Source? | `requirement` | annex §6 | B2.4 |
| `DataSheetRecord` | 3.3 | `data-sheet` | this file | B2.1 |
| `MakingRecord` | BodyId (origin), MaterialId?, Filling? (`full`, or the percent that he typed: a decimal text from 0 to 100. `100` is not `full`), ProcessId?, Down? (direction), Mass? (`DataValue`), StockId?, Grain? (direction) | `making` | this file | B2.1 makes it with MaterialId and Filling. S3.1 adds Mass and MassGeometry (the geometry key of the body that had this mass). B7.1 adds ProcessId and Down. B15.1 adds StockId and Grain |
| `StrengthCheckRecord` | Id, Name, Kind (`catch` now; `bending`, `whole` with their reader), BodyId, OtherBodyId?, ContentsMass?. StepId?, HeldFaces?, Forces? and Ends? come with their first reader | `strength-check` | resistance A8, ADR-0814 | B5.6 |
| `FreeFormRecord` | FeatureId, StartCells, Offsets, Creases, Keep, Deforms | none: the body changes | forme-libre §8 | B9.3 |
| `BodyRecord` [REPO] | gains SurfaceForm? (empty = each face keeps its true form, `facets`) | `body` | forme-libre §8 | B10.1 |
| `BodyRecord` [REPO] | gains Deviation? (mm), beside SurfaceForm | `body` | step-couleur-liaisons 2.5 | B19.5 |
| `HardwareRecord` | Id, Kind (`screw`, `nut`, `washer`, `insert`, `pin`, `bearing`, `wood-screw`, `dowel`), SheetId, Size, Length?, BodyId (origin), Hole?, Seat, Point?, Offset, TurnX, TurnY, TurnZ, Flip | `hardware` | vis-montage §4.2 | B11.4; `wood-screw` and `dowel` at B15.8 |
| `FasteningRecord` | Id, Hold (`direct`, `nut`, `insert`, `through`), HeadBodyId, HoldBodyId, HardwareIds, CutIds, AskedForce?, Stays (`short`, `months`), OpenedOften | `fastening` | vis-montage §4.3 | B11.6 |
| `AssemblyPlanRecord` | Id, BaseBodyId, BaseBy, Steps | `assembly-plan` | vis-montage §4.4 | B11.17 |
| `StockRecord` | Id, MaterialId, Kind (`sheet`, `board`), Length, Width, ThicknessNominal, ThicknessLow, ThicknessHigh, GrainAlongLength, Count? | `stock` | autres §4 | B15.7 |
| `MotorRecord` | Id, JointId, SheetId, ComponentId?, Reverse | `motor` | pieces-reliees §6, ADR-0812 | S3.2 |
| `SpringRecord` | Id, SheetId, JointId? or PointA and PointB, FreePlace | `spring` | pieces-reliees §6 | S3.2 |
| `TransmissionRecord` | Id, SheetId, DriverJointId, DrivenJointId, RatioTop, RatioBottom or Lead | `transmission` | pieces-reliees §6 | S3.2 |
| `JointRecord` [REPO] | State gains `waiting` beside `tight` and `loose` | `joint` | pieces-reliees §6 | S3.2 |
| `JointRecord` [REPO] | Kind gains `ball` and `turning-slide`; `JointValue` gains Turn? (four numbers); `JointLimits` gains TiltCos? and Free? (`turn`, `travel`) | `joint` | step-couleur-liaisons 3.3 | S11.2 |
| `MotorRecord`, `SpringRecord` | gain Part? (`turn`, `travel`) for a turning slide | `motor`, `spring` | step-couleur-liaisons 3.6 | S11.6 |
| `MotionRecord` | Id, Name, Orders, HeldBodyIds, WeightX, WeightY, WeightZ (direction), AcceptedDelay? (s), AllowedGap? (mm, sliders), AllowedTurn? (decimal text in degrees, pivots; ADR-0808) | `motion` | pieces-reliees §6 | S3.3 |
| `FloorRecord` | Height, NormalX, NormalY, NormalZ, Surface ("unknown" is « Sol inconnu »). One for each document | `floor` | sol §5, ADR-0810 | S7.5 |
| `ContactShapeRecord` | BodyId (origin), Kind (`faces`, `ball`, `wheel`), Centre?, Axis?, Radius?, Width?, Surface?, Geometry? (the shape of the numbers) | `contact-shape` | sol §5 | S7.5 |
| `ComponentRecord` | Id, Name, SheetId, BodyId? (origin), Settings (`address`, `rowVolts`, `jumper`, `watchJoint`, `watchBody`, `activeWhen`, `touchAt`) | `component` | electronique §2.2, ADR-0812. The last four settings are the ones of a sensor (ADR-0855) | S5.5 |
| `MotionConditionsRecord` | Gravity (a number in m/s2, more than 0 and at most 100), FrictionLow, FrictionHigh (factors on the friction of the sheets, 0 < low <= 1 <= high <= 10), AcceptedDelay? (for a motion that has none of its own). One for each document | `motion-conditions` | screens 2.2, « Conditions » | S6.1 |
| `MotionTrialRecord` | Id, Name, MotionId, ResultKey (key of the result in the store of B2.2) | `motion-trial` | screens 2.2, « Essais » | S6.1 |
| `ConnectionRecord` | electronique §2.3, with `WireSheetId` = a data sheet | `connection` | electronique §2.3, ADR-0813 | S5.6 |
| `PinOrderRecord` | OwnerId (a component, or a footprint sheet), ConnectorId?, Method (`sheet`, `marking`, `meter`), Date, Note | `pin-order` | electronique §2.5 | S5.6 |
| `ElectricConditionsRecord` | AmbientCelsius, WantedMinutes?. One for each document. The groups of blocked motors come with their first reader | `electric-conditions` | electronique §2.6, ADR-0813 | S5.6 |
| `WirePathRecord` | Id, ConnectionIds, Points, BendRadius, Slack | `wire-path` | electronique §2.4 | S5.13 |
| `BoardRecord` | circuit-imprime §4, with `MakerSheetId?`. Empty: `CheckBoard` uses the sheet « Prudent » | `board` | circuit-imprime §4 | S9.4 |
| `BoardPartRecord` | Id, BoardId, ComponentId, FootprintSheetId, X, Y, QuarterTurns, Side, Locked | `board-part` | circuit-imprime §4 | S9.5 |
| `SymbolPlaceRecord` | ComponentId, X, Y | `symbol-place` | circuit-imprime §4 | S9.5 |
| `BoardTrackRecord`, `BoardTextRecord` | circuit-imprime §4 | `board-track`, `board-text` | circuit-imprime §4 | S9.6 |
| `BoardPlaneRecord` | circuit-imprime §4 | `board-plane` | circuit-imprime §4 | S10.1 |
| `PropellerRecord` | Id, JointId, SheetId, Reverse | `propeller` | autres §14 | later |

Dropped records: `CatalogueSheetRecord`, `ComponentSheetRecord`, `FootprintRecord`, `BodyMassRecord`, `WoodScrewRecord`, a dowel record, a surface pair record.

**Why B2.1 makes `MakingRecord`.** S3.1 (mass) and B5.4 (material) both need it, and nobody knows which one comes first. If S3.1 waits for B5.4, the first machines stop comes 9 rows later in the play of `order.md`. If B5.4 waits for S3.1, the boxes wait for the download of MuJoCo. So the common row makes it. B5.4 then brings the sheet of the PLA and its use.

**Rules of `MakingRecord`** (one answer to four sheets):
- Hole, cut, size change, translate and place change nothing.
- `Rotate` turns `Down` and `Grain` with the same matrix, because `Rotate` turns the shape in its own frame. `MirrorBody` mirrors them.
- A union of two parts keeps a field only when both parts have the same value. A different material, process or grain empties the field, and the app says it: "pas vérifié" or "pas choisie". Reason: "take the first body" can give a "bon" for the wrong matter.
- The mass typed for a part becomes `supposed` after a step that changes the shape. `MassGeometry` holds the geometry key of the body at the time of the weighing, and it must be the key in effect. A change of a known material or filling also makes the mass `supposed`, and a union has no typed mass (ADR-0805).
- An instance uses the record of its source until it has its own.
- A weighed mass wins over density times volume.

**A sensor has no record of its own** (S6.2). It is a `ComponentRecord`, and its `Settings` hold `watchJoint`, `watchBody`, `activeWhen` and `touchAt` (ADR-0855). An order that waits for a sensor stands in `MotionRecord.Orders` and names the component.

**Direction of a transmission** (S3.2): the sign of `RatioTop` or of `Lead` is the sign of G in `pieces-reliees` 3.9, and it gives the direction. `RatioBottom` is above 0. A rack stores `Lead` = pi x diameter, with its sign. The client calculates this number, and the command records it. [AGENT]

**Rule of what is held** (one answer to three sheets): `MotionRecord.HeldBodyIds` is the only list. With no floor, a body with no joint is held, and the answer names it. With a floor, a body that is not in the list is free. An empty list is permitted only with a floor.

## 5. Commands

Common: each command has the optional identifier of its command as its thing's `Id`, as today. `?` = optional. Lengths are millimetres. Bodies are named by `bodyId`, and the handler stores the origin where section 4 says so.

### 5.1 Lane of the boxes

| Command | Fields | Package |
|---|---|---|
| `AddFit` | function, faces (`face:...,face:...`, 2 or 4 names, in the order A, B, opposite A, opposite B), minimum?, maximum?, source? | B1.1 |
| `SetFit` | fitId, and the same fields | B1.1 |
| `RemoveFit` | fitId | B1.1 |
| `AddRequirement` [REPO] | gains measure?, source? | B2.4 |
| `SetConeSize`, `SetSphereSize` | the fields of `SetCylinderSize` [REPO] with the sizes of `CreateCone` and of `CreateSphere` | B2.16 |
| `AddSavedView`, `SetSavedView`, `RemoveSavedView` | the fields of `SavedViewRecord`; savedViewId | B7.13 |
| `ChamferEdges` | bodyId, edges, size | B3.1 |
| `RoundEdges` | bodyId, edges, radius | B3.2 |
| `SetChamfer` | chamferId, edges, size | B3.5 |
| `SetRound` | roundId, edges, radius | B3.5 |
| `RemoveFeature` | featureId. The step stays in the history and adds nothing. Later steps run again, as in ADR-0609 | B3.5 |
| `HollowBody` | bodyId, thickness, openFaces, keep (`inside`, `outside`), as in ADR-0607 and ADR-0608 | B4.1 box and cylinder, B4.2 drawn contour |
| `SetHollow` | hollowId, thickness, openFaces, keep | B4.4 |
| `CutForLid` | bodyId, kind (`slide`, `hinge`, `rim`, `clip`), openFace, directionX, directionY, directionZ, the sizes of the family (below), catch (`none`, `arms`), armLength, armWidth, slitWidth, hookLength, notchLength, notchDepth, bumpHeight, bumpCrest | B5.2 slide, B5.5 catch, B5.8 hinge, B5.13 rim, B5.10 clip |
| Sizes of `CutForLid` | slide: wallSide, grooveDepth, grooveHeight, lidThickness, lipThickness, gapFunction, lipRise? (B8.4; absent = flat lip). hinge: pinDiameter, pinLength, knuckleDiameter, knuckleWidth, knuckleCount, lidHeight, wall, gapFunction. rim: lidThickness, rimDepth, rimThickness, gapFunction, gap? (absent = the middle of the range of the function). They are JSON numbers of the kind `length`, but gapFunction is a name and knuckleCount a whole number of the kind `count`. Only the rim takes `gap`, because only its card has « Jeu du rebord ». Each kind also takes lidLengthExtra? and lidWidthExtra?: the difference with the box (absent = 0). A clip has the sizes of a rim (lidThickness, rimDepth, rimThickness, gapFunction, gap?) and of its two arms: armLength, armWidth, slitWidth, hookLength, notchLength, bumpHeight, bumpCrest (ADR-0864) | as above |
| `CreateLid` | cutId, bodyName. The lid reads its sizes from the cut | B5.2 |
| `SetLid` | cutId, and the fields of `CutForLid` | B5.2 |
| `AddTongue` | bodyId, edges, thickness, height | B5.12 |
| `CutTongueGroove` | tongueId, bodyId, gapFunction. The groove reads its sizes from the tongue | B5.12 |
| `SetTongue` | tongueId, thickness, height | B5.12 |
| `AddDataSheet` | sheet | B2.1 |
| `SetDataValue` | sheetId, key, value?, low?, high?, text?, unit, condition?, state, source, date? | B2.1 |
| `RemoveDataValue` | sheetId, key, condition? | B2.1 |
| `RemoveDataSheet` | sheetId. Refused while a record uses it | B2.1 |
| `SetBodyMaterial` | bodyId, materialId?, filling? (`full` or a percent) | B2.1 |
| `SetBodyLook` | bodyId, colour? (`#rrggbb`), texture?; both absent removes the look | B18.1 |
| `AddStrengthCheck` | checkName, kind, bodyId, otherBodyId?, contentsMass? | B5.6 |
| `SetStrengthCheck` | strengthCheckId, and the same fields | B5.6 |
| `RemoveStrengthCheck` | strengthCheckId | B5.6 |
| `RepeatShape` | nervures §6.4, ADR-0606 and ADR-0316: the rib, the groove, the hole and the grid are there. `skip` is `2,5` or `2:3,4:1`. The count starts at 0, as `i` in the formula of nervures §6.5. Each copy can be left out, but not all | B6.2 rib, B6.5 groove, hole, grid, B6.7 outline |
| `SetRepeat` | repeatId, and the values of `RepeatShape` | B6.3 |
| `MirrorBody` | bodyId, mode (`new`, `joined`), plane | B6.6 |
| `SetMirror` | mirrorId, plane | B6.6 |
| `SetBodyProcess` | bodyId, processId?, downX?, downY?, downZ? | B7.1 |
| `FreeBase` | featureId, cellsX, cellsY, cellsZ | B9.3 |
| `UnfreeBase` | featureId | B9.3 |
| `MoveCagePoints` | featureId, points `3,8,9`, dx, dy, dz, mirror (empty, `x`, `y`, `xy`) | B9.3 |
| `SetCageCrease` | featureId, edges `3:8,8:9`, crease | B9.3 |
| `KeepMatter` | featureId, stepId, thickness. 0 removes it | B9.4 |
| `CreateFreeBody` | cage, bodyName | B9.9 |
| `SplitCageLoop` | featureId, edge `3:8`, fraction | B9.9 |
| `ExtrudeCageFaces` | featureId, faces, dx, dy, dz | B9.9 |
| `RemoveCageItems` | featureId, faces, edges | B9.9 |
| `ReplaceCage` | featureId, cage | B9.9 |
| `SolidFromMesh` | bodyId, scale, weldDistance, repairs | B10.1 |
| `Hole` [REPO] | gains directionX?, directionY?, directionZ?, element `free` | B10.1 |
| `ImportStl` [REPO] | gains sourceHash?, deviation? | B10.2 |
| `AddFaceText`, `SetFaceText` | forme-libre §8, `AddText` | B10.3 |
| `AddFacePattern`, `SetFacePattern` | forme-libre §8 | B10.3 |
| `DeformBase`, `SetDeform` | forme-libre §8 | B10.5 |
| `AddHardware`, `SetHardware`, `RemoveHardware` | fields of `HardwareRecord`; sheet? only when the document does not hold it | B11.4 |
| `SetBodyRole` [REPO] | accepts `bought` | B11.4 |
| `CutForHardware`, `SetCutForHardware` | vis-montage §5 | B11.7. B11.6 uses `Hole` and adds `SetHole` (ADR-0881) |
| `AddFastening`, `SetFastening`, `RemoveFastening` | fields of `FasteningRecord` | B11.6 |
| `AddAssemblyPlan`, `SetAssemblyPlan` | baseBodyId, baseBy, steps (JSON text); `Set` takes planId | B11.17 |
| `SetAssemblyStep` | planId, stepId, step (JSON text) | B11.17 |
| `RemoveAssemblyPlan` | planId | B11.17 |
| `AddStock`, `SetStock`, `RemoveStock` | fields of `StockRecord` | B15.7 |
| `SetBodyStock` | bodyId, stockId? | B15.7 |
| `SetGrainDirection` | bodyId, x?, y?, z? | B15.7 |

| `SetSketchConstruction` | sketchId, itemId, construction | B17.19 |
| `AddSketchConstraint` [REPO] | gains the kind `smooth` | B17.3 |
| `SetSketchEdgeEnds` | sketchId, itemId, startId, endId | B17.12 |
| `AddSketchCurve`, `SetSketchCurve` | sketchId, points, smoothStart?, smoothEnd?; `Set` takes curveId | B17.14 |
| `AddNamedSize`, `SetNamedSize` | name, kind (only `Add`), formula; `Set` takes namedSizeId | B17.4 |
| `RemoveNamedSize` | namedSizeId, users (`refuse`, `keep`) | B17.4 |
| `SetSizeFormula` | targetId, field, formula. Empty removes the link | B17.4 |
| `RevolveSketch`, `SetRevolve` | sketchId, axis (`line:<id>`, `u`, `v`), cosine?, sine?, place? (`forward`, `back`, `middle`), bodyName?; `Set` takes revolveId | B17.1, B17.8 |
| `SweepSketch`, `SetSweep` | sketchId, pathId, startPointId, place (`path`, `drawn`), cosine?, sine?, bodyName?; `Set` takes sweepId | B17.2 |
| `LoftSketches`, `SetLoft` | sketchIds, match (`points`, `rays`), shift, bodyName?; `Set` takes loftId | B17.11 |
| `CreateDatum` [REPO] | gains offset?; accepts an origin plane | B17.11 |
| `SetBodyLook` | bodyId, colour?, texture?. Both empty: the record goes | B18.1 |
| `ImportStep` | asset, shape, name? | B19.5 |

- **A lid is a group of steps**, not one large command: `CutForLid`, `CreateLid`, one `AddFit` for each pair of faces, `AddJoint`. One undo removes all. The annex says "one step"; for the person it is one step. Rule 11 of section 1 gives the reason.
- **A tongue with its groove is a group of two steps**: `AddTongue` on one part, then `CutTongueGroove` on the other part. One undo removes both. If there is no other part, `AddTongue` is alone. Rule 11 of section 1 gives the reason.
- **A dowel is hardware**: `AddHardware` with kind `dowel`, plus two `Hole` steps in the same group. A wood screw is hardware too. The sheet autres permits this ("if milestone 11 has a general fastener record, use it").
- `AddScrew` and `RemoveScrew` [REPO] stay for old files. The window uses `AddHardware` after B11.18.

### 5.2 Lane of the calculation

| Command | Fields | Package |
|---|---|---|
| `SetBodyMass` | bodyId, mass?, massLow?, massHigh?, state?, source? | S3.1 |
| `AddMotor`, `SetMotor`, `RemoveMotor` | jointId, sheetId, componentId?, reverse | S3.2 |
| `AddSpring`, `SetSpring`, `RemoveSpring` | fields of `SpringRecord` | S3.2 |
| `AddTransmission`, `SetTransmission`, `RemoveTransmission` | fields of `TransmissionRecord` | S3.2 |
| `AddJoint`, `SetJointState` [REPO] | accept `waiting` | S3.2 |
| `AddJoint` [REPO] | kind also `ball`, `turning-slide`; gains qw?, qx?, qy?, qz?, tiltCos? | S11.2 |
| `SetJointValue` [REPO] | gains qw?, qx?, qy?, qz?; a turning slide takes cos with sin, distance, or all | S11.2 |
| `SetJointLimits` [REPO] | gains tiltCos?; the turn and the travel are two halves | S11.2 |
| `SetMotor`, `SetSpring` and their `Add` | gain part? | S11.6 |
| `AddMotion`, `SetMotion`, `RemoveMotion` | name, orders (JSON text of five/ordres), heldBodyIds, weightX, weightY, weightZ, acceptedDelay?, allowedGap?, allowedTurn? | S3.3 |
| `SetMotionConditions` | gravity, frictionLow, frictionHigh, acceptedDelay? | S6.1 |
| `AddMotionTrial`, `RemoveMotionTrial` | name, motionId, resultKey; `Remove` takes trialId | S6.1 |
| `SetFloor`, `RemoveFloor` | height, normalX, normalY, normalZ, surface | S7.5 |
| `SetContactShape`, `RemoveContactShape` | bodyId, kind, centreX?, centreY?, centreZ?, axisX?, axisY?, axisZ?, radius?, width?, surface? | S7.5 |
| `AddComponent`, `RenameComponent`, `SetComponentSheet`, `SetComponentBody`, `SetComponentSetting`, `RemoveComponent` | electronique §2.2 | S5.5 |
| `ConnectPins`, `ConnectPlugs`, `SetConnection`, `DisconnectPins` | electronique §2.3 | S5.6 |
| `ConfirmPinOrder` | ownerId, connectorId?, method, date, note | S5.6; the board uses the same command |
| `SetElectricConditions` | ambientCelsius, wantedMinutes? | S5.6 |
| `SetWirePath`, `RemoveWirePath` | connectionIds, points `bodyId:x:y:z:clamp` with `\|`, bendRadius, slack | S5.13 |
| `AddBoard`, `SetBoard`, `RemoveBoard` | circuit-imprime §4 | S9.4 |
| `PlaceBoardPart`, `MoveBoardPart`, `RemoveBoardPart`, `SetSymbolPlace` | circuit-imprime §4 | S9.5 |
| `AddBoardTrack`, `SetBoardTrack`, `RemoveBoardTrack`, `AddBoardText`, `RemoveBoardText` | circuit-imprime §4; points `x:y:layer` with `\|` | S9.6 |
| `AddBoardPlane`, `SetBoardPlane`, `RemoveBoardPlane` | circuit-imprime §4 | S10.1 |
| `AddPropeller`, `SetPropeller`, `RemovePropeller` [RESERVED] | jointId, sheetId, reverse | later, first step of the drones |

No command of this section exists in `HandlerCatalog.cs` today, except those marked [REPO].

## 6. Queries

A query never changes the document. A long one has the two parts of `ISplitQueryHandler` (ADR-0276) [REPO]: copy inside the session, calculate outside.

| Query | Gives | Package |
|---|---|---|
| `GetFits`, `CheckFits` | the functions; one line for each pair, with gap and verdict | B1.1, B1.2 |
| `GetNamedSizes`, `ProposeNamedSizeChange` | the sizes with their users; the steps and changes of a change. No `faults`: the host runs the steps on a copy with `DocumentFork` and shows them | B17.4, B17.15 |
| `ProposeSketchShape` | sketchId, shape `slot`, two centres, width: the steps to accept | B17.3 |
| `ProposeSketchCut`, `ProposeSketchExtend`, `ProposeSketchOffset` | the steps, and the constraints that go | B17.12, B17.13 |
| `GetSavedViews` | the saved views, with their light | B7.13 |
| `GetLooks` | colour and texture of each body, and where they come from | B18.1 |
| `GetWallRange` | bodyId: the thinnest and the thickest flat wall of a body, with places and faces, and `complete` | B4.3 |
| `GetDataSheets`, `GetLibrary` | sheets of the project; sheets of the app, by family | B2.1; `GetLibrary` with B5.4 |
| `GetMaking` | the making record of each body, with its values in effect | B2.1 |
| `GetStrengthChecks`, `CheckCatch` | saved questions; resistance A8 | B5.6 |
| `CheckMaking` | bodyIds?, processId?. Lines of the making: gap, layers, plate, walls. One query from milestone 7 to 15 | B7.2; families at B15.3 |
| `GetMeasuredErrors` | processId, slots?, tongues?, size?, calliper?. The commands that write the errors of a process from measured parts, or the measuring piece (ADR-0827) | B7.9 |
| `GetCage`, `GetUnfreedZones` | forme-libre §8. The second one gives the zones that keep their original faces | B9.3, B9.4 |
| `GetHardware` | hardware and old screws together | B11.4 |
| `GetFastenings` | fixings with their pieces | B11.6 |
| `GetShoppingList` | exact counts | B11.8 |
| `CheckFalls` | what falls when each side is down | B11.15 |
| `GetAssemblyPlans`, `CheckAssemblyPlan` | the plans; a given plan with no search | B11.17 |
| `CompareMaking` | one body, several processes | B15.3 |
| `GetFlatPattern` | the flat form of a bent part | B15.13 |
| `GetStocks` | the stocks | B15.7 |
| `GetCutList`, `GetDrillList` | autres §4 | B15.9 |
| `GetCutPlan` | stockId, sawWidth | B15.10 |
| `GetInertia` | mass, centre, inertia, low and high, and the reasons (ADR-0805 item 3) | S3.1. S2.2 makes only the function of the module. Reason: S2.2 comes before B2.1, so the unit kinds do not exist yet |
| `CheckBending` | resistance A8, with one held face and no `materialId` (ADR-0803) | S4.1 |
| `GetThinZones` | faces, kind, held edges, sizes, bend, force along a bar, and the reasons (ADR-0407) | S4.2 |
| `CheckStrength` | the whole part, for one saved question | S8.10 |
| `GetMotors`, `GetSprings`, `GetTransmissions` | the records with their values in effect | S3.2 |
| `GetMotions` | the motions with their orders, and what is missing | S3.3 |
| `GetMotionConditions`, `GetMotionTrials` | the records; a trial whose key has no result is « périmé ». The battery stays in `ElectricConditionsRecord` | S6.1 |
| `GetRequiredEffort` | the effort for a wanted motion. No query of its own: the lines of `CheckMotion` give it (ADR-0815) | — |
| `GetMotionResult` | not made: `GET /runs/{id}` and the kept answer give the result (ADR-0815) | S3.9 |
| `CheckMotion` | one motion. A machine that no body holds uses the ground solver when the project has a floor, and a held one when it touches the floor (ADR-0821, ADR-0829) | S3.6; floor S7.18; 60 runs S7.19; ranges, stops, losses, springs S7.20; "good" for a machine that stands S7.21, on several feet S7.22, for a rigid machine that slides S7.23. The largest slip in one step, the part of each motor on the floor, and the places of the motion for the window only: S7.15 |
| `GetFloor`, `GetContactShapes` | the records, and for each body its surface, its pair and its friction on the floor | S7.5 |
| `GetLooks` | for each live body its colour, its texture and where they come from: `own`, `source`, `material` or `usual`. For an instance it also gives the body that it repeats | B18.1, B18.3 |
| `CheckStance` | the machine of one body, at rest on the floor: the first line has the word, the limit and the reason (ADR-0818) | S7.12 |
| `GetStanceMarks` | the places of one machine that touch the floor or are near it, their outline and the point below the mass centre, for a drawing. No word (ADR-0846) | S7.13 |
| `GetComponents` | components with their sheets, their living bodies and their motors. No word before S5.6 | S5.5 |
| `GetComponentBodySteps` | the commands that give an electric part its body, from the list `shape` of its sheet or with a living body (ADR-0409) | S5.11 |
| `GetElectricNets`, `CheckElectric` | electronique §2. The first one gives the nets, the conditions and the pin orders | S5.6 |
| `CheckPlugAccess` | the straight way of a mounted plug, and a round hole for the plug and its wires (ADR-0828) | S5.12 |
| `CheckBoxHeat` | the air in a closed box of PLA from its walls and its watts (ADR-0828) | S5.12 |
| `GetWirePaths` | paths with length and bends | S5.13 |
| `CheckWirePath` | the free space around the wire of a path, and the way of its plug along it (ADR-0834) | S5.14 |
| `GetWiringSteps` | pictures of the wiring | S5.16 |
| `CheckWireMotion` | the length, the bend and the free space of a wire through a joint, for the whole travel (ADR-0414) | S6.3 |
| `GetBoards`, `GetBoard` | circuit-imprime §4 | S9.4 |
| `CheckBoard` | rules of a board | S9.7 |
| `GetBoardFiles` | names, sizes, refused points | S9.19 |
| `ProposeBoardConnection` | a path to accept | S10.5 |
| `ReadKicadBoard` | assetId | S10.7 |

Existing queries that change [REPO]:

| Query | Change | Package |
|---|---|---|
| `CheckWallsAndGaps` | a pair that touches is no longer skipped (ADR-0252 item 4). Two faces are a wall when `d = nP·nQ` is below 0 and one of these is true: (1) `4·d·d >= (nP·nP)·(nQ·nQ)`: at least 120 degrees between the normals; (2) nearest place. a is the end of the segment on the first face, b the end on the second. Take the shortest vector v between the two **whole** faces. It is reached at one point, or along one segment (two parallel edges, or an edge parallel to a face). Cut this segment at each corner of a face that lies on it, or on its copy moved by v. Test the middle of each part, b = a + v, with the two tests of today (v goes into the material at a and at b, and no other face is between) and with this one: each face that touches a has its nearest point to b at a, and each face that touches b has its nearest point to a at b, within 1e-9 mm (rule W, `forme-libre` 3.8). A pair below 120 degrees with no such place is no wall. **Never split this pair.** ADR-0299 item 2 adds two rules: an end face that holds the two ends does not count when the faces open from it by at most 60 degrees, and an oblique end is tested again a small step inside the edge. If this fails, the answer is not complete. Split only the pairs of clause (1). Reason: the distance between two convex faces is convex, so a nearest place can only be where v is reached. Splitting the pair reaches the work limit on the good lid; testing one end only loses a V hollow. A trial in the engine: `notes/wall-rule-trial.md`. Without (2), a sharp hollow near a face is lost (ADR-0250 item 3) | B1.2 |
| `CheckWallsAndGaps` | a wall with no opposite side is "pas vérifié", not `pass`; then the source of the limit; then basis `Bounds` | B1.5, B2.4, B9.5 |
| `CheckInterference` | a pair that touches is no longer silent (ADR-0253 item 2) | B1.4 |
| `CheckScrews`, `CheckToolAccess`, `CheckAssemblyOrder` | their false passes that P0.275 found | B1.5 |
| `CheckScrews` | real sizes, then the fields of the hold | B11.3, B11.5 |
| `CheckAssemblyOrder` | fewer tests for the same answer; the catch and the pressed pin are no block in their direction | B5.1, B5.5, B5.8 |
| `CheckAssemblyOrder` | vis-montage §5. `complete` gets a new meaning, so the ADR says it | B11.9 to B11.13 |
| `CheckToolAccess` | sheet of the tool, step, free sector, and the list of skipped bodies | B11.14 |
| `GetMassProperties`, `GetFaces`, `GetFaceAt` | a freed body | B9.5 |
| `CheckPoses` | two new forms of a value, for a ball and a turning slide | S11.4 |
| `CheckTravel` | the first overlap to 0.001 mm; the bumps of a catch apart; the cells of a turn | B5.2, B5.5, B5.11 |
| `CheckTravel` | two and three movements at the same time; gains path? (2 to 20 values) | S11.5 |
| `GetConnectors`, `GetFreeMotions` | the kind `Sphere`; the freedoms of the two joints | S11.2 |
| `CheckPoses` | no change for a motion. A motion chooses at most 20 instants (`PoseLimit = 20`, ADR-0215 item 4) | S3.6 |

**Three questions that look like one:** `CheckCatch` = hold, opening and strain of one catch. `CheckFalls` = which loose parts fall when the object is turned; it takes the low hold from the function of `CheckCatch` and has no formula of its own. `CheckStance` = does the whole object stand, slide or tip on the floor.

Dropped queries: `GetCatalogue`, `GetComponentLibrary`, `GetComponentSheets`, `ListThinZones`, `RunScene`.

## 7. Routes, command line, files, long runs

| Thing | Form | Package |
|---|---|---|
| Long run | `POST /runs` {query, schemaVersion, parameters} gives an id. `GET /runs/{id}` gives state, percent, partial and result, and with `?against={other}` what changed from another run (ADR-0408). `DELETE /runs/{id}` stops it. Class `Design.Core/Analysis/CalculationRunner.cs`. The window calls the class directly, also on the phone. S3.6, S7.12 and S8.10 use it and make no runner | B2.2 |
| Export for making | `design export make`, `GET /export/make` | B7.6 |
| Cutting file | `design export cut-dxf`, `GET /export/cut-dxf` | B15.4 |
| Board | `design export board`, `GET /export/board` | S9.19 |
| Picture of the view, requests of the person | `GET /picture`, `GET /requests`. A GET never changes a state: reading the requests does not empty the list | B16.12, B16.2 |
| Door with a key, for an assistant | `http://127.0.0.1:5181/mcp`. 15 tools, a closed list. The port 5180 keeps its present rules, and since P0.564 it checks `Origin` on each request, or `Sec-Fetch-Site` when there is no `Origin`, and each route that takes a body checks its type (`JsonRequest.Refusal`) | B16.13 to B16.15 |
| Reading of a STEP file | `POST /step-readings`, `design step read`, `design step import`. A route and not a query, because it writes assets | B19.9 |
| Save dialog | `DialogPurpose` has the values 0 to 7 today [REPO, `ProjectFiles.cs:9-23`]. The next value is 8. The package that merges first takes it | B2.6 or B7.6 |

- No `/strength/runs`. A client never asks for one slice after the other. The slices of `CheckMotion` are inside the runner, and the bytes of a result do not depend on their size.
- A cancel acts in at most 0.5 s for each run. A motion keeps its stricter proof of 0.2 s. The direct solver of a whole part needs 0.5 s.
- Under 1 s: no sign. From 1 to 10 s: a sign. Above 10 s: background with percent.

**Results:**
- No result enters the log or the document (`docs/CHARTER.md`, promises 1 and 4; `docs/limits.md`, "The rules of construction").
- One store for all: B2.2. A motion with no floor, and each saved strength question (`CheckCatch`, `CheckBending`, `CheckStrength`), write each result. So the app can say périmé after an open.
- A run with a floor and a calculation of electricity write a file only when the person keeps the run. The other checks (gap, making, order, board) write no file. They are calculated again after an open.
- A result is one JSON file in `<project file name>-results/`. The file is written with a temporary name, then renamed. On the phone the folder is private to the app.
- Members: `format`, `query`, `method`, `app`, `inputs` (SHA-256 of all numbers that enter the module and of the method number), `date`, `verdict`, `lines`, `notCounted`, `selfChecks`, `pointsPerSecond`, `curves`. The reader uses `pointsPerSecond`; linked parts write 120, the ground writes 100.
- Another value of `inputs` = `stale`.
- « Garder l'essai » copies the file to a name that the next run does not replace. This is the only extra file. For a run with a floor or with electricity it is the first file.
- Name of a file for making: `<projet>_<pièce>_v<version>.stl`, and `_refuse` at the end when a line is refused.

## 8. Events

- Each record of section 4 gives `<stem>.created`, `<stem>.changed` and `<stem>.removed`, with the stem of its row. A thing that has one value (`look`, `size-link`, `making`, `floor`, `electric-conditions`, `motion-conditions`, `contact-shape`, `pin-order`, `symbol-place`) gives `.changed` and `.removed` only.
- The event carries the fields of the record, as `screw.created` does today [REPO]. `data-sheet.created` carries `Id`, `Family`, `Key`, `Version`, `Name` and `Hash`, but not the text. Reason: 64 KiB for each subscriber.
- A step that makes a shape gives `body.consumed` and `body.created`, or `body.changed`, as today. It gives no event of its own.
- The stem `contact` belongs to the intended contact [REPO]. The contact shape has the stem `contact-shape`. The stem `sheet` belongs to the drawing sheet [REPO].
- No sheet named its events. Each new event kind is a change of the contracts, so the ADR of its record names it, and `SchemaEventsEndpoint.cs` registers it.
- No event for a result, a run or a percent.

## 9. Diagnostic codes

156 constants exist in `DiagnosticCodes.cs` today. No code of this section exists, except those marked [REPO]. Each package adds its codes, and its token to `docs/diagnostics.md:8`, in the same change. A verdict "refusé" is never a code. A code says that a command or a query could not run, or `W-` that it ran with a loss.

| Token | Codes | Package |
|---|---|---|
| `FIT` | `E-FIT-INVALID`, `E-FIT-NOT-FOUND`, `E-FIT-ID-IN-USE` | B1.1 |
| `FEATURE` [REPO] | `E-FEATURE-NOT-REMOVABLE` (this step cannot be removed, or a live step reads it; the message names the step). `E-FEATURE-NOT-FOUND` [REPO] is used again: its text in the register gets one more use, its meaning does not change | B3.5 |
| `EDGE` | `E-EDGE-INVALID` (not an edge of two flat faces, inside edge, STL), `E-EDGE-CORNER` (another radius or not square), `E-EDGE-NO-ROOM` | B3.1, B3.3 |
| `HOLLOW` | `E-HOLLOW-INVALID`, `E-HOLLOW-FORM`, `W-HOLLOW-SHARP-CORNER` | B4.1, B4.2 |
| `LID` | `E-LID-INVALID`, `E-LID-NO-ROOM`, `E-LID-NOT-FOUND` | B5.2 |
| `TONGUE` | `E-TONGUE-INVALID`, `E-TONGUE-NO-ROOM` (a wall becomes too thin; the message names the place), `E-TONGUE-NOT-FOUND`, `W-TONGUE-NOT-JUDGED` (a later step cannot be followed) | B5.12 |
| `SAVEDVIEW` | `E-SAVEDVIEW-NOT-FOUND`, `E-SAVEDVIEW-ID-IN-USE`, `E-SAVEDVIEW-INVALID` | B7.13 |
| `DATA` | `E-DATA-NOT-FOUND`, `E-DATA-IN-USE`, `E-DATA-ID-IN-USE`, `E-DATA-VALUE-INVALID`, `E-DATA-SHEET-INVALID`, `E-DATA-SHEET-TOO-LARGE` | B2.1 |
| `MAKING` | `E-MAKING-BODY-NOT-FOUND` (B2.1), `E-MAKING-DOWN-INVALID` (B7.1), `E-MAKING-GRAIN-INVALID` (B15.7), `E-MAKING-MASS-INVALID` (S3.1) | see cell |
| `STRENGTH` | `E-STRENGTH-INVALID`, `E-STRENGTH-NOT-FOUND`, `E-STRENGTH-ID-IN-USE` (B5.6), `W-STRENGTH-MEMORY` (S8.9) | see cell |
| `IO` [REPO] | `E-IO-COMPLETE-REFUSED` | B11.21 |
| `GEOM` [REPO] | `W-GEOM-OPERAND-FAULTED` | P0.501 |
| `REPEAT` | `E-REPEAT-FACE-NOT-FOUND`, `E-REPEAT-FACE-CURVED`, `E-REPEAT-VALUE-INVALID`, `E-REPEAT-NO-ROOM`, `E-REPEAT-TOO-MANY`, `E-REPEAT-NOT-WHOLE`, `E-REPEAT-NOT-FOUND`, `E-REPEAT-ID-IN-USE`, `W-REPEAT-CUT` | B6.2, B6.3 |
| `MIRROR` | `E-MIRROR-PLANE`, `E-MIRROR-EMPTY`, `E-MIRROR-APART` | B6.6 |
| `CAGE` | `E-CAGE-INVALID`, `E-CAGE-ITEM-NOT-FOUND`, `E-CAGE-LIMIT` | B9.3 |
| `FREE` | `E-FREE-UNSUPPORTED` (B9.3), `W-FREE-FACE-GONE` (B9.4) | see cell |
| `MESH` [REPO] | `E-MESH-REPAIR-FAILED` | B10.1 |
| `FACETEXT` | `E-FACETEXT-GLYPH-MISSING`, `E-FACETEXT-TOO-CURVED` | B10.3, B10.4 |
| `EXPORT` [REPO] | `E-EXPORT-FACET-LIMIT` (B9.8), `E-EXPORT-NOT-FLAT`, `E-EXPORT-FLAT-OVERLAP` (B15.4), `E-EXPORT-BOARD-REFUSED` (S9.19) | see cell |
| `HARDWARE` | `E-HARDWARE-ID-IN-USE`, `E-HARDWARE-NOT-FOUND`, `E-HARDWARE-INVALID` | B11.4 |
| `CUT` | `E-CUT-INVALID`, `E-CUT-NOT-FOUND` | B11.6 |
| `FASTENING` | `E-FASTENING-ID-IN-USE`, `E-FASTENING-NOT-FOUND`, `E-FASTENING-INVALID`, `W-FASTENING-NOT-JUDGED` | B11.6 |
| `CHECK` [REPO] | `E-CHECK-FORCE-INVALID` (S4.1), `E-CHECK-TOOL-INVALID` (B11.14) | see cell |
| `PLAN` | `E-PLAN-ID-IN-USE`, `E-PLAN-NOT-FOUND`, `E-PLAN-INVALID` | B11.17 |
| `STOCK` | `E-STOCK-INVALID`, `E-STOCK-NOT-FOUND`, `E-STOCK-IN-USE` | B15.7 |
| `MOTOR` | `E-MOTOR-JOINT-KIND`, `E-MOTOR-JOINT-TAKEN`, `E-MOTOR-NOT-FOUND`, `E-MOTOR-INVALID` | S3.2 |
| `SPRING`, `TRANSMISSION` | `E-SPRING-INVALID`, `E-SPRING-NOT-FOUND`, `E-TRANSMISSION-INVALID`, `E-TRANSMISSION-NOT-FOUND` | S3.2 |
| `MOTION` | `E-MOTION-NOT-FOUND`, `E-MOTION-INVALID`, `E-MOTION-ORDER-INVALID`, `E-MOTION-NO-HOLDER` (S3.3), `W-MOTION-RESULT-NOT-SAVED` (S3.5), `E-MOTION-CONDITIONS-INVALID`, `E-MOTION-TRIAL-NOT-FOUND` (S6.1), `W-MOTION-NOT-SOLVED`, `W-MOTION-STEP`, `W-MOTION-OUT-OF-RANGE`, `W-MOTION-NEAR-LIMIT` (S3.6 the first use, then S7.12) | see cell |
| `FLOOR` | `E-FLOOR-INVALID`, `E-FLOOR-NOT-FOUND`, `W-FLOOR-FRICTION-UNKNOWN` | S7.5 |
| `CONTACT` [REPO] | `E-CONTACT-SHAPE-INVALID` | S7.5 |
| `LOOK` | `E-LOOK-INVALID`, `I-LOOK-DROPPED` | B18.1 |
| `COMPONENT` | `E-COMPONENT-NOT-FOUND`, `E-COMPONENT-ID-IN-USE`, `E-COMPONENT-INVALID` | S5.5 |
| `WIRING` | `E-WIRING-PIN-NOT-FOUND`, `E-WIRING-SAME-PIN`, `E-WIRING-EXISTS`, `E-WIRING-NOT-FOUND`, `E-WIRING-CARRIER`, `E-WIRING-LIMIT`, `E-WIRING-INVALID` (S5.6), `E-WIRING-PATH-INVALID` (S5.13) | see cell |
| `BOARD` | `E-BOARD-NOT-FOUND`, `E-BOARD-INVALID`, `E-BOARD-OUTLINE`, `E-BOARD-GRID` (S9.4), `E-BOARD-NET`, `E-BOARD-FOOTPRINT`, `E-BOARD-VOLTAGE` (S9.5, S9.6) | see cell |
| `KICAD` | `E-KICAD-VERSION`, `E-KICAD-READ` | S10.7 |
| `REVOLVE` | `E-REVOLVE-AXIS`, `E-REVOLVE-TURN`, `E-REVOLVE-CROSSES`, `E-REVOLVE-TOUCHES`, `E-REVOLVE-TOO-MANY`, `E-REVOLVE-NOT-FOUND` | B17.1, B17.8 |
| `SWEEP` | `E-SWEEP-PATH`, `E-SWEEP-START`, `E-SWEEP-TIGHT`, `E-SWEEP-SHORT`, `E-SWEEP-SHARP`, `E-SWEEP-CROSSES`, `E-SWEEP-TOO-MANY`, `E-SWEEP-NOT-FOUND` | B17.2 |
| `LOFT` | `E-LOFT-OUTLINES`, `E-LOFT-PLANES`, `E-LOFT-MATCH`, `E-LOFT-CROSSES`, `E-LOFT-TOO-MANY`, `E-LOFT-NOT-FOUND` | B17.11 |
| `SKETCH` [REPO] | `E-SKETCH-CONSTRUCTION-INVALID` (B17.19), `E-SKETCH-CUT-NONE`, `E-SKETCH-EDGE-ENDS-INVALID` (B17.12), `E-SKETCH-OFFSET-TOO-FAR` (B17.13), `E-SKETCH-CURVE-TOO-LONG` (B17.14). `E-SKETCH-CONSTRAINT-INVALID` and `E-SKETCH-CURVE-INVALID` [REPO] are used again | see cell |
| `NAMEDSIZE` | `E-NAMEDSIZE-NAME`, `E-NAMEDSIZE-FORMULA`, `E-NAMEDSIZE-UNIT`, `E-NAMEDSIZE-CIRCLE`, `E-NAMEDSIZE-COUNT` (B17.18), `E-NAMEDSIZE-USED`, `E-NAMEDSIZE-FIELD`, `E-NAMEDSIZE-LINKED`, `E-NAMEDSIZE-LIMIT`, `E-NAMEDSIZE-NOT-FOUND`, `W-NAMEDSIZE-NOT-FOLLOWED` | B17.4 |
| `LOOK` | `E-LOOK-INVALID`, `I-LOOK-DROPPED` (after a union: the look of one body is gone) | B18.1 |
| `STEP` | `E-STEP-NOT-STEP`, `E-STEP-SYNTAX`, `E-STEP-REFERENCE`, `E-STEP-EMPTY`, `E-STEP-TOO-LARGE`, `E-STEP-ASSET`, `E-STEP-SHAPE`, `W-STEP-UNIT-ASSUMED`, `W-STEP-LEFT-OUT` | B19.1 to B19.7 |
| `ACCESS` | `E-ACCESS-KEY`, `E-ACCESS-RIGHT`, `E-ACCESS-LIMIT`, `E-ACCESS-FORWARDED`, `W-ACCESS-FILE` | B16.13, B16.14 |
| `API` [REPO] | `E-API-PICTURE-LATE` (B16.12), `E-API-FORK-BUSY` (B16.15) | see cell |
| `JOINT` [REPO] | no new code. `E-JOINT-INVALID`, `E-JOINT-LIMIT`, `E-JOINT-CONNECTOR-INVALID` and `E-JOINT-KIND-UNSUPPORTED` gain the two kinds in their texts | S11.2 |
| `RUN` | `E-RUN-NOT-FOUND`, `E-RUN-QUERY` (this query has no long form), `E-RUN-BUSY` (16 calculations wait), `E-RUN-FAILED` (a fault of the calculation). Of the route: `E-API-RUN-COMPARE` (two runs that cannot be compared, S4.3) | B2.2 |

Dropped codes: `E-CATALOGUE-SHEET-INVALID`, `E-CATALOGUE-SHEET-HASH`, `E-CATALOGUE-SHEET-TOO-LARGE`, `E-COMPONENT-SHEET-INVALID`, `E-COMPONENT-SHEET-IN-USE`, `E-MOTOR-SHEET-INVALID`, `E-MAKING-PROCESS-NOT-FOUND`, `E-MAKING-VALUE-INVALID`, `E-SURFACE-INVALID` (all become `E-DATA-*`); `E-SHAPE-INVALID`; `E-TEXT-GLYPH-MISSING`; `E-FACE-TOO-CURVED`; `E-DOWEL-INVALID` and `E-WOOD-SCREW-INVALID` (become `E-HARDWARE-INVALID`); `E-BOARD-FILES-REFUSED`; `W-MOTION-NOT-VERIFIED` (a verdict is not a code).

Codes of other sheets that are not new [REPO]: `E-JOINT-LOOP`, `E-JOINT-PARENT-IN-USE`, `E-INSTANCE-CONSUMED`, `W-FEATURE-SIZE-REBUILD-FAILED`, `E-MESH-UNSUPPORTED`.

**Two codes for a step that no longer follows** [REPO, `docs/diagnostics.md:158` and `:161`]. The code follows the command, not the step that fails. `SetBoxSize` and `SetCylinderSize` give `W-FEATURE-SIZE-REBUILD-FAILED`. `SetExtrudeDistance` and a change of a sketch give `W-FEATURE-REBUILD-FAILED`. Each new `Set...` of a step gives `W-FEATURE-REBUILD-FAILED` for the steps after it, and its package adds its name to the text of the row. `SetRepeat` still refuses values that are impossible on its own face.

## 10. Units

### 10.1 Unit kinds of `FieldSchema.cs`

All new kinds enter one time, in B2.1. Five sheets each planned a part of this change. Twelve exist [REPO]: length, pixel, scale, cosine, sine, sign, constraint-value, direction, count, quaternion, requirement-value, volume.
A kind has one fixed unit. A new kind changes the list in `SchemaEndpointGateTests.cs:118-122` and amends ADR-0060 and ADR-0287 item 1. Only a top-level number needs a kind. A number inside an object or a list carries its own `unit` text (ADR-0287 item 4).

| Kind | Unit | First package that uses it |
|---|---|---|
| `mass`, `force`, `ratio` | g, N, 1 | B5.6 |
| `pressure` | MPa | S8.10 |
| `density`, `inertia` | kg/m3, kg.m2 | S3.1 |
| `time` | s | S3.3 |
| `torque`, `speed`, `turn-speed` | N.m, mm/s, turns a minute | S3.6 |
| `acceleration` | m/s2 | S6.1 |
| `temperature`, `voltage`, `current`, `resistance`, `charge`, `power` | degree C, V, A, ohm, Ah, W | S5.6 |

Dropped names: "duration" (= `time`), "turn speed", "surface". `RequirementRecord.Units` stays as it is [REPO]: "", mm, mm2, mm3, deg, g, N.

### 10.2 Unit texts of a `DataValue`

One closed table in `Design.Values/Units.cs`, each with its exact factor: mm, m, g, kg, N, N.mm, N.m, Pa, MPa, s, ms, deg, turn, 1/min, mm/s, m/s, V, mV, A, mA, ohm, ohm/m, Ah, mAh, W, C, K, kg/m3, g/cm3, N/m, N/mm, N.m/rad, N.s/m, N.m.s/rad, m/s2, kg.m2, kg.mm2, mm2, F, uF, 1/K, W/(m2.K), 1, %.
B2.0 compares this table with each key of 3.3 and 12.1, and it adds each unit that is absent. Two are known: the inductance of a stepper (mH), and a speed in deg/s in the sheet of a maker.
B2.0 did it (TASK-0649). Six units join the table: mH, deg/s, deg/m (`twistMax` of a wire), K/W (heat resistance of a chip or a motor), N.m/A (torque of a servo for each ampere), mT (magnet of an angle sensor). `Design.Tests/Data/Cases/units.json` gives each factor and each reason.
The project keeps the unit that the person typed. The screen can show another unit of the same dimension.

### 10.3 Units inside the modules

- `Design.Mechanics/Motion`, `Ground` and `Air`: m, kg, s, N, N.m.
- `Design.Mechanics/Bars` and `Solid`: mm, N, MPa. A parameter there ends with its unit (`lengthMm`, `stiffnessMPa`).
- `Design.Making`: mm. `Design.Electric`: V, A, ohm, W, s, m, °C, N.m, rad/s. `Design.Boards`: whole half-nanometres.
- One converter: `Design.Values/Units.cs`. No other file holds a factor.
- g = 9.81 m/s2, one constant in `Design.Mechanics`. All sheets use this value.

## 11. The words of an answer, and the rules that combine them

### 11.1 In the data

Field `verdict` of each new line and each new result:

| `verdict` | Word | Meaning |
|---|---|---|
| `good` | bon | each input in its whole range passes, and the calculation covers this case |
| `refused` | refusé | each input in its whole range fails, or there is a proof |
| `depends` | ça dépend | the answer changes inside the range, or a guess decides. The answer names the value that decides |
| `not-verified` | pas vérifié | no calculation, a case outside its limits, a missing value, or a run that did not end |

- One exception for a gap: with both ends outside its range, the word is `refused`, also when a gap between the two ends is inside (11.2, item 2).
- Two marks beside the word: `stale` (périmé) and `measured` (mesuré: a real object was measured).
- "pas choisie" is not a verdict. It is the state of the making with no process. In the data: `verdict` = `not-verified` and `missing` = `process`.
- « tient », « tombe », « s'ouvre », « glisse », « moteur trop faible » are causes in the sentence. They are not verdicts.
- Old checks keep `outcome` with `pass`, `fail`, `undecided` [REPO, `CheckWallsAndGapsQuery.cs:48-50`]. The window reads them as `good`, `refused`, `depends`, and `not-verified` when the item list is empty.
- One type: `Verdict` in `Design.Values`. The autres sheet called the field `Outcome`, the resistance sheet "word". The new name is `verdict`.

### 11.2 Order inside one line

1. A self check fails, a limit of the method is passed, or a value is missing: `not-verified`. This comes first. A result that is not valid cannot refuse either.
2. All runs or both ends fail: `refused`. For a gap with a making: the interval of the best class is not inside the range, at one end or at both: `refused`. A making with one class has the same best and worst class, so it never gives `depends`. A bought part has the limits of its catalogue and no class: when only one end of the gap is outside the range, the word is `depends` (case FIT-107).
3. Some fail, or a guess decides: `depends`.
4. The rest: `good`.

An exact margin of zero in a calculated force is `depends`, "juste à la limite". An exact size on the limit of a range is inside the range: `good`.

### 11.3 When a value can prove a word

- Each calculation takes, for each value, the side that makes the answer worse, then the side that makes it better.
- `good` needs the worse side of each value. The state of that side must be able to prove "bon" (3.2).
- `refused` needs the better side of each value, with the same condition.
- **One number alone (`Value` with no side) is typical.** It never gives `good`. It gives `refused` only if the key has a written usual spread, and the check fails even at the better end of this spread. The spread is in the library, with its reason. Example: a motor sheet with no tolerance gets 10 %. A key with no written spread gives `depends`.
- **A mean, or a mean minus one deviation, is never a low side.** About one print in six is below the mean minus one deviation. The rule for `Low` is in 3.3.
- **The margin of a "bon". One rule for all.** When the worse side that decides was measured on another object than his (a study, or the bars of a maker) and the matter is printed or worked by him (stiffness, strength, friction), `good` needs a low capacity of at least **1.2 times** the high demand. From 1.0 to 1.2 the word is `depends`, and the app names this value.
  Reason: the low side describes bars of one printer. It says nothing about the difference between two printers. The study shows a deviation of 6.7 % on one printer (83.79 for 1245.41). Three times this value is 20 %. No study of several printers was found, so this is a choice. [AGENT]
  The rule does not apply to: a value measured on his own object; a bought product with its own sheet (a motor with no tolerance already has 10 %); a standard; a gap or another size; a limit that already contains a written reduction (the strain limit has 0.7 x 0.6, the strength has the factor 0.66); a refusal.
  A result that the person uses as a limit (sure contents, sure speed) is calculated with the capacity divided by 1.2.
- A `supposed` value: the same rule as one number alone.
- An `unconfirmed` value that decides: `not-verified`.
- A climate that will happen (winter and summer) is not a doubt. Both ends must pass (autres §6).
- A low and a high, each with a source or a written reason, can give `good`. The line then says « Calculé, pas mesuré. »
- Shown numbers are rounded to the safe side. The comparison uses the full number.

### 11.4 Order between lines

The worst line gives the word of the whole: refusé, périmé, pas vérifié, ça dépend, bon. (`screens.md` C50.) A stale line counts as périmé, also if its old word was refusé or bon. "Bon" for the whole needs each check of the list to have run.
The drawing and the making have two separate answers.
A limit that is the same for each object (wear, dust, a load of days, a fall, vibration) is no line with a word. It goes in « Pas compté : … » (`screens.md` 2.4). A question of the person about exactly this limit gives `not-verified`. **Exception: a load that stays because of the use of the object.** A fixing with `Stays` = `months`, a clip that stays bent when it is closed, a hook or a rail that carries a weight: the line « Charge longue » has the word `not-verified`, so the whole is not "bon". The closed catch of box 1 carries nothing, so it has no such line.

### 11.5 Tolerances

| Value | Use |
|---|---|
| 0.000001 mm | a length on a limit counts as inside. Exception: a gap or a ring in copper is exact, in whole numbers (`PCB-01`) |
| 1e-9 relative | a calculated number on a limit |
| 0.01 mm | only the word "touch", and the score of a big stop |
| exact fractions | a plane that must pass through points, a mirror, a lid that must close |

### 11.6 The ten functions

| Token | On the screen |
|---|---|
| `rest` | Poser |
| `slide-fine` | Glisser précis |
| `slide-wide` | Glisser large |
| `turn-fine` | Tourner précis |
| `turn-wide` | Tourner large |
| `center` | Centrer |
| `drop-in` | Entrer facilement |
| `press` | Serrer |
| `lock-turn` | Bloquer la rotation (range by hand from B1.1, calculation at B7.5) |
| `never-touch` | Ne jamais toucher |

The ranges are in `annex.md`, section 5. The three texts "Fonction" of a pair, "Procédé" of a part and "Rôle" of a body are three different things.

### 11.7 Roles of a body

`print`, `context`, `excluded` exist [REPO, `BodyRecord.cs:49`]. B11.4 adds `bought`.

| Role | On the screen | Print files | List to buy | Checks of the gap |
|---|---|---|---|---|
| `print` | Pièce à fabriquer | yes, if its process is a print or is not chosen | no | yes |
| `bought` | Pièce achetée | no | yes | yes |
| `context` | Seulement pour voir | no | no | yes |
| `excluded` | Ignorée | no | no | no |

A bought electronic component has the role `bought`. (electronique kept `context`; then the list to buy forgets the motor.) Before B11.4 the ten bits and the pin of the hinge box have the role `context`. B11.4 does not change old projects.

## 12. Shared numbers

### 12.1 Material

Keys of the family `material`: `density`, `stiffnessInPlane`, `stiffnessAcross`, `stiffnessBending`, `sideContraction`, `strengthInPlane`, `strengthAcross`, `strengthSlip`, `strainMany`, `strainBreak`, `softening`, `useUpTo`, `expansion`, `moistureLow`, `moistureHigh`, `shrinkTangential`, `shrinkRadial`, `shrinkAlong`, `loadFactor`, `partFactor`. Condition for a print in a sheet: `full` or `part`. A body holds `full` or a percent: from 25 to 100 it reads the values `part`, below 25 there is no value.

| PLA Basic | Low | Typical | High | Unit |
|---|---|---|---|---|
| density, full | | 1240 | 1240 | kg/m3 |
| stiffness for a bend, full | 2360 | 2750 | 2910 | MPa |
| stiffness for a bend, filling not known (25 % or more) | 893 | 1245 | 2910 | MPa |
| strength in the plane, full | 31 | 35 | 39 | MPa |
| strength across the layers, full | 28 | 31 | 34 | MPa |
| slip between the layers, full | 14.3 | | | MPa |
| strength in the plane, across, slip; part (25 % or more) or not known | 23.0, 14.8, 10.6 | | | MPa |
| factor on a low strength until he measures | 0.66 | | | 1 |
| strain, many bends | 0.465 | | | % |
| strain at break | | | 3.128 | % |
| side contraction (two directions, `resistance` B5) | 0.37 | | 0.43 | 1 |
| softening | 54 | | 57 | C |
| the calculation is valid up to | | | 40 | C |

The sheet is `Design.Values/Library/material/pla-basic.json` (B5.4). It does not have the factor 0.66, because the study of the ABS parts was not read (`faits-a-confirmer` 3.3) and no key is for it: the row that calculates a strength multiplies the low strength by it. It has no `stiffnessInPlane` and no `stiffnessAcross` for `part`: `resistance` B5 uses 893 in all directions, but no study gives a number across the layers. S8 decides it.

The high side of the density is our choice (state `chosen`): it is the value of the sheet, because a print has holes and is not denser than the full plastic. It has no low side. A check that needs the low weight takes the filling times 1240 (`pieces-reliees`, "Which mass"), else « ça dépend ». The same rule goes for each product of the store that has one density only.

| PETG, full print | Low stiffness | High stiffness | Strain with no damage | Strain at break, high side |
|---|---|---|---|---|
| PETG Basic | 1700 MPa | 2845 MPa | 0.738 % | 4.11 % |
| PETG HF | 1410 MPa | 2170 MPa | 0.630 % | 3.47 % |
| product not known | 1410 MPa | 2845 MPa | 0.443 % | 4.11 % |

PETG that is not full has no study: pas vérifié.
The strain with no damage of a named product = 0.42 x low strength / high stiffness, both of the tension test: 31 / 2800, 50 / 2845, 30 / 2000. The high stiffness of the table can come from the bending test (2910, 2170): it is for forces only. A product that is not known takes the lowest strength on the highest stiffness of all products (30 / 2845), on purpose.

- **Filling not known.** Two sheets disagree. `five/matieres.txt` says: not full = pas vérifié. `resistance` uses the values measured at 25 % filling, now with a true low side (893 MPa; 1245 is the mean). Decision: the low side of `resistance`, because the owner wants a calculation with a low and a high value where it is possible. Two limits: a typed filling below 25 % is outside the study, so pas vérifié. A part thicker than 2.4 mm with no known filling is at most ça dépend, and the app names the filling. Reason: the closed layers fill most of a thin arm, not a thick part. [AGENT] The answers task B5.0 must hold a fault of this kind: a thick bar with 10 % filling.
- Density on the screen: g/cm3.
- **Wood C24.** 24 MPa is a class value: about 5 % of the pieces are weaker. The low side is 24 x 0.60 / 1.3 = 11.07 MPa, rounded down, for a load that stays. A board with no mark has no class: pas vérifié.
- Friction PLA on PLA: 0.12 to 0.38, one study, state `published`. It is a surface pair, not a material.
- Air: low 1.0161, typical 1.225, high 1.3137 kg/m3. (`pieces-reliees` had 1.11 to 1.29. The wider range has its two conditions written: 1000 m at 35 °C, and 0 °C at 1030 hPa.)

### 12.2 The catch of box 1

One owner: `objects.md`, section 3. It replaces annex section 9 and the front tongue of `resistance`. All other sheets read these numbers.

| | |
|---|---|
| Form | two side arms in the lid, 55 long, 5.6 wide, 2.4 thick; slits of 1.6 with a round end of diameter 5.6 |
| Bump | one on each side wall of the groove, 1.0 high, faces at 45 degrees |
| Weight of the lid with the catch | 0.1836 N |
| Hold, low, rempli à fond | **0.4981 N = 2.71 times the weight: bon**. The good file of box 1 says it |
| Hold, low, filling not known | **0.1885 N = 1.03 times: ça dépend**, the app asks how he prints. The word becomes bon at 1044 MPa |
| Opening, high | 12.41 N, limit 22.2 N: bon |
| Stretch, high | 0.453 %, limit 0.465 %: bon |
| Sure contents | rempli à fond: 23 g (23.60, margin of 1.2 included). Filling not known: none |
| Sudden stop, box lying flat, stays below | rempli à fond: 0.05 m/s (0.0552). Filling not known: 0.03 (0.0339). Opens above 1.128 m/s |
| Acceleration along the slide, opening down | rempli à fond: 12.3 m/s2 if it grows slowly, 6.1 if it starts at once. A repeated shake: pas vérifié. Filling not known: none |
| No catch | refusé, slides from 6.8 to 20.8 degrees |
| Bump 0.05 | ça dépend. Never bon, and not refusé |
| Arms 3.2 wide, rempli à fond | ça dépend, holds 0.107 N |
| Clip 10 x 2.4 x 10, undercut 2.0 (B5.10) | refusé, stretch at least 3.7 % |

Old numbers that are dead: 0.2628 N, 1.43 times, 8 g and 0.077 m/s (from the mean 1245 MPa), 0.0969, 0.0596 and 0.1062 m/s (overlap 0.615 and two arms), a shake of 16.8 m/s2 (no margin), 0.171 and 0.485 N (old tongue in the first `faits-a-confirmer`), 3.71 N, 12.38 N, 0.246 N, 18.9 N, 0.439 %, each front tongue, bump 0.5 or 0.8, 19.7 MPa, ramp of 30 degrees.
The cases M7-23, M7-25, C20, C32, K44 and K45 have their new numbers in the sheets. The answers rows B7.0, B11.0 and S7.0 calculate them one more time. In C32 the planted error is "no catch".

### 12.3 Other numbers with two values

| Subject | Two values | One value |
|---|---|---|
| Error ratio at half step | 14 to 18 (annex), 3.6 to 4.4 (linked parts), 3.5 to 4.5 (ground) | 3.6 to 4.4 for a smooth case. 1.8 to 2.2 for a case with a change of slip or a shock (ground case K11). No ratio for a case with a cut |
| Part that is too long for the plate | "257 mm is refused on 256" | 257 x 120 is refused. 257 x 100 fits when it is turned |
| Distance of near parts above 250 mm | 0.86 mm (annex) | H11/c11 of the standard, 0.94 to 1.28 (`annex.md` section 4) |
| Effort of the STS3215 for more than 2 s, 7.4 V | 80 % of the blocked torque alone | bon up to 1.306 N.m, refusé above 1.656: the current limit of 2 A also acts |
| Size of a data sheet | 8 KB, 64 KiB | 64 KiB |
| Cancel | 0.2 s, 0.5 s | 0.5 s for each run, 0.2 s for a motion |
| Copies of a repeat | 1000 | 1000 = `PatternSteps.MostCopies` [REPO] |
| Work limit of the exact sweep | The travel of a slider: 100,000 [REPO, `ExactSweep.SweepLimit`]. The order of assembly: three counts, 100,000 for the prism, 200,000 for the search and 100,000 for the intersections [REPO, ADR-0611 item 4]. The hinge box needs 10,348, 81,843 and 1,938 | B5.1 made the search faster and set these limits. B11.1 only measures again |
| Work limit of a turn | 4,096 positions [REPO], 100,000 cells | B5.11: 100,000 cells and 1,000,000 distances. The hinge box needs 103 and 8,840 (by script) |
| Files of a complete project | 16 MiB each, 256 MiB in all | the same for STL and KiCad files |
| Hand width | 91 mm | 91 mm, a setting of the device |

## 13. Texts and screens

`screens.md` owns them: section 2.5 (states), 2.6 (shared keys), 3 (gestures), 5 (card). This register adds only what that file does not hold.

| Key | Text |
|---|---|
| `making.none` | Procédé : pas choisi. |
| `value.standard`, `value.sheet`, `value.published`, `value.measured`, `value.typed`, `value.chosen`, `value.supposed`, `value.unconfirmed`, `value.unknown` | norme, fiche, étude, mesuré, écrit par toi, choisi, supposé, à confirmer, inconnu |
| `role.print`, `role.bought`, `role.context`, `role.excluded` | Pièce à fabriquer, Pièce achetée, Seulement pour voir, Ignorée |
| `strength.filling.ask` | Le remplissage décide. Dis comment tu imprimes. |
| `strength.filling.low` | Je n'ai pas de mesure pour une pièce remplie à moins de 25 %. |
| `material.petg.ask` | Quelle bobine de PETG ? Deux modèles de la même marque n'ont pas la même force. |
| `motor.protection.time` | Ce moteur coupe sa force après 2 secondes. |
| `filling.full`, `filling.part`, `filling.none` | Rempli à fond, Rempli à {n} %, Remplissage : pas connu |

New text areas: `install`, `crash`, `about`, `access` (B16), `look` (B18), `step` (B19), `size` (B17.4). The texts are in their sheets.

Effects on the first nine sheets:
- « Calcul en cours » alone does not exist: the running text gives a time or a count.
- « L'air n'est pas compté » and « Air : pas compté » become one item of « Pas compté : sol, air, chocs. »
- « Sortir quand même » becomes « Récupérer quand même ». This is one rule for STL, DXF and board files: the app shows the refused lines first, then the person can take the files, and each file name says it (`_refuse`). The assistant never presses it. The line of circuit-imprime that says "maker files are blocked" is wrong.
- The language files are `Client.App/Texts/fr.json` and `en.json` (P0.277). A key is `<area>.<name>`.
- The card is built one time, at B2.3. The Bilan is B2.9. Milestone 1 uses the present panel. No other package builds a card: B5.7, B6.4, B7.7, S3.9, S7.13, S5.8 and S9.10 fill it.
- Sizes for the image tests: 1440 x 900, 384 x 823, 384 on its side, 360 x 640. Not 390 x 844, not 1920 x 1080. 1440 x 900 is the reference of `screens.md`, and the image tests use it today [REPO, `Client.App.Tests`]. 1920 x 1080 is the size of the exported picture of B7.8 only.
- Touch target: 48. Row on the PC: 30. Not 44.

## 14. Numbers and old names

### 14.1 Blocks of numbers

`order.md` section 4 gives the rule. This table gives the block of each lane.

| | Lane B: boxes and preparations | Lane B2: boxes | Lane S: calculation | Lane S2: calculation |
|---|---|---|---|---|
| Tasks | TASK-0640 to TASK-0799 | TASK-1200 to TASK-1599 | TASK-0800 to TASK-1199 | TASK-1600 to TASK-1999 |
| Decisions | ADR-0289 to ADR-0399 | ADR-0600 to ADR-0799 | ADR-0400 to ADR-0599 | ADR-0800 to ADR-0999 |
| Reviews and repairs | P0.290 to P0.399 | P0.400 to P0.499 | P0.500 to P0.599 | P0.600 and up |
| Register entries | R-0106 to R-0299 | R-0500 to R-0699 | R-0300 to R-0499 | R-0700 to R-0899 |
| Version | The next free one. Take it only at the merge | the same row of versions | the same | the same |

- The list of the boxes has 203 rows for its two lanes. `order.md` section 6 gives the number of reviews in the play. Rows that are cut in two, and repairs, come on top. If the block of a lane ends, `order.md` section 4 says which block comes next.
- At d617d28f the last task was TASK-0637, the last decision ADR-0287, the last row P0.269. The new charter then took TASK-0638, ADR-0288, P0.270, v0.623 and R-0105. Its correction took TASK-0639, P0.281 and v0.624. Then P0.271, P0.290 and P0.291 took TASK-0640 to TASK-0642, ADR-0289 and v0.625 to v0.627. Next free register entry of the first lane: R-0106. Read the disk again before you take a number. No gate asks for numbers with no hole. `AdrGateTests` refuses two open tasks that plan one ADR number, so the blocks also protect the lanes from each other.
- A task number is taken when the row starts, never in advance.
- **A number is used one time.** The number of a removed task, decision or register entry is never given again. A codebase review and the row P0.285 can delete closed entries of `docs/register.md`. First, it writes the highest used number of each block in the head of that file.

### 14.2 Old name of a package, new number

A name such as `S1`, `M1`, `C1` or `K1` means different things in seven files. It never reaches a row, a task title, a commit or a test name. The names with a letter at the end (`PCB4a`, `15a-1`, `EL-01`, `ARM.1`) do not pass the review gate.

| Old | New |
|---|---|
| W0a, W0b, W0c, W1, W2, W3, W4, W5 | P0.270, P0.271, P0.272, P0.273, P0.274, P0.275, P0.276, P0.277 to P0.279 |
| none | **P0.280, new:** `Design.Values`, the open list of references, and the test of the names |
| package 1 of `faits-a-confirmer` (its first number P0.281 is taken) | **P0.282, new:** the three judges |
| none | **P0.284 to P0.289, new (2026-12-24):** gate for what nobody uses, old documents, names, one way to record a kind, one place for a step, frame of the new window |
| `CheckPrintMeasures` | `CheckWallsAndGaps` from B1.2: the check also serves wood and metal, and it gives the thinnest wall and the smallest gap. `CheckFits` gives the gap of each pair that has a function. The rows after B1.2 that say `CheckPrintMeasures` or `CheckWalls` mean it |
| none | **P0.283, new:** the cause of the failed start on the emulator, run 51438539407. Second lane |
| M1a to M1g of the annex | B1.1 to B1.7 |
| 5a, 5b, 5c, 5d, 5e | B5.1, B5.2 with B5.3, B5.4 to B5.7, B5.11 then B5.8, B5.10; B5.13 (lid that is put on) |
| S22, S23, S24 of strength | B5.5, B5.6, B5.7 |
| M6-0 to M6-8, M7-0 to M7-11 | B6.0 to B6.8, B7.0 to B7.11 |
| free form 1, 2, 3 to 11 | B9.1, B9.0, B9.2 to B9.10 |
| free form 12 to 17 | B10.1 to B10.6 |
| B11.0 to B11.22 | the same. ARM.1 and ARM.2: later |
| 15-0; 15a-1 to 15a-6; 15b-1 to 15b-4; 15c-1, 15c-2; 15d-1, 15d-2; 15f; 15e | B15.0; B15.1 to B15.6; B15.7 to B15.10; B15.11, B15.12; B15.13, B15.14; B15.15; B15.16 |
| B17.5 (colour), B17.6 (STEP), B17.7 (two joints) of the first list | B18, B19, S11. The numbers B17.5 to B17.7 are never used |
| B16.1 and B16.2 as two subjects in the title of `installation-et-assistant-tel` | B16.0 to B16.18. B16.7, B16.19 and B16.20 are parked (`order.md` 8.4) |
| linked parts M1, M2, M3 to M9 | S1.1, S1.0, S2.1 to S2.7 |
| linked parts M10 to M16, M17, M18, M19, M20, M21 | S3.1 to S3.7, S3.9, S3.10, S3.12, S4.3, S4.4 |
| ground S0 to S4 | S7.0 to S7.4 |
| ground S10a, S6, S5a, S5b, S7, S8, S9, S10b, S11 to S15 | S7.5 to S7.12, S7.18 to S7.23, then S7.13 to S7.17 |
| strength S20, S21, S25, S26 | S1.2, S1.3, S4.1, S4.2 |
| strength S50 to S62 | S8.1 to S8.13 |
| EL-01, EL-02, EL-03 to EL-17 | S5.1, S5.0, S5.2 to S5.16 |
| EL-18 to EL-24 | S6.2 to S6.8 |
| PCB0, PCB1, PCB2, PCB3, PCB4a, PCB4b, PCB5, PCB6, PCB7 | S9.1, S9.0, S9.2 to S9.8 |
| PCB8a, 8b, 9a, 9b, 10, 11, 12, 13a, 13b, 14, 15a, 15b | S9.9 to S9.20 |
| PCB16, 17, 18a, 18b, 19, 20, 21, 22 | S10.1 to S10.8. PCB23: later |
| A0, A0b | S1.1 with S2.4, S3.11. A1 (= D0), A2, A3: later |
| C0 to C9, C-bar of the annex | `order.md` section 10, lines 1 and 2 |

### 14.3 Things that the boxes and the calculation need: one owner

| Thing | Made by | Used by |
|---|---|---|
| `LowHigh`, `Units`, `DecimalText`, `Verdict` | P0.280 | B1.2, S1.2, then all |
| The three judges, `eng/judges/` | P0.282 (S9.15 installs KiCad) | S2.7, S8.13, S9.15 |
| Program for the long cases, `eng/long-cases/` | S7.0 | S7.1, S7.9, S7.10, S7.14, S8.3, S8.9, and each stop |
| `FitTable` | B1.1 | B1.4, B7.2, B11 |
| Solid from an asset (door by hash) | B10.1 | B19.3, B19.5 |
| Quaternion step | S7.2 (`UnitQuaternion.Turned`) | S11.7 |
| `DataValue`, data sheets, unit kinds, `MakingRecord` | B2.1 | B5.4, S3.1, S3.2, S5.5, S7.5, S9.3, B7.1, B11.2 |
| Runner, `/runs`, store of results | B2.2 | B5.6, S3.5, S3.6, S7.18, S7.19, S7.20, S7.21, S7.22, S7.23, S8.10, B11.9 |
| Card; Bilan | B2.3; B2.9 | all windows of the two lists |
| `RemoveFeature` | B3.5 | B4, B5, B6, B10, B11 |
| `SineCosine` | S1.3, in `Design.Values` | S2.1, S2.3, B15.13 |
| Bars and catch law | S1.2, S1.3 | B5.6, B11.15, B11.16 |
| `SetBodyProcess`, `CheckMaking` | B7.1, B7.2 | B15 |
| `HardwareRecord` | B11.4 | B15.8 |

- A new file in `Design.Values` needs no lock. A change of `Units.cs`, `Verdict.cs` or `LowHigh.cs` needs the lock D.
- A lane never makes a second version of a thing of this table because it waits. It takes its next row.

### 14.4 Names of cases

A case has a prefix that is not a phase. Two sheets both use "M1", three use "C1", and "K1" is also a real row.

| Prefix | Sheet, old label | Area folder |
|---|---|---|
| `FIT-` | annex §4 | Fits |
| `DAT-` | bad sheets, units (B2.0) | Data |
| `REP-` | nervures M6-n | Repeat |
| `RND-` | annex §7 | Rounds |
| `HOL-` | annex §8 | Hollow |
| `MAK-` | nervures M7-n | Making |
| `FAM-` | autres M1 to M31 | Making |
| `FREE-` | forme-libre C1 to C40 | FreeForm |
| `ASM-` | vis-montage C1 to C35 | Assembly |
| `MOT-` | pieces-reliees 1 to 50, annex C1 table | Mechanics |
| `GND-` | sol K1 to K51 | Mechanics |
| `STR-` | resistance 1 to 41 | Mechanics |
| `AIR-` | autres A1 to A17 | Mechanics |
| `ELE-` | electronique 1 to 50 | Electric |
| `PCB-` | circuit-imprime CASE 1 to 33 | Boards |
| `FIT-101` and up, `DAT-101` and up | faits-a-confirmer | Fits, Data |
| `JUD-` | faits-a-confirmer, the judges | `eng/judges/cases/` |
| `INS-`, `ACC-` | installation-et-assistant-tel | Install, Access |
| `TURN-`, `SWEEP-`, `LOFT-` | plus-de-formes A, B, C | Features |
| `SKT-` | plus-de-formes D | Sketch |
| `SIZE-` | plus-de-formes E | Sizes |
| `COL-`, `STP-`, `JNT-` | step-couleur-liaisons 1, 2, 3 | Look, Import, Joints |

The number stays: `K44` becomes `GND-44`. Labels of steps inside one sheet (G1 to G5, E1 to E7, P1 to P4, D1 to D4, M1 to M19 of `screens.md`) stay inside that sheet.

## 15. Lines of the repository to change: one owner for each

Each place with a line number was read at d617d28f. `CLAUDE.md`, `docs/templates.md`, `docs/adr/README.md` and ADR-0058, 0118, 0126, 0157, 0207 and 0208 changed between v0.623 and v0.627: look for the sentence, not for the line. For ADR-0074, 0091, 0160, 0198 and 0267 only the number comes from the sheets. A package that finds a line already changed by its owner only checks it.

### 15.1 Preparations

| Package | Lines |
|---|---|
| P0.270 (W0a) | **Done in `main` (v0.623, corrected in v0.624).** The table of the old numbers of objectives and lines left the repository (ADR-0614). A sheet names a part of `docs/CHARTER.md` or `docs/limits.md`, never a line. The table of old numbers, the page of limits, `ObjectiveReferenceGateTests.cs`, and `SupportedPlatformsGateTests.cs`, which reads item 16 of the charter |
| P0.271 (W0b) | **Done in `main` (v0.625, ADR-0289).** These texts are in `CLAUDE.md`, `docs/templates.md` and `docs/adr/README.md`: the date of the go; who accepts an addition and each other decision; two decisions that disagree, or a decision and the code; the files that a command also changes. The last one is one sentence for all, so no later package writes its own exception as ADR-0076 item 6 and ADR-0245 item 4 did. **Not done:** the sentence "The computer of the owner has no Python" in `CLAUDE.md`, section "Method". P0.280 corrects it, because it also changes `CLAUDE.md`. Scripts stay in Node.js |
| P0.272 (W0c) | `docs/roadmap.md`: a row for each milestone and level; :1170, :1196-1197, :1429, :1462, :1496 and the list of the order; the rows P22b, K22 and K29. `docs/INDEX.md`. The finding on `docs/CURRENT-STATE.md:9768-9769` goes in a new entry |
| The present stage | It is not in the charter. It is in `docs/fr/ou-on-en-est.md`. A row that changes the stage changes this file |
| P0.282 (new) | ADR-0207 item 8: the agent runs the judges after the go, not the owner. Item 1 does not change |
| P0.280 (new) | ADR-0058 item 1 (:43): "`Design.Core` references `Design.Contracts`, `Design.Kernel`, `Design.Values` and the calculation blocks. The gate holds the exact list." The new text also replaces the sentence of v0.623 that starts with "Later, `Design.Core` can also reference the module". The same ADR amends ADR-0288 item 6: the module of our own calculation references `Design.Values`. `CLAUDE.md`, section "Authority diagram", the paragraph that starts with "`Design.Kernel` is the owned kernel of identity": the same in one sentence. The Python sentence that P0.271 left. `docs/templates.md` section 5: the row of `RegistryNamesGateTests` |

After P0.280 no package amends ADR-0058 item 1 or the diagram again. It only adds its project to the lists of section 2. Six sheets each planned this amendment.

### 15.2 Lane of the boxes

A row of this table that changes an old decision writes one ADR. A row with the words "no ADR" changes no decision.

| Package | Lines |
|---|---|
| B1.2 | ADR-0252 item 4 (:55-58): `CheckPrintMeasures` skips a pair that touches. The decision changes in the row that changes the code, not in B1.1. ADR-0250 item 3: two faces are opposite when the dot product is below zero |
| B1.4 | ADR-0253 item 2 (:44-49): the same for `CheckInterference` |
| B1.5 | ADR-0252 item 3: a body with no pair of opposite faces gives "pass" |
| B2.1 | ADR-0060 item 2 and ADR-0287 item 1 (unit kinds), with `SchemaEndpointGateTests.cs:118-122` |
| B2.4 | ADR-0226 item 1 (:65): the requirement gains its measure and its source. ADR-0254 item 1 is the precedent |
| B2.8 | ADR-0026 item 3 (:51), ADR-0029 item 4 (:41), ADR-0138, ADR-0166 item 3 (:67), ADR-0241 (:51, yellow handle becomes cyan). From `screens.md` 3.3 and 4.4 |
| B5.1 | `ExactSweep.cs:15`; ADR-0196 item 3, ADR-0200 item 5, ADR-0206 item 7, ADR-0283 item 5 |
| B5.2, B5.5 | ADR-0239 item 2; B5.5 also ADR-0200 item 3 |
| B5.11 | ADR-0195 items 3 and 5, ADR-0206 item 6, ADR-0239 item 2 |
| B5.8 | ADR-0200 item 3: a pressed pin leaves along its axis |
| B6.6 | ADR-0191 item 1 (:68), ADR-0112 (:85) and `KernelSolid.cs:331-335` stay; the mirror has its own function |
| B6.3 | no ADR: ADR-0263 (:58) and ADR-0262 (:65) stay. ADR-0263 gets a link to `RepeatShape` in its history |
| B7.4 | ADR-0213 item 10 (:144), ADR-0250 (:29, :109): the face on the plate, overhang is information |
| B7.6 | ADR-0197 items 3, 5, 6 (:58, :68, :71); ADR-0048 (:31-32); ADR-0070 item 3 (:69) and ADR-0268 (:40-41): stay for the whole project, an export for each part is added |
| B9.3 | ADR-0245 items 3 and 6 (:86, :104), ADR-0074 |
| B9.5 | ADR-0250 items 3 and 6 (:48, :74), ADR-0206 item 4 (:88), ADR-0058 items 3 and 4 (the refusals and `GetFaces`). It needs the lock R |
| B9.8 | ADR-0070 item 3 (:69), the sentence on facets |
| B10.1 | ADR-0083 item 4 (:133); item 6 (:143) stays. ADR-0198 (direction of `Hole`) |
| B10.3 | ADR-0091 (the font as a source of outlines) |
| B11.3 | ADR-0255 item 3 (:63), ADR-0256 items 3, 5, 6 (:43, :50, :52) |
| B11.4 | ADR-0255 items 1 and 6 (:56, :76), ADR-0197 item 1 (:50) and ADR-0126 item 6 (:58), which name three roles; `BodyRecord.cs:49` |
| B11.8 | ADR-0262 item 1 (:52), ADR-0263 item 1 (:37), ADR-0267: the list to buy counts the hardware of each copy |
| B11.9 | ADR-0200 (:45 to :67), ADR-0235 (:71, :82), ADR-0157 item 14 (:99-100). It needs the lock R |
| B11.12 | ADR-0254 item 4 (:84); expected answers of `CheckAssemblyOrderTests.cs:97-112`, `:114-140`, `:187-210` |
| B11.13 | ADR-0283 (:42, :45) |
| B11.14 | ADR-0264 (:34, :39, :44), with the list of skipped bodies. Milestone 15 only reads it |
| B11.21 | ADR-0044 item 6 (:52) |
| B16.2, B16.5, B16.13, B16.15 | ADR-0223 item 4; ADR-0061 item 2; ADR-0019 item 5; ADR-0220 item 1. `CLAUDE.md`, authority diagram: one sentence for the port 5181 |
| B19.11 | `docs/fr/charte.md` and `docs/CHARTER.md`: one sentence on free surfaces of an imported file, and one line in the table of changes. The text is in the sheet, 2.9 |
| B17.3, B17.14, B17.19 | ADR-0033 items 2 and 3; ADR-0040 item 1 |
| B17.4 | ADR-0032 item 2 |
| B17.1, B17.11 | ADR-0051 items 1 and 4. B17.1, B17.2, B17.11 and B17.14 also change `docs/limits.md` |
| B17.9 | ADR-0270 item 2, ADR-0143 item 1 |
| B18.5 | ADR-0070: colours in the STEP export |
| B19.5 | ADR-0070, ADR-0083, ADR-0157. It needs the lock R |
| B15.1 | ADR-0197 item 3 (:58): print files only for a print process; the text « Pièce à fabriquer » |
| B15.4 | no change of an old decision: ADR-0160 stays, and each of its sentences stays true. The DXF of a sheet is a drawing, and the cutting file is another file. One new ADR gives the form of the cutting file, and it amends nothing |

### 15.3 Lane of the calculation

| Package | Lines |
|---|---|
| S1.1 | It writes only what ADR-0288 left open (its item 9): the module, its references, the form of a force. ADR-0288 already changed ADR-0207 items 1, 8, 10 and 14, ADR-0126 item 1 and ADR-0157 item 3 at v0.623. S1.1 amends one of them only if its own decision changes that text again. Not ADR-0058: P0.280 did it |
| S3.3 | `CLAUDE.md`, section "Determinism rules", rule 2: the exception for an angle of a calculation. It needs the lock R |
| S3.6 | nothing in ADR-0215 item 4. The instants that `CheckPoses` gets: start, end, each change of an order, the worst instant; at most 20 |
| S7.10 | `CLAUDE.md`, section "Determinism rules": a new rule 7, runs in parallel; its gate in the same commit, with its row in `docs/templates.md` section 5. It needs the lock R |
| S5.1 | It writes only what ADR-0288 item 11 left open: the module, and the form of the drawing (a schematic or not). ADR-0118 item 1 already says at v0.623 that components, wires, battery and board are in the plan. ADR-0118 item 7 (:70) still leaves electrical schematics out: S5.1 changes it only if it draws one. ADR-0162 (:92) stays |
| S9.1 | nothing in ADR-0118. S5.1 already wrote the sentence for the board |
| S11.2 | ADR-0193 items 1, 4, 5; ADR-0231 item 1 |
| S11.4 | ADR-0201, ADR-0215 |
| S11.5 | ADR-0195, ADR-0196, ADR-0239 |
| S9.17 | `THIRD-PARTY-NOTICES.md`: the trademark line of Gerber |

The probe of determinism follows the lock H of `order.md`: only a stop row or a proof row changes it (B5.9, B8.2, B10.6, B11.22, B15.16, B17.16, B19.12, S3.12, S6.8, S7.17, S10.9, S11.8), one time each.

## 16. Contradictions found, and the decision

| # | Subject | Places | Decision |
|---|---|---|---|
| 1 | Place of the library of data sheets | `Design.Catalogue` (vis), `Design.Core/Components/Library` (electronique), `Design.Making/Sheets` (autres), `Design.Boards/Library` (circuit) | `Design.Values/Library/<family>/` |
| 2 | Record of a data sheet | `DataSheetRecord` (nervures), `CatalogueSheetRecord` (vis), `ComponentSheetRecord` (electronique), `FootprintRecord` (circuit), copy of the used values (autres), copied values (circuit, maker) | `DataSheetRecord` |
| 3 | Form of one value | `SheetValue` with two different forms (nervures, pieces), `LowHigh` (resistance), `values[]` (electronique, autres), min and max (vis) | `DataValue` |
| 4 | States of a value | eight lists of words | nine states, section 3.2 |
| 5 | Matter, process, mass, grain of a part | `MakingRecord` (nervures), `BodyRecord.Making` (rules of nervures), `BodyMassRecord` (pieces), `SetBodyMaking` (autres), "small record" of milestone 5 (annex) | one `MakingRecord` by origin, five commands that each change their own fields |
| 6 | Union of two parts | takes the first body (nervures), empties the value (autres) | keeps equal values, empties the others |
| 7 | `CheckMaking` two times, and its home | `Design.Core/Making` at milestone 7 (nervures), `Design.Making` at milestone 15 (autres) | one query, made at B7.2 with the project `Design.Making` |
| 8 | Motor | sheet inside `MotorRecord` (pieces), component sheet (electronique) | one component sheet, the record points to it |
| 9 | Body that is held | field of the motion (pieces), `SetBodyHold` (sol), "no joint = fixed" (annex C8) | list of the motion; free only with a floor |
| 10 | Query for a motion with floor | `CheckMotion` (pieces), `RunScene` in slices (sol) | `CheckMotion` |
| 11 | Long runs | `/strength/runs` (resistance), slices (sol, order), split query (pieces) | `/runs`, one runner, made at B2.2 with the store of results |
| 12 | Where results live | session only (annex C9, sol, electronique), folder beside the project (pieces, resistance) | one store. Motion and strength write each result. Floor and electricity write a kept run. (`order.md` 10, line 6) |
| 13 | Record of a force | `Effort` (pieces), `ForceRecord` (autres), "general record" (annex C0) | `ForceRecord` with `IForceSource`. Its fields are in section 2 |
| 14 | Density of air | 1.11 to 1.29 (pieces), 1.0161 to 1.3137 (autres) | 1.0161 to 1.3137 |
| 15 | Error ratio | 14 to 18 (annex), 3.6 to 4.4 (pieces), 3.5 to 4.5 (sol) | section 12.3 |
| 16 | Stored turn | turns, cosine, sine (annex C7); decimal text (ordres, pieces) | decimal text |
| 17 | Catch of box 1 | three catches with three sets of numbers (annex §9 and its followers, resistance A3, objects) | `objects.md` section 3 |
| 18 | Bump of 0.05 | refusé (annex, vis), ça dépend (resistance, objects) | ça dépend |
| 19 | Old sizes in resistance | two sizes of a front tongue | `objects.md` section 3 |
| 20 | Filling not known | pas vérifié (five/matieres), low side (resistance) | low side, with two limits, section 12.1 |
| 21 | One typical value | "refusé if the high value is not enough" (five/matieres), "never proves a refusal" (autres), 10 % spread (pieces) | section 11.3 |
| 22 | Unconfirmed row | pas vérifié (annex §5, vis), at best ça dépend (supposed, moteurs) | two different states |
| 23 | pas vérifié or refusé first | first inside a line (pieces), second between lines (vis, electronique, autres) | both true: 11.2 and 11.4 |
| 24 | Remove a step | `RemoveRepeat`, `RemoveMirror`, `RemoveText`, `RemoveFacePattern`, `RemoveDeform`, "a remove command" (annex) | `RemoveFeature` |
| 25 | Lists as text | `3-8,8-9` (forme), `i/j` (nervures), `;` (circuit), `\|` and `:` (repository) | section 1 rule 2 |
| 26 | Role of a bought component | `bought` (vis), `context` KEEP (electronique) | `bought` |
| 27 | Wood screw and dowel | own records (autres), `HardwareRecord` (vis) | kinds of `HardwareRecord` |
| 28 | Pin order | `ConfirmPinOrder` with two forms, `PinOrderRecord` and `PinOrderProof` | one command, one record |
| 29 | Files with a refused line | blocked (choices of circuit), out with a mark (circuit §8, nervures) | out with a mark |
| 30 | Fields of the board link | `ItemId`, `FootprintId` | `ComponentId`, `FootprintSheetId` |
| 31 | Names of unit kinds | "turn speed", "duration" (electronique, pieces) | `turn-speed`, `time` |
| 32 | Tests of the module | `Design.Mechanics.Tests` (sol), `Design.Tests/Mechanics` (pieces, resistance) | `Design.Tests/Mechanics` |
| 33 | Clip formula | own formula in vis §6.13, function in resistance | the functions of S1.3: law of `objects.md` 3.3 for the arms, `resistance` A5 for a clip on a thick wall |
| 34 | First package of the drones | A1 (autres), D0 (pieces) | one package, later, not in the order |
| 35 | Speed of the pair search | 5a (annex), B11.1 (vis) | B5.1 changes, B11.1 measures. For a turn: B5.11 changes, S11.5 adds two and three movements |
| 36 | Phone and targets | 44 and 390 x 844 (autres), 48 and 384 x 823 | 48; sizes of section 13 |
| 37 | Card built five times | milestone 1, S24, C9, EL-09, PCB8b | B2.3 (as `screens.md` C3) |
| 38 | Who changes ADR-0058 item 1 | six sheets | P0.280, one time |
| 39 | Who changes ADR-0118 | electronique and circuit | S5.1, one time |
| 40 | Who changes the charter | the first nine sheets | P0.270 did it. No later row changes the charter without the owner. Two rows have his yes. B19.11 adds one sentence on free surfaces (Q76 A). P0.286 removes from `docs/fr/charte.md` the sentence on the old name of the code (the go names it) |
| 41 | Word basis | "Facets" and "Bounds" (forme), field `Basis` of a body | `Bounds` for a measure, `SurfaceForm` for a body |
| 42 | `SheetValue` clashes | method in `WindowUi.Pad.cs` | `DataValue` |
| 43 | The rule on rounds "stays" (now `docs/limits.md`, "The geometry") | rules of resistance and forme-libre; Q74 A changes it | W0a changes it: our own rounds at a corner with one radius. No variable radius, no round between a free and an exact face |
| 44 | Marks [WAITS] | annex §0, §5, §7 | Q71 to Q82 are answered. Q81 is the go. Q82 permits the two scheduled tasks (ADR-0289 item 6). `annex.md` section 0 gives the answers and the next free number, and no other file gives it |
| 45 | Two worlds of numbers "M1", "C1", "K1", "S1" | seven files | sections 14.2 and 14.4 |
| 46 | A lid in one command | annex §9; the bus of the repository cannot do it | a group of steps |
| 47 | 1 part = 1 command that takes 8 KB of sheet | vis §5 | `AddDataSheet` first, in the same group |
| 48 | Reading a record | no query in pieces, sol, autres, resistance | section 6 |
| 49 | Numbers of the packages | the first version of this file (S101 to S523), `order.md` (S1.1 to S10.9) | `order.md`. Section 14.2 gives the map |
| 50 | Home of `LowHigh` and `Verdict` | `Design.Mechanics/Bars` at S1.2 (resistance, order); B1.2 needs the words before that and cannot reference the mechanics | `Design.Values`, new row P0.280 |
| 51 | Unit kinds | four or five packages (sheets), all in B2.1 (order); but S2.2 makes `GetInertia` before B2.1 | all in B2.1. The query `GetInertia` moves to S3.1 |
| 52 | First need of the body record | S3.1 (mass) can come before B5.4 (material) | B2.1 makes `MakingRecord` |
| 53 | Decision on a pair that touches | B1.1 amends ADR-0252 and ADR-0253 (annex, order), but the code changes in B1.2 and B1.4 | B1.2 and B1.4. If not, the decision and the code disagree during three rows |
| 54 | Size of the PC pictures | 1920 x 1080 (sol, order B2.3), 1440 x 900 (screens) | 1440 x 900 |
| 56 | Low side of a study | the mean 1245 (resistance, objects), one deviation 1162 (draft), 893 (`faits-a-confirmer`) | 893; the rule is in 3.3 and 11.3 |
| 57 | Margin of a "bon" | none (all sheets) | 1.2, section 11.3 |
| 58 | « Couper » | a mode of « Réunir » for two parts, and a tool of a sketch | both stay. The sketch tool exists only with a sketch in hand, the mode only inside « Réunir ». In code: `Subtract`, and `ProposeSketchCut` |
| 59 | « Cotes » | dimensions in the view, and named sizes | one button. It shows the dimensions and opens the panel of the named sizes |
| 60 | "Assembly path" | `path` of `CheckTravel`, `pathId` of `SweepSketch` | two different things in two commands. No shared type |
| 55 | First use of the own sine | S2.1 makes it (pieces, order), S1.3 needs it before that (resistance A4, step 10) | S1.3 makes it in `Design.Values` |

## 17. Old name, new name

| Old | New |
|---|---|
| `SheetValue`, `LowHigh(low, high, unit, source, kind)` as a saved form | `DataValue` |
| `CatalogueSheetRecord`, `ComponentSheetRecord`, `FootprintRecord` | `DataSheetRecord` |
| `AddComponentSheet`, `AddFootprint` | `AddDataSheet` |
| `RemoveComponentSheet` | `RemoveDataSheet` |
| `SetSurfacePair` | `AddDataSheet` with the family `surface-pair`, then `SetDataValue` |
| `GetCatalogue`, `GetComponentLibrary` | `GetLibrary` |
| `GetComponentSheets` | `GetDataSheets` |
| `MakerSheet` | `MakerSheetId` |
| `SetMaking`, `SetBodyMaking` | `SetBodyMaterial`, `SetBodyProcess`, `SetBodyStock` |
| `BodyMassRecord` | field `Mass` of `MakingRecord` |
| `WoodScrewRecord`, `AddWoodScrew`, `RemoveWoodScrew` | `HardwareRecord`, `AddHardware`, `RemoveHardware` with the kind `wood-screw` |
| `AddDowel`, `RemoveDowel` | `AddHardware`, `RemoveHardware` with the kind `dowel` |
| `RemoveRepeat`, `RemoveMirror`, `RemoveText`, `RemoveFacePattern`, `RemoveDeform` | `RemoveFeature` |
| `AddText`, `SetText` | `AddFaceText`, `SetFaceText` |
| `ListThinZones` | `GetThinZones` |
| `RunScene` | `CheckMotion` |
| `SetBodyHold`, `SetGround` | `HeldBodyIds` of the motion |
| `Effort` | `ForceRecord` |
| `StrengthRunner` | `CalculationRunner` |
| `Outcome` of `MakingFinding`, "word" | `Verdict` |
| `PinOrderProof` | `PinOrderRecord` |
| `Basis` of a body, `BodyRecord.Exactness` | `SurfaceForm` |
| `GetExactZones` | `GetUnfreedZones` |
| `<name>.safe` of a process | `<name>.advised` |
| `CheckPrintMeasures`, `CheckWalls` | `CheckWallsAndGaps`, from B1.2 |
| `FractionNumber` | `Fraction` |
| `Window/ProposalCard.cs`, `Window/ProposalPreview.cs` | `Window/ProposalPanel.cs`, `Window/ProposalView.cs` |
| `Design.Mechanics/Contact/` | `Design.Mechanics/Ground/` |
| a sensor record (S6.2) | `Settings` of `ComponentRecord` |
| `E-SHAPE-INVALID` | `E-CONTACT-SHAPE-INVALID` |
| `E-FACE-TOO-CURVED`, `E-TEXT-GLYPH-MISSING` | `E-FACETEXT-TOO-CURVED`, `E-FACETEXT-GLYPH-MISSING` |
| `E-BOARD-FILES-REFUSED` | `E-EXPORT-BOARD-REFUSED` |
| `Design.Tests/Sheets/Cases/`, `testdata/making/` | `Design.Tests/Data/Cases/`, `Design.Tests/Making/Cases/` |

## 18. What this register does not prove

- The fields marked [RESERVED] come from two lines of the annex. Milestones 2 to 5 and 8 have no detailed sheet in `sheets/`. The names are fixed; the sizes of the lid family are not listed here.
- The numbers of the catch come from two programs of two agents that use one law. Row S1.0 gives the law itself to a second author before S1.3.
- The rule "an arm up to 2.4 mm thick counts as filled" is a choice with a reason and no measure. A fault in B5.0 tests it.
- The sizes 0.60 and 1.3 for wood come from `five/matieres.txt`. B7.1 read them again in a source with a date, which is in the data sheet `c24`.
- The row P0.280 is in the play of `order.md`: `lane/check.js` finds no fault (2026-12-24). `order.md` section 13 gives the count of the rows and of the reviews. The play gives each row the same length, so it proves an order, not a duration.
- A rule in a text is not enough. P0.272 copies this file to `docs/design/registry.md`. P0.280 adds one test, `RegistryNamesGateTests`: a command, a query or a code that is in `HandlerCatalog.cs` or `DiagnosticCodes.cs`, that did not exist at d617d28f, and that is not in this file, fails. A row that needs a new name adds it here in the same commit.
- `objects.md` gives the four sizes that no sheet fixed. This register gives no size for them.
