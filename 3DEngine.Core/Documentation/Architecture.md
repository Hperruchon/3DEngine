# 3DEngine.Core Architecture

## Purpose
`3DEngine.Core` is the render-side scene kernel (ADR-0009). It is not design truth. It defines the contracts, scene model, and resource descriptors that the desktop runtime consumes without bringing native rendering dependencies into shared code.

## What Belongs Here
- Engine lifecycle contracts such as `IThreeDEngine`
- Scene/domain types such as `Scene`, `Entity`, `Transform`, `Camera`, and `Light`
- Platform-neutral resource descriptors for meshes, materials, and textures
- Shared services that are safe to use from multiple hosts, such as scene factories, loaders, or in-memory catalogs

## What Does Not Belong Here
- SDL window management
- Vulkan device setup or render loop code
- ASP.NET Core host configuration

## Dependency Rules
- `3DEngine.Core` may depend on the .NET base class library and other platform-neutral packages.
- `3DEngine.Core` must not depend on `3DEngine`.
- `3DEngine` is expected to depend on this project when it needs shared engine contracts or data models.
