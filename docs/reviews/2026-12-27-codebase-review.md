---
date: 2026-12-27
commit: 320d9e11
ledger: v0.881
previous: 2026-12-26-e-codebase-review.md
---

# Codebase review — 2026-12-27

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `320d9e11` at v0.881. Forty-five ledger entries follow v0.836, which the last review examined, and 25 of them are product rows.
The range is `958e9913..320d9e11`: 135 commits and 810 files, with 27,095 lines more and 19,030 lines less.

Two agents read the change by risk, and not each line: one read the calculations and the saved files, and one read the window and the measures. The questions, in their order,
were: can an answer "good" be false, can a person lose work or read a wrong word, does an old project open with the same design, and is there code that nobody uses.

## Summary

- **The review found no critical and no high finding.** **[Observed]**
- **A bought part does not count in the mass of a machine.** The word of the balance is then "depends", but its line "what it can take" says "good" with an angle that is too large (E309). A run confirms it. **[Observed]**
- **No whole answer "good" was found false.** The read was by risk, and one agent ran one group of cases. **[Observed]**
- **By reading, an old project keeps its design.** The new records are optional. No old project was opened by hand. **[Observed]**
- **Three findings of the last review are fixed:** E308, V266 and T226. **[Observed]**
- **Open findings: 0 critical, 0 high, 8 medium and 18 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 24 | `.csproj` lines in `3DEngine.sln`. The last review gave 24. |
| Production source lines | 162,383 (1,287 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 155,027. |
| Test source lines | 155,552: Design.Tests 111,149, Client.App.Tests 39,807, Client.Core.Tests 4,530, Client.OpenCv.Tests 66 | The four test projects. The last review gave 150,479. |
| Tests | 8,504 in the test list: 6,279, 1,806, 416 and 3 | `dotnet test --list-tests`, each project alone. The last review gave 8,141. |
| Gate classes | 29 | Tracked files whose name ends in `GateTests.cs`. The last review gave 29. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 14 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 11. |
| ADRs | 380 in force: 163 accepted, 217 amended | The front matter of `docs/adr/`. The last review gave 364. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 0 | The last review gave 0. |
| Findings: medium | 8 | E284, E298, E299, E309, T221, T222, T223, T224. The last review gave 8. |
| Findings: low | 18 | V29, V249, E304, E306, V255, V256, V258, V259, V261, V264, V265, V267, V268, V269, T225, T227, T228, T229. The last review gave 16. |
| Lines in the rule files | 2,493 | The files of `docs/templates.md`, section 6, and `docs/limits.md`, `wc -l`. The last review gave 2,451. |
| Sentences with "must" | 47 | `grep -o -w -i must` on the same files. The last review gave 46. |
| Sentences with "do not" | 69 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 65. |

## Findings of the previous review

The full text of E308, V265 and V266 is in the review of 2026-12-26 (e). The others are in `dd99f173:docs/reviews/2026-12-25-b-codebase-review.md`, in the review before it, or in the review of 2026-12-26 (d).
"Unchanged" means that no commit of the range touches the named file.

- **V29** — Open in one part. The pinch of step 6 has no run on the phone. No entry of the range gives one. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E284** — Open in one part. `Reversed` (`HistoryKinds/RecordKinds.cs:74`) did not change. **[Observed]**
- **E298** — Open. S11.1 changed one comparison of a kind in `JointFollow.cs`, and nothing else. **[Observed]**
- **E299** — Open. `HollowBodyCommandHandler.cs` and `SetHollowCommandHandler.cs` are unchanged. **[Observed]**
- **E304** — Open. `OutsideModel.cs` is unchanged. **[Observed]**
- **E306** — Open. S11.1 changed only the comparisons of a kind in `SetJointValueCommandHandler.cs`. **[Observed]**
- **E308** — **Fixed** in P0.535 (v0.847), read. A step that the check cannot follow gives `W-TONGUE-NOT-JUDGED`, and the card shows it. **[Observed]**
- **V255** — Open in part. `WindowDispatch.cs:390, 590`, `TurnHandle.cs:347` and `ProposalPreview.cs:65` still show the English kind of a body with no name. **[Observed]**
- **V256** — Open. `ShapeChanges.cs` is unchanged. **[Observed]**
- **V258** — Open. Only two tests call `IDocumentFiles.Resolve`: `PhoneFilesTests.cs:156` and `StlOpenTests.cs:344`. **[Observed]**
- **V259** — Open. `PhoneFiles.cs` is unchanged. **[Observed]**
- **V261** — Open. `Window/RemoveCard.cs` and `Dependants.cs` are unchanged. **[Observed]**
- **V264** — Open. `RepeatArm.cs` is unchanged. **[Observed]**
- **V265** — Open. `StrengthCard.cs` is unchanged. **[Observed]**
- **V266** — **Fixed** in P0.279 (v0.841), read. No comment of `Client.App` explains the code with the old window. **[Observed]**
- **T221** — Open. No gate refuses a line that a merge doubled. **[Observed]**
- **T222** — Open. The list of the projects of the determinism gate is by hand (`DeterminismCallGateTests.cs:47`). **[Observed]**
- **T223** — Open. The files of the quick check are not gate files: no commit of the range touches `eng/write-set-check`. **[Observed]**
- **T224** — Open. This review read the last four runs of `main` (T229). No tool asks a session for this read. **[Observed]**
- **T225** — Open. The four tests that the finding names did not change. **[Observed]**
- **T226** — **Fixed** in P0.279 (v0.841), read: `slow-tests.txt:9` has `Design.Values`. **[Observed]**
- **T227** — Open in part, at `CLAUDE.md:151`. **[Observed]**
- **T228** — Open. `quick-check.js` is unchanged. **[Observed]**

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. The range changes these parts. **[Observed]**

- **Motion.** A rigid machine that slides can be "good". The air has a high estimate. An order can wait for a sensor, and a motion has conditions and kept trials. **[Observed]**
- **Kinds of joints.** `JointKinds.Of` takes one answer for each kind, and an unknown kind throws. **[Observed]**
- **Boxes.** A lid can hold with two clips only, and the lip of a lid that slides can be slanted. **[Observed]**
- **Data of the project.** Named sizes with formulas, hardware and the look of a part are new records. **[Observed]**
- **Free forms.** `Design.Core/FreeForm/` makes a smooth surface from a cage of points. It waits for B9.3. **[Observed]**
- **Commands.** The catalog has 145 commands and 72 queries. The window sends 109 commands and 51 queries. **[Observed]**

## 2 Patterns in use

- **A proposal is the changed input itself.** A copy of the project takes it, and the same calculation gives its word (`MotionFixes.cs`). Only "good" shows. **[Observed]**
- **A new kind does not compile until each place decides.** `JointKinds.Of` has one parameter for each kind. **[Observed]**
- **The picture never changes the project.** A colour near a sign draws darker, and the project keeps the chosen colour (`ShownColour.cs`). **[Observed]**

## 3 Review of the code

The review read these parts by risk and found no fault. **[Observed]**

- **Window:** `MotionFixes.cs`, `MotionCard.cs`, `ProgramLines.cs`, `WalkCard.cs`, `WalkPlay.cs`, `WindowDispatch.Follow.cs`, `LidPlan.cs` and `LidPlan.Rim.cs`, except the findings below.
  The commands of a proposal keep each field of `MotionRecord` and of `MotorRecord`.
- **Texts:** `fr.json` and `en.json` have the same 2,248 keys, and the code names each one.
- **Motion:** `MotionCheck.cs`, `FloorMotion.cs`, the change of `GroundScene.cs` and of `MotionOrders.cs`, `SensorSettings.cs`, `SurfaceFriction.cs` and `AirOnJoints.cs`.
- **Gaps and boxes:** `ShallowPassage.cs`, the changes of `CheckFits`, `CheckTravel` and `CheckAssemblyOrder`, `CatchAnswer.cs`, `LidClipReading.cs`, `PrintedSlopes.cs`, `LidClip.cs`, `TongueShape.cs`, `RimShape.cs` and `PartEnd.cs`.
- **Saved data:** `SizeFormula.cs`, `Fraction.cs`, `Sizes/`, and the kinds of the hardware, the looks, the trials and the conditions. No removal leaves a reference that stops the opening.
- **Determinism:** a search of the added lines of `Design.*` finds no transcendental function.
- **Unused:** no new unused code was found. `FreeForm/` has its line in `unused-known-cases.txt` for row B9.3.

#### E309 · Medium · A bought part does not count in the mass, and a line of the balance is "good" with a wrong angle · Confirmed

- **Where.** `Design.Core/Mechanics/MachineReader.cs` (`CountsInTheMass`), `Design.Core/Mechanics/StanceReader.cs:70`, and the line `Limits` of `StanceCheck.cs`.
- **What.** The two places count only the role `print`. ADR-0876, item 5, says that the checks keep a bought part. So a machine with a bought motor never gets "good".
  The line "what it can take" stays "good" when a joined part does not count, and its number is too favourable. This is also true for the roles `context` and `excluded`. **[Observed]**
- **Evidence.** Run. A cube of 40 mm and 100 g stands on a steel floor, with a fixed cube of 20 mm and 300 g on it. With the role `print`, the answer is "good" and the floor can lean 25.2 degrees more.
  With the role `bought`, the answer is "depends", but the line is "good" with 45 degrees. **[Observed]**
  The finding is not high: the whole word is not "good", the answer names the part that does not count, and only an agent can set this role. **[Observed]**
- **Correction.** Count `print` and `bought` with one function for the two places. The line must not be "good" when a joined part does not count. The case of this review is the first test. **[Recommended]**

#### V267 · Low · The page of the materials compares names, not sheets · Confirmed

- **Where.** `Client.App/Window/MaterialsTool.cs`, `Draw`: `body.Material != card!.Name`.
- **What.** The button that gives the material to the part is absent when the part has another sheet with the same name. **[Observed]**
- **Evidence.** Read, not run. A person can make two materials with one name: the key is random, and nothing refuses the name. **[Observed]**
- **Correction.** Compare the identifier of the sheet. **[Recommended]**

#### V268 · Low · The search for another motor leaves out the weakest motors · Confirmed

- **Where.** `Client.App/MotionFixes.cs`, `MostMotors` and `Stronger`.
- **What.** With more than 12 motors, `TakeLast` keeps the 12 strongest ones. The comment gives the opposite reason. The proposal is still correct, but it can be a much larger motor than necessary. **[Observed]**
- **Evidence.** Read, not run. The library has 4 motors with a torque today, so only a project with many sheets shows it. **[Observed]**
- **Correction.** Leave out the motors that are not stronger than the present one, then take the first 12. **[Recommended]**

#### V269 · Low · The window reads the looks on the thread of the frame after each event · Confirmed

- **Where.** `Client.App/SessionBodies.cs:253`.
- **What.** `ReadLooks` waits for the session. A long query of an agent holds the session (R-0095), so the picture stops until it ends. **[Inferred]**
- **Evidence.** Read, not run. `PartNumbers` (line 357) already waited in the same way, so the window is not worse in a usual change. **[Observed]**
- **Correction.** Read the looks in a task, as `SessionProgram` does. **[Recommended]**

#### T229 · Low · A test of the page « Fabriquer » fails at times on GitHub · Confirmed

- **Where.** `Client.App.Tests/MakingPageTests.cs:131`.
- **What.** The test presses a choice before the queries of the page end. **[Observed]**
- **Evidence.** The run 52115894121 of `main` (v0.880) is red on Windows for this test. The same test passes in the next run and on this PC. **[Observed]**
- **Correction.** P0.551 has the correction in its branch: the test waits for its data. **[Observed]**

## 4 The next planned task

No finding stops a product row. The first row that changes a file of a finding corrects it.

1. **S6.8** is the second stop of the machines, and it changes no file of E309. A machine of a person can have bought parts, so a small repair of E309 before this stop is useful. **[Recommended]**
2. **S11.2** adds the ball joint and the turning slide. It must also change the places of `Client.App`, and its row does not name them (v0.881). **[Observed]**
3. **B9.6** gives the free form its place in the window. This review did not read the calculation of `FreeForm/`. **[Recommended]**

## 5 Research for that task

- E309: `context` is a part that is not of the machine. The review did not decide if a joined part with this role must stop the word of the line, or only its number. **[Inferred]**
- The register has 14 open entries, and the plan permits 10. The lanes must close entries before new ones. **[Observed]**

## 6 Recommended approach

Correct E309 with one function for the mass. Correct V268 and V269 when a row changes their files. **[Recommended]**

## Questions for the owner

None. The question of E298, if a joint keeps its place when a step cuts its face, still waits for the next stop.

## What this review did not examine

It started no app and no phone. It read the tests in part only. It did not read `LidShape.cs`, the calculation of `FreeForm/`, the source of each triangle that Manifold gives (ADR-0880),
or `Design.Mechanics/Motion/` except `KeptEfforts.cs`. It did not calculate again the numbers of the motion, of the clips or of the data sheets. It opened no old project by hand. **[Observed]**
