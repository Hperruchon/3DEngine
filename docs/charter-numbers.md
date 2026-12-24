# The numbers of the old charter

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The charter of 2026-09-20 had 21 objectives and 16 anti-objectives, and hundreds of passages cite them by number. ADR-0288
replaced that charter on 2026-12-23. Each old number stays valid: this page gives its new place.

- A document that cites an old number keeps its text. If the old text and the new place differ, the new place is correct.
- A new document cites a promise ("promise 4") or a section of [limits.md](limits.md). It gives no new meaning to an old number.
- `Engine.Tests/Governance/ObjectiveReferenceGateTests.cs` reads the numbers here. It fails when a cited old number is absent, and
  when a cited promise does not exist.
- [archive/charter-of-2026-09-20.md](archive/charter-of-2026-09-20.md) holds the complete old text.

The column "State" has three words. "Kept" means that the rule did not change, only its words or its place. "Changed" means that
the owner changed the rule on the date. "Left" means that the charter does not hold it any more, with the reason.

## The objectives

| Old number | Old text, in short | New place | State |
|---|---|---|---|
| 1 | A personal project, separate from work for an employer and from each 3D-printing application. | None. Charter, "Purpose" says: an open-source project where a person can learn | Left 2026-12-24: a charter speaks of the project, and not of a person or a company |
| 2 | An extensible platform for engineering work and scientific work. | Charter, "Purpose": blocks for design, checks, simulation and making | Changed 2026-12-22: the stages of the roadmap say what comes first |
| 3 | The set of parts that a 3D application needs, and not one application. | Charter, "Purpose": blocks, and the Demyr window is a program that joins them | Kept |
| 4 | Each domain keeps its own model. | [limits.md](limits.md), "The rules of construction" | Kept |
| 5 | The first objective is a 3D engine with a Vulkan renderer that a person can understand. | None | Left 2026-12-22: reached at v0.74 |
| 6 | The first demonstration: two boxes, one cut, on the screen. | None; the tests keep the demonstration | Left 2026-12-22: reached at v0.74 |
| 7 | Vulkan is a technical direction and a learning objective. | ADR-0017 | Left 2026-12-22: the choice is made |
| 8 | Windows, Linux, macOS and Android each work, and each one is proved. | Promise 6, and limits.md, "The platforms" | Kept |
| 9 | Each operation works by touch and by mouse. | Promise 8 | Changed 2026-12-22: what a screen shows works by finger and by mouse, and a list names each command with no place in the window |
| 10 | Learning and usefulness are both objectives. | Charter, "Purpose": a person can learn there, and it must also be useful | Changed 2026-12-24: the two are equal |
| 11 | Editable parametric CAD, with assemblies and the checks of their motion. The engine computes no force and no time. | Charter, "Purpose", promise 1 and "The choices of today" | Changed 2026-12-23: we write the calculation of motion |
| 12 | Time is irregular. A milestone ends in one session, and a person can continue it after three weeks. | Charter, "The choices of today", last line | Kept |
| 13 | Scenes become very large. | limits.md, "Limits that the owner reads again" | Left 2026-12-22: only if the owner needs it |
| 14 | Materials, chemistry and DNA are directions. | Promise 1 for the material of a part; limits.md for chemistry and living things | Changed 2026-12-22: the material of a part is in the design |
| 15 | Machine vision comes before materials, chemistry and DNA. | Roadmap, "The stage" gives the order | Left 2026-12-22: phases V0 to V3 exist |
| 16 | Simulation is a long-term ambition. The engine exports, and a free external program computes. | Charter, "The choices of today" | Changed 2026-12-23: we write the simulation, and a free program only checks it in our tests |
| 17 | The command log, the event stream and replay determinism stay. | Promises 1 to 6 | Kept |
| 18 | 2D drawing has a place in the roadmap. Electrical schematics have no date. | The sheets exist (track R); limits.md, "Opened since 2026-12-22" for electricity | Changed 2026-12-23: electricity is in the plan |
| 19 | C# and .NET are the default. Another language is acceptable to learn it. | Charter, "The choices of today" | Changed 2026-12-22: a library in another language is permitted |
| 20 | The project stays open source. | Charter, "Purpose" | Kept |
| 21 | A person and an agent design together. Only the Accept of the person changes the Document in a host that draws. | Promise 7 | Changed 2026-12-22: the person can permit direct changes for one session |

## The anti-objectives

