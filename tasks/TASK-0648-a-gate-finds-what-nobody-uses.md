---
id: 0648
title: A gate finds the code and the documents that nobody uses
status: Active
phase: P0.284
opened: 2026-12-25
depends-on: [0640]
governed-by: [0004, 0005, 0007, 0008, 0009, 0010, 0014, 0015, 0017, 0018, 0019, 0020, 0021, 0023, 0024, 0025, 0027, 0029, 0030, 0032, 0033, 0034, 0035, 0036, 0037, 0038, 0039, 0041, 0043, 0045, 0050, 0054, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0094, 0096, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0137, 0138, 0139, 0140, 0141, 0153, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0181, 0184, 0187, 0188, 0191, 0193, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0225, 0226, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0247, 0254, 0255, 0257, 0264, 0265, 0266, 0268, 0277, 0279, 0281, 0286, 0289, 0291, 0292]
writes:
  create:
    - tasks/TASK-0648-a-gate-finds-what-nobody-uses.md
    - docs/adr/0292-a-gate-finds-what-nobody-uses.md
    - Engine.Tests/Governance/UnusedGateTests.cs
    - Engine.Tests/Governance/unused-known-cases.txt
  modify:
    - tasks/TASK-0648-a-gate-finds-what-nobody-uses.md
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/PhoneFiles.cs
    - 3DEngine.App/Ui/DesktopUi.Image.cs
    - 3DEngine.App/Ui/DesktopUi.Remove.cs
    - 3DEngine.App/Ui/DesktopUi.Sheet.cs
    - 3DEngine.App/Ui/DesktopUi.SheetPage.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/SketchText.cs
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine.Core/Abstractions/IResourceCatalog.cs
    - 3DEngine.Core/Abstractions/IThreeDEngine.cs
    - 3DEngine.Core/Documentation/Architecture.md
    - 3DEngine.Core/Gizmo/TranslateGizmo.cs
    - 3DEngine.Core/Models/Camera.cs
    - 3DEngine.Core/Models/Entity.cs
    - 3DEngine.Core/Models/Light.cs
    - 3DEngine.Core/Models/MaterialDefinition.cs
    - 3DEngine.Core/Models/MeshDefinition.cs
    - 3DEngine.Core/Models/Scene.cs
    - 3DEngine.Core/Models/TextureDefinition.cs
    - 3DEngine.Core/Services/ResourceCatalog.cs
    - 3DEngine.Core/Sketching/SketchTool.cs
    - 3DEngine.ImageTests/PendingChipTests.cs
    - 3DEngine.ImageTests/ShelfLoopWindowTests.cs
    - 3DEngine.Vulkan/ImageRenderer.cs
    - 3DEngine.Vulkan/Window.FileDialog.cs
    - 3DEngine/Documentation/Architecture.md
    - CLAUDE.md
    - Engine.Api.Http/WebSockets/Subscriber.cs
    - Engine.Contracts/Document.cs
    - Engine.Contracts/Requirements/RequirementRecord.cs
    - Engine.Core/Exact/LengthTolerance.cs
    - Engine.Core/Features/Dependants.cs
    - Engine.Core/Geometry/RecordingBackend.cs
    - Engine.Core/IdempotencyCache.cs
    - Engine.Core/InMemoryEventSink.cs
    - Engine.Core/Sketch/FeatureGraph.cs
    - Engine.Geometry.Manifold/Native/ManifoldNative.cs
    - Engine.Tests/Diagnostics/DiagnosticsScanner.cs
    - Engine.Tests/Governance/RepositoryFiles.cs
    - Engine.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0009-3dengine-core-peer-render-kernel.md
    - docs/adr/0096-the-camera-of-the-session-has-z-up.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/roadmap.md
    - docs/templates.md
  forbid:
    - docs/CHARTER.md
---

# TASK-0648 — A gate finds the code and the documents that nobody uses

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner said on 2026-12-24 that no unused code and no unused document stays (`docs/design/order.md`, section 5.1). No check read
this rule.

## Goal

Code that no program uses, and a document with no row in `docs/INDEX.md`, make the quick check fail.

## Scope

In: the gate, its list of known cases, the removal of the code that nobody uses, and the rows of three documents in the index.

Out: the code that only a test uses. It stays in the list of the known cases. The unused scripts, and the old documents (P0.285).

## Acceptance criteria

- [x] A planted method with no caller, a planted method that only a test calls and a planted document with no row each fail.
- [x] A new name in the list fails, except "used by row X" with an open row. A Done row fails.
- [x] No code with no user at all is left.

## What left, and the search before it

A search of each name in the whole repository (C#, scripts, workflow files, project files, documents) found no other use, except
the texts that this task corrects. The repository has no XAML. The calls of reflection in the engine and in the window name none of these items.

| Project | What left |
|---|---|
| `3DEngine.Core` | `IResourceCatalog`, `ResourceCatalog`, `MeshDefinition`, `MaterialDefinition`, `TextureDefinition`, `IThreeDEngine`, `Light`, `LightType`, `Scene.Lights`, `Entity.MaterialId`, `Entity.Id`, `Camera.UpAxis`, `SketchPicture.Empty`, one method `Unit` of `TranslateGizmo.View` |
| `3DEngine.App` | `PhoneFiles.Folder`; in the window `OpenImagesLabel`, `SketchLineLabel`, `CloseRemoveCard`, `CloseSheetPad`, `KeepAligned`, `SheetProposalShown`, `SketchText.Rows` |
| `3DEngine.Vulkan` | `ImageRenderer.Holds`, `Window.OpenFile` with one filter |
| `Engine.Contracts` | `Document.HasSketch` (internal), `RequirementReference.Kinds` (ADR-0292, item 8) |
| `Engine.Core` | `LengthTolerance.ReferenceLength`, `Dependants.Kinds`, `RecordingBackend.Made`, `IdempotencyCache.Capacity`, `InMemoryEventSink.Capacity`, `FeatureGraph.Creates` |
| `Engine.Api.Http`, `Engine.Geometry.Manifold` | `Subscriber.IsLagged`, the import `manifold_meshgl64_num_tri` |
| Tests | `ShelfWindow.Propose`, `DiagnosticsScanner.CodeStart`, `RepositoryFiles.ParseTask`, `PendingChipTests.Portrait` |

`docs/design/registry.md` gives the removal of `IThreeDEngine` to P0.286. It leaves now, because nobody uses it.

## Outcome

See the ledger entry v0.641.

## Method

Mechanical: the search of each name, the removals and the rows of the index.
Judgement: a property or a field counts as code, and a test is no program. The two rules are in ADR-0292.
Weakest: a name of a package has no binding. An unused member with a common name can pass when its type has a user.
Self-review: another agent reviewed the difference and planted about 40 faults. It accepted ADR-0292, with item 8. Its high finding (a
class passed when one member had a common name) and its two medium findings are corrected. `docs/design/registry.md` still names
`IThreeDEngine` as work of P0.286: the row P0.286 finds it gone.

## Progress

- 2026-12-25: opened on the branch `p0284-unused-gate`.
- 2026-12-25: one review by another agent, and its findings are corrected. Main taken at v0.634.
- 2026-12-25: main at v0.640 is in the branch. Done at v0.641.
