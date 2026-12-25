---
id: 0654
title: Each project and each class has a name that says what it does
status: Active
phase: P0.286
opened: 2026-12-25
depends-on: [0648, 0653]
governed-by: [0294]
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

## The plan: three merges

The task stays `Active` until the last merge. One ledger entry comes at the last merge. No other row runs. P0.275 is merged first.

### Merge 1 — the judge and the gates know both names, and the packages get their new name

The commits are on the branch `p0286-names`. The code keeps the old names.

1. Merge `origin/main` into the branch. Run `node eng/rename/rename.js --writes`, and compare it with the block `writes`.
2. Run the quick check, then merge.
3. Wait for the runs "Build Manifold native" and "Build cimgui native for Android" on `main`. Only a run on `main` pushes a package.

### Merge 2 — the rename

Use Git Bash. PowerShell changes the bytes of a package with `>`.

```bash
git switch -c p0286-rename origin/main
git fetch origin native-package/3.5.2.3
git show FETCH_HEAD:Design.Geometry.Manifold.Native.3.5.2.3.nupkg > nuget/Design.Geometry.Manifold.Native.3.5.2.3.nupkg
git fetch origin native-package-cimgui/1.91.6.2
git show FETCH_HEAD:Client.Native.DearImGui.1.91.6.2.nupkg > nuget/Client.Native.DearImGui.1.91.6.2.nupkg
dotnet build-server shutdown
node eng/rename/rename.js
node eng/rename/rename.js            # changes nothing
node eng/rename/rename.js --check    # 0 old names
node eng/rename/rename.js --same HEAD
dotnet build 3DEngine.sln --no-incremental
dotnet build Client.Android/Client.Android.csproj
dotnet test 3DEngine.sln --no-build
node eng/rename/planted-faults.js
dotnet run --project eng/write-set-check -- --staged --task TASK-0654
node eng/quick-check/quick-check.js
```

Then correct by hand each text that the script names, and the texts of the section "By hand". Commit the rename as one commit: a
half of it does not build. Start the app of the PC and the app of the phone. Open an old project with a photo and one with an STL.

### Merge 3 — the old names leave

1. Remove each old name from `eng/write-set-check/ProjectNames.cs`, and its line from the list `PermittedFiles` of
   `ProjectNamesGateTests.cs`. Remove `eng/rename/` from `PermittedFolders`.
2. Delete `eng/rename/`. Run `planted-faults.js` one time before.
3. Write the ledger entry, close the task and mark the row in `done.json`.

## Acceptance criteria

- [ ] Each old project opens with the same drawing and the same bytes. The hash does not change.
- [ ] `rename.js --check` finds no old name outside the permitted places.
- [ ] Each gate of trap 1 of `docs/design/registry.md`, section 2.1, fails on its planted fault after the rename.
- [ ] The counts of the tests change in merge 2 only by the tests of `ProjectNamesGateTests`.
- [ ] The PC and the phone start, and the window shows its text.
- [ ] A type with the planted name `BodyHelper` fails a test.

## Progress

- 2026-12-25: opened on the branch `p0286-names`. Merge 1 and the script are prepared.
- 2026-12-25: the judge, the gate program and the gates know both names.
- 2026-12-25: the two pins give the new package names, 3.5.2.3 and 1.91.6.2.
- 2026-12-25: the settings have the new group, and the old group is still read.
- 2026-12-25: the script of the rename and the gate of the names are in eng/rename/.
