---
date: 2026-12-25
commit: b096d4e7
ledger: v0.667
previous: 2026-12-20-codebase-review.md
---

# Codebase review — 2026-12-25

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `b096d4e7` at v0.667 on `main`. Sixty-nine ledger entries follow v0.598, which the last review examined, and 12 of them are
product milestones. The range is `70728a98..b096d4e7`.

Four agents read the code, each one a part: the engine and the saved data, the window and the hosts, the gates and the documents, and the
calculations. None of them wrote this code. The session that wrote this file read the lines of each high finding again. The evidence of a finding is of its reader.

## Summary

- **Of the 26 findings that were open, 24 are fixed or closed.** V29 is open in one part, and V249 is open. **[Observed]**
- **Five new findings are high.** Three are false answers of the present checks, or a fault that disappears (E277, E278, E279). Two lose work on the phone
  (V251, V252). **[Observed]**
- **The weak place of the engine is a body with a fault.** Each command, check and export has its own rule for it. **[Observed]**
- **The weak place of the hosts is the phone.** It writes each failure in a log that no person reads, and its rules for files came before the charter.
  **[Observed]**
- **The kinds of record and the shape steps are good.** 181 random projects of 40 to 45 rounds gave the same design after open, fork, undo and redo.
  **[Observed]**
