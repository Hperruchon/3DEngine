# The architecture council of 2026-12-04

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

- Date: 2026-12-04. The owner asked for it in the chat ("let's use a llm council on all the task for tonight", answer Q2 A). TASK-0509 (P0.208) holds
  this file.
- State of the repository: `origin/main` at v0.489 (`8828a72e`), read in a separate read-only worktree.
- Method: six independent agents (lenses) read the repository: the authority boundary, ADR-0001 to ADR-0100, ADR-0101 to
  ADR-0205, determinism and the kernel, the hosts that draw, and the process rules. They used three Claude models. One
  skeptic agent tried to refute each of the 47 findings in the files; it refuted one and corrected the severity or the
  words of others. A judge agent refuted or narrowed 11 claims (section "Refuted"), merged the rest into 27 findings, and
  checked the two high findings. The planning session checked finding C1 again by hand.
  58 agents ran in about 20 minutes.
- Status: for decision. It changes no code, no ADR and no objective. A critical or high finding goes into a task before the
  next product phase (`docs/templates.md`, section 7). A medium or low finding stays open here, and a task that changes its
  file corrects it (the owner, 2026-12-04, Q1 A).
- This file is not a codebase review of section 7, and the review gate does not read it.

## Summary

The architecture is coherent where it matters most. The project graph is sound. The two kernels do not reference each other. Only `CommandBus.cs` calls the internal mutators of the Document, and the Roslyn call gate finds no forbidden call on the log path. The weak points are in four places. First, two guarantees of the charter have a gap. No gate stops a query handler that writes the Document (anti-objective 3). Continuous integration proves anti-objective 16 on three of the seven named platforms and on one emulator, and it does not prove it on the reference phone ABI. Second, the meaning layer of the ADRs drifts from the code. "Amended" base records keep old rules. Early boundary records state reference rules that the gates contradict. Three check queries do not follow ADR-0157. Third, the rule "a new command changes only its own files" now holds for hosts only. Each body command changes five central type switches with no gate. This is the first cost for a motion or finite element method (FEM) objective. Fourth, the process costs more than it protects: `governed-by` lists of 18 to 91 ADRs, hand-kept lists with no gate, and per-commit rules. No charter guarantee depends on those per-commit rules.

## Findings

| id | severity | lens | title |
|---|---|---|---|
| C1 | High | boundary (+ adr-0001-0100) | No gate stops a query handler or a public mutator from writing the Document |
| C2 | High | process-rules, adr-0001-0100, determinism-kernel | Anti-objective 16 names seven platforms; CI proves three, and not the phone ABI |
| C3 | Medium | determinism-kernel | The native Manifold build does not pin floating-point contraction |
| C4 | Medium | hosts | Anti-objective 8 holds for the in-process event lane by text only |
| C5 | Medium | adr-0001-0100 | Each body command changes central switches; the CLAUDE.md rule holds for hosts only |
| C6 | Medium | adr-0101-0205 | Three check queries do not follow ADR-0157 items 5 to 7 |
| C7 | Medium | adr-0101-0205, adr-0001-0100 | An "Amended" base ADR does not hold the current rule, and no gate checks it |
| C8 | Medium | adr-0001-0100, hosts, boundary, determinism-kernel | Early boundary ADRs state reference and backend rules that the gates contradict |
| C9 | Medium | adr-0101-0205, boundary | ADR-0204 gives the command line a file; ADR-0015, ADR-0019 and the charter still forbid it |
| C10 | Medium | adr-0101-0205, process-rules | `governed-by` no longer gives the minimum set of ADRs |
| C11 | Medium | adr-0001-0100 | ADR-0002 names CLI parity gates and paths that do not exist |
| C12 | Medium | boundary, determinism-kernel | "Topology" has two meanings in the charter |
| C13 | Low | adr-0001-0100, adr-0101-0205 | `enforced-by` checks only that a path exists |
| C14 | Low | adr-0001-0100, adr-0101-0205, process-rules | Hand-kept lists and tables are stale, and no gate reads their text |
| C15 | Low | adr-0101-0205 | A joint names a body by handle; nothing links R-0083 to ADR-0157 item 1 |
| C16 | Low | determinism-kernel | The probe does not cover PlaceByConnectors, SetJointState or a fixed joint |
| C17 | Low | determinism-kernel | No rule decides if an old log replays exactly on a later version |
| C18 | Low | hosts | 50 blocking session calls in the window, and no rule for the frame thread |
| C19 | Low | boundary | The desktop uses Engine.Kernel, and two gates disagree about it |
| C20 | Low | boundary | The topology summaries in the charter and CLAUDE.md are stale |
| C21 | Low | determinism-kernel, hosts | The scope text of the determinism gate is too broad; CLAUDE.md does not name the rule 2 schema gate |
| C22 | Low | hosts | The sheet fit scale and view layout exist only in the window |
| C23 | Low | hosts | The host classes are very large, and six read caches are copies of one pattern |
| C24 | Low | process-rules | No text states the threat model of the gates |
| C25 | Low | process-rules | Each review copies a state line for each finding since E1 |
| C26 | Low | process-rules | The register limit and the clock conflict with other rules |
| C27 | Low | process-rules | The write-set rules cost work at each commit |

