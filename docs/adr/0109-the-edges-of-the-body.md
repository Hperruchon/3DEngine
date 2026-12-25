---
id: 0109
title: The edges of a body are lines, and the selected body is transparent with dashed hidden edges
status: Amended
topic: Rendering, clients
date: 2026-11-10
supersedes: []
superseded-by: []
amends: ['0029']
amended-by: ['0121', '0129', '0187']
affects:
  - 3DEngine.App/SceneRenderer.cs
  - 3DEngine.App/SessionBodies.cs
  - 3DEngine.Vulkan/EdgeLines.cs
  - 3DEngine.Vulkan/EdgePipeline.cs
  - 3DEngine.Vulkan/GpuMesh.cs
  - 3DEngine.Vulkan/RenderPipeline.cs
  - 3DEngine.Vulkan/Shaders/edge.vert
  - 3DEngine.Vulkan/Shaders/edge.frag
  - 3DEngine.Vulkan/Shaders/highlight.frag
  - 3DEngine.ImageTests/BodyEdgesImageTests.cs
enforced-by: 3DEngine.ImageTests/BodyEdgesImageTests.cs
---

# ADR-0109 — The edges of a body are lines, and the selected body is transparent with dashed hidden edges

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-11-10 the owner accepted the proposal `e4ded768:docs/proposals/2026-11-10-gaps-to-the-render.md` (each recommended
answer). Gap G2 and slice S2: in the renders Mix 1 to Mix 4 the edges of a body are bright lines, the selected body is
transparent with an orange outline, its hidden edges are dashed, and a soft shadow is on the ground under it. At v0.318 the
window draws a solid shaded body with no edge line, and the highlight of ADR-0029 item 2 tints the selected body over its
shaded draw.

The renderer has the triangles of each body (the query `GetTessellation`, ADR-0024). The edges of `GetFaces` (ADR-0077)
are in the client for the values, but the renderer does not read them. The phone uses the same renderer, and a Vulkan
device can have no wide lines.

## Decision

1. **The source of the edges.** The edges are the feature edges of the triangles of the body: an edge of a triangle with
   one triangle only, with more than two, or with two whose normals differ by more than 30 degrees. Two vertices at the
   same position are one vertex, and a triangle of zero area adds no edge (ADR-0121). So the twelve edges of a box
   show, and the seams between the facets of a cylinder do not. The renderer finds them one time for each mesh: at the
   upload for a mesh of at most 100 000 triangles, and on the thread pool for a larger mesh, which draws its lines from a
   later frame (ADR-0121). The lines are presentation, as the tessellation is (ADR-0007, determinism rule 6): the
   Document and the log hold none. The limit is a constant cosine, so no transcendental function runs.
   ADR-0129 item 4 amends this item: a triangle whose area is zero within 1e-9 of the square of its longest side adds no
   edge, and a side of one triangle with a chain of collinear sides of one triangle each from end to end is one edge.
2. **The lines.** Each live, visible body draws its edges as lines of a fixed width in pixels: 1.5 pixels, near white,
   with a soft border of one pixel. Each edge is two triangles, and the shader `edge.vert` gives them their width on the
   screen, so the pass needs no wide lines. A line comes nearer to the eye by 0.2 percent of its depth, so it wins the depth
   test against the faces of its body. A line writes no depth.
3. **The selected body (amends ADR-0029 item 2).** The selected body has no opaque draw. Its depth goes first with no
   colour, then the highlight tints its visible faces as a transparent orange fill (alpha 0.25) over what is behind it. Its
   hidden edges, behind the stored depth, are dashed lines of 2 pixels in the colour of the selection (6 pixels on, 6
   pixels off). Its visible edges are solid lines of 2 pixels in the same colour. The other bodies, their edges and the
   images draw before the selected body, so a body behind it shows through it.
   ADR-0187 item 9 amends this item: while a preview of a proposal shows, the colour of the selection is the accent of the
   theme (#30eaff), for the edges and for the fill. The renderer gives the colour of the fill to `highlight.frag`.
4. **The order of a frame.** Each body but the selected one, the images, the edges of those bodies, then the depth, the
   fill, the hidden edges and the visible edges of the selected body, then the overlay.
5. **The cost.** An edge takes 192 bytes on the GPU. A body with more than 100 000 feature edges draws no lines, so an
   imported scan with many creases does not take more than about 18 MiB. On the computer of the owner (2026-11-10), a box
   and a cylinder at 1440 by 900 with the box selected gave a median frame of 22.2 ms before and 22.2 ms after, with the
   copy to the CPU; the difference is below the noise. The search of the edges of a mesh of one million triangles takes
   about 0.3 to 0.5 s, one time, on the thread pool (ADR-0121).
   TASK-0505 (phase R35, register entry R-0061) measured the S23 Ultra of the owner (2026-12-03), with the extra "measure" of
   step 12 of the test sheet of the phone, at 1440 by 3088 pixels. A box and a cylinder with the box selected: the time in
   `Render` has a median of 1.3 ms and a 95th percentile of 4.9 ms over 300 frames. An octahedron of 297,992 triangles (the
   limit of an STL file) goes up in 109 ms with no lines; the search of its 2316 edges takes 949 ms on the thread pool, and
   its second upload with the lines 16 ms. With its lines, the box and the cylinder: a median of 1.6 ms and a 95th
   percentile of 4.0 ms. The frame interval is the same as the time in `Render` within 0.1 ms, so the swapchain does not
   wait for the display (mailbox), and the interval does not give the refresh rate. The phone is fast enough, so the limit
   of 100 000 edges stays. A first run of the same day gave the same values, but its frames of the octahedron started
   before its lines were up; TASK-0505 corrected the measure.
6. **The shadow.** The soft shadow under the selected body waits. The scene has no ground plane to receive it, and the
   ground of the render comes with R18a (ADR-0108). A later slice can add it after R18a.

## Consequences

**Good:** the body shows its edges as in the render, also on a phone, with no feature of the device that the S23 Ultra can
lack. A test reads the pixels on each edge of a box, so a pass that draws nothing fails the build.

**Bad:** the edges are the creases of the triangles, not the edges of the faces of the kernel: a fillet with a soft
crease shows no edge, and a coarse curve can show a seam. A silhouette of a curved body (the outline of a sphere) is not
an edge, so it has no line. The selected body loses its shade, so its form shows only through its edges and its fill. The
frame time on the phone was not measured until TASK-0505 (item 5); R-0061 is closed.

## History

- 2026-11-10 · TASK-0333 · The record, from slice S2 of the proposal of 2026-11-10 and the answers of the owner.
- 2026-11-10 · TASK-0333 · Shipped at v0.322.
- 2026-11-11 · TASK-0345 · Amended by ADR-0121: the edges of a mesh of more than 100 000 triangles are found on the
  thread pool (finding V167), and a triangle of zero area adds no edge (finding V166).
- 2026-11-14 · TASK-0356 · ADR-0129 item 4 amends item 1: a T-vertex with no sliver, two T-vertices side by side and a
  turned T-vertex add no line (finding V175 of the codebase review of 2026-11-14).
- 2026-11-26 · TASK-0470 · ADR-0187 item 9 amends item 3: while a preview shows, the selected body has the accent of the
  theme, and the colour of the fill comes from the draw.
- 2026-12-03 · TASK-0505 · Item 5 (phase R35, register entry R-0061): the frame times and the upload of a large mesh on the
  S23 Ultra; the limit of edges stays.
