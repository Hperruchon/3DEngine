# Research: the known problems of assembly constraints, and the solutions that people proposed

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

- Date: 2026-12-05. Revision 2, after a goldfish review of revision 1 on the same day. The owner answered Q9 on the same day
  (section 7).
- Status: research. Not a rule and not a decision. It changes no code, no contract, no ADR, no task, no register entry and no
  roadmap row.
- Readers: the session that writes the proposal of relations between bodies, the review agents that check that proposal, and
  the owner.
- How to read it: section 6 gives the candidates, their dependencies and a ranked list. Section 7 gives the open questions for
  the proposal. Section 8 gives the limits of the evidence. Sections 1 to 5 give the evidence, one section for each topic.

## Method and the marks of evidence

Five research agents read the sources on the web, one agent for each topic. Each agent wrote notes with the links that it
opened. This session read the five notes in full. Eight review agents of the goldfish model then reviewed revision 1, each
with no earlier context, and this session checked their findings on disk.

The marks in this report:

- No mark: a research agent opened the source and read the passage. This session did not read it again.
- "Verified by this session": this session read the passage in the source.
- "Abstract only", "secondary source", "search snippet": the agent did not read the full source. Section 8 lists each one.
- "Design sketch": a synthesis of the research agents, not a quote from a source. A proposal must prove it before use.

The notes of the research agents are outside the repository, in the shared notes folder of the sessions of 2026-12-05
(`topic1-naming.md` to `topic5-multiparent.md`). A cleanup can remove them. This report gives the link of each claim that it
uses, so it does not need the notes.

## 0 The baseline, the inputs of the owner, the words and the test

### 0.1 Words

- **Joint**: the record of ADR-0193 (`fixed`, `pivot`, `slider`), a tree with one parent for each body.
- **Relation**: a candidate record that names real features on two bodies and removes some degrees of freedom of the child.
- **Partial relation**: a relation that leaves the child some motion, for example a planar relation (3 DOF left).
- **Planar relation**: a face against a face with the normals opposite; the child keeps two translations in the plane and one
  turn about the normal.
- **Constraint** and **mate**: the words of the cited tools and papers. This report uses them only when it reports a source.
- **Connector**: the frame on a body that a joint or a relation uses (ADR-0193 item 2, ADR-0209).
- **Contact**: a candidate record that declares that two faces must touch. **Touching**: the class of `CheckInterference`
  (ADR-0182 item 3).
- **Placement**: the position and the turn of a body. **Step of the log**: a position in the log.
- **Research agent**: an agent that wrote the notes of this report. **Client agent**: the agent that designs with the person
  through the engine.
- **Square root**: `sqrt`. **Solution**: a value that satisfies an equation (also called a "root" in the sources).

Abbreviations: DOF (degree of freedom), DAG (directed acyclic graph, a graph with no cycle), ADR (architecture decision
record), TNP (topological naming problem), CAD (computer-aided design), B-Rep (boundary representation), OCCT (Open CASCADE
Technology), OCAF (Open CASCADE Application Framework), KCL (KittyCAD Language of Zoo), DCM (Dimensional Constraint Manager of
D-Cubed), GCE (Geometric Constraint Engine of Kramer), DMU (Digital Mock-Up of CATIA), IPOPT (Interior Point OPTimizer).
RAPT is the name of a robot assembly language of the University of Edinburgh. `AGPP`, `LIN` and `FIX` are names of RAPT
relations. The expansion of TLA, the first program of Kramer, is not verified.

### 0.2 What exists in the engine

This session read these on disk on 2026-12-05, `main` at `21a517f3`.

Names and references:

- A face has a name from its provenance: the feature, the element and an optional sketch item (ADR-0058 item 4, ADR-0183
  item 2). The elements include `side`, `start` and `end` of an extrude and the faces `+x` to `-z` of a box
  (`Engine.Kernel/KernelSolid.cs`).
- A datum takes its plane from the parameters of the feature, never from the solid (ADR-0059, Context).
- An edge and a vertex of an extrude have names: `startEdge`, `endEdge` and `sideEdge` (ADR-0052 item 1).
- After each edit, the engine resolves each `CreateDatum` and each `AddSketchReference` again. A reference that does not
  resolve keeps its points and gets `W-SKETCH-REFERENCE-FAILED` (ADR-0052 item 8).
- A datum on a face that a cut removes gets `W-DATUM-REFERENCE-FAILED` and keeps its frame (ADR-0059 item 3). A split face
  keeps one name and one plane (ADR-0059 item 6). An edge or a vertex that a cut removes is out of that record (ADR-0059
  item 8).

Joints:

- A joint is `fixed`, `pivot` or `slider`. A body has one parent joint at most. A loop gives `E-JOINT-LOOP`, a second parent
  gives `E-JOINT-PARENT-IN-USE` (ADR-0193 items 1 and 6).
- `AddJoint` reads the frame of each connector one time (ADR-0193 item 2). The child takes
  `parent · frame(parent) · motion · flip · frame(child)⁻¹` (ADR-0193 item 3). The flip is a fixed half turn about U, so the
  two normals are always opposite. `JointRecord` has no field that chooses the alignment.
- A joint is `tight` or `loose`. A loose joint places nothing, but it still counts for the one parent and for a loop.
  `PlaceByConnectors` places a child one time and records no joint (ADR-0194 items 1, 2 and 4).
- The engine records the placements that a joint gives in a table for each step, beside the log, not in the log
  (ADR-0193 item 9).
- A later edit of a shape does not move the child, and a joint of a consumed body places nothing (register entry R-0083).
- `Rotate` takes a quaternion (ADR-0112).

Checks:

- `CheckInterference` gives one exact class for each pair: `Overlapping`, `Touching` or `Apart` (ADR-0182 item 3). An intended
  pair changes only the flag `fault`: "`fault` is true for a pair that overlaps and is not intended. A contact is not a fault"
  (ADR-0182 item 5). ADR-0182 item 5 also says: "the joints of P11 give the rule for a pair that must touch". Each joint declares
  its two bodies as an intended pair (ADR-0194 item 3).
- `meshOnly` is true for a mesh body and for a body with a curved face. The class is then exact for the triangles or the
  facets, not for the curve (ADR-0182 item 4).
- `CheckAssemblyOrder` tests the six axis directions by sweeps (ADR-0200).

Solvers and arithmetic:

- The sketch solver has `Status(sketch)` → `(Solved, Freedom)`, `PivotRatio = 1e-12` for a redundant row and
  `Tolerance = 1e-9` (`Engine.Core/Sketch/SketchSolver.cs`). ADR-0035 says: "the engine does not name the constraint that
  causes the conflict."
- The exact rationals are in `Engine.Kernel/Rational.cs`. `Engine.Core/Exact/` holds `Predicates.cs`.
- The probe of the determinism hash places joints (ADR-0193 item 3). The pipeline tests win-x64, linux-x64, osx-arm64 and the
  android-x64 emulator. "No proof of android-arm64 holds for the current probe" (register entry R-0090).

### 0.3 The inputs of the owner

- The owner review of 2026-12-04 is on the branch `owner-review-2026-12-04`, at
  `docs/proposals/2026-12-04-owner-review-pc.md`. It is not on `main`. Its section 1 asks for these capabilities, word for word:
  "Create a fixed joint while preserving the current relative position", "Position joint connectors independently of face
  centres", "Define connector offsets and orientation", "Ground a reference component", "Show which components remain free,
  partially constrained, or fully constrained", "Explain conflicting or invalid constraints". Its acceptance example: "arrange
  a shelf manually, fix its panels together, and retain the exact arrangement".
- On the same branch, commit `661f46b7` (TASK-0516) adds the record
  `docs/adr/0210-the-relations-of-an-assembly-and-the-context-of-the-person.md`, with the answers "All A" of 2026-12-05. It
  says: the joints "stay a kinematic tree with no solver"; J1 "a joint at the current place"; J3 the ground; J4 a status
  `grounded`, `fixed`, `moves` or `free`; J5 a joint that closes a loop is a check, which "holds" within 0.001 mm and a cosine
  above 1 − 1e-9. Row P11d of that record amends ADR-0193 item 6 and ADR-0157 item 3. The number 0210 collides with ADR-0210 on
  `main` (the class of a mesh pair from crossings).
- The brief of the parent session (2026-12-05) says: "A proposal for a 'fixed joint at the current place' was rejected by the
  owner as a virtual tool." No file in the repository records this rejection. It disagrees with J1 of the record on the branch.
  `CLAUDE.md` says: "A decision and the code disagree. Report both. The owner says which one is correct." Question Q9 of
  section 7 held it.
- On 2026-12-05 the owner answered Q9 with A: "keep the joint at the current place". So J1 of the record on the branch stays in
  force, and the statement of the brief is not correct.

### 0.4 The test of fit

The two sources of the rule on solvers, word for word:

- ADR-0157 item 3: "The engine computes each place from the tree with `+ - * /` only. No solver is in the engine."
- `docs/CHARTER.md`, non-goals (deferred): "A solver for a closed loop of joints."

The test of fit in this report has four rules:

1. Code that writes to the log uses `+ - * /`, `sqrt` and comparisons only (`CLAUDE.md`, the text before the determinism
   rules, and rule 1).
