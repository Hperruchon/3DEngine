# Limits

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

A limit is a thing that the project does not do now, with its reason and the moment when the owner reads it again. A limit is not
a promise: the ten promises are in [CHARTER.md](CHARTER.md). ADR-0288 put this page in force on 2026-12-23.

- A request of the owner is accepted by default. If a promise or a limit stops it, the session tells the owner which one and asks.
- An agent does not build past a limit without the agreement of the owner.
- Only the owner opens a limit. The task that records his answer changes the row here, with the date.
- A clear order of the owner enters the plan, also when it is later work (charter, "How to decide", rule 3).
- An idea of the agent that is absent here gets one line. The agent does not build it without the agreement of the owner (rule 4).

## What the promises do not hold yet

This is the list that the charter names. A task that closes a line removes it in the same commit. A task that finds a new line
adds it.

**Promise 5, an old file always opens.**

- A file whose extrude only the rounded checks accepted does not open. No tool repairs it (ADR-0050).
- A file from before v0.523 that moves the tight child of a joint does not open. Other old files with a joint can give other
  places (ADR-0227 items 4 and 6).
- An old file with a sketch can show the points at other positions (ADR-0035).
- A file of v0.105 with an edit after an extrude can give another solid than the window gave then (ADR-0037).
- A file whose log names another geometry library does not open (`E-IO-BACKEND-MISMATCH`). Another version of the same library
  gives a warning only.
- `OldProjectTests` opens eight projects that v0.622 wrote. No test opens an older project, so nobody can say that this list is complete.

**Promise 8, the same commands for all.** The window sends 114 of the 154 commands and 54 of the 77 queries
(`docs/fr/ce-que-l-app-sait-faire.md`, in French). These 40 commands have no place in the window.
It sends `SetJointLimits` and `RemoveFit` only for a lid:

- bodies: `Rotate` (the window turns a body with `PlaceBody`), `SetBodyRole`;
- free form: `FreeBase`, `UnfreeBase`, `MoveCagePoints`, `SetCageCrease`, `KeepMatter`;
- copies and references: `AddInstance`, `AddPattern`, `MirrorBody`, `SetMirror`, `MakeIndependent`, `AddPartReference`;
- joints and groups: `SetJointState`, `AddGroup`;
- motion: `RemoveContactShape`;
- electric parts: `RenameComponent`, `SetComponentBody`, `SetElectricConditions`;
- checks and screws: `AddRequirement`, `SetRequirementStatus`, `AddScrew`,
  `RemoveScrew`, `AddHardware`, `SetHardware`, `RemoveHardware`, `AddFastening`, `SetFastening`,
  `RemoveFastening`, `SetHole`, `SetStrengthCheck`, `RemoveStrengthCheck`;
- data: `RemoveDataValue`, `RemoveDataSheet`, `SetBodyMass`;
- sheets: `RenameSheet`, `RemoveSheet`, `MoveSheetView`, `SetSheetTitle`;
- `NoOp`, which changes nothing and is for the tests.

These rows of `docs/design/order.md` give them a place:

- B6.6: `MirrorBody`, `SetMirror`;
- B9.6: `FreeBase`, `UnfreeBase`, `MoveCagePoints`, `SetCageCrease`, `KeepMatter`;
- S11.3: `SetJointState`, and `SetJointLimits` for each joint that is not of a lid;
- B11.18: the screws, the hardware, the fixings and `SetHole`.

A fixing compares only the diameters of its holes, and says if a hole must go through (ADR-0881). It does not judge if the holes are in line, the length of thread,
the free length, the offset, the side of a washer or the strength: `GetFastenings` names these six as not judged. It holds a screw in the plastic or a screw with one nut, and no insert.

The others have no row. Only the agent and the old projects use them: `Rotate`, `SetBodyRole`, `AddInstance`, `AddPattern`, `MakeIndependent`,
`AddPartReference`, `AddGroup`, `AddRequirement`, `SetRequirementStatus`, `RemoveFit`, `SetBodyMass`, `RemoveDataSheet`, `RemoveDataValue`,
`RemoveContactShape`, the three commands of the electric parts, `SetStrengthCheck`, `RemoveStrengthCheck`, the four commands of a sheet, and `NoOp`. The window draws no empty tool for a command with no place (ADR-0308).

The space « Animer » (S3.8) writes and plays the orders. It draws each joint at the place that its order asks, with no force and no contact, and the label « demandé » says so.
« Jouer » also asks `CheckMotion` for its word and shows it on the card (S3.9). « Corriger » gives at most two proposals, and each one passed `CheckMotion` on a copy (S3.10): the same motion slower, at most eight times, or a motor with another sheet. It proposes no other ratio and no spring. No sheet of the library passes now, because each one lacks values, so the other motor comes from a complete sheet of the project. The card has no curve. On a floor, the window plays the calculated motion with the marks of the feet, and the asked one before the calculation ends (S7.15). It is one run with the middle of each value, and a kept answer does not have it. In the air, the window plays only the asked motion. The kept answer replaces the query `GetMotionResult`. An order can wait for a sensor (S6.2). It can give "good" only when the person gives the instant of the touch, and the answer says so. A sensor that watches a joint uses the asked motion, so it stays "it depends". Nobody calculates the contact of a sensor with a body. The window sets only the instant: the agent sets the joint, the body and the state of the contact. An output that is switched is not counted. Before the calculation ends, the window plays each wait for a sensor with its longest time, also when the person gave the instant.
A pivot can turn at a speed until its sensor touches, then stop (ADR-0415). A slider cannot: the saved orders have no such order for it. A turn with no stop, a turn or a stop with no time, and a released motor get no word.
The card gives the check the voltage of the sheet that is nearest to the one source (ADR-0858). With two sources, or behind a regulator, it gives none, and a motor with several voltages has no word.
The card shows the lowest voltage, the highest current, the fuse, the heat of a wire and the time of the battery as lines (S6.6). It shows no curve of voltage or current, because the answer of `CheckMotion` has none. A change of the project makes the answer old, and only « Jouer » calculates again.
It makes one motion for a project that has none. It shows and changes each other motion of the agent, and it makes, names and copies none.
A pull by hand is one order of 1 s at the end of the list. No order moves the tool in space (the inverse calculation).
The drawing plays at most 1000 orders with their repeats.

