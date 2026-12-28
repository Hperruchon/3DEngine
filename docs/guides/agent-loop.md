# The loop of an agent: read, measure, propose and check

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

This guide is for an agent that works on the Document of a person through the HTTP surface. It gives the loop of four
steps, the exact request of each step, the shape of each answer, the refusals and the limits. Row P17 (TASK-0439) wrote it,
and ADR-0157 item 13 asks for it. The guide covers the HTTP surface only; the command line comes later.

A test keeps the guide true. `Design.Tests/Guides/AgentGuideExamplesTests.cs` reads this file and sends each example
request to a host in the order of the guide. It compares each answer with the shape under it. When a request of the guide is
refused, or an answer does not have its shape, the test fails.

## 1 The rules

- **The person decides.** An agent proposes a change with `POST /proposals`. Only the person accepts or rejects it, in the
  window of the desktop. No route accepts or rejects a proposal, so an agent cannot accept its own proposal (ADR-0092).
- **Nothing enters the log before the person accepts.** A proposal waits in a queue of the host, outside the log. Each
  query reads the Document and changes nothing.
- **On the desktop, your commands go to your fork.** `POST /commands` on the desktop applies a command to your fork and never
  to the Document of the person, and `POST /queries` reads your fork while it is open. Only the accept of the person changes
  the Document (ADR-0223). On `design-api-http` `POST /commands` applies a command at once, with no accept: use it only on a
  Document that is yours. Section 13 gives the fork.
- **An edit of the person is intent.** When the person changes the Document while your proposal waits or while you work on
  your fork, build on the change. Never propose to revert it (ADR-0214 item 2).
- **Only the person opens and saves the Document on the desktop.** `POST /document/open` and `POST /document/save` give
  `E-API-PERSON-ONLY` there.
- **An accept is one step of undo, and applies each command or none.** The accept runs the commands again on the Document as
  it is. It applies only when the result equals the preview that the person saw, and one `Undo` then reverses the whole
  proposal. When a command stops, nothing stays applied (ADR-0188).
- **Each length is in millimetres.** The schema declares the unit of each number of an answer (ADR-0287).
- **A turn is a quaternion, never an angle.** The command `Rotate` takes `qw`, `qx`, `qy` and `qz`. If you think in
  degrees, compute the sine and the cosine yourself, and send the numbers (determinism rule 2 of `CLAUDE.md`).
- **Move a part with `PlaceBody`.** `PlaceBody` takes `bodyId`, a quaternion `qw`, `qx`, `qy`, `qz` and an offset `dx`, `dy`,
  `dz`. The placement is absolute, and the body keeps its identifier and its shape. `GetBodyInfo` and `GetBodies` give the
  placement of a body, null at the identity, so read it before you compute a new one. `Rotate` and `Translate` make a new
  body with a new identifier (ADR-0191). A `PlaceBody` keeps the key `geometry` of the body, so if you keep the triangles of
  `GetTessellation`, read them again when `geometry` or `placement` changes in `body.changed`.
- **Use one part several times with `AddInstance`.** `AddInstance` takes `sourceId` and the seven numbers of `PlaceBody`, and
  gives a body of the kind `Instance` with the shape of its source at its own placement. An edit of the source changes each
  instance. `GetBodyInfo` and `GetBodies` give its `source`. Move an instance with `PlaceBody` only: a `Translate`, a
  `Rotate`, a boolean or a `Hole` of an instance is refused with `E-INSTANCE-CONSUMED`. After a `RemoveBody` of the source, the
  instance keeps its last shape with the fault `W-INSTANCE-SOURCE-GONE` (ADR-0262).
- **Repeat a part with `AddPattern`.** `AddPattern` takes `sourceId`, a `kind` and a `count` of places with the source. A
  `linear` pattern takes the step `dx`, `dy`, `dz`; a `grid` pattern also takes `count2` and the step `ex`, `ey`, `ez`; a
  `radial` pattern takes the quaternion `qw`, `qx`, `qy`, `qz` of one step and the centre `cx`, `cy`, `cz`. Each copy is an
  instance, and `bodyIds` names the copies (ADR-0263).
- **Change one copy alone with `MakeIndependent`.** `MakeIndependent` takes the `bodyId` of an instance and gives a new body
  with the shape of the source now. A later edit of the source does not change it, and each command takes it (ADR-0265).
- **Cut an edge flat with `ChamferEdges`.** `ChamferEdges` takes `bodyId`, the `size` of the cut on each of the two faces, and `edges`: the names of
  the two faces of `GetFaces` with a comma between them, and `|` between two edges, as
  `face:<featureId>:+y,face:<featureId>:+z|face:<featureId>:+x,face:<featureId>:+z`. Put the edges that meet at a corner in one step: a corner that
  an earlier step cut is refused. An edge that goes on along another feature is refused too. A straight outside edge between two square flat faces is accepted, and each other edge gives an `E-EDGE-*` code
  (ADR-0301).
- **Round an edge with `RoundEdges`.** `RoundEdges` takes `bodyId`, `edges` in the same form, and one `radius`. Put the edges that meet at a corner in
  one step, as the twelve edges of a box: an edge that ends at an earlier round is refused. `GetFaces` gives the new face the element `round` (ADR-0304).
- **Change or remove a chamfer or a round.** `SetChamfer` takes `chamferId`, `edges` and `size`, and `SetRound` takes `roundId`, `edges` and `radius`. The
  two hold the full new list of the edges: read `edges` and `values` of the row of `GetFeatures`, then add or take out one edge. `RemoveFeature` takes the
  `featureId` of a `Hole`, a `ChamferEdges`, a `RoundEdges`, a `RepeatShape` or a `HollowBody`. The body keeps its identifier, the later steps run
  again, and the row has the state `removed`. `E-FEATURE-NOT-REMOVABLE` names the step, the joint, the screw, the fit or the requirement that reads a face of it.
  `SetChamfer` and `SetRound` give the same code when a joint, a screw, a fit or a requirement names the face of an edge that you take out (ADR-0609).
- **Put a row of ribs on a flat face with `RepeatShape`.** `RepeatShape` takes `bodyId`, the face as `GetFaces` names it (`featureId`, `element`,
  `itemId`), `shape` = `rib`, the `width` and the `height` of a rib, the direction of the row (`directionX`, `directionY`, `directionZ`), and the `margin`
  at the two ends of the row. `mode` is `spacing` (the wish `pitch` gives the count), `count` (the `count` gives the pitch) or `fixed` (both). The pitch goes
  from the start of one rib to the start of the next one. `marginLow` and `marginHigh` are free at the ends of each rib, and `clearance` is free beside an
  opening. The answer gives the count of the `copies`, the real `pitch` and the real `space`. The warning `W-REPEAT-CUT` names the ribs that are not whole on the
  face, and `E-REPEAT-NOT-WHOLE` names the ribs that cannot be whole. Its message gives the reason: another part of the body, a wall that only an edge of the rib
  touches, a thin wall behind the face, or a sharp edge of the face. A margin or a clearance corrects the second and the last one (ADR-0606).
- **Change or remove a row of ribs.** `SetRepeat` takes `repeatId` (the `featureId` of the row in `GetFeatures`) and the whole new row: each value of
  `RepeatShape` without the body and the face. Read `values` and `choices` of the row of `GetFeatures`, change what you want, and send all of them: a value that
  you leave out is absent in the new row. A row that cannot be is refused, and the old one stays. `E-FEATURE-NOT-REMOVABLE` names the joint, the screw, the fit
  or the requirement on a face that the new row takes out. `RemoveFeature` takes the row out, and an undo puts it back.
- **Make a box, a cylinder or a drawn contour hollow with `HollowBody`.** `HollowBody` takes `bodyId`, the `thickness` of the walls, and `openFaces`, the names of the faces
  with no wall, with `|` between two names, for example `+z` or `+x|+z`. `keep` is `outside` when the outside sizes stay, and `inside` when the body becomes the
  space. A new size keeps the thickness. The ends of an extrude are `+z` and `-z`. The inside radius of a round is the outside radius less the
  wall, and `W-HOLLOW-SHARP-CORNER` says when it is a sharp corner. Round the edges of the open side after the hollow. A body with a hole or a chamfer is
  refused, so make it hollow first (ADR-0607, ADR-0608).
- **Give a box a lid that slides, with `CutForLid`, `CreateLid`, `AddFit` and `AddJoint`.** Make the box hollow first, with one open face and no rounds. Then `CutForLid` takes
  `bodyId`, `kind` = `slide`, `openFace`, the direction in which the lid goes out, `wallSide`, `grooveDepth`, `grooveHeight`, `lidThickness`, `lipThickness` and
  `gapFunction` (`slide-fine` or `slide-wide`). It makes the outside of the box larger, and the space keeps its size. `CreateLid` takes `cutId` and makes the lid with the
  middle of the range of the gap. Name the two sides of the groove with `groove-y` and `groove+y` in `AddFit`, for a lid along x. For the `Slider` joint, name the
  end of the groove (`groove-x`) and the end of the lid (`-x`), at the distance 0. A joint with `asPlaced` does not follow a longer box. A new size of the space, or
  `SetLid` with each value of the cut, makes the box and the lid again. The upper limit of the joint does not change with them: send `SetJointLimits`. Then `CheckTravel`
  says where the lid stops (ADR-0616).
- **Give a box a lid that turns on a bought pin, with `kind` = `hinge` in `CutForLid`.** The box is whole, hollow or not, with no round and no hole. The direction gives the side
  of the hinge. Give `pinDiameter`, `pinLength`, `knuckleDiameter`, `knuckleWidth`, `knuckleCount` (odd), `lidHeight`, `wall` and `gapFunction` (`turn-fine` or `turn-wide`).
  For a box of 80 by 36 mm, start with 3, 30, 7, 8, 3, 17.4, 2.4 and `turn-wide`. `CreateLid` makes the lid. Then make the pin with `CreateCylinder`, and put it on the axis:
  at the height of the rim, at half of `knuckleDiameter` plus 0.5 mm from the side. Send `AddFit` four times: `press` for the pin and the face `hole` of the cut, the function of
  the gap for the pin and the face `hole` of the lid, the same function for the sides of a knuckle (`knuckle2-` with `knuckle1+`, `knuckle2+` with `knuckle3-`), and `rest` for the
  two rims. For the `pivot`, the pin is the parent and the lid is the child, with `asPlaced`. The hole of the box cannot be the parent. `CheckAssemblyOrder` lets a pin with
  `press` leave along its axis only (ADR-0620).
- **Put a tongue and its groove with `AddTongue` and `CutTongueGroove`.** `AddTongue` takes `bodyId`, `edges` in the form of `ChamferEdges`, `thickness` and `height`. Put the other part in
  its closed place first. Then `CutTongueGroove` takes `tongueId`, the `bodyId` of the other part, and `gapFunction` (`drop-in`, `slide-wide` or `slide-fine`). Send the two in one undo unit.
  `SetTongue` changes the two sizes, and the groove follows. A message of `E-TONGUE-NO-ROOM` gives the place in millimetres (ADR-0315).
- **Make a mirrored part with `MirrorBody`.** It takes `bodyId`, `mode` and one plane: `plane` (`xy`, `xz` or `yz` of the project), `datumId`, or a flat face of the body
  (`featureId`, `element`, `itemId`). `new` gives a second part that follows its source, as an instance does. The output `notTaken` names what it does not have: `joints`,
  `fits`, `screws` or `mass`. `joined` completes a half and gives one body, and the half must touch the plane with a face. `SetMirror` takes `mirrorId` and another
  plane. `RemoveBody` takes a new part out, and `RemoveFeature` takes a joined mirror out (ADR-0617).
