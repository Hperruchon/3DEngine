# Templates

**Status: Accepted** — 2026-09-20, TASK-0015. Reorganized 2026-09-26, TASK-0039.

This document holds the forms to fill in, the code conventions, the gate table and the rule for
rules. `CLAUDE.md` gives your position. `docs/register.md` gives the rules for deferred items.

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section
"Language".

Front matter exists so that a gate can read it. Each item that a check must read is a field. Each
item that a person must read is text. If you cannot write a rule as a field, the rule is a
convention.

---

## 1 Architecture Decision Record (ADR)

This form has four sections and two fields. The form is short by design. Ask this question: will
you write ADR number 15 at 22:40 on a Tuesday?

```markdown
---
id: 0015
title: <a short noun phrase. Do not use a sentence.>
status: Proposed
topic: <one or two words, for the index>
date: YYYY-MM-DD
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Contracts/Geometry/**
enforced-by: UNENFORCED (accepted risk)
notes: <optional. One line that the index reader needs.>
---

# ADR-0015 — <title>

## Context

<Give the conditions that make this a decision and not a preference. Give the constraint that
removes the obvious alternative. A weak context makes the record useless in two years. The text
"we need a scalable solution" is a weak context.>

## Decision

We use <...>.

## Consequences

**Good:** <what the project gets>
**Bad:** <what the project pays. An ADR with no cost is an ADR that nobody examined.>
**Next:** <the register entries and the tasks that this decision creates>

## History

- YYYY-MM-DD · TASK-nnnn · <the change, in one sentence>
```

### Field rules

| Field | Rule |
|---|---|
| `status` | Use one value: `Proposed`, `Accepted`, `Amended`, `Superseded`, `Withdrawn` or `Rejected`. `Amended` means that a later ADR gives the reason for a change, and this record holds the current decision. `Superseded` means that a later ADR replaces this one; this record does not apply. Do not write the number in the status. The fields `amended-by` and `superseded-by` give the number. `Withdrawn` means that the author changed the proposal, or that the owner took back an accepted record that no later record replaces. `Rejected` means that the project examined the proposal and refused it. |
| `amends` and `amended-by` | These fields are reciprocal. A record with `amended-by` set must carry the status `Amended`. |
| `supersedes` and `superseded-by` | These fields are reciprocal. If ADR-0011 supersedes ADR-0004, then ADR-0004 must give ADR-0011 in `superseded-by`. The gate fails if one field is absent. |
| `affects` | Give path patterns. `TaskGovernanceGateTests` compares these patterns with the write set of each open task. The result is the list of ADRs that the agent must read. Give the narrowest pattern that holds the decision. |
| `enforced-by` | Give a test name, or the text `UNENFORCED` with a reason. The gate fails if the quantity of unenforced ADRs increases. The gate counts a record in force only. `AdrEnforcementExistsGateTests` fails when the file is absent. While a Ready task creates the file, write `path (TASK-nnnn creates it)`. |

### An ADR agrees with the code

An accepted ADR describes the decision in force. Its text agrees with the code. An accepted ADR that
a Ready task implements is the one exception, until that task closes.

1. When a task changes a decision, the same task changes the ADR text. It adds one line to the
   section "History": the date, the task, and the change in one sentence. Git holds each old text.
2. The owner accepts each change to a section "Decision", as the owner accepts an ADR. A change to
   "Context", "Consequences", "History" or the front matter needs no acceptance. `docs/CHARTER.md`,
   section "How to decide", rule 2, gives the one exception: information that is only added to the
   saved files. `CLAUDE.md`, section "Stop and ask", gives its conditions. For the time of the run of
   `docs/design/order.md`, ADR-0289 gives a second exception: another agent accepts a new or changed decision that
   breaks no promise of the charter, opens each old project with the same design and adds no external component.
3. Write a separate ADR when a decision is new, or when the change needs its own context. It then
   supersedes the old record, or it amends the old record and the old text changes in the same
   commit. "Amended" means: the amending ADR holds the why, and the base ADR holds the current what.
