---
date: 2026-12-13
commit: dbf61c82a3806a31cfb66e5c4ea56df65ad70b7c
ledger: v0.531
previous: 2026-12-06-codebase-review.md
---

# Codebase review — 2026-12-13

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `dbf61c82`, the merge of P18 (TASK-0547) at v0.531 on `main`. Fifteen product milestones follow v0.513,
the version that the review of 2026-12-06 examined: R47, R48, P17b, R41, K33, P13a, K32, P11c1, R49, P11d1, P11c2, R38a, R38c,
R40 and P18. So the next product milestone, P11d2, needs this review first (`docs/templates.md`, section 7). The range is
`299e19f8..dbf61c82`: the merges of v0.514 to v0.531.

Four agents read parts of the range and changed no file in the repository: one the engine (K33, K32, P11c1, P11d1, P11c2,
P13a, P18), one the bus, the session, the surface and the fork of the agent (P17b, P13a, P18, K32), one the window (R47, R48,
R41, R49, R38a, R38c, R40, and the window parts of P11c1, K32 and P18), and one the gates, the pipeline, the phone and the
documents (P0.218, P0.219, R47). Each read the task files and the ADRs first, and ran probes as tests in a copy of the tree
from `git archive dbf61c82`, outside the repository. The session read the measures, the ledger and the register, read each
finding of the agents in the code, and ran the probes of the high finding again.

## Summary

- **The range fixed two findings that the last review counted open.** R47 fixed V245 and T212. P17b made T211 smaller.
  **[Observed]**
- **One new finding is high.** E271: the follow of a boolean, which K32 added, gives a body two parent joints or closes a loop
  of joints, so two joints give two places to one body, and a root moves. It needs a decision of the owner (Q1), and a task
  before P11d2 corrects it. **[Observed]** by probes that the session ran again.
- **Two new findings are medium.** V248: "Hidden too" never adds a hidden body to the openings and the spacings of R40. T216:
  an open risk (R-0098) was in the section "Accepted compromises", where the register gate does not read it. **[Observed]**
- **Six new findings are low.** E272, E273, E274, T217, T218 and T219. **[Observed]**
- **Four old findings are wider.** V246: nine tasks added host paths that no test runs, and a probe removed eleven of them with
  no failed test. E269: since P17b each query of an agent on the desktop reads the fork, which can stay on an old base. T214:
  the new gate of the section "Shipped" also trusts the status Done. V242: two more reads hold the session after each event.
  **[Observed]**
- **This task corrects three false statements of the repository.** TASK-0523 gets the status Done, as its Outcome says; R-0098
  moves to the section "Open"; and R-0090 gets the hash of the probe of P11c2. **[Observed]**
- **No new transcendental function came in `Engine.*`.** The added lines of `Engine.*` (76 files) have no banned call, and the
  planar joint records a cosine and a sine, not an angle. The only new `Math.Cos` and `Math.Sin` in the window draw the arrow
  of a turn mark. **[Observed]** by reviewers A and C.
- **Each merge to `main` of the range has a green run.** Each run that the ledger cites exists with its commit and its result.
  **[Observed]** by reviewer D from api.github.com.
