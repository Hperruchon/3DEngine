---
date: 2026-12-26
commit: 8f4c46ff
ledger: v0.764
previous: 2026-12-26-b-codebase-review.md
---

# Codebase review — 2026-12-26

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `8f4c46ff` at v0.764 on `main`. Fourteen ledger entries follow v0.750, which the last review examined.
The range is `ea5285a3..8f4c46ff`.

One agent read the change. The questions, in their order, were: can a person lose work or a function in the new window? Can an answer "good" be false, or can a number
hide something missing? Does an old project open with another design? Is there code or a document that nobody uses? Each state comes from reading, and from
small searches of the text of the code. The review ran no example.

## Summary

- **No critical, high or medium finding is new.** One low finding is new: V263. **[Observed]**
- **The old window left and no function left with it by mistake.** Each command and each action has a place in the new window. Two switches left on purpose. **[Observed]**
- **The new answers give no false word "good" that the review found.** They are the motion, its 60 runs, the pair that turns, the printed layers and the box. **[Observed]**
- **No old project opens with another design.** The range adds one kind of record, and it changes no contract that existed. **[Observed]**
- **Eight findings of the last review are fixed:** E289, E295, E300, E301, E302, E303, V254 and V262. **[Observed]**
- **Open findings: 0 critical, 0 high, 8 medium and 16 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 24 | `.csproj` lines in `3DEngine.sln`. The last review gave 24. |
| Production source lines | 127,091 (1,020 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 123,676. |
| Test source lines | 137,994: Design.Tests 99,830, Client.App.Tests 33,582, Client.Core.Tests 4,516, Client.OpenCv.Tests 66 | The four test projects. The last review gave 135,981. |
| Tests | 7,143 in the test list: 5,291, 1,436, 413 and 3 | `dotnet test --list-tests`, each project alone. The last review gave 6,962. |
| Gate classes | 28 | Tracked files whose name ends in `GateTests.cs`. The last review gave 28. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 13 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 11. |
| ADRs | 329 in force: 133 accepted, 196 amended | The front matter of `docs/adr/`. The last review gave 334. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 0 | The last review gave 0. |
| Findings: medium | 8 | E284, E294, E298, E299, T221, T222, T223, T224. The last review gave 13. |
| Findings: low | 16 | V29, V249, E296, E304, E306, V255, V256, V257, V258, V259, V261, V263, T225, T226, T227, T228. The last review gave 18. |
| Lines in the rule files | 2,352 | The files of `docs/templates.md`, section 6, and `docs/limits.md`, `wc -l`. The last review gave 2,295. |
| Sentences with "must" | 45 | `grep -o -w -i must` on the same files. The last review gave 45. |
| Sentences with "do not" | 61 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 59. |

## Findings of the previous review

The full texts are in `dd99f173:docs/reviews/2026-12-25-b-codebase-review.md`, or in the review before it. "Unchanged" means that no commit of the range touches
the named file.

- **V29** — Open in one part. The pinch of step 6 has no run on the phone. No entry of the range gives one. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E281** — Stays fixed. **[Observed]**
- **E284** — Open in one part. `HistoryKinds/RecordKinds.cs` has one more kind, and `Reversed` did not change. **[Observed]**
- **E288** — Stays fixed. **[Observed]**
- **E289** — **Fixed** in P0.515 and B5.6, read. Two new kept projects hold the motion, the floor, the mirror, the lid, the electric parts and the question of the box.
  `OldProjectTests.cs:73` fails when a kind of record is in no kept project. **[Observed]**
- **E294** — Open. `Signals.cs`, `WireHeat.cs` and `Fuse.cs` are unchanged, and so is `Design.Core/Wiring`. The fault does not reach an answer. **[Observed]**
- **E295** — **Fixed** in S3.6, read. `Design.Core/Mechanics/MachineReading.cs` refuses an inertia with one side larger than the sum of the two others.
  `LinkedParts.cs` is unchanged, but no program reaches it in another way. **[Observed]**
- **E296** — Open in part. `MotorLoad` now has the state of its numbers (`MotorLoad.cs:14`). `PushAnswer` (`ContactSolver.cs:27`) has none. S7.12 is its first
  caller. **[Observed]**
- **E298** — Open. `JointFollow.cs` is unchanged and gives no message. **[Observed]**
- **E299** — Open. `HollowBodyCommandHandler.cs` is unchanged, and `docs/limits.md` says the fault. **[Observed]**
- **E300** — **Fixed** in S3.6, read. A supposed number gives at most "it depends", and a number that nobody confirmed gives "not verified". **[Observed]**
- **E301** — **Fixed** in S3.6, read. A short effort does not cover a hold that is above the nominal limit. **[Observed]**
- **E302** — **Fixed** in S3.6, read. The word is always the worst one of all limits. **[Observed]**
- **E303** — **Fixed** in S3.6, read. `MotionCheck.cs:531` takes each limit of the motor through the transmission to the joint. **[Observed]**
- **E304** — Open. `OutsideModel.cs` is unchanged. **[Observed]**
- **E305** — Stays fixed. **[Observed]**
- **E306** — Open. `SetJointValueCommandHandler.cs` is unchanged. `docs/limits.md` says it. **[Observed]**
- **V254** — **Fixed** in B2.13, read and not run. The proposal draws before the answer card (`Ui/AppWindow.cs:238, 247`), and an open proposal removes the card. **[Observed]**
- **V255** — Open in part. The list of steps now names each kind from the language files. `WindowDispatch.cs:344, 509` and `TurnHandle.cs:346` still show the English
  kind of a body with no name. **[Observed]**
- **V256** — Open. `ShapeChanges.cs` is unchanged. **[Observed]**
- **V257** — Open. `Design.Cli/ArgParser.cs` is unchanged. **[Observed]**
- **V258** — Open. Only `PhoneFilesTests.cs:145` calls `IDocumentFiles.Resolve`, and `WindowDispatch.cs:1129` stays for a host with no files. **[Observed]**
- **V259** — Open. `PhoneFiles.cs` is unchanged. **[Observed]**
- **V260** — Stays fixed. **[Observed]**
- **V261** — Open. `Window/RemoveCard.cs` and `Dependants.cs` are unchanged. **[Observed]**
- **V262** — **Fixed** in B2.15, read. `ProjectFiles.cs` asks before it replaces an STL, STEP or drawing file: Replace, Choose another name, or Back. **[Observed]**
- **T221** — Open. No gate refuses a line that a merge doubled. **[Observed]**
- **T222** — Open. The list of the projects of the determinism gate is by hand. The same gate now refuses parallel work outside a short list. **[Observed]**
- **T223** — Open. The files of the quick check are not gate files. **[Observed]**
- **T224** — Open. This review read no run of `main` on GitHub. **[Observed]**
- **T225** — Open. `AdrGateTests.cs` is unchanged. **[Observed]**
- **T226** — Open. In `slow-tests.txt:9`, `@design` still lacks `Design.Values`. **[Observed]**
- **T227** — Open in part. The named files were not read again. **[Observed]**
- **T228** — Open. `quick-check.js` is unchanged. **[Observed]**

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. The range changes these parts. **[Observed]**

- **There is one window.** `Ui/AppWindow.cs` holds the frame, and each piece is one file of `Client.App/Window/`. No file `WindowUi*` is left.
- **An agent can ask if a motion is possible.** `CheckMotion` reads the machine in `Design.Core/Mechanics` and calculates in `Design.Mechanics`.
- **The solver uses more than one thread for its 60 runs.** Each run is independent, and the order of the answers is fixed (ADR-0811).
- **A project keeps the question about its strength.** This record is the only new kind.

## 2 Patterns in use

- **A question comes before a loss.** The export, the change of project and the change of space ask first. **[Observed]**
- **The word of a group is its worst word.** The limits of a motor and the 60 runs keep this rule. **[Observed]**
- **A gate holds each new list.** A new kind of record needs a kept project, and parallel work needs a line in the list. **[Observed]**

## 3 Review of the code

The review read these combinations and found no fault: **[Observed]**

- **A proposal that waits while a person works.** The work goes on, and the person can accept or refuse later. A refused order keeps its text.
- **Each command and action of the old window.** A search compared the two lists. Only `view.compact` and `view.touch` left, by decision.
- **A motor with a supposed or absent number, a hold, and a short effort.** None gives "good".
- **60 runs with one that fails or stops.** The group does not give "good".
- **A pair that turns with a contact, and the printed layers.** A search that stops gives "not verified" or "it depends". `docs/limits.md` gives the known limits.
- **The question of the box with an absent material or force.** The answer names what is missing.
- **Old projects.** The new kind is the last one in `RecordKinds`. The old files of `testdata/projects` are unchanged.
- **Code and texts with no use.** Each of the 1,114 keys of texts has its name in the code. Each line of `unused-known-cases.txt` names an open row.

The comments of `Theme.cs:188`, `WindowFrame.cs:142, 209` and `WindowAction.cs:465` still speak of the old window as present. The next task in each file corrects them.
`docs/INDEX.md:30` gives the commit of the old files that the decisions name. **[Observed]**

#### V263 · Low · A typed name that is not applied is lost with no word · Confirmed

- **Where.** `Client.App/Window/PartFold.cs:41, 47`.
- **What.** The person types a new name of a part and does not press Enter. A press on another part, or a proposal on a small screen, removes the text. **[Observed]**
- **Evidence.** Read. `Hide()` and a change of the body set `_renaming` to null, and nothing keeps `_name`. The ledger entry v0.764 says it, and also for a number
  in an open pad. No other list held it. **[Observed]**
- **Correction.** Keep the text until the person returns to the part, or apply it when the person leaves the field. **[Recommended]**

## 4 The next planned task

No finding stops a product row. The first row that changes a file of a finding corrects it.

1. **S7.12** (`CheckStance`) gives a word from the pushes of the ground. It must first give `PushAnswer` its state (E296). **[Recommended]**
2. **S5.10** uses more functions of `Design.Electric`. It must correct E294 first. **[Recommended]**
3. **S3.7** (the motor in the window) changes the texts of a joint. It can correct `TurnHandle.cs:346` of V255. **[Recommended]**

## 5 Research for that task

- E296: `MotorLoad` shows the form. It has one field with the weakest state of its numbers. **[Observed]**
- E294: a check in the four functions is sufficient, because each caller already gives the numbers in the safe order. **[Observed]**

## 6 Recommended approach

Give `PushAnswer` its state at the start of S7.12, with one test through the whole chain. Correct E294 at the start of S5.10. **[Recommended]**

## Questions for the owner

None. The question of E298, if a joint keeps its place when a step cuts its face, still waits for the next stop.

## What this review did not examine

It started no app and no phone, and it ran no example. It read the tests in part only. It did not calculate again the numbers of the motion and of the layers, because
each had a reviewer. It read no run of `main` on GitHub. B5.8 (v0.765) came to `main` after the examined commit, and the review did not read it. **[Observed]**