4. An ADR that no decision needs is deleted, and its row leaves the index. Correct the amendment fields and the field
   `supersedes` of the other records. Add the number to the line "Removed numbers" of `docs/adr/README.md`, so that it is never
   used again. Git keeps the text (ADR-0293).

A change to the public shape of `Design.Contracts/**` needs an ADR in the same commit. The judge
`eng/write-set-check` fails a commit that changes `Design.Contracts/**` with no change under
`docs/adr/` (TASK-0057). Before you propose a decision, search the rejected ones and the closed register entries, also in the
old documents (`docs/INDEX.md`). Do not propose a decision that the project refused.

---

## 2 Task

```markdown
---
id: 0014
title: <what the task delivers. Do not give the activity.>
status: Ready
phase: P0.3
opened: YYYY-MM-DD
depends-on: [0013]
governed-by: [0006, 0013]
writes:
  create:
    - Design.Core/Hosting/HandlerCatalog.cs
  modify:
    - Design.Cli/Cli.cs
    - Design.Api.Http/Endpoints/CommandsEndpoint.cs
  forbid:
    - Design.Contracts/**
---

# TASK-0014 — <title>

## Context
<Give the reason for this task now. Give the ADR or the register entry that caused it.>

## Goal
<Use one sentence. If you need two sentences, make two tasks.>

## Scope (in)
## Scope (out)
<The list "out" is important. It stops an agent that makes the change larger.>

## Acceptance criteria
- [ ] <a condition that a person can observe and check>

## Notes for the implementer
```

### Field rules

| Field | Rule |
|---|---|
| `status` | Use one value: `Ready`, `Active`, `Done` or `Deferred`. The task file is the authority for the question "did this phase ship". |
| `depends-on` | Give task identifiers. `TaskGovernanceGateTests` fails when an identifier of an open task names no task. Do not name a task that left the repository: it is Done. A session takes the first Ready task in roadmap order whose dependencies are Done. |
| `governed-by` | Give ADR identifiers. This list must equal the set of ADRs in force whose `affects` patterns intersect `writes`. `TaskGovernanceGateTests` verifies it for a Ready or Active task. Therefore an absent ADR causes an error and not an assumption. |
| `writes` | This field is the write set. The judge `eng/write-set-check` reads it for each commit, and the pipeline builds that judge from `main`, so a branch cannot change its own judge (TASK-0053). The judge fails if a changed path is outside the set. `Design.Tests/Governance/WriteSetGateTests.cs` checks the form of each write set. A gate file must be named exactly; a pattern does not permit it. A gate file is a file under `Design.Tests/Governance/`, under `Design.Tests/Diagnostics/` or under `eng/write-set-check/`, a file with a name that ends in `GateTests.cs`, the project file of each test project (TASK-0097), an input of a build (`global.json`, a NuGet configuration, a file under `nuget/`, a `Directory.Build`, `Directory.Packages` or `Directory.Solution` file, a solution file, a file `*.sln.targets` or a `.user` file), `eng/write-set-cutoff.txt`, `eng/count-tests.js`, `eng/test-floor.txt`, `eng/compare-determinism.js` and `eng/android/smoke-emulator.sh` (TASK-0512), a file under `eng/repo-gates/`, or a workflow. |
| `forbid` | Give the paths that this task must not touch. This field is inexpensive, and it stops the most frequent increase of scope. A forbid binds the task that declares it. |

Before you start two agents, compare their `writes` fields. If the sets intersect, do not start the
agents together.

### The write-set check before a commit

```bash
dotnet run --project eng/write-set-check -- --staged --task TASK-0014 &&
  dotnet test Design.Tests/Design.Tests.csproj --no-build --filter 'FullyQualifiedName~Governance'
```

### To close a task

Add this block:

```markdown
## Outcome
Status: Done · commit <hash> · v0.nn

## Method
Mechanical: <the work that needed no decision>
Judgement:  <the work that needed a decision, and the decision>
Weakest:    <the part that is most probably incorrect, and the test that shows it>
Self-review: <who reviewed the diff of the task before the merge, how, and what the review changed>
```

This block has high value. It tells the reader where to look. It costs one minute. It is difficult
to write incorrectly. It is necessary for each change that an agent made.