`CheckMotion` gives no word ("pas vérifié") for a motor that moves another joint, a stepper with no curve or faster than its curve, and a sheet with no rated effort. It does not count the resonance of a stepper. A stepper has no word on a floor, in `CheckStance` and in its circuit (ADR-0412). It counts the air with a high estimate only (S3.11, ADR-0853): still air, no wing, no propeller, no two parts very near. The estimate uses the speeds of each moment and the largest acceleration of the orders. A calculated run that is faster than its order has no "bon". It does not calculate the push of the air on a whole machine on a floor. A word "bon" there (it stands, slides or walks) does not contain the air, and the card names « air » as not counted (R-0712). It does not count the heat, the
friction of the guides and the bending of the parts. Its contact reads at most 400 places, 1 mm apart, so a very thin wall can pass between two places. A motor that is late on a long order can take half a minute on the PC. The phone was not tried.
The voltage of a motor in its motion is `not-verified` behind a regulator, on a floor, and when another motor of its circuit has no known effort. The fuses, the heat of the wires and the time of
the battery use the motion with no pause between two motions (ADR-0411). The air of a closed box is not in the heat of a wire: `CheckBoxHeat` gives the heat of the box. The time of the battery is "ça dépend" at best, because no sheet gives the capacity at a current. The plugs, the switches, the
pins and the drivers do not use the motion.
The card of « Animer » shows its answer (S3.9). The tools « Moteur », « Ressort » and « Transmission » of the window (S3.7) give the words of `GetMotors`, `GetSprings` and `GetTransmissions`. They do not check a motion.
On a floor, a machine that stands can be "bon": nobody holds it, and a motor holds each joint (ADR-0839). A rigid machine that slides can be "bon" too: its way stays in the gap of the motion for each friction, bounce and order of the shocks (ADR-0849). When it has several feet with motors, one motor must hold the whole push of the floor, or it is "ça dépend" (ADR-0843). A machine that is narrow for its size stays "ça dépend". A gap below about two slips, a landing that bounces, a held machine that presses on the floor and each machine that moves with motors are "ça dépend" at best (R-0711), and the check gives the lowest friction that it needs. When a body can fall, it makes 60 runs with other starts, frictions and bounces, and a long motion can then take some minutes. The runs take the ranges of the masses, the motors, the springs and the losses; the places and the mass centres keep their middle (ADR-0830). A flat foot that
turns at its start has a shock that nobody knows, so such a run has no answer (ADR-0829). It is the same when a joint hits its stop while the machine stands on more than one point. The force of a shock is a range, and it has no highest side when a corner hits, or when the stiffness of the ball is not known. The push of the motors is not in it. It gives no word for a transmission that
holds its load alone, a spring with no sure stiffness, a body near the machine and a hit with no known bounce. A hit at a stop has no bounce, and the losses of the gears do not count in a shock. The two bodies of one joint do not touch in this calculation.
It does not judge the rated effort of a motor on the floor, so a machine that walks with its motors stays "ça dépend". A machine whose flat foot slides and turns on its corners can have no number, because nobody knows the load of each corner. A body with a given ball or wheel touches only with this ball or this wheel, and the answer says it.

`CheckStance` checks a rigid machine at rest. It does not count a push, a shock, a soft floor and the bending of the parts. Its push is at the mass centre: a push at the top tips the machine
sooner. A body near the machine that no joint holds gives "pas vérifié", also when only their boxes are near. A joint with a spring gives "pas vérifié". The window shows the answer. It has no place for the mass of a part (`SetBodyMass`), so a printed part gives "ça dépend" there until the agent writes a weighed mass.
The faces of a body outside its given ball or wheel must be more than 1 mm over the floor. If not, or if nobody knows them, it gives "pas vérifié".