#### C1 · High · No gate stops a query handler or a public mutator from writing the Document

**Claim.** ADR-0008 validation rule 5 asks for a CI check: an `IQueryHandler` must not use `CommandBus` or a mutating API. No such check exists. `Engine.Contracts.csproj` gives Engine.Core the internals of the Document. The query handlers are in `Engine.Core/Queries`, so the compiler lets a query handler call `AppendCommand` or `AddBody`. Today only `CommandBus.cs` calls these mutators, so the rule holds by convention only. The comment in `IQueryHandler.cs` cites rule 5 as if a gate enforced it. Rule 5 also forbids writes to the backend caches, and no gate covers that half. A related gap: no test keeps the Document mutators `internal`. A change to `public` passes each gate, and the one-authority rule depends on that keyword. CHARTER.md line 133 says that CI holds each boundary rule.

**Evidence.**
- docs/CHARTER.md:207 and :133
- docs/adr/0008-command-query-event-triad.md:199 (I read it: "CI dependency check: `IQueryHandler` implementations may not depend on `CommandBus` or any mutating API.")
- Engine.Contracts/Handlers/IQueryHandler.cs:10-12 (I read it: "The bus enforces nothing here; conformance is by convention + validation rule ADR-0008 §Validation 5.")
- Engine.Contracts/Engine.Contracts.csproj:12
- Engine.Contracts/Document.cs:104
- Engine.Core/CommandBus.cs:767
- Spot check: a grep for `IQueryHandler|AppendCommand|Validation 5` in Engine.Tests/Governance found 0 matches.

**Recommendation.** Add a governance gate that fails when a file other than `Engine.Core/CommandBus.cs` calls an internal mutator of Document. Inject a call in a query handler first, and watch the gate fail. Add a reflection test that Document has no public mutator. Add a behaviour test that runs each query of `HandlerCatalog` on a seeded Document and asserts that Version, the log count and the event sink stay the same. Name these tests in ADR-0008 and ADR-0004.

#### C2 · High · Anti-objective 16 names seven platforms; CI proves three, and not the phone ABI

**Claim.** The charter promises one replay result on Windows, Linux and macOS, each on x64 and arm64, and on Android arm64. Objective 8 says that a gate verifies each platform continuously. The native package and its build have only win-x64, linux-x64, osx-arm64, android-arm64 and android-x64. `BackendChoice` stops a host when the native library does not load. So win-arm64, linux-arm64 and osx-x64 cannot start, and no replay can differ there. The finding in the process-rules lens said that the managed backend runs there. That is false: the host stops. CI hashes three charter platforms and the x86-64 emulator. When the emulator job fails, the comparison gives a warning only. No job hashes android-arm64, the ABI of the reference phone. A hand check exists in `docs/android-test-sheet.md` step 10, and review item V29 says that no phone run gave the new hash. ADR-0074 records the arm64 gap. But ADR-0035 item 9 and ADR-0040 state the false claim that CI runs the proof on x64 and arm64. R-0020 closed for Android only, so no register entry tracks the three desktop RIDs. `Judge.IsGateFile` does not list `eng/compare-determinism.js` or `eng/android/smoke-emulator.sh`, although these files decide the proof.

**Evidence.**
- docs/CHARTER.md:256-257 (spot check: "on x64 and arm64, and Android on arm64")
- docs/CHARTER.md:74
- .github/workflows/ci.yml:51 (spot check: `os: [ubuntu-latest, windows-latest, macos-latest]`) and ci.yml:220
- eng/compare-determinism.js:18, :27-29 (spot check: the `::warning` when the emulator has no hash)
- Engine.Geometry.Manifold/BackendChoice.cs:9 (spot check: "the native backend, or a stop")
- docs/adr/0035-sketch-solver.md:134 and docs/adr/0040-extrude-of-curves.md:56 (spot check)
- docs/adr/0074-the-probe-of-determinism-is-in-the-engine.md:65
- .github/workflows/build-manifold-native.yml:106-111
- eng/write-set-check/Judge.cs:93-105
- docs/reviews/2026-11-29-codebase-review.md:259

**Recommendation.** The owner chooses one option.
- A: Narrow anti-objective 16 and objective 8 to the built and hashed RIDs. Name Android arm64 as a manual proof with a date.
- B: Add the missing RIDs and an arm64 Android hash in CI.

With either option, also do these steps:
- Correct ADR-0035 item 9 and ADR-0040.
- Add a register entry with a date for each target that has no proof.
- Make a missing phone hash a failure or a dated entry.
- Add the two scripts to `IsGateFile`.
- Add a repo gate that compares the RID list of the charter with the package and the hash runners.

#### C3 · Medium · The native Manifold build does not pin floating-point contraction

