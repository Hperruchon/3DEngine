---
id: 0294
title: A name says what the project or the class does
status: Accepted
topic: Process, code
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0030', '0044']
amended-by: []
affects:
  - eng/write-set-check/ProjectNames.cs
  - eng/repo-gates/DiscardedTasks.cs
  - Design.Api.Http/DesignSurface.cs
  - Design.Tests/Diagnostics/DiagnosticsScanner.cs
  - Design.Tests/Governance/DependencyDirectionGateTests.cs
  - Design.Tests/Governance/WriteSetJudgeTests.cs
enforced-by: Design.Tests/Governance/ProjectNamesGateTests.cs
notes: Phase P0.286, TASK-0654. The owner, 2026-12-24 - the list of names in docs/design/registry.md, section 2.1.
---

# ADR-0294 — A name says what the project or the class does

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner decided on 2026-12-24 that a name says what the project does, or the purpose of the class. He accepted the list of
`docs/design/registry.md`, section 2.1. The old names hold the name of the app, and one word, "engine", names three things.

## Decision

1. The list of `docs/design/registry.md`, section 2.1, gives each new name. The projects `Engine.*` become `Design.*`. The projects
   `3DEngine.*` become `Client.*`. A namespace has the name of its project.
2. **The word "client"** names a program that a person or an agent uses. A program that mounts the session is a host. An
   agent on the stream of the events is a subscriber. **The word "engine"** names the design side only.
3. **A name that a file of a person, an exported file or the phone script reads does not change.** Section 2.1 gives the list.
4. **The settings keys are `Design:AssetFolder` and `Design:DocumentFolder`.** A host reads the old key `Engine:...` when the new
   key is absent, so an old settings file still works. This changes the keys of ADR-0030 item 2 and ADR-0044 item 4.
5. **A rule on a path holds for the present names only.** `eng/write-set-check/ProjectNames.cs` holds them. During the rename it held the
   old names too. A branch of before the rename comes in by a merge, and the judge reads this merge with the present names.
6. **A list of files with an absent file is an error.** A filter on a name that no project has finds nothing and passes. So a gate
   that filters on a name first checks that a project has this name.
7. **The native packages** are `Design.Geometry.Manifold.Native` and `Client.Native.DearImGui`. Each one gets a new version, because
   a version is used one time. Nothing is published outside the repository. The package of Manifold keeps its old name
   `Engine.Geometry.Manifold.Native` 3.5.2.2 in the code: the new build has other machine code, because its compilers are newer. A later task changes it (R-0109).
8. A new type never ends with Helper, Manager, Utils, Common or Misc. A test checks it.

## Alternatives considered

- **One merge.** The pipeline builds the judge from `main`, and a package comes only from a run on `main`. One merge cannot do this.
- **The old names stay in the old documents.** A reader then needs two names for one thing. Git keeps each old text.

## Consequences

**Good:** a name says the purpose. No later row of the plan makes a file with an old name.

**Bad:** a link to a line of an old commit has the old path. Each person who has an old build folder must delete it.

**Next:** the name of the app, its data folders and its identity on the phone are another question (B16.1, B16.5).

## History

- 2026-12-25 · TASK-0654 · Accepted during the run (ADR-0289): the owner took the list of names, and another agent reviews the rest.
