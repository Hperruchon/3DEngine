# Repo map

One page that says where things live. Each row gives a path and one line of purpose. This page
**points**; it does not explain. For *why*, read the relevant ADR. For *what exists today*, read
[CURRENT-STATE.md](CURRENT-STATE.md). For *your position and the rules*, read
[CLAUDE.md](../CLAUDE.md). `Design.Tests/Governance/DocumentPathGateTests.cs` fails when a path on
this page does not exist. `Design.Tests/Governance/UnusedGateTests.cs` fails when a document has no row here.

The canonical boundary diagram is the section "Authority diagram" in [CLAUDE.md](../CLAUDE.md).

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

The commit `19c18f5a` (v0.846) holds what TASK-1708 removed: the ledger from v0.682 to v0.835, the closed tasks of these entries, seven
codebase reviews and the run sheet r45 of the folder `docs/guides/`. The same commands open them.

The commit `be2cb798` (v0.712) holds five documents that left with ADR-0614: the roadmap, the French plan of the run, the review of the
plan, the table of the old numbers of the charter and the run sheet of the STL demonstration. Each file is
`git show be2cb798:<path>`, for example `git show be2cb798:docs/roadmap.md`.

The commit `794175c9` (v0.757) is the last one that holds the old window, the files of the class `WindowUi`, and the eleven decisions that governed
only it. They left with TASK-0683: ADR-0084, 0087, 0088, 0093, 0095, 0097, 0099, 0117, 0131, 0175 and 0178.

## The folders

| Path | Purpose |
|---|---|
| `Design.Contracts/` | The record and wire types of the design truth. A change of its public shape needs an ADR. |
| `Design.Core/` | The design-truth kernel: the bus, the commands, the queries, the replay. |
| `Design.Geometry.Manifold/` | The native geometry backend. |
| `Design.Kernel/` | The owned kernel of identity (ADR-0057). |
| `Design.Values/` | The values, units and verdicts of the calculation blocks, and the data sheets of the app. |
| `Design.Electric/` | The calculation of electricity (ADR-0400). |
| `Design.Mechanics/` | Our own calculation of motion and strength (ADR-0801). |
| `Design.Making/` | How a part is made: the gap between made parts, a surface in the air (ADR-0613), and the place of a part on the plate of its printer (ADR-0615). |
| `Design.Cli/` | The embedded host with the verbs `apply` and `query`. |
| `Design.Api.Http/` | The HTTP and WebSocket surface, as a library. |
| `Design.Api.Http.Server/` | The program `design-api-http`. |
| `Design.Tests/` | The unit tests, the gates, the scenarios and the folders of expected answers. |
| `Client.Core/`, `Client.Core/Documentation/Architecture.md` | The render-side scene kernel. |
| `Client.Vulkan/` | The Vulkan layer and the shaders. |
| `Client.App/` | The application of a host that draws. |
| `Client.Desktop/`, `Client.Desktop/Documentation/Architecture.md`, `Client.Desktop/Documentation/Running.md` | The desktop host: what belongs in it, and how to start it. |
| `Client.Android/` | The Android program. |
| `Client.Core.Tests/`, `Client.App.Tests/`, `Client.OpenCv.Tests/` | The tests of the render side, of the picture and of the vision library. |
| `CLAUDE.md`, `README.md`, `THIRD-PARTY-NOTICES.md` | The rules of a session; the first page of the repository; the third-party components. |
| `docs/CHARTER.md`, `docs/limits.md`, `docs/templates.md`, `docs/glossary.md`, `docs/register.md`, `docs/diagnostics.md` | The promises; what the app does not do; the forms and the gates; the terms; the open problems; the codes. |
| `docs/CURRENT-STATE.md` | The ledger: what is built. The authority for "does X exist". |
| `docs/INDEX.md` | This map. |
| `docs/android-test-sheet.md` | The test of the owner on the phone. |
| `docs/fr/` | In French, for the owner: the charter (it wins if the English text differs), the present stage, the choices, what the app can do, and the page of each stop with its pictures (`docs/fr/arret-boites-1.md`, `docs/fr/arret-machines-1.md`). |
| `docs/design/` | The plan: `docs/design/README.md` says what to read; `docs/design/order.md` is the order of the rows. |
| `docs/guides/` | The guides for an agent on the HTTP surface and for the runs of the owner. |
| `docs/adr/` | The decisions, the *why*. Start at [adr/README.md](adr/README.md). |
| `docs/reviews/`, `.ignore` | The last codebase review. `.ignore` hides it and the tasks from a search. |
| `docs/images/` | The pictures of `README.md`. |
| `tasks/` | The tasks since the last review, and the older ones that an open row names. |
| `scripts/` | The commands of the first demonstration over HTTP. |
| `.github/`, `.github/PULL_REQUEST_TEMPLATE.md` | The pipeline, the pull request form and the owners. |
| `eng/`, `eng/manifold-native/README.md` | The tools: quick check, write-set check, lanes, judges, native packages, phone scripts. |
| `testdata/`, `testdata/projects/README.md` | The old projects that the tests open. |
| `nuget/` | The local package feed of the native payloads. |