**Claim.** The C# call gate cannot see the native C++ code, and it exempts the Manifold binding by design. `build.sh` and `build.ps1` set no `-ffp-contract=off` and no `/fp` option, so clang on arm64 can fuse `a*b+c`. That is the hazard of rule 3. Only the hash comparison guards against it, and only for the paths that the probe covers and for platforms other than android-arm64. A Manifold upgrade or a new NDK can change contraction without notice. The review of 2026-11-06-b saw this and filed nothing. I did not verify the CMake files of Manifold or the shipped binaries.

**Evidence.** eng/manifold-native/build.sh:61-62, :67-77; eng/manifold-native/build.ps1:61; Engine.Tests/Governance/DeterminismCallGateTests.cs:218-220; docs/adr/0014-manifold-native-interop.md:102; CLAUDE.md:101.

**Recommendation.** Pass `-ffp-contract=off` for each RID, and the MSVC option that stops contraction. Record the reason in an ADR. Add a check of the CMake cache to the build script.

#### C4 · Medium · Anti-objective 8 holds for the in-process event lane by text only

**Claim.** `FanOutSink` in the window and `EventBroadcaster.Listen` behind `EngineHost.Subscribe` run each action synchronously inside the commit. They have no bound and no time limit. ADR-0024 accepts that a blocking action holds each commit and that only a review sees it. Tests cover an action that throws, but not one that blocks. Today the seven window subscriptions return quickly, so the rule is not broken now. External clients use the bounded WebSocket channel.

**Evidence.** docs/CHARTER.md:224; docs/adr/0024-in-process-events-and-body-origin.md:57; 3DEngine.App/LocalSessionHost.cs:59; CLAUDE.md:171.

**Recommendation.** Make the lane safe by construction: a bounded queue that the host drains outside the commit, in one shared fan-out type. Until then, state in the charter or in ADR-0024 that anti-objective 8 covers external lanes, and that in-process host subscriptions rely on text. A motion or FEM result stream must not use this lane as it is.

#### C5 · Medium · Each body command changes central switches; the CLAUDE.md rule holds for hosts only

**Claim.** CLAUDE.md and ADR-0016 say that a new command changes only `Engine.Core/Commands/` and `HandlerCatalog.cs`, and that `DispatchSurfaceGateTests` enforces this. That gate reads host projects only. In Engine.Core, each body command must change type switches in FeatureList, KernelProjection, Regeneration, DatumResolver and CutMass. ADR-0028, ADR-0033 and ADR-0076 each declared a "one time" exception. ADR-0181 and ADR-0198 changed the same files and declared no exception. Default branches such as `_ => []` and `_ => null` let a missing command pass with no error.

**Evidence.** docs/adr/0016-handler-declared-construction.md:96; CLAUDE.md:167-168; Engine.Core/Features/KernelProjection.cs:211; docs/adr/0198-the-hole-command.md:17; Engine.Tests/Hosting/DispatchSurfaceGateTests.cs:27.

**Recommendation.** Choose one option before the motion work adds commands.
- Amend ADR-0016 and CLAUDE.md to name the engine files that each body command must change.
- Move the feature facts (creates, operands, placement) onto the handler interface.

With either option, add a test that classifies each catalog command in each switch or declares it exempt.

#### C6 · Medium · Three check queries do not follow ADR-0157 items 5 to 7

**Claim.** ADR-0157 says that a check accepts a mesh body and marks its result as exact for the mesh only. It also says that each result states one class. Only CheckInterference does this, with `MeshOnly` and `Basis`. CheckTravel, CheckEnvelope and CheckAssemblyOrder refuse a mesh body, and their result records have no class field and no mesh-only mark. So a "free" travel or the extent of a curved body looks exact, but it is exact for the facets only. CheckAssemblyOrder also stops on an intended overlap, against item 5. CheckTravel follows item 5. ADR-0195, ADR-0200 and ADR-0201 have `amends: []`.

**Evidence.** docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md:69-70; Engine.Core/Queries/CheckInterferenceQuery.cs:60-61; Engine.Core/Queries/CheckTravelQuery.cs:24; Engine.Core/Queries/CheckEnvelopeQuery.cs:29; Engine.Core/Queries/CheckEnvelopeQueryHandler.cs:97-98; docs/adr/0200-the-order-of-assembly-along-the-axes.md:95; docs/adr/0201-the-envelope-beyond-a-reference-face.md:60.

**Recommendation.** The owner decides between two options.
- Put one shared result part (class, mesh-only mark, intended-pair treatment) in all check results, with a test over each `Check*` handler.
- Amend ADR-0157 to name the exempt checks.

Decide before a motion or load check adds a fifth result form.

#### C7 · Medium · An "Amended" base ADR does not hold the current rule, and no gate checks it

**Claim.** templates.md and the ADR index say that an amended base record holds the current decision. In the assembly chain it does not:
- ADR-0126 item 3 and ADR-0157 item 2 still say that a move is a `Rotate`.
- ADR-0193 item 6 still refuses a `PlaceBody` that ADR-0194 permits.
- ADR-0182 items 2 and 5 disagree with the code, which follows ADR-0192 and ADR-0194.