- **Hold a lid that slides, with `catch` = `arms` in `CutForLid` or `SetLid`.** Give `armLength`, `armWidth`, `slitWidth`, `hookLength`, `notchLength`, `notchDepth`,
  `bumpHeight` and `bumpCrest`. For a lid of about 105 by 63 mm, start with 55, 5.6, 1.6, 2, 3.2, 1.4, 1 and 0.4. Leave out all nine fields for a lid that can fall. `catches` in the
  answer of `CheckTravel` and `CheckAssemblyOrder` gives the touch and the overlap of each hook. It does not say that the arms hold the lid (ADR-0618).
- **Keep a view for the person.** `AddSavedView` takes a name, the eye and the target in millimetres, the up direction, `lens` or `height`, and the light. It appears in « Caméra et lumière », and the person taps it. `GetSavedViews` reads the views (ADR-0317).
- **Read if the catch of a lid holds.** `AddStrengthCheck` takes `checkName`, `kind` = `catch`, the lid as `bodyId`, the box as `otherBodyId`, and `contentsMass` in grams for the things that lie on the
  lid when the box is upside down. Leave it out if the person does not say it. `CheckCatch` takes the `strengthCheckId`. The lines are `falls`, `opens`, `breaks`, `contents` and `gap`. `reason`
  names the value that decides, or what is missing. The lid needs its material and its filling: with no filling the word is `depends` at best. `unverified` names what the check supposes:
  say it to the person (ADR-0814).
- **Read how far a whole part bends.** `AddStrengthCheck` takes `kind` = `whole`, the part as `bodyId`, and two JSON texts. `heldFaces`: `[{"face":{"featureId":"<id>","element":"-x"},"kind":"fixed"}]`,
  or `slides` for a face that only pushes, or `pin` for a hole on a pin. `forces`: `[{"face":{...},"x":"0","y":"0","z":"-10"}]`, in N along the axes of the project. The app adds the weight, downward.
  With `motionId` the forces come from the motion, and `forces` gives only the faces of joints that have none: `{"face":{...},"joint":"<id>"}`. Start `CheckStrength` with the `strengthCheckId` as a run,
  because it takes from seconds to minutes. The line `bend` has the movement, its error, the three grids and the place. The line `strength` has the largest stress that is known, its error and its place, and each
  line `stress` says where the stress is not known, and why. `stress-high` is no limit for the part: `not-read-up-to` gives the distance from a support where nobody reads a stress. No line judges the stress: never say that the part holds (ADR-0837).
- **Check that a tool reaches a screw with `CheckToolAccess`.** The query takes `screwId`, the `diameter` and the `length` of
  the tool. The tool goes from the top of the head away from the seat. `obstacles` gives each body in the way, with its
  distance from the head (ADR-0264). `undecided` with no obstacle says that the place is free and that the check finds no straight way to it (ADR-0305). `pose` gives the state of the joints to check, as one pose of
  `CheckPoses`.
- **Connect two parts with a joint.** `AddJoint` takes a `kind` (`fixed`, `pivot`, `slider`, `turning-slide` or `ball`), a `parentBodyId` and a
  `childBodyId`, and a connector on each: a face (`parentFeatureId` and `parentElement`, as `GetConnectors` names it) or a
  datum (`parentDatumId`), and the same for the child. The child face meets the parent face with the normals opposite. A pivot
  takes `cos` and `sin`, a slider takes `distance`, and the limits are optional. `SetJointValue` moves the joint, and the
  child and each body under it follow; a `PlaceBody` of a child is refused, and a `PlaceBody` of a root moves its tree.
  `GetJoints` gives the joints (ADR-0193). Its field `unresolved` names each joint whose parent or child is not a live body,
  for example after `RemoveBody`; such a joint keeps its state and places nothing (ADR-0259).
- **Turn a ball or a turning slide.** A `turning-slide` takes `cos`, `sin` and `distance`. A `ball` takes the two faces of a sphere
  and a turn `qw`, `qx`, `qy`, `qz`. For an angle A about a unit axis: `qw` is cos(A/2), and the three others are the axis times sin(A/2).
  Example, 20 degrees about x: `{"qw":0.984807753012208,"qx":0.17364817766693,"qy":0,"qz":0}`. `tiltCos` limits the lean (ADR-0893).
- **Change the limits of a joint.** `SetJointLimits` takes the `jointId` of a pivot or a slider and its new limits, as `AddJoint`
  takes them: `lowerCos`, `lowerSin`, `upperCos` and `upperSin`, or `lowerDistance` and `upperDistance`. `none: true` removes
  the limits. The joint keeps its identifier and its value, and no body moves. A value outside the new limits is refused with
  `E-JOINT-LIMIT`: send `SetJointValue` first. Do not remove a joint and add it again to change its limits (ADR-0249).
- **Put a face on a face.** `AddJoint` with the `kind` `planar` moves the child onto the parent face, square to it, at the
  offset `distance` (0 by default), and keeps its place along the face and its nearest turn. It takes no `cos`, no `sin` and
  no limits. `alignment` "same" puts the two normals the same way; "opposite" is the default. `SetJointValue` takes each part
  that changes: `u` and `v` along the face, `cos` and `sin` for the turn, `distance` for the offset. `GetFreeMotions`
  gives, for each body, each turn and each move that its joints allow, with the axis in the Document. A planar joint that
  fails also gives `miss`: how far its face is from its place in millimetres, negative into the parent, and the cosine and
  the sine of the angle between the faces (ADR-0240). The URDF export and the
  checks of a travel refuse a `planar` joint with `E-JOINT-KIND-UNSUPPORTED` (ADR-0231). A joint that `AddJoint` made with
  `asPlaced` has `AsPlaced` true in `GetJoints` and in its events (ADR-0232).
- **Connect a part of an STL file.** A mesh body has no face and no datum, so its connector is numbers in the frame of the
  STL file: `parentMesh` "rim" with three points on the rim of a hole, `parentX1` to `parentZ3`, or "frame" with an origin, a
  normal and a point for U. The order of the rim points gives the normal by the right-hand rule, and U goes from the centre to
  the first point. Two rims that meet give their points in opposite turns. The same fields exist for the child and for
  `PlaceByConnectors` (ADR-0209).
- **Move the child of a joint away, and snap a part to a part.** `SetJointState` with `state` "loose" keeps the joint and lets
  you move its child with `PlaceBody`; "tight" puts it back at the value of the joint. `PlaceByConnectors` takes the fields of
  the bodies and the connectors of `AddJoint`, places the child on the parent one time, and records no joint. In
  `CheckInterference` the contact of the two bodies of a joint is no fault, and their overlap is a fault. A joint pair of mesh
  bodies whose triangles cross has the basis `Crossings` and no fault (ADR-0239).
- **Check that a pivot can turn.** `CheckTravel` takes `jointId` and an optional `tolerance` (0.01 mm by default). It turns the
  child and the bodies under it from the lower to the upper limit with no change of the Document, and gives `free`, or the first
  `contact` with the pair and its gap; no contact comes before it (ADR-0195). When a limit of the calculation stops the turn, `free` is
  absent and `verifiedTo` gives the value up to which the turn is proved: this is no "free" (ADR-0619). A body that lies on another one at a
  limit of the pivot, as a closed lid, and goes away in at most 1 mm of travel is no contact. For a slider it gives the exact distance of the
  first contact (ADR-0196). The contact of the two bodies of a joint does not stop the travel. Their overlap does, with
  the gap 0. For a slider, no point moves more than 1 mm between two samples (ADR-0239). The place of the overlap is right to 0.001 mm (ADR-0616 item 7).
- **Check the envelope.** `CheckEnvelope` takes a plane face (`bodyId`, `featureId`, `element`, optional `itemId`) and an
  optional `jointId` of a pivot or a slider with limits. It gives the largest `extent` of the bodies with the role `print` or
  `context` beyond the plane of the face, along its outward normal, over the travel of the joint, with the body and the
  `value` of the joint that reach it, and the `excluded` bodies (ADR-0201).
- **Mark the context and export the parts to print.** `SetBodyRole` takes `bodyId` and `role`: `print` (the default),
  `context` (a volume that the design must clear, as a lamp) or `excluded` (out of the envelope). `GET /export/stl?bodyId=<id>`
  gives the STL file of one part to print, after a check that its mesh is closed and has no degenerate triangle; `design export
  print <document.3de> <folder>` writes one file for each part to print (ADR-0197).
- **Give the files to make the parts.** `GET /export/make` gives one ZIP file: the STL of each part as it lies on the plate, its STEP, and the text sheet. The sheet
  gives the word of each check, and says "pas vérifié" for each thing that nobody verified. With `bodyId`, it gives the STL of that part only. `language=en` gives an
  English sheet. A part that a check refuses keeps its files, with `_refuse` in their names. `design export make <document.3de> <folder>` writes the same files
  (ADR-0817).
- **Export the joints for a simulator.** `GET /export/urdf` gives the URDF file of the joints of the part: the link `base`, a
  fixed joint to the root of each tree, and one link for each body that a tight joint holds, with lengths in metres. A link to
  print uses the mesh `meshes/{id}.stl`, which `GET /export/stl?bodyId=<id>` gives. `design export urdf <document.3de>
  <folder>` writes the file and the meshes. A slider needs limits. The person runs the simulator; the engine does not
  (ADR-0211).
- **Record a requirement.** `AddRequirement` takes a `text`, an optional `value` with a `unit` (`mm`, `mm2`, `mm3`, `deg`, `g`,
  `N` or none), `references` as one text (`body:<id>`, `joint:<id>` or `face:<featureId>:<element>`, between commas) and a
  `status`: `measured`, `estimated`, `to-verify` or `verified`. A `verified` status takes the `date` of the physical test as
  yyyy-mm-dd, its `result` `pass` or `fail`, and an optional `note`. `SetRequirementStatus` changes the status,
  `RemoveRequirement` removes a requirement, and `GetRequirements` gives them. A reference stays when its body goes away
  (ADR-0226).
- **Group bodies.** `AddGroup` takes a `name` and `memberIds`: two or more live bodies or groups, between commas. A group is
  rigid by default: it fixes the first body of each other member to its first body as placed, so nothing moves. A member that
  a joint holds is refused (`E-GROUP-MEMBER-HELD`). `rigid` false makes no joint. `RemoveGroup` removes a group and its
  joints, and `GetGroups` gives the groups with the live body of each member (ADR-0235).
- **Give a gap its function.** `AddFit` takes a `function`: `rest`, `slide-fine`, `slide-wide`, `turn-fine`, `turn-wide`, `center`,
  `drop-in`, `press`, `lock-turn` or `never-touch`. `faces` is one text with 2 or 4 names, for example
  `face:<featureId>:<element>`, in the order A, B, opposite A, opposite B. A and B are on two bodies. `minimum`, `maximum` and `source`
  are typed limits of the total gap: `never-touch` needs a minimum, and `lock-turn` needs both. `SetFit` gives each field again,
  `RemoveFit` removes the function, and `GetFits` gives each one with its class, for example H11/c11 (ADR-0298).