- **Open findings: 0 critical, 2 high, 13 medium and 30 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit, so that two reviews show how the code changes. A source line is a line of a
`.cs` or `.razor` file that git tracks. The script `measures.js` of the last review reads each file through `git show` at one
commit; at `299e19f8` it gives the values of the last review.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 18 | `.csproj` lines in `3DEngine.sln`. The last review gave 18; `3DEngine.Android` is outside the solution. |
| Production source lines | 71,532 (496 files) | Each tracked `.cs` and `.razor` file outside `Engine.Tests`, `3DEngine.Tests`, `3DEngine.ImageTests` and `3DEngine.VisionTests`. The last review gave 67,820 in 467 files. |
| Test source lines | 85,234: Engine.Tests (51,959 in 211 files), 3DEngine.Tests (4,398 in 26 files), 3DEngine.ImageTests (28,811 in 126 files) and 3DEngine.VisionTests (66 in 1 file) | The four test projects. The last review gave 81,292. |
| Tests | 3,842 | `dotnet test` of the solution on Windows, at the tree of this review: 2,290, 404, 1,145 and 3 passed, 0 failed, 3 skipped in `Engine.Tests`. The last review gave 3,700. |
| Gate classes | 24 | Tracked files whose name ends in `GateTests.cs`; `ShippedGateTests` is new. `eng/repo-gates` gives 550 runs of 181 checks, 0 failed. The last review gave 23, and 547 runs of 178 checks. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln --no-incremental`: 0 warnings, 0 errors. `dotnet build 3DEngine.Android`: 0 warnings. |
| Open register entries | 10 | Section "Open" of `docs/register.md` at `dbf61c82`; the limit is 15. R-0098 was open in substance but outside the section (T216), so 11 are open; this task moves it. The last review gave 13. |
| ADRs | 226 | `docs/adr/0001` to `0061` and `0070` to `0235`, with 0003 and 0011 in `docs/adr/archive/`; 0205 is on the branch of R34, which is not merged. In force: 224 (88 accepted, 136 amended). None is proposed. The last review gave 211. |
| Findings: critical | 0 | Each finding that is open at this commit, from any review. The last review gave 0. |
| Findings: high | 2 | The same method: V141 and E271. The last review gave 1. |
| Findings: medium | 13 | The same method: E6, E13, E19, E21, T32, T37, E267, E268, E269, T213, T214, V248, T216. The last review gave 11. |
| Findings: low | 30 | The same method: E24, E34, E84, V15, V29, V84, V88, T143, C1, P1, V143, V144, T206, T207, T208, E262, V242, T209, E270, V246, V247, T210, T211, T215, E272, E273, E274, T217, T218, T219. The last review gave 26; V245 and T212 are fixed. |
| Lines in the rule files | 5,205 | The ten rule files of `docs/reviews/2026-09-25-rules-review.md`, section 1, that still exist, counted with the method of that section. The last review gave 5,082. |
| Sentences with "must" | 64 | `grep -o -w -i must` on the same ten files. The last review gave 64. |
| Sentences with "do not" | 74 | `grep -o -i -E '\bdo not\b'` on the same ten files. The last review gave 74. |

A finding that is "fixed for its forms" counts as fixed. E13, T32, E84, V84 and V141 are fixed in part and count as open. A
finding that the owner accepted, or that an ADR closes by a decision, counts as closed.

## Findings of the previous review

The lines up to T209 are the lines of the review of 2026-12-06, with a new state for each finding that was open there. The
lines of E267 to T215, the findings of the review of 2026-12-06, follow them with their new state. The other lines are the
lines of the last review: their findings were fixed or closed there, and no reviewer found one of them again.

- **E1** — Fixed. TASK-0035, v0.43. No change.
- **E2** — Fixed. TASK-0034, v0.39. No change.
- **E3** — Fixed. TASK-0036, v0.44. No change.
- **E4** — Fixed. TASK-0034, v0.39. No change.
- **E5** — Fixed. TASK-0321, v0.304. A whole JSON number stays a long, so an integer field gets the exact value above 2^53.
- **E6** — Open. No change of part (b): `CommandBus.cs` changed in six merges of the range (P13a, K32, P11c1, P11c2, R38a and
  P18), and `CommandBus.Apply` (lines 222 to 225) still caches each result that is not a cancellation, a rejection too. No
  ledger entry of these tasks names E6. P17b gives a new path to it, by reading: on the desktop an agent sends commands to its
  fork, which has its own version, so a rejection for an old version can come back from the cache at a retry with the same
  identifier. Register entry R-0027. **[Observed]** by reviewers A and B.
- **E7** — Fixed. TASK-0035, v0.43. No change.
- **E8** — Fixed. TASK-0044, v0.37. No change.
- **E9** — Fixed, and it holds. No change.
- **E10** — Fixed. TASK-0035, v0.43. No change.
- **E11** — Fixed. TASK-0115, v0.115. No change.
- **E12** — Fixed. TASK-0321, v0.304. A number field takes a long or an int.
- **E13** — Fixed in part. No change of the open part: `Engine.Contracts/QueryResult.cs` has no commit in the range, and P17b
  changed `QueriesEndpoint.cs` only for the read of the fork, which reads `Query<object>` as the old route does.
  **[Observed]** by reviewers A and B.
- **E14** — Fixed. TASK-0115, v0.115. No change.
- **E15** — Fixed. TASK-0044, v0.37. No change.
- **E16** — Fixed. TASK-0115, v0.115, and TASK-0321, v0.304: a subscribe frame with an unknown member closes with 1007.
- **E17** — Closed by the owner. On 2026-11-30 the owner answered "Accept, keep it loud" (TASK-0506, P0.205, v0.488): an
  exception of a handler leaves the bus as a defect to correct, and ADR-0006 records it in its text and its History. Register
  entry R-0028 now names E13 only. The routes of the fork of P27 keep this behaviour. **[Observed]**
- **E18** — Fixed for the sinks of `Engine.*` (TASK-0140, v0.141) and of the desktop host (T118, TASK-0150, v0.154). TASK-0140, v0.141. No change.
- **E19** — Open, and smaller. No change: `Engine.Core/DocumentSession.cs` has no commit in the range. Register entry R-0033.
  **[Observed]** by reviewers A and B.
- **E20** — Fixed, and it holds. No change.
- **E21** — Open. No change: `DocumentSession.cs` and `IGeometryBackend` have no commit, and the changes of `CommandBus.cs` do
  not touch the solid that a thrown handler leaves. K32 adds work after the commit (`Follow`); reviewer B found no path in it
  that throws. Register entry R-0033. **[Observed]** by reviewer B.
- **E22** — Fixed. TASK-0321, v0.304. Only a cancellation of the caller is Cancelled, and a cancelled result is not cached.
- **E23** — Fixed. TASK-0051, v0.48. No change.
- **E24** — Open in one part of nine, and one part accepted. No change of part 2: `CommandBus.cs` changed in six merges, and
  none adds one bus for each Document. **[Observed]** by reviewer A.
- **E25** — Accepted by the owner. TASK-0142, v0.144. No change.
- **E26** — Fixed. TASK-0135, v0.136. No change.
- **E27** — Accepted by the owner. TASK-0142, v0.144. No change.
- **E28** — Fixed. TASK-0136, v0.137. No change.
- **E29** — Fixed for the replay. TASK-0135, v0.136. No change.
- **E30** — Fixed. TASK-0136, v0.137. No change.
- **E31** — Fixed for the replay. TASK-0137, v0.138. No change.
- **E32** — Fixed. TASK-0135, v0.136. No change.
- **E33** — Fixed with E18. TASK-0140, v0.141. No change.
- **E34** — Open. No change: `Engine.Geometry.Manifold/ManifoldGeometryBackend.cs` has no commit in the range. **[Observed]**
- **E35** — Fixed for the routes of `MapGet`. TASK-0139, v0.140. No change.
- **E36** — Fixed. TASK-0079, v0.85. No change.
- **E37** — Fixed. TASK-0137, v0.138. No change.
- **E38** — Fixed. TASK-0138, v0.139. No change.
- **E39** — Fixed. TASK-0507 (P0.206), v0.489, ADR-0204 item 6: `BackendChoice` is the one choice of the backend, and the
  command line, `Engine.Api.Http.Server`, the desktop host and the phone host call it. Outside the tests, only
  `BackendChoice.cs` and `ManifoldGeometryBackend.cs` name `IsNativeAvailable`. `BackendSelectionTests` holds it.
  **[Observed]** by reviewer B and a search of the session.
- **E40** — Fixed. TASK-0058, v0.56. No change.
- **E41** — Fixed. TASK-0058, v0.56. No change.
- **E42** — Fixed as recommended. TASK-0058, v0.56. No change.
- **E43** — Fixed as recommended. TASK-0058, v0.56. No change.
- **E44** — Fixed. TASK-0058, v0.56. No change.
- **E45** — Fixed. TASK-0058, v0.56. No change.
- **E46** — Fixed. TASK-0055, v0.80. No change.
- **E47** — Fixed. TASK-0058, v0.56. No change.
- **E48** — Fixed. TASK-0062, v0.62. No change.
- **E49** — Fixed for a WebSocket subscriber. TASK-0062, v0.62. No change.
- **E50** — Fixed by reading. TASK-0062, v0.62. No change.
- **E51** — Fixed for a port in use. TASK-0062, v0.62. No change.
- **E52** — Fixed. TASK-0062, v0.62. No change.
- **E53** — Fixed. TASK-0062, v0.62. No change.
- **E54** — Fixed. TASK-0062, v0.62. No change.
- **E55** — Fixed. TASK-0062, v0.62. No change.
- **E56** — Fixed. TASK-0062, v0.62. No change.
- **E57** — Fixed. A read at `5cfc55a5` finds each part corrected: ADR-0019 line 96 says that TASK-0054 mounted the library in the desktop (TASK-0062 corrected the paragraph) and names no section "Deployment topology"; the comment of `Engine.Tests/Http/DesktopSurfaceTests.cs` names TASK-0054 as done; `3DEngine.ImageTests/ProjectPathTests.cs` calls `DesktopSurface.Start`; register entry R-0039 closed on 2026-11-09. The ledger entry v0.469 named `DesktopSessionTests` for the call, which is not correct. **[Observed]**
- **E58** — Fixed. TASK-0067, v0.76. No change.
- **E59** — Fixed for the start. TASK-0067, v0.76. No change.
- **E60** — Fixed. TASK-0067, v0.76. No change.
- **E61** — Fixed. TASK-0074, v0.75. No change.
- **E62** — Fixed. TASK-0074, v0.75. No change.
- **E63** — Fixed. TASK-0074, v0.75. No change.
- **E64** — Fixed. TASK-0074, v0.75. No change.
- **E65** — Fixed. TASK-0074, v0.75. No change.
- **E66** — Fixed. TASK-0079, v0.85. No change.
- **E67** — Fixed. TASK-0079, v0.85. No change.
- **E68** — Fixed. TASK-0079, v0.85. No change.
- **E69** — Fixed. TASK-0079, v0.85. No change.
- **E70** — Fixed. TASK-0079, v0.85. No change.
- **E71** — Fixed for its forms. TASK-0079, v0.85. No change.
- **V1** — Fixed. TASK-0074, v0.75. No change.
- **V2** — Fixed. TASK-0319, v0.301. The swapchain takes the special extent only for 0xFFFFFFFF, and then the size in pixels.
- **V3** — Accepted by the owner. Q3 A, 2026-11-10 (TASK-0331): V3 is corrected in the code and is proved when a window first runs
  on macOS. R-0022 is an accepted compromise.
- **V4** — Fixed. The exit code of a failed start and the results of Vulkan were fixed before; TASK-0319, v0.301, fixed the log line of the instance, the old layers and the two types with no caller.
- **V5** — Fixed. TASK-0076, v0.74. No change.
- **V6** — Fixed. TASK-0076, v0.74. No change.
- **V7** — Accepted by the owner for part 6, and fixed for parts 1 to 5. Q4 A, 2026-11-10 (TASK-0331): only the render loop writes
  `Scene` and `Entity`. R-0030 is an accepted compromise.
- **V8** — Fixed. TASK-0074, v0.75. No change.
- **V9** — Fixed. TASK-0074, v0.75. No change.
- **V10** — Fixed. TASK-0074, v0.75. No change.
- **V11** — Fixed in part. TASK-0074, v0.75. No change.
- **V12** — Fixed, and changed by decision. No change.
- **V13** — Fixed for its parts. No change.
- **V14** — Fixed. TASK-0074, v0.75. No change.
- **V15** — Open. `3DEngine.App/SessionBodies.cs` changed for K32 only (the origin and the order of the list), and
  `device.WaitIdle()` stays at lines 255 and 409; `3DEngine.Vulkan/GpuBuffer.cs` has no commit. **[Observed]** by reviewer C.
- **V16** — Fixed. TASK-0079, v0.85. No change.
- **V17** — Fixed. TASK-0079, v0.85. No change.
- **V18** — Fixed for its forms. TASK-0090, v0.93. No change.
- **V19** — Fixed, with no injection. TASK-0079, v0.85. No change.
- **V20** — Fixed. TASK-0079, v0.85. No change.
- **V21** — Fixed by reading, with no test. TASK-0079, v0.85. No change.
- **V22** — Fixed for its forms. TASK-0079, v0.85. No change.
- **V23** — Fixed. TASK-0079, v0.85. No change.
- **V24** — Fixed. TASK-0079, v0.85. No change.
- **V25** — Fixed for its parts. TASK-0195, v0.197. No change.
- **T1** — Fixed. TASK-0156, v0.158. No change.
- **T2** — Fixed. TASK-0321, v0.304. `CommandBusBackendFailureTests` holds a backend that throws through the command bus.
- **T3** — Fixed. TASK-0047, v0.42. No change.
- **T4** — Fixed. TASK-0451 (P0.181), v0.435. The dispatch gate reads each host of the classes of `DependencyDirectionGateTests`
  (`HostProjects`, `Engine.Tests/Hosting/DispatchSurfaceGateTests.cs` line 24), the desktop host `3DEngine` and the phone host
  `3DEngine.Android` too. The two injections of a command name in those hosts fail the gate (TASK-0451, rows T4-disp-a and
  T4-disp-c). Test `The_Gate_Reads_Each_Host_Of_The_Dependency_Gate`. R-0031 is closed. **[Observed]**
- **T5** — Fixed. TASK-0320, v0.303. The gates strip the quotes and the brackets of an `affects` list and refuse what stays.
- **T6** — Fixed. TASK-0043, v0.36. No change.
- **T7** — Accepted by the owner for the clock of the register gate and the case of a path on Windows (Q1 A, 2026-11-10,
  TASK-0331); the other parts are fixed. Register entry R-0031.
- **T8** — Fixed. TASK-0047, v0.42. No change.
- **T9** — Fixed. TASK-0047, v0.42. No change.
- **T10** — Fixed. TASK-0320, v0.303. The register gate reads the exact heading of an entry and refuses a repeated field.
- **T11** — Fixed. TASK-0053, v0.51. No change.
- **T12** — Fixed. TASK-0059, v0.55. No change.
- **T13** — Fixed. TASK-0320, v0.303, fixed the marker part and the readers of the two tests of concurrency; the other parts were fixed before.
- **T14** — Fixed. TASK-0053, v0.51. No change.
- **T15** — Fixed. TASK-0050, v0.47. No change.
- **T16** — Fixed. TASK-0066, v0.67. No change.
- **T17** — Fixed for its form. TASK-0320, v0.303. The folder feed holds only the packages that the gate reads.
- **T18** — Fixed. TASK-0049, v0.46. No change.
- **T19** — Fixed. TASK-0049, v0.46. No change.
- **T20** — Fixed. TASK-0049, v0.46. No change.
- **T21** — Fixed. TASK-0049, v0.46. No change.
- **T22** — Fixed. TASK-0049, v0.46. No change.
- **T23** — Accepted by the owner for the provenance of the native binaries (Q1 A, 2026-11-10, TASK-0331); the other part is fixed.
  Register entry R-0031.
- **T24** — Fixed. No change.
- **T25** — Accepted by the owner. Q1 A, 2026-11-10 (TASK-0331): the local mode of the write-set check reads the index only; the
  pipeline judges each commit. Register entry R-0031.
- **T26** — Fixed. TASK-0057, v0.54. No change.
- **T27** — Fixed. TASK-0058, v0.56. No change.
- **T28** — Fixed. No change.
- **T29** — Fixed. TASK-0057, v0.54. No change.
- **T30** — Fixed. TASK-0057, v0.54. No change.
- **T31** — Accepted by the owner. Q1 A, 2026-11-10 (TASK-0331): the three gates that run engine code stay in the test process.
  Register entry R-0031.
- **T32** — Fixed in part. No change: `eng/write-set-check` has no commit in the range. **[Observed]**
- **T33** — Fixed. TASK-0057, v0.54. No change.
- **T34** — Fixed. TASK-0057, v0.54. No change.
- **T35** — Fixed. TASK-0057, v0.54. No change.
- **C1** — Open. No change: `Engine.Contracts/Geometry/IBRepOps.cs` has no commit in the range. Register entry R-0027.
  **[Observed]**
- **P1** — Open. No change: nothing under `Engine.Api.Http/WebSockets/` has a commit in the range. **[Observed]**
- **T36** — Fixed. TASK-0061, v0.61. No change.
- **T37** — Open in part. No change: `Engine.Tests/Governance/WriteSetRangeTests.cs` has no commit in the range. **[Observed]**
- **T38** — Fixed. TASK-0063, v0.60. No change.
- **T39** — Fixed. TASK-0061, v0.61. No change.
- **T40** — Fixed. TASK-0061, v0.61. No change.
- **T41** — Fixed. TASK-0066, v0.67. No change.
- **T42** — Fixed. TASK-0066, v0.67. No change.
- **T43** — Fixed. TASK-0066, v0.67. No change.
- **T44** — Fixed for its forms. TASK-0066, v0.67. No change.
- **T45** — Fixed for its forms. TASK-0066, v0.67. No change.
- **T46** — Fixed for its forms. TASK-0066, v0.67. No change.
- **T47** — Fixed for its forms. TASK-0066, v0.67. No change.
- **T48** — Fixed for its forms. TASK-0073, v0.73. No change.
- **T49** — Fixed for its forms. TASK-0073, v0.73. No change.
- **T50** — Fixed for its forms. TASK-0073, v0.73. No change.
- **T51** — Fixed. TASK-0073, v0.73. No change.
- **T52** — Fixed for its form. TASK-0073, v0.73. No change.
- **T53** — Fixed. TASK-0073, v0.73. No change.
- **T54** — Fixed for its forms. TASK-0078, v0.79. No change.
- **T55** — Fixed. TASK-0078, v0.79. No change.
- **T56** — Fixed. TASK-0078, v0.79. No change.
- **T57** — Fixed for its forms. TASK-0078, v0.79. No change.
- **T58** — Fixed. TASK-0078, v0.79. No change.
- **T59** — Fixed for its form. TASK-0078, v0.79. No change.
- **T60** — Fixed. TASK-0078, v0.79. No change.
- **T61** — Fixed. TASK-0078, v0.79. No change.
- **E72** — Fixed. TASK-0090, v0.93. No change.
- **E73** — Fixed. TASK-0090, v0.93. No change.
- **E74** — Fixed by reading. TASK-0090, v0.93. No change.
- **V26** — Fixed. TASK-0090, v0.93. No change.
- **V27** — Fixed. TASK-0090, v0.93. No change.
- **V28** — Fixed. TASK-0090, v0.93. No change.
- **V29** — Open. No run on the phone gave a hash of the probe. P11c1 (v0.524) and P11c2 (v0.527) changed the probe again, and
  step 10 of `docs/android-test-sheet.md` gives `3a9275e9…`. The register entry R-0090 gave the hash of P11c1; this task adds a
  progress line with the hash of P11c2. R-0090 is due 2027-01-03. **[Observed]** by reviewer D and the session.
- **V30** — Fixed for its form. TASK-0090, v0.93. No change.
- **T62** — Fixed for its forms. TASK-0088, v0.90. No change.
- **T63** — Fixed. TASK-0089, v0.94. No change.
- **T64** — Fixed for its forms. TASK-0089, v0.94. No change.
- **T65** — Fixed for its form. TASK-0089, v0.94. No change.
- **T66** — Fixed for its form. TASK-0089, v0.94. No change.
- **T67** — Fixed for its forms. TASK-0089, v0.94. No change.
- **E75** — Fixed. TASK-0096, v0.98. No change.
- **E76** — Fixed. TASK-0099, v0.102. No change.
- **E77** — Fixed as the first option of the recommendation. TASK-0099, v0.102. No change.
- **E78** — Fixed. TASK-0099, v0.102. No change.
- **E79** — Fixed. TASK-0099, v0.102. No change.
- **E80** — Fixed. TASK-0099, v0.102. No change.
- **E81** — Fixed for its forms. TASK-0099, v0.102. No change.
- **E82** — Fixed. TASK-0099, v0.102. No change.
- **E83** — Fixed. TASK-0099, v0.102. No change.
- **E84** — Fixed in part. No change: `Engine.Core/Persistence` has no commit in the range. **[Observed]**
- **E85** — Fixed. TASK-0099, v0.102. No change.
- **V31** — Fixed for its form. TASK-0099, v0.102. No change.
- **V32** — Fixed for its forms. TASK-0099, v0.102. No change.
- **V33** — Fixed. TASK-0099, v0.102. No change.
- **V34** — Fixed. TASK-0099, v0.102. No change.
- **V35** — Fixed for its form. TASK-0099, v0.102. No change.
- **V36** — Fixed. TASK-0099, v0.102. No change.
- **V37** — Fixed for the HTTP surface, by reading. TASK-0099, v0.102. No change.
- **V38** — Fixed. TASK-0099, v0.102. No change.
- **V39** — Fixed by reading. TASK-0099, v0.102. No change.
- **T68** — Fixed for its form. TASK-0097, v0.99. No change.
- **T69** — Fixed for its forms. TASK-0097, v0.99. No change.
- **T70** — Fixed for its forms. TASK-0098, v0.104. No change.
- **T71** — Fixed for its forms. TASK-0098, v0.104. No change.
- **T72** — Fixed for its form. TASK-0098, v0.104. No change.
- **T73** — Fixed for its forms. TASK-0098, v0.104. No change.
- **T74** — Fixed for its forms. TASK-0098, v0.104. No change.
- **T75** — Fixed for its form. TASK-0098, v0.104. No change.
- **T76** — Fixed by the record of the last review. No change.
- **T77** — Fixed for its form. TASK-0098, v0.104. No change.
- **T78** — Fixed. TASK-0098, v0.104. No change.
- **E86** — Fixed. TASK-0106, v0.110. No change.
- **E87** — Fixed. TASK-0106, v0.110. No change.
- **E88** — Fixed. TASK-0106, v0.110. No change.
- **E89** — Fixed by record. TASK-0106, v0.110. No change.
- **E90** — Fixed by record. TASK-0106, v0.110. No change.
- **E91** — Fixed. TASK-0106, v0.110. No change.
- **E92** — Fixed. TASK-0106, v0.110. No change.
- **E93** — Fixed. TASK-0106, v0.110. No change.
- **V40** — Fixed. TASK-0106, v0.110. No change.
- **V41** — Fixed. TASK-0106, v0.110. No change.
- **V42** — Fixed. TASK-0106, v0.110. No change.
- **V43** — Fixed. TASK-0106, v0.110. No change.
- **V44** — Fixed. TASK-0106, v0.110. No change.
- **V45** — Fixed. TASK-0106, v0.110. No change.
- **T79** — Fixed for its forms. TASK-0105, v0.107. No change.
- **T80** — Fixed for its form. TASK-0107, v0.111. No change.
- **T81** — Fixed for its forms. TASK-0107, v0.111. No change.
- **T82** — Fixed for its forms. TASK-0107, v0.111. No change.
- **T83** — Fixed for its forms. TASK-0107, v0.111. No change.
- **T84** — Fixed for its form. TASK-0107, v0.111. No change.
- **T85** — Fixed for its form. TASK-0107, v0.111. No change.
- **T86** — Fixed for its forms. TASK-0107, v0.111. No change.
- **T87** — Fixed. TASK-0107, v0.111. No change.
- **E94** — Fixed. TASK-0114, v0.118. No change.
- **E95** — Fixed. TASK-0114, v0.118. No change.
- **E96** — Fixed. TASK-0114, v0.118. No change.
- **V46** — Fixed. TASK-0118, v0.120. No change.
- **V47** — Fixed. TASK-0118, v0.120. No change.
- **V48** — Fixed. TASK-0118, v0.120. No change.
- **V49** — Fixed. TASK-0118, v0.120. No change.
- **V50** — Fixed. TASK-0118, v0.120. No change.
- **T88** — Fixed. TASK-0112, v0.114. No change.
- **T89** — Fixed. TASK-0114, v0.118. No change.
- **T90** — Fixed. TASK-0114, v0.118. No change.
- **T91** — Fixed. TASK-0114, v0.118. No change.
- **T92** — Fixed. TASK-0114, v0.118. No change.
- **T93** — Fixed. TASK-0114, v0.118. No change.
- **T94** — Fixed for the full names. TASK-0114, v0.118. No change.
- **T95** — Fixed for the full names. TASK-0114, v0.118. No change.
- **E97** — Fixed for its forms. TASK-0121, v0.123. No change.
- **E98** — Fixed. TASK-0123, v0.125. No change.
- **E99** — Fixed. TASK-0123, v0.125. No change.
- **E100** — Fixed for its form. TASK-0123, v0.125. No change.
- **E101** — Fixed. TASK-0123, v0.125. No change.
- **V51** — Fixed. TASK-0124, v0.126. No change.
- **V52** — Fixed. TASK-0124, v0.126. No change.
- **V53** — Fixed for a started drag. TASK-0124, v0.126. No change.
- **V54** — Fixed. TASK-0124, v0.126. No change.
- **V55** — Fixed. TASK-0124, v0.126. No change.
- **T96** — Fixed for its forms. TASK-0123, v0.125. No change.
- **T97** — Fixed. TASK-0123, v0.125. No change.
- **T98** — Fixed. TASK-0123, v0.125. No change.
- **T99** — Fixed for its four forms. TASK-0123, v0.125. No change.
- **T100** — Fixed for the full names. TASK-0123, v0.125. No change.
- **T101** — Fixed for the item Compile. TASK-0123, v0.125. No change.
- **T102** — Fixed for its bytes. TASK-0123, v0.125. No change.
- **E102** — Fixed for the solver. TASK-0130, v0.132. No change.
- **E103** — Fixed. TASK-0132, v0.134. No change.
- **E104** — Fixed. TASK-0132, v0.134. No change.
- **E105** — Fixed for the routes. TASK-0132, v0.134. No change.
- **V56** — Fixed. TASK-0133, v0.135. No change.
- **V57** — Fixed. TASK-0133, v0.135. No change.
- **V58** — Fixed for the wheel and undo. TASK-0133, v0.135. No change.
- **V59** — Fixed. TASK-0133, v0.135. No change.
- **V60** — Fixed. TASK-0133, v0.135. No change.
- **V61** — Fixed for an end on the ray of the start. TASK-0133, v0.135. No change.
- **V62** — Fixed. TASK-0133, v0.135. No change.
- **T103** — Fixed for the implicit usings. TASK-0130, v0.132. No change.
- **T104** — Fixed for the implicit usings. TASK-0132, v0.134. No change.
- **T105** — Fixed. TASK-0132, v0.134. No change.
- **T106** — Fixed for its forms. TASK-0132, v0.134. No change.
- **T107** — Fixed for a literal item name. TASK-0132, v0.134. No change.
- **T108** — Fixed for its characters. TASK-0132, v0.134. No change.
- **T109** — Fixed for its forms. TASK-0132, v0.134. No change.
- **E106** — Fixed. TASK-0142, v0.144. No change.
- **E107** — Fixed. TASK-0142, v0.144. No change.
- **E108** — Fixed for the circle and the constraint `radius`. TASK-0142, v0.144. No change.
- **E109** — Fixed. TASK-0142, v0.144. No change.
- **E110** — Fixed. TASK-0142, v0.144. No change.
- **E111** — Fixed. TASK-0142, v0.144. No change.
- **E112** — Fixed. TASK-0142, v0.144. No change.
- **V63** — Fixed. TASK-0144, v0.146. No change.
- **V64** — Fixed for the drag. TASK-0144, v0.146. No change.
- **T110** — Fixed. TASK-0143, v0.145. No change.
- **T111** — Fixed. TASK-0143, v0.145. No change.
- **T112** — Fixed for the assemblies in the folder of the test project. TASK-0143, v0.145. No change.
- **T113** — Fixed for its characters. TASK-0143, v0.145. No change.
- **T114** — Fixed for its forms. TASK-0143, v0.145. No change.
- **T115** — Fixed for a property. TASK-0143, v0.145. No change.
- **T116** — Fixed for the left operand of an addition. TASK-0143, v0.145. No change.
- **E113** — Fixed. TASK-0149, v0.153. No change.
- **E114** — Fixed. TASK-0149, v0.153. No change.
- **E115** — Fixed. TASK-0149, v0.153. No change.
- **E116** — Fixed. TASK-0149, v0.153. No change.
- **E117** — Fixed. TASK-0149, v0.153. No change.
- **E118** — Fixed. TASK-0149, v0.153. No change.
- **V65** — Fixed. TASK-0151, v0.155. No change.
- **V66** — Fixed. TASK-0151, v0.155. No change.
- **V67** — Fixed. TASK-0151, v0.155. No change.
- **T117** — Fixed for `PackageReference`. TASK-0150, v0.154. No change.
- **T118** — Fixed. TASK-0150, v0.154. No change.
- **T119** — Fixed. TASK-0150, v0.154. No change.
- **T120** — Fixed for a `const char` that is an operand. TASK-0150, v0.154. No change.
- **T121** — Fixed. TASK-0150, v0.154. No change.
- **T122** — Fixed for one line above the underline. TASK-0150, v0.154. No change.
- **E119** — Fixed. TASK-0160, v0.163. No change.
- **E120** — Fixed for its forms. TASK-0172, v0.174. No change.
- **E121** — Fixed for its forms. TASK-0160, v0.163. No change.
- **E122** — Fixed. TASK-0160, v0.163. No change.
- **E123** — Fixed for its forms. TASK-0160, v0.163. No change.
- **E124** — Fixed. TASK-0160, v0.163. No change.
- **V68** — Fixed. TASK-0159, v0.161. No change.
- **V69** — Fixed for its forms. TASK-0162, v0.165. No change.
- **V70** — Fixed. TASK-0162, v0.165. No change.
- **V71** — Fixed. TASK-0162, v0.165. No change.
- **V72** — Fixed for its forms. TASK-0162, v0.165. No change.
- **V73** — Fixed for its forms. TASK-0162, v0.165. No change.
- **T123** — Fixed. TASK-0161, v0.164. No change.
- **T124** — Fixed for its forms. TASK-0161, v0.164. No change.
- **T125** — Fixed for its forms. TASK-0161, v0.164. No change.
- **T126** — Fixed for its forms. TASK-0161, v0.164. No change.
- **E125** — Fixed for its forms. TASK-0169, v0.171. No change.
- **E126** — Fixed. TASK-0169, v0.171. No change.
- **E127** — Fixed. TASK-0169, v0.171. No change.
- **V74** — Fixed. TASK-0170, v0.172. No change.
- **V75** — Fixed for its form. TASK-0170, v0.172. No change.
- **T127** — Fixed for its forms. TASK-0170, v0.172. No change.
- **T128** — Fixed for its forms. TASK-0170, v0.172. No change.
- **T129** — Fixed for its forms. TASK-0170, v0.172. No change.
- **E128** — Fixed for its forms. TASK-0176, v0.178. No change.
- **E129** — Fixed, and no test reaches the fix. TASK-0176, v0.178. No change.
- **E130** — Fixed for its form. TASK-0177, v0.181. No change.
- **V76** — Fixed. TASK-0177, v0.181. No change.
- **V77** — Fixed for its forms. TASK-0177, v0.181. No change.
- **T130** — Fixed for its forms. TASK-0177, v0.181. No change.
- **T131** — Fixed for its forms. TASK-0177, v0.181. No change.
- **T132** — Fixed for its forms. TASK-0177, v0.181. No change.
- **E131** — Fixed for its forms. TASK-0182, v0.184. No change.
- **E132** — Fixed. TASK-0182, v0.184. No change.
- **E133** — Fixed. TASK-0182, v0.184. No change.
- **V78** — Fixed for its forms. TASK-0181, v0.183. No change.
- **V79** — Fixed. TASK-0181, v0.183. No change.
- **V80** — Fixed. TASK-0181, v0.183. No change.
- **V81** — Fixed. TASK-0181, v0.183. No change.
- **V82** — Fixed. TASK-0181, v0.183. No change.
- **V83** — Fixed. TASK-0181, v0.183. No change.
- **V84** — Fixed in part, and the pattern is wider. `3DEngine.App/FaceArm.cs` has no commit, and the new arm of "Face on
  face" (R38c) has the same host flow with no test (V246). **[Observed]** by reviewer C.
- **T133** — Fixed for its forms. TASK-0182, v0.184. No change.
- **T134** — Fixed for its forms. TASK-0182, v0.184. No change.
- **T135** — Fixed for its forms. TASK-0182, v0.184. No change.
- **E134** — Fixed for its forms. TASK-0190, v0.192. No change.
- **E135** — Fixed. TASK-0192, v0.195. No change.
- **E136** — Fixed. TASK-0192, v0.195. No change.
- **E137** — Fixed for its form. TASK-0192, v0.195. No change.
- **E138** — Fixed for its form. TASK-0192, v0.195. No change.
- **E139** — Fixed for its form. TASK-0192, v0.195. No change.
- **E140** — Fixed. TASK-0192, v0.195. No change.
- **E141** — Fixed. TASK-0192, v0.195. No change.
- **V85** — Fixed for its form on Windows. TASK-0191, v0.194. No change.
- **V86** — Fixed. TASK-0191, v0.194. No change.
- **V87** — Fixed. TASK-0191, v0.194. No change.
- **T136** — Fixed for its form on the side of the engine. TASK-0192, v0.195. No change.
- **T137** — Fixed for its six forms. TASK-0192, v0.195. No change.
- **T138** — Fixed for its forms. TASK-0192, v0.195. No change.
- **T139** — Fixed for its form. TASK-0192, v0.195. No change.
- **T140** — Fixed. TASK-0192, v0.195. No change.
- **E142** — Fixed. TASK-0197, v0.204. No change.
- **E143** — Fixed. TASK-0197, v0.204. No change.
- **E146** — Fixed. TASK-0197, v0.204. No change.
- **E147** — Fixed. TASK-0197, v0.204. No change.
- **E144** — Fixed. TASK-0197, v0.204. No change.
- **E145** — Fixed. TASK-0197, v0.204. No change.
- **E148** — Fixed. TASK-0197, v0.204. No change.
- **E149** — Fixed. TASK-0197, v0.204. No change.
- **E150** — Fixed. TASK-0197, v0.204. No change.
- **E151** — Fixed. TASK-0197, v0.204. No change.
- **V88** — Open for the desktop, and fixed for the phone. No project file, no props file and no check of `eng/repo-gates`
  changed in the range. **[Observed]** by reviewer C.
- **V89** — Fixed. TASK-0198, v0.206. No change.
- **V90** — Fixed. TASK-0198, v0.206. No change.
- **T141** — Fixed. TASK-0198, v0.206. No change.
- **T142** — Fixed. TASK-0198, v0.206. No change.
- **T143** — Open. No change: `Engine.Tests/Diagnostics` has no commit in the range. **[Observed]**
- **T144** — Fixed. TASK-0198, v0.206. No change.
- **E152** — Fixed. TASK-0224, v0.210. No change.
- **E153** — Fixed. TASK-0224, v0.210. No change.
- **E154** — Fixed. TASK-0224, v0.210. No change.
- **E155** — Fixed for its form. TASK-0224, v0.210. No change.
- **V91** — Fixed for its form. TASK-0225, v0.211. No change.
- **V92** — Fixed. TASK-0225, v0.211. No change.
- **V93** — Fixed. TASK-0225, v0.211. No change.
- **V94** — Fixed. TASK-0225, v0.211. No change.
- **V95** — Fixed as a text. TASK-0225, v0.211. No change.
- **V96** — Fixed. TASK-0232, v0.218. No change.
- **T145** — Fixed. TASK-0224, v0.210. No change.
- **T146** — Fixed. TASK-0224, v0.210. No change.
- **E156** — Fixed. TASK-0231, v0.217. No change.
- **E157** — Fixed. TASK-0231, v0.217. No change.
- **V97** — Fixed. TASK-0232, v0.218. No change.
- **V98** — Fixed. TASK-0232, v0.218. No change.
- **V99** — Fixed. TASK-0232, v0.218. No change.
- **V100** — Fixed. TASK-0232, v0.218. No change.
- **V101** — Fixed by the answer Q1 B. TASK-0232, v0.218. No change.
- **V102** — Fixed. TASK-0232, v0.218. No change.
- **V103** — Fixed. TASK-0232, v0.218. No change.
- **T147** — Fixed. TASK-0231, v0.217. No change.
- **T148** — Fixed for its forms. TASK-0231, v0.217. No change.
- **T149** — Fixed for its forms. TASK-0231, v0.217. No change.
- **T150** — Fixed. TASK-0231, v0.217. No change.
- **T151** — Fixed. TASK-0231, v0.217. No change.
- **E158** — Fixed. TASK-0242, v0.229: each reader of a document file gives `E-IO-LOAD-FAILED` for a path that is not valid.
- **E159** — Fixed. TASK-0242, v0.229: the host compares the unsaved folder with no case on Windows and macOS.
- **E160** — Fixed. TASK-0486 (P0.200), v0.469. The comment of `DatumReference` in `Engine.Contracts/Sketch/DatumRecord.cs` names the box, the cylinder, the cone and the extrude, and the sphere and the torus, which give a reason; it agrees with `DatumResolver.Form`. No test reads a comment. **[Observed]**
- **E161** — Fixed. TASK-0242, v0.229: the probe holds a circle, a cylinder, a move and a cut; run 42290937312 gave `1c56cbdd...30ba` on the four platforms.
- **E162** — Fixed. TASK-0241, v0.226: a save to a new name copies the lines into the new file and then deletes the old one.
- **E163** — Fixed. TASK-0242, v0.229: the bus refuses a null required field with `E-CMD-FIELD-MISSING`.
- **V104** — Fixed. TASK-0243, v0.228: a cancelled finger is a touch sample with the phase Cancel.
- **V105** — Fixed for its form. TASK-0243, v0.228 showed the cause (a new start of the activity, run 42289169473), and TASK-0247, v0.231 sets the hint of a new start; a new start during a session is V112.
- **V106** — Fixed. TASK-0243, v0.228: the line of the first frame comes after a submitted frame; no test, because the presenter needs a surface.
- **V107** — Fixed. TASK-0243, v0.228: the outline of the face follows the offset of a drag.
- **V108** — Fixed. TASK-0243, v0.228: only `CancelIntent.ByKey` goes back from the face.
- **V109** — Fixed. TASK-0243, v0.228: the entry of the face is kept by the geometry key of the body.
- **V110** — Fixed. TASK-0243, v0.228: the comments say that no run shows the order of the background.
- **V111** — Fixed. TASK-0243, v0.228: ADR-0075 names the files of its items 2 and 3.
- **T152** — Fixed. TASK-0242, v0.229: the comparison runs when the gate passed; run 42289169473 compared the three desktop hashes with the emulator job failed.
- **T153** — Fixed. TASK-0242, v0.229: the smoke test fails on a native crash of the program.
- **T154** — Fixed. TASK-0239, v0.224: the start is one notice, and the line "ended" is the text of the failure.
- **T155** — Fixed. TASK-0242, v0.229: the pin rule decodes escapes, and a property in an Update or a Remove is an offence.
- **T156** — Fixed. TASK-0242, v0.229: a Remove or an Update of a SupportedPlatform is an offence.
- **T157** — Fixed. TASK-0242, v0.229: a hash with no line of the probe fails with its reason.
- **T158** — Fixed. TASK-0239, v0.224 and TASK-0242, v0.229: each call of adb has a limit.
- **T159** — Fixed. The entry v0.225 names the seven runs; each later entry names its failed runs.
- **E164** — Fixed in part. No change: `DocumentSession.cs` changed for E266 and E6 (c) only. **[Observed]** by reviewer C.
- **E165** — Fixed. TASK-0251, v0.237. `Edges` gives each pair of names of an edge (`Engine.Core/Queries/GetFacesQueryHandler.cs:160`
  to `170`). The outline takes only an edge with a face of the name and a face of another name (`GetFacesQueryHandler.cs:131`).
  ADR-0077 item 6 (`docs/adr/0077-a-tap-near-an-edge-selects-the-edge.md:99` to `102`) decides it. The probe gives 6 edges
  on the z axis. Its test is weak (E169).
- **E166** — Fixed. TASK-0251, v0.237. `Engine.Contracts/Sketch/DatumRecord.cs:3` to `6` names `CreateCylinder`.
- **V112** — Fixed. TASK-0250, v0.235. `Window` is `IDisposable` and destroys its SDL window one time
  (`3DEngine.Vulkan/Window.cs:27-45`); `PhoneHost.Run` disposes it at the end of the session (`3DEngine.Android/PhoneHost.cs:56`);
  `WindowLifecycleTests.cs:13-30` holds it. TASK-0255 (v0.238) adds the turns for a new create during a session.
- **V113** — Fixed. TASK-0252, v0.240. `Forget` removes the kept entry of a body with a fault (`3DEngine.App/BodyActions.cs:273-278`).
- **V114** — Fixed for an open panel. TASK-0252, v0.240. A size constraint and `KeepAboveAnchors` hold it
  (`3DEngine.App/Ui/DesktopUi.Panel.cs:20`, `:30`, `:256-263`). A collapsed panel still covers Undo (V123).
- **V115** — Fixed. TASK-0252, v0.240. The unit comes before the name (`DesktopUi.Panel.cs:268-271`).
- **V116** — Fixed. TASK-0252, v0.240. While a list is open, each point belongs to the panel (`3DEngine.App/Ui/DesktopUi.cs:379-382`).
- **V117** — Fixed. TASK-0252, v0.240. The host asks for the edge before the pick (`BodyActions.cs:79-83`).
- **V118** — Fixed for the panel, the anchors and the status line. TASK-0252, v0.240. `Window.SafeInsets` reads
  `SDL_GetWindowSafeArea` (`Window.cs:203-213`), and `DesktopUi.Fixed.cs:29`, `:45` and `DesktopUi.Panel.cs:19` read the
  inset. The tool ring does not read it (V122).
- **T160** — Fixed. TASK-0251, v0.237. The correction of the entry v0.237 (`docs/CURRENT-STATE.md:7135` to `7145`) names 42280512471 the ninth failure and moves the later numbers by one. The API gives three failed runs after 42298165211: 42308415060, 42310351172 and 42313242154. The entries v0.237, v0.238 and v0.239 name each of them.
- **T161** — Fixed. TASK-0251, v0.237. `DependencyDirectionGateTests.cs:1522` refuses `*` and `?` in the `Update` and the `Remove` of a package item. The comparison with the evaluated version stays open, as the entry v0.237 says (line `7131`).
- **T162** — Fixed for its forms. TASK-0251, v0.237. `DependencyDirectionGateTests.cs:639`, `643`, `656` to `658` and `667`, and the new step `eng/android/check-platforms.js` (`.github/workflows/ci.yml:251` to `252`). Two new silences pass each gate (T165). Three projects of the phone do not need a silence (T166).
- **T163** — Fixed. TASK-0251, v0.237. `eng/android/native-crash.ere` holds three patterns, `eng/android/smoke-emulator.sh:127` gives them to `grep -E -f`, and line `76` reads the log again after 5 seconds. My `grep -E -f` probe matched the line of libc with `(eedengine.phone)` and the line `Cmdline:`, and did not match the line of `com.android.systemui`.
- **T164** — Fixed for its forms. TASK-0251, v0.237. The affects fields of ADR-0076 (`docs/adr/0076-the-cylinder.md:11` to `23`) and ADR-0077 (`docs/adr/0077-a-tap-near-an-edge-selects-the-edge.md:11` to `20`) name the eight files. No gate compares an affects field with the commit of its task, and the defect came back in ADR-0082 and ADR-0083 (T167).
- **E167** — Fixed. TASK-0262, v0.245. `DocumentFile.Check` takes an `IAssetSource` and gives it to the scratch session (`Engine.Core/Persistence/DocumentFile.cs:91`, `:96`). `DesktopDocument` keeps the store (`3DEngine/DesktopDocument.cs:24-29`) and passes it to the check (`DesktopDocument.cs:97`). `DesktopSession.Open` gives the store of the desktop (`3DEngine/DesktopSession.cs:48-49`). The test `The_Check_Of_An_Open_Reads_The_Asset_Of_An_Import_From_The_Store` holds the probe of review 28 (`3DEngine.ImageTests/DesktopDocumentTests.cs:135-161`).
- **E168** — Fixed. TASK-0263, v0.250. `MoveTo` keeps the results of the cut and the delete, and it throws an
  `IOException` that names the new file when both fail (`Engine.Core/Persistence/DocumentJournal.cs:178` to `186`,
  `:201` to `227`). `DocumentSession.SaveAs` gives that message in `E-IO-SAVE-FAILED` (`Engine.Core/DocumentSession.cs:108` and `:116`
  to `118`). ADR-0015 item 9 agrees (`docs/adr/0015-command-log-persistence.md:105` to `106`). The test
  `A_Failed_Copy_Whose_Cut_And_Delete_Fail_Names_The_New_File_In_The_Error` (`Engine.Tests/Persistence/DocumentFileTests.cs:796`)
  holds the form.
- **E169** — Fixed. TASK-0263, v0.250. The test of an edge of four faces requires six edges on the axis and six
  different pairs of the four names (`Engine.Tests/Features/GetFacesTests.cs:293` to `298`). An injected list of two axis
  edges passed the old assert and failed the new one (entry v0.250).
- **E170** — Fixed for its three forms, and the fix has a regression. TASK-0263, v0.250. Probe `reader`: a cut binary
  file with a "solid" header gives `E-STL-TRUNCATED` (form 23), a name "facet" or "old endsolid copy" reads (form 17 and
  the test at `Engine.Tests/Import/StlImportTests.cs:100`), and a byte order mark reads (form 12). The new rule "the name
  is the rest of the line" refuses a one-line file with a line end, and it silently drops a facet that is on the line of
  `solid` (E173).
- **E171** — Fixed. TASK-0263, v0.250. `apply` and `query` read `--kind` and `--folder` in any order before the first
  `--param` (`Engine.Cli/Cli.cs:473` to `501`), `export` reads `--folder` after its three words (`Cli.cs:198` to `207`),
  and `BuildSession` opens that store (`Cli.cs:521`). The usage says so (`Engine.Cli/Usage.cs:14` to `29`). Probe `cli`:
  `asset put --folder` and then `apply ImportStl --kind part --folder` gave `Applied`; a second `--folder` gave the usage
  error "'--folder' comes one time only"; `export stl a.3de b.stl --folder` with no path gave exit 2.
- **V119** — Fixed. TASK-0264, v0.251. `OpenPad` clears `_pendingValue` (`3DEngine.App/Ui/DesktopUi.Pad.cs:43-50`). `Use` sets it after the open (`DesktopUi.Values.cs:87-89`), and `OpenDistancePad` sets it after the open (`DesktopUi.Pad.cs:58-62`). Test `The_Pad_Of_Another_Tool_Ends_The_Pending_Chip` (`3DEngine.ImageTests/EdgeValueTests.cs`, added by TASK-0264).
- **V120** — Fixed. TASK-0264, v0.251. The ring skips a release on a chip of the last frame and on a row (`DesktopUi.Ring.cs:386`); R20a (TASK-0341) kept the check and added that the press and the release are on the target of one segment. The chip skips a release on a row (`DesktopUi.Values.cs:55-58`). Test `A_Tap_On_A_Chip_Over_A_Segment_Gives_The_Chip_Only` (`ToolRingTests.cs`). Note: the ring reads the chips of the last frame (`Ring` runs before `Values`, `DesktopUi.cs:548-550`), so a chip that moves in this frame is one frame late. I found no case where this gives two tools.
- **V121** — Fixed. TASK-0264, v0.251. The portrait segment is `min(0.42, (π/2 − (n−1)·0.04)/n)` (`DesktopUi.Ring.cs:97`). Theory `Each_Segment_Of_A_Portrait_Ring_Is_Between_The_Left_And_The_Top` (`ToolRingTests.cs`).
- **V122** — Fixed. TASK-0264, v0.251. `Layout` takes the inset (`DesktopUi.Ring.cs:92`, `:101`), and `Ring` passes `_inset` (`DesktopUi.Ring.cs:357`). Test `The_Portrait_Ring_Is_Inside_The_Safe_Area` (`ToolRingTests.cs`). No device ran it.
- **V123** — Fixed. TASK-0264, v0.251. `KeepAboveAnchors` runs after `Begin` for each state (`DesktopUi.Panel.cs:28-32`). The left clamp is `16 + _inset.X` (`DesktopUi.Panel.cs:264`). The comment is next to the clamp and agrees with it (`DesktopUi.Panel.cs:256-258`). Test `A_Collapsed_Panel_That_The_Person_Drags_Does_Not_Cover_Undo` (`FixedControlsTests.cs`).
- **V124** — Fixed. TASK-0528 (R46), v0.512, ADR-0219 item 1: after a lost surface the next engine starts when the window has
  a surface and no background event is open, with no foreground event of SDL. Run 47714998998 of `d16065b9` drew document 1 on the
  emulator after the picker and after the Home key, and the injection of the old wait (run 47706943608) failed. **[Observed]**
- **T165** — Fixed. TASK-0263, v0.250. `Engine.Tests/Governance/DependencyDirectionGateTests.cs:666` to `669` refuse a
  `#pragma warning disable` with no code (the regex at line `689`). Lines `680` to `682` refuse each
  `dotnet_analyzer_diagnostic.` line in each `.editorconfig` and `.globalconfig` (the walk at lines `700` to `717`).
  `eng/android/check-platforms.js:33` to `42` and `66` to `78` build a probe call in each of the 7 projects and require
  `error CA1416` at the probe. Injection: the two forms of the review again, `Engine.Core/Rev29PragmaProbe.cs` with a
  blanket pragma and `Engine.Kernel/.editorconfig` with `dotnet_analyzer_diagnostic.category-Interoperability.severity =
  none`. The gate failed with both offences. The step failed with "Engine.Kernel: the build with CheckPlatformsProbe.cs
  gave no error CA1416", exit 1. A third form of the [Inferred] list, `AnalysisModeInteroperability` = `None`, also fails
  the step (exit 1). The form "a `SuppressMessage` over two lines" of the same [Inferred] list still escapes (T169).