In the window chain, ADR-0092 item 7 still places the caption and the portrait sheet as they were before ADR-0133 and ADR-0135. A reader must follow up to ten records. The ADR-0006 non-goal "previews are client-side" is also stale after the fork preview of ADR-0185. The invariants of ADR-0006 still hold. `AdrGateTests` checks only that the links are symmetric. An agent that reads only its `governed-by` ADRs can act on a stale rule.

**Evidence.** docs/templates.md:83; docs/adr/0126-assemblies-with-joints-and-geometric-checks.md:44, :82; docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md:57; docs/adr/0193-the-joints-of-a-part.md:98; docs/adr/0182-the-pair-check-at-one-position.md:59; Engine.Core/Queries/CheckInterferenceQueryHandler.cs:422; docs/adr/README.md:100; docs/adr/0006-command-execution-model.md:110.

**Recommendation.** Rewrite the stale items with the acceptance of the owner, or supersede each long chain with one current record. Add a gate: when a History line says "ADR-X amends item N", item N must name ADR-X.

#### C8 · Medium · Early boundary ADRs state reference and backend rules that the gates contradict

**Claim.** These records state rules that the gates and the code contradict:
- ADR-0004 rule 2 and ADR-0007 rule 2 forbid a client to reference Engine.Core or the backend. The gate permits both, and the hosts reference both.
- ADR-0014 rule 3 forbids each RuntimeIdentifier. The Android project has two.
- ADR-0014 says that the managed backend is "the deterministic default". TASK-0036 found that the word was read as a fallback three times, and it did not amend the ADR.
- The comment in ci.yml lines 96-100 says that native tests skip because the managed backend is the fallback. In CI they fail, and anti-objective 9 refuses a fallback.
- ADR-0017 item 3 and ADR-0019 item 8 are stale against the graph.
- ADR-0001 still reserves B-Rep for a future backend and promises a capability gate that does not exist. Engine.Kernel now gives identity, and 30 Engine.Core files import it.
- ADR-0007 notes "No render host wires the projection yet", which is false.

Most of these records have `amended-by: []`. `docs/adr/README.md` sends readers to 0001, 0004 and 0007 first. The gates hold the real rules, so no guarantee is unprotected.

**Evidence.** docs/adr/0004-engine-runtime-is-authority.md:89; docs/adr/0007-ui-ephemeral-state-boundary.md:15, :107; Engine.Tests/Governance/DependencyDirectionGateTests.cs:1219, :1481; docs/adr/0014-manifold-native-interop.md:60, :96; 3DEngine.Android/3DEngine.Android.csproj:17; docs/adr/0017-first-party-vulkan-layer.md:51; docs/adr/0019-hybrid-deployment-topology.md:82; docs/adr/0001-kernel-abstraction-capabilities.md:76; .github/workflows/ci.yml:99.

**Recommendation.** In one documentation task, amend these records to the rules that the gates hold, and correct the ci.yml comment. A false statement about the repository needs no owner decision (CLAUDE.md).

#### C9 · Medium · ADR-0204 gives the command line a file; ADR-0015, ADR-0019 and the charter still forbid it

**Claim.** ADR-0204 (v0.489, `amends: []`) lets `apply` and `query` open and write a document file, so state survives between runs. ADR-0015 item 10 still says that the command line has no file. ADR-0019 item 7 permits embedded mode only when no state survives, and it names Engine.Cli. CHARTER.md lines 108-109 say "no state between invocations". The owner decided the change, so the decision is valid, but three texts now disagree. The charter sentence "If a capability does not work here, it is not built" is also too broad: proposals need two clients and exist only on the HTTP surface.

**Evidence.** docs/adr/0204-the-command-line-on-a-document-file-and-one-backend-choice.md:9, :58; docs/adr/0015-command-log-persistence.md:114; docs/adr/0019-hybrid-deployment-topology.md:75; docs/CHARTER.md:108-109; Engine.Cli/Usage.cs:14.

**Recommendation.** Make ADR-0204 amend ADR-0015 item 10 and ADR-0019 item 7, and change their text in the same commit. Ask the owner to reword the charter bullet and to limit the "not built" sentence to single-client capabilities.

#### C10 · Medium · `governed-by` no longer gives the minimum set of ADRs

**Claim.** CLAUDE.md step 4 says to read only the `governed-by` ADRs and to find the minimum information. `TaskGovernanceGateTests` makes the list equal to each ADR whose `affects` meets the write set. `AffectsCitationGateTests` adds each citing code file to `affects`, and no registry file is exempt. The counts:
- HandlerCatalog.cs is in 20 ADRs, DesktopUi.cs in 45 and NativeThreeDEngine.cs in 42.
- The mean list grew from 2.1 ADRs (the first 40 tasks) to 22.7 ADRs (the last 40).
- TASK-0490 has 29 ADRs, and 8 of them are about sheets. It omits ADR-0126 and ADR-0157, which hold its rules, although its own text cites ADR-0126.
- TASK-0497 had 84 ADRs.

