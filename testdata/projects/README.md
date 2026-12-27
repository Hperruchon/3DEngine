# Projects of older versions

These files are for a test. Each file `.3de` is a project that an older version of the program wrote. The file `.json` beside it is the design
that the same version read from it. The program of v0.622 made each project on 2026-12-25 (commit `d617d28f`). The exceptions are
`machine-and-electrics`, which the program of v0.751 made on 2026-12-26 (commit `691a5491`),
`lid-and-its-question`, which the program of v0.755 made on 2026-12-26 (TASK-1639),
`wire-and-its-path`, which the program of v0.791 made on 2026-12-26 (commit `69d0d2db`),
`saved-views`, which the program of commit `93e3368b` made on 2026-12-26 (TASK-0695),
`program-of-a-motion`, which the program of TASK-1700 made on 2026-12-26, and
`hardware`, which the program of TASK-1737 made on 2026-12-27, and `named-sizes`, which the program of TASK-1739 made on 2026-12-27, `looks`, which the program of TASK-1734 made on 2026-12-27, and `fastening`, which the program of TASK-1743 made on 2026-12-27. `Design.Tests/Persistence/OldProjectTests.cs` opens a copy of each project and compares the design.

| Project | Content |
|---|---|
| `bookcase` | The 19 bodies of the first bookcase. |
| `lamp` | The support of the lamp, with its cuts and unions. |
| `bookcase-modules` | Three modules by connectors, with holes, a screw, requirements and patterns. |
| `shapes` | Each solid shape, a new size, a turn, holes, an STL mesh, a removed body, an undo and a redo. |
| `sketches-and-sheets` | Sketches with constraints and references, extrudes, a datum, an image, and a sheet with a section. |
| `assembly-of-bodies` | Each kind of joint, instances, the three patterns, groups, contacts and screws. |
| `undo-and-faults` | An undo and a redo of each kind of record and of a group of commands; a body, a datum, a reference and a dimension that are lost. |
| `part-references` | An assembly of two part references, with an undo and a redo. |
| `machine-and-electrics` | A lid with its catch, a motor, a spring, a transmission, a motion, the floor, a contact shape, a mirror, a fit, two electric parts, their connections, the order of the pins and the electric conditions. |
| `lid-and-its-question` | A box and its lid with a catch, a slider, a material, and the saved question of the catch. |
| `wire-and-its-path` | Two wires between two electric parts on one drawn path: a step that moves its body, a turned body, a typed radius and a typed slack. |
| `saved-views` | Three saved views: one with a lens that changes, one with no perspective, and one that goes away. |
| `program-of-a-motion` | A motion that waits for a component and switches it, the conditions of the test with one change, and two kept runs, of which one goes away. |
| `hardware` | A nut that changed, a screw, a washer with an undo and a redo, an insert that goes away, their sheets, and a bought body. |
| `named-sizes` | Four named sizes and four formulas on two boxes: one size goes and its formula stays, a removed body with an undo, a new name, and one box that does not follow. |
| `looks` | Two boxes: one with a colour and a pattern, and one with a colour whose last change is undone. |
| `fastening` | A screw with its three holes as one fixing, an undo and a redo, and the change to a larger size. |

The eight files of v0.622 hold each command of v0.622. `OldProjectTests` fails when no file holds one kind of record. The STL file of `shapes` is `testdata/stl/bracket.stl`.

Rules:

1. Never change a file here to make the test pass. A changed design is a decision of the owner (`CLAUDE.md`, section "Stop and ask").
2. To add a project of another version, use the program of that version. The head of `OldProjectContent.cs` gives the steps.
3. A project that its own version did not open has the stored design `{"KnownFailure": "<start of the message>"}`, with the
   code and the step. The test fails when the project opens again.

The setting `ENGINE_OLD_PROJECTS` names one more folder with the same form, for copies of private projects. Their images and meshes are in
its folder `assets`. Nothing of that folder goes into the repository.