**The self-review (the owner, 2026-12-04, Q1 A, TASK-0509).** Before the merge, the task reviews its own diff
one time, for example with a review agent that did not write the change. The task corrects each real finding in
the same branch. A finding that the task does not correct goes into the line "Self-review" with its reason.
`CodebaseReviewGateTests` fails for a task that a ledger heading names, when its block "Method" has no line "Self-review:".

---

## 3 Commit message

```
<area>: <one line in the imperative. Use a maximum of 72 characters.>

<Give the reason. The change itself gives the actions. Use two or three lines.>

TASK-0014 · ADR-0013
```

Put one topic in one commit. A refactor and a change of behaviour must not share a commit.

The trailer line of the message, of the form `TASK-nnnn` or `TASK-nnnn · ADR-nnnn`, names the task
that governs the commit. The commit also changes the file of that task, with one line under
"Progress" at least, so that a closed task cannot lend its permits to a later commit. A task that is
`Done` before the commit and after it governs nothing: to correct the work of a closed task, set its
status to `Active` in the commit that changes the work, and to `Done` again when the correction is
complete. The gate reads the task file at the commit, and not at the tip of the branch (TASK-0047).
The write-set gate reads it. If the message names no task, the one task file that the commit
touches governs it. A commit that touches several task files and names none fails.

---

## 4 Code conventions

These conventions make a search cheap. Each one is convention only, except where a gate is named.

**One command in one file.** One command and one query in one file each, with the handler in a
sibling file:

```
Design.Core/Commands/CreateBoxCommand.cs         record CreateBoxCommand : Command
Design.Core/Commands/CreateBoxCommandHandler.cs  class  CreateBoxCommandHandler : ICommandHandler
Design.Core/Queries/GetBoundingBoxQuery.cs        record GetBoundingBoxQuery : Query
Design.Core/Queries/GetBoundingBoxQueryHandler.cs class  GetBoundingBoxQueryHandler : IQueryHandler
```

The wire name is the `Name` property on the record. It is a PascalCase string, for example
`"CreateBox"`, and it matches the prefix of the type. The version is the integer `SchemaVersion`,
not the type name. Commands live under `Design.Core/Commands/`, queries under `Design.Core/Queries/`
and backends under `Design.Core/Geometry/`. `SchemaEndpointGateTests` fails when a registered
command has no schema entry.

**Type suffixes.** Match them when you add a peer.

| Suffix | Role | Example |
|---|---|---|
| `*Command`, `*Query` | A triad message. A `record` that extends `Command` or `Query`. | `CreateBoxCommand` |
| `*CommandHandler`, `*QueryHandler` | The handler. A `class` that implements `I*Handler`. | `GetBoundingBoxQueryHandler` |
| `I*Ops`, `IGeometry*` | A negotiated geometry capability interface. | `IMeshOps`, `IGeometryQuery` |
| `*Bus`, `*Registry`, `*Sink`, `*Cache` | `Design.Core` infrastructure. | `CommandBus`, `IdempotencyCache` |
| `*Endpoint` | An `Design.Api.Http` route handler. | `SchemaEventsEndpoint` |
| `*GateTests` | A test class that enforces a rule. | `WriteSetGateTests` |

A contract record is `sealed` by default. Only `Document` is a mutable `class`.

**Event kinds.** A domain event kind is `<noun>.<verb-past>`, lowercase, with a dot: `command.applied`,
`body.created`, `document.saved`. The list lives in `Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs`.
A control frame is not a domain event and does not follow the grammar: `heartbeat`,
`subscription.resume`, `subscription.reset`. A new event kind is a contract change and needs an ADR.

**Cite the ADR at the decision point.** A file, and a decision inside it, cites the ADR and the
section that constrains it, in the form of the adjacent code:

```csharp
// Per ADR-0012 §4: handle is deterministic from CommandId. Replay against
// a fresh backend produces identical state.
```

A search for `ADR-0012` then finds each site that the record binds.

**Diagnostic codes.** `docs/diagnostics.md` gives the grammar and the registry.

---

## 5 What each gate reads

A gate is a test class whose name ends in `GateTests`. `DocumentPathGateTests` fails when a gate
class has no row here. Each class comment gives the rule that the class enforces and the incident
that made it necessary.