- **T166** — Fixed for the three projects that it names. TASK-0263, v0.250. `3DEngine.App/3DEngine.App.csproj:15`,
  `3DEngine.Core/3DEngine.Core.csproj:10` and `3DEngine.Vulkan/3DEngine.Vulkan.csproj:16` set `TreatWarningsAsErrors`.
  The gate requires it (`DependencyDirectionGateTests.cs:647` to `651`), and the step reads the evaluated property
  (`check-platforms.js:48`, `63` to `64`). Control: on the clean tree the step gives "the probe gives the error CA1416" for
  each of the 7 projects, exit 0. `3DEngine.Android`, which T166 also measured as `false`, still gives a warning only, and
  the question is in no register entry (T168). The text rule of the gate misses four project forms that only the step
  refuses (T170).
- **T167** — Fixed. TASK-0263, v0.250. The affects field of ADR-0083 (`docs/adr/0083-the-mesh-body-and-the-stl-import.md:12`
  to `52`) names the eight files of T167, and ADR-0082 names `DesktopUi.Pad.cs` (`docs/adr/0082-...md:19`).
  `docs/diagnostics.md:78` names the handlers, not `DatumResolver`. The new gate `AffectsCitationGateTests` holds the
  rule. My Node.js mirror of the gate gives 27 offences at `31c3204` (the parent of the fix; 26 for ADR-0083 and 1 for
  ADR-0082, as the entry v0.250 says) and 0 at HEAD. Injection: `3DEngine.Core/Rev29CiteControl.cs` with
  `// ADR-0084 item 1` failed the gate, with that file as the only offence. The gate has holes of other forms (T171).
