# Client.Core Architecture

## Purpose
`Client.Core` is the render-side scene kernel (ADR-0009). It is not design truth. It defines the scene model and the draw list that the desktop runtime consumes without bringing native rendering dependencies into shared code.

## What Belongs Here
- Scene/domain types such as `Scene`, `Entity`, `Transform` and `Camera`
- The draw list, the picks and the intents of a person, with no native library

## What Does Not Belong Here
- SDL window management
- Vulkan device setup or render loop code
- ASP.NET Core host configuration

## Dependency Rules
- `Client.Core` may depend on the .NET base class library and other platform-neutral packages.
- `Client.Core` must not depend on `Client.Desktop`.
- `Client.Desktop` is expected to depend on this project when it needs the shared data models.