| Old number | Old text, in short | New place | State |
|---|---|---|---|
| 1 | No second source of truth. | Promise 1, and limits.md, "The rules of construction" for the copy of a client | Kept |
| 2 | Never bypass the CommandBus. No business logic in a client. | Promise 2, and limits.md, "The rules of construction" for the preview, the save and the client | Kept |
| 3 | A query never changes state, never writes, never replays and never streams. | Promise 2, and limits.md, "The rules of construction" | Kept |
| 4 | A command lands completely or not at all. A failed feature stays in the list. | Promise 3, and limits.md, "The rules of construction" for a failed step | Kept |
| 5 | Nothing enters the log that a replay cannot reproduce. | Promises 1 and 4, and limits.md, "The rules of construction" | Changed 2026-12-22: a result keeps its source and can be out of date |
| 6 | The two kernels never reference each other, and the kernel knows nothing about topology (HTTP and processes). | Charter, "The choices of today", first line, and limits.md, "The rules of construction" | Kept |
| 7 | Never human-only-operable. | Promise 8, and limits.md, "The rules of construction" | Kept |
| 8 | No privileged client lane. A slow subscriber never stops the authority. | Promise 8, and limits.md, "The rules of construction" | Kept |
| 9 | No universal body type, no automatic conversion, no geometry object on the wire, no silent fallback. | Promise 9, and limits.md, "The rules of construction" | Changed 2026-12-22: a conversion is permitted if the app says so and keeps the original |
| 10 | A command records its backend, and a replay uses it. | Promise 5, and limits.md, "The rules of construction" | Kept |
| 11 | No fillet and no chamfer on an edge chain. | Charter, "The choices of today", and limits.md, "Refused, unless the owner opens it again" | Changed 2026-12-23: rounds and chamfers can meet in a square corner, with one radius for each step |
| 12 | No general NURBS surface, no knot vector, no arbitrary degree. | limits.md, "Refused, unless the owner opens it again" | Changed 2026-12-22: free forms are open, and the general calculation stays refused |
| 13 | No shape healing, and no tolerance on an entity. | Promise 9 for a repair; limits.md, "Refused, unless the owner opens it again" for a tolerance | Changed 2026-12-22: a repair is permitted if the app says so and keeps the original |
| 14 | No general surface intersector, and no exact STEP import. | limits.md: the intersector is refused, and the STEP import is read again | Changed 2026-12-22: the STEP import is read again at the start of the machines |
| 15 | No solver for fluids, dynamics, contact, finite elements or molecules. No mesh generator for analysis. | Charter, "The choices of today", and limits.md for the calculation of air and for chemistry | Changed 2026-12-23: we write motion, ground, shocks and strength, with the mesh that the calculation of strength needs |
| 16 | A replay gives the same result on each supported platform. | Promise 6, and limits.md, "The platforms", with the same sentences | Kept |

## The parts with no number

| Old part | New place | State |
|---|---|---|
| Mission: the engine is the only authority over design truth, an ordered log that a replay reproduces | Promises 1, 2 and 6 | Kept |
| Mission: one surface for each consumer, with no privilege | Promise 8; promise 7 gives the one exception, the Accept of the person | Changed 2026-12-22 |
| Mission: two kernels, never joined | Charter, "The choices of today", first line, and limits.md, "The rules of construction" | Kept. "Material" there meant the look on the screen; the material of a part is in the design |
| Mission: the surface describes itself | limits.md, "The rules of construction" | Kept |
| Mission: a backend changes by replay | None | Left 2026-12-22: it was not true, because a replay uses the recorded backend |
| The long objective | Charter, "Purpose", and roadmap, "The stage" | Left 2026-12-22: the objectives said the same |
| Target consumers | Promise 8, and limits.md, "The rules of construction" for `Engine.Cli`, the handlers and the hosts that draw; ADR-0019 for `Engine.Api.Http` | Kept |
| What exists | `docs/CURRENT-STATE.md` | Left 2026-12-22: a copy of the ledger |
| Direction: the tracks | `docs/roadmap.md` | Left 2026-12-22: a copy of the roadmap |
| The kernel boundary: the surfaces, the curves, the topology, the operations and the tolerance | limits.md, "The geometry" | Kept |
| Deferred: exact booleans with exact arithmetic | limits.md, "The geometry" | Kept: they exist for plane faces only (ADR-0057) |
| Deferred: saved views | limits.md, "Limits that the owner reads again" | Kept |
| Deferred: many clients at the same time, and live collaboration | limits.md, "Limits that the owner reads again" | Kept |
| Deferred: event filtering, and an event schema from a registry | limits.md, "Limits that the owner reads again" | Kept |
| Deferred: a bind to an address other than localhost, and an authentication design | Promise 10, and limits.md, "Limits that the owner reads again" | Kept |
| Deferred: electrical schematics | limits.md, "Opened since 2026-12-22" | Changed 2026-12-23: electricity is in the plan |
| Deferred: materials, chemistry and biological data | Promise 1 for the material of a part; limits.md for the rest | Changed 2026-12-22 |
| Deferred: simulation and analysis in the engine | Charter, "The choices of today" | Changed 2026-12-23 |
| Deferred: a solver for a closed loop of joints | limits.md, "Refused, unless the owner opens it again" | Kept |
| Deferred: a record in the Document of a run of an external program | None | Left 2026-12-23: no external program computes a result. Promise 4 gives the source of a result |
| Deferred: a result in the view, as a played motion or a field on a body | limits.md, "Opened since 2026-12-22" | Changed 2026-12-23 |
| Deferred: the static balance of a pose and the torque at a joint | limits.md, "Opened since 2026-12-22" | Changed 2026-12-23 |
| Deferred: mesh shaders, culling on the graphics processor, and a WebGPU renderer | limits.md, "Limits that the owner reads again" | Kept |
| Deferred: a request that is clearly later work and is absent from the list | limits.md, first list, and charter, "How to decide", rule 4 | Changed 2026-12-22: a request of the owner is accepted by default |
| Scope test, step 1: refuse, give the number and propose another way | Charter, "How to decide", rule 1 | Kept |
| Scope test, step 2: a request for later work needs an ADR and a task first | Charter, "How to decide", rule 3 | Changed 2026-12-22: a clear order of the owner is sufficient |
| Scope test, step 3: read the ledger first, and classify by the effect | limits.md, "The rules of construction" | Kept |
| Scope test, step 3: the request extends the surface and removes nothing | Promise 5, charter, "The choices of today", and `CLAUDE.md`, section "Stop and ask" | Changed 2026-12-22: what other programs read can change its form, but only with a written decision |
| Scope test, step 4: stop and ask, also for the determinism of a replay, the event order and two ADRs that disagree | Charter, "How to decide", rule 2, and `CLAUDE.md`, section "Stop and ask" | Changed 2026-12-23: information that is only added to the files does not need the owner |
| Scope test: the absence of a track is a stop signal | Charter, "How to decide", rules 3 and 4 | Changed 2026-12-22: a clear order of the owner enters the plan |
