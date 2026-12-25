# Repo map

One page that says where things live. Each row gives a path and one line of purpose. This page
**points**; it does not explain. For *why*, read the relevant ADR. For *what exists today*, read
[CURRENT-STATE.md](CURRENT-STATE.md). For *your position and the rules*, read
[CLAUDE.md](../CLAUDE.md). `Design.Tests/Governance/DocumentPathGateTests.cs` fails when a path on
this page does not exist. `Design.Tests/Governance/UnusedGateTests.cs` fails when a document has no row here.

The canonical boundary diagram is the section "Authority diagram" in [CLAUDE.md](../CLAUDE.md).

## Engine spine (the projects you change)

| Path | Purpose |
|---|---|
| `Design.Contracts/` | Design-truth contracts: the wire and record types that every consumer shares. Zero project references. A change to its public shape needs an ADR ([templates.md](templates.md), section 1). |
| `Design.Contracts/Geometry/` | Opaque geometry handles and capability interfaces (`IGeometryBackend`, `IMeshOps`, `IGeometryQuery`, `ITransformOps`, `IBooleanOps`, `BackendCapabilities`). |
| `Design.Contracts/Handlers/` | Handler abstractions (`ICommandHandler`, `IQueryHandler`) and their result records. |
| `Design.Contracts/Schema/` | `FieldSchema`: the handler-declared schema vocabulary that the `/schema` endpoints project. |
| `Design.Core/` | Design-truth scene kernel: `CommandBus`, `QueryBus`, registries, event sink, `IdempotencyCache`, `Replay`, `DiagnosticCodes`. References `Design.Contracts`, `Design.Kernel`, `Design.Values`, `Design.Mechanics`, `Design.Electric` and `Design.Making` only. |
| `Design.Core/Commands/` and `Design.Core/Queries/` | One file for each command or query, with its handler ([templates.md](templates.md), section 4). |
| `Design.Core/ShapeSteps/` | One class for each step that makes a shape, and `ShapeStepList`, the one list of them (ADR-0602). |
| `Design.Core/Analysis/` | `CalculationRunner`, the one runner of the long calculations, and `CalculationInputs`, the key of a result (ADR-0605). `Design.Core/Persistence/ResultStore.cs` keeps the results beside the project. |
| `Design.Core/Geometry/` | In-process backends (`InProcessMeshBackend`, `NullGeometryBackend`). |
| `Design.Core/Hosting/` | `HandlerCatalog`, the one list of handlers, and `ParameterBinder` (ADR-0016). |
| `Design.Geometry.Manifold/` | Native geometry backend: `ManifoldGeometryBackend` over the `manifoldc` C API. References only `Design.Contracts`; wired in at a host composition root (ADR-0014). |
| `Design.Kernel/` | The owned kernel of identity (ADR-0057, phase K4a): exact rational planar solids, the predicate `Orient3D`, the subtract by a binary space partition with the provenance of each face, and the B-Rep of a result. `Design.Kernel/RepeatLayout.cs` gives the places of a row of repeated shapes on a flat face and the pieces of each copy between the openings (row B6.1). References no project; `Design.Core` references it for the query `GetFaces` (ADR-0058, phase K4b). |
| `Design.Values/Library/` | The data sheets that come with the app, one JSON file for each (ADR-0604 item 9, ADR-0610 item 7): the materials, an empty sheet, the processes, and the friction of PLA on PLA. `SheetLibrary` reads them, and `GetLibrary` gives them. |
| `Design.Electric/` | The calculation of electricity (ADR-0400): `CircuitSolver`, the voltages and the currents of a circuit (row S5.2), `CircuitLines`, the word of each load and each conductor (row S5.3), and the checks of a fuse, the heat of a wire, a battery and a signal (row S5.4). References `Design.Values` only. |
| `Design.Values/` | The values that the calculation blocks share (ADR-0295, row P0.280): a value with its low and high side, the closed table of units, the decimal text, the words of a state (B2.1), our own sine and cosine (S1.3) and the words of an answer. References no project. |
| `Design.Making/` | How a part is made (ADR-0613, row B7.2): `MadeGap`, the gap between two made parts and its word, `PartError`, how wrong a size can be, and `SurfaceInAir`, the test of a face that hangs in a print. References `Design.Values` only. |
| `Design.Mechanics/` | Our own calculation (ADR-0801, rows S1.1 to S1.3, S2.1 to S2.6, S7.1, S7.2, S8.1 and S8.2): the one form of a force, of a source of force, of a moving body and of the air or the water around it. `Design.Mechanics/Vectors.cs` has the operations on vectors, turns and inertias, and `Design.Mechanics/SymmetricSolver.cs` solves the equations of the joints. `Design.Mechanics/BodyMass.cs` turns, moves and adds the masses and the inertias of bodies; `Design.Core/Queries/ShapeMoments.cs` calculates them from a shape, and `Design.Core/Queries/MeshSolidCheck.cs` refuses a mesh that is not one solid. `Design.Mechanics/Motion/LinkedParts.cs` gives the place of each part that joints link, the effort of each joint and the force in it, and `Design.Mechanics/Motion/MotorAtJoint.cs` adds the rotor and the friction. `Design.Mechanics/Motion/MotionStep.cs` goes from the efforts to the motion, one step at a time, and it cuts the step where a joint turns back, starts or comes to its stop. `Design.Mechanics/Motion/JointLimits.cs` has the friction and the stops of a joint, and `Design.Mechanics/Motion/BoundedPushes.cs` finds which joints hold. `Design.Mechanics/Motion/SettledMotion.cs` makes the step smaller until the numbers settle, or gives the reason why there is no number. `Design.Mechanics/Motion/GearedPushes.cs` does the same work when a motor has a transmission with a loss. `Design.Mechanics/Motors/` has the motors: the row of a data sheet, the line of effort and speed, the transmission, the order that a joint follows, the efforts in time, and the low and the high runs. `Design.Mechanics/Ground/` has the machines on the ground (rows S7.1 and S7.2): `Design.Mechanics/Ground/ContactSolver.cs` finds the pushes of one instant, `Design.Mechanics/Ground/GroundStep.cs` moves machines that no part holds, and `Design.Mechanics/Ground/GroundRun.cs` gives numbers only when they settled. `Design.Mechanics/Bars/Bar.cs` has the laws of a straight bar, and `Design.Mechanics/Bars/Catch.cs` those of the catch of a lid and of a clip. `Design.Mechanics/Solid/` gives the movement of a whole part that is held and pushed, from bricks with 27 nodes (S8.1). `Design.Mechanics/Solid/Loads.cs` takes its supports and its loads, and gives one reason when a question has no answer (S8.2). References `Design.Values` only. |
| `Design.Cli/` | The approved embedded host and the approved test client. `apply` and `query` verbs, JSON in and out, exit codes (ADR-0002, ADR-0019). |
| `Design.Api.Http/` | The HTTP and WebSocket surface as a library: `POST /commands`, `POST /queries`, `GET /events` (WebSocket), `GET /schema/*`. A host mounts it on a document session that it owns, through `Design.Api.Http/DesignSurface.cs`, which also holds the address checks of each host. It references `Design.Core` and `Design.Contracts` only (ADR-0019, TASK-0038). |
| `Design.Api.Http.Server/` | The program `design-api-http`, the approved deployment process. It chooses the geometry backend, composes one session and mounts the surface library (ADR-0019 item 4, TASK-0038). |
| `Design.Tests/` | The verifier of authority: unit tests and the gates. It may reference any `Design.*` project. |
| `Design.Tests/Governance/` | The gates that read the documents ([templates.md](templates.md), section 5). |
| `Client.Core/` | Peer **render** kernel (`Scene`, `Entity`, the orbit `Camera`, the draw list in `Client.Core/Rendering/`, and the intent layer in `Client.Core/Input/`, ADR-0026). Not design truth. Never referenced by, and never references, an `Design.*` project (ADR-0009, ADR-0023). |
| `Client.Vulkan/` | First-party **Vulkan layer**: the core of the device (`GraphicsDevice`, with a window or none), the presentation to a window (`Presenter`, `Swapchain`, the SDL `Window` that owns the surface), the `OffscreenTarget`, the first pipeline (`RenderPipeline`, `RenderPasses`, `MeshVertex`, `GpuBuffer`), and in `Client.Vulkan/Ui/` the renderer of the 2D draw data of the user interface (ADR-0027). Holds the only pin of `Vortice.Vulkan` and `ppy.SDL3-CS` (ADR-0061 item 5). Only a host that draws, `Client.Core.Tests` and `Client.App.Tests` reference it (ADR-0017, ADR-0022, ADR-0025). |
| `Client.Vulkan/Shaders/` | The GLSL source, the SPIR-V and `shaders.lock` of each shader. `node Client.Vulkan/Shaders/compile.js` compiles each one with the Vulkan SDK; run it after each change of a shader (ADR-0022). |
| `Client.Core.Tests/` | The tests of the render side, with no GPU. It may reference `Client.Core` and `Client.Vulkan` only (ADR-0022). |
| `Client.App.Tests/` | The image test of the first demonstration: a Vulkan device with no window draws the cut, and the test compares the picture by structure. It may reference the host `Client.Desktop` and the projects of that host. The pipeline runs it on Ubuntu with lavapipe (ADR-0025). |
| `Client.OpenCv.Tests/` | The verification spike of the vision library (phase V0): OpenCvSharp5 loads on each runner and finds the contour and the edges of a synthetic image. It references no project, and it holds the only pins of OpenCvSharp5 (ADR-0042). |
| `scripts/first-demonstration.js` | Sends the four commands of the first demonstration over HTTP to the desktop: `node scripts/first-demonstration.js [address]` (ADR-0025 items 1 and 7). |
| `Client.Desktop/` | The Vulkan desktop host. Draws through `Client.App` and `Client.Vulkan`, which uses SDL3. It owns a document session and serves the surface library on 127.0.0.1, port 5180 by default, so that an agent works on the document that the person has open (ADR-0019, TASK-0054). It gives the session to the application through `HostedSession` and its document folder through `DesktopDocument` (ADR-0072). Change it only when a task gives that scope. Track R changes it. |
| `Client.App/` | The application of a host that draws: the scene, the user interface and the actions on the session of a document (ADR-0072, TASK-0222). It references `Design.Contracts`, `Design.Core` and the render side only, and no surface, so that a program for Android can reference it. `Client.App/Ui/` holds the present user interface, and `Client.App/Window/` holds the pieces of the new window (ADR-0802): the only files that name the library Dear ImGui (ADR-0027, `UiLibraryGateTests`). Track R changes it. |
| `Client.Android/` | The Android program (ADR-0061, ADR-0072, TASK-0226): an activity of SDL, and a session of its own with no surface that `Client.App` draws. Its runtime identifiers are `android-arm64` and `android-x64`. The solution does not hold it, because the runners of the pipeline have no workload of .NET for Android; build it with `dotnet build Client.Android`. Track R changes it. |