The library has one wire (AWG 20) and no ready-made cable of a servo, because no sheet of the others prints the resistance. `CheckElectric` compares a fuse with each wire behind it in a short circuit. With no sheet or no length, the word is "pas vérifié". In a circuit with a motor, `CheckElectric` refuses a fuse that the other loads alone open, if one source feeds the circuit and no number is missing. With a second source, such as the output of a regulator, or with a missing number, it never gives "refusé" for this reason (TASK-1721). « Corriger » tries a thicker wire, one wire for each motor and another fuse, and nothing else. The wiring notice draws a plug as a row of numbered cells, not as it looks in reality. It writes a letter outside Latin-1 as "?" in the PDF. A device keeps the last 500 steps that are done, and the project does not hold them.
It gives the heat of a linear regulator but does not judge it, and it does not calculate the heat of a switching one. A power pin with no `ampsMax` in its sheet has no line of current.
`CheckPlugAccess` moves a plug in a straight line over its own length only. The space for the hand, for the wires behind the plug and for the jacket of a cable is not in it. A part with no body is not seen. The path of a wire is a line: only the tool « Câbler » shows it, over the parts, and no drawing or export does. The tool draws a path only when the two plugs have a place, and it does not know a countersunk hole as a hole. `CheckWirePath` does not see the other wires, a part with no body, or a body of its own two parts in the way of the plug. It does not say if a hand can put the wire there. No sheet of the library gives the place of a plug, so a person or the agent must write it.
`CheckWireMotion` never says "good" without the free length of the wire, because a person can only measure it. It wants one joint between two clamps, and clamps that stand off their bodies. Clamps out of one plane give "ça dépend" for the bend. Its rule for the bend is careful: approximately one good travel in eight gets "ça dépend". It looks at each angle alone, and it supposes that the wire can keep its gentle shape from one angle to the next. A search on 2,717 travels found no failure, but nothing proves it (ADR-0414). Another joint that can move gives "ça dépend" at best. The weight of the wire, its stiffness, the other wires and its life are not in it. It does not give the line of the wire at one pose. The window shows a straight line between the two clamps (S6.4). The free length that a person types in the window is not in the project: type it again after the project opens.
`CheckBoxHeat` knows a box of PLA with flat sides at right angles and one space. A round, slanted or divided box gives "pas vérifié", and so does a post or a rib that goes more than 5 mm into the space. The warmer air of a narrow channel at a wall, or of a pocket smaller than 2 % of a side, is not calculated. The high end counts only the heat that goes straight through the walls behind the space, so a small box with thick walls gets "ça dépend" more often than necessary. A box with an opening or a round edge never gets "refusé". It gives the air of the box, and not the heat of one part. `CheckElectric` does not take this air by itself.
The body of an electric part from its sheet is the outside block that the maker prints. The source of each form says what is not in it, such as a cable, a plug or an ear. A clearance with it does not see these things. Its role is `context`, so its mass is not in the mass of a machine, and the stance then says at best "depends". A part of the library whose maker prints no size has no body.
The current of a motion is not in it (S6.5). Its texts are not in the window yet. On the PC, 59 motors that are blocked on one weak source take 5 to 7 seconds. The phone was not tried.

« Trou » in the window drills where the finger touches: nothing pulls the point to a centre, and only the agent gives the point as numbers. It takes a plane face only. On a PC with a keyboard, its number pad still shows the keys and can lie over the part.

« Répéter » in the window makes and changes ribs, grooves and holes on a plane face, and its card shows them before the create (B6.4). The person writes the space and the height: no finger pulls them. In a row, a hole is a long slot; in a grid, each shape is a square. There is no round hole and no pointed or round section. A hole goes through one flat wall. A square with a cut place is left out. On a round face, the direction is one small edge of the circle, so it is arbitrary. On a phone, the card with all its fields covers most of the part.

On a PC, one STL file for each printed part goes beside the chosen name, and the app asks before it replaces one. No test ran the dialogs of a phone.

A complete project has at most 1000 files and 256 MiB, and 64 MiB of document. Only a ZIP file that the app wrote opens (ADR-0826). No test opened one on a phone.
The files to make the parts (ADR-0817) come from the command line and from HTTP. The window has no button for them before the row B7.7. The sheet has no picture before the row B7.8. A refused part and an older shape keep an STL, with `_refuse` in its name. An open mesh gives none.
On the phone, the card of « Réunir » can lie over parts; the person turns or moves the view.
The shadow of the scene is a picture and no check: the floor under the parts is not the ground of a motion. On a card that needs more than 16 ms, it waits until the view stops (ADR-0838). Nobody measured it on a phone (R-0127).

« Bilan », the line under the name of the project, counts the lines of the list of the checks: the gaps, the walls, the overlaps, the parts that failed and an answer that is open. An answer
that the person closed does not count, and « ça dépend » counts as « pas vérifié ». The checks that nobody started have no line, and the list says so.

The command field reads an order of one size of one part, in French or English, with no assistant. Each other text says that no assistant is there. It changes a size at once only when that size
is the one of the whole part. A part that is made of pieces, a part with a hole and a size of a sketch often give the question « Laquelle ? ». A length without a unit is in millimetres.
An order does not move a part. Only three sizes with no part in hand, as « 100 x 60 x 30 », make one: a box. An order that also changes another part, as a copy, asks first. A size of a sketch that has two equal sides, an angle or a similar link asks first too, and so does a number with no unit just after the name of the part, as « socle 3 plus large ». The field is absent on a phone on its side, on a large upright display, in the spaces Animer and Fabriquer of a phone, and while a card or a list is open.
Nobody tried it with the keyboard of a phone. A slow assistant order and its « Proposition » wait for row B16.2.

The origin on a face is a choice of the view: the project does not keep it. Its axes on the part follow a dragged part only at the end of the drag.
When the face of the origin no longer exists, the origin of the project comes back. A round face cannot hold the origin.
The plane of a section moves by a number, not by hand. The words that the title block and the lost values print on a sheet stay in English.
A proposal shows "before" and "after" and accepts, refuses or asks a change. Nobody tried its card with a finger on a real phone.
« Percer » makes a hole through the whole part, for one circle at a time. It refuses a circle of a drawing that already makes a part. On a phone, the rows of the details still cover a part of the drawing.
Only a part that comes from an extrusion shows its sizes. A lid, a copy and a mirror follow the part that they come from.

