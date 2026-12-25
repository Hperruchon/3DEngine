# Current state

What is built today. One short entry per shipped milestone. Reference ADRs by ID; do not restate decisions.

The entries before v0.598 left with TASK-0653. `git show e4ded768:docs/CURRENT-STATE.md` gives them.

## v0.598 — The gates of the repository and the slowest tests of the engine run on Linux only (P0.247, TASK-0614)

The owner asked on 2026-12-19 why the pipeline takes so long, and took Q1 A on 2026-12-20. ADR-0275 records the decision.

**What changed.** Off Linux, the step "Test" of the job "Gate" runs `dotnet test` with the filter
`FullyQualifiedName!~.Governance.&Systems!=Linux`, so the runners of Windows and macOS skip the gates of the repository and
eight members with the trait `Systems` = `Linux`: seven tests of the engine of 30 to 64 seconds each, and the registry gate of
the diagnostic codes. `Design.Tests/OneSystem.cs` lists the members, and `OneSystemListTests` compares the list with the traits
and reads the filter in `ci.yml`. `TestStepTests` now permits the one use of the system in the step, for the filter. The test
floor gives 1799 for `Design.Tests` off Linux and 2464 on Linux. ADR-0275 item 4: after a merge, a session does not wait for
the run on `main` when `main` did not change during the task, and reads that run before its next merge.

**Proof.** With a trait removed, or with the filter removed from `ci.yml`, both tests of `OneSystemListTests` failed. A local
run of `Design.Tests` with the filter took 56 seconds, against 95 seconds with no filter. A local run on Windows passed each test
of the solution, and a clean build gave 0 warnings. The run of the branch gives the times of the jobs, in the next entry.

