---
id: 0654
title: Each project and each class has a name that says what it does
status: Done
phase: P0.286
opened: 2026-12-25
depends-on: [0648, 0653]
governed-by: [0001, 0002, 0004, 0005, 0006, 0007, 0008, 0009, 0010, 0012, 0013, 0014, 0015, 0016, 0017, 0018, 0019, 0020, 0021, 0022, 0023, 0024, 0025, 0026, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0035, 0036, 0037, 0038, 0039, 0040, 0041, 0042, 0043, 0044, 0045, 0046, 0047, 0048, 0049, 0050, 0051, 0052, 0053, 0054, 0055, 0056, 0057, 0058, 0059, 0060, 0061, 0070, 0071, 0072, 0073, 0074, 0075, 0076, 0077, 0078, 0079, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0090, 0091, 0092, 0093, 0094, 0095, 0096, 0097, 0098, 0099, 0100, 0101, 0102, 0103, 0104, 0105, 0106, 0107, 0108, 0109, 0110, 0111, 0112, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0121, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0142, 0143, 0144, 0145, 0146, 0147, 0148, 0149, 0150, 0151, 0152, 0153, 0154, 0155, 0156, 0157, 0158, 0159, 0160, 0161, 0162, 0163, 0164, 0165, 0166, 0167, 0168, 0169, 0170, 0171, 0172, 0173, 0174, 0175, 0176, 0177, 0178, 0179, 0180, 0181, 0182, 0183, 0184, 0185, 0186, 0187, 0188, 0189, 0190, 0191, 0192, 0193, 0194, 0195, 0196, 0197, 0198, 0199, 0200, 0201, 0202, 0203, 0204, 0205, 0206, 0208, 0209, 0210, 0211, 0212, 0213, 0214, 0215, 0216, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0225, 0226, 0227, 0228, 0229, 0230, 0231, 0232, 0233, 0234, 0235, 0236, 0237, 0238, 0239, 0240, 0241, 0242, 0243, 0244, 0245, 0246, 0247, 0248, 0249, 0250, 0251, 0252, 0253, 0254, 0255, 0256, 0257, 0258, 0259, 0260, 0261, 0262, 0263, 0264, 0265, 0266, 0267, 0268, 0269, 0270, 0271, 0272, 0273, 0274, 0275, 0276, 0277, 0278, 0279, 0280, 0281, 0282, 0283, 0284, 0285, 0286, 0287, 0288, 0289, 0290, 0291, 0292, 0293, 0600, 0294]
writes:
  create:
    - tasks/TASK-0654-names-that-say-what-is-done.md
    - docs/adr/0294-names-that-say-what-is-done.md
    - eng/write-set-check/ProjectNames.cs
  modify:
    - .github/workflows/build-cimgui-native.yml
    - .github/workflows/build-manifold-native.yml
    - .github/workflows/ci.yml
    - .github/workflows/rerun-lost-runner.yml
    - 3DEngine.ImageTests/3DEngine.ImageTests.csproj
    - 3DEngine.Tests/3DEngine.Tests.csproj
    - 3DEngine.sln
    - Client.App.Tests/Client.App.Tests.csproj
    - Client.Core.Tests/Client.Core.Tests.csproj
    - Design.Tests/Design.Tests.csproj
    - Design.Tests/Diagnostics/CodeFlow.cs
    - Design.Tests/Diagnostics/CodeFlowTests.cs
    - Design.Tests/Diagnostics/DiagnosticsRegistryGateTests.cs
    - Design.Tests/Diagnostics/DiagnosticsScanner.cs
    - Design.Tests/Governance/AdrEnforcementExistsGateTests.cs
    - Design.Tests/Governance/AdrGateTests.cs
    - Design.Tests/Governance/AffectsCitationGateTests.cs
    - Design.Tests/Governance/BuiltAssemblyReferenceTests.cs
    - Design.Tests/Governance/CodebaseReviewGateTests.cs
    - Design.Tests/Governance/ConstantStrings.cs
    - Design.Tests/Governance/DependencyDirectionGateTests.cs
    - Design.Tests/Governance/DeterminismCallGateTests.cs
    - Design.Tests/Governance/DiagnosticsReserveGateTests.cs
    - Design.Tests/Governance/DocumentPathGateTests.cs
    - Design.Tests/Governance/KeptBooleanCollectionGateTests.cs
    - Design.Tests/Governance/MarkerGateTests.cs
    - Design.Tests/Governance/NativeCrashPatternTests.cs
    - Design.Tests/Governance/NativePackageGateTests.cs
    - Design.Tests/Governance/ObjectiveReferenceGateTests.cs
    - Design.Tests/Governance/OneSystemListTests.cs
    - Design.Tests/Governance/PathPatternWorkTests.cs
    - Design.Tests/Governance/ProjectNamesGateTests.cs
    - Design.Tests/Governance/RegisterGateTests.cs
    - Design.Tests/Governance/RepositoryFiles.cs
    - Design.Tests/Governance/ShippedGateTests.cs
    - Design.Tests/Governance/SupportedPlatformsGateTests.cs
    - Design.Tests/Governance/TaskGovernanceGateTests.cs
    - Design.Tests/Governance/TestAttributeGateTests.cs
    - Design.Tests/Governance/UiLibraryGateTests.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/WriteSetGateTests.cs
    - Design.Tests/Governance/WriteSetJudgeTests.cs
    - Design.Tests/Governance/WriteSetRangeTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Hosting/DispatchSurfaceGateTests.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Http/SchemaEndpointGateTests.cs
    - Design.Tests/ReplayDeterminism/ReplayDeterminismGateTests.cs
    - Directory.Build.targets
    - Engine.Tests/Diagnostics/CodeFlow.cs
    - Engine.Tests/Diagnostics/CodeFlowTests.cs
    - Engine.Tests/Diagnostics/DiagnosticsRegistryGateTests.cs
    - Engine.Tests/Diagnostics/DiagnosticsScanner.cs
    - Engine.Tests/Engine.Tests.csproj
    - Engine.Tests/Governance/AdrEnforcementExistsGateTests.cs
    - Engine.Tests/Governance/AdrGateTests.cs
    - Engine.Tests/Governance/AffectsCitationGateTests.cs
    - Engine.Tests/Governance/BuiltAssemblyReferenceTests.cs
    - Engine.Tests/Governance/CodebaseReviewGateTests.cs
    - Engine.Tests/Governance/ConstantStrings.cs
    - Engine.Tests/Governance/DependencyDirectionGateTests.cs
    - Engine.Tests/Governance/DeterminismCallGateTests.cs
    - Engine.Tests/Governance/DiagnosticsReserveGateTests.cs
    - Engine.Tests/Governance/DocumentPathGateTests.cs
    - Engine.Tests/Governance/KeptBooleanCollectionGateTests.cs
    - Engine.Tests/Governance/MarkerGateTests.cs
    - Engine.Tests/Governance/NativeCrashPatternTests.cs
    - Engine.Tests/Governance/NativePackageGateTests.cs
    - Engine.Tests/Governance/ObjectiveReferenceGateTests.cs
    - Engine.Tests/Governance/OneSystemListTests.cs
    - Engine.Tests/Governance/PathPatternWorkTests.cs
    - Engine.Tests/Governance/RegisterGateTests.cs
    - Engine.Tests/Governance/RepositoryFiles.cs
    - Engine.Tests/Governance/ShippedGateTests.cs
    - Engine.Tests/Governance/SupportedPlatformsGateTests.cs
    - Engine.Tests/Governance/TaskGovernanceGateTests.cs
    - Engine.Tests/Governance/TestAttributeGateTests.cs
    - Engine.Tests/Governance/UiLibraryGateTests.cs
    - Engine.Tests/Governance/UnusedGateTests.cs
    - Engine.Tests/Governance/WriteSetGateTests.cs
    - Engine.Tests/Governance/WriteSetJudgeTests.cs
    - Engine.Tests/Governance/WriteSetRangeTests.cs
    - Engine.Tests/Governance/unused-known-cases.txt
    - Engine.Tests/Hosting/DispatchSurfaceGateTests.cs
    - Engine.Tests/Hosting/DocumentWriteGateTests.cs
    - Engine.Tests/Http/SchemaEndpointGateTests.cs
    - Engine.Tests/ReplayDeterminism/ReplayDeterminismGateTests.cs
    - eng/android/smoke-emulator.sh
    - eng/compare-determinism.js
    - eng/count-tests.js
    - eng/repo-gates/DiscardedTasks.cs
    - eng/repo-gates/PendingTasks.cs
    - eng/repo-gates/Program.cs
    - eng/repo-gates/RepoGates.csproj
    - eng/test-floor.txt
    - eng/write-set-check/Judge.cs
    - eng/write-set-check/Program.cs
    - eng/write-set-check/TaskFiles.cs
    - eng/write-set-check/WriteSetCheck.csproj
    - eng/write-set-cutoff.txt
    - global.json
    - nuget.config
    - nuget/.gitignore
    - nuget/Client.Native.DearImGui.1.91.6.2.nupkg
    - nuget/Design.Geometry.Manifold.Native.3.5.2.3.nupkg
    - nuget/Engine.Geometry.Manifold.Native.3.5.2.2.nupkg
    - nuget/Engine.Native.DearImGui.1.91.6.1.nupkg
    - CLAUDE.md
    - README.md
    - THIRD-PARTY-NOTICES.md
    - .github/CODEOWNERS
    - docs/adr/**
    - docs/design/**
    - docs/fr/**
    - docs/guides/**
    - docs/reviews/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/diagnostics.md
    - docs/glossary.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - docs/templates.md
    - docs/charter-numbers.md
    - docs/android-test-sheet.md
    - docs/demo-stl-test-sheet.md
    - eng/**
    - scripts/**
    - tasks/**
    - 3DEngine/**
    - 3DEngine.Android/**
    - 3DEngine.App/**
    - 3DEngine.Core/**
    - 3DEngine.ImageTests/**
    - 3DEngine.Tests/**
    - 3DEngine.VisionTests/**
    - 3DEngine.Vulkan/**
    - Engine.Api.Http/**
    - Engine.Api.Http.Server/**
    - Engine.Cli/**
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Geometry.Manifold/**
    - Engine.Kernel/**
    - Engine.Tests/**
    - Client.Desktop/**
    - Client.Android/**
    - Client.App/**
    - Client.Core/**
    - Client.App.Tests/**
    - Client.Core.Tests/**
    - Client.OpenCv.Tests/**
    - Client.Vulkan/**
    - Design.Api.Http/**
    - Design.Api.Http.Server/**
    - Design.Cli/**
    - Design.Contracts/**
    - Design.Core/**
    - Design.Geometry.Manifold/**
    - Design.Kernel/**
    - Design.Tests/**
  forbid:
    - docs/CHARTER.md
    - testdata/**
---

# TASK-0654 — Each project and each class has a name that says what it does

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner decided on 2026-12-24 that a name says what is done. `docs/design/registry.md`, section 2.1, gives the accepted list.
ADR-0294 holds the decision. About 300 rows of the plan wait for the new names.

## Goal

The code, the scripts, the pipeline and the documents use the new names only.

## Scope (in)

The row P0.286 of `docs/design/order.md`.

## Scope (out)

- The name of the app, its data folders, its window title and its identity on the phone.
- `3DEngine.sln`, the variables `ENGINE_*` and the form of a saved file.
- A variable or a method that uses the word "engine" for the screen. The row that touches its file changes it.

## The plan: three merges, and a small one for a package

One ledger entry comes at the last merge. No other row runs. The branch of P0.275 gets the names later.

### Merge 1 — the judge and the gates know both names, and the packages get their new name

This merge is on `main` at `a8b71055`. The code keeps the old names. This merge also holds the two groups of settings.

1. Merge `origin/main` into the branch. Run `node eng/rename/rename.js --writes`, and compare it with the block `writes`.
2. Run the quick check, then merge.
3. Wait for the runs "Build Manifold native" and "Build cimgui native for Android" on `main`. Only a run on `main` pushes a package.

### Merge 2 — the rename

Use Git Bash. PowerShell changes the bytes of a package with `>`.

```bash
git fetch origin && git merge --ff-only origin/main    # on the branch p0286-rename
ls -d ~/.nuget/packages/design.geometry.manifold.native/3.5.2.3 ~/.nuget/packages/client.native.dearimgui/1.91.6.2    # both must be absent
git fetch origin native-package-cimgui/1.91.6.2
git show FETCH_HEAD:Client.Native.DearImGui.1.91.6.2.nupkg > nuget/Client.Native.DearImGui.1.91.6.2.nupkg
dotnet build-server shutdown
node eng/rename/rename.js
node eng/rename/rename.js            # changes nothing
node eng/rename/rename.js --check    # 0 old names
node eng/rename/rename.js --same HEAD
dotnet build 3DEngine.sln --no-incremental
dotnet build eng/repo-gates
node eng/rename/rename.js --binaries # 0 faults
dotnet build Client.Android/Client.Android.csproj
dotnet test 3DEngine.sln --no-build
node eng/rename/planted-faults.js
dotnet run --project eng/write-set-check -- --staged --task TASK-0654
node eng/quick-check/quick-check.js
```

**The cache of NuGet.** NuGet does not read a package again when its cache holds the same version. The trial put its packages in the
cache of the PC under the two final numbers, and the review found them. Thus the order is: take the real packages, then build, then
run `--binaries`. It compares each file of the cache, and each file of Manifold in the output of the tests, with `nuget/` and with
section 2.2 of `THIRD-PARTY-NOTICES.md`. If one of the two folders of the cache exists before the first build, delete it. Never pack a
trial package under a number that a real package has or gets.

Then correct by hand each text that the script names, and the texts of the section "By hand". Commit the rename as one commit: a
half of it does not build. Start the app of the PC and the app of the phone. Open an old project with a photo and one with an STL.

**The package of Manifold is not in this merge.** GitHub gave no macOS runner two times (runs 51711961911 and 51717398227). The code keeps
`Engine.Geometry.Manifold.Native` 3.5.2.2, so no binary of Manifold changes, and the determinism hash must stay the same.

The trial used the old binaries in a package with the new name, made with
`dotnet pack` on the PC. Such a package is not a build of GitHub, so it must not go into `main` or stay in the cache.

### By hand

1. **`THIRD-PARTY-NOTICES.md`, section 2.1.** The script changes the tables only. Write the run of the cimgui package.
   The text for the later merge of Manifold is this one, with the true sentence about the bytes:

   > The package version 3.5.2.3 is the fourth build of the Manifold source 3.5.2, with the new name of the package (TASK-0654). The
   > workflow `build-manifold-native.yml` built it in run <run> from the commit `a8b71055` of this repository, and pushed it to the
   > branch `native-package/3.5.2.3`. The workflow `build-cimgui-native.yml` built the package of cimgui in run <run> from the same
   > commit, and pushed it to the branch `native-package-cimgui/1.91.6.2`. The packages before them were
   > `Engine.Geometry.Manifold.Native` 3.5.2.2 and `Engine.Native.DearImGui` 1.91.6.1 (TASK-0196, TASK-0226).

   One of these sentences ends it: "Each binary has the same bytes as in the package before." or "The files <list> have other bytes
   than in the package before, and the other files have the same bytes."
2. **The bytes.** `git diff HEAD -- THIRD-PARTY-NOTICES.md` shows the change of each checksum in sections 2.2 and 2.3. When a file of
   Manifold has other bytes, read the results of `CrossPlatformHashTests` in the complete run of GitHub on each platform. A
   different hash is a different result of an old design: stop, and ask the owner.
3. **The start.** Start `Client.Desktop`, open an old project with a photo and one with an STL, and look at the text, the photo and the
   part. Install the APK, and look at the same things on the phone. The start proves the fonts, whose resource name changes.

4. Read each file that `rename.js --same HEAD` names. Each such change must have a reason in the script.

### Later — the package of Manifold

The register entry R-0109 and `eng/manifold-native/README.md`, section "The new name of the package", give the steps.

### Merge 3 — the old names leave

The judge and the gates know the present names only, and the script and its planted faults left the repository. The commit `42efd26c`
holds them in `eng/rename/`. The choices are in `docs/fr/choix-faits-sans-toi.md`.

## The choices where the row is not clear

1. `RepoGates.csproj` keeps one name, because the pipeline builds it from the judged commit. `DiscardedTasks.cs` reads two names.
2. The package of cimgui has a new version, 1.91.6.2, because a version is used one time. Its binaries have the same bytes.
3. `ImGui.NET` stays at 1.91.6.1. Only the package of the Android library has 1.91.6.2.
4. The program file is `Client.Desktop.exe`. The shortcut and the folder `artifacts/3DEngine` keep the name of the app.
5. `Utils` becomes `SwapChainSupport`.
6. The file name of a decision or of a task does not change, also when it holds an old name.
7. Each document gets the new names, with the ledger, the reviews and the French pages. The exceptions are in `ProjectNamesGateTests.cs`.
8. A setting has the group `Design`. The old group `Engine` is still read, so an old settings file works.

9. ADR-0294 amends ADR-0030 and ADR-0044, because it changes the keys of their settings.

No choice changes the form of a saved file.

## Acceptance criteria

The package of Manifold gets its new name in a later task (R-0109).

- [x] Each old project opens with the same drawing and the same bytes. The hash does not change.
- [x] `rename.js --check` finds no old name outside the permitted places.
- [x] Each gate of trap 1 of `docs/design/registry.md`, section 2.1, fails on its planted fault after the rename.
- [x] The counts of the tests change only by the tests of `ProjectNamesGateTests`, which the program of the gates runs.
- [x] The PC starts, and the window shows its text.
- [x] The phone app starts on the emulator of GitHub (run 51720785837).
- [x] A type with the planted name `BodyHelper` fails a test.

## Outcome

Status: Done · v0.646. See the ledger entry v0.646.

## Method

Mechanical: a script moved the files and changed the names, and its second run changed nothing.
Judgement: the choices above. The package of Manifold is apart: its new files of Windows and Linux have other machine code.
Weakest: the script left the lines of the plan that name P0.286, so three rows after it kept old names. Merge 3 corrects them, and the
gate reads these lines now.
History: the new judge does not know the old names. A scratch copy
of a branch of before the rename changed two gate files and the contracts at their old paths, then took `main`. The judge passed the
old commit and refused the merge, because the merge changes the files at their new paths. On `main`, the pipeline builds the judge from
the first commit of the range.
Self-review: another agent read the script and ADR-0294 before merge 1, and it found one high fault (trial packages in the cache of
NuGet) and two names that stayed. Each one is corrected. The author read the difference of merge 3 one time.

## Progress

- 2026-12-25: opened on the branch `p0286-names`. Merge 1 and the script are prepared.
- 2026-12-25: the judge, the gate program and the gates know both names.
- 2026-12-25: the two pins give the new package names, 3.5.2.3 and 1.91.6.2.
- 2026-12-25: the settings have the new group, and the old group is still read.
- 2026-12-25: the script of the rename and the gate of the names are in eng/rename/.
- 2026-12-25: `main` at v0.645 is in the branch.
- 2026-12-25: the count of the tests is correct.
- 2026-12-25: the trial found four forms of an old name that the script did not know; `planted-faults.js` plants 17 faults, and each gate fails.
- 2026-12-25: the last trial passes: build, 4377 tests, quick check and `--check`. The 20 planted faults ran on the trial before it, which differs only in texts.
- 2026-12-25: two statements of this file are corrected.
- 2026-12-25: merge 1 is on `main` at `a8b71055`. The findings of the review for merge 2 are in the script and in this file.
- 2026-12-25: GitHub gave no macOS runner to the build of the Manifold package. A change of the pin file starts it again.
- 2026-12-25: the package of Manifold leaves merge 2. It gets its new name in a small merge.
- 2026-12-25: the rename is made (merge 2). Build, Android build, 4382 tests, quick check and 20 planted faults pass. The determinism hash is the same as on `main`. The PC opens an old project with an STL mesh and one with an image; the phone was not started.
- 2026-12-25: the old names left the judge, the gates and `eng/rename/`. The new Manifold package stays out: its files of Windows and Linux have other machine code.
- 2026-12-25: the task is done.