- **Read if each gap is good.** `CheckFits` gives one line for each function: `verdict` is `good`, `refused` or `not-verified`, with the
  `reason`, the `size`, the range, the `totalGap` and the `sideGaps`. Two bodies with no function that overlap are
  `refused`, and two near ones are `not-verified` with their `nearestDistance` and their `nearDistance`. The last line holds all the `contacts` with
  no function (ADR-0303). Ask the person if these contacts are wanted. Then send one proposal with one `AddFit` for each contact: `function` is
  `rest`, and `faces` is the text of the contact. A proposal holds at most 16 commands. A contact with no `faces` gives its `reason`. A contact with a `gap` above
  0.000001 mm is then `refused`, because `rest` needs a gap of 0. A slide with two
  faces gives its `opposite` faces: show the two widths to the person before you send `SetFit` with four faces. The word is for the drawn
  place, and `notCounted` names what it leaves out. A hole and its shaft take two
  faces, and the gap uses their true diameters (ADR-0299).
- **Read the walls of a hollow part.** `GetWallRange` takes a `bodyId` and gives the `thinnest` and the `thickest` flat wall, each with its `thickness`,
  a point on each face and the names of the two faces. When `complete` is false, an absent wall is not known. It does not see the thin place at
  a round: ask `CheckWallsAndGaps` too (ADR-0302).
- **Give a body its material and its filling.** `GetLibrary` gives the data sheets of the app, such as `pla-basic`, each one with its `text`.
  `AddDataSheet` copies a data sheet into the project: `sheet` is this text, or your own JSON text, with `format` 1,
  `family` `material`, `key`, `version`, `name` and `values`. A value has `key`, `unit`, `state`, `source`, and `value`, `low` or `high` as decimal
  texts. `SetBodyMaterial` takes the `materialId` and the `filling`, which is `full` or a percent such as `15`. It gives the two fields again: an absent
  field is not known. `SetDataValue` gives a value that a person typed or measured, and `RemoveDataValue` removes it. `GetMaking` gives each
  body with the values in effect. Its field `condition` is `full` or `part`: use the
  values of the sheet with this condition, or with none. Its field `missing` says why a value is absent, for example no material, or a filling
  below 25 %. A `filling` that is null can be below 25 %, so a part thicker than 2.4 mm is then never sure: ask the person. A low strength of a print is
  before the factor 0.66.
  Do not invent a value: a value that is not in the list is not known (ADR-0604).
- **Give a body its process.** `GetLibrary` also gives data sheets of the family `process`, such as `desktop-print`. `SetBodyProcess` takes the `processId` and
  the direction that is down when the body is made: `downX`, `downY` and `downZ`, in the frame of the shape. For the lower face, use 0, 0 and -1. It gives the two
  values again: an absent one is not chosen. `GetMaking` gives `processId` and `down` for each body, and its list `processes` gives the values and the `errors`
  of each process. `low` of an error is the half width of the best parts, and `high` is the one of the worst parts, for a size above `sizeFrom` up to and with
  `sizeTo`. A union of two parts with different values has none: read `GetMaking` after a union, and ask the person (ADR-0610).
- **Read the gap between made parts.** `CheckMaking` gives one line for each line of `CheckFits`, with the word for the made parts. `best` and `worst` are the gaps between the best
  and the worst parts, in mm. `permittedGap` gives the drawn gaps that the errors permit. `sizes` gives the errors of each part, its `permittedError`, and `decides` for the size
  that decides. Read `missing` first: it names the body and the value that the project does not have, such as `process`, `material`, `layer` or `lipDrop`. Ask the person for it.
  A line with `surfaceBodyId` is for a face that hangs in a print. `bodyIds` selects bodies. `processId` compares another process and changes nothing (ADR-0613).
- **Measure the parts of the person.** It is never necessary: offer it when `CheckMaking` says `depends`. `GetMeasuredErrors` with `processId` gives in `piece` the commands of a measuring
  piece with five slots and seven tongues of 10 mm. Use the fork, because the list is long. The person prints it and measures with a calliper. Then give `slots` and `tongues`, such as "9.94, 9.96", and put
  `steps` in one proposal. Never write a length that the person did not measure. `more` says how many parts to measure for a better answer, to a limit of 20. When the reason is
  `longer than the measured parts`, ask for five long parts, and give their drawn length in `size`. Always measure the parts of 10 mm too: a smaller `size` is refused. When the reason is
  `measured errors larger than the range` and `more` is 0, no other measure helps: change the drawn gap or the process. `calliper` is the error of the calliper in mm (ADR-0827).
- **Read a gap in height of a print.** Each layer has one thickness: `firstLayer` and `layer` in the values of the process. `printedGaps` gives the gaps that the layers can make.
  `layers` gives the word for each usual thickness, so tell the person which ones are good. `noHeightWorks` says that no other height of the groove helps with this thickness.
  `plateFaces` names the face on the plate, and `calculated` says that the app chose it: say this face to the person. For a lip in the air, `permittedDrop` is the drop in mm
  before the parts touch. Do not type `lipDrop` from a guess: the person measures it on a printed piece. The list `catches` has one line for each question of a catch (ADR-0816).
- **Say what moves a joint.** Add the sheet with `AddDataSheet`: `GetLibrary` gives `sts3215-12v`, `sts3215-7v4`, `other-spring` and `other-transmission`.
  `AddMotor` takes `jointId`, `sheetId` and `reverse`. `AddSpring` takes `jointId`, `sheetId` and `freePlace`, the value of the joint with no effort, in
  degrees or in mm. `AddTransmission` takes `sheetId`, `driverJointId` and `drivenJointId`, with `lead` in mm for each turn for a slider, or `ratioTop` and
  `ratioBottom` for a pivot. `GetMotors`, `GetSprings` and `GetTransmissions` give a `word`, never `good`, and `reasons` (ADR-0807).
- **Say what an electric part is.** Add its sheet with `AddDataSheet`: the family is `component`, and the kind is one of `motor`, `servo`, `stepper`, `battery`, `supply`, `regulator`,
  `driver`, `card`, `sensor`, `switch`, `fuse`, `wire`, `cable` or `connector`. The sheet can have `connectors`, `pins`, `links`, and `tables` for a fuse or a stepper. Each number needs its `state` and its
  `source`. Leave out a number that you do not know: do not write a typical one. `AddComponent` takes `name` and `sheetId`. Leave out its `bodyId`: a body that it gets there keeps its role, so it can be printed. Use `GetComponentBodySteps` for the body. `SetComponentSetting` takes `key` ("address",
  "rowVolts" or "jumper") and `value`. For a motor, give the `componentId` in `AddMotor`: the two have one sheet. `SetMotor` keeps this part, and `SetComponentSheet` changes the sheet of the two. `GetComponents` says if a body is absent. A copy of a body has no part (ADR-0812).
- **Give an electric part its body.** Ask `GetComponentBodySteps` with `componentId`, and put its `steps` in one proposal as they are, before each other command. The body comes from the list
  `shape` of the sheet, with its frame at the origin of the project: then move it. For a shape that the person drew or imported, give its `bodyId` too. The query gives the role `context`, so
  the part is never printed. `oldBodyId` is the body that the part had. It keeps its role, so it is printed if its role is `print`: ask the person if you can remove it. For more than 16 steps, use the fork (ADR-0409).
- **Join the electric parts.** `ConnectPins` takes `componentA`, `pinA`, `componentB`, `pinB` and `carrier` ("wire" or "plug"). For a wire, give `wireSheetId` and `lengthMillimetres` if you
  know them. `ConnectPlugs` joins two connectors with a cable: give `connectorA`, `connectorB` and `cableSheetId`. If the sheet has no map of its pins, ask the person and give `pinMap`,
  as "1-3, 2-2, 3-1". `SetConnection` replaces each value, so give all of them. `ConfirmPinOrder` is for a person who looked at the plug: do not call it for a person who did not look.
  `SetElectricConditions` takes `ambientCelsius` and `wantedMinutes`. Then read `CheckElectric`: each line has a `kind`, a `verdict`, and the missing inputs. Never say "good" when the word is
  "not-verified": say what is missing (ADR-0813).
- **Draw the path of a wire.** `SetWirePath` takes `connectionIds` (one id, or more with commas) and `points`, as "bodyId:x:y:z:clamp|bodyId:x:y:z:clamp", in the frame of each body. `GetWirePaths` gives
  the length to cut. `CheckElectric` then takes this length (ADR-0834).
  `CheckWirePath` takes `wirePathId` and says if the wire is free. Start and end the line in the two plugs, and go straight out of each one. `wire-then-plug` has the same meaning as in the next item.
  `CheckWireMotion` takes `wirePathId`, and `freeLength`: the length of the wire between two clamps, in mm. Ask the person for it: without it the word is "depends" at best. `firstPoint` names one section, when
  only that one has this length. The answer gives the angles in degrees, the missing length and the bodies. The life of the wire is always "unknown": say it (ADR-0414).
- **Ask if a plug can leave, and if a box is too warm.** Write `plugX`, `plugY`, `plugZ`, `plugOut`, `plugUp`, `plugLength`, `plugWidth` and `plugHeight` in the connector of the sheet, only from the maker or from a
  measurement. `CheckPlugAccess` takes `componentId`, `connectorId`, `holeDiameter` and `awayBodyIds` (the lid, for example). `wire-then-plug` means: the wires go in the hole first, then a person mounts the plug.
  `CheckBoxHeat` takes `bodyIds` (the box and its lid) and `watts`. For the wires in the box, put its air in `SetElectricConditions` and read `CheckElectric` again. The space for the hand is not in the answer: say it (ADR-0828).
- **Write a motion.** `AddMotion` takes `name`, `orders`, `heldBodyIds` (with commas), and the direction of the weight in `weightX`, `weightY` and
  `weightZ`: 0, 0, -1 pulls down. `acceptedDelay` in s, `allowedGap` in mm and `allowedTurn` in degrees are optional: ask the person, and do not guess them.
  `orders` is one JSON text, and each number in it is a text. An angle keeps its full turns: 370 is not 10. The forms are:
  `{"do":"start","axis":"joint:<id>","at":"40","unit":"mm"}`, before each other order;
  `{"do":"moveTo","axis":"joint:<id>","to":"90","unit":"deg","in":"0.5"}`, where `"speed":"60","speedUnit":"deg/s"` can replace `in`;
  `{"do":"moveBy","axis":"joint:<id>","by":"10","unit":"mm"}`, from the last wanted place, and with no duration in the shortest time;
  `{"do":"turnAt","axis":"joint:<id>","speed":"60","speedUnit":"1/min"}`, until `{"do":"stop","axis":"joint:<id>"}`, with `"then":"release"` to free the motor;
  `{"do":"wait","for":"1"}`; `{"do":"together","lines":[[...],[...]]}`; `{"do":"repeat","times":"3","orders":[...]}`.
  `GetMotions` gives the motions, and `missing` names each joint and each held body that is gone (ADR-0808).
