---
date: 2026-12-26
commit: 958e9913
ledger: v0.836
previous: 2026-12-26-d-codebase-review.md
---

# Codebase review — 2026-12-26

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `958e9913` at v0.836. Twenty-eight ledger entries follow v0.808, which the last review examined.
The range is `92939fea..958e9913`: 96 commits and 405 files, with 25,299 lines more and 1,068 lines less.

One agent read the change by risk, and not each line. The questions, in their order, were: can an answer "good" be false, can a person lose work or read a wrong
word, does an old project open with the same design, and is there code or a document that nobody uses. The review ran two small cases, for the tongue and for the lid.

## Summary

- **The review found no critical and no high finding.** **[Observed]**
- **The check of a tongue can accept a wall that is too thin.** This occurs when a later cut comes after a move of the part (E308). A run confirms it. ADR-0315 tells this limit, but the window does not. **[Observed]**
- **The strength of a part never gives "good".** The best word of `CheckStrength` is "depends". **[Observed]**
- **An old project keeps its design.** The saved files have only new optional information. **[Observed]**
- **Two findings of the last review are fixed:** E294 and E307. **[Observed]**
- **Open findings: 0 critical, 0 high, 8 medium and 16 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 24 | `.csproj` lines in `3DEngine.sln`. The last review gave 24. |
| Production source lines | 155,027 (1,206 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 141,358. |
| Test source lines | 150,479: Design.Tests 107,717, Client.App.Tests 38,180, Client.Core.Tests 4,516, Client.OpenCv.Tests 66 | The four test projects. The last review gave 145,707. |
| Tests | 8,141 in the test list: 6,029, 1,696, 413 and 3 | `dotnet test --list-tests`, each project alone. The last review gave 7,684. |
| Gate classes | 29 | Tracked files whose name ends in `GateTests.cs`. The last review gave 29. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 11 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 11. |
| ADRs | 364 in force: 153 accepted, 211 amended | The front matter of `docs/adr/`. The last review gave 352. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 0 | The last review gave 0. |
| Findings: medium | 8 | E284, E298, E299, E308, T221, T222, T223, T224. The last review gave 8. |
| Findings: low | 16 | V29, V249, E304, E306, V255, V256, V258, V259, V261, V264, V265, V266, T225, T226, T227, T228. The last review gave 15. |
| Lines in the rule files | 2,451 | The files of `docs/templates.md`, section 6, and `docs/limits.md`, `wc -l`. The last review gave 2,413. |
| Sentences with "must" | 46 | `grep -o -w -i must` on the same files. The last review gave 44. |
| Sentences with "do not" | 65 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 63. |

## Findings of the previous review

The full text of V264 is in the review of 2026-12-26 (d). The others are in `dd99f173:docs/reviews/2026-12-25-b-codebase-review.md` or in the review before it.
"Unchanged" means that no commit of the range touches the named file.

- **V29** — Open in one part. The pinch of step 6 has no run on the phone. No entry of the range gives one. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E284** — Open in one part. `HistoryKinds/RecordKinds.cs` has one more kind, `SavedViewKind`, and `Reversed` did not change. **[Observed]**
- **E294** — **Fixed** in S5.10 (v0.816), read. **[Observed]**
- **E298** — Open. `JointFollow.cs` is unchanged. **[Observed]**
- **E299** — Open. `HollowBodyCommandHandler.cs` and `SetHollowCommandHandler.cs` are unchanged. **[Observed]**
- **E304** — Open. `OutsideModel.cs` is unchanged. **[Observed]**
- **E306** — Open. `SetJointValueCommandHandler.cs` is unchanged. **[Observed]**
- **E307** — **Fixed** in P0.532 (v0.823), read. **[Observed]**
- **V255** — Open in part. `WindowDispatch.cs:390, 587`, `TurnHandle.cs:346` and `ProposalPreview.cs:65` still show the English kind of a body with no name. **[Observed]**
- **V256** — Open. `ShapeChanges.cs` is unchanged. **[Observed]**
- **V258** — Open. Only two tests call `IDocumentFiles.Resolve`: `PhoneFilesTests.cs:156` and `StlOpenTests.cs:344`. **[Observed]**
- **V259** — Open. `PhoneFiles.cs:477` is unchanged. **[Observed]**
- **V261** — Open. `Window/RemoveCard.cs` and `Dependants.cs` are unchanged. **[Observed]**
- **V264** — Open. `RepeatArm.Follow` (`RepeatArm.cs:63`) follows the trial only. It does not read the row again when the log changes. **[Observed]**
- **T221** — Open. No gate refuses a line that a merge doubled. **[Observed]**
- **T222** — Open. The list of the projects of the determinism gate is by hand (`DeterminismCallGateTests.cs:47`). **[Observed]**
- **T223** — Open. The files of the quick check are not gate files. **[Observed]**
- **T224** — Open. This review read no run of `main` on GitHub. **[Observed]**
- **T225** — Open. The four tests that the finding names did not change. **[Observed]**
- **T226** — Open. The group `@design` of `slow-tests.txt:9` does not have `Design.Values`. **[Observed]**
- **T227** — Open in part, at `CLAUDE.md:151`. **[Observed]**
- **T228** — Open. `quick-check.js` is unchanged. **[Observed]**

E296, V257 and V263 were fixed before this range. The review did not read them again.

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. The range changes these parts. **[Observed]**

- **Strength.** `CheckStrength` gives the stress of a whole part and its buckling. A judge in `eng/calculix-judge` compares the numbers with another program. **[Observed]**
- **Motion.** A machine can stand and move on a floor, and a wire can go through a joint. **[Observed]**
- **Shape steps.** A part can have a lid that is put on, a tongue with its groove, and copies of ribs and grooves. **[Observed]**
- **Window.** Each new check has its card. A project can keep a view, and the window can write its picture. **[Observed]**
- **Commands.** The catalog has 134 commands and 67 queries. The window sends 105 commands and 48 queries. **[Observed]**

## 2 Patterns in use

- **A check starts with "not verified".** Each missing value gives its own reason, such as the curve of a stepper. **[Observed]**
- **A card reads its answer from `Design.Core`.** The window does not calculate a word again. **[Observed]**
- **A new field of a saved record is optional.** It is written only when it has a value. **[Observed]**

## 3 Review of the code

The review read these parts by risk and found no fault. **[Observed]**

- **Strength:** `CheckStrengthQueryHandler.cs`, `Buckling.cs` and the last corrections of S8.12 and S8.13. The correction of S8.13 changes no production code.
- **Motion:** `GroundStand.cs`, `GroundScene.cs`, `WireMotion.cs`, `WireArcs.cs`, and the curve of a stepper (S6.9), which the last review left.
- **Shapes:** `RaisedRibs.cs` and `GrooveShape.cs`. The answer names the ribs that are cut, shorter or absent.
- **`SetLid` with a plate too small:** run. A plate 4.7 mm too small gives `E-LID-NO-ROOM`. A plate 3 mm too small is accepted, and about 0.9 mm of support stays on each side.
- **Cards:** `MotionCard.cs`, `StrengthChecks.cs` and the card of the wire. An unknown reason gets a general French text, and no English text shows.
- **Old projects:** the 115 tests of the saved files and of the kept projects pass. `StrengthCheckRecord` has three new optional fields (ADR-0837), and `saved-view` is a new record (ADR-0317).
- **Unused:** each of the 2,034 French texts has a use. Each line of `unused-known-cases.txt` names a row that is not done.

#### E308 · Medium · The check of a tongue does not see a cut that comes after a move · Confirmed

- **Where.** `Design.Core/ShapeSteps/TongueShape.cs:94`, `Client.App/TongueArm.cs:191`.
- **What.** `Last` follows the later cuts of a part. It stops at the first move or union, so it does not see the cuts after it. **[Observed]**
- **Evidence.** Run. A box of 40 x 30 x 20 mm has a wall of 3.2 mm, a tongue of 1.6 x 2 mm, and a later cut under the tongue. The command sets the tongue to 1.65 mm.
  With no move, it gives `E-TONGUE-NO-ROOM`. With a move of 0.5 mm before the same cut, it accepts the tongue. ADR-0315, item 7, and `docs/limits.md` tell this limit.
  The card shows « La languette et sa rainure peuvent changer. » and does not tell it. The finding is not high, because the limit is written and three steps in this order are rare. **[Observed]**
- **Correction.** Follow the cuts through a move. For a union, say on the card that the later steps are not counted. **[Recommended]**

#### V265 · Low · The card of the strength removes reasons with no word · Confirmed

- **Where.** `Client.App/StrengthCard.cs:53`.
- **What.** The card has a maximum number of rows. It removes the other reasons and does not say that there are more. **[Observed]**
- **Evidence.** Read, not run. `MotionCard.cs` and `AnswerCard.cs:269` give this sentence in the same condition. **[Observed]**
- **Correction.** Add the sentence, as `AnswerCard` does. **[Recommended]**

#### V266 · Low · Three comments tell of a window that does not exist · Confirmed

- **Where.** `Client.App/Ui/Theme.cs:244`, `Client.App/Window/WindowFrame.cs:176, 249`, `Client.App/Window/WindowAction.cs:580`.
- **What.** The comments explain the code with the old window, which B2.15 removed. **[Observed]**
- **Evidence.** Read. **[Observed]**
- **Correction.** Give the reason without the old window. **[Recommended]**

## 4 The next planned task

No finding stops a product row. The first row that changes a file of a finding corrects it.

1. **S8.14** (the clamp, the hook and the arm of the lid) waits for the clamp of B11.22. It can correct V265. **[Recommended]**
2. **S6.5** joins the electricity and the motion. A stepper gives "not verified" there, because nobody calculates the current of its driver. **[Recommended]**
3. **S3.10** shows a maximum of three proposals. Each one must have the word that its check gives after the change. **[Recommended]**

## 5 Research for that task

- E308: a move has its placement in the chain of the part. The place of the tongue can go through it, as the place of a joint does. The review did not test this. **[Inferred]**
- S7.23: `CheckMotion` never gives "good" for a machine that walks. The first row that gives it needs a second independent way. **[Inferred]**

## 6 Recommended approach

Correct E308 in the next row that changes a shape step. Its first test is the case of this review. Correct V265 with S8.14. **[Recommended]**

## Questions for the owner

None. The question of E298, if a joint keeps its place when a step cuts its face, still waits for the next stop.

## What this review did not examine

It started no app and no phone. It read the tests in part only. It did not calculate again the numbers of the stress, of the buckling and of the motion, and it did not start
CalculiX. It did not run a tongue with a union, only with a move. It read no run of `main` on GitHub. **[Observed]**
