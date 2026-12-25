# Roadmap

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

This document holds each track and each phase. A phase here is a candidate. When you select a phase,
it becomes a task in `tasks/`. The `status` field in the task file is the authority for the question
"did this phase ship". This document is the menu. It is not the ledger.

When a phase ships, add its line to "Shipped". Give the version and the task identifier. A phase
that is not in "Shipped" is pending.

`docs/CHARTER.md`, section "How to decide", says how a request enters this document: a clear order of the owner is
sufficient. An idea of an agent stays one line until the owner agrees.

## Shipped

- P0 — Engine Runtime spine. v0.1, TASK-0001.
- P1 — Engine.Cli scaffold. v0.2, TASK-0002.
- P2 — Diagnostics registry CI gate. v0.3, TASK-0003.
- P3 — `3DEngine.Core` peer render kernel (ADR-0009). v0.4, TASK-0004.
- P4 — Replay determinism CI gate. v0.5, TASK-0005.
- P5 — Workflow gates. v0.6, TASK-0006.
- P6.1 — Engine.Api.Http scaffold. v0.7, TASK-0007.
- P6.2 — Idempotency cache. v0.8, TASK-0008.
- P6.4 — Schema endpoints. v0.9, TASK-0009.
- P6.3 — WebSocket event stream and reconnect (ADRs 0010 and 0011). v0.10, TASK-0010.
- P7a — First geometry slice, `CreateBox` (ADRs 0012 and 0013). v0.11, TASK-0011.
- P7b — Manifold backend (ADR-0014). v0.14, TASK-0012.
- P7c — Translate and Subtract (ADR-0012 Amendment 1). v0.15, TASK-0013.
- P0.1 — A released SDK pin. v0.16, TASK-0014.
- P0.2 — The charter and each operational rule. v0.17, TASK-0015.
- P0.3 — Handler-declared construction. One handler catalog. v0.18, TASK-0016, ADR-0016.
- P0.4 — Each governance rule becomes mechanical. Four gates. v0.19, TASK-0017.
- P0.5 — The unmerged branch is salvaged. Each identifier names one thing. v0.20, TASK-0018.
- P0.8 — Three governance corrections. One status set, one limit, one false statement. v0.21, TASK-0021.
- P0.7 — The write set of a task becomes mechanical. v0.22, TASK-0022.
- P0.9 — The repository is clean. The gate runs on each push. v0.23, TASK-0023.
- P0.6 — The gate passes on Windows, Linux and macOS. v0.24, TASK-0020.
- P0.10 — A licence notice and a verified checksum for the native payload. v0.25, TASK-0024.
- P0.11 — Each open question is decided. Two entries remain open. v0.26, TASK-0025.
- P0.12 — The write-set gate runs in the pipeline and its forbid rule is correct. v0.27, TASK-0026. Track 0 is complete.
- R1 — The Vulkan code is first-party and uses Vortice.Vulkan 3.2.3. v0.28, TASK-0027, ADR-0017.
- P0.13 — One serial boundary for commands, queries and snapshots. v0.39, TASK-0034.
- P0.14 — The version counts applied commands, and a replay rebuilds it. v0.43, TASK-0035, ADR-0020.
- P0.15 — A host refuses to start without the native backend. v0.44, TASK-0036.
- P0.16 — An operation consumes its operands, and the Document holds the live bodies only. v0.49, TASK-0037, ADR-0021.
- P0.17 — The judge of the write set runs from a build of main. v0.51 and v0.52, TASK-0053.
- P0.18 — The judge and the contract gate close the holes of the fifth review. v0.54, TASK-0057.
- P0.19 — The guards close the gaps of the fifth review. v0.56, TASK-0058.
- P0.20 — The surface is a library, and `engine-api-http` is its program. v0.57, TASK-0038, ADR-0019.
- P0.21 — The desktop host owns a session and serves the surface. v0.58, TASK-0054, ADR-0019.
- P0.23 — The judge judges each change of a merge, and its tests hold each rule. v0.61, TASK-0061.
- P0.24 — The hosts refuse each bracket form, stop well, and own their session. v0.62, TASK-0062.
- P0.25 — The gates that read the repository run from a build of main. v0.63, TASK-0064.
- R2 — A mesh leaves the geometry backend through the query `GetTessellation`. v0.64, TASK-0028, ADR-0018.
- P0.26 — The checks from main take no input of the build from the judged checkout. v0.67, TASK-0066.
- R3 — The desktop draws an indexed mesh through the first pipeline. v0.68, TASK-0069, ADR-0022.
- R4 — An orbit camera, reversed depth, and a draw list over the scene graph. v0.69, TASK-0070, ADR-0023.
- R5 — The desktop draws each live body of its session, from the events and GetTessellation. v0.70, TASK-0071, ADR-0024.
- P0.28 — No file outside the gate files can empty the step "Test", and the gates see what MSBuild evaluates. v0.73, TASK-0073.
- R6 — A person observes the cut of the first demonstration, and an image test with no window holds it. v0.74, TASK-0076, ADR-0025. The first objective is complete.
- P0.29 — The subscription reports and isolates its failures, and the renderer survives a resize, an old device and a bad camera. v0.75, TASK-0074.
- P0.27 — The hosts stop within a short limit, give a code for each failure of the start, and write compact JSON. v0.76, TASK-0067.
- P0.30 — No file outside the gate files can empty a test project, and the gates read MSBuild names as MSBuild does. v0.79, TASK-0078.
- P0.22 — `/schema/events` gives the payload fields of each event kind. v0.80, TASK-0055.
- P0.33 — A codebase review follows the product milestones. v0.81, TASK-0083.
- P0.32 — The desktop uses a binding with SDL 3.2 or later. v0.82, TASK-0081.
- R7 — Touch, mouse and keyboard give the same intents, and a parity test holds it. v0.83, TASK-0082, ADR-0026.
- P0.31 — A stop waits for a running command, and the present path is checked for hazards. v0.85, TASK-0079.
- R7b — Text and panels: Dear ImGui through ImGui.NET, drawn by a first-party renderer. v0.86, TASK-0084, ADR-0027.
- R8a — A body has a name and a visibility that commands change. v0.87, TASK-0085, ADR-0028.
- R8b — The desktop selects, hides, shows and renames a body, and the camera stays where it is. v0.88, TASK-0086, ADR-0029.
- P0.34 — No file outside the gate files can replace the test framework of a test project. v0.90, TASK-0088.
- P8a — The document file in the engine and the server. v0.91, TASK-0091, ADR-0015.
- P8f — The document file in the desktop and for an agent. v0.92, TASK-0092, ADR-0030.
- P0.36 — A name is a JSON string of well-formed text, the server disposes at each stop, and the desktop ends a text field at a click on the scene. v0.93, TASK-0090.
- P0.35 — The gates bind the names that the compiler and MSBuild bind, and the archive and the review counter check their links. v0.94, TASK-0089.
- P8c — Undo and redo as commands of the log, with one history for the document. v0.95, TASK-0093, ADR-0031.
- R10 — A numeric pad and an expression evaluator for a new box and a move, and the keys of undo and redo. v0.96, TASK-0094, ADR-0032.
- P0.37 — An open applies each entry of the document file one time. v0.98, TASK-0096.
- P0.38 — The test framework gate reads what MSBuild compiles into a test project. v0.99, TASK-0097.
- K2a — The engine holds a sketch of points, lines and five constraints, and the desktop draws it. v0.100, TASK-0100, ADR-0033.
- K2b — The desktop draws a sketch of lines and adds its constraints, by touch and by mouse. v0.101, TASK-0101, ADR-0034.
- P0.40 — The document file keeps each complete line and each held file, and the pad applies to the current selection. v0.102, TASK-0099.
- K3a — The engine solves the five constraints of a sketch with `+ - * / sqrt` only, and the desktop shows if a sketch is solved. v0.103, TASK-0102, ADR-0035.
- P0.39 — The gates read the names, the packages and the assemblies that the build binds, and the review counter reads each heading. v0.104, TASK-0098.
- K0a — The engine extrudes the closed profile of a solved sketch over Manifold, and the desktop extrudes the active sketch. v0.105, TASK-0103, ADR-0036.
- P0.41 — The test framework gate reads the output path and each MSBuild file of a test project. v0.107, TASK-0105.
- K0b — An edit of a sketch rebuilds each live extrude of it under its handle and a new geometry key, and a broken profile gives a fault. v0.108, TASK-0108, ADR-0037.
- K0c — The desktop draws the rebuilt solid of an extrude and shows the fault of a body. The milestone "CAD on one part" is complete. v0.109, TASK-0109.
- P0.42 — The sketch refuses an identifier that it holds, and the pads of the sketch follow the state that they act on. v0.110, TASK-0106.
- P0.43 — The gates read the target name, the root folders and each text file, and a host test waits for its file. v0.111, TASK-0107.
- K2c — The engine solves pointOn, midpoint, parallel, perpendicular, equal, symmetric and angle. v0.112, TASK-0110.
- P0.44 — No MSBuild element gives a client the assembly name of another project. v0.114, TASK-0112.
- P0.46 — The native wrapper frees each buffer with its allocator, and the binder and the endpoint read numbers and versions as the schema says. v0.115, TASK-0115.
- K0d — An edit of a sketch rebuilds each translate and subtract that descends from its extrude. v0.116, TASK-0116.
- K2d — The engine holds the circle and the arc of a sketch, and solves tangent, radius, pointOn and equal on them. v0.117, TASK-0117.
- P0.45 — The sketch keeps read-only lists and refuses each identifier that the log holds, and the gates read the forms of the thirteenth review. v0.118, TASK-0114.
- R9 — The desktop moves the selected body with a translate gizmo. v0.119, TASK-0113.
- P0.47 — The pads of the sketch follow their values, and the desktop meshes each body one time for each frame. v0.120, TASK-0118.
- P8e — The numeric pad shows the length unit of the document. v0.121, TASK-0119.
- P0.48 — A solve keeps each radius of a circle positive. v0.123, TASK-0121.
- K2e — The desktop draws and adds circles and arcs, and the panel offers the constraints of K2d on a curve. v0.124, TASK-0122.
- P0.49 — The engine, the surface and the gates close the forms of the fourteenth review. v0.125, TASK-0123.
- P0.50 — The gizmo stays in front of the eye, and the overlay keeps each visible part of a line. v0.126, TASK-0124.
- K2f — The window of the sketch offers the constraints of K2c on lines. v0.127, TASK-0125.
- K2g — The selection holds three items, and the window of the sketch offers Symmetric. v0.128, TASK-0127.
- K3 — The constraint solver holds the fourteen kinds of ADR-0033 item 3. Closed at v0.129, from TASK-0102, TASK-0110 and TASK-0117.
- K0e — An extrude takes a profile of lines and arcs, or one circle. v0.130, TASK-0126, ADR-0040.
- P0.51 — A radius at the noise level does not solve, and the check of the tasks binds the real gate files. v0.132, TASK-0130.
- R11a — A tap of the sketch snaps to a midpoint, a line, a curve or the grid. v0.133, TASK-0131, ADR-0041.
- P0.52 — The engine, the surface and the gates close the forms of the fifteenth review. v0.134, TASK-0132.
- P0.53 — The pad of an angle takes degrees, and the tools and the window follow the review. v0.135, TASK-0133.
- P0.54 — The log of the Document is read-only, a cancelled replay is a cancellation, and a query of a lost body gives an error. v0.136, TASK-0135.
- P0.55 — An exception of a handler in a replay is a divergence, and a replay needs a backend. v0.137, TASK-0136.
- P0.56 — The command line checks a name before the backend, and the comments of the replay are true. v0.138, TASK-0137.
- P0.57 — The reason of a native library that does not load separates a missing file from a platform with no payload. v0.139, TASK-0138.
- P0.58 — The schema of the backend is in the list of the surface, and it gives the identity of the backend. v0.140, TASK-0139.
- P0.59 — A sink of events does not throw, and a test holds each sink to it. v0.141, TASK-0140.
- R11b — The overlay marks the point that a tap under the mouse or a finger would take. v0.143, TASK-0134, ADR-0041.
- P0.60 — The open follows the replay, the adds follow the solver, and the comments of the cache are true. v0.144, TASK-0142.
- P0.61 — The gates read disabled text, the routes of the test host, each sink, and the next forms of the fifteenth review. v0.145, TASK-0143.
- P0.62 — An arc ends within a pixel of its start, and Escape cancels a press on a handle before the slop. v0.146, TASK-0144.
- V0 — The vision library loads and finds a contour on the three platforms of the pipeline. v0.147, TASK-0145, ADR-0042.
- V1b — The engine keeps each asset under the SHA-256 of its bytes, in one store of the account. v0.148, TASK-0147, ADR-0044.
- V1a — The scene draws an image on a quad with the depth of the bodies. v0.149, TASK-0146, ADR-0043.
- V1 — A content-addressed asset store and a textured quad. Closed at v0.149, from TASK-0146 and TASK-0147.
- V2a — The Document holds an image on a datum, and a command calibrates it to real units. v0.151, TASK-0152, ADR-0045.
- V2b — The desktop places a PNG file on a datum, draws it, and calibrates it with two taps. v0.152, TASK-0153, ADR-0046.
- V2 — An image on a datum, calibrated to real units. Closed at v0.152, from TASK-0152 and TASK-0153.
- P0.63 — The store of the assets gives a code for each error and repairs a damaged file, and an arc follows the solver. v0.153, TASK-0149.
- P0.64 — The pin rules read each imported file, the sink gate reads the desktop, and the next forms of the sixteenth review fail. v0.154, TASK-0150.
- P0.65 — A cancelled press gives nothing, and the mark of the snap is where the point goes and only while a finger is down. v0.155, TASK-0151.
- P0.66 — The lag test of the events fills the queue of the subscriber with a count and no timing. v0.156, TASK-0154.
- V3 — A contour proposal of a placed image becomes an editable sketch. v0.157, TASK-0155, ADR-0047.
- P0.67 — Each runner hashes a native replay with geometry and solved sketches, and a last job compares the hashes. v0.158, TASK-0156.
- P8g — The live bodies leave the engine as one binary STL file, from the surface, the command line and the desktop. v0.159, TASK-0157, ADR-0048.
- P0.68 — The PNG reader refuses each error of the decompressor, so an image cannot stop the desktop. v0.161, TASK-0159.
- K0f — A command changes the distance of a live extrude, and the extrude and its chain rebuild. v0.162, TASK-0163, ADR-0049.
- P0.69 — The export reads the document file only, the store takes parallel puts, and each edge of the export and the calibration gives a code. v0.163, TASK-0160.
- P0.70 — The comparison refuses an empty hash, the pin rules read a global reference, and the next forms of the seventeenth review fail. v0.164, TASK-0161.
- P0.71 — A proposal gives a simple polygon, the taps of a calibration reach it, and the image actions follow their refusals. v0.165, TASK-0162.
- K1 — The profile of a sketch uses exact predicates: a rounded filter and an exact path with integers. v0.166, TASK-0164, ADR-0050.
- R11c — A tap of the sketch snaps to the intersection of two lines, of a line and a curve, or of two curves. v0.167, TASK-0165, ADR-0041.
- R11 — The snaps of the sketch. Closed at v0.167, from TASK-0131, TASK-0134 and TASK-0165; the escalated selection moves to R12.
- K0g — A datum on a face of an extrude or a box, a sketch on it, and the rebuild of each datum after an edit. v0.168, TASK-0166, ADR-0051.
- K0h — The edges and the vertices of an extrude and a box as references in a sketch. v0.170, TASK-0167, ADR-0052.
- P0.72 — A datum and a reference refuse a value that is not finite, and warn on a new fault only. v0.171, TASK-0169.
- P0.73 — The mark of the snap hides during a calibration, the snap of a large sketch fits in a frame, and the next forms of three gates fail. v0.172, TASK-0170.
- K0i — A tap on a face starts a sketch on a datum of it, and the desktop draws a sketch on a datum of the Document. v0.173, TASK-0171, ADR-0053.
- K0 — A feature graph over Manifold with deferred-query references. Closed at v0.173, from K0a to K0i in this list.
- P0.74 — A put of an asset waits for a name that another program holds, and does not replace a name that it cannot read. v0.174, TASK-0172.
- P8d1 — The ordered feature list is a fold of the log that the engine reads, and `GetFeatures` gives each feature with its inputs and its state. v0.175, TASK-0173, ADR-0054.
- P8d2 — One regeneration evaluates the features again after an edit, and each step whose inputs did not change keeps its solid. v0.176, TASK-0174, ADR-0055.
- P8d — The three layers: the log, the ordered feature list and the regeneration. Closed at v0.176, with P8d1 and P8d2 in this list.
- P0.75 — The walk of the planes repeats until no reference solves a sketch again, and an edit of a sketch takes the record of the walk. v0.178, TASK-0176.
- R13 — The desktop shows the dimensions of the overall box and of a selected body, with a toggle in the panel. v0.179, TASK-0178, ADR-0056.
- P0.77 — The far plane of the camera of the desktop follows the box of the visible bodies. v0.180, TASK-0179.
- P0.76 — A sketch on a face looks from the side of the eye, the arm of a face ends with a new sketch, a datum on a short side has unit axes, and the next forms of three gates fail. v0.181, TASK-0177.
- P0.78 — The far plane holds each visible body from the eye, and the dimension overlay keeps its labels apart and inside the window, follows a drag and reads the boxes once for each change. v0.183, TASK-0181.
- P0.79 — A datum on a diagonal subnormal side has unit axes, the walk of the planes gives its sketches in the order of the log, and the next forms of three gates fail. v0.184, TASK-0182.
- K4a — The owned kernel subtracts planar solids exactly, and each face of the result keeps its provenance. v0.185, TASK-0183, ADR-0057.
- K4b — The engine reads the owned kernel, and GetFaces gives the faces of a body with their names. v0.186, TASK-0184, ADR-0058.
- K4c — A datum on a face that a cut removed gets a fault, and a datum on the wall of a hole faces into the hole. v0.187, TASK-0185, ADR-0059.
- K4 — Planar faces with a boolean, and the provenance of each face inside the owned kernel. Closed at v0.187, with K4a to K4c in this list.
- P0.80 — A gate fails when an open task plans an ADR number that another ADR file or another open task has. v0.188, TASK-0187.
- P8h — Each number parameter of a command declares its unit kind in the schema. v0.189, TASK-0186, ADR-0060.
- P0.81 — A press and a release of the mouse take the place of the cursor, not the last place of a motion. v0.190, TASK-0188.
- P0.82 — A document whose log holds a datum on a face that a cut removed opens again. v0.192, TASK-0190.
- R14a — Android is a platform of the charter, with ADR-0061 and the rows of R14. v0.193, TASK-0193, ADR-0061.
- P0.83 — A press of a hand keeps its place, the far plane holds the images, and a drag queries no size in each frame. v0.194, TASK-0191.
- P0.84 — The kept solids belong to one Document, the faces of the kernel keep their holes, and the next forms of five gates fail. v0.195, TASK-0192.
- R14b — The host owns the document session, the surface mounts on it as an option, and an open stays in the same process. v0.196, TASK-0194, ADR-0061.
- R14c — ppy.SDL3-CS replaces Alimer.Bindings.SDL on the desktop, with no change of behaviour. v0.197, TASK-0195, ADR-0061.
- K6a — The live bodies leave the engine as one STEP file of their planar faces. v0.198, TASK-0200, ADR-0070.
- P0.87 — An export of the command line refuses a file that is its own document file. v0.200, TASK-0220.
- K6b — A void inside a body leaves the engine as a BREP_WITH_VOIDS. v0.201, TASK-0201, ADR-0070.
- P8b1 — A document is a part or an assembly of references to parts at a fixed version. v0.202, TASK-0202, ADR-0071.
- R14d — The native builds of Manifold and cimgui for android-arm64 and android-x64 run on GitHub Actions. v0.203, TASK-0196, ADR-0061.
- P0.85 — Each hole of a face has its owner, the STEP export refuses what a strict reader refuses, and the session of the desktop holds an open. v0.204, TASK-0197.
- P0.88 — An export of the command line resolves a link of each folder of its paths. v0.205, TASK-0221.
- P0.86 — The window keeps no input between sessions, the hook has the cases of one axis, and the next forms of three gates fail. v0.206, TASK-0198.
- R14e1 — The drawing code of the desktop becomes a library that an Android program can reference. v0.207, TASK-0222, ADR-0072.
- Review — The codebase review of 2026-11-06 (b). v0.208, TASK-0223.
- R14e2 — The Android program builds an APK that draws a document of its own session. v0.209, TASK-0226, ADR-0072.
- P0.89 — A void on the plane of a distant face is written, a replay and an export know an assembly, and two gates read the transitive form. v0.210, TASK-0224.
- P0.90 — The start again keeps an unsaved document, a window that does not open gives a code, and the flush holds its place. v0.211, TASK-0225.
- R14e3 — A person cuts a body in the panel, and the phone keeps its document through the background. v0.212, TASK-0227, ADR-0073.
- R14f1 — The pipeline builds the APK of the phone at each push. v0.213, TASK-0228.
- R14f2 — The APK holds its assemblies, and the pipeline starts it on the emulator up to its first frame. v0.214, TASK-0229, ADR-0072.
- Review — The codebase review of 2026-11-06 (c). v0.215, TASK-0230.
- R14f3 — The pipeline compares the determinism hash of the phone with the hashes of the desktop runners. v0.216, TASK-0233, ADR-0074.
- P0.91 — The review gate counts each product phase, and the export, the host and three checks hold their next forms. v0.217, TASK-0231.
- P0.92 — The start again sees the commands of the stop, and the panel and the phone hold their next forms. v0.218, TASK-0232, ADR-0073.
- R15 — The user interface of the desktop is one partial file for each region. v0.219, TASK-0234.
- P0.93 — The smoke test of the emulator gives the cause of a start that fails. v0.220, TASK-0235.
- R12a — A second tap on the selected body selects the face under the point. v0.221, TASK-0236, ADR-0075.
- P0.94 — The key Escape goes back from the face, and the button "Sketch on face" ends the arm of Face. v0.222, TASK-0237.
- K5a — A command CreateCylinder makes a cylinder of 64 plane facets, with three face names. v0.223, TASK-0238, ADR-0076.
- P0.95 — The smoke test of the emulator gives the exception of the program as public annotations. v0.224, TASK-0239.
- Review — The codebase review of 2026-11-06 (d). v0.225, TASK-0240.
- P0.96 — A save to a new name keeps a handle on the document at each moment. v0.226, TASK-0241.
- K5b — A list "New" of the panel of the desktop and of the phone makes a box or a cylinder. v0.227, TASK-0244, ADR-0076.
- P0.98 — A cancelled finger ends, the activity tells its starts, and the face and the texts hold their next forms. v0.228, TASK-0243.
- P0.97 — The readers of a file, the pin rule, the smoke test and the comparison hold their next forms. v0.229, TASK-0242.
- R12b — A tap near an edge of the selected face selects the edge. v0.230, TASK-0245, ADR-0077.
- P0.99 — The activity of the phone may start again in its process. v0.231, TASK-0247, ADR-0079.
- R16a — The desktop and the phone take the theme "Proposed (harmonized)" of the redesign. v0.232, TASK-0246, ADR-0078.
- R16b1 — The title of the document, Undo, Redo and the status line are fixed controls of the redesign. v0.233, TASK-0248, ADR-0080.
- Review — The codebase review of 2026-11-06 (e). v0.234, TASK-0249.
- P0.100 — A second session of the phone in its process makes its window. v0.235, TASK-0250.
- R16b2 — The tools of the selected body are the segments of a ring that follows it. v0.236, TASK-0253, ADR-0081.
- P0.101 — A failed delete, an edge of more than two faces, two gates and the smoke test hold their next forms. v0.237, TASK-0251.
- P0.103 — The session of a destroyed activity ends before its window. v0.238, TASK-0255, ADR-0079.
- P0.104 — A failure of the window of the phone and a new create of its activity name their cause. v0.239, TASK-0256.
- P0.102 — The kept face, the panel, the title, the open list, the edge and the safe area hold their next forms. v0.240, TASK-0252.
- R16c — A value that a command changes sits on the edge of the selected body that it measures. v0.241, TASK-0254, ADR-0082.
- P9a — An STL file opens as a mesh body of a new part, through one import command (the record). v0.242, TASK-0257, ADR-0083.
- P9b — The engine reads an STL file into a mesh body. v0.243, TASK-0258, ADR-0083.
- Review — The codebase review of 2026-11-07. v0.244, TASK-0261.
- P0.105 — The check of an open reads the store of the assets. v0.245, TASK-0262.
- P0.108 — A lost surface of a destroyed activity ends the session quietly. v0.246, TASK-0265, ADR-0079.
- P9c — The desktop opens an STL file from its home screen, and the row waits for the owner. v0.247, TASK-0259, ADR-0083.
- P9d — The phone opens an STL file from its home screen, and the row waits for the owner. v0.248, TASK-0260, ADR-0083.
- P9e — The test sheet of the STL demonstration, and the row waits for the owner. v0.249, TASK-0266.
- P0.106 — A failed copy, a test of the faces, the STL reader, the command line, two gates and the affects fields hold
  their next forms. v0.250, TASK-0263.
- P0.107 — The chips, the ring and the collapsed panel hold their next forms. v0.251, TASK-0264, ADR-0081.
- R16d — The data of the selected body is in rows with no panel at the upper right. v0.252, TASK-0267, ADR-0084.
- Review — The codebase review of 2026-11-07 (b). v0.253, TASK-0268.
- P0.109 — The wait of the phone checks its turn, the STL reader keeps the results of v0.243, and the test sheet says what
  the phone keeps. v0.254, TASK-0269, ADR-0079, ADR-0083.
- P0.110 — The import of a chosen STL reaches only its new part, and an open by name ends the home screen. v0.255,
  TASK-0270, ADR-0083.
- R16e — The active sketch of a live extrude moves out of its body, and the camera stays. v0.256, TASK-0273, ADR-0085.
- P0.113 — The name of the solid keeps the results of v0.250, and the test sheet says how the size comes back. v0.257,
  TASK-0274, ADR-0083.
- P0.111 — The home screen, the rows, the chips, the dialog and three comments hold their next forms. v0.258,
  TASK-0271, ADR-0084.
- P0.112 — The phone, the reader, the APK check, the gates and the roadmap hold their next forms. v0.259, TASK-0272,
  ADR-0072, ADR-0079, ADR-0083.
- R16f — While a sketch is active, the ring holds the tools of the sketch. v0.260, TASK-0275, ADR-0086.
- R16g — "Constrain" on the ring of a sketch opens the constraints that fit the selection. v0.261, TASK-0276, ADR-0087.
- P0.114 — The tests of the home state of the desktop run in one collection. v0.262, TASK-0278.
- R16h — While the ring of a sketch shows, the window of the sketch does not repeat it. v0.263, TASK-0277, ADR-0088.
- Review — The codebase review of 2026-11-07 (c). v0.264, TASK-0279.
- P0.115 — The reader gives the result of each earlier reader that accepted a file, and the ring of a sketch keeps
  each tool in reach. v0.265, TASK-0280, ADR-0083, ADR-0086, ADR-0088.
- P0.116 — The size limit, the lost surface, the taps over a window, the portrait ring and the host warnings hold
  their next forms. v0.266, TASK-0281, ADR-0083.
- P0.117 — The asset verb, the second ring, three comments and the dialog filter hold their next forms. v0.267,
  TASK-0282.
- Proposal — The cone, the sphere and the torus are closed meshes that the engine makes (Proposed, for the owner).
  v0.268, TASK-0283, ADR-0089.
- P0.118 — The ring of a sketch sees the windows that come after it, and a window at the left does not pull it under
  the panel. v0.269, TASK-0284, ADR-0086, ADR-0088.
- P0.119 — The platform step builds its probe in the phone host, and the proposal gives the volume of the sphere.
  v0.270, TASK-0285, ADR-0089.
- P0.120 — A surface lost while the phone engine starts ends the engine as the background does. v0.271, TASK-0286.
- P0.121 — Each query of a surface checks its result, and a device that fails to start frees what it made. v0.272,
  TASK-0287.
- K5c — A command CreateCone makes a cone, a closed mesh that the engine stores as a solid. v0.273, TASK-0288,
  ADR-0089.
- P9f — A start of the desktop with a file opens it and shows no home screen. v0.274, TASK-0290, ADR-0083.
- P0.122 — The HTTP answer of a save lists its warnings. v0.275, TASK-0291, ADR-0090.
- Review — The codebase review of 2026-11-08. v0.276, TASK-0293.
- P0.123 — The main function of a stale session of the phone does not return, and a native crash gives its stack.
  v0.277, TASK-0294, ADR-0079.
- R16i — The interface draws with Instrument Sans, and a value on an edge with JetBrains Mono. v0.278, TASK-0292,
  ADR-0091.
- P0.124 — A solid mesh with inward triangles is refused, and a file too large for the store gives the code of the
  store. v0.279, TASK-0295, ADR-0089, ADR-0083.
- P0.125 — Five comments and messages, the cleanup of a failed device, the second ring and two gates hold their next
  forms. v0.280, TASK-0296, ADR-0088.
- Proposal — An agent proposes commands, and the person accepts or rejects them (Proposed, for the owner). v0.281,
  TASK-0297, ADR-0092.
- K5d — Commands CreateSphere and CreateTorus make a sphere and a torus, and the exact kernel cuts them in about ten
  seconds. v0.282, TASK-0289, ADR-0089.
- K5e — The list "New" holds the cone, the sphere and the torus. v0.283, TASK-0298, ADR-0089, ADR-0076.
- P0.126 — The test of a cut by a sphere has a time limit that a slow runner keeps. v0.284, TASK-0300.
- K5f — The determinism probe holds the cone, the sphere and the torus. v0.285, TASK-0299, ADR-0089, ADR-0074.
- Review — The codebase review of 2026-11-08 (b). v0.286, TASK-0301.
- P0.127 — The identifier of a reference endpoint, the volume of a very small solid, the markers of a conflict and
  the width of the main panel hold their next forms. v0.287, TASK-0302, ADR-0089.
- P0.128 — The filter of a subnormal value, the gate of the host, the stale check, ADR-0079 item 5, the end of an
  engine and the test of V141 hold their next forms. v0.288, TASK-0303, ADR-0079, ADR-0089.
- R16j — The layout of the mix: a top bar, a panel with no title bar and no ground, and the status line at the lower
  right. v0.289, TASK-0304, ADR-0093.
- R16k — A framed part fills 45 % of the half picture, in the middle of the display, as in the render of the mix.
  v0.290, TASK-0305, ADR-0094.
- R16l — The orbit ring of the mix: a guide circle, light segments with drawn icons and short labels, and the caption
  "TOOLS FOR" and the name. v0.291, TASK-0306, ADR-0095.
- R16m — The camera of the session has the z axis up, with a yaw of 135° and a pitch of 30° at the start; the ray of a
  pick, the overlay of a sketch and the gizmo take the up axis of the camera. v0.292, TASK-0307, ADR-0096.
- Review — The codebase review of 2026-11-08 (c). v0.293, TASK-0309.
- P0.129 — The status line leaves Frame and Home free on each display (V146). v0.294, TASK-0310, ADR-0093.
- R16n — The rows of an active sketch take the place of the panel, and the ring of the sketch is on the right with icons
  and its caption. v0.295, TASK-0308, ADR-0097.
- P0.130 — The dimension lines take the up axis of the camera, and the top bar and three comments hold their next forms
  (V147, V149, V150 and V151). v0.296, TASK-0311.
- R16o — The command line of the mix: Control and K, a list of the commands of the state, and Enter or a tap.
  v0.297, TASK-0312, ADR-0098.
- R16p — The rows of a selected body take the place of the panel at the upper left, as the render "Mix 1".
  v0.298, TASK-0313, ADR-0099.
- P9g — The window opens and saves a project in any folder, and the row waits for the owner. v0.299, TASK-0316,
  ADR-0102.
- P0.131 — The register: R-0007, R-0040 and R-0054 accepted, R-0024, R-0039 and R-0055 closed, R-0056 opened.
  v0.300, TASK-0317.
- P0.132 — The small Vulkan findings of R-0022, R-0030 and R-0027. v0.301, TASK-0319.
- P0.135 — The test of the window hold of the session turns survives a busy runner. v0.302, TASK-0322.
- P0.133 — The small gate holes of R-0031. v0.303, TASK-0320.
- P0.134 — The small engine findings of R-0027, R-0028, R-0033 and R-0036. v0.304, TASK-0321.
- Review — The codebase review of 2026-11-09. v0.305, TASK-0323.
- V0b — The vision spike moves to OpenCvSharp5, and the library stays out of each distributed program. v0.306,
  TASK-0318, ADR-0103.
- P0.136 — The medium and low findings of the codebase review of 2026-11-09 (V152 to V157, E197). v0.307,
  TASK-0324.
- R16q — The history arc of the mix: one node for each step that made the selected body, on the band of its ring.
  v0.308, TASK-0325, ADR-0104.
- R16r — The agent arc of the mix: an agent posts a proposal of commands over HTTP, and the person accepts or rejects it
  on an amber arc above the selected body. v0.309, TASK-0326, ADR-0092.
- R16s — The values on the edges of an active sketch: a chip on each length, and a tap opens the pad of its value.
  v0.310, TASK-0327, ADR-0105.
- Review — The codebase review of 2026-11-09 (b). v0.311, TASK-0329.
- P0.137 — "Open project..." shows "Project or STL" first, and an STL file chosen there goes to the import. v0.312,
  TASK-0328, ADR-0106.
- P0.138 — Accept of the agent arc takes a tap in the default window (V159). v0.313, TASK-0330, ADR-0107.
- R16t — The pending chip of a proposal: a value that an agent changes shows "now → proposed" on its chip, and its line
  names it. v0.314, TASK-0334, ADR-0110.
- P0.139 — The medium and low findings of the codebase review of 2026-11-09 (b): the taps, the identifiers and the steps of
  a proposal, the portrait sheet, and the history arc off the frame. v0.315, TASK-0331, ADR-0111.
- R17a — A path line from the document to the selection: a tap on a segment and Escape go up one level, and the rows of
  the document show with nothing selected. v0.316, TASK-0314, ADR-0100.
- R19 — The responsive layout: each control stays in the display and free for a tap at six phone sizes, three landscape
  phone sizes, a tablet and two windows. v0.317, TASK-0336, ADR-0113.
- K8 — A command turns a body by a quaternion about the origin of the Document; the kernel, the rebuild, the datums and
  the determinism probe read the turn. v0.318, TASK-0335, ADR-0112.
- Review — The codebase review of 2026-11-10. v0.319, TASK-0337.
- P0.140 — A pocket from a datum on a moved or turned face, or on a face of an extrude, opens the face in the owned kernel
  (E200). v0.320, TASK-0338.
- R18a — The look of the render: an almost black ground, thin outlined controls with no fill, the command line with
  a search mark and "Ctrl K", and the states in green and red. v0.321, TASK-0332, ADR-0108.
- R18b — The edges of the body: each sharp edge is a line, and the selected body is a transparent orange with dashed
  hidden edges. v0.322, TASK-0333, ADR-0109.
- R17b — A focus on one body: "Focus" on the ring or in the command line draws the body alone, writes nothing to the
  log, and ends with the close mark of the path line, Escape or "Focus" again. v0.323, TASK-0315, ADR-0101.
- R18c — The values as in the render: three decimals and the unit on a round outlined pill, on a dimension line with
  extension lines, outside the outline of the body. v0.325, TASK-0340, ADR-0115.
- Review — The codebase review of 2026-11-11. v0.327, TASK-0344.
- P0.141 — The medium and low findings of the codebase review of 2026-11-10: a turn refuses a quaternion of very small
  parts, a proposal shows an angle in degrees, and the path line and the focus are free during an accept. v0.324,
  TASK-0339, ADR-0114.
- P0.142 — The 2D drawing of a part has a date in the charter: objective 18, ADR-0118 and the rows R21, K9, R22 and P10 to
  P10c. v0.326, TASK-0343, ADR-0118.
- P0.145 — Assemblies with joints and their geometric checks have a date in the charter: objectives 11 and 16, ADR-0126
  and the rows K10 to K14, P11 to P14, R23 and R24. v0.338, TASK-0353, ADR-0126.
- P0.146 — The medium and low findings of the codebase review of 2026-11-14: plates under later windows, the list of the
  hidden bodies on a small display, the edge lines of a turned T-vertex, a stuck plate, and a step text by its command.
  v0.342, TASK-0356, ADR-0129.
- R18d — The rows of a body as in the render: the name larger and bold with its state, the row "Made from" whose tap
  opens the sketch, and the labels Width, Depth and Height with the name of the constraint. v0.328, TASK-0342, ADR-0117.
- R18e — "Edit sketch" and "Rename" on the ring, a landscape ring in the span of four segments, and the history arc as a
  bright line with its nodes on it. v0.329, TASK-0346, ADR-0119.
- R20a — Only the icon and the label of a segment of a body ring take a tap, the rest of the band is the scene, and the
  ring and the history arc fade while the view moves. v0.331, TASK-0341, ADR-0116.
- R18f — The sketch as in the render: the rows of its constraints with their value or residual and "Makes", "Next point"
  and "Extrude" on its ring, and the plate with its label and its caption. v0.330, TASK-0347, ADR-0120.
- R18g — The fixed controls and the status as in the render: "Undo:" and the step beside Undo, the log and the agent in the
  status line, "saved" or "not saved" in the top bar, and Frame and Home in the command line of a landscape display.
  v0.339, TASK-0354, ADR-0127.
- R18h — A value typed in the command line goes to the pad of its value, through the evaluator: "40+35" lists each value
  of the frame as "C3 = 75.000 mm", and Enter opens its pad with the typed text. v0.341, TASK-0357, ADR-0128.
- R18i — The proposal in the window: the value now crossed out and the proposed value in amber in the rows, a pending node
  on the history arc, a glow on the edges, and "Applied · Bracket rebuilt" with Undo after an accept. v0.343,
  TASK-0358, ADR-0130.
- R18j — The window and the render at the other sizes of the brief: four pictures of the step of the proposal, the gaps
  H1 to H7, and the slices R18k to R18n. v0.344, TASK-0359.
- R18k — On a portrait display the rows of a selected body are under the part, above the corner ring and the sheet of a
  proposal, with a row "Hidden too"; the panel has no controls of a selected body. v0.345, TASK-0360, ADR-0131.
- R18l — On the corner ring of a portrait display a label is drawn smaller, down to half of the size of the font, until it
  lies on no other label and fits inside the display. v0.347, TASK-0363, ADR-0132.
- P0.147 — The medium and low findings of the codebase review of 2026-11-14 (b): "Undo" of the line after an accept goes
  at the next step, no plate is under the arc of a proposal, and the mix test checks Reject and Accept. v0.348, TASK-0362.
- R18m — The caption of a proposal on the band of its arc, along its top, and the command lines under the arc off each
  chip; the arc on a portrait display is row R18o. v0.349, TASK-0364, ADR-0133.
- R18n — The ring of the arc of a proposal moves right of the rows of the selected body, and the command lines keep off
  the tools of the ring. v0.350, TASK-0365, ADR-0134.
- R18o — On a portrait display the arc of a proposal is at the top with Reject and Accept, a sheet of its lines is under
  it, and the chips keep off them. v0.352, TASK-0368, ADR-0135.
- P0.148 — The medium and low findings of the codebase review of 2026-11-14 (c): the whole caption under the arc wraps,
  Undo of the line holds the count of the last command of the proposal, a moved block of lines stays inside the circle,
  and the arc ends before each tool of the ring. v0.353, TASK-0367, ADR-0136.
- R21a — The six flat views of the camera with no perspective, one source of the axes for the view, the pick, the overlay
  and the gizmo, and the commands of the views in the command line. v0.354, TASK-0369, ADR-0137.
- R21b — A button "Views" opens a net of the six flat views and the 3D view, and the keys 1, 3, 7 and 0 give them.
  v0.355, TASK-0370, ADR-0138.
- Review — The codebase review of 2026-11-14 (d). v0.356, TASK-0371.
- P0.149 — The high findings of the codebase review of 2026-11-14 (d): a sketch leaves a flat view, Reject searches its
  angle, and a tool under an end of the arc of a proposal hides while the proposal waits. v0.357, TASK-0373, ADR-0139.
- R21c — Frame fits the bodies in the free part of the scene, between the panel, the rows, the bars and the anchors, and
  the centre of the picture moves there. v0.358, TASK-0372, ADR-0140.
- P0.150 — The medium and low findings of the codebase review of 2026-11-14 (d): a flat view has a scale of its own and
  a far plane behind the box, and the rows of a portrait proposal stay under the middle. v0.359, TASK-0374, ADR-0141.
- K9a — The visible and the hidden edges of the live bodies along a view, exact, from the faces and the edges of the
  owned kernel, computed outside the kernel. v0.360, TASK-0375, ADR-0142.
- K9b — A view shows the circle of the design for a curved side, the outline of a sphere as its circle, and an end seen
  from the side as one line. v0.361, TASK-0376, ADR-0143.
- K9c — An end at a slant to the view is an ellipse, and the outline of a cylinder and a cone comes from its axis.
  v0.362, TASK-0377, ADR-0144.
- Review — The codebase review of 2026-11-14 (e). v0.363, TASK-0378.
- P0.151 — The high findings of the codebase review of 2026-11-14 (e), with E204: a line of a curved side keeps its place
  along the axis, an axis within 1e-9 of the view is along it, and Frame leaves a window at the right. v0.364, TASK-0379,
  ADR-0145.
- R22a — In a flat view a value shows only where its length is true. v0.365, TASK-0381, ADR-0146.
- P0.152 — The medium and low findings of the codebase review of 2026-11-14 (e): an end within 1e-9 of across the view is
  one line on its diameter, and the test of the circles reads its hidden lines. v0.366, TASK-0380, ADR-0147.
- P0.153 — Each class of the image tests that creates a Vulkan device runs in one collection; R-0062 closes.
  v0.367, TASK-0382.
- R22b — A line that closes a chain of the design shows its reference in parentheses, and each value keeps its row in
  each view. v0.368, TASK-0383, ADR-0148.
- R22c — The solver finds the lengths that the constraints fix, and a flat view shows a length that no constraint fixes
  in amber. v0.369, TASK-0384, ADR-0149.
- P0.154 — On macOS the Command key gives the modifier of the shortcuts, and the command line shows "Cmd K"; R-0060
  closes. v0.370, TASK-0385, ADR-0150.
- P0.155 — The questions before P10 are a record, and register entry R-0067 holds them for the owner. v0.371, TASK-0386.
- P0.156 — A free size or a reference on the line of a value that the view shows does not show again. v0.372,
  TASK-0387, ADR-0151.
- P0.157 — On a small landscape display the arc of a proposal is right of the rows on a smaller ring, and each part of
  a proposal hides the tools under it; R-0066 closes. v0.373, TASK-0388, ADR-0152.
- P10.1 — A drawing sheet is one record of the Document, and CreateSheet, RenameSheet and RemoveSheet change it; R-0067
  closes. v0.374, TASK-0389, ADR-0153.
- Review — The codebase review of 2026-11-15. v0.375, TASK-0390.
- P0.158 — The status and the fixed lengths of a sketch come from one elimination, and a read of a sketch of 100 lines
  takes about 9 ms in place of 5.4 s. v0.376, TASK-0391, ADR-0154.
- P10.2 — A view of a sheet has an exact frame, a scale and a place on the paper, and GetSheet gives its lines on the
  paper. v0.377, TASK-0393, ADR-0155.
- P0.159 — The freedom and the fixed lengths do not depend on the size of a sketch, the ends of an edge in two parts are
  its farthest points, and a modifier stays while one of its keys is down. v0.378, TASK-0392, ADR-0156.
- P0.160 — The answers of the owner of 2026-11-15 to the design file of the assemblies and of the work with an agent are a
  record: ADR-0157, 19 new rows and the new order. v0.379, TASK-0394.
- P10.3 — A dimension of a sheet shows a length or a radius of a sketch or the distance of an extrude, and a read gives
  its value from the design or "lost". v0.380, TASK-0395, ADR-0158.
- P10a — A sheet exports as one SVG file in millimetres of the paper, with exact arcs and the value of each dimension.
  v0.381, TASK-0396, ADR-0159.
- P0.161 — The hidden circle of a hole in the top view of v0.381 is the floor of a blind hole, and a test holds a hole in
  a plate from the top and from the bottom. v0.382, TASK-0397.
- P10b — A sheet exports as one DXF file of release 12, with each arc of a circle as a bulge and each ellipse as arcs
  within 0.001 mm. v0.383, TASK-0398, ADR-0160.
- Review — The codebase review of 2026-11-17. v0.384, TASK-0399.
- P10c — A sheet exports as one PDF file of version 1.4, with each arc as Bézier curves within 0.001 mm and no date in
  the file. v0.385, TASK-0401, ADR-0161.
- P0.163 — The answers of the owner of 2026-11-18 on the 2D views are a record: ADR-0162, the rows R30a to R30i and the
  new order. v0.386, TASK-0403.
- P0.164 — The desktop window resizes and maximizes, down to 360 by 600, and the layout follows each step of a drag.
  v0.387, TASK-0404, ADR-0163.
- P0.162 — A view of an exact frame of any length gives the curves of the design, the files of a sheet guard each number
  and each name, and the analysis of a sketch of 600 lines keeps its time; R-0068 closes. v0.388, TASK-0400, ADR-0164.
- R30a — A flat view of the window shows the lines of the sheet on a light paper, with the switch "Lines" and the key L,
  and Frame fills the free part. v0.389, TASK-0406, ADR-0166.
- R30g — Each view of a sheet shows or hides its hidden lines and its centre lines, the read gives a cross on each whole
  circle and the axis of each round side, and a whole circle reads as a diameter. v0.390, TASK-0405, ADR-0165.
- R30b — A person adds the flat view or the standard views to a sheet from the window, at the place of the projection
  and the scale that fits, and ScaleSheetView changes the scale. v0.391, TASK-0407, ADR-0167.
- Review — The codebase review of 2026-11-18. v0.392, TASK-0409.
- R30c — A sheet page replaces the scene with the paper of a sheet, where a tap on a view gives its actions, a drag
  keeps the alignment with one MoveSheetViews, and a tap on the paper places a view. v0.393, TASK-0408, ADR-0168.
- R30h — A section of a sheet gives its cut, its hatch, its cut line and its label in GetSheet and in the three files.
  v0.394, TASK-0411, ADR-0169.
- R30d — The sheet page and the command line export a sheet as PDF, SVG or DXF through the save dialog of the system,
  off the frame thread. v0.395, TASK-0412, ADR-0170.
- R30h — On the sheet page a person cuts a view with "Section", a look and two taps, and the page draws the section.
  v0.396, TASK-0413, ADR-0171.
- Review — The second codebase review of 2026-11-18. v0.397, TASK-0414.
- P0.166 — A read without the dragged view ends a drag of the sheet page, and its release gives nothing (V202). v0.398,
  TASK-0415, ADR-0168.
- P0.165 — The findings of the first codebase review of 2026-11-18: the cross of a hole that a body covers in part,
  the centre lines of a flat view, a new sheet that names each view that does not fit, the commands of a sheet off the
  frame thread, the box of the drawn bodies, no gizmo on the paper, and the names of the skipped bodies. v0.399, TASK-0410,
  ADR-0165, ADR-0166, ADR-0167.
- P0.169 — Each control stays free in ten states, the pad and the images are fixed parts of the layout, and the
  desktop window goes down to 360 by 560. v0.400, TASK-0418, ADR-0172.
- R31a — With no selection the ring gives the tools of the part, the file name opens the file actions, the net of the
  views holds the switches of the dimensions, and a structure view folded to one row takes the place of the panel. v0.401,
  TASK-0419, ADR-0174.
- P0.168 — A run of CI whose only failures are jobs that GitHub gave no runner gets one automatic re-run, and the test of
  a report that blocks has no time limit that decides its result. v0.402, TASK-0417, ADR-0173.
- R31b — The rows of the structure view are 30 pixels high with the text of a list for a mouse or a pen, and 44 pixels
  on a phone; the net of the views sets "Compact" or "For touch". v0.403, TASK-0420, ADR-0175.
- R30e — "Put on sheet" in the pad of a value of a flat view places that value 10 mm outside its edge on the view of the
  sheet with the same frame, by one PlaceSheetDimension. v0.404, TASK-0421, ADR-0176.
- P0.167 — The medium and low findings of the codebase review of 2026-11-18 (b): E221 to E225 and V203 to V209, each with a
  test and an injection; a section through the axis of a cone shows the axis (Q1 A), and the read keeps the cut of a
  section. v0.405, TASK-0416.
- R30f — The sheet page shows a proposal of the agent before the accept: an amber box with the name of each proposed view
  at the place where GetSheet puts it, and each proposed value in amber at its place. v0.406, TASK-0422, ADR-0177.
- P0.170 — The scenarios of R20a and R20c ran in the window: R20a passes, and R20c finds a label under the history arc
  (R20d). The owner chose the path line for R-0064 (ADR-0178, R20e). v0.407, TASK-0427, ADR-0178.
- Review — The codebase review of 2026-11-20. v0.408, TASK-0425.
- R20d — No plate of a dimension lies on the stroke of the history arc, and each text of the arc has the ground of the
  scene, so no dimension line goes across it. v0.409, TASK-0423, ADR-0125.
- P0.171 — The sixteen medium and low findings of the codebase review of 2026-11-20 each have a correction and a test, or a
  corrected ADR, and the owner's answers Q1, Q2, Q3 and Q8 are in ADR-0178, ADR-0177 and ADR-0173. v0.410, TASK-0426.
- R30i — A sheet holds the eleven fields of the title block of ISO 7200, one command SetSheetTitle sets them, and the three
  files and the sheet page draw the block, the symbol of the projection and the centring marks. v0.411, TASK-0428, ADR-0179.
- R20e — While a body is hidden, the ring of the part has "Show hidden", and where the status line has no room for the
  count of the hidden bodies, the path line shows "N hidden" and opens their list. v0.412, TASK-0424, ADR-0178.
- K10a — The bookcase of the owner is a builder of its 19 bodies in `Engine.Tests`, and a test measures 150 turns of a
  module about its hinge for R-0070. v0.413, TASK-0429.
- Review — The codebase review of 2026-11-21. v0.414, TASK-0430.
- K15a — Three queries give the exact volume and centre of a body, the minimum distance between two bodies, faces or
  edges with its two points, and the cosine and the sine between two plane faces. v0.415, TASK-0432, ADR-0180.
- P0.172 — The eleven findings of the codebase review of 2026-11-21 each have a correction and a test, the comparison
  with the file of the bookcase is the program `eng/bookcase-compare`, and R-0072 asks the owner about a phone of 360
  pixels with a sheet. v0.416, TASK-0431.
- K16 — `Union` and `Intersect` join two bodies or keep their shared volume, in the form of `Subtract`, with the names of
  the faces from the owned kernel. v0.417, TASK-0433, ADR-0181.
- K15b — A cylinder, a cone, a sphere, a torus and an extrude of arcs give the volume of the curve, and the whole side of a
  cylinder or of a sphere gives its distance and the side of a cylinder or a cone its angle from the curve of the design.
  v0.418, TASK-0434, ADR-0180.
- P0.173 — No time decides a test, a crash of a test host gives a dump and its cause on each system, and a known fault of
  the artifact service gets the one automatic re-run. v0.419, TASK-0435, ADR-0173.
- K11 — The query `CheckInterference` gives for each pair of bodies the class apart, touching or overlapping from the exact
  kernel, the volume and the box of an overlap, the minimum gap, the marks of an intended pair and of a fault, and the mark
  of a result for the mesh or the facets only. v0.420, TASK-0436, ADR-0182.
- Review — The second codebase review of 2026-11-21. v0.421, TASK-0437.
- P17 — The guide for an agent gives the loop read, measure, propose and check on the HTTP surface, and a test sends each
  example of the guide to a host. v0.422, TASK-0439.
- P0.174 — A pair check above a bound of work is refused and a cancel acts inside a pair, a mesh with two shells that share
  a volume is refused, the status of each stair has a bound of work, and four low findings have a test or a record. v0.423,
  TASK-0438.
- P0.175 — The message of a crash of a test host starts with the running test, its cause leaves out the output of other
  tests, and a crash with no known running test says so. v0.424, TASK-0440, ADR-0173.
- P0.176 — The test of the resize is one test for each state below a count of layouts, so it ends far below the hang limit
  of the pipeline, and a stop at the hang limit names the limit and not a crash. v0.425, TASK-0441.
- P0.177 — The gate of governed-by builds the expression of each path pattern once and ends in less than a second, so the
  stop of R-0074 at the hang limit cannot come again. v0.426, TASK-0442.
- K17 — The query `GetConnectors` gives the named datums of a body, the exact centre and the outward normal of each plane
  face, and the axis and the radius of the whole side of a cylinder. v0.427, TASK-0443, ADR-0183.
- K15c — A plate with holes gives the volume of its curve, and the side of a cone, a part past an end of a cylinder,
  the side of an arc and two curved faces give a distance and an angle where a closed form exists. v0.428, TASK-0444,
  ADR-0180.
- P0.178 — The section of a sheet cuts each polygon of a solid by its plane in the owned kernel, with one cap, so its
  first read builds no partition of the solid and gives the same lines and hatch. v0.429, TASK-0445.
- P0.179 — A read of a sheet builds the B-Rep of each body once and keeps it until the body changes, so three views of a
  sphere read in less than 1 s with the same result (R-0069 closed). v0.430, TASK-0446.
- R26 — "Section" on the ring of the part cuts each body by an origin plane or a named datum, with a pad for the offset, a
  flip of the side and a hatched cap from the cut of the owned kernel, in the window only. v0.431, TASK-0447, ADR-0184.
- Review — The third codebase review of 2026-11-21. v0.432, TASK-0448.
- K15d — The side of a hole, a counterbore, a countersink, a tube, two sides on one axis, two cylinders that cross at a
  distance and the side of an arc with a curved face give their measures, and the rest is refused with its reason. v0.433,
  TASK-0450, ADR-0180.
- P0.180 — The eleven findings of the third codebase review of 2026-11-21 have a correction and a test, or a register entry,
  and the guards of `HostGuardTests` wait for progress and not for a time. v0.434, TASK-0449.
- P0.181 — Each injected violation of the second and the third codebase reviews fails its gate: the dispatch gate reads the
  desktop host and the phone host, and the marker gate reads each script, shader and project file (R-0031 closed). v0.435,
  TASK-0451.
- P0.182 — The test of the cut of a plate by a sphere holds the splits and the exact signs of the owned kernel below 1.5 times
  the counts of today, and the exact volume is a sum in pairs with the same value (R-0073 closed). v0.436, TASK-0452.
- P0.183 — On the sheet page the amber value of a source that the same proposal changes shows the proposed number of its last
  change, the value after the accept (R-0071 closed). v0.437, TASK-0453, ADR-0177.
- P0.184 — The command and each reader of a cut make one exact boolean for each change of the Document: the projection keeps
  the result of each boolean step under the Document and the step, for the same kind and the same operands. v0.438, TASK-0454.
- P0.185 — The test of the work of the path patterns bounds the expressions of the gate by the growth of the cache and reads
  no file a second time, so an edit of a file during a run does not decide its result. v0.439, TASK-0455.
- P15a — The host gives the preview of a proposal from a fork of the Document, a replay of a copy of its log off the serial
  lock: the outcome of each command and the bodies that it adds, removes and changes, with no change of the Document. v0.440,
  TASK-0456, ADR-0185.
- P0.186 — The tests that fill the kept booleans past their limit or count the booleans run alone, in the collection "kept
  booleans", so a test that runs beside them does not decide their result. v0.441, TASK-0457.
- R18p — The ground of the scene has the soft light of the render, from `#03060b` at the corners to `#0a1a28` at the middle,
  drawn first, so each body lies over it. v0.442, TASK-0458, ADR-0186.
- P15b — The preview of a proposal also gives the state of the solver of each changed sketch, the measures of each added or
  changed body before and after the commands, and each pair whose check changes, with the state `limit` above the bound of
  work. v0.443, TASK-0459, ADR-0185.
- Review — The codebase review of 2026-11-23. v0.444, TASK-0460.
- R25 — The window shows the preview of a proposal: the new shapes in dashed amber lines, a switch "before, after, both" and
  a panel of the differences. v0.445, TASK-0462, ADR-0187.
- P16 — The accept after a preview compares the result and applies a proposal as one group of steps, which the log holds and
  one Undo reverses. v0.446, TASK-0463, ADR-0188.
- P0.187 — The findings of the codebase review of 2026-11-23: a fork takes the kept booleans of its source, the route of the
  preview gives an envelope at each end, and the title leaves the room of the waiting word. v0.447, TASK-0461.
- P0.188 — The answers of the owner of 2026-11-25 to the open questions are a record, with the new rows R32a, R32b, R33 and
  P21. v0.448, TASK-0464.
- R32a — Where the path line has no room for it, "N hidden" leaves the path line, and the ring of the part keeps "Show
  hidden". v0.449, TASK-0465, ADR-0178.
- K10b — The support of the lamp is a builder of seven bodies with stand-in sizes, and its gaps are the rows K23 and K24.
  v0.450, TASK-0466.
- Review — The codebase review of 2026-11-25. v0.451, TASK-0467.
- R32b — On a landscape phone of 640 by 360 the ring of the part moves away from the windows of the top left, and its labels
  side by side get smaller. v0.452, TASK-0469, ADR-0113, ADR-0132.
- R33 — While a preview shows, the selected body has the accent of the theme, apart from the amber of a proposal, and the
  new shape in "After" has a faint amber fill. v0.453, TASK-0470, ADR-0187.
- P21 — The queries `GetSheets` and `GetBodies` give an agent the live sheets and the live bodies with their names, each list in
  the order of the log, with an example of each in the guide for an agent. v0.454, TASK-0471, ADR-0189.
- P0.190 — The rewrite of the history of 2026-11-26 removes the folder of the owner from each version of each file, with a
  map from each old commit id to its new id; the answers of 2026-11-26 give the rows R34, R35 and K25. v0.455, TASK-0472.
- P0.189 — The test of an accept after a commit that does not change the result holds the fork, so it gives the same answer in
  each run (R-0078); the guards of an event that must come wait 60 s; the re-run knows the reset of the artifact service; the
  guide and the registry say what a known `commandId` gives. v0.456, TASK-0468.
- P0.191 — After a failed accept no `Redo` applies a part of the proposal: the reversal is an `Undo` with the group of the
  proposal; six low findings of the review of 2026-11-25 are corrected, and E243 goes to R-0082. v0.457, TASK-0473, ADR-0190.
- P11.0 — A body has a placement, and the command `PlaceBody` sets it, so a move keeps the identity and the exact shape of a
  body; each reader of the geometry applies the placement, with a test of each. v0.458, TASK-0474, ADR-0191.
- Review — The codebase review of 2026-11-28. v0.459, TASK-0475.
- P0.192 — The design mass of a cut of a placed body moves the cut one time, also after a `Subtract` by a tool with no curve
  (E246); the standing order answers Q1 A and Q2 A of the review. v0.460, TASK-0476.
- K25 — The snapshot of the events and `CheckInterference` give the live bodies in the order of the log, as `GetBodies` does,
  and not in the order of a .NET `Dictionary` (R-0080). v0.461, TASK-0478, ADR-0192.
- P0.193 — The medium and low findings of the review of 2026-11-28: the selected face of a placed body in its place, one mesh
  for a creation and a placement in one frame, the rule of a client that keeps triangles, the seven numbers of the JSON of a
  placement, the product of two large quaternions, the record of a reversal after a throw, and four tests that check what they
  say. v0.462, TASK-0477.
- P0.194 — A fork pushes out no kept solid of its source (R-0082), and the starts of two renderers free each object at a
  failure (R-0077). v0.463, TASK-0480.
- P0.195 — Four parts of finding E17 (R-0028): the text of a refused body, two closes of the event stream, and an option
  in the place of a name. v0.464, TASK-0481.
- P0.196 — A copy of the log in flight covers each proposal that waits, so a call in that window does not mark the
  queue of the previews behind. v0.465, TASK-0482.
- P0.197 — A `datetime` parameter is UTC on each computer. v0.466, TASK-0483.
- P0.198 — The time limit of the subscribe frame is 30 seconds. v0.467, TASK-0484.
- P0.199 — A query result of another type has its own code. v0.468, TASK-0485.
- P0.200 — The comment of `DatumReference` names each feature of a datum. v0.469, TASK-0486.
- P11a — A joint connects two bodies of a part in a tree with no solver, and `AddJoint`, `SetJointValue` and `RemoveJoint`
  place the child and each body under it. v0.470, TASK-0479, ADR-0193.
- Review — The second codebase review of 2026-11-28. v0.471, TASK-0487.
- P11b — A joint is tight or loose, each joint is an intended pair of the check, and `PlaceByConnectors` places a child
  one time. v0.472, TASK-0489, ADR-0194.
- P0.201 — The medium and low findings of the second review of 2026-11-28: the placements of a step by the place of the
  entry, the charset of a request, an exact check of the limits, the child of a joint with no live parent, a cancelled
  reversal and the tests of the joints; T207 stays open. v0.473, TASK-0488.
- K12a — The query `CheckTravel` turns a pivot from limit to limit and gives its first contact. v0.474, TASK-0490,
  ADR-0195.
- K12b — `CheckTravel` moves a slider from limit to limit by one exact sweep. v0.475, TASK-0491, ADR-0196.
- P0.202 — The roadmap records that K12a and K12b came before K24, and the measures of the lamp case. v0.476, TASK-0492.
- P14 — A body has a role, and the print export gives one checked STL file for each part to print. v0.477, TASK-0494,
  ADR-0197.
- Review — The third codebase review of 2026-11-28. v0.478, TASK-0495.
- K23 — The command `Hole` makes a round hole, blind or through, on a plane face at a point. v0.479, TASK-0496, ADR-0198.
- P0.203 — The findings of the third review of 2026-11-28: a part beyond the range of a float, a touch at the lower limit of a
  slider, the reversal after a refused command, limits of one direction, the names of the files and the tests; T207 stays open.
  v0.480, TASK-0498.
- K13 — The query `CheckEnvelope` gives the largest extent of the taken bodies beyond a reference face, over the travel of a
  joint. v0.481, TASK-0500, ADR-0201.
- K19 — The query `CheckAssemblyOrder` gives an order in which each part leaves along one of the six axis directions, or the
  parts that no such move takes out. v0.482, TASK-0499, ADR-0200.
- R23 — A joint in the window: a turn handle on a pivot, the pad of the angle, and the first contact of the travel on the
  arc of the limits; the envelope is not in the window yet. v0.483, TASK-0497, ADR-0199.
- Review — The codebase review of 2026-11-29. v0.484, TASK-0501.
- R27 — The turn of a body that no joint holds about the axis of the view, with one `PlaceBody`, and the snap of a body to a
  face of another body, with one `PlaceByConnectors`. v0.485, TASK-0503, ADR-0202.
- P0.204 — The findings of the review of 2026-11-29: an order of fewer than two bodies, a drag whose joint an agent changed,
  the measure of a hole on a turned body, a travel just below a whole turn, the excluded bodies that move, a comma in a pad
  and the tests; V242, T207 and T208 stay open. v0.486, TASK-0502.
- R22d — The line of each dimension of a sheet in `GetSheet` and in the SVG, with the ends of its edge and the flag "true
  length", and the query `ProposeSheetDimensions` for the places that an agent proposes. v0.487, TASK-0504, ADR-0203.
- P0.205 — The record of the answers of the owner of 2026-11-30: the method of K24, R-0070 accepted, R-0079 to correct, ADR-0006
  with no bounded queue and no flag `Cancellable`, and an exception of a handler that leaves the bus. v0.488, TASK-0506.
- P0.206 — The command line on a document file: `apply` and `query` take `--file`, an unknown command name goes through the
  bus, and one choice of the backend for each host (findings E6 (c), E6 (e) and E39). v0.489, TASK-0507, ADR-0204.
- R35 — The phone writes the size of its window, the scale of the display, its frame times and the time of the upload of a
  large mesh; the values of the S23 Ultra close R-0061. v0.490, TASK-0505.
- P0.207 — The layout test checks each tool of the ring by its target with no skip, and the rows, the ring of the part, the ring
  of a body, the images and the row of a cut are corrected (R-0079). v0.491, TASK-0510.
- K24 — The pair check of bodies with holes joins the tiles of each face in a copy, walks a tree of boxes for the gap, and
  counts its tests as they run; the lamp case of K10b gets the class of each of its 21 pairs. v0.492, TASK-0493, ADR-0206.
- P0.208 — A codebase review after more than fifteen product milestones or on the call of the owner, a self-review of each
  task with its gate, the council of review agents, and the rows of the two robots (Q1 A, Q2 A, Q3 A). v0.493, TASK-0509.
- P0.212 — The test of a pair above the bound of work of a preview runs the fork with a bound of 1,000 tests, so no time decides
  it. v0.494, TASK-0513.
- P0.210 — The answers on motion, simulation and FEM: the charter words of objectives 11 and 16, of a non-goal and of
  anti-objective 15, and the rows of the two robots (Q1 A to Q13 A). v0.495, TASK-0511, ADR-0207.
- P0.211 — A gate keeps each write of the Document in the CommandBus, and the charter names the four platforms that the
  pipeline and the phone prove (C1 A, C2 A). v0.496, TASK-0512, ADR-0208.
- P0.209 — The measure of the STL files of the two robots: a probe that a setting starts, and the numbers in
  `docs/proposals/2026-12-04-the-measure-of-the-robot-parts.md`. v0.497, TASK-0514.
- K26 — A connector on a mesh body: a mode, "frame" or "rim", and nine numbers in the frame of the STL file. v0.498,
  TASK-0515, ADR-0209.
- K27 — The class of a pair with a mesh body from the crossings of the triangles and one test of a point inside. v0.499,
  TASK-0516, ADR-0210.
- P0.213 — The message of a triangle with no plane (R-0091, Q1 A to Q4 A). v0.500, TASK-0517.
- P22a — The URDF export of the joints of a part, with a base link, lengths in metres and the print mesh of each link.
  v0.501, TASK-0518, ADR-0211.
- K28 — Step 1: a sequence of poses as proposals on the preview, and the time of one pose and of 20 poses. v0.502,
  TASK-0519.
- R36 — The mesh tools of the window: "Turn", "Snap" on the tapped triangle, and a "Joint" tool from three taps on each
  rim. v0.503, TASK-0520, ADR-0212.
- P0.215 — Research and one model of the interaction of the person and the agent. v0.504, TASK-0521.
- P0.216 — The answers on the interaction of the person and the agent (Q1 A to Q5 A of R-0094). v0.505, TASK-0522,
  ADR-0214.
- K28 — Step 2: the query `CheckPoses`, the pair check of a sequence of poses with the bodies placed in memory. v0.507,
  TASK-0524, ADR-0215.
- R37 — The SIXpack from start to end: the arrangement from the STEP files, the walk of the firmware, the limits of the
  walk and the URDF file. v0.508, TASK-0525, ADR-0216.
- P26 — A reason with a reject: six reasons under the circle of Reject, and a text from the command line. v0.509,
  TASK-0526, ADR-0217.
- R43 — The consequence on Accept: the counts of new faults, of bodies that go and of pairs not checked, under the word
  Accept. v0.510, TASK-0527, ADR-0218.
- P0.217 — The answers on the constraints of an assembly and the context of the person: a joint at the current place, a
  face-on-face constraint, several parents later, and the selection as a message of the session (Q1 A to Q7 A, J1, C1 A to
  C6 A); then the answers G1 A to G12 A of the review of the roadmap. v0.511, TASK-0523, ADR-0213.
- P27 — The fork of the agent: a second session that stays open, its commands as one proposal, and the replay at each
  commit of the person. v0.513, TASK-0529, ADR-0220.
- R46 — The phone keeps its document through the picker, the Home key and a destroy of the activity: a surface starts the
  next engine, the process keeps the document, and `SDL_Quit` after each window. v0.512, TASK-0528, ADR-0219.
- Review — The codebase review of 2026-12-06. v0.514, TASK-0530.
- R47 — The scale of the display on the phone and targets of 48 dp: the units of a phone are dp, and the desktop does not
  change. v0.515, TASK-0531, ADR-0221.
- R48 — "Start" opens the home screen, with a way back to the document, and "Home" in the net of the views gives the view
  of a new document. v0.516, TASK-0532, ADR-0222.
- P17b — The route of an agent to its fork: on the desktop `POST /commands` goes to the fork of the agent, `POST /queries`
  reads it, only the person opens and saves, and a direct run says "AGENT CHANGES DIRECTLY". v0.517, TASK-0533, ADR-0223.
- P0.219 — The twenty-first objective, the work of a person with an agent, in the words of the owner; the gate reads a
  citation in the plural, and each line of the list "Next" cites an objective. v0.518, TASK-0534.
- P0.218 — A gate keeps the section "Shipped" complete: each done row, by its words "Done at" or by its Done task, has a
  line. v0.519, TASK-0535.
- R41 — "Open project..." shows project files only, an STL file goes to "Import STL...", and a failed open says what to
  do. v0.520, TASK-0536, ADR-0224.
- K33 — One tolerance of 0.01 mm for the class of a contact, "parallel" and "redundant". v0.521, TASK-0537, ADR-0225.
- P13a — A requirement in the Document: a text, a value and its unit, references to bodies, joints and faces, and a
  status with the physical test. v0.522, TASK-0538, ADR-0226.
- K32 — A joint follows a move and an edit of its bodies, and a moved body keeps its shown name and its place in the list.
  v0.523, TASK-0539, ADR-0227.
- P11c1 — A joint at the current place of the child, a connector from numbers on each body, and "Joint" on each body.
  v0.524, TASK-0540, ADR-0228.
- R49 — The status line and the first row of the panel count the pairs of bodies that overlap with no joint between them.
  v0.525, TASK-0541, ADR-0229.
- P11d1 — The closed forms that place a body from several `planar` parents, proved by tests before the record of `planar`.
  v0.526, TASK-0542, ADR-0230.
- P11c2 — The kind `planar`, a face of the child on a face of the parent, and the free motions of each body.
  v0.527, TASK-0543, ADR-0231.
- R38a — The constraints in the view: a tree of the joints, a mark of each kind, the free motions of a selected body, and a switch.
  v0.528, TASK-0544, ADR-0232.
- R38c — "Fix here" and "Face on face": two shortcuts of a joint on the ring of a body.
  v0.529, TASK-0545, ADR-0233.
- R40 — The kind of each dimension: outside size, thickness, opening and spacing.
  v0.530, TASK-0546, ADR-0234.
- P18 — Groups of bodies, rigid by default: a group fixes each member to its first body as placed.
  v0.531, TASK-0547, ADR-0235.
- Review — The codebase review of 2026-12-13. v0.532, TASK-0548.
- P0.220 — A boolean that would give its result two parent joints or close a loop of joints is refused, and the message
  names the joint to remove first. v0.533, TASK-0549, ADR-0236.
- P11d2 — A body can have several parent joints, the first of any kind and each later one planar: a shelf board on a side,
  the back and the floor is fixed and follows each of them. v0.534, TASK-0550, ADR-0237.
- P0.221 — The actions of the panel and the armed taps of the window run in a class that a test drives, so a removed path
  makes a test fail. v0.535, TASK-0551, ADR-0238.
- P11e — An overlap of the two bodies of a joint is a fault, and their contact is not: the pair check, the pose check, the
  travel and the status line no longer exempt a joint pair. v0.536, TASK-0552, ADR-0239.
- R38b1 — A body that a joint holds gets a gizmo with its locked axes in grey, a drag of a slider and of a planar joint, and
  a card "Status" that gives how far a face that fails is. v0.537, TASK-0553, ADR-0240.
- R38b2 — A drag of the selected body that a joint holds moves it along its free motions, and the point under the press
  follows the pointer. v0.538, TASK-0554, ADR-0241.
- P23 — An agent reads the context of the person at GET /context and on the event stream, and a proposal names targets; a
  proposal with targets and no command asks the person "is this the piece?". v0.539, TASK-0555, ADR-0242.
- R39 — The desktop window sends the context of the person on each change, draws the targets of the shown proposal in amber,
  and shows a question as "Is this the piece?" with "Yes, this one". v0.540, TASK-0556, ADR-0243.
- P28 — One harness takes the builder of a scenario and its criteria as data: the bookcase, the lamp and the SIXpack are
  its fixtures, and the program eng/scenario-run prints each criterion. v0.541, TASK-0557, ADR-0244.
- P12 — SetBoxSize and SetCylinderSize rebuild the chain of a box or a cylinder; "Set size" opens from a selected face, and
  the status line says what the edit changed in the overlaps. v0.542, TASK-0558, ADR-0245.
- P25 — RemoveBody consumes a body and makes none; its joints, groups, requirements, datums, sketches and dimensions become
  unresolved, the preview and Accept name them, and "Remove" has a card and a tree of the unresolved. v0.543, TASK-0559,
  ADR-0246.
- R45 — The shelf with the person and the agent: the four examples of the review of the owner pass in the window, with a
  real agent on its fork, and the review of a fork names its targets. v0.544 to v0.547, TASK-0560 to TASK-0563, ADR-0247,
  ADR-0248.
- K31 — `SetJointLimits` sets or removes the limits of a pivot or of a slider and keeps the joint, its identifier and its
  value, and the preview names each joint whose limits change. v0.548, TASK-0564, ADR-0249.
- K30a — `CheckPrintMeasures` gives the thinnest wall of each body and the smallest gap between two bodies, exact on
  rationals, with the bodies that each measure covers. v0.549, TASK-0565, ADR-0250.
- Review — The codebase review of 2026-12-18. v0.550, TASK-0566.
- P29 — The queue of the proposals is in the session layer, so the host of the phone keeps a queue, makes previews and
  gives the window the panel of a proposal with no HTTP. v0.551, TASK-0567, ADR-0251.
- K30b — `CheckPrintMeasures` gives the pass, the fail or "undecided" of the thinnest wall and of the smallest gap against
  the value of a requirement, with the class "depends on data". v0.552, TASK-0568, ADR-0252.
- P13b, step 1 — `CheckInterference` gives each pair that is apart against the value of a requirement, the rule of a gap of
  the process. v0.553, TASK-0569, ADR-0253.
- P13b — A requirement has the kind "requirement" or "assumption", and an intended contact that no joint declares is a record
  of the Document, which the pair check reads. v0.554, TASK-0570, ADR-0254.
- P19 — A screw is data of the Document on the axis of a hole and the plane of its seat, with a table of ISO metric sizes and
  heads. v0.555, TASK-0571, ADR-0255.
- K18 — The check of a screw: the class of each body on its axis, the engagement, the seat of the head and a blocked tip.
  v0.556, TASK-0572, ADR-0256.
- R51 — The window draws each screw as lines of two cylinders over the view. v0.557, TASK-0573, ADR-0257.
- P0.222 — The PDF and the DXF file draw the dimension lines as the SVG file. v0.558, TASK-0574.
- P0.223 — GetJoints names each joint with no live parent or child as unresolved. v0.559, TASK-0575.
- P0.224 — The word "goes" of a removed body moves past the texts and controls of the proposal. v0.560, TASK-0576.
- R50 — A ring of a body with no room for each tool turns by a swipe. v0.561, TASK-0577, ADR-0261.
- P20 — An instance of a body follows the shape of its source at its own placement (part P20a). v0.562, TASK-0578, ADR-0262.
- K21 — A linear, a grid and a radial pattern of a body give instances in one step. v0.563, TASK-0579, ADR-0263.
- K20 — A query checks that a cylinder of a tool on the axis of a screw is free. v0.564, TASK-0580, ADR-0264.
- P20b — An instance becomes a body with the shape of its source at the step. v0.565, TASK-0581, ADR-0265.
- R29 — A drag of the arrow of a selected face changes the size of its box or cylinder, or the distance of its extrude. v0.566,
  TASK-0582, ADR-0266.
- R28 — An agent script builds three modules of a bookcase by connectors, checks them, and proposes a wider module. v0.567,
  TASK-0583, ADR-0267.
- K6c — The window exports the live bodies as one STEP file with "Export STEP...". v0.568, TASK-0584, ADR-0268.
- Review — The codebase review of 2026-12-18 (b). v0.569, TASK-0585.
- K6d — The solid of a body in the STEP file has the name of the body. v0.570, TASK-0586, ADR-0269.
- K6e — A whole ring of a cylinder of the design is one cylindrical face in the STEP file. v0.571, TASK-0587, ADR-0270.
- K6f — A band of an arc of the design is one cylindrical face between two arcs in the STEP file. v0.572, TASK-0588, ADR-0271.
- K6g — A band of a cylinder that a cut along the axis opened is one cylindrical face in the STEP file. v0.573, TASK-0589, ADR-0272.
- Review — The codebase review of 2026-12-19. v0.574, TASK-0590.
- P0.225 — A vertex that the STEP file moves to the circle is the corner of three faces only. v0.575, TASK-0591, ADR-0272.
- P0.226 — A STEP reader of another vendor reads the sample files in the pipeline. v0.576, TASK-0592, ADR-0273.
- P0.227 — A hidden body counts in the gaps while "Hidden too" is on. v0.577, TASK-0593.
- P0.228 — The gate of the self-review reads each task that the ledger names, whatever its status. v0.578, TASK-0594.
- P0.229 — A skipped emulator job fails the comparison of the determinism hashes. v0.579, TASK-0595.
- P0.230 — The replay of the fork of the agent carries no token of the commit of the person. v0.580, TASK-0596.
- P0.231 — The phase of each Done task names a row of the roadmap. v0.581, TASK-0597.
- P0.232 — A test holds the rule that the fork of the agent sends no event to a client. v0.582, TASK-0598.
- P0.233 — ADR-0220 states the second backend that a replay of the fork holds, and a test counts it. v0.583, TASK-0599.
- P0.234 — The gate checks each objective that an item of the list "Next" cites over two lines. v0.584, TASK-0600.
- P0.235 — A test ties the payloads of the joint events to /schema/events. v0.585, TASK-0601.
- Review — The codebase review of 2026-12-19 (b). v0.586, TASK-0602.
- P0.236 — The install of the STEP reader has one more attempt after a fault of the npm registry. v0.587, TASK-0603.
- P0.237 — Each check of the life cycle in the job of the emulator reads the log after its step. v0.588, TASK-0604.
- P0.238 — A test refuses a joint on a datum with a fault, and compares the faces bit for bit. v0.589, TASK-0605.
- P0.239 — A test records that the check of a mesh takes a closed mesh whose triangles face in. v0.590, TASK-0606.
- P0.240 — GetBodyInfo, GetBodies and the snapshot give the origin of a body. v0.591, TASK-0607.
- P0.241 — The join of the tiles reads two turns of a union, not each vertex. v0.592, TASK-0608.
- P0.242 — The join of the tiles reads the token of its query. v0.593, TASK-0609.
- P0.243 — The phone gives the hash of the current probe: R-0090 closes. v0.594, TASK-0610.
- P0.244 — The home screen of "Start" keeps its way back after the picker of the phone; steps 8, 13 and 14 pass on the S23 Ultra. v0.595, TASK-0611.
- P0.245 — Steps 15 and 16 of the phone pass on the S23 Ultra, and R-0097 closes. v0.596, TASK-0612.
- P0.246 — Section 7 of ADR-0006 gives the true window of the cache of the bus. v0.597, TASK-0613.
- P0.247 — The gates of the repository and the slowest tests of the engine run on Linux only. v0.598, TASK-0614, ADR-0275.
- Review — The codebase review of 2026-12-20. v0.599, TASK-0615.
- P0.248 — The long checks run their long part after the serial section of the session. v0.600, TASK-0616, ADR-0276.
- P0.249 — A command that does not commit releases each solid that its handler made. v0.601, TASK-0617, ADR-0277.
- P0.250 — The result of a query is a reference type, so a failed query gives no value. v0.602, TASK-0618, ADR-0278.
- P0.251 — A read of the session gets a view of the Document that the end of the section closes. v0.603, TASK-0619, ADR-0279.
- P0.252 — The tests of the judge hold a failed read of a test file and the steps of the workflow. v0.604, TASK-0620.
- P0.253 — A run of the relaunch on the S23 Ultra shows the fix of the crash at a start. v0.605, TASK-0621.
- P0.254 — The steps of the phone that waited run by adb on the S23 Ultra. v0.606, TASK-0622.
- P0.255 — The build output of the desktop holds no native file of a 32-bit runtime. v0.607, TASK-0623.
- P0.256 — The answers of the owner on the thirteen questions of the open findings. v0.608, TASK-0624.
- P0.257 — The missing tests of the open findings V84, V246, T209 and T207. v0.609, TASK-0625.
- P0.258 — On main the judge of the write set starts at the last commit that it passed (T32). v0.610, TASK-0626.
- P0.259 — The answers on E84 and V242: a broken journal and the read of the screws. v0.611, TASK-0627.
- P0.260 — The session owns its command bus, and the Document holds it with no static table (E24 part 2). v0.612, TASK-0628.
- P0.261 — The reserved markers IBRepOps and IFeatureIdMap leave Engine.Contracts (C1). v0.613, TASK-0629.
- P0.262 — The order of assembly decides a convex prism in a passage before the sweeps (E262). v0.614, TASK-0630.
- P0.263 — The pause of the snapshot of a new subscriber is measured, and the snapshot stays under the lock (P1). v0.615, TASK-0631.
- P0.264 — The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames (V15). v0.616, TASK-0632.
- P0.265 — A gate follows each value that becomes a diagnostic code back to a registered code (T143). v0.617, TASK-0633.
- P0.266 — The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step (R-0103). v0.618, TASK-0634.
- P0.267 — Each number of the outputs of a command and of the result of a query declares its unit (R-0053). v0.619, TASK-0635.
- P0.268 — The tap of computer use on Reject works, and R-0100 closes as not reproduced. v0.620, TASK-0636.
- R34 — The phone opens a project file through the document picker of Android, saves it with "Save" and "Save as...", and
  writes it at the pause and at the background; R-0056 closes. v0.621, TASK-0508, ADR-0205.
- P0.269 — The first pages for the owner exist, and the documents hold no known false sentence. v0.622, TASK-0637.
- P0.270 — The new charter of one page is in force, with its limits and the table of the old numbers. v0.623, TASK-0638, ADR-0288.
- P0.281 — The charter names no person and no company. v0.624, TASK-0639.
- P0.271 — The owner gave the go: the order of work, the tool of the two lanes and the rules of the run are in the repository.
  v0.625, TASK-0640, ADR-0289.
- P0.290 — The gate of the citations does not read the worktrees of other sessions. v0.626, TASK-0641.
- P0.291 — Two scheduled tasks of the Claude app start the sessions of the lanes again, with `lane.js due`. v0.627, TASK-0642.
- P0.292 — A merge waits for the quick check of the PC, and GitHub runs each test after the merge. v0.628, TASK-0643, ADR-0290.
- P0.272 — The plan, its sheets and the accepted mock-up are in the repository. v0.629, TASK-0644.
- P0.294 — Four lanes work at the same time, two for each list of rows. v0.630, TASK-0646, ADR-0291.
- P0.295 — The triangles of a hole follow a new size of a box or of a cylinder. v0.631, TASK-0647.
- P0.282 — The three programs that check our numbers have a pin and a checked download. v0.632, TASK-1200, ADR-0600.
- P0.276 — A folder starts the desktop with a double click, with no .NET on the PC. v0.633, TASK-1600.
- P0.273 — Projects that v0.622 wrote open at each test with the same design. v0.634, TASK-0800.
- P0.293 — The slow tests that the owner does not want are gone, and small tests hold their rules. v0.635, TASK-0645.
- P0.296 — Five rules make the run fast and stop work that is done two times. v0.636, TASK-0652.
- B2.0 — The expected answers of block B2: the units, five bad data sheets and a thin wall. v0.637, TASK-0649.
- B3.0 — The expected answers of the rounds and the chamfers. v0.638, TASK-0650.
- B4.0 — The expected answers of a hollow part. v0.639, TASK-0651.
- B6.0 — The expected answers of "Répéter" and "Miroir" exist before their code. v0.640, TASK-1201.
- S6.0 — The expected answers of a moving wire and of the power of a motion exist before their code. v0.644, TASK-1602.
- P0.283 — The test of the emulator waits before Back, so Android does not lose the key. v0.643, TASK-1601.
- S5.0 — The expected answers of parts, wires and box exist before their code. v0.642, TASK-1611.
- P0.284 — A gate finds the code and the documents that nobody uses. v0.641, TASK-0648, ADR-0292.
- Review — The codebase review of 2026-11-14 (c). v0.351, TASK-0366.
- P0.143 — The low findings of the codebase review of 2026-11-11: a triangle of zero area adds no edge, and a mesh of
  more than 100 000 triangles finds its edges on the thread pool. v0.332, TASK-0345, ADR-0121.
- Review — The codebase review of 2026-11-12. v0.333, TASK-0349.
- R20b1 — "Dimensions" is a segment of the ring of a body, with the state of a tool in use while the dimensions are on.
  v0.334, TASK-0348, ADR-0122.
- P0.144 — The medium and low findings of the codebase review of 2026-11-12: the sketch that made a body stays after
  three cuts, one tap on a row gives one action, two colours fade with the ring, and a T-vertex inside a closed flat face
  draws no line. v0.335, TASK-0350, ADR-0123.
- R20b2 — After a Hide the selection goes to a visible neighbour, and the status line shows "N hidden · Show", which lists
  the hidden bodies and shows one or each. The ring of the document waits for the owner (R-0064). v0.336, TASK-0351,
  ADR-0124.
- R20c — Each dimension says what it measures: "Overall" in a grey for the whole, the name of the selected body in the
  colour of the selection, each label on a plate outside its box, and no plate under the status line, the ring or the
  history arc. Only a board shows its thickness. v0.337, TASK-0352, ADR-0125.

## Track 0 — Foundations

This track removes each condition that blocks other work.

| Phase | Content | Evenings |
|---|---|---|
| P0.1 | A released SDK pin | 1–2 |
| P0.2 | The charter and each operational rule | 3–4 |
| P0.3 | Remove both dispatch switch statements. One handler catalog. | 3–5 |
| P0.4 | Make each governance rule mechanical. ADR front matter, the register gate, the marker gate, the dependency direction gate. | 4–6 |
| P0.5 | Salvage the unmerged branch. Renumber. Merge the hosting factory. | 2–3 |
| P0.6 | A gate on Windows, Linux and macOS. | 2–3 |
| P0.7 | The write-set check. Compare each changed file against the write set of the active task. | 1–2 |
| P0.8 | Correct the status vocabulary, the register limit and one false statement. | 1 |
| P0.9 | Clean each branch, worktree and stash. Run the gate on each push. | 1 |
| P0.10 | A licence notice and a verified checksum for the native payload. | 1 |
| P0.11 | Decide each open question that does not need new work. | 1 |
| P0.12 | Correct the forbid rule. Run the write-set gate on each commit. | 1 |
| P0.13 | One serial boundary for commands, queries and snapshots. TASK-0034. | 2–3 |
| P0.14 | The version counts applied commands. ADR-0020, TASK-0035. | 1–2 |
| P0.15 | A host refuses to start without the native backend. TASK-0036. | 1–2 |
| P0.16 | An operation consumes its operands. ADR-0021, TASK-0037. | 2–3 |
| P0.17 | The write-set check runs outside the test assembly. TASK-0053. | 1 |
| P0.18 | The judge and the contract gate close the holes of the fifth review. TASK-0057. | 1–2 |
| P0.19 | The address guard, the session guard and the consumed list close their gaps. TASK-0058. | 1 |
| P0.20 | The surface is a library, and `engine-api-http` is its program. ADR-0019, TASK-0038. | 2–3 |
| P0.21 | The desktop host owns a session and serves the surface. ADR-0019, TASK-0054. | 1–2 |
| P0.22 | `/schema/events` gives the payload fields of each kind. ADR-0008 §9, TASK-0055. | 1 |
| P0.23 | The judge judges each change of a merge, and its tests hold each rule. TASK-0061. | 1–2 |
| P0.24 | The hosts refuse each bracket form, stop well, and own their session. TASK-0062. | 1–2 |
| P0.25 | The gates that read the repository run from a build of main. TASK-0064. | 3–4 |
| P0.26 | The checks from main take no input of the build from the judged checkout, and the judge reads each change of a merge. TASK-0066. | 2–3 |
| P0.27 | The hosts stop within a short limit, give a code for each failure of the start, and write compact JSON. TASK-0067. | 1 |
| P0.28 | The test step cannot be emptied by a file that is not a gate file, and the gates see what MSBuild evaluates. TASK-0073. | 2–3 |
| P0.29 | The subscription reports and isolates its failures, and the renderer survives a resize, an old device and a bad camera. TASK-0074. | 2–3 |
| P0.30 | No file outside the gate files can empty a test project, and the gates read MSBuild names as MSBuild does. TASK-0078. | 2–3 |
| P0.31 | A stop waits for a running command, and the present path is checked for hazards. TASK-0079. | 2 |
| P0.32 | The desktop uses a binding with SDL 3.2 or later. TASK-0081. | 1–2 |
| P0.33 | A codebase review follows the product milestones. TASK-0083. | 1 |
| P0.34 | No file outside the gate files can replace the test framework of a test project. TASK-0088. | 1 |
| P0.35 | The gates bind the names that the compiler and MSBuild bind, and the archive and the review counter check their links. TASK-0089. | 2–3 |
| P0.36 | A name is a JSON string of well-formed text, the server disposes at each stop, and the desktop ends a text field at a click on the scene. TASK-0090. | 2–3 |
| P0.37 | An open applies each entry of the document file and gives its version, or refuses the file. TASK-0096. | 1 |
| P0.38 | The test framework gate reads each source and each alias that MSBuild compiles into a test project. TASK-0097. | 1 |
| P0.39 | The gates read the names, the packages and the assemblies that the build binds, and the review counter reads each heading. TASK-0098. | 2–3 |
| P0.40 | The document file keeps each complete line and each held file, and the pad applies to the current selection. TASK-0099. | 3–4 |
| P0.41 | The test framework gate reads the output path and each MSBuild file of a test project. TASK-0105. | 1 |
| P0.42 | The sketch refuses an identifier that it holds, and the pads of the sketch follow the state that they act on. TASK-0106. | 3–4 |
| P0.43 | The gates read the target name, the root folders and each text file, and a host test waits for its file. TASK-0107. | 2–3 |
| P0.44 | No MSBuild element gives a client the assembly name of another project (T88 of the codebase review of 2026-10-30). TASK-0112. | 1 |
| P0.45 | The sketch keeps read-only lists and refuses each identifier that the log holds, and the gates read the forms of the thirteenth review (E94 to E96, T89 to T95). TASK-0114. | 2–3 |
| P0.47 | The pads of the sketch follow their values, and the desktop meshes each body one time for each frame (V46 to V50, R-0043; after R9). TASK-0118. | 2–3 |
| P0.46 | The native wrapper frees each buffer with its allocator, and the binder and the endpoint read numbers and versions as the schema says (E11, E14, E16, R-0043; the plan of 2026-10-30). TASK-0115. | 2–3 |
| P0.48 | A solve keeps each radius of a circle positive (E97 of the codebase review of 2026-10-30 (b); before K2e). TASK-0121. | 1–2 |
| P0.49 | The engine, the surface and the gates close the forms of the fourteenth review (E98 to E101, T96 to T102; after K2e; E99 and E100 after Q1). TASK-0123. | 3–4 |
| P0.50 | The gizmo stays in front of the eye, and the overlay keeps each visible part of a line (V51 to V55; after K2e; V53 after Q2). TASK-0124. | 2–3 |
| P0.51 | A radius at the noise level does not solve, and the check of the tasks binds the real gate files (E102, T103 of the codebase review of 2026-10-31; before R11a). TASK-0130. | 1–2 |
| P0.52 | The engine, the surface and the gates close the forms of the fifteenth review (E103 to E105, T104 to T109; after R11a). TASK-0132. | 3–4 |
| P0.53 | The pad of an angle takes degrees, and the tools and the window follow the review (V56 to V62; after R11a). TASK-0133. | 2–3 |
| P0.54 | The log of the Document is read-only, a cancelled replay is a cancellation, and a query of a lost body gives an error (E26, E29, E32 of R-0036). TASK-0135. | 1 |
| P0.55 | An exception of a handler in a replay is a divergence, and a replay needs a backend (E28, E30 of R-0036). TASK-0136. | 1 |
| P0.56 | The command line checks a name before the backend, and the comments of the replay are true (E37, E31 of R-0036). TASK-0137. | 1 |
| P0.57 | The reason of a native library that does not load separates a missing file from a platform with no payload (E38 of R-0036). TASK-0138. | 1 |
| P0.58 | The schema of the backend is in the list of the surface, and it gives the identity of the backend (E35 of R-0036). TASK-0139. | 1 |
| P0.59 | A sink of events does not throw, and a test holds each sink to it (E18 of R-0033, Q4 of 2026-10-04). TASK-0140. | 1 |
| P0.60 | The open follows the replay, the adds follow the solver, and the comments of the cache are true (E106 to E112 of the codebase review of 2026-10-31 (b); after R11b). TASK-0142. | 2–3 |
| P0.61 | The gates read disabled text, the routes of the test host, each sink, and the next forms of the fifteenth review (T110 to T116; after R11b). TASK-0143. | 2–3 |
| P0.62 | An arc ends within a pixel of its start, and Escape cancels a press on a handle before the slop (V63, V64; after R11b). TASK-0144. | 1 |
| P0.63 | The store of the assets takes only a true name and gives a code for each error, and an arc follows the solver (E113 to E118 of the codebase review of 2026-10-31 (c); after V2). TASK-0149. | 2–3 |
| P0.64 | The pin rules read each imported file, the sink gate reads the desktop, and the next forms of the sixteenth review fail (T117 to T122; after V2). TASK-0150. | 2–3 |
| P0.65 | A cancelled press gives nothing, and the mark of the snap is where the point goes and only while a finger is down (V65 to V67; after V2). TASK-0151. | 1–2 |
| P0.66 | The lag test of the events fills the queue of the subscriber with a count and no timing (register entry R-0047). TASK-0154. | 1 |
| P0.67 | Each runner hashes a native replay with geometry and solved sketches, and a last job compares the hashes (anti-objective 16, register entry R-0023). TASK-0156. | 1 |
| P0.68 | The PNG reader refuses each error of the decompressor, so an image cannot stop the desktop (V68 of the codebase review of 2026-11-01; before the next product phase). TASK-0159. | 1 |
| P0.69 | The export reads the document file only, the store takes parallel puts, and each edge of the export and the calibration gives a code (E119 to E124; after the next product phase). TASK-0160. | 2–3 |
| P0.70 | The comparison refuses an empty hash, the pin rules read a global reference, and the next forms of the seventeenth review fail (T123 to T126; after the next product phase). TASK-0161. | 1–2 |
| P0.71 | A proposal gives a simple polygon, the taps of a calibration reach it, and the image actions follow their refusals (V69 to V73; after the next product phase; V69 after Q3). TASK-0162. | 2–3 |
| P0.72 | A datum and a reference of a sketch refuse a frame or a point that is not finite, and give their warnings and codes as a body does (E125 to E127 of the codebase review of 2026-11-03; after K0h; E126 after Q3 and E127 after Q2). TASK-0169. | 1–2 |
| P0.73 | The mark of the snap during a calibration, the cost of the snap to an intersection, and the next forms of three gates (V74, V75, T127 to T129; after K0h). TASK-0170. | 1–2 |
| P0.74 | A put of an asset waits for a name that another program holds, and does not replace a name that it cannot read (register entry R-0050). TASK-0172. | 1 |
| P0.75 | The walk of the planes repeats until no datum and no sketch changes, and an edit of a sketch takes the record of the walk (E128 and E129 of the second codebase review of 2026-11-03; before R13 by the order of the owner). TASK-0176. | 1–2 |
| P0.76 | A sketch on a face looks from the side of the eye, the arm of a face ends with a new sketch, a datum on a short side has axes of the length 1, and the next forms of three gates (V76, V77, E130, T130 to T132; after R13). TASK-0177. | 2–3 |
| P0.77 | The far plane of the camera of the desktop follows the box of the visible bodies, so a model larger than 1000 mm shows whole (register entry R-0051; the owner, 2026-11-04, before P0.76). TASK-0179. | 1 |
| P0.78 | The far plane holds each visible body from the eye, and the dimension overlay keeps its labels apart and inside the window, follows a drag and reads the boxes once for each change (V78 to V84 of the codebase review of 2026-11-05; after the next product phase; V83 after Q2). TASK-0181. | 2–3 |
| P0.79 | A datum on a diagonal subnormal side has unit axes, the walk of the planes gives its sketches in the order of the log, and the next forms of three gates (E131 to E133, T133 to T135; after the next product phase). TASK-0182. | 1–2 |
| P0.80 | A gate fails when an open task plans an ADR number that another ADR file or another open task has (register entry R-0052; the owner, 2026-11-05, before P8h). TASK-0187. | 1 |
| P0.81 | A press and a release of the mouse take the place of the cursor, not the last place of a motion (register entry R-0043; the owner, 2026-11-05, before the codebase review). TASK-0188. | 1 |
| P0.82 | A document whose log holds a datum on a face that a cut removed opens again (E134 of the codebase review of 2026-11-05 (b); before the next product phase). TASK-0190. | 1 |
| P0.83 | A press of a hand keeps its place, the far plane holds the images, and a drag queries no size in each frame (V85 to V87 of the codebase review of 2026-11-05 (b); after the next product phase). TASK-0191. | 1–2 |
| P0.84 | The kept solids belong to one Document, the faces of the kernel keep their holes, and the next forms of five gates fail (E135 to E141, T136 to T140 of the codebase review of 2026-11-05 (b); after the next product phase). TASK-0192. | 2–3 |
| P0.85 | Each hole of a face has its owner, the STEP export refuses what a strict reader refuses, and the session of the desktop holds an open (E142 to E151 of the codebase review of 2026-11-06; after the next product phase). TASK-0197. | 2–3 |
| P0.87 | An export of the command line refuses a file that is its own document file, so the document stays (finding 1 of the review of Codex of v0.198, high; before the next product phase). TASK-0220. | 1 |
| P0.88 | An export of the command line resolves a link of each folder of its paths, and a path that is not valid gives its code (findings 1 and 2 of the review of Codex of v0.200, high and medium; before the next product phase). TASK-0221. | 1 |
| P0.89 | A void on the plane of a distant face is written, a replay and an export know an assembly, and two gates read the transitive form (E152 to E155, T145, T146 of the codebase review of 2026-11-06 (b); after the next product phase). TASK-0224. | 2–3 |
| P0.90 | The start again keeps an unsaved document, a window that does not open gives a code, and the flush holds its place (V91 to V96 of the codebase review of 2026-11-06 (b); after P0.89). TASK-0225. | 1–2 |
| P0.91 | The review gate counts each product phase, and the export, the host and three checks hold their next forms (E156, E157, T147 to T151 of the codebase review of 2026-11-06 (c); after the next product phase). TASK-0231. | 2 |
| P0.92 | The start again sees the commands of the stop, and the panel and the phone hold their next forms (V97 to V103 of the codebase review of 2026-11-06 (c); after P0.91). TASK-0232. | 2 |
| P0.93 | The smoke test of the emulator gives the cause of a start that fails: the versions of the workload, of the emulator and of the image, the output of the start, and the lines of Android about the program (the emulator job of v0.217 failed with no change of code). TASK-0235. | 1 |
| P0.94 | The key Escape goes back from the face to its body, and the button "Sketch on face" ends the arm of Face (findings 1 and 2 of the review of Codex of v0.221, medium; R12a only just shipped, and its ledger entry states the first as done). TASK-0237. | 1 |
| P0.95 | The smoke test of the emulator gives the exception of the program as public annotations: one notice for the start, no notice for the lines of the hash, and the line "ended" as the text of the failure (the emulator job of the run of main of v0.222 ended the program with an exception that no annotation showed). TASK-0239. | 1 |
| P0.96 | A save to a new name keeps a handle on the document at each moment (E162 of the codebase review of 2026-11-06 (d), high; before the next product phase). TASK-0241. | 1 |
| P0.97 | The readers of a file, the pin rule, the smoke test and the ledger hold their next forms (E158 to E161, E163, T152, T153, T155 to T159 of the codebase review of 2026-11-06 (d); after the next product phase). TASK-0242. | 2 |
| P0.98 | A cancelled finger ends, the activity tells its starts, and the face and the texts hold their next forms (V104 to V111 of the codebase review of 2026-11-06 (d); after P0.97). TASK-0243. | 2 |
| P0.99 | The activity of the phone may start again in its process: the hint of SDL that lets a later create go on, and two more changes of the configuration (V105, the cause of the failures of the emulator job; ADR-0079). TASK-0247. | 1 |
| P0.100 | A second session of the phone in its process makes its window (V112 of the codebase review of 2026-11-06 (e), high; before the next product phase). TASK-0250. | 1 |
| P0.101 | A failed delete, an edge of three faces, the ledger, two gates and the smoke test hold their next forms (E164 to E166, T160 to T164 of the codebase review of 2026-11-06 (e); after the next product phase). TASK-0251. | 1–2 |
| P0.104 | A failure of the window of the phone and a new create of its activity name their cause: the text of SDL, the lines of Android about a relaunch, and a wider wait in the test of V109 (the failed run 42313242154). TASK-0256. | 1 |
| P0.103 | The session of a destroyed activity ends before its window, and a session waits for the window of an earlier one (the failed run 42308415060 of `main`; before the next product phase). TASK-0255. | 1 |
| P0.105 | The check of an open reads the store of the assets (E167 of the codebase review of 2026-11-07, high; before the close of P9c). TASK-0262. | 1 |
| P0.106 | A failed copy, a test of the faces, the STL reader, the command line, two gates and the affects fields hold their next forms (E168 to E171, T165 to T167 of the codebase review of 2026-11-07; after P9c). TASK-0263. | 2 |
| P0.107 | The chips, the ring and the collapsed panel hold their next forms (V119 to V123 of the codebase review of 2026-11-07; after P0.106). TASK-0264. | 2 |
| P0.108 | A lost surface of a destroyed activity ends the session quietly, and the activity names its change (V124 of the codebase review of 2026-11-07, high; before the close of P9c). TASK-0265. | 1 |
| P0.109 | The wait of the phone checks its turn, the STL reader keeps the results of v0.243, and the test sheet says what the phone keeps (E172, E173 and E174 of the codebase review of 2026-11-07 (b), high; before the next product phase). TASK-0269. | 1–2 |
| P0.110 | The import of a chosen STL reaches only its new part, and an open by name ends the home screen (V125 and V126 of the codebase review of 2026-11-07 (b), high; after P0.109, before the next product phase). TASK-0270. | 1–2 |
| P0.111 | The home screen, the rows, the chips, the dialog and three comments hold their next forms (V127 to V133 of the codebase review of 2026-11-07 (b); after the next product phase). TASK-0271. | 1–2 |
| P0.112 | The phone, the reader, the APK check, the gates and the roadmap hold their next forms (E175 to E179, T168 to T173 of the codebase review of 2026-11-07 (b); after P0.111). TASK-0272. | 2 |
| P0.113 | The name of the solid keeps the results of v0.250, and the test sheet says how the size comes back (the review of Codex of v0.254, high; after R16e, before the next product phase). TASK-0274. | 1 |
| P0.114 | The tests of the home state of the desktop run in one collection, so an open of one class does not end the home screen of another (run 42371538462 on macOS). TASK-0278. | 1 |
| P0.115 | The reader gives the result of each earlier reader that accepted a file, and the ring of a sketch keeps each tool in reach (E180, E181 and V134 of the codebase review of 2026-11-07 (c), high; before the next product phase). TASK-0280. | 1–2 |
| P0.116 | The size limit, the lost surface, the taps over a window, the portrait ring and the host warnings hold their next forms (E183, E184, V135, V136 and T174 of the codebase review of 2026-11-07 (c); after the next product phase). TASK-0281. | 1–2 |
| P0.117 | The asset verb, the second ring, three comments and the dialog filter hold their next forms (E185, V137, V138 and V139 of the codebase review of 2026-11-07 (c); after P0.116). TASK-0282. | 1 |
| P0.118 | The ring of a sketch sees the windows that come after it in the frame, and a window of the sketch at the left does not pull it under the panel (two leads of the review of Codex of v0.265, medium). TASK-0284. | 1 |
| P0.119 | The platform step builds its probe in the host of the phone and reads its analyzer switches, and the proposal of K5c gives the volume of the sphere (the reviews of Codex of v0.266, medium, and v0.268, low). TASK-0285. | 1 |
| P0.120 | A surface lost while the phone engine starts ends the engine as the background does, and the document stays (the audit of Codex of the phone host at d5209a2, high; before the next product phase). TASK-0286. | 1 |
| P0.121 | Each query of a surface checks its result, and a device that fails to start frees what it made (the review of Codex of v0.271, high and medium; before the next product phase). TASK-0287. | 1 |
| P0.122 | The HTTP answer of a save lists its warnings, as W-IO-OLD-FILE-KEPT (finding E164 of the codebase review of 2026-11-06 (e); the owner, 2026-11-08). TASK-0291. | 1 |
| P0.123 | The main function of a stale session of the phone does not return, and a native crash gives its stack (V141 of the codebase review of 2026-11-08, high; before the next product phase). TASK-0294. | 1 |
| P0.124 | A solid mesh with inward triangles is refused, and a file too large for the store gives the code of the store (E186 and E190 of the codebase review of 2026-11-08; after the next product phase). TASK-0295. | 1 |
| P0.125 | Five comments and messages, the cleanup of a failed device, the second ring and two gates hold their next forms (E187 to E189, E191, E192, V140, T175 and T176 of the codebase review of 2026-11-08; after P0.124). TASK-0296. | 1 |
| P0.126 | The test of a cut by a sphere has a time limit that a slow runner keeps (the failed main run 42445348622 of v0.282). TASK-0300. | 1 |
| P0.127 | The identifier of a reference endpoint, the volume of a very small solid, the markers of a conflict and the width of the main panel hold their next forms (E193, E194, T177 and V142 of the codebase review of 2026-11-08 (b)). TASK-0302. | 1 |
| P0.128 | The filter of a subnormal value, the gate of the host, the stale check, ADR-0079 item 5, the end of an engine on a lost device and the test of V141 hold their next forms (E195, E196, T178, V143, V144, V145 and T179 of the codebase review of 2026-11-08 (b); after P0.127). TASK-0303. | 1 |
| P0.129 | The status line leaves Frame and Home free on each display (V146 of the codebase review of 2026-11-08 (c), high, before the next product phase). TASK-0310. | 1 |
| P0.130 | The dimension lines take the up axis of the camera, and the top bar, the comment of the panel and the comments of the yaw and the pitch hold their next forms (V147, V149, V150 and V151 of the codebase review of 2026-11-08 (c); after R16n). TASK-0311. | 1 |
| P0.131 | The register accepts the image test on Ubuntu only (R-0040, the owner, 2026-11-09), and R-0056 holds the project file of the phone (Q4 A of P9g). TASK-0317. | 1 |
| P0.132 | The small Vulkan findings of R-0022, R-0030 and R-0027 (V2, V3, V4 and V7 parts 1 to 5), the first part of the cleanup that the owner chose on 2026-11-09 before the codebase review. TASK-0319. | 1 |
| P0.133 | The small gate holes of R-0031 (T4 marker, T5, T7, T10, T13, T17, T23 and the response file), the second part of the cleanup that the owner chose on 2026-11-09. TASK-0320. | 1 |
| P0.134 | The small engine findings of R-0027, R-0028, R-0033 and R-0036 that need no contract change and no new code (E5, E12, T2, E22, parts of E24 and E17), the third part of the cleanup that the owner chose on 2026-11-09. TASK-0321. | 1 |
| P0.135 | The test of the window hold of the session turns survives a busy runner (the failed run 42543751923 on main). TASK-0322. | 1 |
| P0.136 | The medium and low findings of the codebase review of 2026-11-09 (V152 to V157 and E197; V158 after the answer of the owner), after the next product phase. TASK-0324. | 1 |
| P0.137 | "Open project..." shows "Project or STL" first, and an STL file chosen there goes to the import (ADR-0106; the order of the owner of 2026-11-09 after P9g). TASK-0328. | 1 |
| P0.138 | The high finding of the codebase review of 2026-11-09 (b): Accept of the agent arc takes a tap in the default window (V159), before the next product phase. TASK-0330. | 1 |
| P0.139 | The medium and low findings of the codebase review of 2026-11-09 (b) (V160 to V163, E198, E199 and T180), after the next product phase. TASK-0331. | 1 |
| P0.140 | The high finding of the codebase review of 2026-11-10: a pocket from a datum on a moved or turned face opens the face in the owned kernel (E200), before the next product phase. TASK-0338. | 1–2 |
| P0.141 | The medium and low findings of the codebase review of 2026-11-10 (V164, E201, V165 and T181), after the next product phase. TASK-0339. | 1 |
| P0.142 | The 2D drawing of a part has a date in the charter: objective 18, ADR-0118 and the rows R21, K9, R22 and P10 to P10c (the answers of the owner of 2026-11-10 to Q1 to Q5 of the renders of a drawing). TASK-0343. | 1 |
| P0.143 | The low findings of the codebase review of 2026-11-11 (V166 and V167, the edge lines of R18b), after the next product phase. TASK-0345. | 1 |
| P0.144 | The medium and low findings of the codebase review of 2026-11-12 (V168 to V171: the sketch of a body after three cuts, one tap with two actions, two colours that do not fade, and a T-vertex inside a closed flat face), after the next product phase. TASK-0350. | 1 |
| P0.145 | Assemblies with joints and their geometric checks have a date in the charter: objectives 11 and 16, ADR-0126, the proposal `docs/proposals/2026-11-12-assembly-with-ai.md`, and the rows K10 to K14, P11 to P14, R23 and R24 (the answers D1 to D7 of the owner of 2026-11-12). TASK-0353. | 1 |
| P0.146 | The medium and low findings of the codebase review of 2026-11-14 (V173 to V177: plates under later windows, the list of the hidden bodies on a small landscape display, the edge lines of a turned T-vertex, a stuck plate at the top edge, and the text of a step by the name of its command), after the next product phase. TASK-0356. | 1 |
| P0.147 | The medium and low findings of the codebase review of 2026-11-14 (b) (V178 to V180: "Undo" of the line after an accept, plates under the arc of a proposal, and the checks of Reject and Accept of the mix test), after the next product phase. TASK-0362. | 1 |
| P0.148 | The medium and low findings of the codebase review of 2026-11-14 (c) (V181 to V184: the whole caption under the arc is cut, the count for "Undo" one frame late, the corners of a moved block of lines, and the ends of the arc on "Edit sketch"), after the next product phase. TASK-0367. | 1 |
| P0.149 | The high findings of the codebase review of 2026-11-14 (d) (V185 to V187: a sketch in a flat view, the ends of the arc on the tools of a small landscape display, and the test of V160), before the next product phase. TASK-0373. | 1 |
| P0.150 | The medium and low findings of the codebase review of 2026-11-14 (d) (V188 to V190: a zoom in a flat view, the pull of the edge lines of a flat view, and the rows in the first frame of a proposal), after the next product phase. TASK-0374. | 1 |
| P0.151 | The high findings of the codebase review of 2026-11-14 (e) (E202, E203 and V191: the outline of a cut side, a cylinder turned by 180 degrees, and Frame under the window of the live sketches; with E204, the circle of an edge of a cut side, which the same fix needs), before the next product phase. TASK-0379. | 1 |
| P0.152 | The medium and low findings of the codebase review of 2026-11-14 (e) (T182 and E205: the test of the circles of a Document, and a flat end; E204 went to TASK-0379), after the next product phase. TASK-0380. | 1 |
| P0.153 | Each class of the image tests that creates a Vulkan device runs in one collection, so no two devices are created at the same time (R-0062). TASK-0382. | 1 |
| P0.154 | On macOS the Command key gives the modifier of the shortcuts, and the command line shows "Cmd K" (R-0060, ADR-0150). TASK-0385. | 1 |
| P0.155 | The questions before P10 are a record (`docs/proposals/2026-11-14-the-sheet-in-the-document.md`), and register entry R-0067 holds them for the owner. TASK-0386. | 1 |
| P0.156 | A free size or a reference on the line of a value that the view shows does not show again (ADR-0151), from the picture of the Bracket from the front after R22c. TASK-0387. | 1 |
| P0.157 | On a small landscape display the arc of a proposal is right of the rows on a smaller ring, and each part of a proposal hides the tools under it (R-0066, ADR-0152). TASK-0388. | 1 |
| P0.158 | The high finding of the codebase review of 2026-11-15 (E206: the fixed lengths of a sketch at each read, at a cost that grows with the fourth power of its size), before the next product phase. TASK-0391. | 1 |
| P0.159 | The low findings of the codebase review of 2026-11-15 (E207 to E210, V192 and V193: the scale of the fixed lengths, the reader of the lines of K9, two faults of form, the ends of an edge in two parts, and the modifier keys of macOS), after the next product phase. TASK-0392. | 1 |
| P0.160 | The answers of the owner of 2026-11-15 to the design file of the assemblies and of the work with an agent (`docs/proposals/2026-11-15-assembly-and-agent-design.md`): ADR-0157, the rows K15 to K22, P15 to P20 and R25 to R29, the new order, and the one register entry R-0070 of the model of a move and of the sizes of the two cases. TASK-0394. | 1 |
| P0.161 | The hidden circle of a hole in the top view of v0.381 (P10a) is the floor of a blind hole: CreateCylinder centres the cylinder on the origin. A test through GetSheet holds a hole in a plate from the top and from the bottom. TASK-0397. | 1 |
| P0.162 | The medium and low findings of the codebase review of 2026-11-17 (E211 to E217: the curves of a frame of a length other than 1, a frame that gives a read that is not finite, the time of the fixed lengths of a large sketch, the freedom of joined sizes, a number that is not finite in the DXF file, an almost closed arc of an ellipse, and a name that XML does not permit), after the next product phase, P10c. TASK-0400. | 1–2 |
| P0.163 | The answers of the owner of 2026-11-18 to the design file of the 2D views (`docs/proposals/2026-11-18-2d-view-workflow.md`): ADR-0162, which amends ADR-0118 item 7 and ADR-0157 item 11, the rows R30a to R30i, and the new order. TASK-0403. | 1 |
| P0.164 | The desktop window resizes and maximizes, down to 360 by 600, and the layout follows each step of a drag (the question of the owner of 2026-11-18, ADR-0163). TASK-0404. | 1 |
| P0.165 | The medium and low findings of the codebase review of 2026-11-18 (E218 to E220, V194 to V201: the cross of a circle that is part hidden, a comment, the centre lines of a flat view, the group of a new sheet, the keys of the pad of a sheet, the commands of a sheet on the frame thread, the box of a new view, the gizmo under the paper, the place of a new view, and a skipped body in a flat view), after the next product phase, R30c. TASK-0410. | 1–2 |
| P0.166 | The high finding of the codebase review of 2026-11-18 (b) (V202: a view that leaves the sheet during a drag of the sheet page stops the window), before the next product phase, R30e. TASK-0415. | 1 |
| P0.167 | The medium and low findings of the codebase review of 2026-11-18 (b) (E221 to E225, V203 to V209: a cut point that gives infinite numbers, the time of a section of many facets, the axis of a cone, the size of a text, a move with no change, the Escape of a pad on the page, a section after its view goes, the row of the formats and a section together, two changes before a read, the paper of the phone, "Section" on a view that the engine refuses, and the name of an export on the phone), after the next product phase, R30e. TASK-0416. | 1–2 |
| P0.171 | The medium and low findings of the codebase review of 2026-11-20 (T183, V210 to V212, V221, V222, E226, T184, V213 to V220: the time limit of the concurrency test, a race of one frame that clears the sent values, the file menu behind the structure view, the room of a pad of a sketch on a phone, the arc of a proposal under the paper, the lines of the commands on the sheet page, the size of the cache of the cuts, the cause of a crash of the test host, and eight low findings of the window and of ADR-0178), after the next product phase, R20d. TASK-0426. | 1–2 |
| P0.172 | The medium and low findings of the codebase review of 2026-11-21 (V225, E227 to E229, T185, T186, V223, V224, V226 to V228: "N hidden" under "Views" on a portrait phone with a sheet, a SetSheetTitle with no change, the text of the block in DXF, two false statements of R30i, a deadlock that fails as a cancel, a test that compares nothing in the pipeline, the window copy of a sheet that loses its block, a label of the block that goes into the next cell, "N hidden" with a selection, the room of the folder name, and the ground of a text of the history arc over the next dot), after the next product phase. TASK-0431. | 1 |
| P0.174 | The medium and low findings of the second codebase review of 2026-11-21 (E233, E234, T187, E230 to E232, T188: the time of CheckInterference under the serial lock, a mesh with crossing shells, work counters that compare the analysis with the status only, a union that touches on an edge, two faces on one plane after a union, three false statements of K15b, and a pair whose boxes meet while the solids do not), after the next product phase, P17. TASK-0438. | 1–2 |
| P0.175 | The annotation of a crash of a test host names the running test first, from the sequence file, then the dumps, then a cause with no output of other tests, and a crash with no known running test says so (run 44908442870: the message named no test, and its cause was the output of other tests). TASK-0440. | 1 |
| P0.176 | The "crash" of `ResponsiveLayoutTests.Each_Size_Of_A_Resize_From_The_Minimum_Keeps_Each_Control_Free` on windows-latest (attempt 1 of run 44758589835, run 44908442870) is the hang limit of 2 minutes: one test checked 7,440 layouts. The test is one case for each state, each case checks at most 1,000 layouts, and the annotation of a stop at the hang limit names the limit. TASK-0441. | 1 |
| P0.177 | The stop of `Engine.Tests` on ubuntu-latest in run 44869058349 (R-0074) is the hang limit of 2 minutes: the gate of governed-by built 130,999 compiled expressions for 429 path patterns and took 38 to 100 seconds. Each pattern gives one expression, a test counts the expressions, and the constants of the repository bind on more than one thread. TASK-0442. | 1 |
| P0.178 | Finding E222 of the codebase reviews of 2026-11-18 (b), 2026-11-20 and 2026-11-21 (fixed in part): the first read of a section after each change of a body subtracted a box from each solid under the serial lock (a sphere of radius 20: 3.6 s against 1.1 s for the view). The owned kernel cuts a solid by a plane with a cap (ADR-0057 item 10), which R26 can use too, and the section uses it with the same result. TASK-0445. | 1 |
| P0.179 | Register entry R-0069: a read of a sheet with three views of a sphere took 4.6 s to 5.1 s, because each view built the B-Rep of the sphere again (about 1 s each) under the serial lock. The read keeps the B-Rep of each body under the exact content of its solid (ADR-0155 item 7, amended), the five searches of `Brep.Of` that read a whole list for each polygon use a dictionary or an index, and the result of GetSheet is the same, byte for byte. TASK-0446. | 1 |
| P0.180 | The medium and low findings of the third codebase review of 2026-11-21 (E235, V229, E236 to E238, V230 to V232, T189 to T191: the angle of an arc that bites into the profile, the edge lines of a cut mesh on the frame thread, a mesh with an island in a void, the bound of work after the resolution of a mesh, three false comments, cuts that pile up, hidden bodies that are cut, the plane of a datum after an undo, a body change during a cut, the gaps of the surface of P17, and the running test last in a long report), after the next product phase. TASK-0449. | 1–2 |
| P0.181 | Register entry R-0031 (due 2026-12-24, exit "each injected violation of the second review and of the third review fails its gate"): each injection of the reviews of 2026-09-30 and 2026-10-04 again, with the gate that must catch it; the dispatch gate reads the hosts of the classes of the dependency gate (also the desktop host and the phone host), and the marker gate reads each tracked script, shader and MSBuild file. TASK-0451. | 1 |
| P0.182 | Register entry R-0073 (exit "a task of the kernel gives the count of the exact signs of a cut in a form that a test reads, and the test of the cut holds that count below a bound"): the partition counts the exact signs on each thread beside the splits, and `A_Sphere_Cuts_A_Hole_Of_One_Name` holds both counts below 1.5 times today. The exact volume, which took more than half of the subtract, is a sum in pairs with the same value. TASK-0452. | 1 |
| P0.183 | Register entry R-0071 (exit "a task gives the amber value the proposed number, with a test and an amendment of ADR-0177 item 2"): on the sheet page a proposed dimension whose source the same proposal changes with SetSketchConstraintValue or SetExtrudeDistance shows the proposed number of the last change, not the value of the design now (the correction of finding V222, by the standing order of the owner of 2026-11-20). TASK-0453. | 1 |
| P0.184 | The defect that TASK-0452 found (P0.182, Scope out): the command `Subtract` subtracts the two solids for the faults of its datums, and `GetFaces` subtracts them again through the walk of the projection. The projection keeps the result of each boolean step (`Subtract`, `Union`, `Intersect`) under the Document and the step, and takes it only for the same kind and the same exact operands; one `Subtract` and one `GetFaces` make one boolean, not two (ADR-0059 item 2). TASK-0454. | 1 |
| P0.185 | `PathPatternWorkTests` (P0.177) failed once in a full local run of the session of TASK-0454 and passed in the next run. The second test read the ADR and task files for its bound, and the gate read them again: an edit that adds one pattern between the two reads fails it (a probe: 10 of 200 rounds). The bound is now the growth of the cache during the gate, and the first test uses a new pattern for each call (ADR-0173 item 4). TASK-0455. | 1 |
| P0.186 | The run 45021528072 on `main` (the merge of P0.184) failed on Windows: `A_Sphere_Cuts_A_Hole_Of_One_Name` counted two booleans, because two tests of `KeptBooleanTests` filled the kept booleans past their limit at the same time, and the query of the faces made the boolean again. Each test class that fills the kept booleans or counts the booleans or the kept results runs in one collection with parallel runs off, and a gate holds the rule. TASK-0457. | 1 |
| P0.187 | The medium and low findings of the codebase review of 2026-11-23 (E239, E240, E241, T192, V233, V234, T193 to T196: each fork of a preview makes each boolean of the log again, a cancellation of the queue that escapes the route of the preview, the subtract of a void with no token, the tests of the backends and the stop of a fork, a second cut of a body that comes back to the section, a leak at a failed start of the ground pipeline, two guards of `HostGuardTests`, a nested test class that the gate of the kept booleans misses, the count of the path patterns, and the configuration files of the marker gate), after the next product phase. On 2026-11-24 the owner ordered "Start P0.187" and answered "Q8 A, add it to P0.187": V235, a long title of the window ran into "AGENT IS WAITING". Done at v0.447: a fork reads the kept booleans of its source and keeps its own apart, the route gives 404 or 503 with the new code `E-API-HOST-STOPPED`, the subtract of a void takes the token, the tests of ADR-0185 items 2, 3, 7 and 10, one cut of a body that comes back, the ground and edge pipelines free each object of a failed start (R-0077 for the renderer of the images), the order of `HostGuardTests` with the limit in ADR-0173 item 4, the gates read the innermost type and each tracked text file, the count of the path patterns, and the top bar leaves the room of the word. TASK-0461. | 1–2 |
| P0.188 | The answers of the owner of 2026-11-25 ("all A") to the open questions Q1 to Q7 and Q9 and to the three questions of P16: the answers in rows P11 and K10b, the new rows R32a, R32b, R33 and P21, a progress line in R-0070, R-0072, R-0075 and R-0076, and a History line in ADR-0057, ADR-0155, ADR-0169, ADR-0187 and ADR-0188. The section "Shipped" gets the lines of v0.445 to v0.447, which it did not have. TASK-0464. | 1 |
| P0.189 | The medium and low findings of the codebase review of 2026-11-25 (E242, T197, E243, E244, E245, V236, V237, V238, T198, T199, T200: a Redo after a failed accept that applies the part of the proposal that ran, the race of the worker and the accept that decides a test of the accept (R-0078), the kept solids that a fork pushes out, the texts of a known `commandId`, two false records of a failed accept, three pipelines that leak at a failed start, the version of a preview that no panel showed, a real folder of the owner in a test, a sleep and limits of 30 s in the new tests, the bound of the path patterns with a warm cache, and the refused pairs of K10b that no test checks), after the next product phase. TASK-0468. On 2026-11-27 TASK-0468 did T197, T201, T202 and E244, P0.190 did V238, and row P0.191 got the other findings. | 1–2 |
| P0.190 | The rewrite of the history of 2026-11-26 on the order of the owner ("Rewrite anyway"), so that no version of a file holds the folder of the owner, with the map from each old commit id to its new id in `docs/history-map-2026-11-26.txt`; the answers of the owner of 2026-11-26 in the new rows R34, R35 and K25 and in R-0056, R-0059, R-0061, R-0070 and R-0080; and the standing order of the evening. TASK-0472. | 1 |
| P0.191 | The other findings of the codebase review of 2026-11-25: E242 (a Redo after a failed accept, Q2 A of the owner; the mark in the log waits for the answer of R-0081), E243, E245, V236, V237, T198, T199 and T200, and ADR-0188 items 5, 7 and 9 and "Bad" after the corrections. TASK-0473. | 1–2 |
| P0.192 | The high finding of the codebase review of 2026-11-28: E246, the design mass of a cut gives a wrong centre when a body of the chain is a `Subtract` by a tool with no curve and has its own `PlaceBody`; and the answers of the owner to Q1 and Q2 of the review. Before the next product phase. TASK-0476. | 1 |
| P0.193 | The medium and low findings of the codebase review of 2026-11-28 (V239, E247, E248, E249, E250, V240, T203, T204, T205: the faces of the selected body in the window by its key only, the rule of ADR-0037 item 8 for a client, the member `isIdentity` in the JSON, the product of two large quaternions, the record of a reversal that does not apply after a throw, two meshes for a creation and a placement in one frame, and three tests that check less than they say). After the next product phase. TASK-0477. | 1–2 |
| P0.194 | Two debts of the register: a fork pushes out no kept solid of its source (R-0082, finding E243), and the starts of `ImageRenderer` and `UiRenderer` free each object at a failure (R-0077). After P0.193, while R34, R35 and P11a wait for the owner. TASK-0480. | 1 |
| P0.195 | Four parts of finding E17 (R-0028): a refused body names no internal type and an unknown charset gets HTTP 415, a lagged client of Kestrel reads its close, a missing subscribe frame gets a close after 10 seconds, and an option in the place of a name is a usage error. After P0.194, while R34, R35 and P11a wait for the owner. TASK-0481. | 1 |
| P0.196 | A race of the queue of the previews: a call of `Preview` between the copy of the log and its hand-over marked the queue behind, so `Current` was false after the wait (run 46103697245 of the close of TASK-0480). After P0.195. TASK-0482. | 1 |
| P0.197 | A `datetime` parameter is UTC on each computer (finding E6 (a), R-0027). After P0.196. TASK-0483. | 1 |
| P0.198 | The time limit of the subscribe frame is 30 seconds (ADR-0005 section 5): with 10 seconds main run 46113600404 failed on Windows. After P0.197. TASK-0484. | 1 |
| P0.199 | A query result of another type than the caller asks for gives `E-QRY-RESULT-TYPE` (finding E17, R-0028). After P0.198. TASK-0485. | 1 |
| P0.200 | The comment of `DatumReference` names each feature that a datum resolves on (finding E160). After P0.199. TASK-0486. | 1 |
| P0.201 | The medium and low findings of the second codebase review of 2026-11-28 (E251, E252, E253, E254, E255, T206, T207: the placements of a step keyed by a command identifier that a log can hold two times, two charsets that the check passes, a pivot value on a limit, the child of a joint whose parent is not live, a cancellation of the reversal of a group, the tests of the joints that check records only, and a wall-clock limit of the subscribe frame in the tests). After P11b. TASK-0488. | 1–2 |
| P0.202 | The order and the row K24 record that K12a and K12b came before K24, against the order of 2026-11-25, and the measures of the pieces of the lamp case for the ADR of K24. After K12b. TASK-0492. | 1 |
| P0.203 | The medium and low findings of the third codebase review of 2026-11-28 (E256, E257, E258, E259, E260, T208 and T207: a part beyond the range of a float that stops the print export, a slider that touches a body at the lower limit, the reversal of a group after a refused command, a pivot whose limits are one direction with two lengths, the names of the files of the print export, the tests of the travel and of the print export, and the wall-clock limit of the subscribe frame in the tests). After the next product phase. TASK-0498. | 1–2 |
| P0.204 | The medium and low findings of the codebase review of 2026-11-29 (E261, V241, E262 to E266, V242 to V245, T209, and T207 and T208: an order of fewer than two bodies, a drag whose joint an agent changed, a pin in its hole above the bound of work, the measure of a hole on a turned body, a travel just below a whole turn, the excluded bodies that move with a joint, the refusal in the record of a proposal, the read of the travel of the window, a drag back to its start, a contact at the lower limit on the arc, a comma in a pad, and the tests). After the next product phase. TASK-0502. | 1–2 |
| P0.205 | The record of the answers of the owner of 2026-11-30: the method of K24, R-0070 accepted with the stand-in sizes, R-0079 to correct, ADR-0006 with no bounded queue and no flag `Cancellable` (finding E6 (b)), an exception of a handler that leaves the bus (finding E17), and rows P0.206 and P0.207. After R22d. TASK-0506. | 1 |
| P0.206 | The command line works on a document file: `apply` and `query` read a document file, run the command or the query through the bus, and `apply` saves the file, so a query finds the bodies and a second command builds on the first; an unknown command name goes through the bus (findings E6 (c) and (e), R-0027). One function of `Engine.Geometry.Manifold` chooses the backend or the stop with `E-GEOM-BACKEND-INIT` for the command line, the server and the desktop (finding E39, R-0036). After P0.205. TASK-0507, ADR-0204. | 1–2 |
| P0.207 | The layout test `Faults` checks each tool of the ring by its target with no skip under a panel, and each fault at 360 by 560 to 512 by 560, at 360 by 640 and at 844 by 390 is corrected or recorded in an ADR (R-0079). After P0.205. Done at v0.491: the check found nine cases, each one corrected (ADR-0113 items 1 and 5, ADR-0131 item 1, ADR-0172 item 4). TASK-0510. | 1–2 |
| P0.208 | The answers of the owner of 2026-12-04: a codebase review after more than fifteen product milestones or on the call of the owner, a self-review of each task with its gate, the council of review agents (`docs/proposals/2026-12-04-architecture-council.md`), and the rows of the two robots with the proposal `docs/proposals/2026-12-04-queue-motion-and-fem.md`. After P0.206. Done at v0.493. TASK-0509. | 1 |
| P0.209 | The measure of the two robots (the owner, 2026-12-04, Q1 A and Q2 A, ADR-0207 items 2 and 3). A probe in `Engine.Tests` reads a folder of STL files that a setting names, the SIXpack first. For each file it records the triangles, the box, the shell count, closed or refused (`E-MESH-UNSUPPORTED`), the time and the memory of the exact solid, and the frame of the part. For each robot it records the work of each pair and the result of one full check (`E-CHECK-WORK-LIMIT` or a class). The files stay outside the repository, and the test skips when the folder is absent; a skip is not evidence, so the numbers go into `docs/proposals/`. If more than 20 % of the files do not close a solid, the owner gives a new export, because anti-objective 13 forbids shape healing. Not a product milestone. After P0.208. Done at v0.497: each SIXpack file gives a solid and each pair a class; 6 of the 17 Spiderbot files give no solid (`docs/proposals/2026-12-04-the-measure-of-the-robot-parts.md`, R-0091). TASK-0514. | 1 |
| P0.210 | The record of the answers Q1 A to Q13 A of 2026-12-04 to `docs/proposals/2026-12-04-queue-motion-and-fem.md`: the charter words for motion simulation and FEM in objective 11, objective 16, the non-goal "Simulation and analysis" and anti-objective 15 (Q7 A), and the rows of this roadmap. After P0.208. Done at v0.495. TASK-0511, ADR-0207. | 1 |
| P0.211 | The high findings C1 and C2 of the council of 2026-12-04 (`docs/proposals/2026-12-04-architecture-council.md`), with the answers C1 A and C2 A of the owner: a gate, a reflection test and a behaviour test keep each query handler and each file other than `CommandBus.cs` from a write to the Document (ADR-0008, validation rule 5); and anti-objective 16 and objective 8 name the platforms that the pipeline builds and hashes, with android-arm64 as a manual proof with a date. Before the next product phase. After P0.210. Done at v0.496. TASK-0512, ADR-0208. | 1–2 |
| P0.212 | The test of a pair above the bound of work of a preview runs the fork with a bound of 1,000 tests, so no time decides it: since K24 the preview of two spheres in the same place spends the whole bound of 150,000 tests, and the test passed its wait of 60 s on a Linux runner (run 47293363263). The message of the wait gives 60 s and not 30 s. Done at v0.494. TASK-0513. | 1 |
| P0.213 | The message of `E-MESH-UNSUPPORTED` for a triangle with no plane (R-0091 Q2 A, the answer of the owner of 2026-12-05): 5 of the 17 Spiderbot files have triangles of zero area, and the pair check says that their triangles "do not close a solid". The message names the first triangle with no plane and its three points, with the same diagnostic code. After K27. Done at v0.500: the pair check names the first triangle whose three points are on one line, and its points. TASK-0517. | 1 |
| P0.215 | Research and one model of the interaction of the person and the agent: `docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md` and its questions Q1 to Q5 (R-0094). Done at v0.504. TASK-0521. | 1 |
| P0.216 | The record of the answers on the interaction of the person and the agent: one door, a reason with a reject, the consequence on Accept, and a draft for a long task (Q1 A to Q5 A of R-0094). G2 A of 2026-12-06 replaces the door and the draft with the fork of the agent (ADR-0213 item 14). Done at v0.505. TASK-0522, ADR-0214. | 1 |
| P0.217 | The record of the answers of 2026-12-05 to the review of the owner on the PC (`docs/proposals/2026-12-04-owner-review-pc.md`): "All A" to Q1 to Q7 of `docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md`, the joint at the current place kept, and "All A" to C1 to C6 of `docs/proposals/2026-12-05-the-constraints-of-an-assembly.md`. The constraints of an assembly, the context of the selection as a message of the session, the rows P11c, P11d, P11e, P17b, P23, P25, R38, R38b, R39, R40, R41 and K30 with their order, and the requirement to see each constraint in the view; then the answers "All A" to G1 to G12 of `docs/proposals/2026-12-06-goldfish-review-of-the-roadmap.md` (2026-12-06). After P0.216. Done at v0.511. TASK-0523, ADR-0213. | 1 |
| P0.218 | A gate fails when a row is done and the section "Shipped" has no line for it (G10 A of 2026-12-06). The task first injects a row with no line and watches the gate fail. Done at v0.519 (TASK-0535): `ShippedGateTests` fails when a row says "Done at", or a Done task names it as its phase, and no line of "Shipped" names it, and when a line of "Shipped" has no label. | 1 |
| P0.219 | The charter gets an objective for the work of the person with an agent, and each pending row cites its objectives (G12 item 9 A of 2026-12-06). The owner chose the words on 2026-12-06 (the answer A): the twenty-first objective, "A person and an agent design together. The agent proposes a change, and the person sees the result and its checks before a decision. In a host that draws, only the Accept of the person changes the Document of the person. The agent uses the same commands and queries as each other consumer." The words "in a host that draws" keep anti-objective 7 true: with no person, automation drives each capability. The charter gets a section "The work with an agent" after objective 20; the heading, `docs/glossary.md`, `docs/INDEX.md` and `ObjectiveReferenceGateTests` (its count of 20) change to 21, and an injection proves the gate. Each "No objective yet" of the section "Order" becomes a citation of the new objective. `ObjectiveReferenceGateTests` checks each citation. Done at v0.518 (TASK-0534): the charter has "The twenty-one objectives" and the section "The work with an agent" with objective 21 in the words of the owner; the gate reads a citation in the plural ("Objectives 9 and 11") and fails when a line of the list "Next" cites no objective and does not say "Track 0"; P23 and R39 cite objective 21. | 1 |
| P0.220 | Finding E271 (high) of the codebase review of 2026-12-13: a `Union`, an `Intersect` or a `Subtract` whose follow of the joints (ADR-0227 item 1) would give the result two parent joints or close a loop is refused with a code, and the message names the joint to remove first (the answer Q1 A of the owner of 2026-12-13). Finding E272: `AddJoint` refuses the identifier of a joint of a group. Before P11d2, which changes the same rule of ADR-0193 item 6. Done at v0.533 (TASK-0549, ADR-0236): the new code `E-JOINT-FOLLOW-CONFLICT`, a check before the backend, and the name of the group of a joint in the message. |
| P0.221 | Finding V246 (medium) of the codebase review of 2026-12-13: the dispatch of the actions of the window moves out of `NativeThreeDEngine.cs` into a class that a test drives, so that a removed host path makes a test fail. On 2026-12-13 the owner chose a task of its own (P11d2 changed one line of the file and named V246). Before the next product row. Track 0. Done at v0.535 (TASK-0551, ADR-0238): `WindowDispatch` holds the switch of the actions and the armed taps, and `WindowDispatchTests` drives it on a real session; the reads of the frame stay in the host. |
| P0.222 | The PDF and the DXF file draw the dimension lines and put the text of a dimension beside its line, as the SVG file. Track 0. Done at v0.558 (TASK-0574). TASK-0597 adds this row, which was absent (finding T219). | 1 |
| P0.223 | GetJoints names each joint whose parent or child is not a live body as unresolved, and keeps the state of its record. Track 0. Done at v0.559 (TASK-0575). TASK-0597 adds this row, which was absent (finding T219). | 1 |
| P0.224 | The word "goes" on a body that a proposal removes moves up past each text and control of the proposal that it meets. Track 0. Done at v0.560 (TASK-0576). TASK-0597 adds this row, which was absent (finding T219). | 1 |
| P0.225 | Finding E276 (medium) of the codebase review of 2026-12-19: a vertex that the STEP file moves to the circle (ADR-0272) is the corner of the band, the face of its arc and the face of its line only, so no line of a fourth face misses it. Before the next product row. Track 0. Done at v0.575 (TASK-0591, ADR-0272): `StepRings.Corner` refuses such a band. | 1 |
| P0.226 | A STEP reader of another vendor (Open CASCADE Technology, as `occt-import-js`) reads eleven sample files of the engine in each run of the pipeline and compares their solids, faces and volumes with a list. The owner answered "a" on 2026-12-19. Track 0. Done at v0.576 (TASK-0592, ADR-0273). | 1 |
| P0.227 | A hidden body counts in the openings and the spacings of the window while "Hidden too" is on (finding V248 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.577 (TASK-0593). | 1 |
| P0.228 | The gate of the self-review reads each task that the ledger names from TASK-0509 on, whatever its status (finding T214 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.578 (TASK-0594). | 1 |
| P0.229 | A skipped emulator job fails the comparison of the determinism hashes, so a run with no proof of Android is red (finding T213 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.579 (TASK-0595). | 1 |
| P0.230 | The replay of the fork of the agent carries no token of the commit of the person, so a slow listener of the host does not keep the fork on an old base (finding E269 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.580 (TASK-0596). | 1 |
| P0.231 | The phase of each Done task names a row of the roadmap, and the rows P0.170 and P0.222 to P0.224 that were absent (finding T219 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.581 (TASK-0597). | 1 |
| P0.232 | A test holds ADR-0220 item 6: the fork of the agent sends no event to a client until the accept (finding T211 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.582 (TASK-0598). | 1 |
| P0.233 | ADR-0220 item 2 states the second backend that a replay of the fork of the agent holds until its end, and a test counts the backends (finding E270 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.583 (TASK-0599). | 1 |
| P0.234 | The gate checks each objective that an item of the list "Next" cites, also over two lines (finding T218 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.584 (TASK-0600). | 1 |
| P0.235 | A test ties the payloads of the joint events to `/schema/events` (finding T217 of the codebase review of 2026-12-18 (b)). Track 0. Done at v0.585 (TASK-0601). | 1 |
| P0.236 | The install of the STEP reader of ADR-0273 has one more attempt after a fault of the npm registry (finding T220 of the codebase review of 2026-12-19 (b)). Track 0. Done at v0.587 (TASK-0603). | 1 |
| P0.237 | Each check of the life cycle in the job of the emulator reads the log after its step (finding T215 of the codebase review of 2026-12-06). Track 0. Done at v0.588 (TASK-0604). | 1 |
| P0.238 | A test refuses a joint on a datum with a fault, and compares the faces bit for bit (finding T206 of the second codebase review of 2026-11-28). Track 0. Done at v0.589 (TASK-0605). | 1 |
| P0.239 | A test records that the check of a mesh takes a closed mesh whose triangles face in (finding T208 of the third codebase review of 2026-11-28). Track 0. Done at v0.590 (TASK-0606). | 1 |
| P0.240 | GetBodyInfo, GetBodies and the snapshot give the origin of a body (finding E274 of the codebase review of 2026-12-06, ADR-0274). Track 0. Done at v0.591 (TASK-0607). | 1 |
| P0.241 | The join of the tiles reads two turns of a union, not each vertex (finding E268 of the codebase review of 2026-12-06, in part). Track 0. Done at v0.592 (TASK-0608). | 1 |
| P0.242 | The join of the tiles reads the token of its query (finding E268 of the codebase review of 2026-12-06, the rest). Track 0. Done at v0.593 (TASK-0609). | 1 |
| P0.243 | The phone gives the hash of the current probe: R-0090 closes (finding V29 of the codebase review of 2026-11-29). Track 0. Done at v0.594 (TASK-0610). | 1 |
| P0.244 | The home screen of "Start" keeps its way back after a destroy of the activity of the phone, and the run of steps 8, 13 and 14 on the S23 Ultra (R-0097). Track 0. Done at v0.595 (TASK-0611). | 1 |
| P0.245 | Steps 15 and 16 of the phone pass on the S23 Ultra, and R-0097 closes; the session does the checks of a picture through `adb`. Track 0. Done at v0.596 (TASK-0612). | 1 |
| P0.246 | Section 7 of ADR-0006 gives the true window of the cache of the bus (finding E6 of the codebase review of 2026-09-23, the last part). Track 0. Done at v0.597 (TASK-0613). | 1 |
| P0.247 | The gates of the repository and the slowest tests of the engine run on Linux only (the owner, 2026-12-20, Q1 A; ADR-0275). Track 0. Done at v0.598 (TASK-0614). | 1 |
| P0.248 | The long checks run their long part after the serial section of the session (finding E275 of the codebase review of 2026-12-18; the owner, 2026-12-20, Q2 A; ADR-0276). Track 0. Done at v0.600 (TASK-0616). | 1 |
| P0.249 | A command that does not commit releases each solid that its handler made (finding E21 of the codebase review of 2026-10-04, R-0033; the owner, 2026-12-20, Q3 A; ADR-0277). Track 0. Done at v0.601 (TASK-0617). | 1 |
| P0.250 | The result of a query is a reference type, so a failed query gives no value (finding E13 of the codebase review of 2026-09-30, R-0028; the owner, 2026-12-20, Q4 A; ADR-0278). Track 0. Done at v0.602 (TASK-0618). | 1 |
| P0.251 | A read of the session gets a view of the Document that the end of the section closes (finding E19 of the codebase review of 2026-10-04, R-0033; the owner, 2026-12-20, Q5 A; ADR-0279). Track 0. Done at v0.603 (TASK-0619). | 1 |
| P0.252 | The tests of the judge hold a failed read of a test file and the steps of the workflow (finding T37 of the codebase review of 2026-10-11). Track 0. Done at v0.604 (TASK-0620). | 1 |
| P0.253 | A run of the relaunch on the S23 Ultra shows the fix of the crash at a start (finding V141 of the codebase review of 2026-11-08). Track 0. Done at v0.605 (TASK-0621). | 1 |
| P0.254 | The steps of the phone that waited run by adb on the S23 Ultra (findings V29, V144 and V250). Track 0. Done at v0.606 (TASK-0622). | 1 |
| P0.255 | The build output of the desktop holds no native file of a 32-bit runtime (finding V88 of the codebase review of 2026-11-06). Track 0. Done at v0.607 (TASK-0623). | 1 |
| P0.256 | The answers of the owner on the thirteen questions of the open findings (all A, 2026-12-20). Track 0. Done at v0.608 (TASK-0624). | 1 |
| P0.257 | The missing tests of the open findings V84, V246, T209 and T207 (answer 11 of 2026-12-20). Track 0. Done at v0.609 (TASK-0625). | 1 |
| P0.258 | On main the judge of the write set starts at the last commit that it passed (finding T32, answer 1 of 2026-12-20, ADR-0280). Track 0. Done at v0.610 (TASK-0626). | 1 |
| P0.259 | The answers on E84 and V242: a broken journal after a failed cut, and the read of the screws (answers 2 and 8 of 2026-12-20). Track 0. Done at v0.611 (TASK-0627). | 1 |
| P0.260 | The session owns its command bus, and the Document holds it with no static table (finding E24 part 2, answer 3 of 2026-12-20, ADR-0281). Track 0. Done at v0.612 (TASK-0628). | 1 |
| P0.261 | The reserved markers IBRepOps and IFeatureIdMap leave Engine.Contracts (finding C1, answer 4 of 2026-12-20, ADR-0282). Track 0. Done at v0.613 (TASK-0629). | 1 |
| P0.262 | The order of assembly decides a convex prism in a passage of another body before the sweeps (finding E262, answer 7 of 2026-12-20, ADR-0283). Track 0. Done at v0.614 (TASK-0630). | 1 |
| P0.263 | The pause of the snapshot of a new subscriber is measured, and the snapshot stays under the lock (finding P1, answer 6 of 2026-12-20). Track 0. Done at v0.615 (TASK-0631). | 1 |
| P0.264 | The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames (finding V15, answer 9 of 2026-12-20, ADR-0284). Track 0. Done at v0.616 (TASK-0632). | 1 |
| P0.265 | A gate follows each value that becomes a diagnostic code back to a registered code, and the code stays a string (finding T143, answer 5 B of 2026-12-20, ADR-0285). Track 0. Done at v0.617 (TASK-0633). | 1 |
| P0.266 | The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step (register entry R-0103, ADR-0286). Track 0. Done at v0.618 (TASK-0634). | 1 |
| P0.267 | Each number of the outputs of a command and of the result of a query declares its unit, and the vocabulary gets volume (register entry R-0053, ADR-0287). Track 0. Done at v0.619 (TASK-0635). | 1 |
| P0.268 | The tap of computer use on Reject of the arc of a proposal works, and R-0100 closes as not reproduced (the owner, 2026-12-21). Track 0. Done at v0.620 (TASK-0636). | 1 |
| P0.269 | The first pages for the owner: `README.md`, what the program can do, and where the project is; the false sentences of the documents are corrected (the owner, 2026-12-22). Track 0. Done at v0.622 (TASK-0637). | 1 |
| P0.270 | The new charter of one page, which the owner validated on 2026-12-22, replaces the old one: ten promises, the page of the limits, the table of the old numbers, and the two gates that read the charter (the owner, 2026-12-23; ADR-0288). Track 0. Done at v0.623 (TASK-0638). | 1 |
| P0.281 | The charter names no person and no company: "Purpose" says that this is an open-source project where a person can learn (the owner, 2026-12-24). The numbers P0.271 to P0.280 belong to the new plan. Track 0. Done at v0.624 (TASK-0639). | 1 |
| P0.271 | The go of the owner of 2026-12-24: the order of work (`docs/design/order.md`) and its data, the tool of the lanes with its locks, the program of the scheduled task (P0.291 removed it), the decisions that another agent accepts during the run, and the rows of the order as milestones for the review gate (ADR-0289). Track 0. Done at v0.625 (TASK-0640). | 1 |
| P0.290 | The gate `AffectsCitationGateTests` leaves out `.claude/`, as four other gates do, so that it passes in a checkout that holds the worktrees of other sessions. Track 0. Done at v0.626 (TASK-0641). | 1 |
| P0.291 | The command `lane.js due` replaces `restart.js`: two scheduled tasks of the Claude app start the sessions of the lanes again, in place of a scheduled task of Windows (the owner, 2026-12-24, Q82; ADR-0289 item 6). The tool keeps the folder of each lane, reads the rows on main, and starts no row before P0.286 when P0.286 can start. Track 0. Done at v0.627 (TASK-0642). | 1 |
| P0.292 | The quick check `eng/quick-check/quick-check.js`: it runs the gates and the tests that the change touches at the same time, in about one minute, and a task merges when it passes. GitHub runs each test after the merge, and a push to a branch starts no run, except a branch `ci/<name>` (the owner, 2026-12-24; ADR-0290). Track 0. Done at v0.628 (TASK-0643). | 1 |
| P0.272 | The plan, its sheets and the accepted mock-up are in the repository (`docs/design/`), with each correction of the last review of the plan. An agent that reads only the repository finds its next row, its sheet and its stop rule. Track 0. Done at v0.629 (TASK-0644). | 1 |
| P0.294 | Four lanes in place of two: the lanes B and B2 take the rows of the boxes, S and S2 those of the calculation (the owner, 2026-12-24; ADR-0291). Two lanes of one list take different rows, and a row of a block that no other lane has open goes first. The lanes B2 and S2 start in the evening of 2026-12-24. Track 0. Done at v0.630 (TASK-0646). | 1 |
| P0.295 | The rebuild of a hole reads the new size of the box or of the cylinder. Before, the triangles kept the hole at its old height after `SetBoxSize` or `SetCylinderSize`, with no message, and a later edit of another part gave the body its first size again. Track 0. Done at v0.631 (TASK-0647). | 1 |
| P0.293 | The slow tests of whole objects, of parallel load and of wide comparisons leave (the owner, 2026-12-24). A test of less than one second holds each rule that lost its last guard. Track 0. Done at v0.635 (TASK-0645). | 1 |
| P0.296 | Five rules make the run fast (the owner, 2026-12-25; ADR-0291 item 6): what opens the way first, no answers far in advance, checks by the risk, small rows together, and no task or check that is not strictly necessary. The tool of the lanes holds the second one. Track 0. Done at v0.636 (TASK-0652). | 1 |
| P0.173 | A run of the pipeline is red only for a fault of the code, after four red runs of 2026-11-21 with no fault of the code (the order of the owner "Start P0.173"): no time decides a test (a count of the work, an order with 60 s against a wait for ever, or no limit), a crash of a test host gives a dump on each system and the report of the runtime as its cause, and a known fault of the artifact service in an upload or a download gets the one automatic re-run of ADR-0173. TASK-0435. | 1 |
| P0.168 | A run of the pipeline is red only for a fault of the code: one automatic re-run of a job whose macOS runner GitHub did not give, and no time limit that decides the test of a report that blocks (the question of the owner of 2026-11-18 on the failed runs). It can come at any place in the order. TASK-0417. | 1 |
| P0.169 | The layout of small windows and of each state (the review of the responsive layout of 2026-11-18 and the answers of the owner, Q1 to Q4 A): the rows beside the ring, the pad and the images as fixed parts of the layout, the rows and the ring of a sketch, the history arc and the home screen inside the display, ten states in the layout test, and the desktop window down to 360 by 560 (ADR-0172). TASK-0418. | 1–2 |
| P0.170 | The scenarios of R20a and R20c in the window, and the answer of the owner on the ring of the document. Track 0. Done at v0.407 (TASK-0427). TASK-0597 adds this row, which was absent (finding T219). | 1 |
| P0.102 | The cache of a face, the fixed controls, the list New, the edges and the safe area hold their next forms (V113 to V118 of the codebase review of 2026-11-06 (e); after P0.101). TASK-0252. | 1–2 |
| P0.86 | The window keeps no input between sessions, the hook has the cases of one axis, and the next forms of four gates fail (V88 to V90, T141 to T144 of the codebase review of 2026-11-06; after the next product phase). TASK-0198. | 1–2 |

## Track P — The platform

| Phase | Content | Evenings |
|---|---|---|
| P8a | The document file in the engine and the server. The command log in JSON Lines, written by `Engine.Core/Persistence/` (Q7). Each applied command goes into the file before its result, with fsync. The header records the length unit of the document, `Document.LengthUnit`, with the millimetre as the only unit for now (KD4, Q3). Each entry records the name and the version of the backend from `IGeometryBackend`, and the bus writes them (anti-objective 10, KD3, Q2). An open gives a new document identifier (Q1). A document with no name writes a temporary file from its first command, and a save moves it (Q4). The server opens the file that its command line names. ADR-0015 is written again (register entry R-0025). TASK-0091. | 3–4 |
| P8b | The container model. One document holds one part. An assembly holds references at a fixed version. | 5–8 |
| P8b1 | The kind of a document, part or assembly, and the references of an assembly to a part of the store at a fixed version, as data that the engine does not resolve; each part file keeps its bytes (the engine lane of the order of 2026-11-05). ADR-0071, TASK-0202. | 2–3 |
| P8c | Undo and redo. `Undo` and `Redo` are commands of the log, and the bus reverses the recorded body changes of a step (Q1 B to Q4 A). The keys wait in R-0041. ADR-0031, TASK-0093. | 3–5 |
| P8d | The three layers. Log, ordered feature list, regeneration cache. Two slices (Q1 A of 2026-11-03). | 5–8 |
| P8d1 | The ordered feature list: a fold of the log that the engine reads, and the query `GetFeatures` with the inputs and the state of each feature (four answers A of 2026-11-03). ADR-0054, TASK-0173. | 2–3 |
| P8d2 | The regeneration cache: a regeneration of each feature after a changed feature, with reuse of each unchanged solid, and the place of a fault (charter rule 4). One regeneration replaces the three rebuild paths, and the faults stay in the records (four answers A of 2026-11-03). ADR-0055, TASK-0174. | 3–5 |
| P8e | The unit in the numeric pad. The header of P8a holds the length unit of the document (KD4). TASK-0119. | 1 |
| P8f | The document file in the desktop and for an agent. The desktop opens the file that its command line names, and an open in the window starts the program again (Q5). "Save" moves the file to the name typed in the panel. HTTP save and open on the loopback address, in one folder (Q6, ADR-0002). ADR-0030, TASK-0092. | 2–3 |
| P8g | An STL export of the live bodies, from the surface, the command line and the desktop (ADR-0048). TASK-0157. | 1 |
| P8h | The unit kind of each number parameter in the command schema: `Unit` and `UnitBy` on `FieldSchema`, a unit on each of the 25 number parameters, and a gate. From the module-declaration proposal of the desktop redesign; the owner chose `constraint-value`, `scale` and `pixel` on 2026-11-05. ADR-0060, TASK-0186. | 1–2 |
| P9a | The demonstration "Open the same STL on desktop and Android" (the owner, 2026-11-07): ADR-0083 with the decisions D1 to D6, the mesh body, the command `ImportStl` and the capability `IMeshImportOps`. TASK-0257. | 1 |
| P9b | The STL reader of the engine, binary and text, with no arithmetic on the floats at the read; the handler, the mesh body in both backends, the codes and the refused operations; the files `bracket.stl` and `bracket-damaged.stl`; a test that opens both on Windows, Linux, macOS and the emulator. TASK-0258. | 3–5 |
| P9c | The desktop: the home screen, the file dialog of Windows with a filter for `.stl`, the frame after an open, a control "Frame", and a message with "Choose another file". The row closes after the run of the owner. TASK-0259. | 3–4 |
| P9d | The phone: the document picker of Android with no permission of storage, the same home screen, and the part kept through the background. The row closes after the run of the owner on the S23. TASK-0260. | 3–4 |
| P9e | The test sheet of the demonstration, from its page. It closes with P9c and P9d after the run of the owner. TASK-0266. | 1 |
| P9f | A start of the desktop with the setting file opens that file and shows no home screen (ADR-0083 item 7, the owner, 2026-11-08). TASK-0290. | 1 |
| P9g | A project in any folder from the window, with no terminal: "Open project..." and "Import STL..." apart, "Save as..." and "Export STL..." through the save dialog of the system, the recent projects in each folder, the folder in the top bar, and the question before a change of a part with no file (ADR-0102; the owner, 2026-11-08, Q1 to Q4 A). The row closes after the run of the owner. TASK-0316. | 2–3 |
| P10 | The sheet in the Document: commands for a sheet, its views (a direction as a matrix, and a scale) and the place of each dimension; ISO first angle by default and third angle as a choice of a sheet; the lines of a view are computed and not stored (ADR-0118 items 3 and 4; Q2 A and Q3 A of 2026-11-10). It changes the public shape of `Engine.Contracts`: an ADR and a question to the owner first. After R22. The owner answered Q1 to Q8 on 2026-11-14 (ADR-0153), and the row has three parts. | 5–8 |
| P10.1 | The record of a sheet in the Document, the events of a sheet, and the commands CreateSheet, RenameSheet and RemoveSheet, with undo and redo (ADR-0153 items 1 to 3, 6 and 7). TASK-0389. | 1–2 |
| P10.2 | The views of a sheet: AddSheetView, MoveSheetView and RemoveSheetView, and a read of a sheet with the lines of each view from K9 (ADR-0153 item 4). After P10.1. TASK-0393, ADR-0155. | 1–2 |
| P10.3 | The dimensions of a sheet: PlaceSheetDimension and RemoveSheetDimension, the value from the design at each read, and a lost dimension (ADR-0153 item 5). After P10.2. TASK-0395, ADR-0158. | 1–2 |
| P10a | The export of a sheet as SVG, from the exact numbers of the views and the values of the design (Q4 of 2026-11-10, first). After P10. TASK-0396, ADR-0159. | 1–2 |
| P10b | The export of a sheet as DXF, for the exchange with a CAD program and a laser cutter (Q4, second). After P10a. TASK-0398, ADR-0160. | 2 |
| P10c | The export of a sheet as PDF, for the documentation (Q4, third). After P10b. TASK-0401, ADR-0161. | 2–3 |
| P11 | Joints in the Document: connectors, a fixed joint, a pivot and a slider between two bodies of one part, in a kinematic tree with no solver; limits as a cosine and a sine; the states tight and loose; a refusal of a joint that closes a loop; a joint declares its two parts as an intended contact; a command places a body by two connectors one time. P11.0 is its ADR: it decides the model of a move from the measure of K10 (ADR-0126 items 2 and 3, ADR-0157 items 2 to 5, R-0070). On 2026-11-25 the owner answered Q1 A: P11.0 decides a model of placements. Each body keeps its shape in its own frame, and a joint or a move changes only a stored placement, a rotation matrix and a translation, so the exact numbers do not grow (K10a measured a numerator of 2576 digits after 150 turns). It changes the public shape of `Engine.Contracts`, so its ADR comes in the same commit. P11.0 is done (row P11.0, ADR-0191, v0.458): 150 turns with `PlaceBody` give a numerator of 19 digits. Commands and queries for the AI. After K10 and K17. | 3–5 |
| P11.0 | The model of a move: a body has a placement, a turn and an offset, and the absolute command `PlaceBody` sets it, so a move keeps the identity and the exact shape of a body; each reader of the geometry applies the placement, with a test of each; the measure of K10a again with `PlaceBody` (the answers Q1 to Q7 A of the owner of 2026-11-27). TASK-0474, ADR-0191. | 2–3 |
| P11a | The joints of a part: the record of a joint in the Document, a connector on a face or a datum with its frame in the frame of its body, the kinds fixed, pivot and slider, a value and limits as a cosine and a sine or a distance, a tree with one parent and no loop, the commands `AddJoint`, `SetJointValue` and `RemoveJoint`, which place the child and each body under it, and the query `GetJoints` (the answers "Yes, all A" of the owner of 2026-11-28 to Q1 to Q7). P11b adds the loose state, the intended pairs in `CheckInterference` and `PlaceByConnectors`. TASK-0479, ADR-0193. | 2–3 |
| P11b | The rest of row P11: a joint is tight or loose, and `SetJointState` sets it; each joint of the Document is an intended pair of `CheckInterference`; `PlaceByConnectors` places a child by two connectors one time and records no joint (the answers Q5 A and Q6 A of the owner of 2026-11-28). After the second review of 2026-11-28. TASK-0489, ADR-0194. | 1–2 |
| P11c1 | A joint at the current place and a connector from numbers on each body (the owner, 2026-12-05, Q2 A and C1 A; G5 A of 2026-12-06; ADR-0213 items 1 and 2). `AddJoint` takes an option that keeps the placement of the child, for each kind: the engine computes the frame of the child connector as child⁻¹ · parent · frame(parent connector) · motion · flip, and nothing moves. The modes of a mesh frame of ADR-0209 take each body, native or mesh. The probe of the determinism hash gets a step, and the row ends with the hash of the phone (step 10 of `docs/android-test-sheet.md`). Its ADR amends ADR-0193, ADR-0209 item 2 and ADR-0212 items 1 and 5; P11c1 and P11c2 together amend ADR-0193 items 1 to 6. The ring offers "Joint" on each body, native or mesh, and not only on a mesh body as since R36 (Q6 A of the review of the phone). Acceptance: a person fixes the panels of a shelf that the person placed by hand, and nothing moves. After K32. Done at v0.524 (TASK-0540, ADR-0228): `AddJoint` takes the option `asPlaced` with no value, and the engine computes the child connector, so nothing moves (the owner, 2026-12-10, Q1 A and Q2 A). The modes of a mesh frame take each body. "Joint" is on each body that no joint holds, and a tap on the other body gives the parent (Q3 A). A frame goes through each `Translate` and `Rotate` of its body (Q4 A). The probe has the new step; the run of the phone stays with R-0090. | 1 |
| P11c2 | The kind `planar` and the free motions (the owner, 2026-12-05, C1 A; G5 A and G6 A of 2026-12-06; ADR-0213 items 3 and 4). `planar` puts a face of the child on a face of the parent, with one parent: it stores the two distances along the face and the turn as a cosine and a sine from the current place, an offset along the normal and the alignment (default opposite), and no limits; `SetJointValue` drags the child along the face. The fields of the record come from the proof of P11d1, so that several parents need no new record later. A query gives the free motions of each body in the tree. Each consumer that switches on the kind of a joint decides `planar`: the URDF export, `CheckTravel` and `CheckEnvelope` refuse it with a code, and no consumer treats it as another kind (today `UrdfExport` ends with `_ => "fixed"`). The probe of the determinism hash gets a step, and the row ends with the hash of the phone. Its ADR amends ADR-0193, uses the function of K33 and registers the codes. Acceptance: a board slides along its side with `SetJointValue`, a move of the side carries the board, and an export of a `planar` joint gives the code. After P11c1, P11d1 and K33. Done at v0.527 (TASK-0543, ADR-0231): `JointValue` gets `U` and `V`, not written when 0, and `JointRecord` gets `Alignment` (the owner, 2026-12-10, Q1 A). `AddJoint` moves the child onto the face and keeps its place along it and its nearest turn (Q2 A); a face that looks the other way is refused by the test of K33. `SetJointValue` takes each part that changes. The URDF export, `CheckTravel`, `CheckEnvelope` and `CheckPoses` refuse `planar` with `E-JOINT-KIND-UNSUPPORTED` (Q3 A). `GetFreeMotions` gives each motion with its joint and its axis (Q4 A). The probe has the new step; the run of the phone stays with R-0090. | 1–2 |
| P11d1 | The proof of several parents, with tests only (G6 A of 2026-12-06; ADR-0213 item 4). Tests prove the closed forms of the turn and of the translation for `planar` constraints from several parents, and the projection of a free degree of freedom onto the set that the other constraints allow, with + − × ÷ and sqrt only. No command, no change of the contract and no record; the result gives the fields that P11c2 stores. If a closed form fails, the task stops and asks the owner. After K33. Done at v0.526 (TASK-0542, ADR-0230): the internal class `PlanarForms` in `Engine.Core` has no caller until P11d2, and ten tests prove it (the owner, 2026-12-10, Q1 A). The turn comes from the first two faces that can fix it, the move is the nearest place to the first face, and a turn that cannot hold is the nearest one with the state "fails" (Q2 A). The fields of ADR-0213 item 3 are enough for several parents. | 1 |
| P11d2 | Several parents for `planar` constraints (the owner, 2026-12-05, C2 A, C3 A and C6 A, ADR-0213 items 4 and 5). The constraints make a directed graph of bodies with no cycle, and one pass places each body after its live parents, with the order of the log for a tie. The placing set is chosen in the order of the log, and each other constraint is a check with a fault state; a failed check refuses no edit. A degree of freedom that stays free takes its value from the first constraint, projected onto the set that the others allow. The turn and the translation have closed forms; another combination is refused with a code that names the case. The function of K33 decides "parallel" and "redundant". The pass gives the status: each body free, partly fixed or fixed, with its free motions, and each constraint places, holds or fails. The closed forms and the projection come from the proof of P11d1. Its ADR says how a constraint names a group of P18 (G9 A of 2026-12-06). Its ADR amends ADR-0193 item 6 and ADR-0157 item 3, and gives a rule to `SetJointValue`, `PlaceBody`, `PlaceByConnectors`, the loose state and the travel checks. Acceptance: a shelf board on the left side, on the back and at a distance from the floor is fixed, and a move of the back moves it. After P11c2 and P18. Done at v0.534 (TASK-0550, ADR-0237): the first parent joint has any kind and each later one is planar (Q1 B of 2026-12-13); the first joint takes the values and the later ones take none (Q2 A); `GetFreeMotions` gives the state of each body and of each parent joint, and the structure tree shows the joints that fail (Q3 B); `AddJoint`, a rigid `AddGroup` and a boolean take one rule (Q4 A); the travel checks and the URDF export refuse a body with several parent joints with `E-JOINT-PARENTS-UNSUPPORTED`. | 2–3 |
| P11e | An overlap of the two bodies of a joint is a fault again, and `CheckTravel` no longer exempts the pair; a contact stays no fault (the owner, 2026-12-05, C4 A, ADR-0213 item 6). A Document with such an overlap starts to report a fault. A joined contact at a turned pose can give a small overlap from the rounding of the placements (R-0093), so the class of a joined contact comes from the function of K33 (G7 A of 2026-12-06). Its ADR amends ADR-0157 item 5, ADR-0182 item 5, ADR-0194 item 3 and ADR-0195 item 2. After P11d2 and P13a (G12 item 2 A). Done at v0.536 (TASK-0552, ADR-0239): a joint pair is not intended, so its overlap is a fault in `CheckInterference`, `CheckPoses`, the preview and the status line; the travel tests the overlap of a joint pair at samples at most 1 mm apart, and its contact does not stop it ("Overlap at samples", 2026-12-14); a joint pair of meshes whose triangles cross keeps `Overlapping` and `Crossings` with no fault ("No fault, marked"), which closes R-0098; `intendedPairs` keeps its exemption ("Keep it"). The ADR also amends ADR-0196, ADR-0210 and ADR-0215. | 1 |
| P12 | The parametric loop: the missing edits that K10 found, and the checks that run again after a rebuild, in one window, with no STL and no manual history (capability 3). After K12 and K13, and after R37 (the owner, 2026-12-04, Q6 A, ADR-0207 item 7). It comes with the rows of the shelf, before the Spiderbot V6 (G12 item 1 A of 2026-12-06). Done at v0.542 (TASK-0558, ADR-0245): the commands `SetBoxSize` and `SetCylinderSize` change the size in effect, and the box or the cylinder and each step of its chain rebuild; `GetFeatures` gives the size in effect; "Set size" opens from a selected face of a box or a cylinder, live or consumed, with the diameter of a cylinder; after the edit the status line says what changed in the overlaps, as "Size set · 1 new overlap: Knob and Bracket". A cone, a sphere and a torus have no edit of their size yet. | 1–2 |
| P13a | A requirement in the Document, thin (G12 item 2 A of 2026-12-06): a text, a value, a unit, references to bodies, faces or joints, and a status: measured, estimated, to verify physically, or verified physically with a date and a result (ADR-0157 item 7). An intended contact has the meaning of K33. Its ADR changes the contract. After K33, before R43 and P11e. Done at v0.522 (TASK-0538, ADR-0226): `AddRequirement`, `SetRequirementStatus` and `RemoveRequirement` change a requirement, `GetRequirements` reads it, and three events carry it. The value has a unit of a fixed list (mm, mm2, mm3, deg, g, N or none), the references are one text list of bodies, joints and faces, and the status `verified` holds the date, the result and the note of the physical test (the owner, 2026-12-09). P13a stores no intended contact: each joint declares its pair, and P13b stores the others (ADR-0226 item 9 amends ADR-0225 item 6). | 1–2 |
| P13b | The rest of P13: the assumptions, the intended contacts that no joint declares, and the rule of a gap as a requirement with a value of the process (ADR-0126 item 5, ADR-0157 items 5 and 7). After P13a and P0.145. Step 1 done at v0.553 (TASK-0569, ADR-0253): `CheckInterference` takes a requirement of the gap of the process and gives each pair that is Apart against its value. Done at v0.554 (TASK-0570, ADR-0254): a requirement has the kind "requirement" or "assumption", and the commands `AddIntendedContact` and `RemoveIntendedContact` hold an intended contact that no joint declares, which `CheckInterference` treats as an intended pair (the owner, "All a", 2026-12-18). | 1–2 |
| P14 | The role of a body (to print, context, excluded from an envelope) and the print export: one STL for each chosen part, in millimetres, with a check that its mesh is closed and has no degenerate triangle; 3MF later (ADR-0126 items 6 and 7). After P11. The owner answered "P14, all A" on 2026-11-28 (TASK-0494, ADR-0197). | 1–2 |
| P15 | The preview of a proposal (S11 of `docs/proposals/2026-11-10-gaps-to-the-render.md`): the host runs the commands of a proposal on a fork of the Document, with no change of the first Document or of its log, and gives the outcome of each command and four differences: the bodies, the state of the solver, the measures (K15) and the checks (K11). Its ADR gives the design of the second Document (R-0055, ADR-0157 item 8). After K11. The owner answered Q1 to Q5 of the third codebase review of 2026-11-21 with option A on 2026-11-22 (ADR-0185), and the row has two parts. | 3–5 |
| P15a | The fork and the first difference: a copy of the log under the serial lock, a replay in a new session with its own backend off the lock, the commands of the proposal as an accept applies them, the outcome of each command and the bodies added, removed and changed by content; computed at the post and at each new version, one preview for each proposal of the queue, and the route `GET /proposals/{id}/preview` (ADR-0185 items 1 to 7). TASK-0456, ADR-0185. | 2–3 |
| P15b | The three other differences of the preview: the state of the solver of each changed sketch, the measures of K15 of each added or changed body to the double, and the checks of K11 of the pairs with a changed body under the bound of work, with the state `limit` (ADR-0185 items 8 to 10, Q4 A and Q5 A). After P15a. TASK-0459, ADR-0185. | 1–2 |
| P16 | The accept after a preview: the accept runs the dry run again; it applies when the result equals the result that the person saw, shows the new preview when it differs, and applies each command or none; one proposal is one step of undo. Its ADR amends ADR-0092 items 4 and 6, ADR-0130 item 4 and ADR-0031 (ADR-0157 items 9 and 10). After P15 and R25. The owner answered the codebase review of 2026-11-23 on 2026-11-23 ("all A"): Q2 A, a new optional field of a command, the identifier of its group, which the accept sets; the history joins the steps of one group, and an ADR comes in the same commit. Q3 A, each command commits as a step of the group, and a failure gives an `Undo` of the group, which the log holds; the proposal is failed. Q4 A, an accept at the version of the last preview runs no new fork, because the replay rule makes that preview the result; a new fork runs only for a new version. Q6 A, a bound of the sum of the work of the checks of one preview: the check gives the work of a pair before it splits, the fork adds the work of its pairs, and each pair after the bound has the state `limit`; in P16 or in a task before it (ADR-0185, History). On 2026-11-24 the owner ordered "Start P16". TASK-0463, ADR-0188. | 2–3 |
| P17 | The guide for an agent in `docs/`: the loop read, measure, propose and check, with the SVG of a view (P10a) as its picture (ADR-0157 item 13). After K11 and P10a. TASK-0439. | 1 |
| P17b | The route of an agent to its fork (G2 A of 2026-12-06, which amends the one door of ADR-0214 item 1; ADR-0213 item 14). On the desktop, `POST /commands` from the surface goes to the fork of the agent of P27, and never to the Document of the person; the ADR decides where `POST /document/open`, `POST /document/save` and a query of the agent go; only the Accept of the person applies the log of the fork. Each consumer keeps the same commands, queries and events, so the charter line "No consumer has a privilege" stays true and needs no new text. `engine-api-http` keeps its direct commands. The guide for an agent (`docs/guides/agent-loop.md`) already tells an agent to propose a change (P17); it gets the route and the rule that an edit of the person while the agent works is intent (ADR-0214 item 2). Its ADR amends ADR-0019 item 2 and ADR-0092 item 2. Acceptance: an agent sends `POST /commands` to the desktop, the Document of the person does not change, and the change shows as the proposal of the fork. After P27 and P0.217. Done at v0.517 (TASK-0533, ADR-0223): the write policy `EngineHost.CommandsToFork` of the desktop sends `POST /commands` to the fork and opens it at the first command, `POST /queries` reads the fork while one is open, `POST /document/open` and `POST /document/save` give the new code `E-API-PERSON-ONLY`, and the setting `Desktop:AgentDirect` gives a direct run with "AGENT CHANGES DIRECTLY" in the top bar (ADR-0214 item 1). | 1 |
| P18 | Groups of bodies in the Document: a named set of parts by identity, which can hold groups (ADR-0157 item 1). A group is rigid by default: its rigidity is a "Fix here" joint of P11c1 from each member to its first member (G9 A of 2026-12-06), so the graph of P11d2 sees a group as joints. Its ADR gives the record. After P11c1, before P11d2. Done at v0.531 (TASK-0547, ADR-0235): `AddGroup` writes a `GroupRecord` and, for a rigid group, a fixed joint as placed from the first body to the first body of each other member (Q1 A of 2026-12-12); a member that a joint holds is refused with `E-GROUP-MEMBER-HELD` (Q2 A); a group of groups joins the first bodies, and the structure tree shows each group as a row with its members under it (Q3 A); `RemoveGroup` removes the group and its joints (Q4 A). | 1–2 |
| P19 | A screw as data in the Document: a standard, a size, a pitch, a length and a head, on an axis (ADR-0157). Its ADR gives the record and the tables. After P13a. Done at v0.555 (TASK-0571, ADR-0255): `AddScrew` and `RemoveScrew` hold a screw on the axis of a hole and the plane of its seat, with the table ISO metric coarse M2 to M12 and the heads ISO 4762, ISO 7380 and ISO 10642, and `GetScrews` gives its place (the owner, "All a", 2026-12-18). | 2 |
| P20 | Instances of a body inside one Document: a source and its instances, each with a place and no geometry of its own, and a copy as a new source (ADR-0157 item 1, the second stage). Its ADR decides the model with the result of P11.0. The owner took "all a" on 2026-12-18 and moved it before R24 (Q0 A). P20a done at v0.562 (TASK-0578, ADR-0262): the field `Source`, `AddInstance`, the follow of the source, the refusal of a step that consumes an instance, and the fault of a gone source. P20b holds the rest. | 2 |
| P20b | `MakeIndependent`: an instance becomes a body with a shape of its own, which a later edit of its source does not change (Q2 A of 2026-12-18, ADR-0262 item 5). Its ADR decides how the owned kernel builds a frozen shape again. After P20a. Done at v0.565 (TASK-0581, ADR-0265): the graph before the step builds the frozen shape. | 1–2 |
| P21 | Two queries for an agent: the sheets of the Document, and the live bodies with their names (R-0075, Q5 A of 2026-11-25). Each is a new shape of `Engine.Contracts`, so an ADR comes in the same commit, with tested examples in `docs/guides/agent-loop.md` section 12. After P0.188. The results are records of `Engine.Core/Queries`, as for `GetConnectors`, so no file of `Engine.Contracts` changes; the new shape is that of the public surface. TASK-0471, ADR-0189. | 1 |
| P22a | A URDF export of the bodies and the joints, kinematic first (the owner, 2026-12-04, Q3 A of P0.208, row (4); Q7 A, Q8 A and Q9 A of the proposal, ADR-0207). URDF (Unified Robot Description Format) is the XML file of links and joints that free simulators read. One link for each body that a joint holds and for the root, with its STL mesh in the frame of its body; each joint fixed, revolute, continuous or prismatic, with its origin, its axis and its limits from the connector frames; no `Math.Atan2` (determinism rule 1). The file never enters a command, an event, the Document or the log (anti-objective 5), and the engine starts no simulator: a person or a client runs a free program outside the engine, because the engine knows nothing about processes (`CLAUDE.md`). Each angle comes from `MeasureCurve.Angle`, and a replay gives the same export bytes on each platform of the pipeline (Q9 A). Acceptance: in MuJoCo, which the owner runs by hand (Q8 A), the pose of each link equals the pose of the engine within 1e-6 m at ten joint values. Its ADR comes first. After K26 and P0.210. The owner answered its four questions on 2026-12-05 (ADR-0211). Done at v0.501: GET /export/urdf and engine export urdf; the kinematics of the file give the places of the engine within 1e-6 m at ten values in a test; the run in MuJoCo by the owner is still to come. TASK-0518. | 2 |
| P22b | Mass in the export: `GetMassProperties` takes a closed mesh body (the volume, the centre and the six numbers of the inertia for a density of one, with + − × ÷ only, "exact for the mesh only"), and the export takes a density and writes the inertia of each link. The rows S2.2 and S3.1 of the plan calculate the mass, the centre and the inertia of a shape, a closed mesh included. The inertia in the URDF file waits until a person needs that file in another program. | 1–2 |
| P23 | The context of the person as a message of the session, and the targets of a proposal, on the surface (the owner, 2026-12-05, Q4 A, ADR-0213 item 8). At each change of the selection the window sends its host one message: the path of the selection (the body, the face and the edge, with the identifiers of the Document), the focus, the hidden bodies, the direction of the view, the active tool and the open proposal. The host keeps the last message only, puts a copy on the event stream, and gives it at `GET /context`. The message never enters the Document, a command or the log (ADR-0092 item 1). A proposal can name targets, and a proposal with targets and no command is a question whose accept means "yes, this one". The guide of P17b gets the targets. Its ADR amends ADR-0007 (a shared selection after V2) and ADR-0092 item 2 (from 1 to 16 commands). No technical link: the section "Order" puts it after R38b (G3 A of 2026-12-06). Done at v0.539 (TASK-0555, ADR-0242). | 2 |
| P24 | Dropped on 2026-12-06 (G12 item 3 A): the row leaves the order until a real run of an external program needs a record. The row stays in the table, so that R37 and ADR-0207 keep their reference, and its text stays for that day; its names P13 and R37 are those of 2026-12-04. The record of a run of an external program: a command records the name and the version of the program, the SHA-256 of its input and of its result in the asset store (ADR-0044), and the requirement of P13 that the run answers, with a status. A client runs the program, and the engine starts no process (anti-objective 15). When it starts, it removes the non-goal "A record in the Document of a run of an external program" of the charter, and it amends anti-objective 5 (item 5 of section "Objectives for motion simulation and FEM" of `docs/proposals/2026-12-04-queue-motion-and-fem.md`). After P13 and R37. | to estimate |
| P25 | A command `RemoveBody` and a query of the dependants of a body: each joint, datum, sketch and later command that uses it (the review of the owner on the PC, item 2; G8 A of 2026-12-06; ADR-0213). A removal turns each dependant into an unresolved reference, which the charter names as a normal state of a rebuild, and a joint whose parent is not live places nothing (ADR-0193). The preview of a proposal and the label of R43 show each dependant before the Accept. Hide (`SetBodyVisibility`) stays apart. Its ADR changes the contract. Acceptance: a proposal removes the back panel of the shelf, and the preview names the joints and the dimensions that become unresolved. No technical link to P23 (G3 A). Done at v0.543 (TASK-0559, ADR-0246): `RemoveBody` consumes the live body and makes none, so an undo gives it back; `GetBodyDependants` gives the joints, groups, requirements, datums, sketches and dimensions of a sheet that use the body, and with no body the unresolved ones of the Document; a datum and a reference of a sketch keep their last place with a fault; the preview of a proposal gains `dependants`, and Accept says "· N become unresolved". In the window "Remove" follows "Hide" on the ring and in the command line; a body with dependants opens a card with "Remove", "Remove with its joints" (one step of undo) and "Cancel", and the structure view lists the unresolved dependants with "Remove" for each one that a command removes. On a ring with no room for one more segment "Remove" takes the place of "Dimensions" (the owner, 2026-12-16). | 2 |
| P26 | A reason with a reject (the owner, 2026-12-05, Q2 A of R-0094; ADR-0214 item 3): Reject opens the reasons "Wrong piece", "Wrong value", "Wrong approach", "Split it", "Not now" and "No reason", and takes a text of at most 280 characters from the command line; a reject costs two taps. The closed proposal gives `answer`: `reason` (`wrong-target`, `wrong-value`, `wrong-approach`, `split`, `later` or null) and `text` (or null), and `IProposalDesk.Reject` takes both. The guide gives the meaning of each reason and says that an agent ignores a value it does not know. Its ADR amends ADR-0092 items 4 and 6. Acceptance: a reject with "Wrong value" and the text "keep 70" gives both on `GET /proposals/{id}`. From `main`, before R43. Done at v0.509 (TASK-0526, ADR-0217): a tap on Reject opens the six reasons under its circle, a tap on a reason rejects with its value and the text of the command line, and the guide gives the meaning of each reason with a runnable example. | 1 |
| P27 | The fork of the agent (G2 A of 2026-12-06, which replaces the draft of ADR-0214 item 5; ADR-0213 item 14). The desktop gives an agent a fork of the Document that stays open: a second `DocumentSession` with its own backend (ADR-0185). The agent sends normal commands and queries to its fork and reads its own checks, and the person sees no Accept for them. The log of the fork since its base is the proposal. While the agent works, the window shows "AGENT IS WORKING · n commands" and does not dim the tools. When the agent asks for a review, the arc, the preview and the label of R43 appear, and the Accept is one `ApplyGroup` and one step of undo with the key of the version (ADR-0188 item 6). A commit of the person moves the base of the fork, and the fork applies its log again; a command that no longer applies shows to the agent as `failedIndex`. The task measures the time of that replay at each commit of the person, on the shelf and on the SIXpack, and states a limit; a fork from a checkpoint is built only if the measure passes the limit (G12 item 7 A). The fork is lost when the desktop closes. Its ADR amends ADR-0185 items 2, 3 and 5 and ADR-0092 items 2, 3 and 7. Acceptance: an agent builds a change of 40 commands on its fork, checks it with queries, and the person accepts it in one step. After R43. Done at v0.513 (TASK-0529, ADR-0220): the routes `/fork`, `/fork/commands`, `/fork/queries` and `/fork/review`, at most 256 commands and no `Undo`, four new codes `E-API-FORK-*`, a replay by a worker at each commit of the person, and the word in the colour of a quiet text. The measure gave 2 ms on the shelf and 10 ms on the SIXpack for one replay with 40 commands; the limit is 2 seconds, so the fork from a checkpoint is not built. | 2 |
| P28 | A scenario harness (G12 item 5 A of 2026-12-06): a test takes the builder of a Document and its criteria as data, so the shelf, the lamp of K10b and the SIXpack of R37 are fixtures of one harness. The section "Order" puts it before R45. Done at v0.541 (TASK-0557, ADR-0244): a scenario is a builder and a list of typed criteria (the bodies, a box, an envelope, the class of a pair, the count of the joints, no fault, a save and an open); the tables of the bookcase and of the lamp moved into the fixtures, and the SIXpack is a fixture that needs the robot files of the owner. The owner chose a program too: `eng/scenario-run` builds one fixture and prints each criterion. | 1 |
| P29 | The proposal queue in the session layer of the host (G12 item 6 A of 2026-12-06). Today the queue is in the surface library (`Engine.Api.Http/Proposals.cs`), so the phone, which has no HTTP surface (ADR-0092 item 8), cannot show a proposal. The queue moves to the session of the host, and the surface reads it there. Its ADR amends ADR-0092. Acceptance: a test shows a proposal in the session of the phone host with no HTTP. After P27. Done at v0.551 (TASK-0567, ADR-0251): the queue of the proposals is in `Engine.Core/Proposing/`, the host with no surface (`LocalSessionHost`, the phone) keeps a queue with previews and gives the window the desk of the proposals, and no source posts a proposal on the phone yet. | 1–2 |

## Track R — The renderer

Each phase ends with something that a person can observe.

| Phase | Content | Evenings |
|---|---|---|
| R1 | Upgrade the Vulkan binding. Move the Vulkan code into a first-party project. TASK-0027, shipped at v0.28 (ADR-0017). | 2–4 |
| R2 | A tessellation capability. A mesh leaves the geometry backend. TASK-0028. | 4–6 |
| R3 | A pipeline. A triangle, then an indexed mesh. TASK-0069. | 4–6 |
| R4 | A camera with depth. An orbit camera, reversed depth, and a draw list over the scene graph (ADR-0023). TASK-0070. | 5–7 |
| R5 | Geometry from the engine. Subscribe to events, fetch a mesh, draw it. Subtract a double-precision origin before the narrowing to float. Choose `frontFace` together with the viewport flip. TASK-0071. | 6–8 |
| R6 | Observe a cut. The live body set of ADR-0021 gives the result. A headless image test. TASK-0076. | 6–8 |
| R7 | Device-tagged pointer samples. The intent layer and the parity test. TASK-0082. | 5–7 |
| R7b | Text and panels. Dear ImGui through ImGui.NET, a first-party 2D renderer, and the input of the intent layer (ADR-0027). TASK-0084. | 4–6 |
| R8a | Name and visibility in the engine. The commands `RenameBody` and `SetBodyVisibility`, the query `GetBodyInfo`, the event kind `body.changed`, and ADR-0028. TASK-0085. | 3–4 |
| R8b | Name and visibility in the desktop. The pick of one body, a highlight, the gestures, and the text field of R7b. The selection stays a state of the client (ADR-0007). The camera frames the bodies only when the set goes from empty to not empty (KD6). TASK-0086. | 4–5 |
| R9 | A transform gizmo at a constant screen size. After the milestone "CAD on one part" (KD2). Translate only, from the defaults R9-Q1 to Q8 of 2026-10-27. ADR-0038, TASK-0113. | 5–8 |
| R10 | A numeric pad and an expression evaluator. The pad gives the sizes of a new box and the offsets of a move; the drags of the camera have no numeric equivalent. The keys of undo and redo (R-0041). ADR-0032, TASK-0094. | 3–5 |
| R11a | A tap of the sketch snaps to a midpoint, a line, a curve or the grid (the codebase review of 2026-10-31, sections 5 and 6, Q2 A). TASK-0131. | 3–4 |
| R11b | The mark of the snap under the mouse, and under a finger before its tap (ADR-0041 item 6). TASK-0134. | 2–3 |
| R11c | A tap of the sketch snaps to the intersection of two lines, of a line and a curve, or of two curves (the owner, 2026-11-02). TASK-0165. | 2–3 |
| R11 | Escalated selection and a snap engine. Closed after R11c: R11a to R11c give the snaps, and the escalated selection moves to R12 (the owner, 2026-11-02). | 4–6 |
| R12 | The escalated selection of faces and edges. It needs a stable identity of each face and each edge, so it comes after K4 (ADR-0041 item 5; the owner, 2026-11-02). | 4–6 |
| R12a | A second tap on the selected body selects the face under the point: the outline of each face name in `GetFaces`, its mark in the scene, and the face in the panel with a button Sketch (ADR-0075). TASK-0236. | 2–3 |
| R12b | A tap near an edge of the selected face selects the edge: an edge is the pair of the names of its two faces, `GetFaces` gives the edges, and the panel gives the length (ADR-0077). TASK-0245. | 2–3 |
| R13 | The dimension overlay of the desktop: a toggle in the panel, the overall size of the visible bodies or of each live body, and the size and the thickness of a selected body, as lines with labels in the scene (the owner, 2026-11-03; four answers of 2026-11-04). ADR-0056, TASK-0178. | 2–4 |
| R14a | Android in the charter: objective 8 and anti-objective 16, the closure of R-0020, ADR-0061 with its amendments of ADR-0017 and ADR-0027, and the rows R14b to R14g (the Android order of the owner, 2026-11-05). TASK-0193. | 1 |
| R14b | The host owns the document session, the surface mounts on that session as an option, and an open of a file stays in the same process (`3DEngine/DesktopDocument.cs`). The behaviour of the desktop does not change, and tests prove it (ADR-0061 item 9). TASK-0194. | 2–4 |
| R14c | `ppy.SDL3-CS` replaces `Alimer.Bindings.SDL` on the desktop, with no change of behaviour and no file of 32-bit x86; the image tests stay green (ADR-0061 item 5). TASK-0195. | 2–4 |
| R14d | The native builds of Manifold and cimgui for `android-arm64` and `android-x64` on GitHub Actions, with the NDK, serial (ADR-0061 items 6 and 7). TASK-0196. | 3–6 |
| R14e | The Android host: a `net10.0-android` project, an activity that subclasses `SDLActivity`, the APK, the document picker for Open and Save, a new surface and swapchain after a loss, the pre-rotation, and a pause in the background. A box, a subtract and the cut on the S23 Ultra, and a test sheet for the owner. The row closes only after the test of the owner (ADR-0061 item 9). | 10–20 |
| R14e1 | The drawing code of the desktop becomes the library `3DEngine.App`, which an Android program can reference: it reaches the session through `ISessionHost` and the files through `IDocumentFiles`, and it references no surface and no ASP.NET Core. No change of behaviour (ADR-0072). TASK-0222. | 2–3 |
| R14e2 | The Android program: a `net10.0-android` project for `android-arm64` and `android-x64`, an activity that subclasses `SDLActivity`, a session of its own, and an APK that draws its document with `3DEngine.App` and holds the native libraries of R14d (ADR-0061, ADR-0072). TASK-0226. | 3–5 |
| R14e3 | A person cuts a body in the panel with no agent, the phone keeps its document through the background with a new engine at each return, the screen stays in portrait, and the owner has a test sheet (ADR-0073). TASK-0227. | 2–3 |
| R14f | The gate of Android: a job builds the APK at each push, a job runs the x86-64 emulator with software Vulkan and a smoke test, and the pipeline compares the hash of Android with the hashes of the desktop runners (ADR-0061 items 1 and 8). | 4–8 |
| R14f1 | The pipeline builds the APK of the phone at each push, checks its ABIs and its native libraries, and keeps the APK for the owner (ADR-0061 item 9). TASK-0228. | 1 |
| R14f2 | The APK holds its assemblies, and the pipeline starts it on the x86-64 emulator with Vulkan in software and reads its log (ADR-0061 item 9). TASK-0229. | 1–2 |
| R14f3 | The probe of the determinism hash moves into `Engine.Core`, the program of the phone runs it on the emulator, and the pipeline compares four platforms (ADR-0061 item 8, ADR-0074). TASK-0233. | 1–2 |
| R14g | The layout of the phone, inside the redesign of the desktop: each region of the redesign gives its form on the screen of the S23 Ultra (ADR-0061 item 9). The review of the phone of 2026-12-06 (`docs/proposals/2026-12-06-owner-review-phone.md`, B4 and B8) is an input: the keyboard at the start and not at a name, and "Show" in the status line. Row R47 holds B3, the size of the controls. | 8–15 |
| R15 | The user interface of the desktop is one partial file for each region: the panel, the overlays, the window of the sketch, the window of the images and the pad, with no change of a line of code (the fallback queue of the owner, 2026-11-05). TASK-0234. | 1 |
| R16 | The redesign of the desktop and of the phone, from the designer brief of 2026-11-05 (the "mix" direction): the theme and the fonts, then the layout slice by slice, with no change of the contract (the owner, 2026-11-06, evening). | 20–40 |
| R16a | The theme "Proposed (harmonized)" of the brief: the colours of the panels, the clear of the scene, the colours of the marks and a casing under each mark, with no change of layout (ADR-0078). TASK-0246. | 1 |
| R16b1 | The fixed controls of the redesign: the title of the document in the title bar of the panel, Undo and Redo as round anchors at the bottom left, and the status line on their row (ADR-0080). TASK-0248. | 1 |
| R16b2 | The tool ring of the redesign: the tools of the selected body that need no text are segments of a ring next to it on a landscape display, and under the thumb on a portrait display (ADR-0081). TASK-0253. | 2 |
| R16c | The values on the edges of the redesign: the values of a selected extrude that a command changes sit on the edges that they measure, and a tap opens the pad of the value (ADR-0082). TASK-0254. | 2 |
| R16d | The rows of the redesign: the name, the state and the values of the selected body in rows with no panel at the upper right of a landscape display, and a tap on a value opens its pad (ADR-0084). TASK-0267. | 1 |
| R16e | The sketch under its body: "Edit" of the sketch of a live extrude keeps the camera and shows the sketch out of the body along the normal of its plane, with a line from each point to its place (ADR-0085). TASK-0273. | 1 |
| R16f | The tools of the sketch on the ring: while a sketch is active, the ring holds Line, Select, Circle, Arc and Finish beside the sketch (ADR-0086). TASK-0275. | 1 |
| R16g | "Constrain" on the ring of a sketch: a second ring of the kinds of a constraint that fit the selection, with "Back" (ADR-0087). TASK-0276. | 1 |
| R16h | The window of a sketch beside its ring: while the ring of a sketch shows, the window holds no tool, no Finish and no kind of a constraint (ADR-0088). TASK-0277. | 1 |
| R16i | The fonts of the redesign: Instrument Sans for the interface and JetBrains Mono for a value on an edge, after the owner allowed their download (ADR-0091). TASK-0292. | 1 |
| R16j | The layout of the mix with no panel chrome: the title of the document as a top bar, the panel with no title bar, ground or border under it, and the status line at the lower right in the mono font (ADR-0093; the owner, 2026-11-08). TASK-0304. | 1 |
| R16k | The framing of the mix: a framed part fills 45 % of the half picture, so it is about a third of the width at 1440 x 900, with room for the ring and the values (ADR-0094; the owner, 2026-11-08). TASK-0305. | 1 |
| R16l | The orbit ring of the mix: a guide circle, light segments with drawn icons and the short labels of the render, and a caption "TOOLS FOR" and the name to the right of the ring (ADR-0095; the owner, 2026-11-08). TASK-0306. | 1 |
| R16m | The camera of the session has the z axis up, as the render draws a part, with a yaw of 135° and a pitch of 30° at the start (ADR-0096; the first part of the slice "sketch plane" that the owner chose on 2026-11-08). TASK-0307. | 1 |
| R16n | The rows of an active sketch take the place of the panel at the left, with no chrome, and the ring of the sketch is on the right with icons and its caption, as the render "Mix 3" (ADR-0097; the slice "sketch plane" that the owner chose on 2026-11-08). TASK-0308. | 1 |
| R16o | The command line of the mix: Control and K give a field at the upper right the keys, a text lists the commands of the state, and Enter or a tap runs one; a command with a number opens its pad (ADR-0098; the last slice that the owner chose on 2026-11-08). TASK-0312. | 1 |
| R16p | The rows of a selected body take the place of the panel at the upper left, as the render "Mix 1": a tap on the name renames, the lines of the face, the edge, the size and the message and the list of a cut are under the values, and the command line holds the other controls (ADR-0099; the first of the four slices that the owner chose on 2026-11-08 after v0.297). TASK-0313. | 1 |
| R16q | The history arc of the mix: an arc at the lower left of the ring of a selected body, with one node for each step that made it from the query GetFeatures, and a tap on a node of a sketch opens its edit (ADR-0104; the second of the four slices that the owner chose on 2026-11-08 after v0.297). TASK-0325. | 1 |
| R16r | The agent arc of the mix: an agent posts a proposal of commands over HTTP, a queue of the host keeps it outside the log, and the desktop shows the oldest one on an amber arc above the selected body with Reject and Accept (ADR-0092, the answers of the owner of 2026-11-08: Q1 A, Q2 A, Q3 B, Q4 A; the third of the four slices). TASK-0326. | 2 |
| R16s | The values on the edges of an active sketch: each length constraint has a chip on the line or the curve that it measures, and a tap opens the pad of its value (ADR-0105; the last of the four slices that the owner chose on 2026-11-08 after v0.297). TASK-0327. | 1 |
| R16t | The pending chip of a proposal: a command of an agent that changes a value shows "C3  60 → 75 mm" on the chip of that value, and its line in the arc names the value (ADR-0110; the order of the owner of 2026-11-09, after the codebase review). TASK-0334. | 1 |
| R17 | The selection of the document and of one body: the person sees where the selection is in the document, goes up to the document, and reviews one body alone. From the proposal `docs/proposals/2026-11-08-document-and-body-selection.md`; the owner accepted each recommended answer on 2026-11-08. The components of an assembly (option C) wait for the decision of the owner on the non-goals "Multi-Document in one runtime" and "Assemblies". | 3–5 |
| R17a | A path line from the document to the selection: the file, the body, the face and the edge at the upper left, a tap on a segment and Escape go up one level, and the rows of the document with nothing selected (ADR-0100). TASK-0314. | 1–2 |
| R17b | A focus on one body: a state of the client that draws one body and writes nothing to the log, from the ring or the command line, with no double tap (ADR-0101). TASK-0315. | 1 |
| R18 | The look of the render "mix": the gaps between the window at v0.311 and the renders Mix 1 to Mix 4 of the designer brief, in slices S1 to S10 of the proposal `docs/proposals/2026-11-10-gaps-to-the-render.md`; the owner accepted each recommended answer on 2026-11-10. The preview of a proposal (S11, a dry run on a second Document) waits until R18i, and the author of a step (S12, a contract change) waits until after S11. | 12–18 |
| R18a | The look of the render: an almost black ground, thin outlined controls with no fill, the command line with a search mark and "Ctrl K", the states in green and red, and "AGENT IS WAITING" beside the command line (ADR-0108; S1, Q2 A). TASK-0332. | 1–2 |
| R18b | The edges of the body: an edge pass draws the edges as lines, the selected body has a transparent fill and dashed hidden edges, and a soft shadow is under it (ADR-0109; S2). TASK-0333. | 2–3 |
| R18c | The values as in the render: dimension lines with extension lines, pills in the mono font with three decimals and the unit, outside the silhouette of the body (ADR-0115; S3, Q6 A). TASK-0340. | 2 |
| R18d | The rows of a body as in the render: the name larger, the state in its colour, the row "Made from" with a tap that opens the sketch (ADR-0099 Q2), and labels from the direction of each value and the name of its constraint (ADR-0117; S4). TASK-0342. | 1–2 |
| R18e | "Edit sketch" and "Rename" on the ring of a body, and the history arc drawn with its nodes on the arc (ADR-0119; S5). TASK-0346. | 1–2 |
| R18f | The sketch as in the render: rows with the constraints, their residual and "Makes"; "Next point" and "Extrude" on the ring and in the command line; the plate under the body with its label and its caption (ADR-0120; S6). TASK-0347. | 2 |
| R18g | The fixed controls and the status as in the render: Frame and Home leave the row of the anchors (Q3 A), "Undo:" and the last step beside Undo, the log count and the state of the agent in the status line, and "saved" or "not saved" in the top bar (S7). TASK-0354. | 1 |
| R18h | A value typed in the command line goes to the pad of its command, through the evaluator (S8; ADR-0098 Q1 B of 2026-11-08). TASK-0357. | 1 |
| R18i | The proposal in the window: the old value crossed out and the new value in the rows and on the edge, a pending node on the history arc, a glow on the edge of the screen, and a message after Accept (S9). TASK-0358. | 2 |
| R18j | The comparison of R18 at 1280 by 720, 1024 by 768, 768 by 1024 and the phone, and the gaps that it finds (S10). TASK-0359. | 1 |
| R18k | The rows under the part on a portrait display: the rows of the selected body take the place of the panel, under the part, at the full width, and no chip lies over them; the controls of a selected body leave the panel, because it then shows in no orientation (gap H3 and Q4 A of `docs/proposals/2026-11-14-the-render-at-other-sizes.md`). After R18j. TASK-0360. | 2–3 |
| R18l | The labels of the corner ring of a portrait display: each label in its segment, with a narrower segment or a smaller text where a label does not fit (gap H4). After R18k. TASK-0363. | 1 |
| R18m | The caption of a proposal along the top of its arc, and the command lines under the arc and off each chip (gap H1). After R18l. TASK-0364. | 1 |
| R18n | The arc of a proposal right of the rows of the selected body at 1024 by 768, as the free ring stays right of the panel (gap H2). After R18m. TASK-0365. | 1 |
| R18o | On a portrait display the arc of a proposal above the part in place of the sheet (gap H5), split from R18m by ADR-0133 item 4. After R18n. TASK-0368. | 1 |
| R18p | The soft light of the render behind the scene: the ground goes from `#03060b` at the corners to `#0a1a28` at the middle, drawn first by the renderer, so each body lies over it (ADR-0186; the part of gap G1 that ADR-0108 item 1 kept for later). The owner asked for it on 2026-11-20. TASK-0458. | 1 |
| R19 | The responsive layout: each control stays in the display and free for a tap at six phone sizes in portrait, three in landscape, a tablet and two windows, with one test over all of them (ADR-0113; the order of the owner of 2026-11-10, after R17a). TASK-0336. | 1 |
| R20 | The UX test of a project of many pieces on 2026-11-10 (a copy of `Bibliotheque120.3de`, 19 bodies, 1280 by 720): seven problems and three improvements, in the proposal `docs/proposals/2026-11-10-ux-test-of-a-multi-part-project.md`; the owner took the three on 2026-11-10. | 4–6 |
| R20a | The ring does not take a tap meant for the model: only the icon and the label of a segment take a tap, a tap on a body under the rest of the band selects it, and the ring fades while the view turns or zooms (improvement A, problem 1; amends ADR-0081). TASK-0341. | 1–2 |
| R20b | The actions on the model are on the ring: "Dimensions" is a segment with the state of a tool in use, the selection stays after a Hide, the status line shows "N hidden · Show", and the ring of the document has "Show hidden" (improvement B, problems 2 and 5). After R20a. The owner asked for the dimensions first on 2026-11-11, so the row has two parts. | 2 |
| R20b1 | "Dimensions" is a segment of the ring of a body, with the state of a tool in use while the dimensions are on (ADR-0122). TASK-0348. | 1 |
| R20b2 | The selection stays after a Hide, the status line shows "N hidden · Show", and the ring of the document has "Show hidden". After R20b1. TASK-0351 (ADR-0124); the ring of the document waits for the owner (R-0064). | 1 |
| R20c | Each dimension says what it measures: the selected piece in the colour of the selection with its name, the whole in a neutral colour with "Overall", each label on a plate outside the silhouette, and no label under the status line, the ring or the history arc (improvement C, problems 3 and 4; amends ADR-0056). After R18c. TASK-0352 (ADR-0125). | 1–2 |
| R20d | No label of a dimension under the history arc, and no line of a dimension over a label of the history arc: the scenario of R20c in the window on 2026-11-20 found the history arc across "Overall · Y 400 mm" and a dimension line across "Box" (R-0065, due 2026-11-26). After P0.170 and the codebase review of 2026-11-20. TASK-0423. | 1 |
| R20e | "Show hidden" on the ring of the part while a body is hidden, and the part "N hidden · Show" on the path line where the status line has no room (ADR-0178, the answer of the owner to R-0064). After R20d. TASK-0424. | 1 |
| R21 | The flat views in the window: a front, a top, a side and the other three views with no perspective, one tap each, and a return to the 3D view; Frame fills the free part of the scene (ADR-0118 item 2; Q5 A of 2026-11-10; problem 6 of the UX test). After R18. | 2–3 |
| R21a | The flat views of the camera with no perspective, one source of the axes for the view, the pick, the overlay and the gizmo, and the commands of the views in the command line (ADR-0137). After R18. TASK-0369. | 1 |
| R21b | The controls of the six flat views and of the return to the 3D view, a button "Views" and a net, and the keys of the views (ADR-0137 item 5, ADR-0138). After R21a. TASK-0370. | 1 |
| R21c | Frame fills the free part of the scene, between the panels, the rows and the ring (ADR-0118 item 2; problem 6 of the UX test). After R21b. TASK-0372. | 1 |
| R22 | The right dimensions on a flat view: the values of the design, each one time in a view where its length is true, a chain with one reference in parentheses, a separate form for a size that no constraint fixes and for a lost value, and the place of each dimension proposed by the agent (ADR-0118 item 5). After K9. It needs a search of the free parts of a sketch in the solver. | 3–5 |
| R22a | In a flat view a value shows only where its length is true (ADR-0118 item 5, ADR-0146). After K9 and P0.151. TASK-0381. | 1 |
| R22b | A chain of n parts gives n − 1 values of the design and one reference in parentheses (ADR-0118 item 5, ADR-0146 item 2, ADR-0148). After R22a. TASK-0383. | 1–2 |
| R22c | A size that no constraint fixes and a lost value show in a separate form, from a search of the free parts of a sketch in the solver (ADR-0118 item 5, ADR-0146 item 2, ADR-0149; a lost value waits for P10). After R22b. TASK-0384. | 2 |
| R22d | The agent proposes the place of each dimension, and the person accepts or rejects it (ADR-0092, ADR-0118 item 5, ADR-0146 item 2). After R22c and P10: the place of a dimension is a command on a sheet (ADR-0118 item 3). It also gives the dimension line of a sheet: the ends of the measured edge on the paper and the flag "true length", in GetSheet and in the SVG (answer D7 A of 2026-11-15, ADR-0159 item 5). Done at v0.487: `GetSheet` gives the line of each dimension, the SVG draws it where the length is true, and the query `ProposeSheetDimensions` gives the true values of a view with a place for each, which an agent posts as a proposal; the PDF and the DXF file wait (R-0087). TASK-0504, ADR-0203. | 1–2 |
| R23 | A joint in the window: a rotation handle on a pivot and a pad for the angle, one `Rotate` at the end of a drag, and the contact and the envelope of the checks in the view. After P11. Since ADR-0191 and ADR-0193 the end of a drag sends one `SetJointValue` with a cosine and a sine, and no `Rotate`. Done at v0.483 with no envelope, which waits for K13: "Turn" and the pad of the angle in the place of "Move", a turn handle on the parent connector with a drag to a whole degree in the limits and its preview, and the first contact of `CheckTravel` on the arc of the limits. TASK-0497, ADR-0199. | 2 |
| R24 | The end-to-end scenario of the tilting support of a light: the AI finds the contact of the knob with the arm, proposes a new value, runs the checks again, and shows the envelope within 60 mm; the physical load test has its own recorded result, with the criteria C1 to C11 of the design file (ADR-0126, ADR-0157 item 12). After each phase of the assembly work, and after R37 (the owner, 2026-12-04, Q6 A, ADR-0207 item 7). | 1–2 |
| R25 | The preview of a proposal in the window: the new shape in dashed amber lines on the present shape, a switch "before, after, both", a table "measure, before, after", and the state of the solver after (gap G12 of the render, ADR-0157 item 8). Desktop first. After P15. The fork reads the triangles of each body with a new solid for a host that draws, and a panel at the lower right holds the switch, the table, the state of the solver and the checks that change. TASK-0462, ADR-0187. | 2 |
| R26 | The section view: a cut plane on an origin plane or on a datum, a pad for its offset, and a cap on the cut faces; presentation only (kernel boundary: section by a plane). After K10. TASK-0447, ADR-0184. | 1–2 |
| R27 | A tool of the window that turns a body, and the snap of a body to a body by two connectors (ADR-0157 items 3 and 4). After P11. Done at v0.485: "Turn" of a body that no joint holds opens a pad of an angle about the axis of the view and sends one `PlaceBody`; "Snap" of a body with a selected face arms the next tap on a face of another body, which sends one `PlaceByConnectors`; the two tools are in the command line, and on the ring where it has room. TASK-0503, ADR-0202. | 2 |
| R28 | The end-to-end scenario of the bookcase: the agent places the panels of a module by connectors, uses one module several times, checks the gaps and the screws, and proposes a change of a width, with the criteria C1 to C11 of the design file (ADR-0157 item 12). After P20 and K18. Done at v0.567 (TASK-0583, ADR-0267): an agent script builds three modules of four panels and proves C1 to C7, C9 and C11; C8 and C10 are criteria of the window, and the load test is the owner's. | 1–2 |
| R29 | The drag of a face as a change of the value that owns the face: the distance of an extrude or the size of a primitive (ADR-0157 item 15). After P12. Done at v0.566 (TASK-0582, ADR-0266): an arrow on the selected face of a box, a cylinder or the end of an extrude. | to estimate |
| R30a | The lines of the sheet in a flat view: a query of the lines of one frame from the code of GetSheet, read off the frame thread; a switch "Lines" (key L) with a light background, dashed hidden lines, no fill and no outline of a sketch; Frame fills the free part (ADR-0162 items 2 and 3). After P0.162. TASK-0406, ADR-0166. | 2 |
| R30b | "Add to sheet" and "Standard views" in the net of the views and in the command line; the pad of the paper and the scale; the place of a new view from the projection; the command ScaleSheetView (ADR-0162 items 4 to 6). After R30a. TASK-0407, ADR-0167. | 2 |
| R30c | The sheet page on the desktop and the phone: the paper, the frame, the title block, the views and the values from GetSheet; a tap on a view gives "Go to", "Scale" and "Remove"; a tap on the paper places a new view; a drag keeps the alignment and sends MoveSheetViews (ADR-0162 items 1, 5 and 10). After R30b. TASK-0408, ADR-0168. | 2–3 |
| R30d | The button "Export" on the sheet page: PDF, SVG and DXF, with the save dialog of the desktop and the save or share of the phone (ADR-0162 item 9). After R30h. TASK-0412, ADR-0170. | 1 |
| R30e | "Put on sheet" on a value chip of a flat view (ADR-0162 item 7). After R30h. TASK-0421, ADR-0176. | 1 |
| R30f | The proposal of the agent on the sheet page: amber boxes and amber values, Accept and Reject on the arc (ADR-0162 item 8). After R30h. TASK-0422, ADR-0177. | 1–2 |
| R30g | The flag of the hidden lines and the centre lines of each view, the centre lines and centre marks in GetSheet and the three files, and ⌀ for a whole circle; a contract change with its ADR (ADR-0162 items 11, 12, 14 and 17). After P0.162; it can run beside R30a to R30c. TASK-0405, ADR-0165. | 1–2 |
| R30h | The section view of a sheet: the cut line, the cut plane and its letter, the hatch and the label "A–A", in GetSheet, the files and the sheet page; a contract change with its ADR (ADR-0162 items 13 and 17). After R30c and R30g. TASK-0411 gives the engine, GetSheet and the files (ADR-0169); the action "Section" of the sheet page follows R30d (ADR-0169 item 8), as TASK-0413 (ADR-0171). | 2–3 |
| R30i | The title block of ISO 7200 by one command, the symbol of the projection and the centring marks; a contract change with its ADR (ADR-0162 items 15 and 17). After R30h. TASK-0428, ADR-0179. | 1 |
| R31a | The left panel leaves (the study of the left panel of 2026-11-18, the choice of the owner "B plus C"): with no selection the ring gives the tools of the part ("New", "Sketch", "Bodies", "Images") with a second level for "New" and "Sketch"; the file name of the path line opens a menu of the four file actions; "Dimensions" and "Hidden too" go to the net of the views; a structure view, folded to one row and with a ground when open, takes the place of the panel (ADR-0174). TASK-0419. | 2–3 |
| R31b | The rows of the structure view are 30 pixels high for a mouse or a pen and 44 pixels on a phone, with the setting "Compact" or "For touch" (the choice of the owner "B, 30 px" of 2026-11-18); a record that amends ADR-0027 item 6 for lists. After R31a. ADR-0175, TASK-0420. | 1–2 |
| R32a | At a portrait width of 360 pixels with a sheet, "N hidden" leaves the path line, and the ring keeps it as "Show hidden" (R-0072, Q3 A of 2026-11-25). `With_A_Sheet_The_Path_Line_And_The_Top_Bar_End_Left_Of_Views` passes at 360 pixels, and the record amends ADR-0178 item 2. After P0.188. TASK-0465. | 1 |
| R32b | On a landscape phone of 640 by 360, a ring of six segments moves away from the windows of the top left, and each segment keeps its 46 pixels (R-0076, Q4 A of 2026-11-25). `ResponsiveLayoutTests` has no exception for the state `SixSegments`, and the record amends the ADR item that places the ring. After R32a. Done at v0.452: the span turns down and the centre moves up, each segment keeps its angle of 0.42 radians (42 pixels at the inner radius of 100, not 46), and the labels side by side get smaller (the answer A of the owner of 2026-11-26); ADR-0113 item 5 and ADR-0132 item 2. TASK-0469. | 1 |
| R33 | Two answers of 2026-11-25 to ADR-0187 "Bad": while a preview shows, the outline of the selected body takes a colour apart from the amber of a proposal (Q6 A), and the new shape in "After" has a faint amber fill (Q7 A). After R25. Done at v0.453: the accent of the theme (#30eaff) for the edges, the fill and the dimensions of the selected body, and a fill at alpha 0.15 that comes after the dashed lines and has their colour; ADR-0187 item 9. TASK-0470. | 1 |
| R34 | The phone opens and saves a project file through the document picker of Android, which gives a content address and not a path (R-0056; the answer of the owner of 2026-11-26, "give the phone project files"). The home screen of the phone gets "Open project" and "Save" as the desktop has them (P9g). Its ADR decides how a content address takes the place of a folder; the ADR of R41 on the open of a project covers the phone, and R34 amends it (G12 item 6 A of 2026-12-06). Done at v0.621 (TASK-0508, ADR-0205): an open copies the content address to a private working file, "Save" and "Save as..." write it to the address, the background, the pause and the end write it too, and a content address shows the name that its provider gives. The run of step 17 on the S23 Ultra passed on 2026-12-21. It closes R-0056. | 2–3 |
| R35 | The phone writes to the log the size that its window gives and the scale of the display, and the time of a frame with the edge lines and the time of the upload of a large mesh, so that one run on the S23 Ultra or on the emulator gives the values of R-0059 and R-0061 (the question of the owner of 2026-11-26 on the install of the app). `docs/android-test-sheet.md` gets the step that reads them. Done at v0.490: the window line at each time in the foreground, and the extra "measure" (step 12 of the test sheet). On the S23 Ultra the size is 1440 by 3088 pixels at a scale of 3.75 (ADR-0113 item 7; R-0059 stays open for a scale of the user interface), and the edge lines cost little (ADR-0109 item 5; R-0061 closed). TASK-0505. | 1 |
| R36 | The mesh tools of the window: "Turn" and "Snap" for a mesh body that no joint holds, with one `PlaceBody` each (today `DesktopUi.Place.cs` excludes a mesh body); "Connector from 3 points" picks three points on the triangles and sends one connector of K26; the turn handle of R23 works on a joint whose child is a mesh body (ADR-0207). After K26. Done at v0.503 (TASK-0520, ADR-0212): the owner took Q1 A, a ring tool "Joint" of three taps on each rim and a kind, which sends one `AddJoint` of two rims, and Q2 A, "Snap" on the plane of the tapped triangle. | 2 |
| R37 | The SIXpack scenario from start to end (ADR-0207 items 3, 12, 13 and 14): with commands only, an agent imports the STL files and places them, adds the servos as native boxes with the role "context", adds the 12 joints, checks a gait of the firmware table with K28, proposes a change that the person accepts, and exports the URDF of P22a. The owner runs MuJoCo outside the engine, and the result is a note in the task until P24 exists. The criteria C1 to C11 apply where they fit. Each gap that the scenario finds gets its own row. After it: the Spiderbot V6 with mirrored STL files from the owner (Q12 A), then P22b, K29, K14.0 and R24. After K28, P22a and R36. It does not wait for P17b and P27 (the owner, 2026-12-06, "Finish now"; ADR-0215 item 6): the agent builds the robot with commands and sends the change that it proposes as one proposal that the person accepts. Done at v0.508 (TASK-0525, ADR-0216): the walk is free at its five poses and along the swing of its closest pair, with a smallest gap of 0.88 mm; two proposals that the person accepts give the twelve joints the limits of the walk; the URDF file has twelve revolute joints. The run of MuJoCo is the owner's. | 1–2 |
| R38 | The structure view lists the constraints of each body: a child under each parent, the kind with the words "as placed" for a joint at the current place, and the free motions of the body; the ring of a body gets "Fix here" (a fixed joint at the current place to a body that the person picks next) and "Face on face" (the review of the owner on the PC, items 1 and 2; ADR-0213). The view shows each constraint with no selection (the owner, 2026-12-05, ADR-0213 item 13): a mark of its kind on the connector of the child, an outline of the face or the frame of the parent connector, and no mark on a body that no constraint holds; a selected body shows its free motions as arrows; a switch of the view hides the marks. Acceptance: a person tells a board that rests on another board from a board that a constraint holds, by a look at the view. Components and subassemblies still wait (the decision of 2026-11-08). After P11c2. R40 comes with it (G12 item 4 A of 2026-12-06). On 2026-12-11 the owner split the row and R40 into three tasks (Q1 A): R38a, the tree, the marks, the arrows and the switch; R38c, "Fix here" and "Face on face" on the ring; and R40. R38a, R38c and R40 have their own rows. | 2 |
| R38a | The constraints in the view, the first task of R38 (the owner, 2026-12-11, Q1 A). The record of a joint says "as placed"; the structure view is a tree of the joints with the kind, "as placed" and the free motions of each body; the view draws a mark of the kind of each constraint at the connector of its child and an outline of its parent connector; a selected body shows its free motions as arrows; a switch "Constraints" of the views net hides the marks. After P11c2. Done at v0.528 (TASK-0544, ADR-0232): the record of a joint gets `AsPlaced` (Q2 A), the view draws a symbol of each kind, hollow for a joint as placed, and an outline of each parent face (Q3 A), and the switch is in the views net, on at the start. | 2 |
| R38b | A drag of a body along its free motions in the window, with `SetJointValue`, and the status of P11d2 on request: each body free, partly fixed or fixed, and each constraint that fails, with its numbers (ADR-0213 item 4). After P11e. On 2026-12-14 the owner split the row into two tasks ("Two tasks"): R38b1 and R38b2, which have their own rows. | 1–2 |
| R38b1 | The first task of R38b (the owner, 2026-12-14): the gizmo of a held body with its locked axes in grey, in the frame of the free moves of its joint; a drag of a slider and of a planar joint that shows the unit of the Document and sends `SetJointValue` in millimetres; the ring of the turn of a planar joint; and the card "Status" from the ring and the command line, with how far a face that fails is. After P11e. Done at v0.537 (TASK-0553, ADR-0240). | 1 |
| R38b2 | The second task of R38b (the owner, 2026-12-14): a press on the selected body that a joint holds, and a drag, move it along its free motions with the projection of the gizmo of R38b1; a press on any other body or on empty space still orbits. After R38b1. Done at v0.538 (TASK-0554, ADR-0241). | 1 |
| R38c | The two shortcuts of R38 on the ring of a body (the owner, 2026-12-11, Q1 A and Q4 A): "Fix here" adds a fixed joint as placed to the body under it, and "Face on face" puts a face of the body on a face of another body. Each is a short path to an `AddJoint` that the window has today. After R38a. Done at v0.529 (TASK-0545, ADR-0233): the two labels come after "Joint" on the ring and in the command line of a body that no joint holds, and a small ring loses "Face on face" first, then "Fix here". "Fix here" and one tap on a face of the other body send a fixed joint as placed; "Face on face", a face of the body and a face of the other body send a planar joint, and a side of a mesh body is the connector of its tap. | 2 |
| R39 | The window sends the context message of P23 at each change of the selection, and draws each target of a proposal in the amber of a proposal; a proposal with targets and no command shows "Is this the piece?" with Accept and Reject. The phone has no HTTP surface and sends nothing (ADR-0092 item 8). Acceptance: the person selects a panel and says "remove this" in the chat, and the agent names that panel in a proposal that the window shows before the accept (ADR-0213 item 8). After P23. Done at v0.540 (TASK-0556, ADR-0243). | 2 |
| R40 | Each dimension says its kind: outside size, opening, thickness or spacing (the review of the owner on the PC, item 8; ADR-0213). The kind comes from the pair of faces of the dimension at the time of the read, and the Document stores no kind (G12 item 4 A of 2026-12-06). R20c gives "Overall", the name of the selected body and the thickness of a board only. With R38. Done at v0.530 (TASK-0546, ADR-0234): each label gives its kind first and no axis letter (the owner, 2026-12-11, Q3 A), and the plates of the whole lose the word "Overall"; the line of the thin axis of a selected board says "Thickness"; the selected body shows the opening to the nearest facing body on each side, and a selected board the spacing to the next equal parallel board (Q1 A, Q2 A), from the boxes of the bodies that are not turned off the axes. | 1–2 |
| R41 | "Open project..." shows project files only, and "Import..." takes an STL file (the owner, 2026-12-05, Q5 A, ADR-0213 item 9). P0.137 (the order of the owner of 2026-11-09, ADR-0106) made "Open project..." show "Project or STL" first, and the review of the owner on the PC found the open confusing. A failed open says what to do, with no name of a command. Its ADR amends ADR-0106 and also decides the open of a project on the phone, which R34 builds (G12 item 6 A of 2026-12-06). No technical link to P25: it comes now (G3 A). Done at v0.520 (TASK-0536, ADR-0224): "Open project..." has one filter, "3DEngine project (.3de)", and "Import STL..." has "STL file (.stl)"; an STL file chosen as a project is refused with the way to import it; a failed open says in words what happened and what to do, with no name of a command; "Choose another file" opens the dialog of the action that failed. The label stays "Import STL...", and ADR-0224 item 5 decides the open of a project on the phone for R34. | 1 |
| R43 | The consequence on Accept (the owner, 2026-12-05, Q3 A of R-0094, corrected by the second check; ADR-0214 item 4): from the shown preview, N new faults, M bodies that go and K pairs in the state `limit`; Accept says "· N new faults", "· M bodies go" and "· K not checked" for each count above 0, in that order, and no count while the panel says "updating". In "Both" a body that goes has a dotted grey outline and the word "goes". The header of the panel and the guide hold what the preview never checks (strength, supports, the order of assembly); Accept does not. Its ADR amends ADR-0187 items 4 to 6 and ADR-0092 item 7, and checks the longest label against ADR-0136. Acceptance: a proposal that removes the back panel and makes one overlap shows "Accept · 1 new fault · 1 body goes" and the outline. After P26. Done at v0.510 (TASK-0527, ADR-0218): each count is a line under the word Accept, the arc also ends earlier to keep the label in the display, the header of the panel says what the preview never checks, and in "Both" a body that goes has a dotted grey outline and the word "goes". The engine has no command that removes one body alone, so a test builds the preview of the row and a second test reads the counts of a real `Translate`. The answers G8 A and G12 item 2 A of 2026-12-06 (ADR-0213 item 14) came after the work, so the row did not wait for P13a, and the removal of one body waits for `RemoveBody` of P25. | 1 |
| R45 | The shelf with the person and the agent (G4 A of 2026-12-06): the loop of the review of the owner on the PC, "understand the target, propose a change, preview it, validate it, accept it, and keep an editable assembly", from start to end in the window. Acceptance: the four acceptance examples of `docs/proposals/2026-12-04-owner-review-pc.md` (items 1 to 4) pass in the window, and the row closes only after the owner runs them. After R41, P25, R39 and P27. Active since v0.544 (TASK-0560, ADR-0247): `ShelfLoopWindowTests` runs each example in the window with a scripted agent, and `docs/guides/r45-the-shelf-with-the-agent.md` is the run of the owner with a real agent (the owner, 2026-12-16); the tests found two gaps, a joint that named no body and a preview with no size, and the task closed both. The row waits for the run of the owner. On 2026-12-17 the owner told a session to do the run; TASK-0561 (v0.545) records it: examples 1 to 3 pass, and example 4 shows no amber target, because the review of a fork takes no targets (R-0099). TASK-0561 also corrects the label of Undo after "Remove with its joints" and gives "Applied · Fond removed". The owner chose "Fork review targets" for R-0099: TASK-0562 (v0.546, ADR-0248) gives `POST /fork/review` the targets of a proposal. On 2026-12-17 a session ran example 4 again on v0.546, and it passed; the owner said "Accept, close R45". Done at v0.547 (TASK-0563): the ledger holds the table of the four examples. | 1–2 |
| R46 | The phone keeps its document through the background, the picker of Android and the Back key (Q1 A of the review of the phone of 2026-12-06, `docs/proposals/2026-12-06-owner-review-phone.md`, B1 and B2). Today a return from the background left the app black in two of two tries, and after Back each new start fails with "failed to create window" (R-0096, R-0088). The engine makes a new engine at each return, as row R14e3 promised, and a new create of the activity in the same process makes its window and keeps the document. Its ADR amends ADR-0073 item 3 and ADR-0079 item 3, because today a new start of the activity loses the document. Acceptance: a test on the emulator proves each of the three cases. After the background and after the picker, the same document shows. After Back, a new start from the launcher opens the app with the same document. The owner repeats the three cases on the S23 Ultra. It closes R-0096 and R-0088. Before R34 and R41. Done at v0.512 (TASK-0528, ADR-0219): the next engine starts when the window has a surface again and no background event is open, a session that ends at the destroy of its activity keeps its document for the next session of the process, and each session ends SDL after its window. The emulator proves the picker, the Home key and a destroy of the activity by a start with CLEAR_TASK; the keyboard of Android takes each Back key there (B4), so the owner repeats Back on the S23 Ultra (R-0097). | 1–2 |
| R47 | The scale of the user interface on the phone (Q2 A of the review of the phone; B3). The layout uses pixels, and the S23 Ultra has a scale of the display of 3.75, so a control of 44 pixels is about 2.2 mm high. The window takes its scale from the scale of the display, and the text grows with it. Each touch target on a phone is at least 48 units, so it is at least 48 dp (180 pixels on the S23 Ultra); today a control is 44 units (ADR-0175 item 1). The ADR decides what "Compact" and "For touch" give on a phone. Its ADR amends ADR-0113 item 7 and ADR-0175. Acceptance: on the emulator and on the S23 Ultra, each control of the home screen, the ring and the number pad is at least 48 dp, and the image tests of the desktop do not change. It closes R-0059. After R46. Done at v0.515 (TASK-0531, ADR-0221): the window of a phone takes the scale of the display, so a unit is a dp (384 by 823 on the S23 Ultra, 411 by 858 on the emulator); each control is at least 48 units high and each target at least 48 units on each side; the letters draw at the pixels of the display; "Compact" keeps rows of 30 units on a phone. The emulator gave the scale 2.625; the owner checks the controls on the S23 Ultra (R-0097). | 1–2 |
| R48 | "Home" gets a name for what it does, and the views get a home view (Q3 A of the review of the phone; B5; the review of the owner on the PC, item 8). Today the control "Home" beside "Frame" opens the home screen of the app over the model (ADR-0083, TASK-0259), and the home screen has no way back to the document. The control gets a name for the home screen, for example "Start", and "Views" gets a home view, the view of a new document. The ADR says if the home screen also gets a way back to the open document (B5). Its ADR amends ADR-0083 and ADR-0127. Acceptance: the control shows its new name, and the home view gives the view of a new document. After R47. Done at v0.516 (TASK-0532, ADR-0222): the control and the command of the home screen say "Start"; the cell of "3D" in the net of the views says "Home" and gives the view of a new document (yaw 135, pitch 30), framed; the command line has "Home view"; the home screen that "Start" opens has "Back to the document". The owner checks them on the S23 Ultra (R-0097). | 1 |
| R49 | The status line shows an overlap (Q5 A of the review of the phone; B9; the review of the owner on the PC, item 5). "All correct" counts failed features only, so three boxes that overlap at the origin show "all correct". The status line adds the count of the pairs of bodies with no joint between them whose class is "Overlapping" (K33), Its ADR amends ADR-0093 item 3, ADR-0124 item 2 and ADR-0127. Acceptance: three boxes at the origin give three overlaps, and the shelf of P11c1 gives none. After K33 and P11c1. Done at v0.525 (TASK-0541, ADR-0229): the state is "all correct" with no failed feature and no overlap, else "N failed · N overlaps" in red (the owner, 2026-12-10, Q1 A); the first row of the panel gives the same state (Q2 A). The host checks after each change of the bodies, off the thread of the frame, with a tenth of the limit of work, and a check that does not end gives "overlaps not checked" (Q3 A). | 1–2 |
| R50 | A ring that turns (the owner, 2026-12-16, during P25; ADR-0246 item 8). A swipe along a ring turns its segments, so a ring with no room for each tool shows the others after the turn: the ring of a body, the ring of the part and the ring of a sketch. Until then a small ring leaves tools out: "Dimensions" makes room for "Remove" (ADR-0246 item 8), and the tools of ADR-0202 item 1 and ADR-0233 item 1 leave. Its ADR amends the layout rules of the ring (ADR-0119 item 2, ADR-0122 item 1, ADR-0202 item 1). Acceptance: on a phone the ring of a box has each tool of the ring of a large window, "Dimensions" comes back, and each target stays at least 48 dp. Done at v0.561 (TASK-0577, ADR-0261): the ring turns by a swipe along it, with three dots as its mark. | 1–2 |
| R51 | The window draws each screw of `GetScrews`: the shank from the frame to the tip, and the head of its table, as a drawing with no body (ADR-0255 item 6, Q5 A of 2026-12-18). After P19. Done at v0.557 (TASK-0573, ADR-0257): the lines of two cylinders over the view, with the switch "Constraints". | 1–2 |

## Track K — The kernel

The owned kernel gives identity. Manifold gives geometry. `docs/limits.md` holds the closed feature
boundary and each refused rung.

| Phase | Content | Evenings |
|---|---|---|
| K0a | Extrude a closed profile of line segments over Manifold. The command records the identifier of its sketch and a distance, not coordinates, and the handler reads the current sketch (Q7 of the second review of 2026-10-28). No arc, because an arc needs a sine and a cosine (determinism rule 1). The first commit checks that the native package exports the extrude function (KD5). ADR-0036, TASK-0103. | 3–5 |
| K0b | The engine and HTTP: an edit of a sketch rebuilds each live extrude of the sketch under its handle and a new geometry key, and a profile that breaks gives a fault on the body and keeps its last solid (Q1 to Q5 A of the codebase review of 2026-10-29). An ADR resolves the conflict with ADR-0021 (KD5). TASK-0108. | 4–6 |
| K0c | The desktop: a body that a rebuild changes gets its new mesh, and the panel shows the fault of a body (Q6 A of the codebase review of 2026-10-29). TASK-0109. | 2–4 |
| K0d | An edit of a sketch rebuilds each translate and subtract that descends from its extrude, as a projection of the log (KQ1 to KQ4 A of 2026-10-30, and Q1 to Q3 A of the codebase review of 2026-10-30). ADR-0039, TASK-0116. | 6–9 |
| K0e | An extrude takes a profile of lines and arcs, or one circle, as a polygon of + - * / sqrt (the answer "1 3 4" of 2026-10-31, item 1). ADR-0040, TASK-0126. | 4–6 |
| K0f | A command changes the distance of a live extrude, and the extrude and each step of its chain rebuild; the desktop gives the pad of the distance (Q1 and Q2 A of the codebase review of 2026-11-01). ADR-0049, TASK-0163. | 2–3 |
| K0g | A datum on a face of an extrude or a box, a sketch on it, and the rebuild of each datum after an edit; a reference resolves at its place in the log (the eight answers of the owner of 2026-11-02). ADR-0051, TASK-0166. | 6–9 |
| K0h | The edges and the vertices of an extrude and a box as references in a sketch: the projection onto the plane of the sketch, a point with no variable, no cycle, and a fault that keeps the points (the four answers of the owner of 2026-11-02). ADR-0052, TASK-0167. | 4–6 |
| K0i | The desktop: a tap on a face starts a sketch on a datum of it, and the overlay draws a sketch on a datum of the Document (ADR-0051 item 11; the four answers of the owner of 2026-11-03). ADR-0053, TASK-0171. | 3–5 |
| K0 | A feature graph over Manifold. No B-Rep. Deferred-query references. The rest after K0f is K0g, K0h and K0i (the owner, 2026-11-02). | 12–20 |
| K1 | Exact predicates. A deterministic arithmetic layer. The 2D predicates of the profile of a sketch, a rounded filter and an exact path with integers; the 3D predicate arrives with K4 (Q1 and Q2 A of 2026-11-02). ADR-0050, TASK-0164. | 4–8 |
| K2a | The sketch model in the engine. The point, the line segment that references two points (Q3), the fixed frame of a sketch, and the five constraints of K3a. A sketch records the identifier of a datum; the three origin planes have fixed identifiers (Q4). One command for each item, with scalar fields; the Document holds one sketch record for each sketch, and an undo restores the record before; the events `sketch.created`, `sketch.changed` and `sketch.removed`, and a query `GetSketch` (Q2). The positions are a projection of the record, and the log holds the inputs only (Q6). An angle records the pair (cos θ, sin θ) (Q5). The ADR names the five entities and the fourteen constraints now (Q1). The desktop draws a sketch as lines of the UI layer, read only (Q9). ADR-0033, TASK-0100. | 4–6 |
| K2b | The sketch tools of the desktop. A sketch mode in the intent layer, a ray to the plane of the sketch, a pad for a line, and a panel of constraints (Q8). ADR-0034, TASK-0101. | 4–6 |
| K2c | The seven constraints of ADR-0033 item 3 on points and lines: pointOn, midpoint, parallel, perpendicular, equal, symmetric and angle, with their equations in the solver (the plan of 2026-10-30). TASK-0110. | 3–5 |
| K2d | The circle and the arc in the engine: two commands, the radius as a variable of the solver, the equation of an arc, and tangent, radius, pointOn and equal on a curve (the plan of 2026-10-30). The desktop waits for K2e. TASK-0117. | 4–6 |
| K2e | The desktop draws and adds circles and arcs, and the panel offers the constraints of K2d on a curve (the codebase review of 2026-10-30 (b), sections 5 and 6). TASK-0122. | 4–6 |
| K2f | The window of the sketch offers the constraints of K2c on lines: On line, Midpoint, Equal, Parallel, Perpendicular and Angle (the Scope (out) of K2e). TASK-0125. | 1–2 |
| K2g | The selection holds three items, and the window of the sketch offers Symmetric (the answer "1 3 4" of 2026-10-31). TASK-0127. | 1 |
| K3a | A constraint solver for five constraints: coincident, horizontal, vertical, distance and fixed. It uses only `+ - * / sqrt`, and its output stays outside the log (KD5). ADR-0035, TASK-0102. | 8–12 |
| K3 | The rest of the constraint solver, after K3a. Done: the fourteen kinds of ADR-0033 item 3 are in K3a (TASK-0102), K2c (TASK-0110) and K2d (TASK-0117); the owner closed the row on 2026-10-31. | 4–8 |
| K4 | Planar faces only, with a boolean. Provenance inside the kernel. In slices from K4a (the four answers of the owner of 2026-11-05). Done: K4a, K4b and K4c, each in its own row; the owner closed the row on 2026-11-05. | 35–55 |
| K4a | The exact planar subtract in the new project `Engine.Kernel`: rational solids of boxes, extrudes and moves, `Orient3D`, a binary space partition, the provenance of each face, and the B-Rep of the result, proven against Manifold. The boolean first; one face for each curve of a profile; no engine change. ADR-0057, TASK-0183. | 8–12 |
| K4b | The engine reads the kernel: the B-Rep of each body as a projection of the feature list, and a query of its faces with their names. Beside Manifold, built at the query and cached, one entry for each name, and a split face is one name with its parts (the four answers of the owner of 2026-11-05). ADR-0058, TASK-0184. | 6–10 |
| K4c | The datums and the references by the identity of a face, and a fault for a face that is gone (ADR-0051 item 8). The existing fault, a check after a cut only, a datum on a hole wall faces into the hole, a split face keeps its plane, and the turn applies to older documents (the five answers of the owner of 2026-11-05). ADR-0059, TASK-0185. | 4–6 |
| K5 | Add the cylinder, the cone, the sphere and the torus. | 55–85 |
| K5a | The cylinder: a command CreateCylinder with a radius and a height, the prism of the circle of ADR-0040 with 64 plane facets, the names +z, -z and side in the owned kernel, and a datum on the top or the bottom (the fallback queue of the owner of 2026-11-05, with the recommended answers). ADR-0076, TASK-0238. | 2–3 |
| K5b | The list "New" of the panel of the desktop and of the phone, with the box and the cylinder, and a pad of the radius and the height (ADR-0076 item 7, which amends ADR-0032 item 4). TASK-0244. | 1 |
| K5c | The cone: a command CreateCone with a radius and a height, a closed mesh of the 64-gon of ADR-0040 and an apex that a new capability ISolidMeshOps stores as a solid, and the faces -z and side (ADR-0089). TASK-0288. | 1–2 |
| K5d | The sphere and the torus: commands CreateSphere and CreateTorus, closed meshes of ADR-0089 item 5 with the face surface, and an exact kernel that cuts them in about ten seconds (ADR-0089 item 6; Q1 of the codebase review of 2026-11-08, A under the standing order). TASK-0289. | 1–2 |
| K5e | The list "New" holds the cone, the sphere and the torus, each with a pad of its sizes (ADR-0089 item 5, ADR-0076 item 7). TASK-0298. | 1 |
| K5f | The determinism probe of ADR-0074 holds the cone, the sphere and the torus, and the test sheet of the phone names the new hash (ADR-0089 item 5). TASK-0299. | 1 |
| K6 | STEP export for the analytic subset. | 6–12 |
| K6a | The planar B-Rep of the owned kernel of each live body as one STEP file of AP214, with the same bytes on each platform, from the surface and the command line (the engine lane of the order of 2026-11-05). ADR-0070, TASK-0200. | 1–2 |
| K6b | A void inside a body is a `BREP_WITH_VOIDS` of the smallest solid that holds it, by an exact ray (ADR-0070 item 2; the engine lane of the order of 2026-11-05). TASK-0201. | 1 |
| K6c | "Export STEP..." in the file menu and the command line of the window writes the STEP file of ADR-0070 (ADR-0070, "Next"). Done at v0.568 (TASK-0584, ADR-0268). | 1 |
| K6d | The solid of a body in the STEP file has the name of the body, in ASCII as ISO 10303-21 gives it; a body with no name keeps its identifier (ADR-0070 item 6; the review of 2026-12-18 (b)). Done at v0.570 (TASK-0586, ADR-0269). | 1 |
| K6e | A whole ring of plane facets of a cylinder of the design is one face on a `CYLINDRICAL_SURFACE` between two circles in the STEP file; any other set of facets stays planes (ADR-0070, "Next"). Done at v0.571 (TASK-0587, ADR-0270). | 1 |
| K6f | A band of plane facets of an arc of the design (a part of the turn, with four sides) is one face on a `CYLINDRICAL_SURFACE` between two arcs and two lines in the STEP file; any other set of facets stays planes (ADR-0270, "Alternatives"). Done at v0.572 (TASK-0588, ADR-0271). | 1 |
| K6g | A band of a cylinder that a plane cut along the axis opened (a flat on a shaft, a slot into a hole) is one face on a `CYLINDRICAL_SURFACE`; the ends of its arcs move from the chord of the facets to the circle in the plane of the cut (ADR-0271, "Alternatives"). Done at v0.573 (TASK-0589, ADR-0272). | 1 |
| K7 | General extrude and revolve of a simple curve. **Optional.** Year two. | 40–65 |
| K8 | A command turns a body by a quaternion about the origin of the Document, and each reader of a move reads the turn: the owned kernel, the rebuild, the frame of a datum and the determinism probe (R-0057; Q5 C of the owner, 2026-11-10). ADR-0112, TASK-0335. | 1–2 |
| K9 | The edges of a view: the visible edges and the hidden edges of the live bodies seen along a direction, from the exact faces of the owned kernel, with the circle or the arc of a curved side and not its facets (ADR-0118 items 2 and 6). It needs an ADR on the feature boundary of the charter. After R21. | 4–6 |
| K9a | The visible and the hidden edges of the live bodies along a view, exact, from the faces and the edges of the owned kernel, computed outside the kernel; a curved side gives the outline of its facets (ADR-0142). After R21c. TASK-0375. | 2 |
| K9b | The circle or the arc of a curved side in place of its facets, the outline of a sphere as its circle, and an end seen from the side as one line, from the curves of the design (ADR-0142 item 7, ADR-0143). After K9a. TASK-0376. | 2–3 |
| K9c | An ellipse for an end whose axis is neither along nor across the view, the circles of a turned body, and the outline of a cylinder and a cone from its axis (ADR-0143 item 4, ADR-0144). After K9b. TASK-0377. | 1–2 |
| K10 | The reference case in the engine: the crossbar with its two fixing points, the bracket, the arm and the knob, and the volumes of the lamp, the housing and the cable, with the commands that exist, as a builder in `Engine.Tests`; each missing feature (a revolve, the size of a primitive, a hole) gets its row; a test measures 150 turns of the arm for register entry R-0070; the bookcase of the owner is a second builder (ADR-0126, ADR-0157 items 2 and 12). After P10c. | 2–3 |
| K10a | The bookcase of the owner as the first case of K10: the table of its 19 bodies from the file of the owner in `docs/proposals/2026-11-21-the-bookcase-case-of-k10.md`, a builder in `Engine.Tests` with the commands that exist, and the measure of 150 turns of a module about a hinge for register entry R-0070 (the choice of the owner of 2026-11-20). TASK-0429. | 1 |
| K10b | The support of the lamp as the second case of K10: the table of its sizes, its builder, and the rows of its gaps, as row K10 gives them. After the owner gives the sizes (R-0070). On 2026-11-25 the owner answered Q2 A: the owner gives the sizes of the crossbar, of its two fixing points and of the volumes of the lamp. The same day the owner chose stand-in sizes until a measure ("use the stand-in sizes, start K10b after R32a"): the builder `LampSupportCase` of seven bodies, the table in `docs/proposals/2026-11-25-the-lamp-support-case-of-k10.md`, and the new rows K23 and K24. TASK-0466. | 1–2 |
| K11 | The pair check at one position: for each pair of bodies a query gives the class (apart, touching or overlapping), the volume and the box of the overlap, the minimum gap, a mark for an intended contact, and a mark when the answer is exact for a mesh only (ADR-0157 items 5 to 7). The intended pairs are a parameter of the query until P11 and P13 put them in the Document. After K15 and K16. TASK-0436, ADR-0182. | 2–3 |
| K12 | The travel: a query checks a pivot from one limit to the other on a fork of the Document, sampled with a margin so that no contact between two samples is missed, with the intended contacts exempt, and gives the first contact angle to a stated tolerance; a slider gets one exact sweep (ADR-0126 item 4, ADR-0157 items 5 and 8). After K11, P11 and P15. | 2–3 |
| K12a | The travel of a pivot: the query `CheckTravel` turns the child and the bodies under it in memory from the lower to the upper limit, with a step that passes no contact (the gap above the radius times the chord), the pairs of the joints exempt, and the first contact to a tolerance of 0.01 mm by default. After P0.201. TASK-0490, ADR-0195. | 1 |
| K12b | The travel of a slider: one exact sweep of the bodies that move, from the lower to the upper distance, by the first event of a vertex on a face or of an edge on an edge. After K12a. TASK-0491, ADR-0196. | 1–2 |
| K13 | The envelope: a query gives the extent below a reference face over the travel, and names the bodies that the roles exclude. After K12 and P14. TASK-0500, ADR-0201. | 1–2 |
| K14.0 | The ADR of the load check, with no code. It decides the method: stage 1 is a closed formula for one section of a part; stage 2 is our own calculation of the strength of a part, and a free program checks its numbers only in our tests (ADR-0288 item 4). The result gets the class "depends on data" (ADR-0157 item 7, ADR-0207). After P0.210 and R37. | 1 |
| K14 | The load check of a printed part (ADR-0126 item 1). The ADR of K14.0 decides the method. After R24 and K14.0. | to estimate |
| K15 | Measure queries in the engine, so that the window and an agent measure by one path: `GetMassProperties` gives the exact volume and the centre of a body; `GetDistance` gives the minimum distance between two bodies, faces, edges or vertices, with its two points; `GetAngle` gives the cosine and the sine between two faces (ADR-0157). First the bodies of plane faces, then the curved faces. After K10. | 2–3 |
| K15a | The measure queries for bodies of plane faces: `GetMassProperties` gives the exact volume and centre, and the volume of the facets of a curved body with a flag; `GetDistance` gives the minimum distance between two bodies, faces or edges, with its two points; `GetAngle` gives the cosine and the sine between two plane faces. A face or an edge is named as `GetFaces` names it. It comes before K10b, because the lamp waits for the sizes of the owner (R-0070). TASK-0432, ADR-0180. | 2 |
| K15b | The curved faces: `GetMassProperties` gives the volume and the centre of the curve of a cylinder, a cone, a sphere, a torus and an extrude of arcs or of a circle, each moved or turned; `GetDistance` gives the distance from the whole side of a cylinder or the whole surface of a sphere, from the curve of its side (ADR-0143); `GetAngle` gives the angle between the side of a cylinder or a cone and a plane face. No query gives a name of a vertex, so a vertex waits for K15c. After K15a. ADR-0180 items 10 to 13. TASK-0434. | 1–2 |
| K15c | The rest of the curved faces and the vertices: the volume of the curve of a body with a Subtract, as a plate with a hole; the distance from the side of a cone and of an arc, between two curved faces other than two spheres, and past an end of the side of a cylinder; the angle of two curved faces; a vertex as a side of `GetDistance` when a name of a vertex exists. After K15b. K15c gives the cases with a closed form for faces across or along an axis (ADR-0180 items 14 to 19), and K15d holds the rest. TASK-0444. | 2–3 |
| K15d | The curved cases that K15c refuses (ADR-0180 item 18): the distance from a slanted piece near the side of a cone or past an end of a cylinder, from the side of a hole of a Subtract, between the sides of a cylinder and a cone, of two cones, of two cylinders whose axes are not parallel, and of an arc and a curved face; the volume of the curve of a hole at an angle, of a notch, of two holes that meet and of a tube; a vertex as a side of `GetDistance` when a query gives a name of a vertex. After K15c. K15d gives the side of a hole and of a tube, holes that meet on one axis, a tube, two sides on one axis, two cylinders whose common perpendicular reaches both spans while they are apart, and the side of an arc with a curved face (ADR-0180 items 20 to 22). Still refused (item 23), because each needs the distance from a circle, a root of a polynomial of degree four with no proved bound of the work of its search: a slanted piece near a cone or near a rim, a cone and another side on another axis, two cylinders whose common perpendicular is past an end or whose sides cross, a torus, a body with a curved face as a side, and an edge of a curved face; the volume of a notch, of a hole at an angle and of two holes that meet on two axes keeps its facets; a vertex waits for a name of a vertex. TASK-0450. | 2–3 |
| K16 | `Union` and `Intersect`, in the form of `Subtract`: each consumes two bodies and makes one. The union gives the knob with a collar of K10; the intersection gives the overlap volume of K11 (kernel boundary: boolean). After K10. TASK-0433, ADR-0181. | 2 |
| K17 | The connectors of a body: a query gives each named datum of the body, and the implicit frames of its faces: the centre and the normal of a plane face, and the axis of a cylinder face (ADR-0157 item 4). After K10. TASK-0443, ADR-0183. | 1 |
| K18 | The check of a screw: for a screw of P19 a query gives each body that its axis crosses, the class of each hole from a table (clearance, tapped or overlap), the length of engagement, the seat of the head, and a tip that reaches the end of a blind hole. After P19 and K11; the section "Order" puts it after P19 (G9 A of 2026-12-06). Done at v0.556 (TASK-0572, ADR-0256): `CheckScrews` reads the line of the axis through each body and gives the class of each crossing, the engagement, the seat of the head and a blocked tip. | 2 |
| K19 | The order of assembly along the axes: a query moves a part or a group along each of the six axis directions and each screw axis on a fork, and gives an order in which each part can leave, or says that this family of moves has none (ADR-0157 item 14). After K12. The query `CheckAssemblyOrder` takes the six axis directions and the groups; a touch stops a move only when an exact intersection between two events of the sweep shares a volume; the screw axes wait for P19 (ADR-0200, the standing order of 2026-11-28). TASK-0499, ADR-0200. | 1–2 |
| K20 | The access of a tool: a query checks that a cylinder on the axis of a screw is free at a stated state of the assembly (ADR-0157 item 14). After K18. Done at v0.564 (TASK-0580, ADR-0264): the query `CheckToolAccess`. | to estimate |
| K21 | A linear and a grid pattern of a body; a radial pattern records a quaternion for each copy, as `Rotate` does. With P20 each copy is an instance. After P20. Done at v0.563 (TASK-0579, ADR-0263): the command `AddPattern`, whose copies are instances. | 2 |
| K22 | The flat chamfer of one edge between two plane faces (kernel boundary: flat chamfer). The rounds and the chamfers that meet in a square corner are open, and they get their own rows and their own ADR (ADR-0288 item 7). The rows of B3 of the plan replace this row. | to estimate |
| K23 | A hole command: a hole of a diameter and a depth, through or blind, on a plane face at a point, as one step of the log. K10b makes each hole by a `Subtract` of a cylinder that `CreateCylinder` centres on the origin, so a blind hole needs a computed move. A new command is a new record of the log (ADR-0016), so its ADR comes in the same commit; the ADR decides if the thread waits for P19. After K10b. The command `Hole` records the face, a point of the Document, the diameter and an optional depth; the tool starts one eighth of the diameter outside the face; the thread waits for P19 (ADR-0198, the standing order of 2026-11-28). TASK-0496, ADR-0198. | 1–2 |
| K24 | The pair check of bodies with holes: the bound of work of ADR-0182 item 8 refuses 8 of the 21 pairs of the case of the lamp (K10b) with `E-CHECK-WORK-LIMIT`, from 126,968 to 2,801,550 products of pieces for one pair, above the limit of 100,000, and 6,133,070 for the whole case. Three of the refused pairs are intended contacts of the mount. The ADR decides between fewer pieces for a body with a hole and a larger bound with a time limit, and amends ADR-0182 item 8; it also amends ADR-0188 item 8 and decides the bound of one preview with the bound of one pair (the answer Q4 A of the owner of 2026-11-26 to the codebase review of 2026-11-25); `LampSupportCaseTests` then gives the class of each pair. The measures of 2026-11-28 (P0.202, a Debug build): the booleans cut the faces into many pieces: the crossbar has 1,966 pieces on 138 planes, the bracket 1,425 on 204, the knob 538 on 196 and the arm 236 on 70. `NearestPoints.Nearest` of the crossbar and the knob, which are apart, takes 9.2 s for 1,057,708 products, because no pair of pieces gives a gap of zero to end the search; the bracket and the arm touch, and the search ends after 6 ms. Pairs whose boxes share a volume also run the exact intersection, which the bound guards too. The codebase review of 2026-11-29 (finding E262) adds one measure: one round pin in its hole of the command `Hole` needs 5,458,464 tests of the sweeps of `CheckAssemblyOrder`, 55 times the bound, so the bound of K24 also decides the order of a pin. The owner answered the proposal of TASK-0493 on 2026-11-30 with "Join tiles + box tree": the check and the travel merge the convex pieces of each face that share an edge in a copy, so the solids of the Document do not change; a tree of boxes, built in a fixed order, takes the place of the filter of item 2 of the proposal, so a far piece costs no test of each piece of the other body; and a new measure with both sets the new bound, which stays a count. On 2026-12-04 the owner answered Q3 A: the tree of boxes also takes the triangles of a closed mesh body, so that the check accepts the STL parts of the two robots of row K26 (estimates from the sizes of the binary STL files, which the first measure of K24 checks: Spiderbot V6 body × coxa, about 176 million products; SIXpack Body × LegUPart, about 19 million). Question Q4 of `docs/proposals/2026-12-04-queue-motion-and-fem.md` proposed a split into K24a (the tree) and K24b (the join of tiles); the answer Q4 A is overtaken, because K24 shipped both at v0.492 (ADR-0207 item 5). After K10b; before K12, which checks the travel of the pivot of this case. Done at v0.492: the check and the travel join the tiles in a copy, a tree of exact boxes gives the gap of the old loop, and the work is a count of the tests as they run, 150,000 for one check, with a count of 40,000 pieces before the solids (ADR-0206); the 21 pairs of the lamp case need about 92,000 tests, and the sweeps keep their limit of 100,000 (R-0089). A closed mesh body takes the same path, with the count of 40,000 pieces before its solid; the robot parts are not measured, and K24 was not split. TASK-0493. | to estimate |
| K25 | The order of the log in the snapshot of `/events` and in `CheckInterference` with no `bodyIds`: the bodies in the order of the commands that made them, as `GetBodies` gives them (ADR-0189 item 3), and not in the order of a .NET `Dictionary` (R-0080; the answer of the owner of 2026-11-26, "task fixes"). It changes an existing shape, so its ADR comes in the same commit. TASK-0478, ADR-0192. | 1 |
| K26 | A connector on a mesh body (the owner, 2026-12-04, Q3 A of P0.208, row (1)). `AddJoint` and `PlaceByConnectors` take a connector of a body of an STL file. Today a connector names a face or a datum (ADR-0193 item 2), and a mesh body has no face and takes no datum (`E-MESH-UNSUPPORTED`, ADR-0083 item 4). The owner answered Q3 A of the proposal (ADR-0207 item 4): a frame in the frame of the body, from an origin, a normal and a point for the direction U, or from three points on the rim of a hole, computed with + − × ÷ and sqrt only; the command records the input numbers and no angle, and the frame follows each `PlaceBody`. No face is fitted to the triangles (anti-objective 9). Its ADR amends ADR-0193 item 2, ADR-0157 item 4 and ADR-0083 item 4, and names the zero of the angle and the flip for a pin through two parts. The two hexapod robots of the owner (Spiderbot V6, probably 18 pivots; SIXpack, 12 servos) are the test case after K24, the SIXpack first (Q2 A). After P0.209. Done at v0.498: a mode, "frame" or "rim", and nine numbers in the frame of the STL file give the frame; the order of the rim points gives the normal (ADR-0209). TASK-0515. | 2 |
| K28 | A sequence of poses on a preview copy (the owner, 2026-12-04, Q3 A of P0.208, row (3)). An agent sets the joint values of a gait, one pose at a time, on a fork of the Document (ADR-0185), and reads the pair check at each pose. The owner answered Q5 A of the proposal (ADR-0207 item 6): step 1 sends one proposal of `SetJointValue` commands for each pose to the fork preview and adds no engine code, and records the time of one pose and of 20 poses in `docs/guides/agent-loop.md`; step 2 adds a query `CheckPoses` only if that measure shows that step 1 is too slow. The result says that it checks the poses and not the path between two poses. The client converts the degrees of a gait table to a cosine and a sine (determinism rule 2). After K26 and K27. Step 1 done at v0.502 (TASK-0519): one pose took 1.0 s and 20 poses 10.3 s on a log of 21 entries, so step 2 waits for the measure of the SIXpack in R37. Step 2 done at v0.507 (TASK-0524, ADR-0215): on the SIXpack the preview of one pose took about 20 s and gave no answer, because each pair that it gave was at its bound of work before the pose. The query `CheckPoses` places the bodies of each pose in memory and gives each pair its own limit of work; one pose of the SIXpack takes about 40 s (R-0095). | 1–3 |
| K27 | The class of a mesh pair without the exact boolean: when the boxes of a pair share a volume and one body is a mesh, the class comes from exact crossings of triangles over the tree of boxes of K24 and one point-inside test for nesting. A mesh pair gets no overlap volume, and the result says so. The work is a count of tests. A test compares the class with `PlanarBoolean.Intersect` on `testdata/stl/bracket.stl` and on small closed meshes; the measure is SIXpack Body × LegUPart (ADR-0207). Its ADR amends ADR-0182 items 8 and 10. After P0.209. Done at v0.499: the crossings of the triangles give Overlapping with the basis Crossings and no volume, one test of a point inside finds a nested body with its exact volume, and each other case takes the exact path; ADR-0210 amends ADR-0182 items 3, 4, 6, 8 and 10. TASK-0516. | 2 |
| K29 | `CheckTravel` and `CheckEnvelope` take a closed mesh body, with the pair check of K24 and K27. Build it only if R37 shows that the travel of one joint is necessary beside K28 (ADR-0207). Its ADR amends ADR-0195 and ADR-0201. After R37. | 1–2 |
| K30a | The print measures of the geometry: the thinnest wall of a body and the smallest gap between two bodies, each with the class "guaranteed from the nominal geometry" (the owner, 2026-12-05, Q6 A, ADR-0213 item 10; G12 item 2 A of 2026-12-06). The result names the bodies that each measure covers. The print orientation and the supports depend on the printer and stay outside the roadmap. After K33. Done at v0.549 (TASK-0565, ADR-0250): the query `CheckPrintMeasures` gives, for each body, the shortest segment through the material between two opposite pieces of its boundary that do not meet, with a mark when the search stays undecided at its depth limit, and the smallest gap of the pairs that the pair check classes as Apart, with the count of the pairs that touch or overlap; each value has the class `Guaranteed` and the mark of a mesh or of facets (the session took the recommended option for C1 to C3 under the autonomous order of the owner of 2026-12-18). | 2 |
| K30b | The pass or the fail of each measure of K30a against a limit of a requirement of P13a, with the class "depends on data" (ADR-0157 item 7; G12 item 2 A of 2026-12-06). After K30a and P13a. Done at v0.552 (TASK-0568, ADR-0252): `CheckPrintMeasures` takes a requirement for the wall and one for the gap, and gives the pass, the fail or "undecided" of each measure against its value, with the class `DependsOnData`. | 1 |
| K31 | A command that changes the limits of a joint and keeps the joint, its identity and its value. R37 found the gap: to give the twelve joints of the SIXpack the limits of the walk, the agent removed each joint and added it again, so each joint got a new identity and the change took 24 commands in two proposals (ADR-0216 item 5). Its ADR amends ADR-0193. After R37. Done at v0.548 (TASK-0564, ADR-0249): the command `SetJointLimits` sets or removes the limits of a pivot or of a slider and keeps the joint, its identifier and its value; a value outside the new limits is refused, and the preview of a proposal names each joint whose limits change (the owner took the recommended option for Q1 to Q4 on 2026-12-17). | 1 |
| K32 | A joint follows an edit (G1 A of 2026-12-06; R-0083). A joint names its two bodies through the chain of consumers, as a datum names its part (ADR-0157 item 1): a `Translate`, a `Rotate` or a boolean that consumes a body gives the joint to the new body. Each rebuild reads the connector frames again, as a step of the regeneration of P8d2, so a new distance of an extrude moves the child. The replay of an earlier log gives the same placements, or the ADR names each change. Its ADR amends ADR-0193 items 2 and 6. A body also keeps its name and its place in the list of the bodies after a `Translate`, a `Rotate` or a boolean that consumes it (Q4 A of the review of the phone, B6), and the ADR decides where the name lives. Acceptance: a shelf keeps its joint, and the names and the places in the list of its bodies, after a `Translate` of the side and after a new thickness of the side, and the board follows. It closes R-0083. Before P11c1. Done at v0.523 (TASK-0539, ADR-0227): a step of the bus after each command gives each joint the live end of the chain of consumers of its two bodies, reads its connectors again when a body is new or changed its shape, and places the tree again, in the step of the command (the owner, 2026-12-10, Q1 A). A `Translate` or a `Rotate` of a tight child is refused (Q2 A). `BodyRecord` and `body.created` get an optional origin, and the window and the phone show and order an unnamed body by it (Q3 A). | 2 |
| K33 | One tolerance for the checks of an assembly (G7 A of 2026-12-06; ADR-0213 items 5 and 6). One function computes, from the global length value of the charter, the class of a contact (`Touching`, `Apart` or `Overlapping`), "parallel" and "redundant", and the meaning of an intended contact. A joined contact at a turned pose then gets `Touching`, and the rounding of the placements does not decide the class (R-0093). P11c2, P11d1, P11d2, P11e, P13a and K30a use it. The charter keeps one global length value and no tolerance on an entity (anti-objective 13). Its ADR amends ADR-0182. Acceptance: the joined contacts of the pose sequence of the SIXpack give `Touching`, and an overlap above the tolerance stays `Overlapping`. It closes R-0093, which is due on 2027-01-04. Done at v0.521 (TASK-0537, ADR-0225): `LengthTolerance` gives the global length value, 0.01 mm (the owner, 2026-12-08); a gap of at most 0.01 mm and an overlap whose mean thickness is at most 0.01 mm are `Touching`, so the joined contacts of the pose sequence of `PoseSequenceTests` keep their state at each pose; "parallel" has a sine of at most 1e-6, "redundant" compares two places within 0.01 mm, and an intended contact holds when its pair touches. The joined pairs of the SIXpack are meshes whose triangles cross, with a mean thickness of up to 0.0056 mm; the owner kept the rule of K27, so they stay `Overlapping` from crossings, and R-0098 holds them for P11e. | 1–2 |

## Track V — Machine vision

The first domain extension. Its phases V0 to V3 are complete.

| Phase | Content | Evenings |
|---|---|---|
| V0 | A verification spike. The vision library on three platforms (ADR-0042; the owner chose it on 2026-10-31, after R11b). TASK-0145. | 1 |
| V0b | The vision spike moves to OpenCvSharp5 5.0.0.20261018, and no distributed program holds the library (ADR-0103; the owner, R-0048, 2026-11-09). TASK-0318. | 1 |
| V1a | The scene draws an image on a quad with the depth of the bodies (ADR-0043). TASK-0146. | 1 |
| V1b | The engine keeps each asset under the SHA-256 of its bytes, in one store of the account (ADR-0044). TASK-0147. | 1–2 |
| V1 | A content-addressed asset store. A textured quad. Done: V1a (TASK-0146) and V1b (TASK-0147); the owner accepted the picture of V1a on 2026-10-31. | 2–3 |
| V2a | The Document holds an image on a datum, and a command calibrates it to real units (ADR-0045). TASK-0152. | 1–2 |
| V2b | The desktop places a PNG file on a datum, draws it, and calibrates it with two taps (ADR-0046). TASK-0153. | 1–2 |
| V2 | Place an image on a datum. Calibrate it to real units. Done: V2a (TASK-0152) and V2b (TASK-0153), on 2026-10-31. | 2–3 |
| V3 | A contour proposal becomes an editable sketch. Propose and accept. The desktop proposes the contour of the largest region with its own code, and an accept records a sketch (ADR-0047). TASK-0155. | 3–5 |

## The plan of the run

The owner gave the go on 2026-12-24 (ADR-0289). Each row here is one task of `docs/design/order.md`, section 8, which gives its order, its
needs, its files, its proof and what stays if it fails. This table gives only the number and the content, and `ShippedGateTests` reads
it. A row takes about one session. A session that adds a row to the plan adds its line here.

### Preparation — Preparations, first lane (first lane)

| Phase | Content | Milestone |
|---|---|---|
| P0.282 | The judges: pins, download, check of the checksum. MuJoCo and CalculiX are installed here. KiCad has only its pin and its checked file here: S9.15 installs it. Track 0. Done at v0.632 (TASK-1200). | preparation |
| P0.284 | A gate that finds what nobody uses: code that no program names, code that only a test names, a document with no row in `docs/INDEX.md`. Track 0. Done at v0.641 (TASK-0648). | preparation |
| P0.285 | The old documents leave the repository. | preparation |
| P0.286 | The projects and the classes with an unclear name get their new name, one time, before the new functions. | preparation |
| P0.280 | Project `Engine.Values`: LowHigh, Units, DecimalText, Verdict, and one test of the names of the register. | preparation |
| P0.274 | W2. Each step records the version of the app. | preparation |
| P0.287 | One general way to record a kind of data: one description for each kind, read by the command bus, the history, the file, the fork and the differences. | preparation |
| P0.288 | One place for each step that makes a shape: its shape, its rebuild, its line in the list, its volume and its planes. | preparation |

### B1 — A right verdict (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B1.0 | Answers: the 10 lids, hole and shaft, STL, tilted, lost face, the V hollow and the triangular hole of B1.2. The table of ranges is read in the standard (`faits-a-confirmer` 2). | 1 |
| B1.1 | M1a. Record of the function and its commands. | 1 |
| B1.2 | M1b. Gap of flat faces, two taps and four faces. Two faces make a wall only when their normals are at least 120 degrees apart, or when they are at their nearest place (`registry.md` 6). | 1 |
| B1.3 | M1c. Hole and shaft, true radius. | 1 |
| B1.4 | M1d. Near parts with no function, groups, "Poser" for all. | 1 |
| B1.5 | M1e. Remove each "known false pass" and each "known false refusal" of W3. | 1 |
| B1.6 | M1f. Window: "Fonction" on the ring, three counts. They are the first pieces of the new frame, shown inside the present window, not the movable card. | 1 |
| B1.7 | M1g. Pictures and phone, end of milestone 1. | 1 |

### B2 — Common blocks of the two lanes, then everything in the window (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B2.0 | Answers: list of units, five bad sheets, wall of 1.0 mm for 1.2 mm. Done at v0.637 (TASK-0649). | 2 |
| B2.1 | COMMON. One value with low, high, unit, state and source. One store of sheets (hash and text). All unit kinds in one time. The record `MakingRecord` with MaterialId and Filling (`full`, or a percent), `SetBodyMaterial`, `GetMaking`. | 2 |
| B2.2 | COMMON. Store of results beside the project, key, "périmé". The one calculation runner, with POST, GET and DELETE /runs. | 2 |
| B2.3 | COMMON. The card that moves and docks right or at the bottom. | 2 |
| B2.4 | List of all the checks (it becomes the list of Vérifier), marks on the part, wall requirement with measure and source. | 2 |
| B2.7 | The five spaces, the bar of eight slots (five on the phone), "Plus", Back of Android. | 2 |
| B2.8 | Ring, gestures and keys. A long press opens the ring and no longer hides a part. | 2 |
| B2.5 | Réunir (union, cut, common part) and Trou in the window. | 2 |
| B2.6 | Plain pattern in the window, one STL for each part. | 2 |
| B2.9 | "Bilan" under the name, and the field on the phone. It runs tools and values alone. | 2 |
| B2.10 | Start sheet with Rectangle and Cercle in one gesture. | 2 |
| B2.12 | The sizes on the part and the sketch, in the new window. | 2 |
| B2.11 | A sketch that sticks to the part. An outline drawn on a face takes the outside edges, the inside edges and the middle at 12 points, and it follows them. No constraint to write. | 2 |
| B2.13 | The proposal of the assistant and its preview, in the new window. | 2 |
| B2.18 | The history, and the marks of joints and screws, in the new window. | 2 |
| B2.14 | The page « Plan coté », the section and the images, in the new window. | 2 |
| B2.15 | The old window leaves. End of milestone 2. | 2 |
| B2.17 | The frame X, Y, Z: three axes in the corner, an origin that he can put on a face, and the place of the thing in hand. | 2 |
| B2.16 | Change the size of a cone and of a ball, as for a box and a cylinder. | 2 |

### B3 — Rounds and chamfers (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B3.0 | Answers of milestone 3. Done at v0.638 (TASK-0650). | 3 |
| B3.1 | Chamfer of one edge. | 3 |
| B3.2 | Round of one edge. | 3 |
| B3.3 | Corners with one radius, two edges and three edges. | 3 |
| B3.4 | Window, change and remove, end of milestone 3. | 3 |

### B4 — Hollow a part (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B4.0 | Answers of milestone 4. Done at v0.639 (TASK-0651). | 4 |
| B4.1 | Hollow a box and a cylinder. | 4 |
| B4.2 | Hollow a drawn contour, with its rounds. | 4 |
| B4.3 | Thinnest and thickest wall. Another agent than B4.1. | 4 |
| B4.4 | Window, change and remove, end of milestone 4. | 4 |

### B5 — Close without screws, then BOXES STOP 1 (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B5.0 | Answers, and the good files of box 1 and of the hinge box, with the first set of faults. All sizes, answers and faults from `objects.md`. The good files use the commands of today, `AddFit` and `SetBodyMaterial`. | 5 |
| B5.1 | 5a. The order check is fast enough for box 1, sharp and rounded, and for the hinge box. Measured on v0.624: 59,714,976 tests for the sharp box 1, limit 100,000. | 5 |
| B5.2 | 5b. The lid made from the box, and the slide. | 5 |
| B5.3 | Window of 5b: choose the closing, open and close on the screen. | 5 |
| B5.4 | COMMON. Data sheet of the PLA: density, stiffness, strain limit, strength, friction, one row "full" and one row "25 % filling or more", each low and high with its source. "Il manque la matière". | 5 |
| B5.5 | S22. Shape of the catch in the lid step. | 5 |
| B5.6 | S23. `CheckCatch`, saved question, result. | 5 |
| B5.7 | S24. Card of the catch, slider "Pencher la boîte". | 5 |
| B5.11 | 5d, first part. The travel of a hinge ends in seconds: a range of the turn is cut only where faces can meet. | 5 |
| B5.8 | 5d, second part. Hinge with a bought pin. | 5 |
| B5.12 | « Languette » in one tool: tap an edge of a wall or of an opening, and give thickness and height. The other part gets its groove, with the gap of the function. | 5 |
| B5.13 | Lid that is put on: a plate, and a rim that goes into the opening. With « Tenu par un cran » or free. | 5 |
| B5.9 | BOXES STOP 1. Frozen commit, second set by a fresh agent, score, page. | 5 |
| B5.10 | 5e. Lid that holds only by a clip. After the stop, so it does not hold it. | 5 |

### B6 — Ribs, patterns, mirror (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B6.0 | Answers. Done at v0.640 (TASK-1201). | 6 |
| B6.1 | Function of the row. | 6 |
| B6.2 | `RepeatShape`, raised rib, speed. | 6 |
| B6.3 | Change, remove, rebuild, undo. | 6 |
| B6.4 | Card of the repeat. | 6 |
| B6.5 | Groove, hole, grid, copies left out. | 6 |
| B6.6 | Mirror. | 6 |
| B6.7 | Outline and axis. It can wait. | 6 |
| B6.8 | End of milestone 6. The five tasks of the mock-up. | 6 |

### B7 — Ready to make (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B7.0 | Answers, with DAT-112 and DAT-116. Case M7-23 and the catch cases use `objects.md` 3.4. | 7 |
| B7.1 | `SetBodyProcess`, the fields ProcessId and Down of `MakingRecord`, sheets of the processes and of the other materials, with PETG Basic and PETG HF. | 7 |
| B7.2 | Gap with the making, `CheckMaking`, test of a surface in the air. The project `Engine.Making` starts here. | 7 |
| B7.3 | Layers, start face, catch, line of the lip of box 1. | 7 |
| B7.4 | Plate, position, walls. | 7 |
| B7.5 | "Bloquer la rotation" and the bit handle. | 7 |
| B7.6 | Files. The one ZIP writer of the app starts here. A line of B7.4 or B7.5 that is missing says pas vérifié. | 7 |
| B7.7 | Page "Fabriquer". | 7 |
| B7.12 | Light and shadow in the drawing: one sun with a soft shadow on the parts and on the floor, and one light of the sky. | 7 |
| B7.13 | Tool « Caméra et lumière »: views with a name, lens or no perspective, direction and force of the light. | 7 |
| B7.14 | « Suivre cette pièce »: a saved view follows a part that moves. No row waits for it. | 7 |
| B7.8 | Picture 1920 x 1080, from a saved view, with its light. | 7 |
| B7.9 | Measuring piece. Never mandatory. | 7 |
| B7.10 | Surfaces in the air. Information, never a refusal. | 7 |
| B7.11 | End of milestone 7. Three smallest margins of box 1. | 7 |

### B8 — Box 1, then BOXES STOP 2 (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B8.1 | The agent draws box 1 with window commands only. Each lack becomes a new row before the stop. | 8 |
| B8.4 | Option « lèvre en biais à 45° » of the slide family. The app proposes it on the line « Affaissement de la lèvre ». Box 1 does not change. | 8 |
| B8.2 | BOXES STOP 2. Prediction: three risky sizes, margins, order. Files ready, if he wishes to print. No print is asked. | 8 |
| B8.3 | Result of a print of box 1 against the prediction. ONLY if he prints on his own wish. The agent never asks for it, and no row waits for it. | 8 |

### B9 — Pull the shape (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B9.0 | Answers C1 to C19, C28 to C33, C35, C37 to C40. | 9 |
| B9.1 | Measure Manifold, decision D1. | 9 |
| B9.2 | Smooth surface. | 9 |
| B9.3 | Free, pull, crease. | 9 |
| B9.4 | Exact zones last. | 9 |
| B9.5 | Walls, gap, mass, decision D2. | 9 |
| B9.6 | Tool on the PC. | 9 |
| B9.7 | Tool on the phone. | 9 |
| B9.8 | Export. | 9 |
| B9.9 | More forms and arms. | 9 |
| B9.10 | Proof of milestone 9. | 9 |

### B10 — Imported forms, text, box 2, then BOXES STOP 3 (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B10.0 | Answers C20 to C27, C34, C36. The sheet has no package for them. | 10 |
| B10.1 | Imported STL as a solid, decision D3. | 10 |
| B10.2 | Lighten. | 10 |
| B10.3 | Text and patterns on flat faces, decision D4. | 10 |
| B10.4 | Text on cylinders and free faces. | 10 |
| B10.5 | Bend, twist, taper, OBJ. | 10 |
| B10.6 | BOXES STOP 3. Box 2: the agent prepares one, he pulls his own. | 10 |
| B10.7 | Result of a print of box 2. ONLY if he prints on his own wish. As B8.3. | 10 |

### B11 — Screws, catalogue, assembly (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B11.0 | Answers C1 to C35, DAT-117 and DAT-118, and the list of the false "bon". Box 1 from `objects.md` 3. | 11 |
| B11.1 | Measure the work of the order check. | 11 |
| B11.2 | Families `fastener` and `tool` of `Engine.Values/Library`, with their reader. No new project. | 11 |
| B11.3 | Real sizes in `CheckScrews`. | 11 |
| B11.4 | Hardware as data. | 11 |
| B11.5 | Hold: six modes, low and high. | 11 |
| B11.6 | Fixing as a group. | 11 |
| B11.7 | Nut pocket, insert, bearing seat, pin hole. | 11 |
| B11.8 | List to buy. The one CSV writer starts here. | 11 |
| B11.9 | Block `Engine.AssemblyPlanning`. | 11 |
| B11.10 | Oblique directions and two moves. | 11 |
| B11.11 | Joint positions, turn, screw movement. | 11 |
| B11.12 | Zero gap and proofs of "refusé". | 11 |
| B11.13 | Hardware and STL in the order, `notVerified`. | 11 |
| B11.14 | Tool and hand. | 11 |
| B11.15 | Effort, weight, what falls. | 11 |
| B11.16 | Clip and press as steps. Cases with the catch of `objects.md` 3. | 11 |
| B11.17 | Plan of the person. | 11 |
| B11.18 | Window: Fixer, Catalogue, Liste d’achat. | 11 |
| B11.19 | Window Montage and player. | 11 |
| B11.20 | Exploded view and instructions. | 11 |
| B11.21 | Complete project with its STL files. It uses the ZIP writer of B7.6. | 11 |
| B11.22 | Proof of milestone 11: clamp and rail with their faults. | 11 |

### B18 — Colour or texture of a part (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B18.0 | Answers COL-1 to COL-11, by an agent that does not write the code. | more functions |
| B18.1 | LookRecord, SetBodyLook, GetLooks, events, code. | more functions |
| B18.2 | Plain colour for each drawn body. | more functions |
| B18.3 | Card Couleur and view Couleurs, PC and phone, same tool for the assistant. | more functions |
| B18.4 | Six textures. | more functions |
| B18.5 | Colours in the STEP export. | more functions |

### B16 — Other people install the app. The assistant on the phone (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B16.0 | Answers: another agent writes all cases and calculates [calc] again. | more functions |
| B16.1 | Identity, folders, version, copy of the old folder, newer project. The name becomes Demyr (his yes: Q75 A). First act: the line on installation in `docs/limits.md`. | more functions |
| B16.2 | First: port 5180 closed to web pages. Then the first way: guides, « Changements directs », « Demandes » and `GET /requests`, silent field. | more functions |
| B16.3 | Notices from shipped files. | more functions |
| B16.4 | Windows package, and the self-check of a package (sheet 2.12). | more functions |
| B16.5 | Android package. Identifier `app.demyr`. WAITS FOR HIM: his signing key. | more functions |
| B16.6 | Linux package. | more functions |
| B16.8 | Release draft. Waits for B16.5, so for his key. | more functions |
| B16.9 | Crash: writer, marker, card. | more functions |
| B16.10 | « À propos », then « Vérifier maintenant ». | more functions |
| B16.11 | First guide and trial by another person. End of subject 1. Waits for B16.5, so for his key. | more functions |
| B16.12 | Picture. | more functions |
| B16.13 | Keys, the door of 5181, forwarded checks on 5180. No tool yet. | more functions |
| B16.14 | Connector reads. | more functions |
| B16.15 | Connector proposes: owner of the copy, sender, runs. Then several ideas beside the part. | more functions |
| B16.16 | Page « Assistants », key card, sign. | more functions |
| B16.17 | Attack trial by a fresh agent that did not write the code: threat table and a test copy on this PC. | more functions |
| B16.18 | Real runs: this PC, keep awake, then from outside. End of subject 2. | more functions |

### B17 — Named sizes, sketch tools, turn, sweep, join (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B17.0 | Expected answers, by another agent, with its own program, before the code. | more functions |
| B17.18 | Reader of formulas. | more functions |
| B17.4 | Named sizes, records and links. | more functions |
| B17.15 | Change in one gesture, and window. | more functions |
| B17.3 | Smooth link and slot. First step: see the behaviour of `tangent` at a shared end in the engine. | more functions |
| B17.12 | Cut and extend. | more functions |
| B17.13 | Offset. First step: the solver accepts the copy, freedom 0. | more functions |
| B17.19 | Construction line. | more functions |
| B17.17 | One question for all steps that read a sketch. No behaviour change. | more functions |
| B17.1 | Full turn. The export counts the round faces that it writes as facets. | more functions |
| B17.8 | Part of a turn, change, window. | more functions |
| B17.9 | True curves in checks and STEP. | more functions |
| B17.2 | Sweep. The path with arcs uses `smooth` of B17.3; if B17.3 is parked, a joint within 0.000001 is still accepted. | more functions |
| B17.10 | Window, true volume and STEP of the sweep. | more functions |
| B17.11 | Join two outlines, and a plane at a distance. | more functions |
| B17.14 | Free curve. | more functions |
| B17.16 | PROOF. The agent makes four objects with the window only. | more functions |

### B19 — Open a STEP file (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B19.0 | Answers STP-1 to STP-28, and the small STEP files written by hand. | more functions |
| B19.1 | First act: the line on STEP import in `docs/limits.md`. Reader of the text: tokens, entities, texts, limits, stop. | more functions |
| B19.2 | Units, products and list of the content. | more functions |
| B19.3 | Solids with flat faces, exact corners, shape asset. | more functions |
| B19.4 | Round faces: cylinder, cone, sphere, torus, common edge chains, exact strips. | more functions |
| B19.5 | Command ImportStep, solid in the kernel, each place that treats a mesh apart. | more functions |
| B19.6 | Incomplete shapes: mesh, name, repair. | more functions |
| B19.7 | Assembly, instances, names, group of commands. | more functions |
| B19.8 | Colours of the file. | more functions |
| B19.9 | Window, phone, route, command line, assistant. | more functions |
| B19.10 | Damaged files, limits, memory. | more functions |
| B19.11 | Free curves and free surfaces of a STEP file, as facets. First act: one sentence in the charter (his yes: Q76 A). | more functions |
| B19.12 | PROOF of STEP. Second set of faults by a fresh agent, both devices. Files that he brings, if he brings some. | more functions |

### B15 — Other ways to make (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B15.0 | Answers M1 to M31. | 15 |
| B15.1 | `Engine.Making` learns the other ways. Optional fields for grain and stock on the record of B7.1. | 15 |
| B15.2 | Plate reader. | 15 |
| B15.3 | Flat rules, one `CheckMaking` for all ways. | 15 |
| B15.4 | Cutting DXF. | 15 |
| B15.5 | Window. Targets of 48, not 44. | 15 |
| B15.6 | Corner relief. | 15 |
| B15.7 | Boards, stock, movement of wood. Needs the sheets of milestone 7, not 12. | 15 |
| B15.8 | Wood screws and dowels. | 15 |
| B15.9 | Cut list and drill list. | 15 |
| B15.10 | Cut plan. | 15 |
| B15.11 | Milling: directions and set-ups. | 15 |
| B15.12 | Milling rules. | 15 |
| B15.13 | Bent sheet: reader and flat length. | 15 |
| B15.14 | Bend rules and flat DXF. | 15 |
| B15.15 | Many parts. | 15 |
| B15.16 | Proof of milestone 15. | 15 |

### Preparation — Preparations, second lane (second lane)

| Phase | Content | Milestone |
|---|---|---|
| P0.273 | W1. Old projects open at each test. Track 0. Done at v0.634 (TASK-0800), with generated files only: the folder of the owner has no name yet. | preparation |
| P0.275 | W3. A fresh agent plants at least ten faults in the print checks. It also runs the good objects of `objects.md` 3, 4 and 5. | preparation |
| P0.276 | W4. Double-click start. Track 0. Done at v0.633 (TASK-1600). | preparation |
| P0.283 | Find why the start on the emulator failed one time: « after the picker: the engine drew no frame in 60 seconds ». Run 51438539407, attempt 1. That commit changed no program. Track 0. Done at v0.643 (TASK-1601). | preparation |
| P0.277 | W5a. Texts out of the code: mechanism and one screen. | preparation |
| P0.289 | The frame of the new window: separate pieces, each with its own class, its own state and its own test. The old window draws only what is not replaced yet. | preparation |
| P0.278 | W5b. The texts outside the screens that milestone 2 replaces: messages, reasons, steps, files, start errors, phone. | preparation |
| P0.279 | W5c. English, one time, on the new window. | preparation |

### S1 — The module and the bars (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S1.0 | Answers: cases of M2, cases 1 to 22 of the bars, A1, A9 and A13 of `autres`, DAT-101 to DAT-105 and DAT-111. | 12 and 13, base |
| S1.1 | Decision and empty module `Engine.Mechanics`, with the one form of a source of effort (weight, spring, motor, ground, air). | 12 and 13, base |
| S1.2 | Bar laws, with the low and high values and the words of `Engine.Values`. | 12 and 13, base |
| S1.3 | Catch law of the side arms, clip law, tilt, sure mass, sudden stop. Own sine and cosine: merge the sine first, as its own commit. It is never parked with the catch. | 12 and 13, base |

### S2 — Own motion, levels 1 and 2 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S2.1 | Small maths. The own sine exists since S1.3. No change of the probe here. | 13 |
| S2.2 | Inertia of a shape. The exact sum is in `Engine.Core` with `Rational`; the module gets plain numbers, turns them and adds them. | 13 |
| S2.3 | Tree, needed effort, joint forces. | 13 |
| S2.4 | Step in time, springs, halving. A wind source of the test project moves a body with no change of the step. | 13 |
| S2.5 | Friction, stops, solver. | 13 |
| S2.6 | Motor, ratio, protection, low and high runs. | 13 |
| S2.7 | Outside judge (MuJoCo, PC only) and speed on PC and phone. | 13 |

### S3 — A machine in the window, then MACHINES STOP 1 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S3.1 | Typed mass and density of a body. Query `GetInertia`. The test uses a test material: it does not wait for B5.4. | 13 |
| S3.2 | Motor, spring, transmission. Joint state "waiting". | 13 |
| S3.3 | Motion and its orders, stored form. | 13 |
| S3.4 | From a project to numbers. | 13 |
| S3.5 | Result of a motion in the store of B2.2. | 13 |
| S3.6 | Queries for agent and command line, contact line, cancel. `CheckMotion` runs in the runner of B2.2. The slices are inside it. S7.12 adds the ground. | 13 |
| S3.7 | Window: place a motor, a spring, a transmission. | 13 |
| S3.8 | Space Animer: play bar and the one list "Ordres". Pull a part, type a line, wait, undo. | 13 |
| S3.9 | Window: Jouer, card, curve. | 13 |
| S3.10 | Voir and Corriger, at most three proposals. | 13 |
| S3.11 | Item « air » of the line « Pas compté : … » and its high estimate. | 13 |
| S3.12 | MACHINES STOP 1. Carriage, arm with STS3215, then a joint of his own project. | 13 |

### S4 — Thin parts, then the held robot (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S4.1 | Sections of any solid, tap by hand, `CheckBending`. | 12, first half; 14, held robot |
| S4.2 | Plates, compression, thin zones. | 12, first half; 14, held robot |
| S4.3 | Several motors, comparison of two tests. | 12, first half; 14, held robot |
| S4.4 | Leg, then the test robot of 28 bodies of S3.4 held by its base. | 12, first half; 14, held robot |

### S5 — Parts, wires and box (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S5.0 | Answers of E1 to E4: cases 1 to 35 and 45 to 49, and DAT-114, 115 and 119. Done at v0.642 (TASK-1611). | step 7, electronics |
| S5.1 | Decision and empty module `Engine.Electric`. | step 7, electronics |
| S5.2 | Solver. | step 7, electronics |
| S5.3 | Models, sign rule, missing number. | step 7, electronics |
| S5.4 | Fuse, short circuit, heat of a wire, battery. | step 7, electronics |
| S5.5 | Saved data 1: sheet and component. One sheet for a motor, shared with S3.2. | step 7, electronics |
| S5.6 | Saved data 2: connections, nets, `CheckElectric`. | step 7, electronics |
| S5.7 | The other sheets of the first 15, with `sts3215-c046` and `xl330-m288`. Reader A, then reader B alone. | step 7, electronics |
| S5.8 | Window on the PC. | step 7, electronics |
| S5.9 | Window on the phone, five touches. | step 7, electronics |
| S5.10 | List of connections, ready-made cable, Corriger. | step 7, electronics |
| S5.11 | Bodies of the components. | step 7, electronics |
| S5.12 | Plug access and heat of a closed box. | step 7, electronics |
| S5.13 | Saved data 3: path of a wire. | step 7, electronics |
| S5.14 | Clearance of a path. | step 7, electronics |
| S5.15 | Draw a path by hand. | step 7, electronics |
| S5.16 | Wiring picture and exports. | step 7, electronics |

### S6 — Sensors, moving wires, electricity in the motion, then MACHINES STOP 2 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S6.0 | Answers of E5 to E7: cases 36 to 44 and 50. Done at v0.644 (TASK-1602). | step 7, control |
| S6.1 | Column "Programmer": the four folded lines under the list (Scène, Capteurs, Conditions, Essais), and the full list: group, repeat, wait with a maximum, output. The line Scène is absent until S7.13 brings the floor. | step 7, control |
| S6.2 | Sensors with names, in the orders. | step 7, control |
| S6.3 | Wire through a joint, calculation. | step 7, control |
| S6.4 | Wire through a joint, window. | step 7, control |
| S6.5 | Electricity with the motion, calculation. | step 7, control |
| S6.6 | Electricity with the motion, window. | step 7, control |
| S6.7 | Frozen commit. Fresh agent: ten faulty machines, three good. | step 7, control |
| S6.8 | MACHINES STOP 2. "Arrête quand le capteur touche". | step 7, control |

### S7 — Ground, shocks and walk, then MACHINES STOP 3 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S7.0 | Cases as data with DAT-113, and the ADR of the method. Folder `Engine.Tests/Mechanics/Cases/Ground/`, no new test project. The program for the long cases of all blocks starts here. | 14 |
| S7.1 | Contact solver. | 14 |
| S7.2 | Step with contact, free base. One quaternion step, which S11.7 uses again. | 14 |
| S7.3 | Shapes on the floor. | 14 |
| S7.4 | Does it stand? Friction needed. | 14 |
| S7.5 | Saved data: floor, contact shape. A pair of surfaces is a data sheet. | 14 |
| S7.6 | Search of the instant. | 14 |
| S7.7 | Real faces and edges of a part. | 14 |
| S7.8 | Part on part. | 14 |
| S7.9 | Shocks. | 14 |
| S7.10 | Repeated runs. | 14 |
| S7.11 | Judge MuJoCo. Same version and folder as S2.7. | 14 |
| S7.12 | `CheckStance`, and the ground in the query `CheckMotion` of S3.6. | 14 |
| S7.13 | Window: Scène, Sol, marks of the feet. | 14 |
| S7.14 | Test robot and walk. | 14 |
| S7.15 | Walk in the window, 60 runs, two kept runs. | 14 |
| S7.16 | Speed on the PC. The emulator only proves that the run ends. The real phone and the probe wait for S7.17. | 14 |
| S7.17 | MACHINES STOP 3. His robot walks on a normal floor, then on a slippery floor. | 14 |

### S8 — Strength of a whole part (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S8.0 | Answers: cases 23 to 39 and 41, and the clamp (3.25 and 16.56 MPa in the middle of the back). | 12, second half |
| S8.1 | Brick with 27 nodes, direct solver. | 12, second half |
| S8.2 | Supports, loads, refusals. | 12, second half |
| S8.3 | Three grids and the error. | 12, second half |
| S8.4 | Cut bricks, drawing pulled along one axis. | 12, second half |
| S8.5 | General solids. | 12, second half |
| S8.6 | Highest stress, sharp corners. | 12, second half |
| S8.7 | Layers of a print. | 12, second half |
| S8.8 | Forces from joints, contacts and motion. | 12, second half |
| S8.9 | Speed, memory, cancel. | 12, second half |
| S8.10 | `CheckStrength` in the runner and the store of B2.2. No own route. | 12, second half |
| S8.11 | Card, colours, bent shape, phone. | 12, second half |
| S8.12 | Buckling, compressed thin walls. | 12, second half |
| S8.13 | Judge CalculiX, PC only. | 12, second half |
| S8.14 | Proof of milestone 12: clamp, hook of the rail, one arm of the lid of box 1, with a fault set of a fresh agent. | 12, second half |

### S11 — Ball joint and turning slide (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S11.0 | Answers JNT-1 to JNT-27. | more functions |
| S11.1 | No silent default for a kind. | more functions |
| S11.2 | The two kinds: record, commands, place, limits, connectors, free motions. | more functions |
| S11.3 | Window: place, move, limits, marks, tree, on PC and phone. | more functions |
| S11.4 | Poses, envelope, true gap of a ball, held or forced. | more functions |
| S11.5 | Travel with two and three movements, one path, directions for the order check. | more functions |
| S11.6 | Motion: turning slide, screw, motor on one freedom. | more functions |
| S11.7 | Motion: ball, friction, stop on the lean. | more functions |
| S11.8 | PROOF. A lamp head on a ball and a nut on a screw, with their faults, by a fresh agent. | more functions |

### S9 — Printed board, one layer (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S9.0 | Answers of P1: cases 1 to 14, 19, 21 to 26 and 33. The sheet gives only 1 to 11 and 23 to 26, but PCB6, 7, 11 and 12 need the others. | step 11 |
| S9.1 | Decisions A and B, empty module `Engine.Boards`. | step 11 |
| S9.2 | Shapes, exact gap. | step 11 |
| S9.3 | Footprints and first library. | step 11 |
| S9.4 | Saved data: board, footprint, plate face. | step 11 |
| S9.5 | Saved data: parts, places, adapter to the connections. | step 11 |
| S9.6 | Saved data: tracks, printed text. | step 11 |
| S9.7 | `CheckBoard`. | step 11 |
| S9.8 | Heat of a track. The network gets an LED: a fixed voltage drop, low and high, and no current in reverse. | step 11 |
| S9.9 | Page of the board, read only. | step 11 |
| S9.10 | States, texts, card. | step 11 |
| S9.11 | Place the parts. | step 11 |
| S9.12 | Draw the tracks. | step 11 |
| S9.13 | Link with the box. | step 11 |
| S9.14 | KiCad writer. | step 11 |
| S9.15 | Judge KiCad, PC only. First step: install KiCad for the present user, from the file that P0.282 checked. | step 11 |
| S9.16 | Own line font. | step 11 |
| S9.17 | Gerber and drill writer. | step 11 |
| S9.18 | Independent reader. Another agent than S9.17. | step 11 |
| S9.19 | Pack for the maker. It uses the ZIP writer of B7.6. | step 11 |
| S9.20 | Paper 1:1, first power-up sheet. | step 11 |
| S9.21 | End of P1. Shown on "où on en est", with no stop. | step 11 |

### S10 — Board with two layers, robot board, then MACHINES STOP 4 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S10.0 | Answers of P2 and P3: cases 15 to 18, 20, 27 to 32. | step 11 |
| S10.1 | Vias, second side, plane. | step 11 |
| S10.2 | Necks, lonely copper, spokes. | step 11 |
| S10.3 | Heat map. | step 11 |
| S10.4 | Connector current, supply range, signals. | step 11 |
| S10.5 | Finish a connection, then all. | step 11 |
| S10.6 | Motor driver board, window commands only. | step 11 |
| S10.7 | KiCad reader and comparison. | step 11 |
| S10.8 | Robot board, with modules. The robot is the second test robot of S7.14: six legs with two joints, 12 servos. The currents come from S6.5 on the walk K28. | step 11 |
| S10.9 | MACHINES STOP 4. First board. He decides alone if he orders it. | step 11 |

### Parked rows of the plan

| Phase | Content | Milestone |
|---|---|---|
| B16.7 | Package for the Mac. It waits for: a person with a Mac, and his yes to a new component (the Vulkan layer). Proof: the first guide on a real Mac. | more functions |
| B16.19 | ChatGPT and Gemini, with a sign-in page. It waits for: his wish. | more functions |
| B16.20 | The phone as a window on the project of the PC. It waits for: its own sheet, and his word: it opens the local network. | more functions |

## Order

This section gives the current order (G10 A and G12 item 11 A of 2026-12-06): first what waits for the owner, then the
lists "Next", "Parked" and "Dropped", then the rules. A pending row that no list names has no place yet. The section
"History of the order" keeps each earlier order with its date. A session that changes the order changes these lists, and
adds a dated paragraph to the history.

### The stage

Small printed objects: boxes and tools. The stage ends when a chosen object goes together on the screen, as
the app predicted. No print is asked. Only the owner says that the stage is finished. At the same time, we start our own calculation of motion. If the two need the same thing, the objects come first.

Machines and drones come next, then the motion of the human body. A future stage never blocks the present stage. This text was in
the charter until 2026-12-24 (TASK-0639).

### Waiting for the owner

- The mirrored STL files of a robot of the owner (Q12 A of P0.210).

### Next

`node eng/lane/lane.js next B` prints the next free row of a lane. The lanes B, B2, S and S2 run at the same time (ADR-0291).
Each line below cites its promise (`docs/CHARTER.md`) or its old objective (`docs/charter-numbers.md`), or it says "Track 0".
`ObjectiveReferenceGateTests` holds it (P0.219, ADR-0288 item 3).

1. The preparations of the lanes: the rows P0.273 to P0.296. Track 0.
2. The lanes of the boxes: from a right verdict to box 1 and box 2, then the screws and the other functions. Promises 1 and 9.
3. The lanes of the calculation: the bars, our own calculation of motion and strength, the electronics, the ground and the boards. Promises 1
   and 9.

### Parked

- P22b and K29 — a measure must ask for each one (ADR-0207). K14.0, K14 and R24: the rows of S1, S4 and S8 replace the calculation.
  The robot of the owner is a measure only (G3 A).
- R42 and R44 — an edit of a value before the accept, and a list of the steps of undo (ADR-0214 item 7). No row yet.

### Dropped

- P24 — the record of a run of an external program, until a real run needs a record (G12 item 3 A).
- The draft for a long task of ADR-0214 item 5: the fork of the agent of P27 replaces it (G2 A).

### The rules

1. Track 0 comes first. Each phase in it removes a condition that blocks other work. The section "History of the order"
   gives the dated exceptions.
2. A link "After X" in a row is a technical need. An order preference is in this section only (G3 A of 2026-12-06).
3. A row that changes the probe of the determinism hash ends with step 10 of `docs/android-test-sheet.md` on the phone, and
   the ledger records the hash (G12 item 8 A of 2026-12-06).

The field `depends-on` of each task file holds the same order. `TaskGovernanceGateTests` verifies
that each dependency names a task.

## History of the order

Each paragraph below gave the order on its date. The section "Order" replaces them. Rules 2 to 4 of the earlier list describe
work that is done.

The rules and the dated order until 2026-12-06:

1. Track 0 comes first. Each phase in it removes a condition that blocks other work. Two exceptions
   are on record: P0.23 to P0.25 must be done before R2 and before P0.22, which R5 does not need. P0.13 and
   P0.15 must be done before R2, because the tests of R2 need a serial read and a native backend
   that surely ran. P0.26 must be done before R3: the owner answered question Q1 of the codebase
   review of 2026-10-12 on 2026-10-12. P0.27 holds three low findings and has no place in the order. The
   codebase review of 2026-10-13 put P0.28 before R6 (question Q1, answered by the owner on 2026-10-14). P0.29 comes
   after R6, except the parts that R6 takes. P0.30 and P0.32 come before R7 (the owner answered
   questions Q1 and Q2, D7, of the codebase review of 2026-10-17 on 2026-10-17). The order of the owner of
   2026-10-27: P0.33, P0.32, R7, TASK-0040, then P0.31, whose findings are medium or low. The codebase review of
   2026-10-28 puts P0.34, which holds a high finding, before P8a, and P0.35 and P0.36 after P8a, by the rule of
   `docs/templates.md`, section 7. On 2026-10-28, after P8f, the owner put P0.36 and then P0.35 before P8c, because
   a defect of P0.36 can put a wrong rename into the document file.
   The second codebase review of 2026-10-28 puts P0.37 and P0.38, which hold high findings, before K2a, and P0.39
   and P0.40 after K2a, by the rule of `docs/templates.md`, section 7. On 2026-10-28, after K2b, the owner put P0.40
   before K3a and before P0.39, because findings E76 and V32 of P0.40 are risks to the data of the work after K2b.
   On 2026-10-29, after P0.40, the owner put K3a before P0.39.
   The codebase review of 2026-10-29 puts P0.41, which holds a high finding, before K0b, and P0.42 and P0.43 after
   K0b, by the rule of `docs/templates.md`, section 7.
   The second codebase review of 2026-11-03 puts P0.76, which holds medium and low findings, after R13, by the rule of
   `docs/templates.md`, section 7. On 2026-11-03 the owner gave the order "merge, fix E128 and E129, then R13", so
   P0.75, which holds two medium findings, comes before R13. The owner added R13 to the plan on 2026-11-03, after
   P0.75 and before P0.76. On 2026-11-04 the owner gave the order "merge when green, then fix R-0051", so P0.77 comes
   after R13 and before P0.76.
   The codebase review of 2026-11-05 puts P0.78 and P0.79, which hold medium and low findings, after the next
   product phase, by the rule of `docs/templates.md`, section 7. Q1 of that review asks for the next product phase.
   The codebase review of 2026-11-05 (b) puts P0.82, which holds a high finding, before the next product phase, and
   P0.83 and P0.84, which hold medium and low findings, after it.
   On 2026-11-05 the owner gave the Android order and a standing order for an autonomous run until 2026-11-08. The
   next product phase is R14a, so the order is P0.82, R14a, P0.83, P0.84, then R14b to R14f. R14g comes inside the
   redesign of the desktop.
   The codebase review of 2026-11-06 puts P0.85 and P0.86, which hold medium and low findings, after the next product
   phase, K6b, by the rule of `docs/templates.md`, section 7.
   On 2026-11-05 the owner answered A to Q1, the redesign of the desktop, and then, because the redesign is still work
   in progress, gave the order "Ok": P0.78 and P0.79 now, and then K4.
   On 2026-11-05 the owner answered the four questions of K4: the boolean first, a new project, one face for each
   curve of a profile, and the references by identity in a later slice. So K4a comes first, then K4b, then K4c.
   On 2026-11-05 the owner put P8h (TASK-0186) on the task list for a later session, from the module-declaration
   proposal of the desktop redesign. It comes after K4c, unless the owner gives another order.
   On 2026-11-08 the owner put R17a (TASK-0314) and R17b (TASK-0315) on the task list, from the proposal on the
   selection of the document. R17a comes after R16p (Q6 A), and R17b after R17a. They come after the slices of the
   redesign that the owner ordered before them on 2026-11-08, unless the owner gives another order.
   On 2026-11-10 the owner put R18 on the roadmap, from the proposal on the gaps to the render (Q1 to Q7 A). R18a
   (TASK-0332) and R18b (TASK-0333) come after P0.139, R17a and R17b, and they can run at the same time in two
   worktrees. R18c to R18j follow in their order; each opens its task when it starts. Each slice merges after green
   continuous integration, and its session sends its picture beside the render (Q7 A).
   On 2026-11-10 the owner asked for the responsive layout of the app, at the phone sizes and in small windows, after
   the close of R17a and before R18a and R18b. R19 (TASK-0336) does it; a layout that works on the desktop is not a fault.
   On 2026-11-14 R18j (TASK-0359) compared the window with the render at the other sizes of the brief; R18k to R18n follow
   in that order, under the recommended answers of the order of the owner of 2026-11-14 (Q1 A, Q2 A, Q3 B, Q4 A).
   On 2026-11-12 the owner put the assembly work on the roadmap (ADR-0126, answers D1 to D7), after the current queue and
   the 2D drawing track up to P10c: K10, then P11 and P13 (P13 can run with P11), R23, K11, K12, P14, K13, P12, R24,
   and K14 after them. Each phase opens its task, and its ADR when it changes the Document or the contract, at its start.

   On 2026-11-15 the owner answered the decisions of the design file of the assemblies and of the work with an agent
   (ADR-0157, which amends ADR-0126 item 8). After P10c: K10; then K15, K16 and R26, which can run at the same time, then K11
   and P17; then P15, P16 and R25; then K17, P11 (P11.0 first), P18, R23 and R27, with P13 at the same time as P11; then K12,
   P14, K13, P12 and R24; then P20, K21, P19, K18 and R28; then K19, K20, K22, R29 and P8b, each on its own decision, and
   K14 after R24. The model of a move of a part waits for the measure of K10 (R-0070).
   The codebase review of 2026-11-17 puts P0.162, which holds medium and low findings, after the next product phase, P10c,
   by the rule of `docs/templates.md`, section 7.
   On 2026-11-18 the owner answered the design file of the 2D views (ADR-0162, which amends ADR-0157 item 11). After P10c:
   P0.162; R30g beside R30a, R30b and R30c; then R30h; then R30d, R30e, R30f and R30i; then K10 and the rest of the order
   of 2026-11-15.
   The codebase review of 2026-11-18 comes after R30b (the order of the owner "review after R30b") and puts P0.165, which
   holds medium and low findings, after the next product phase, R30c, by the rule of `docs/templates.md`, section 7.
   The second codebase review of 2026-11-18 comes after the Section action of R30h (v0.396, the answer of the owner "Start
   the review"). It puts P0.166, which holds a high finding, before the next product phase, R30e, and P0.167, which holds
   medium and low findings, after R30e, by the rule of `docs/templates.md`, section 7. P0.165 can come before R30e.
   On 2026-11-19, after the merge of P0.169, the owner gave the order "start the left panel task, add the roadmap row". R31a
   (TASK-0419) comes now, and R31b after it; then the rest of the order of 2026-11-18. On 2026-11-20, after the merge of
   R31a, the owner gave the order "start R31b" (TASK-0420). On 2026-11-20, after P0.167, the owner gave the order "Yes, start
   R30f" (TASK-0422).
   On 2026-11-20 the owner ordered a run until 2026-11-22 09:00 and answered four questions. P0.170 (TASK-0427) records the
   scenarios of R20a and R20c and the answer on R-0064. R30f made the codebase review due, so it comes next; then R20d,
   because R-0065 is due on 2026-11-26; then R30i, R20e, and K10 with the bookcase as its first case (R-0070).
   The codebase review of 2026-11-20 (TASK-0425) puts P0.171 (TASK-0426), which holds medium and low findings, after the next
   product phase, R20d, by the rule of section 7; R30i comes after P0.171.
   The codebase review of 2026-11-21 (TASK-0430) comes after K10a and puts P0.172 (TASK-0431), which holds medium and low
   findings, after the next product phase. Its answer Q1 A (the standing order of 2026-11-20) makes K15 the next product
   phase, in a first slice for bodies of plane faces; K16 and R26 follow.
   The second codebase review of 2026-11-21 (TASK-0437) comes after K11 and puts P0.174 (TASK-0438), which holds medium and
   low findings, after the next product phase. Its answer Q1 A (the standing order of 2026-11-20) makes P17, the guide for an
   agent, the next product phase; R26 and K10b stay open.
   The third codebase review of 2026-11-21 (TASK-0448) comes after R26 and puts P0.180 (TASK-0449), which holds medium and low
   findings, after the next product phase. Its answer Q1 A (the standing order of 2026-11-20) makes P15 the next product
   phase with the design answers Q2 to Q5 A, and K15d alongside; the session starts K15d, and the owner starts P15.
   The codebase review of 2026-11-23 (TASK-0460) comes after P15b and puts P0.187 (TASK-0461), which holds medium and low
   findings, after the next product phase. Its question Q1 asks the owner if R25 comes before P16; Q2 to Q4 decide the design
   of P16.
   On 2026-11-23 the owner answered "all A" to Q1 to Q6 of that review and ordered "Start R25". Q1 A: R25 (TASK-0462) is the
   next product phase, and P16 comes after it with the answers Q2 to Q4 A, which its row records. So P0.187 comes after R25.
   On 2026-11-24 the owner ordered "Start P16": P16 (TASK-0463) comes after R25, with the answers Q2, Q3, Q4 and Q6 A.
   On 2026-11-24, after P16, the owner ordered "Start P0.187" (TASK-0461), with the finding V235 of the answer Q8 A.
   K15a (TASK-0432) starts before K10b: K10a is done, and the support of the lamp waits for the sizes of the owner
   (R-0070).
   On 2026-11-25 the owner answered "all A" to the open questions Q1 to Q7 and Q9 and to the three questions of P16, and
   ordered "Start P0.188" (TASK-0464). The new rows R32a, R32b, R33 and P21 come after P0.188 and before K17, in that order:
   each one is small, and three of them close a register entry. Then the order of 2026-11-15 continues with K17 and P11,
   P11.0 first on the model of placements of Q1 A. K10b waits for the sizes of the owner (R-0070).
   The same day the owner chose stand-in sizes for the lamp and ordered K10b after R32a (TASK-0466). K10b found the gaps
   K23 and K24; K24 comes before K12, because the travel of the pivot needs the pair check of the parts with holes.
   The codebase review of 2026-11-25 (TASK-0467) comes after K10b and puts P0.189 (TASK-0468), which holds medium and low
   findings, after the next product phase, R32b. Its question Q1 asks the owner if R32b stays next; Q2 to Q4 decide the
   corrections of E242, T197 and the bound of K24.
   On 2026-11-26 the owner answered "All A, merge it" to Q1 to Q4 of that review. Q1 A: R32b (TASK-0469) is the next product
   phase, and then R33, P21, K17 and P11; P0.189 comes after R32b. Q2 A and Q3 A decide the corrections of E242 and T197 in
   TASK-0468, and Q4 A goes to row K24.
   On 2026-11-26, after the merge of P21 (v0.454), the owner answered the open points: a rewrite of the history for V238
   ("Rewrite anyway"), project files on the phone (new row R34), ADR-0189 as it is, and a task for the order of R-0080 (new
   row K25). R35 gives the values of R-0059 and R-0061 in one run on the phone. The same evening the owner gave a standing
   order until 09:00 on 2026-11-27: P0.190 (TASK-0472) records the rewrite and the answers, then P0.189 (TASK-0468), then
   P11.0. K17 is done since v0.427 (TASK-0443), so the order of 2026-11-15 continues with P11; the sentences above that put
   K17 after P21 were false. R34, R35 and K25 come after P11.0 unless the owner moves them.
   On 2026-11-28 the owner gave a standing order until 09:00 on 2026-11-29 ("same as every previous week"). After P11.0
   (TASK-0474) the codebase review of 2026-11-28 (TASK-0475) puts P0.192 (TASK-0476), which holds the high finding E246, before
   the next product phase, and P0.193 (TASK-0477), which holds the medium and low findings, after it. Its question Q1 asks the
   owner if K25 comes before R34 and R35, because R34 and R35 need a check on the phone.
   The standing order of 2026-11-28 answers Q1 A and Q2 A of that review (TASK-0476): after P0.192, K25 is the next product
   phase, then P0.193, then R34 and R35.
   After P11a (TASK-0479) the second codebase review of 2026-11-28 (TASK-0487) finds no critical or high finding, so P0.201
   (TASK-0488), which holds the medium and low findings, comes after the next product phase, P11b. R34 and R35 follow, when
   the owner can check the phone. Its question Q1 asks the owner if a joint whose parent is not live still holds its child.
   The standing order of 2026-11-28 answers Q1 A (TASK-0489): such a joint does not hold its child; P0.201 does it with E254.
   After P0.201 the session did K12a (TASK-0490) and K12b (TASK-0491), the travel of a pivot and of a slider, before K24, against
   the order of 2026-11-25 above; it found that sentence only after K12b (P0.202, TASK-0492). The travel refuses each pair above the bound
   of work, as the pair check does, so the lamp case of K10b has no travel until K24. K24 stays the next row of track K.
   After P14 (TASK-0494) the third codebase review of 2026-11-28 (TASK-0495) finds no critical or high finding, so P0.203
   (TASK-0498), which holds the medium and low findings, comes after the next product phase. The lanes of K23 (TASK-0496) and
   R23 (TASK-0497) merge after the review. Its question Q1 asks the owner which role a boolean of two roles takes.
   After R23 (TASK-0497) the codebase review of 2026-11-29 (TASK-0501) finds no critical or high finding, so P0.204
   (TASK-0502), which holds the medium and low findings, comes after the next product phase. K24 waits for the answers of
   the owner to its questions; R27 is the next row of the window lane. Its questions Q1 and Q2 ask the owner how a hole on a
   turned body is measured and what a comma in a pad gives.
   On 2026-11-30 the owner answered the questions of K24, of R-0070 and R-0079, and of findings E6, E17 and E39 (P0.205,
   TASK-0506). A lane of the phone does R35, then R34, with the owner at the phone. The next rows: P0.206 and P0.207, then
   K24 with its answer.
   On 2026-12-01 the owner said "start P0.206" (TASK-0507). The next rows: P0.207, then K24.
   On 2026-12-04 the owner answered three questions of a planning session (TASK-0509, P0.208). Q1 A: a codebase review
   after more than fifteen product milestones or on the call of the owner, and a self-review of each task (`docs/templates.md`,
   sections 2 and 7). Q2 A: a council of review agents examined the architecture one time
   (`docs/proposals/2026-12-04-architecture-council.md`). Q3 A: the two hexapod robots of the owner become the test case
   after K24, with the new rows K26, K28 and P22a and the mesh bodies in K24. The high findings C1 and C2 of the council go
   into a task before the next product phase (`docs/templates.md`, section 7), and they wait for the owner. The proposed
   next rows, which wait for the answers to the questions of the proposal: P0.207, the task of C1 and C2, K24, K26, K28,
   then P22a. `docs/proposals/2026-12-04-queue-motion-and-fem.md` proposes more rows, the place of R24, P12 and P13, and the
   wording of the objectives for motion simulation and FEM, in its questions Q1 to Q13.
   On 2026-12-04 the owner ordered a session that finishes the queue alone. It did P0.207 (TASK-0510) and K24 (TASK-0493).
   Then the owner said "Merge P0.208" (TASK-0509, v0.493), so the rule of Q1 A applies: 4 product milestones follow the
   review of v0.484, and the limit is fifteen. The next rows: the task of C1 and C2, which waits for the owner, then K26,
   K28 and P22a.
   On 2026-12-04 the owner answered "C1 A, C2 A, Q1-Q13 all A" in the planning session. P0.210 (TASK-0511, ADR-0207)
   records Q1 A to Q13 A, and P0.211 takes C1 and C2 before the next product phase. The next rows: P0.211, P0.209 (the
   measure of the robots), K26, K27, P22a, K28, R36, then R37, the SIXpack from start to end. After R37: the Spiderbot V6,
   P22b, K29, K14.0, R24, P12 and P13 (Q6 A). Objective 13 (very large scenes) and track V stay directions with no new
   row (Q11 A).
   P0.209 (TASK-0514, v0.497) measured the robot files. Each SIXpack file gives a solid, and each of its pairs gets a class, but
   one check of its 7 files passes the limit of work; 6 of the 17 Spiderbot files give no solid. Its questions Q1 to Q4 wait for
   the owner (R-0091), and none of them stops K26. The next rows: K26, K27, P22a, K28, R36 and R37.
   K26 (TASK-0515, v0.498, ADR-0209) gives a connector on a mesh body: a mode and nine numbers in the frame of the STL
   file. The next rows: K27, P22a, K28, R36 and R37.
   K27 (TASK-0516, v0.499, ADR-0210) gives the class of a pair with a mesh body from the crossings of the triangles and one
   test of a point inside: one check of the 7 SIXpack files takes 3.3 s to 5.5 s. R-0092
   records that a contact of two meshes now costs more work. The owner answered R-0091 Q1 A to Q4 A, so
   P0.213 corrects the message of a triangle with no plane. The next rows: P0.213, P22a, K28, R36 and R37.
   On 2026-12-05 and 2026-12-06 the owner answered Q1 to Q5 of the model of the interaction of the person and the agent
   with A (R-0094). P0.216 (TASK-0522, ADR-0214) records them: P26, R43 and P27 from `main`, P17b after the merge of
   `constraints-record`, and both P17b and P27 before R37. The next rows: P26, R43, P27, P17b, then R37.
   On 2026-12-06 the owner answered "Finish now" to the question "Should I finish K28 step 2 and R37 now, or should R37 wait
   as ADR-0214 says?". ADR-0215 item 6 amends ADR-0214 item 6. K28 step 2 (TASK-0524, v0.507) adds the query `CheckPoses`.
   The next rows: R37, then P26, R43, P27 and P17b.
   R37 (TASK-0525, v0.508, ADR-0216) takes the SIXpack from the files of the owner to a URDF file. The next rows: P26, R43, P27
   and P17b, then the Spiderbot V6, P22b, K29, K14.0 and R24.
   P26 (TASK-0526, v0.509, ADR-0217) gives a reason with a reject. The next rows: R43, P27 and P17b, then the Spiderbot V6,
   P22b, K29, K14.0 and R24.
   R43 (TASK-0527, v0.510, ADR-0218) gives the consequence on Accept. The next rows: P27 and P17b, then the Spiderbot V6,
   P22b, K29, K14.0 and R24.
   The records of the constraints were made on the branches `owner-review-2026-12-04` and `constraints-record` and not merged.
   P0.217 (TASK-0523, ADR-0213) records the answers of 2026-12-05 to the review of the owner on the PC
   (`docs/proposals/2026-12-04-owner-review-pc.md`): "All A" to Q1 to Q7 of
   `docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md`, the joint at the current place kept, "All A" to C1
   to C6 of `docs/proposals/2026-12-05-the-constraints-of-an-assembly.md`, and the constraints in the view. The next rows:
   P26, R43, P27, P17b, P11c and R38, then R37. After R37: P11d, P11e, R38b, P23, R39, P25 and R41, with the shelf from start
   to end as the second scenario of the person and the agent; then the Spiderbot V6, P22b, K29, K14.0, R24, P12 and P13. K30
   comes after P13. R40 has no place in the order yet.
   On 2026-12-06 the owner answered "All A" to G1 to G12 of the review of the roadmap by five agents with no earlier context
   (`docs/proposals/2026-12-06-goldfish-review-of-the-roadmap.md`). P0.217 records them, and the lists of the section "Order"
   replace this list. `main` finished R37 before the answers, so G5 A does not split it, and G8 A and G11 A use the next rows.
   On 2026-12-06 the owner answered "All A for Q1-Q6" of the review of the phone (`docs/proposals/2026-12-06-owner-review-phone.md`).
   R46, R47 and R48 go first in the list "Now", and R49 follows P11c1 in the lane of the constraints.
   P0.217 merged `main` after R43 and became v0.511. P26 and R43 are done, so the lane of the agent starts with P25.
   On 2026-12-06 the owner said "Start new P27". P25 changes the contract and waits for the owner, so P27 (TASK-0529, v0.513,
   ADR-0220) came first in the lane of the agent and gives the fork of the agent. The lane of the agent is now P25, P17b and P29.
   R46 (TASK-0528, v0.512, ADR-0219) keeps the document of the phone. It merged after P27, which left v0.512 to it. The next
   rows: R47 and R48, after the codebase review that the gate makes due. The codebase review of 2026-12-06 (TASK-0530,
   v0.514) finds no critical or high finding, so R47 comes next. R47 (TASK-0531, v0.515, ADR-0221) gives the phone the scale
   of the display and targets of 48 dp. R48 (TASK-0532, v0.516, ADR-0222) names the home screen "Start" and gives the views
   a home view. The order of the owner of 2026-12-06 for R46 to R48 is done; the next row is P0.219.
   On 2026-12-07 the owner said "Start P17b". P17b (TASK-0533, v0.517, ADR-0223) sends the commands of an agent on the desktop
   to its fork. The lane of the agent is now P25 and P29, and the next row is P0.219.
   On 2026-12-07 the owner said "start P0.219". P0.219 (TASK-0534, v0.518) adds objective 21 to the charter, and R47,
   R48 and P0.219 leave the list "Now". The next row is P0.218.
   On 2026-12-07 the owner said "go". P0.218 (TASK-0535, v0.519) adds `ShippedGateTests` and leaves the list "Now". The
   next row is R41.
   On 2026-12-08 the owner said "Start R41". R41 (TASK-0536, v0.520, ADR-0224) makes "Open project..." show project files
   only and leaves the list "Now". The next rows: K33 in the lane of the constraints, and P25 in the lane of the agent, which
   changes the contract and waits for the owner.
   On 2026-12-08 the owner said "Start K33". K33 (TASK-0537, v0.521, ADR-0225) gives one tolerance of 0.01 mm. The owner chose
   the value and kept the rule of K27 for a mesh pair whose triangles cross, so the SIXpack part of its acceptance went to
   R-0098, which P11e decides. The next row of the lane of the constraints is P13a.
   On 2026-12-09 the owner said "Start P13a". P13a (TASK-0538, v0.522, ADR-0226) gives the Document requirements with a
   value, a unit, references and a status. The owner took the recommended option of its four questions. The next row of
   the lane of the constraints is K32.
   On 2026-12-10 the owner said "Start K32". K32 (TASK-0539, v0.523, ADR-0227) makes a joint follow a move and an edit of its
   bodies, and gives a body an origin for its shown name and its place. The owner took the recommended option of its three
   questions. The next row of the lane of the constraints is P11c1.
   On 2026-12-10 the owner said "yes" to P11c1. P11c1 (TASK-0540, v0.524, ADR-0228) gives a joint at the current place of the
   child, a connector from numbers on each body and "Joint" on each body. The owner took the recommended option of its four
   questions. The next row of the lane of the constraints is R49, and the run of the phone can start (R-0090).
   On 2026-12-10 the owner said "Start R49". R49 (TASK-0541, v0.525, ADR-0229) counts the pairs of bodies that overlap with
   no joint between them in the status line and in the first row of the panel. The owner took the recommended option of its
   three questions. The next row of the lane of the constraints is P11d1.
   On 2026-12-10 the owner said "Start P11d1". P11d1 (TASK-0542, v0.526, ADR-0230) proves the closed forms of several
   `planar` parents with tests, in an internal class with no caller. The owner took the recommended option of its two
   questions. The next row of the lane of the constraints is P11c2.
   On 2026-12-10 the owner said "Start P11c2". P11c2 (TASK-0543, v0.527, ADR-0231) adds the kind `planar` and the query of
   the free motions. The owner took the recommended option of its four questions. The next row of the lane of the
   constraints is R38, with R40.
   On 2026-12-11 the owner said "go". The owner split R38 with R40 into R38a, R38c and R40, and took the recommended option of
   four questions. R38a (TASK-0544, v0.528, ADR-0232) shows the constraints in the view. The next row of the lane of the
   constraints is R38c.
   R38c (TASK-0545, v0.529, ADR-0233) gives "Fix here" and "Face on face" on the ring. The next row is R40.
   On 2026-12-11 the owner took the recommended option of the three questions of R40. R40 (TASK-0546, v0.530, ADR-0234) gives
   the kind of each dimension. The lane of the constraints has no open row of R38 with R40 now.
   On 2026-12-12 the owner said "Start P18" and took the recommended option of its four questions. P18 (TASK-0547, v0.531,
   ADR-0235) gives the groups of bodies. The next row of the lane of the constraints is P11d2, after a codebase review.
   On 2026-12-13 the owner said "Start the review". The codebase review of 2026-12-13 (TASK-0548, v0.532) finds one high
   finding, E271: the follow of a boolean gives a body two parent joints or closes a loop. Its question Q1 waits for the owner,
   and a task of track 0 corrects E271 before P11d2.
   On 2026-12-13 the owner took Q1 A of the review and said "Start P0.220". P0.220 (TASK-0549, v0.533, ADR-0236) refuses a
   boolean that would break the tree of the joints. The next row of the lane of the constraints is P11d2.
   On 2026-12-13 the owner said "Start P11d2" and took Q1 B, Q2 A, Q3 B and Q4 A. P11d2 (TASK-0550, v0.534, ADR-0237) gives
   a body several parent joints. The owner chose a task of its own for finding V246, P0.221, before the next product row.
   On 2026-12-13 the owner said "Start P0.221" and took the scope "Actions and taps" and the seam "Real state, small port".
   P0.221 (TASK-0551, v0.535, ADR-0238) moves the dispatch of the window into a class that a test drives.
   On 2026-12-14 the owner said "Start P11e" and took "Overlap at samples", "No fault, marked" and "Keep it". P11e
   (TASK-0552, v0.536, ADR-0239) makes an overlap of a joint pair a fault and closes R-0098. The next row of the lane of the
   constraints is R38b.
   On 2026-12-14 the owner said "Start R38b", chose the drag of the body itself and the gizmo with locked axes, the unit rule,
   the card from the ring and the press on a selected body only, and split the row into R38b1 and R38b2. R38b1 (TASK-0553,
   v0.537, ADR-0240) gives the gizmo, the drag of a move and the card. The next row of the lane of the constraints is R38b2.
   On 2026-12-14 the owner said "Start R38b2". R38b2 (TASK-0554, v0.538, ADR-0241) gives the drag of the selected body itself,
   and completes R38b.
   On 2026-12-14 the owner said "Start P23" and took "Last one at subscribe", "Also PUT /context", "Check at the post" and
   "Close as accepted". P23 (TASK-0555, v0.539, ADR-0242) gives the context of the person and the targets of a proposal on the
   surface. The next row of the shelf is R39.
   On 2026-12-15 the owner said "Start R39" and took "On each change", "Amber outlines", "Summary + Yes" and "Scripted agent
   test". R39 (TASK-0556, v0.540, ADR-0243) gives the window part: the send of the context, the targets in amber and the card
   of a question. The next row of the shelf is P28.
   On 2026-12-15 the owner said "start" and took "Records of data", "Move into the harness", "Fixture that needs files" and
   "Tests and a program". P28 (TASK-0557, v0.541, ADR-0244) gives one harness for the scenarios and the program
   eng/scenario-run. The next row of the shelf is P12.
   On 2026-12-15 the owner said "Start P12" and took "SetBoxSize + SetCylinderSize", "From a selected face", "Show what the
   edit changed" and "Diameter". P12 (TASK-0558, v0.542, ADR-0245) gives the two edits of a size, "Set size" in the window and
   the note of the status line. The next row of the shelf is R45.
   On 2026-12-15 the owner said "Start R45", and chose "P25 first, then R45", because R45 needs a removal. The owner took
   "A consumer with no output", "All, datums frozen", "Card if dependants" and "Card + tree". On 2026-12-16 the owner chose
   that "Dimensions" makes room for "Remove" on a small ring, and asked for a ring that turns: row R50, with no place in the
   order yet. P25 (TASK-0559, v0.543, ADR-0246) gives `RemoveBody`, the dependants and their place in the window. The next
   row of the shelf is R45.
   On 2026-12-16 the owner took "Tests + run sheet", "Claude Code, real", "Small in R45, else row" and "Size row under
   volume". R45 (TASK-0560, v0.544, ADR-0247) runs the four examples in the window, names the other body of a joint, and gives
   the size of each body in the preview. R45 stays open until the owner runs `docs/guides/r45-the-shelf-with-the-agent.md`.
   On 2026-12-18 the owner ordered the session to work the list alone until 2026-12-20, and took "All a" for Q1 to Q5 of
   P13b and P19. P13b (v0.553, v0.554), P19 (v0.555) and K18 (v0.556) are complete. P19 added row R51, the drawing of a screw
   (ADR-0255 item 6), after K18; R51 (TASK-0573, v0.557, ADR-0257) completes it. The list "Next" then holds only rows that
   wait for the owner or for a measure.
   On 2026-12-18 the coordinator passed on the order of the loop: the rows with no place, R50 and then P20, in that order.
   R50 (TASK-0577, v0.561, ADR-0261) gives the ring that turns. The owner took "all a" for Q0 to Q4 of P20; P20a
   (TASK-0578, v0.562, ADR-0262) gives the instances, and row P20b keeps `MakeIndependent`. K21 (TASK-0579, v0.563,
   ADR-0263) gives the patterns, whose copies are instances. K20 (TASK-0580, v0.564, ADR-0264) gives the access of a tool.
   P20b (TASK-0581, v0.565, ADR-0265) gives `MakeIndependent`. R29 (TASK-0582, v0.566, ADR-0266) gives the drag of a face.
   R28 (TASK-0583, v0.567, ADR-0267) gives the scenario of the bookcase; P20 and K18 were complete, so it left the list "Parked".
   After R28 the list "Next" was empty. On 2026-12-18 the session asked the owner and started the recommended row while it
   waited: K6c (TASK-0584, v0.568, ADR-0268), the button of ADR-0070.
2. R2 blocks each later phase in track R. No mesh leaves the geometry backend today.
3. K4 needs K0, K1 and K2. Do not start K4 before the reference model exists.
4. The path to the milestone "CAD on one part" (the owner, 2026-10-27, KD2): R7b, R8a, R8b, the codebase
   review when its gate makes it due, P8a, P8f, P8c, R10, K2a, K2b, K3a, K0a, K0b, then K0c. R9 comes after the
   milestone. The owner answered the questions of the codebase review of 2026-10-29 on 2026-10-29, A to each: K0b
   splits into K0b, the engine and HTTP, and K0c, the desktop.
   The owner answered the questions of the second codebase review of 2026-10-28 on 2026-10-28, A to each: K2
   splits into K2a and K2b on the path, and the rest of K2 comes after the milestone with the rest of K3.
   `docs/proposals/2026-10-27-path-to-cad-decision-sheet.md` gives the analysis. A slice of a phase has a
   letter after its number (K0a, K0b, K3a), so that the review gate reads it as a phase of its track.

Phase R6 gave the first objective that the owner named: create a box, subtract a second box, and
observe the cut. P0.28 and R6 shipped it at v0.74, on 2026-10-16. The milestone "CAD on one part" (a sketch with
constraints, an extrude, and a solid that follows an edit of the sketch) was complete at v0.109, on 2026-10-29 (K0c).
Until TASK-0509 this paragraph called it the next milestone. The current test case is the assembly of row K24 and of
the rows of the order of 2026-12-04.

2026-12-19 (TASK-0610): the run of the phone of step 10 leaves the list "Waiting for the owner", because it gave the hash of
the current probe on the S23 Ultra and R-0090 closed. Row R46 still waits for the steps 8, 13 and 14 on the phone (R-0097).

2026-12-19 (TASK-0611): steps 8, 13 and 14 of the phone passed on the S23 Ultra, so the list "Waiting for the owner" names
steps 15 and 16 only. TASK-0610 left the line "Row R46 closes R-0088." under the files of the Spiderbot; TASK-0611 removes it,
because R-0088 closed at TASK-0528.

2026-12-19 (TASK-0612): steps 15 and 16 of the phone passed on the S23 Ultra and R-0097 closed, so the list "Waiting for the
owner" no longer names a run of the phone.

2026-12-23 (TASK-0638, ADR-0288): no code of the app starts before the owner says that the whole plan is finished, and the list
"Next" says so. Stage 2 of K14.0 is our own calculation of strength, and K22 no longer refuses the rounds. A later task writes the
rows of the new plan here.

## Not on a track

`docs/limits.md` holds each thing that the project does not do now, with the moment to read it again. An item
there has no phase. Only the owner opens it.