Each gate class here reads only files of the repository, except `DispatchSurfaceGateTests`,
`SchemaEndpointGateTests`, `ReplayDeterminismGateTests` and `DocumentWriteGateTests`, which run engine code. The program
`eng/repo-gates` runs each class that reads only files, from a build of `main`. `Design.Tests` also runs
each class as a test, but the run of the program decides (TASK-0064). `BuiltAssemblyReferenceTests` holds
the rule of `DependencyDirectionGateTests` for the built assemblies: it reads the metadata of each `Design.*`
assembly of the test run, so it is a test only (T136, TASK-0192).

| Gate | It reads | It fails when |
|---|---|---|
| `AdrGateTests` | the ADR front matter in `docs/adr/`, the index, the line "Removed numbers" of the index, and the `create:` list of each task that is not Done | a field is absent, a status is outside the set, a supersession or an amendment is not reciprocal or names a number that is not in `docs/adr/`, the index disagrees, a removed number has a file or a row or a plan, a record is withdrawn or superseded, the count of unenforced ADRs grows, or a task that is not Done plans an ADR file whose number another file or another plan has with another name (R-0052, TASK-0187) |
| `ProjectNamesGateTests` | the path and the text of each tracked file, except the places that its lists name | a file holds an old name of a project or a type of ADR-0294, or a type has a name that ends with Helper, Manager, Utils, Common or Misc |
| `RegistryNamesGateTests` | the names of the handlers in `HandlerCatalog.cs`, the codes in `DiagnosticCodes.cs` and `docs/design/registry.md` | a command, a query or a code that did not exist at the commit `d617d28f` is not in the register in backticks, or is only in its section 17 or in a line that starts with "Dropped" (ADR-0295 item 6) |
| `ShapeStepGateTests` | The C# files of the projects and of `eng/`: a question for the type of a step outside `Design.Core/ShapeSteps/`; each part of `ShapeStep`; the lines of `ShapeStepList` and each handler that makes a body (ADR-0602). |
| `AdrEnforcementExistsGateTests` | `enforced-by` of each ADR in force | the file is absent and no Ready task creates it |
| `TaskGovernanceGateTests` | `status`, `governed-by`, `depends-on` and `writes` of each task | a status is outside the set, an identifier differs from the file name, `governed-by` differs from the intersection rule on an open task, or `depends-on` of an open task names no task |
| `AffectsCitationGateTests` | each code file outside `docs/`, `tasks/`, `.claude/` and the test projects, as text (also each shader and each PowerShell file), and the `affects` field of each ADR | a file cites ADR-0082 or a later ADR in a comment, and the `affects` field of that ADR does not match the file, or no ADR has that number (T167, TASK-0263; T171, TASK-0272) |
| `WriteSetGateTests` | the `writes` block of each task and the cut-off file | a task forbids what it writes, a path has a backslash, a Done task names a file that is absent, the cut-off moved, or a task has no front matter |
| `eng/write-set-check` (a program, not a test; `WriteSetJudgeTests` and `WriteSetRangeTests` test it) | each commit, its changed paths, its governing task at the commit, and the text of each changed test file | a changed path is outside the write set of the governing task, a gate file is not named exactly, the named task is not changed, the task is Done before and after the commit, a commit has no parent, a merge differs from the automatic merge of its parents, with no detection of renames, in a file that its task does not permit, a contract change has no ADR in the same commit, or a test file holds one of four calls that can redirect a gate |
| `eng/repo-gates` (a program, not a test) | the gate files of its own build, and the checkout that `--root` gives | a check of a gate class fails, a check has a form that the program cannot run, is skipped or is `async void`, an async method or lambda of the build returns void, or the build holds no check |
| `DependencyDirectionGateTests` | each project file and each file that MSBuild reads for it (the `.user` file, each Directory file, each import), read as XML with no regard to the case of a name, as MSBuild reads it | a reference breaks the authority diagram, a project is in no class, the judge of the write set references a project, a binding has two pins, an import does not name one file that exists, an `Include` holds a property or an item list, a project reference holds a wildcard, a `Reference` item exists, a property imports a file or moves the Directory files or `obj/`, an SDK is not one of the two of the repository, or a file in `obj/` that NuGet did not write is a file that MSBuild imports; and, for a project that the phone reaches, a form silences CA1416 (a `SupportedPlatform` that is absent, removed or under a Condition, CA1416 in a property, a pragma or an analyzer file, a `#pragma warning disable` with no code, the severity of a category or of each rule in an analyzer file, a line of its code that names CA1416), or the project does not set `TreatWarningsAsErrors` to true, sets it under a Condition or to another value, or sets `CodeAnalysisTreatWarningsAsErrors`, an `AnalysisMode` or an `AnalysisLevel` (T162, T165, T166, T169, T170) |
| `DeterminismCallGateTests` | each source in the log path, compiled with Roslyn and with no build, each file that MSBuild reads for the log path, and each project file | a name of the forbidden list binds to a method or a property of the framework, or does not bind, a member of the framework whose name ends in `Native`, an intrinsic of one platform, reflection other than a name, or a native import outside the Manifold binding is used, a preprocessor condition hides code, `System.Math` is imported statically, a file adds a `Compile` or `Analyzer` item to the log path, or a 32-bit runtime identifier exists |
| `UiLibraryGateTests` | each C# file and each project file of each project, and the files `Directory.*` at the root, as text | a file outside `Client.App/Ui/` and `Client.App/Window/` names the namespace `ImGuiNET`, or a project other than `Client.App/Client.App.csproj` pins the package ImGui.NET (ADR-0027, ADR-0802) |
| `WindowPiecesGateTests` | each source of `Client.App`, bound with the compiler and with no build; the names of the files of `Client.App.Tests`; `Design.Tests/Governance/window-old-files.txt` | a file of the class `WindowUi` is new, is longer than the list says or has a new member; a file is shorter and the list does not say it; the old window has more lines than on the first day; `Client.App/Ui/` has a new file; a file of `Client.App/Window/` does not hold one class with its name, has no test, or uses another piece, the frame or `WindowUi`; `WindowAction.cs` holds a state (ADR-0802, TASK-1604) |
| `WindowTextGateTests` | each source of `Client.App`, bound with the compiler and with no build; `Client.App/Texts/*.json`; the calls of `WindowTexts.Get` in the three client programs; `Design.Tests/Governance/window-text-known-places.txt` | a call of Dear ImGui draws a literal text that the list does not name, or a piece of `Client.App/Window/` draws one; the list has a new line or a line whose place is gone; a file gives the library another name; a key has no text in a language, no code uses a key, a key is not a constant of the source, or the keys are not in alphabetical order (ADR-0800, TASK-1603) |
| `TestAttributeGateTests` | each source that MSBuild compiles into `Design.Tests`, `Client.Core.Tests` and `Client.App.Tests`, parsed with Roslyn, and each MSBuild file of each one (the project file, its `.user` file and each `Directory.Build` file above it), read as XML | a type, a nested type, a delegate or an alias has a name that a test finds through `Xunit` (such as `FactAttribute` or `Assert`), a namespace is named `Xunit`, a source extends the runner of xUnit, or a project file imports a name of xUnit other than the namespace `Xunit`, aliases a name of xUnit, adds a `Compile` item, imports a file, or sets a property that moves the output folders or changes the default items (TASK-0105) |
| `UnusedGateTests` | each C# source, bound with the compiler and with no build; `Design.Tests/Governance/unused-known-cases.txt`; the rows of the plan and `docs/design/lane/done.json`; each document and `docs/INDEX.md` | no program uses a type, a method, a property or a field, and the list of the known cases does not name it; nobody uses an item of a test project or of `eng/`; the list has a new name with no open row, a name that a program uses, a name that is gone, a name that not even a test uses, or a row that is Done; or a document has no row in the index (ADR-0292, TASK-0648) |
| `KeptBooleanCollectionGateTests` | each source of `Design.Tests`, parsed with Roslyn | the innermost type whose code names `BooleansOnThisThread`, `BooleansKept`, `IsBooleanKept`, `BooleanLimit` or `ForksOpen` declares no test or has no `[Collection("kept booleans")]` (a nested test class and a helper type included, TASK-0461), or `Design.Tests` does not define that collection one time with parallel runs off (run 45021528072, TASK-0457) |
| `RegisterGateTests` | the open entries of `docs/register.md` | a `due` date passed, a second extension exists, the count is above 15, a class or a date is invalid, or the parser found fewer entries than the section holds |
| `MarkerGateTests` | each C# source of each project outside `Design.Tests/Governance/`, each tracked text file outside `docs/`, `tasks/` and `Design.Tests/Governance/` that is not a Markdown document (the configuration, each workflow, script, shader and MSBuild file, the solution and the lists of `eng/`; TASK-0451, TASK-0461), and the register | a marker word has no register identifier, or names one that is not an open or an accepted entry of the register |
| `DiagnosticsRegistryGateTests` | each `Design.*` source and `docs/diagnostics.md` | a code in the source is absent from the registry |
| `DiagnosticsReserveGateTests` | the reserved table of `docs/diagnostics.md` | more than one code is reserved, or a reserved code has no reason |
| `NativePackageGateTests` | `THIRD-PARTY-NOTICES.md` and the native package | a checksum differs, or a binary has no checksum |
| `ObjectiveReferenceGateTests` | `docs/charter-numbers.md`, `docs/CHARTER.md`, `docs/fr/charte.md`, each document, and the list "Next" of `docs/roadmap.md` | the table does not give a new place and a state ("Kept", or "Changed" or "Left" with a date) to each old objective from 1 to 21 and each old anti-objective from 1 to 16, one of the two texts of the charter does not hold ten promises in order (TASK-0638), a citation (also in the plural, as "Objectives 9 and 11") names an objective or a promise that does not exist, or a line of the list "Next" cites no promise and no objective and does not say "Track 0" (TASK-0534) |
| `ShippedGateTests` | the tables of phases and the section "Shipped" of `docs/roadmap.md`, and the `status` and `phase` of each task | a row says "Done at", or a Done task names it as its phase, and no line of "Shipped" names it; or a line of "Shipped" has no label "- <row> — " (TASK-0535) |
| `CodebaseReviewGateTests` | `docs/reviews/*-codebase-review.md`, the ledger and the task files | a field, a measure or the value of a measure is absent (TASK-0451), a finding of the previous review has no state, the previous review has a later date or a ledger version that is not lower, a declared ledger version has no entry in the ledger, more than fifteen product milestones follow the last review (TASK-0509), or the block "Method" of a task that a ledger heading names has no line "Self-review:" |
| `DocumentPathGateTests` | `docs/INDEX.md` and this table | a path does not exist, or a gate class has no row |
| `DispatchSurfaceGateTests` | each source of each host of the classes of `DependencyDirectionGateTests` (each headless client, the surface library and each host that draws; TASK-0451) and `HandlerCatalog` | a host names a command or a query |
| `DocumentWriteGateTests` | each source of the `Design.*` projects other than the tests, compiled with Roslyn and with no build; the members of the Document and the friend assemblies of `Design.Contracts`, by reflection; and the result of each query of `HandlerCatalog` on a scene | a file other than `Design.Core/CommandBus.cs` calls a write method of the Document, the Document has a public write member, `Design.Contracts` gives its internals to a third assembly, or a query changes the version, the log, the events, a record or the geometry of the Document (ADR-0008 rule 5, TASK-0512) |
| `SupportedPlatformsGateTests` | the section "The platforms" of `docs/limits.md`, the section "Determinism rules" of `CLAUDE.md`, the runtime identifiers of `build-manifold-native.yml`, the runners of the job "Gate" of `ci.yml`, and the runners of `eng/compare-determinism.js` | the lists of the supported platforms differ, a supported platform has no native build or no proof, the pipeline proves a platform that is not supported, or the native build adds a platform other than android-x64 (ADR-0208, TASK-0512) |
| `SchemaEndpointGateTests` | the `/schema` endpoints and the handlers | the output differs from the declaration, or an endpoint names a command |
| `ReplayDeterminismGateTests` | the fixture | the replay result differs, except for the timestamp and the document identifier |