- **Check a motion.** `CheckMotion` takes `motionId`, and `volts` when the sheet of a motor has several voltages. Start it with `POST /runs`: a motor that is really late can take half a
  minute. The answer has one line for each motor, for each joint with no motor, for each spring, and one line `contact`. Each line has its `verdict`, its `reason` and its numbers, such as the
  highest effort and the largest lag. The worst line is first. The line of a motor has the instant of its worst moment, and the first instant at which it is too weak for its speed. A motor that only passes
  the limit of its gears or its effort with no end does not have this second instant (ADR-0408). A motor that is too weak is `refused`, and its two efforts are in the line. For a word, the sheet of the motor needs `stallTorque`, `stallAmps`,
  `freeSpeed`, `freeAmps`, `ratedTorque` or `ratedAmps`, `rotorInertia`, `gearRatio`, `holdFriction`, `slideFriction` and `play`, with `low` and `high` when they are known. A slider needs a
  transmission with its lead, its two efficiencies and its play. Do not guess a value: ask the person for it, or say what is missing.
  A stepper needs the table `curve` in place of `stallTorque`, `stallAmps`, `freeSpeed` and `freeAmps`, and also its `step` in degrees (ADR-0412):
  `{"key":"curve","condition":"24 V","columns":[{"key":"speed","unit":"1/min"},{"key":"torque","unit":"N.m"}],"rows":[["0","0.4"],["600","0.25"]],"state":"sheet","source":"..."}`. Read the points on the
  curve of the maker for the voltage of the project. `refused` means that the stepper loses its place. The motion needs `allowedGap` or `allowedTurn` when a motor
  has a play or can be late. The line `contact` gives the place and the instant where one body goes through another one; `intendedPairs` has the form of `CheckPoses`. Never say "good" when
  the word is `depends` or `not-verified`: say the reason.
  With a floor and no held body, the line `floor` has the largest tilt, the distance at the end and the longest slip, and `friction that the machine needs`. It is `good` only for a machine that stands with room, and a walk is `depends` at most (ADR-0839). The line `force of a shock` gives a lowest and a highest force. When a body can come down to the
  floor, 60 more runs change the start, the friction, the bounce, the masses, the motors and the springs: `falls` and `runs with no answer` count them, and the line is `refused` when each run falls and each value is sure (ADR-0829, ADR-0830). A held machine that
  touches the floor has this line too. When it is `not-verified`, its reason says what to give: a friction, a bounce, a mass, a contact shape, or a body to move away.
- **Check the voltage of a motor in its motion.** Give `componentId` to `AddMotor`, connect the wires, then use `CheckMotion`. Each such motor has a line `supply of the motor`, with its voltage, the voltage that it needs and
  the instant of the worst moment (ADR-0410). `refused`: the strongest motor of this sheet is also late. `depends`: read the reason. With a battery, the line can give the lowest voltage that works. With no wire, `notCounted`
  says that the voltage of the sheet counts.
  The parts that get the current of a motor have their lines too (ADR-0411): `fuse`, `heat of the wire`, and `time of the battery` when the project wants a time (`SetElectricConditions`, `wantedMinutes`).
  They are for a motion that starts again with no pause, and for a machine that stays at its first or its last place. Say it when you say the word.
- **Check if a machine stands.** `CheckStance` takes the `bodyId` of one body. The machine is this body and all that joints hold to it, at its present place. Give the floor and the material of
  the feet first. The first line is the answer for the person: it stands, it falls, it depends or not known, then how much more the floor can lean and the push that moves it, then the
  reason. Say this sentence. The other lines have the numbers: the friction that it needs, the load on each place that touches, the hold of each joint, and the range of the risk when a small
  change of the start can change the word. `notCounted` names what the word leaves out. Never say that a machine stands when the word is `depends` or `not-verified` (ADR-0818).
- **Give the floor and the feet.** `SetFloor` takes `height`, `normalX`, `normalY`, `normalZ` and `surface`, such as "steel", or "unknown" when nobody chose it. With a
  floor, a motion can have no held body. `SetContactShape` takes `bodyId`, `kind` ("faces", "ball" or "wheel"), the numbers in the frame of the shape, and an optional `surface`.
  A ball has `centreX`, `centreY`, `centreZ` and `radius`. A wheel also has `axisX`, `axisY`, `axisZ` and `width`. `GetFloor` gives the friction of each body. With no data sheet for the exact
  pair, it is 0 to 1.0 and "unknown": say it, and do not use a near pair. `GetContactShapes` says if the numbers are of an old shape (ADR-0810).
- **Give a colour to a part.** `SetBodyLook` takes `bodyId`, an optional `colour` such as "#4f7fe8" and an optional `texture`: "stripes", "dots", "checks", "grid", "wood" or
  "brushed". It gives the two fields again: an absent field has the usual look, and two absent fields remove the look. An instance shows the look of its source until it has its own.
  A look changes no answer. `GetLooks` gives the look of each body and `from`. The window does not draw a texture yet (ADR-0874).
- **Give the conditions of the motions.** `SetMotionConditions` takes `gravity` in m/s2, `frictionLow`, `frictionHigh` and an optional `acceptedDelay`. The two factors only widen the friction
  of the sheets: 0.8 and 1.2 try 20 % less and 20 % more. Each motion counts them. With no conditions, gravity is 9.81 and the friction is the one of the sheets.
- **Keep a trial.** `AddMotionTrial` takes `name`, `motionId` and `resultKey`, the key of a result that you calculated. `GetMotionTrials` says if the result of a trial still exists.
- **Wait for a sensor, or switch an output.** In `orders`, write `{"do":"wait","component":"component:<id>","atMost":"2"}` or `{"do":"switch","component":"component:<id>","state":"on"}`.
  The word is never `good` when the calculation does not count such an order (ADR-0854). A switch of an output is not counted.
- **Say when a sensor touches.** `SetComponentSetting` takes `touchAt`: `"0.8"` touches at 0.8 s and stays, `"0.2 to 0.3"` touches between the two. This one can give `good`, because you give the instant.
  `watchJoint` takes `"joint:<id> from 90 mm"` or `"joint:<id> to 90 mm"`, `watchBody` takes `"body:<id>"`, and both stay `it depends`. `activeWhen` takes `closed` or `open`.
  With no touch before `atMost`, the word is `refused` and the whole list stops (ADR-0855).
- **Keep a joint that closes a loop, such as a connecting rod.** Send `AddJoint` with `state` "waiting". It places nothing. `CheckTravel`, `CheckPoses` and
  `CheckEnvelope` ignore it and name it in `waitingJoints`. They do not follow a transmission to another joint, and they name it in `transmissions`. An absent
  `free` is not a free travel. Say this to the person (ADR-0807). To check linked joints, give the value of each one in `CheckPoses`.
- **Read if a part can be printed.** The list `parts` of `CheckMaking` has one line for each made part. `plate` says if it goes on the printer, with its sides on the plate
  and its height in mm. "turn the part on the plate" says that it enters only at an angle. `wall` compares the thinnest wall with a requirement, or with the value `minWall`.
  Type the plate of the printer with `SetDataValue` (`plateX`, `plateY`, `plateZ`, `cornerX`, `cornerY`). A corner of 0 says that no corner is closed (ADR-0615).
  `inAir` gives the area in mm2 that hangs in the air, and its faces. It is information and changes no word. It is absent when the layers or the face on the plate is not known.
- **Read the mass and the inertia of a body.** `GetInertia` takes a `bodyId`. `massFrom` says if the mass is `typed`, `calculated` from the material, or
  `not-verified`. `massLow`, `mass` and `massHigh` are in grams, and an absent one is not known. `centre` is in millimetres in the axes of the document.
  `inertiaLow`, `inertia` and `inertiaHigh` are in kg.m2, about this centre and along the axes of the document. Their `xy`, `xz` and `yz` are minus the sums of
  m x y, m x z and m y z. Read `reasons`: only an empty list says that each number is sure. `SetBodyMass` gives the mass that a person weighed: `mass`,
  `massLow` and `massHigh` as decimal texts in grams, a `state` such as `measured`, and a `source`. After a change of the shape, the state in the answer is
  `supposed`: ask the person to weigh the part again. With a filling that is not `full`, the inertia of a typed mass can be larger than `inertiaHigh`,
  because the matter is more in the walls (ADR-0805).
- **Read if a thin part holds.** `CheckBending` takes a `bodyId`, the face that holds the part (`heldFeatureId`, `heldElement` and `heldItemId`, as `GetFaces`
  gives them), the place of the force (`x`, `y`, `z`), its direction (`dx`, `dy`, `dz`), and `forceLow` and `forceHigh` in newtons. With `middle` true, the
  force is in the middle of the width. The body must have its material. `verdict` is `good`, `depends`, `refused` or `not-verified`. `decides` names the value that
  changes the word, and `reasons` says why there is no word. `goodForce` is the largest force that is still good. `cornerFrom` and `cornerTo` give the radius that
  each corner at the held end needs. Only a thin bar with one held end gets a word: a plate, a tooth, a hole or a curve is `not-verified`. Ask the person for
  the force, and do not guess it. `notCounted` names what the word leaves out (ADR-0803).
- **Read the thin zones of a body.** `GetThinZones` takes a `bodyId` and a `force` in newtons that is not required. Each zone has its `kind` (`plate`, `tongue`, `bridge`,
  `corner`, `wall`, `panel`), `heldEdges`, its sizes, its two faces and its `middle`. `bendLow` and `bendHigh` are the bend in mm when the force is spread on the face.
  `buckleLow` and `buckleHigh` are the force in newtons along the bar at which it goes out to the side. A null has its reason in `bendReasons` or `buckleReasons`. `loose-holder` says that no thick
  material goes round the panel, so its holders can move one from the other. `notCounted` names what the numbers leave out: tell it to the person.
  `holder-moves` in it says that the movement of the whole part is not in the numbers. They suppose one holder that is still at its ends, or one side of the ring that is still
  and does not turn. If the part is held at another place, the zone can move more than `bendHigh`. The
  answer has no word, so do not say that a zone holds. `complete` false says that a zone can be missing. An empty list with `complete` false does not say that
  the body has no thin zone (ADR-0407).
- **Follow a long calculation.** `POST /runs` takes `query`, `schemaVersion` and `parameters`, and gives an `id`. `GET /runs/{id}` gives the `state`, the
  `percent` and the `result`, and `DELETE /runs/{id}` stops it. `stale` says that the design changed after the result: do not use this
  result, and start the calculation again. `GET /runs/{id}?against={other}` also gives `changes`: each word and each number `before` (the other run) and `after` (this run). A null means
  that this run does not have it. `notCountedNow` names what only the later run leaves out, so read it before you say that a design is better (ADR-0408). `verdict` is the word of the kept answer. `CheckMotion` has this long form. A query with no long form gives `E-RUN-QUERY` (ADR-0605, ADR-0815).
- **Give each command a new identifier.** The identifier `commandId` is a UUID. The body that a command makes has the
  identifier of that command, so a later command of the same proposal can name it. The session keeps the last 1024
  identifiers: a command with a known identifier does not apply again, and gives the earlier answer.
- **Guard the first command only.** The field `expectedDocumentVersion` refuses a command when the Document has another
  version. Each applied command adds 1 to the version, so put the field on the first envelope of a proposal only.

## 2 How to read the examples

Each request is a block `http agent-request`. Its first line gives the method and the route. Header lines follow, then an
empty line and the body. Each POST needs the header `Content-Type: application/json`.

The block `json agent-result` under a request gives the shape of the answer. The answer holds each member of the shape,
with the same value. The answer can hold more members. An array of the shape gives items that the answer holds in the
same order, with other items between them. An empty array of the shape needs an empty array. A block `text agent-result`
gives the start of an answer that is not JSON.