New tests: 2. The test list holds 4086 (2464 in `Design.Tests`, 405 in `Client.Core.Tests`, 1214 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`), on Linux. Open entries: 9 of 15. New diagnostic codes: none. Open findings: 0 critical, 1 high, 6 medium
and 20 low. The failed runs since the entry v0.597: none. Run 50554390616 of the branch of P0.246 (`8982ae89`) passed at
attempt 1; TASK-0613 gets a line. The run of its merge `6ef081bc` on `main` follows in the next entry.

## v0.599 — The codebase review of 2026-12-20 (governance, TASK-0615)

Thirteen ledger entries follow v0.585, the version that the review of 2026-12-19 (b) examined, so the next entry needs a review.
`docs/reviews/2026-12-20-codebase-review.md` examines `70728a98`, the merge of P0.247. One session wrote it alone under the
autonomous order of the owner of 2026-12-18, with no agents, and it reviewed its own code of the range.

The range fixed seven findings (E6 and E268 of severity medium; T220, T215, T206, T208 and E274 of severity low). The phone ran
the steps that waited for the owner, and R-0090 and R-0097 closed. One new finding is low: V250, no run on a device shows the
way back of TASK-0611 after a destroy of the activity. The owner took A for E275, E21, E13 and E19 on 2026-12-20; the review
records the answers, and R-0028 and R-0033 get a progress line.

**Correction.** The entries v0.592 to v0.598 gave 20 low findings. The true count was 18 from v0.591 on: the review of
2026-12-19 (b) gave 23, and T220, T215, T206, T208 and E274 are fixed. With V250 the count is 19.

**Proof.** `CodebaseReviewGateTests`, `dotnet test`, the write-set check and `eng/repo-gates` pass. Not verified: no probe of the
window ran.

New tests: 0. The test list holds 4086 (2464 in `Design.Tests`, 405 in `Client.Core.Tests`, 1214 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 9 of 15. New diagnostic codes: 0. Open findings: 0 critical, 1 high, 6 medium and 19 low.
The failed runs since the entry v0.598: none. Run 50557720674 of the merge `6ef081bc` of P0.246 on `main` and run 50558492655 of
the branch of P0.247 (`3733614e`) passed at attempt 1; TASK-0614 gets a line. The run of the merge `70728a98` on `main` follows in
the next entry.

## v0.600 — The long checks run their long part after the serial section of the session (P0.248, TASK-0616)

Finding E275 of the codebase review of 2026-12-18: a query held the serial section of the session while it ran, and
`CheckPrintMeasures` held it for about 34 seconds on the lamp support case, so each command of the person waited. The owner
chose on 2026-12-20 (answer Q2 A) that the long checks run on a copy of the Document outside the serial section, in each host.
ADR-0276 records the change.

A handler can now have two parts (`ISplitQueryHandler`). `Begin` runs in the section: it reads the Document and the backend,
and copies the records, the solids and the triangles that the check needs. The function that it gives runs after the section
and reads only that copy. `DocumentSession.Query` releases the section between the two parts, and each host uses that
method. `CheckInterference`, `CheckPrintMeasures`, `CheckTravel` and `CheckPoses` have two parts: the joins of the tiles, the
walls, the gaps, the pairs and the samples run after the section. Each answer and each refusal is the same as before; the
answer has the version that the first part read. The copy is the part of the Document that a check reads, not a copy of the
whole Document, because the feature list and the triangles of a mesh body are not in the records (ADR-0276, "Alternatives
considered").

**Proof.** `SplitQueryTests` (ten tests): each of the four checks has two parts; `Rest` and the closures of each handler keep
no Document and no backend; a command applies while the long part of a query runs, and the answer has the version 0 that the
first part read; the pair check answers for the Document that its first part read (an overlap of 500 after a command moved
the body away). Two injections failed the tests: the long part run inside the section (the test of the session failed after
30 seconds), and a closure of `CheckInterference` that keeps the Document. Each earlier test of the four checks passes with no
change. A clean build gives 0 warnings; `dotnet test`, the write-set check and `eng/repo-gates` pass. Not verified: no test
times a check on the lamp support case with a command in parallel.

New tests: 10. The test list holds 4096 (2474 in `Design.Tests`, 405 in `Client.Core.Tests`, 1214 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 9 of 15. New diagnostic codes: 0. Open findings: 0 critical, 1 high, 5 medium and 19 low
(E275 is fixed). The failed runs since the entry v0.599: none. Run 50559738980 of the branch of the review (`0ff8c67d`), run
50559146163 of the merge `70728a98` of P0.247 and run 50560406271 of the merge `c60be715` of the review on `main` passed at
attempt 1; TASK-0615 gets a line.

## v0.601 — A command that does not commit releases each solid that its handler made (P0.249, TASK-0617)

Finding E21 of the codebase review of 2026-10-04 (R-0033): a handler makes its solids in the backend before the commit. When
the handler then failed, the Document did not change, but the backend kept the solids, and the same command was refused with
`E-GEOM-NATIVE-OP`. The owner chose on 2026-12-20 (answer Q3 A) a release method on `IGeometryBackend`, with an ADR; the answer
approves the change of the public shape of `Design.Contracts`. ADR-0277 records it.

`IGeometryBackend.Release(BodyHandle)` frees the solid or the mesh under a handle; a handle that the backend does not hold
changes nothing, and the method must not throw. The native, the managed and the null backend implement it, and so does each
test backend. For each command the bus gives the handler a `RecordingBackend`, a view of its backend that records the handle of
each operation that makes a solid. When the command does not commit (a rejection, a cancellation, a refusal of the bus, an
exception), the bus frees each recorded handle, the last one first. From the call of the commit or of a move of the history on,
the solids stay. The log, the events and the replay do not change.

**Proof.** `ReleaseOnFailureTests` (five tests): a rejected command and a handler that throws leave no solid in the backend; a
command that commits keeps its solid; the native backend frees a solid and takes its handle again; the view records each of the
six interfaces of `Design.Contracts.Geometry` with an operation that makes a solid. Three injections failed the tests: the
handler given the backend of the bus (both tests of a failure), one interface out of the list of the view (the test of the
list), and a native release that frees nothing (the test of the native backend). A clean build gives 0 warnings; `dotnet test`,
the write-set check and `eng/repo-gates` pass. Not verified: no test runs a native boolean that fails after it made its placed
operands.

New tests: 5. The test list holds 4101 (2479 in `Design.Tests`, 405 in `Client.Core.Tests`, 1214 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 9 of 15. New diagnostic codes: 0. Open findings: 0 critical, 1 high, 4 medium and 19 low
(E21 is fixed). The failed runs since the entry v0.600: none. Run 50561490193 of the branch of P0.248 (`43b73a20`) passed at
attempt 1; TASK-0616 gets a line. The run of the merge `c37e437a` on `main` follows in the next entry.

## v0.602 — The result of a query is a reference type, so a failed query gives no value (P0.250, TASK-0618)

Finding E13 of the codebase review of 2026-09-30 (R-0028): `QueryResult<T>.Result` has the type `T?`. For a value type as
`Aabb`, `T?` in an open generic type is `T` itself, so a failed `GetBoundingBox` gave a box of zeros with the error, and the
compiler did not make the caller check it. The owner chose on 2026-12-20 (answer Q4 A) that `QueryResult` gives no value when
it has an error, so the compiler makes each caller check; the answer approves the change of the public shape of
`Design.Contracts`. ADR-0278 records it.

`QueryResult<T>` has the constraint `where T : class`, and so have `QueryBus.Query`, `QueryBus.Begin`, `DocumentSession.Query`
and `JsonRenderer.WriteQueryResult`. A caller of a query with a result of a value type asks for `object` and reads the value
with a pattern or a cast. The preview of a proposal and `eng/bookcase-compare` read the box with a pattern, so a failed query
gives no box. About 45 callers in the tests changed. The handlers, the wire, the JSON of the hosts, the log and the replay do
not change. R-0028 closes: each of its nine findings is fixed or accepted by the owner.

**Proof.** `QueryResultShapeTests` (two tests): `QueryResult`, `QueryBus.Query` and `DocumentSession.Query` take a reference
type only; a failed query of a box gives null. One injection failed the tests: the constraint out of `QueryResult` (the test of
the shape). `A_Result_Of_Another_Type_Gives_E_QRY_RESULT_TYPE` now asks for a `Tessellation` in place of an `Aabb`. A clean
build gives 0 warnings; `dotnet test`, the write-set check and `eng/repo-gates` pass. Not verified: a client of the surface
library outside this repository that reads a box through `Query<Aabb>` does not compile now; no such client is known.

New tests: 2. The test list holds 4103 (2481 in `Design.Tests`, 405 in `Client.Core.Tests`, 1214 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 8 of 15. New diagnostic codes: 0. Open findings: 0 critical, 1 high, 3 medium and 19 low
(E13 is fixed). The failed runs since the entry v0.601: none. Run 50562176498 of the merge `c37e437a` of P0.248 on `main` and run
50562359593 of the branch of P0.249 (`01b9019e`) passed at attempt 1; TASK-0617 gets a line. The run of the merge `4e8d1a3e` on
`main` follows in the next entry.

## v0.603 — A read of the session gets a view of the Document that the end of the section closes (P0.251, TASK-0619)

Finding E19 of the codebase review of 2026-10-04 (R-0033): `DocumentSession.Read` gave the live Document and the writable event
sink, and `ReadGeometry` gave the live Document too. A reference that left the section was a reader with no lock, and a
function could append an event. The owner chose on 2026-12-20 (answer Q5 A) that a read of the session gets a read-only view of
the Document; the answer approves the change of the public shape of `Design.Contracts`. ADR-0279 records it.

`IDocumentView` in `Design.Contracts` holds the members of the Document that a reader can see, and `Document` implements it.
`IEventLog` holds `Snapshot` and `Count`, and `IEventSink` extends it with `Append`. `Read` takes a
`Func<IDocumentView, IEventLog, T>`, and `ReadGeometry` a `Func<IDocumentView, IGeometryBackend, T>`. For each call the session
gives a new `SectionView` and closes it when the section ends: after that, each member, each collection that it gave, each
enumerator and each indexer of the log throws `InvalidOperationException`. A copy that the function makes stays valid. The
exports, `Proposals.Add`, `GetFreeMotionsQueryHandler.Of`, `FeatureList.Of` and `LogOrder.Bodies` take the view; the internal
`SectionView.Live` gives the Document under an open view, for the cache of the feature list. The log, the events and the replay
do not change.

**Proof.** `DocumentSessionViewTests` (four tests): a view, a collection, an enumerator, an indexer of the log and the events that
leave `Read` throw at their next use, and so does a view that leaves `ReadGeometry`; a copy stays valid; `Read` gives the events
with no `Append`; the feature list of a view is the list of its Document. Two injections failed the tests: no close of the view
(the test of a reference that leaves), and the cache keyed on another object (the test of the cache). The guard found two tests
that kept a live collection out of the section (`GetConnectorsQueryTests` and `ProposedSheetTests`); they now copy it. A clean
build gives 0 warnings; `dotnet test`, the write-set check and `eng/repo-gates` pass. Not verified: the desktop window ran no
manual session; its reads of the session copy their values, and the window tests pass. `ReadGeometry` still gives the live
backend (ADR-0279, Consequences).

New tests: 4. The test list holds 4107 (2485 in `Design.Tests`, 405 in `Client.Core.Tests`, 1214 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 8 of 15. New diagnostic codes: 0. Open findings: 0 critical, 1 high, 2 medium and 19 low
(E19 is fixed). The failed runs since the entry v0.602: none. Run 50563144761 of the merge `4e8d1a3e` of P0.249 on `main` and run
50563567951 of the branch of P0.250 (`26442d7f`) passed at attempt 1; TASK-0618 gets a line. The run of the merge `15d16b0b` on
`main` follows in the next entry.

## v0.604 — The tests of the judge hold a failed read of a test file and the steps of the workflow (P0.252, TASK-0620)

Finding T37 of the codebase review of 2026-10-11 was open in part since TASK-0061: a failed read of a changed test file and
the steps of the workflow that build and run the judge of the write set had no test. A review agent turned the failure into a
skip in `eng/write-set-check/Judge.cs`, and each test of the judge passed. The judge and the workflow do not change.

**Proof.** `WriteSetJudgeTests` gets three tests: a failed read of a changed file under `Design.Tests/` is a failure, by
`ls-tree` and by `show`; the workflow builds the judge from `origin/main` or from the tip of `main` before the push, runs it with
`--range "$PUSH_BEFORE" --strict` on `main` and `--merge-base origin/main` on a branch, and exits with its code. Two injections
failed the tests: the skip of the review in `Judge.cs` (both cases of the failed read), and `--strict` out of the step of `main`
(the test of the steps). A clean build gives 0 warnings; `dotnet test`, the write-set check and `eng/repo-gates` pass. Not
verified: the test of the steps reads the text of the workflow; it does not run the workflow. The part of finding T32 on `main`
stays.

New tests: 3, on Linux only, as each test of the governance (ADR-0275). The test list holds 4110 (2488 in `Design.Tests`, 405 in `Client.Core.Tests`, 1214 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 8 of 15. New diagnostic codes: 0. Open findings: 0 critical, 1 high, 1 medium and 19 low
(T37 is fixed). The failed runs since the entry v0.603: none. Run 50564248074 of the merge `15d16b0b` of P0.250 on `main` and run
50564642866 of the branch of P0.251 (`872069ff`) passed at attempt 1; TASK-0619 gets a line. Run 50565690680 of this branch (`b851cff7`) failed in the count
of the tests on Windows and macOS: the floor gave 1823 off Linux, and the new tests run on Linux only; the floor gives 1820
now. The run of the merge `e7e00119` on `main` follows in the next entry.

## v0.605 — A run of the relaunch on the S23 Ultra shows the fix of the crash at a start (P0.253, TASK-0621)

Finding V141 of the codebase review of 2026-11-08 (high): the program of the phone crashed in native code in run 42433201851,
after Android destroyed the first activity during its start. TASK-0294 (v0.277) made the main function of a stale session wait
and not return (ADR-0079 item 5), but no run repeated the relaunch, so each later review kept V141 open. The program of the phone
does not change.

`eng/android/relaunch-loop.sh` starts the program, waits, starts it again with the flags NEW_TASK and CLEAR_TASK, which destroy
the first activity, and then reads the process and the crash buffer of the log. A rotation does not give the relaunch: the
activity is locked to portrait and handles each change of the configuration.

**Proof.** On the S23 Ultra (serial R3CW30FFPCP) with the APK of v0.604: 100 relaunches, 20 at each delay of 0.05, 0.2, 0.5, 1 and
2 seconds between the two starts. The stale session waited in 82 runs; in 18 runs at 0.05 seconds the first session had not
started yet. No run crashed or lost its process, and a screenshot after a relaunch shows the home view of "Start". V141 is fixed.
V143 (the race between the check of the turn and a new create) gave no crash in the same runs, and stays open as a window that no
run showed. Not verified: the emulator of the pipeline did not run the loop.

New tests: 0. The test list holds 4110 (2488 in `Design.Tests`, 405 in `Client.Core.Tests`, 1214 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 8 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 1 medium and 19 low
(V141 is fixed). The failed runs since the entry v0.604: run 50565690680 of the branch of P0.252, which the entry v0.604 names.
Run 50565386813 of the merge `e7e00119` of P0.251 and run 50567085537 of the merge `db58a5ec` of P0.252 on `main`, and run
50566424377 of the branch of P0.252 (`e6ce19b5`), passed at attempt 1; TASK-0620 gets a line.

## v0.606 — The steps of the phone that waited run by adb on the S23 Ultra (P0.254, TASK-0622)

On 2026-12-20 the owner asked for the findings that the phone can close. With the S23 Ultra on the cable and the APK of v0.604,
the session drove steps 1 to 7, 9, 11 and 12 of `docs/android-test-sheet.md` with `adb shell input`, and read each result by
screenshot and log. The program of the phone does not change.

**Results.** Steps 1, 2, 3, 4, 5, 7 and 11 pass. Step 6 passes for one finger; `adb` gives one pointer, so the pinch has no run.
Step 12 passes with each line of the sheet: 384 by 823 units at a scale of 3.75, a render median of 1.4 ms with a box and a
cylinder, an octahedron of 297992 triangles up in 176 ms, its 2316 edges in 913 ms, and a render median of 1.6 ms with it.
Step 9 does not agree with the sheet: a close from the recent apps destroys the activity and keeps the process, so a new start
takes the same document (ADR-0219 item 2). Register entry R-0104 asks the owner which result is correct.

**V250 is fixed.** On the home screen of "Start", the Back key of the system destroyed the activity ("the session keeps document
2"). The new start showed "Back to the document", and a tap on it gave the same box. The setting "Do not keep activities" did not
destroy the activity at the picker on this phone, so the run used Back; the session removed the setting after the run.
**V144 is fixed:** ADR-0079 item 5 calls the cause inferred, and the 100 relaunches of v0.605 gave no crash. V29 stays open in
part: the pinch with two fingers has no run, and `adb` input is not a finger.

New tests: 0. The test list holds 4110. Open entries: 9 of 15 (R-0104 is new). New diagnostic codes: 0. Open findings: 0
critical, 0 high, 1 medium and 17 low (V144 and V250 are fixed). No run failed since the entry v0.605: run 50610478426 of the
branch of P0.253 (`0e825261`) and run 50611184659 of the merge `4123e328` on `main` passed at attempt 1; TASK-0621 gets a line.

## v0.607 — The build output of the desktop holds no native file of a 32-bit runtime (P0.255, TASK-0623)

Finding V88 of the codebase review of 2026-11-06 (low): `Client.Desktop/bin/Debug/net10.0/runtimes/` held `win-x86`, `linux-x86`,
`android-x86`, `android-arm` and `linux-arm`, from the packages of SDL and of Dear ImGui. CLAUDE.md, determinism rule 5: no program
ships a file of 32-bit x86. The owner asked on 2026-12-20 for the findings of a desktop package.

`Directory.Build.targets` (new) removes the folders of `win-x86`, `linux-x86`, `android-x86`, `android-arm`, `linux-arm` and
`win-arm` from `runtimes/` of each output after the build, also a folder that an earlier build left. A filter of the copied items
needs an item kind that no gate reads, so the target removes folders. `Client.App.Tests/BuildOutputRuntimeTests.cs` (new, 2
rows) reads the output of the test project and of the desktop: no such folder, and `win-x64` present.

**Proof.** With an empty `Directory.Build.targets`, both rows failed; with the file, both passed. A clean build of `Client.Desktop` gives
`android-arm64`, `android-x64`, `ios`, `linux-arm64`, `linux-x64`, `osx`, `osx-arm64`, `osx-x64`, `win-arm64` and `win-x64`. V88 is
fixed. A desktop package (`dotnet publish`) does not exist yet.

**V249, one part.** On the S23 Ultra, a swipe along the ring of a selected box turned it: Move went to the end, and Dimensions,
"Face on face" and "Fix here" came into view (R50, v0.561). The arrow of a face and the dialog of "Export STEP..." still have no
run.

New tests: 2. The test list holds 4112 (2488 in `Design.Tests`, 405 in `Client.Core.Tests`, 1216 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 9 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 1 medium and 16 low
(V88 is fixed). No run failed since the entry v0.606: run 50618758996 of the branch of P0.254 (`83e26bde`) passed at attempt 1;
TASK-0622 gets a line.

## v0.608 — The answers of the owner on the thirteen questions of the open findings (P0.256, TASK-0624)

On 2026-12-20 the session put thirteen questions to the owner, one for each open finding that needs a choice, and the owner
answered "tout a" (all A). `tasks/TASK-0624-the-answers-on-the-open-findings.md` lists each answer. In order of work: the tests of
V84, V246, T209 and T207 (answer 11); T32 (1); E84 (2); E262 (7); V242 (8); E24 part 2 (3); C1 (4), whose removal of `IBRepOps` and
`IFeatureIdMap` from `Design.Contracts` the owner approved with an ADR; T143 (5); and the measures of P1 (6) and V15 (9).

Question 1 named by error the part of T32 that TASK-0057 fixed: a branch is judged from its merge base with `main`. The open part
is on `main`, where the job judges the commits of the push only; its correction judges each commit after the last commit of
`main` whose run passed.

**Closed without code.** E34 is accepted (answer 10): the C API of Manifold gives no version, and R-0036 closes. V143 is accepted
(answer 12): 100 relaunches showed no crash. R-0104 closes (answer 13): a close from the recent apps keeps the part, and step 9 of
`docs/android-test-sheet.md` now says so. R-0027 and R-0033 get a progress line.

New tests: 0. The test list holds 4112. Open entries: 7 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 1 medium
and 14 low (E34 and V143 are accepted). No run failed since the entry v0.607: run 50619791797 of the branch of P0.255 (`09800a4c`)
and run 50619409954 of the merge `e7fd8eb7` on `main` passed at attempt 1; TASK-0623 gets a line.

## v0.609 — The missing tests of the open findings V84, V246, T209 and T207 (P0.257, TASK-0625)

Answer 11 of the owner (TASK-0624): write the missing tests. Each new test failed on an injected fault and passed after the
restore.

**V84, fixed.** `WindowDispatchTests.Sketch_On_Face_And_A_Tap_Send_A_Datum_And_A_Sketch` arms "Sketch on face", taps the top of
the base through `WindowDispatch.TakeTap`, and finds one CreateDatum on `+z` and one CreateSketch in the log. The arm ends, and a
second tap sends nothing. Injection: the armed tap of `WindowDispatch` sent nothing; the test failed.

**V246, fixed.** TASK-0551 (ADR-0238) moved the dispatch and the taps of Turn, Snap and Joint into `WindowDispatch`, and
`WindowDispatchTests` drives them. The reviews since then name the structure tree and the count of the overlaps. Each is a function
that tests drive (`ConstraintTree.Of` and `ConstraintMarks.Read` in `ConstraintViewTests`, `OverlapCheck` in `OverlapStatusTests`),
and the host keeps one call of each, as for the screws of R51 that the review of 2026-12-13 accepted.

**T209, fixed.** Two new tests and two reasons:

- `HoleCommandTests.A_Rebuild_That_Removes_The_Face_Of_A_Hole_Gives_The_Hole_A_Fault`: a second hole on the bottom of a blind hole;
  a shorter extrude makes the first hole go through, and the second hole gets `W-FEATURE-REBUILD-FAILED` with "has no face" (ADR-0198
  item 6). Injection: a different text of `E-HOLE-FACE-NOT-FOUND`; the test failed.
- `WindowDispatchTests.The_Pad_Of_The_Angle_Keeps_Its_Text_When_The_Limit_Refuses_It`: a pivot with limits of a quarter turn each
  way; 135 degrees is refused with `E-JOINT-LIMIT`, and the pad stays open with "135" and the reason; 45 degrees closes the pad and
  logs one SetJointValue. `WindowUi.OpenTurnPad` is internal now for the test. Injection: the dispatch closed the pad after each
  send; the test failed.
- "No gizmo on a body that a joint holds" is replaced: ADR-0240 (R38b1) gives a held body the joint gizmo, and
  `JointGizmoTests.The_Host_Choices_Of_The_Gizmo_And_Of_The_Ring` holds the choice.
- `E-GEOM-FACES-FAILED` of the hole has no test. The checks before it refuse a mesh body and a body with a fault, and a Rotate that
  gives no turn is refused at its own command. The session found no sequence of commands that reaches the branch, so it stays a
  defence. **[Inferred]**

**T207, fixed.** A host in the environment Development has no limit for the subscribe frame (`DesignSurface`, History line of
ADR-0005). The test factory `WebApplicationFactory<Program>` gives each host that environment; a program in the environment
Production keeps 30 s, and the Kestrel test of the limit sets 200 ms. A module initializer in `Design.Tests` was the first form; the
write-set judge refuses it (finding T31), so the rule went into the surface. `TestHostSubscribeLimitTests` holds both sides.
Injection: the old registration; two of the four tests failed.

New tests: 7. The test list holds 4119 (2493 in `Design.Tests`, 405 in `Client.Core.Tests`, 1218 in `Client.App.Tests`, 3 in
`Client.OpenCv.Tests`). Open entries: 7 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 1 medium and 10 low.
No run failed since the entry v0.608: run 50620731176 of the branch of P0.256 (`2dbc4900`) and run 50620565598 of the merge
`4298815c` on `main` passed at attempt 1; TASK-0624 gets a line.

## v0.610 — On main the judge of the write set starts at the last commit that it passed (P0.258, TASK-0626)

Finding T32 (medium), answer 1 of the owner (TASK-0624). On `main` the job "Write set of the governing task" judged the commits of
the push only, so a green later push hid a refused earlier push. Now the base of the range is the newest commit of `main`, at or
before the tip before the push, whose job of the write set passed (ADR-0280). The step reads the last 30 completed runs of the
workflow on `main` with the token of the job, which has `actions: read` and `contents: read`. With no such run, or when the list
cannot be read, the base is the tip before the push, as before, so the step is never weaker than before.

A local run of the two calls on the real list gave the base `4298815c`, the newest commit whose job passed, before the tip
`5f9db334`, whose run was in progress. `WriteSetJudgeTests.The_Workflow_Runs_The_Judge_Of_Main_On_Each_Commit` holds the lines and
the permission; with the old step it failed. The first run on `main` after this merge must print the base; the next entry gives it.

Consequence: a refused commit on `main` keeps each later run of `main` red until a task acts (ADR-0280, consequences). A list of
accepted commits waits for a need.

T32 is closed. New tests: 0. The test list holds 4119. Open entries: 7 of 15. New diagnostic codes: 0. Open findings: 0 critical,
0 high, 0 medium and 10 low. No run failed since the entry v0.609: run 50621894012 of the branch of P0.257 (`d54f7e62`) and run
50621491167 of the merge `5f9db334` on `main` passed at attempt 1; TASK-0625 gets a line.

## v0.611 — The answers on E84 and V242: a broken journal and the read of the screws (P0.259, TASK-0627)

Answers 2 and 8 of the owner (TASK-0624), both A. One commit for each.

**E84, fixed.** The question of 2026-12-20 said that the journal stays whole when the write of a line succeeds and the flush and the
cut both fail. That was false: `DocumentJournal.Append` sets `Broken` before the cut, since TASK-0099. The answer A therefore holds
already. `DocumentFileTests.A_Failed_Cut_Says_That_The_File_Can_Keep_The_Line` now holds it: after the failed cut the journal is
broken, the next command is refused with `E-IO-WRITE-FAILED` before it writes (ADR-0015 item 4), and a save to a new file is refused
with `E-IO-SAVE-FAILED`. The file can keep the line, and the first refusal says so. Injection: the catch of the cut set `Broken` to
false; the test failed.

**V242, fixed.** TASK-0553 made the travel, the marks and the overlaps start a read only after an event that changes a shape, a place
or a joint (`ShapeChanges`). The read of the screws of R51 took the count of the log too, so a hide, a rename, a sheet, a requirement
or a group started a read that holds the serial section of the session. It now takes the count of `ShapeChanges` only; an event of a
screw counts there, and `JointGizmoTests.Only_A_Change_Of_A_Shape_A_Place_Or_A_Joint_Counts` holds it. The key is one line of the
frame of the host, which no test drives, as for the other reads of V246. A token that cancels a read when a command comes is not the
answer, and stays out.

New tests: 0 (two tests have new assertions). The test list holds 4119. Open entries: 7 of 15. New diagnostic codes: 0. Open
findings: 0 critical, 0 high, 0 medium and 8 low. No run failed since the entry v0.610: run 50622874017 of the branch of P0.258
(`86560580`) and run 50622578238 of the merge `27221833` on `main` passed at attempt 1; TASK-0626 gets a line. No codebase review is
due: no product milestone follows the review of v0.599. The first run of `main` after the merge of P0.258 (run 50623559292)
printed the base of its range, `27221833`, the newest commit whose job of the write set passed (ADR-0280).

## v0.612 — The session owns its command bus, and the Document holds it with no static table (P0.260, TASK-0628)

Finding E24 part 2 of the codebase review of 2026-10-04 (R-0033), answer 3 of the owner (TASK-0624): A. A static table of
`CommandBus` held the bus of each Document, and the public `DesignKit.CreateCommandBus` threw when a session existed (ADR-0281).

- The Document holds its bus: `Document.Claim` gives the Document to the first bus and refuses each later bus, and `Document.Bus`
  gives it. Both are internal, so the public shape of `Design.Contracts` does not change. The type is `object`, because
  `Design.Contracts` does not reference `Design.Core`.
- The static table is gone. `CommandBus.PlacedBy`, which the feature list reads (ADR-0193 item 9), reads the bus of the Document.
- The constructors of `CommandBus` and `DesignKit.CreateCommandBus` are internal. Only `Design.Core` and `Design.Tests` made a
  bus; a host gets the bus through its `DocumentSession`.
- The rule of E10 stays: a Document has one bus for its whole life.

`DesignHostingTests.Only_The_Engine_Makes_A_Command_Bus_And_The_Document_Holds_It` holds the three points. Injection: the old
`CommandBus` and `DesignHosting`; the test failed. R-0033 closes: each finding of it is corrected or accepted.

New tests: 1. The test list holds 4120 (2494 in `Design.Tests`). Open entries: 6 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 7 low. No run failed since the entry v0.611: run 50623871119 of the branch of P0.259 (`ba8ab4cd`)
and run 50623559292 of the merge `09bd9f76` on `main` passed at attempt 1; TASK-0627 gets a line. Two earlier pushes of that
branch were replaced by a force push: `1b35c717` was refused by the local judge after its commit (a chain with no pipefail), and its
run was cancelled before it ended.

## v0.613 — The reserved markers IBRepOps and IFeatureIdMap leave Design.Contracts (P0.261, TASK-0629)

Finding C1 of the codebase review of 2026-09-23 (R-0027), answer 4 of the owner (TASK-0624): A, with an ADR. The owner approved
this change of the public shape of `Design.Contracts` (ADR-0282).

- `Design.Contracts/Geometry/IBRepOps.cs` and `Design.Contracts/Geometry/IFeatureIdMap.cs` are gone. They were empty interfaces
  that no backend implemented and no handler asked for. No command, event or saved document named them.
- The three tests that asked a backend for them and got null are gone: two in `InProcessMeshBackendTests` and one in
  `ManifoldGeometryBackendTests`.
- `InProcessMeshBackendTests.No_Public_Interface_Of_The_Contracts_Is_An_Empty_Marker` refuses a public interface of
  `Design.Contracts` with no member. Injection: `IBRepOps` back; the test failed and named it.
- ADR-0001 item 2 and ADR-0012 name the two markers as removed, with a History line. The glossary and `docs/INDEX.md` no longer
  name them. The flags `BRep` and `FaceIds` of `BackendCapabilities` stay (ADR-0282 item 3).

New tests: 1, and 3 removed. The test list holds 4118 (2492 in `Design.Tests`). Open entries: 6 of 15. New diagnostic codes: 0.
Open findings: 0 critical, 0 high, 0 medium and 6 low. No run failed since the entry v0.612: run 50624841121 of the branch of
P0.260 (`de7fdf38`) and run 50624553345 of the merge `34dda2ee` on `main` passed at attempt 1; TASK-0628 gets a line.

## v0.614 — The order of assembly decides a convex prism in a passage before the sweeps (P0.262, TASK-0630)

Finding E262 of the codebase review of 2026-11-29 (R-0089), answer 7 of the owner (TASK-0624): A. A round pin in a through hole
needed 5,458,464 tests of the sweeps of `CheckAssemblyOrder`, and the order was refused with `E-CHECK-WORK-LIMIT` (ADR-0283).

- `Design.Core/Queries/PrismPassage.cs` finds a prism: a convex solid whose faces are parallel or perpendicular to one axis and
  whose vertices are on its two ends. A cylinder is a prism along its axis; a box is a prism along x.
- Before the sweeps, each pair of a prism and another body gets the rule of a passage. When the section of the prism, extended
  along its axis over both bodies, shares no volume with the other body, that body never stops the prism along the axis, and it
  stops the prism across the axis when the swept convex hull shares a volume with it. The pair then has no sweep.
- A stuck part gets the distances of those stops from the sweeps, under the same bound of work.
- A prism that already shares a volume with the other body stops at 0 in each direction that reaches it.

The pin of radius 2.5 of E262 now gets a complete order: the plate leaves up, and the pin is the base. The pin of radius 3 is
stuck at 0, because its facets go past the facets of the hole. Three tests replace the test of the refusal. Injections: the rule
off (the pin test failed with the refusal), and the distances of a stuck part not computed (the peg test failed). R-0089 closes.

New tests: 3, and 1 removed. The test list holds 4120 (2494 in `Design.Tests`). Open entries: 5 of 15. New diagnostic codes: 0.
Open findings: 0 critical, 0 high, 0 medium and 5 low. No run failed since the entry v0.613: run 50625986591 of the branch of
P0.261 (`0260e471`) and run 50625696802 of the merge `9b33930a` on `main` passed at attempt 1; TASK-0629 gets a line.

## v0.615 — The pause of the snapshot of a new subscriber is measured, and the snapshot stays under the lock (P0.263, TASK-0631)

Finding P1 of the codebase review of 2026-09-23 (R-0027), answer 6 of the owner (TASK-0624): A, measure first, and move the
snapshot out of the lock of the broadcaster only if the pause is long.

- A test program that was not kept timed `SnapshotProjector.Project` seven times on Documents of N boxes, in a Release build on
  the computer of the owner (Windows, x64). Median and largest time: 100 bodies, 0.04 ms and 4.8 ms; 1,000 bodies, 0.29 ms and
  0.37 ms; 5,000 bodies, 0.90 ms and 9.7 ms. The largest time of a series is its first call, with the compile at run time.
- `Project` reads the records of the Document only, not the meshes, so the count of bodies sets the time.
- The pause is short against a frame of 16 ms, so `EventBroadcaster.AttachAndPrime` does not change. R-0027 closes: E5, E6, E12,
  V4, T2 and C1 are fixed, and P1 is measured and accepted.

New tests: 0. The test list holds 4120 (2494 in `Design.Tests`). Open entries: 4 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 4 low. No run failed since the entry v0.614: run 50627191595 of the branch of P0.262
(`abc6ae3b`) and run 50626685830 of the merge `6fd9cfd0` on `main` passed at attempt 1; TASK-0630 gets a line.

## v0.616 — The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames (P0.264, TASK-0632)

Finding V15 of the codebase review of 2026-10-13, answer 9 of the owner (TASK-0624): A, measure first, then use the memory of
the device with a staging copy (ADR-0284).

- The setting `Desktop:Measure` runs the measure of the phone (`PhoneMeasure`) in a new part document of the desktop and writes
  its lines to the standard error. A value that is not true or false stops the start.
- `GpuBuffer.InDeviceMemory` fills a buffer in the memory of the device through a staging buffer and one copy. The CPU cannot
  read or write it. `GpuMesh` puts its vertices, its indices and its edge lines there; the buffers that the CPU writes at each
  frame stay in the memory that the host sees.
- The measure, on the computer of the owner (NVIDIA GeForce RTX 4070 SUPER, Release build, two runs of each build): the frames of
  the box, the cylinder and the octahedron of 297,992 triangles went from a median of 0.8 ms (95th percentile 1.0 ms to 1.1 ms)
  to 0.6 ms (0.7 ms). The upload of the octahedron stayed at 13 ms to 17 ms.

`DeviceMemoryTests` holds the copy and the setting. Injections: the copy left out (the bytes differed) and the setting not read
(the start did not stop); each test failed. V15 is closed as answered; the wait for an idle device at each consumed body, one
allocation for each buffer and the frames with no limit stay, because the measure shows no need now.

New tests: 2. The test list holds 4122 (1220 in `Client.App.Tests`). Open entries: 4 of 15. New diagnostic codes: 0. Open
findings: 0 critical, 0 high, 0 medium and 3 low. No run failed since the entry v0.615: run 50628319859 of the branch of P0.263
(`560ada9e`) and run 50628006813 of the merge `6a1ae168` on `main` passed at attempt 1; TASK-0631 gets a line.

## v0.617 — A gate follows each value that becomes a diagnostic code back to a registered code (P0.265, TASK-0633)

Finding T143 of the codebase review of 2026-12-13. Answer 5 of 2026-12-20 first recorded A (a type for a code); the owner then
chose B on 2026-12-20: keep the string, and add a semantic gate (ADR-0285). `Design.Contracts` does not change.

- `CodeFlow` starts at each property or field of type string whose name ends in `Code` in the Engine projects, and goes back
  through each argument, assignment, initializer, return, conditional, `??`, `?.` and switch. Each value at the end must be a
  registered code or null. The gate reads 563 values and finds 0, and it fails below 400 values.
- `DiagnosticsRegistryGateTests.Each_Value_That_Becomes_A_Code_Is_A_Registered_Code` runs in `Design.Tests` and in `repo-gates`.
- `ConstantStrings` kept the mark of a project in work after its compilation, so `Design.Core` did not get `Design.Contracts`
  when `Design.Api.Http` came first, and its names did not bind. The first run of the walk read 174 values for that reason. The
  mark now goes; each gate that reads `ConstantStrings` passes.

Injection: `DiagnosticCodes.GeomInvalidParam.Replace("PARAM", "PARAMS", ...)` in `CreateBoxCommandHandler` failed the new gate
and passed the gate of the parts of a code. `CodeFlowTests` holds 5 forms that pass and 8 forms of T143 that each give one
finding. T143 is closed.

New tests: 14. The test list holds 4136 (2508 in `Design.Tests`). Open entries: 4 of 15. New diagnostic codes: 0. Open
findings: 0 critical, 0 high, 0 medium and 2 low. No run failed since the entry v0.616: run 50630186272 of the branch of P0.264
(`aff3989f`) and run 50630888156 of the merge `09b86d74` on `main` passed at attempt 1; TASK-0632 gets a line.

## v0.618 — The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step (P0.266, TASK-0634)

The roadmap order has no row, and the owner said "next" on 2026-12-20. This task takes the open register entry R-0103 (ADR-0286,
which amends ADR-0265 item 2).

- At the commit of a `MakeIndependent`, the bus records the sketches and the frames of the datums of the Document, with the
  place of the entry in the log as the key, as it records the placements of a step. The type `FrozenState` is internal to
  `Design.Core`; `Design.Contracts` does not change.
- The feature list keeps the state of each such step, and `FeatureGraph.Frozen` gives it. The owned kernel builds the frozen body
  with the sketch of each extrude and the frame of each datum of that state.
- Before the change, two moves of the points of the sketch of the source after the step gave a kernel box of 100 to 120 and a
  backend box of 100 to 110. Now both give 100 to 110, also after an Undo and a Redo of the move and after an open of the file.

Injection: the feature list did not keep the state; the new test failed. R-0103 is closed.

New tests: 1. The test list holds 4137 (2509 in `Design.Tests`). Open entries: 3 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. No run failed since the entry v0.617: run 50679036270 of the branch of P0.265
(`cb0199da`) and run 50679910208 of the merge `db1399e7` on `main` passed at attempt 1; TASK-0633 gets a line.

## v0.619 — Each number of the outputs of a command and of the result of a query declares its unit (P0.267, TASK-0635)

The roadmap order has no row; this task takes the open register entry R-0053, whose exit the owner chose on 2026-11-09
(ADR-0287, which amends ADR-0060 items 2 and 7).

- The vocabulary gets `volume` (`UnitKinds.Volume`), a volume in the cube of the length unit of the document. This is the change
  of `Design.Contracts` that the answer of the owner covers.
- 19 numbers and integers of 10 handlers declare a unit: `CalibrateImage.scale`, the six fields of `GetBoundingBox`,
  `GetBodyInfo.distance`, `GetDistance.distance`, `GetTessellation.vertexCount` and `triangleCount`, `GetSketch.freedom`,
  `CheckPrintMeasures.contacts`, `GetMassProperties.volume`, `GetAngle.cosine` and `sine`, and `GetSheet.width` and `height`.
- `SchemaEndpointGateTests.Each_Number_Of_An_Output_Or_A_Result_Declares_One_Unit_Of_The_Vocabulary` holds the rule. A number
  inside an object or an array of a result waits for the nested schema of ADR-0013.

Injection: `GetDistance.distance` with no unit failed the new gate. R-0053 is closed.

New tests: 1. The test list holds 4138 (2510 in `Design.Tests`). Open entries: 2 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Since the entry v0.618, run 50681502716 of the branch of P0.266 (`80678e16`) failed at
attempt 1: the upload of the artifact of the determinism hash of the macOS gate timed out; attempt 2 passed. TASK-0634 gets a
line.

## v0.620 — The tap of computer use on Reject works, and R-0100 closes as not reproduced (P0.268, TASK-0636)

The owner asked for R-0100 on 2026-12-21. The Release build of v0.619 ran with a proposal from `POST /proposals`. With full
control of the screen, computer use tapped Reject three times: the reasons opened, closed and opened again. A tap on "Wrong value"
rejected the proposal, and the server recorded the reason `wrong-value`. The background clicks of computer use do not reach the
window, which takes real input only. `WindowUi.Proposal.cs` has no change since the run of R45 of 2026-12-17, so the cause is
not found; a click that arrives two times opens and closes the list, which fits what the run saw. The owner accepted the close
as not reproduced. No code changes.

New tests: 0. The test list holds 4138 (2510 in `Design.Tests`). Open entries: 1 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. No run failed since the entry v0.619: run 50683178170 of the branch of P0.267
(`a3dcf954`) and run 50683888671 of the merge `a16d3a27` on `main` passed at attempt 1; TASK-0635 gets a line.

## v0.621 — The phone opens and saves a project file through the document picker of Android (R34, TASK-0508)

The branch of R34 of 2026-12-04 is merged onto `main` at `b489d78b`. The conflicts keep the kept document of ADR-0219, the
proposals of the session and the file menu of `main`. An open on the phone copies the content address to a private working file;
"Save" and "Save as..." write that file to the address. The phone writes the document at the pause of the activity, at the
background, at the end and before a change of document. The run of step 17 on the S23 Ultra on 2026-12-21 found two gaps, now
fixed. The provider of the downloads gives a number as the name, so the phone asks the provider for the name (ADR-0205 item 9).
SDL holds the session while the activity is paused, so the pause of the activity writes the document (item 11). Step 17 then
passed: Save as, Save, the write at the pause and in the background, and Open project with the saved document. The session ran
the phone by adb with the owner's permission of the day. R-0056 closes.

New tests: 10. The test list holds 4148 (2510 in `Design.Tests`). Open entries: 0 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. No run failed since the entry v0.620: run 50791619958 of the branch of P0.268
(`3e1c425f`) and run 50792744369 of the merge `b489d78b` on `main` passed at attempt 1; TASK-0636 gets a line. Run 50800932662 of this branch (`0ae9db83`) failed: two tests of
`PhoneLifecycleTests` read the old text of `OnPause` and of the end of the session. The end keeps its pinned form, and the test
now pins the write at the pause; an injection that removes the write makes it fail.

## v0.622 — The first pages for the owner exist, and the documents hold no known false sentence (P0.269, TASK-0637)

The owner approved the first step of the review of the documents on 2026-12-22. No program changes.

- `README.md` is the first page of the repository, in French and in English, with a picture of the window.
- `docs/fr/ce-que-l-app-sait-faire.md` says for each function if the window has it, only an agent has it, or it does not exist.
  The window uses 45 of the 69 commands and 13 of the 33 queries.
- `docs/fr/ou-on-en-est.md` gives the stage, the decisions of 2026-12-22, what waits for the owner and the known faults.
- `.ignore` keeps the tasks, the reviews, the archive and the history map out of a search with ripgrep. A search that names one
  of these folders reads it.
- The false sentences that the review of the documents found are corrected in 13 files, for example the five jobs of `ci.yml` and
  the folder `Client.App/Ui/`. The charter does not change: one sentence about `Design.Api.Http` waits for the owner.

Three known faults of the checks are now on the page of the owner, and no code corrects them yet: the check of the gap skips two
bodies that touch and passes, the check of a screw passes a very short engagement, and the checks of a screw and of its tool skip
an imported mesh with no message.

New tests: 0. The test list holds 4148 (2510 in `Design.Tests`). Open entries: 0 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Since the entry v0.621, run 50803236852 of the branch of R34 (`89880664`) passed at
attempt 2, and run 50807585974 of the merge `ad691f6c` on `main` passed at attempt 1.

## v0.623 — The new charter of one page is in force, with its limits and the table of the old numbers (P0.270, TASK-0638)

The owner validated a charter of one page on 2026-12-22, and he put it in force on 2026-12-23 (ADR-0288). No program changes.

- `docs/fr/charte.md` holds the validated text, with the five changes that his answers gave. `docs/CHARTER.md` holds the same in
  English. If the two differ, the French text wins.
- `docs/limits.md` holds what the project does not do now, what the promises do not hold yet, the rules of construction and the
  platforms. It names the 24 commands that have no place in the window.
- `docs/charter-numbers.md` gives the new place of the 21 objectives, the 16 anti-objectives and each other part. A citation of an
  old number stays valid. `docs/archive/charter-of-2026-09-20.md` holds the complete old charter.
- We write the simulation ourselves, and a free program only checks the numbers in our tests. The rounds of a part can meet in a
  square corner, with one radius for each step. Electricity is in the plan. ADR-0288 amends ADR-0058, ADR-0118, ADR-0126, ADR-0157,
  ADR-0207 and ADR-0208.
- `ObjectiveReferenceGateTests` reads the old numbers in the table. It now checks the ten promises in the two languages and the
  number of each cited promise, and a line of the list "Next" can cite a promise. `SupportedPlatformsGateTests` reads the platforms
  in `docs/limits.md`. Eighteen planted violations each failed a gate.
- No code of the app starts before the owner says that the whole plan is finished. `CLAUDE.md` says so.

A refusal of `Design.Api.Http` for an address other than localhost still names the section "Target consumers" of the old charter.
Some comments of the code name other old sections or numbers of `docs/CHARTER.md`, and `docs/charter-numbers.md` gives their new
place. Register entry R-0105 holds them, with four lines of the roadmap that still follow the old plan.

New tests: 3. The test list holds 4151 (2513 in `Design.Tests`). Open entries: 1 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Since the entry v0.622, these runs failed at attempts 1 and 2 only because GitHub gave no
macOS runner: run 51141922927 (`fced1f4a`), run 51149843522 (`0c825c8b`) and run 51181493315 of the merge `d617d28f` on `main`. The
comparison of the determinism hashes did not run in them. Run 51149333252 (`cdeb11a0`) failed at attempt 1 for the same reason and
for the write set: TASK-0637 was Done before and after the commit, so it governed no change. Run 51177863191 of `0c825c8b` passed at
attempt 1. A correction of the entry v0.621: run 50792744369 of the merge `b489d78b` failed at attempt 1, with no macOS runner, and
passed at attempt 2.

## v0.624 — The charter names no person and no company (P0.281, TASK-0639)

The owner read the charter in `main` and corrected it on 2026-12-24. No program changes.

- "Purpose" now says that this is an open-source project where a person can learn, and that it must also be useful. The sentences on
  work for a company and on applications for 3D printing leave the text, so old objective 1 has the state "Left".
- The name of a person leaves the French charter and the French state page. "L'auteur" is the person who directs the project. The
  table of the changes no longer gives the numbers of the questions.
- `README.md` says "open source" and no longer "personal".
- "The present stage" leaves the charter, because a charter says what lasts. The section "Order" of `docs/roadmap.md` and the page
  `docs/fr/ou-on-en-est.md` give the stage. Item 1 of ADR-0288 says so.

New tests: 0. The test list holds 4151 (2513 in `Design.Tests`). Open entries: 1 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Since the entry v0.623, run 51438539407 of `77f14c9c` failed at attempt 1 on the emulator:
"after the picker: the engine drew no frame in 60 seconds". That commit changed no program. Run 51440570925 of the same commit
passed, and run 51442622204 of the merge `084e8ec2` passed. The cause is not known.

## v0.625 — The owner gave the go, and the order of work and the tool of the two lanes are in the repository (P0.271, TASK-0640)

The owner said on 2026-12-24 that the plan is finished, and he gave the go (ADR-0289, which amends ADR-0288 item 10). The code of
the app can start. No program of the app changes in this entry.

- `docs/design/order.md` is the order of work: 338 rows in two lanes, their needs, the shared files, the seven stops and the rules
  of the run. `docs/design/lane/` holds its data, and `render.js` there writes the file. Row P0.272 adds the sheets that the rows
  name.
- `eng/lane/lane.js` keeps one lock for each lane in the folder `lanes` of the common git folder. A second session cannot take a
  live lane. A lock is dead after 45 minutes, and the old session then fails at `lane.js mine`. `lane.js next B` prints the next
  free row, and `lane.js start` opens it. A row waits for its needs, for the shared files that an open row of the other lane holds,
  and for the visit of the owner at the stop row that it needs. `parked-rows.json` holds the five rows that wait for the key of
  the owner or for a print of his own wish.
- `eng/lane/restart.js` is the program of a scheduled task of the PC. It starts no session for a lane that is alive or that waits,
  and it still starts the other lane. The scheduled task itself does not exist yet: the owner makes it with a session.
- The review gate counts a row of the order as a product milestone: `B1.1` counts, and `B1.0` does not.
- `CLAUDE.md` gives the date of the go and the file of the order. It says that another agent accepts a decision during the run on
  three conditions, and that a ledger entry is permanent with two exceptions: the rename of P0.286 and a cleaning row.
  `docs/fr/choix-faits-sans-toi.md` lists each choice that an agent makes for the owner.
- A correction: `CLAUDE.md` said that a new command changes no file outside `Design.Core/Commands/` and `HandlerCatalog.cs`.
  The gate that it named fails only when a host names a command or a query. The sentence now says so.

The first form of the tool had 22 findings from another agent: three high. A list `done.json` that did not parse was read as empty
and lost its rows, `next` gave only one row, and a test became red when the owner was absent. The tool was written again. Then 41
planted faults in copies of the tool, of the restart program and of the order each made a test of `LaneToolTests` fail, and 15
copies with no fault passed. `[BS]\d+\.\d+` in the expression of the gate made 3 cases fail.

Not shown: no real session was started by `restart.js`. The gate `AffectsCitationGateTests` fails in a checkout that holds old
worktrees in `.claude/worktrees/`, because it reads their files. It passes in a clean checkout.

New tests: 37. The test list holds 4188 (2550 in `Design.Tests`). Open entries: 1 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Run 51476469510 failed at attempts 1 and 2: GitHub gave no macOS runner.

## v0.626 — The gate of the citations does not read the worktrees of other sessions (P0.290, TASK-0641)

`AffectsCitationGateTests` read the worktrees in `.claude/worktrees/`, which Git ignores. In the root checkout it gave 1025
offences, all of older commits. The gate now leaves `.claude/` out, as four other gates do. The two lanes can then use worktrees in
that folder. No program changes.

New tests: 1. The test list holds 4189 (2551 in `Design.Tests`). Open entries: 1 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Run 51652191038 of `b61ff519` passed at attempt 1.

## v0.627 — Two scheduled tasks of the Claude app start the lanes again (P0.291, TASK-0642)

A scheduled task of Windows could not start a session: the program of Claude on the PC is not signed in, and the name of its folder
changes at each update of the app. The owner said yes to two scheduled tasks of the Claude app on 2026-12-24 (Q82; ADR-0289
item 6). No program of the app changes.

- `lane.js due` is the first command of a session that such a task starts. It takes the lane and prints the session number. It
  exits with 2 when no session is necessary: a session holds the lane, or the lane waits and no row is free. A lane that waits
  gets one session each 24 hours all the same. It exits with 1 at an error, and the lane is not taken.
- `eng/lane/restart.js`, which v0.625 added, and its tests leave.
- Three reviews by other agents examined the tool of v0.625 and this change. The first one had 12 findings, two of them high. The
  second one had 24, one of them high: `docs/design/order.md` did not tell a session to run `lane.js done`, so no row could close.
  The third one had 17 on the corrected tool, two of them high: a row that a session could not take, such as a proof with no
  phone, hid each free row after it, and a `take` in a wrong worktree or a damaged file closed a lane for ever. Each one is
  corrected, except the case of two programs that remove one old folder `mutex` in the same instant.
- The tool now reads `done.json` of `origin/main`. Before, a row started when its need was Done in a branch only, a merge that was
  taken back held its row for ever, and an older worktree took a row two times.
- The tool keeps the folder of each lane and refuses another one. A repair, which is not in the plan, names its shared files, and
  a repair of a red main waits for no row. No row starts before P0.286 when P0.286 can start.
- `next` and `wait` take the rows that the session cannot take now. `leave` keeps the name of the branch, and the other lane does
  not make this row again. When main changed the rows, an older worktree takes main first.
- The rule on a cut row changed: the old number keeps the rest. Before, the rows that need it started without the rest.

The real tool played the real rows from the first to the last in a copy of the data, four times: with no
failure, with rows that fail, and with visits of the owner that come 120 to 300 hours late. It broke no rule, and each row that was
left had a parked row before it. 98 planted faults of 98 made a test of `LaneToolTests` fail, and the copies with no fault passed.
No real scheduled session is shown.

New tests: 25, and 8 leave. The test list holds 4206 (2568 in `Design.Tests`). Open entries: 1 of 15. New diagnostic codes: 0. Open
findings: 0 critical, 0 high, 0 medium and 2 low. Run 51654552394 of `8f63beb2` failed on Windows: a test of `restart.js` could not
delete a folder that its program still used, and this test left. GitHub gave no macOS runner to this run. Run 51655133029 of
`5f2c6d7c` failed: the download of the Android tools stopped before its end. Run 51654063420 of `f112630f` on main passed at
attempt 2, after a first attempt with no macOS runner.

## v0.628 — A merge waits for the quick check of the PC, and GitHub runs each test after the merge (P0.292, TASK-0643)

The owner decided on 2026-12-24 that a task merges as soon as the quick tests pass on his PC (ADR-0290). Before, a task waited for
the run of its branch on GitHub: about 7 minutes, and more than 15 when GitHub gave no macOS runner. No program of the app changes.

- `node eng/quick-check/quick-check.js` builds, then it runs the gates and the tests that the change touches at the same time. For
  a change of the drawing code it took 58 seconds on the PC of the owner. For a change of documents it runs the gates only.
- `eng/quick-check/slow-tests.txt` lists the slow tests with the files that each one proves. The quick check runs one only when the
  change touches these files. A file that no rule knows runs each test.
- `eng/repo-gates` takes `--part i/n`. Four parts at the same time take about 26 seconds, against 75 seconds for one.
- A push starts the pipeline on `main` and on a branch `ci/<name>` only. While one run goes on, only the newest push waits.
- On Linux the step "Test" leaves out the gates that the job of the write set runs in the same run. That job runs them also when its
  judge refused a commit.
- `eng/quick-check/readers.txt` lists the tests that read files of the repository as text. Such a test runs when one of its files
  changes.
- The quick check compares the number of tests with `eng/test-floor.txt`, and a skipped test is a fault. The tests that need files
  of the owner do not run in it.
- On `main` the judge, the range and the gates start at the same commit, the last one that the judge passed (amends ADR-0280).

The first run of the quick check found a fault of this change: three files cited ADR-0290 before the record existed. The trial run
51667566065 on a branch `ci/p0292` found a second one: the counts held the four tests that need files of the owner. Two reviews by
other agents gave 19 findings, and this change corrects each of them.

New tests: 39. The test list holds 4245 (2607 in `Design.Tests`). 27 planted faults of 27 made a test fail. Open entries: 1 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Run 51664561231 of `5dd887bf` and run 51664845361 of `478fe3be` on main passed.

## v0.629 — The plan, its sheets and the accepted mock-up are in the repository (P0.272, TASK-0644)

The owner accepted the plan on 2026-12-24, and his go permits it in the public repository without his name and without his own
projects. Before, the sheets that `docs/design/order.md` names were only on his computer. No program of the app changes.

- `docs/design/README.md` is the first page: what to read, in which order, and which text wins when two differ.
- `docs/design/` holds the plan in French for the owner, the names (`registry.md`), the five objects with their right answers and
  their planted faults (`objects.md`), the window (`screens.md`), 13 sheets, the accepted mock-up and its pictures.
- The 127 findings of the review of the plan are applied or closed. `docs/design/review-2026-12-24.md` keeps them as a record.
- `docs/roadmap.md` has one line for each of the 338 rows of the order.
- The rule for a gap with a making is in one place: when the best class does not stay in the range, the word is "refusé".
- A proof on three systems does not hold a merge: the run of `main` after the merge gives it (ADR-0290).
- The message of the refused address and the comments that named the old charter have their new places. R-0105 is closed.

The entry v0.326 says that electrical schematics have no date. The plan now gives them rows: S5, S9 and S10.

Seven agents applied the findings. Two fresh readers and a last one then read the result. The first reader knew only the repository,
and it named the next row of each lane and its stop rule. The numbers of the sheets were not all calculated again.

New tests: 0. The test list holds 4245 (2607 in `Design.Tests`). Open entries: 0 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Run 51668908048 of `478fe3be` on main passed. Run 51671519496 of `943cfda1` goes on.

## v0.630 — Four lanes work at the same time, two for each list of rows (P0.294, TASK-0646)

The owner asked for four lanes on 2026-12-24, because two sessions use a small part of the resources that he has (ADR-0291). The
lanes B and B2 take the rows of the boxes, and S and S2 take those of the calculation. No program of the app changes.

- The tool of the lanes sees the rows, the shared files, the folder and the repairs of each other lane.
- A row of a block that no other lane has open goes first, because two rows of one block often change the same files.
- A lane whose list has no row left for it helps the other list. A lane with an old tool must take `main` first.
- Each lane has its own numbers of tasks, decisions, repairs and register entries (`docs/design/order.md`, section 4).
- The play of the 338 rows needs 108 steps with four lanes, against 190 with two. A review of the code now takes a lane in this play.
- A review of the code starts after 9 counted rows, not 12, because three other lanes merge rows while it runs. The limit stays at 15.

The lanes B2 and S2 start in the evening of 2026-12-24. No session worked in them yet, and their two scheduled tasks do not exist: they
need the permission of the owner. Without the tasks, a person starts these lanes.

A review by another agent found 9 faults, and this change corrects each of them. The worst: the tool saw the preparations of the two
lists as one block, so lane B left its own preparations for later.

New tests: 15. The test list holds 4260 (2622 in `Design.Tests`). 20 planted faults of 20 made a test fail. Open entries: 0 of 15.
New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low. Run 51671519496 of `943cfda1` and run 51672125688 of
`354bd337` on main passed.

## v0.631 — The triangles of a hole follow a new size of a box or of a cylinder (P0.295, TASK-0647)

After `SetBoxSize` or `SetCylinderSize`, the triangles kept a hole at its old height, with no message. A blind hole on the top of a box
could become a closed cavity in the window and in the STL file. A second fault: a box or a cylinder with a new size went back to its first
size in the triangles, also with no message, when a later edit changed another part of the same body. The exact solid and `GetMassProperties` were correct. ADR-0198,
item 6, already asked for the correct result, so the code changes and the decision does not.

- The rebuild of a hole reads the new size of its body.
- A box or a cylinder with a new size keeps this size in each later rebuild (ADR-0245, item 3).
- An old project with one of these two faults opens with the correct triangles. `docs/fr/choix-faits-sans-toi.md` tells it to the owner.
- Three findings that this change does not correct are in the register: R-0106 (the length of a chain), R-0107 (a bar in a hole) and
  R-0108 (an independent copy in a Union).

New tests: 5 (two tests, with three shapes and two shapes). The test list holds 4265 (2627 in `Design.Tests`). Each of the five failed
before the correction. The review by another agent found the second fault. Open entries: 3 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and
2 low. Run 51672125688 of `354bd337` on main passed. The run of `ba49a69c` goes on.

## v0.632 — The three programs that check our numbers have a pin and a checked download (P0.282, TASK-1200)

We write our own calculation of motion, strength and electric boards, and free programs check it, only in our tests. A program of
another version gives other numbers. So `eng/judges/` now holds the pin of each one, and it refuses each other file (ADR-0600, which
amends ADR-0207 item 8). No program of the app changes.

- `eng/judges/get.js` downloads MuJoCo 4.2.0, CalculiX 2.24 or KiCad 10.0.9 from its maker, compares the size and the SHA-256, and only
  then unpacks. The unpacked program must have its own pinned SHA-256 and print the pinned version.
- `eng/judges/check.js` says what is on the PC, with no network. A program that is absent never counts as a pass.
- On the PC of the owner, MuJoCo prints 4.2.0 and CalculiX prints 2.24. The file of KiCad has its checksum and the valid signature of
  its maker. It is not installed: S9.15 does it.
- CalculiX has no published checksum. Its pin comes from the first download, so nothing proves that first file. Of its three solvers, only
  `ccx_i4_static.exe` needs no library of Intel.
- No judge solved a case yet: the rows S2.7, S8.13 and S9.15 do it.

A review by another agent found no critical and no high fault. It gave 4 medium and 9 low findings, and this change corrects each one.
The most important: a changed program in the unpacked folder still counted as the pinned one.

New tests: 12, with 16 cases in Node.js. The test list holds 4277 (2639 in `Design.Tests`). 50 planted faults of 50 made a case fail.
Open entries: 3 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low. Run 51677655338 of `ba49a69c`
on main passed at its second attempt, because GitHub gave no macOS runner to the first one. Run 51680107455 of `654170fc` goes on, for the same reason.

## v0.633 — A folder starts the desktop with a double click, with no .NET on the PC (P0.276, TASK-1600)

The desktop started only from a console, with an installed .NET. Now `node eng/windows-folder/make-windows-folder.js` makes the folder
`artifacts/3DEngine`, with a shortcut and the program. A person can copy the folder to each place on Windows x64.

- The program of the folder has no console. `dotnet run` keeps its console.
- With no console, a failed start shows its reason in a message box: the port is in use, the file does not open, or the PC has no
  Vulkan. The box comes after the port and the file are free. A project that lost its last change says it before the window opens.
- A script that reads the error output gets the text and no box.
- The command downloads nothing. It refuses a 32-bit file, a cut file, an absent file, a console and the need of an installed .NET.
- The folder holds the list of its files. A file that is not in the list stops the command, so it does not remove a file of a person.
- No setting of Windows changes: no menu entry and no type for the `.3de` files.

Proof on the PC of the owner: a copy outside the repository, with a space and an accent in its path, started through its shortcut with
no `dotnet` on the path. It used its own .NET and opened a `.3de` file. No PC without .NET was tried. Only runs by hand prove
the real message box, the check inside the command and the removal of the folder of work.

For B16.4: a zip can remove the read-only mark of the shortcut, and a later copy can then start the program of the first folder.
A `.3de` file that a person drops on the program is ignored with no word, because only `--file` opens one. `StartMessage.cs`
exists already, and the script is in `eng/windows-folder/`. The texts of a failed start are in English until P0.278.

A review by another agent found 2 high, 2 medium and 6 low findings, then 1 medium and 5 low ones on the corrections. The most
important: the command could delete a file of a person in the old folder. New tests: 37 (30 in `Design.Tests` and 7 in
`Client.App.Tests`). The test list holds 4314 (2669 in `Design.Tests`). 35 planted faults of 35 made a test fail. Open entries:
3 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low. Run 51677655338 of `ba49a69c` on main passed.
Run 51680107455 of `654170fc` goes on.

## v0.634 — Projects that v0.622 wrote open at each test with the same design (P0.273, TASK-0800)

No test opened a file that an older version wrote. So a removed command, or a changed result, stayed silent. No program of the app
changes.

- `testdata/projects/` holds eight projects that the program of v0.622 wrote (`d617d28f`), each with the design that v0.622 read from it.
  They hold each of the 69 commands of v0.622, an undo and a redo of each kind of record, a group of commands, and four real faults.
- `OldProjectTests` opens a copy of each project and compares the records, the boxes, the volumes, the triangles, the joints, the screws
  and the lines of the sheets, bit for bit. New information is no difference, and neither is the text of a sentence.
- Without the handler of a command, the test names the file and the step: "shapes.3de does not open: E-IO-LOAD-FAILED: The entry of
  version 32 names the command Hole@1, which this engine does not have."
- The setting `ENGINE_OLD_PROJECTS` names one more folder, for copies of the projects of the owner. The folder has no name yet, so no
  project of the owner was opened.
- The test holds no answer of a check (screw, tool, gap), because milestone 1 makes the checks stricter.

All eight projects gave the design of v0.622 at v0.633. The correction of v0.631 changes a design that no file holds: a hole in a box
or in a cylinder that gets a new size after the hole. `HoleCommandTests` holds that case.

A review by another agent found 2 high, 4 medium and 4 low findings, then 6 low ones on the corrections. The most important: a screw at
another place was not seen, and the setting changed the count of the tests on the PC of the owner. Each high and medium finding is
corrected. Two low ones stay: no stored screw has a fault, and no file has the undo of a group that failed (ADR-0190).

New tests: 23, about 5 seconds in all. The test list holds 4337 (2692 in `Design.Tests`). 6 planted faults of 6 made the test fail. Open
entries: 3 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low. Run 51683880108 of `e6f8f6ea`, the
first form with seven projects, passed on Linux and on Windows; macOS was not complete at the merge. Run 51680107455 of `654170fc` on
main passed at attempt 2.

## v0.635 — The slow tests that the owner does not want are gone, and small tests hold their rules (P0.293, TASK-0645)

The owner asked on 2026-12-24 to remove two groups of slow tests: the tests of whole objects (the shelf, the lamp), and the long tests
of load and of wide comparisons. 42 tests left (ADR-0290 item 3). No program of the app changes.

- A small test, of less than one second, holds each rule that lost its last guard. `tasks/TASK-0645-no-slow-tests.md` names it for each
  removed test.
- The eight tests of the shelf, the lamp and the fork took about 73 s, and their small tests take about 0.5 s.
- The list of the slow tests has eight lines now: the four tools of the lanes, the commits and the judges, one test of promise 6, and
  three tests of the window.

Five agents wrote the small tests. Five other agents then planted 155 faults in the code of the app. More than 60
of them failed no small test at first, and for at least 36 of these a removed test failed. These 36 now make a small test fail.

These guards are weaker or gone now:

- No test compares two methods on a sphere, on a cone or on the shelf. The small tests hold the faults that somebody thought of.
- No quick test cuts a plate with a sphere through the commands.
- No test sends many commands and queries at the same time to one session. A test shows that each call waits for its turn.
- The limit of 2 s for the replay of the fork has a guard only when the files of the SIXpack are on the computer.
- Two tests read the text of the source: the routes that must not read the Document, and the start of the server.
- Nothing measures the work of the check of the real lamp. A test holds only the limit of the work.
- The early release of the section by four methods of the session has no guard.
- The rebuild of a hole on a body that has its own placement had no guard before, and it has none now.

Test list: 16 fewer tests, so it holds 4325 (2680 in `Design.Tests`). The entries of v0.633 and v0.634 gave 4 tests too few. Open entries: 3 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low. Run 51683110324 of `4b537a48` on main goes on. The runs of `86046833` and of `ab8a2ca9` go on.

## v0.636 — Five rules make the run fast and stop work that is done two times (P0.296, TASK-0652)

The owner asked on 2026-12-25 how to be fast, do much and make nothing two times. He accepted four rules and added a fifth one
(`docs/design/order.md`, section 2, "Fast"; ADR-0291 item 6). No program of the app changes.

- What opens the way goes first: P0.273, P0.284 and P0.285, because about 300 rows wait for the change of the names (P0.286).
- No answers far in advance. `lane.js` refuses the answers row of a block that is not one of the first three of its list with
  work that can come. Answers that another block needs, and answers that already wait in a branch, are free.
- Checks by the risk. Two agents calculate only the answers on gaps, contacts and lids. One is enough where MuJoCo, CalculiX or a known
  formula can judge the number.
- Small rows that change the same files go in one branch, with one check, one review and one merge.
- No task and no check that is not strictly necessary. The review by another agent before each merge stays.

A review by another agent found 1 high, 2 medium and 1 low finding, all corrected. The high one: blocks that wait for the owner or for a
parked row kept the three near places, so the lanes stopped beside work.

New tests: 2. The test list holds 4327 (2682 in `Design.Tests`). Open entries: 3 of 15. New diagnostic codes: 0. Open findings:

## v0.637 — The expected answers of block B2 exist before its code (B2.0, TASK-0649)

The rows B2.1 and B2.4 get their answers from `Design.Tests/Data/Cases/`. Their programmer must not change them. No program of the app
changes, and no test reads these files yet.

- `units.json`: the 44 units of `docs/design/registry.md` 10.2 with their exact factors, 13 conversions, and the dimension of each
  key of a data sheet. A unit of another dimension is refused. Six units were absent and join the table: mH, deg/s, deg/m, K/W, N.m/A and mT.
- `bad-data-sheets.json`: five bad sheets with their code, and two good controls. Four have their line and their key too.
  The plan did not name the five faults: a low side above the high side, a unit, a state and a member that do not exist, and a text of 65,537 bytes.
- `thin-wall.json`: a wall of 1.0 mm for a limit of 1.2 mm is refused, and 0.2 mm is missing. A wall of 1.2 mm is good. A wall with no
  limit is not verified.

A second agent calculated each answer again from the plan and did not see the first numbers. Each number, code, line and word agreed, with
one difference: the first list had five absent units, and the second had mT too (the magnet of the sensor AS5600, 30 to 90 mT). A third
agent also added mT, so the file has it. The third agent alone also added kg.cm, kg.cm/A, mohm, um and bit/s. The file gives the reason
why they stay out: the first four are finite decimals in the units of the table, and the last one is no value of a data sheet. A review
by a fourth agent asked for the refusal of another dimension. The second agent calculated these cases too. It gave a text value the unit 1,
and the file takes this stricter reading.

New tests: 0. The test list holds 4327 (2682 in `Design.Tests`). Open entries: 3 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low.

## v0.638 — The expected answers of the rounds and the chamfers exist before their code (B3.0, TASK-0650)

`Design.Tests/Rounds/Cases/` holds 46 cases for the rows B3.1 to B3.4, each with its calculation and one planted error. Their programmer
must not change them. No program of the app changes, and no test reads these files yet.

- The four proofs of the sheet (`docs/design/annex.md`, section 7) came out again: 50, 57.942496, 58.282977 and 178,568.282763 mm3.
- A second agent calculated 94 values of the first 38 cases again, with no difference. The cases after the review have one calculation.
- A tap on an edge that ends at a round of the same step takes the whole smooth line (`screens.md` C27). So a second tap on a box can take
  two edges.
- These are refused, because the sheet gives no shape: a chamfer and a round at one corner, an outside edge that ends at an inside corner,
  a round that takes a whole face, and the edge beside an arc that a person drew.

A review by another agent asked for corrections, and the most important was the interval of a ball with facets: it did not catch
its own planted error. The review read the corrections one time and found nothing more.

New tests: 0. The test list holds 4327 (2682 in `Design.Tests`). Open entries: 3 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low.

## v0.639 — The expected answers of a hollow part exist before its code (B4.0, TASK-0651)

`Design.Tests/Hollow/Cases/` holds 65 cases for the rows B4.1 to B4.4, each with its row, its calculation and one planted error: 19 hollow
bodies, 10 changes, 14 walls and 22 refusals. Their programmer must not change them. No program of the app changes, and no test reads
these files yet.

- A second agent calculated the first set again from the sheet: 32,992 mm3 and 1.586 mm came out again, and no number was different. The
  volumes after the review have one calculation with its formula.
- The bodies have their place in space, so a program that opens the wrong side, or that moves the kept inside, does not pass.
- 1.586 mm is for true circles. A body with 64 facets for each turn gives 1.584 mm.
- A round along the edge of the open face is accepted when its radius is less than the wall, if the outside is kept.

The sheet does not say if a round that breaks through a wall is refused or shown as a fault (HOL-W13), and how thick a wall is where a
round meets the rim (HOL-W14). B4.3 decides these two.

New tests: 0. The test list holds 4327 (2682 in `Design.Tests`). Open entries: 3 of 15. New diagnostic codes: 0. Open findings:
0 critical, 0 high, 0 medium and 2 low.

## v0.640 — The expected answers of "Répéter" and "Miroir" exist before their code (B6.0, TASK-1201)

The function "Répéter" will put ribs on a flat face. A programmer who also writes the expected numbers can put the same error in the
two. So `Design.Tests/Repeat/Cases/repeat.json` now holds 31 cases, each with its given values, its answer and the faults that must make
it fail. No program of the app changes, and no test reads the file yet: the rows B6.1 to B6.8 do it.

- REP-1 to REP-21 are the cases of the sheet `docs/design/sheets/nervures-fabrication.md`. No number of the sheet was wrong.
- REP-22 to REP-31 are new. The sheet had rules with no case: the clearance beside a rib, the two margins of a rib, a copy that is left
  out, an opening that is not a rectangle, a part above the face, the place of a mirrored copy, the limits and the names of the faces.
- The sheet asked for a volume check with the typed sizes and no tolerance. This check refuses a correct part, because the sizes are doubles
  and a turned axis is rounded. The check now compares with the exact volumes of the prisms themselves.
- The sheet now also says which code the count mode gives, that the pieces count from 0, and which end is the low one on two opposite sides.

A second agent calculated each number again from the sheet, with its own program: 301 comparisons, no difference. It also ran 30 wrong
programs of the row and of the openings. The first file let 15 of them pass, and the merged file catches each one. Its findings on the texts
(1 critical, 11 high, 19 medium and 10 low) are corrected, and it accepted the change. It also proposed most words of the two changed checks.

New tests: 0. The test list holds 4327 (2682 in `Design.Tests`). Open entries: 3 of 15. New diagnostic codes: 0. Open findings: 0 critical,
0 high, 0 medium and 2 low. Run 51683583383 of `86046833` on main passed. The runs of
`4b537a48`, `ab8a2ca9` and `649dfa01` go on.

## v0.641 — A gate finds the code and the documents that nobody uses (P0.284, TASK-0648)

The owner said on 2026-12-24 that nothing unused stays (ADR-0292). No check read this rule. The app does not change.

- `UnusedGateTests` reads each C# source with the compiler and follows the names from the start of each program. A type, a method, a
  property or a field that no program uses fails, also when a test uses it. A helper of the tests fails when nobody uses it.
- The list `Design.Tests/Governance/unused-known-cases.txt` holds the 143 known cases that only a test uses, 67 of them in the user interface.
  It can only become shorter. The line "name : used by row X" permits code that an open row will use.
- A document with no row in `docs/INDEX.md` fails. Four documents got their row.
- The code with no user at all left. TASK-0648 lists each item. The largest: the catalogue of resources, the light of the scene and
  the interface `IThreeDEngine`. One public list left `Design.Contracts`: no saved file and no message holds it.

The gate reads no package. So an unused member with a common name, such as `Name`, can pass when its type has a user.

A review by another agent found 1 high, 2 medium and 3 low findings. The high one: a class passed when one of its members had a common
name. This is corrected, and the review accepts ADR-0292. One low finding stays: `docs/design/registry.md` still gives the removal of
`IThreeDEngine` to P0.286.

New tests: 49. The test list holds 4376 (2731 in `Design.Tests`). Each planted fault of the row made the gate fail. Open entries: 3 of 15.
New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low. Run 51686681385 of `c3914885` on main passed.

## v0.642 — The expected answers of the electric calculation exist before its code (S5.0, TASK-1611)

`Design.Tests/Electric/Cases/` holds 43 files for the rows S5.2 to S5.16: `ELE-01` to `ELE-35`, `ELE-45` to `ELE-49`, `DAT-114`, `DAT-115` and
`DAT-119`. They hold 176 numbers, 72 words, 16 lists and properties, 24 networks and 56 planted errors, each answer with its formula.
Their programmer must not change them. No program of the app changes, and no test reads these files yet.

- Two sets of numbers agree for 152 numbers: the number of the sheet, and the calculation of this task with its own programs. In four of them
  the last digit of the sheet is different, and no word changes: ELE-23, two in ELE-24, and ELE-31.
- One set exists for 24 numbers that the sheet does not give, and for the 24 networks of ELE-16. The owner decided on 2026-12-25 that a case
  that a known formula can check needs one calculation. For ELE-16, the sign rule and a search of all choices agree.
- The sign rule needs a limit for a current of zero. Without it, up to 5 % of the networks of one kind do not settle.
- The crossed cable of the sheet gives -6 V only when plus and minus are at the two ends of the plug. The STS3215 has another order, so there
  the minus wire is absent. Both are refused.

Three things have no case: the absent fuse of section 1.2 of the sheet, a wire with an ATOF fuse at 135 %, and the number of ELE-46, which the
first correct run gives.

A review by another agent found no wrong number, 2 medium and 2 low findings. All four are corrected.

New tests: 0. The test list holds 4376 (2731 in `Design.Tests`). Open entries: 3 of 15. New diagnostic codes: 0. Open findings: 0 critical,
0 high, 0 medium and 2 low. Run 51704032180 of `e4ded768` on main waits for a machine.

## v0.643 — The test of the emulator waits before Back, so Android does not lose the key (P0.283, TASK-1601)

Run 51438539407 failed at attempt 1 on the emulator: "after the picker: the engine drew no frame in 60 seconds" (entry v0.624). The
fault was in the test, not in the program. The picker is the activity in front some seconds before its window takes the keys. The
script pressed Back in that time, and Android lost the key. The picker stayed in front, and no engine came.

- `eng/android/picker-loop.sh` repeats the start, the picker and Back. Run 51703982982 ran it on the emulator of the pipeline.
- With Back as soon as the picker is in front: 19 of 20 starts gave a new engine, and 1 failed as the old run did. The log of that start
  says "Dropping KEY event because there is no focused window".
- With Back after the stop of the activity: 20 of 20 starts gave a new engine. The smoke test after them passed too.
- The smoke test now waits for the stop of the activity before Back. Android stops the program after the picker is drawn.
- A failure of the life cycle also gives the activity in front and the life cycle of SDL.

The log of run 51438539407 needs a sign-in, and nobody read it. Its public lines agree with this cause and do not prove it. In the bad run
of the loop, a second Back after 20 seconds did not bring the program back, and the cause of that is not known. No program changes.

New tests: 1. The test list holds 4377 (2732 in `Design.Tests`). Two planted faults of two made it fail. A review by another agent of this
row and of S6.0 found 2 high, 2 medium and 4 low findings. Each one is corrected. Open entries: 3 of 15. New diagnostic codes: 0. Open
findings: 0 critical, 0 high, 0 medium and 2 low. Run 51686681385 of `c3914885` on main passed.

## v0.644 — The expected answers of a moving wire and of the power of a motion exist before their code (S6.0, TASK-1602)

`Design.Tests/Electric/Cases/` gets ten files for the rows S6.2, S6.3 and S6.5: `ELE-36` to `ELE-44` and `ELE-50`. Their programmer must
not change them. No program of the app changes, and no test reads these files yet. Two agents calculated cases 37 to 44 and 50 with
separate programs, and the numbers agree.

- Below 6 V the STS3215 uses the line of its 6 V row, so cases 42 to 44 have the two lines. With the 6 V line, the chain at 0.8 s has
  +0.020 V left. With the 7.4 V line, it lacks 0.151 V.
- The words of case 42 use the weak and the strong motor. At 7.4 V, 0.6 s and 0.5 s are both "ça dépend". The sheet speaks of the
  motor with no spread.
- Case 40: the natural shape has a radius of 12.642 mm, and the sheet says 12.65. A wire of 118.814 mm gives 33.99987 mm, below the
  limit of 34 mm, so the file uses the exact length.
- The sheet says that the arcs are at most 1.65 times larger than the natural shape. A search found 1.769. The factor 2 of the rule
  holds in each shape that was tried, and nothing proves it. S6.3 tests it.

New tests: 0. The test list holds 4377 (2732 in `Design.Tests`). The review is the one of v0.643: it found that two words of case 42 did not
use the spread, and this is corrected. Open entries: 3 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and
2 low. Run 51686681385 of `c3914885` on main passed.

## v0.645 — The old documents left the repository, and git keeps them (P0.285, TASK-0653)

The owner said on 2026-12-24 that the old documents leave. The app does not change (ADR-0293).

- 698 files left: 594 tasks, 65 reviews, 33 proposals, the archive, one withdrawn and one superseded decision and the map of the old commit ids.
- The ledger starts at v0.598, the version that the last review examined. The closed entries of the register and 494 rows of the
  roadmap left. The head of the register gives the highest used number of each block.
- `docs/INDEX.md` gives the commit `e4ded768` and the commands that open an old file. A citation of an old file in a decision or in
  the code starts with this commit.
- `AdrGateTests`, `CodebaseReviewGateTests`, `TaskGovernanceGateTests`, `WriteSetGateTests` and `ObjectiveReferenceGateTests` do not
  need the old files any more. A planted fault made each one fail before and after the change.
- The two low findings that were open, V29 and V249, and the three open entries of the register are in `docs/fr/ou-on-en-est.md`.

The section "History of the order" of the roadmap stays: the row does not name it.

The tests of the judge (`WriteSetJudgeTests`) read two old task files. They now hold their own example.

A review by another agent found 2 medium and 4 low findings. ADR-0157 pointed to a proposal for its criteria C1 to C11, and it now holds
them. The other findings are corrected.

The test list holds 13 fewer tests: they held only the archive of the decisions. Open entries: 3 of 15. New diagnostic codes: 0. Open
findings: 0 critical, 0 high, 0 medium and 2 low.

## v0.646 — Each project and each class has a name that says what it does (P0.286, TASK-0654)

The owner asked for it on 2026-12-24 (ADR-0294). The app looks and works as before, and the form of a saved file does not change.

- The projects of the design side have a name that starts with `Design`, and the projects that a person sees start with `Client`. The table of
  `docs/design/registry.md`, section 2.1, gives each name. The programs are `design`, `design-api-http` and `Client.Desktop`.
- A script moved 1101 files and changed the names in the code, the pipeline and the documents, also in the old entries of this ledger.
  The script left the repository. The commit `42efd26c` holds it in the folder `eng/rename/`.
- `ProjectNamesGateTests` refuses an old name, and a type whose name ends with Helper, Manager, Utils, Common or Misc.
- The settings have the group `Design`. A host still reads the old group `Engine`.
- The package of the Android cimgui has its new name, 1.91.6.2, with the same binaries. The package of Manifold keeps its old
  name: the new build comes from newer compilers, and its files of Windows and Linux have other machine code (R-0109).
- The names in three rows of the plan, P0.274, P0.277 and P0.280, were still the old ones. They are corrected, and the gate finds this case now.

The determinism hash is the same as before the rename, on Windows. The hashes of the platforms agree on GitHub. The desktop opened two old projects, one with an STL mesh and one with an
image. The phone was not started by hand: the emulator of GitHub started the app. A folder with an old
name and only `bin` and `obj` can stay on a PC, and a person can delete it.

The test list holds 4390 (2745 in `Design.Tests`). Ten planted faults of ten made their gate fail after the old names left. A review by another agent of the script and of ADR-0294 found 1 high finding and 2 names that
stayed. Each one is corrected. Open entries: 4 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low. Run
51720785837 of `42efd26c` on main passed.

## v0.647 — The expected answers of the bars, the catch and the own motion exist before their code (S1.0, TASK-1610)

`Design.Tests/Mechanics/Cases/` holds 85 files for the rows S1.2 to S4.4, B5.4 and B5.10: 51 `MOT-`, 25 `STR-`, 3 `AIR-` and 6 `DAT-`. They hold
351 numbers, 76 words, 19 properties and 182 planted errors, each answer with its formula or its rule. Their programmer must not change
them. No program of the app changes, and no test reads these files yet.

- Two agents calculated most numbers apart, and they agree. The task file gives the way of each group. A case that a known formula or MuJoCo
  can check needs one calculation (the owner, 2026-12-25).
- Seven answers differ from the sheets. `MOT-21` (two) and one peak of `MOT-25`: the numbers of the sheet need a servo with a size, and
  its text says a point. `STR-20`: the factor of the stretch for a round of radius h. `STR-15` (three): the low side of the breaking
  clip has the force x 0.9 of rule A5, so 3.71 %, 2.65 % and 25.09 N. No word changes.
- That factor was 1.1, and it was not on the safe side: two agents calculated 1.126 to 1.146 from L/h 10 to 40. It is now 1.3 for each radius of
  at least 0.5 h. Rule A5 and cases 15 and 20 of `docs/design/sheets/resistance.md`, and section 3.8 of
  `docs/design/objects.md`, have the new text.
- Two calculations of a held end give an extra length of 0.41 to 0.43 h, and the sheet 0.35 to 0.38 h. The softness of the root of the side arm
  is 1.30 to 1.51, and the sheet expects 1.46 to 1.53. The laws 0.5 h and 1.62 stay above both. Row S8.13 judges them with CalculiX.
- A review by another agent found no wrong number behind a word "good": 2 high, 2 medium and 4 low findings. Seven are
  corrected, and one waits for row S3.5 (below).
- A script proves that each planted error is outside the tolerance of its answer or gives another word.

Not complete in the sheets: the content of the hash (`MOT-34`), the curve of the stepper (`MOT-38`) and the machine of `MOT-44`. Six other cases
use a value that this task chose, and their files say so. The planted error "old result shown as new" waits for row S3.5.

New tests: 0. The test list holds 4390 (2745 in `Design.Tests`). Open entries: 4 of 15. New diagnostic codes: 0. Open findings: 0 critical,
0 high, 0 medium and 2 low. Run 51720785837 of `42efd26c` on main passed.

## v0.648 — The calculations share one project of values, and a gate holds the names of the register (P0.280, TASK-0655)

The app looks and works as before, and the form of a saved file does not change (ADR-0295).

- The new project `Design.Values` references no project and no package. `Design.Core` references it. No program uses its types yet: B1.2 and
  B2.1 are the first rows that use them, and `unused-known-cases.txt` names these rows.
- `LowHigh` holds a low side, a typical number, a high side and a state. Each operation moves a side that is not exact to the safe side.
- `Units` holds the 50 units of the register and one exact change of unit. `DecimalText` keeps a number as the person typed it.
- `Verdict` holds the four words of an answer, and `Verdicts.Worst` gives the word of a whole.
- `RegistryNamesGateTests` refuses a command, a query or a code that did not exist at `d617d28f` and that `docs/design/registry.md` does not name.
- The sentence of `CLAUDE.md` that said that the computer has no Python was false. It left. A script stays in Node.js.

The test list holds 4457 (2812 in `Design.Tests`). Six planted faults of six made their test fail. A review by another agent calculated 600,000
results of `LowHigh` and 150,014 changes of unit again with exact fractions and found no fault. It accepted ADR-0295. It found 3 medium and
4 low findings. Five are corrected, and the task file gives the reason for the other two. Open entries: 4 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low.
These results are local, on Windows.

## v0.649 — Each step of a saved project records the version of the app (P0.274, TASK-0656)

A person sees no change in the app. A saved project now says which version of the app wrote each step (ADR-0296).

- The line of a step holds `"app":"v0.649+01234567"` after `backend`: the last version of this ledger and the commit. It ends with
  `.modified` when the build had files that were not committed.
- The hosts of the PC, of the phone and of the command line give this text. A session with no host writes the same bytes as before.
- `Directory.Build.targets` writes the text into the three assemblies at each build, and `AppVersionTests` compares it with this ledger.
- No engine reads the member. The contracts and the format version do not change.

Three proofs, on Windows only. (1) The eight old projects open with the same design and no changed byte, and a new step of the lamp changes no old
byte. (2) A build of `d617d28f` (v0.622) opened nine files with the member: one that the new command line wrote, and the eight old projects with the
member put in each step and one new step. Ten queries and the STL export gave the same answers as the same files without the member. That
build also added a step to each file, and the new build opened them again. (3) The determinism hash is the one of main.

Eleven planted faults of eleven made a test fail. The phone was not started by hand. New tests: 3. New diagnostic codes: 0.

## v0.650 — The texts of the window have one file for each language, and the first screen is in French and in English (P0.277, TASK-1603)

The question before a change of project is in French or in English, as the system. The other screens stay in English, because milestone 2
replaces them (ADR-0800).

- `Client.App/Texts/fr.json` and `en.json` hold the texts, and `WindowTexts.Get` gives one. The setting `Desktop:Language` chooses `fr` or
  `en` for one run.
- `WindowTextGateTests` follows a text that a call of Dear ImGui draws, back through the code of `Client.App`. A literal text fails. The
  ADR gives the forms that it does not follow. The list of the old places holds 573 lines, and it can only become shorter. A new piece of `Client.App/Window/` cannot be in it.
- A key with no text in one of the two languages fails the same gate.
- The atlas of the fonts has œ, Œ, the curved quotes and the three dots, and a test reads each character of the language files in each font.

A person cannot choose the language in the window yet (R-0700). The phone was not started by hand.

A review by another agent found 2 high, 3 medium and 3 low findings. All are corrected, except
one false alarm that the task names. The test list holds 4457 (2804 in `Design.Tests`). Open entries: 5 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high,
0 medium and 2 low.

## v0.651 — Each false answer of the present checks has a test that names it (P0.275, TASK-0801)

An agent wrote 20 bad objects with their true answers before it read the code of the checks. Then it ran the five checks of today (gap, wall,
screw, tool, order) on them and on the good objects of `docs/design/objects.md`, sections 3 to 5. The task file holds each result. No check
changes. `Design.Tests/Queries/PlantedFaults/` holds the wrong answers. A trait gives the row that corrects each one.

- Known false pass, 17 cases in 13 tests. A lid of 63.20, 62.40, 63.25 or 63.10, and a pin with no gap in its hole (B1.2). A contact in the
  pair check (B1.4). For row B1.5: a wedge of 0.8, two blocks on one edge, a hold of 0.5 for a screw, a head in a wall, a
  shank in a bar, a screw through an STL, a tool in a closed room, a tool in full material, an STL above the head, a pinched
  lid, and an assembly whose screw cannot come in.
- Known false refusal, 6 tests. The bump and the end of the slit of box 1, as walls of 0.4 and 0.128 (B1.2). The order of box 1 and of the pin
  of the hinge box, above its limit (B5.1). The pressed pin (B5.8). A block that rests on another, by a rounding of 6E-17 mm (B1.5).
- Limits, 5 tests: poses 20, sweep 100,000, contact 150,000, triangles 40,000, exact cuts 100,000. Above each one the answer is an error that
  names its limit. No check says "good". The contact runs with a limit of one test, to be fast.
- Proof: for a moment the print measures counted a contact as a gap, the screw check and the tool check did not skip an STL, and the limit of
  the order was 100 times higher. The ten cases that read these four changes failed. The other cases had no such proof.

For the author of row B1.5: its sentence on a body with no pair of opposite faces finds neither the wedge nor the two blocks on one edge, because
each has other opposite faces. The rule of `docs/design/sheets/forme-libre.md` finds the wedge: an edge below 45 degrees is a wall of 0.
`CheckPrintMeasuresTests.Two_Pieces_That_Meet_At_A_Sharp_Edge_Give_No_Wall` holds the old rule as right, and it must change too. The order must
answer "not checked" for a design with screws. For the author of row B5.8: give the pressed pin its function `press` first.

The order needs 158,976 tests for box 1 with no catch and 83,334,240 with its catch. The annex gives 120,960 and 59,714,976 for v0.624. The
cause of the difference was not looked for. The bump as an obstacle (B5.5) shows only after B5.1.

New tests: 28. The test list holds 4418 (2773 in `Design.Tests`). Open entries: 4 of 15. New diagnostic codes: 0. Open findings: 0 critical,
0 high, 0 medium and 2 low. This task did not read a run of main.

## v0.652 — Our own calculation has one module, and each force has one form (S1.1, TASK-1612)

The app looks and works as before, and the form of a saved file does not change (ADR-0801).

- The new project `Design.Mechanics` references `Design.Values` only, and no package. `Design.Core` references it. It calculates nothing yet.
- `ForceRecord` is the one form of a force: weight, spring, motor, ground and later the air. It names the body that pushes, so the opposite
  force is never lost. It also holds the stiffness and the damping that keep the step stable.
- `IForceSource`, `BodyMotion` and `IMedium` are what a source gets. A wind of the test project gives the four forces of the case `AIR-09`.
- No program uses these types. S2.4 writes the step, and `CheckMotion` (S3.6) is the first program that calls it. `unused-known-cases.txt` names S3.6.
- The formula of the step in the plan counted a spring two times with this form. `pieces-reliees`, section 3.7, is corrected before its code.

The test list holds 4463 (2818 in `Design.Tests`). Three planted faults of three made their test fail: `Math.Sin`, a reference to `Design.Core` and a
package. A review by another agent found 4 medium and 5 low findings, and all are corrected. It accepted ADR-0801. Open entries: 4 of 15.
New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low.
These results are local, on Windows.

## v0.653 — The new window has a frame and its first piece, and the old window can only become shorter (P0.289, TASK-1604)

A person sees no difference. The rows of milestone 2 now replace the old window piece by piece (ADR-0802).

- `Client.App/Window/WindowFrame.cs` holds the pieces. The first one, `AssemblyMarks`, draws the lines of the screws, and
  `WindowUi.Screws.cs` is gone.
- `Ui/PanelAction.cs` is now `Window/WindowAction.cs`.
- `WindowPiecesGateTests` refuses a longer file or a new member of the class `WindowUi`, a new file in `Client.App/Ui/`, and a piece that
  uses another piece, the frame or the old window. `UiLibraryGateTests` permits Dear ImGui in `Client.App/Window/` also.
- A new picture test shows the lines of a screw. No picture showed them before.

The old window still has 27 files and 10,524 lines. The desktop started and showed its start page. The phone was not started by hand.

A review by another agent found 0 high, 5 medium and 7 low findings. All are corrected, except one low finding that the task names.
The test list holds 4491 (2836 in `Design.Tests`). Open entries: 5 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high,
0 medium and 2 low.

## v0.654 — The expected answers of the gaps exist before their code (B1.0, TASK-0658)

A person sees no change in the app. `Design.Tests/Fits/Cases/` holds 40 cases for the rows B1.1 to B1.4. Each case has its formula, its
tolerance and one planted error. No test reads them yet.

- `table.json`: 96 cells of the public copy of the standard, read as pictures. The ranges that follow from them equal the numbers of
  `annex.md`, section 5, and of `faits-a-confirmer.md`, sections 2.2 and 2.4 (260, without the zero of H and h). No cell is unconfirmed. Six cases, FIT-101 to FIT-105 and FIT-107.
- `lids.json`: the ten lids, FIT-1 to FIT-10, and five more from the review, FIT-61 to FIT-65. `round.json`: hole and shaft with the true radius, FIT-11 to FIT-18.
- `not-verified.json`: STL, tilted and lost face, eight cases from FIT-21 to FIT-42. Each one has numbers that would pass.
- `walls.json`: the V hollow of 50 degrees, the same with a groove across it, and the triangular hole of 60 degrees, FIT-51 to FIT-53. Each gives 0.3.

A second agent calculated each number again from the given values only, and it read 20 cells of its choice in the standard: 20 equal. Two of 419
numbers differed, the gap at the front end of an oblique lid. The place was not clear: the file took the end of the lid, and the common length ends
at the box. A third calculation, by the coordinates, gave the value of the second agent. The review also found that a lid in one wall could get
"good", because its total gap is in the range. FIT-61 holds it now: refused.

Readings where the sheet is open: a shaft beside the axis of its hole answers "not verified", and so do two faces whose gap changes by more than
0.000001 mm. The word "good" is for the drawn place, and the field `notCounted` names the travel or the turn. The registry (11.2, item 2)
gave "refused" for the pin m6 of FIT-107, and the sheet gives "depends". Item 2 now names a bought part, with "depends".

The other sentences of section 4 of the annex have no case here, because the row does not name them: "Serrer", a joint, a group or an intended
contact with no function, and the hold of a screw. The rows B1.4 and B1.5 need those answers.

New tests: 0. New diagnostic codes: 0. This task did not read a run of main.

## v0.655 — The calculation of electricity has its module, and the wiring has no schematic (S5.1, TASK-0802)

A person sees no change in the app, and the form of a saved file does not change (ADR-0400).

- The new project `Design.Electric` references `Design.Values` only, and no package. `Design.Core` references it. It is empty: S5.2 to S5.4 write
  the calculation, and `CheckElectric` (S5.6) is the first program that uses it.
- The list of connections between pins is the one truth. The wiring of a machine has no schematic: the person connects the components, and a
  picture shows the real connectors. The circuit board has a schematic, made from the same list.
- An answer with no voltage gives a state and no number.
- The entry v0.629 gives electrical schematics to the rows S5, S9 and S10. This changes: S5 draws none, and S9 and S10 draw the one of the board.

Three planted faults of three made their gate fail: `Math.Pow`, a package, and a reference to `Design.Mechanics`. A review by another agent found
3 medium and 5 low findings. Seven are corrected, and the task gives the reason for the other one. It accepted ADR-0400. New tests: 0 (two gates
read one more project). New diagnostic codes: 0. These results are local, on Windows.

## v0.656 — One description for each kind of record (P0.287, TASK-0657)

A person sees no change in the app, and no byte of a saved project changes (ADR-0297).

- A result of a command gives one list of changed records, in place of 25 lists. The Document holds each kind in one form.
- `Design.Core/HistoryKinds/` has one description for each of the eleven kinds, and `RecordKinds.All` lists them. The command bus, the
  history, the fork and the differences of a preview read them. The document file holds commands only, so it did not change.
- `CommandBus.cs` names no kind: 609 lines in place of 1,559. What follows in a step (instances, joints) is in `StepFollow.cs`.
- `RecordKindsTests` adds a kind that exists only in the tests, with one file and one line: undo, redo, save, open, fork and preview work.
  A kind with no line in the list fails a test, and so does an event with no line in `/schema/events`.

Proofs, on Windows only. The eight old projects give the same events, byte for byte, at the open, at each undo and at each redo as v0.649. The
determinism hash is the one of v0.649. The time of a command, v0.649 then now, in microseconds, median of 8 alternate runs: `NoOp` 3.5 and 2.2;
add, undo and redo of a requirement 2.7 and 2.1; a point of a sketch 10.1 and 9.7; a placement among 100 boxes 22.1 and 21.1. The opens of
six old projects take between 5.4 % less and 0.2 % more.

Nine planted faults of nine made a test fail. A review by another agent found no critical, no high, 2 medium and 5 low findings. All are corrected, and
it accepts ADR-0297. The app was not started by hand. New tests: 19. New diagnostic codes: 0.

## v0.657 — A bar has its laws, with a low side, a high side and a word (S1.2, TASK-1613)

The app looks and works as before. No program uses the laws yet: `CheckBending` (S4.1) is the first one, and `unused-known-cases.txt` names it.

- `Design.Mechanics/Bars/Bar.cs` gives how far a held bar bends and shears, its largest stress, how much a pull makes it longer, the longer
  length and the corner factor of a real held end, and the word of an effect below a limit.
- Outside the range of a law the answer has no number: a length below 3 times the thickness, a load `F L^2 / (E I)` above 0.4, a shoulder, a thin
  body behind the held end, a force that can push the other way. A corner radius outside 0.5 to 1 thickness has no high side.
- Only a rectangle can make a section today. S4.1 adds the others, checks a wide flange (sheet A7) and looks for a neck between two sections.
- `LowHigh` has a square root. No bar law needs it. Only the judge of the large bend in the tests uses it today, and S1.3 needs it for the sudden stop.
- The sheet `resistance` is corrected. A5: the factor 1.3 is for a radius from 0.5 h to h. A6: the factor 1.2 of the shear is for a rectangle only.
  A7: a shoulder has no number.

The cases STR-13 and STR-17 to STR-20 pass. The large bend (loads 1 and 2 of STR-18) is calculated in the test and not in the module, because the app
gives no number above 0.4. Twenty-three planted faults of twenty-three made a test fail. New tests: 34. The test list holds 4497 (2852 in `Design.Tests`).
Open entries: 4 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low. These results are local, on Windows. The pipeline
compares the fixed hash on the three systems after the merge.

## v0.658 — The function of a gap is saved, and one table gives its range (B1.1, TASK-0659)

The window shows no change. An agent and a script can say what the gap between two faces is for (ADR-0298). No check reads it yet.

- `AddFit`, `SetFit` and `RemoveFit` write the record `FitRecord`: one of ten functions, two faces, two optional opposite faces, and optional
  typed limits. `GetFits` gives each record and its class of the standard, for example H11/c11.
- `FitTable` in `Design.Values` holds the cells of the standard. A test compares each cell with the file that was read before the code. A size
  above the table has no range: the answer is "not verified". Only tests use the table now; `CheckFits` (B1.2) is its first program.
- A face that is on a body and on its copy is refused, because the name does not say which body. A copy that comes after the function
  makes the name double: `CheckFits` must answer "not verified".

Proofs, on Windows only. FIT-101, 102, 103, 105 and 107 give their answers. Fourteen planted faults of fourteen made a test fail, with one for
each planted error of the five cases. The function survives undo, redo, save and open, and the eight old projects open with the same
design. A review by another agent found no critical, no high, 2 medium and 4 low findings. All are corrected, and it accepts ADR-0298. The app
was not started by hand. This task did not read a run of main. New tests: 54. New diagnostic codes: 3 (`E-FIT-INVALID`, `E-FIT-NOT-FOUND`,
`E-FIT-ID-IN-USE`).

## v0.659 — The app can calculate the voltages and the currents of a circuit (S5.2, TASK-0803)

A person sees no change. `CheckElectric` (S5.6) is the first program that calls the solver.

- `CircuitSolver.Solve` gives the voltage of each net and of each load, and the current of each conductor and each source. A load is a resistance, a
  constant current or a constant power.
- A load with no way back, a load with no source and a voltage that falls each get a state, and no number (ADR-0400 item 4).
- A circuit near its largest power can look settled when it is not stable. The pivots of the elimination prove that it is stable. Without this
  proof the answer is "collapse".
- `CircuitChecks` compares with a limit (equal is permitted) and refuses two sources on one plus net. `Wire.Ohm` gives the resistance of a wire.
- The sheet `electronique`, section 4.3, changes. No exchange of rows. The loop starts at the sum of the sources. It stops at a step of 1e-10. A loop that
  does not settle is "not verified" in place of "refused", because it proves nothing.
- One load that falls gives "collapse" to each load of its island. S5.6 must find the cause before it names a part.

The cases ELE-01 to ELE-05, ELE-08, ELE-10 and ELE-17 pass. Nineteen planted faults of nineteen made a test fail. Another agent compared the solver with its own
program: no wrong "solved" in 60,000 random circuits, and at most 1.0e-13 V of difference in the usual ones. Its two reviews found 1 high, 4 medium
and 6 low findings, all corrected. The high one: a load with no way back had a number. New tests: 15. New diagnostic codes: 0. Open entries: 4 of 15.
These results are local, on Windows. The phone was not used.

## v0.660 — An answer shows in a card near its part, and a person moves the card and docks it (B2.3, TASK-1202)

"Status" of a body that a joint holds is the first answer of the card (ADR-0601). The later rows put their answers in it.

- `Client.App/Window/AnswerCard.cs` draws the card near the part, at the right or at the bottom. A person drags its bar, folds it or closes it.
- The card does not open over its part. With no free place it docks for this answer.
- `Client.App/DeviceSettings.cs` keeps the place and the folded state in `settings.json` on the device. A project never holds them.
- The texts of "Status" are in French and in English. `WindowUi.Card.cs` is gone.
- `WindowTextGateTests` no longer takes the key of a dictionary for a text of the window.

Not done: the keyboard way to the three places (B2.9). Until B2.8 the old ring takes the room near the part, so on a phone the card docks.
The desktop started and showed its start page. No person opened the card there: the tests open it through the ring. The phone was not started.

Seven planted faults of seven made their test fail. A review by another agent found 0 high, 5 medium and 6 low findings, and accepted ADR-0601
on conditions. All are corrected, except the folded card that covers a tool of the old ring on a phone on its side: ADR-0601 names it.
The test list holds 4512 (2838 in `Design.Tests`). Open entries: 5 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high,
0 medium and 2 low.
These results are local, on Windows.

## v0.661 — Each step that makes a shape has one place (P0.288, TASK-1203)

A move of code with no new behaviour (ADR-0602). `Design.Core/ShapeSteps/` holds one class for each of the sixteen steps, and `ShapeStepList` is their list.

- A class gives the line of the step in the list, its rebuild, its shape, its planes and its volume. Each part is abstract.
- The walks of the engine (`KernelProjection`, `Regeneration`, `DatumResolver`, `CutMass`, `MeasureCurve`, `FeatureList`) ask the step for its answer.
- `ShapeStepTests` refuses a question for the type of the command of a step in another file, a part with a default answer, and a step with no line.

**Proof.** The kept old projects give the same drawing. The determinism file (47 lines) is equal, byte for byte, to the one of v0.660. This is a local
result on Windows. Six planted faults of six were caught: a question, a step with no line, a size command with no line, a default answer, a new maker of
bodies with no line, and a step without its part `Removal`, which does not compile (CS0534).

**Limits.** The gate does not find a comparison with a constant, or a table of names. Eighteen files still name the kind of a mesh file (R-0500).

A review by another agent found 0 high, 4 medium and 5 low findings and no change of an answer. It accepted ADR-0602 on conditions, and they are met.
Two low findings stay as they are: a move takes two frames of the stack, and it computes its turn two times.
New tests: 30. Open entries: 6 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low.

## v0.662 — A lid catch and a clip have their laws, and we have our own sine (S1.3, TASK-1614)

The app looks and works as before. No program uses the laws yet: `CheckCatch` (B5.6) is the first one, and `unused-known-cases.txt` names it.

- `Design.Values/SineCosine.cs` gives the sine and the cosine with the same bits on each platform. The largest error in the test is below 1e-15.
- `Design.Mechanics/Bars/Catch.cs` gives, for the two side arms of a sliding lid and for one clip on a thick wall, the hold, the opening force, the
  closing force and the stretch, each with a low side and a high side. For the side arms it also gives the sure mass, the sure acceleration and the
  speed of a sudden stop. The word "the lid does not fall" has the margin of 1.2.
- It also gives the tilt from which a lid slides, the pull of the things on a tilted lid, and the mass of a body. A density outside 100 to
  23 000 kg/m3 gives no mass.
- Outside the range of a law the answer has no number, or the side that could prove "good" is missing. The new range conditions of the clip are in the
  sheet `resistance`, A5.

The 18 case files of the row pass. **Two limits of the cases of the clip.** STR-14 counts no play and no rounded corner: with them its hold can fall from
2.84 to 0.88 times the weight, so `Clip` asks for both. STR-14 and STR-15 are right for a slope on the other part only. For the usual tooth on the arm,
our exact bar gives 17.6 N in place of 25.1 N for the clip with the undercut 1.5, so the word "refused" of this case is not right for a tooth. `Clip`
gives no number for a tooth. R-0701 says what B5.5, B5.6 and B5.10 must do. The cases did not change.

Forty planted faults of forty made a test fail. Four of them passed at first, and the tests were corrected. New tests: 34. The test list
holds 4531 (2886 in `Design.Tests`). Open entries: 6 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low. The file
`docs/INDEX.md` had two rows for `Design.Mechanics`: one is left. These results are local, on Windows. The pipeline compares the two fixed hashes on
the three systems after the merge.

## v0.663 — The app says if the gap of a function is good between flat faces, and what is a wall (B1.2, TASK-0660)

The window shows no change. An agent and a script can ask if each gap is good (ADR-0299).

- `CheckFits` gives one line for each function: "good", "refused" or "not verified", with the reason, the size, the range and the gap of each side.
  Two taps on a slide give the opposite faces with their widths, and no word. Two bodies with no function have a line "not verified".
- "Good" also needs that the two bodies do not overlap in another place, that no other place is nearer, and that no round pin is near.
- Not verified for now: round faces (B1.3), an STL body, `lock-turn` (B7.5), a `press` in its range, and a face that is lost or on two bodies.
- `CheckWallsAndGaps` is the new name of `CheckPrintMeasures`. Its gap limit no longer passes two bodies in contact. A wall needs 120
  degrees between the normals, or the nearest place of the two faces. The good box, the good lid and a pin of 3 mm have a complete answer.

Proofs, on Windows only. The ten lids and the four more agree with their cases to 0.000001 mm. Fourteen planted faults of fourteen made a test fail,
and each case of the row also refuses the answer of its planted error. The review of another agent found 2 critical, 2 high, 2 medium and 1
low findings: a round pin with its facets, a nearer place with its own function, a hidden overlap, and a wall lost behind an oblique end. All are
corrected, each with a test. A second look at
the correction found one more critical finding, a wall lost behind an upright end at an angle, and one low one. Both are corrected, each with a
test, and it accepts ADR-0299 with this correction. The app was not started by hand. This task did not read a run of main. Tests: 56 more.
New diagnostic codes: 0.

## v0.664 — Each load and each wire of a circuit gets a word that holds for each value inside its sides (S5.3, TASK-0804)

A person sees no change. `CheckElectric` (S5.6) is the first program that calls these functions.

- `CircuitLines` gives the word of a load and of a conductor. "Good": the line passes with all motors blocked and the worst side of each number.
  "Refused": one blocked motor alone fails, also with the best side of each number that nobody knows. In each other case it depends.
- A battery is full, then empty, so its two ends happen for certain. A contact or the tolerance of a supply is one number that nobody knows.
- In a usual circuit, the side of each number follows from the shape of the circuit. With a loop or two currents that go against each other, each choice
  is tried, up to 1,024. Above this count, one battery with a margin still gets "good". Each other case is "not verified".
- `MotorRow` gives the constants of a motor from its sheet, its spread of 10 % and a motor that turns behind its driver.
- `MissingNumber.Limit` gives the largest value of a missing number for which the line passes. `CircuitChecks` has the limit of 30 V.
- For 200 nets, all voltages take 0.2 to 4 s, and one solve less than 1 ms, on this PC.

The sheet `electronique`, sections 4.5, 4.6 and 9, changes. Its rule of the signs is gone. It looked at one number at a time, and it stopped too early when two
numbers need each other: two packs with one shared minus wire got a false "good" of 0.25 V.

The cases ELE-06, 07, 09, 11 to 16, 45, 47 and 49 pass. A search with each choice judged the words of small machines: 13.7 million circuits with the final code, no false "good" and no false
"refused". Two reviews by another agent, with its own solver, found 2 critical, 2 high, 7 medium and 6 low findings. All are corrected. The critical ones
were two false "good" of the first form. Of 54 planted faults, 53 made a test fail, and the task names the other one.
New tests: 30. New diagnostic codes: 0. These results are local, on Windows. The phone was not used.

## v0.665 — The messages, the reasons, the steps and the start errors are in French and in English (P0.278, TASK-1204)

A person reads each message outside the screens of milestone 2 in the language of the system (ADR-0800, item 9).

- `WindowTexts.Say` gives a text with its values. `ReasonTexts` gives a sentence for each diagnostic code that the window can show, and `StepTexts`
  gives the name of each step. A code or a command with no sentence makes a test fail.
- The French sentence of a code does not repeat the details of the English message. The code stays in front of it.
- A long message wraps in the rows of a selected body and in the pad. One state is left: on a phone, a proposal waits and a body is selected (B2.13).
- A project that cannot be made or read at the start now gives its true reason. The refusal of a sheet starts with its code and not with the name of the command.
- The buttons, the titles and the labels of the present screens stay in English. The task has their list, each with its row.

The list of the old places of `WindowTextGateTests` is shorter, and no file of the old window grew. The pictures at 1440 x 900 and 384 x 823 are
from the tests; the app was not started by hand, and no phone ran it. A review by another agent found 5 high, 6 medium and 6 low findings, and its second look
found 3 medium and 3 low ones. All are corrected, except the state above and the refusal of a travel, which shows its code only, as before. This task did not
read a run of main. New tests: 16. Open entries: 6 of 15. New diagnostic codes: 0. Open findings: 0 critical, 0 high, 0 medium and 2 low.

## v0.666 — A project keeps its data sheets, and each body its material and its filling (B2.1, TASK-1205)

The window shows no change. An agent and a script can give a body its material and its filling (ADR-0604).

- `AddDataSheet` copies the text of a sheet into the project, with its hash. The text never changes, so a newer sheet changes no old project.
- `SetDataValue` and `RemoveDataValue` give and remove a typed value beside the text. Each value has its low side, its high side, its unit, its state
  and its source, and it comes back as typed. A value that is not known is absent, and never 0.
- `SetBodyMaterial` gives the material and the filling: `full`, or a percent as typed. A union keeps a field only when the two bodies agree.
  `GetMaking` gives each body and the values in effect, and `GetDataSheets` gives each sheet.
- The schema has 17 more kinds of unit. Only the family `material` has keys. No sheet comes with the app: the first one and `GetLibrary` come
  with B5.4.

Proofs, on Windows only. Each case of B2.0 for this row gives its answer, and Node.js gives the same hash. The old projects open with the same
design. Fourteen planted faults of fourteen made a test fail: two needed a stronger test first. The review of another agent found 4 medium and 5
low findings and one suspicion, with no critical or high one. It accepts ADR-0604 on four conditions, which are met. The app was not
started by hand. This task did not read a run of main. Tests: 62 more. New diagnostic codes: 7 (`E-DATA-*` and `E-MAKING-BODY-NOT-FOUND`).
Open entries: none. Open findings: none.

## v0.667 — The motion of linked parts has its small maths, and a solver that refuses a weak system (S2.1, TASK-1615)

The app looks and works as before. No program uses this code yet: `CheckMotion` (S3.6) is the first one, and `unused-known-cases.txt` names it.

- `Design.Mechanics/Vectors.cs` gives the operations that S2.2 to S2.4 need: sums, products, length and direction of a vector, a turn about an axis, two
  turns as one, the opposite turn, and an inertia turned into the world. A turn that does not have the length 1 is refused.
- `Design.Mechanics/SymmetricSolver.cs` solves the equations of the joints with the factor L D LT. It estimates the error of the whole answer from the
  matrix. Above 1e-4 it gives no solver, and the caller answers "not verified". The estimate does not change with the order or the units of the joints.
- In 11,600 usual chains (parts of 1 g to 10 kg, 2 to 30 joints), no system was refused. A load of 100 kg on many links of 1 mg can be refused.

No case file names S2.1 alone. The turned box of MOT-15 judges the turn of an inertia, with its two planted errors. The review by another agent calculated
the turned box and the two bars of MOT-16 again, and its numbers agree. It found 1 high, 2 medium and 5 low findings: the first limit looked at each joint
alone, and it let a machine pass with an error of 1.2 %. Its second look found 4 low ones. All are corrected. Of 54 planted faults, 53 made a test fail,
and the task names the other one.

The probe did not change. One fixed hash is in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié
(S3.12). These results are local, on Windows. This task did not read a run of main. New tests: 34. Open entries: 6 of 15. New diagnostic codes: 0. Open
findings: 0 critical, 0 high, 0 medium and 2 low.

## v0.668 — The app says if the gap of a hole and its shaft is good, with the true radius (B1.3, TASK-0661)

The window shows no change. An agent and a script can ask if the gap of a hole and its shaft is good (ADR-0299, item 8).

- The radius comes from the step that made the face. The facets only prove that the face is on this curve. The error of 0.018 mm at a radius of 15 mm
  is not in the answer.
- "Not verified", with the reason: a shaft beside its axis, a face with no known radius (cone, ball, STL), and a hole that is open on one side.
- The facets of a hole can hide a part that is inside its true circle. When a step can put a part there, the answer is "not verified".
- Two bodies whose facets overlap, while their true circles do not, no longer count as an overlap in the wall of a hole.

Proofs, on Windows only. Each case of the row gives its answer. Twenty-five planted faults of twenty-five made a test fail. The review of another agent
found 3 critical, 3 high and 3 medium findings, and a second look found 1 critical and 2 high ones. They are ways to a false good word by a hidden part,
and good forms that were refused. Each one is corrected with a test. There was no third look. The app was not started by hand. This task did not read a
run of main. A plate with ten holes of `HoleCommand` needs 8 seconds in a debug build, and the interference check has the larger part. Tests: 51
more. New diagnostic codes: 0.

## v0.669 — A result is kept beside the project, and a long calculation can be followed and stopped (B2.2, TASK-1206)

The window shows no change. No real calculation uses this yet: the first one comes with S3.5 or B5.6 (ADR-0605).

- `CalculationRunner` runs one long calculation at a time, with a percent, a partial answer and a stop. 16 more can wait. A partial answer is
  always "not verified".
- `ResultStore` keeps each result in the folder `<project file name>-results`. A cut in the middle of a write leaves the old file. A save to a
  new name takes the results. If a file is not possible, the result stays in the session, and the run says why.
- The key of a result holds only what the calculation reads. A new name of a part keeps the result, a new size makes it out of date, and an Undo
  makes it valid again, also after an open.
- `POST /runs`, `GET /runs/{id}` and `DELETE /runs/{id}` give this to an agent, on 127.0.0.1 only. On the desktop a run reads the fork of the
  agent, and no file keeps its result.
- On the phone, the results of a project are in another private folder, which the start of the app does not empty (it amends ADR-0205 item 4).

Proofs, on Windows only. Twenty-seven planted faults of twenty-seven made a test fail. The review of another agent found 1 high, 4 medium and 12 low findings, with no
critical one. It accepts ADR-0605 on five conditions, and a second look says that they are met. The Android host builds, and nobody ran it on a
phone. The app was not started by hand. This task did not read a run of main. Tests: 33 more. New diagnostic codes: 4 (`E-RUN-*`). Open entries: none.
Open findings, all low: a look at an ended run copies the inputs again, the last 32 results stay in memory, a save writes each result again while
commands wait, and an ended run does not say that a later save wrote its file. ADR-0605 states them.

## v0.670 — The codebase review of 2026-12-25 is a record (P0.500, TASK-0806)

A person sees no change. Four agents read the code of v0.667, and `docs/reviews/2026-12-25-codebase-review.md` holds what they found.

- Of the 26 findings that were open, 24 are fixed or closed. V29 is open in one part, and V249 is open.
- Three new high findings are in the engine. A step on a body with a fault removes the fault (E277). The wall check says "pass" when its search is not
  complete (E278). The check of the screws and of the tool says "pass" through a body with a fault (E279).
- Two new high findings are on the phone. A write that fails is silent, and the working files leave at the next start (V251). The phone writes its project
  over a newer file (V252).
- The next tasks of lane S are the two repairs: P0.501 for the engine and P0.502 for the phone.
- The doubled rows of `docs/INDEX.md` and of the page of the owner are gone (T221). A gate for them does not exist yet. Two false sentences of
  `docs/limits.md` are corrected (T227).

New tests: 0. New diagnostic codes: 0. Open entries: 7 of 15. Open findings: 0 critical, 5 high, 12 medium and 14 low.
The run of `main` at b096d4e7 (51746610290) is green in each job.

## v0.671 — An agent can read the thinnest and the thickest flat wall of a part (B4.3, TASK-0663)

The window shows no change. An agent and a script can find a box that has one wall of 2.3 mm between walls of 2 mm (ADR-0302).

- `GetWallRange` takes one body and gives its thinnest and its thickest flat wall, each with a point on each face and the names of the two faces.
- A flat wall is two flat parallel faces with only material between them. A circle as wide as the wall is thick must fit on it, so the rim and the bottom of
  an open box are no wall. The query asks the rule of a wall of `CheckWallsAndGaps`.
- When a limit of the work stops the search, `complete` is false, and an absent wall is not known.
- Not seen: the thin place at a round, a wall narrower than its thickness, and faces that are not parallel. An STL body is refused.

Proofs, on Windows only. HOL-W01 to HOL-W05 and HOL-W12 give their answers, and each case refuses the answer of its planted error. Eleven of twelve planted
faults made a test fail. The twelfth changes how the search knows that a place is on a face, and no body of the tests shows a difference. The first
review of another agent found 2 high, 3 medium and 3 low findings, and its second look found 1 high, 1 medium and 2 low ones. Each high and medium one is corrected
with a test. The agent accepted ADR-0302 on the condition of the last corrections, and nobody else read them. Two low findings stay: the reading of the faces is outside
the limit of the work (about 5 seconds for a plate with 9 round holes), and one hard pair of faces can use the whole limit. The app was not
started by hand. This task did not read a run of main. Tests: 30 more. New diagnostic codes: 0.

## v0.672 — A command makes a flat chamfer on the edges of a body (B3.1, TASK-0662)

The window shows no change. An agent and a script can cut the edges of a body (ADR-0301).

- `ChamferEdges` takes a body, one or more edges and a size. 1 mm on an edge of 100 mm removes 50 mm³. A new size of the body, undo, redo, and a
  save with an open make the same cut again.
- An edge has the names of its two faces. `EdgeName` reads it, and the rounds of B3.2 and B3.3 use it too. The face of a cut keeps its name when the
  list or the size changes.
- A cut needs a straight outside edge between two flat square faces, a square corner at each end, and room around it. Each other edge is refused with
  its reason: `E-EDGE-INVALID`, `E-EDGE-CORNER` or `E-EDGE-NO-ROOM`. Two or three edges of one corner go in one step.
- Not covered: an edge that a slot cuts in two, an edge along two features with their faces on one plane, and a second step at the corner of a first one.

Proofs, on Windows only. The 16 cases of B3.0 for a chamfer give their answers, in the owned kernel and in the triangles of the backend. The old projects open
with the same design, and the hash of the probe is the same. A picture of a box with three cuts at one corner was looked at. Each planted fault
made a test fail; four needed a stronger test first. The review by another agent found that a cut could touch a hollow (critical), one
medium and seven low findings. Its second look found that the first correction let a cut take the foot of a near wall (critical). Both are corrected with
their tests. The third look made 2,726 cuts on random bodies and found no wrong one. The agent accepts ADR-0301.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 26 more. New diagnostic codes: 3.
A false line of `docs/limits.md` about the old projects is corrected. Open entries: none. Open findings: none.

## v0.673 — The app has the data sheet of the PLA, and a body uses only the values of its filling (B5.4, TASK-1207)

The window shows no change. No check uses these numbers yet: the first one is B5.6 (ADR-0604, items 9 to 12).

- `GetLibrary` gives the sheets that come with the app: the PLA, an empty sheet « Autre », and the friction of PLA on PLA. `AddDataSheet` takes their text.
- Each number of the PLA has its state and its source, for a full print and for a filling of 25 % or more. A mean is never a low side.
- `GetMaking` says which values are for a body. With no material, with a filling below 25 % or with no value for a filling, it says what is missing.
- Two numbers of the plan were rounded to the wrong side: the slip between layers is 14.3 MPa and not 14.4, and the strain at break is 3.128 % and not 3.127.
- The gate of the determinism permits one method of reflection in one file, because the library reads its embedded files.

Not in the sheet: the factor 0.66 on a low strength, whose study nobody read, and a stiffness in tension for a print that is not full.
`docs/design/registry.md`, section 12.1, says who decides them. A filling that is not known can be below 25 %, so the row of each check must
refuse "good" for a part thicker than 2.4 mm.

This task also removed five double rows of `docs/INDEX.md` and an old row of `docs/fr/ou-on-en-est.md`, which merges had left.

Proofs, on Windows only. DAT-105 and the part of DAT-111 for this row give their answers. Twenty-four planted faults of twenty-four made a test fail. The review of another agent compared each number with its line in
the plan. It found 5 medium and 7 low findings, with no critical or high one, and it accepts the items of ADR-0604 on three conditions, which are met. The app
was not started by hand. This task did not read a run of main. Tests: 35 more, and 8 of them are in a gate. New diagnostic codes: 0. Open entries: none. Open findings: none.

## v0.674 — A step, a check and an export have one rule for a body with a fault (P0.501, TASK-0807)

A body with a fault is a body whose last rebuild failed. It keeps its last solid. ADR-0401 gives it one rule, and it corrects three high findings of
the review of 2026-12-25.

- A body that a step makes from a body with a fault has a fault too, until a rebuild repairs it (E277). Until v0.673 a `Translate` removed the fault, and the
  window said "correct". An old project opens with the same shape. It can now show a fault that it hid before.
- The check of a screw and the check of its tool give "undecided" for a body that they cannot read, and they name it (E279). An STL model counts only
  when its box can be in the way.
- The check of the walls gives "undecided" when its search stopped with no wall (E278).
- No STL file takes a body whose triangles are old (E280). The print export still writes the other parts.
- In `CheckWallsAndGaps`, a length 0.000001 mm below its limit is good (E282), an excluded body is left out (E283), and a check that measured nothing
  is "undecided" (E286). The pair check has the last rule too.

The new fault has its own code, `W-GEOM-OPERAND-FAULTED`: the triangles of the body are older than the design. No command refuses a body for it. The first
form of this correction gave the new body the fault itself. The review of another agent then found two old projects that did not open (critical), because a
joint, a function, a hole and `MakeIndependent` refuse a body with that fault. It also found 1 medium and 4 low findings. All are corrected.

The second look opened 2,056 project files that the version v0.672 wrote. Each one opens, with the same steps, shapes and joints. Only the new fault differs.
It found 3 low findings, which are corrected, and it accepts ADR-0401. Thirty-nine planted faults: a test sees 38. The last one hides the shape of a
preview, and no test holds it.

New tests: 29 more. New diagnostic codes: 1. Open entries: R-0300. E282 stays open in `CheckInterference`, and E283 in `CheckFits`: the open row B1.4
changes these files. E281 and E284 stay open. These results are local, on Windows. One run of `Client.App.Tests` stopped after 504 tests, while three
other copies built and tested on the same PC. The next run passed. Nobody looked for the cause.

## v0.675 — The phone keeps each work that is not saved, and it says when a save fails (P0.502, TASK-0665)

The findings V251, V252 and V253 of the codebase review of 2026-12-25 are corrected (ADR-0205). The files of the desktop do not change.

- "Saved" shows only when the phone read the complete file again after the write. A write that fails opens a notice with its reason, in French or in
  English. The project stays "not saved", and the notice offers "Save as…".
- A private working file stays until the shared file holds it completely. The start screen offers each one, also a part that was never saved. A person
  can delete one, after a question.
- The phone writes the file by itself only after a change, and never over a change of another program. "Save" of the person still replaces the file.
- A file with a damaged end opens with a notice. The original keeps its bytes until the person changes the project.
- The gate of the texts does not count the name of a file as a text of the window.

Proofs, on Windows only. Seventeen planted faults of seventeen made a test fail, and five of them put the old behaviour back. The review of another agent found
1 critical, 1 high, 4 medium and 3 low findings. The critical one: the same file, opened again after a failed write, showed its old content as "saved".
Six tests of these findings failed before their correction. Its second look found four low ones. Each finding is corrected, and nobody read the last correction again.
The Android host builds, and nobody ran it on a phone or on the emulator. No test covers the two threads or the loop of the Android host. Step 18 of
`docs/android-test-sheet.md` is the check on a phone. The pictures of the window come from the draw data of a test. This task did not read a run of main.
Not explained: one quick check stopped, because the program of `Client.App.Tests` ended on a native fault (c0000005) after 1205 tests with no failure. The
next quick check, two complete runs and 25 runs of the new tests passed, so the cause is not known.
Tests: 24 more. New diagnostic codes: 0. Open entries: none new.

## v0.676 — A fuse, a wire, a battery and a signal get a word that rests on their sheet (S5.4, TASK-0805)

A person sees no change. `CheckElectric` (S5.6) is the first program that calls these functions.

- `FuseCheck` has the six tests of a fuse. A fuse protects its wire when it opens before the wire is damaged, for each current that a short circuit can
  give. A fuse with no maker name can be each model of a list.
- `CircuitLines.ShortCircuit` gives the lowest and the highest current of a wire while two nets touch. The two limits hold with the other loads on.
- `WireHeat` gives the low and the high temperature of a wire in still air, alone or in a bundle. The published law of three cases is between them.
- `Battery` gives the shortest and the longest time, and the two means of a current. `Signals` checks the levels, the pins and the addresses.
- The heat of a closed box comes with S5.12.

The sheet `electronique`, sections 4.7 and 4.8, changes: the current of a short circuit, a fuse in warm air, a fuse with no maker name, and the limits of the law of
the heat.

The cases ELE-18 to ELE-28, ELE-48, DAT-114, DAT-115 and DAT-119 pass, except the picture of a connector, which is of S5.16. More than 100 planted faults: a test sees each one, except two. One of the two changes nothing in a cycle that repeats. For the
other one, a search in 73 million circuits found no circuit where it matters, so the careful limit stays.

Two programs judged the result. 18,611,323 random circuits gave no current outside of the two limits. 856,484 cycles with the word "good" never melted
one of the random fuses.

Another agent reviewed the row five times, because each correction had a fault. It found 10 high findings in all, and most of them gave a false "good". For example, a
pause of 1 ms made the fuse forget the heat of a peak. All are corrected. The row also corrects E285 and the part of E284 in `MotorRow` (the review of
2026-12-25): exchanged sides are refused, and a motor row can be printed.
New tests: 25. New diagnostic codes: 0. These results are local, on Windows. The phone was not used.

## v0.677 — One function gives the places of a row of repeated shapes and the pieces of each copy (B6.1, TASK-1208)

The window shows no change, and no command uses this function yet: the first one is `RepeatShape` (B6.2).

- `RepeatLayout` of `Design.Kernel` gives the count, the pitch and the first place of a row, as exact numbers, in the three modes of
  `docs/design/sheets/nervures-fabrication.md`, section 6.5. A value that misses a limit by 0.000001 mm or less counts as on the limit.
- A refusal gives its numbers: the length that is needed and the length that is there, or the count that has room.
- `Pieces` gives the parts of each copy between the openings. An opening is each place inside the convex hull of the outline that is not on the face,
  so a hollow in the outline is an opening too. A margin at the end of a copy stays free, also when an opening ends in it.

For B6.2: a copy that a sloped edge of the face makes short, or leaves out, is not "cut". With a margin of 0, a side that is 0.000002 mm or more out of
upright makes the end copy short. The rounding of a turned body is far below this, but an imported body can reach it. The message must name such a copy.

Proofs, on Windows only. REP-1, 2, 4, 5, 7, 8 and 22 and the pieces of REP-6, 24, 25, 26 and 27 give their answers, with exact numbers and with doubles.
Forty-one planted faults of forty-one make a test fail. The review of another agent calculated REP-24 and REP-27 again and compared 8000 random faces
with its own program: no real difference. It found 2 medium and 7 low findings, with no critical or high one. 1000 copies on a face with 644 edges
take 0.2 s on the PC. The phone was not measured. This task did not read a run of main. Tests: 31 more. New diagnostic codes: 0. Open entries: none.
Open findings: none.

## v0.678 — A shape has its volume, its centre and its inertia, and a mesh that is not one solid gives its reason (S2.2, TASK-1616)

The app looks and works as before. No program uses this code yet: `GetInertia` (S3.1) is the first one, and `unused-known-cases.txt` names it.

- `Design.Core/Queries/ShapeMoments.cs` gives the volume, the centre and the inertia of a body, before its placement. The sums are exact, and each
  number has one rounding. A body with a round face counts as its facets: S3.1 must say so, or choose another way.
- `Design.Mechanics/BodyMass.cs` turns a mass, moves it, gives its inertia about a point, and adds two masses.
- `Design.Core/Queries/MeshSolidCheck.cs` refuses a mesh with a hole, a shell that crosses itself, two shells that share a volume, and a shell that is
  turned inside out. Each refusal gives its reason and no number.
- Some good files are refused too: a corner in the middle of an edge, two bodies that share an edge, a disc of 1,000 sides whose flat faces are fans
  from the rim, and round shells that touch each other.
- The pair check does not have these tests, and it still takes a mesh whose shell crosses itself (ADR-0182).

Proofs, on Windows only. MOT-15 and MOT-15b have each answer. The review by another agent calculated the two cases again with whole numbers, and its
numbers agree. It found 1 critical, 1 high, 3 medium and 6 low findings: a closed STL file could get a false inertia with no reason, and a negative one.
Its second look tried 74,000 random meshes and found no false number. It found 4 medium and 5 low ones: good files with a round hollow were refused, some
reasons were false, and one test was missing. The high and medium ones are corrected, except the corner in the middle of an edge, which the reason now
names. Nobody else read this last correction. A judge of 6,000 random groups of boxes found no false number after it. Of 83 faults planted in the code,
81 made a test fail, and the other two change only the time.

`ENGINE_ROBOT_FILES` names no folder on this PC: pas essayé sur son robot. A file of 39,600 triangles needs about 19 s in a debug build. One fixed hash is
in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié (S3.12). The app was not started by hand.
This task did not read a run of main. Five double rows left `docs/INDEX.md`, and three left the page of the owner: the commit b64ec701 says three for
the index. Its sentence about a part far from the origin is true for a shape of the kernel only: an STL file rounds its points. New tests: 27.
New diagnostic codes: 0. Open entries: 6 of 15. Open findings: 0 critical, 0 high, 0 medium and 4 low, in the task.

## v0.679 — The expected answers of the ground, the shocks and the walk exist before their code (S7.0, TASK-0808)

A person sees no change. Fifty files in `Design.Tests/Mechanics/Cases/Ground/` give the answers that the rows S7.1 to S7.15 must meet.

- Two agents calculated each case apart. They agree on 208 of 209 numbers and on 43 of 45 words, and the walk of the test robot is in this count. The last number had two digits
  too few in its file. The two words are those of a robot whose mass is too far forward (`GND-31`): the file keeps the words of the plan, which say "good" less often.
- ADR-0402 gives the method: a hard contact, a solver with a limit on its error, and "not verified" when there is no answer.
- The plan had a fault. Its rule for a bounce could give energy to a shock when two places have a different bounce. The new rule cannot (`sol-chocs-marche`, section 6.5).
- The shock force of a foot in PLA comes from a source now: 507 to 565 N in place of 473 to 592 N.
- `eng/long-cases` runs the long cases on the PC, and prints the time, the memory and the commit. It has one empty case.

A third agent read the decision, the new rule of the bounce, the program and each case with the word "good". It proved the rule, and 163,419 random shocks gave no
energy with it. It found 6 medium and 5 low findings, and no higher one. All are corrected: three cases had an input too few, one tolerance was larger than its
margin, and the decision said nothing about a shock with several right answers. It accepts ADR-0402.

Four doubled lines of the page of the owner left again: a merge of two lanes keeps both lines (T221).

New tests: 1. New diagnostic codes: 0. Open entries: none. No code of the ground exists on the day of this entry.

## v0.680 — A wanted motion of linked parts gives the effort of each motor and the force in each joint (S2.3, TASK-1618)

The app looks and works as before. No program uses this code yet: `CheckMotion` (S3.6) is the first one, and `unused-known-cases.txt` names it.

- `Design.Mechanics/Motion/LinkedParts.cs` holds the parts and their fixed joints, pivots and sliders. Any part can be the held one. It gives where each part
  is and how it moves, the effort of each joint, and the force that holds its two parts together. The weight and the outside forces are in it. A loop of
  joints, a part with no link and a fixed joint that moves are refused.
- A force has the weakest state of the parts that its joint carries and of the outside forces on them.
- `Design.Mechanics/Motion/MotorAtJoint.cs` adds the rotor and the friction in motion. The loss of a gear and the ratio come with S2.6. A joint that stands still
  gets no help from its friction.
- The gravity comes from the caller. The one constant of the module is still inside `Bars/Catch.cs`: S3.4 must take it out of there.

The sheet `pieces-reliees` changes in two places. The two bodies of a fixed joint stay apart, so its force is known (3.2). The friction makes the effort
larger at the start and at the end of a motion (3.5).

Proofs, on Windows only. MOT-16, MOT-27, MOT-43 and the two peaks of MOT-25 have each answer. A judge in the tests calculates the same numbers with points in place
of bodies, and with the virtual work. 32,000 random trees, 2,000 of them with up to 29 parts, agree with it to 1e-14 of the size of their forces. The test keeps 100 trees.
The review by another agent calculated MOT-16 and the peaks of MOT-25 again, with a third method, and its numbers agree. It found 1 high, 2 medium and 5 low
findings, and no false number in the tree. The high one was a citation that a gate refuses. A medium one gave a needed effort that was too small at the end of a lift.
The first seven are corrected. An outside force that names a missing part still gives a general error of the system.
A second look, at the correction only, found 2 low findings: a part of two points was refused because of the rounding, and one sentence of the page of the owner
was too narrow. The two are corrected.
Of 86 faults planted in the code, 86 made a test fail. One of them, a friction that a constant speed forgets, needed a new test.

One fixed hash is in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié (S3.12). The app was not started by
hand. This task did not read a run of main. Two double rows left the page of the owner. New tests: 13. New diagnostic codes: 0. Open entries: 8 of 15.
Open findings: 0 critical, 0 high, 0 medium and 1 low, in the task.

## v0.681 — One solver finds the pushes of all contacts, stops and motors at one instant (S7.1, TASK-0809)

A person sees no change. This is the first code of the ground. `CheckStance` (S7.12) is the first program that uses it.

- `ContactSolver` in `Design.Mechanics/Ground/` finds the pushes of a hard contact with friction, of a stop or a wire, and of a dry friction or a motor. It says when it has
  no right answer, and its error is a speed: at most 1e-7 m/s, which is 0.001 mm in 10 s.
- The stacks of the case `GND-09` are exact: 10 kg stand on three blocks of 10 g. Of the 30,000 random shocks of `GND-19`, none is open. The case permits ten.
- A measure changed two rules of the plan (`sol-chocs-marche`, section 6.2). The solver is shorter, and it leaves 7 of 300,000 shocks open in place of 38.
- `eng/long-cases` runs the 30,000 shocks in less than 1 s. The gate of the unused code does not count this program as a user, because it judges the code (ADR-0292).

The review by another agent found 1 critical, 2 high, 1 medium and some low findings. With no friction the floor could pull on a part, so a part under a ceiling "stood". A
part that rises straight up had no answer. A limit that is no number was accepted. All are corrected, each one with its test. The second look solved 32,001
machines with six legs and 87,000 random ones with no wrong answer, and it accepts the solver.
Twenty-eight planted faults: a test sees 25. The other three change only the number of rounds, because the error decides.

New tests: 22. New diagnostic codes: 0. Open entries: none. Nobody measured the time on a phone. These results are local, on Windows.

## v0.682 — The app names the parts that touch or are near with no function (B1.4, TASK-0664)

The window shows no change. An agent and a script see each two bodies that overlap, touch or are near with no function (ADR-0303).

- `CheckFits` refuses an overlap with no function. Two near bodies are "not verified", with their distance and the limit of the table.
- One line holds all the contacts. Each contact gives the text that `AddFit` takes with `rest`, or the reason why it cannot. One proposal can hold up to 16.
- A joint, a group and an intended contact do not make a contact good. A contact beside a function of the same two bodies is in the list too.
- The rule of a gap of `CheckInterference` is undecided when two bodies touch or overlap. This was a known false pass, and it is corrected.
- An edge, a point or a round face cannot take `rest`, so the answer of such a project stays "not verified".

Proofs, on Windows only. FIT-9, FIT-65, FIT-104 and FIT-105 have their answers. 52 planted faults of 52 made a test fail. The review of another agent looked four
times. It found 5 critical, 2 high, 3 medium and 4 low findings. The critical and high ones are ways to a false good word. Each finding is corrected. No other
agent read the last correction, which only gives more answers "not verified". A plate with ten holes and ten pins needs 6 to 9 seconds in a debug build. The app was not
started by hand. This task did not read a run of main. Tests: 74 more. New diagnostic codes: 0.

## v0.683 — A command makes a round on the edges of a body (B3.2, TASK-0666)

The window shows no change. An agent and a script can round the edges of a body (ADR-0304).

- `RoundEdges` takes a body, one or more edges and one radius. 3 mm on an edge of 30 mm removes 57.942 mm³ true, and 58.283 mm³ with facets. A new size of
  the body, undo, redo, and a save with an open make the same round again.
- The edge, its law and its refusals are those of the chamfer (ADR-0301). The two commands share one code, and only the section of the cut differs.
- The STEP file holds one true cylinder for each round. A round, a hole and a shaft of a turned body are true cylinders there too: before, each one was
  64 planes. When two cylinders meet on one line, the file has one of them as a cylinder and the other one as planes.
- An edge of a turned body is accepted. Until now a turn about a general axis made half of the edges fail with a false reason, for a chamfer too.
- `GetMassProperties` gives the true volume of a body with flat faces and rounds. With a hole beside a round it gives the volume of the facets, with its flag.
- A round is curved for each check, also when a cut leaves one facet of it. `CheckFits` gives "not verified" on it, and a screw refuses it as its hole.
- Not covered: two edges with a common corner, and an edge that ends at an earlier round (B3.3). `CheckScrews` can take a round on the axis of a screw as a
  hole, and the STEP file of a hole just beside a chamfer can have two sides that cross (R-0110).

Proofs, on Windows only. The cases of B3.0 for a round give their answers. The old projects open with the same design. A picture of a box with four rounds is
right. Each planted fault makes a test fail. The random judge of the task cut 5,502 edges and found no wrong one. That run came before the last correction.
The review of another agent found two high and three low findings. Its second look found one critical finding: the correction refused a chamfer that a file since v0.672
can hold, so the file did not open. The chamfer has its first law of the room again. The third look opened 1,208 such files with the same bodies. It found one medium and two low
findings: a round could be accepted although the true circle of a shallow groove in the end face came into it. The agent accepts ADR-0304 with the correction.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 43 more. New diagnostic codes: none.
Open entries: one new, R-0110. Open findings: none.

## v0.684 — The app finds the thin bar in a part, and a tap says if it holds (S4.1, TASK-1617)

A person can ask « Ça tient ? » about a thin part, such as a clip or an arm of a lid (ADR-0803). The force comes first, then two taps: the place of the
force and the face that holds the part. The card says "good", "depends", "refused" or "not verified", with the reason.

- `CheckBending` gives the same answer to an agent. It finds the bar in the exact solid, its cuts, the bend and the largest stretch, and the largest force
  that is still good. It is query 40, and the window uses 14 of them.
- Only a thin bar with one held end gets a word. A plate, a tooth, a hole, a curve, a step and a thin base are "not verified".
- "Good" needs a round with a checked radius on each side of the foot, or one side that goes straight on along the body. A sharp corner, a step or a narrow gap
  within one thickness under the top gives at most "depends".
- With no material the answer is "not verified". With a filling that is not known, a part thicker than 2.4 mm is never "good".

Not covered: plates, compression and two held ends (S4.2), the check of a catch and a saved question (B5.6), and the whole part (S8). The app does not know the
direction of the layers of a print, so it uses the lower stiffness. The window has no way to give a material to a body: an agent does it.

Proofs, on Windows only. A judge compares the cuts with another calculation on random shapes, and another judge takes random true bars.
The pictures at 384 x 823 and at 1440 x 900 show each step, and two of them were looked at again at the end.
The review by another agent took four looks. The first three found five ways to a false "good", and each one is corrected with its tests. The fourth look tried
382 gaps beside a bar and has no finding. It did not try a wall that is a concave arc.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 78 more. New diagnostic codes: 1,
`E-CHECK-FORCE-INVALID`. Open entries: R-0701 has a new line, about the corner of the arm of the lid. Open findings: none.

## v0.685 — The second codebase review of 2026-12-25 is a record (P0.503, TASK-0810)

A person sees no change. Four agents read the code of v0.682, and `docs/reviews/2026-12-25-b-codebase-review.md` holds what they found.

- Of the 31 findings that were open, 9 are fixed. All five high ones are in them.
- One new finding is high (E290). The gap limit of `CheckWallsAndGaps` and of `CheckInterference` says "pass" for round parts that touch, because it measures the 64 flat
  faces of a round part. `CheckFits` is correct there. The next task of lane S is its repair, P0.504, after B1.5 closes, because the two change the same files.
- Six new findings are medium. B3.2 already corrected one of them at v0.683 (E297: a chamfer refused half of the edges of a turned box).
- A chamfer, a round or a hole in the face of a joint moves the attached part, and no message says so (E298). The correction is a warning. To keep the part at its
  place changes old designs, so the owner decides it at the next stop.
- Two merges had doubled rows in the pages of the owner again (T221). This task removes them: one row in "où on en est", and three old rows beside their new
  ones in the list of the choices. No gate refuses them yet.
- `docs/limits.md` names E290 and E298 until their repairs.
- The review of 2026-12-20 stays in the repository. Its removal (`docs/design/order.md`, section 5.1) waits for the next cleaning.

Another agent read this record. It calculated E290 again and found two worse cases, a sphere and two cylinders. It found 2 medium and 3 low faults in the pages, and all are
corrected.
New tests: 0. New diagnostic codes: 0. Open findings at v0.682: 0 critical, 1 high, 15 medium and 16 low.
The run of `main` at fd40f981 (51787027102) is green.

## v0.686 — Linked parts move in time, and a motion that does not settle gives its reason and no number (S2.4, TASK-1619)

The app looks and works as before. No program uses this code yet: `CheckMotion` (S3.6) is the first one, and `unused-known-cases.txt` names it.

- `Design.Mechanics/Motion/MotionStep.cs` calculates one step from the efforts to the motion: the weight, the springs and the dampers of the joints, and any
  source of force (ADR-0801). A source can have a memory. It gives the forces, the works and the weakest state of the numbers that they come from.
- `Design.Mechanics/Motion/SettledMotion.cs` makes the step two times smaller until the wanted numbers do not change. At the limit of 32,768 steps in a second,
  it gives a reason and no number.
- A step is refused when a spring, a damper or a turn is too fast for it, when a force has no known value, when a number is too large, or when a part has almost
  no mass. A motion is refused when its energy, its efforts or its last change is not correct.
- The caller gives three things that the calculation cannot find: the instants of the sudden changes, the shortest time of a change that comes little by little,
  and the width of a zone that changes the force. A wrong one can give a false number.

The sheet `pieces-reliees` changes in 3.12: the limit of a turn (1/16 of a turn in a step), the limit of a damper, the instants, a force that never jumps at a
place, and the largest work of the weight in the check of the energy.

Proofs, on Windows only. MOT-01, 02, 03, 06, 07, 18, 19, 29, 30, 31, the fall of MOT-32, MOT-33 and AIR-09 have each answer. A judge in the tests moves the same parts
as separate points, with another method, and it agrees on random trees. The energy and the momentum stay when no force from outside works.
An agent read the whole row. It found 1 critical, 2 high, 1 medium and 3 low findings. The critical one was a false speed that settles, for a fast turn.
Its second look found 1 high and 2 low findings. The high one was a false number that settles, when a force jumps at a place. Each one is corrected, except one low finding.
A new test of arms in balance then found a false refusal by the energy check. The same agent read this correction with 1,800 random machines, and it found no false number.
Of 149 faults planted in the code, 147 made a test fail. One of the two others makes the tests run with no end. The other takes the check of the efforts out: no known input of the right code needs this check, and it finds other planted faults.

One fixed hash is in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié (S3.12). The app was not started by
hand. This task did not read a run of main. New tests: 37. New diagnostic codes: 0. Open entries: 8 of 15.
Open findings: 0 critical, 0 high, 0 medium and 1 low: when a force has no known value and is also too large or too stiff, the reason names the size and not the unknown value.
No number comes out in the two cases.

## v0.687 — A command puts a row of raised ribs on a flat face, and refuses a rib that is not whole (B6.2, TASK-1209)

The command `RepeatShape` exists for the agent and for the command line. The window has no button for it: this is row B6.4.

- The row follows the size of the body, an undo and an open. Its three modes are a largest pitch, a count, and a fixed pitch with a count.
- A rib stops before an opening of the face. `W-REPEAT-CUT` names the ribs that an opening cuts and those that a sloped edge makes short.
- The step is refused when a rib goes into another shape of the body, touches one with its top, or touches a wall with an edge only. The message names
  the ribs and gives a place.
- No command changes a row after it is made (B6.3). The groove, a second direction and `skip` come with B6.5.

Proofs, on Windows only. REP-3, 6, 16, 18, 19, 24 to 28 and 31, and the first four answers of REP-30, give their answers. A second calculation agrees on
21,000 random plates. Forty-three planted faults of forty-three make a test fail.

Another agent reviewed the row two times. The first review led to exact common planes for a rib and its wall, and to the refusal of a contact on an edge only.
The second one calculated REP-6 and REP-28 again, and its own program agreed on 1162 random bodies. It found no false acceptance, 2 medium and 2 low
findings. Two are corrected: the checks calculate each face one time, and a rib lower than 0.003 mm can end on a wall. A part of the first one stays: on a plate
with ten round holes, 23 ribs take 3 s and 60 ribs take 5 s, because the exact numbers of 10,000 small faces are slow. The target of 1 s is not met there.
Nobody else read these last corrections.

The phone was not measured, and the app was not started by hand. This task did not read a run of main. New tests: 28. New diagnostic codes: 7. Open entries: none.
Open findings: 0 critical, 0 high, 2 medium and 1 low, in the task and in `docs/limits.md`.

## v0.688 — A command makes a box or a cylinder hollow, and the walls keep their thickness (B4.1, TASK-1210)

The command `HollowBody` exists for the agent and for the command line. The window has no button for it: this is row B4.4.

- The person gives the thickness and the open faces. `keep` says if the outside stays, or if the body becomes the space.
- The walls keep their thickness after a change of size, an undo and an open. An impossible size keeps the last good shape with a fault, and a
  check of this body gives no answer.
- The volume of a cylinder comes from its two circles, not from their 64 facets.
- A closed space, two separate walls, a space that is too small, and a body that is not a whole box or a whole cylinder are refused with the reason.

Proofs, on Windows only. Each case of row B4.1 gives its answer: 104 x 64 x 32 mm outside with walls of 2 mm has exactly 32,992 mm3. A second
calculation with cells agrees on 800 random boxes. Sixteen planted faults of sixteen make a test fail.

Another agent reviewed the row and calculated HOL-H05 and HOL-H08 again. Its own program agreed on 272 hollow bodies. It found 4 low findings, and all are
corrected: a thin wall far from the origin is now refused, and the texts say three things that were not written. Nobody else read these corrections.

The app was not started by hand. This task did not read a run of main. New tests: 40. New diagnostic codes: 2. Open entries: none.
Open findings: none.

## v0.689 — A joint holds, slides and comes to its stop at the true instant (S2.5, TASK-1620)

The app looks and works as before. No program uses this code yet: the query of S3.6 calls it.

- A joint can have a dry friction, with one value at rest and one in motion, and two stops. A joint that holds has the speed 0 exactly.
- The step finds the instant of a turn, of a start and of a stop itself, and cuts itself there. A shock takes the speed of the joint, and the module gives its
  instant, its speed and its lost energy.
- An effort that passes the hold value between the two ends of a step, and comes back, also starts the joint.
- A friction or a stop that nobody knows gives no number. More than 8 cuts in a step, or an instant that the search does not find, gives a reason and no number.
- The time of each step comes from the start of its part. It added up before, and it could miss the instant of an order by a small error.

Section 3.8 of `docs/design/sheets/pieces-reliees.md` changed: how the step finds a start, what a cut cannot see, how the joints that hold are found, and why
the solver of S7.1 is a judge here and not a part of the step.

Proofs, on Windows only. MOT-04, 05, 17, 20, 21, 22 and 49 give their answers. A second calculation with another method agrees on 700 random machines, and the
program of the reviewer on 2,200 carts and machines and 1,800 peaks of a push. Of 166
planted faults, 130 make a test fail. The other 36 change only a rounding, the speed of a search, or a check that another check repeats.

Another agent reviewed the row and calculated MOT-20 and MOT-21 again. It found 2 high and 2 low findings: a joint stayed when it had to start, because the
rate of an effort left out the speeds; a peak between the two ends of a step was not seen; the time of the steps added up; and hits that come faster and faster
give no number. The first three are corrected. A test of this correction then found that an effort that changes its sign in the step hid its peak, and this is
corrected too. The second look found no critical and no high finding, and 1 medium one.

One fixed hash is in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié (S3.12). The app was not started by
hand. This task did not read a run of main. New tests: 44. New diagnostic codes: 0. Open entries: 8 of 15.
Open findings: 0 critical, 0 high, 1 medium and 1 low. Medium: when the peak of an effort is within 1e-4 of the hold value, or when a speed almost comes to 0, the
number can be the one of the other side. The query of S3.6 must calculate with the two limits of the friction. Low: joints that hit their stops again and
again, in a shorter and shorter time, give no number.

## v0.690 — The rounds of one step meet at a corner (B3.3, TASK-0668)

The window shows no change. An agent and a script can round the twelve edges of a box in one step (ADR-0304 item 10).

- Two edges of one `RoundEdges` with a common corner meet on a mitre. Three meet on an eighth of a ball with the radius of the step.
- A box of 100 x 60 x 30 mm with twelve rounds of 3 mm has 178,568.28 mm³ true. `GetMassProperties` gives this value and its centre.
- The STEP file holds 6 planes, 12 cylinders and 8 balls for this box. A mitre is one ellipse. When a later cut goes through one round, the rounds and
  balls that touch it stay planes, so the shell stays closed.
- The rounds and the balls follow a new size of the body, and a save with an open makes them again.
- A turned body with two or three edges at a corner goes to a STEP file. The file joins the corners that are one point of a double, when the solid stays the
  same. `ChamferEdges` had this fault since v0.672: the export refused such a body.
- A hollow in the ball refuses the step with `E-EDGE-NO-ROOM`, also when each round alone has room.
- Not covered: two radii at one corner, and an edge that ends at an earlier round. They are refused with their reason.

Proofs, on Windows only. The cases of B3.3 give their answers, and the old projects open with the same design. Twenty-five planted faults of twenty-five make
a test fail. A second calculation adds columns of matter in random boxes and gives the same volume and centre.
The app was not started by hand, no other program read the STEP file, and this task did not read a run of main. Tests: 33 more. New diagnostic codes: none.
Open entries: none new. Open findings: none.

## v0.691 — The checks no longer say "good" for the known bad objects (B1.5, TASK-0667)

Eight bad objects had the word "good", and one good object had the word "refused". Each one has its right word now (ADR-0305).

- A body with no measured wall is "not verified". A sharp edge of 60 degrees or less, a solid that holds by an edge or a point only, or
  a notch whose tip is at 0.01 mm or less from the other side, is never "good". This corrects the finding E291 of `docs/reviews/2026-12-25-b-codebase-review.md`.
- A screw holds with one whole turn of thread in one closed part of a hole. A tapped hole that is open on a side, and two screws that cross, are "not verified". Material beside the axis blocks its head or its shank. A round bar on the axis is no hole, which
  corrects the first half of R-0110.
- A tool needs a straight way from outside to its place. With no such way, the answer is "not verified".
- The order of assembly has a word: "pass", "undecided" or "fail". A part that slides with no gap, and a screw that cannot leave first, give "undecided".
- The rounding of a number does not make an overlap in this check any more.

Some good designs are "not verified" now: a wedge, a drawn slide with no gap, a tool that must come with a tilt, and a screw that a later part covers.
Not covered: a countersunk head in a hole with no countersink is still "good" (R-0111), and the calculation of the screws, the tools and the order (B5).
The gap of two round parts (E290) is the next task of lane S.

Proofs, on Windows only. Seven judges compare the rules with a second method on random objects. 50 planted faults of the code each made a test fail.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 56 more. New diagnostic codes: none.

## v0.692 — The word of a gap holds for the true round faces (P0.504, TASK-0811)

`CheckInterference` and `CheckWallsAndGaps` no longer say "pass" for two round parts that touch (E290, ADR-0403). The app draws a round face with 64 flat faces, and the
two checks compared the limit with the gap of these faces. For a shaft of radius 100 the error is 0.12 mm.

- One function, `GapLimit`, gives the word of a gap for the two checks. "Pass" needs a true gap at the limit or above it, "fail" needs one below it, and each other pair is
  "undecided".
- The error goes with the face that is near. Two flat faces keep their word beside a large round face. The axis or the centre of a round face decides when it can.
- The error is larger at the sharp edge of a cut round part, and where a round comes out of a flat face at a small angle. The checks count it there (`CutRoundEdge`).
- A thin wall or a corner that the true hole removes gives "undecided", and not "fail".
- The item of `CheckWallsAndGaps` is now the pair with the worst word, and not the pair with the smallest drawn gap.
- A gap on its limit passes in `CheckInterference` too (E282).
- An excluded body has no gap check, and a function that names it does not count in `CheckFits` (E283). An overlap with it stays in the list of `CheckInterference`.
- A wall of 0.01 mm or less does not pass (E292). The row B1.5 corrected it, and a test now holds it.

What stays: the number of the gap is still the gap of the drawing, and an STL model has the word of its triangles. One false "pass" stays, and `docs/limits.md` names it:
a round surface that comes out of a flat face by less than its error, where the drawing is all inside. The wall limit beside a round hole still uses the drawn facets.

Proofs, on Windows only. Another agent looked at the row four times and found five false words, and all are corrected. It accepts ADR-0403. Its judge compared the last code with
about 7,400 random parts: one false "pass", which is the named one, and no false "fail". Only 12 of these parts were balls. Cones and tori had no random test.
One rule has no test of its own: at an inner edge, the rule of the corner gives the same distance in each case that we tried.
The app was not started by hand, and no phone ran it. The run of main at v0.689 is green on the three systems. Tests: 43 more. New diagnostic codes: none. Open entries: none new.
Open findings of `docs/reviews/2026-12-25-b-codebase-review.md` that this row closes: E290, E282, E283 and E292.

## v0.693 — The window has the tool "Fonction" and three counts for the gaps (B1.6, TASK-0669)

A person can now give the function of a gap in the window and read the answer of the check, on the PC and on the size of a phone (ADR-0306).

- "Fonction" is on the ring and in the command line. The person touches two faces and chooses one of eight functions. The window sends the same `AddFit` or
  `SetFit` as an agent. For four faces, the app shows the opposite faces that it found with their widths, and the person accepts them or touches them.
- The list says "Jeux :" with the counts of good, refused and not verified, then "Autres contrôles : pas lancés". The good count is green only when the check
  ended for this document and each line is good. A touch opens the lines, and a line opens its card.
- "Poser" gives a function to all the contacts in one group, and one Undo removes it.
- The words "all correct" went away from the status line and from the panel. This amends ADR-0229.

The window now sends 47 of the 81 commands and 16 of the 40 queries. "Lock the rotation", "never touch" and the removal of a function stay with the agent.
On a PC, a ring with no room does not show "Fonction" with no selected face. The command line has it.

Proofs, on Windows only. Twenty planted faults of the code each made a test fail. Eighteen pictures, nine on each size, were looked at on a low scale.
The app was not started by hand, and no phone ran it: row B1.7 does this. This task did not read a run of main. Tests: 65 more, and one of them needs a
Vulkan device. New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.694 — Three kept lids go from the scenario to the words on the screen (B1.7, TASK-0670)

Milestone 1 ends. A box and its lid now have three kept forms. The scenario harness checks each one (`LidCase`), and the tests of the window build the same
three lids. A gate refuses one file for two test projects, so the lid has two builders, and each side holds the same gaps.

- A lid of 62.87 mm in a slot of 63.2 mm: "2 bon", in green. The gap is 0.33 mm.
- A lid of 63.10 mm: "1 refusé", in red. The card says "Refusé. Trop serré de 0,04 mm".
- The good lid with no function: "1 pas vérifié". The window asks if the two parts rest on each other. It never says "good".

The scenario harness has a new kind of criterion, `FitsAre`, and three fixtures: "lid-good", "lid-rubs" and "lid-no-function" (ADR-0244).
The tests hold each French text of the list, on 1440 × 900 and on 384 × 823. The pictures showed one fault: on the phone, the card of a lid covered
the line "Autres contrôles : pas lancés". The card now leaves the counts free on these two sizes, and a test holds it.
On a smaller phone (360 × 740), the card docks and the counts do not show while it is open. On a phone on its side, the question of a contact covers them.

What stays: the words "Extrude · correct" stand in green above a lid that is refused (R-0112), and the old parts of the window are still in English.
**Not tried on the phone** ("Pas essayé sur le téléphone"): no phone was on the cable. Step 19 of `docs/android-test-sheet.md` gives the test.

Proofs, on Windows only. Eight planted faults each made a test fail. The app was not started by hand. This task did not read a run of main.
Tests: 12 more, and one of them needs a Vulkan device. New diagnostic codes: none. Open entries: R-0112. Open findings: none.

## v0.695 — A drawn contour becomes hollow, with its rounds (B4.2, TASK-1211)

`HollowBody` accepts an extruded contour with its arcs, and a box or an extrude with the rounds of its edges (ADR-0608, which amends ADR-0607). The command has no new field.

- The inside radius is the outside radius less the wall, and the outside radius is the inside radius plus the wall. Each arc and each ball keeps its centre.
- An outside radius that is not larger than the wall gives a sharp corner. The warning `W-HOLLOW-SHARP-CORNER` says the radius and the wall.
- The volume, the centre and the STEP file have the true arcs and balls.
- The walls are refused, with the reason, when they leave no space, when a side is too short, and when a round is on an edge of the open side and the wall is not thicker than it.
- A new size that makes the step impossible keeps the last good shape with a fault. Then the checks give no word "good".

What stays: a chamfer, a hole, a second body and a copy of an extrude are refused. An arc must touch its two neighbours with no corner. A new size that makes a corner sharp gives no new
warning. A box with twelve rounds takes one to three seconds, and up to 30 when it is turned before the hollow.
`CheckWallsAndGaps` stops at its work limit for a box with eight rounds, and gives no verdict. The window comes with B4.4.

Proofs, on Windows only. A second calculation, with distances and no contour, judged 556 random contours. 21 planted faults of the code each made a test fail.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 42 more. Another agent accepts ADR-0608; its four low findings are corrected. New diagnostic codes: `W-HOLLOW-SHARP-CORNER`.

## v0.696 — The walls stand in the one list of the checks, with a limit and its source (B2.4, TASK-0671)

The list of the window is now "Contrôles :". It counts the gaps and the thinnest wall of each printed part (ADR-0307).

- A requirement can have a measure (`wall`) and a source. `CheckWallsAndGaps` then takes its value as the limit by itself, for the parts that it names, or for
  each printed part. An older file has neither field and opens with the same design. A named requirement
  with no measure keeps its rule, but near a round face its word can become "undecided".
- An estimate, an assumption and a failed test never give "good". They can give "refused". Beside a round face, the word holds for the true round.
  These rules are for a requirement with the measure. The wall of an STL body never gives "good" by such a limit.
- A wall of 1.0 mm for a limit of 1.2 mm: "Refusé. Trop mince de 0,20 mm", with the source of the limit. A touch on the line selects the part, and two red
  marks show the two points of the check on its two faces.
- With no limit, a part is "pas vérifié", with its thickness. A good lid is thus no longer all green before an agent gives the limit.
- "Extrude · correct" left the rows of a part, and R-0112 is closed. The text of a card has 17 pixels. No text goes under the bar of the open list, and on a
  screen that is too narrow the title of the counts leaves, so no word is cut.

What stays: marks for the walls and the gaps only, which the row permits. The window has no field for the limit: the agent gives it. The other checks
get their lines in their rows. Each command starts all the checks again (R-0113).

Proofs, on Windows only. Twenty-one planted faults each made a test fail. The pictures of the two sizes were read. The app was not started by hand, and no phone ran it.
This task did not read a run of main. Tests: 18 more, and one of them needs a Vulkan device. New diagnostic codes: none. Open entries: R-0113. Open findings: none.

## v0.697 — More rows can start while the window is made (P0.505, TASK-1212)

The owner asked on 2026-12-25 if work can go forward while the window is made. The plan and the tool of the lanes change, and the app does not (ADR-0291, items 6 and 7).

- The tool permits the answers of the first four blocks with work, in place of three. B3 and B4 have one row left each, and both rows wait for the window. So B5.0 can start.
- The owner freed seven far answers by name: B7.0 with no end, and B9.0, B10.0, B17.0, S8.0, S9.0 and S10.0 until 2026-12-27 at 09:00 UTC. In `lane.js next`, each other
  free row of the list goes before them.
- The new row B3.5 has the commands `SetChamfer`, `SetRound` and `RemoveFeature`. B3.4 keeps the window. B6.3 needs B3.5 and not B3.4. The plan has 339 rows.
- The typed mass (S3.1) needs S2.2 and not the judge of the motion (S2.7). S3.2 and S3.3 now name S2.7.

What stays: the number four is fixed. A block whose last row waits for a row that is not finished still keeps its place. The cases of B3.5 are in `edits.json`, which names them B3.4.

Proofs, on Windows only. `check.js` finds no fault in the new plan. Each planted fault of the number, of the names, of the end date and of the order made a test fail.
This task did not read a run of main. Tests: one more, and two changed. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.698 — A motor follows its order, or the calculation says why it cannot (S2.6, TASK-1621)

The app looks and works as before. No program uses this code yet: the query of S3.6 calls it.

- A joint can have a motor, with its line of effort and speed, its rotor, and a transmission that loses effort in the two senses. A motor that nobody knows gives no
  number. A voltage with no row in the data sheet has no word.
- An order goes to a place in a time, holds a place, or releases the joint. The motor follows it as far as it can.
- The calculation compares the motor with its rated effort, its protections and the lag that the person accepts. Without an accepted lag, the word is "depends".
- The runs use the low and the high value of each number that is not exact, in each combination. When two runs give different words, the word is never "good", and the
  calculation names the number that decides. With more than 10 such numbers, the word is "not verified".
- The caller gives the instants of the sudden changes of an outside force, and the shortest time of a push. The runs then see a push of 3 ms.
- A search gives the shortest time of a move and the largest rotor.

Sections 3.10, 3.13 and 4 of `docs/design/sheets/pieces-reliees.md` changed. The two runs of the first text, all numbers good together and all bad together, can miss
the bad side: each combination now has its run.

What stays for S3.6: one motor that drives several joints with a loss, an order that waits for a part or for a sensor, and a program with several motors. S3.6 must
read the times of the outside forces in the forces themselves. A caller that says that there are none can get a false "good".

Proofs, on Windows only. MOT-08 to 14, 23 to 26, 28, 32 (its motor), 35 to 42, 46, 48, 50 and DAT-101 to 103 give their answers. The search with a loss agrees with a list of
all the states on 9,000 random machines. A second way agrees with the words on random efforts and on all the corners of random numbers. Fifty planted faults each
made a test fail.

Another agent reviewed the row. It found 4 high, 4 medium and 2 low findings: a short push was not seen, the state of the numbers was lost, two runs were not
enough, and a peak of the effort fell between two points. The second look found 1 medium one: a release at the end of the program gave no word. All are
corrected, and each has a test.

One fixed hash is in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié (S3.12). The app was not started by
hand. This task did not read a run of main. New tests: 74. New diagnostic codes: 0. Open entries: none new. Open findings: none.

## v0.699 — The answers of "ready to make" exist before their code (B7.0, TASK-1215)

`Design.Tests/Making/Cases/` holds 33 cases: M7-1 to M7-30, DAT-112, DAT-116 and FIT-106. They have 409 answers, each with its formula, and 105 planted
errors. No code reads them yet. The rows of B7, and B8.4, read them and must not change them.

- The 117 widths IT6 to IT14 were read in ISO 286-1:1988, and the general tolerances in ISO 2768-1:1989. Both were read in the free Indian copies of the standards.
- The present edition of ISO 1173 is 2001. Its text is not free, so the sizes of the bit and of its socket keep the mark "edition 1975".

A second agent calculated 274 numbers and 60 words apart, before it opened the cases. All the numbers agree, and 59 words. The last word is "not-verified" on a
press of a pin, and the rule of the sheet gives it. The review found four planted errors that did not follow from their fault, and one false "good".

The sheet had two false "good", and this row corrected them. At layers of 0.16, a groove of 2.44 is at the middle of a layer: "depends". For the slanted lip
(M7-29, row B8.4) the class counted for the widths and not for the heights: with IT11 at layers of 0.08 it is "depends", and with IT9 it is "good".
`docs/design/order.md` still has the old "bon" in the line of B8.4, and this row could not change that file.
The planted error "two different bands" of M7-5 changed no number, so the case has one more pair that shows it.

What stays: section 7.8 of the sheet gives two words for a pocket of IT11, and the case keeps "refused". IT14 has no width at 1 mm or less. The data sheets of
the makers in DAT-112 were not read again. The exact texts of M7-17 and M7-27 come from the rules of the sheet.

Proofs: a script compared each number with the sheet, and each planted error misses its answer. No test was added. This task did not read a run of main.
New diagnostic codes: none. Open findings: none.

## v0.700 — A person can type the mass of a body, and one query gives its inertia (S3.1, TASK-1622)

`SetBodyMass` keeps the mass that a scale gave, in grams, with its low side, its high side, its state and its source. `GetInertia` gives the mass, the centre
in mm and the inertia in kg.m2 (ADR-0805). The point of the inertia is the centre of mass, and its axes are those of the document.

- A typed mass wins over a calculated one, and `massFrom` says which one it is. With no material and no typed mass, the answer is `not-verified`, with no number.
- A material gives the density. With the filling `full`, the answer has a low side, a typical number and a high side. With a percent, it has the two sides only.
  With no filling, the low side is 0.
- A move keeps the typed mass. After another change of the shape, of a known material or of a known filling, the number stays, but its state is `supposed`.
- A union has no typed mass. An instance uses the mass of its source, until it has its own.
- `reasons` says each thing that is not sure. Only an empty list says that each number is sure.
- The mass is two optional fields of `MakingRecord`. Each kept old project keeps its bytes and its design.

What stays: the inertia supposes the same matter at each place, and `reasons` says it for a print. The low side holds when each place has at least the typed
filling. A volume from flat facets can be a little too small. The window has no place for the command and the query: an agent uses them.

Proofs, on Windows only. MOT-15 gives its answer from a material and from a typed mass, before and after a turn. A second calculation with exact decimal numbers
agrees on 40 random bodies. 39 planted faults each made a test fail. Another agent accepts ADR-0805. It found 3 medium and 2 low findings, and all are
corrected: a moved body with a fault had a sure mass, a supposed density gave no reason, and the material of an instance removed the mass of its source.
The app was not started by hand, and no phone ran it. This task did not read a run of main. New tests: 32. New diagnostic codes: `E-MAKING-MASS-INVALID`.
Open entries: none new. Open findings: none.

## v0.701 — Box 1 and the hinge box exist as files, with their answers (B5.0, TASK-1213)

`Design.Tests/Objects/Cases/` holds box 1, the hinge box and a thick bar. The tests make each one with the commands of today. The app does not change.

- Two agents calculated each size and each answer apart, before the program saw a file. The program finds the same volumes, sizes, walls and gaps.
- The first set of faults of `docs/design/objects.md` is there: 13 for box 1 and 6 for the hinge box, with two controls: one stays good, and one depends. Ten faults get
  their word or a new line today. The other ones name the row that brings their word.
- `today.json` holds each word of a good file that is not "good", with its row. When a row is done, a test fails until its words left that list.
- Box 1 today: one touch "undecided" (its function judges it), the order stops at its work limit (B5.1), the travel stops at the bump (B5.5).
- The hinge box today: the pin in the base "not verified" (B11.16), 31 pairs beside a round face and two edge contacts "not verified" (B5.8), three kinds
  of touch "undecided", the order (B5.1), and the travel, which counts the closed rim as a contact (B5.11). No screw is in the two objects, so the
  checks of a screw and of a tool have nothing to judge.
- DAT-106 to DAT-110 give the catch with the sizes of the made part. A bar of 10 mm filled at 10 % gets "not verified" and no number.
- Three numbers of `objects.md` and one count of `order.md` were wrong. They are corrected.

What stays: no row names the lines that go to B5.8 here: round faces, edge contacts, tipping, balance, the bag, and the smallest size of a bought part. The travel of the two good files stops at a contact, so it proves nothing before B5.5 and B5.11.

Proofs, on Windows only. Planted errors in the files each made a test fail. Another agent calculated two cases again and found four medium and four low findings.
All are corrected. The app was not started by hand, and no phone ran it.
This task did not read a run of main. New tests: 31. New diagnostic codes: none. Open entries: R-0114, a pressed pin can be refused because of the direction
of its round step. Open findings: none.

## v0.702 — An outside judge confirms the motion of the linked parts (S2.7, TASK-1624)

`eng/mujoco-judge` runs MuJoCo 4.2.0 on this PC, at the pin of ADR-0600. It writes `eng/judges/cases/motion/results.json`. A normal test compares our motion
with these numbers. The quick check and GitHub do not run the judge. `Design.Mechanics` and the app do not change.

- Our numbers agree with the judge in the 16 machines: at most 0.1 % on an effort and 1 % on a free motion. Each case runs at two steps, and a result that
  changes too much with the step is "not decided". An absent program, or another version, gives "not run".
- MuJoCo has another friction, softer stops and no loss in a gear. A block that holds is thus judged by the formula only. Section 8 of
  `docs/design/sheets/pieces-reliees.md` gives the cases, the differences, what goes into the hash and the times.
- Five motions hold their hash (case MOT-34). The tests read them on Windows here. GitHub reads them on the three systems after the merge.
- Speed on this PC, in Release: 12, 45 and 88 microseconds for one step of 1, 2 and 18 joints. Three seconds of motion take 0.02, 0.04 and 2.7 seconds.
  Not tried on the phone.
- The gate of the unused code (ADR-0292) counts a program of a judge as a judge: an item that only a judge uses is refused.

What stays: 200 random machines were compared by hand. 144 agree, 53 differ and 3 are not decided. Of the 22 worst, run again with a stiffer stop, 17 agree,
3 differ less and 2 are not decided. 34 were not run again. R-0702: with 8 cuts of a step, 8 of 100 random machines get a reason and no number.
`Design.Tests/Mechanics/Cases/MOT-34.json` still says that the sheet does not give the content of the hash. The sheet gives it now. This row cannot change
that folder, so the next row that opens the file corrects it.

Proofs, on Windows only. Eight planted errors in the module each make a test fail. Another agent calculated two cases and seven more motions again, and found
four low findings. Three are corrected, and the fourth is the sentence of MOT-34. The app was not started by hand, and no phone ran it.
This task did not read a run of main. New tests: 36. New diagnostic codes: none. Open entries: R-0702. Open findings: none.
