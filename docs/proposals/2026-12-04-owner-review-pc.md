# The review of the owner on the PC, 2026-12-04

The owner gave this review in the planning session on 2026-12-04. It is the evidence of the PC sessions on the shelf and the
lamp bracket. The text below is the review as the owner gave it, with no change. A later section of a planning document maps
it to the roadmap. The review of the phone follows in a separate file.

---

This review is based on our shelf and adjustable lamp bracket projects, including the latest constraint work. It evaluates the experience demonstrated during those sessions; it is not a fresh audit of every feature in the latest release.

## Overall evaluation

3DEngine shows promise as an application where a person and an AI can develop a design together. It can turn an idea into visible geometry, support repeated changes, and expose operations that an agent can use.

However, our experience still required too much intervention to reach a dependable result. Producing a plausible shape was easier than producing an understandable, constrained, manufacturable assembly. The application currently feels more mature as a modelling and experimentation environment than as a complete CAD workflow.

The main development goal should be to help users establish **why a design works**, alongside showing what it looks like.

## What works well

- **Fast visual iteration.** Seeing the shelf and bracket in 3D helped expose issues that were difficult to discuss through text alone.
- **Agent access to modelling operations.** The agent could inspect geometry, modify bodies, query joints, and check interference.
- **Geometric verification.** The shelf’s overlap check provided useful evidence after corrections.
- **Actual assembly joints.** Fixed joints are available. In our latest shelf work, two were added without moving the panels.
- **An evolving interaction model.** Proposals, dimensions, and assembly tools are useful directions for collaborative design.

These capabilities provide a useful foundation. The gaps are primarily in connecting them into a coherent workflow.

## Missing or incomplete capabilities

### 1. Constrain an assembly without disturbing its layout

This was the clearest limitation in the latest shelf session.

The existing fixed-joint operation aligns connector frames. That works when the intended connectors already correspond, but it can move correctly positioned panels when face centres differ.

Needed capabilities:

- Create a fixed joint while preserving the current relative position.
- Position joint connectors independently of face centres.
- Define connector offsets and orientation.
- Ground a reference component.
- Show which components remain free, partially constrained, or fully constrained.
- Explain conflicting or invalid constraints.

**Acceptance example:** arrange a shelf manually, fix its panels together, and retain the exact arrangement. Moving the assembly should preserve all internal relationships.

The current shelf remains only partially constrained. Its successful overlap check must not be presented as proof of a fully constrained or structurally sound assembly.

### 2. Make assembly structure visible and editable

We repeatedly needed to understand whether the model was an assembly of parts or simply geometry that looked like one.

Needed capabilities:

- A discoverable component tree with meaningful names.
- Clear distinction between bodies, components, and subassemblies.
- Direct selection of a component and its constraints.
- Separate, explicit actions for hiding, removing an occurrence, and deleting geometry.
- A dependency preview before removal.
- Warnings when a change leaves unsupported or disconnected components.

**Acceptance example:** removing a back panel shows which shelves or constraints depend on it and lets the user resolve those dependencies.

### 3. Preview AI changes before committing

The user should be able to inspect a proposed result before accepting the modification.

Needed capabilities:

- A temporary preview that leaves the accepted document unchanged.
- Before/after comparison.
- Highlighted additions, removals, and moved components.
- A concise explanation of the proposal.
- Relevant checks displayed alongside it.
- Accept, reject, and revise actions.

A roadmap item or a proposal record is not sufficient by itself: the result must be visible and assessable in the modelling window.

**Acceptance example:** an agent proposes a shelf arrangement; the user inspects its appearance, dimensions, and interference results before accepting.

### 4. Share the user’s modelling context with the AI

References such as “this piece”, “the selected wall”, or “this is too small” should be supported directly.

Useful shared context includes:

- Selected components, faces, and edges.
- Hovered geometry when the user explicitly refers to it.
- Active document and assembly.
- Current view and visible or hidden components.
- Active tool, pending proposal, and recent user actions.

The agent should confirm the target visually before making an ambiguous change.

**Acceptance example:** selecting a panel and saying “remove this” identifies that panel reliably and previews the consequences.