- **E172** — Fixed. TASK-0269, v0.254. `3DEngine.App/PhoneLifecycle.cs`, `AfterWait`, reads the turn at each return of the
  wait, and `3DEngine.ImageTests/PhoneLifecycleTests.cs` holds its eight cases. An agent read the wait loop of
  `PhoneHost.cs` again and found no fault.
- **E173** — Fixed for its forms. TASK-0269 (v0.254) and TASK-0274 (v0.257): the seven forms of v0.243 and the four forms
  of v0.250 in `Engine.Tests/Import/StlImportTests.cs` give their earlier results. A probe of this review found other
  forms: E180, E181 and E182.
- **E174** — Fixed. TASK-0269, v0.254, and TASK-0274, v0.257. `docs/demo-stl-test-sheet.md` says that the view, the
  selection and the line "Size" start again after the background, and how the size comes back.
- **E175** — Fixed for its form. TASK-0272, v0.259. A lost surface in the frame that took a chosen STL gives the new part
  (`PhoneHost.cs:198`). The new path has a risk that no run examined (E184).
- **E176** — Fixed. TASK-0272, v0.259. The host of a session comes after the checks of the turn and of the window, so each
  way out disposes it. An agent read each way out and found no fault.
- **E177** — Fixed. TASK-0272, v0.259. `eng/android/check-apk.sh` fails when the APK holds no manifest or when node
  cannot read it (exit code 2).
- **E178** — Fixed. TASK-0272, v0.259. `StlImportTests` holds a text file whose name is not UTF-8 and a cut binary file
  of fewer than 84 bytes.
- **E179** — Fixed for its form. TASK-0272, v0.259. Each new window starts with no open dialog
  (`3DEngine.Vulkan/Window.FileDialog.cs`, `ResetDialog`). A late callback of an earlier window is a new form (V139).
- **V125** — Fixed. TASK-0270, v0.255. A request of a new part takes the slot of an open
  (`3DEngine/DesktopDocument.cs`, `RequestNew`), and four tests of `StlOpenTests` hold the orders and the race.
- **V126** — Fixed. TASK-0270, v0.255. An accepted open ends the home screen. Its test raced with
  `DesktopSessionTests` on the runners; TASK-0278 (v0.262) runs the two classes in one collection.
- **V127** — Fixed. TASK-0271, v0.258. A failed open from the home screen shows its message. The engine needs a window, so
  no test holds it.
- **V128** — Fixed. TASK-0271, v0.258. Each chip under the rows has its own place; an agent broke the push of the chips,
  and `BodyRowsTests` failed.
- **V129** — Fixed. TASK-0271, v0.258. The state of a hidden body drops the kind first; `BodyRowsTests` holds it.
- **V130** — Fixed. TASK-0271, v0.258. The home screen takes the taps and the keys, and the ring offers no Move for a mesh
  body (`StlOpenTests`, `ToolRingTests`).
- **V131** — Fixed. TASK-0271, v0.258. A file dialog that fails gives a message. No test holds it.
- **V132** — Fixed. TASK-0271, v0.258. `HomeImageTests` checks "Open file", "New part" and the recent files.
- **V133** — Fixed. TASK-0271, v0.258. The three comments are true. Other false comments are a new finding (V138).
- **T168** — Fixed for its form. TASK-0272, v0.259. `3DEngine.Android/3DEngine.Android.csproj` makes CA1416 an error, and
  `eng/android/check-platforms.js` reads the property. A `NoWarn` in the host passes the step (T174).
- **T169** — Fixed. TASK-0272, v0.259. Each line of the code of the phone that names CA1416 is an offence of
  `DependencyDirectionGateTests`.
- **T170** — Fixed. TASK-0272, v0.259. The gate refuses each form of `TreatWarningsAsErrors` that T170 named.
- **T171** — Fixed. TASK-0272, v0.259. The affects gate reads the shaders and the PowerShell files; an agent put
  `// ADR-0083 item 9` into a `.vert` file, and the gate failed. A citation of an absent ADR is an offence.
- **T172** — Fixed. The entry v0.253 corrected the count of the ledger; the earlier review stays as it is.
- **T173** — Fixed. TASK-0272, v0.259. The list "Shipped" of the roadmap is in the order of the ledger, and each close of
  v0.260 to v0.263 added its line at the end.
- **E180** — Fixed. TASK-0280, v0.265. `StlReader.Read` gives the result of the first of the rules of v0.243, of HEAD and of
  v0.250 that accepts a file; the forms with a zero byte are in `Engine.Tests/Import/StlImportTests.cs`.
- **E181** — Fixed. TASK-0280, v0.265. The names that only v0.250 read get their result again (the same test file).
- **E182** — Closed. The owner confirmed answer A on 2026-11-08 (the form after v0.297); TASK-0280 holds its code.
- **E183** — Fixed. TASK-0281, v0.266. The limit of a chosen STL is the limit of the store, and the read stops at it.
- **E184** — Fixed. TASK-0281, v0.266. A lost surface waits for the foreground (`PhoneLifecycle.AfterLostSurface`).
- **E185** — Fixed. TASK-0282, v0.267. The verb `asset` refuses a blank folder.
- **V134** — Fixed for its forms. TASK-0280 (v0.265) and TASK-0284 (v0.269, two leads of Codex: the windows after the ring,
  and a window of the sketch at the left).
- **V135** — Fixed. TASK-0281, v0.266. A release over a window is the tap of the window only.
- **V136** — Fixed. TASK-0281, v0.266. The portrait ring stays above the anchors.
- **V137** — Fixed. TASK-0282, v0.267. A test holds the close of the second ring by a new selection.
- **V138** — Fixed. TASK-0282, v0.267. The three comments say what the code does.
- **V139** — Fixed. TASK-0282, v0.267. `FileDialogState` gives each dialog its own number and filter. Its test raced with
  `WindowLifecycleTests`; TASK-0292 puts the two classes in one collection.
- **T174** — Fixed for its forms. TASK-0281 (v0.266) and TASK-0285 (v0.270, a lead of Codex: the switches of the analyzers,
  and the probe build in the host that TASK-0281 named and did not add).
- **E186** — Fixed. TASK-0295, v0.279. `CreateSolid` refuses a mesh whose volume is not positive; tests of the volume of
  the cone and of the refusal of reversed triangles (`Engine.Tests/Commands/CreateConeCommandTests.cs`).
- **E187** — Fixed. TASK-0296, v0.280. The comment of `KernelSolid.Closed` is above `Closed`.
- **E188** — Fixed. TASK-0296, v0.280, and TASK-0289, v0.282: the messages of `DatumResolver` and the header of
  `KernelProjection` name each creator of a body.
- **E189** — Fixed. TASK-0296, v0.280. The reader names its second rule "the rule of v0.257 and later".
- **E190** — Fixed. TASK-0295, v0.279. The client gives `E-ASSET-TOO-LARGE` before the read and at a stopped read.
- **E191** — Fixed. TASK-0296, v0.280. `CreatePerFrame` frees the objects of the earlier images before it throws again.
- **E192** — Fixed. TASK-0296, v0.280. `Dispose` ignores the result of the wait of a lost device and destroys each object.
- **V140** — Fixed. TASK-0296, v0.280. While the second ring is open, the window of the sketch holds the tools and Finish.
- **V141** — Fixed in part. No change: `3DEngine.Android/MainActivity.cs` has no commit in the range, and `PhoneHost.cs`
  changed for the scale of the display of R47 only. **[Observed]** by reviewer C.
- **T175** — Fixed. TASK-0296, v0.280. The gate of the phone host refuses a mode or a level of the analysis and needs its
  `WarningsAsErrors`.
- **T176** — Fixed. TASK-0296, v0.280. Each place of a tool is on the display, and the window of the sketch is at most as
  wide as the display less its margins.
- **E193** — Fixed. TASK-0302, v0.287. A command that makes a sketch item refuses an identifier that an item of the sketch
  already holds.
- **E194** — Fixed. TASK-0302, v0.287. The backend refuses a volume below zero only, so a very small solid of an earlier
  document opens again.
- **E195** — Fixed. TASK-0303, v0.288. The filter gives NaN for a value whose double is not normal, so the exact sign
  decides; ADR-0089 item 6 says so.
- **E196** — Fixed. TASK-0303, v0.288. A comment of `GetFacesQueryHandler` says that its cache belongs to the registry of
  one document session, and why.
- **T177** — Fixed. TASK-0302, v0.287. A gate refuses the markers of a conflict of git in a tracked text file.
- **V142** — Fixed. TASK-0302, v0.287. The main panel is at most as wide as the display less its margins.
- **T178** — Fixed. TASK-0303, v0.288. The gate of the host reads each `WarningsAsErrors` and the last one of the host.
- **V143** — Open. No change: `3DEngine.Android/MainActivity.cs` has no commit in the range. **[Observed]**
- **V144** — Open in part, and wider. No change: `MainActivity.cs` has no commit, and `PhoneHost.cs` changed for the scale of
  the display only. **[Observed]** by reviewer C.
- **V145** — Fixed. TASK-0303, v0.288. `SceneRenderer.Dispose` goes on when the wait of a lost device fails.
- **T179** — Fixed. TASK-0303, v0.288. The comment of the test of V141 says that it holds the text of the rule.
- **V146** — Fixed. TASK-0310, v0.294. The status line leaves Frame and Home free on each display.
- **V147** — Fixed. TASK-0311, v0.296. The dimension lines take the up axis of the camera.
- **V148** — Fixed. TASK-0308, v0.295. A landscape ring of a sketch draws the icons of Select, Circle and Finish.
- **V149** — Fixed. TASK-0311, v0.296. The top bar cuts the name to the room left of the rows; since TASK-0313 left of the
  command line.
- **V150** — Fixed. TASK-0311, v0.296. The comment of the panel says that the person does not move it.
- **V151** — Fixed. TASK-0311, v0.296. The comments of the camera, the yaw and the pitch name the up axis of each frame.
- **V152** — Fixed. TASK-0324, v0.307. The window of the live sketches is at the right, under the command line, in each frame.
  V159 is a side effect of that place.
- **V153** — Fixed. TASK-0324, v0.307. Each command of a cut has the text of its row and its own identifier.
- **V154** — Fixed. TASK-0324, v0.307. The window of the images starts under the top bar.
- **V155** — Fixed. TASK-0324, v0.307. Only the save that the question opened runs or drops the waiting change.
- **V156** — Fixed. TASK-0324, v0.307. The top bar takes the width of the command line on a landscape display only.
- **V157** — Fixed. TASK-0324, v0.307. The request of the focus stops where the field does not show.
- **E197** — Fixed. TASK-0324, v0.307. A step of the desktop surface puts a file that a request gave the session into the
  recent projects.
- **V158** — Closed by the answer Q5 C of the owner (2026-11-10, TASK-0331): commands turn the shelf. K8 (TASK-0335, v0.318) gives
  the command `Rotate`, and R-0057 is closed. The shelf of the owner is not turned yet; it is the file of the owner.
- **V159** — Fixed. TASK-0330, v0.313 (ADR-0107). With no ring of a body, the arc is in the room right of the panel, and the
  window of the live sketches does not show while a proposal waits. `ResponsiveLayoutTests` (R19) also holds Accept out of
  each panel at 13 sizes.
- **V160** — Fixed. TASK-0331, v0.315. The ring skips the targets of a proposal of the last frame
  (`DesktopUi.Ring.cs:246-247`). A probe with an active sketch at 1440 by 900, 1280 by 720 and 1024 by 640 gave only the
  action of the proposal for each tap.
- **E198** — Fixed. TASK-0331, v0.315. The post refuses a repeated `commandId` (`ProposalsEndpoint.cs:71-81`), and the accept
  stops with `E-API-PROPOSAL-COMMAND-KNOWN` on a cached result (`Proposals.cs:112-122`).
- **V161** — Fixed. TASK-0331, v0.315. No read with no selection, and the read runs on the thread pool
  (`HistorySteps.cs:115-142`).
- **V162** — Fixed. TASK-0331, v0.315. The sheet ends above the ring when it fits there; else it covers the ring, as ADR-0111
  item 4 permits.
- **E199** — Fixed. TASK-0331, v0.315. The text of the refusal names the state of the proposal.
- **V163** — Fixed for its forms. TASK-0331, v0.315. The window holds each listed action and intent while an accept runs.
  V165 holds a new form: the tap of the path line, which came later with R17a.
- **T180** — Fixed. TASK-0331, v0.315. The gate names the vision library with no version.
- **E200** — Fixed. TASK-0338, v0.320. `KernelProjection.ExactFrame` and `ExtrudeFace` (`Engine.Core/Features/KernelProjection.cs`)
  build the frame of a datum on a face in rationals, with the steps of the solid: the carrier frame of the face, each
  Translate, each Rotate through the nine numbers of the kernel, and the turned flip. The theories
  `A_Pocket_From_A_Datum_On_A_Moved_Or_Turned_Face_Opens_It` (each probe of the last review) and
  `A_Pocket_On_The_End_And_On_A_Side_Of_A_Post_Opens_Each_Face` run in the pipeline. **[Observed]**
- **V164** — Fixed. TASK-0339, v0.324. `ProposedValues` names only a distance or a radius as a length; an angle shows in
  degrees, and another kind keeps the line of its command. Test: `PendingChipTests`
  (`The_Line_Shows_An_Angle_In_Degrees_And_Names_No_Other_Kind_As_A_Length`). The angle is presentation in the client, so
  rule 1 of the determinism rules does not apply. **[Observed]**
- **E201** — Fixed. TASK-0339, v0.324. `Rotation.FromQuaternion` refuses a sum of squares under 2^-969, and the command
  gives E-GEOM-QUATERNION-TOO-SMALL. A probe of 2,000,000 random quaternions with parts from 2^-484 to 2^-620 accepted 17,368,
  and for each of them |RᵀR − I| was at most 7.8e-16, so no accepted turn scales a body. ADR-0114 item 5 records that an old log with
  such a turn now fails at replay. **[Observed]**
- **V165** — Fixed. TASK-0339, v0.324. `AcceptHold.Holds` frees `PathAction`, `FocusAction` and `EndFocusAction`. Test:
  `The_Path_Line_And_The_Focus_Are_Free_During_An_Accept`. **[Observed]**
- **T181** — Fixed. TASK-0339, v0.324. The host calls `AcceptHold.Held` and `AcceptHold.Pass`, which a test reads
  (`The_Host_Holds_Only_While_An_Accept_Runs`); `ResponsiveLayoutTests` checks each pair of windows, the sheet excepted. The
  armed tap on a face still reads a local flag in the host, with the same decision as before. **[Observed]**
- **V166** — Fixed. TASK-0345, v0.332. `EdgeLines.Feature` skips a triangle whose normal is zero (`EdgeLines.cs:60`). Test
  `A_Triangle_Of_Zero_Area_Across_A_T_Vertex_Adds_No_Edge` (`BodyEdgesImageTests.cs`). A sliver whose normal is very small
  but not zero still adds its edge. A T-vertex inside a closed flat face still gives false lines: V171. **[Observed]**
- **V167** — Fixed. TASK-0345, v0.332, ADR-0121. A mesh of more than 100 000 triangles (`EdgeLines.MostTrianglesAtUpload`)
  goes to the GPU with no lines, and the search runs on the thread pool; a rebuild or a removal drops the search of the old
  mesh. Tests `A_Mesh_Above_The_Count_Of_The_Upload_Finds_Its_Edges_On_The_Thread_Pool` and
  `A_Rebuild_Drops_The_Search_Of_The_Old_Mesh`. No test runs a real mesh of 100 000 triangles or more. **[Observed]**
- **V168** — Fixed. TASK-0350, v0.335, ADR-0123. The sketch that made a body is found along the first input of each step
  of the chain, and the history gives that step after the six newest when it is not one of them (`HistoryStep.MadeFrom`).
  Tests in `HistoryArcTests`: a plate cut two and three times, and the sketch of the cut body, not of the tool. **[Observed]**
- **V169** — Fixed. TASK-0350, v0.335. The ring skips a release anywhere on the rows. Two tests in `RingTapTests`, at 640
  by 360 and 1024 by 576. **[Observed]**
- **V170** — Fixed. TASK-0350, v0.335. The red state of a failed step and the plate of a wide label go through
  `GetColorU32`, so they fade. Test in `RingTapTests`. **[Observed]**
- **V171** — Fixed. TASK-0350, v0.335. A sliver joins its two short edges to the triangle across its long edge, when each
  of the three has one triangle. Two tests in `BodyEdgesImageTests`: a flat face and a crease. **[Observed]**
- **V172** — Fixed. TASK-0348, v0.334. ADR-0119 gives the span of four segments as 1.80 radians, as `RingSpan` does.
  **[Observed]**
- **V173** — Fixed. TASK-0356, v0.342, ADR-0129 item 2. The covers of the plates hold the panels and the fixed rectangles of
  the last frame. Test `DimensionLabelsTests.No_Plate_Is_Under_The_Window_Of_The_Live_Sketches`. V179 holds a second form:
  the arc of a proposal on a landscape display is no window. **[Observed]**
