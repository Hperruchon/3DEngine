---
date: 2026-12-25
commit: d4d44563
ledger: v0.719
previous: 2026-12-25-c-codebase-review.md
---

# Codebase review — 2026-12-25, the fourth one

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `d4d44563` at v0.719 on `main`. Seventeen ledger entries follow v0.702, which the last review examined. Eleven of them are product rows.
The range is `c22b41cf..d4d44563`, without the tests and the documents.

One agent read the change. Most rows had a review by another agent, so it looked for what two rows do together. It also read B2.8, which had no reviewer.
The question for each finding was: can a person get a false "good", lose work, or see a wrong number? A state with the word "read" had no run.

## Summary

- **No finding is critical or high.** The review found no false word "good", no lost work and no fault in the replay. **[Observed]**
- **A joint that waits hides a crossing of two meshes** (E305). The window then shows no overlap. **[Observed]**
- **Two findings of the last review are fixed:** E287 and E293. **[Observed]**
- **The fault of E298 and E299 is in four more commands** of B3.5 and B6.3. They move an attached body with no message. **[Observed]**
- **E300 to E303 did not change.** No command and no query uses these words yet, and S3.6 must correct them first. **[Observed]**
- **Open findings: 0 critical, 0 high, 15 medium and 19 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 24 | `.csproj` lines in `3DEngine.sln`. The last review gave 23. The new one is `Design.Making`. |
| Production source lines | 106,556 (837 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 102,376. |
| Test source lines | 124,165: Design.Tests 87,582, Client.App.Tests 31,992, Client.Core.Tests 4,525, Client.OpenCv.Tests 66 | The four test projects. The last review gave 122,608. |
| Tests | 6,255 in the test list: 4,561, 1,277, 414 and 3 | `dotnet test --list-tests`, each project alone. The last review gave 6,140. |
| Gate classes | 28 | Tracked files whose name ends in `GateTests.cs`. The last review gave 29. `ShippedGateTests` left (P0.508). |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 14 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 13. |
| ADRs | 321 in force: 128 accepted, 193 amended | The front matter of `docs/adr/`. The last review gave 313. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 0 | The last review gave 0. |
| Findings: medium | 15 | E281, E284, E294, E298, E299, E300, E301, E302, E303, E305, V254, T221, T222, T223, T224. The last review gave 15. |
| Findings: low | 19 | V29, V249, E288, E289, E295, E296, E304, E306, V255, V256, V257, V258, V259, V260, V261, T225, T226, T227, T228. The last review gave 17. |
| Lines in the rule files | 2,227 | The files of `docs/templates.md`, section 6, `wc -l`. The last review gave 3,149, for ten files. Section 6 now names nine, and this value adds `docs/limits.md`. |
| Sentences with "must" | 45 | `grep -o -w -i must` on the same files. The last review gave 51. |
| Sentences with "do not" | 57 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 60. |

## Findings of the previous review

The findings below E299 have their full text in `c22b41cf:docs/reviews/2026-12-25-b-codebase-review.md`, or in the review before it. "Unchanged" means that no
commit of the range touches the named file.

- **V29** — Open in one part. The pinch of step 6 has no run on the phone (`docs/android-test-sheet.md`). **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E281** — Open, read. A copy of a copy is refused with a false reason. `AddInstanceCommandHandler.cs:78`, `AddPatternCommandHandler.cs:104`. **[Observed]**
- **E284** — Open in one part, read. To print a record can stop the process: `Design.Core/HistoryKinds/RecordKinds.cs:59` (`Reversed`). **[Observed]**
- **E287** — Fixed. TASK-1221. The register of names gives one word for a gap that is too tight and too wide. **[Observed]**
- **E288** — Open. The constant g is in `Bars/Catch.cs:15` and `Bars/HeldBar.cs:27`. No new copy came. **[Observed]**
- **E289** — Open, and larger. The eight kept old projects hold no motor, spring, transmission, process or row of ribs. **[Observed]**
- **E293** — Fixed for the one caller, read. TASK-1623. `GroundStep.cs:429` writes the two halves of the matrix with one number, and an answer that is not solved
  gives a fault (line 433). `SymmetricSolver.cs:35` still stops for another caller. **[Observed]**
- **E294** — Open, read. Exchanged sides or a negative current give a false "good". `Signals.cs`, `WireHeat.cs` and `Fuse.cs` are unchanged. No program calls
  them. **[Observed]**
- **E295** — Open. The inertia (1, 1, 5) is accepted. The ledger entry v0.707 gives it to S3.6. **[Observed]**
- **E296** — Open in part, read. `MotorAtJoint` and `PushAnswer` do not carry the state of their numbers. **[Observed]**
- **E298** — Open, and larger, read. `JointFollow` gives no message. `SetChamfer`, `SetRound`, `SetRepeat` and `RemoveFeature` now use it too. R-0115 is near.
  **[Observed]**
- **E299** — Open, read. A hollow that keeps the inside moves a jointed part, and no message says so. `docs/limits.md` says it. **[Observed]**
- **E300** — Open. `MotorLoad.cs` and `EffortInTime.cs` are unchanged. S3.6 takes it (TASK-1626). **[Observed]**
- **E301** — Open, unchanged. S3.6 takes it. **[Observed]**
- **E302** — Open, unchanged. S3.6 takes it. **[Observed]**
- **E303** — Open. `Motors/Transmission.cs` is unchanged. S3.6 takes it. **[Observed]**
- **E304** — Open. `OutsideModel.cs` is unchanged. **[Observed]**
- **V254** — Open, read. The docked answer card can cover "Accept". The obstacles at `WindowUi.cs:787` are the ring and the head of the list, not the proposal.
  No screen was tried. **[Observed]**
- **V255** — Open, read. A step can show a raw word such as "RoundEdges". `HistorySteps.cs:102`. `ConstraintCard.cs` and `BendingCard.cs` are unchanged. **[Observed]**
- **V256** — Open. `ShapeChanges.cs` is unchanged. **[Observed]**
- **V257** — Open. `Design.Cli/ArgParser.cs` is unchanged. **[Observed]**
- **V258** — Open. `PhoneFiles.cs` and `ProjectFiles.cs` are unchanged. **[Observed]**
- **V259** — Open. `PhoneFiles.cs` is unchanged. **[Observed]**
- **T221** — Open. No gate refuses a line that a merge doubled. `eng/lane/close.js` now replaces its own lines, so the risk is smaller. **[Observed]**
- **T222** — Open. The list of the determinism gate is by hand. It is complete: `Design.Making` is in it. **[Observed]**
- **T223** — Open. The quick check decides a merge, but its files are not gate files. `eng/write-set-check` is unchanged. **[Observed]**
- **T224** — Open. Most entries from v0.703 to v0.719 say that the task read no run of `main`. This review read none too. **[Observed]**
- **T225** — Open. `AdrGateTests.cs` is unchanged. **[Observed]**
- **T226** — Open. `@design` in `slow-tests.txt` still lacks `Design.Values` and `Design.Mechanics`, and now `Design.Making`. **[Observed]**
- **T227** — Open in part. P0.508 corrected `docs/design/README.md` and `docs/glossary.md`. The other named files were not read again. **[Observed]**
- **T228** — Open. `quick-check.js` is unchanged, so it does not build the program of the phone. **[Observed]**

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. The range changes these parts. **[Observed]**

- **`Design.Making` is new.** It holds the process of a body and the gap between two made parts.
- **The document keeps machines.** A motor, a spring and a transmission are records, and a joint has a third state: it waits.
- **The strength of a whole part and the motion on the ground** exist in `Design.Mechanics`. No query calls them yet.
- **The window has five spaces and one ring of tools.** One table gives each tool its space, its place, its direction and its key.

## 2 Patterns in use

- **A new state needs each reader of the old states.** The third state of a joint reached the travel, the poses and the envelope. It did not reach the pairs of
  the interference check. E305 has this cause. **[Observed]**
- **A check names what it leaves out.** `CheckTravel`, `CheckPoses` and `CheckEnvelope` name the waiting joints and the transmissions, and then give no "free".
  This is the correct form. **[Observed]**

## 3 Review of the code

#### E305 · Medium · A joint that waits hides a crossing of two meshes · Observed

- **Where.** `Design.Core/Queries/CheckInterferenceQueryHandler.cs:616` (`Joined`), with its use at line 79 and at `CheckPosesQueryHandler.cs:80`.
- **What.** `Joined` takes each joint of the document, also one that waits. Two meshes that cross are then a joint pair, and a joint pair of meshes has no fault.
  ADR-0807 items 5 and 6 say that such a joint places nothing, and that each check ignores it. ADR-0239 item 1 names only the tight and the loose
  joint. `Client.App/OverlapCheck.cs` counts the faults only, so the window shows no overlap. **[Observed]**
- **Evidence.** Run, with the meshes of the test `A_Joint_Pair_Of_Meshes_That_Cross_Has_No_Fault` (`MeshCrossingsTests.cs:46`). One is a cube of 10 mm. The other is a
  turned cube of 12 mm with the same centre. With a fixed joint in the state `waiting` the pair has no fault. With no joint it has one. **[Observed]**
- **Limits of the fault.** It is for two meshes that cross with no volume. No word "good" comes. `CheckPoses` says "not verified" when the joint touches a body that
  moves. Only a command gives the state `waiting`. **[Inferred]**
- **Correction.** `Joined` leaves out a joint with the state `waiting`, and one test holds the example. `AddIntendedContactCommandHandler.cs:73` has the same
  question. **[Recommended]**

#### E306 · Low · The value of a joint does not move the joint that a transmission drives · Observed

- **Where.** `Design.Core/Commands/SetJointValueCommandHandler.cs`.
- **What.** With two gears of ratio 2, a turn of the first joint leaves the second one at its place. The person sees a position that the machine cannot have. The
  three checks name the transmission, but the command and the window say nothing. Read. **[Observed]**
- **Correction.** This task writes it in `docs/limits.md`. The row that shows the motion in the window (S3) moves the driven joint. **[Recommended]**

#### V260 · Low · The top bar does not say that the gaps and the walls wait for their check · Observed

- **Where.** `Client.App/Window/TopBar.cs` (`States`).
- **What.** While the check of the gaps and the walls runs, or after a person stops it, the bar shows no count and no word. The text "Contacts not checked" is for
  the overlaps only. The list itself is not green. Read. **[Observed]**
- **Correction.** B2.9 ("Bilan" under the name) gives one word for all checks. It must count a check that did not end. **[Recommended]**

#### V261 · Low · The question of "Remove" does not name the motor of a joint · Observed

- **Where.** `Client.App/Window/RemoveCard.cs` and `Design.Core/Features/Dependants.cs`.
- **What.** The card names each joint of the body. The motors, the springs and the transmissions of these joints leave too, and the card does not name them. One
  Undo gives all of them back, so no work is lost. Read. **[Observed]**
- **Correction.** The card names them, when the window shows a motor. **[Recommended]**

## 4 The next planned task

No finding stops a product row. The first row that changes a file of a finding corrects it.

1. **E305** is one condition and one test. The next row that changes `CheckInterferenceQueryHandler.cs`, or a small repair row, takes it. **[Recommended]**
2. **S3.6** (`CheckMotion`) must correct E300 to E303, E295 and E296 before its query gives a word. **[Recommended]**
3. **B2.9** ("Bilan") takes V260. **[Recommended]**

## 5 Research for that task

- E305: the pure functions of `JointTree` already leave out a joint that waits, so the test of the state exists. **[Observed]**
- E298 and E299: `JointFollow` returns the changed bodies, so one warning there serves all the commands. **[Observed]**

## 6 Recommended approach

Correct E305 alone and soon, because the state `waiting` is new and few projects have it. Correct E300 to E303 as one change at the start of S3.6, with one test
through the whole chain. **[Recommended]**

## Questions for the owner

None. The question of E298, if a joint keeps its place when a step cuts its face, still waits for the next stop.

## What this review did not examine

It started no app and no phone. It did not read `Design.Mechanics/Solid` and `Design.Mechanics/Ground` again in full, because each had a reviewer and no program
calls them. It did not compare each old command of the window with the ring by a run. **[Observed]**