2. A rotation is a matrix, a quaternion or a cosine and a sine, never an angle (determinism rule 2).
3. No solver in the engine (ADR-0157 item 3). This report reads a sequence of closed-form steps, each with one unknown body,
   as "not a solver". That reading is not confirmed. Question Q1 of section 7 holds it.
4. A replay gives the same bits on the supported platforms (anti-objective 16).

The scale of fit:

- **Yes**: the mechanism keeps the four rules as it is.
- **Partly**: one named part keeps the four rules, and the entry names the part that does not.
- **No**: the mechanism breaks a named rule.

A fault of robustness (a wrong answer with no warning, an order with no meaning) goes under "Limits", not under "Fit".
"Probably affected" lists files and ADRs as an estimate, not as a plan.

## 1 Topic 1: stable references to faces and edges after an edit

The engine already uses the oldest published answer. Its names `(start | end | side, feature, sketch item)` are the scheme of
section 5.3 of Capoyleas, Chen and Hoffmann (1996). Onshape and Zoo use the same base. ADR-0052 already names the edges of an
extrude and resolves datums and sketch references again after an edit.

The gaps that stay are narrower:

- G1: an edge or a vertex after a boolean (ADR-0059 item 8);
- G2: an edge as the connector of a joint;
- G3: the choice of one piece of a split face;
- G4: a merged face;
- G5: the frame of a connector that `AddJoint` reads one time (R-0083).

### 1.1 Generic naming (Capoyleas, Chen and Hoffmann, 1996)

- Source: "Generic naming in generative, constraint-based design", CAD 28(1):17-26, Purdue technical report 94-011:
  <https://www.cs.purdue.edu/cgvlab/www/resources/papers/Capoyleas-Computer_aided_design-1996-Generic_naming_in_generative.pdf>
- Built: in the research system Erep at Purdue. No product.
- Mechanism:
  - A sweep names each side face by its sketch item, and each cap by start or end.
  - A merged face takes the name of the older geometry.
  - An edge is the cyclic list of its adjacent face names, plus the direction in which each face uses the edge, plus the
    direction of the feature.
  - When two entities have the same name, a "topological context" separates them. The context is a breadth-first search to a
    fixed depth in the graph of faces, edges and vertices. Then the order along the sweep separates them.
- Limits: a symmetric case stays ambiguous. A modifying operation then applies to each piece with the name.
- Fit: yes. The context is graph work. The orientation tests are signs of dot and cross products.
- Probably affected: G1, G3 and G4. Files: `Engine.Core/Queries/GetFacesQueryHandler.cs`, the names of `Engine.Kernel`, the
  datum resolver of ADR-0059 item 5. ADR-0052 and ADR-0059 item 8 need an amendment.

### 1.2 The face history graph (Kripac, 1997)

- Source: "A mechanism for persistently naming topological entities in history-based parametric solid models", CAD
  29(2):113-122. The agent did not open it (HTTP 403). The mechanism comes from three later papers that describe it.
- Built: the Autodesk patent US6445388 cites it. A use in a product is not verified.
- Mechanism: each face has (step, index in the step, surface type). A graph records each split, merge and delete. At each
  rebuild, a global match pairs the new faces with the old faces by their neighbours.
- Limits: two split pieces can change places, and a piece can be lost (Agbodan and others, 2003). The index in the step is the
  order of the kernel output. A wrong match gives no warning.
- Fit: yes. The graph is a function of the log, and the match is combinatorial.
- Probably affected: each command must report the history of its faces. That changes `Engine.Kernel` and the projection of
  ADR-0058.

### 1.3 Invariant and contingent entities, named shells (Agbodan and others, 2003; Marcheix, 2006)

- Sources: <https://www.lias-lab.fr/publications/7076/2003-ICSMA-AGBODAN.pdf> and
  <https://www.lias-lab.fr/publications/7550/2006-CAD-CAM-Marcheix.pdf>
- Built: on Open CASCADE (2003), and in a prototype of TopSolid (2006).
- Mechanism:
  - An invariant entity comes from the gesture only (a profile item times a path item).
  - A contingent entity comes from an intersection with other geometry.
  - A "shell" is a set of faces that descend from one invariant face. So a reference to "the top of the block" survives a
    split.
  - A match compares the faces that descend from one invariant face, with two ratios weighted by the lengths of their edges.
    A greedy pass takes the pair with the largest sum first.
  - The operation decides what a split means: a paint takes each piece, a protrusion takes one.
- Limits: on a tie, the 2006 paper takes "any cell".
- Fit: partly. The length of an arc needs an angle (rule 1); a chord length keeps rule 1. A tie that takes "any cell" breaks
  rule 4; a fixed order keeps it.
- Probably affected: the idea of a policy for each kind of reference (section 1.10).

### 1.4 Geometry-based names (Wang and Nnaji, 2005)

- Source: <https://msse.gatech.edu/publication/JCAD_PID_wang.pdf>
- Built: an add-on to Pro/Engineer Wildfire 2.0.
- Mechanism: a face is its surface plus its bounding surfaces. A curve is two surfaces. When two surfaces meet in several
  curves, the gradients at the end points separate them.
- Fit: partly. A curve named by two planes fits. A match by closeness and numeric gradients of general surfaces break rule 4.
- Probably affected: nothing beyond section 1.1. It is a second source for "an edge is a pair of faces".

### 1.5 Split index and merge list (Farjana, Han and Mun, 2016)

- Source: <https://academic.oup.com/jcde/article/3/2/161/5743368>
- Built: in TransCAD on ACIS.
- Mechanism: the pieces of a split face keep the base name plus "index:count", in the order of their bounding boxes. A merged
  face joins the base names. An edge is two face names joined by "#".
- Limits: the order can change after an edit that moves the pieces, with no warning.
- Fit: yes. The order of boxes is a comparison.
- Probably affected: a fallback qualifier for section 1.1. It has the same limit as section 1.2 (section 1.10).

### 1.6 Open CASCADE TNaming

- Sources: the OCAF user guide <https://occt3d.com/dev/doc/overview/html/occt_user_guides__ocaf.html> and the headers of
  version 7.8.0, for example
  <https://raw.githubusercontent.com/Open-Cascade-SAS/OCCT/V7_8_0/src/TNaming/TNaming_Evolution.hxx>
- Built: yes, in OCCT.
- Mechanism:
  - Each operation records pairs (old shape, new shape) with an evolution: PRIMITIVE, GENERATED, MODIFY, DELETE, REPLACE,
    SELECTED.
  - A selection stores a small name: an intersection of two faces for an edge, a filter by neighbours, and others.
  - `Solve()` evaluates the name again, or it fails.