- **V174** — Fixed. TASK-0356, v0.342, ADR-0129 item 1. When the rows of the list of the hidden bodies do not fit, "Show
  all" comes first, then the bodies that fit, then "N more". Theory in `HiddenBodiesTests`. **[Observed]**
- **V175** — Fixed for its forms. TASK-0356, v0.342, ADR-0129 item 4. A chain of collinear sides of one triangle each from end
  to end joins a side of one triangle; the area of a sliver is zero within 1e-9 of the square of its longest side. The agent
  of this review found T-vertices on both sides of a crack at different places ("a zipper") still give lines inside a flat
  face, as before the fix; ADR-0129 does not claim that form, and no probe showed that the backend gives it. A grid of
  960 000 triangles with T-vertices took 925 ms. **[Observed]**
- **V176** — Fixed. TASK-0356, v0.342, ADR-0129 item 2. Test `DimensionLabelsTests.A_Label_That_No_Move_Frees_Stays_At_Its_Place`.
  **[Observed]**
- **V177** — Fixed. TASK-0356, v0.342, ADR-0129 item 3. The window expects the text of a step for the identifier of its
  command. The agent of this review gave a second form, a value edit of the window that clears the texts of a running
  accept; the host holds each value edit while an accept runs (`AcceptHold.Held`), so it does not occur, as the review of
  2026-11-14 found for the first form. **[Observed]**
- **V178** — Fixed. TASK-0362, v0.348. The host gives the count of the log at the end of an accept, and the line shows "Undo"
  only while the count of the status is that count. Theory `ProposalWindowTests.A_Step_After_An_Accept_Takes_Undo_Away`. V182
  holds a later form: the host reads the count in the frame after the accept. **[Observed]**
- **V179** — Fixed. TASK-0362, v0.348. The arc of a landscape display keeps the boxes of its circles, its words, its caption,
  the plate of its lines and "AGENT IS WAITING", and the plates of the next frame take them as covers. Test
  `DimensionLabelsTests.No_Plate_Is_Under_The_Arc_Of_A_Proposal`. **[Observed]**
- **V180** — Fixed. TASK-0362, v0.348. The mix test checks Reject and Accept at each size. **[Observed]**
- **V181** — Fixed. TASK-0367, v0.353, ADR-0136 item 3. The whole caption under the arc wraps at its spaces into lines that fit
  the chord. Theory `ProposalCaptionTests.A_Caption_Longer_Than_The_Chord_Shows_Whole_Under_The_Arc`. **[Observed]**
- **V182** — Fixed. TASK-0367, v0.353. The step texts keep the count of the log after each applied command, and the line takes
  the count after the last command of the proposal. Test
  `FixedStatusTests.The_Count_After_A_Proposal_Is_The_Count_At_Its_Last_Command`. **[Observed]**
- **V183** — Fixed. TASK-0367, v0.353. The left limit tests the edge of the plate farther from the centre. Theory
  `ProposalPlaceTests.A_Block_That_Moves_Left_Stays_Inside_The_Inner_Circle`. **[Observed]**
- **V184** — Fixed for its forms. TASK-0367, v0.353, ADR-0136 item 1. Accept and its word lie on no tool at 1440 by 900. V186
  holds two later forms: Reject is not tested, and on a small landscape display no angle frees Accept. **[Observed]**
- **V185** — Fixed. TASK-0373, v0.357, ADR-0139 item 1. `SketchCamera.Face` calls `Camera.LeaveFlat` first. Test in
  `FlatViewTests`. **[Observed]**
- **V186** — Fixed. TASK-0373, v0.357, ADR-0139 item 2. Reject searches its angle, and a tool under an end of the arc or its
  word hides while the proposal waits. Theory in `ProposalArcTests` at five landscape sizes. **[Observed]**
- **V187** — Fixed. TASK-0373, v0.357. The test of V160 runs at 640 by 360 with its control. **[Observed]**
- **V188** — Fixed. TASK-0374, v0.359, ADR-0141 item 1. A flat view has a scale of its own. Test
  `FlatViewTests.A_Zoom_In_A_Flat_View_Keeps_The_Eye_Out_Of_The_Box`. **[Observed]**
- **V189** — Fixed. TASK-0374, v0.359, ADR-0141 item 2. The far plane of a flat view is behind the box. Test
  `FlatViewTests.The_Far_Plane_Of_A_Flat_View_Is_Behind_The_Box`. **[Observed]**
- **V190** — Fixed. TASK-0374, v0.359, ADR-0141 item 3. The floor of the rows is the middle of the display while a proposal
  waits on a portrait display. Theory `ProposalPortraitTests.In_The_First_Frame_Of_A_Proposal_The_Rows_Are_Under_The_Sheet`.
  **[Observed]**
- **E202** — Fixed. TASK-0379, v0.364. Each end of an outline goes to its exact place along the axis. Test
  `ViewPlaceTests.The_Outline_Of_A_Hole_Goes_From_Face_To_Face`. **[Observed]**
- **E203** — Fixed. TASK-0379, v0.364. The end of a piece comes from its exact place along the axis, and a line of no length
  or with a value that is not finite keeps the facets. Theory
  `ViewPlaceTests.A_Cylinder_Turned_By_180_Degrees_Is_One_Circle_From_The_Top` at the origin and moved. **[Observed]**
- **V191** — Fixed. TASK-0379, v0.364. The free part leaves a tall window at the right edge. Theory
  `FrameFreePartWindowTests.The_Free_Part_Leaves_The_Window_Of_The_Live_Sketches`. **[Observed]**
- **E204** — Fixed. TASK-0379, v0.364 (it moved from TASK-0380). An edge at one place along the axis gets the circle of the
  side there. Tests `ViewPlaceTests.A_Cut_Cone_From_The_Top_Shows_The_Circle_Of_Its_Cut` and
  `ViewPlaceTests.The_Outline_Of_A_Cut_Cone_Ends_At_The_Cut`. **[Observed]**
- **T182** — Fixed. TASK-0380, v0.366. The test of the circles of a Document asserts the ends of its hidden lines.
  **[Observed]**
- **E205** — Fixed. TASK-0380, v0.366. An ellipse with a minor half axis near zero is an end across the view. Test
  `ViewPlaceTests.A_Cylinder_That_Two_Turns_Laid_On_Its_Side_Shows_Each_End_As_One_Line`. **[Observed]**
- **E206** — Fixed. TASK-0391, v0.376, ADR-0154. One elimination of J·Jᵀ takes J·g of each line as one more column, and
  `GetSketch` takes the status and the fixed lengths from it. Test
  `FixedLengthsTests.The_Status_And_The_Fixed_Lengths_Of_A_Stair_Of_100_Lines_Take_Less_Than_One_Second`. **[Observed]**
- **E207** — Fixed. TASK-0392, v0.378, ADR-0156 item 1. `NormaliseRows` divides each row of J by its length before the
  elimination of the status and of the analysis. Theory `FixedLengthsTests.The_Freedom_And_The_Fixed_Lengths_Do_Not_Depend_On_The_Size`.
  **[Observed]**
- **E208** — Fixed. TASK-0392, v0.378, and P10.2 (TASK-0393, v0.377). The history of ADR-0142 records that R22 read no line
  of K9, and `Engine.Core/Drawing/SheetLayout.cs` line 50 reads `ViewEdges.Of` for each view of a sheet. **[Observed]**
- **E209** — Fixed. TASK-0391, v0.376. `ProductWith` is no longer in `SketchSolver.cs`, so the comment of J·Jᵀ is above its
  one method. **[Observed]**
- **E210** — Fixed. TASK-0391, v0.376. `GetSketchQueryHandler.cs` has no pattern `is var`. **[Observed]**
- **V192** — Fixed. TASK-0392, v0.378. One helper of `3DEngine.App/EdgeValues.cs` gives the ends of an edge: the two points of
  its segments that are farthest apart. Test `FlatViewValuesTests.The_Ends_Of_An_Edge_In_Two_Parts_Are_Its_Farthest_Points`.
  **[Observed]**
- **V193** — Fixed. TASK-0392, v0.378. `3DEngine.Vulkan/SdlInput.cs` keeps the keys of each modifier that are down, and the
  flag holds while one of them is down. Theory `SdlInputTests.A_Modifier_Stays_While_One_Of_Its_Keys_Is_Down`. **[Observed]**
- **E211** — Fixed. TASK-0400, v0.388, ADR-0164 item 1. A frame of any length gives the circles and the ellipses of the design.
  Theory `SheetViewTests.A_View_Of_Any_Length_Gives_The_Curves_Of_The_Design`. **[Observed]**
- **E212** — Fixed. TASK-0400, v0.388, ADR-0164 item 1. The length of a frame never squares a double. The same theory, with the
  frames of 1e-200, 1e200 and an eye of 3e200. **[Observed]**
- **E213** — Fixed. TASK-0400, v0.388, ADR-0164 item 5. The back-substitution of several right sides takes the entries that are
  not zero. Test `FixedLengthsTests.The_Fixed_Lengths_Of_A_Stair_Of_600_Lines_Take_A_Time_Near_The_Status`. **[Observed]**
- **E214** — Closed by a decision. TASK-0400, v0.388: ADR-0164 item 6 and ADR-0156 item 1 record the limit of a constraint that
  joins sizes in a ratio above about 1e5; the code does not change. **[Observed]**
- **E215** — Fixed. TASK-0400, v0.388, ADR-0164 item 2. A number that is not finite is 0 in the SVG and the DXF file. Tests
  `DxfExportTests.A_Text_And_A_Number_Are_Ascii` and `SvgExportTests.A_Name_With_A_Character_That_Xml_Does_Not_Permit_Gives_Xml`.
  **[Observed]**
- **E216** — Fixed. TASK-0400, v0.388, ADR-0164 item 3. The DXF chain of an ellipse has a stop at each quarter turn. Test
  `DxfExportTests.An_Almost_Closed_Arc_Of_An_Ellipse_Goes_Around_The_Centre`. **[Observed]**
- **E217** — Fixed. TASK-0400, v0.388, ADR-0164 item 4. A character that XML does not permit is U+FFFD in the SVG file. Test
  `SvgExportTests.A_Name_With_A_Character_That_Xml_Does_Not_Permit_Gives_Xml`. **[Observed]**
- **E218** — Fixed. TASK-0410, v0.399. `ViewEdges.Whole` (`Engine.Core/Drawing/ViewEdges.cs` line 898) gives a cross when the arcs of a circle, visible and hidden, close the turn. Test `SheetViewTests.A_Hole_That_A_Body_Covers_In_Part_Keeps_Its_Cross`. **[Observed]**
- **E219** — Fixed. TASK-0410, v0.399. The comment of `SheetDimensionInfo` names "diameter" (`Engine.Core/Queries/GetSheetQuery.cs` line 82). **[Observed]**
- **E220** — Fixed. TASK-0410, v0.399, with the answer Q1 A. `GetViewLinesQueryHandler.Read` adds the centre lines with their 3 mm (`Engine.Core/Queries/GetViewLinesQueryHandler.cs` line 69). Tests in `Engine.Tests/Drawing/ViewLinesTests.cs` (lines 55 and 87). **[Observed]**
- **V194** — Fixed. TASK-0410, v0.399. `SheetActions.Create` checks each place with `SheetPlacement.Fits` and names each view that does not fit (`3DEngine.App/SheetActions.cs` lines 74 to 89). Test `SheetAddTests.A_New_Sheet_Names_Each_View_That_Does_Not_Fit`. **[Observed]**
- **V195** — Fixed. TASK-0408, v0.393, ADR-0168 item 6. The home screen closes the sheet page and the pad of a sheet
  (`DesktopUi.Home.cs`, `ShowHome`), and the keys of the pad rest while the home screen shows. Test
  `SheetPageTests.The_Page_And_The_Pad_Hold_Their_Keys`. **[Observed]**
- **V196** — Fixed. TASK-0410, v0.399. "Add to sheet" and a new sheet from the pad go to the queue (`NativeThreeDEngine.cs` lines 579 to 585), and an event of a sheet does not start a new read of the lines. Tests `SheetAddTests.The_Frame_Sends_The_Commands_Of_A_Sheet_To_The_Queue_With_The_Box_Of_The_Drawn_Bodies` (it reads the text of the source file) and `FlatViewLinesTests.An_Event_Of_A_Sheet_Does_Not_Start_A_New_Read`. **[Observed]**
- **V197** — Fixed. TASK-0410, v0.399. `SessionBodies.SheetBox` and `SheetPlacement.Drawn` give the box of each live body that is not a mesh. Test `SheetAddTests.The_Box_Of_A_New_View_Is_The_Box_Of_The_Bodies_That_The_Sheet_Draws`. No test runs `SheetBox` with a session. **[Observed]**
- **V198** — Fixed. TASK-0410, v0.399. `GizmoLayout` gives null while the paper shows (`NativeThreeDEngine.cs` line 425). Test `FlatViewLinesTests.The_Gizmo_Does_Not_Show_While_The_Paper_Shows`. **[Observed]**
- **V199** — Fixed. TASK-0408, v0.393, ADR-0168 item 6. The router holds the keys while the pad of a sheet or the sheet page
  shows (`DesktopUi.cs` line 478), so the Escape that closes the pad reaches no intent. Test
  `SheetPageTests.The_Page_And_The_Pad_Hold_Their_Keys`. **[Observed]**