## The old documents

The commit `e4ded768` (v0.641) is the last one that holds the old documents. They left on 2026-12-25 (ADR-0293): the old tasks, the
old codebase reviews, the proposals, the archive, one withdrawn and one superseded decision, the map of the commit ids of 2026-11-26, the ledger before
v0.598, the closed entries of the register and the old rows of the roadmap. If a text names one of these files and the file is not
there, that commit has it. A citation that starts with `e4ded768:` is the name that git takes.

- One file: `git show e4ded768:<path>`.
- A task by its number: `git ls-tree --name-only e4ded768 tasks/ | grep TASK-0508`.
- The list of the reviews: `git ls-tree --name-only e4ded768 docs/reviews/`.
- A word in each old file: `git grep <word> e4ded768 -- tasks docs`.

The commit `c22b41cf` (v0.702) holds what the third review of 2026-12-25 removed (TASK-1218): the ledger from v0.598 to v0.681, the tasks of these
entries, two codebase reviews, one closed entry of the register and the old rows of the roadmap. The same commands open them.

## Docs and process

| Path | Purpose |
|---|---|
| `CLAUDE.md` | Your position: the language, the workflow, the authority diagram, the determinism rules, the stop conditions, the tests, and the rules with no other home. |
| `docs/CHARTER.md` | The purpose, the ten promises, the choices of today and how to decide. Read first if you do not know whether to act (ADR-0288). |
| `docs/fr/charte.md` | The charter in French, as the owner validated it. It wins if the English text differs (ADR-0288). |
| `docs/limits.md` | What the project does not do now, with the reason and the moment to read it again; what the promises do not hold yet; the kernel boundary; the rules of construction; the platforms (ADR-0288). |
| `docs/charter-numbers.md` | The new place of each objective, each anti-objective and each part of the old charter. A citation of an old number stays valid (ADR-0288). |
| `docs/INDEX.md` | This map. |
| `README.md` | The first page of the repository, in French and in English: what the project is, a picture, and how to run the program. |
| `docs/fr/ce-que-l-app-sait-faire.md` | In French, for the owner: what the program can do today, in the window, through an agent or not at all (TASK-0637). |
| `docs/fr/ou-on-en-est.md` | In French, for the owner: the present stage, the decisions, what waits for the owner and the known faults (TASK-0637). |
| `docs/fr/choix-faits-sans-toi.md` | In French, for the owner: each choice that an agent made in his place during the run, and how to take it back (ADR-0289, TASK-0640). |
| `docs/design/order.md` | The order of work after the go of the owner: the rows, the four lanes, the shared files, the stops and the rules of the run. `docs/design/lane/render.js` writes it. Do not change it by hand (ADR-0289). |
| `docs/design/README.md` | The first page of the plan: what to read, in which order, and which text wins when two differ. |
| `docs/design/plan.md` | In French, for the owner: the whole plan in stages, what the app says and what it refuses to say. |
| `docs/design/pages/` and `docs/design/five/` | In French, for the owner: one page for each subject of the plan. The text files of `docs/design/five/` hold the values with their sources. |
| `docs/design/annex.md` | The answers of the owner, the first milestones, and the table of what is absent. |
| `docs/design/registry.md` | The names of the plan: the projects, the commands, the records, the codes, the units. Read it before you give a name. |
| `docs/design/objects.md` | The five objects of the plan: their sizes, their right answers and their planted faults. |
| `docs/design/screens.md` | The window of the plan: each place, gesture, card, text and colour. |
| `docs/design/sheets/` | One sheet for each subject: the method, the formulas, the cases and the planted faults. A row of the order names its sheet. |
| `docs/design/mock-up/index.html` and `docs/design/drawings/` | The accepted mock-up of the window, which opens in a browser, and the pictures of the screens that it does not draw. |
| `docs/design/notes/` | Rules of the plan that somebody tried in the engine, with their result. |
| `docs/design/review-2026-12-24.md` | The review of the plan by nine readers: each finding with its state. |
| `docs/design/lane/` | The data of `docs/design/order.md`: the rows of each lane, the parked rows, the template, `docs/design/lane/check.js`, which plays the four lanes, `docs/design/lane/done.json`, which holds the rows that are Done, and `docs/design/lane/parked-rows.json`, which holds the rows that wait. Only `eng/lane/lane.js` changes the last two. |
| `docs/images/window.png` | The picture of `README.md`, from `Client.App.Tests/MixImageTests.cs`. |
| `Client.Core/Documentation/Architecture.md` and `Client.Desktop/Documentation/Architecture.md` | What belongs in the render kernel and in the desktop host, and what does not. |
| `Client.Desktop/Documentation/Running.md` | How to build and start the desktop, its options and its exit codes. |
| `.ignore` | The folders that a search with ripgrep does not read: the review and the tasks. A search that names one of these folders reads it (TASK-0637). |
| `docs/templates.md` | The forms for an ADR, a task, a commit and a codebase review; the code conventions; the gate table; the rule for rules. |
| `docs/register.md` | Known problems, questions, accepted compromises and temporary mechanisms. Each entry has a date and a time limit. |
| `docs/glossary.md` | The approved terms. Each term has one line and a pointer to its source. |
| `docs/diagnostics.md` | The diagnostic code registry. A code is never removed and never changes meaning. |
| `docs/roadmap.md` | The tracks and the phases. The menu, not the ledger. Read it to find the next task. |
| `docs/CURRENT-STATE.md` | What is built today. The authority for "does X exist". |
| `docs/android-test-sheet.md` | The test of the owner on the reference phone: build, install, the steps and a table of results (ADR-0061, ADR-0073, TASK-0227). The row R14e closes after it. |
| `docs/demo-stl-test-sheet.md` | The run of the owner for the demonstration "Open the same STL on desktop and Android": setup, six steps, ten criteria and an observation sheet for the S23 (ADR-0083, TASK-0266). The rows P9c to P9e close after it. |
| `docs/guides/r45-the-shelf-with-the-agent.md` | The run of the owner for R45: the four examples of the review of the owner on the PC in the window, with a real agent, the words to type, the conditions to pass and a table of results (ADR-0247, TASK-0560). The row R45 closed at v0.547 (TASK-0563). |
| `docs/guides/agent-loop.md` | The guide for an agent on the HTTP surface: the loop read, measure, propose and check, with the bookcase of K10a as its example, the refusals and the limits (ADR-0157 item 13, TASK-0439). `Design.Tests/Guides/AgentGuideExamplesTests.cs` sends each example of the guide to a host. |
| `docs/adr/` | Architectural decisions, the *why*. Start at [adr/README.md](adr/README.md); read only the ones that `governed-by` names. |
| `docs/reviews/` | The last review of the code. A review is a record and not the authority. A task, a register entry or an ADR closes a finding; an edit to the review does not. |
| `tasks/` | Sized work units: the tasks since the last review, and the older ones that an open row names. Read only the task that you advance. |
| `.github/workflows/ci.yml` | Five jobs: the gate (build, test and two smoke tests on three operating systems), the comparison of the determinism hashes, the build of the APK, the Android emulator, and the write-set gate. It runs on `main` and on a branch whose name starts with "ci/" (ADR-0290). |
| `.github/PULL_REQUEST_TEMPLATE.md` and `.github/CODEOWNERS` | The pull request form, and the owner of each surface. |
| `eng/write-set-cutoff.txt` | The commit after which the write-set gate applies. |
| `eng/write-set-check/` | The judge of the write set of each commit. The pipeline builds it from `main`, and a person runs it with `--staged` before a commit (TASK-0053). With `--gate-sources` it tells the pipeline whether the gates come from `main` or from the judged commit (TASK-0066). `eng/write-set-check/Judge.cs` holds the rules, and `eng/write-set-check/TaskFiles.cs` reads the task files for the judge and for the gates. |
| `eng/lane/lane.js` | The tool of the lanes: it takes a lane with a lock in the common git folder, says if the lane is still yours, prints the next free row, and tells a scheduled task if a session is necessary (ADR-0289). `LaneToolTests` runs it. |
| `eng/lane/close.js` | Writes the closing lines of a row in all its documents, and gives the next free version. `CloseToolTests` holds it. |
| `eng/lane/store.js` | The files of the locks: one program at a time, and a write that no reader sees in part (ADR-0289). |
| `eng/judges/judges.json` | The pins of the three programs that check our numbers: MuJoCo, CalculiX and KiCad, each with its address, its size and its checksum (ADR-0600). |
| `eng/judges/get.js` | Downloads one of these programs to the folder of the setting `ENGINE_JUDGE_TOOLS`, checks it and unpacks it. A person runs it with `node eng/judges/get.js mujoco` (ADR-0600). |
| `eng/judges/check.js` | Says which of these programs is on the PC, with the pinned download, the pinned program and the pinned version. It uses no network (ADR-0600). |
| `eng/judges/cases/` | The cases of the programs that check our numbers. `eng/judges/cases/get-and-check.js` holds those of the download and the check, and `JudgeToolTests` runs them (ADR-0600). |
| `eng/quick-check/quick-check.js` | The quick check of the PC before a merge: it builds, then it runs the gates and the tests that the change touches at the same time (ADR-0290). `--plan` prints the choice, and `--all` runs each test. `QuickCheckTests` holds it. |
| `eng/quick-check/plan.js` | The choice of the tests from the changed files and from the references of the projects (ADR-0290). |
| `eng/quick-check/readers.txt` | The tests that read files of the repository as text, each with these files. The quick check runs one when such a file changes (ADR-0290). |
| `eng/quick-check/slow-tests.txt` | The few slow tests that have no small form, each with the files that it proves. The quick check runs one only when the change touches these files (ADR-0290). |
| `eng/windows-folder/make-windows-folder.js` | The command that makes the folder that starts the desktop with a double click on Windows x64, with no .NET and no console. It downloads nothing (P0.276). |
| `eng/windows-folder/check-windows-folder.js` | The check of that folder: no 32-bit file, no console, no need of an installed .NET, no absent file, and a shortcut that a copy keeps. `WindowsFolderTests` holds it. |
| `eng/repo-gates/` | The program that runs each gate class that reads only files of the repository. The pipeline builds it from `main` and runs it on the judged checkout, and a person runs it with `--root .` before a commit (TASK-0064). The gate files stay under `Design.Tests/`, which also runs them as tests. |
| `eng/bookcase-compare/` | The program that compares the builder of the bookcase of K10a with the document file of the owner, which is not in the repository. The owner runs it with `dotnet run --project eng/bookcase-compare [-- <file.3de>]`; the pipeline builds it and does not run it (TASK-0431, finding T186). |
| `eng/long-cases/` | The program that runs the long cases of our own calculation on the PC, before the merge of their row and at each stop. It prints the time, the memory and the commit. Run `dotnet run -c Release --project eng/long-cases` (ADR-0402). |
| `eng/mujoco-judge/` | The program that asks the outside judge MuJoCo for the motions of `eng/judges/cases/motion/`, on the PC only. It writes `eng/judges/cases/motion/results.json`, and a test compares our code with it. With no judge, or with another version, it says "not run" and gives the exit code 3. Run `dotnet run -c Release --project eng/mujoco-judge -- run`. The word `times` in place of `run` measures the speed (S2.7, ADR-0600). |
| `eng/scenario-run/` | The program that builds one fixture of the scenario harness (the bookcase, its modules, the lamp, the SIXpack or one of the three lids) and prints each criterion with "pass" or "FAIL". The owner runs it with `dotnet run --project eng/scenario-run -- <scenario> [--robot-files <folder>]`; the pipeline builds it and does not run it (TASK-0557, ADR-0244). |
| `Design.Tests/Scenarios/` | The scenario harness: the kinds of criteria, the fixtures and the report that `eng/scenario-run` compiles (ADR-0244). |
| `testdata/projects/` | Projects that the program of v0.622 wrote, each with the design that it read. `Design.Tests/Persistence/OldProjectTests.cs` opens each one at each test (TASK-0800). |
| `Design.Tests/Data/Cases/` | The expected answers of block B2: the units, the bad data sheets with their texts, and the thin wall. Two agents calculated them from the plan. The rows B2.1 and B2.4 read them and must not change them (B2.0, TASK-0649). |
| `Design.Tests/Fits/Cases/` | The expected answers of block B1: the table of ranges read in the standard, the ten lids, hole and shaft, the pairs that answer "not verified", and the thin wall at a sharp hollow. The rows B1.1 to B1.4 read them and must not change them (B1.0, TASK-0658). |
| `Design.Tests/Rounds/Cases/` | The expected answers of milestone 3: chamfers, rounds, corners, edits and refusals. The rows B3.1 to B3.5 read them and must not change them (B3.0, TASK-0650). |
| `Design.Tests/Hollow/Cases/` | The expected answers of milestone 4: hollow bodies, changes, walls and refusals. The rows B4.1 to B4.4 read them and must not change them (B4.0, TASK-0651). |
| `Design.Tests/Making/Cases/` | The expected answers of "ready to make": layers, gaps with the making, the plate, surfaces in the air, the catch, thin parts and the numbers of the project files. One file for each case, with its formula. The rows of block B7, and B8.4, read them and must not change them (B7.0, TASK-1215). |
| `Design.Tests/FreeForm/Cases/` | The expected answers of "pull the shape" without its fine work: limit places, levels, pulls, exact zones, walls, the file of exchange, balls, rings, arms and loops. One file for each case. The rows of block B9 read them and must not change them (B9.0, TASK-1220). |
| `Design.Tests/Objects/Cases/` | Box 1, the hinge box and a thick bar: their steps, functions, right answers and planted faults, calculated by two agents. No row changes these answers. `Design.Tests/Objects/Cases/today.json` holds the words of the program of today, and the rows of block B5 change it when they change a word (B5.0, TASK-1213). |
| `Design.Tests/Electric/Cases/` | The expected answers of the electric calculation: networks, motors, fuses, heat of a wire, box, path of a wire and wiring picture. One file for each case, with its formula. The rows S5.2 to S5.16, S6.2, S6.3 and S6.5 read them and must not change them (S5.0, TASK-1611; S6.0, TASK-1602). |
| `Design.Tests/Queries/PlantedFaults/` | The bad objects that had a false word in the five print checks (P0.275, TASK-0801). `BadObjectsTests` holds their right word (ADR-0305), and `RightWordJudgeTests` compares each rule with a second method. The trait `KnownFalseRefusal` marks a wrong word of today, with the row that corrects it. |
| `Design.Tests/Mechanics/Cases/` | The expected answers of the own motion (`MOT-`), the bars and the catch (`STR-`), the air (`AIR-`) and their data sheets (`DAT-`). One file for each case, with its formula and its planted errors. The rows S1.2 to S4.4, B5.4 and B5.10 read them and must not change them (S1.0, TASK-1610). |
| `Design.Tests/Mechanics/Cases/Ground/` | The expected answers of the ground, the shocks and the walk (`GND-`), and of the friction of a pair of surfaces (`DAT-113`). The rows S7.1 to S7.15 read them and must not change them (S7.0, TASK-0808). |
| `Design.Tests/Mechanics/Cases/Solid/` | The expected answers of the strength of a whole part (`SOL-`, cases 23 to 39 and 41) and of the clamp. Each answer says if it is a formula, a published value, a calculation with no outside judge yet, or a rule. The rows S8.1 to S8.14 read them and must not change them (S8.0, TASK-0812). |
| `testdata/projects/README.md` | What each of these projects holds, and how to write them again. |
| `eng/step-reader/` | The check that reads each STEP file of `StepSampleFilesTests` with Open CASCADE Technology (the npm package `occt-import-js`, pinned in `eng/step-reader/package-lock.json`) and compares its solids, faces and volume with the list. The step "Read the STEP files with Open CASCADE" of the pipeline runs it (ADR-0273, TASK-0592). |
| `eng/report-failed-tests.js` | Writes the name and the message of each failed test as a public annotation when the step "Test" of the pipeline fails (TASK-0045). |
| `eng/manifold-native/` | The packaging project for the native Manifold payload. |
| `eng/manifold-native/README.md` | How to build and to pack the native Manifold payload. |
| `eng/android/check-apk.sh` | The check of the APK of the phone: the ABIs `arm64-v8a` and `x86_64` only, and the native libraries of SDL, cimgui and Manifold with the checksums of `THIRD-PARTY-NOTICES.md`, and the assemblies of the program (TASK-0229). The job "Build the APK of the phone" runs it (TASK-0228). |
| `eng/android/smoke-emulator.sh` | The smoke test of the APK on the x86-64 emulator: it installs and starts the program and reads the log of Android for the lines of `PhoneHost`. The job "Start the APK on the emulator" runs it (TASK-0229). |
| `eng/android/picker-loop.sh` | It repeats the start, the picker and Back on a phone or an emulator, and says for each run if a new engine came or the same engine drew on (P0.283). |
| `eng/manifold-native/manifold-ref.txt` | The pin of the native build: the Manifold reference and the package version. A push that changes it starts `.github/workflows/build-manifold-native.yml`, which pushes the package to the branch native-package/<version> (TASK-0048). |
| `nuget/` | The local package feed for the native payload: Manifold 3.5.2.2 and the native cimgui of Android 1.91.6.2 (register entry R-0007, TASK-0226). `THIRD-PARTY-NOTICES.md` gives the checksum of each file. |
| `THIRD-PARTY-NOTICES.md` | Each third-party component, its licence and its checksum. `NativePackageGateTests` reads the checksums. |