### 5. Check whether an assembly can be built

An interference-free final position is only one part of assembly validation.

Needed capabilities include:

- Collision checks during movement and insertion.
- Checks for access to fasteners and tools.
- Clearance and tolerance inspection.
- Assembly sequence exploration.
- Identification of trapped parts.
- Separation of intended contact from unintended interference.
- Clear statements about what each check does and does not establish.

The lamp bracket exposed these needs repeatedly: retaining an axis, reaching a screw, locking an angle, and avoiding surrounding parts all mattered.

### 6. Support a complete 3D-printing workflow

The bracket demonstrated that printable geometry is not automatically a usable mechanism.

Needed capabilities:

- Export individual parts or a complete set reliably.
- Show export units and scale.
- Check watertightness and disconnected solids.
- Inspect wall thickness, clearances, and moving interfaces.
- Suggest print orientation and identify likely support requirements.
- Help evaluate printed threads, captive features, and retention mechanisms.
- Keep an assembly view separate from print preparation.

The application should distinguish geometric checks from estimates that depend on material, printer, orientation, and load.

### 7. Make project handling obvious

Opening an existing project was confusing because the visible workflow appeared to expect an STL.

Needed improvements:

- Clearly separate **Open project** from **Import geometry**.
- Show supported formats in the file chooser.
- Provide recent projects and the current project location.
- Make save, save as, and unsaved changes understandable.
- Explain failures without requiring knowledge of internal commands.
- Reuse the current application session when appropriate.

Opening a native project should be one of the easiest actions in the application.

### 8. Improve direct manipulation and inspection

Repeated feedback concerned controls being difficult to discover or requiring too much panel navigation.

Needed improvements:

- Easily accessible component navigation and dimension visibility.
- Reliable front, top, side, and home views.
- A predictable model orientation.
- Visible selection and component boundaries.
- Controls that do not obscure geometry or intercept intended model clicks.
- A discoverable constraint inspector.

Dimensions should identify what they measure, including whether a value describes an external size, internal opening, thickness, or spacing.

## Nice-to-have features

Once the core workflows are reliable:

- Side-by-side assembly alternatives.
- Arrangement suggestions that reuse existing module sizes.
- User-defined goals such as storage capacity, lower TV height, or fewer unused modules.
- Exploded views and assembly instructions.
- Saved viewpoints and annotated design decisions.
- Links between requirements and the geometry or checks that satisfy them.
- A design review report listing unresolved issues before export.

These would be valuable, but should follow reliable assembly, preview, and verification tools.

## Recommended priorities

| Priority | Focus | Expected benefit |
|---|---|---|
| Essential | Fixed joints at current position, connector offsets, grounding, constraint status | Existing layouts can become usable assemblies |
| Essential | Component tree, explicit removal, dependency feedback | Users understand and safely edit the model |
| Essential | Visual proposal preview before acceptance | AI changes become reviewable |
| High | Shared selection and application context | Natural conversation becomes reliable |
| High | Clear project opening, saving, and export | Users can complete the workflow independently |
| High | Assembly feasibility and print checks | Designs become more credible to manufacture |
| Later | Automated alternatives and optimisation | Faster exploration on top of a dependable foundation |

## Development approach

These needs should be researched as general CAD workflows rather than implemented as exceptions for our shelf or bracket.

For each capability, define:

1. The user’s goal.
2. The interaction in the application.
3. The information available to an agent.
4. The preview and verification behaviour.
5. Failure and recovery behaviour.
6. Acceptance examples across several types of project.

The same assembly tools should serve furniture, printed mechanisms, and other multi-part products.

## Final assessment

The app is useful for exploring designs and demonstrating agent-assisted modelling. It is not yet demonstrated as a dependable end-to-end CAD tool for assemblies and manufacturing.

The strongest next step is to complete the loop:

**Understand the user’s target → propose a change → preview it → validate it → accept it → preserve an editable assembly.**

That would reduce the repeated corrections we encountered and make the AI collaboration substantially more effective.

---

## The map of the review to the repository (planning session, 2026-12-04)