The start sheet has three examples: a linear axis, an arm of two pivots and a box with a lid that slides. The examples have no motor, and only their joints place their parts.
The card of a lid has the slide, the hinge and the lid that is put on. The card needs a hollow box with one open face. The sizes are typed in the card. They are not written on the lid itself. It has no button to remove the lid: « Annuler » does it.
While a lid is open, its card shows no gap, and its functions are « Pas vérifié »: close it to read its gaps (ADR-0311). An open joint counts through each chain of joints. In a loop of joints, one open joint is enough for « Pas vérifié », also when it does not move the two bodies. A planar joint made from two faces has almost always a value, so it counts as open, also when nobody moved it.
The numbers of « Bloquer la rotation » come through the assistant: the window has no field for them. The free turn in degrees is not shown. Sides that are not the same number on the two parts are « Pas vérifié ».
A rectangle or a circle in one gesture goes on the plane XY of an empty design or on the open sketch, on the steps of the grid. The first gesture with a tool that a person takes in a design that has parts still
needs the choice of the plane. An end of an outline within 12 points of an edge or of the middle of the face takes this place and follows the part.
The centre of a circle on the middle takes the place and does not follow the part: no constraint of today keeps it, and the window says it. An edge that
the solver cannot hold gives an outline that does not follow, and the window says it too. A part made from an outline that sticks on all its sides has no label of its width. While the start sheet shows, the free part of the display draws, so it does not turn the view. Nobody tried it with a finger on a real phone.
« Ouvrir un fichier » opens a project. An STL file enters by the command field and by the command line, because the owner asked for two actions (ADR-0224).

"Arrêter au contact" stops only a pull of a pivot (ADR-0309). A slider and a free pull go through, and the app warns. A pair with an STL part stays "pas vérifié". A step
of a part that is gone shows its text only, and a touch on it does nothing. Nobody has tried the ring and its times on a phone.

The preview of a proposal does not show a change of a material, of a look, of a filling, of a process or of a data sheet (ADR-0604). For example, a union of two
materials loses the material, and only `GetMaking` shows it.

The app has no `sideContraction` of a PETG, because its maker gives none. A check that needs it answers `not-verified` (ADR-0610).

A person who copies only the project file does not copy the results of its calculations, which are in the folder beside it (ADR-0605).

The phone has no agent, and no command line on its side. Nobody has tried the five spaces and Back on a phone. Nobody has tried the zoom with two fingers, the exports and the sheets on the phone.

`ChamferEdges` takes a straight outside edge between two flat square faces, with a square corner at each end, and refuses each other edge with
its reason. Two faces that meet on two separate parts, as on the two sides of a slot, are refused too. An edge that goes on along a second
feature, as after a union of two blocks side by side, is refused also: make the body with one block, or cut each block before the
union. The smallest size is 0.001 mm (ADR-0301).

`RoundEdges` takes the same edges with one radius (ADR-0304). Two edges of one step meet on a mitre, and three
meet on an eighth of a ball. It refuses an edge that ends at an earlier round, so one corner has one radius. A body with a round and a hole gives the volume of its facets, and `GetMassProperties` says so.

`MirrorBody` gives a mirrored part that follows its source, or joins a body to its mirrored half (ADR-0617). An STL body is refused. The joined form takes a plane of the
project or a flat face of the body, and no other datum. A mirrored copy has no joint, no fit, no screw, no hardware and no typed mass of its source, and the answer names them. A datum
cannot be put on a mirrored face of a joined body.

`RepeatShape` makes raised ribs with a rectangular section, in one row of at most 1000, on one flat face. A face of an STL body is refused. `SetRepeat`
changes a row, and the row stays on its face. A joint or a requirement on a face that the new row takes out stops the change (ADR-0606). So does one on a face of a later step
that the change takes out. The ends of a rib are square, so a rib that ends at a sloped
or round wall needs a margin there. The wall behind the ribs must be thicker than 0.1 mm, or than 1/8 of their height when this is less. A face with an edge
sharper than a right angle needs a margin there. Two faces that differ by the rounding only, as on two blocks that make one wall, and a wall that leans by less than 0.01 mm can
refuse a good row, with a reason that is not the true one. A margin or a clearance helps. On the PC, 60 ribs take 0.1 s, and 0.2 s on a turned body. A body
with round holes is slower: with ten holes, 23 ribs take 3 s and 60 ribs take 5 s. No phone was measured (ADR-0606).

`HollowBody` makes a whole box, a whole cylinder or a whole extrude hollow, with the rounds of a box and of an extrude (ADR-0607, ADR-0608). A body with a
hole, a chamfer or a second body is refused, and so is a copy of an extrude. An arc must touch its two neighbours with no corner. A side of the contour that
becomes too short for the wall is refused; the app does not remove it. A round on an edge of the open side needs a wall thicker than its radius. A box with twelve rounds takes one to three seconds, and a box that is turned before the hollow takes up to 30 seconds. Turn it after the hollow. The check of the walls of a box with
eight rounds stops at its work limit and gives no verdict. A `Hole` after a hollow with rounds or arcs gives the volume of its facets. A new size that makes a corner sharp gives
no new warning. One face at least is open, and the side of a cylinder or of an extrude is never open. All walls have one thickness. The smallest wall and the
smallest space are 0.001 mm, and more for a body over 1 km from the origin. A datum or a sketch cannot go on a face that the hollow makes. `SetHollow` changes
the wall, the open faces and the part that stays, and it is refused when a later step would read another face (ADR-0314). The window writes the true wall
at a later round of a box or a cylinder with a sharp inside; for each other shape it writes the measured wall, or "not verified". A check of a fit on the outer side of a cylinder with `keep` = `outside` says "not verified".

With the kind `hinge`, `CutForLid` makes a lid that turns on a bought pin (ADR-0620). The person adds the pin, its functions and its joint. The hole of the box cannot be the
parent of a joint, so the pin is the parent. The two holes are for a pin of the class h8. No check says that the weight keeps the lid closed, or that the parts in an
open box fall (row B11.15). The check of the functions says "not verified" when a round face is near the pair in the direction of the function (ADR-0299 item 6.2).