A text between `<` and `>` is a placeholder. The first time that a placeholder occurs in an answer, it takes the value of
the answer at that place. After that, each answer must give the same value. A placeholder in a request is that value. A
placeholder that no earlier answer gave is a new UUID that you make. For example `<Bas>` is the identifier of the body
"Bas"; your identifiers are different. A placeholder that is the whole JSON string `"<version>"` stands for the value of
the answer with its type. So in your request the version is a number with no quotes.

A block `http agent-refusal` is a request that the host refuses, and its `json agent-result` gives the code. A block
`text agent-person` is an action of the person in the window, not a request.

## 3 The example document

The example is the bookcase `Bibliotheque120` of the owner, the first case of K10 (`Design.Tests/Assembly/BookcaseCase.cs`).
It has 19 bodies: 14 modules and an open case of 5 panels, "Cote gauche", "Cote droit", "Bas", "Haut" and "Fond". The two
shelves "Bas" and "Haut" are 764 mm apart. The Document also holds one sheet with a front view of the bookcase; `<sheet>` is
its identifier.

The task of the agent: add a middle shelf, "Milieu", at the same distance from "Bas" and from "Haut".

The desktop serves the surface on `http://127.0.0.1:5180` by default. The program `design-api-http` serves it too, but it
has no window, so no person accepts a proposal there. The examples run on a host with the rules of the desktop (ADR-0223).

## 4 Find the surface

The surface describes itself. `GET /schema/commands` and `GET /schema/queries` give each name and version.
`GET /schema/commands/{name}@{version}` and `GET /schema/queries/{name}@{version}` give the parameters of one of them.
`GET /schema/diagnostics` gives each code of a refusal, and `GET /schema/events` gives each kind of event.

```http agent-request
GET /schema/queries/GetDistance@1
```

```json agent-result
{
  "name": "GetDistance",
  "schemaVersion": 1,
  "parameters": {
    "bodyIdA": { "type": "guid", "required": true },
    "bodyIdB": { "type": "guid", "required": true }
  }
}
```

## 5 Read

Read the version of the Document first. Keep it: the first command of your proposal uses it as a guard.

```http agent-request
GET /document
```

```json agent-result
{ "lengthUnit": "mm", "version": "<version>" }
```

Then open the WebSocket `GET /events` and send `{}` as the first frame. The first message is a snapshot of the Document. It
gives each live body in the order of the Document, with its identifier `handle`, its kind and its name. After the snapshot, the
stream gives each event of each applied command, for example `body.created`. To continue after a break, send
`{ "documentId": "<document>", "lastSeenSeq": n }` with the last `seq` that you read. When the host cannot continue the
stream from that event, it sends a new snapshot.

```http agent-request
GET /events

{}
```

```json agent-result
{
  "kind": "subscription.reset",
  "documentId": "<document>",
  "snapshot": {
    "version": "<version>",
    "bodies": [
      { "handle": "<Cote gauche>", "name": "Cote gauche", "visible": true },
      { "handle": "<Cote droit>", "name": "Cote droit", "visible": true },
      { "handle": "<Bas>", "name": "Bas", "visible": true },
      { "handle": "<Haut>", "name": "Haut", "visible": true },
      { "handle": "<Fond>", "name": "Fond", "visible": true }
    ]
  }
}
```

The query `GetBodies` gives the same bodies with no WebSocket, and `GetSheets` gives the sheets (section 12). The query
`GetBodyInfo` gives the kind, the name and the visibility of one body. Each query has the same envelope: a
name, a version of the schema and the parameters. The answer gives `result`, and `error` is null.

```http agent-request
POST /queries
Content-Type: application/json

{ "name": "GetBodyInfo", "schemaVersion": 1, "parameters": { "bodyId": "<Bas>" } }
```

```json agent-result
{
  "queryName": "GetBodyInfo",
  "result": { "bodyId": "<Bas>", "kind": "Solid", "name": "Bas", "visible": true },
  "error": null
}
```

## 6 Measure

`GetDistance` gives the minimum distance between two bodies, with a point of each body at that distance. It also takes a
face or an edge of each body; `GetFaces` gives their names.

```http agent-request
POST /queries
Content-Type: application/json

{
  "name": "GetDistance",
  "schemaVersion": 1,
  "parameters": { "bodyIdA": "<Bas>", "bodyIdB": "<Haut>" }
}
```

```json agent-result
{
  "result": { "distance": 764, "pointA": { "z": 618 }, "pointB": { "z": 1382 } },
  "error": null
}
```

The top of "Bas" is at z = 618 and the bottom of "Haut" is at z = 1382. The middle of the gap is at z = 1000.

`GetMassProperties` gives the volume in mm³ and the centre of a body. When `facets` is true, a face of the body is curved
and the values are those of the plane facets, not of the curve.

```http agent-request
POST /queries
Content-Type: application/json

{ "name": "GetMassProperties", "schemaVersion": 1, "parameters": { "bodyId": "<Bas>" } }
```

```json agent-result
{
  "result": { "volume": 8255088, "centre": { "x": 300, "y": -3, "z": 609 }, "facets": false },
  "error": null
}
```

So "Bas" is 1164 by 394 by 18 mm, with its centre at x = 300 and y = -3. The new shelf gets the same size, with its centre
at (300, -3, 1000). `GetAngle` gives the cosine and the sine between two plane faces, when you need an angle.

`GetConnectors` gives the places on a body that a later step can name. It gives each named datum of the body, and one
entry for each face with the name that `GetFaces` gives. A plane face gives `point`, the centre of its area, and `direction`, its
outward unit normal. The whole side of a cylinder gives a point of its axis, the direction of the axis, and `radius`.
Another curved face gives its `kind` only. "Bas" has no datum, and its top face `+z` is at z = 618:

```http agent-request
POST /queries
Content-Type: application/json

{ "name": "GetConnectors", "schemaVersion": 1, "parameters": { "bodyId": "<Bas>" } }
```

```json agent-result
{
  "result": {
    "datums": [],
    "faces": [
      {
        "reference": { "element": "+z" },
        "kind": "Plane",
        "point": { "x": 300, "y": -3, "z": 618 },
        "direction": { "x": 0, "y": 0, "z": 1 }
      }
    ]
  },
  "error": null
}
```

## 7 Propose

A proposal has a summary of at most 120 characters, and from 1 to 16 envelopes (the review of a fork holds more, see section
13), or from 0 to 16 with targets (see "Ask the person which piece"). An envelope is the body of
`POST /commands`. `CreateBox` makes a box with its centre at the origin, `Translate` moves it, and `RenameBody` gives it its
name. `Translate` makes a new body with the identifier of the `Translate` command, so `<Milieu>` is the identifier of the
new shelf. The first envelope has the guard `expectedDocumentVersion`.

```http agent-request
POST /proposals
Content-Type: application/json

{
  "summary": "Add the middle shelf Milieu between Bas and Haut",
  "commands": [
    {
      "name": "CreateBox", "schemaVersion": 1, "commandId": "<new box>", "expectedDocumentVersion": "<version>",
      "parameters": { "sizeX": 1164, "sizeY": 394, "sizeZ": 18 }
    },
    {
      "name": "Translate", "schemaVersion": 1, "commandId": "<Milieu>",
      "parameters": { "bodyId": "<new box>", "dx": 300, "dy": -3, "dz": 1000 }
    },
    {
      "name": "RenameBody", "schemaVersion": 1, "commandId": "<new name>",
      "parameters": { "bodyId": "<Milieu>", "name": "Milieu" }
    }
  ]
}
```

The host checks each envelope at the post: a known name and version, and parameters that bind. The answer is HTTP 201
with the proposal. Its state is `open`, and `results` is empty because no command ran.

```json agent-result
{
  "id": "<proposal>",
  "summary": "Add the middle shelf Milieu between Bas and Haut",
  "state": "open",
  "documentVersion": "<version>",
  "stale": false,
  "commands": [
    { "name": "CreateBox", "commandId": "<new box>" },
    { "name": "Translate", "commandId": "<Milieu>" },
    { "name": "RenameBody", "commandId": "<new name>" }
  ],
  "results": []
}
```

The Document did not change: its version is the version before the post.

```http agent-request
GET /document
```

```json agent-result
{ "version": "<version>" }
```

Read the preview of your proposal before the person decides. The host runs the commands of the proposal on a fork of the
Document: a copy of its log, replayed in a second session with its own backend (ADR-0185). The fork changes nothing in the
Document, its log or its events. The host makes the preview when the proposal arrives, and again at each new version of the
Document while the proposal is open. `GET /proposals/{id}/preview` waits for the preview of the version of the Document at
your request.

```http agent-request
GET /proposals/<proposal>/preview
```

The answer gives the version that the fork copied, the result of each command, as an accept gives it, and the bodies that the
commands add, remove and change. Each body is a record of the body, as the events give it. Here the box of `CreateBox` is not
in the list, because `Translate` consumes it: the preview compares the bodies before the first command and after the last
command. The new shelf "Milieu" is the one added body.

The answer also gives three more differences (ADR-0185 items 8 to 10):

- `sketches`: each sketch that the commands add or change, with the state of its solver before and after them. The state is
  `solved` (no free degree), `under` (a free degree) or `over` (an equation is not within its tolerance), with `freedom` and
  `residual`, the largest absolute residual of its constraints. Here no sketch changes.
- `measures`: each body that the commands add or change, with the values of `GetMassProperties` after them and, for a changed
  body, before them. `before` is null for an added body. Here the shelf has 1164 × 394 × 18 = 8,255,088 mm³. Each measure
  also gives `box`, the box of `GetBoundingBox` in the axes of the Document, so the size of the body is the length of each
  side of its box (ADR-0247 item 3). The window shows it as "Size 1164 x 394 x 18".
- `dependants`: for a `RemoveBody`, each object that uses the removed body and becomes unresolved (ADR-0246 item 6). A joint
  also names the live body at its other end, in `otherBodyId` and `otherName` (ADR-0247 item 2).
- `checks`: each pair with a body that the commands add, change or remove whose state changes, with the answer of
  `CheckInterference` before and after. The state is `apart`, `touching`, `overlapping`, `limit` (the pair is above the bound
  of work of the check, `E-CHECK-WORK-LIMIT`) or `refused`. A body that does not exist counts as apart, so `before` is null
  here. The shelf touches the two sides and the back panel, so three pairs change from apart to touching.

```json agent-result
{
  "proposalId": "<proposal>",
  "state": "ready",
  "documentVersion": "<version>",
  "results": [
    { "commandName": "CreateBox", "status": "Applied", "outputs": { "bodyId": "<new box>" } },
    { "commandName": "Translate", "status": "Applied", "outputs": { "bodyId": "<Milieu>" } },
    { "commandName": "RenameBody", "status": "Applied" }
  ],
  "failedIndex": null,
  "failedCode": null,
  "bodies": {
    "added": [ { "handle": { "id": "<Milieu>" }, "name": "Milieu" } ],
    "removed": [],
    "changed": []
  },
  "sketches": [],
  "measures": [
    {
      "bodyId": "<Milieu>",
      "before": null,
      "after": {
        "mass": { "volume": 8255088, "centre": { "x": 300, "y": -3, "z": 1000 }, "facets": false },
        "error": null,
        "box": { "minX": -282, "minY": -200, "minZ": 991, "maxX": 882, "maxY": 194, "maxZ": 1009 }
      }
    }
  ],
  "checks": [
    { "before": null, "after": { "state": "touching", "check": { "class": "Touching", "gap": 0, "fault": false } } },
    { "before": null, "after": { "state": "touching" } },
    { "before": null, "after": { "state": "touching" } }
  ],
  "error": null
}
```