- **V200** — Fixed. TASK-0410, v0.399. The comment of `SheetPlacement.cs` (line 127) and ADR-0167 item 3 give the order of the code. Test `SheetAddTests.A_View_Goes_Next_To_Each_View_With_A_Shared_Axis_In_Their_Order`. **[Observed]**
- **V201** — Fixed. TASK-0410, v0.399. `ViewLines.Notes` gives the text of each skipped body, and `DesktopUi.Views.cs` lines 331 to 333 draw it. Test `FlatViewLinesTests.The_Paper_Has_The_Centre_Lines_And_Names_Each_Skipped_Body`. **[Observed]**
- **E221** — Fixed. TASK-0416, v0.405. `SheetLayout` skips a cut line whose place on the paper is not finite (`Engine.Core/Drawing/SheetLayout.cs` line 174). Test `SheetSectionTests.A_Cut_Line_At_A_Place_That_Is_Not_Finite_Is_Not_Given`. **[Observed]**
- **E222** — Fixed. TASK-0445 (P0.178), v0.429, and TASK-0446 (P0.179), v0.430. `PlanarBoolean.Cut` cuts each polygon by the plane in the owned kernel with one cap (ADR-0057 item 10), and `SectionCut` uses it; `ViewBreps` keeps one B-Rep for each body of a document. The first read of a torus of radii 30 and 10 with a section went from 33.2 s to 1.73 s (Release, entry v0.429), and the sphere cut splits 10,220 times in place of 6,132,711. Tests `SectionCutTests` and `PlaneCutTests`, which hold the counts. **[Observed]**
- **E223** — Fixed. TASK-0416, v0.405, Q1 A of the owner. `AxisSide` takes an edge in one plane with the axis (`ViewEdges.cs` line 952). Test `SheetSectionTests.A_Section_Through_The_Axis_Of_A_Cone_Shows_The_Axis_In_Each_Look`. **[Observed]**
- **E224** — Fixed. TASK-0416, v0.405. The SVG and the PDF file write the size of the font Size / 0.718 (`Engine.Core/Export/SvgExport.cs` lines 32 and 106), and the letter is half its height under its place (`SheetLayout.cs` line 196). Test `SheetSectionTests.The_Size_Of_A_Text_Is_The_Height_Of_A_Capital_In_The_Three_Files`. **[Observed]**
- **E225** — Fixed. TASK-0416, v0.405. MoveSheetViews refuses a move to the place of the view (`Engine.Core/Commands/MoveSheetViewsCommandHandler.cs` line 67), and the page sends no move for a drag that ends at that place (`DesktopUi.SheetPage.cs` line 532). Test `SheetMoveTests.A_Move_To_The_Place_Of_The_View_Is_Refused`. **[Observed]**
- **V202** — Fixed. TASK-0415, v0.398. `SheetPage.Drag` gives null for a view that is not in the read (`3DEngine.App/SheetPage.cs` lines 124 to 125), a read without the dragged view ends the drag (`DesktopUi.SheetPage.cs` lines 489 to 490), and its release gives nothing. Test `SheetPageTests.A_Read_Without_The_Dragged_View_Ends_The_Drag`. A drag that a read ended can take the next tap (V215). **[Observed]**
- **V203** — Fixed. TASK-0416, v0.405. The router reads once, before the watchers, if a pad holds the keys (`DesktopUi.cs` lines 491 to 494), and the page takes no key then (`DesktopUi.SheetPage.cs` line 216). Test `SheetPageTests.The_Escape_Of_A_Pad_Does_Not_Reach_The_Page`. **[Observed]**
- **V204** — Fixed. TASK-0416, v0.405. A read without the view clears the section and the selection, and a change of the sheet clears the section and the row of the formats. Test `SheetSectionPageTests.A_Section_Ends_When_Its_View_Or_Its_Sheet_Goes`. **[Observed]**
- **V205** — Fixed. TASK-0416, v0.405. "Export" ends a section and "Section" closes the formats. Test `SheetSectionPageTests.The_Formats_And_A_Section_Are_Not_Open_Together`. **[Observed]**
- **V206** — Fixed for its forms. TASK-0416, v0.405. The page keeps the values that it sent until a read that is not pending follows a pending read (`DesktopUi.SheetPage.cs` line 62, and `ShowPage` at lines 154 to 165). Test `SheetPageTests.Two_Changes_Of_One_View_Before_The_Read_Keep_The_First`. A race in the host gives the same fault in one frame: V210. **[Observed]**
- **V207** — Fixed. TASK-0416, v0.405. The paper keeps room for the highest row of the header that changes (`PageStateRows`). Test `SheetPageTests.The_Paper_Keeps_Its_Place_While_The_Header_Changes`. **[Observed]**
- **V208** — Fixed. TASK-0416, v0.405. "Section" shows only when `FlatOf` gives a frame. Test `SheetSectionPageTests.Section_Shows_Only_For_A_View_That_The_Engine_Can_Cut`. **[Observed]**
- **V209** — Fixed for its form. TASK-0416, v0.405. `SheetExports.FileName` decodes the last segment of a content URI (`3DEngine.App/SheetExports.cs` lines 99 to 106). Test `SheetExportTests.The_Text_Of_An_Export_On_The_Phone_Names_The_File`. A URI of the Downloads folder still gives a number: V216. **[Observed]**
- **E226** — Fixed. TASK-0426, v0.410. `SectionCut` keeps one cut for each pair of a view and a body, the cuts of the last 64 views (`ViewLimit`), and `Keep` drops the pairs that the last read of a view did not use (`Engine.Core/Drawing/SectionCut.cs` lines 109 to 183; `ViewEdges.cs` lines 177, 199 and 234). Test `SheetSectionTests.A_Read_Keeps_The_Cut_Of_Each_Body_Also_Past_Sixteen_Bodies`. The cache has no limit of bytes; for each of 64 views it keeps the cut and the B-Rep of each body for the life of the process. **[Observed]**
- **T183** — Fixed for its form. TASK-0426, v0.410, Q8 A. `Progress.EndsWhileItMoves` fails the test only when no operation ends for 60 s, and each request stops after 60 s (`Engine.Tests/Http/HttpConcurrencyTests.cs` lines 19 to 24 and 207 to 211). Test `A_Work_That_Ends_Operations_Is_No_Deadlock_And_A_Work_That_Stops_Is`. A deadlock still fails the test, but the equal limits can give a cancel in place of the text of a deadlock: T185. **[Observed]**
- **T184** — Fixed. TASK-0426, v0.410. On Windows the step "Test" adds `--blame-crash --blame-crash-dump-type mini`, and a failed job keeps each `*.dmp` as an artifact (`.github/workflows/ci.yml` lines 116 to 142). Test `Engine.Tests/Pipeline/TestStepTests.cs`, which reads the step as text. No run has crashed since, so no dump shows it. **[Observed]**
- **V210** — Fixed. TASK-0426, v0.410. `Busy` is true in the frame of the `Poll` that ended a work (`3DEngine.App/SheetPage.cs` line 241), so the host gives a pending read in the frame of the race (`NativeThreeDEngine.cs` line 1112). Test `SheetPageTests.The_Frame_In_Which_A_Command_Ends_Gives_A_Pending_Read`; it tests the queue and the cache, not `ShowPage`. **[Observed]**
- **V211** — Fixed. TASK-0426, v0.410. `SetNextWindowFocus` in the first frame of the menu (`DesktopUi.Part.cs` line 186). Test `PartRingTests.The_File_Menu_Opens_Over_The_Structure_View_After_A_Tap_On_The_View`. **[Observed]**
- **V212** — Fixed from the third frame of a pad. TASK-0426, v0.410. `PlacePad` decides from the top that `PadWindow` uses (`PadPlace`); in its first two frames a pad reads the sketch window of the last frame, as the task records. Test `ResponsiveLayoutTests.Each_Key_Of_A_Pad_Of_A_Sketch_Shows_On_A_Phone`. **[Observed]**
- **V213** — Fixed. TASK-0426, v0.410. `FileMenuTakes` keeps the press and the release of a tap outside the menu from the library (`DesktopUi.Part.cs` line 60). Test `PartRingTests.A_Tap_Outside_The_File_Menu_Gives_No_Other_Action`. **[Observed]**
- **V214** — Fixed. TASK-0426, v0.410. `_ringBoxes = []` comes before each early return (`DesktopUi.Ring.cs` line 338). Test `BodyRowsTests.The_Rows_Take_Their_Full_Width_Again_When_The_Ring_Goes`. **[Observed]**
- **V215** — Fixed. TASK-0426, v0.410. A new press clears the mark of a lost drag. Test `SheetPageTests.A_Tap_After_A_Drag_That_A_Frame_With_No_Paper_Ended_Acts`. **[Observed]**
- **V216** — Fixed. TASK-0426, v0.410 (`SheetExports.cs` line 112). Test `SheetExportTests.The_Text_Of_An_Export_Names_No_File_For_A_Number`. **[Observed]**
- **V217** — Fixed. TASK-0426, v0.410 (`SheetActions.cs` line 173). Test `SheetValueTests.The_Text_Of_Put_On_Sheet_Gives_The_Value_Of_The_Design`. A radius loses its "R" in the text, as the task records. **[Observed]**
- **V218** — Closed by record. TASK-0426, v0.410, Q1 A. ADR-0178 item 1 says one SetBodyVisibility for each hidden body, and `BodyActions.ShowAll` does that. Test `ShowHiddenTests.A_Tap_On_Show_Hidden_Gives_The_Action_Of_Show_All`. **[Observed]**
- **V219** — Closed by record for its form. TASK-0426, v0.410, Q2 A. ADR-0178 item 2 gives "N hidden", the cut name keeps its chevron, and the list opens under the path line. Item 2 does not say what shows while a body is selected; V226 holds that form. **[Observed]**
- **V220** — Fixed. TASK-0426, v0.410. `StateText` fits the state to the room less the mark (`DesktopUi.Panel.cs` lines 110, 117 and 202). Test `RowDensityTests.The_First_Row_Ends_Before_Its_Mark_In_A_Narrow_Structure_View`. **[Observed]**
- **V221** — Fixed. TASK-0426, v0.410. While the page shows, the arc draws on the foreground list (`DesktopUi.Proposal.cs` line 500), and the paper skips a release whose press or release is on Reject or Accept of the last frame (`DesktopUi.SheetPage.cs` line 513). Test `ProposedSheetTests.On_The_Page_The_Arc_Is_Over_The_Paper_And_Accept_Takes_The_Tap` at each size. **[Observed]**
- **V222** — Fixed for the lines. TASK-0426, v0.410, Q3 A. The arc keeps the line of each command that the page does not show (`DesktopUi.Proposal.cs` line 164). Test `ProposedSheetTests.On_The_Page_The_Arc_Keeps_The_Line_Of_Each_Command_That_The_Page_Does_Not_Show`. Register entry R-0071 holds the amber value of a proposed dimension. **[Observed]**
- **E227** — Fixed. TASK-0431, v0.416, Q6 A. SetSheetTitle refuses a block equal to the block of the sheet (`Engine.Core/Commands/SetSheetTitleCommandHandler.cs` lines 95 to 99); null to empty stays a change. Test `SheetTitleTests.A_SetSheetTitle_That_Changes_Nothing_Is_Refused`. **[Observed]**
- **E228** — Fixed for the escape, and closed by record for the font. TASK-0431, v0.416. The block writes "%" as "%%%" in the DXF file (`DxfExport.cs` line 99), and ADR-0179 "Bad" names the font of the CAD program. Test `A_Percent_Sign_Of_The_Block_Stays_A_Percent_Sign_In_The_Dxf_File`. **[Observed]**
- **E229** — Fixed. TASK-0431, v0.416. ADR-0179 says that the view goes over the block, and a character with no width takes 1015 (`TitleBlock.cs` line 193). Test `A_Character_With_No_Width_In_The_Table_Is_As_Wide_As_The_Widest_Character`. **[Observed]**
- **T185** — Fixed. TASK-0431, v0.416. A request stops after 90 s, past the stall limit of 60 s and before the hang limit of 2 minutes (`HttpConcurrencyTests.cs` line 28). Test `A_Request_Stops_After_The_Stall_Limit_And_Before_The_Hang_Limit`, which reads ci.yml. **[Observed]**
- **T186** — Fixed. TASK-0431, v0.416, Q7 A. `eng/bookcase-compare` compares the builder with the file of the owner when the owner runs it; it references the projects of a headless client only, the solution builds it, and no workflow runs it. Test `BookcaseCaseTests.The_Comparison_With_The_File_Of_The_Owner_Is_A_Program_And_No_Test`. **[Observed]**
- **V223** — Fixed. TASK-0431, v0.416 (`3DEngine.App/SessionSheets.cs` line 57). Test `SheetAddTests.The_Window_Keeps_The_Title_Block_Of_Each_Sheet`. **[Observed]**
- **V224** — Fixed. TASK-0431, v0.416. Each text of the block is clipped to its cell (`DesktopUi.SheetPage.cs` lines 585 to 592). Test `SheetTitlePageTests.Each_Text_Of_The_Block_Is_Clipped_To_Its_Cell`. **[Observed]**
- **V225** — Fixed. TASK-0465 (R32a), v0.449, the answer Q3 A of the owner of 2026-11-25. Where the room cannot hold the file
  name at its floor, its chevron, the gap and "N hidden", the part leaves the path line, and the ring of the part keeps "Show
  hidden" (`3DEngine.App/Ui/DesktopUi.Fixed.cs` lines 171 to 175, ADR-0178 item 2). Test
  `ShowHiddenTests.With_A_Sheet_The_Path_Line_And_The_Top_Bar_End_Left_Of_Views` at 360, 390 and 412 pixels. Register entry
  R-0072 is closed. **[Observed]**
- **V226** — Fixed. TASK-0431, v0.416, Q5 A. The path line counts the hidden bodies only with no selection (`DesktopUi.Fixed.cs` line 514), and ADR-0178 item 2 says so. Test `ShowHiddenTests.With_A_Selected_Body_The_Path_Line_Does_Not_Count_The_Hidden_Bodies`. **[Observed]**
- **V227** — Fixed. TASK-0431, v0.416 (`DesktopUi.Fixed.cs` line 253). Test `PartRingTests.A_Long_Folder_After_The_File_Name_Ends_Left_Of_The_Command_Line`. **[Observed]**
- **V228** — Fixed. TASK-0431, v0.416. The arc draws each ground before each dot (`DesktopUi.History.cs` lines 140 to 141). Test `DimensionLabelsTests.Each_Ground_Of_The_History_Arc_Comes_Before_Each_Dot`. **[Observed]**
- **E230** — Closed by record. TASK-0438, v0.423, Q6 A. ADR-0181 states the union of two bodies that touch on an edge. Test `Two_Cubes_That_Touch_On_An_Edge_Join_In_A_Solid_With_An_Edge_Of_Four_Faces`. **[Observed]**
- **E231** — Closed by record. TASK-0438, v0.423. ADR-0181 item 6 says that faces of the two operands on one plane stay two faces with an edge between them. **[Observed]**
- **E232** — Fixed. TASK-0438, v0.423. The comments and ADR-0180 give the range [0, 2π], about ten units of the last place, and the decisions that use doubles. Test `The_Arctangent_Is_At_Most_Ten_Units_Of_The_Last_Place_From_The_Angle_And_The_Range_Ends_At_Two_Pi`. The header of `RevolvedDistance.cs` repeats the old form: E238. **[Observed]**
- **E233** — Fixed for its form. TASK-0438, v0.423, Q5 A. `E-CHECK-WORK-LIMIT` refuses a check above a bound of work before its first pair (`CheckInterferenceQueryHandler.cs` lines 69 to 80); the token reaches `Bsp.Build`, `Clip`, `ClipTo`, the outer loop of `NearestPoints.Nearest` and each body; `PlanarBoolean.Intersect(a, b, ct)` is new. Tests `A_Check_Whose_Work_Is_Above_The_Limit_Is_Refused_Before_Its_First_Pair` and `A_Cancel_Stops_The_Gap_And_The_Intersection_Inside_One_Pair`. The resolution of a mesh body before the bound is E237. **[Observed]**
- **E234** — Fixed for its form. TASK-0438, v0.423. The check joins the triangles of a mesh into shells and refuses outer shells that share a volume, by an exact intersection. Test `A_Mesh_Whose_Shells_Share_A_Volume_Is_Refused_And_Shells_Apart_Or_A_Void_Are_Checked`. An island in a void is refused with no fault: E236. **[Observed]**
- **T187** — Fixed. TASK-0438, v0.423, Q7 A. The two tests bound the count of the status at 1.5 times the count of today, beside the ratio (`Engine.Tests/Sketch/FixedLengthsTests.cs` lines 30, 32, 104 and 137). **[Observed]**
- **T188** — Fixed. TASK-0438, v0.423. Test `A_Box_In_A_Pocket_Touches_Or_Is_Apart_While_The_Boxes_Of_The_Bodies_Share_A_Volume` (`CheckInterferenceQueryTests.cs` line 248). **[Observed]**
- **E235** — Fixed. TASK-0449 (P0.180), v0.434, Q6 A. `ArcOf` sets `Inward` from an exact sign of a facet of the side
  (`Engine.Core/Queries/MeasureCurve.cs` lines 179 and 186 to 191), and `AboutAxis` turns the sector of a bite
  (`GetAngleQueryHandler.cs` lines 117 and 119). `The_Distance_And_The_Angle_Of_The_Side_Of_An_Arc` gives (1, 0) for +x and
  (0, 1) for −x, the probe of the review. Only `GetAngle` reads `Inward`, so the distance does not change. **[Observed]**
- **E236** — Fixed. TASK-0449, v0.434. Each void leaves the volume that two outer shells share
  (`CheckInterferenceQueryHandler.cs` lines 194 to 203), and `ShellWork` counts each subtract in the bound. Test
  `A_Mesh_With_An_Island_In_A_Void_Is_Checked` (`CheckInterferenceQueryTests.cs` line 359). The new subtract takes no token:
  E241. **[Observed]**
- **E237** — Fixed. TASK-0449, v0.434. The work of the pairs counts the triangles of a mesh body and applies the bound before
  the solid of the mesh (`CheckInterferenceQueryHandler.cs` lines 71 to 79); the work of the shells follows. Test
  `The_Bound_Of_The_Work_Comes_Before_The_Solid_Of_A_Mesh_Body` (line 383). **[Observed]**
- **E238** — Fixed. TASK-0449, v0.434. `PlanarBoolean.Cut` names the square of the edges of the cap
  (`Engine.Kernel/PlanarBoolean.cs` lines 86 to 88), the header of `RevolvedDistance` says that `Better` compares doubles
  (lines 13 to 15), and `ViewBreps` says that its counts stay until the document leaves (lines 22 to 25). **[Observed]**
- **V229** — Fixed. TASK-0449, v0.434. `Prepare` narrows the positions and finds the edge lines and the hatch in the task of
  the cut, and `Upload` only builds the `GpuMesh` objects (`3DEngine.App/SectionView.cs`). ADR-0121 names `SectionView.cs`.
  Test `The_Edge_Lines_And_The_Hatch_Of_A_Cut_Are_Found_In_The_Cut_And_Not_On_The_Thread_Of_The_Frame`. The test reads the hook
  `Searched` that `Prepare` calls, so a second search in `Upload` also passes it. **[Observed]**
- **V230** — Fixed for its form. TASK-0449, v0.434. While the entry of a body lives, a new plane or a new mesh waits for the cut
  that runs (`SectionView.cs` lines 167 to 187). A body that leaves the section and comes back starts a second cut: V233. The
  kept solid of each mesh is out of scope (TASK-0449, "Scope (out)"). **[Observed]**
- **V231** — Fixed. TASK-0449, v0.434. `SectionBodies` takes the visible bodies only (`3DEngine.App/SessionBodies.cs` line 138).
  Test `The_Section_Cuts_The_Visible_Bodies_Only`. **[Observed]**
- **V232** — Fixed. TASK-0449, v0.434. `SectionPlane.Datum` keeps the identity of the datum, and `ShowSectionDatums` follows it
  and goes back to XZ when it is gone (`3DEngine.App/Ui/DesktopUi.Section.cs` lines 47 to 58, ADR-0184 item 2). Test
  `A_Section_On_A_Datum_Follows_The_Datum_And_Goes_Back_To_XZ_When_It_Is_Gone`. **[Observed]**
- **T189** — Fixed. TASK-0449, v0.434. `SectionViewTests` holds cuts with `RunCut`: the old cut stays until the new one, a new
  mesh shows whole, and a body that goes keeps no mesh. `ResponsiveLayoutTests` has the state `SixSegments`; its one exception is
  R-0076. A body that comes back is not tested (V233). **[Observed]**
- **T190** — Fixed. TASK-0449, v0.434. Register entry R-0075 (due 2027-02-19) holds the two gaps of the surface, and
  `AgentGuideExamplesTests` refuses an indented fence and a fence of tildes (line 37). An indented block with no fence still
  passes with no check; the guide has none today. **[Observed]**
- **T191** — Fixed. TASK-0449, v0.434. `eng/report-failed-tests.js` puts the running test of a stop first (lines 219 to 235).
  Test `CrashReportTests.With_Ten_Failed_Tests_The_Running_Test_Of_A_Stop_Has_The_First_Annotation`. **[Observed]**
- **E239** — Fixed for the kept booleans. TASK-0461 (P0.187), v0.447. `DocumentFork` opens each session of a fork with
  `KernelProjection.BeginFork` and ends it with `EndFork` (`Engine.Core/Preview/DocumentFork.cs` lines 152 and 195). A fork
  reads its own store and then the store of its source under `Gate`, and keeps its new results in its own store
  (`Engine.Core/Features/KernelProjection.cs` lines 84 to 100). ADR-0185 items 11 and "Bad" name the store. The kept solids of
  `OfRecord` have the same form: E243. **[Observed]**
- **E240** — Fixed. TASK-0461, v0.447. A proposal that leaves the queue gives its last preview or null, and the route gives
  HTTP 404; a stop of the host gives HTTP 503 with `E-API-HOST-STOPPED` (`Engine.Api.Http/Endpoints/ProposalsEndpoint.cs` lines
  122 to 133). Tests `A_Proposal_That_Leaves_The_Queue_While_A_Caller_Waits_Gives_Not_Found` and
  `The_Stop_Of_The_Host_During_A_Fork_Frees_Its_Backend_And_The_Route_Gives_Host_Stopped`. **[Observed]**
- **E241** — Fixed. TASK-0461, v0.447. `PlanarBoolean.Subtract(a, b, CancellationToken)` (`Engine.Kernel/PlanarBoolean.cs` line
  15), and the subtract of a void passes `ct` (`Engine.Core/Queries/CheckInterferenceQueryHandler.cs` line 206). **[Observed]**
- **T192** — Fixed. TASK-0461, v0.447. Five new tests of `Engine.Tests/Http/ProposalPreviewTests.cs` (lines 930, 967, 996, 1021
  and 1073) hold ADR-0185 items 2, 3, 7 and 10, and item 7 and the comment of `StopPreviews` say where the fork reads the token.
  Some of these tests wait with a limit of 30 s: T198. **[Observed]**