`.github/workflows/ci.yml` runs five jobs. `determinism` compares the hashes of the runners, `android-apk` builds the program
of the phone, and `android-emulator` starts it. `gate` builds, tests and runs two smoke tests on Windows,
Linux and macOS. It fails when a test project executes another count than its exact count in `eng/test-floor.txt`, or when the results hold a file for an unknown assembly or two files for one project (TASK-0073, TASK-0078). `write-set-gate` builds the judge `eng/write-set-check` from `main`. On `main` it
judges each commit of the push, and on a branch each commit after the merge base with `main`. It
judges a merge on each file where it differs from the automatic merge of its parents
(`git merge-tree`), and on each file with a conflict (TASK-0066). It fails a
commit with no parent and a merge of unrelated history. The judge also fails a commit that changes
`Design.Contracts/**` with no change under `docs/adr/` (TASK-0057; until then the job `contract-gate`
checked that rule on a range of commits).

`.github/workflows/rerun-lost-runner.yml` runs after each run of `ci.yml`. When the first attempt of a
run failed only because GitHub gave a job no runner, or because a known fault of the GitHub service failed an
upload or a download of an artifact (TASK-0435), `eng/lost-runner.js` starts one re-run of the failed
jobs; each other failed step or a second attempt stays red. Its log names each run and its attempt for the ledger
(ADR-0173, TASK-0417). `LostRunnerTests` checks the choice with five saved runs.