With the kind `rim`, `CutForLid` makes a lid that is put on: a plate, and a rim that goes into the opening (ADR-0318). One gap is on the four sides. An opening with a side of more than
500 mm, or much longer than wide, has no such gap: type one. Its function is then not "good". With this kind `catch` = `arms` is only a word: no hook is made, and the force is not verified. The kind `clip` is the same lid with two arms
that bend (ADR-0864). It has numbers for its opening and closing force. An arm of a lid that is printed flat bends across its layers: "not verified". The sizes of the arms do not follow a small box: the card refuses it. The card adds
20 mm of travel above the rim. No check says that the lid stays on the box when it turns over.

`CutForLid` makes a lid that slides, on a whole box that `HollowBody` made hollow with one open face (ADR-0616). A box with a round, a hole or a chamfer is refused: make
the lid first. The lid goes out along one of the four sides. `lipRise` makes its lip slanted (ADR-0869). With `catch` = `arms` the lid gets two
arms with hooks, and the box gets two bumps (ADR-0618). The slits of the arms are visible, and a small part can fall through them. The checks of the way say that the shape lets the lid pass, not that the
arms hold it. For a copy or a mirror of such a lid or box they say that the bumps stop the lid, which is false.
A catch that is drawn by hand is "not verified" (ADR-0859): the checks do not know its arms. A small true stop of at most 1.125 mm on at most 10 mm of way is "not verified" too. A body pressed from two sides with no slit stays "refused", also a box that two hooks grip from outside. A lid with no catch can fall. `CreateLid` is refused after a move of the
box. The upper limit of the joint does not follow a longer box. `CheckTravel` gives the first overlap of the two bodies of a joint to 0.001 mm. For a slider, an overlap that starts and ends between two samples, at most 1 mm
apart, is not found. For a pivot, the two bodies of the joint can overlap by a mean thickness of up to 0.02 mm with no word (ADR-0619). If their faces are in one plane, an overlap
that starts and ends in less than 1 mm of travel is not found. Two wide round faces that turn on each other take long: 45 s at a radius of 200 mm on the PC. When the two bodies share a thin layer along the way, the
place can be up to 1 mm late or 0.05 mm early. A pivot whose travel needs more than 100,000 cells or 1,000,000 distances is "not verified", with the value up to which it is proved. A body that
lies on another one at a limit of the pivot, as a closed lid on its box, and that goes away from it in at most 1 mm of travel, is free there.
`CheckCatch` says if the arms hold the lid (ADR-0814). It knows only two equal arms at the two edges of a flat lid, 6.25 to 17.2 times as long as they are wide, 3.2 to 6.4 mm wide, with bumps of 45 degrees.
Each other form is "pas vérifié". The word is for a slow push and one stop. A repeated shake, a warm or old plastic and a worn hook are not in it. No printed lid was measured. « Pencher la boîte » is for an empty box (B5.7).

`AddTongue` and `CutTongueGroove` work on edges that are outer, square and along an axis of the body (ADR-0315). An edge that is round or drawn on a slope is refused. The least wall is 0.8 mm
under the tongue, beside the groove and above it, along the axes only: the thickness across a corner of the groove is not measured. A side where the groove is open to the outside is permitted.
The two parts must touch in the closed place, turned in quarters. The gap has the middle of the range of its function, so a longer box can take the gap of the next range. The tongue has no catch
and no lead-in, and no check says that it holds. A later cut near the tongue or the groove can leave less than 0.8 mm with no message: only `AddTongue`,
`CutTongueGroove`, `SetTongue` and a new size of an earlier step judge the walls. `SetTongue` follows the part through later cuts, moves, unions and intersections; after another step, or after a joined mirror with a change after it, it says "not verified". `RemoveFeature` does not remove a tongue: use the undo. No printed tongue was measured.

**Promise 9, nothing in silence.**

- `CheckFits` gives a word for flat faces and for a hole with its shaft. A cone, a ball, a part of a turn and an STL body are "not verified" (ADR-0299).
  A hole in which a step can hide a part behind its facets is "not verified" too.
  The word is for the drawn place.
  Two bodies that have a function, and that are near in another place and do not touch there, have no line for this place (ADR-0303).
  A contact on an edge, on a point or on a round face can have no function `rest`, so the answer stays "not verified".
- `CheckMaking` gives a word for the gap between made parts, when `CheckFits` can measure it (ADR-0613). A tilted gap and the function `press` are "not verified".
  The errors of a print are those of a table, before the person measures the printer. `GetMeasuredErrors` gives the errors from 5 to 20 measured parts (ADR-0827). For a size above
  50 mm, the measures of short parts give at most "it depends". The error of the calliper, 0.03 mm, has no source. The window does not show the measuring piece.
- `CheckMaking` counts a gap in height with layers of one thickness (ADR-0816). Layers of different thicknesses are not counted. The app does not know how much a lip in the
  air goes down, so its line is "not verified" before a person types `lipDrop`. A file of triangles, and a part with a round face that can come under the plate, have
  no sure face on the plate, so their heights are "not verified". Two round faces can come under the plate by less than 0.25 % of their radius with no word: a round edge or an
  arc along the plate that a cut took a part of, and an upright round part that is inside the body and has a slanted cut.
- `CheckMaking` says if a part goes on the plate of its printer, and if its thinnest wall is thick enough (ADR-0615). The person types the plate, because the library
  gives one for each printer. The word is about the size only: it counts no border, no support, and not how the part holds on the plate. A torus that is larger than the plate is "not-verified" and not "refused".
- The page « Fabriquer » chooses the making and the material of a part. The face on the plate and the filling stay with the agent.
- The surfaces in the air of `CheckMaking` are information and change no word. A round face has the area of its drawn facets. The window does not mark these faces.
- `CheckFits`, and so `CheckMaking`, can take minutes for two round bodies that cross and have thousands of facets each. Two tori on one centre (radius 400, tubes of 20 and 21)
  took 11 minutes on 2026-12-26. The cause is the exact overlap test, and not the search of the gaps. Its limit of work is too high for them (ADR-0206).
