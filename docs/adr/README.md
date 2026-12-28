# Architectural Decision Records

This index is the entry point for ADRs. Read the ones that the field `governed-by` of your task
names. Do not read all of them.

## Status legend

- **Accepted** — in force. The text agrees with the code.
- **Amended** — a later ADR gives the reason for a change, see "Amended by". This record holds the current decision.
- **Superseded** — replaced by a later ADR; do not apply. `docs/INDEX.md` gives the commit that holds the record.
- **Proposed** — not yet accepted; informational.
- **Withdrawn** — the author took a proposal back, or the owner took back a decision that no later ADR replaces; do not apply. `docs/INDEX.md` gives the commit that holds the record.
- **Rejected** — the project examined the proposal and refused it; do not apply.

## Index

| # | Title | Status | Topic | Amends | Amended by |
|---|---|---|---|---|---|
| [0001](0001-kernel-abstraction-capabilities.md) | Geometry kernel abstraction by capabilities | Amended | Boundary, geometry | — | 0282 |
| [0002](0002-headless-first-cli-as-canonical-client.md) | Headless-first; CLI as canonical client | Accepted | Workflow, clients | — | — |
| [0004](0004-engine-runtime-is-authority.md) | Engine Runtime is the authoritative controller | Accepted | Boundary, authority | — | — |
| [0005](0005-event-stream-and-replay.md) | Event stream and replay protocol | Amended | Contracts, observability | — | 0242 |
| [0006](0006-command-execution-model.md) | Command execution model | Amended | Contracts, runtime | — | 0008, 0020, 0031 |
| [0007](0007-ui-ephemeral-state-boundary.md) | UI ephemeral state boundary | Amended | Boundary, clients | — | 0242 |
| [0008](0008-command-query-event-triad.md) | Command, query and event triad with structured results | Amended | Contracts | 0006 | 0020 |
| [0009](0009-3dengine-core-peer-render-kernel.md) | Client.Core is a peer render kernel | Amended | Boundary, clients | — | 0022, 0025, 0317 |
| [0010](0010-subscription-reset-snapshot-format.md) | subscription.reset snapshot format | Amended | Contracts, observability | — | 0020, 0015 |
| [0012](0012-geometry-backend-wiring.md) | Geometry backend wiring | Amended | Boundary, geometry, contracts | — | 0018, 0021, 0028, 0015, 0033, 0037, 0045, 0051, 0071, 0112, 0181, 0192, 0282, 0297 |
| [0013](0013-command-query-schema-declaration.md) | Command and query schema declaration | Amended | Contracts, observability | — | 0060, 0885 |
| [0014](0014-manifold-native-interop.md) | Manifold backend native-interop posture | Accepted | Boundary, geometry, native-interop | — | — |
| [0015](0015-command-log-persistence.md) | The document file | Amended | Persistence, contracts | 0010, 0012 | 0071, 0188, 0296 |
| [0016](0016-handler-declared-construction.md) | Handler-declared command and query construction | Accepted | Contracts, clients | — | — |
| [0017](0017-first-party-vulkan-layer.md) | The first-party Vulkan layer | Amended | Boundary, rendering | — | 0022, 0025, 0061 |
| [0018](0018-tessellation-capability.md) | The tessellation capability | Accepted | Geometry, contracts, rendering | 0012 | — |
| [0019](0019-hybrid-deployment-topology.md) | The hybrid deployment topology | Amended | Clients, deployment | — | 0024, 0223 |
| [0020](0020-document-version-meaning.md) | The meaning of the document version | Accepted | Contracts, runtime, observability | 0006, 0008, 0010 | — |
| [0021](0021-operand-consumption.md) | Operand consumption and the live body set | Amended | Contracts, geometry, observability | 0012 | 0028, 0031, 0033, 0037, 0297 |
| [0022](0022-first-render-pipeline.md) | The first render pipeline | Amended | Rendering, boundary | 0009, 0017 | 0025 |
| [0023](0023-camera-depth-and-draw-list.md) | The camera, the depth and the draw list of the renderer | Amended | Rendering | — | 0024, 0026, 0096, 0137, 0140, 0317 |
| [0024](0024-in-process-events-and-body-origin.md) | The events of a session in its host, and the origin of a body in double precision | Accepted | Rendering, clients | 0019, 0023 | — |
| [0025](0025-observe-a-cut.md) | The first demonstration, a device with no window, and an image test | Amended | Rendering, boundary | 0009, 0017, 0022 | 0029, 0094 |
| [0026](0026-intent-layer.md) | Device-tagged pointer samples, an intent layer, and a parity test of touch and mouse | Amended | Rendering, clients | 0023 | 0027, 0029, 0032, 0034, 0038, 0041, 0241, 0309 |
| [0027](0027-text-and-panels.md) | Text and panels through Dear ImGui, drawn by a first-party renderer | Amended | Rendering, clients | 0026 | 0029, 0061, 0072, 0091, 0802 |
| [0028](0028-body-name-and-visibility.md) | The name and the visibility of a body | Amended | Contracts, geometry | 0012, 0021 | 0037, 0049, 0297, 0879 |
| [0029](0029-selection-and-hide-gestures.md) | The selection, the hide gestures and the frame of the camera in the desktop | Amended | Rendering, clients | 0025, 0026, 0027 | 0034, 0053, 0075, 0109, 0124, 0309 |
| [0030](0030-document-file-in-the-desktop.md) | The document file in the desktop and for an agent | Amended | Persistence, deployment | — | 0061, 0071, 0080, 0090, 0102, 0294 |
| [0031](0031-undo-and-redo.md) | Undo and redo as commands of the log | Amended | Contracts, runtime | 0006, 0021 | 0032, 0033, 0037, 0045, 0051, 0071, 0080, 0188 |
| [0032](0032-numeric-pad-and-evaluator.md) | The numeric pad, the expression evaluator and the keys of undo and redo | Amended | Clients, rendering | 0026, 0031 | 0034, 0076, 0098, 0878 |
| [0033](0033-sketch-model.md) | The sketch model in the engine | Amended | Contracts, sketch | 0012, 0021, 0031 | 0035, 0045, 0051, 0052, 0297 |
| [0034](0034-sketch-tools.md) | The sketch tools of the desktop | Amended | Clients, sketch | 0026, 0029, 0032 | 0041, 0053, 0085, 0096 |
| [0035](0035-sketch-solver.md) | The constraint solver of a sketch | Amended | Sketch, determinism | 0033 | 0052, 0156 |
| [0036](0036-extrude-of-a-sketch-profile.md) | The extrude of a closed profile of a sketch | Amended | Contracts, geometry, sketch | — | 0037, 0040, 0050, 0051, 0052 |
| [0037](0037-rebuild-of-an-extrude.md) | The rebuild of an extrude after an edit of its sketch | Amended | Contracts, geometry, sketch | 0012, 0021, 0028, 0031, 0036 | 0039, 0049, 0055, 0191, 0401 |
| [0038](0038-translate-gizmo.md) | The translate gizmo of the desktop | Amended | Rendering, clients | 0026 | 0199, 0240, 0241 |
| [0039](0039-chain-of-a-consumed-extrude.md) | The rebuild of the chain of a consumed extrude | Amended | Geometry, sketch | 0037 | 0049, 0051, 0054, 0055, 0112 |
| [0040](0040-extrude-of-curves.md) | The extrude of a profile with arcs and circles | Amended | Geometry, sketch | 0036 | 0050 |
| [0041](0041-snap-of-a-sketch-tap.md) | The snap of a tap of the sketch | Accepted | Clients, sketch | 0026, 0034 | — |
| [0042](0042-vision-library.md) | The vision library and its place | Amended | Vision, boundary | — | 0047, 0103 |
| [0043](0043-textured-quad.md) | An image on a flat rectangle of the scene | Accepted | Rendering, vision | — | — |
| [0044](0044-asset-store.md) | The store of the assets of an account | Amended | Vision, persistence | — | 0083, 0294, 0826 |
| [0045](0045-image-on-a-datum.md) | An image on a datum, and its calibration | Amended | Contracts, vision | 0012, 0031, 0033 | 0083, 0297 |
| [0046](0046-image-in-the-desktop.md) | The image of a datum in the desktop | Accepted | Rendering, vision, clients | — | — |
| [0047](0047-contour-proposal.md) | The proposal of a contour and its accept as a sketch | Accepted | Vision, clients | 0042 | — |
| [0048](0048-stl-export.md) | The STL export of the live bodies | Amended | Persistence, clients | — | 0083, 0197, 0401 |
| [0049](0049-edit-of-an-extrude-distance.md) | The edit of the distance of an extrude | Accepted | Geometry, feature graph, clients | 0028, 0037, 0039 | — |
| [0050](0050-exact-predicates.md) | The exact predicates of the profile of a sketch | Accepted | Geometry, sketch, determinism | 0036, 0040 | — |
| [0051](0051-references-and-datum-on-a-face.md) | The references to the elements of a feature, and a datum on a face | Amended | Contracts, feature graph, sketch | 0012, 0031, 0033, 0036, 0039 | 0052, 0053, 0059, 0112, 0297 |
| [0052](0052-edge-and-vertex-references-in-a-sketch.md) | The edges and the vertices of a feature as references in a sketch | Accepted | Contracts, feature graph, sketch | 0033, 0035, 0036, 0051 | — |
| [0053](0053-desktop-sketch-on-a-face.md) | The desktop starts a sketch on a face, and draws a sketch on a datum of the Document | Amended | Desktop, sketch, feature graph | 0029, 0034, 0051 | 0059 |
| [0054](0054-ordered-feature-list.md) | The ordered feature list, a fold of the log | Amended | Feature graph, runtime | 0039 | 0055, 0245, 0246, 0609 |
| [0055](0055-regeneration.md) | The regeneration of the features after an edit | Amended | Feature graph, geometry, runtime | 0037, 0039, 0054 | 0059 |
| [0056](0056-dimension-overlay.md) | The dimension overlay of the desktop | Amended | Desktop, renderer | — | 0125, 0174, 0234 |
| [0057](0057-planar-subtract-in-the-owned-kernel.md) | The exact planar subtract of the owned kernel, with the provenance of each face | Amended | Kernel, geometry, determinism | — | 0058, 0181 |
| [0058](0058-the-engine-reads-the-owned-kernel.md) | The engine reads the owned kernel for the faces of a body | Amended | Kernel, geometry, queries | 0057 | 0059, 0112, 0181, 0288, 0295 |
| [0059](0059-references-by-the-identity-of-a-face.md) | The references by the identity of a face, and a datum on a face that a cut removed | Amended | Kernel, feature graph, sketch | 0051, 0053, 0055, 0058 | 0112 |
| [0060](0060-unit-kind-in-the-command-schema.md) | The unit kind of each number parameter in the command schema | Amended | Contracts, clients | 0013 | 0071, 0112, 0226, 0287, 0604 |
| [0061](0061-android-platform.md) | Android is a platform of the program, with the person on the phone and no surface | Amended | Platform, clients, rendering | 0017, 0027, 0030 | 0208 |
| [0070](0070-step-export-of-the-owned-kernel.md) | The STEP export of the planar faces of the owned kernel | Amended | Kernel, persistence, clients | — | 0898 |
| [0071](0071-container-model.md) | The container model, a part or an assembly of references at a fixed version | Amended | Contracts, persistence | 0012, 0015, 0030, 0031, 0060 | 0297 |
| [0072](0072-the-drawing-code-is-a-library.md) | The drawing code of a host is a library with no surface | Accepted | Rendering, clients, platform | 0027 | — |
| [0073](0073-the-phone-cuts-and-keeps-its-document.md) | The person cuts a body in the panel, and the phone keeps its document through the background | Amended | Clients, platform | — | 0079, 0219 |
| [0074](0074-the-probe-of-determinism-is-in-the-engine.md) | The probe of the determinism hash is a part of the engine, and the phone runs it | Amended | Determinism, platform | — | 0290 |
| [0075](0075-a-second-tap-selects-the-face.md) | A second tap on the selected body selects the face under the point | Amended | Clients, selection | 0029 | 0077, 0100 |
| [0076](0076-the-cylinder.md) | The cylinder is a primitive of plane facets | Amended | Geometry, kernel | 0032 | 0174 |
| [0077](0077-a-tap-near-an-edge-selects-the-edge.md) | An edge is named by its two faces, and a tap near an edge of the selected face selects it | Amended | Clients, selection, kernel | 0075 | 0100 |
| [0078](0078-the-theme-of-the-redesign.md) | The desktop and the phone take the theme "Proposed (harmonized)" of the redesign | Amended | Clients, rendering | — | 0091, 0108 |
| [0079](0079-the-activity-may-start-again.md) | The activity of the phone may start again in its process | Amended | Clients, platform | 0073 | 0219 |
| [0080](0080-the-fixed-controls-of-the-redesign.md) | The title of the document, Undo, Redo and the status line are fixed controls of the redesign | Amended | Clients, rendering | 0030, 0031 | 0308 |
| [0081](0081-the-tool-ring-of-the-redesign.md) | The tools of the selected body are the segments of a ring that follows it | Amended | Clients, rendering | — | 0086, 0101, 0108, 0113, 0116, 0119, 0132, 0174, 0309 |
| [0082](0082-the-values-on-the-edges-of-the-redesign.md) | A value that a command changes sits on the edge of the selected body that it measures | Amended | Clients, rendering | — | 0115, 0146 |
| [0083](0083-the-mesh-body-and-the-stl-import.md) | An STL file opens as a mesh body of a new part, through one import command | Amended | Geometry, contract, clients | 0044, 0045, 0048 | 0102, 0127, 0182, 0209, 0222 |
| [0085](0085-the-sketch-under-its-body.md) | The active sketch of a live extrude moves out of its body, and the camera stays | Amended | Clients, rendering | 0034 | 0120 |
| [0086](0086-the-tools-of-the-sketch-on-the-ring.md) | While a sketch is active, the ring holds the tools of the sketch | Amended | Clients, rendering | 0081 | 0120, 0309 |
| [0089](0089-the-cone-the-sphere-and-the-torus-are-closed-meshes.md) | The cone, the sphere and the torus are closed meshes that the engine makes | Accepted | Geometry, kernel | — | — |
| [0090](0090-the-answer-of-a-save-lists-its-warnings.md) | The HTTP answer of a save lists its warnings | Accepted | Surface, persistence | 0030 | — |
| [0091](0091-the-fonts-of-the-redesign.md) | The interface draws with Instrument Sans, and a value on an edge with JetBrains Mono | Amended | Clients, rendering | 0027, 0078 | 0800 |
| [0092](0092-an-agent-proposes-and-the-person-accepts.md) | An agent proposes commands, and the person accepts or rejects them | Amended | Surface, clients | — | 0107, 0108, 0110, 0111, 0113, 0130, 0133, 0134, 0135, 0136, 0177, 0185, 0187, 0188, 0217, 0218, 0220, 0223, 0242, 0243, 0251 |
| [0094](0094-a-framed-part-fills-45-percent-of-the-picture.md) | A framed part fills 45 % of the half picture, as in the render of the mix | Accepted | Clients, rendering | 0025 | — |
| [0096](0096-the-camera-of-the-session-has-z-up.md) | The camera of the session has the z axis up, as the render of the mix draws a part | Accepted | Clients, rendering | 0023, 0034 | — |
| [0098](0098-the-command-line.md) | The command line at the upper right runs the commands of the state with Control and K | Amended | Clients, rendering | 0032 | 0101, 0108, 0113, 0119, 0120, 0127, 0128, 0308 |
| [0100](0100-a-path-line-from-the-document-to-the-selection.md) | A path line from the document to the selection, and the rows of the document | Amended | Clients, selection | 0075, 0077, 0102 | 0101, 0138, 0174, 0229, 0307, 0308 |
| [0101](0101-a-focus-on-one-body.md) | A focus on one body is a state of the client that draws one body and writes nothing to the log | Accepted | Clients, selection | 0081, 0098, 0100 | — |
| [0102](0102-a-project-in-any-folder.md) | The window opens and saves a project in any folder, through the dialogs of the system | Amended | Persistence, clients | 0030, 0083 | 0100, 0106, 0174, 0205, 0800 |
| [0103](0103-the-vision-library-stays-in-the-spike-on-opencvsharp5.md) | The vision library stays in the spike, on OpenCvSharp5 | Accepted | Vision | 0042 | — |
| [0104](0104-the-history-arc.md) | The history arc shows the steps that made the selected body | Amended | Clients, rendering | — | 0116, 0119, 0123, 0130, 0172, 0309 |
| [0105](0105-the-values-on-the-edges-of-an-active-sketch.md) | The values of an active sketch show on its edges | Amended | Clients, rendering | — | 0115 |
| [0106](0106-open-project-shows-an-stl-file-too.md) | "Open project..." shows an STL file too, and an STL file goes to the import | Amended | Persistence, clients | 0102 | 0224 |
| [0107](0107-the-arc-of-a-proposal-is-in-the-free-room.md) | With no ring of a body, the arc of a proposal is in the room right of the panel | Amended | Clients | 0092 | 0310 |
| [0108](0108-the-look-of-the-render.md) | The window has the look of the render, an almost black ground and outlined controls with no fill | Amended | Clients, rendering | 0078, 0081, 0092, 0098, 0113 | 0150, 0186, 0229, 0307 |
| [0109](0109-the-edges-of-the-body.md) | The edges of a body are lines, and the selected body is transparent with dashed hidden edges | Amended | Rendering, clients | 0029 | 0121, 0129, 0187 |
| [0110](0110-a-proposal-shows-each-value-on-its-chip.md) | A proposal shows each value that it changes on the chip of that value | Amended | Clients, surface | 0092 | 0114, 0115, 0130 |
| [0111](0111-a-proposal-takes-its-own-taps-and-commands.md) | A proposal takes its own taps, its own command identifiers and its own steps | Amended | Surface, clients | 0092 | 0114, 0135, 0310 |
| [0112](0112-a-command-turns-a-body.md) | A command turns a body by a quaternion about the origin of the Document | Amended | Contracts, geometry | 0012, 0039, 0051, 0058, 0059, 0060 | 0114, 0191 |
| [0113](0113-the-layout-at-each-phone-size-and-small-window.md) | The layout keeps each control in the display and free for a tap at each phone size and in a small window | Amended | Clients, layout | 0081, 0092, 0098 | 0108, 0114, 0163, 0172, 0221 |
| [0114](0114-the-findings-of-the-review-of-2026-11-10.md) | A turn refuses a quaternion of very small parts, a proposal shows an angle in degrees, and an accept holds less | Accepted | Geometry, clients | 0110, 0111, 0112, 0113 | — |
| [0115](0115-the-values-as-in-the-render.md) | A value shows three decimals on a pill on its dimension line, outside the outline of the body | Accepted | Clients, rendering | 0082, 0105, 0110 | — |
| [0116](0116-the-ring-takes-a-tap-only-on-its-labels.md) | Only the icon and the label of a segment of a body ring take a tap, and the ring fades while the view moves | Amended | Clients, input | 0081, 0104 | 0309 |
| [0118](0118-the-2d-drawing-of-a-part.md) | The 2D drawing of a part has a date, and its work starts with a flat view | Amended | Charter, drawing | — | 0153, 0162, 0288, 0400 |
| [0119](0119-the-ring-and-the-history-arc-as-in-the-render.md) | The ring gives Edit sketch and Rename in the span of four segments, and the history arc is a bright line with its nodes on it | Amended | Clients, rendering | 0081, 0098, 0104 | 0122, 0123, 0261 |
| [0120](0120-the-sketch-as-in-the-render.md) | The rows of a sketch are its constraints and the body it makes, its ring holds Next point and Extrude, and its plate has a label | Accepted | Clients, sketch | 0085, 0086, 0098 | — |
| [0121](0121-the-edges-of-a-large-mesh-are-found-on-the-thread-pool.md) | The edges of a mesh of more than 100 000 triangles are found on the thread pool | Accepted | Rendering, clients | 0109 | — |
| [0122](0122-dimensions-is-a-segment-of-the-ring.md) | Dimensions is a segment of the ring of a body | Amended | Clients, rendering | 0119 | 0246, 0261, 0309 |
| [0123](0123-the-sketch-that-made-a-body-is-found-along-the-first-input.md) | The sketch that made a body is found along the first input, and the history keeps it after the six newest steps | Accepted | Clients, rendering | 0104, 0119 | — |
| [0124](0124-the-selection-after-a-hide-and-the-hidden-bodies-in-the-status-line.md) | The selection after a hide, and the hidden bodies in the status line | Amended | Clients, rendering | 0029 | 0129, 0229, 0308 |
| [0125](0125-each-dimension-says-what-it-measures.md) | Each dimension says what it measures, on a plate outside its box, and no control covers it | Amended | Clients, rendering | 0056 | 0129, 0187, 0234 |
| [0126](0126-assemblies-with-joints-and-geometric-checks.md) | Assemblies with joints and their geometric checks have a date after P10c, and a load check follows them | Amended | Charter, assembly | — | 0157, 0191, 0207, 0288 |
| [0127](0127-the-fixed-controls-and-the-status-as-in-the-render.md) | The row of the anchors holds Undo, Redo and the step of Undo, and the status gives the log, the agent and the save | Amended | Clients, rendering | 0083, 0098 | 0129, 0138, 0222, 0229, 0308 |
| [0128](0128-a-value-typed-in-the-command-line-goes-to-its-pad.md) | A value typed in the command line goes to the pad of its value, through the evaluator | Accepted | Clients, rendering | 0098 | — |
| [0129](0129-the-findings-of-the-review-of-2026-11-14.md) | The list of the hidden bodies fits the display, a stuck plate stays at its place, and a step text follows its command | Accepted | Clients, rendering | 0109, 0124, 0125, 0127 | — |
| [0130](0130-the-proposal-in-the-window-as-in-the-render.md) | A proposal shows its values in the rows, a pending node on the history arc, a glow on the edges and Undo after an accept | Amended | Clients, rendering | 0092, 0104, 0110 | 0188, 0310 |
| [0132](0132-the-labels-of-the-corner-ring.md) | A label of the corner ring is drawn smaller until it lies on no other label and fits inside the display | Amended | Clients, rendering | 0081 | 0309 |
| [0133](0133-the-caption-of-a-proposal-on-its-arc.md) | The caption of a proposal is on the band of its arc, and the command lines under the arc lie on no chip | Amended | Clients, rendering | 0092 | 0134, 0136, 0310 |
| [0134](0134-the-arc-of-a-proposal-right-of-the-rows.md) | The arc of a proposal moves right of the rows of the selected body, and its lines keep off the tools of the ring | Amended | Clients, rendering | 0092, 0133 | 0152, 0310 |
| [0135](0135-the-arc-of-a-proposal-on-a-portrait-display.md) | On a portrait display the arc of a proposal is at the top, and a sheet of its lines is under it | Amended | Clients, rendering | 0092, 0111 | 0141, 0310 |
| [0136](0136-the-arc-ends-before-the-tools-and-the-caption-wraps.md) | The arc of a proposal ends before each tool of the ring, and the whole caption under it wraps | Amended | Clients, rendering | 0092, 0133 | 0139, 0218, 0310 |
| [0137](0137-the-flat-views-of-the-camera.md) | The camera has six flat views with no perspective, and the command line gives each one | Amended | Rendering, clients | 0023 | 0138, 0139, 0140, 0141 |
| [0138](0138-the-controls-of-the-flat-views.md) | A button "Views" opens a net of the six flat views and the 3D view, and the keys 1, 3, 7 and 0 give them | Amended | Clients | 0100, 0127, 0137 | 0166, 0167, 0168, 0222, 0232, 0308, 0309 |
| [0139](0139-a-sketch-leaves-a-flat-view-and-no-tool-hides-under-the-arc.md) | A sketch leaves a flat view, and a tool under an end of the arc of a proposal hides while the proposal waits | Amended | Clients, rendering | 0136, 0137 | 0152, 0310 |
| [0140](0140-frame-in-the-free-part-of-the-scene.md) | Frame fits the bodies in the free part of the scene, and the centre of the picture moves there | Amended | Rendering, clients | 0023, 0137 | 0145, 0166 |
| [0141](0141-the-scale-and-the-depth-of-a-flat-view.md) | A flat view has a scale of its own and a far plane behind the box, and the rows of a portrait proposal stay under the middle | Accepted | Rendering, clients | 0135, 0137 | — |
| [0142](0142-the-edges-of-a-view-outside-the-kernel.md) | The visible and the hidden edges of a view are computed outside the owned kernel, from its faces and its edges | Amended | Kernel, drawing | — | 0143 |
| [0143](0143-the-circles-of-a-view.md) | A view shows the circle of the design for a curved side, and an end seen from the side as one line | Amended | Kernel, drawing | 0142 | 0144, 0145, 0147, 0164 |
| [0144](0144-the-ellipses-and-the-outline-of-a-view.md) | An end at a slant to the view is an ellipse, and the outline of a cylinder and a cone comes from its axis | Amended | Kernel, drawing | 0143 | 0145, 0164 |
| [0145](0145-the-place-of-a-line-along-the-axis.md) | A line of a curved side keeps its place along the axis, an axis within 1e-9 of the view is along it, and Frame leaves a window at the right | Amended | Kernel, drawing, clients | 0140, 0143, 0144 | 0147 |
| [0146](0146-a-value-shows-where-its-length-is-true.md) | In a flat view a value shows only where its length is true, and row R22 splits into four slices | Amended | Clients, drawing | 0082 | 0148, 0149 |
| [0147](0147-an-end-within-1e-9-of-across-the-view.md) | An end within 1e-9 of across the view is one line on its diameter | Accepted | Kernel, drawing | 0143, 0145 | — |
| [0148](0148-the-reference-of-a-chain.md) | A line that closes a chain of the design shows its reference in parentheses, and each value keeps its row in each view | Amended | Clients, drawing | 0146 | 0149, 0151 |
| [0149](0149-a-size-that-no-constraint-fixes.md) | The solver finds the lengths that the constraints fix, and a flat view shows a length that no constraint fixes in amber | Amended | Kernel, clients, drawing | 0146, 0148 | 0151, 0154 |
| [0150](0150-the-command-key-of-macos.md) | On macOS the Command key gives the modifier of the shortcuts, and the command line shows "Cmd K" | Accepted | Clients, input | 0108 | — |
| [0151](0151-a-size-on-the-line-of-a-shown-value.md) | A free size or a reference on the line of a value that the view shows does not show again | Accepted | Clients, drawing | 0148, 0149 | — |
| [0152](0152-the-arc-on-a-small-landscape-display.md) | On a small landscape display the arc of a proposal is right of the rows on a smaller ring, and each part of a proposal hides the tools under it | Amended | Clients, rendering | 0134, 0139 | 0310 |
| [0153](0153-the-sheet-in-the-document.md) | A drawing sheet is one record of the Document, with its views and its dimensions, and small commands change it | Amended | Contracts, drawing | 0118 | 0155, 0158, 0165, 0169, 0179, 0297 |
| [0154](0154-the-fixed-lengths-from-one-elimination.md) | The status and the fixed lengths of a sketch come from one elimination, and the product J·Jᵀ takes the columns with a value | Amended | Kernel | 0149 | 0156, 0164, 0173 |
| [0155](0155-the-views-of-a-sheet.md) | A view of a sheet has an exact frame, a scale and a place on the paper, and GetSheet gives its lines on the paper | Amended | Drawing | 0153 | 0164, 0165, 0167, 0168, 0169, 0171, 0179 |
| [0156](0156-the-rank-of-a-sketch-at-each-size.md) | The rank of a sketch comes from the rows of its Jacobian at unit length, so the freedom and the fixed lengths do not depend on its size | Amended | Sketch | 0035, 0154 | 0164 |
| [0157](0157-the-foundations-and-the-order-of-the-assembly-track.md) | The assembly track has shared foundations, the checks and the preview of a proposal come before the joints, and the model of a move waits for a measure | Amended | Assembly, agent | 0126 | 0162, 0191, 0193, 0207, 0209, 0237, 0239, 0288 |
| [0158](0158-the-dimensions-of-a-sheet.md) | A dimension of a sheet shows a length or a radius of a sketch or the distance of an extrude, and a read gives its value from the design or "lost" | Amended | Drawing | 0153 | 0165 |
| [0159](0159-the-svg-export-of-a-sheet.md) | A sheet exports as one SVG file in millimetres of the paper, from the read GetSheet, with exact arcs and the value of each dimension | Amended | Drawing, export | — | 0164, 0165, 0169, 0179, 0203 |
| [0160](0160-the-dxf-export-of-a-sheet.md) | A sheet exports as one DXF file of release 12, from the read GetSheet, with arcs as bulges and ellipses as arcs within 0.001 mm | Amended | Drawing, export | — | 0164, 0165, 0169, 0179 |
| [0161](0161-the-pdf-export-of-a-sheet.md) | A sheet exports as one PDF file of version 1.4, from the read GetSheet, with arcs as Bézier curves within 0.001 mm | Amended | Drawing, export | — | 0165, 0169, 0179 |
| [0162](0162-the-workflow-of-the-2d-views.md) | A person sees and designs the 2D views of a part in the window and on a sheet page, with the section view, the centre lines and the title block of ISO 7200 | Accepted | Drawing, window | 0118, 0157 | — |
| [0163](0163-the-desktop-window-resizes-and-maximizes.md) | The desktop window resizes and maximizes, down to a minimum size, and the layout follows each step of a drag | Amended | Clients, layout | 0113 | 0172 |
| [0164](0164-the-findings-of-the-review-of-2026-11-17.md) | A view of a frame of any length gives the curves of the design, the files of a sheet guard each number and each name, and the analysis of a sketch keeps its time | Amended | Drawing, sketch | 0143, 0144, 0154, 0155, 0156, 0159, 0160 | 0173 |
| [0165](0165-the-hidden-and-centre-lines-of-a-view.md) | Each view of a sheet has a flag for its hidden lines and one for its centre lines, the read gives the centre lines, and a whole circle reads as a diameter | Amended | Contracts, drawing | 0153, 0155, 0158, 0159, 0160, 0161 | 0169 |
| [0166](0166-the-lines-of-the-sheet-in-a-flat-view.md) | A flat view of the window shows the lines of the sheet on a light paper, with the switch "Lines" and the key L, and Frame fills the free part | Amended | Drawing, window | 0138, 0140 | 0309 |
| [0167](0167-add-a-view-to-a-sheet-from-the-window.md) | A person adds the flat view or the standard views to a sheet from the window, at the place of the projection and the scale that fits, and ScaleSheetView changes the scale | Amended | Drawing, window | 0138, 0155 | 0168 |
| [0168](0168-the-sheet-page.md) | A sheet page replaces the scene with the paper of a sheet, where a tap on a view gives its actions, a drag keeps the alignment with one MoveSheetViews, and a tap on the paper places a view | Amended | Drawing, window | 0138, 0155, 0167 | 0170, 0171, 0177 |
| [0169](0169-the-section-view-of-a-sheet.md) | A section of a sheet is a view with a cut plane, a parent and a letter, and the read gives its hatch, its cut line and its label | Amended | Contracts, drawing | 0153, 0155, 0159, 0160, 0161, 0165 | 0171 |
| [0170](0170-export-a-sheet-from-the-window.md) | The sheet page and the command line export a sheet as PDF, SVG or DXF through the save dialog of the system, off the frame thread | Accepted | Drawing, window, export | 0168 | — |
| [0171](0171-the-section-action-of-the-sheet-page.md) | On the sheet page a person cuts a view with "Section", a look and two taps, and the page draws the section as the files do | Accepted | Drawing, window | 0155, 0168, 0169 | — |
| [0172](0172-the-layout-of-small-windows-and-of-each-state.md) | The layout of small windows and of each state, down to 360 by 560 | Amended | Clients, layout | 0104, 0113, 0163 | 0174 |
| [0173](0173-a-lost-runner-gets-one-automatic-re-run.md) | A run of CI whose only failures are faults of the GitHub service gets one automatic re-run, and no time limit decides a test that passes | Accepted | Pipeline | 0154, 0164 | — |
| [0174](0174-the-tools-of-the-part-on-the-ring-and-a-structure-view.md) | The tools of the part on the ring, a file menu, and a structure view in the place of the panel | Amended | Clients, layout | 0056, 0076, 0081, 0100, 0102, 0172 | 0184, 0232, 0308, 0309 |
| [0176](0176-put-a-value-on-a-sheet-from-the-window.md) | "Put on sheet" in the pad of a value of a flat view places that value on the view of the sheet with the same frame | Accepted | Drawing, window | — | — |
| [0177](0177-the-proposal-of-the-agent-on-the-sheet-page.md) | The sheet page shows a proposal of the agent as amber boxes of views and amber values before the accept | Accepted | Drawing, window | 0092, 0168 | — |
| [0179](0179-the-title-block-of-a-sheet.md) | A sheet holds the fields of the title block of ISO 7200, SetSheetTitle gives them, and the frame shows the block, the symbol of the projection and the centring marks | Accepted | Contracts, drawing | 0153, 0155, 0159, 0160, 0161 | — |
| [0180](0180-the-measure-queries-of-plane-faces.md) | The measure queries GetMassProperties, GetDistance and GetAngle read the exact solid of the owned kernel and the curve of the design | Accepted | Kernel, queries | — | — |
| [0181](0181-the-union-and-the-intersection-of-two-bodies.md) | The union and the intersection of two bodies, in the form of the subtract | Accepted | Kernel, geometry, commands | 0012, 0057, 0058 | — |
| [0182](0182-the-pair-check-at-one-position.md) | The pair check CheckInterference at one position, from the exact solids of the owned kernel | Amended | Kernel, queries, assembly | 0083 | 0188, 0192, 0194, 0206, 0210, 0225, 0239, 0253, 0254 |
| [0183](0183-the-connectors-of-a-body.md) | The query GetConnectors gives the named datums of a body and the implicit frames of its faces | Accepted | Kernel, queries, assembly | — | — |
| [0184](0184-the-section-view.md) | The section view of the window, a cut of each body by a plane with a cap | Accepted | Clients, rendering | 0174 | — |
| [0185](0185-the-preview-of-a-proposal-on-a-fork.md) | The preview of a proposal on a fork of the Document, a replay of a copy of its log off the serial lock | Amended | Surface, agent | 0092 | 0187, 0188, 0220, 0247, 0249 |
| [0186](0186-the-soft-light-of-the-ground.md) | The ground of the scene has the soft light of the render, lighter at the middle and darker at the corners | Accepted | Clients, rendering | 0108 | — |
| [0187](0187-the-preview-of-a-proposal-in-the-window.md) | The preview of a proposal in the window, the new shapes in dashed amber lines with a switch and a panel of the differences | Amended | Clients, agent | 0092, 0109, 0125, 0185 | 0188, 0218, 0246, 0247, 0249, 0310 |
| [0188](0188-the-accept-after-a-preview-and-the-group-in-the-log.md) | The accept after a preview compares the result and applies a proposal as one group of steps, which the log holds and one Undo reverses | Amended | Contracts, surface, agent | 0015, 0031, 0092, 0130, 0182, 0185, 0187 | 0190, 0206, 0229 |
| [0189](0189-the-lists-of-the-sheets-and-of-the-bodies.md) | The queries GetSheets and GetBodies give the live sheets and the live bodies of the Document in the order of the log | Amended | Surface, agent | — | 0192 |
| [0190](0190-the-reversal-of-a-failed-group-is-marked-in-the-log.md) | The reversal of a failed group is an Undo with the group of the proposal, and it puts nothing on the redo list | Accepted | History, agent | 0188 | — |
| [0191](0191-the-placement-of-a-body.md) | A body has a placement, a turn and an offset, and the command PlaceBody sets it, so a move changes no shape | Amended | Contracts, geometry, assembly | 0037, 0112, 0126, 0157 | 0193 |
| [0192](0192-the-bodies-of-the-snapshot-and-of-the-check-in-the-order-of-the-log.md) | The snapshot of the events and CheckInterference give the live bodies in the order of the log | Accepted | Contracts, events, assembly | 0012, 0182, 0189 | — |
| [0193](0193-the-joints-of-a-part.md) | A joint connects two bodies of a part in a tree with no solver, and its commands place the child and each body under it | Amended | Contracts, geometry, assembly | 0157, 0191 | 0194, 0209, 0227, 0228, 0231, 0232, 0235, 0237, 0249, 0259, 0807, 0893 |
| [0194](0194-the-loose-state-the-intended-pairs-and-the-snap-by-connectors.md) | A joint is tight or loose, each joint is an intended pair of the check, and PlaceByConnectors places a child one time | Amended | Contracts, geometry, assembly | 0182, 0193 | 0227, 0239, 0807 |
| [0195](0195-the-travel-of-a-pivot.md) | The query CheckTravel turns a pivot from limit to limit in memory and gives its first contact, with a step that passes no contact | Amended | Kernel, queries, assembly | — | 0196, 0206, 0239, 0619, 0807 |
| [0196](0196-the-exact-sweep-of-a-slider.md) | CheckTravel moves a slider from limit to limit by one exact sweep, the first vertex on a face or edge on an edge | Amended | Kernel, queries, assembly | 0195 | 0206, 0239, 0611 |
| [0197](0197-the-role-of-a-body-and-the-print-export.md) | A body has a role, print, context or excluded, and the print export gives one checked STL file for each part to print | Amended | Contracts, export, assembly | 0048 | 0401, 0817, 0876 |
| [0198](0198-the-hole-command.md) | The command Hole makes a round hole of a diameter and a depth, blind or through, on a plane face at a point, as one step of the log | Accepted | Kernel, commands | — | — |
| [0199](0199-a-joint-in-the-window.md) | A joint in the window, a turn handle on a pivot, the pad of the angle, and the first contact of the travel on the arc of the limits | Amended | Rendering, clients, assembly | 0038 | 0240, 0241 |
| [0200](0200-the-order-of-assembly-along-the-axes.md) | The query CheckAssemblyOrder gives an order in which each part leaves along one of the six axis directions, or the parts that no such move takes out | Amended | Kernel, queries, assembly | — | 0206, 0283, 0305, 0611, 0618, 0620, 0859 |
| [0201](0201-the-envelope-beyond-a-reference-face.md) | The query CheckEnvelope gives the largest extent of the taken bodies beyond a reference face, over the travel of a joint | Amended | Kernel, queries, assembly | — | 0807 |
| [0202](0202-the-turn-and-the-snap-of-a-body-in-the-window.md) | The turn of a body about the axis of the view and the snap of a body to a body by two faces, in the window | Amended | Rendering, clients, assembly | — | 0212, 0261 |
| [0203](0203-the-dimension-line-and-the-proposed-places-of-a-sheet.md) | The line of a dimension of a sheet, with the ends of its edge and the flag true length, and the places that the engine proposes for an agent | Amended | Drawing, queries, agent | 0159 | 0258 |
| [0204](0204-the-command-line-on-a-document-file-and-one-backend-choice.md) | The command line on a document file, an unknown command name through the bus, and one choice of the backend | Accepted | Command line, hosts | — | — |
| [0205](0205-project-files-on-the-phone.md) | Project files on the phone through a private working file | Amended | Persistence, phone | 0102 | 0605 |
| [0206](0206-the-pair-check-of-bodies-with-holes.md) | The pair check of bodies with holes joins the tiles of each face, walks a tree of boxes, and counts its tests as they run | Amended | Kernel, queries, assembly | 0182, 0188, 0195, 0196, 0200 | 0611, 0619 |
| [0207](0207-the-geometry-of-a-motion-in-the-engine-and-its-physics-outside.md) | The geometry and the physics of a motion, and the two hexapod robots as validation cases | Amended | Assembly, simulation | 0126, 0157 | 0288, 0600 |
| [0208](0208-the-four-supported-platforms-of-a-replay.md) | The four supported platforms of a replay and the proof of each one | Amended | Determinism, charter | 0061 | 0288 |
| [0209](0209-the-connector-of-a-mesh-body.md) | The connector of a mesh body is a frame from a mode and nine numbers in the frame of the body | Amended | Contracts, assembly | 0083, 0157, 0193 | 0228 |
| [0210](0210-the-class-of-a-mesh-pair-from-crossings.md) | The class of a pair with a mesh body comes from the crossings of the boundaries and one test of a point inside, before the exact intersection | Amended | Kernel, queries, assembly | 0182 | 0239 |
| [0211](0211-the-urdf-export-of-the-joints-of-a-part.md) | The URDF export of the joints of a part, with a base link, lengths in metres and the print mesh of each link | Accepted | Assembly, simulation, export | — | — |
| [0212](0212-the-mesh-tools-of-the-window.md) | The mesh tools of the window - Turn, Snap on the tapped triangle and a Joint tool from three taps on each rim | Amended | Window, assembly | 0202 | 0228, 0233 |
| [0213](0213-the-constraints-of-an-assembly-and-the-context-of-the-person.md) | The constraints of an assembly are a joint at the current place and a face-on-face constraint, with several parents later, and the person sends the context of the selection as a message of the session | Amended | Assembly, agent | 0214 | 0615 |
| [0214](0214-the-interaction-of-the-person-and-the-agent.md) | The interaction of the person and the agent in the window - one door, a reason with a reject, the consequence on Accept, and a draft for a long task | Amended | Agent, window | — | 0213, 0215, 0223 |
| [0215](0215-the-pair-check-of-a-sequence-of-poses.md) | The pair check of a sequence of poses in one query, with the bodies placed in memory and a limit of work for each pair | Amended | Assembly, agent, checks | 0214 | 0239, 0807 |
| [0216](0216-the-sixpack-from-start-to-end.md) | The SIXpack from start to end - the arrangement from the STEP files, the walk of the firmware, the limits of the walk and the URDF file | Accepted | Assembly, agent, simulation | — | — |
| [0217](0217-a-reason-with-a-reject.md) | A reason with a reject - six reasons after Reject, a text from the command line, and the answer of a closed proposal | Amended | Agent, window | 0092 | 0310 |
| [0218](0218-the-consequence-on-accept.md) | The consequence on Accept - the counts of the preview under the word, what the preview never checks, and the bodies that go | Amended | Agent, window | 0092, 0136, 0187 | 0243, 0246, 0260 |
| [0219](0219-the-phone-keeps-its-document.md) | The phone keeps its document through the background, the picker and the Back key | Accepted | Clients, platform | 0073, 0079 | — |
| [0220](0220-the-fork-of-the-agent.md) | The fork of the agent - a second session that stays open, its commands as the proposal, and the replay at each commit of the person | Amended | Surface, agent, window | 0092, 0185 | 0223, 0248 |
| [0221](0221-the-scale-and-the-targets-of-the-phone.md) | The window of the phone takes the scale of the display, and each target of the phone is at least 48 dp | Accepted | Clients, layout | 0113 | — |
| [0222](0222-start-and-the-home-view.md) | The control of the home screen is "Start", the net of the views has a home view, and the home screen goes back | Accepted | Clients, layout | 0083, 0127, 0138 | — |
| [0223](0223-the-route-of-an-agent-to-its-fork.md) | The route of an agent to its fork - the commands of an agent on the desktop go to its fork, and only the person opens and saves | Accepted | Surface, agent, window | 0019, 0092, 0214, 0220 | — |
| [0224](0224-open-project-opens-a-project.md) | "Open project..." shows project files only, an STL file goes to "Import STL...", and a failed open says what to do | Accepted | Persistence, clients | 0106 | — |
| [0225](0225-one-tolerance-for-the-checks-of-an-assembly.md) | One tolerance for the checks of an assembly, from the global length value of the charter | Amended | Kernel, queries, assembly | 0182 | 0226 |
| [0226](0226-a-requirement-in-the-document.md) | A requirement in the Document, with a text, a value, a unit, references and a status | Amended | Contracts, assembly | 0060, 0225 | 0254, 0307 |
| [0227](0227-a-joint-follows-an-edit.md) | A joint follows an edit, and a body keeps its shown name and its place through its origin | Amended | Contracts, assembly | 0193, 0194 | 0228, 0236, 0274 |
| [0228](0228-a-joint-as-placed.md) | A joint at the current place of the child, and a connector from numbers on each body | Amended | Contracts, assembly | 0193, 0209, 0212, 0227 | 0232, 0233 |
| [0229](0229-the-status-line-counts-the-overlaps.md) | The status line and the first row of the panel count the pairs of bodies that overlap with no joint between them | Amended | Window, assembly | 0100, 0108, 0124, 0127, 0188 | 0240, 0245, 0306, 0308 |
| [0230](0230-the-closed-forms-of-several-planar-parents.md) | The closed forms that place a body from several planar parents, proved by tests before the record of planar | Accepted | Geometry, assembly | — | — |
| [0231](0231-the-planar-joint-and-the-free-motions.md) | The planar joint puts a face of the child on a face of the parent, and a query gives the free motions of each body | Amended | Contracts, assembly | 0193 | 0893 |
| [0232](0232-the-constraints-in-the-view.md) | The constraints in the view - a tree of the joints, a mark of each kind, the free motions of a selected body, and a switch | Amended | Window, assembly, contracts | 0138, 0174, 0193, 0228 | 0235, 0240 |
| [0233](0233-fix-here-and-face-on-face.md) | Fix here and Face on face - two shortcuts of a joint on the ring of a body | Accepted | Window, assembly | 0212, 0228 | — |
| [0234](0234-the-kind-of-each-dimension.md) | The kind of each dimension - outside size, thickness, opening and spacing | Accepted | Window, measuring | 0056, 0125 | — |
| [0235](0235-groups-of-bodies.md) | Groups of bodies, rigid by default | Amended | Assembly, joints | 0193, 0232 | 0237, 0297 |
| [0236](0236-a-boolean-that-breaks-the-tree-of-the-joints-is-refused.md) | A boolean that would break the tree of the joints is refused | Amended | Assembly, joints | 0227 | 0237 |
| [0237](0237-several-parent-joints-of-a-body.md) | Several parent joints of a body | Amended | Assembly, joints | 0157, 0193, 0235, 0236 | 0240 |
| [0238](0238-the-dispatch-of-the-window-in-a-class-that-a-test-drives.md) | The dispatch of the window is in a class that a test drives | Accepted | Desktop, tests | — | — |
| [0239](0239-the-overlap-of-a-joint-pair-is-a-fault.md) | The overlap of a joint pair is a fault | Amended | Assembly, checks | 0157, 0182, 0194, 0195, 0196, 0210, 0215 | 0616, 0618, 0619, 0859 |
| [0240](0240-the-gizmo-of-a-held-body-and-its-status.md) | The gizmo of a held body and its status | Amended | Assembly, window | 0038, 0199, 0229, 0232, 0237 | 0241, 0601 |
| [0241](0241-a-drag-of-a-held-body-along-its-free-motions.md) | A drag of a held body along its free motions | Amended | Assembly, window | 0026, 0038, 0199, 0240 | 0309 |
| [0242](0242-the-context-of-the-person-and-the-targets-of-a-proposal.md) | The context of the person and the targets of a proposal | Amended | Agent, surface | 0005, 0007, 0092 | 0243, 0248 |
| [0243](0243-the-window-sends-the-context-and-draws-the-targets.md) | The window sends the context of the person and draws the targets of a proposal | Accepted | Agent, window | 0092, 0218, 0242 | — |
| [0244](0244-one-harness-takes-the-builder-of-a-scenario-and-its-criteria.md) | One harness takes the builder of a scenario and its criteria as data | Accepted | Tests, scenarios | — | — |
| [0245](0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md) | The size of a box or a cylinder, and the checks after its rebuild | Amended | Feature graph, window, assembly | 0054, 0229 | 0609, 0313 |
| [0246](0246-the-removal-of-a-body-and-its-dependants.md) | The removal of a body, and its dependants as unresolved references | Amended | Feature graph, window, agent | 0054, 0122, 0187, 0218 | 0247 |
| [0247](0247-the-shelf-with-the-person-and-the-agent.md) | The shelf with the person and the agent - four window tests, the run of the owner, and the two gaps they found | Accepted | Window, agent, surface | 0185, 0187, 0246 | — |
| [0248](0248-the-targets-of-the-review-of-a-fork.md) | The targets of the review of a fork | Accepted | Agent, surface | 0220, 0242 | — |
| [0249](0249-a-change-of-the-limits-of-a-joint.md) | A change of the limits of a joint keeps the joint, its identifier and its value | Accepted | Contracts, assembly, agent | 0185, 0187, 0193 | — |
| [0250](0250-the-print-measures-of-the-geometry.md) | The print measures of the geometry - the thinnest wall of a body and the smallest gap between two bodies | Amended | Geometry, assembly, agent | — | 0252, 0299, 0305, 0615 |
| [0251](0251-the-proposal-queue-in-the-session-layer.md) | The queue of the proposals is in the session layer, so a host with no surface shows a proposal | Accepted | Agent, clients | 0092 | — |
| [0252](0252-the-limits-of-the-print-measures.md) | The limits of the print measures - a wall and a gap against the value of a requirement | Amended | Geometry, assembly, agent | 0250 | 0299, 0401, 0305, 0307 |
| [0253](0253-the-rule-of-a-gap-in-the-pair-check.md) | The rule of a gap in the pair check - each pair that is apart against the value of a requirement | Amended | Geometry, assembly, agent | 0182 | 0303, 0401, 0403 |
| [0254](0254-assumptions-and-intended-contacts.md) | An assumption is a requirement of its kind, and an intended contact that no joint declares is a record of the Document | Accepted | Contracts, assembly, agent | 0182, 0226 | — |
| [0255](0255-a-screw-as-data.md) | A screw is data of the Document on the axis of a hole and the plane of its seat, with a table of ISO metric sizes and heads | Amended | Contracts, assembly | — | 0875 |
| [0256](0256-the-check-of-a-screw.md) | The check of a screw reads the line of its axis through each body, with the holes on the axis and the material on it | Amended | Queries, assembly | — | 0401, 0305, 0875, 0882 |
| [0257](0257-the-window-draws-each-screw.md) | The window draws each screw as lines of two cylinders over the view, with the marks of the constraints | Accepted | Desktop, assembly | — | — |
| [0258](0258-the-pdf-and-the-dxf-file-draw-the-dimension-lines.md) | The PDF and the DXF file draw the dimension lines and put the text of a dimension beside its line, as the SVG file | Accepted | Drawing, export | 0203 | — |
| [0259](0259-getjoints-names-each-unresolved-joint.md) | GetJoints names each joint whose parent or child is not a live body as unresolved, and keeps the state of its record | Accepted | Queries, assembly | 0193 | — |
| [0260](0260-the-word-goes-avoids-the-proposal.md) | The word "goes" on a body that a proposal removes moves up past each text and control of the proposal that it meets | Accepted | Agent, window | 0218 | — |
| [0261](0261-a-ring-that-turns.md) | A ring of a body with no room for each tool turns, so a swipe along it shows the tools that the small ring leaves out | Amended | Clients, rendering | 0119, 0122, 0202 | 0309 |
| [0262](0262-an-instance-of-a-body.md) | An instance of a body has the shape of its source at its own placement, and follows each change of that shape | Amended | Contracts, assembly | — | 0617, 0889 |
| [0263](0263-a-pattern-of-a-body.md) | A linear, a grid and a radial pattern of a body give instances of the body in one step | Amended | Assembly | — | 0889 |
| [0264](0264-the-access-of-a-tool.md) | A query checks that a cylinder of a tool on the axis of a screw is free of each body | Amended | Assembly | — | 0401, 0305 |
| [0265](0265-an-instance-becomes-independent.md) | MakeIndependent gives an instance the shape of its source at the step, which the owned kernel builds from the steps before it | Amended | Assembly | — | 0286, 0609 |
| [0266](0266-drag-a-face-to-change-its-value.md) | A drag of the arrow of a selected face changes the size of its box or cylinder, or the distance of its extrude | Accepted | Window | — | — |
| [0267](0267-the-bookcase-scenario.md) | An agent script builds three modules of a bookcase by connectors, checks them, and proposes a wider module | Amended | Assembly | — | 0889 |
| [0268](0268-export-step-from-the-window.md) | The window exports the live bodies as one STEP file with "Export STEP..." | Accepted | Window, clients | — | — |
| [0269](0269-the-name-of-a-body-in-the-step-file.md) | The solid of a body in the STEP file has the name of the body | Accepted | Export | — | — |
| [0270](0270-exact-cylinders-in-the-step-file.md) | A whole ring of a cylinder of the design is one cylindrical face in the STEP file | Amended | Export | — | 0272 |
| [0271](0271-arcs-of-a-sketch-in-the-step-file.md) | A band of an arc of the design is one cylindrical face between two arcs in the STEP file | Accepted | Export | — | — |
| [0272](0272-open-bands-in-the-step-file.md) | A band of a cylinder that a cut along the axis opened is one cylindrical face in the STEP file | Accepted | Export | 0270 | — |
| [0273](0273-a-step-reader-of-another-vendor-in-the-pipeline.md) | A STEP reader of another vendor reads the sample files in the pipeline | Accepted | Export, pipeline | — | — |
| [0274](0274-a-client-reads-the-origin-of-a-body-from-the-surface.md) | A client reads the origin of a body from GetBodyInfo, GetBodies and the snapshot | Accepted | Queries, events | 0227 | — |
| [0275](0275-some-tests-run-on-linux-only.md) | The gates of the repository and the slowest tests of the engine run on Linux only | Amended | Pipeline | — | 0290, 0886 |
| [0276](0276-the-long-checks-run-after-the-serial-section.md) | The long checks run their long part after the serial section of the session | Accepted | Queries, session | — | — |
| [0277](0277-a-failed-command-releases-its-solids.md) | A command that does not commit releases each solid that its handler made | Accepted | Geometry, command bus | — | — |
| [0278](0278-a-query-result-is-a-reference-type.md) | The result of a query is a reference type, so a failed query gives no value | Accepted | Queries, contracts | — | — |
| [0279](0279-a-read-of-the-session-gets-a-view.md) | A read of the session gets a view of the Document that the end of the section closes | Accepted | Document session, contracts | — | — |
| [0280](0280-on-main-the-judge-starts-at-the-last-green-judge.md) | On main the judge of the write set starts at the last commit that it passed | Amended | Pipeline | — | 0290 |
| [0281](0281-the-session-owns-its-command-bus.md) | The session owns its command bus, and the Document holds it with no static table | Amended | Document session, contracts | — | 0297 |
| [0282](0282-the-reserved-boundary-capabilities-leave-the-contracts.md) | The reserved markers IBRepOps and IFeatureIdMap leave Design.Contracts | Accepted | Boundary, geometry, contracts | 0001, 0012 | — |
| [0283](0283-a-prism-in-a-passage-before-the-sweeps.md) | The order of assembly decides a convex prism in a passage of another body before the sweeps of the features | Amended | Kernel, queries, assembly | 0200 | 0305, 0611 |
| [0284](0284-mesh-buffers-in-device-memory.md) | The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames | Accepted | Rendering, clients | — | — |
| [0285](0285-a-gate-follows-each-value-to-a-code.md) | A gate follows each value that becomes a diagnostic code back to a registered code, and the code stays a string | Accepted | Diagnostics, governance | — | — |
| [0286](0286-a-frozen-body-reads-the-sketch-at-its-step.md) | The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step | Accepted | Assembly | 0265 | — |
| [0287](0287-units-of-outputs-and-results.md) | Each number of the outputs of a command and of the result of a query declares its unit, and the vocabulary gets volume | Amended | Contracts, clients | 0060 | 0604 |
| [0288](0288-the-charter-in-ten-promises-and-our-own-simulation.md) | The charter is one page with ten promises, the limits have their own page, and we write our own simulation | Amended | Charter, simulation | 0058, 0118, 0126, 0157, 0207, 0208 | 0289, 0295, 0614 |
| [0289](0289-the-go-of-the-owner-and-the-rules-of-the-run.md) | The go of the owner, the two lanes with their locks, and the decisions that another agent accepts during the run | Amended | Process, run | 0288 | 0291 |
| [0291](0291-four-lanes-two-for-each-list.md) | Four lanes work at the same time, two for each list of rows | Accepted | Process, run | 0289 | — |
| [0292](0292-a-gate-finds-what-nobody-uses.md) | A gate finds the code and the documents that nobody uses | Accepted | Process, code | — | — |
| [0293](0293-the-old-documents-leave.md) | The old documents leave the repository, and git keeps them | Accepted | Process | — | — |
| [0290](0290-a-merge-waits-for-the-quick-check-of-the-pc.md) | A merge waits for the quick check of the PC, and GitHub runs each test after the merge | Amended | Pipeline, run | 0074, 0275, 0280 | 0614, 0886 |
| [0294](0294-names-that-say-what-is-done.md) | A name says what the project or the class does | Accepted | Process, code | 0030, 0044 | — |
| [0295](0295-the-shared-values-and-the-names-of-the-register.md) | The calculations share one project of values, and a gate holds the names of the register | Accepted | Calculation, process | 0058, 0288 | — |
| [0296](0296-each-step-records-the-version-of-the-app.md) | Each step of a saved project records the version of the app | Accepted | Persistence | 0015 | — |
| [0316](0316-grooves-holes-and-grids-of-a-repeat.md) | A repeat makes grooves, holes and grids, and leaves copies out | Accepted | Geometry, commands | 0606 | — |
| [0317](0317-a-saved-view-goes-into-the-project.md) | A saved view goes into the project with its light, and the camera in hand stays out | Amended | Clients, rendering | 0009, 0023 | 0852 |
| [0852](0852-a-saved-view-can-follow-a-part.md) | A saved view can follow a part, and its values are for the part at rest | Accepted | Clients, rendering | 0317 | — |
| [0400](0400-the-calculation-of-electricity-and-the-form-of-its-drawing.md) | The calculation of electricity has one module, and the wiring has no schematic | Accepted | Calculation, electricity | 0118 | — |
| [0401](0401-one-rule-for-a-body-with-a-fault.md) | One rule for a body with a fault, and a check that did not look does not pass | Amended | Queries, geometry | 0037, 0048, 0197, 0252, 0253, 0256, 0264 | 0305, 0403, 0817 |
| [0297](0297-one-description-for-each-kind-of-record.md) | One description for each kind of record | Amended | Contracts, history | 0012, 0021, 0028, 0033, 0045, 0051, 0071, 0153, 0235, 0281 | 0604 |
| [0298](0298-the-function-of-a-gap.md) | The function of a gap is a record of the Document, and its range comes from one table | Accepted | Contracts, assembly, calculation | — | — |
| [0299](0299-the-check-of-a-gap-and-what-is-a-wall.md) | The check of the gap of a function, and what is a wall | Amended | Geometry, assembly, calculation | 0250, 0252 | 0303, 0403 |
| [0302](0302-the-thinnest-and-the-thickest-flat-wall.md) | The thinnest and the thickest flat wall of a body | Accepted | Geometry, agent | — | — |
| [0304](0304-the-round-of-an-edge.md) | The round of an edge is an operation of the engine, and its face is a true cylinder | Accepted | Geometry, commands | — | — |
| [0301](0301-the-flat-chamfer-of-an-edge.md) | The flat chamfer of an edge, and the name of an edge in a command | Accepted | Geometry, commands | — | — |
| [0402](0402-the-method-of-the-ground.md) | The ground is a hard contact, and it says when it has no answer | Accepted | Calculation, motion | — | — |
| [0403](0403-the-word-of-a-gap-beside-a-round-face.md) | The word of a gap holds for the true round faces, and one function gives it | Amended | Geometry, assembly, calculation | 0253, 0299, 0303, 0401 | 0307 |
| [0404](0404-the-error-of-three-grids.md) | The error of three grids comes from the whole part and the slowest order | Accepted | Calculation, strength | — | — |
| [0405](0405-a-brick-that-a-solid-cuts.md) | A brick that a solid cuts has one copy for each piece of its material | Amended | Calculation, strength | — | 0406 |
| [0406](0406-any-closed-solid-in-bricks.md) | Any closed solid cuts the bricks, and the calculation chooses its grids | Amended | Calculation, strength | 0405 | 0835 |
| [0407](0407-the-thin-zones-of-a-part.md) | The app lists the thin zones of a part, and gives a number only when a law covers the zone | Accepted | Calculation, strength | — | — |
| [0408](0408-the-worst-motor-first-and-two-runs-compared.md) | The worst motor of a motion is first, a late motor has its own runs, and two runs can be compared | Accepted | Calculation, queries | — | — |
| [0409](0409-the-body-of-an-electric-part.md) | The sheet of an electric part has its shape, and the app gives the commands of its body | Amended | Contracts, geometry, export | 0812 | 0828 |
| [0410](0410-the-voltage-of-a-motor-in-its-motion.md) | CheckMotion gives the voltage of each motor that has a wire, with the weakest and the strongest motor | Amended | Calculation, electricity | 0815 | 0411 |
| [0411](0411-the-fuse-the-wires-and-the-battery-in-a-motion.md) | A motion starts again with no pause for its fuses, its wires and its battery, and only a proof is refused | Accepted | Calculation, electricity | 0410 | — |
| [0412](0412-the-curve-of-a-stepper.md) | The sheet of a stepper has its curve, and a stepper follows its order or loses its place | Accepted | Contracts, calculation | 0812, 0815 | — |
| [0414](0414-the-wire-through-a-joint.md) | A wire through a joint is good only with its free length and a proof for the whole travel | Accepted | Calculation, queries, electricity | — | — |
| [0415](0415-a-turn-is-a-place-in-time.md) | A turn at a speed is a place in time, so a pivot can turn until its sensor touches and get a word | Accepted | Calculation | 0815 | — |
| [0303](0303-the-parts-with-no-function.md) | The parts that overlap, touch or are near with no function | Amended | Geometry, assembly, calculation | 0253, 0299 | 0403 |
| [0305](0305-no-good-word-without-a-proof.md) | No word "good" for a shape that a check cannot judge | Accepted | Geometry, assembly, calculation | 0200, 0250, 0252, 0256, 0264, 0283, 0401 | — |
| [0306](0306-the-function-of-a-gap-in-the-window.md) | The window has the tool "Fonction" and three counts for the gaps, and the words "all correct" go away | Amended | Window, assembly | 0229 | 0307 |
| [0307](0307-the-walls-in-the-one-list-of-the-checks.md) | The walls stand in the one list of the checks, with a limit that has a measure and a source | Amended | Window, checks | 0100, 0108, 0226, 0252, 0306, 0403 | 0308 |
| [0308](0308-the-five-spaces-of-the-window.md) | The window has five spaces with one bar of tools each, "Plus" for each other tool, and one order for Back | Accepted | Window | 0080, 0098, 0100, 0124, 0127, 0138, 0174, 0229, 0307 | — |
| [0309](0309-the-ring-the-gestures-and-the-keys.md) | A long press opens the ring of tools, each tool has one direction, and the keys follow the tools | Accepted | Window | 0026, 0029, 0081, 0086, 0104, 0116, 0122, 0132, 0138, 0166, 0174, 0241, 0261 | — |
| [0310](0310-the-proposal-is-a-card-near-the-part.md) | The proposal of the assistant is a card near the part, and the work goes on while it waits | Accepted | Window | 0107, 0111, 0130, 0133, 0134, 0135, 0136, 0139, 0152, 0187, 0217 | — |
| [0311](0311-a-lock-on-turning-is-judged-side-by-side-and-an-open-joint-has-no-word.md) | A lock on turning is judged side by side, and an open joint has no word | Accepted | Fits | — | — |
| [0313](0313-the-size-of-a-cone-and-of-a-sphere.md) | The size of a cone and of a sphere | Accepted | Feature graph, window | 0245 | — |
| [0314](0314-the-change-of-a-hollow.md) | The change of a hollow | Accepted | Geometry, commands | 0607, 0609 | — |
| [0315](0315-the-tongue-and-its-groove.md) | The tongue and its groove | Accepted | Contracts, geometry, commands | — | — |
| [0318](0318-the-lid-that-is-put-on.md) | A lid can be put on, with a rim that goes into the opening with one gap on its four sides | Amended | Contracts, geometry, assembly | — | 0864 |
| [0600](0600-the-pins-of-the-three-judges.md) | The pins of the three programs that check our numbers, and their checked download | Accepted | Simulation, tests | 0207 | — |
| [0601](0601-the-answer-card.md) | One card shows an answer near the part, and the device keeps its place | Accepted | Clients, layout | 0240 | — |
| [0602](0602-one-place-for-each-step-that-makes-a-shape.md) | One place for each step that makes a shape | Accepted | Geometry, feature graph | — | — |
| [0604](0604-the-data-sheets-and-the-material-of-a-body.md) | A project keeps its own data sheets, and the material and the filling of each body | Amended | Contracts, calculation | 0060, 0287, 0297 | 0610, 0805, 0807, 0812, 0873 |
| [0605](0605-the-results-beside-the-project-and-the-one-runner.md) | The results are beside the project, and one runner has the long calculations | Accepted | Calculation, persistence | 0205 | — |
| [0606](0606-the-ribs-of-a-row-on-a-flat-face.md) | The ribs of a row on a flat face | Amended | Geometry, commands | — | 0316 |
| [0607](0607-a-hollow-box-and-a-hollow-cylinder.md) | A hollow box and a hollow cylinder | Amended | Geometry, commands | — | 0608, 0314 |
| [0608](0608-a-hollow-contour-with-its-rounds.md) | A hollow contour with its rounds | Accepted | Geometry, commands | 0607 | — |
| [0609](0609-change-and-remove-a-step.md) | Change a chamfer or a round, and remove a step | Amended | Geometry, commands | 0054, 0245, 0265 | 0314 |
| [0610](0610-the-process-of-a-body.md) | A body has a process and a direction down, and the data sheets of the processes come with the app | Accepted | Contracts, calculation | 0604, 0805 | — |
| [0611](0611-the-order-looks-for-the-first-shared-volume.md) | The order of assembly looks for the first shared volume of a move | Accepted | Kernel, queries, assembly | 0196, 0200, 0206, 0283 | — |
| [0613](0613-the-gap-between-made-parts.md) | CheckMaking gives the gap between made parts, from the errors of the process of each part | Amended | Contracts, calculation | — | 0816, 0827 |
| [0615](0615-the-plate-and-the-wall-of-each-part.md) | CheckMaking says if each part goes on the plate of its printer, and if its thinnest wall is thick enough | Amended | Contracts, calculation | 0213, 0250 | 0816 |
| [0800](0800-the-texts-of-the-window-are-in-language-files.md) | The texts of the window are in one file for each language | Accepted | Clients, language | 0091, 0102 | — |
| [0801](0801-our-own-calculation-and-the-one-form-of-a-force.md) | Our own calculation has one module, and each force has one form | Accepted | Calculation, simulation | — | — |
| [0802](0802-the-pieces-of-the-window.md) | The new window is made of pieces, and the old window can only become shorter | Amended | Clients, layout | 0027 | 0884 |
| [0803](0803-the-bar-in-a-solid-and-the-check-of-its-bending.md) | The app finds the thin bar in a part, and it says if this bar holds | Accepted | Calculation, strength | — | — |
| [0805](0805-the-mass-and-the-inertia-of-a-body.md) | A person can type the mass of a body, and GetInertia gives the mass with its two sides, its centre and its inertia | Amended | Contracts, calculation | 0604 | 0610 |
| [0807](0807-the-motor-the-spring-the-transmission-and-the-waiting-joint.md) | A project keeps a motor, a spring and a transmission on its joints, and a joint can wait | Amended | Contracts, calculation | 0193, 0194, 0195, 0201, 0215, 0604 | 0812 |
| [0808](0808-the-motion-and-its-orders.md) | A project keeps its motions, and an angle of an order is a decimal text with its full turns | Amended | Contracts, calculation | — | 0810, 0854 |
| [0854](0854-the-conditions-the-trials-and-the-orders-that-wait.md) | A project keeps the conditions and the trials of its motions, and an order can wait for a part | Amended | Contracts, calculation | 0808 | 0855 |
| [0855](0855-the-settings-of-a-sensor-and-the-wait-that-counts.md) | A sensor is a component with settings, and only an instant that the person gives can end a wait with "good" | Accepted | Contracts, calculation | 0854 | — |
| [0809](0809-the-machine-of-a-motion.md) | The machine of a motion names each thing that its numbers do not show | Accepted | Calculation | — | — |
| [0810](0810-the-floor-and-the-shape-of-a-contact.md) | A project has one floor, and a body has the shape and the surface of its contact with it | Accepted | Contracts, calculation | 0808 | — |
| [0812](0812-the-electric-part-and-its-sheet.md) | A project keeps its electric parts, and a motor and its electric part have one data sheet | Amended | Contracts, calculation | 0604, 0807 | 0813, 0409, 0828, 0412 |
| [0811](0811-parallel-runs-give-the-same-bytes.md) | Parallel runs give the same bytes | Amended | Calculation | — | 0822 |
| [0813](0813-the-connections-and-the-check-of-the-electricity.md) | A project keeps its connections, and the check of the electricity gives a word to each line | Amended | Contracts, calculation | 0812 | 0834 |
| [0834](0834-the-path-of-a-wire.md) | A project keeps the drawn path of a wire, and its length is the length of the wire | Accepted | Contracts, calculation, queries | 0813 | — |
| [0814](0814-the-question-of-the-catch-and-its-check.md) | A project keeps the question of a catch, and the check reads the catch on the two solids | Amended | Contracts, calculation | — | 0816, 0837, 0870 |
| [0815](0815-the-word-of-a-motion.md) | The word of a motion is the worst of its lines, and a line is good only with each value and each side | Amended | Calculation, queries | — | 0410, 0412, 0415 |
| [0816](0816-the-layers-of-a-printed-part.md) | CheckMaking counts the layers of a print - the face on the plate, the heights, the lip in the air and the catch | Amended | Contracts, calculation | 0613, 0615, 0814 | 0869 |
| [0817](0817-the-files-to-make-the-parts.md) | The files to make the parts - one STL as it lies on the plate, one STEP and one sheet that says what is not verified | Accepted | Export, printing | 0197, 0401 | — |
| [0818](0818-the-word-of-a-machine-at-rest.md) | A machine stands only when no small change of its place, of its masses or of its floor makes it fall | Accepted | Calculation, queries | — | — |
| [0821](0821-the-ground-in-the-check-of-a-motion.md) | One run of a machine on its floor gives its numbers, and never the word "good" | Amended | Calculation, queries | — | 0829 |
| [0822](0822-a-long-walk-continues-on-a-new-stack.md) | A long walk over the steps of a body continues on a new stack | Accepted | Geometry | 0811 | — |
| [0823](0823-a-review-after-thirty-milestones-and-no-list-of-files.md) | A review follows thirty product milestones, and a record lists no files | Accepted | Process | — | — |
| [0824](0824-most-of-a-row-is-its-code.md) | Most of the work of a row is its code, with fewer tests, reviews and planted faults | Amended | Process, run | 0614 | 0884 |
| [0829](0829-sixty-runs-and-the-word-of-a-fall.md) | Sixty runs say if a machine falls, and a held machine can touch the floor | Amended | Calculation, queries | 0821 | 0830, 0839 |
| [0827](0827-the-measures-of-a-person.md) | A person can measure his own parts, and the measures give the errors of his process | Accepted | Contracts, calculation | 0613 | — |
| [0826](0826-a-complete-project-is-one-zip-file.md) | A complete project is one ZIP file, and only the bytes that the app writes open | Accepted | Persistence, clients | 0044 | — |
| [0828](0828-the-way-of-a-plug-and-the-air-in-a-box.md) | A sheet gives the place of a mounted plug, and two queries check its way out and the heat of a closed box | Accepted | Contracts, calculation, queries | 0409, 0812 | — |
| [0831](0831-a-print-with-its-layers.md) | A print has the stiffness of its layers, and an unknown print direction gives the worst answer | Accepted | Calculation, strength | — | — |
| [0832](0832-the-forces-of-a-motion-on-one-part.md) | A strength check reads the forces of a motion at ten instants at most, and the mass of a free part holds it | Amended | Calculation, strength | — | 0837 |
| [0830](0830-the-ranges-the-stops-and-the-losses-on-the-floor.md) | The runs on the floor take the ranges, the stops, the springs and the losses | Amended | Calculation, queries | 0829 | 0839 |
| [0838](0838-the-sun-its-shadow-and-the-light-of-the-sky.md) | One sun gives a soft shadow on the parts and on the floor, and a slow card waits with it | Accepted | Clients, rendering | — | — |
| [0839](0839-a-machine-that-stands-on-the-floor-is-good.md) | A machine that stands on the floor can be "good", and the force of a shock is a range | Amended | Calculation, queries | 0829, 0830 | 0843 |
| [0844](0844-how-far-the-loads-can-grow.md) | How far the loads can grow before a part goes out to the side | Accepted | Calculation, strength | — | — |
| [0835](0835-the-stress-at-one-place-has-an-error.md) | The stress at one place has an error, and an uncertain place has a reason and no number | Accepted | Calculation, strength | 0406 | — |
| [0843](0843-several-feet-and-the-friction-that-a-motion-needs.md) | A machine on several feet with motors can be "good", and a motion that slips gives the friction that it needs | Amended | Calculation, queries | 0839 | 0849 |
| [0837](0837-the-question-about-a-whole-part.md) | The question about a whole part keeps its faces and forces as text, and it never says "good" by itself | Accepted | Contracts, calculation, strength | 0814, 0832 | — |
| [0846](0846-the-marks-of-the-floor-come-from-a-query.md) | The marks of the floor in the window come from a query | Accepted | Clients, queries | — | — |
| [0858](0858-the-voltage-that-the-card-gives-to-the-check.md) | The card of a motion gives the check the voltage of the sheet that is nearest to the one source | Accepted | Clients, queries | — | — |
| [0849](0849-a-rigid-machine-that-slides-can-be-good.md) | A rigid machine that slides on the floor can be "good", when each friction, bounce and order of the shocks gives the same answer | Accepted | Calculation, queries | 0843 | — |
| [0856](0856-github-tests-the-optimised-code.md) | GitHub tests the optimised code | Accepted | Process, tests | — | — |
| [0859](0859-a-shallow-passage-is-not-verified.md) | A short and shallow overlap on the way is not verified | Accepted | Geometry, assembly, checks | 0200, 0239 | — |
| [0864](0864-a-clip-is-a-rim-lid-with-two-arms.md) | A clip is a lid that is put on, with two arms that bend | Accepted | Geometry, checks, window | 0318 | — |
| [0869](0869-a-slanted-lip-lies-on-its-slope.md) | The lip of a lid that slides can be slanted, so nothing hangs in the print | Accepted | Geometry, checks, window | 0616, 0618, 0816 | — |
| [0873](0873-the-sheets-of-screws-and-tools.md) | The library has the sheets of the screws, nuts, washers, inserts and hexagon keys | Amended | Contracts, calculation | 0604 | 0875 |
| [0876](0876-the-hardware-as-data-of-the-project.md) | A piece of hardware is a record of the project, with its sheet, its size and its place | Accepted | Contracts, assembly | 0197 | — |
| [0872](0872-the-limit-where-one-sharp-edge-ends.md) | The limit place of a point where one sharp edge ends is calculated on its ring | Accepted | Geometry, free form | — | — |
| [0878](0878-a-named-size-is-a-wish-and-the-step-holds-the-number.md) | A named size is a wish, and the step holds the number | Accepted | Clients, rendering | 0032 | — |
| [0880](0880-a-free-form-is-a-mesh-beside-the-kernel.md) | A free form is a mesh beside the kernel, and the kernel keeps the exact planes | Accepted | Geometry | — | — |
| [0863](0863-the-middle-arc-of-a-wire-can-pass-half-a-turn.md) | The middle arc of a wire can turn by more than half a turn | Accepted | Calculation, queries | — | — |
| [0875](0875-the-real-sizes-of-a-screw.md) | The check of a screw reads the real sizes from the sheets, on the side that is worst | Amended | Queries, assembly | 0255, 0256, 0873 | 0882 |
| [0879](0879-a-free-form-is-a-change-of-its-base.md) | A free form is a change of the step that makes its base | Amended | Contracts, geometry, free form | 0028 | 0891 |
| [0881](0881-a-fixing-is-one-record.md) | A fixing is one record that names its pieces of hardware and its holes | Accepted | Contracts, assembly | — | — |
| [0870](0870-the-page-fabriquer-takes-the-limits-of-a-person.md) | « Fabriquer » takes the filling, the plate and two limits, and the catch reads the filling of the box | Accepted | Checks, window | 0814 | — |
| [0882](0882-the-force-that-a-screw-holds.md) | The force that a screw holds is the weakest of its modes of failure, with a low and a high side | Accepted | Queries, assembly | 0256, 0875 | — |
| [0886](0886-the-tests-are-checked-by-their-names.md) | The tests are checked by their names, and no file holds their number | Accepted | Pipeline | 0275, 0290 | — |
| [0853](0853-the-air-of-a-motion-has-a-high-estimate.md) | The air of a motion has a high estimate, as four pushes on the joints | Accepted | Calculation, queries | — | — |
| [0889](0889-the-list-to-buy-counts-each-copy.md) | The list to buy counts the hardware of each copy, and one writer makes each table | Accepted | Assembly, clients | 0262, 0263, 0267 | — |
| [0891](0891-the-exact-zones-of-a-free-form-come-last.md) | The exact zones of a free form come last, and a check finds each lost face | Accepted | Contracts, geometry, free form | 0879 | — |
| [0898](0898-colours-in-the-step-export.md) | The STEP export holds the colour of each part | Accepted | Kernel, persistence, clients | 0070 | — |
| [0884](0884-a-common-behaviour-is-tested-at-its-mechanism.md) | A common behaviour is tested at its common mechanism | Accepted | Process, run | 0802, 0824 | — |
| [0885](0885-a-bound-is-declared-and-one-test-reads-the-declarations.md) | A parameter declares its bound, and one test reads each declaration | Accepted | Contracts, workflow | 0013 | — |