`QuickCheckTests` runs `eng/quick-check/quick-check.js` with `--plan` (ADR-0290, TASK-0643). It fails when a change does not run the
tests of a project that uses the changed project, when a file that no rule knows leaves a test out, when `slow-tests.txt` names a
test or a path that does not exist, or when a part that fails or runs no test gives a pass.

`JudgeToolTests` runs `eng/judges/cases/get-and-check.js` with a small file and a server of its own (ADR-0600, TASK-1200). It fails when
a file with another size, checksum, signature or version is accepted, when a file of a judge goes into a repository, when an absent
judge counts as a pass, or when a pin differs from the three programs that the owner permitted. No test starts a real judge.

`LaneToolTests` runs `eng/lane/lane.js` with its own folder of locks and its own time
(ADR-0289, TASK-0640). It fails when two sessions can hold one lane or work in one folder, when a row starts before its needs are merged, before the visit of the owner at the stop
row that it needs, or while another lane holds its shared files, when two lanes of one list take one row, when the scheduled task gets a lane that is
alive or that waits with no free row, when two worktrees of one clone do not see the same locks and the same main, or when `docs/design/order.md` is not the output of its data.

The job `write-set-gate` then runs `eng/repo-gates` from the same checkout of `main` on the judged
checkout (TASK-0064). When the judged commits change a source of that program, the job builds the
program from the judged commit instead. Such a source is a gate file, which its task must name exactly;
the judge of `main` gives the answer with `--gate-sources`, from `Judge.IsGateProgramSource`. Each
build of a program of `main` runs in `$RUNNER_TEMP` and not in the judged checkout, because the
`dotnet` command reads `global.json` of the current folder to choose the SDK (TASK-0066).
Before a commit, run the judge and the program on the local checkout:

