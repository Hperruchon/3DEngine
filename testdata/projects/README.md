# Projects of older versions

These files are for a test. Each file `.3de` is a project that the program of v0.622 wrote on 2026-12-25 (commit `d617d28f`). The file `.json` beside it is the design
that v0.622 read from it. `Engine.Tests/Persistence/OldProjectTests.cs` opens a copy of each project and compares the design.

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

The eight files hold each command of v0.622. The STL file of `shapes` is `testdata/stl/bracket.stl`.

Rules:

1. Never change a file here to make the test pass. A changed design is a decision of the owner (`CLAUDE.md`, section "Stop and ask").
2. To add a project of another version, use the program of that version. The head of `OldProjectContent.cs` gives the steps.
3. A project that its own version did not open has the stored design `{"KnownFailure": "<start of the message>"}`, with the
   code and the step. The test fails when the project opens again.

The setting `ENGINE_OLD_PROJECTS` names one more folder with the same form, for copies of private projects. Their images and meshes are in
its folder `assets`. Nothing of that folder goes into the repository.
