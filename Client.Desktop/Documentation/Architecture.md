# 3DEngine Architecture

## Purpose
`Client.Desktop` is the native desktop host for the engine. It owns the executable entry point, the SDL
event loop, and the runtime loop that draws a scene of `Client.Core`.
It draws through `Client.Vulkan`, the first-party Vulkan layer (ADR-0017).

## What Belongs Here
- Application bootstrap and startup flow
- The event loop and the handling of each window event
- The projection of engine events into `Client.Core` state (ADR-0009)

## What Does Not Belong Here
- Shared scene/domain model definitions. These live in `Client.Core`.
- The Vulkan device, the swapchain and the window surface. These live in `Client.Vulkan`.
- The user interface and the actions on a document. These live in `Client.App`.
- The routes of the HTTP surface. These live in `Design.Api.Http`; this project only mounts them.
- Tooling-only editor view models that are not needed by the native runtime

## Dependency Rules
- `Client.Desktop` may depend on `Client.App`, `Client.Core`, `Client.Vulkan`, `Design.Api.Http`, `Design.Contracts`,
  `Design.Core` and `Design.Geometry.Manifold`.
- `Client.Desktop` names no Vulkan package and no SDL package. It receives both bindings through
  `Client.Vulkan`, which holds the only pin of each one.
- No other production project should depend on `Client.Desktop`.
- `Design.Tests/Governance/DependencyDirectionGateTests.cs` checks each rule above.