```bash
dotnet run --project eng/write-set-check -- --staged --task TASK-nnnn &&
  dotnet run --project eng/repo-gates -- --root .
```

---

## 6 The rule for rules

1. A rule is born from one of two sources: a promise of the charter or a limit of `docs/limits.md`, or a
   register entry that closed with the exit "decided". The rule names its source.
2. A rule has one of three forms: a gate, a form field that a gate reads, or one line of text.
3. A text rule that an agent broke two times becomes a gate, or the rule is deleted.
4. Each rule has one home. A second file points at the home in one line. It does not repeat the
   rule.
5. Each codebase review repeats three measures: the lines in the rule files, the sentences with "must" and the sentences with "do not".
   The rule files are `CLAUDE.md`, `docs/CHARTER.md`, `docs/templates.md`, `docs/INDEX.md`, `docs/glossary.md`, `docs/register.md`,
   `docs/diagnostics.md`, `docs/roadmap.md`, `docs/adr/README.md` and `.github/PULL_REQUEST_TEMPLATE.md`. The method is `wc -l` for
   the lines, `grep -o -w -i must <file> | wc -l`, and `grep -o -i -E '\bdo not\b' <file> | wc -l`. The cleaning of TASK-0653 made
   these files much shorter, so compare a new value only with a value after that task. So growth is visible. `CodebaseReviewGateTests` requires the three rows in each review after
   TASK-0098 (the owner, 2026-10-28). The inventory of the rules is a separate review when the owner asks for it.