This works against objective 12.

**Evidence.** CLAUDE.md:35; docs/templates.md:140; Engine.Tests/Governance/AffectsCitationGateTests.cs:8; tasks/TASK-0490-the-travel-of-a-pivot.md:8; Engine.Core/Hosting/HandlerCatalog.cs:109; docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md:115.

**Recommendation.** Exempt the registry files from the intersection in both gates. Give plan records an `affects` pattern that reaches their code, for example `Engine.Core/Queries/Check*`. Consider a list that a tool prints in place of the hand-kept field, and keep the gate check. Measure the median list length in each review.

#### C11 · Medium · ADR-0002 names CLI parity gates and paths that do not exist

**Claim.** ADR-0002 says that CI fails when a command has no CLI scenario in `tests/cli/`. It also says that a headless smoke job runs the CLI on each fixture project. `tests/` does not exist. Only two smoke steps (NoOp and CreateBox) run inside the gate job. `enforced-by: Engine.Tests/Cli/**` passes because the folder exists. No CLI test covers Hole, PlaceBody, Union, CreateJoint or CreateDatum. CLI parity is true by structure: `HandlerCatalog.RegisterAll` and the generic `ParameterBinder`. ADR-0004 line 91 cites the same smoke job. Anti-objective 7 depends on this record.

**Evidence.** docs/adr/0002-headless-first-cli-as-canonical-client.md:13, :59, :61; .github/workflows/ci.yml:186, :199.

**Recommendation.** Amend ADR-0002 and ADR-0004 to name the real mechanism. Better: add one generic test that drives each `HandlerCatalog` command through the CLI binder.

#### C12 · Medium · "Topology" has two meanings in the charter

**Claim.** Anti-objective 6 says "the kernel knows nothing about topology". There the word means the deployment topology (HTTP, processes, hosts), as ADR-0019 item 8 and the rules review of 2026-09-25 show. The same charter says that the owned kernel holds the topology: vertex, edge, coedge, loop, face, shell, solid. The glossary has no entry for the word. Read word for word, the two statements contradict each other, and a council lens misread it. No gate holds the deployment meaning at the API level. Because of ImplicitUsings, a text grep for "System.Net" is not a sufficient gate.

**Evidence.** docs/CHARTER.md:150, :160, :220; docs/adr/0019-hybrid-deployment-topology.md:79; Engine.Tests/Governance/DeterminismCallGateTests.cs:176-177; Engine.Tests/Governance/BuiltAssemblyReferenceTests.cs:54-55.

**Recommendation.** Ask the owner to change anti-objective 6 and ADR-0019 item 8 to "the deployment (HTTP, processes, hosts)". If a gate is wanted, check the bound symbols or the built references, not the text.

#### C13 · Low · `enforced-by` checks only that a path exists

**Claim.** `AdrEnforcementExistsGateTests` accepts any existing file or directory. The unenforced budget is 1, and ADR-0007 uses it. The comment of the budget still says "two records". So a plan record has no honest value. ADR-0118 and ADR-0126 name `ObjectiveReferenceGateTests`, and ADR-0157 and ADR-0162 name `TaskGovernanceGateTests`. These gates do not test the records. 30 records keep a stale suffix "(TASK-nnnn creates it)" for files that exist.

**Evidence.** Engine.Tests/Governance/AdrEnforcementExistsGateTests.cs:46, :71; Engine.Tests/Governance/AdrGateTests.cs:47-48; docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md:13.

**Recommendation.** Add a value "PLAN" that the budget does not count. Refuse a creates-it suffix when the file exists. Correct the budget comment.

#### C14 · Low · Hand-kept lists and tables are stale, and no gate reads their text

**Claim.** These items are stale:
- The Contracts topic list in the ADR index names 15 records, but 28 to 32 records carry that topic, among them 0188 and 0191 to 0194.
- The gate table in templates.md says "six milestones", but the code uses 4 product milestones and 12 entries. It says that ci.yml runs two jobs, but there are five.
- The table and the gate message of AdrEnforcementExistsGateTests say "Ready task", but the gate accepts Ready or Active.
- INDEX.md names a contract gate that ended with TASK-0057. It says that Engine.Core references only Engine.Contracts.
- templates.md section 2 gives a pre-commit check that differs from CLAUDE.md.
- `eng/write-set-cutoff.txt` says that ci.yml reads it, but nothing does. It is a mirror of `Judge.CutOff`.
- ADR-0014 line 78 still says that Cli.cs and EngineHost construct the backend.
- Numbers 0062 to 0069 have no explanation.

`DocumentPathGateTests` checks paths and row names only.

**Evidence.** docs/adr/README.md:216; docs/templates.md:150, :281, :287; Engine.Tests/Governance/CodebaseReviewGateTests.cs:270-271; docs/INDEX.md:21, :65; eng/write-set-cutoff.txt:12; docs/adr/0014-manifold-native-interop.md:78.