A command that the fork does not apply stops the preview: `failedIndex` and `failedCode` name it, and the commands after it
do not run. The accept of that proposal then applies nothing and gives the same index and code. An `Undo` or a `Redo` in a
proposal stops it with `E-CMD-GROUP-MOVE`, because the commands of a proposal are one group of steps. A preview with the state `failed` could not replay the log, and `error` gives the code
`E-API-PREVIEW-FAILED` and the cause. When the person or another agent changes the Document, read the preview again: the
proposal has `stale` true, and the new preview runs on the new log.

`GET /proposals` gives the open proposals, the oldest first. The window shows the oldest one. The queue holds at most 8
open proposals.

```http agent-request
GET /proposals
```

```json agent-result
[ { "id": "<proposal>", "state": "open" } ]
```

To withdraw an open proposal, send `DELETE /proposals/{id}`.

## 8 The person accepts or rejects

The window shows the proposal as an amber arc, with its summary, its commands and the buttons Reject and Accept. Wait for
the person. In this example the person accepts.

Under the word Accept the window shows the consequence of your proposal from its preview (ADR-0218), one line for each count
above 0:

- `· N new faults`: the pairs in `checks` whose check after the commands has `fault` true, an overlap that is not intended,
  and whose check before has not.
- `· M bodies go`: the bodies in `bodies.removed`. A body that `Translate` or a boolean consumes counts too, because the
  command makes a new body. In the mode "Both" the window draws each such body with a dotted grey outline and the word
  "goes".
- `· K not checked`: the pairs in `checks` whose state after the commands is `limit`.

The window shows no count while the preview is not current, for a failed preview, and for a preview that stops at a command.
So send a proposal that the person can accept with no new fault, or say in the summary why a fault stays.

The preview never checks the strength of a part, its supports or the order of assembly, and the header of the panel of the
preview says so. Do not let the person read "no new fault" as "the design works".

```text agent-person
accept <proposal>
```

`GET /proposals/{id}` gives the proposal, open or closed. The host keeps the last 32 closed proposals. The state is one of
`open`, `applying`, `accepted`, `rejected`, `withdrawn` and `failed`. A failed proposal gives `failedIndex` and
`failedCode`, and applied nothing. `results` gives the answer of each command that ran. `held` is null here (see below).

```http agent-request
GET /proposals/<proposal>
```

```json agent-result
{
  "id": "<proposal>",
  "state": "accepted",
  "results": [
    { "commandName": "CreateBox", "status": "Applied", "outputs": { "bodyId": "<new box>" } },
    { "commandName": "Translate", "status": "Applied", "outputs": { "bodyId": "<Milieu>" } },
    { "commandName": "RenameBody", "status": "Applied" }
  ],
  "failedIndex": null,
  "failedCode": null
}
```

The stream of events also gives each change: `body.created` for the box and for the shelf, `body.consumed` for the box that
`Translate` moved, and `body.changed` for the name. Each entry of the log of the three commands has the member `groupId`,
the identifier of the proposal. So the three commands are one step of undo, and one `Undo` in the window removes the shelf.

### When the Document changes after the preview

The accept compares the result of the commands at the version of the Document now with the preview that the person saw
(ADR-0188). At the version of that preview, the preview is the result. After a new version, the host runs the fork again and
compares the two results by their content: the outcome of each command, the bodies, the sketches, the measures and the checks.
An equal result applies. A different result applies nothing: the proposal stays `open` with the new preview, and its member
`held` gives the code `W-API-PROPOSAL-RESULT-CHANGED`. The window shows the new preview, and the person accepts again.

In this example the agent proposes a new name for the shelf and reads the preview.

```http agent-request
POST /proposals
Content-Type: application/json

{
  "summary": "Name the new shelf Middle shelf",
  "commands": [
    { "name": "RenameBody", "schemaVersion": 1, "commandId": "<second name>", "parameters": { "bodyId": "<Milieu>", "name": "Middle shelf" } }
  ]
}
```

```json agent-result
{ "id": "<second proposal>", "state": "open", "held": null }
```

```http agent-request
GET /proposals/<second proposal>/preview
```

```json agent-result
{
  "proposalId": "<second proposal>",
  "state": "ready",
  "bodies": { "changed": [ { "before": { "name": "Milieu" }, "after": { "name": "Middle shelf" } } ] }
}
```

Before the person accepts, the person renames the shelf "Shelf 3" in the window. Then the person accepts the preview that the
window showed.

```text agent-person
rename <Milieu> Shelf 3
```

```text agent-person
accept <second proposal>
```

The result now changes the name "Shelf 3", not the name "Milieu" of the preview that the person saw. So nothing applied.

```http agent-request
GET /proposals/<second proposal>
```

```json agent-result
{
  "id": "<second proposal>",
  "state": "open",
  "results": [],
  "held": { "code": "W-API-PROPOSAL-RESULT-CHANGED" }
}
```

The new preview gives the new result. The window shows it with the note "The result changed: check it".

```http agent-request
GET /proposals/<second proposal>/preview
```

```json agent-result
{
  "proposalId": "<second proposal>",
  "state": "ready",
  "bodies": { "changed": [ { "before": { "name": "Shelf 3" }, "after": { "name": "Middle shelf" } } ] }
}
```

The person accepts the new preview, and the accept applies.

```text agent-person
accept <second proposal>
```

```http agent-request
GET /proposals/<second proposal>
```

```json agent-result
{
  "id": "<second proposal>",
  "state": "accepted",
  "results": [ { "commandName": "RenameBody", "status": "Applied" } ],
  "held": null
}
```

### When the person rejects

Reject opens six reasons in the window, and the person taps one (ADR-0217). Before that tap, the person can type a text of at
most 280 characters in the command line. The rejected proposal gives `answer` with `reason` and `text`; each can be null.
A proposal in another state gives `"answer": null`.

| `reason` | The window says | What to do |
|---|---|---|
| `wrong-target` | Wrong piece | The commands act on the wrong body, face, sketch or value. Find the correct one, then propose again. |
| `wrong-value` | Wrong value | The piece is correct, and a number or a name is not. Read `text`, then propose again with that value. |
| `wrong-approach` | Wrong approach | The goal is correct, and the method is not. Propose another method, or ask the person. |
| `split` | Split it | The proposal is too large to decide. Propose its parts one at a time. |
| `later` | Not now | The change can be correct, but not now. Do not propose it again until the person asks. |
| null | No reason | The person gave no reason. Read `text` if it is there, and do not propose the same change again. |

A later version can add a value of `reason`. Ignore a value that you do not know, and read `text`.

In this example the agent proposes a new name for the middle shelf, and the person rejects it with "Wrong value" and a text.

```http agent-request
POST /proposals
Content-Type: application/json

{
  "summary": "Name the middle shelf Shelf B",
  "commands": [
    { "name": "RenameBody", "schemaVersion": 1, "commandId": "<third name>", "parameters": { "bodyId": "<Milieu>", "name": "Shelf B" } }
  ]
}
```

```json agent-result
{ "id": "<third proposal>", "state": "open", "answer": null }
```

```text agent-person
reject <third proposal> wrong-value keep Middle shelf
```

```http agent-request
GET /proposals/<third proposal>
```

```json agent-result
{
  "id": "<third proposal>",
  "state": "rejected",
  "answer": { "reason": "wrong-value", "text": "keep Middle shelf" }
}
```

### Ask the person which piece

Read what the person looks at before you propose. `GET /context` gives the last context of the person: the path of the
selection (a body, and a face and an edge of it), the body of the focus, the hidden bodies, the direction of the view, the
active tool and the proposal that the window shows (ADR-0242). The host keeps the last context only. The event stream gives
each new one as a frame of the kind `context`, with no `seq`, and a new subscriber gets the last one after its first
frame. The context never enters the log. The window sends it at each change of the selection; in this example nothing has
sent one yet, so the answer is null.

```http agent-request
GET /context
```

```json agent-result
{ "context": null }
```

When the person says "this panel", read `selection` in the context. When you are not sure which piece the person means,
ask: a proposal can name up to 16 `targets`, each with the form of the path of a selection, and the window draws them in
amber. A target needs a live body; a face and an edge must be faces and edges that `GetFaces` of the body gives now. A
proposal with targets and no command is a question. Its accept means "yes, this one": it applies nothing, and the state is
`accepted` with no result. A reject gives the answer of the person, as above.

```http agent-request
POST /proposals
Content-Type: application/json

{
  "summary": "Is this the back panel?",
  "commands": [],
  "targets": [ { "bodyId": "<Fond>", "face": null, "edge": null } ]
}
```

```json agent-result
{ "id": "<question>", "state": "open", "commands": [], "targets": [ { "bodyId": "<Fond>" } ] }
```

```text agent-person
accept <question>
```

```http agent-request
GET /proposals/<question>
```

```json agent-result
{ "id": "<question>", "state": "accepted", "results": [] }
```

## 9 Check

`CheckInterference` gives the class of each pair of bodies: `Apart`, `Touching` or `Overlapping`. The parameter `bodyIds`
is one text, with the identifiers separated by commas. With no `bodyIds`, the query checks each live body. A pair that
overlaps is a fault, unless `intendedPairs` names it, as `"a:b"`.

```http agent-request
POST /queries
Content-Type: application/json

{
  "name": "CheckInterference",
  "schemaVersion": 1,
  "parameters": { "bodyIds": "<Cote gauche>,<Cote droit>,<Bas>,<Haut>,<Fond>,<Milieu>" }
}
```

The answer gives the pairs in the order of the bodies. Here are the five pairs of the new shelf. The shelf touches the two
sides and the back, and it is 373 mm from each other shelf. No pair is a fault.

```json agent-result
{
  "result": {
    "pairs": [
      { "bodyIdA": "<Cote gauche>", "bodyIdB": "<Milieu>", "class": "Touching", "gap": 0, "fault": false },
      { "bodyIdA": "<Cote droit>", "bodyIdB": "<Milieu>", "class": "Touching", "gap": 0, "fault": false },
      { "bodyIdA": "<Bas>", "bodyIdB": "<Milieu>", "class": "Apart", "gap": 373, "fault": false },
      { "bodyIdA": "<Haut>", "bodyIdB": "<Milieu>", "class": "Apart", "gap": 373, "fault": false },
      { "bodyIdA": "<Fond>", "bodyIdB": "<Milieu>", "class": "Touching", "gap": 0, "fault": false, "meshOnly": false }
    ]
  },
  "error": null
}
```

A pair with `fault` true starts the loop again: read, measure, and propose a correction. A gap that is not the gap of
your plan does the same. To remove an accepted change, propose the opposite change; the person can also undo it in the window.

### A sequence of poses

To check a gait or another sequence of poses, do not apply the joint values to the Document. Send the query `CheckPoses`
(ADR-0215). It places the bodies of each pose in memory and changes nothing. `poses` holds at most 20 poses separated by
`|`; a pose holds values separated by `,`: `jointId:cos:sin` for a pivot, `jointId:distance` for a slider. Turn each angle
of the table into a cosine and a sine. A joint that a pose does not name keeps its value in the Document, and an empty pose is
the Document as it is. Two poses of one pivot, at 0° and at 45°, are `"<pivot>:1:0|<pivot>:0.7071067811865476:0.7071067811865476"`.
The bookcase has no joint, so this example sends one empty pose for two bodies.