- The check of a screw asks a thread of 2 diameters in one body (ADR-0875). In wood it is "undecided".
  It gives the force that the screw holds, for a short load at room temperature, calculated and not measured (ADR-0882). It compares this force with no load.
  Without the filling "full", or for a countersunk head, the force has no low side. A screw needs 0.6 diameter free under its tip, except in the metal 6082-T6 of the library. A neck below the tip and the bending of the lid are not seen.
  Only socket heads M3 to M6 with a length of the sheet can be "good". The other screws have no confirmed sheet and are "undecided". For a
  countersunk head it asks a countersink that fits: one that is wider by more than half a pitch around the head,
  or that is beside the axis, is "undecided".
- The check of a tool looks for straight ways only: along the axis, and 16 directions to the side. A tool that must come with a tilt is "undecided" (ADR-0305 item 4).
- The check of a screw and the check of its tool cannot read an STL model or a body with no exact solid. They say "undecided" and name the body, if
  it can be in the way (ADR-0401).
- The gap of a round part is the gap of its 64 flat faces. The word of its limit holds for the true part (ADR-0403), but the number can differ by
  0.0012 x the radius of a cylinder and 0.0024 x the radius of a ball, for each of the two parts. When this decides, the word is "undecided".
- An STL model does not say which of its faces is round, so the word of its gap is for its triangles, and its wall never says "good" (ADR-0307). A torus that a cut makes very small can have a gap
  smaller than its word says.
- The check of a gap does not see a round surface that comes out of a flat face by less than the error of its drawing (ADR-0403). An example is a bar of
  radius 100 in a block with its face at 99.9. The drawing is all inside the block, so another block at 100 passes with a true gap of zero.
  The same is true where a round comes out of one flat face and goes on over the next, lower face, by less than this error.
- The thin sharp edge of a cut round part has a larger error than the round part, so its word is "undecided" more often.
- A step that cuts the face of a joint moves the attached body, and no message says so (E298). A hollow that keeps the inside moves it by three times the
  thickness of the wall in one example (E299).
- `SetJointValue` does not move the joint that a transmission drives, and no message says so (E306).
- The order of assembly supposes that no part bends, with two exceptions: the arms of `CutForLid` (ADR-0618), and a pin with the function `press` along its axis (ADR-0620). So it says that a drawn clip is stuck.
  A pressed pin is also stuck when it has no function, when its axis is not an axis of the project, or when it has a head less than about 1 % larger than itself.
  A body in the place of an arm at the start keeps the arm straight, also when this body can leave first. Then the lid can be "stuck".
- The order of assembly has no step for a screw. It says "undecided" when a screw has no straight way out, with all the bodies in their places, and when a
  part slides with no gap (ADR-0305 item 5).
- The check of the thinnest wall says "undecided" for a body with an edge of 60 degrees or less, a body that holds by an edge or a point, a notch that goes
  down to the other side, and a body with no opposite faces (ADR-0305 items 1 and 2).
- The check of a screw says "undecided" for a tapped hole that is open on a side, and for two screws that cross or nearly touch (ADR-0305 item 3).
- `GetWallRange` gives flat walls only. It does not see the thin place at a round, a wall narrower than its thickness, or a wall between faces that
  are not parallel, and it refuses an STL body (ADR-0302). `CheckWallsAndGaps` also reads these places, and it gives the thinnest one of the body.
- `CheckBending` judges one thin bar with one held end, such as a clip or a lid arm (ADR-0803). A plate, a tooth, a hole, a curve, a step and a thin base are
  "not verified", with the reason. The word is for one short load. It does not count wear, dust, a long load, a fall and heat, and the answer says so.
  The app does not know the direction of the layers of a print, so it uses the lower stiffness.
- `GetThinZones` lists the flat thin zones of a body (ADR-0407). It gives a bend only for a rectangle that thick material holds on two opposite sides or on
  four, and no word. A wall of an open box, a zone with a hole, a slope, a step or a thin holder has a reason and no number. So has a
  panel with no ring of thick material round it. The high side of a zone between two holders is an arm with one free end, so it is far above the truth when
  both holders are stiff. For a panel, the high side is a trial and not a proof.
  The numbers of a bridge suppose one holder that is still at its two ends. Those of a panel suppose one side of the ring that is still and does not turn.
  The movement of the whole part is not in them, so a part that is held at one corner can move more than the high side. A round wall and a wedge are not
  in the list.
- A pivot keeps no full turn. Stops typed as 350 and 370 degrees read as -10 and 10, so a free place of a spring typed as 5 is taken as 5, with no word. The
  answer can then be "good" with a wrong spring. Type the stops and the free place in the same turn (ADR-0809 item 5).
- The calculation of a whole part (`Design.Mechanics/Solid/`, S8.1 to S8.5) gives movements, the stress and the forces of the supports. `CheckStrength` uses it. The error comes from three
  grids (ADR-0404). It is an estimate and not a proof, and no outside program checked it. A part that lifts from a piece of its support has no error, and a
  support or a load that does not end on the lines of the grid has none. A part can have any closed surface of flat faces (ADR-0406). A wall or a neck that is thinner than the smallest brick
  has a reason and no number. The same is true for a sharp edge below 15 degrees, and for small letters in relief. The search for thin places does not see a
  pin of 3 or 5 sides: later checks refused each one that was tried, with no proof. A turned part whose corners have 6 digits or fewer, or a round part with 7 decimal digits, often has a reason
  and no number. The same is true for a part with more than 300 small faces in one brick, at the limit of memory. A step
  on a flat side that is lower than the rounding of an imported part becomes flat. At the limit of memory there is a reason and no number:
  with 2 GB, 11 of 41 random parts had none. A round side is many flat sides, thus an axis has no answer yet. The calculation refuses a force or a support on points or
  lines, a part that can still slide on its table, and a very thin part: a bar that bends has no number at a length of 150 times its side. No stress is
  read beside a support. A sharp inside corner and a round form smaller than a brick have no stress, and the part then has no highest stress (ADR-0835).
  The number of times that the loads can grow before a held part goes out to the side takes half for a real form (ADR-0844). A round wall with a radius above 170 times its thickness can go out earlier.
  A part that nothing holds in its calculation has no such number. No phone and no emulator ran it.
