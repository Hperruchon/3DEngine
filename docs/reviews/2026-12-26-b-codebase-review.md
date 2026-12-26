---
date: 2026-12-26
commit: ea5285a3
ledger: v0.750
previous: 2026-12-26-codebase-review.md
---

# Codebase review — 2026-12-26

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `ea5285a3` at v0.750 on `main`. Fifteen ledger entries follow v0.735, which the last review examined.
The range is `3ae97981..ea5285a3`.

One agent read the change. The questions, in their order, were: can an answer "good" be false, or can a number hide something missing? Does an old project open with
another design? Can a person lose work in the window? Is there code that nobody uses? Each state comes from reading. The review ran no example.

## Summary

- **The review found no new finding.** It found no false word "good", no wrong number and no lost work. **[Observed]**
- **`CheckElectric` is the only new calculation of the range that gives a word to a person or an agent on its own.** An empty project gets "not verified". **[Observed]**
- **The new solid cuts and the real faces on the floor have no caller in a program.** They wait for S8.10 and S7.12. **[Observed]**
- **Two findings of the last review are fixed:** E281 and V260. **[Observed]**
- **E294 has callers now.** Each caller gives its numbers in the safe order, so no false "good" comes out. The functions themselves did not change. **[Observed]**
- **E300 to E303 did not change.** S3.6 must correct them before a query uses these words. **[Observed]**
- **Open findings: 0 critical, 0 high, 13 medium and 18 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 24 | `.csproj` lines in `3DEngine.sln`. The last review gave 24. |
| Production source lines | 123,676 (988 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 112,916. |
| Test source lines | 135,981: Design.Tests 97,197, Client.App.Tests 34,193, Client.Core.Tests 4,525, Client.OpenCv.Tests 66 | The four test projects. The last review gave 128,761. |
| Tests | 6,962 in the test list: 5,107, 1,438, 414 and 3 | `dotnet test --list-tests`, each project alone. The last review gave 6,498. |
| Gate classes | 28 | Tracked files whose name ends in `GateTests.cs`. The last review gave 28. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. |
| Open register entries | 11 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 15. |
| ADRs | 334 in force: 134 accepted, 200 amended | The front matter of `docs/adr/`. The last review gave 328. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 0 | The last review gave 0. |
| Findings: medium | 13 | E284, E294, E298, E299, E300, E301, E302, E303, V254, T221, T222, T223, T224. The last review gave 14. |
| Findings: low | 18 | V29, V249, E289, E295, E296, E304, E306, V255, V256, V257, V258, V259, V261, V262, T225, T226, T227, T228. The last review gave 19. |
| Lines in the rule files | 2,295 | The files of `docs/templates.md`, section 6, and `docs/limits.md`, `wc -l`. The last review gave 2,287. |
| Sentences with "must" | 45 | `grep -o -w -i must` on the same files. The last review gave 45. |
| Sentences with "do not" | 59 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 59. |

## Findings of the previous review

V262 has its full text in `docs/reviews/2026-12-26-codebase-review.md`. The findings below E299 have it in `c22b41cf:docs/reviews/2026-12-25-b-codebase-review.md`,
or in the review before it. "Unchanged" means that no commit of the range touches the named file.

- **V29** — Open in one part. The pinch of step 6 has no run on the phone. No entry of the range gives one. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E281** — **Fixed** in P0.512 (TASK-1231, v0.740), read. `AddInstanceCommandHandler.cs` and `AddPatternCommandHandler.cs` look for the live end of the chain, and
  they refuse a copy only when no end is live. **[Observed]**
- **E284** — Open in one part. `HistoryKinds/RecordKinds.cs` has four more kinds, and `Reversed` did not change. **[Observed]**
- **E288** — Stays fixed. **[Observed]**
- **E289** — Open, and larger. The kept old projects are unchanged. They hold no motion, floor, contact shape, mirror, lid or electric part. **[Observed]**
- **E294** — Open. `Signals.cs`, `WireHeat.cs` and `Fuse.cs` are unchanged. `Design.Core/Wiring` now calls three of the functions. It gives the size of each
  current, and the read of a sheet refuses a `voltsMin` above its `voltsMax` (`ComponentParts.cs:144`). So the fault does not reach an answer. **[Observed]**
- **E295** — Open. S3.6 takes it. **[Observed]**
- **E296** — Open in part. `MotorAtJoint` and `PushAnswer` are unchanged. **[Observed]**
- **E298** — Open. `JointFollow.cs` is unchanged and gives no message. **[Observed]**
- **E299** — Open. `docs/limits.md` says the fault. **[Observed]**
- **E300** — Open. `Design.Mechanics/Motors` is unchanged. S3.6 takes it. **[Observed]**
- **E301** — Open. S3.6 takes it. **[Observed]**
- **E302** — Open. S3.6 takes it. **[Observed]**
- **E303** — Open. S3.6 takes it. **[Observed]**
- **E304** — Open. `OutsideModel.cs` is unchanged. **[Observed]**
- **E305** — Stays fixed. **[Observed]**
- **E306** — Open. `SetJointValueCommandHandler.cs` is unchanged. `docs/limits.md` says it. **[Observed]**
- **V254** — Open. B2.9 changed the names of the places of `Window/AnswerCard.cs` only. The card still does not know the rectangles of the proposal. **[Observed]**
- **V255** — Open in part. `HistorySteps.cs` now has the French word for "Extrude". The other places did not change. **[Observed]**
- **V256** — Open. `ShapeChanges.cs` is unchanged. **[Observed]**
- **V257** — Open. `Design.Cli/ArgParser.cs` is unchanged. **[Observed]**
- **V258** — Open. `ProjectFiles.cs` is unchanged, and `PhoneFiles.cs` changed for the key "back" only. **[Observed]**
- **V259** — Open. `PhoneFiles.cs` changed for the key "back" only. **[Observed]**
- **V260** — **Fixed** in B2.9 (`0c355e29`), read. "Bilan" gives one word for all checks. "Bon" needs that each check ended with "good"
  (`Client.App/Window/CheckList.cs:67`). **[Observed]**
- **V261** — Open. `Window/RemoveCard.cs` and `Dependants.cs` are unchanged. **[Observed]**
- **V262** — Open. `ProjectFiles.cs` is unchanged. **[Observed]**
- **T221** — Open. No gate refuses a line that a merge doubled. **[Observed]**
- **T222** — Open. The list of the determinism gate is by hand, and the gate is unchanged. The range added no project. **[Observed]**
- **T223** — Open. The files of the quick check are not gate files. **[Observed]**
- **T224** — Open. This review read no run of `main` on GitHub. **[Observed]**
- **T225** — Open. `AdrGateTests.cs` is unchanged. **[Observed]**
- **T226** — Open. `slow-tests.txt` has one more test, and `@design` still lacks `Design.Values`. **[Observed]**
- **T227** — Open in part. The named files were not read again. **[Observed]**
- **T228** — Open. `quick-check.js` is unchanged. **[Observed]**

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. The range changes these parts. **[Observed]**

- **A project keeps its electricity.** The parts, the connections, the order of the pins and the conditions are records. `CheckElectric` reads them in `Design.Core/Wiring`.
- **The window has one word for all checks,** "Bilan", under the name of the project.
- **The command field runs an order alone.** Its orders use the same actions as the buttons.
- **The calculations grow before their callers.** The solid cuts and the real faces are in `Design.Mechanics`, and `unused-known-cases.txt` names the row that uses each one.

## 2 Patterns in use

- **An unknown value goes with the word that it changes.** `CheckElectric` names the missing input and the limit value that changes the word. **[Observed]**
- **The worst word of no line is "not verified".** So an empty list never gives "good". **[Observed]**
- **One gesture is one group and one Undo.** The sizes on the shape and the new sketch keep this rule. **[Observed]**

## 3 Review of the code

No new finding. The review read these combinations and found no fault: **[Observed]**

- **`CheckElectric` with a missing sheet, a missing number, a motor or a part with no model.** Each one gives "not verified" or "it depends", with its input.
- **The lid with its catch, and the travel of a pivot.** A search that stops, or a cell that nobody proved free, does not give "good".
- **The real faces on the floor.** The review read `4a920f46`, the correction that no other agent read. A typed wheel in a thin plate gives no number.
- **"Bilan" with overlaps, gaps and walls.** A check that a person stopped, and an overlap that a person accepted, do not give "Bon".
- **Old projects.** Each new field is optional, and its absence gives the design of before. The text of an old data sheet is the same.
- **The window.** A shape that the engine refuses leaves, and a turn of the phone in a drag writes nothing. A file that is not saved gets its question from the command
  field also.
- **Code with no use.** Each line of `unused-known-cases.txt` names a row that is open.

## 4 The next planned task

No finding stops a product row. The first row that changes a file of a finding corrects it.

1. **S3.6** (`CheckMotion`) must correct E300 to E303, E295 and E296 before its query gives a word. **[Recommended]**
2. **S5.10** uses more functions of `Design.Electric`. It must correct E294 first. **[Recommended]**
3. **The next row that changes the form of the saved projects** adds one kept project with a motion, a floor, a lid and an electric part (E289). **[Recommended]**

## 5 Research for that task

- E294: a check in the four functions is sufficient, because each caller already gives the numbers in the safe order. **[Observed]**
- E289: `testdata/projects` did not change in two reviews, and seven new kinds of records came in that time. **[Observed]**

## 6 Recommended approach

Correct E300 to E303 as one change at the start of S3.6, with one test through the whole chain. Correct E294 at the start of S5.10. **[Recommended]**

## Questions for the owner

None. The question of E298, if a joint keeps its place when a step cuts its face, still waits for the next stop.

## What this review did not examine

It started no app and no phone, and it ran no example with random inputs. It read the tests in part only. It did not calculate again the numbers of
`Design.Mechanics/Solid` and `Design.Mechanics/Ground`, because each had a reviewer and no program calls them. **[Observed]**