## Topics

- **Contracts** — 0005, 0006, 0008, 0012, 0013, 0015, 0018, 0020, 0021, 0028, 0033, 0045, 0060, 0071, 0112, 0885. Read these before changing `Design.Contracts/**`.
- **Boundary** — 0001, 0004, 0007, 0012, 0014, 0017, 0022, 0025. Read these before changing project references or adding clients.
- **Workflow** — 0002. Read before adding a client or skipping CLI.
- **Clients** — 0002, 0007, 0019, 0024, 0026, 0027, 0029, 0030, 0032, 0034, 0060, 0061, 0072. Read before changing UI/CLI/host code.
- **Deployment** — 0004, 0019, 0030, 0061. Read these before changing where a session runs or which transport a host uses.
- **Geometry** — 0001, 0012, 0014, 0018, 0021, 0028, 0076, 0112. Read before adding a capability or backend.
- **Observability** — 0005, 0010, 0013, 0020, 0021. Read before changing event ordering, retention, subscription, or schema endpoints.
- **Rendering** — 0009, 0017, 0018, 0022, 0023, 0024, 0025, 0026, 0027, 0029, 0061, 0072. Read these before changing `Client.Core`, `Client.Vulkan`, `Client.App` or `Client.Desktop`.

## Adding an ADR