- `CheckStrength` gives how far a whole part bends (ADR-0837). It gives the highest stress where the stress is known, with its error and its place. A part with a held face always has places beside its support where no stress is read. It never says "good": nothing judges the stress before S8.14, and nobody gives the largest permitted bend. Its highest stress is not a limit for the part: beside a support, on two bricks of the first grid, nobody reads a stress, and it is often the highest one there. The answer gives this length. The stress of a motion is the one of the instant that bends the part most, out of all its different instants. It uses the softest material of the
  sheet in all directions. The model with layers (S8.7) is calculated, and no program uses it before S8.14. An unknown print direction makes the part 2 to 5 % softer than its
  worst direction. A motion gives at most ten instants of each part. They are a choice, and no proof says that no other instant is worse (ADR-0832). For the bend of a whole part, a coarse grid compares each different instant (ADR-0837). Each one takes about half a second in a debug build, so 540 different instants take some minutes. A shock of a joint gives no force.
  Each joint follows its order exactly: `CheckMotion` tells if a motor cannot.
- The green count of the window is for the gaps and for the thinnest wall of each part (ADR-0306, ADR-0307). It says nothing about the screws and the
  assembly, and the window says that these checks did not run. An agent gives the least wall, and the window has no field for it. The window cannot remove a function, and it cannot give "lock the rotation" and "never touch".

## Limits that the owner reads again

| Limit | Reason | Read again |
|---|---|---|
| The check of a travel or of an envelope takes no closed mesh body (ADR-0207). | No measure needs it. The calculation of the plan takes its place. | When a measure needs it |
| No edit of a value before the accept, and no list of the steps of undo (ADR-0214 item 7). | No row asks for them. | When the owner asks |
| The URDF export writes no inertia of a link. | No person needs that file in another program now. | When a person needs it |
| No record of a run of an external program. | No run needs one now. | When a real run needs a record |
| Saved views | Opened by the go of 2026-12-24: a view that the person saves goes into the project, with its light (ADR-0317). A view follows one part while a motion plays or when a wire moves with it, not while a hand pulls the part (ADR-0852). | Judgement |
| Turned shapes: the revolve of a sketch | The estimate is 40 to 65 evenings (row K7). No box and no tool needs it now. | At the end of the boxes and the tools |
| STEP import | An imported file is often not valid, and an exact import needs shape healing. Shape healing is 93,110 lines in OCCT. | At the start of the machines |
| Calculation of air | No printed box needs it. `CheckMotion` has a high estimate only (S3.11). The design takes it into account: a force from the air must be able to enter later with no rewrite. | At the start of the drones |
| Chemistry and the data of living things | They have no dataset and no workflow now. | At the start of the human body |
| Installation by other people | The app must first make one machine for the owner. | After the first machine |
| Work by several persons at the same time, and their presence | One person works on one project. | Only if the owner needs it |
| A web version, and a WebGPU renderer | The owner said on 2026-09-25 that a browser client is not the main idea (R-0021). | Only if the owner needs it |
| Very large scenes: mesh shaders, culling on the graphics processor | The present objects have few bodies. | Only if the owner needs it |
| Event filtering, and an event schema from a registry | Each client reads the full stream today, and no client asked for less. | Only if a client needs it |
| An address other than localhost, and an access key | Promise 10. No authentication design exists. | When the owner asks for control from another device |

## Refused, unless the owner opens it again

| Limit | Reason |
|---|---|
| Several radii at the same corner, and rounds on a free form | A round creates tangency, and there the arithmetic stops converging. SolveSpace refused rounds for seventeen years. OCCT uses 96,234 lines for them. Rounds that meet in a square corner, with one radius for each step, are open. |
| A general calculation of surfaces, as in SolidWorks: a general intersector, a knot vector, an arbitrary degree | The sizing research of the old charter measured it as too large for one person. A free form is open, but it does not bring this calculation with it. |
| A general calculation of the loops of joints | The joints of a part make a tree, and `AddJoint` refuses a joint that closes a loop (`E-JOINT-LOOP`). |
| A tolerance for each face, edge or point | A tolerance for each entity starts shape healing, which is 93,110 lines in OCCT. A repair of a model is not refused: the app names it and keeps the original (promise 9). |

## The geometry

The project owns a geometry kernel. Its purpose is identity, and not computation. It gives each face, edge and vertex a name that
stays the same. Manifold computes each boolean, each transform and each mesh. Manifold cannot tell where a face comes from.

- **One tolerance.** One length of 0.01 mm for the checks (`Design.Core/Exact/LengthTolerance.cs`, ADR-0225), and one chord value
  for the triangles of a curve.
- **Surfaces, a closed list of five:** plane, cylinder, cone, sphere, torus. Each one is analytic and exact.
  A free form is a mesh beside the kernel. It adds no surface, and each exact answer about it is a reason or "not verified" (ADR-0879).
  It takes only cuts, holes and unions. A cut must be straight where it opens. Added matter must stay inside the free base (ADR-0891).