- **V233** — Fixed. TASK-0461, v0.447. `Drop` and `Clear` move a running cut to `_leftCuts`, and a body that comes back waits for
  it (`3DEngine.App/SectionView.cs` lines 114, 145 to 146 and 173). The test of ADR-0184 item 5
  (`SectionViewTests.A_Body_Runs_One_Cut_At_A_Time_And_Keeps_Its_Last_Cut_Until_The_New_One`, line 475) holds the case with the
  same plane and with a new plane. **[Observed]**
- **V234** — Fixed for its form. TASK-0461, v0.447. `GroundPipeline` and `EdgePipeline` make their modules inside the `try` and
  free the layout when the pipeline fails; `PipelineStartTests` fails the start at each step. R-0077 holds `ImageRenderer`.
  Three other pipelines keep the form: V236. **[Observed]**
- **T193** — Fixed. TASK-0461, v0.447. The test of the address 0.0.0.0 and `Exited` assert no "Now listening on" after both
  outputs end (`Engine.Tests/Http/HostGuardTests.cs` lines 160 and 657), and ADR-0173 item 4 states the limit for an idle host
  that uses processor time. **[Observed]**
- **T194** — Fixed for its forms. TASK-0461, v0.447. The gate judges the innermost type that names a shared member
  (`Engine.Tests/Governance/KeptBooleanCollectionGateTests.cs` lines 103 to 113), with rows for a nested test class and a
  helper. **[Observed]**
- **T195** — Fixed for its form. TASK-0461, v0.447. `PathPatternWorkTests` also bounds the expressions by the distinct patterns
  that the gate asks for in the same run (`Engine.Tests/Governance/PathPatternWorkTests.cs` line 75). A warm cache still passes
  with 0 expressions, and the comment does not agree with the code: T199. **[Observed]**
- **T196** — Fixed. TASK-0461, v0.447. `MarkerGateTests` reads each tracked text file outside `docs/`, `tasks/` and
  `Engine.Tests/Governance/`, except a Markdown document (`Engine.Tests/Governance/MarkerGateTests.cs` lines 146 to 168), and the
  row of `docs/templates.md` section 5 says so. An agent of this review listed the tracked files with a script and found no text
  file that the gate skips by error. **[Observed]**