**Recommendation.** Delete the Topics section, or generate it from the front matter and gate it. Cut the gate table to class names that point to the class comments. Correct the INDEX rows. Delete the cutoff mirror and its test.

#### C15 · Low · A joint names a body by handle; nothing links R-0083 to ADR-0157 item 1

**Claim.** ADR-0157 item 1 says that a record names a part through the chain of consumers. `JointRecord` holds body handles, and no code walks a joint forward, so a joint of a consumed body places nothing. ADR-0193 "Bad" and R-0083 (due 2027-05-27) record this, but neither names ADR-0157 item 1. The stored form is compatible with the rule: `DatumResolver.Chain` starts from the same kind of handle, so the log needs no change.

**Evidence.** docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md:53; Engine.Contracts/Joints/JointRecord.cs:13; docs/adr/0193-the-joints-of-a-part.md:146, :156; docs/register.md:310.

**Recommendation.** Add ADR-0157 item 1 to R-0083 and to ADR-0193. Resolve the joint bodies forward before motion work adds more records that name a body.

#### C16 · Low · The probe does not cover PlaceByConnectors, SetJointState or a fixed joint

**Claim.** The cross-platform probe has none of these commands, and no rule requires a new placement command to enter the probe. The numeric risk is small. The commands use `JointResults.Connector` and `JointResults.Moved`, which the probe already runs, and `State()` hashes the resulting placement. Queries are outside anti-objective 16.

**Evidence.** Engine.Core/Determinism/CrossPlatformProbe.cs:150; Engine.Core/Commands/PlaceByConnectorsCommandHandler.cs:100.

**Recommendation.** When the motion objective adds arithmetic that writes to the log, add those commands to the probe, or add a gate with an exemption list.

#### C17 · Low · No rule decides if an old log replays exactly on a later version

**Claim.** ADR-0015 item 6 reads anti-objective 10 by backend name only: a different version gives a warning. The log records no version for the geometry code of the engine itself. The hash comparisons run at one commit only, and no committed expected hash exists. The constant backend version is the open finding E34 (R-0036).

**Evidence.** docs/CHARTER.md:232; docs/adr/0015-command-log-persistence.md:82; Engine.Geometry.Manifold/ManifoldGeometryBackend.cs:61; Engine.Tests/ReplayDeterminism/CrossPlatformHashTests.cs:76.

**Recommendation.** Ask the owner if an exact replay across versions is a requirement. If it is, commit the probe hash as an expected value that needs a ledger reason to change.

#### C18 · Low · 50 blocking session calls in the window, and no rule for the frame thread

**Claim.** ADR-0104 and ADR-0168 moved only the history arc read and the sheet commands off the frame thread. 50 `GetAwaiter().GetResult()` calls in 3DEngine.App still call into `DocumentSession`. Query and Apply take the serial lock. Review V242 tracks this, but no ADR rule and no gate exist. I did not verify which calls run on the frame thread. A long motion or FEM job under the same lock will freeze the window.

**Evidence.** Engine.Core/DocumentSession.cs:290; 3DEngine.App/SessionBodies.cs:306; 3DEngine.App/SketchActions.cs:238; docs/adr/0168-the-sheet-page.md:82.

**Recommendation.** Decide one rule for window calls in an ADR. Add a gate that counts the blocking calls, so the number cannot grow. Do this before long jobs enter the session.

#### C19 · Low · The desktop uses Engine.Kernel, and two gates disagree about it

**Claim.** ADR-0057 Context says that no client reaches Engine.Kernel. ADR-0184 made `SectionMesh.cs` call `PlanarBoolean.Cut` for presentation, and it amends only ADR-0174. `DependencyDirectionGateTests` refuses a direct client reference to Engine.Kernel. `BuiltAssemblyReferenceTests` accepts the same use through Engine.Core.

**Evidence.** docs/adr/0057-planar-subtract-in-the-owned-kernel.md:33; 3DEngine.App/SectionMesh.cs:1, :82; docs/adr/0184-the-section-view.md:9; Engine.Tests/Governance/BuiltAssemblyReferenceTests.cs:66.

**Recommendation.** The owner chooses between two options.
- Amend ADR-0057 to permit kernel use in a client for presentation only.
- Add a gate that limits Engine.Kernel types in a client to named files.

#### C20 · Low · The topology summaries in the charter and CLAUDE.md are stale

**Claim.** CHARTER.md line 110 still calls `Engine.Api.Http` "the approved deployment process". Since ADR-0019, it is the surface library, and `Engine.Api.Http.Server` is the deployment program. The authority section of CLAUDE.md does not name `Engine.Geometry.Manifold`. The gate puts that project in the kernel class and permits it at each composition root. INDEX.md and the gates hold the correct rules.