- **Curves, a closed list of three:** line, circle, ellipse. A fourth type records an approximate intersection, and it says so.
- **Topology, a closed list of seven:** vertex, edge, coedge, loop, face, shell, solid.
- **Operations, a closed list of seven:** extrude a sketch, revolve a sketch, boolean, transform, flat chamfer, section by a plane, round of a
  square edge (ADR-0304).
- **A pair of surfaces with no closed formula refuses.** The operation then continues in Manifold, and the app must say so
  (promise 9).
- **Exact booleans exist for plane faces only** (ADR-0057). The owned kernel still stores a cylinder as 64 flat faces (ADR-0076).

A change to a closed list needs an ADR. The free forms are open, so their first package writes that ADR before its code (ADR-0288), as
ADR-0304 did for the rounds. A kernel that can refuse is a kernel that one person can finish.

## The rules of construction

These rules protect the files and the replay. The short charter does not repeat each one, but each one stays in force. The last
column gives the record of a rule, and the test with the part that the test holds. "Judgement" means that no test holds the part.

| Rule | Held by |
|---|---|
| The two kernels, `Design.*` and `Client.Core`, never reference each other. A host that draws projects the events from one to the other. Opened by the go of 2026-12-24: a view that the person saves enters the design with its light, and no calculation reads it (ADR-0317). The camera and the light in hand never enter the design. | `DependencyDirectionGateTests` and `BuiltAssemblyReferenceTests` for the references; ADR-0009 and judgement for the rest |
| Engine code knows nothing about HTTP or processes, and it starts no external program. | `DependencyDirectionGateTests` for the references; ADR-0207 item 1 and judgement for the rest |
| The HTTP surface binds to localhost only. | `HostGuardTests`, ADR-0019 |
| A query changes no state, writes nothing to the log, never replays and never streams. | `DocumentWriteGateTests` for the state and the log; judgement for the rest |
| No client treats its own copy of the Document as correct. A copy that the client discards and builds again is permitted. | Judgement |
| A preview stays in the client. A tool sends one command when the person releases the control. | ADR-0007; `GizmoActionsTests` and `JointGizmoTests` for the drag of a body; judgement for the other tools |
| To save is to write the log, with an optional checkpoint that the log produces. It is never to write the memory. | `DocumentFileTests` |
| A failed step stays in the list of steps, and the steps after it continue. The fault lives in the cache and never in the log. | ADR-0055, `RegenerationTests` |
| Nothing enters the log that a replay cannot reproduce. A result, a dataset, the output of a solver, the output of an inference and derived geometry stay outside. A mesh for display is derived geometry. The log can record that a job made an artifact. A replay rebuilds the reference, never the bytes. | `ReplayDeterminismGateTests` for its fixture; ADR-0207 item 1, ADR-0288 item 4 and judgement for the rest |
| A command records the backend that did the operation, and a replay uses that backend. | ADR-0012, `DocumentFileTests` |
| No client has a privilege. A slow subscriber never stops the authority. | `EventsEndpointLagTests` for a slow subscriber; judgement for the privilege |
| Automation drives each capability. The same session by touch and by mouse gives the same log. | `BodyActionsTests` for the log of one script, `IntentParityTests` for the gestures; judgement for the rest |
| No type forces different geometries into one shape. No geometry object goes on the wire. An absent capability never gives a silent fallback. | `BackendSelectionTests` for an absent native library; judgement for the rest |
| No business rule lives in a client. A window keeps only the camera, the selection and the hover. | `DispatchSurfaceGateTests` for the names of the commands and the queries in a host; judgement for the rest |
| The engine publishes the schema of its commands, queries and events while it runs. | `SchemaEndpointGateTests`, `EventPayloadSchemaTests` |
| A handler reaches geometry only through a capability. | ADR-0012 |
| Each domain keeps its own model. One structure never holds CAD, electricity, chemistry and living things together. | Judgement |
| `Design.Cli` is the test client: one client, no state between two runs, JSON in and JSON out. A capability that does not work there is not built. | Judgement |
| A face keeps its name when the design changes. | ADR-0059 |
| A session classifies a request by its effect on the design, and not by the word that the person used. It reads `docs/CURRENT-STATE.md` first. | `CLAUDE.md` |

## The platforms

`Design.Tests/Governance/SupportedPlatformsGateTests.cs` compares this section with the projects, the pipeline and the native
manifest. This is the old anti-objective 16.

**A replay gives the same result on each supported platform.** The supported platforms are win-x64, linux-x64, osx-arm64 and
android-arm64. The pipeline proves the property on win-x64, linux-x64 and osx-arm64. It also proves it on android-x64 in the
emulator, a build that exists only for the pipeline. A person proves it on android-arm64 with the reference phone
(`docs/android-test-sheet.md`, step 10), and the ledger records the date. The engine builds no native library for win-arm64,
linux-arm64 or osx-x64, so a host stops there (ADR-0208, the decision of the owner of 2026-12-04). `CLAUDE.md` holds the
operational rules that keep this property.

A result of a simulation can vary a little between two devices, and it says so (promise 6). It never enters the log.

## Opened since 2026-12-22

These limits of the old charter are open. The plan holds the work, and the owner gave the go on 2026-12-24.

| Opened | What | Reason |
|---|---|---|
| 2026-12-22 | Free forms | One app must give exact sizes and free form on the same part. |
| 2026-12-23 | Our own simulation: motion, ground, shocks, strength of the parts, with its result in the window | To take ideas from what exists, to do better, and not to be blocked by a licence. |
| 2026-12-23 | The torque at a joint | The calculation of motion gives it. |
| 2026-12-23 | Electricity: the components, the wires, the battery and the circuit board | They are in the plan for the machines. |
| 2026-12-23 | Rounds and chamfers that meet in a square corner, with one radius for each step | A box needs them. The answer of the owner names square corners only, so a session asks him before it rounds another corner. |