- Limits: a forum thread of 2002 (<https://occt3d.com/dev/content/naming-face/index.html>) says that the two pieces of a split
  face do not get the label of the old face.
- Fit: yes, as a pattern. It needs the history of each operation from the kernel.
- Probably affected: the history has the cost of section 1.2. A name as a small expression is cheap.

### 1.7 The element map of FreeCAD 1.0 (realthunder)

- Sources: <https://github.com/realthunder/FreeCAD_assembly3/wiki/Topological-Naming-Algorithm>, the source file
  <https://raw.githubusercontent.com/FreeCAD/FreeCAD/main/src/App/ElementNamingUtils.h>, and the release notes of version 1.0
  in the documentation mirror
  <https://raw.githubusercontent.com/FreeCAD/FreeCAD-documentation/main/wiki/Release_notes_1.0.md>. The agent did not read the
  wiki site itself, because the site asked for a check against robots.
- Built: yes, in FreeCAD 1.0 (November 2024). The core function is `TopoShape::makeShapeWithElementMap`.
- Mechanism: a name carries its history as postfixes: `;:M` modified, `;:G` generated, `;:H` tag, `;:U` and `;:L` from an upper
  or a lower element. A long name becomes a hash.
- Limits (stated by the author and the release notes): the index of a split piece follows the order that OCCT returns; a guess
  for a missing element "is not always reliable"; the TNP "is not completely solved". In one test of the author (the wiki
  above), a recompute took 52 s, against 40 s before.
- Fit: yes. The name is a function of the history.
- Probably affected: nothing directly. It is evidence that the order of the kernel output must not qualify a piece.

### 1.8 Onshape: a reference is a query

- Sources: <https://cad.onshape.com/FsDoc/library.html>, <https://cad.onshape.com/FsDoc/modeling.html>, a forum explanation by
  a staff member
  <https://forum.onshape.com/discussion/28627/please-explain-externally-disambiguated-transient-robust-tracked-unstable-ids-etc>,
  and the help on Repair <https://cad.onshape.com/help/Content/repair.htm>
- Built: yes, in Onshape.
- Mechanism:
  - "A query does not reference entities, it simply encodes criteria."
  - A reference is a query that a pattern match evaluates on the history at each rebuild.
  - `qCreatedBy` gives the entities that a feature made. `startTracking(sketchId, sketchEntityId)` gives the side face of a
    sketch item.
  - `makeRobustQueriesBatched` can follow a split and a merge. An attribute on a split face goes to both pieces.
  - The order of `qNthElement` is "deterministic but arbitrary".
  - A repair replaces one reference in one operation, and it does not support a mate connector.
- Fit: yes. The evaluation is a pattern match with no numbers.
- Probably affected: G5. The engine already has this model for datums and sketch references (ADR-0052 item 8). A connector of a
  joint would take the same model: a name that the rebuild resolves again, not a frame that `AddJoint` reads one time. Files:
  `Engine.Core/Commands/JointResults.cs` (`Connector`), `Engine.Core/Commands/JointTree.cs`, the table of placements of each
  step (ADR-0193 item 9), the regeneration (ADR-0055). ADR-0193 names this alternative and its cost: the solid of a body at each
  step of the log (ADR-0054). A planar relation needs only a plane, and a datum takes its plane from the parameters of the
  feature (ADR-0059, Context). So a relation on planes can avoid that cost; a connector with an origin cannot. A repair command
  would go in `Engine.Core/Commands/` and `Engine.Core/Hosting/HandlerCatalog.cs`.

### 1.9 Other built systems

- Zoo KCL tags (<https://zoo.dev/docs/kcl-book/sketch_on_face.html>,
  <https://zoo.dev/docs/kcl-std/functions/std-sketch-getCommonEdge>): a tag on a sketch segment names the side face; `START`
  and `END` name the caps; `getCommonEdge([a, b])` names an edge by two faces. Fit: yes. The pages do not say what a split does.
- build123d selectors (<https://build123d.readthedocs.io/en/v0.11.1/_sources/tutorial_selectors.rst.txt>): no stored name; the
  program sorts and filters by geometry each time. Fit: yes for sorts along an axis. Limits: a reorder selects another entity
  with no warning. It is a possible query language for the client agent, not a stored reference.
- Creo Elements/Direct attributes
  (<https://support.ptc.com/help/creo_elements_direct/r20.7.0.0/advanced_documentation/integration_kit/reference/user_atts.html>):
  each attribute declares its behaviour on a split (`:copy` or `:detach`) and on a merge (`:maintain` or `:detach`). Fit: yes.
- Bidarra (persistent feature faces in a cellular model): search snippets only (section 8).

### 1.10 Summary for topic 1

The solutions that fit are generative and use the history: Capoyleas, OCCT as a pattern, Onshape, KCL. In the sources that the
agents read, these candidates address the five gaps:

1. G1 and G2: an edge is the pair of its two face names (Capoyleas, OCCT, KCL, Farjana). When the pair is not unique, a
   qualifier is added.
2. G3: a piece of a split face takes a qualifier. A first candidate is the names of the faces that bound the piece, for example
   the side of the cutting tool. A fallback is the order along the direction of the feature. That fallback can swap two pieces
   with no warning, which is the failure of section 1.2. A candidate that limits it: record that a reference resolved by order,
   and warn when the count of pieces changes. The order of the kernel output is not a candidate (section 1.7).
3. G3: each kind of reference has a split policy (Creo, Onshape, Marcheix). A candidate: a modifying operation takes each piece;
   a connector takes the piece that the qualifier selects, or keeps its old frame with a warning, as a datum does today.
4. G4: a merged face keeps the oldest name (Capoyleas; the bracket list of FreeCAD).
5. G5: section 1.8.

A mesh connector (ADR-0209) has no B-Rep face, so face names do not apply to it.

## 2 Topic 2: assembly constraints with no iterative numeric solver

In the sources that the agents read, each built system that handles general mates uses a global solver, and the documents of
Onshape and CadQuery say so. Each built system with no solver places a child frame onto a frame that is already known, one
time. Between the two, the academic sources give a sequence of closed-form steps, each with one side already placed.

### 2.1 Degrees-of-freedom analysis (Kramer)

- Sources: "Solving Geometric Constraint Systems", AAAI-90, <https://cdn.aaai.org/AAAI/1990/AAAI90-106.pdf>; the patent
  US5452238, <https://patents.google.com/patent/US5452238>; Bhansali, Kramer and Hoar, JAIR 4 (1996),
  <https://arxiv.org/abs/cs/9606101>. The agents did not open the book (MIT Press, 1992).
- Built: the program TLA (Schlumberger, AAAI-90), then GCE, which drove the 2D sketcher of Applicon Bravo (JAIR).
- Mechanism:
  - Each body has markers (a point and two axes) and a state of remaining DOF: 3 translations and 3 turns at the start.
  - A table of "plan fragments", indexed by (translational DOF, rotational DOF, kind of constraint), moves the body with its
    remaining freedoms only. Each entry gives the new state.
  - A plan fragment needs one marker that is already known. Kramer calls this "action analysis".
  - Two partly fixed bodies need the intersection of their loci ("locus analysis") and a branch variable that the user selects.
  - JAIR quotes the book: the final DOF state does not depend on the order of the constraints.
- Limits: the AAAI paper says that some problems "require iterative solutions" and that a degenerate input fails. The patent
  falls back to an optimisation. JAIR inserts an iterative loop to find a point of minimum motion on a locus.
- Fit: partly. Action analysis fits rules 1 to 4: a turn "by the angle between v1 and v2" is a quaternion from the two vectors,
  with one square root. Locus analysis around a loop, the fallback and the search of minimum motion do not fit rule 3.
- Probably affected: a state of remaining DOF for each body, and a small table of steps. Files: `JointTree.cs`,
  `Engine.Core/Placements.cs`, `Engine.Contracts/Joints/JointRecord.cs`. ADR-0193 items 1, 3 and 6.

### 2.2 Placement of one element from three known elements (Hoffmann and Vermeer, 1995)

- Source: "Geometric constraint solving in R2 and R3",
  <https://www.cs.purdue.edu/cgvlab/www/resources/papers/Hoffmann-Computing_in_Euclidean_Geometry-1995-Geometric_Constraint_Solving_in_R2_and_R3.pdf>
- Built: research only.
- Mechanism: in 3D, points and planes only. Case 4 places a point from three known planes: "three linear equations ... one
  solution in general". Two parallel planes make it degenerate. Cases 1 to 3 need one quadratic equation, so two solutions.
- Limits: some merges of three clusters form an octahedron. That problem equals the problem of a Stewart platform, with up to 16
  solutions.
- Fit: partly. Cases 1 to 4 fit. The octahedral merges do not fit rule 3.
- Probably affected: the translation step of the shelf (section 5.1).

### 2.3 Decomposition of constraint graphs (Owen; Fudos and Hoffmann; Hoffmann, Lomonosov and Sitharam; Joan-Arinyo)

- Sources: Fudos and Hoffmann, technical report CSD-TR-96-007,
  <https://www.cs.purdue.edu/cgvlab/www/resources/papers/Fudos-ACMTOG-1997-A_Graph_Constructive_Approach_to_Solving_Systems_of_Geomeric_Cons.pdf>;
  Hoffmann, Lomonosov and Sitharam, part I, <https://www.cs.purdue.edu/cgvlab/papers/cmh/decompJSC01a.pdf>; Fudos, Hoffmann and
  Joan-Arinyo, <https://arxiv.org/abs/1608.05205>; a project sheet of Joan-Arinyo,
  <https://www.cs.upc.edu/~robert/teaching/master/projectes/projecte9.pdf>. The agents did not open Owen (1991) or Latham and
  Middleditch (1996).
- Built: the Purdue solvers. A link from Owen's method to the 2D DCM of D-Cubed is not verified.
- Mechanism: find rigid clusters, merge three clusters that share three elements, and place each cluster by a translation and a
  turn. Each step solves at most one quadratic equation.
- Limits: the closed-form family is 2D. Fudos, Hoffmann and Joan-Arinyo write that graph analysis for spatial problems "is not
  nearly as mature". Joan-Arinyo writes that 2D techniques "do not generalize to 3D". The plans of Hoffmann, Lomonosov and
  Sitharam give each subsystem to an "algebraic/numeric solver".
- Fit: partly. The 2D steps fit and concern the sketch solver. In 3D, only the analysis fits, as a test that refuses a set that
  does not decompose.
- Probably affected: no assembly file. The agents found no 3D closed-form method for general loops in the sources that they read.

### 2.4 RAPT: a table of standard solutions for pairs of relations (Edinburgh)

- Source: Corner, Ambler and Popplestone, IJCAI-83, <https://ijcai.org/proceedings/1983/0203.pdf>. Verified by this session. The
  agents did not open the paper of 1980 (Popplestone, Ambler and Bellos, Artificial Intelligence 14).
- Built: yes, at the University of Edinburgh, as an offline language for robot assembly.
- Mechanism:
  - Each body position is a 4×4 matrix. A relation is `f2 ** p2 = Rel(v) ** f1 ** p1`, with free parameters v.
  - `AGPP(x, y, θ)` is a plane face against a plane face.
  - The system does not form equations. It applies "standard solutions" to a pair of relations. Two `AGPP` relations give `LIN`,
    "a relation with only one degree of spatial freedom".
  - A `FIX` relation merges two positions.
  - The text says: the system "is completely determinate".
- Limits (stated): "Not all pairs of relations have a solution. In some cases there are two results, in others the relation is
  not expressible". Three constraints taken two at a time can miss a unique solution. Cycles of at most four bodies are chained
  and intersected. Three revolute joints are not solved.
- Fit: partly. The table of pairs fits if θ becomes a cosine and a sine (rule 2). The chaining around a cycle does not fit
  rule 3.
- Probably affected: the shape of the list in section 5.1. In RAPT the two relations are between the same pair of bodies. For the
  shelf the parents differ, so each relation must be written in the frame of the Document first. That needs each parent placed
  before the child.

### 2.5 The group of displacements (Hervé)

- Sources: the agents did not open Hervé (1978, 1999). The notes of J. Angeles, McGill MECH541, section 2.6, verified by this
  session: <https://cim.mcgill.ca/~rmsl/Index/Documents/MECH541/LN-140125pp59-60.pdf>
- Built: theory, used in the analysis of mechanisms.
- Mechanism: the subgroups of displacements (for example revolute, prismatic, cylindrical, planar, spherical) combine by product
  and by intersection. In the Sarrus mechanism, the two legs give the planar subgroups F(u) and F(v). Their intersection is "the
  prismatic subgroup of translations in the direction w = v × u". F(u) is the set of the motions in a plane with normal u.
- Limits (an analysis of the agents): a relation to a placed parent is a coset, not a subgroup. Two cosets meet in a coset, or
  not at all. "Not at all" is a conflict.
- Fit: yes, as the layer that gives each body its kind of remaining motion, with dot and cross products and integer counts.
- Probably affected: the status of a body and the names of its free motions, in a query result.

### 2.6 Thomas and Torras (1988); Turner, Subramaniam and Gupta (1992)

- Sources: abstracts only: <https://api.openalex.org/works/doi:10.1109/56.9300> and
  <https://api.openalex.org/works/doi:10.1109/70.182674>
- Mechanism (abstracts): continuous groups replace chains of matrix products. Several constraints between two parts reduce to
  "a single net constraint".
- Fit: not verified. The abstracts suggest the family of sections 2.4 and 2.5.

### 2.7 Built systems that place parts with no solver

| System | Source | Mechanism | Fit |
|---|---|---|---|
| build123d joints | <https://build123d.readthedocs.io/en/latest/how_to/joints.html> | A one-time move of the child onto a frame; it "does not bind them in any way". The method is `attach()` on the branch `dev` and `connect_to` in the documents of v0.11.1. Angles in degrees. | Partly: degrees break rule 2. Same model as `PlaceByConnectors` (ADR-0194 item 4). |
| FreeCAD Attacher | <https://raw.githubusercontent.com/FreeCAD/FreeCAD/main/src/Mod/Part/App/Attacher.cpp> | One object takes up to four references, from different objects: "Align O-Z-X" and five other axis orders, "XY plane by 3 points", "Midplane". Cross products and normalisation, then an offset. No three-plane mode. | Partly: the plane modes fit; "Inertia CS" uses an eigen solve. A precedent for one body with references on several parents, evaluated one time in order. |
| FreeCAD Assembly4 | <https://codeberg.org/zolko/assembly4> | A tree of local frames and expressions; "a true constraint solver was not needed". | Yes, if no trigonometry of an expression reaches the log. |
| Fusion as-built joint, rigid group | <https://help.autodesk.com/cloudhelp/ENU/Fusion-Assemble/files/ASM-AS-BUILT-JOINT.htm>, <https://help.autodesk.com/cloudhelp/ENU/Fusion-Assemble/files/ASM-RIGID-GROUP.htm> | An as-built joint defines motion "without repositioning" the components. A rigid group locks the current relative placement. | Yes. Section 0.3 gives the two positions of the owner on this kind of joint. |
| Onshape mate connectors and Group | <https://cad.onshape.com/help/Content/Assembly/assembly_mate_connector.htm>, <https://cad.onshape.com/help/Content/Assembly/group.htm> | A connector starts on an inference point (a centroid, a midpoint, a corner, a point of an axis), then takes an offset, a turn and a flip. Group fixes instances by their origins. | Yes. It addresses "Position joint connectors independently of face centres" and "Define connector offsets and orientation" (section 0.3). |

### 2.8 Built systems with a global solver

- Onshape: "Onshape solves Mates simultaneously so order won't affect a Mate"
  (<https://cad.onshape.com/help/Content/mate.htm>). A staff member explains that a four-bar can flip between solutions
  (<https://forum.onshape.com/discussion/comment/36986>). Siemens lists Onshape as a licensee of D-Cubed
  (<https://blogs.sw.siemens.com/plm-components/geometric-constraint-solving-1-introduction/>). Fit: no (rule 3).
- CadQuery: CasADi with IPOPT, tolerance 1e-14
  (<https://raw.githubusercontent.com/CadQuery/cadquery/master/cadquery/occ_impl/solver.py>). The start location selects the
  solution. Fit: no (rules 3 and 4).
- FreeCAD 1.0 Assembly: the Ondsel solver has a class `NewtonRaphson`
  (<https://raw.githubusercontent.com/FreeCAD/OndselSolver/main/OndselSolver/NewtonRaphson.h>). Issue #18808 reports a loop that
  breaks when it moves (<https://github.com/FreeCAD/FreeCAD/issues/18808>). Fit: no (rule 3).
- SolidWorks: the third-party terms of 2026 name "D-Cubed components"
  (<https://www.3ds.com/assets/Terms/ThirdPartyTerms/SOLIDWORKS_Desktop_2026.pdf>). The component is not named, so the kind of
  solver is not verified.

## 3 Topic 3: diagnosis of redundant and conflicting constraints

The main finding: a test of rank finds dependence only. It cannot tell a redundant relation (dependent, and its value agrees)
from a conflicting relation (dependent, and its value disagrees). Ait-Aoudia and others say this directly (section 3.3), and the
papers on the witness method say it too (section 3.4). A second test with the values must decide it.

The engine has one practice already: the sketch solver uses a pivot ratio and a tolerance, and it does not name the constraint
in conflict (section 0.2). A proposal must say if it reuses that code, sits beside it or replaces it.

### 3.1 The rank of the wrench system of one body (Adams and Whitney, 1999; Lee and Saitou)

- Source: Lee and Saitou, J. Mech. Design, <https://public.websites.umich.edu/~kazu/papers/jmd-06-byungwoo.pdf>. It describes
  the method of Adams and Whitney (ISATP 1999), which the agent did not open.
- Built: research. The dialog "Mechanism Status and Redundancies" of Inventor reports a similar count; its mechanism is not
  documented.
- Mechanism:
  - Each relation gives a matrix of wrenches: the directions of force and moment that it constrains.
  - Several relations on one body act in parallel, so their wrench spaces join.
  - No over-constraint when the rank of the union equals the sum of the ranks. The remaining DOF is 6 minus the rank.
  - The intersection of the wrench spaces names the directions that two relations both constrain.
- Limits: the rank is first order. For cylinders and points in special positions, the first-order rank can differ from the true
  mobility (section 3.4).
- Fit: yes. A planar relation with normal n through a point p gives the row (n, p × n) and two pure moments at a right angle to
  n. Each entry is a sum of products of the inputs. A scale of a row does not change the rank, so no square root. Gaussian
  elimination, or the fraction-free elimination of Bareiss, uses `+ - * /` only.
- Probably affected: a new query (no name yet) with the rationals of `Engine.Kernel/Rational.cs`. A query writes nothing to the
  log. If a command must also classify (section 5.1), one shared exact function can serve the query and the command.

### 3.2 The value test at the recorded placement

- Source: a design sketch of the agent of topic 3, from the rule of FreeCAD PlaneGCS (section 3.7) and Ait-Aoudia and others
  (section 3.3).
- Mechanism: the engine has the placement of each body (the table of each step, ADR-0193 item 9). A dependent relation is
  redundant when its residual at that placement is exactly zero, and conflicting when it is not.
- The test of two pairs of directions with no square root (a design sketch, not proved):
  - the pairs (a1, a2) on the child and (t1, t2) as targets agree in angle when the sign of a1 · a2 equals the sign of t1 · t2,
    and (a1 · a2)² |t1|² |t2|² = (t1 · t2)² |a1|² |a2|²;
  - three pairs agree in hand when the sign of a1 · (a2 × a3) equals the sign of t1 · (t2 × t3).
- Fit: yes.
- Limits: an exact test makes "almost parallel" independent. A board that a `Rotate` turned by a quaternion with rounded parts
  has normals that are not exactly at a right angle to the axes. Two faces that the person designed parallel can then give a
  conflict and never a redundancy. Question Q3 of section 7 holds the choice.

### 3.3 Structural methods: bipartite matching, Dulmage-Mendelsohn, the pebble game, body-and-cad counting

- Sources: Ait-Aoudia, Jegou and Michelucci, "Reduction of constraint systems", <https://arxiv.org/pdf/1405.6131>; Lee and
  Streinu, <https://arxiv.org/abs/math/0702129>; Haller and others, body-and-cad, <https://arxiv.org/abs/1006.1126>; Lee-St. John
  and Sidman, <https://arxiv.org/abs/1210.0451>; Farre and others, <https://arxiv.org/abs/1306.1572>.
- Built: research prototypes.
- Mechanism: count the DOF and the constraints on a graph. Dulmage-Mendelsohn splits a system into well-constrained,
  over-constrained and under-constrained parts. A pebble game accepts or refuses each constraint. Farre and others also give the
  "fundamental circuit", the minimal set in a dependency. Body-and-cad has 21 kinds of constraints between rigid bodies in 3D.
- Limits: each method is generic. It calls two parallel planar relations independent. Ait-Aoudia and others write that the
  graph "cannot distinguish" redundant from contradictory equations. Farre and others show that a special position, such as
  two parallel bars, makes a generically rigid system flexible. The bodies of a shelf are in a special position by design.
- Fit: yes (integer work).
- Probably affected: for a few relations on one body, the exact rank of section 3.1 gives more. A structural method is a
  candidate only for large systems.

### 3.4 The witness configuration (Michelucci and others)

- Sources: Foufou and Michelucci, "Interrogating witnesses for geometric constraint solving",
  <https://dominiquemichelucci.neocities.org/PAPERS/FoufouMichelucci_ic.pdf>; Michelucci, Schreck, Thierry, Fünfzig and Génevaux,
  SPM 2010, <https://dominiquemichelucci.neocities.org/PAPERS/SM2010_WITNESS_BASED_DECOMPOSITION.pdf>; Lamarque and Michelucci,
  draft, <https://jga2006.projet.liris.cnrs.fr/PAPIERS_RESUMES_PRESENTATIONS/neutral.pdf>. The agent did not open the original
  paper (CAD 2006).
- Built: research prototypes.
- Mechanism:
  - Take a solution of the system with other values: the "witness".
  - Compute the Jacobian at the witness. Add the rows one at a time with Gauss-Jordan elimination. A row that becomes zero is
    dependent.
  - When one row is dependent, the minimal dependent set is unique. A greedy pass that removes one row at a time finds it.
- Arithmetic: the papers use the integers modulo a prime near 10⁹, which has a small chance of error, or rational witnesses.
  SPM 2010 makes its witness with a floating-point subdivision solver.
- Limits: first order only. The witness must be typical. Dependence is not consistency.
- Fit: partly. With the recorded placement as the witness and exact rationals, it fits; it is then section 3.1 with a greedy
  circuit. The random prime breaks rule 4, and the subdivision solver breaks rule 3.
- Probably affected: the name of the minimal set when one row is dependent.

### 3.5 A minimal conflict from a consistency test: QuickXplain and the deletion filter

- Sources: Junker, AAAI 2004, <https://cdn.aaai.org/AAAI/2004/AAAI04-027.pdf>; the deletion filter of Chinneck and Dravnieks
  (1991), described in <https://arxiv.org/pdf/2308.12923>.
- Built: QuickXplain in a product of ILOG (per the paper). CPLEX, Gurobi and Mosek isolate an irreducible infeasible set (per
  the second source).
- Mechanism: QuickXplain divides the set in two halves and recurses. It gives the preferred minimal conflict for a total
  order. The deletion filter removes each constraint in turn and keeps it only when its removal makes the set consistent. One
  pass of n tests gives one minimal set.
- Limits: the test must answer "does any placement satisfy this subset?". The residual at the recorded placement (section 3.2)
  does not answer that question. Example: A, B and C conflict, and the placement came from A and B. Without A, the set {B, C}
  can be consistent at another placement, but the residual test still reports a conflict. So the test must place each subset
  again, for example with the closed form of section 5.1. Then the filter covers only the kinds that have a closed form.
- Fit: yes, with such a test and a fixed order, for example the order of the log.
- Probably affected: the name of the minimal set when more than one row is dependent.

### 3.6 Jermann, Neveu and Trombettoni; Hoffmann, Sitharam and Yuan

- Jermann and others, IJCAI-03, <https://ijcai.org/proceedings/2003/0034.pdf>: a maximum flow with an overload equal to the
  "degree of rigidity" finds an over-rigid subsystem. They show that the method "Dense" of Hoffmann removes the wrong count for
  two parallel lines. The degree of rigidity needs geometry, and sometimes a theorem prover. Fit: yes (integer work).
- Hoffmann, Sitharam and Yuan, "Making constraint solvers more usable: overconstraint problem", CAD 2004: the citation is
  confirmed; the mechanism is not verified.

### 3.7 What built tools report

| Tool | Source | What it reports | Fit |
|---|---|---|---|
| SolidWorks MateXpert | <https://help.solidworks.com/2020/english/SolidWorks/sldworks/c_MateXpert_Overview_SWassy.htm> | "Subsets of mates with problems" and the misalignment of each unsatisfied mate. A redundant distance mate is also "over defining". The mechanism is not documented. | No (rule 3). It shows a form of the text to the user. |
| Inventor Relationship Conflict Analysis | <https://help.autodesk.com/cloudhelp/2026/ENU/Inventor-Help/files/GUID-DFA9CE53-1281-4360-87DE-F3E0C5FA688E.htm> | "A minimal set" of relationships that cannot coexist. | No (rule 3). The only tool in the sources that states a minimal set. |
| Inventor Mechanism Status and Redundancies | <https://help.autodesk.com/cloudhelp/2014/ENU/Inventor/files/GUID-19874C86-E7FF-4EB0-A729-ECA35FE2A479.htm> | The degree of redundancy and of mobility for each closed chain, and a proposed change of a joint kind. | No (rule 3). The proposal of a weaker kind is a possible behaviour of the client agent. |
| SolveSpace | <https://raw.githubusercontent.com/solvespace/solvespace/master/src/system.cpp>, `src/textscreens.cpp` (branch `master`, read on 2026-12-05) | Removes one constraint at a time and lists each one whose removal restores full rank: "remove any one of these to fix it". The rank uses a floating-point QR. | Partly: the remove-one shape fits; the floating-point rank breaks rule 4. |
| FreeCAD PlaneGCS | <https://raw.githubusercontent.com/FreeCAD/FreeCAD/main/src/Mod/Sketcher/App/planegcs/GCS.cpp> | Conflicting, redundant and "partially redundant" constraints, from a pivoted QR (threshold 1e-13) and a numeric solve again. | Partly: the separation fits; the thresholds and the solve do not. |
| FreeCAD Assembly (Ondsel) | <https://raw.githubusercontent.com/FreeCAD/FreeCAD/main/src/Mod/Assembly/App/AssemblyObject.cpp> | Redundant joints and a DOF count. The agent found no minimal conflicting set. | No (rule 3). |
| Onshape | <https://cad.onshape.com/help/Content/Assembly/mates.htm> | A red "problematic Mate". "Mate overdefines the assembly" appears in forum threads; one came from a link 0.01 mm off. | No (rule 3). |
| Fusion | <https://www.autodesk.com/products/fusion-360/blog/get-past-joint-error-message-tutorial/> (2023-04-17) | "Would result in a conflict" for a four-bar with a face offset of 0.001. | No (rule 3). In an exact engine that offset is a real conflict. |

"Partially redundant" in PlaneGCS: one constraint makes several equations, and only some of them are redundant.

## 4 Topic 4: one-sided contact against a two-sided relation

In the sources that the agents read, no CAD tool stores a one-sided contact as a record that it checks again after an edit.
Each "touch" mate of a tool is a two-sided equality plus a sign: SolidWorks Anti-Aligned, Inventor Mate, NX Touch (search
snippet only), the flip of Onshape and the Reverse button of FreeCAD. The `AGPP` relation of RAPT is also two-sided; that it
needs opposite normals is not verified. A one-sided contact appears in two places only: simulations during a drag or an
analysis, and interference reports that separate a touch from an overlap. The engine has the second (ADR-0182).

### 4.1 Signs on a two-sided mate

- SolidWorks alignment (<https://help.solidworks.com/2017/English/SolidWorks/sldworks/c_Mate_Alignment_SWassy.htm>): Aligned
  means normals in the same direction; Anti-Aligned means opposite normals.
- Inventor Mate and Flush
  (<https://help.autodesk.com/cloudhelp/2025/ENU/Inventor-Help/files/GUID-0F500089-4F69-41C5-AFE8-B58AC9E8E15E.htm>): opposite
  normals give Mate ("face to face"); else Flush.
- NX Touch Align (search snippet only): Touch means opposite normals, Align means the same normals. "Prefer Touch" lets the
  solver change to Align when Touch over-constrains.
- FreeCAD Assembly (`JointObject.py`): the frames match "in the current closest direction, ie either matched or flipped".
- Fit: a sign chosen in the command fits. "Prefer Touch" breaks rule 3, and "closest direction" breaks rule 4 unless the start
  state is in the log.
- Probably affected: the engine has no sign today; its flip is fixed (section 0.2). A sign does not make a contact.

### 4.2 Limits on a value

- SolidWorks Limit mates (<https://help.solidworks.com/2022/English/SolidWorks/sldworks/t_Limit_Mates_SWassy.htm>), the limits of
  Onshape, `LengthMin` and `AngleMin` of FreeCAD.
- Mechanism: a minimum and a maximum on one distance or angle. A minimum of zero is a stand-in for a contact on one measured pair
  only.
- Fit: yes. The engine has limits (ADR-0193 item 5).

### 4.3 Simulations during a drag

- SolidWorks Collision Detection and Physical Dynamics
  (<https://help.solidworks.com/2018/English/SolidWorks/sldworks/t_Collision_Detection_SWassy.htm>): a sampled check from 0.02 mm
  to 20 mm, "Stop at collision", and a push by forces.
- Inventor Contact Solver
  (<https://help.autodesk.com/cloudhelp/2023/ENU/Inventor-Help/files/GUID-0BBD4ACE-7BD1-40BF-A011-74416B229035.htm>) and Fusion
  contact sets (<https://help.autodesk.com/cloudhelp/ENU/Fusion-Assemble/files/ASM-CONTACT-SETS.htm>): a part stops at a touch, or
  pushes another part, during a drag.
- SolidWorks Motion contact
  (<https://help.solidworks.com/2024/English/SWConnected/motionstudies/HIDD_DVE_SIM_3DCONTACT.htm>): a penalty force with a power
  of the penetration.
- Creo cam-follower with liftoff
  (<https://support.ptc.com/help/creo/creo_plus/usascii/simulate/mech_des/cams_liftoff.html>): without liftoff the cams stay in
  contact (two-sided); with liftoff they "separate and collide" and "do not interpenetrate". One flag changes the contact from
  two-sided to one-sided.
- Fit: "Stop at collision" is the travel check of ADR-0195 and ADR-0196. The push, the penalty force and the dynamics break rule
  1 (a power function) and anti-objective 15 ("No solver for the dynamics of rigid bodies or of contact"). The flag of Creo, as
  an idea, fits.

### 4.4 Interference reports with classes

- Fusion (<https://help.autodesk.com/cloudhelp/ENU/Fusion-Model/files/SLD-INTERFERENCE.htm>): "Include Coincident Faces" reports
  a touch as a result with zero volume; an overlap has a volume.
- SolidWorks (<https://help.solidworks.com/2024/english/SolidWorks/sldworks/HIDD_DVE_INTERFERENCE.htm>): "Treat coincidence as
  interference"; "Ignore" for each result; separate folders for fasteners and threads.
- CATIA DMU (<https://staff.city.ac.uk/~ra600/ME2105/Catia%20course/CATIA%20Tutorials/asmug_C2/asmugbt1101.htm>): the classes
  Clash, Contact and Clearance. A search snippet says that CATIA computes them on a tessellation with a band of tolerance.
- Fit: the classes fit, and the engine computes them exactly (ADR-0182 item 3). The tolerance band breaks rule 4 only if its
  value is not in the log.

### 4.5 ASSEMCAD: a mate does not hide an overlap

- Source: Dong and others, "ASSEMCAD: Production-Ready CAD Assembly Generation from Natural Language", arXiv:2607.05123,
  submitted 6 July 2026, <https://arxiv.org/abs/2607.05123>. This session verified the title, the authors, the date and the words
  "deterministic mate transformations" in the abstract. The agent read the other details in the HTML version.
- Built: a research system. The agent found no code link.
- Mechanism (the agent, from the paper's sections 4.4 and B.7):
  - Each mate is a closed-form transform with a half turn about the local x axis, so the two z axes are opposite.
  - After the build, a check computes the overlap volume of each pair.
  - A mate does not exempt its pair from that check, except a mate of a kind that expects an overlap: `gear_mesh`,
    `press_fit`, `thread_engage`.
- Fit: yes.
- Probably affected: today a touch is never a fault, and an overlap of an intended pair is not a fault (ADR-0182 item 5). The
  ASSEMCAD rule changes one thing: an overlap of an intended pair becomes a fault again, unless the relation is of a kind that
  expects it. Files: `Engine.Core/Queries/CheckInterferenceQueryHandler.cs`. ADR-0182 item 5 and ADR-0157 item 5 need an
  amendment.
- Limits for this engine: a pin in a hole of the same radius on facets can give `Overlapping` with `meshOnly` true
  (ADR-0182 item 4). An overlap from crossings of a mesh pair has `volume` 0 (ADR-0182 item 4, by ADR-0210 of `main`). So the
  rule must read the class `Overlapping`, not a volume, and it must say what it does for `meshOnly`.

### 4.6 Theory: an equation against an inequality

- Hirukawa, Matsui and Takase, 1991 (<https://www.jstage.jst.go.jp/article/jrsj1983/9/4/9_4_415/_article/-char/en>, abstract
  only): a two-sided constraint gives linear equations; a one-sided constraint gives linear inequalities, and the velocities make
  a convex cone.
- Hirai, 2002 (<https://www.sice.jp/e-trans/papers/E2-2.pdf>): each contact gives dᵀq ≥ 0. A part can come off only when the set
  of admissible motions holds a q that is not zero.
- Baraff, Mattikalli, Repetto and Khosla, CMU-RI-TR-93-13
  (<https://publications.ri.cmu.edu/storage/publications/pub_files/pub1/baraff_david_1993_1/baraff_david_1993_1.pdf>):
  n · (da − db) ≥ 0, written only at the corners of the hull of a planar contact area. The stability solve is a linear program.
- Xiao and Ji, 2001 (<https://webpages.charlotte.edu/xiao/pdf/IJRRXiaoJi.pdf>): a principal contact is a pair of surface
  elements; a contact formation is a set of them; a translation v is possible when v · n ≤ 0, with n into the static body.
- Latombe and Wilson, Sandia report SAND94-3124
  (<https://digital.library.unt.edu/ark:/67531/metadc792498/m2/1/high_res_d/90199.pdf>): a spatial relation records whether the
  outer normals are the same or opposite, plus a signed distance. Contact is distance zero. An overlap means "not a possible
  assembly". The blocking graphs give the order of assembly. The agent did not open the paper of 1994 by the same authors.
- Ohwovoriole and Roth, 1981 (DOI 10.1115/1.3254979, abstract only): reciprocal, repelling and contrary screws.
- Fit: the test of one given direction is a dot product, so it fits. A linear program for stability breaks rule 3.
- Probably affected: the half-space of free motion of a contact could extend `CheckAssemblyOrder` (ADR-0200). The cone is first
  order and local; the sweeps of ADR-0200 are global.

### 4.7 A one-sided contact in this engine (design sketch)

No single source has this design. It joins sections 4.4 to 4.6.

1. Two candidate forms:
   - a contact as its own record: two plane faces, their outward normals from the B-Rep, and the requirement that the normals
     are opposite;
   - a one-sided flag on a planar relation, as the liftoff flag of Creo (section 4.3).
   A proposal must choose (question Q8).
2. After each edit, a check (not a solve) gives one result, with `+ - * /` and comparisons only. The tests run in this order,
   and the first that applies gives the result:
   - wrong side: the normals are not opposite (a flush, not a contact);
   - penetration: the class of the pair is `Overlapping`;
   - gap: the signed distance of the two planes is above zero, or the two face polygons share no area;
   - holds: else.
   "Area" here means the intersection of the two face polygons in their common plane.
3. With the rule of section 4.5, a declared contact needs no exemption: a touch is never a fault.
4. The free directions of a body are the cone {v | nᵢ · v ≥ 0}. The agent proposed to test the candidates nᵢ and
   ±(nᵢ × nⱼ). That set is incomplete. Counterexample: a board between two sides, n2 = −n1. The cone is the plane at a right
   angle to n1, n1 and n2 each fail one inequality, and n1 × n2 = 0. A larger candidate set must add directions at a right
   angle to each nᵢ. No candidate set is proved.

## 5 Topic 5: partial relations from several parents, with no loop solver

The shelf case: a board against the inner face of the left side, against the front face of the back, and at a distance from
the floor. Three partial relations from three parents. The sources give one simple option that keeps the tree (section 5.1), a
closed-form sequence for several parents (section 5.2), and built tools that use per-coordinate rules for boards on the axes
(section 5.5).

### 5.1 The simplest option: one parent joint and connector offsets

- Sources: the connector model of Onshape (section 2.7); "a fixed distance from an adjacent panel" of Polyboard (section 5.5);
  J1 and J2 of the record on the branch of the owner review (section 0.3).
- Mechanism: the board has one fixed joint, for example to the left side. Its connector has an offset, so the board stands at a
  distance from the back and from the floor. ADR-0193 item 6 and ADR-0157 item 3 do not change.
- Limits: the board follows the left side only. An edit of the back or of the floor does not move it. Nothing checks that the
  board still touches the back.
- Fit: yes.
- Probably affected: a connector offset in `JointRecord` and `JointTree.cs`. A change of `Engine.Contracts` all the same.

### 5.2 A sequence of closed-form steps for several parents (design sketch)

The agents of topics 2 and 5 wrote this sketch. Each step agrees with sections 2.1, 2.2, 2.4 and 2.5. Nobody proved the
procedure as a whole or tested it.

The condition: each parent is placed before the child. The relations make a DAG, and the engine evaluates the bodies in a
topological order. Each equation then has one unknown body only. Kramer calls this case action analysis. A cycle stays refused.
That this sequence is "not a solver" is a reading (question Q1).

Symbols: aᵢ is the normal of the child face i in the frame of the body; nᵢ is the normal of the parent face i in the frame of
the Document; tᵢ = −nᵢ is the target of aᵢ; R is the turn of the child; t is its translation; cᵢ is the right side of the
equation of relation i.

1. Turn.
   - No relation: three free turns. One relation, or relations with parallel normals: one free turn about that normal.
   - Two relations with normals that are not parallel fix the turn. Gram-Schmidt on each side: e1 = a1,
     e2 = normalise(a2 − (a2 · e1) e1), e3 = e1 × e2. The same for the targets. Then R = [t1 t2 t3] · [e1 e2 e3]ᵀ. One square
     root for each side, and no angle.
   - The test "not parallel" compares |a1 × a2|² with a limit. That limit is a tolerance on an angle. The charter has only one
     global length tolerance (question Q3).
   - Consistency: a1 · a2 must equal t1 · t2. A third relation must satisfy R a3 = t3. When it does, it is redundant.
2. Translation. With R known, each planar relation is one linear equation nᵢ · t = cᵢ.
   - Three equations with det = n1 · (n2 × n3) not zero: t = (c1 (n2 × n3) + c2 (n3 × n1) + c3 (n1 × n2)) / det. The normals
     need not be at a right angle.
   - Two equations leave a line along n1 × n2: one free translation.
   - Two equations with parallel normals fix one coordinate two times. With n2 = n1, equal values c2 = c1 are redundant. With
     n2 = −n1, the redundant case is c2 = −c1. Else the two conflict. Example: a board between the left side and the right side.
     Its width must equal the gap.
3. Status. The ranks give the remaining motion, which is the subgroup of Hervé: no free turn and no free translation is "fixed";
   else "partly fixed", with the names of the free motions.

The rounding: R comes from `sqrt` in doubles. So "a1 · a2 = t1 · t2" and "R a3 = t3" are exact only for normals on the axes. Off
the axes they can report a false conflict. The candidates against this:

- decide on rational vectors that are not unit length, with no square root, and place in doubles after the decision. ADR-0182
  item 9 and ADR-0193 item 5 use this pattern;
- a tolerance (anti-objective 13 refuses "a tolerance on an entity", so it must be one global value);
- parallel by provenance: two faces are parallel when their features say so, not when the numbers say so.

The agents also listed other closed-form pairs: a cylinder and a shoulder plane give a pivot; two parallel cylinders give a
slider; two cylinders whose axes meet fix the body; three ball points fix the body. Nobody verified this list. A reviewer doubts
the case "a cylinder and a plane at a general angle".

The placement of a partly fixed body is open, because the search of minimum motion of Kramer breaks rule 3. A closed-form
candidate keeps the old placement and projects it on the allowed set: t = t_old − Nᵀ(N Nᵀ)⁻¹(N t_old − c), where N holds the
normals as rows. Question Q6 holds it.

- Fit: partly. Each step uses the operations of rule 1. The rounding above can give a false conflict; the first candidate
  against it fits rule 4. Rule 3 depends on Q1. The pipeline tests the bits of the joint probe on three platforms; android-arm64
  needs a run on the phone (R-0090). A new kind needs a new step in `CrossPlatformProbe`.
- Probably affected: ADR-0193 item 6 and `E-JOINT-PARENT-IN-USE`; ADR-0157 item 3; ADR-0194 items 1, 2 and 4 (the loose state
  and `PlaceByConnectors` count for the one parent); `JointRecord` or a new record (question Q2); `JointTree.cs`;
  `Placements.cs`; `PlaceBody` and `E-JOINT-PLACED`; the probe; new diagnostic codes in `docs/diagnostics.md`; the event payloads
  and the schema endpoints (`SchemaEventsEndpoint.cs`, `SchemaDiagnosticsEndpoint.cs`); `Engine.Tests/Commands/JointTests.cs`.
  An older version of the app refuses a file with a new command (ADR-0193, Consequences). This changes `Engine.Contracts`, so
  it needs an ADR and the owner (`CLAUDE.md`, "Stop and ask").

Two time questions follow from this sketch:

- When does a relation read its parents: one time at its command, or at each rebuild? One time brings back the debt of R-0083.
  Each rebuild needs section 1.8 (question Q4).
- An edit of a parent can turn a consistent relation into a conflict. Either the upstream command is refused, or the body keeps
  a fault in the cache. Anti-objective 4 says that "an error lives in the cache and never in the log". The datum of ADR-0059
  item 3 is a precedent: it keeps its frame and gets a warning (question Q5).

### 5.3 The unit of acyclicity

- A graph with one node for each world axis ("x from the left side, y from the back, z from the floor") is safe only when each
  normal is on a world axis. A planar relation reads the whole placement of its parent: n · (R_P q + t_P) reads the turn and the
  three coordinates of the parent.
- A graph with one node for each body is the base of section 5.2.
- A graph with two nodes for each body, (body, turn) and (body, translation), is finer. It helps only with relation kinds that
  read one part of a placement, for example a "parallel" relation that reads only a turn, or a "distance" relation that reads
  only a translation. With planar relations only, it gives the same cycles as a graph of bodies. No case of the owner needs it.
- No source describes a DAG whose nodes are single DOF of rigid bodies in 3D. The nearest are the furniture tools (section 5.5)
  and FreeCAD issue #13272 (section 5.6).

### 5.4 Kramer, Hervé and RAPT for this case

- Kramer (section 2.1): an invariants record for each body, and a final state that does not depend on the order. Action
  analysis fits; the loop fallback breaks rule 3.
- Hervé (section 2.5): F(n_left) ∩ F(n_back) is a translation along n_left × n_back. The floor relation removes it when
  n_floor · (n_left × n_back) is not zero.
- RAPT (section 2.4): `AGPP` + `AGPP` gives `LIN`, and the third relation fixes `LIN`. Verified by this session in the paper.

### 5.5 Furniture tools: a rule for each coordinate, not a mate

- Polyboard (<https://wooddesigner.org/help-centre/polyboard-basic-design/>): a part is placed "proportionally within a volume or
  as a fixed distance from an adjacent panel".
- Microvellum (<https://intercom.help/microvellum-knowledge-base/en/articles/14021769-eq-functions>): the Z origin of a part is a
  formula that can name other parts.
- SketchUp Dynamic Components (<https://community.sketchucation.com/post/1070157>): the Z of a top rail is `Side!LenZ - 4`, a
  formula of a sibling.
- Built: yes, in production.
- Limits: no turn and no slanted board.
- Fit: yes for boards on the cabinet axes.
- Probably affected: nothing directly. It is evidence that the shelf case, one coordinate from each neighbour, needs no solver in
  production tools.

### 5.6 Per-axis precedents in other systems

- Blender Copy Location
  (<https://projects.blender.org/blender/blender-manual/raw/branch/main/manual/animation/constraints/transform/copy_location.rst>):
  a toggle for each axis. The stack "is evaluated from top to bottom", so the order is the meaning. Fit: yes for one ordered
  pass. Limits: the result depends on the order of the stack.
- Android ConstraintLayout
  (<https://developer.android.com/reference/androidx/constraintlayout/widget/ConstraintLayout>): separate horizontal and vertical
  constraints to siblings; "you cannot have a circular dependency in constraints". 2D and translation only.
- FreeCAD issue #13272 (<https://github.com/FreeCAD/FreeCAD/issues/13272>): an open proposal to fix single DOF of an element;
  status "Investigating".

### 5.7 What tools show for an under-constrained or a conflicting body

| Tool | Under-constrained | Conflict |
|---|---|---|
| GCE (Kramer) | the remaining DOF in the invariants record | a "no solution" exception stops the plan fragment with a diagnostic |
| RAPT 1983 | "the input relations are too weak" | a pair "not expressible", or two results |
| Onshape | the part can move under a drag | "Mate overdefines the assembly", also for 0.01 mm |
| FreeCAD Assembly | not described | warnings of over-constraint, some false (issues #34738, #27889) |
| CadQuery | the start location selects the solution | the cost has a minimum; no error in the documents |
| Polyboard, SketchUp | not applicable: one rule for each coordinate | circular references that users report |

## 6 The candidates, their dependencies and a ranked list

### 6.1 Table of candidates

| Id | Candidate | Owner need (section 0.3) | Fit | Size | Needs | Rests on an unproven part |
|---|---|---|---|---|---|---|
| C0 | One parent joint with connector offsets, or a joint at the current place (5.1, 2.7) | connector offsets; keep the arrangement | yes | small; a change of `Engine.Contracts` | none; Q9 answered (a) | no |
| C1 | Several parents in a DAG, closed-form steps (5.2) | the shelf placed by relations | partly (rounding; Q1) | large; amends ADR-0193 item 6 and ADR-0157 item 3 | Q1, Q2, Q3; C4 to follow edits | yes: the procedure and the list of pairs (5.2) |
| C2 | Exact status of each body by the rank of its wrench system, a value test, and a minimal conflict (3.1, 3.2, 3.5) | the status of each body; explain a conflict | yes | medium; one query | C1 for a redundancy or a conflict; in a tree each kind gives an exact count | yes: the test of directions (3.2) |
| C3a | An overlap of an intended pair becomes a fault again (4.5) | a check is not a proof of an assembly | yes | small; amends ADR-0182 item 5 and ADR-0157 item 5 | a rule for `meshOnly` | no |
| C3b | A declared contact with four results (4.7) | a check is not a proof of an assembly | yes | medium; a new record or a flag | C3a; Q8 | yes: the cone (4.7 item 4) |
| C4 | A connector that the rebuild resolves again, with a split policy and a repair command (1.8, 1.10) | the shelf follows an edit | yes | large for an origin; smaller for a plane (1.8) | C5 for edges | no; it closes the first half of R-0083 only |
| C5 | Names for edges after a boolean and for the pieces of a split face (1.1, 1.5, 1.10) | connectors on real features | yes | medium; `Engine.Kernel` names | none | no; the order fallback has a known limit |

The second half of R-0083, "a joint of a consumed body places nothing", stays open in each candidate. ADR-0059 item 3 gives the
chain of consumers that a later task could use.

### 6.2 Ranked list of the five most promising solutions

The rank weighs the fit with the four rules, the size of the change, and how directly the candidate answers the owner review of
section 0.3. Each item names what it needs and what it rests on.

1. **C3a, an overlap of an intended pair becomes a fault again** (ASSEMCAD, section 4.5). It is small, it changes no contract,
   and it stops a joint from hiding a real overlap. It needs a rule for `meshOnly` pairs. It rests on no unproven part.
2. **C1 with C2: several parents in a DAG, and an exact status with a named minimal conflict** (Kramer, RAPT, Hervé,
   Hoffmann-Vermeer case 4; Adams-Whitney, QuickXplain; sections 2.1 to 2.5, 3.1 to 3.5, 5.2). Together they place the shelf and
   explain a conflict. They need the answers to Q1, Q2 and Q3. They rest on the procedure of section 5.2 and the test of
   section 3.2, which nobody proved. In a tree, C2 alone gives only a count by kind.
3. **C4, a connector that the rebuild resolves again** (Onshape; ADR-0052 item 8 already does it for datums and sketch
   references; section 1.8). The board then follows a new size of its parent. A relation on planes can take its plane from the
   parameters of the feature, which avoids the solid at each step. It needs Q4 and Q5. It closes the first half of R-0083 only.
4. **C0, one parent joint with connector offsets** (Onshape connectors, Polyboard; section 5.1). It keeps the tree and needs the
   smallest change. It does not follow the back or the floor. The owner keeps the "joint at the current place" form (Q9 (a),
   2026-12-05).
5. **C5, names for edges after a boolean and for the pieces of a split face** (Capoyleas, KCL, Farjana; sections 1.1, 1.5,
   1.10). It is the base for connectors on an edge, a midpoint or a corner, the inference points of Onshape. The fallback by
   order has the limit of section 1.2.

C3b, the declared contact, is not in the five. It needs C3a, a choice of form (Q8) and a proof of the cone.

## 7 Open questions for the proposal

This report adds no register entry. The session that writes the proposal must put each question that stays open in
`docs/register.md`, with a date and a time limit (`CLAUDE.md`, "A session ends only in these conditions").

| Id | Question | Options | Evidence | Amends |
|---|---|---|---|---|
| Q1 | Is a sequence of closed-form steps, each with one unknown body, "a solver" under ADR-0157 item 3? | (a) not a solver; (b) a solver, so refused | 0.4, 2.1, 5.2 | ADR-0157 item 3 |
| Q2 | Is a relation a new kind of joint, or a separate record? Does it replace the tree of one parent, or sit beside it? | (a) a kind of `JointRecord`; (b) a new record beside the joints; (c) a new record that replaces the joints | 5.2, 4.7 | ADR-0193 items 1 and 6 |
| Q3 | How does a test of parallel or of equal values treat rounding? | (a) exact zero; (b) the global length tolerance; (c) decide on rational vectors, then place in doubles; (d) parallel by provenance | 3.2, 5.2 | ADR-0193 item 3 |
| Q4 | Does a relation read its parents one time, or at each rebuild? | (a) one time; (b) each rebuild | 1.8, 5.2 | ADR-0193 item 2 |
| Q5 | What happens when an edit of a parent makes a relation conflict? | (a) refuse the upstream command; (b) accept it and keep a fault in the cache | 5.2 | ADR-0055 |
| Q6 | Where does a partly fixed body go? | (a) keep its placement and project it on the allowed set; (b) the person or the client agent gives it | 5.2 | ADR-0193 item 6 |
| Q7 | Which piece of a split face does a connector take? | (a) the piece that the qualifier selects, else a warning and the old frame; (b) each piece | 1.10 | ADR-0059 item 6 |
| Q8 | Is a one-sided contact a record or a flag on a planar relation? What does it do for `meshOnly` pairs? | (a) a record; (b) a flag | 4.7, 4.5 | ADR-0182 item 5 |
| Q9 | Is a joint at the current place in or out? | (a) in, as J1 of the record on the branch `owner-review-2026-12-04`; (b) out, as the brief of the parent session says. **Answered (a) by the owner on 2026-12-05: keep the joint at the current place.** | 0.3 | ADR-0193 items 2 and 3 |

## 8 What this research could not verify

### 8.1 Claims that this report uses

| Claim | Section | State |
|---|---|---|
| The procedure of the closed-form steps and the list of pairs | 5.2 | a design sketch of the agents; not proved, not tested |
| The test of directions with no square root | 3.2 | a design sketch of the agent; not proved |
| The candidate directions of the cone | 4.7 | a design sketch of the agent; shown incomplete |
| The rejection of "a fixed joint at the current place" as "a virtual tool" | 0.3 | only in the brief of the parent session; the owner answered Q9 (a) on 2026-12-05, so the statement is not correct |
| Hirukawa, Matsui and Takase: equations against inequalities | 4.6 | abstract only |
| Ohwovoriole and Roth: the sign rule of repelling and contrary screws | 4.6 | abstract only |
| The full text of Hervé, and the full table of the subgroups | 2.5 | not opened; only the Sarrus example is verified |
| Thomas and Torras; Turner, Subramaniam and Gupta | 2.6 | abstracts only |
| Kripac 1997 | 1.2 | not opened; three secondary sources |
| Bidarra 2000, 2002, 2005 | 1.9 | search snippets only |
| Hoffmann, Sitharam and Yuan 2004 | 3.6 | citation only |
| A link from Owen's method to the 2D DCM of D-Cubed | 2.3 | not verified |
| The kind of solver of SolidWorks, Onshape and Inventor | 2.8 | not verified beyond the D-Cubed licences |
| NX Touch Align and its "Prefer Touch" | 4.1 | search snippet only |
| That RAPT `AGPP` needs opposite normals | 4 | not verified; the paper of 1980 not opened |
| The details of ASSEMCAD beyond its abstract | 4.5 | read by the agent only; no code found |
| The CATIA rule of a band of tolerance | 4.4 | search snippet only |
| What build123d does on two calls of `attach` for one part | 2.7 | inferred: the last call wins |
| The expansion of TLA | 0.1 | not verified |

### 8.2 Works for later reading (not opened)

- Naming: Chen and Hoffmann 1995; Marcheix and Pierra 2002 (survey); Raghothama and Shapiro 1998 and 2002; Wu and others 2001;
  van der Meiden and Bronsvoort 2010; Cheon and others 2012; Farjana and Han 2018 (review); Cardot and others 2019 and the later
  papers of that group (only the slides of 2017,
  <https://www.lias-lab.fr/files/seminars/2017-12-07-cardotanais-nommage.pdf>, were read).
- Closed form: Kramer's book (MIT Press, 1992); Anantha, Kramer and Crawford 1996 (CAD 28(9), said to hold a catalogue of mates);
  Owen 1991; part II of Hoffmann, Lomonosov and Sitharam; Latham and Middleditch 1996; Bouma and others 1995; the CP-2000 paper
  and the survey of 2006 of Jermann and others; the papers of Joan-Arinyo; Popplestone, Ambler and Bellos 1980; Ambler and
  Popplestone 1975; Popplestone, Liu and Weiss 1990; Lee and Gossard, Lee and Andrews, Rocheleau and Lee, Kim and Lee.
- Diagnosis: Michelucci and Foufou, CAD 2006; Moinet, Mandil and Serré 2014; Jacobs and Hendrickson 1997; Tay 1984; Adams and
  Whitney 1999; Chinneck and Dravnieks 1991; Gogu 2005. The agent found no paper by "Moinet, Michelucci and Schramm".
- Contact: Wilson and Latombe 1994 (the half-space for small moves); Mason 2001; the full texts of Rimon and Burdick; Mattikalli
  and others 1996.
- Vendor documents: the SolidWorks Lock mate; SolidWorks persistent identifiers and Parasolid attribute rules; Shapr3D, Siemens
  NX, Plasticity and Fornjot naming; an Onshape page on "deterministic IDs"; whether two Onshape face connectors end with opposite
  or the same z axes; the Inventor API of the contact solver; how Fusion treats a closed loop; Mozaik and Cabinet Vision; the
  cycle detection of Blender; the arithmetic of `Base::Rotation::makeRotationByAxes` of FreeCAD.
- Farre and others report that SolidWorks calls one special position "Under Defined" in a 2D sketch and "Over Defined" in a 3D
  assembly. Nobody reproduced it.
- The FreeCAD wiki and the HAL archive asked for a check against robots. The agents read mirrors on GitHub, or did not read the
  page.