- **The expected answers are good.** A reader calculated 60 cases of the gaps, the catch, the hollow, the rounds and the repeats again, and all agree. **[Observed]**
- **No new transcendental function is in the code of `Design.*`.** `DeterminismCallGateTests` passes. **[Observed]**
- **Open findings: 0 critical, 5 high, 12 medium and 14 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit. The script gave the exact values of the last review at `70728a98` for the lines, "must" and "do not".

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 22 | `.csproj` lines in `3DEngine.sln`. The last review gave 19. |
| Production source lines | 86,719 (663 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 79,406. |
| Test source lines | 105,170: Design.Tests 67,431, Client.App.Tests 33,251, Client.Core.Tests 4,422, Client.OpenCv.Tests 66 | The four test projects. The last review gave 94,437. |
| Tests | 5,002 in the test list: 3,315, 1,279, 405 and 3 | `dotnet test --list-tests`, with the count of `eng/test-floor.txt` for Client.OpenCv.Tests. The last review counted executed tests: 4,086. |
| Gate classes | 29 | Tracked files whose name ends in `GateTests.cs`. `eng/repo-gates` gives 744 runs of 212 checks, 0 failed. The last review gave 24. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 7 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 9. |
| ADRs | 297 in force: 129 accepted, 168 amended | The front matter of `docs/adr/`. None is proposed. The last review gave 264. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 5 | E277, E278, E279, V251, V252. The last review gave 1. |
| Findings: medium | 12 | E280, E281, E282, E283, E284, E285, V253, V254, T221, T222, T223, T224. The last review gave 6. |
| Findings: low | 14 | V29, V249, E286, E287, E288, E289, V255, V256, V257, V258, T225, T226, T227, T228. The last review gave 19. |
| Lines in the rule files | 2,990 | The ten files of `docs/templates.md`, section 6, `wc -l`. The last review gave 5,526, before the old documents left (TASK-0653). |
| Sentences with "must" | 47 | `grep -o -w -i must` on the same files. The last review gave 65. |
| Sentences with "do not" | 58 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 75. |

## Findings of the previous review

Only the findings that were open there have a line. Each other one was closed before, and `git show 0ff8c67d:docs/reviews/2026-12-20-codebase-review.md` gives its state.

- **E13** — Fixed. TASK-0618. `Design.Contracts/QueryResult.cs:13`. **[Observed]**
- **E19** — Fixed. TASK-0619. `Design.Core/DocumentSession.cs:326, 351`. **[Observed]**
- **E21** — Fixed. TASK-0617. `IGeometryBackend` has `Release`, and `CommandBus.cs:305` uses it. Two comments are false now (T227). **[Observed]**
- **E24** — Fixed. TASK-0628. `Document.cs:112`. The owner accepted the other part before. **[Observed]**
- **E34** — Closed. The owner accepted it (TASK-0624). **[Observed]**
- **E84** — Fixed. TASK-0627. `DocumentJournal.cs:116`. **[Observed]**
- **E262** — Fixed. TASK-0630. `Queries/PrismPassage.cs`. R-0107 stays open for a bar along Z. **[Observed]**
- **E275** — Fixed for its four checks. TASK-0616. `DocumentSession.cs:309`. `CheckAssemblyOrder` still holds the section, and nobody measured its time. **[Observed]**
- **T32** — Fixed. TASK-0626, ADR-0280. **[Observed]**
- **T37** — Fixed. TASK-0620. **[Observed]**
- **T143** — Fixed. TASK-0633, ADR-0285. **[Observed]**
- **T207** — Fixed. TASK-0625. `DesignSurface.cs:82`. **[Observed]**
- **T209** — Fixed. TASK-0625. **[Observed]**
- **C1** — Fixed. TASK-0629. No source names the two markers. **[Observed]**
- **P1** — Closed. Measured and accepted, TASK-0631. **[Observed]**
- **V15** — Fixed. TASK-0632. `Client.Vulkan/GpuMesh.cs:18`. **[Observed]**
- **V29** — Open in one part. TASK-0622 did the others. The pinch of step 6 has no run on the phone (`docs/android-test-sheet.md:5`). **[Observed]**
- **V84** — Fixed. TASK-0625. **[Observed]**
- **V88** — Fixed. TASK-0623. **[Observed]**
- **V141** — Fixed. TASK-0621. The ledger gives 100 starts with no crash. **[Observed]**
- **V143** — Closed. The owner accepted it (TASK-0624). **[Observed]**
- **V144** — Fixed. TASK-0622. ADR-0079 item 5. **[Observed]**
- **V242** — Fixed by TASK-0627, then partly back. V256 has the new part. **[Observed]**
- **V246** — Fixed. TASK-0625. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **V250** — Fixed. TASK-0622. A run on the phone shows the way back. **[Observed]**

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. `DependencyDirectionGateTests` passes. The range changes these parts. **[Observed]**

- **Three new projects.** `Design.Values`, `Design.Mechanics` and `Design.Electric`. Each calculation block references `Design.Values` only (ADR-0295, 0801, 0400).
- **New names.** Each project and each class has a name that says what it does (ADR-0294).
- **One description for each kind of record** (`Design.Core/HistoryKinds/`), and one place for each step that makes a shape.
- **The frame of the new window** (`Client.App/Window/`). The old window can only become shorter (ADR-0802).
- **The texts of the window** are in two language files.
- **The rules of the run.** Four lanes, a quick check on the PC, and a merge that does not wait for GitHub (ADR-0289 to 0291).

## 2 Patterns in use

- **Expected answers before the code.** Another agent writes the cases, and the programmer cannot change them. **[Observed]**
- **A reviewer with its own calculation.** The reviews of S1.2, B1.2, S5.2 and S5.3 found false "good" that the cases did not show. **[Observed]**
- **A judge with each choice.** S5.3 compares its words with all choices of small random circuits. The wall check has no such judge, and E278 is there. **[Inferred]**

## 3 Review of the code

#### E277 · High · A step on a body with a fault removes the fault · Observed

- **Where.** `Design.Core/Commands/TranslateCommandHandler.cs:125`, `RotateCommandHandler.cs:129`, `SubtractCommandHandler.cs:142`, `BooleanStep.cs:83`.
- **What.** The new `BodyRecord` has no `Fault`. After `Translate` or `Union`, `GetFeatures` says "correct" for a body whose last rebuild failed. **[Observed]**
- **Evidence.** A run: an extrusion of 10 x 10 x 10 whose sketch crosses itself after a move of a point has `W-SKETCH-REBUILD-FAILED`. After `Translate` the fault is gone, the triangles keep the old volume of 1000, and the STL file is written. **[Observed]**
- **Correction.** The new body takes the fault of its operand. A refusal is not possible, because an old file with such a step must open. **[Recommended]**

#### E278 · High · The wall check says "pass" when its search is not complete · Observed

- **Where.** `Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs:182`.
- **What.** A body with no wall found passes, also when the search stopped before its end. ADR-0299 item 2 says that no limit passes then. **[Observed]**
- **Evidence.** Two readers found it apart. A rod with side edges of 0.429 and 1.033 mm and a limit of 1.2 mm gives no thickness, "not complete" and "pass": 54 of 60 random rods. 18 of 400 random STL chips also passed with no wall. **[Observed]**
- **Correction.** No wall and not complete gives "undecided". ADR-0252 item 3 changes too. **[Recommended]**

#### E279 · High · The screw check and the tool check skip a body with a fault and say "pass" · Observed

- **Where.** `Design.Core/Queries/CheckScrewsQueryHandler.cs:91`, `CheckToolAccessQueryHandler.cs:104`.
- **What.** A body with no exact solid is skipped with no word. `docs/limits.md` names only an STL model. **[Observed]**
- **Evidence.** A run: a block with no hole between two plates gives "fail, overlap". After an edit that gives the block a fault, the answer is "pass". **[Observed]**
- **Correction.** A skipped body gives "undecided" with its identifier. **[Recommended]**

#### V251 · High · The phone loses work in silence and shows "saved" · Observed

- **Where.** `Client.Android/PhoneHost.cs:147, 240, 265`, `Client.App/PhoneFiles.cs:176`, `Client.App/SessionScreen.cs:1095`, `Client.Vulkan/Window.FileDialog.cs:216`.
- **What.** A write that fails at the pause or before "New part" gives a line in the log only, and the top bar shows "saved". The write empties the only saved file first. The next start of the program deletes the working files, also those of a part that was never saved. **[Observed]**
- **Evidence.** A program on the built assemblies: `E-IO-SAVE-FAILED`, "mm · saved", 2 bodies in the project and 1 in the file. After `Clear()`, no file stayed. No run on a phone. ADR-0205 items 3 and 4 decide the deletion. Promises 3 and 9 of the charter say the contrary. **[Observed]**
- **Correction.** "Saved" only after a complete write. Show the failure. Keep each working file that has no complete write, and offer it at the start. **[Recommended]**

#### V252 · High · The phone writes an old project over a newer file, with no change on the phone · Observed

- **Where.** `Client.Android/PhoneHost.cs:172, 254-265`, `Client.App/PhoneFiles.cs:184`.
- **What.** At each pause the phone writes its project to the shared file, also when nothing changed. A change that the PC made in the meantime is lost. **[Observed]**
- **Evidence.** A program on the built assemblies: the file had 3 bodies, and after the pause it had the old one. No run on a phone. **[Observed]**
- **Correction.** Write only when the project changed after the last write. Before an automatic write, compare the file with the last known bytes. **[Recommended]**

#### E280 · Medium · The print export writes a body that has a fault, with no word · Observed

- **Where.** `Design.Core/Geometry/StlExport.cs:75`.
- **What.** The export looks at the mesh only, so the person prints an old shape. **[Observed]**
- **Evidence.** A run: the body of E277, before the `Translate`, gives 684 bytes and no error. **[Observed]**
- **Correction.** Refuse the part with `E-GEOM-BODY-FAULTED`. **[Recommended]**

#### E281 · Medium · A copy of a copy is refused with a false reason · Observed

- **Where.** `Design.Core/Commands/AddInstanceCommandHandler.cs:78`, `AddPatternCommandHandler.cs:104`.
- **What.** The command looks for the first source only, and not for the end of its chain. **[Observed]**
- **Evidence.** A run: a box, a copy of it, a hole in the box, then a copy of the copy gives `W-INSTANCE-SOURCE-GONE`. **[Observed]**
- **Correction.** Use `KernelProjection.End`, as `InstanceFollow` does. **[Recommended]**

#### E282 · Medium · A drawn size on its limit is refused by the walls and the gaps · Observed

- **Where.** `CheckWallsAndGapsQueryHandler.cs:157, 183`, `CheckInterferenceQueryHandler.cs:144`.
- **What.** The comparison has no tolerance. Section 11.5 of the register of names says that 0.000001 mm past a limit is inside, and `CheckFits` follows it. **[Observed]**
- **Evidence.** A run: a plate from 1.6 to 2.8 mm measures 1.1999999999999997 and fails the limit of 1.2. **[Observed]**
- **Correction.** Use `FitTable.OnLimit` in the three places. **[Recommended]**

#### E283 · Medium · An excluded body is still checked · Observed

- **Where.** `Design.Core/Queries/CheckFitsQueryHandler.cs:49-66`, `CheckWallsAndGapsQueryHandler.cs:443`.
- **What.** Only the pairs with no function leave it out. Section 11.7 of the register of names says that an excluded body has no check of the gap. **[Observed]**
- **Evidence.** A run: an excluded bar with a good function keeps the whole "good". An excluded block at 0.02 mm makes the gap limit fail. **[Observed]**
- **Correction.** Leave out excluded bodies in the two queries. An empty list is then "not verified". **[Recommended]**

#### E284 · Medium · To print two records stops the process · Observed

- **Where.** `Design.Core/HistoryKinds/RecordKinds.cs:55` (`RecordEdit.Reversed`), `Design.Electric/MotorRow.cs:9`.
- **What.** The generated text of a record prints a property of its own type without end. A failed test or a line of a log would do it. **[Observed]**
- **Evidence.** A run of both: the stack overflows, and no `catch` stops it. No code prints them today. **[Observed]**
- **Correction.** Make these properties methods. The branch of S5.4 corrects `MotorRow`. **[Recommended]**

#### E285 · Medium · A circuit accepts exchanged sides and gives a false "good" · Observed

- **Where.** `Design.Electric/CircuitExtremes.cs:39`, `MotorRow.cs:25`, `CircuitChecks.cs:14`.
- **What.** The low side of a number can be above its high side. A motor that turns the other way needs a negative voltage. A source of -48 V is "good". **[Observed]**
- **Evidence.** A run: a motor that needs 5 V gets "good" with exchanged battery sides, and "depends" with the right order. No program calls the module today. **[Observed]**
- **Correction.** Refuse a wrong order. The branch of S5.4 corrects the three. **[Recommended]**

#### V253 · Medium · The phone cuts a damaged project and does not say so · Observed

- **Where.** `Client.App/LocalSessionHost.cs:46, 83`, `Client.Android/PhoneHost.cs:52, 116, 205`.
- **What.** No program reads `OpenWarnings` of the phone host. The write at the pause then puts the cut file over the original. Other failures of the phone go to the log only. **[Observed]**
- **Evidence.** A program on the built assemblies: a file of 571 bytes with a torn last line gave `W-IO-TRUNCATED`, and the original then had 329 bytes. **[Observed]**
- **Correction.** Show the first warning in the window, and do not write the original before a change. **[Recommended]**

#### V254 · Medium · The docked answer card covers "Accept" and tools of the ring on the PC · Observed

- **Where.** `Client.App/Window/AnswerCard.cs:225, 231`.
- **What.** With the card at the right and a proposal that waits, a press on "Accept" does nothing in a small window. **[Observed]**
- **Evidence.** The frames of `AnswerCardTests` with the real dispatch: at 960 x 540, 1000 x 640 and 1100 x 700 it fails, and at 1200 x 760 it works. The card also covers 4 to 6 tools at 960 x 1040. **[Observed]**
- **Correction.** Give the card the rectangles of the proposal. Dock at the bottom when the right place meets a tool. **[Recommended]**

#### T221 · Medium · Merges double lines in the lists, and no gate refuses it · Observed

- **Where.** `docs/INDEX.md:26-33`, `docs/fr/ou-on-en-est.md:21-27`.
- **What.** The index has three rows for `Design.Electric/` and three for `Design.Values/`. The page of the owner has three doubled rows that disagree. **[Observed]**
- **Evidence.** All 744 runs of the gates pass on this commit. The entry v0.664 had corrected the index, and the doubles came back at v0.666. **[Observed]**
- **Correction.** This review removes the old rows. A gate must refuse a first cell that comes two times in a table of these two files. **[Recommended]**

#### T222 · Medium · A new calculation project can escape the determinism gate · Observed

- **Where.** `Design.Tests/Governance/DeterminismCallGateTests.cs:41`, `Design.Tests/Hosting/DocumentWriteGateTests.cs:46`, `BuiltAssemblyReferenceTests.cs:45, 53`.
- **What.** Each gate holds its own list of projects, and nothing compares it with the references of `Design.Core`. **[Observed]**
- **Evidence.** An injection in a copy: a project `Design.Boards` with `Math.Pow` that `Design.Core` references. The determinism gate passed. Four other checks failed, and none names this list. The seven present projects are in it. **[Observed]**
- **Correction.** Calculate the list from the graph of the references. **[Recommended]**

#### T223 · Medium · The quick check decides a merge, but its files are not gate files · Observed

- **Where.** `eng/write-set-check/Judge.cs:85`.
- **What.** `IsGateFile` does not name `eng/quick-check/` and `QuickCheckTests.cs`. A task with the pattern `eng/**` can weaken them. **[Observed]**
- **Evidence.** An injection: the judge printed "pass" for such a change, and it refused the same task for `eng/test-floor.txt`. **[Observed]**
- **Correction.** Add the two paths to `IsGateFile` and to `docs/templates.md`, section 2. **[Recommended]**

#### T224 · Medium · Sessions merge without a read of the run of `main` · Observed

- **Where.** `docs/design/order.md`, section 2, step 15.
- **What.** The rule asks for this read before each merge. Seven entries from v0.651 to v0.667 say that their task did not read a run. **[Observed]**
- **Evidence.** None of the last 25 runs of `main` is red (7 are cancelled), so no fault was missed. **[Observed]**
- **Correction.** `lane.js lock merge` asks for the number of the run, or a gate reads it in the ledger entry. **[Recommended]**

#### E286 · Low · Two checks have opposite rules for "nothing to check" · Observed

- **Where.** `CheckWallsAndGapsQueryHandler.cs`, `Design.Values/Verdict.cs:28`.
- **What.** With one body, the gap limit gives "pass" with 0 items. `CheckFits` gives "not verified" for no line. **[Observed]**
- **Evidence.** A run of the two. ADR-0252 item 4 decides the first one. **[Observed]**
- **Correction.** One rule: "undecided". **[Recommended]**

#### E287 · Low · Two sections of the register of names disagree on a gap that is too tight and too wide · Observed

- **Where.** `docs/design/registry.md`, sections 11.1, 11.2 and 11.3, `Design.Values/FitTable.cs:105`.
- **What.** A gap from 0.05 to 0.25 in the range 0.07 to 0.22 is "refused". A real gap of 0.15 is good, so sections 11.1 and 11.3 give "depends". **[Observed]**
- **Evidence.** `FitTableTests` holds the word of section 11.2. **[Observed]**
- **Correction.** Choose one rule in the register of names. **[Recommended]**

#### E288 · Low · The constant g is closed to the motion · Observed

- **Where.** `Design.Mechanics/Bars/Catch.cs:15`.
- **What.** The comment says "the one constant of the module", but only the bars can read it. **[Observed]**
- **Evidence.** Read at b096d4e7. **[Observed]**
- **Correction.** One `internal` constant in `Design.Mechanics`, in the first row that needs it. **[Recommended]**

#### E289 · Low · The kept old projects hold none of the eight new commands · Observed

- **Where.** `testdata/projects/`.
- **What.** The commands of the functions of a gap, of the data sheets and of the materials are in no kept project. **[Observed]**
- **Evidence.** A count of the commands in the eight files. **[Observed]**
- **Correction.** Add one project that the app of this version writes. **[Recommended]**

#### V255 · Low · A French sentence contains an English kind, and one body has two names · Observed

- **Where.** `Client.App/Ui/ConstraintCard.cs:79`, `SessionScreen.cs:1097`, `HistorySteps.cs:119`, `WindowUi.Ring.cs:837`, `WindowUi.Rows.cs:527`.
- **What.** Examples: "État de Box 3957a47f", "Supprimer Solid et ses liaisons". After a move, the path line says "Solid" and the list says "Box". **[Observed]**
- **Evidence.** A program with the French texts. **[Observed]**
- **Correction.** One function gives the shown name of a body, from the language files. **[Recommended]**

#### V256 · Low · A material, a data sheet and a function of a gap start the slow reads again · Observed

- **Where.** `Client.App/ShapeChanges.cs:28`, `ViewLines.cs:32`.
- **What.** The overlaps, the marks, the travel and the screws run again after a change that moves no shape. It is a part of V242 that came back. **[Observed]**
- **Evidence.** A count of the reads after `making.changed`, `data-sheet.created` and `fit.created`. **[Observed]**
- **Correction.** Exclude the three kinds, and test each kind of `RecordKinds`. **[Recommended]**

#### V257 · Low · The command line on Windows cannot give a large data sheet · Observed

- **Where.** `Design.Cli/ArgParser.cs`, `Design.Values/Library/DataSheetText.cs:15`.
- **What.** The limit of a sheet is 64 KiB, and Windows refuses an argument of 40,000 characters. **[Observed]**
- **Evidence.** A run: `ENAMETOOLONG` at 40,000 characters, and 20,000 passed. **[Observed]**
- **Correction.** `--param sheet=@file`. **[Recommended]**

#### V258 · Low · Code for "a host with no files" has no program since R34 · Observed

- **Where.** `Client.App/PhoneFiles.cs`, `WindowDispatch.cs:825` (`ImportStl`), `IDocumentFiles.Resolve`.
- **What.** Only tests call it, and two comments still say "the phone". **[Observed]**
- **Evidence.** A search of the calls. **[Observed]**
- **Correction.** Remove the code and the comments. **[Recommended]**

#### T225 · Low · A decision with the number 1000 or higher is read by no gate · Observed

- **Where.** `AdrGateTests.cs:343, 352`, `AdrEnforcementExistsGateTests.cs:30`, `AffectsCitationGateTests.cs:110`, `TaskGovernanceGateTests.cs:119`.
- **What.** `docs/design/order.md`, section 4, gives ADR-1000 and up when a block ends. The gates read names that start with 0. **[Observed]**
- **Evidence.** An injection in a copy: `1000-a-bad-record.md` with a false status. All runs passed. **[Observed]**
- **Correction.** Read four digits. **[Recommended]**

#### T226 · Low · `slow-tests.txt` names too few paths · Observed

- **Where.** `eng/quick-check/slow-tests.txt:9, 14, 21`.
- **What.** A change of `Design.Kernel/Brep.cs` leaves out the wall test of the good lid. `@design` lacks `Design.Values`. One pattern matches no file. **[Observed]**
- **Evidence.** `quick-check.js --plan` for such a change. GitHub still runs these tests after the merge. **[Observed]**
- **Correction.** Name the projects, and refuse a pattern with no match. **[Recommended]**

#### T227 · Low · Some sentences are false now · Observed

- **Where.** `docs/limits.md:28, 146`, `CLAUDE.md:146`, `docs/templates.md:376`, ADR-0282 item 3, `docs/design/README.md:87`, `docs/glossary.md:96`, `Design.Core/CommandBus.cs:415`, `DocumentSession.cs:190`.
- **What.** Example: "No test opens a set of kept old projects". `OldProjectTests` does it since v0.634. **[Observed]**
- **Evidence.** Read at b096d4e7. **[Observed]**
- **Correction.** Correct each one in the next task that changes its file. This review corrects `docs/limits.md`. **[Recommended]**

#### T228 · Low · The quick check does not build the program of the phone · Observed

- **Where.** `eng/quick-check/quick-check.js:141`.
- **What.** It builds `3DEngine.sln`, which does not hold `Client.Android`. A renamed member of `Client.App` can break the phone on `main`. **[Observed]**
- **Evidence.** Read. The note says only that no test of the PC starts it. **[Observed]**
- **Correction.** The note also says "not built", and asks for a branch `ci/<name>`. **[Recommended]**

## 4 The next planned task

The high findings come before the next product row of the lane that repairs them (`docs/templates.md`, section 7). Lane S takes two repairs with free numbers:

1. **P0.501**: E278, E279, E277, then E280, E282, E283 and E286, which are in the same files.
2. **P0.502**: V251, V252 and V253, with a change of ADR-0205.

Then lane S closes S5.4, which corrects E285 and a part of E284. **[Recommended]**

## 5 Research for that task

- E277: `BodyRecord.Fault` exists, and `Regeneration` writes it. A new step reads the record of its operand. **[Observed]**
- E278: `WallMeasure.Complete` is already there. ADR-0252 item 3 gives the false rule. ADR-0299 item 2 gives the right one. **[Observed]**
- V251: the desktop keeps its working files and offers them at the start. The phone has `PhoneFiles.Clear` in their place (ADR-0205 item 4). **[Observed]**

## 6 Recommended approach

Give one rule for a body with a fault, and write it in one place: a step keeps the fault, a check gives "undecided" with the identifier, and an export refuses. A
test goes over each command, each check and each export, so that a new one cannot forget it. **[Recommended]**

For the phone, take the rule of promise 3: no work is lost in silence. The working file leaves only after a complete write, or when the person says so.
**[Recommended]**

## Questions for the owner

None. The corrections follow the charter and the decisions in force.
