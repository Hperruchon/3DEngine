# The native Manifold build

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

This folder holds the packaging project of the native Manifold payload, the pin of its build, and
the two build scripts. The workflow `.github/workflows/build-manifold-native.yml` and a local build
call the same scripts, so the two recipes cannot differ (TASK-0049).

| File | Use |
|---|---|
| `manifold-ref.txt` | The pin: the Manifold reference and the package version. A push that changes it starts the workflow. |
| `build.sh` | Builds, stages and checks the libraries on Linux and macOS. |
| `build.ps1` | Builds and stages the libraries on Windows. |
| `Design.Geometry.Manifold.Native.csproj` | Packs the libraries of each platform into one NuGet package. |

## Two kinds of build

**A local build is for development and test.** It is fast, and it needs no runner and no sign-in.
Its libraries go into `artifacts/`, which git ignores. A local build never replaces the package in
`nuget/`.

**The official package comes from the workflow.** It builds Windows, Linux and macOS in a clean,
public environment. A run on `main` pushes the package to the branch `native-package/<version>`; a run
on another branch builds and checks, and pushes nothing. A version is immutable: the workflow does not
overwrite a branch that exists. So a new package needs two merges: the change of the pin, which makes
the build on `main` publish the package, and then the package in `nuget/`. Copy the package into `nuget/`,
record its checksums in `THIRD-PARTY-NOTICES.md`, and change the version in
`Design.Geometry.Manifold/Design.Geometry.Manifold.csproj`.

The owner decided this on 2026-10-06. macOS cannot be built on a Windows computer.

## A local build

1. Clone the pinned Manifold source into `artifacts/`. Use the reference of `manifold-ref.txt`:

   ```bash
   git clone --depth 1 --branch v3.5.2 --recurse-submodules --shallow-submodules https://github.com/elalish/manifold artifacts/manifold-src
   ```

2. Build for the platform of this computer.

   On Windows, in PowerShell. Visual Studio must have the C++ tools and a Windows SDK:

   ```powershell
   .\eng\manifold-native\build.ps1 -Source artifacts\manifold-src -Staging artifacts\native\win-x64
   ```

   On Linux, or in WSL with Ubuntu (`wsl --install -d Ubuntu` installs it). Install the tools one
   time with `sudo apt-get install -y cmake g++ git`:

   ```bash
   bash eng/manifold-native/build.sh artifacts/manifold-src artifacts/native/linux-x64
   ```

3. Test the engine against the local libraries. Build the solution, then copy the staged libraries
   over the libraries of the package in the output folder of the tests, and run the native tests:

   ```powershell
   dotnet build 3DEngine.sln
   Copy-Item artifacts\native\win-x64\*.dll Design.Tests\bin\Debug\net10.0\runtimes\win-x64\native\ -Force
   dotnet test Design.Tests\Design.Tests.csproj --no-build --filter "FullyQualifiedName~Manifold"
   ```

   Run `dotnet build 3DEngine.sln --no-incremental` after the test, so that the output folder holds the
   libraries of the package again.

## The checks

`build.sh` fails when a library holds a path of the build machine, or when `libmanifoldc` does not
find `libmanifold` in its own folder. Each failure is also an `::error` line, which the pipeline shows
as a public annotation. Register entries R-0035 and R-0018 give the history of the two defects that
these checks prevent.

## The new name of the package

ADR-0294 gives the package the name `Design.Geometry.Manifold.Native`. The code uses the old package
`Engine.Geometry.Manifold.Native` 3.5.2.2. The branch `native-package/3.5.2.3` holds the new one: run 51720785900 built it from the commit
`42efd26c`. Its files of Windows and Linux have other machine code, because the compilers of the runners are newer (register entry
R-0109). When the new files are accepted, a small task does these steps in Git Bash. PowerShell changes the bytes of a package with `>`.

1. Run `CrossPlatformHashTests` with the new files on Linux and on Windows, and compare the two hashes with those of 3.5.2.2. Decide if
   `CXXABI_1.3.15`, which the new `libmanifold.so` needs, is acceptable. If it is not, pin the runner of Linux and build a new version.
2. See that the folder `~/.nuget/packages/design.geometry.manifold.native/3.5.2.3` is absent. Delete it if it exists: NuGet does not
   read a package again when its cache holds the same version. Never pack a trial package under this number.
3. Take the package before each build:

   ```bash
   git fetch origin native-package/3.5.2.3
   git show FETCH_HEAD:Design.Geometry.Manifold.Native.3.5.2.3.nupkg > nuget/Design.Geometry.Manifold.Native.3.5.2.3.nupkg
   git rm nuget/Engine.Geometry.Manifold.Native.3.5.2.2.nupkg
   ```

4. Change the name and the version in these files: `Design.Geometry.Manifold/Design.Geometry.Manifold.csproj`, `nuget.config`, the two
   comments of `ManifoldGeometryBackend.cs`, `docs/INDEX.md`, and `NativePackageGateTests.cs`, `SupportedPlatformsGateTests.cs`,
   `DependencyDirectionGateTests.cs` and `BackendSelectionTests.cs` of `Design.Tests`. A record that names an old version
   keeps the old name.
5. In `THIRD-PARTY-NOTICES.md`, change the name of the file and its checksum, and each checksum of section 2.2 that differs. Write the
   run and the commit of the build in section 2.1. Say if the binaries have the same bytes as in 3.5.2.2.
   `NativePackageGateTests` compares each checksum with the package.
6. Remove `PermittedPackage` and its use from `ProjectNamesGateTests.cs`, with its test line. The gate then names each old name that
   stays. Correct ADR-0294 item 7, and close R-0109.
7. Build, then compare the checksum of each file of `Design.Tests/bin/Debug/net10.0/runtimes/` with section 2.2. A different checksum
   means that the cache gave another package.
8. When a binary has other bytes, `CrossPlatformHashTests` must give the same hash as before on each platform. To see the hash, set
   `DETERMINISM_HASH_FILE` to the path of a file. A different hash is a different result of an old design: stop, and ask the owner.
