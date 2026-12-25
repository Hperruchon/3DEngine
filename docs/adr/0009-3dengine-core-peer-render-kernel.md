---
id: 0009
title: Client.Core is a peer render kernel
status: Amended
topic: Boundary, clients
date: 2026-05-11
supersedes: []
superseded-by: []
amends: []
amended-by: ['0022', '0025']
affects:
  - Client.Core/**
enforced-by: Design.Tests/Governance/DependencyDirectionGateTests.cs
---

# ADR 0009 — `Client.Core` is a peer render kernel

## Status

Accepted — 2026-05-11

## Context

CLAUDE.md has flagged `Client.Core` as "pre-architecture POCOs" and "outside the authority graph" since the engine spine was specified in TASK-0001. The decision on its fate has been listed in `docs/CURRENT-STATE.md` as the only pending architectural decision since v0.1, and in `docs/adr/README.md` as the only pending ADR.

`Client.Core` today contains render-side scene types — `Scene`, `Entity`, `Camera`, `Light`, `Transform`, `MeshDefinition`, `MaterialDefinition`, `TextureDefinition` — plus lifecycle abstractions (`IThreeDEngine`, `ISceneLoader`, `IResourceCatalog`) and helpers (`ResourceCatalog`, `SampleSceneFactory`). It is referenced by `Client.Desktop/` (the Vulkan/SDL3 desktop host) and one file in `BlazorApp.Client/`. No `Design.*` project references it.

Three options were considered (per `docs/roadmap.md`, P3):

(a) **Deprecate.** Delete the project. Cost: the Vulkan host and `BlazorApp.Client` lose the types they depend on; each either re-adds them locally (POCO duplication) or those features die. No current need motivates the deletion.

(b) **Fold the POCOs into `Document`** (i.e. into `Design.Contracts`). Cost: large migration, and a direct violation of the V1 clamp "No concrete geometry backend" plus a reversal of ADR 0001 (geometry is abstracted by *capabilities*, not concrete POCOs). It also drags render-side state — textures, lights, camera pose — into the design-truth boundary, where it does not belong.

(c) **Keep `Client.Core` and define its role as a peer render kernel.** Any host that draws can use it. `Design.*` does not reference it; it does not reference `Design.*`. The host owns the link: subscribe to `Design.Core`'s event stream, project events into `Client.Core` state, draw.

Option (c) is the cheapest, matches what the code already does, and crystallises a distinction the rest of the architecture already assumes: design state vs render state.

## Decision

`Client.Core` is a **peer render kernel** to `Design.Core`, not a client and not a pre-architecture artifact. Its scope is render-side scene representation. The boundary between it and `Design.*` is one-way at the behavioural level (events flow out of `Design.Core`, projected into `Client.Core` state by host code) and zero at the reference level (the two kernels are mutually unreferenceable).

### 1. Authority diagram

```
Design.Contracts             Client.Core
(design truth)               (render-side scene kernel)
     │                              │
     ▼                              │
Design.Core                         │
(CommandBus, Document,              │
 events, queries)                   │
     │                              │
     └──────────────┬───────────────┘
                    ▼
                 Clients
    Design.Cli, Design.Api.Http, Client.Desktop, BlazorApp, …
```

Both kernels are independent of each other. Clients reference whichever they need.

### 2. Reference rules

- `Client.Core` has zero project references. (Same rule as `Design.Contracts`.)
- `Design.*` projects (`Design.Contracts`, `Design.Core`, `Design.Cli`, future `Design.Api.Http`) MUST NOT reference `Client.Core`.
- `Client.Core` MUST NOT reference any `Design.*` project.
- A client that renders (today: `Client.Desktop`, `BlazorApp.Client`) MAY reference `Client.Core`.
- A client that does not render (today: `Design.Cli`) MUST NOT reference `Client.Core` — there is no reason for it to.
- `Design.Tests` MUST NOT reference `Client.Core`. The test project `Client.Core.Tests` MAY reference it, and `Client.Vulkan`, and nothing else (ADR-0022).
- The image test project `Client.App.Tests` MAY reference it, and each project that a host that draws references, and that host (ADR-0025).

### 3. Design truth vs render state

|  | Design truth (`Design.*`) | Render state (`Client.Core`) |
|---|---|---|
| What it models | Intent, history, authoritative state | What is drawn on screen |
| Mutated by | Commands via `CommandBus` | Host code, in response to engine events |
| Source of truth? | Yes — replayable, persistable | No — derivable from the event stream |
| Crosses processes? | Yes (HTTP transport in V1.x) | No — render state lives in the host |
| Examples | `Document.Version`, `BodyHandle`, feature ids, command/event log | `Camera` pose, current `Scene` graph |

"Design truth" and "render state" become the canonical vocabulary. Where existing docs (CLAUDE.md, earlier ADRs) say only "truth," the distinction is additive and the existing text still applies.

### 4. How the two kernels connect

The two kernels never share a type. The link is *behavioural*, owned by each rendering host:

1. Host subscribes to `Design.Core`'s event stream (ADR 0005).
2. For each event kind it cares about, the host projects the event into a mutation on its `Client.Core` state. Example: `command.applied` with a new `BodyHandle` in `Outputs` → host adds an `Entity` to its `Scene`.
3. Host draws from `Client.Core`.

This is the projection pattern of ADR 0005 (events are the public surface; clients project them). The projection lives in the host — in `Client.Desktop/`, `BlazorApp.Client/`, or, when a second host arrives, in a shared host-side library. It does NOT live in either kernel. Neither kernel knows about the other.

### 5. Migration

None. No code moves. The decision is documentation:

- CLAUDE.md drops the "pre-architecture" and "Do not touch" framing of `Client.Core`, replacing them with the peer-kernel description and the reference rules of §2.
- `docs/CURRENT-STATE.md` removes ADR-0009 from "Pending decisions."
- `docs/adr/README.md` indexes this ADR and clears the "Pending" entry for ADR-0009.

The existing references (Vulkan host, Blazor client) continue to work unchanged. No `Design.*` project gains a reference. No new diagnostic codes.

## Consequences

- **Two kernels exist.** Future strategic decisions about rendering, asset pipeline, or scene file format live in `Client.Core`'s own ADRs — not in the `Design.*` ADR stream.
- **CLAUDE.md scope shrinks.** The "Do not touch" list loses `Client.Core`. Ordinary additions to it (new render-side types, a real `ISceneLoader`, etc.) are governed by engineering judgement; they do not need an ADR unless they cross a boundary.
- **Host-side projection is real work, deferred.** The host code that subscribes to `Design.Core` events and updates `Client.Core` state does not exist today. It is in scope only when a host needs to *see* what the engine has done — no earlier than P7 (Manifold backend + first geometry command), when there is something for the renderer to draw.
- **`Design.Cli` stays render-free.** This is mechanical: `Design.Cli` does not reference `Client.Core`, and the rules in §2 forbid it from gaining that reference.

## Non-goals

- Folding `Client.Core` types into `Design.Contracts`. Explicitly rejected (option b).
- Removing `Client.Core`. Explicitly rejected (option a).
- Specifying the projection mechanism in detail. The mechanism is host code; the only contract is the event stream (ADR 0005). No new contract is created here.
- A typed adapter library between the kernels. Premature; it would couple them.
- Renaming `Client.Core`. Out of scope.
- Migrating any code today. None moves.

## Validation rules

1. `Design.Contracts.csproj`, `Design.Core.csproj`, `Design.Cli.csproj`, and any future `Design.Api.Http.csproj` MUST NOT contain a `<ProjectReference>` to `Client.Core.csproj`.
2. `Client.Core.csproj` MUST NOT contain a `<ProjectReference>` to any `Design.*` project.
3. The above rules apply transitively. If any `Design.*` project ever pulls in `Client.Core` via NuGet or another path, the dependency-direction gate (CLAUDE.md gates §3) fails.

Mechanical enforcement of these rules is out of phase scope — the dependency-direction gate already lives in CLAUDE.md as a CI gate slot; wiring it to scan project references is its own task.

## Open challenges

- **Shared projection library.** When a second rendering host actually arrives, the projection logic likely wants to be shared between `Client.Desktop` and `BlazorApp.Client`. That suggests a host-side shared library; size it then.
- **Selection / hover state.** Per ADR 0007, UI ephemeral state stays in the client. But "selection in 3D space" feels like it could live in `Client.Core` (so multiple host UIs reuse the type). Today, each host owns its selection. Decide later.
- **Asset pipeline.** `MeshDefinition`, `MaterialDefinition`, `TextureDefinition` are skeletal. A real asset pipeline (streaming, hashing, deduplication, references) is its own design effort, separate from this ADR.

## History

- 2026-10-12 · TASK-0069 · ADR-0022 amends §2: the tests of the render side live in `Client.Core.Tests`,
  and `Design.Tests` references no project of the render side, as the dependency gate already said.
- 2026-10-14 · TASK-0076 · ADR-0025 amends §2: the image test project `Client.App.Tests` may reference
  the render kernel, the projects of a host that draws, and that host.
- 2026-11-09 · TASK-0317 · The owner keeps §2 and §4 (R-0024, answer A): the projection is in the host library
  `Client.App`, which reads `Design.Core` and `Design.Contracts`, and `Client.Core` reads neither.
- 2026-12-25 · TASK-0648 · The light, the materials, the catalogue of resources and `IThreeDEngine` left the project: no program
  used them (ADR-0292). The older texts of this record that name them describe the day of the record.