**Evidence.** docs/CHARTER.md:110; docs/adr/0019-hybrid-deployment-topology.md:71; Engine.Tests/Governance/DependencyDirectionGateTests.cs:1259, :1481; CLAUDE.md:77.

**Recommendation.** Correct the charter bullet as a false statement about the repository. Add one sentence about Manifold to CLAUDE.md. This also prepares the text for a second backend for motion or FEM.

#### C21 · Low · The scope text of the determinism gate is too broad; CLAUDE.md does not name the rule 2 schema gate

**Claim.** The comment of the call gate says that the gate covers code that "computes what the log records". The gate scans only the four Engine projects. Client code computes `PlaceBody` quaternions with `Math.Cos`, as rule 2 and ADR-0202 permit. Replay stays exact. CLAUDE.md says that rule 2 needs judgement. But `SchemaEndpointGateTests` already refuses a number parameter that has no unit or an angle unit. Two gaps are left: a parameter named for an angle with another unit passes, and nothing checks rotation state that a handler stores.

**Evidence.** Engine.Tests/Governance/DeterminismCallGateTests.cs:39-40; 3DEngine.App/BodyTurn.cs:49; CLAUDE.md:100, :110; Engine.Tests/Http/SchemaEndpointGateTests.cs:88.

**Recommendation.** Correct the gate comment. In CLAUDE.md, name the schema unit gate for rule 2. Optionally add a check on parameter names. Do not scan 3DEngine.App for rules 3 and 4.

#### C22 · Low · The sheet fit scale and view layout exist only in the window

**Claim.** The ISO 5455 fit scale and the view group layout are only in `SheetPlacement.cs`. ADR-0167 chose this on purpose. The numbers go into `AddSheetView`, so replay and anti-objective 2 hold. The cost: an agent must choose its own scale and places. The turn about a centre is not part of this finding, because rule 2 tells the client to compute it.

**Evidence.** 3DEngine.App/SheetPlacement.cs:8, :214; docs/CHARTER.md:202.

**Recommendation.** If the owner wants it, add a helper query in the style of `ProposeSheetDimensions`.

#### C23 · Low · The host classes are very large, and six read caches are copies of one pattern

**Claim.** `NativeThreeDEngine.cs` has 1381 lines in one class. `DesktopUi` has 9080 lines in 24 partial files, and the owner chose that split. No size gate exists. Six caches implement the same off-thread read for each version, and the copies already differ:
- HistoryCache starts a new read while an old read runs.
- SectionDatums does not observe a failed task.
- TravelCache alone drops an answer of another joint.

**Evidence.** 3DEngine.App/NativeThreeDEngine.cs:620, :1036; 3DEngine.App/Ui/DesktopUi.cs:33; 3DEngine.App/ViewLines.cs:194; 3DEngine.App/TurnHandle.cs:431.

**Recommendation.** Write one generic versioned-read type with one test for the stale-key rule. Split NativeThreeDEngine by role before motion and simulation add state. Consider a size limit for each class.

#### C24 · Low · No text states the threat model of the gates

**Claim.** R-0038 accepted one deliberate-act risk only: a commit that changes its own job. Open entry R-0031 asks for the opposite: each injected violation must fail its gate. Reviews keep finding evasion forms, for example T54, T62, T68, and T73 to T138, and `CodebaseReviewGateTests` has grown to 729 lines. templates.md section 7 puts each high finding before the next product phase. This is an owner decision with a high cost, not a contradiction.

**Evidence.** docs/register.md:412; Engine.Tests/Governance/TestAttributeGateTests.cs:11; Engine.Tests/Governance/CodebaseReviewGateTests.cs:609.

**Recommendation.** The owner decides, at the latest at the R-0031 review before 2026-12-24, whether a deliberate evasion is a finding. Then templates.md section 7 can say so.

#### C25 · Low · Each review copies a state line for each finding since E1

**Claim.** The review of 2026-11-29 spends lines 77 to 1048 (about 105 KB) on 710 state lines, and 676 of them start with "Fixed". The gate needs only the headings of the previous review, which are 6. The skeleton text in templates.md drives the copy. Recent open findings live only in this carried list, with no date. Old open findings live in register bags.

**Evidence.** docs/reviews/2026-11-29-codebase-review.md:47, :84; Engine.Tests/Governance/CodebaseReviewGateTests.cs:252; docs/templates.md:401.

**Recommendation.** State that a review gives a line only for open findings and for the findings of the previous review. Consider one file for the open findings.

#### C26 · Low · The register limit and the clock conflict with other rules

**Claim.** CLAUDE.md says to add a register entry for each other problem. The limit of 15 makes a session close an entry first. In practice, the ledger has 179 "full" lines and at least three problems that got no entry. The register gate reads the clock, and `eng/repo-gates` compiles it, so one commit can pass on one day and fail on a later day. The review gate refuses a calendar rule for the reason of objective 12. No text explains why the two gates treat time differently.

**Evidence.** CLAUDE.md:162; docs/register.md:40; docs/CURRENT-STATE.md:11580; Engine.Tests/Governance/RegisterGateTests.cs:80; Engine.Tests/Governance/CodebaseReviewGateTests.cs:12.