1. Use the form in `docs/templates.md`, section 1.
2. Number sequentially. The status is `Proposed` until the owner accepts the record. During the run of
   `docs/design/order.md`, another agent accepts it on the three conditions of ADR-0289, and the record goes in the
   list `docs/fr/choix-faits-sans-toi.md`. The numbers of each lane are in section 4 of that file.
3. If the record amends an earlier ADR, add the entry in its "Amended by" column above, and change
   the text of the earlier ADR in the same commit (`docs/templates.md`, section 1, "An ADR agrees
   with the code").
4. Update this index in the same commit. `AdrGateTests` fails when a row and a record disagree.

## Removed

A withdrawn or superseded record leaves the repository (ADR-0293). Its number is in the line below, and it is never used again.
`AdrGateTests` reads this line. `docs/INDEX.md` gives the commit that holds the records.

Removed numbers: 0003, 0011, 0084, 0087, 0088, 0093, 0095, 0097, 0099, 0117, 0131, 0175, 0178.
| [0614](0614-fewer-documents-and-lighter-rules.md) | The plan has fewer documents, and only a few changes need another agent or a planted fault | Amended | Process, run | 0288, 0290 | 0824 |
| [0616](0616-the-lid-that-slides-and-the-place-of-its-stop.md) | The lid that slides is made from its box, and the travel gives the place of its stop | Amended | Contracts, geometry, assembly | 0239 | 0620, 0869 |
| [0617](0617-the-mirror-of-a-body.md) | The mirror of a body is a new part that follows its source, or the second half of one body | Accepted | Contracts, geometry | 0262 | — |
| [0618](0618-the-catch-of-the-lid-that-slides.md) | A lid that slides can have two arms that catch, and only a hook and its bump may overlap on the way | Amended | Contracts, geometry, assembly | 0200, 0239 | 0869 |
| [0619](0619-the-turn-of-a-pivot-as-cells.md) | The travel of a pivot is cells of the turn, and a range is free only by a proof | Accepted | Kernel, queries, assembly | 0195, 0206, 0239 | — |
| [0620](0620-the-hinge-of-a-lid-with-a-bought-pin.md) | A lid can turn on a bought pin, and a pressed pin does not stop a move along its axis | Accepted | Contracts, geometry, assembly | 0200, 0616 | — |
| [0874](0874-the-look-of-a-part.md) | A part has a look, a colour and a texture, that changes no answer | Accepted | Contracts, events, queries | — | — |
| [0893](0893-the-ball-and-the-turning-slide.md) | A ball holds its turn as four numbers with a limit on its lean, and a turning slide holds a turn and a distance | Accepted | Contracts, geometry, assembly | 0193, 0231 | — |
