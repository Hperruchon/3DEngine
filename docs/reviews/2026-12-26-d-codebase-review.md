---
date: 2026-12-26
commit: 92939fea
ledger: v0.808
previous: 2026-12-26-c-codebase-review.md
---

# Codebase review — 2026-12-26

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `92939fea` at v0.808. Forty-four ledger entries follow v0.764, which the last review examined. The curve of a stepper (S6.9, v0.804) came after the reading: the next review reads it.
The range is `8f4c46ff..92939fea`: 126 commits and 842 files, with 31,688 lines more and 5,046 lines less.

One agent read the change by risk, and not each line. The questions, in their order, were: can an answer "good" be false? Can a person lose work or see a wrong word
in the new window? Does an old project open with the same design? Is there code or a document that nobody uses? The review ran no example.

## Summary

- **No critical, high or medium finding is new.** Two low findings are new: E307 and V264. **[Observed]**
- **The reading found no false word "good" in the new answers.** They are the floor, the fuses, the wires, the battery, the plugs, the heat, the fits and the layers. **[Observed]**
- **One old limit of the calculation of a motion is now in the list (E307).** Its known case gives "refused" in place of "it depends". **[Observed]**
- **No old project opens with another design.** The range adds one kind of record, and no kept project changed. **[Observed]**
- **Three findings of the last review are fixed:** E296, V257 and V263. **[Observed]**
- **Open findings: 0 critical, 0 high, 8 medium and 15 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 24 | `.csproj` lines in `3DEngine.sln`. The last review gave 24. |
| Production source lines | 141,358 (1,115 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 127,091. |
| Test source lines | 145,707: Design.Tests 105,275, Client.App.Tests 35,850, Client.Core.Tests 4,516, Client.OpenCv.Tests 66 | The four test projects. The last review gave 137,994. |
| Tests | 7,684 in the test list: 5,724, 1,544, 413 and 3 | `dotnet test --list-tests`, each project alone. The last review gave 7,143. |
| Gate classes | 29 | Tracked files whose name ends in `GateTests.cs`. The last review gave 28. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 11 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 13. |
| ADRs | 352 in force: 146 accepted, 206 amended | The front matter of `docs/adr/`. The last review gave 329. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 0 | The last review gave 0. |
| Findings: medium | 8 | E284, E294, E298, E299, T221, T222, T223, T224. The last review gave 8. |
| Findings: low | 15 | V29, V249, E304, E306, E307, V255, V256, V258, V259, V261, V264, T225, T226, T227, T228. The last review gave 16. |
| Lines in the rule files | 2,413 | The files of `docs/templates.md`, section 6, and `docs/limits.md`, `wc -l`. The last review gave 2,352. |
| Sentences with "must" | 44 | `grep -o -w -i must` on the same files. The last review gave 45. |
| Sentences with "do not" | 63 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 61. |

## Findings of the previous review

The full texts are in the review of 2026-12-26 (c) for V263, and in `dd99f173:docs/reviews/2026-12-25-b-codebase-review.md` or in the review before it for the others.
"Unchanged" means that no commit of the range touches the named file.

- **V29** — Open in one part. The pinch of step 6 has no run on the phone. No entry of the range gives one. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E284** — Open in one part. `HistoryKinds/RecordKinds.cs` has one more kind, `WirePathKind`, and `Reversed` did not change. **[Observed]**
- **E294** — Open in part. `Signals.cs` and `Fuse.cs` are unchanged, and `WireHeat.cs:38` does not refuse a low air above the high air. These functions now have callers
  in `CheckMotion` and in the check of the wiring. Each caller that was read gives its numbers in the safe order, so the fault reaches no answer. **[Observed]**
- **E296** — **Fixed** in S7.12, read. `PushAnswer` has the state of its numbers (`ContactSolver.cs:30`). **[Observed]**
- **E298** — Open. `JointFollow.cs` is unchanged and gives no message. **[Observed]**
- **E299** — Open. `HollowBodyCommandHandler.cs` is unchanged. The new `SetHollowCommandHandler.cs` gives no message about a joint either. **[Observed]**
- **E304** — Open. `OutsideModel.cs` is unchanged. **[Observed]**
- **E306** — Open. `SetJointValueCommandHandler.cs` is unchanged. **[Observed]**
- **V255** — Open in part. `RemoveCard.cs` now uses the label of the part. `WindowDispatch.cs:381, 562`, `TurnHandle.cs:346` and `ProposalPreview.cs:65` still show the
  English kind of a body with no name. **[Observed]**
- **V256** — Open. `ShapeChanges.cs` is unchanged. **[Observed]**
- **V257** — **Fixed** in P0.523, read. `--param sheet=@file` reads a text of up to 64 KiB from a file (`ArgParser.cs:47`). **[Observed]**
- **V258** — Open. Only two tests call `IDocumentFiles.Resolve`: `PhoneFilesTests.cs:156` and `StlOpenTests.cs:344`. **[Observed]**
- **V259** — Open. `PhoneFiles.cs:477` still removes the notice of the save after "Save as...", and no notice names the broken first file. **[Observed]**
- **V261** — Open. `Window/RemoveCard.cs` and `Dependants.cs` name no motor and no spring. **[Observed]**
- **V263** — **Fixed** in B2.17, read. A typed name is applied when the person leaves the field, and Escape gives the first name back. **[Observed]**
- **T221** — Open. No gate refuses a line that a merge doubled. **[Observed]**
- **T222** — Open. The list of the projects of the determinism gate is by hand (`DeterminismCallGateTests.cs:47`). **[Observed]**
- **T223** — Open. The files of the quick check are not gate files. **[Observed]**
- **T224** — Open. This review read no run of `main` on GitHub. **[Observed]**
- **T225** — Open. `AdrGateTests.cs:355`, `AdrEnforcementExistsGateTests.cs:30`, `TaskGovernanceGateTests.cs:81` and the new `AdrCitationGateTests.cs:85` read only `0*.md`.
  The number of the last decision is below 1000. **[Observed]**
- **T226** — Open. In `slow-tests.txt:9`, `@design` still lacks `Design.Values`. **[Observed]**
- **T227** — Open in part. `CLAUDE.md:151` still says "Until that test exists", and `OldProjectTests` exists. The other named files were not read again. **[Observed]**
- **T228** — Open. `quick-check.js` is unchanged. **[Observed]**

E281, E288, E289, E295, E300 to E303, E305, V254, V260 and V262 were fixed before this range. The review did not read them again.

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. The range changes these parts. **[Observed]**

- **A machine can stand, fall and move on a floor.** `Design.Mechanics/Ground` calculates it, and `CheckStance` and `CheckMotion` give the words.
- **`CheckMotion` also reads the electric parts.** It judges the voltage of each motor, the fuses, the heat of the wires and the time of the battery.
- **A wire can have a drawn path.** The record `WirePathRecord` is the only new kind, and `CheckWirePath` gives its clearance.
- **The window has the page « Fabriquer », the wiring, the repeat, the hollow and the round.** Each one is an arm with its trial in a copy.

## 2 Patterns in use

- **A word waits for its check.** While a check runs, the window shows no old word. **[Observed]**
- **The word of a group is its worst word.** The fuses, the wires and the 60 runs keep this rule. **[Observed]**
- **A card follows the log.** The hollow and the round read the part again when an agent changes it. The repeat does not (V264). **[Observed]**

## 3 Review of the code

The review read these combinations and found no fault: **[Observed]**

- **A machine on the floor.** A run with no number, a hidden shape, a part with no mass and an absent floor do not give "good".
- **The current of a motion.** Each fuse and each wire gets an effective or a positive current. A circuit that the check cannot read gives "not verified".
- **A plug, its travel and its place.** A body that nobody can read and a search that stops do not give "good".
- **The path of a wire.** A wire with no line is « Pas vérifié », and its word includes its two ends. The clearance is rounded to the safe side.
- **The fits, the chain of joints and the pressed pins.** An unknown size and an open joint do not give "good".
- **Commands that changed.** `SetLid` and `CutForLid` have optional sizes for the hinge. A slide still writes the same fields in the same order.
- **Old projects.** The old files of `testdata/projects` are unchanged, and one new kept project holds the new record.
- **Code and texts with no use.** Each of the 1,476 keys of texts has a use in the code. Each line of `unused-known-cases.txt` names an open row.

Two notes are not findings, because no case was found. `MakingDialogs.cs:106, 133, 137` waits for a task, so an unexpected fault would close the window. `PartForces` keeps
ten instants at most, and ten measures of the load choose them. Nothing proves that the worst stress is at one of them, and S8.10 is its first caller. **[Observed]**

The comments of `Theme.cs:192`, `WindowFrame.cs:156, 226` and `WindowAction.cs:532` still speak of the old window as present. The next task in each file corrects them. **[Observed]**

#### E307 · Low · The last calculation of a motion can have an error above its margin · Observed

- **Where.** `Design.Mechanics/Motion/SettledMotion.cs:85`, `Design.Mechanics/Motors/FollowedOrder.cs:39`.
- **What.** The calculation stops after one small change. The real error can be larger than the margin, and the word uses the last change as the error. **[Observed]**
- **Evidence.** ADR-0408 and the entry v0.767 give one machine of 531 with an error of 1.6 times its margin. Its word is "refused" in place of "it depends", in a band of
  0.0034 degree. No list of findings held it. This review did not run the machine again. **[Observed]** The code does not exclude the same error on the other side of the
  limit, which would give "good" in place of "it depends". No case of it is known. **[Inferred]**
- **Correction.** Ask for two small changes before the calculation stops. Test the two sides of the limit. **[Recommended]**

#### V264 · Low · The card of a row replaces the change of an agent with no word · Confirmed

- **Where.** `Client.App/RepeatArm.cs:34, 60`, `Client.App/WindowDispatch.Repeat.cs:25, 143`.
- **What.** The card reads the row one time, when it opens. It does not read the row again when the log changes. **[Observed]**
- **Evidence.** Read, not run. The card of a row with a pitch of 10 mm is open, and an agent sets the pitch to 5 mm. The card still shows 10 mm. The person changes the margin and
  presses « Changer ». The command `SetRepeat` holds each size, so the pitch is 10 mm again. `HollowArm.Follow` and `RoundArm.Follow` do not have this fault. An undo
  gives the first step back, so no work is lost for good. **[Observed]**
- **Correction.** Read the row again when the log changes, as `HollowArm.Follow` does. **[Recommended]**

## 4 The next planned task

No finding stops a product row. The first row that changes a file of a finding corrects it.

1. **S8.10** gives a word from `PartForces`. It must show that the worst stress is at one of the kept instants, or give at most "it depends". **[Recommended]**
2. **S5.10** uses more functions of `Design.Electric`. It must correct E294 first. **[Recommended]**
3. **S3.7** (the motor in the window) can correct `TurnHandle.cs:346` of V255. **[Recommended]**

## 5 Research for that task

- S8.10: the stress of a part is linear in its forces, if the shape and the supports do not change. A load that is not kept has a limit from the loads that are kept, if
  it is a mean of them. The review did not calculate this. **[Inferred]**
- E294: a check in the three functions is sufficient, because each caller already gives the numbers in the safe order. **[Observed]**

## 6 Recommended approach

Start S8.10 with one test where the worst stress is at an instant that no measure chooses. Correct E294 at the start of S5.10. The next change of `RepeatArm.cs` corrects V264,
and the next change of `SettledMotion.cs` corrects E307. **[Recommended]**

## Questions for the owner

None. The question of E298, if a joint keeps its place when a step cuts its face, still waits for the next stop.

## What this review did not examine

It started no app and no phone, and it ran no example. It read the tests in part only. It did not read `StandPlaces.cs`, the body of `GroundScene.cs` and most of
`MotorSupply.cs`, and it read `CompleteProject.cs` in part. It did not calculate again the numbers of the motion, of the heat and of the layers. No agent read the last correction
of `MotorSupplyCheck.cs` (v0.780, v0.782), except this review, by reading only. It read no run of `main` on GitHub. **[Observed]**