```http agent-request
POST /queries
Content-Type: application/json

{
  "name": "CheckPoses",
  "schemaVersion": 1,
  "parameters": { "poses": "", "bodyIds": "<Cote gauche>,<Milieu>", "margin": 1 }
}
```

```json agent-result
{
  "result": {
    "poses": [ { "index": 0, "state": "checked", "faults": [], "limited": [] } ],
    "margin": 1
  },
  "error": null
}
```

The answer holds one item in `poses` for each pose, in the same order: `state` (`checked` or `limit`), `faults`, `near` (each
pair with a gap of at most `margin`), `closest`, the counts `clear`, `intended` and `checked`, `work`, and `limited`. The
query does not check a pair of `intendedPairs`, and it checks the two bodies of a joint as each other pair (ADR-0239). A pair
whose boxes are apart by more than
`margin` on one axis is clear. Each pair has the limit of work of one check; a pair above it is in `limited`, has no answer,
and makes the state `limit`. Give a pair in `limited` its own `CheckInterference`, or give fewer bodies with `bodyIds`.

The query holds the Document while it runs, and a command of the person waits. On the SIXpack (28 bodies, most of them mesh
bodies) one pose took about 40 s, so send a few poses in one query and not 20 (R-0095).

The preview of a proposal is the other path. It gives only the pairs whose state changes against the Document, and its check
of all the pairs has one limit of work. On the SIXpack each pair that it gave was at that limit before the pose, so it showed
no fault. Use it for a few bodies of the engine. For each pose:

1. Turn each angle of the table into a cosine and a sine. A command records those two numbers and no angle.
2. Post one proposal with one `SetJointValue` for each joint (`POST /proposals`).
3. Read `GET /proposals/{id}/preview` and its `checks`.
4. Withdraw the proposal (`DELETE /proposals/{id}`). At most 8 proposals are open.

`checks` gives only the pairs whose state changes against the Document. So start from a pose of the Document with no fault.
Read `fault` in `after.check`, and not `state`. Two bodies that a joint joins touch at their connectors. A gap of at most
0.01 mm, or an overlap whose mean thickness is at most 0.01 mm, is `Touching` (ADR-0225), so the rounding of a turned pose
does not change the state of that pair. Two meshes whose triangles cross stay `Overlapping`, also at a joint: on the SIXpack
such a pair has `fault` false until row P11e (R-0098).

The result checks each pose, and not the path between two poses. A body can go through another body between two poses that
are both free. Add poses between them when a step is large.

The time of the preview path (K28, TASK-0519, one local run on Windows with the managed backend): one pose of 9 commands on a
log of 21 entries took 1.0 s, and 20 poses took 10.3 s. Each preview replays the whole log, so the time grows with the log. On
the SIXpack, with a log of 68 entries and the native backend, one preview took 18.6 s to 23.2 s (TASK-0524).

## 10 The picture

`GET /picture` gives a PNG file of the 3D view of the window, with no panel and no text. Each parameter is optional:

- `view` is `current`, `front`, `top`, `right` or `iso`. `current` is the view of the person. The other views show all the bodies.
- `width` is 256 to 1600 pixels (800 with no value). `height` is 192 to 1200 pixels (600 with no value).
- `proposal` is the identifier of an open proposal. Its bodies are in amber outline.

An example is `GET /picture?view=front&width=800&height=600`. The camera, the selection and the Document do not change, and a
minimised window answers. The picture does not show the selection or a movement that the person makes now. It is no check: take each
measure from a query. `design-api-http` has no window and answers HTTP 501.

`GetViewLines` gives the lines of the live bodies along one exact frame. It changes nothing and needs no sheet. The nine
numbers are the right, the up and the direction to the eye, each as x, y and z. The front view has the right (1, 0, 0), the
up (0, 0, 1) and the eye at (0, -1, 0). Each line gives its body, its two ends on the plane of the view in millimetres,
`visible`, and its kind. Draw the visible lines with a full stroke and the other lines with a dashed stroke.

```http agent-request
POST /queries
Content-Type: application/json

{
  "name": "GetViewLines",
  "schemaVersion": 1,
  "parameters": {
    "rightX": 1, "rightY": 0, "rightZ": 0,
    "upX": 0, "upY": 0, "upZ": 1,
    "eyeX": 0, "eyeY": -1, "eyeZ": 0
  }
}
```

```json agent-result
{
  "result": {
    "direction": [1, 0, 0, 0, 0, 1, 0, -1, 0],
    "lines": [ { "body": "<Milieu>", "visible": true, "kind": "edge" } ],
    "skipped": []
  },
  "error": null
}
```

When the Document has a sheet, `GET /export/svg?sheetId={id}` gives the sheet as an SVG file, with its views, its
dimensions and its title block. The views of a sheet follow the bodies, so the new shelf is on the sheet. `GetSheet` gives
the same sheet as JSON. `/export/dxf` and `/export/pdf` take the same parameter.

```http agent-request
GET /export/svg?sheetId=<sheet>
```

```text agent-result
<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg"
```

## 11 The refusals

A refusal gives a code. `GET /schema/diagnostics` gives each code with its meaning, and `docs/diagnostics.md` gives each
place that raises it. A query or a command that the engine refuses gives HTTP 200 with `error`; a command also gives the
status `Rejected`. A request that the surface refuses gives HTTP 4xx with `{ "error": { "code", "message" } }`.

| Code | The cause | What to do |
|---|---|---|
| `E-API-BAD-REQUEST` | The body is not valid: malformed JSON, a member that the envelope does not name, a parameter that does not bind. For a proposal, `index` names the envelope. | Read the schema of the command or the query, and correct the body. |
| `E-CMD-UNKNOWN`, `E-QRY-UNKNOWN` | No command or query has the name and the version. | Read `GET /schema/commands` or `GET /schema/queries`. |
| `E-GEOM-BODY-NOT-FOUND` | The identifier is not a live body. A command that moves or cuts a body consumes it, and makes a new body. | Read the snapshot or the events again, and use the new identifier. |
| `E-MEASURE-NAME-NOT-FOUND` | A face or an edge that the body does not have. | Read the faces with `GetFaces`. |
| `E-MEASURE-CURVED` | A curved face in a case that the measure does not do (see section 12). | Measure a plane face or an edge, or a body of plane faces. |
| `E-MESH-UNSUPPORTED` | A body of an STL file, in an operation that does not take it, or in a check when its triangles do not close one solid. | Measure or check it as a whole body only. |
| `E-CHECK-PAIR-INVALID` | A list of `CheckInterference` that is not valid. | Give two bodies or more, each once, and pairs as `a:b`. |
| `E-CHECK-WORK-LIMIT` | The work of a `CheckInterference` is above its limit (see section 12). | Give fewer bodies with `bodyIds`. |
| `E-CMD-VERSION-STALE` | The Document changed after you read its version. | Read again, measure again, and propose again. |
| `E-API-PROPOSAL-QUEUE-FULL` | 8 proposals are open (HTTP 409). | Wait for the person, or withdraw a proposal. |
| `E-API-PROPOSAL-NOT-FOUND` | No open or kept proposal has the identifier (HTTP 404). | Post the proposal again if you need it. |
| `E-API-PROPOSAL-CLOSED` | A withdraw of a proposal that is not open (HTTP 409). | Read the proposal; the person decided. |
| `E-API-PROPOSAL-COMMAND-KNOWN` | The `failedCode` of a proposal whose command had a known `commandId`. | Make a new UUID for each command. |
| `E-API-PERSON-ONLY` | An open or a save of the Document by an agent on the desktop (HTTP 409). | Ask the person to open or save it. |
| `E-CMD-GROUP-MOVE` | The `failedCode` of a proposal with an `Undo` or a `Redo`: a proposal is one group of steps. | Leave the undo to the person; propose the opposite change. |
| `W-API-PROPOSAL-RESULT-CHANGED` | The `held` of an open proposal: the result changed after the preview that the person saw, and nothing applied. | Read the new preview; the person accepts again. |
| `E-API-FORK-NOT-FOUND` | No fork is open (HTTP 404). | Open one with `POST /fork`. |
| `E-API-FORK-IN-REVIEW` | A command or a review on a fork whose proposal waits for the person (HTTP 409). | Read the proposal, or withdraw it. |
| `E-API-FORK-FULL` | The fork holds 256 commands (HTTP 409). | Ask for a review, or close the fork. |
| `E-API-FORK-FAILED` | The fork could not replay the log of the Document (HTTP 500). | Read `GET /fork` for the cause, close the fork and open a new one. |
| `E-API-OPEN-PENDING` | The host opens another file (HTTP 503). | Connect again after the start. |
| `E-API-HOST-STOPPED` | The host stopped while `GET /proposals/{id}/preview` or `GET /picture` waited (HTTP 503). | Connect again after the start, and post the proposal again. |
| `E-API-PICTURE-LATE` | The window drew no frame in 5 s (HTTP 503). | Ask for the picture again later. |
| `E-API-NOT-SUPPORTED` | The host has no window for `GET /picture`, or a body of the proposal is too large for a preview (HTTP 501). | Use `GetViewLines`. |

Here are three refusals that an agent meets often. The box that `CreateBox` made is not live after the `Translate`:

```http agent-refusal
POST /queries
Content-Type: application/json

{ "name": "GetMassProperties", "schemaVersion": 1, "parameters": { "bodyId": "<new box>" } }
```

```json agent-result
{ "result": null, "error": { "code": "E-GEOM-BODY-NOT-FOUND" } }
```

A check needs two bodies or more:

```http agent-refusal
POST /queries
Content-Type: application/json

{ "name": "CheckInterference", "schemaVersion": 1, "parameters": { "bodyIds": "<Milieu>" } }
```

```json agent-result
{ "error": { "code": "E-CHECK-PAIR-INVALID" } }
```

A parameter name that the command does not have refuses the whole proposal, and `index` names the envelope:

```http agent-refusal
POST /proposals
Content-Type: application/json

{
  "summary": "Make the middle shelf thicker",
  "commands": [ { "name": "CreateBox", "schemaVersion": 1, "parameters": { "sizeX": 1164, "sizeY": 394, "thickness": 22 } } ]
}
```

```json agent-result
{ "error": { "code": "E-API-BAD-REQUEST", "index": 0 } }
```

A withdraw of the accepted proposal:

```http agent-refusal
DELETE /proposals/<proposal>
```

```json agent-result
{ "error": { "code": "E-API-PROPOSAL-CLOSED" } }
```

## 12 The limits

- **The preview checks only the changed pairs.** `GET /proposals/{id}/preview` checks each pair with a body that the commands
  add, change or remove, and gives only the pairs whose state changes. A pair whose two bodies keep their solids is not
  checked: a rename or a change of the visibility keeps the solid. `GetDistance` and `GetAngle` are not in the preview; ask
  them after the accept. Each pair is one check with its own bound of work, so a large body gives `limit` for its pair and not
  a refusal of the preview. The checks of one preview also share one bound, the bound of one check: the first pair above the
  work that it leaves, and each pair after it in the order of the identifiers, has `limit` (ADR-0188 item 8). On a host with no
  backend for a fork the route gives HTTP 501 with `E-API-NOT-SUPPORTED`; the desktop and `design-api-http` make a fork.