- **V235** — Fixed. TASK-0461, v0.447, the answer Q8 A of the owner of 2026-11-24 (the title of the window ran into "AGENT IS
  WAITING"). The path of the top bar leaves the room of the word (`3DEngine.App/Ui/DesktopUi.Fixed.cs` lines 77 to 78), and
  `WaitingWordTests` checks the word at four sizes. The test holds a real folder of the computer of the owner: V238.
  **[Observed]**
- **E242** — Fixed. TASK-0473, v0.457, ADR-0190 (the answers Q2 A of 2026-11-26 and R-0081 A of 2026-11-27). The `Undo` that
  reverses a failed group has the group of the proposal; the bus takes it only from `CommandBus.Reverse` and from an entry of
  the log, and `StepHistory.Reversed`, `FeatureList`, `SketchRebuild` and `StepTexts` put nothing on the redo list.
  `A_Redo_After_A_Failed_Group_Applies_Nothing` holds the live session, the walkers, a replay and an open. **[Observed]**
- **E243** — Fixed. TASK-0480 (P0.194), v0.463. A fork reads its own store of kept solids, then the store of its source with no change of it, and `EndFork` removes its store. Test `A_Fork_Pushes_Out_No_Kept_Solid_Of_Its_Source` (`Engine.Tests/Features/KeptBooleanTests.cs`). Register entry R-0082 closed. **[Observed]**
- **E244** — Fixed. TASK-0468, v0.456. Section 12 of the guide for an agent says what a known `commandId` gives, and the row of
  `E-API-PROPOSAL-COMMAND-KNOWN` in `docs/diagnostics.md` has a dated note. **[Observed]**
- **E245** — Fixed. TASK-0473, v0.457. An `Undo` of a group that does not apply gives `E-API-PROPOSAL-NOT-REVERSED`, and a
  handler that throws gives the index of its command (`DocumentSession.FailedIndexKey`). The case of a reversal that does not
  apply after a throw is E250. **[Observed]**
- **V236** — Fixed. TASK-0480 (P0.194), v0.463. `ImageRenderer` and `UiRenderer` free each object at a failed start. Test `A_Failed_Start_Of_A_Renderer_Of_The_Images_Or_Of_The_Interface_Frees_Each_Object_That_It_Made` (`3DEngine.ImageTests/PipelineStartTests.cs`). Register entry R-0077 closed. **[Observed]**
- **V237** — Fixed by decision. TASK-0473, v0.457. The comment of the accept in `NativeThreeDEngine` and ADR-0188 item 9 say
  that the version is the version of the preview of the last frame; the code did not change. **[Observed]**
- **V238** — Fixed. TASK-0472, v0.455. The rewrite of the history of 2026-11-26 removes the folder of the owner from each
  version of each file, with the map `docs/history-map-2026-11-26.txt`. **[Observed]**
- **T197** — Fixed. TASK-0468, v0.456, the answer Q3 A of the owner. The test holds the fork with `BeforeFork` until the
  proposal is `Applying`, so the accept reads the preview that the person saw in each run; R-0078 closed. **[Observed]**
- **T198** — Fixed. TASK-0473, v0.457. The test of a stale group releases the fork when the accept waits at the version 2,
  with no sleep, and the new tests wait 60 s. **[Observed]**
- **T199** — Fixed. TASK-0473, v0.457. The gate of `governed-by` gives the texts that it can ask for, and the test asks that
  each asked text is one of them. **[Observed]**
- **T200** — Fixed. TASK-0473, v0.457. `Each_Pair_That_The_Bound_Refuses_Shares_No_Volume` intersects the two bodies of each of
  the 8 refused pairs of K10b. **[Observed]**
- **T201** — Fixed. TASK-0468, v0.456. Each guard of an event that must come waits 60 s (ADR-0173 item 4), 16 guards in 16
  files. **[Observed]**
- **T202** — Fixed. TASK-0468, v0.456. `eng/lost-runner.js` also knows "Failed to FinalizeArtifact" with "ECONNRESET", and
  `A_Reset_Of_The_Artifact_Service_Gets_A_Re_Run` holds it with two near texts. **[Observed]**
- **E246** — Fixed. TASK-0476 (P0.192), v0.460. `Walk` moves the cut from the placement of the minuend only for a `Subtract` by a curved tool. Test `The_Mass_Of_A_Cut_Of_A_Placed_Result_Of_A_Step_Has_Its_Centre_In_Its_Place` (`Engine.Tests/Commands/PlaceBodyTests.cs`), four cases. **[Observed]**
- **V239** — Fixed. TASK-0477 (P0.193), v0.462. `SessionBodies.KeyOf` holds the bits of the placement. Test `The_Selected_Face_Of_A_Placed_Body_Is_In_Its_Place` (`3DEngine.ImageTests/DesktopFormsTests.cs`). **[Observed]**
- **E247** — Fixed. TASK-0477, v0.462. ADR-0191 item 8, a History line of ADR-0037 and `docs/guides/agent-loop.md` tell a client to read the triangles again when `geometry` or `placement` differs. **[Observed]**
- **E248** — Fixed. TASK-0477, v0.462. `BodyPlacement.IsIdentity` has `[JsonIgnore]`. Test `The_Json_Of_A_Placement_Has_The_Seven_Numbers_Only`. **[Observed]**
- **E249** — Fixed. TASK-0477, v0.462, Q2 A. `Placements.Relative` and `Compose` scale each quaternion by an exact power of two. Test `A_Boolean_Of_Two_Bodies_With_Large_Quaternions_Is_The_Boolean_Of_The_Same_Turns`. **[Observed]**
- **E250** — Fixed for its form. TASK-0477, v0.462. The exception of a handler in a group holds `ReversedKey`, and an accept gives `E-API-PROPOSAL-NOT-REVERSED` when the reversal did not apply. Test `A_Throw_In_A_Group_Whose_Undo_Does_Not_Apply_Says_That_The_Steps_Stay` (`Engine.Tests/History/GroupHistoryTests.cs`); the path of `Proposals` has no test of its own. E255 is a new form: a cancellation of the reversal. **[Observed]**
- **V240** — Fixed. TASK-0477, v0.462. The merge of V55 takes the placement. Test `A_Creation_And_A_Placement_In_One_Frame_Give_One_Mesh` (`3DEngine.ImageTests/DesktopFormsTests.cs`). **[Observed]**
- **T203** — Fixed. TASK-0477, v0.462. `The_Validation_Layer_Is_On_For_The_Image_Tests` (`3DEngine.ImageTests/PipelineStartTests.cs`) fails on a computer with no layer. **[Observed]**
- **T204** — Fixed. TASK-0477, v0.462. The test of the faces compares the outline of each face and the segments of each edge, the test of the view lines has a placed cylinder, and a new test cuts a placed cylinder with a section of a sheet. **[Observed]** from the ledger entry v0.462 and the test names.
- **T205** — Fixed. TASK-0477, v0.462. `MeshKey` has no conversion from a key alone, and the window test runs the section view and asks that the cut of the old place leaves the GPU. **[Observed]** from the ledger entry v0.462 and the test names.
- **E251** — Fixed. TASK-0488 (P0.201), v0.473. The bus keys the table of the placements of a step by the place of the entry in the log, and `FeatureList` keeps the placements beside each step for an `Undo` and a `Redo`. Test `A_Command_Identifier_Two_Times_In_A_Log_Gives_Each_Step_Its_Own_Placements` (`Engine.Tests/Commands/JointFindingsTests.cs`), through `Replay.ReplayLog`; an open applies each entry by the same `ApplyEntry`. A probe of an agent, 60 seeds of 40 random joint commands with repeated identifiers, `Undo` and `Redo`, found the feature list and the records in agreement after each command. **[Observed]**
- **E252** — Fixed. TASK-0488, v0.473. The check reads the charset in the form that the read takes and refuses each exception of `GetEncoding` with HTTP 415. `RequestTextTests` holds `utf-7` and `"utf-8"` for each of the three endpoints. A quoted charset now gets HTTP 415: RFC 9110 permits it, and the review offered this choice; no ADR records it. **[Observed]**
- **E253** — Fixed. TASK-0488, v0.473. The check of the limits of a pivot is exact in rational numbers (`JointTree.NotAfter`). Test `The_Check_Of_The_Limits_Of_A_Pivot_Is_Exact`. The ledger entry v0.473 corrects the review: its example was outside the limit in exact numbers. **[Observed]**
- **E254** — Fixed by the answer Q1 A of the standing order. TASK-0488, v0.473. `JointTree.HolderOf` takes no joint whose parent is not live. Test `The_Child_Of_A_Joint_Whose_Parent_Is_Consumed_Takes_A_PlaceBody`, which needs the native backend. **[Observed]**
- **E255** — Fixed for its form. TASK-0488, v0.473. Test `A_Cancellation_Of_The_Reversal_Of_A_Group_Keeps_The_Exception_Of_The_Handler` (`Engine.Tests/History/GroupHistoryTests.cs`). E258 is a new form: the reversal after a refused command has no `try`. **[Observed]**
- **T206** — Open, and smaller. No change found: no new test has a connector on a datum with a fault. **[Observed]** by
  reviewer A, who did not read each new test.
- **E256** — Fixed. TASK-0498 (P0.203), v0.480. `MeshFault` refuses a float that is not finite with `E-EXPORT-RANGE` before `Exact`, so the other parts are written. Tests `The_Check_Of_A_Mesh_Refuses_A_Vertex_That_A_Float_Does_Not_Hold` and `A_Part_Beyond_The_Range_Of_A_Float_Is_Refused_And_The_Other_Parts_Are_Written` (`Engine.Tests/Export/PrintExportTests.cs`); the second needs the native backend. **[Observed]**
- **E257** — Fixed. TASK-0498, v0.480. The slider of `CheckTravel` takes a pair at an exact distance of zero at the lower limit, from `NearestPoints.Nearest`, as a contact there (ADR-0196, History). Test `A_Body_That_Touches_The_Child_At_The_Lower_Limit_Is_A_Contact_There` (`Engine.Tests/Queries/CheckSlideTests.cs`), the probe of the last review. **[Observed]**
- **E258** — Fixed. TASK-0498, v0.480. The reversal after a refused or a known command is in a `try`, and a throw sets `FailedIndexKey` and `ReversedKey`. Test `A_Throw_Of_The_Reversal_After_A_Refused_Command_Says_That_The_Steps_Stay` (`Engine.Tests/History/GroupHistoryTests.cs`). **[Observed]**
- **E259** — Fixed. TASK-0498, v0.480. At the first sample the pivot decides in exact numbers whether the upper limit is before a half turn from the lower limit (ADR-0195, History). Test `Limits_Of_One_Direction_Have_One_Sample_And_A_Travel_Crosses_A_Half_Turn` (`Engine.Tests/Queries/CheckTravelTests.cs`). **[Observed]**
- **E260** — Fixed. TASK-0498, v0.480. `FileName` refuses a name whose part before the first dot, with no space at its end, is a reserved name of Windows, with no regard to case, and `Print` puts the identifiers in the set of the names (ADR-0197, History). Test `A_Reserved_Name_And_The_Identifier_Of_Another_Part_Are_Not_The_Name_Of_A_File`. The behaviour of Windows 10 is not verified. **[Observed]**
- **T208** — Open, and smaller. No change: no test of the command line or of a write changed in the range, and `Engine.Cli` has
  no commit. **[Observed]** by reviewers A and B.
- **T207** — Open. No change: nothing under `Engine.Api.Http/WebSockets/` and no user of `WebSocketTestClient` changed in the
  range. **[Observed]** by reviewers B and D.
- **E261** — Fixed. TASK-0502 (P0.204), v0.486. `CheckAssemblyOrderQueryHandler.cs` refuses fewer than two bodies with
  `E-CHECK-PAIR-INVALID`, also with no `bodyIds`, and `CheckAssemblyOrderTests` tests it. **[Observed]** by reviewer A.
- **V241** — Fixed. TASK-0502 (P0.204), v0.486. `TurnHandle.cs` compares the record of the joint at the end of the drag with
  the record at its start, and sends nothing when an agent or an undo changed it. Test
  `A_Drag_Sends_Nothing_When_The_Joint_Changed_Or_When_It_Comes_Back_To_Its_Start`. **[Observed]** by reviewer C.
- **E262** — Open, and held by a test. No change: the sweeps and `CheckAssemblyOrderTests.cs` have no commit in the range.
  Register entry R-0089, due 2027-03-04. **[Observed]**
- **E263** — Fixed. TASK-0502 (P0.204), v0.486, with the answer Q1 A: `CutMass.cs` takes the axis of the tool from the exact
  normal of the face, also on a turned body. Test in `HoleCommandTests.cs`. **[Observed]** by reviewer A.
- **E264** — Fixed. TASK-0502 (P0.204), v0.486. `CheckTravelQueryHandler.cs` has a branch for a travel just below a whole
  turn that reads the exact half turn. Test in `CheckTravelTests.cs`. **[Observed]** by reviewer A.
- **E265** — Fixed. TASK-0502 (P0.204), v0.486. `CheckEnvelopeQueryHandler.cs` skips an excluded body before it asks for its
  solid. Test in `CheckEnvelopeTests.cs`. **[Observed]** by reviewer A.
- **E266** — Fixed. TASK-0502 (P0.204), v0.486. `DocumentSession.cs` keeps the results at both throws of the reversal, and
  `Proposals.cs` adds them to the record. Test in `GroupHistoryTests.cs`. **[Observed]** by reviewer B.
- **V242** — Open, and wider. `TurnHandle.cs` has no commit. R49 and R38a add two reads that hold the serial section of the
  session after each event that is not `sheet.*`: `OverlapCheck` (`CheckInterference`, up to about 1 s by ADR-0229 item 3) and
  `ConstraintMarks.Read` (`GetFreeMotions` and one `GetFaces` for each parent body). The key `_lineChanges` is true also for a
  change of the visibility, a name, a requirement or a group, which changes no overlap. A command of the window then waits on
  the frame thread. Nobody timed it. **[Inferred]** by reviewer C, by reading `NativeThreeDEngine.cs` lines 1519 and 1534.
- **V243** — Fixed. TASK-0502 (P0.204), v0.486. `TurnHandle.Dragged` gives the start value when the turn of a drag rounds to
  0, so a drag that ends at its start sends nothing. The test of V241 holds it. **[Observed]** by reviewer C.
- **V244** — Fixed. TASK-0502 (P0.204), v0.486. A contact within 1e-9 degrees below a whole turn gives a reach of 0. Test
  `A_Contact_At_The_Lower_Limit_Gives_No_Free_Arc`. **[Observed]** by reviewer C.
- **V245** — Fixed. TASK-0531 (R47), v0.515: `DesktopUi.Command.cs` line 237 and `DesktopUi.Image.cs` line 150 change a comma
  to a point before the parse, and `TypedValueTests` holds it. **[Observed]** by reviewer C, by reading.
- **T209** — Open. No change: `HoleCommandTests.cs` has no commit in the range, and no new test has `E-GEOM-FACES-FAILED` of a
  hole, a handle on a held body or `E-JOINT-LIMIT` in the pad. **[Observed]** by reviewers A and C, from the list of the test
  files of the range.
- **E267** — Open. `Engine.Core/Preview/PreviewDifferences.cs` has no commit. K33 changed `CheckInterferenceQueryHandler.cs`
  (`Check` and `Gap` only) and R49 changed `CheckInterferenceQuery.cs`, and neither names E267. **[Observed]** by reviewer A.
- **E268** — Open. No change: `Engine.Kernel/KernelSolid.cs` has no commit in the range. **[Observed]**
- **E269** — Open, and wider. TASK-0533 (P17b) changed `Engine.Api.Http/AgentFork.cs` and left it: `OnEvent` still calls
  `ContinueWith` (line 311) with no `ExecutionContext.SuppressFlow`, and `ReplayOnceLocked` sets `_behind` to false (line 389)
  before the read (line 390). P17b also sends the plain `POST /commands` and `POST /queries` of an agent on the desktop to its
  fork (ADR-0223 items 1 and 2), so a fork on an old base now answers each query of the agent. A probe of reviewer B, with one
  listener of the host that sleeps 20 ms, gave "person version 20, fork base 0, fork bodies 0" after 20 commits of the person
  and a wait of 1 s. **[Observed]** by a probe of reviewer B.
- **T213** — Open. No change: `SupportedPlatformsGateTests.cs`, `.github/workflows/ci.yml` and `eng/compare-determinism.js`
  have no commit in the range. A probe of reviewer D added `if: ${{ false }}` and `continue-on-error: true` to the job of the
  emulator, and each gate passed. **[Observed]** by a probe of reviewer D.
- **T214** — Open, and wider. `CodebaseReviewGateTests.cs` has no commit in the range. The new gate of the section "Shipped"
  (P0.218, `ShippedGateTests.cs` line 44) also counts a row as done only through "Done at" or a task whose status is Done: a
  probe of reviewer D set TASK-0547 Active, removed its line "Self-review:", its line in "Shipped" and "Done at" in its row, and
  each gate passed. TASK-0523 still had the status Active; this task sets it to Done, as its Outcome and the ledger entry
  v0.511 say. **[Observed]** by a probe of reviewer D and a read of the session.
- **E270** — Open. TASK-0533 (P17b) changed `AgentFork.cs` and left it: the replay opens the new session (lines 390 to 395)
  before it closes the old one (line 446). **[Observed]** by reviewers A and B.
- **V246** — Open, and worse. R47 and R48 gave a reason in their ledger entries. R41, P17b, P11c1, R49, R38a, R38c, R40 and
  P18 changed `NativeThreeDEngine.cs`, added host paths that no test runs, and did not name V246. A probe of reviewer C removed
  eleven of them at one time: the dispatch and the send of "Fix here" and "Face on face", the send of a joint as placed and its
  look-up of the parent face, the home view, the way back of "Start" and the close of the home screen, the structure tree
  (no rows) and the count of the overlaps (0). Each of the 1145 tests of `3DEngine.ImageTests` and the 404 tests of
  `3DEngine.Tests` passed. **[Observed]** by a probe of reviewer C.
- **V247** — Open. `TurnBody` (`NativeThreeDEngine.cs` lines 731 to 738) still sends an absolute `PlaceBody` from
  `_renderer.PlacementOf`, and `BodyTurn.cs` has no commit. The eight tasks of V246 changed the file and did not name V247.
  "Fix here", "Face on face" and the joint as placed send `AddJoint`, and the engine computes the placement from its own state,
  so they add no case of V247. **[Inferred]** by reviewer C.
- **T210** — Open. No change: `CheckPosesTests.cs` and `CheckTravelTests.cs` have no commit in the range. **[Observed]**
- **T211** — Open, and smaller. TASK-0533 (P17b) added `Engine.Tests/Http/AgentRouteTests.cs`, whose listener of the host must
  count 0 events during the commands of the fork and at its open. No test counts the events during a replay of the fork at a
  commit of the person, or on a WebSocket client, and `AgentForkTests.cs` has no commit. **[Observed]** by reviewers A and B.
- **T212** — Fixed. TASK-0531 (R47), v0.515: the enum `State` of `ResponsiveLayoutTests.cs` has `MeshBody` and `JointChoice`
  (lines 64 and 65). **[Observed]** by reviewer C.
- **T215** — Open, and smaller. R47 added `press_home` (`eng/android/smoke-emulator.sh` line 107), which ties each press of the
  Home key to a new line `onStop`. `wait_draw` (line 90) still takes the n-th line "draws document", and the check "takes
  document 1" (line 169) still reads the whole log. **[Observed]** by reviewer D, by reading.

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. `Engine.*` keeps the design truth, and `3DEngine.Core` the scene of the render;
no project of the one side references the other side. `DependencyDirectionGateTests` passes. **[Observed]**

The range adds these parts to the engine, the surface and the hosts:

- **A joint follows an edit (K32, ADR-0227).** `JointFollow` gives a joint to the body that a `Translate`, a `Rotate` or a
  boolean makes from its body, through the chain of consumers, and reads the connector frames again. A body record has an
  optional `Origin`, so a body keeps its shown name and its place in the lists of the window. E271 shows that the follow of a
  boolean does not keep the rule of ADR-0193 item 6. **[Observed]** by reviewers A and B.
- **The constraints of an assembly (K33, P11c1, P11d1, P11c2, P18; ADR-0225, ADR-0228, ADR-0230, ADR-0231, ADR-0235).** One
  length tolerance of 0.01 mm (`LengthTolerance.Length`) for the class of a contact. `AddJoint` keeps the current place of
  the child with `asPlaced`, and takes a connector from numbers on each body. The kind `planar` and the query
  `GetFreeMotions`. A group of bodies (`AddGroup`, `RemoveGroup`, `GetGroups`) fixes each member to its first body with a
  joint as placed, and `JointTree.LogOrder` gives the joints of a group the place of their command in the log.
  **[Observed]** by reviewer A.
- **Requirements in the Document (P13a, ADR-0226).** A requirement record with a value, a unit, references and a status; the
  bus keeps the lists of a step for an `Undo` and a `Redo`, as for the joints and the groups. **[Observed]** by reviewer B.
- **The route of an agent to its fork (P17b, ADR-0223).** On the desktop the plain `POST /commands` and `POST /queries` of an
  agent go to its fork, and only the person opens and saves the Document. **[Observed]** by reviewer B.
- **The window (R47, R48, R41, R49, R38a, R38c, R40).** The scale of the display and targets of 48 dp on the phone, "Start"
  and the home view, "Open project..." with project files only, the count of the overlaps in the status line, the marks of the
  constraints in the view, "Fix here" and "Face on face" on the ring, and the kind of each dimension. **[Observed]** by
  reviewer C.
- **The gates (P0.218, P0.219).** `ShippedGateTests` keeps the section "Shipped" complete, and `ObjectiveReferenceGateTests`
  checks that each line of the list "Next" cites an objective or says "Track 0". **[Observed]** by reviewer D.

## 2 Patterns in use

- **The bus keeps a list of the Document for each step.** Joints, requirements and groups each have a created list and a
  removed list in a step, so an `Undo`, a `Redo` and an open of a file need no code of their own. A probe of reviewer B (an
  open, each `Undo` back to the start and each `Redo`) found the lists, the bodies and the placements in agreement.
  **[Observed]** by a probe of reviewer B.
- **A refusal of a state in the handler, and no refusal in the follow.** `AddJoint` and `AddGroup` refuse a second parent and a
  loop. The follow of K32 makes the same states with no check (E271). **[Observed]** by probes of reviewer A.
- **Host code with no test.** Nine tasks of the range added a path in `NativeThreeDEngine.cs` that no test runs (V246). The
  ledger entries of four of them say "no test runs the host", and none names V246. **[Observed]** by a probe of reviewer C.
- **A test stub that does not keep the rule of the real host.** The test of R40 gives the box of a hidden body, and the real
  renderer gives none (V248). **[Observed]** by a probe of reviewer C.
- **A gate that reads the status Done.** The gate of the self-review and the gate of the section "Shipped" both trust the
  status of a task (T214). **[Observed]** by a probe of reviewer D.
- **An agent for each part of the range, and the session reads each finding.** As in the last review. **[Observed]**

## 3 Review of the code

#### E271 · High · The follow of a boolean gives a body two parent joints, or closes a loop of joints · Confirmed

- **Where.** `Engine.Core/Commands/JointFollow.cs` lines 43 to 63: each end of a joint follows to its last body, and the only
  guard is `parent == child` (line 47). `BooleanStep`, `SubtractCommandHandler.cs` and `HoleCommandHandler.cs` read no joint.
  `TranslateCommandHandler.cs` line 81 and the `Rotate` handler refuse a held child (ADR-0227 item 6).
- **What.** ADR-0227 item 1 gives a joint to the result of a `Union`, a `Subtract` or an `Intersect`. ADR-0193 item 6 gives
  one parent joint to each body and no loop, and `AddJoint` and `AddGroup` refuse each break of it with
  `E-JOINT-PARENT-IN-USE`, `E-JOINT-LOOP` and `E-GROUP-MEMBER-HELD`. The follow breaks it with no refusal. The session ran
  the probes of reviewer A with the native backend:
  - Two sliders as placed, side to b1 and side to b2, then `Union b1 b2`: the result R is the child of two joints.
    `SetJointValue` of the second joint to 30 moved R to Z 25 to 35, and the first joint still said 0. `SetJointValue` of the
    first joint to 50 moved R to Z 45 to 55, and the second joint still said 30. `GetFreeMotions` gave the first joint only.
  - A rigid group of side, b1 and b2, then `Union b1 b2`: R is the child of two fixed joints of the group.
  - A slider from a base X to a bracket A, a fixed joint from A to a pin T, then `Subtract X - T`: the joints became R to A
    and A to R, a loop. A `Translate` of A or of R gave `E-JOINT-PLACED`, and `SetJointValue` of the slider to 20 moved the
    bracket to Dz 34 and the base R, a root, to Dz 20.
  A union of two members of a rigid group and a cut with a pin that a joint holds are normal steps of a model, so the Document
  gets a state that the commands of the person cannot make and that the joints do not describe. **[Observed]** by probes of
  reviewer A, run again by the session (`ReviewAProbeTests`, 4 passed with this output).
- **Correction.** Two forms, and the owner chooses (question Q1): the boolean handlers refuse operands whose follow gives a
  second parent or a loop, with a code; or the follow leaves such a joint on its old body, as for `parent == child`. An ADR
  records the choice, and the probes become tests. **[Recommended]**

#### V248 · Medium · "Hidden too" never adds a hidden body to the openings and the spacings · Confirmed

- **Where.** `3DEngine.App/NativeThreeDEngine.cs` lines 619 to 622 give `renderer.BoxOf` to `DimensionOverlay.GapsOf`;
  `3DEngine.App/SessionBodies.cs` lines 498 and 499: `BoxOf` gives null for a body that is not visible;
  `3DEngine.App/DimensionOverlay.cs` line 106 then skips the body; `3DEngine.ImageTests/DimensionKindTests.cs` line 47 uses a
  stub that gives the box of each body.
- **What.** ADR-0234 (line 65) and the ledger entry v0.530 say that the hidden bodies count while "Hidden too" is on. With the
  real renderer they never count. A probe of reviewer C put three boards at Z 0, 50 and 100, hid the low board and asked for
  the gaps of the middle board with "Hidden too": the result was the same as with "Hidden too" off, with no opening to the low
  board. If a visible body is farther, the opening goes to it and shows a greater value. The injection "the hidden bodies
  taken" of R40 was caught only through the stub. **[Observed]** by a probe of reviewer C and a read of the session.
- **Correction.** Give `GapsOf` a box function that does not read the visibility, and test it through `SessionBodies`.
  **[Recommended]**

#### T216 · Medium · An open risk is in the section "Accepted compromises", so the register gate checks neither its date nor the count · Confirmed

- **Where.** `docs/register.md`, R-0098 (it was lines 530 to 545); `Engine.Tests/Governance/RegisterGateTests.cs` lines 179,
  223 and 227 (`inOpenSection`).
- **What.** K33 (TASK-0537) added R-0098, class risk, due 2027-01-07, at the end of "Accepted compromises", with no line
  "Accepted <date>". The ledger counts it open (v0.521 to v0.531, "11 of 15"), and the section "Open" held 10. The gate reads
  the due dates and the count only in "Open". A probe of reviewer D set R-0098 to opened 2026-10-01 and due 2026-11-01, and
  each gate passed. This task moves R-0098 to "Open". **[Observed]** by a probe of reviewer D.
- **Correction.** The gate refuses an entry in "Accepted compromises" with no line "Accepted <date>", and an entry in "Closed"
  with no closing line. **[Recommended]**

#### E272 · Low · `AddJoint` with the identifier of a joint of a group throws in the bus in place of a refusal · Confirmed

- **Where.** `Engine.Core/Commands/AddJointCommandHandler.cs` lines 178 to 180 check only that the log holds the identifier;
  `AddGroupCommandHandler.cs` makes the identifiers of its joints with `GeometryKeys.Derive`, which the log does not hold;
  `CommandBus.cs` (`RefuseWrongJointLists`) throws.
- **What.** A probe sent an `AddJoint` whose `commandId` is the identifier of a joint of a group, as an agent can do after it
  reads `GetJoints`. The result was an `InvalidOperationException` ("creates joint ..., which this bus created before"), not
  `E-JOINT-ID-IN-USE`. The log stayed as it was. **[Observed]** by a probe of reviewer A, run again by the session.
- **Correction.** Also refuse an identifier that `document.Joints` holds, with `E-JOINT-ID-IN-USE`. **[Recommended]**

#### E273 · Low · `CheckTravel` keeps its own constant of the length tolerance · Confirmed by reading

- **Where.** `Engine.Core/Queries/CheckTravelQueryHandler.cs` line 21 (`DefaultTolerance = 0.01`);
  `Engine.Core/Exact/LengthTolerance.cs` line 13.
- **What.** ADR-0225 item 1 makes `LengthTolerance.Length` the default gap of a contact of `CheckTravel`, and item 7 keeps the
  value in one place. `CheckTravel` has its own literal, so a change of `Length` does not reach it. **[Observed]** by reviewer
  A and the session.
- **Correction.** Set `DefaultTolerance` to `LengthTolerance.Length`. **[Recommended]**

#### E274 · Low · The origin of a body reaches a remote client only in `body.created` · Confirmed by reading

- **Where.** `Engine.Api.Http/WebSockets/WireMessage.cs` line 67 (`SnapshotBodyEntry`);
  `Engine.Core/Queries/GetBodyInfoQuery.cs` line 19 (`BodyInfo`); `3DEngine.App/SessionBodies.cs` lines 107 and 108.
- **What.** ADR-0227 item 5 says that a client shows an unnamed body by its origin and orders the bodies by it. The snapshot of
  a subscription and `GetBodies` give no origin, so a client after `subscription.reset`, or one that reads `GetBodies` first,
  cannot show a body of a `Translate` or a boolean as the window does. The window reads `BodyRecord.Origin` in the process,
  which ADR-0223 item 5 does not permit ("the window gets no ... query ... that the surface does not give"). **[Observed]** by
  reviewer B and the session.
- **Correction.** Add the optional origin to `SnapshotBodyEntry` and `BodyInfo`, or record the limit in ADR-0227.
  **[Recommended]**

#### T217 · Low · No test checks the payloads of `joint.*` against `/schema/events` · Confirmed by reading

- **Where.** `Engine.Tests/Http/EventPayloadSchemaTests.cs` (its list of kinds has no `joint.*`);
  `Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs` and `CommandBus.cs` (`JointFields`).
- **What.** P11c2 and R38a added `alignment` and `asPlaced` to the payload and to the schema entry, and no test ties the two. A
  probe of reviewer B found them in agreement today, so only the test is missing. **[Observed]** by reviewer B.
- **Correction.** Add an `AddJoint`, a `SetJointValue` and a follow to `EventPayloadSchemaTests`. **[Recommended]**

#### T218 · Low · A citation in the list "Next" that goes on the next line escapes the check of the objective · Confirmed

- **Where.** `Engine.Tests/Governance/ObjectiveReferenceGateTests.cs` line 78 and lines 129 to 135 (`Citations`).
- **What.** The test of "Next" joins the lines of an item, so "Objective" at the end of a line and "99." on the next line meet
  its rule, but `Citations` reads one line at a time and never sees 99. A probe of reviewer D made this change to a line of
  "Next", and each gate passed. **[Observed]** by a probe of reviewer D.
- **Correction.** Check each number of the joined item against the charter. **[Recommended]**

#### T219 · Low · The gate of the section "Shipped" skips a task of track 0 whose phase names no row · Confirmed

- **Where.** `Engine.Tests/Governance/ShippedGateTests.cs` line 46 (`rowIds.Contains(phase)`).
- **What.** TASK-0427 has the phase P0.170, and no row P0.170 exists. For a product phase,
  `CodebaseReviewGateTests` catches it (a probe with the phase "P18 groups" failed there); a task of track 0 escapes both
  gates. **[Observed]** by a probe of reviewer D.
- **Correction.** Report a task that is Done and whose phase, other than "governance", names no row. **[Recommended]**

## 4 The next planned task

E271 is high, so a task before the next product phase corrects it (`docs/templates.md`, section 7). The next product row of the
lane of the constraints is P11d2 (several parents of a body), which changes the same rule of ADR-0193 item 6; it must not start
on a Document that the follow can already break.

The next task is P0.220: the correction of E271, in the form that the owner chooses in Q1, with an ADR that amends ADR-0227
item 1, and the probes of reviewer A as tests. It changes `JointFollow.cs` or the boolean handlers, and
`AddJointCommandHandler.cs`, so it also corrects E272. Then P11d2.

## 5 Research for that task

- The refusal form: `BooleanStep` and `HoleCommandHandler` read the joints of their operands with `JointTree.HolderOf`, as
  `TranslateCommandHandler` does, and compute the follow before the commit. A refusal keeps the joints true and asks the
  person to remove a joint first. A union of two members of a rigid group is then refused until the person removes the group.
  **[Inferred]**
- The keep form: the follow leaves a joint on its old, consumed body when the new end has a parent or would close a loop. The
  joint then places nothing (as R-0083 describes for a joint of a consumed body), and the window shows it as a joint with no
  body. **[Inferred]**
- P11d2 permits several parents of a body. If its rule comes first, the two parents of the probe P1 are no longer a break,
  but the disagreement of the two values stays. **[Inferred]**

## 6 Recommended approach

1. Merge this review first.
2. Ask Q1, then P0.220 corrects E271 and E272, before P11d2. **[Recommended]**
3. The next task that changes `NativeThreeDEngine.cs` moves the dispatch of the actions into a class that a test drives
   (V246), because each task of the range added to it. A task that changes `DimensionOverlay.cs` corrects V248.
4. The lane of the agent corrects E269 first, now that each query of an agent on the desktop reads the fork. **[Recommended]**

## Questions for the owner

- **Q1 (E271).** A `Union`, a `Subtract` or a hole whose operands carry joints can give the result body two parent joints, or
  close a loop. Which behaviour do you want?
  - A (recommended): refuse such a boolean with a code, and say which joint to remove first. The joints stay true, and the
    person decides.
  - B: do the boolean, and leave each joint that would break the rule on its old, consumed body, where it places nothing.
  - C: wait for P11d2 and permit several parents, and refuse only a loop.
