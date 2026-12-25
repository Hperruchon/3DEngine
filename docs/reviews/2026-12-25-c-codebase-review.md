---
date: 2026-12-25
commit: c22b41cf
ledger: v0.702
previous: 2026-12-25-b-codebase-review.md
---

# Codebase review — 2026-12-25, the third one

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `c22b41cf` at v0.702 on `main`. Twenty ledger entries follow v0.682, which the last review examined, and 15 of them are product milestones.
The range is `fd40f981..c22b41cf`.

Three agents read the change, each one a part: the engine with the saved data, the calculation of the motion with its judge, and the window with the gates and the
documents. Each row had its own review before, so they looked for faults between rows. The session that wrote this file read the lines of E299 to E303 again.
The numbers in an evidence are of its reader. A state with the word "read" had no run.

## Summary

- **No finding is critical or high.** The readers found no false "good" that a person or an agent can get today, no lost work and no fault in the replay. **[Observed]**
- **Of the 32 findings that were open, 6 are fixed.** The high one, E290, is in them. **[Observed]**
- **Four functions of the motion can give a false "good"** (E300 to E303). No command and no query calls them yet. They are correct alone, and the fault is where one
  gives its result to the next. **[Observed]**
- **A hollow that keeps the inside moves a jointed part by 6 mm, and no message says so** (E299). It is the fault of E298, and larger. **[Observed]**
- **The checks agree with each other now.** One function compares a gap with a limit (`GapLimit.cs`). **[Observed]**
- **The findings on the gates and the tools did not move**, for the second time (T221 to T228). **[Observed]**
- **Open findings: 0 critical, 0 high, 15 medium and 17 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 23 | `.csproj` lines in `3DEngine.sln`. The last review gave 23. |
| Production source lines | 102,376 (767 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 92,628. |
| Test source lines | 122,608: Design.Tests 82,796, Client.App.Tests 35,324, Client.Core.Tests 4,422, Client.OpenCv.Tests 66 | The four test projects. The last review gave 110,974. |
| Tests | 6,140 in the test list: 4,340, 1,392, 405 and 3 | `dotnet test --list-tests`, each project alone. The last review gave 5,426. |
| Gate classes | 29 | Tracked files whose name ends in `GateTests.cs`. The last review gave 29. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 13 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 8. |
| ADRs | 313 in force: 132 accepted, 181 amended | The front matter of `docs/adr/`. The last review gave 303. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 0 | The last review gave 1. |
| Findings: medium | 15 | E281, E284, E293, E294, E298, E299, E300, E301, E302, E303, V254, T221, T222, T223, T224. The last review gave 15. |
| Findings: low | 17 | V29, V249, E287, E288, E289, E295, E296, E304, V255, V256, V257, V258, V259, T225, T226, T227, T228. The last review gave 16. |
| Lines in the rule files | 3,149 | The ten files of `docs/templates.md`, section 6, `wc -l`. The last review gave 3,032. The cleaning of this task removes about 170. |
| Sentences with "must" | 51 | `grep -o -w -i must` on the same files. The last review gave 48. |
| Sentences with "do not" | 60 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 60. |

## Findings of the previous review

The findings with a number below E290, V259 or T228 have their full text in `c22b41cf:docs/reviews/2026-12-25-codebase-review.md`, or in the review before it.
Each open one has its subject here.

- **V29** — Open in one part. The pinch of step 6 has no run on the phone (`docs/android-test-sheet.md:5`), and steps 18 and 19 have none. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E281** — Open, run. A copy of a copy is refused with a false reason, also after a hole, a round, a hollow or a rib on the source.
  `AddInstanceCommandHandler.cs:78`, `AddPatternCommandHandler.cs:104`. **[Observed]**
- **E282** — Fixed. TASK-0811. `CheckWallsAndGapsQueryHandler.cs:211`, `GapLimit.cs:36`. **[Observed]**
- **E283** — Fixed. TASK-0811. `CheckFitsQueryHandler.cs:113`, `CheckInterferenceQueryHandler.cs:101`, `CheckWallsAndGapsQueryHandler.cs:492`. Read. **[Observed]**
- **E284** — Open in one part, read. To print a record can stop the process: `Design.Core/HistoryKinds/RecordKinds.cs:55` (`Reversed`). **[Observed]**
- **E287** — Open, read. Two sections of the register of names disagree on a gap that is too tight and too wide. `Design.Values/FitTable.cs:100`. **[Observed]**
- **E288** — Open, and larger. The constant g is closed in `Bars/Catch.cs:15`, and `Bars/HeldBar.cs:27` has a second copy of its number. **[Observed]**
- **E289** — Open. The kept old projects hold none of the new commands. `testdata/projects/` did not change. **[Observed]**
- **E290** — Fixed, run. TASK-0811. A shaft of radius 100 with a true gap of 0.05 passes 0.04, is "undecided" at 0.0501 and fails 0.2. **[Observed]**
- **E291** — Fixed, run. TASK-0667. The flat tetrahedron is "undecided". **[Observed]**
- **E292** — Fixed, run. A plate of 0.005 mm and a wall of 0.0099 mm are "undecided". **[Observed]**
- **E293** — Open, read. The ground solver stops with an error for some shocks. `ContactSolver.cs` and `SymmetricSolver.cs` did not change. S7.2 takes it. **[Observed]**
- **E294** — Open, read. Exchanged sides or a negative current give a false "good". `Signals.cs:16, 20`, `WireHeat.cs:36`, `Fuse.cs:61`. No program calls them. **[Observed]**
- **E295** — Open, run. The inertia (1, 1, 5) is accepted. `Design.Mechanics/Motion/LinkedParts.cs:92`. **[Observed]**
- **E296** — Open in part, read. `StepResult`, `SettledMotion` and `FollowedOrder` carry the state of their numbers. `MotorAtJoint.cs:21` and `PushAnswer` in
  `ContactSolver.cs:24` do not. E300 is a result of it. **[Observed]**
- **E297** — Fixed. TASK-0666. The test `Each_Edge_Of_A_Turned_Box_Is_Accepted` passes. **[Observed]**
- **E298** — Open, run. A chamfer or a round moves the attached part by 1 mm, and a hole by 0.124 mm, with no message. `JointFollow.cs:28`. **[Observed]**
- **V254** — Open, read. The docked answer card can cover "Accept". The list of obstacles at `WindowUi.cs:819` does not name it. No screen was tried. **[Observed]**
- **V255** — Open, and larger. `HistorySteps.cs:108` also gives the raw words "RoundEdges", "HollowBody" and "RepeatShape". `ConstraintCard.cs:79`, `FitCard.cs:65`
  and `BendingCard.cs:20` show raw words too. **[Observed]**
- **V256** — Open, and larger. `ShapeChanges.cs:28` counts each command, so a rename also starts the gaps and the walls again. R-0113 is near. **[Observed]**
- **V257** — Open. The command line on Windows cannot give a large data sheet. `Design.Cli/ArgParser.cs` did not change. **[Observed]**
- **V258** — Open. The code for "a host with no files" has no program. `PhoneFiles.cs:56, 83`, `ProjectFiles.cs:128`. **[Observed]**
- **V259** — Open. After "Save as...", nobody says that the first file is broken. `PhoneFiles.cs:449`. **[Observed]**
- **T221** — Open. No gate refuses a line that a merge doubled. A repair by hand (692ef499) also removed a true sentence from the page of the owner. This task puts
  it back. **[Observed]**
- **T222** — Open. A new calculation project can escape the determinism gate. `DeterminismCallGateTests.cs:41` is a list by hand, and it is complete today. **[Observed]**
- **T223** — Open. The quick check decides a merge, but its files are not gate files. `eng/write-set-check/Judge.cs:85`. **[Observed]**
- **T224** — Open. 18 of the 20 entries from v0.683 to v0.702 say that no run of `main` was read. The run of c22b41cf (51834437138) is green. **[Observed]**
- **T225** — Open. No gate reads a decision with the number 1000 or higher. `AdrGateTests.cs:343, 352` and three other gates. **[Observed]**
- **T226** — Open. `@design` in `slow-tests.txt` lacks `Design.Values` and `Design.Mechanics`, and the new slow `ObjectFileTests` use it. **[Observed]**
- **T227** — Open in part. Some sentences are false. This task corrects `docs/limits.md` and `docs/fr/ce-que-l-app-sait-faire.md`: the window uses 17 queries and
  not 16. `CLAUDE.md`, `docs/templates.md`, ADR-0282, `docs/design/README.md` and `docs/glossary.md` did not change. **[Observed]**
- **T228** — Open. The quick check does not build the program of the phone. `eng/quick-check/quick-check.js:141`. **[Observed]**

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. The range changes these parts. **[Observed]**

- **Four steps make a shape:** the round, the hollow, the row of ribs and the chamfer each have one class (ADR-0602).
- **One list of checks.** The window shows the gaps and the walls in one list (ADR-0307). Green needs the two checks complete.
- **The motion in time.** `Design.Mechanics` has the step, the friction, the stops and the word of a motor. `eng/mujoco-judge` compares them with MuJoCo.
- **The mass of a body.** A person can type it, and `Design.Core` gives the inertia (ADR-0805).

## 2 Patterns in use

- **One rule in one place.** The rule of a gap limit went from three handlers to one function, and no new difference came. **[Observed]**
- **A block gives a number, and the next one trusts it.** The state of a number, its place and its time are in comments or are lost. E300 to E303 have this
  cause. **[Observed]**

## 3 Review of the code

#### E299 · Medium · A hollow that keeps the inside moves a jointed part, and no message says so · Observed

- **Where.** `Design.Core/Commands/JointFollow.cs:28`, `HollowBodyCommandHandler.cs:85`.
- **What.** The joint takes its place from the face again. Its face now is the inner one, so the attached part goes through the wall. ADR-0607 does not speak of
  joints. **[Observed]**
- **Evidence.** A box of 40 x 40 x 10 mm has a small box of 6 mm fixed on its top face. `HollowBody` of 2 mm, open to +x, with `Keep` "inside", moves the small box from
  z = 5..11 to z = -1..5. The command gives no diagnostic. With "outside" it does not move. **[Observed]**
- **Correction.** The warning of E298 names each moved body and its distance, for each step that makes a shape. **[Recommended]**

#### E300 · Medium · The effort of a motor loses the state of the masses · Observed

- **Where.** `Design.Mechanics/Motors/MotorLoad.cs:11`, `EffortInTime.cs:58`.
- **What.** A supposed mass must give "depends", and an unconfirmed one "not verified" (`docs/design/sheets/pieces-reliees.md`, section 4). `MotorLoad` has no field for the
  state. **[Observed]**
- **Evidence.** An arm of 0.2 kg at 0.15 m, 0.5 rad in 3 s, a rated effort of 0.4903 N.m: "good" with a supposed mass, and "good" with an unconfirmed one. **[Observed]**
- **Correction.** `MotorLoad` carries the weakest state, and `EffortInTime.Word` takes it. **[Recommended]**

#### E301 · Medium · The hold after a motion counts for zero seconds · Observed

- **Where.** `Design.Mechanics/Motors/MotorLoad.cs:134`, `EffortInTime.cs:71`.
- **What.** The last hold enters the list with a time of 0. A short effort that the person typed then covers it. **[Observed]**
- **Evidence.** An arm of 0.7 kg goes from upright to level in 1 s, with a short effort of 1.3 N.m for 2 s: "good". The motor then holds 1.030 N.m with no known
  end, 2.1 times its rated effort. With a hold of 10 s the word is "depends". **[Observed]**
- **Correction.** The last hold has "no known time". Above the low side of the rated effort it never gives "good". **[Recommended]**

#### E302 · Medium · The word of a motor returns before it reads the protection · Observed

- **Where.** `Design.Mechanics/Motors/EffortInTime.cs:64`.
- **What.** `Word` returns when the rated effort says "good", or when the motion has no end. It then ignores each limit with a time. **[Observed]**
- **Evidence.** A protection of 0.5 A for 2 s (0.247 to 0.313 N.m), an effort of 0.40 N.m for 10 s: the limit says "refused" and `Word` says "good". The random test keeps
  each limit with a time above the rated effort, so it cannot see this. **[Observed]**
- **Correction.** Read the limits with a time first. A "refused" or a "depends" there wins. The random test mixes the order of the limits. **[Recommended]**

#### E303 · Medium · The rated effort stays at the motor, and the effort is at the joint · Observed

- **Where.** `Design.Mechanics/Motors/Transmission.cs:39`, `EffortInTime.cs:58`.
- **What.** `AtJoint` moves the line, the rotor and the friction of the motor to the joint. Nothing moves the rated effort and the protections. **[Observed]**
- **Evidence.** A gear of 30 to 10 teeth that makes the arm faster: 0.2985 N.m at the joint gives "good". The motor feels 0.8954 N.m, and the word there is
  "depends". A gear that makes it slower gives a wrong refusal (read). **[Observed]**
- **Correction.** `AtJoint` also gives the limits at the joint. **[Recommended]**

#### E304 · Low · The outside judge has no gear with a loss · Observed

- **Where.** `Design.Tests/Mechanics/OutsideModel.cs`, `docs/design/sheets/pieces-reliees.md`, section 8.
- **What.** Each model has no loss, and one friction for the hold and for the slide. So a screw that holds alone has a judge by formula only. **[Observed]**
- **Evidence.** Read. The ledger entry v0.702 says it for the gear. **[Observed]**
- **Correction.** One case with a loss, or a line in the list of the cases. **[Recommended]**

## 4 The next planned task

No finding stops a product row. The first row that changes a file of a finding corrects it.

1. **S7.2** takes E293. It is open in lane S2.
2. **S3.6** (`CheckMotion`) is the first caller of the words of a motor. E300 to E303 must be corrected before its query gives a word, with E295 and E296. **[Recommended]**
3. The next row that adds a step or changes `Design.Core/Commands/JointFollow.cs` takes E298 and E299 with one warning. **[Recommended]**

## 5 Research for that task

- E300: `ValueState` has the order of the states, and `LowHigh` carries one. `StepResult` shows the form. **[Observed]**
- E301: `TimedLimit.Word` reads `Seconds`. A time without end gives "refused" for each protection below the effort, and this is the correct word. **[Inferred]**
- E303: the ratio of a transmission is `Ratio`. `SpeedLine.Times(1 / size, size)` moves the line in the same way. **[Observed]**
- E299: `JointFollow.After` returns the changed bodies, so one place can compare their old and new places. **[Observed]**

## 6 Recommended approach

Correct E300 to E303 in one change, before S3.6 writes its query. One test then goes through the whole chain, from a typed mass to the word of the motor, with a gear, a
supposed mass, a protection below the rated effort and a hold at the end. The present tests examine each block alone, and all of them pass. **[Recommended]**

## Questions for the owner

None. The question of E298, if a joint keeps its place when a step cuts its face, waits for the next stop. E299 is one more example for it.