---

## 7 Codebase review

A codebase review describes the code at one commit. Each review is one file in `docs/reviews/`, with
the name `YYYY-MM-DD-codebase-review.md`. A second review on one day adds a suffix of lower-case
letters or digits after the date, for example `YYYY-MM-DD-b-codebase-review.md` (TASK-0073). Do not change an earlier review to agree with the code. Write
the next one. `Design.Tests/Governance/CodebaseReviewGateTests.cs` reads this form.

**When.** A review is due when more than fifteen product milestones follow the ledger version that the last
review examined, or when the owner asks for one (the owner, 2026-12-04, Q1 A, TASK-0509). Until TASK-0509 the
limit was four product milestones or twelve ledger entries of any kind (the owner, 2026-10-27, TASK-0083): in
2026-11 that rule gave 40 reviews, and the last 12 of them found 2 high findings. A product
milestone is a ledger entry whose task has a phase of track R, K, P or V, for example R7, K0, P8a or V1; a
phase of track 0 (P0.nn) and a governance entry do not count. The gate counts an entry as a product milestone
when the row of a product phase in `docs/roadmap.md` names its task, and the task file must give the phase of
that row (TASK-0098). It also counts an entry whose heading names a product phase, and the heading must give the
phase of the task file (TASK-0107). Each ledger version is greater than the one before it, and each heading after the last
review names one task. An entry with no task is not a product milestone. The gate counts ledger entries in
`docs/CURRENT-STATE.md`, not days, because the time of the owner is irregular (old objective 12).

**The order of the findings.** A critical or high finding goes into a task that comes before the next product
phase. A medium or low finding gets no task of its own (the owner, 2026-12-04, Q1 A). It stays open in its review
file, and the section "Findings of the previous review" of the next review lists it with its state. A task that
changes the file of an open finding corrects it and says so in its ledger entry. The review asks no question about this order. The answers of the owner to the questions of a review go into the first commit of the next task, not
into a separate ledger entry.

```markdown
---
date: YYYY-MM-DD
commit: <the hash of the commit that the review examines>
ledger: v0.nn
previous: <the file name of the previous review, or none when it left the repository>
---

# Codebase review — YYYY-MM-DD

## Summary
## Measures
| Measure | Value | Method |
|---|---|---|
| Projects in the solution | | |
| Production source lines | | |
| Test source lines | | |
| Tests | | |
| Gate classes | | |
| Build warnings (clean build) | | |
| Open register entries | | |
| ADRs | | |
| Findings: critical | | |
| Findings: high | | |
| Findings: medium | | |
| Findings: low | | |
| Lines in the rule files | | |
| Sentences with "must" | | |
| Sentences with "do not" | | |

## Findings of the previous review
<One line for each identifier of the previous review: fixed, open or worse, with the evidence.>

## 1 Current architecture
## 2 Patterns in use
## 3 Review of the code
#### E1 · Critical · <one line> · Confirmed
## 4 The next planned task
## 5 Research for that task
## 6 Recommended approach
## Questions for the owner
```

### Rules

| Item | Rule |
|---|---|
| Identifier | Each finding has a heading `#### <letter><number> · <severity> · <title> · <state>`. An identifier stays with its finding in each later review. A new finding gets a new number. |
| Measures | Use the same method as the previous review, so that the values compare. Give the method in the third column. |
| Previous findings | The gate fails when a finding of the previous review has no line. "Open" is a correct answer. |
| Labels | Mark each statement **[Observed]**, **[Inferred]** or **[Recommended]**. |
| Closing a finding | A task, a register entry or an ADR closes a finding. The next review records the result. |

---

## 8 Register entry

The form, the classes, the exits and the rules are in `docs/register.md`. Copy the form from there.
