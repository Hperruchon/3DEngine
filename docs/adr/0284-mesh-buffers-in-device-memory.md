---
id: 0284
title: The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames
status: Accepted
topic: Rendering, clients
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - 3DEngine.Vulkan/GpuBuffer.cs
  - 3DEngine.Vulkan/GpuMesh.cs
  - 3DEngine/DesktopSurface.cs
  - 3DEngine/DesktopEngineHost.cs
  - 3DEngine.ImageTests/DeviceMemoryTests.cs
enforced-by: 3DEngine.ImageTests/DeviceMemoryTests.cs
notes: Phase P0.264, TASK-0632. Finding V15 of the codebase review of 2026-10-13; the owner, 2026-12-20, answer 9 A.
---

# ADR-0284 — The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding V15 of the codebase review of 2026-10-13: `GpuBuffer` takes the first memory type that the host sees. On a computer with
a separate graphics card that is the memory of the system, so the GPU reads each vertex over the bus at each frame. The owner
answered A on 2026-12-20 (TASK-0624): measure first, then use the memory of the device with a staging copy.

## Decision

1. The setting `Desktop:Measure` (true or false, false by default) runs the measure of the phone (`PhoneMeasure`, TASK-0505) in
   a new part document of the desktop, with no home screen. It writes its lines to the standard error. A value that is not true
   or false stops the start with the exit code of a setting that is not valid.
2. `GpuBuffer.InDeviceMemory` makes a buffer in the memory of the device. The data goes through a staging buffer that the host
   sees, and one copy that the call waits for (`GraphicsDevice.Submit`). The CPU cannot read or write that buffer, and a read
   or a write throws.
3. `GpuMesh` puts its vertices, its indices and its edge lines in the memory of the device. The buffers that the CPU writes at
   each frame (the user interface, the overlay) and the buffer of a readback stay in the memory that the host sees.

## Measure

The computer of the owner (NVIDIA GeForce RTX 4070 SUPER, Windows, Release build), two runs of `--Desktop:Measure=true` for each
build. The frames of the box, the cylinder and the octahedron of 297,992 triangles: before, a median of 0.8 ms and a 95th
percentile of 1.0 ms to 1.1 ms; after, a median of 0.6 ms and a 95th percentile of 0.7 ms. The upload of the octahedron took 13 ms
to 17 ms before and 14 ms to 15 ms after. The frames of the box and the cylinder alone did not change (0.5 ms to 0.6 ms).

## Alternatives considered

- Keep the memory that the host sees. The gain is small at the size of today, but it grows with the count of triangles, and the
  phone and a computer with a separate card read the same code.
- One allocation for many buffers (V15 names it too). No measure shows a need for it now.

## Consequences

- An upload of a mesh waits for its copy on the queue of the graphics. The upload of the octahedron did not get slower.
- The phone runs the same code. Its measure (step 12 of the test sheet of the phone) gives its numbers at the next run.

## History

- 2026-12-20 · TASK-0632 · Created.