- **A preview is compared, not replayed.** The accept applies only a result equal to the preview that the person saw (section
  8), so a change of the Document after the preview gives `held`, not another outcome. A `commandId` that the session knows
  from before is the one exception that the fork cannot see: the fork knows only the identifiers of the log. The accept stops
  at that command, and one `Undo` of the group reverses the commands before it. When the session applied that `commandId`, the
  proposal is failed with `E-API-PROPOSAL-COMMAND-KNOWN`. When the session refused it, the bus gives the refusal again, and the
  proposal is failed with the code of that refusal, for example `E-GEOM-INVALID-PARAM`. Give each command a new `commandId`.
- **Curved faces.** `GetDistance` measures a face of a cylinder, a cone, a sphere or an arc. The body of that face has only
  `Translate` and `Rotate` after its command. It also measures the side of a hole or of a tube that a `Subtract` made. The
  tool of that `Subtract` is a cylinder, a cone or an extrude of one circle. The faces of the body near the hole are across
  its axis or far from it. `GetDistance` refuses some cases with `E-MEASURE-CURVED`:
  - a body with a curved face as a side, an edge of a curved face, and a torus;
  - a slanted face or edge near the side of a cone or near a rim;
  - the side of a notch or of a hole at an angle;
  - the side of an arc whose nearest point of the whole turn is not on the arc;
  - a cone and another side on another axis;
  - two cylinders that are not parallel, when their common perpendicular is past an end or when they cross.

  Measure from a plane face or an edge of the other body in place of a body. For two curved faces, `GetAngle` gives the
  angle of their axes, from 0 to 90 degrees. It gives the angle of the side of a hole from its outward normals, which point
  to the axis. The side of an arc that bites into the profile has outward normals that point to the axis too. `GetAngle`
  refuses a sphere and a torus. `GetMassProperties` does not refuse. A plate with holes, a counterbore, a countersink and a
  tube give the volume of their curve. A body with no closed form, as a hole at an angle or a notch, gives `facets` true.
  No query names a vertex, so no measure starts at a vertex (ADR-0180 item 23, row K15d).
- **The cost of a check.** `CheckInterference` holds the session for its whole work, and each command waits for it. The
  work is a count of the tests of the check as they run. Above 150,000 tests the check stops and is refused with
  `E-CHECK-WORK-LIMIT`. Above 40,000 pieces of its bodies, one for each triangle of an STL file, it is refused before its
  first solid (ADR-0206 items 3 and 4). Below the limit a check can still hold the session for some seconds. A cancel stops
  it inside a pair (ADR-0182 item 8). Check the bodies near your change, not each body.
- **Curved and mesh bodies in a check.** A body with a curved face is checked on its facets, with `meshOnly` true. A body
  of an STL file is checked on its triangles, with `meshOnly` true. A closed mesh is refused with `E-MESH-UNSUPPORTED`
  when two of its shells share a volume outside its voids (ADR-0182 item 7). A pair with a mesh body whose triangles cross
  is `Overlapping` with `basis` `Crossings`: `volume` is 0 and `box` is null, because the check does not compute the
  overlap. A mesh body fully inside a mesh body gives its exact volume, with `basis` `Guaranteed` (ADR-0210).
- **Connectors.** `GetConnectors` gives the axis of the side of a cylinder or of an extrude of a circle. The body must have
  no step after that command other than `Translate` and `Rotate`. The side of a hole that a `Subtract` made is
  `Curved`, with no axis. A datum keeps the frame of the place where it was made. A later `Translate` or `Rotate` of its
  body does not move it, so compare its frame with the face of its `reference` (ADR-0183 item 3).
- **The lists give no geometry.** `GetSheets` gives no line of a view, and `GetBodies` gives no size and no fault of a body.
  Read one sheet with `GetSheet`, measure one body with the queries of section 6, and read the faults with `GetFeatures`
  (see the examples below).
- **No person on `design-api-http`.** That program has no window, so its proposals stay open.
- **No phone.** The phone has no HTTP surface, so it shows no proposal.
- **No author in the log.** An accepted command is a command of the person in the log. Its `groupId` is the identifier of the
  proposal, but the log does not record that an agent proposed it.

### The lists of the sheets and of the bodies

Two queries give the sheets and the bodies of the Document with no WebSocket (ADR-0189). Each takes no parameter, changes
nothing and gives no error. Each list is in the order of the log of the command that made each sheet or body. That order
can differ from the order of the snapshot of `/events`.

`GetSheets` gives each live sheet: its identifier, which each command of a sheet and `GetSheet` take, its name, its paper,
its orientation, its projection and the identifier of each view in the order of the commands. A removed sheet is not in the
list.

```http agent-request
POST /queries
Content-Type: application/json

{ "name": "GetSheets", "schemaVersion": 1, "parameters": {} }
```

```json agent-result
{
  "result": {
    "sheets": [
      {
        "sheetId": "<sheet>",
        "name": "Bookcase",
        "paper": "A4",
        "landscape": true,
        "thirdAngle": false,
        "viewIds": [ "<front view>" ]
      }
    ]
  },
  "error": null
}
```

`GetBodies` gives each live body with the fields of `GetBodyInfo`: the identifier, the kind, the name, the visibility and
the distance of an extrude, or null. A hidden body is in the list. A body that a command consumed is not: here the box of
`CreateBox` of section 7 is not in the list, and the middle shelf has the name of the second proposal.

```http agent-request
POST /queries
Content-Type: application/json

{ "name": "GetBodies", "schemaVersion": 1, "parameters": {} }
```

```json agent-result
{
  "result": {
    "bodies": [
      { "bodyId": "<Cote gauche>", "name": "Cote gauche", "visible": true },
      { "bodyId": "<Bas>", "kind": "Solid", "name": "Bas", "visible": true },
      { "bodyId": "<Fond>", "name": "Fond", "visible": true },
      { "bodyId": "<Milieu>", "kind": "Solid", "name": "Middle shelf", "visible": true, "distance": null }
    ]
  },
  "error": null
}
```

## 13 A long task: the fork of the agent

A long task has more steps than one proposal holds, and you want to check your work before the person sees it. Do not send
the steps as many proposals: the person then decides each one with no view of the whole. Work on your fork (ADR-0220):

1. `POST /fork` opens a fork of the Document at its version, with HTTP 201. A second `POST /fork` gives the open fork with
   HTTP 200. The host has one fork.
2. `POST /fork/commands` takes the body of `POST /commands`, and `POST /fork/queries` the body of `POST /queries`. They apply
   to the fork only: the Document of the person does not change, and the person sees no Accept. A command that the fork
   applies joins the list of the fork. A refused command does not.

   On the desktop `POST /commands` is the same route as `POST /fork/commands`, and it opens the fork when none is open.
   `POST /queries` is the same route as `POST /fork/queries` while the fork is open (ADR-0223). So an agent that knows only
   `POST /commands` and `POST /queries` works on its fork, and it asks for a review with `POST /fork/review`. The versions in
   the answers are the versions of the fork; `GET /document` gives the version of the Document of the person.
3. `POST /fork/review` with `{ "summary": string }` adds the list as one proposal, with the arc, the preview and the label of
   Accept in the window. While it waits, the fork takes queries and no command. The review also takes `targets`, as a
   proposal does (section 8, "Ask the person which piece"): 1 to 16 paths, each with a live body of the Document of the
   person, and a face and an edge that `GetFaces` gives now. A body that only your fork holds is not a target. The window
   draws each target in amber. When the person selects a piece and says "remove this", read `selection` in the context,
   remove the body on your fork, and name the body as the target of the review:
   `{ "summary": "Remove this panel", "targets": [ { "bodyId": "<Fond>", "face": null, "edge": null } ] }`.
4. When the person accepts, the list is empty and the fork starts again on the new Document. When the person rejects, read
   the answer (section 8): the list is yours again, so change it and ask again. `DELETE /fork` closes the fork.

`GET /fork` gives the state: `working`, `review` or `failed`, the `baseVersion` of the Document that the fork copied, the
`version` of the fork, the `commands` of the list, and `proposalId`. While you work, the window shows "AGENT IS WORKING ·
n commands", and the person goes on with the work. Each commit of the person moves the base: the fork applies your list again
on the new Document. An edit of the person is intent, so build on it. A command that no longer applies cuts the list there:
`failedIndex` and `failedCode` name it, and `dropped` holds it and each later command, until your next command.

Rules of the fork:

- The fork holds at most 256 commands. It refuses an `Undo` and a `Redo` with `E-CMD-GROUP-MOVE`: the list is the proposal.
  To go back, close the fork and open a new one.
- The fork keeps each command with no `expectedDocumentVersion`, because the base moves. The field still guards the command
  against the version of the fork when you send it.
- The fork lives in the memory of the host: it is lost when the desktop closes.

In this example the agent gives two panels new names on its fork, with `POST /fork/commands` and then with `POST /commands`,
reads one of them on the fork, checks that the Document of the person did not change, and asks for a review. The person
accepts the two commands in one step.

```http agent-request
POST /fork
Content-Type: application/json

{}
```

```json agent-result
{ "state": "working", "baseVersion": "<fork base>", "version": "<fork base>", "proposalId": null, "commands": [] }
```

```http agent-request
POST /fork/commands
Content-Type: application/json

{ "name": "RenameBody", "schemaVersion": 1, "commandId": "<fork name 1>", "parameters": { "bodyId": "<Cote gauche>", "name": "Left side" } }
```

```json agent-result
{ "commandId": "<fork name 1>", "status": "Applied" }
```

On the desktop `POST /commands` goes to the same fork:

```http agent-request
POST /commands
Content-Type: application/json

{ "name": "RenameBody", "schemaVersion": 1, "commandId": "<fork name 2>", "parameters": { "bodyId": "<Cote droit>", "name": "Right side" } }
```

```json agent-result
{ "commandId": "<fork name 2>", "status": "Applied" }
```

```http agent-request
POST /fork/queries
Content-Type: application/json

{ "name": "GetBodyInfo", "schemaVersion": 1, "parameters": { "bodyId": "<Cote gauche>" } }
```

```json agent-result
{ "result": { "bodyId": "<Cote gauche>", "name": "Left side" }, "error": null }
```

The Document of the person keeps the version of the base of the fork:

```http agent-request
GET /document
```

```json agent-result
{ "version": "<fork base>" }
```

The person opens and saves the Document, not the agent:

```http agent-refusal
POST /document/save
Content-Type: application/json

{ "name": "renamed" }
```

```json agent-result
{ "error": { "code": "E-API-PERSON-ONLY" } }
```

```http agent-request
POST /fork/review
Content-Type: application/json

{ "summary": "Name the two sides" }
```

```json agent-result
{
  "id": "<fork proposal>",
  "state": "open",
  "commands": [ { "commandId": "<fork name 1>" }, { "commandId": "<fork name 2>" } ]
}
```

While the proposal waits, the fork takes no command:

```http agent-refusal
POST /fork/commands
Content-Type: application/json

{ "name": "RenameBody", "schemaVersion": 1, "parameters": { "bodyId": "<Bas>", "name": "Bottom" } }
```

```json agent-result
{ "error": { "code": "E-API-FORK-IN-REVIEW" } }
```

The preview of the proposal is the preview that the person sees:

```http agent-request
GET /proposals/<fork proposal>/preview
```

```json agent-result
{ "proposalId": "<fork proposal>", "state": "ready", "failedIndex": null }
```

```text agent-person
accept <fork proposal>
```

```http agent-request
GET /fork
```

```json agent-result
{ "state": "working", "proposalId": null, "commands": [], "failedIndex": null }
```
