---
date: 2026-12-26
commit: 3ae97981
ledger: v0.735
previous: 2026-12-25-d-codebase-review.md
---

# Codebase review — 2026-12-26

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `3ae97981` at v0.735 on `main`. Sixteen ledger entries follow v0.719, which the last review examined.
The range is `d4d44563..3ae97981`, without the tests and the documents.

One agent read the change. It looked for what two rows do together, and it read B2.5 and B2.6 in full.
The question for each finding was: can a person get a false "good", lose work, or see a wrong number? Each state comes from reading. The review ran no example.

## Summary

- **No finding is critical, high or medium among the new ones.** The review found no false word "good" and no wrong number. **[Observed]**
- **One new low finding** (V262): the export of several parts replaces files that the person did not name. **[Observed]**
- **No program reads the stored floor and gives a word.** A motion with a floor is "not verified" until S7.12. **[Observed]**
- **Two findings of the last review are fixed:** E305 and E288. **[Observed]**
- **E300 to E303 did not change.** S3.6 must correct them before a query uses these words. **[Observed]**
- **The register is at its limit:** 15 open entries of 15. The next new entry needs one that closes. **[Observed]**
- **Open findings: 0 critical, 0 high, 14 medium and 19 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 24 | `.csproj` lines in `3DEngine.sln`. The last review gave 24. |
| Production source lines | 112,916 (906 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 106,556. |
| Test source lines | 128,761: Design.Tests 92,158, Client.App.Tests 32,012, Client.Core.Tests 4,525, Client.OpenCv.Tests 66 | The four test projects. The last review gave 124,165. |
| Tests | 6,498 in the test list: 4,798, 1,283, 414 and 3 | `dotnet test --list-tests`, each project alone. The last review gave 6,255. |
| Gate classes | 28 | Tracked files whose name ends in `GateTests.cs`. The last review gave 28. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 15 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 14. The new one is R-0116. |
| ADRs | 328 in force: 131 accepted, 197 amended | The front matter of `docs/adr/`. The last review gave 321. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 0 | The last review gave 0. |
| Findings: medium | 14 | E281, E284, E294, E298, E299, E300, E301, E302, E303, V254, T221, T222, T223, T224. The last review gave 15. |
| Findings: low | 19 | V29, V249, E289, E295, E296, E304, E306, V255, V256, V257, V258, V259, V260, V261, V262, T225, T226, T227, T228. The last review gave 19. |
| Lines in the rule files | 2,287 | The files of `docs/templates.md`, section 6, and `docs/limits.md`, `wc -l`. The last review gave 2,227. |
| Sentences with "must" | 45 | `grep -o -w -i must` on the same files. The last review gave 45. |
| Sentences with "do not" | 59 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 57. |

## Findings of the previous review

The findings below E299 have their full text in `c22b41cf:docs/reviews/2026-12-25-b-codebase-review.md`, or in the review before it. "Unchanged" means that no
commit of the range touches the named file.

- **V29** — Open in one part. The pinch of step 6 has no run on the phone. No entry of the range gives one. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E281** — Open, read. The two commands changed for the mirror only. The refusal of a copy whose source is gone is the same. **[Observed]**
- **E284** — Open in one part, read. `HistoryKinds/RecordKinds.cs` has three more kinds, and `Reversed` did not change. **[Observed]**
- **E288** — **Fixed** in S3.3. The constant g is only in `Design.Mechanics/FreeFall.cs`. **[Observed]**
- **E289** — Open, and larger. The kept old projects are unchanged. They hold no motion, floor, contact shape, mirror or lid. **[Observed]**
- **E294** — Open. `Signals.cs`, `WireHeat.cs` and `Fuse.cs` are unchanged. **[Observed]**
- **E295** — Open. The ledger gives it to S3.6. **[Observed]**
- **E296** — Open in part. `MotorAtJoint` and `PushAnswer` are unchanged. **[Observed]**
- **E298** — Open. `JointFollow.cs` is unchanged and gives no message. **[Observed]**
- **E299** — Open. The file changed for the mirror and the lid only. `docs/limits.md` says the fault. **[Observed]**
- **E300** — Open. `MotorLoad.cs` and `EffortInTime.cs` are unchanged. S3.6 takes it. **[Observed]**
- **E301** — Open. S3.6 takes it. **[Observed]**
- **E302** — Open. S3.6 takes it. **[Observed]**
- **E303** — Open. `Motors/Transmission.cs` is unchanged. S3.6 takes it. **[Observed]**
- **E304** — Open. `OutsideModel.cs` is unchanged. **[Observed]**
- **E305** — **Fixed**, read. `Joined` and `AddIntendedContact` leave out a joint that waits, and `CheckPoses` uses the same `Joined`.
  `MeshCrossingsTests.cs` holds the example. **[Observed]**
- **E306** — Open. `SetJointValueCommandHandler.cs` is unchanged. `docs/limits.md` says it. **[Observed]**
- **V254** — Open. `WindowUi.cs` lost the old list of the cut only. **[Observed]**
- **V255** — Open. `HistorySteps.cs`, `ConstraintCard.cs` and `BendingCard.cs` are unchanged. **[Observed]**
- **V256** — Open. `ShapeChanges.cs` is unchanged. **[Observed]**
- **V257** — Open. `Design.Cli/ArgParser.cs` is unchanged. **[Observed]**
- **V258** — Open. `PhoneFiles.cs` is unchanged. `ProjectFiles.cs` changed for the export only. **[Observed]**
- **V259** — Open. `PhoneFiles.cs` is unchanged. **[Observed]**
- **V260** — Open. `Window/TopBar.cs` is unchanged. **[Observed]**
- **V261** — Open. `Window/RemoveCard.cs` and `Dependants.cs` are unchanged. **[Observed]**
- **T221** — Open. No gate refuses a line that a merge doubled. **[Observed]**
- **T222** — Open. The list of the determinism gate is by hand, and the gate is unchanged. The range added no project. **[Observed]**
- **T223** — Open. The files of the quick check are not gate files. **[Observed]**
- **T224** — Open. This review read no run of `main` on GitHub. **[Observed]**
- **T225** — Open. `AdrGateTests.cs` is unchanged. **[Observed]**
- **T226** — Open. `slow-tests.txt` is unchanged. **[Observed]**
- **T227** — Open in part. The named files were not read again. **[Observed]**
- **T228** — Open. `quick-check.js` is unchanged. **[Observed]**

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. The range changes these parts. **[Observed]**

- **The document keeps more of a machine.** Motions with their orders, one floor, and the contact shape of each body are records.
- **Two new families of steps exist:** the mirror, and the lid with its cut.
- **The key of a kept motion** holds each input of the calculation, also the floor and the contacts.
- **The ground and the grid study** have no caller in a program. Only the tests and `eng/long-cases` call them.

## 2 Patterns in use

- **An unknown stays unknown after a union.** A material, a process or a surface stays only if both bodies have the same one. **[Observed]**
- **A step that reads another step says so** (`ShapeStep.Reads`). So a change of the box makes the lid again, and `RemoveFeature` cannot remove the cut below it. **[Observed]**
- **A record that no calculation uses yet gives a named "not verified".** The floor has this form. **[Observed]**

## 3 Review of the code

#### V262 · Low · The export of several parts replaces files that the person did not name · Observed

- **Where.** `Client.App/ProjectFiles.cs:295` (`Write`).
- **What.** A project has the printed parts "base" and "lid". The person chooses `box.stl`. The program writes `box-base.stl` and `box-lid.stl`. The dialog asks its
  question for `box.stl` only. An old file with one of these two names is lost with no question. **[Observed]**
- **Evidence.** Read. The line of `docs/limits.md` on the STL files says the same, so it is a known limit. **[Observed]**
- **Limits.** PC only. The lost file is usually an older export of the same part. The project file is never touched. **[Inferred]**
- **Correction.** Before the first write, name the files that exist, and ask one question. **[Recommended]**

The review read these combinations and found no fault: **[Observed]**

- **Mirror and lid.** The cut of a lid needs a whole box with moves only, so a mirrored or a repeated box is refused.
- **Copy, union and mirror with each new record.** The typed mass stays over a move only. A changed shape makes the contact shape "not current". A mirrored copy
  names what it does not take: joints, fits, screws and mass.
- **Joints with motors, springs, transmissions and motions.** A joint that leaves takes them with it, or the motion names the lost joint.
- **The kept result of a motion.** A changed floor, mirror or lid changes the key.
- **The checks of the making.** A missing limit, an unknown corner or a search that stops gives "not verified" or "it depends".
- **"Join", "Hole" and "Repeat" in the window.** Each one waits for the end of an accept, and compares the placement before it applies.

## 4 The next planned task

No finding stops a product row. The first row that changes a file of a finding corrects it.

1. **S3.6** (`CheckMotion`) must correct E300 to E303, E295 and E296 before its query gives a word. **[Recommended]**
2. **S7.12** is the first row that can use the floor. Until then the finding `FloorNotUsed` must stay. **[Recommended]**
3. **The next row that changes `ProjectFiles.cs`** takes V262. **[Recommended]**

## 5 Research for that task

- E300 to E303: `MotionInputs` now gives the machine with the state of each number, so S3.6 can carry these states into its answer. **[Observed]**
- V262: the list of the parts is known before the first write, so one test of the existing files is sufficient. **[Observed]**

## 6 Recommended approach

Correct E300 to E303 as one change at the start of S3.6, with one test through the whole chain. Close one entry of the register before a row needs a new one.
**[Recommended]**

## Questions for the owner

None. The question of E298, if a joint keeps its place when a step cuts its face, still waits for the next stop.

## What this review did not examine

It started no app and no phone, and it ran no example with random inputs. It did not calculate again the numbers of `Design.Mechanics/Solid` and
`Design.Mechanics/Ground`, because each had a reviewer and no program calls them. **[Observed]**