**Recommendation.** Send found defects to the store of open findings (C25), and keep the register for owner questions and risks. Use the date of the judged commit, not the clock.

#### C27 · Low · The write-set rules cost work at each commit

**Claim.** The judge reads one commit at a time, and each commit needs a Progress line. A correction of a closed task sets Done to Active and back. `eng/test-floor.txt` holds an exact count: 392 commits change it, and 327 of 488 tasks name it. Each rule answers a recorded hole (T30, T36, T43, T48, T51, T54, T58), so the rules are not dead. They are a cost trade that only the owner can change. I did not measure the conflict rate or the test time.

**Evidence.** eng/test-floor.txt:4; docs/templates.md:186; eng/write-set-check/Judge.cs:543; .github/workflows/ci.yml:435.

**Recommendation.** The owner can choose to judge the branch diff against one task and to keep the exact count for each project. Do not drop the count without a replacement for T48, T54 and T58.

## Refuted

- **hosts · "The window parses command JSON by hand and no gate ties the names to the schema"**: refuted. `ProposedSheetTests` sends the same JSON through the real engine. `ParameterBinder` refuses an unknown field. So a rename makes the suite fail, not the preview.
- **adr-0001-0100 · ADR-0006 contradiction (group, fork and serial commit)**: refuted. Each command of a group keeps one log entry, and the fork is a separate Document. Only the stale non-goal remains, now in C7. The proposed change to ADR-0007 has no basis.
- **adr-0001-0100 · "No ADR says which route wins, Manifold or the kernel"**: refuted. CHARTER.md lines 150-153 and ADR-0181 say that Manifold computes each solid and the kernel gives identity. The rest of the finding is in C8.
- **process-rules · "The decision of 2026-12-04 contradicts CLAUDE.md, templates.md and the gate"**: main claim refuted. That decision is not on main, so it is pending work, not an incoherence. The one real stale row is in C14.
- **hosts · "The turn about a centre is window-only business logic"**: refuted. CLAUDE.md rule 2 tells the client to compute the quaternion. The sheet part remains as C22.
- **hosts · "ADR-0007 rule 4 contradicts CLAUDE.md rule 2"**: refuted. Rule 4 applies only where the engine could compute the value. ADR-0202 cites ADR-0007 consistently.
- **determinism-kernel · "Scan 3DEngine.App for rules 3 and 4" and "change CLAUDE.md rule 1"**: refuted. The client is not log-path code, and the scan protects no guarantee.
- **determinism-kernel · "anti-objective 6 refuses one of three kernels"**: diagnosis refuted. The word means the deployment topology. The real issue, a word with two meanings, is C12.
- **process-rules · "The managed backend runs on the three desktop RIDs that have no payload"**: refuted. `BackendChoice.cs` line 9 makes the host stop. The corrected statement is in C2.
- **adr-0101-0205 · "The log already holds AddJoint in an incompatible form"**: refuted. The body handle starts the same consumer chain that `DatumResolver.Chain` walks (C15).
- **adr-0001-0100 · "ADR-0204 must amend ADR-0014 line 78"**: refuted as a cause. The line was stale since TASK-0142 and is in a descriptive section. It is now in C14.

## What the lenses did not cover

- Nobody built, ran tests or ran CI. Each claim comes from the source files, and the counts come from read-only Node.js or grep scans. Some counts are not verified: 202 of 322 amendment links, 721 findings, and about 180 fields.
- Nobody read the C++ source and CMake files of Manifold, so its own floating-point flags and transcendental calls are unknown (C3).
- Nobody listed the mutating members of `IGeometryBackend`, so the backend-cache half of C1 is not sized.
- Nobody checked that the hash in `docs/android-test-sheet.md` still matches the current probe, or that each release runs that sheet.
- Nobody checked whether the phase ADRs of the assembly track (P11, K12) have tests for their rules.
- Nobody examined the internals of `3DEngine.Core` (the render-side scene kernel) or the numerical tolerances and exactness of `Engine.Kernel`.
- Nobody examined the security of the HTTP and WebSocket surface (binding, authentication, input limits) or performance.
- Nobody read the branch `planning-2026-12-04` (TASK-0509), which probably changes the review limits and touches C14 and C25.
- Nobody did a direct readiness study for a motion or FEM objective. The findings that bear on it are C4 (event lane), C5 (central switches), C6 (check result class), C15 (joint resolution), C16 (probe coverage) and C18 (frame-thread blocking). An FEM model must also choose its input: the Manifold mesh or the exact kernel solid. No ADR decides that choice for analysis.
- Judge spot checks done in this session: ADR-0008:199, IQueryHandler.cs:10-12, a zero-match grep in Engine.Tests/Governance (C1), CHARTER.md:256-257, ci.yml:51, compare-determinism.js:18-29, BackendChoice.cs:9, and ADR-0035:134 and ADR-0040:56 (C2).
