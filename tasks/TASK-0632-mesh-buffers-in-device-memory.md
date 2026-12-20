---
id: 0632
title: The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames
status: Done
phase: P0.264
opened: 2026-12-20
depends-on: [0631]
governed-by: [0007, 0017, 0019, 0023, 0025, 0029, 0030, 0061, 0102, 0109, 0163, 0223, 0275, 0284]
writes:
  create:
    - tasks/TASK-0632-mesh-buffers-in-device-memory.md
    - docs/adr/0284-mesh-buffers-in-device-memory.md
    - 3DEngine.ImageTests/DeviceMemoryTests.cs
  modify:
    - tasks/TASK-0632-mesh-buffers-in-device-memory.md
    - tasks/TASK-0631-the-pause-of-the-snapshot-is-measured.md
    - 3DEngine.Vulkan/GpuBuffer.cs
    - 3DEngine.Vulkan/GpuMesh.cs
    - 3DEngine/DesktopSurface.cs
    - 3DEngine/DesktopEngineHost.cs
    - docs/adr/README.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0632 — The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding V15 of the codebase review of 2026-10-13: the GPU reads the vertices of each mesh from the memory of the system at each
frame. Answer 9 of the owner on 2026-12-20 (TASK-0624): A, measure first, then use the memory of the device with a staging copy.

## Goal

A measure of the frames on the desktop, and the meshes in the memory of the device, with the measure before and after.

## Scope

In: the setting `Desktop:Measure`, `GpuBuffer.InDeviceMemory`, its use in `GpuMesh`, ADR-0284 and two tests.

Out: one allocation for many buffers, the wait for an idle device at each consumed body, and a limit of the frames. The measure
shows no need for them now.

## Acceptance criteria

- [x] `--Desktop:Measure=true` writes the lines of the measure of the phone, and a value that is not true or false stops the
  start.
- [x] A buffer in the memory of the device holds the bytes of its staging copy, refuses a read and a write of the CPU, and the
  validation layer gives no message.
- [x] The measure of the octahedron is in ADR-0284 and in the ledger, before and after.
- [x] Each test fails under its injection: the copy left out, and the setting not read.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.616.

## Method

Read `GpuBuffer`, `GpuMesh`, `UiTexture` (which fills an image through a staging buffer and `GraphicsDevice.Submit`),
`PhoneMeasure` and the loop of `DesktopEngineHost`. The measure ran the Release build of the desktop two times with each
`GpuMesh`, in a folder of the scratchpad for the documents.

Self-review: the measure is from one computer with a separate graphics card. The phone has one memory for the CPU and the GPU,
so its gain can be zero; its next measure run tells.

## Progress

- 2026-12-20: opened from answer 9 of TASK-0624, measured, changed, measured again, and closed at v0.616.
- 2026-12-20: run 50630186272 of the branch (`aff3989f`) passed at attempt 1; merged to `main` at `09b86d74`, and run 50630888156 there passed (TASK-0633).