The planning session read the ledger, the roadmap, the ADRs and `Engine.Core/Commands` at `e9b89c01` (v0.497). Each line
gives what exists, with its evidence, and what is missing. "Built" means a ledger entry exists. "Not verified" means that
nobody ran the window for this map.

The column "Rows" names the rows of `docs/roadmap.md` that answer each item, after the answers G1 A to G12 A of
2026-12-06 (G12 item 10 A). R45 checks items 1 to 4 together in the window.

| Item | What exists | What is missing | Kind | Rows (2026-12-06) |
|---|---|---|---|---|
| 1. Joint with no change of the layout | `AddJoint` places the child by the connector frames (ADR-0193). A loose joint moves nothing (ADR-0194, `SetJointState`). `RemoveJoint` moves nothing. A connector is a face frame or a named datum (ADR-0183), so a datum gives an offset. | A fixed joint that keeps the current placement. A grounded body. A status of free, partly fixed or fixed for each body. An explanation of a conflict. No row held these on 2026-12-04. | New rows | K32, P11c1, P11d1, P11c2, P11d2, R38, R45 |
| 2. Structure of an assembly | The structure view lists the bodies, flat (ADR-0174 item 3). Hide and show (`SetBodyVisibility`). Rename. | No component or subassembly (a decision of 2026-11-08: they wait). No command removes a body: a body leaves only when a Boolean consumes it. No preview of the dependencies. No warning for a free body. | New rows and one decision | P18, P25, R38, R45 |
| 3. Preview of a change of the agent | Built: the fork and the differences (P15a v0.440, P15b v0.443), the preview in the window with dashed amber lines, "before, after, both" and a table of measures (R25 v0.445), the accept after a preview (P16 v0.446), the colour of the selection during a preview (R33 v0.453). | The sessions of the review did not use it. The guide for an agent tells it to propose a change since P17 (2026-11-21), but no route sends an agent to the guide and nothing enforces the rule (corrected on 2026-12-06, TASK-0523; row P17b, ADR-0213 item 14, will enforce it: the commands of an agent go to its fork). Not verified in the window for an assembly. | Use and guidance, then a check | P26, R43, P27, P17b, R45 |
| 4. Shared selection | The selection is a state of the client, by decision (ADR-0007, ADR-0026 item 6, ADR-0029, ADR-0100). The agent sees each command, not the selection. | The agent cannot see "this piece". A change needs a decision of the owner: the host publishes its selection to the agent, outside the Document. | Decision of the owner | P23, R39, R45 |
| 5. Can the assembly be built | Built: `CheckTravel` (K12a v0.474), `CheckEnvelope`, the order of assembly along the axes (K19 v0.482), the pair check with holes (K24 v0.492), the intended pairs that separate a contact from an interference (ADR-0194 item 3), the class of each result (ADR-0157 item 7). | The check of a screw and its access (K18, open). Clearance and tolerance as a report. A trapped part is found only along the six axes and the screw axes. | Rows exist; K18 first | K33, P11e, P12, K18 |
| 6. 3D printing | Built: the STL export (P8g v0.159), the role of a body and one STL for each part in millimetres (P14 v0.477). | Wall thickness, print orientation and supports. Threads and captive features. These may fail the scope test of the charter; the owner decides. | New rows if in scope | P13a, K30a, K30b |
| 7. Project files | Built: "Open project..." and "Import STL..." apart, "Save as...", the question before a change with no save, the last eight projects, the folder in the top bar (ADR-0102, P9g v0.299). Then P0.137 (v0.312, an order of 2026-11-09) made "Open project..." show "Project or STL" first. | The review found the open confusing, and P0.137 is the probable cause. The phone opens a project through R34, which is open. | A decision of the owner on P0.137 | R41, R34 |
| 8. Views and dimensions | Built: the flat views (R21a to R21c), Frame and Home, dimensions on the ring (R20b1). | A label of the kind of each dimension: outside size, opening, thickness or spacing. A constraint inspector (it needs item 1 first). | New rows | R40, R38, R38b |

The loop of the final assessment exists in parts: the proposal and the preview (item 3), the checks (item 5) and the accept
(P16). The weak links are items 1, 2 and 4: an editable assembly, and a target that the person and the agent share.
