# Ground, shocks and walk (levels 3, 4 and 6; machine step 9)

Status: planning. No code exists. Each choice of the agent is reversible, unless the text says other.
Lane: calculation (track S). Tasks TASK-0800 and up, ADR-0400 and up.
Needs: C0 to C8 of the annex, and the sheet "linked parts".
Place: project `Design.Mechanics`. It takes plain numbers. It references only `Design.Values`, and no package. In `DependencyDirectionGateTests.cs` it gets its own rule: one permitted reference.

The goal is the application. The test robot, the boxes and the balls only show what the application lacks.

## 1. Milestones

| Milestone | Level | The person can do this |
|---|---|---|
| G1 | 3a | Put a machine on a floor. See if it stands, slips or tips, and the friction that is necessary. |
| G2 | 3b | Roll a ball or a wheel. Stack parts. Put a part on a part. A hole stays a hole. |
| G3 | 4 | Let a part fall. See the bounces and the rest. No fast or thin part passes through. Read a low and a high shock force. |
| G4 | 6 | Make a machine walk from its list of orders, with real motors. Read why it slips or falls. |
| G5 | 6 | Third big stop, on PC and phone. |

A level that does not pass stops the work. Section 10 gives the smaller scope.

## 2. Functions

G1:
- a floor with a height, a slope and a surface;
- the stand check, with the margin before it tips and the necessary friction;
- a mark for each foot: holds, slips with a distance, or in the air;
- a part that is free or fixed;
- a push with a force at a point.

G2: ball, wheel, stack, part on part. Each fixed body is an obstacle.
G3: fall, bounce, rest, range of the shock force.
G4: distance, slip of each foot, tilt, contact of the belly, motor margin, 60 runs with small changes, comparison of two kept runs.

All of this works by hand. The assistant uses the same commands and never blocks.

Not in this tool: soft ground, sand, liquid, soft feet, belts, gears that work by contact, closed loops, glue. The answer is "pas vérifié" with the name of the missing thing.

Air is not calculated. The general force record (`ForceRecord`, ADR-0801) is its place. Do not add a second record. The line « Air » of the card comes from S3.11.

## 3. Definitions

- **Free or fixed.** Without a floor, C8 rules: a body with no joint is fixed. With a floor, each connected group is free unless the person fixes it. The row of each group shows « Rien ne la tient » or « Tenue par : {pièce} ».
- **Foot.** A list of bodies. The application fills it with the bodies that touch the floor at the start. The person can change it.
- **Belly.** Each part that is not a foot.
- **Fall.** A belly part touches the floor. Reason: the machine no longer stands on its feet.
- **Foot slip.** The length of the path of the contact on the floor while the foot carries load. The card shows it in mm for each step. It is information, not a verdict.
- **Tilt limit and accepted gap.** They have no default. The card shows the value found. The word is "ça dépend" until the person taps « Accepter cet écart » or types a limit. This is the rule of the annex for a late part.
- **Necessary friction, at rest.** The smallest value at which no foot slips.
- **Necessary friction, for a walk.** The smallest value at which the word stays the same, and the slip of each foot for each step stays within 0.5 mm of its slip at the highest friction. Reason for 0.5 mm: half of the 1 mm unit of the card.
- **Length of a run.** With orders: the orders plus 1 s, to see a late fall. Without orders: until all parts rest for 0.5 s (below 1 mm/s and 0.01 rad/s), at most 10 s. If parts still move at the end, the card says so.

## 4. Screens

**Card.** It opens near the part that decides. The person moves it, or docks it at the right or at the bottom. The place is a setting of the device, not of the Document. The card must not hide the part that it names.
- Sizes, content and docking: screens.md section 5.
- Touch targets: at least 48 dp (ADR-0221).

Content: icon and word; one sentence with the place, the instant and the cause; one line of numbers; [Voir] [Corriger] [Garder l'essai]; the line « Air » of S3.11.

**Programmer > Scène > Sol.** Rows: Hauteur, Pente, Surface, Frottement bas / normal / haut, Rebond bas / haut. The button is « Ajouter un sol ». The default height is the lowest point of the machine. The default slope is 0. The default surface is « Sol inconnu ».

**Marks in the view.** Full disc: holds. Disc with an arrow and « 4 mm »: slips. Empty disc: in the air. A thin line shows the support polygon. A cross shows the point below the mass centre, red when it is outside.

**Texts.** They are in the language file, French first.

| State | Text |
|---|---|
| Empty | « Rien ne touche le sol. Ajoute un sol pour voir si la machine tient. » [Ajouter un sol] |
| Running | « Calcul : 0,8 s sur 4 s, calcul 2 sur 7. » [Arrêter]. No verdict before all runs end. |
| Bon | « Bon, sur un sol qui accroche à 0,10 ou plus. Le robot avance de 320 mm. » |
| Refusé | « Refusé. À 1,9 s, le robot bascule en avant. Son poids sort de ses trois appuis. » |
| Ça dépend, floor | « Ça dépend du sol. Il faut un frottement de 0,10. » [Mon sol accroche assez] |
| Ça dépend, limit | « Ça dépend. Il bascule à 14,0° et ta pente est à 13,9°. » |
| Ça dépend, gap | « Il avance de 317 mm au lieu de 320. » [Accepter cet écart] |
| Not solved | « Pas vérifié. Le calcul s'est arrêté à 1,2 s. Le début reste visible. » |
| Outside tests | « Pas vérifié. Le choc est à 6 m/s. Nos cas vont jusqu'à 4,4 m/s. » |
| No material | « Pas vérifié. La patte 3 n'a pas de matière. » [Choisir] |
| Almost round STL | « Pas vérifié. Ta pièce semble ronde. » [C'est une roue] [C'est une boule] [Elle a de vraies facettes] |
| Périmé | « Périmé. Tu as changé la patte. Jouer refait le calcul. » |
| Error | « Le sol traverse la pièce au départ. » [Mettre le sol sous la pièce] |
| Statistics | « 60 essais, 0 chute. Le vrai risque peut encore atteindre 5 %. » |
| Rolling | « La boule roule sans frein : l'app ne dit pas où elle s'arrête. » |

A need is rounded up. A supply is rounded down.

**Corriger.** Only when the person asks. At most 3 proposals: wider feet, lower mass, slower step, other surface. Each one shows before and after on a copy, is calculated again, and is one undo step.

## 5. Data

Write one ADR for the contracts in the same commit. If "linked parts" or "Programmer" already has a record for the same thing, use that record.

Commands of the Document:
- `SetFloor` {height in mm, normalX, normalY, normalZ, surface}. The slope is a direction, never an angle. `RemoveFloor`.
- There is no command for a held body. The list `HeldBodyIds` of the motion holds it (registry.md).
- `SetContactShape` {bodyId, kind: `faces`, `ball` or `wheel`, centre, axis, radius, width, surface?}. Only for an STL, an override, or a foot with another surface. `RemoveContactShape`.
- **The surface of a foot.** First the field `surface`. Without it: the family of the material of the body (`pla`, `petg`, `steel`). No material and no field: the surface is not known, so friction 0 to 1.0. No sheet for the pair: the same. Never take the nearest pair.
- A pair of surfaces is a data sheet of the family `surface-pair`: `AddDataSheet`, then `SetDataValue`. Its key is the two surface names in alphabetical order with `+` between them: `pla+rubber`. It has one value `friction` and one value `bounce`. Each one is a `DataValue` (registry.md 3.1) with its low, its typical and its high side, its state and its source.

Do not use the name `SetGround`: a proposal of 2026-12-05 uses it with another meaning.

Queries:
- `CheckStance`: the answer at rest.
- `CheckMotion` with a floor. It runs in the calculation runner of row B2.2, with progress and stop. The client never asks for a slice.

The state holds all that the next step needs: places, speeds, closed contacts, points that carried load, last impulses. Then the bytes are the same for each size of slice. Start a slice only on a full step. The time is the step number multiplied by the step, not a sum.

A result never enters the log. It holds: one pose each 10 ms, contacts, slip, impulses, energy account, word, reasons, date, hash, version of the module. The client blends between two poses. The result of a run goes into the store beside the project (row B2.2) when he keeps it with « Garder l'essai ». Without that it is calculated again after an open.

Units: the commands use mm. One converter in `Design.Core` gives m, kg and s. The unit kinds ratio, time, speed, force and torque come from B2.1 (registry.md 10.1).

Codes: `E-FLOOR-INVALID`, `E-FLOOR-NOT-FOUND`, `E-CONTACT-SHAPE-INVALID`, `W-FLOOR-FRICTION-UNKNOWN`, `W-MOTION-NOT-SOLVED`, `W-MOTION-OUT-OF-RANGE`, `W-MOTION-NEAR-LIMIT`, `W-MOTION-STEP`. Register them in the same change.

## 6. Method

### 6.1 Hard contact at the level of speed

For each contact: impulse p = (pn, pt1, pt2), speed u = W p + b, W = J M⁻¹ Jᵀ. The law:
- pn >= 0, un >= 0, pn x un = 0;
- |pt| <= friction x pn, with a round cone;
- a contact that slips has its friction against the slip.

Reasons:
- A held block must not creep. This law moves it by 9e-12 m in 10 s.
- A floor with smoothed friction moves it by about 5.9 mm in 10 s.
- The text of MuJoCo says that slow slip is a property of its soft model.
- A cone with four sides gives a wrong direction of slip.

Use the joint coordinates of C3. A free machine adds a free base of 6 speeds. This topic uses only the functions of C3 for the mass matrix, the bias forces and the Jacobians. The contact step has its own accuracy: section 6.3.

### 6.2 Solver

Three kinds of rows in one solve:
- cone: a contact;
- one-sided: a joint stop, a taut wire;
- bounded: dry friction of a joint, limits -hF and +hF; a servo.

**Servo.** The motor line is: torque = command - B x speed, with the command between -S and +S. Add h x B to the diagonal of the mass matrix at this joint. Then the servo is a bounded row with limits -hS and +hS. Its target is the ordered speed. The motor follows exactly, or stays exactly on its line. For S = 1.91 N.m and 312.5 degrees per second, B = 0.3502 N.m.s.

**Scale.** Multiply each contact by 1 / sqrt(mean of the three diagonal terms of W). Multiply each other row by 1 / sqrt(its diagonal term). Divide the limits of the bounded rows by the same scale.

**Loop (ADMM).** rho = 0.1, with y and z at 0:
1. s = friction x |z tangent|, on the normal row of each cone. It is 0 for the other rows.
2. Solve (W + rho I) x' = -(b + s) + rho y + z, with the factor of the first round.
3. y' = projection of (x' - z / rho). z = z - rho (x' - y').
4. After 160 iterations with no answer, start again from the best impulses with rho = 1e-4, then 1e-5, 0.1, 0.01 and 0.001, each for 1,500 iterations at most. Do not change rho inside the loop. The small rho are for three feet that hold a robot with motors: the feet and the motors then fix more speeds than the robot has. One iteration moves the tension between the feet by a speed of 1e-7 m/s divided by rho, and the tension must grow to the limit of the friction (P0.530, R-0708). Of 300,000 shocks, a rule that changed it left 38 with no answer, a fixed rho 18, and this one 7. Each of 24,001 machines with six legs has an answer (S7.1). If there is still no answer, let the contacts come in one at a time: the one that goes in the most enters, and one with no impulse leaves. If the solver cannot solve the new set, the new contact takes the place of another one. At most 30 turns. The error always counts all contacts. An edge that lands with four contacts within 1e-6 m/s needs this (GND-41, throw 56). It solves each of 164 kept shocks that the loop left open.

**Projection.** Cone: inside (n >= 0 and |t| <= friction x n), no change; if friction x |t| <= -n, the result is 0, also with no friction; else n' = (n + friction x |t|) / (1 + friction²), and |t'| = friction x n'. One-sided: max(0, value). Bounded: clamp.

**Newton finish.** Without it, a robot that stands on several legs needs about 200 iterations for each solve. F(p) = p - projection(q). q = p - u, with friction x |u tangent| subtracted on the normal row. The derivative is I - P'(q) (I - W - friction x e_n x (direction of u tangent) x W tangent). Add 1e-10 to the diagonal. Halve the change at most 8 times until |F|² falls.
- Try it first from the impulses of the last step, at most 12 changes.
- Then try it after 10, 20, 40, 80, 160 iterations of the loop, then each 200.
- Keep the best result.

**Error.** r = largest value of |p - projection(p - (u + friction x |u tangent| on the normal)/w)| x w, where w is the mean diagonal term of this contact or row. It is a speed. Aim for 1e-9 m/s. Accept 1e-7 m/s: this is 0.001 mm in 10 s. The rounding of W p counts in the error. The true fault can be up to 2.2 times the error at friction 1.5, and 5 times at friction 5. A friction above 5 is refused. After 3,000 iterations above this limit, halve the step at most 3 times. Then stop with `W-MOTION-NOT-SOLVED`. Never continue in silence.

Results of a prototype in Node.js on this PC:

| Test | Loop only | With the Newton finish |
|---|---|---|
| 30,000 hard random shocks, not solved | 81 | 6 |
| Same, mean iterations | 197 | 16 |
| 4 s walk, 18 joints, legs with mass | 5.3 s | 2.3 s |

### 6.3 Step

The step h is 1 ms, with values at the middle of the step.
1. Find the closed contacts: gap <= 1e-7 m, or a contact of the last step with a gap below 1e-5 m. A contact with the bounce 0 does not stay closed above 1e-7 m: it falls again and lands at its instant (6.4). If not, the correction of the drift takes the rest of its fall, and the energy account does not close (P0.530).
2. Free speed = speed + h M⁻¹ F. Solve at the middle position. Do it two times: predict, then correct.
3. Each contact point enters with its own gap: un >= -gap / h when the gap is positive.
4. New place = place + h (old speed + new speed) / 2.
5. If a new point passes the floor or a part, find the instant (6.4).
6. Correct the drift: solve (Wnn + 1e-9 x mean x I) q = -gap. Use only points that carried load or that have a negative gap. A point carries load when its push is more than 1e-9 of the sum of the pushes, and more than 1e-9 of the weight during the step. The sum alone is only rounding when a body leaves the floor, and the correction then holds it there. This changes no speed. If the correction of a place, or the move of the middle of a part, is more than 1e-5 m, halve the step, at most 3 times. When a step still has no answer, look again at the first quarter of its time, at most 6 times (S7.8). The sizes of the corrections of a whole run give at most 0.1 % of the largest energy that moved, without the speed of the whole machine, plus the work of the weight over 0.001 mm. Above this, the run has no number (S7.2).

Do each run again at h / 2, and one time more at h / 4. The last difference must be at most 1/10 of the margin that decides, and 1.5 times smaller than the difference before, which is at most the margin. If not, halve again, down to 0.125 ms. Then stop with `W-MOTION-STEP`. A run with a halved step is not compared: the next run can have the same small steps, and two equal runs prove nothing (S7.6). Two runs only are not sufficient: they can agree by accident. Of 2,201 random machines, 18 then differed from a run at 0.05 ms by more than 1/4 of the margin, and one by 39 margins (S7.2).

Expected ratio of the errors between h and h/2: 3.5 to 4.5 for a smooth movement. About 2 when the direction of slip turns, or with shocks. Do not use the 14 to 18 of C3 here.

The law of a contact holds at the end of the step: the free speed of its row is the speed that the middle row gives, plus the difference between the end row and the middle row at the speeds of the first pass. Without this difference, a part that turns on one corner slips by a part of each step, and the runs do not settle (P0.530, R-0707). The friction acts on the speed at the end of the step, so its error is in proportion to the step (`GND-11`). A floor that moves gives its speed at the end too. One step of the turn uses products and a square root only: q + (h / 2) w q, made unit again (S7.2).

### 6.4 Instant of a contact

Divide the gap by the largest possible speed: |v| + |w| x farthest radius, for both bodies. Move by this time and repeat. This never jumps over a thin wall. Then bisect to 1e-12 s. Stop the step there, apply the shock, and do the rest of the step. Limits: 200 events for each step, 4,096 gap tests for each pair (ADR-0195). Above a limit: "pas vérifié".

For a corner or a ball and a plane with no edge, the step looks at the gap at the end of the piece, then it finds the instant between the two gaps: the point is then at most 10 nanometres from its plane. The correction of a rim that is almost flat can move it by some micrometres (3.8 were seen). A landing then gets a shock (6.5).

A point that turns can go in and come out in one step. The step walks along the way of the piece, where each speed changes in a straight line (S7.6). The machine gives the largest acceleration A of each gap: from the speeds, their changes and the lengths of the parts. Between two instants a and b, the gap is at least the straight line between its two ends, less A x (t - a) x (b - t) / 2. When this is above the plane, nothing lands there. If not, the walk looks at the middle, then at the two halves. This is the rule of the largest speed above, one order higher: it needs far fewer tests. At most 4,096 tests in a step, then "pas vérifié". A plane that moves by itself gives no limit: three instants of the step give it, times two.

The way itself has an error, and more steps make it smaller. A point that passes 1 micrometre over the floor in the calculation can land in the true motion. The motion is thus cut in parts: one for each step of the first run. Above 4,000,000 lowest gaps, the run gives no number: with longer parts, a low pass hides a later one. In each part, the lowest gap of each point that comes down must settle as each number does (6.3), with itself as its margin. If one does not, the run gives no number. One lowest gap for the whole machine is not enough: a low pass that settled would hide a later one.

### 6.5 Shock

1. **Press.** Solve the contact law without gravity. This gives P1 and u1.
2. **Return.** Give back e x P1 normal. Friction stays in the disc: friction x e x P1 normal. It removes as much energy as possible.
3. **Guard.** R holds the normal impulses of the return, e x P1 normal, with the e of each contact. When Rᵀ W R is above P1ᵀ W P1, multiply the whole return by sqrt(P1ᵀ W P1 / Rᵀ W R). The press removes at least half of P1ᵀ W P1, and the return then adds at most as much. Do not compare with P1 normal: with two different e, one shock of 30,000 gained energy (S7.0). Make the normal pushes smaller first. Then calculate the friction of step 2 inside the smaller discs (S7.9): it starts at 0, so it only removes energy.
4. **Check.** Read the normal speeds again. If one contact still closes faster than 1e-9 m/s, solve one more time without bounce. This can only remove energy.

Step 4 is necessary. Without it, 6,317 of 30,000 random shocks leave a contact that still closes, at up to 7.9 m/s. With it: 0, and the energy never grows. The common law of one factor for each contact adds energy in 4,338 of these 30,000 shocks.

- A shock slower than 0.01 m/s has no bounce. Such a bounce is 5 micrometres high. With no weight that presses, the forgotten bounce grows with time: a block at
  0.0099 m/s that leaves a wall. When such a shock occurs, `GroundRun` does the motion again with a limit of 1e-6 m/s. When a number moves over its margin, there is no number.
- A flat round face that hits in a shock has no number. A push that changes no speed by more than 1e-7 m/s is rounding and no hit. The method gives the push to all its places together, and the real face hits with one place
  first. The turn after the shock is then wrong.
- Several shocks at one instant have no single answer. Calculate all together, one after the other, and in reverse order. If the word changes: "ça dépend". `GroundRun` does the whole motion in each order. When an order can move a number over its margin, there is no number, and the word is "ça dépend" (`MotionFault.Shock`). An order with no number of its own gives the word of its reason. Two contacts that arrive with a gap above 1e-7 m between them have an order. Example, a flat box 40 x 20 at 1 m/s with bounce 0.5: it goes up at 0.5 m/s with no turn, or at 0.375 m/s with 6.27 rad/s.

- A point that a shock throws away is open again. It counts as an arrival only when it comes nearer. More than 1,000 shocks at one instant in one order, or more than 200 landings in one step, give no number.
- With friction, one press can have two answers: 258 of 20,000 random shocks, 24 of them with two contacts. The three orders do not show each one. Thus a press
  of two or more linked contacts needs a proof that it has one answer (S7.9). Without a proof there is no number, and the word is "ça dépend".
- The proof has three ways. First: with no bounce, a press with no friction that leaves no slip is the only answer. Second: the matrix of the contacts, with the friction
  at each corner of an octagon around each disc, is positive definite. The second way takes at most four contacts.
  "With no bounce" means that no contact of the shock has one, also a contact with no push in the answer that was found: another split can load it. Third, with no bounce (P0.530): the same matrix, with one way of the friction for each contact. This is the way of the answer that was found: against its slip, or its friction divided by the largest one when it sticks.
  Contacts of one rigid face that stick share their friction in proportion to their loads, when this changes no speed. Of 867 shocks of two contacts with two answers, none got this proof. 5,000 random shocks were solved from 40 starts
  each: no shock with a proof had a second answer.
- The cost of the proof: a rigid part with a bounce that lands on four corners while it slides has no number. Its load on each corner is not known. The same part has a number with no
  bounce, because each split of the loads gives the same speeds. When the part also turns on its face, the split changes the turn, and the runs do not settle (R-0709). On two feet, the largest friction with a proof is 1.36 at a height of 2 cm, and 0.07 at 20 cm (1.5 kg, 10 x 8 cm). Of 263 random
  machines with a number, 6 lost it.
- `GroundRun` compares the points of each shock, in their order, between its runs. It leaves out the shocks slower than 0.01 m/s, because slow bounces are never the same in two runs. When they differ, the two runs did not see the same motion, and their numbers do not count as settled.
- A shock of 1e-6 m/s or more at a contact with no known bounce has no number. A slower shock has no bounce and needs none. `BounceRuns` runs the two ends of the bounce, and the word is then at most "ça dépend" (6.7).

**Shock force.** Give a low and a high value: F = m g + sqrt((m g)² + k m v²), with m = 1 / Wnn. The low k comes from the bending of the parts behind the contact. The high limit is Hertz, a ball on a rigid floor: F⁵ = K² (1.25 m v²)³, with K = 4/3 E' sqrt(R) and E' = E / (1 - nu²). The weight is not counted there. The high end of the module is Hertz + 2.5 m g: the force is 2.5 m g + 2.5 E / d with the energy E of the shock and the depth d, and the weight only makes d larger. For the 1.5 kg of K36 the weight adds about 4 %, and at 0.02 m/s it adds much more. The module calculates the fifth root of a number a with Newton steps, x = (4 x + a / x⁴) / 5. They use only `+ - * /`, so the determinism gate accepts them. Start at the larger of a and 1. Stop when x does not become smaller. For 1.5 kg at 0.2 m/s: 31 N (k = 1e3 N/m), 260 N (1e6), 507 to 565 N (Hertz: R 6 mm; E 2360 with nu 0.37, and E 2910 with nu 0.43, S7.0). Give both ends to the strength check. Text: « Ça dépend de la souplesse de la patte. »

### 6.6 Shapes

**True round faces.** The engine gives the module the true spheres and cylinders of the finished body, not only the first step. The repository already has closed curved forms (`Design.Core/Queries/CurvedDistance.cs`). A wheel with an axle hole is round.
- Ball on the floor: one point.
- Rim on the floor: lowest point = centre + (width/2) a - r u, with u = n - (n.a) a made unit.
- A rim is flat when its whole circle is within 1e-5 m of the plane (S7.3; the text before said "axis parallel within 1e-6"). Then use the 64 fixed points of the
  true circle. When the axis is exactly parallel, u does not exist.
- When a rim lies flat: start with 3 points around the last load, the one opposite included. Then add the point with the largest entry speed, until none enters by
  more than the error of the pushes. If three near points share one load and the search finds no end, keep two points and go on.
- A rim on its edge that falls flat makes a landing: its other side comes to the plane. If this side is not seen, its shock hides in an ordinary piece.
- The 64 points put the tip of a round foot at most 0.017 degrees too low, never too high. A rim that wobbles fast near flat needs smaller steps, or there is no answer.
- The step knows the size and the middle of the load of a flat end, but not how it goes around the rim. When the friction can depend on this, `GroundRun` gives no
  number (`MotionFault.Twist`). This occurs when the end turns while it slides, when an end with a hole turns, and when a side force F and a twist T are near the
  limit: F + T / arm > friction x load, where arm is the smallest distance from the middle of the load to a rim. Below this limit, each load holds the part.
  All the contacts of one part on floors with one normal count together, with the smallest friction. When the part, or a part linked to it, also touches at another place,
  each friction gives no number: nobody knows which contact carries. So a machine with two flat round feet on two legs has a number only when it stands with no side force.
- Limit for a caller of one step (`GroundStep.Next`): a disc that wobbles almost flat can lose much energy in pieces with no landing. `GroundRun` then gives no number.

**Almost round STL.** If the faces near the contact turn by less than 15 degrees from one to the next, do not say "tient". Ask the three buttons of section 4. Reason: 64 flat sides stand still up to 2.81 degrees.

**Part against part: real faces, edges and corners.** Do not cut into convex pieces. Reasons: each round hole needs at least 64 pieces, and a joint between two pieces is a hidden side that can stop a corner that slides.
1. Join the tiles of one flat face into one face. Keep the true corners and the convex edges.
2. Corner on face: the corner is in the face within 1e-7 m. Each edge of the corner leaves with d.n >= -0.02. The upper points of a part with a tilt below about 1 degree then enter with their gap.
3. Edge on edge: the shortest line is inside both edges, more than 3e-7 m from their ends. The normal lies between the two faces of each edge.
4. A corner on the border of two faces, with equal depth within 1e-7 m, belongs to the face with the smallest closing speed. If the depths differ, keep only the smallest depth.
5. In one flat patch, keep only the corners of its outline.
6. Give two names: one for the pair of faces, one for the point. The pair remembers that it is closed. The point remembers its gap and its load.
7. Ball on a part: nearest points of the real faces.
8. Point on point with no normal: use the direction of the last positive gap.

Limits of the row S7.7. Each one gives no number and a reason, not a word:
- A round face that is not a whole cylinder, cone or ball: a part of a round, a ball with a cut, or an end that is not one
  whole circle (a cut end, a pin or a hole out of the middle, a shaft of two joined cylinders, a cone with no tip after a cut). The reason names the face.
- Two round faces near each other, or a round face near a border (`MotionFault.UnknownShape`). The reason names the face.
- A file with more than one piece. A file whose faces turn by less than 15 degrees asks the person (`MotionFault.LooksRound`).
- A part that starts more than 5e-6 m inside another part. The look measures the middle of each edge piece that is inside, so the deepest place can be two times
  deeper. In 24,400 random runs with a number, the largest depth was 2.75e-6 m.
- Two free parts (S7.8). A step can go at most 1e-5 m into a part before the correction. In 26,000 random pairs of real parts, the largest depth at the end of a
  step was 9.6e-6 m. Some runs have no number, because the solver found no answer or because an edge went in near the end of another edge: about 1 % of the
  pairs with free places, 2 % of the pairs with edges in one line, 5 % of the pairs with a corner over a corner, and 10 % of the piles of three aligned parts.
- The reason names the two parts when the shape is the reason, also when one part is in the other one. When the solver has no answer, the reason names no part.
- Two foils thinner than 0.024 mm can start in each other and keep a number: no place in them is deep enough for the look.
The side of a round hole keeps its flat faces: they are inside the true hole. A mesh with many tiles has no time limit now.

Rules 2, 4 and 6 come from faults that the prototype showed: a cube that vibrates at rest, a side that catches at 4 mm depth, a pair that opens when one point leaves.

Results: a cube slides over a hole of 30 mm, 113.340767 mm for 113.340767, also when it is turned by 30 degrees. Three turned cubes hold on a slope of 5 degrees. A ball of radius 14 mm falls through a hole of radius 15 mm. A ball of 16 mm stays, 10.616 mm high, as the formula for a hole with 64 flat sides says (K38).

A pin in a hole is a joint with a stated gap, not a contact.

### 6.7 Unknown friction and bounce

- Floor unknown: friction from 0 to 1.0. Reason for 1.0: the highest published value that was read for a robot foot is 0.97.
- A `supposed` value never gives "bon". The card gives the necessary friction. One tap « Mon sol accroche assez » records a value, not a yes: the sheet `surface-pair` of this floor gets `friction` with Low = the necessary friction that the card shows, rounded up to 0.01, state `typed` (`AddDataSheet`, `SetDataValue`). Then the word can be "bon", and the condition stays in the sentence. A later change that needs more friction gives "ça dépend" again.
- Run 7 values between the low and the high end, both ends included. Then halve 6 times around the place where the word changes. If a contact slips in one of the 7 runs, run the 6 middle values also. If the motor margin, the tilt or the slip changes between two neighbours by more than half of the remaining margin, halve there too. The sentence of the card gives the values that ran. Reason: the word can be bad only between two of the 7 values.
- **Shortcut with a proof.** If no contact slips in the whole run at the lowest friction, the same run is valid at each higher friction: the same forces fit in the larger cones. Then one run is enough. If one contact slips, do the sweep.
- The highest friction can be the worst. With 2 joints for each leg, the legs push against each other: peak torque 0.64 N.m at friction 0.1 and 1.70 N.m at friction 1.
- Unknown bounce: 0 to 0.9.
- Never tell the person to print a test.

### 6.8 No single answer

- Four feet on a hard floor: only the sum of the forces is known. Give each foot a range. For 1.5 kg: 0 to 7.36 N.
- When a small change of the start changes the word, do 60 runs. Generator: 48271 x seed modulo 2³¹ - 1. Save the seed. Changes: friction in its range, start place within 0.1 mm, start angle within 0.1 degree. Reason: about the accuracy of a printed foot. Reversible.
- 0 falls in 60 runs still permits 4.87 % (95 % limit). 20 runs permit 13.9 %.
- **The word after the 60 runs.** They start only when a small change of the start changes the word. So the word stays "ça dépend", also with 0 falls. The card shows the count and the 95 % limit. One fall or more: "ça dépend", with the start that falls. 60 falls: "refusé".

### 6.9 When the word is "bon"

All of these are true:
- each step is solved;
- the energy account closes;
- h and h/2 agree;
- the word is the same for all values of friction, bounce and shock order;
- the margin is more than 10 times the error;
- a friction with the state `published` is at least 1.2 times the necessary friction (`registry.md` 11.3). From 1.0 to 1.2: "ça dépend". A friction that is `typed` or `measured` for his floor needs no margin;
- the machine moves with no motor on the floor (ADR-0849, R-0711);
- the inputs are inside the tested range: mass ratio 100, friction 0 to 1.5, shock 4.43 m/s, 40 contact points. Each package updates this table.

The worst item gives the word. "Mesuré" needs a real object.

## 7. Walk

**Test robot.** 1.5 kg in total. Trunk 200 x 120 x 60 mm, 0.9 kg. Six legs of 0.1 kg. Hips at x -100, 0, 100 and y +-60, at 80 mm height. Yaw, lift and knee: 20, 50 and 80 mm. The foot is a ball of radius 6 mm. Feet at y +-120. A second version has 2 joints for each leg.

**Orders.** Three feet on the floor. 40 mm for each half cycle of 0.5 s. Forward: S (3u² - 2u³). Lift of 20 mm: 16 L u² (1 - u)².

**Closed values.** Necessary friction 6S / (T² g) = 0.0979. Stand margin 46.15 mm. The mass centre can be at most 22.17 mm too far forward.

**Results with leg mass and servos, 4 s, 320 mm asked:**

| Version | Friction | Distance | Path of slip of each foot, 4 steps |
|---|---|---|---|
| 3 joints | 0.5 | 320.82 mm | 1.6 to 2.4 mm |
| 3 joints | 0.09 | 321.11 mm | 2.3 to 3.3 mm |
| 3 joints | 0.07 | 319.74 mm | 6.6 to 7.0 mm |
| 3 joints | 0.05 | 315.29 mm | 17 to 23 mm |
| 2 joints | 0.5 | 316.84 mm | 15 to 43 mm |

Two lessons:
- A ball foot rolls while its leg turns. The orders move the centre of the ball, so the feet push against each other and slip a little. With a radius of 0 the slip falls from 2.4 to 0.17 mm. « Corriger » can propose orders that count the rolling.
- With 2 joints, a foot cannot stay in place while the body goes straight. At a reach of 60 mm the difference is 3.4 mm sideways.

A test robot can have 12 joints and feet like blades. Use its own corners. No special code for one robot.

**Refusé** when a belly part touches, when the mass leaves the support and it tips, or when a motor cannot follow and the robot falls. A distance that differs is "ça dépend" until the person accepts the gap.

## 8. Comparison with MuJoCo

Only in tests, on the PC. Licence Apache-2.0. Use the version and the folder of package C6. Commit the numbers.
Compare: slide distance, roll, time of a fall, walk distance, sum of the forces. Use the round cone, a high `impratio` and two steps.
Do not compare: a held block, a hole, a thin or fast part.
A difference of more than 5 % opens a question in the register. The closed formula decides.
Row S7.11 compares 16 motions of one free body, with a friction of 0.1 or less in a bounce. P0.530 adds a box that sticks on one corner, a box that lands flat with the friction 0.5 and a high box that rocks. With more friction, MuJoCo misses the closed formula of a ball (R-0706).

## 9. Limits that the person reads

Hard floor, flat pieces of floor, one friction for all directions, no brake on rolling, no soft foot, no air. A ball foot does not resist a turn on itself. The spin after an oblique bounce is not promised. A flat round end that turns while it slides gives no number (section 6.6). The load of a block is on its corners.

## 10. Stop rule

A level passes when: all its cases are inside the tolerance; each planted fault is caught; the older cases still pass; the complete machine is right. One false "bon" fails the level. Then one more session tries another method. Then use the smaller scope and do not start the next level.

| Level that fails | What stays |
|---|---|
| 3 | `CheckStance` by formula: slips if tan(slope) > friction, tips when the mass leaves the polygon |
| 4 | A walk with feet that land without speed. « Choc : pas vérifié » |
| 6 | The balance at each instant, the necessary friction, the range of foot forces. No promise on the walk |

## 11. Rules of the repository to change

The owner said yes to our own simulation (Q66) and to the use of the new charter (Q72). Do not ask again. The charter is changed in `main` (v0.623 and v0.624).
- Charter, only read it: `docs/CHARTER.md`, "The choices of today" (we write the simulation; external programs only as judges in tests). `docs/limits.md`: motion, shocks and balance are in "Opened since 2026-12-22"; fluids and molecules stay out; "The rules of construction" does not change.
- ADR-0207 items 1, 8 and 10; ADR-0157 item 3; ADR-0058 item 1: a new ADR amends them.
- `CLAUDE.md`: determinism rule 7: parallel runs are permitted, each run is serial, results are stored by run number, no sum depends on the order. Add a gate test.
- `DependencyDirectionGateTests.cs` and `BuiltAssemblyReferenceTests.cs`: add `Design.Mechanics`.
- `FieldSchema`, `docs/diagnostics.md`, `docs/roadmap.md`.

Use only + - x / and sqrt, and the own sine and cosine of the lane.

## 12. Choices for the next big stop

He can change each one later:
- the marks of the feet, and the words tient, glisse, bascule, en l'air;
- the slip is shown but does not refuse;
- the default floor is flat, below the lowest point, « Sol inconnu »;
- « Mon sol accroche assez » as one tap;
- 60 runs;
- the card starts docked at the bottom at 360 x 640.

## 13. Weak points

- Speed on the phone: not measured. The 2.3 s were for a script on this PC. S14 (TASK-1711) measured the program on this PC: the walk of 4 s at 1000 steps each second takes 2.3 s, the median of five runs. Above 10 s the run goes to the background.
- Part on part: 150 cubes thrown on a plate with a hole gave 145 at rest, 3 over the side, 2 not at rest after 1.2 s. The energy never grew by more than 6e-6 J. But one correction was 0.74 mm, and 18 solves stayed above the limit. S5b must bring the first below 1e-5 m, or answer "pas vérifié". The row S7.8 did it: 114 at rest, 36 over the side, correction 7.4e-6 m, gain 2.7e-6 J.
- A ball that settles on the rim of a hole made about 520 small shocks in 0.6 s. It is right but slow.
- 6 of 30,000 hard shocks stay unsolved: "pas vérifié".
- Within about 0.2 degrees of the limit of a round foot, the word is « à la limite ».
- Friction of PLA on wood or tiles, and bounce of printed parts: no published value found.
- Real throws of a cube: published simulators have a clear error on bounces. Do not promise the place of rest after a bounce.

## 14. Sources

Ideas only. No code is copied.
- Contact models in robotics, comparison: arXiv 2304.06372 (abstract opened again).
- ADMM with proximal terms for contacts: arXiv 2405.17020 (abstract opened again).
- Real throws compared with simulators: arXiv 2110.00541 (abstract opened again). The page gives no licence for the data.
- MuJoCo: `doc/overview.rst` and `LICENSE`, Apache-2.0 (opened again).
- PLA on PLA 0.12 to 0.38, PETG 0.13 to 0.21, static: DOI 10.1177/1464420720978997 (abstract opened again).
- PLA on smooth dry steel, 30 to 70 N: start of slip 0.20 to 0.30, slide 0.14 to 0.23 (`faits-a-confirmer` 3.1, row 17). For this condition only.
- Friction of robot feet, table I of arXiv 1706.08685: read by the draft, not read again.
- Spoked wheel and walker: closed formulas, calculated again.

# CASES
- Rules for all cases. g = 9.81 m/s². One agent writes the cases, another agent writes the code. Each tolerance has two limits: the error falls as expected at half step, and it is below 1/10 of the margin that decides. Each case names a planted fault that must fail.
- K1. Held block 0.1 kg, 40x40x20 mm, slope 10 degrees, friction 0.3, 10 s: moves 0. Tolerance 0.001 mm. Fault: smoothed friction (about 5.9 mm).
- K2. Block on a slope, friction 0.3, 1 s: 20 degrees 294.8511 mm; 16.8 degrees 9.00532 mm; 16.6 degrees 0. Limit 16.699 degrees. Test 8 directions of slope. Tolerance 0.001 mm. Faults: sine and cosine exchanged; square cone.
- K3. Block 40 wide, 200 high: tips at 11.310 degrees, would slip at 16.699 with friction 0.3. Tolerance 0.05 degrees. Fault: mass centre 5 mm too low.
- K4. Push on a block of 1 kg. At 50 mm height: slips above 2.943 N; 2.9 N gives 0; 3.0 N gives 2.5650 mm in 0.3 s. At 150 mm: tips above 1.308 N; 1.25 N stays, 1.40 N tips. Tolerance 0.5 %. Fault: push at the mass centre.
- K5. Ball, radius 20 mm, slope 15 degrees, 1 s. Friction 0.3: 906.7910 mm and 90.6791 rad/s. Friction 0.05: 1032.6141 mm and 59.2233 rad/s. It rolls without slip from friction 0.07656. Tolerance 0.01 mm. Faults: inertia of a hollow ball; wrong sign of the spin.
- K6. Wheel, radius 20, width 10, 0.5 s: 1 degree 14.2673 mm; 15 degrees 211.5846 mm. Same numbers for a wheel with an axle hole when its inertia is that of the full disc. Fault: 64 flat sides (0 mm and 194.70 mm).
- K7. Ball thrown flat at 1 m/s, friction 0.2: rolls after 0.145624 s at 0.714286 m/s; 377.94629 mm at 0.5 s. Tolerance 0.01 mm.
- K8. Ball foot of 6 mm, leg turns by 40 degrees: the contact moves 4.18879 mm. Tolerance 0.001 mm. Fault: contact point fixed to the foot.
- K9. Stacks. Ten blocks of 0.1 kg: 9.81 N at the bottom to 0.981 N at the top. 10 kg on 0.1 kg: 99.081 and 98.1 N. 10 kg on three blocks of 0.01 kg: 98.3943, 98.2962, 98.1981, 98.1 N. 10 kg on 0.1 kg at 10 degrees: 97.57574 N. Tolerance 0.1 % and 0.001 mm. Faults: stop after 10 iterations; contact by contact, 1,000 passes.
- K10. Round foot, radius 20, height 160, friction 0.6: tips at 14.0362 degrees. Tolerance 0.2 degrees, and never more than 0.01 degrees above. Fault: 8 fixed points (13.006 degrees).
- K11. Plate that moves on a circle of radius 25.3303 mm at 2 turns each second (acceleration 4 m/s2), friction 0.2: the block slips on the plate at 0.2773883 m/s, on a circle of radius 22.0739 mm relative to the plate. Its speed over the floor is 0.156131 m/s. Tolerance 0.5 %. Error ratio at half step 1.8 to 2.2. Fault: square cone (0.193 to 0.223 m/s).
- K12. Four feet, 1.5 kg: the sum is 14.715 N; the card shows 0 to 7.36 N for each foot. Fault: one exact value for each foot.
- K13. Fall from 1 m: 0.451524 s and 4.429447 m/s. Fault: only the end speed moves the part (4.4 mm error).
- K14. Bounce 0.8 from 1 m: fifth contact at 2.584160 s, rest at 4.063713 s, each height x 0.64. Tolerance 0.01 ms and 0.02 s.
- K15. Block that rocks from edge to edge: first contact at 0.1552250 s, speed ratio 0.942308. Tolerance 0.1 ms and 0.005. Fault: corner glued to the floor.
- K16. Wheel with 8 spokes of 1 m, 1 kg, inertia 0.25, g 9.8, slope 0.08 rad, start 1.2 rad/s: 1.185961, 1.177652, 1.172753, 1.169872, 1.168179, final 1.165776. Tolerance 0.15 %. Inertia 0.02: final 1.101945; it needs at least 0.965314 rad/s at the start (0.95 stops, 1.0 rolls). Fault: no memory of the closed contacts.
- K17. Same wheel, all mass at the hub: smallest start 0.974920 rad/s, by formula only. The solver refuses a body with no inertia, with a reason.
- K18. Two-leg walker, slope 0.009: angle 0.2003109 rad, step time 3.8824638, speed -0.1998325, largest factor 0.5890. The factor is 0.9809 at slope 0.0150 and 1.0246 at 0.0152. Tolerance 1e-6. No motor.
- K19. 30,000 random shocks: the energy never grows. Tolerance 1e-9 of the start energy. At most 10 are not solved, and each one says so. Fault: one bounce factor for each contact (energy grows in 4,338).
- K20. Same 30,000 shocks: after the shock, no contact closes faster than 1e-7 m/s. Fault: no third solve (6,317 contacts groups still close, worst 7.9 m/s).
- K21. Flat box 40x20 at 1 m/s, bounce 0.5: 0.5 m/s with no turn when the two corners act together; 0.375 m/s with +6.27 or -6.27 rad/s one after the other. The word is 'ça dépend' if this decides.
- K22. Block of 1.2 mm at 4.4294 m/s against a wall of 1 mm, 1,000 start places: stops 1,000 times. Fault: test only at the end of a step.
- K23. 300 throws of a cube: chi-square of the six sides below 15.09 (99 % limit, 5 degrees of freedom). All at rest. Energy gain below 1e-6 J.
- K24. Statistics: 0 of 60 gives 4.87 %; 0 of 20 gives 13.91 %; 0 of 100 gives 2.95 %; 97 of 100 gives 91.5 to 99.0 %. Formulas: 0 of n is 1 - 0.05^(1/n), where the n-th root comes from Newton steps on x^n = 0.05 with `+ - * /` only (the gate forbids `Pow`); each other count is Wilson with z = 1.959964. Fault: 60 runs with no fall give 'bon'.
- K25. Robot on three feet, 1.5 kg: 3.67875, 7.35750 and 3.67875 N; margin 46.1538 mm. Lever of 60 mm: 0.44145 N.m. The limit for bon is 0.44130 (0.9 x 0.49033, DAT-103): 'ça dépend'. Lever of 55 mm: 0.40466, 'bon'. Fault: 0.49 as the limit of bon.
- K26. Walk, legs with no mass, point feet: 320 mm in 4 s, necessary friction 0.0978593. Tolerance 0.05 mm and 1 %.
- K27. Walk with leg mass 0.1 kg, ball feet, 3 joints, friction 0.5: 320.8 mm, tolerance 0.5 mm; no fall; path of slip below 3 mm for each foot. The three steps 2, 1 and 0.5 ms gave 320.98, 320.82 and 320.79. Fault: ball foot replaced by a point (slip almost 0).
- K28. Same with 2 joints for each leg: 316.8 mm, tolerance 0.5 mm; path of slip 15 to 43 mm. The card shows the slip and the word 'ça dépend' until the gap is accepted.
- K29. Slippery floor, 3 joints with leg mass: 0.09 gives 321.1; 0.07 gives 319.7; 0.06 gives 317.7; 0.05 gives 315.3 mm. Calculate again at 0.5 and 0.25 ms before you freeze these numbers.
- K30. High friction, 2 joints: the peak torque is more than 2 times higher at friction 1 than at 0.1 (prototype: 1.70 and 0.64 N.m). Fault: only the low friction is tested.
- K31. Mass centre too far forward: limit 22.171 mm. At 22.0 the word is 'ça dépend, à la limite'. At 26 it is 'refusé'. Fault: acceleration not counted (30 mm).
- K32. Motor inside the step, 1.91 N.m and 312.5 degrees per second, inertia 1e-4: at half command, 2.72708 rad/s after 20 steps. Fault: explicit motor line (grows without limit).
- K33. Weak motor, 0.15 N.m: the walk uses 100 % of the command, the robot tilts by about 3.7 degrees. The word is never 'bon'.
- K34. Motors off. Joint friction 0.3 N.m: after 10 s the robot moves less than 0.001 mm. Joint friction 0.05 N.m: it goes down in less than 1 s. Fault: joint friction as a smoothed curve (creep).
- K35. Leg with 2 joints: reach 80 mm and 40 degrees gives 4.825 mm sideways and 54.723 mm forward. Reach 60 mm and step 40 mm: 38.94 degrees and 3.431 mm sideways.
- K36. Shock force, 1.5 kg at 0.2 m/s: 31.3, 43.3, 93.6 and 260.1 N for k = 1e3, 1e4 with the weight, 1e5 and 1e6 N/m as the table of the task states; Hertz 507 to 565 N, with the formula of 6.5. Its inputs: ball foot R 6 mm, E 2360 MPa with nu 0.37 and E 2910 MPa with nu 0.43, weight not counted. S7.0 took them from a source and calculated the two values again. The writer of the case calculates each value again from F = mg + sqrt((mg)² + k m v²) and from the Hertz formula. Fault: weight not counted.
- K37. Plate 200x200x10 with a hole of 30 mm, slope 20 degrees, friction 0.3, cube of 40 mm slides over the hole during 0.62 s: 113.340767 mm, also when the cube is turned by 30 degrees. No shock. Tolerance 0.001 mm. Fault: cut into convex pieces with the smallest-depth rule.
- K38. Ball on the same hole: radius 10 and 14 mm fall through; radius 16 mm stays with its centre at 10.616 mm above the middle plane of the plate: the hole of the engine has 64 flat sides (`HoleCommandHandler.cs`), and the app answers for the body that exists. A true circle gives 10.568 mm. Tolerance 0.001 mm. Fault: hole closed by its outer shape.
- K39. Plate with 5 holes: the answer exists and is not 'pas vérifié'. Fault: limit on the number of pieces.
- K40. Three cubes of 0.1 kg, shifted and turned by 0, 30 and -20 degrees, on a slope of 5 degrees: 0 mm in 1 s; normal forces 2.93180, 1.95453 and 0.97727 N.
- K41. 150 cubes thrown on the plate with a hole: energy gain below 1e-5 J, correction below 1e-5 m, all at rest or over the side. The prototype did not pass the second limit in each throw. The app does (S7.8).
- K23, K24, K48. `RepeatedRuns` does the 60 runs and `ParallelRuns` uses more than one thread (S7.10, ADR-0811). A run with no answer has its number in the answer. It counts as a possible fall at the high end of the risk, and as a good run at the low end.
- K42. Cylinder that stands on its flat end: no division by zero; it stands; it tips at the angle of K10.
- K43. STL of a wheel with 64 sides on a slope of 1 degree: 'pas vérifié, ta pièce semble ronde', never 'tient'. After « C'est une roue »: the numbers of K6.
- K44. Lid of box 1 (18.71 g, two side arms, overlap 0.495 to 1.055 mm, faces at 45 degrees), rempli à fond, box lying flat. The box stops suddenly and nothing is in front of the lid. Formulas: objects.md 3.3, item 10. Below 0.0552 m/s the lid stays, shown 0.05 (one arm alone, margin of 1.2 on the work; without it 0.0604). Above 1.128 m/s it opens. Between: 'ça dépend'. Work of the catch: 0.1233 to 11.90 mJ. Filling not known: work from 0.0467 mJ, 0.0339 m/s, shown 0.03. With the opening down: 0.0188 m/s, shown 0.01; filling not known: no speed is sure. The low limit uses a bounce of 0.9. Planted error: overlap 0.615 and two arms give 0.0969, a false bon.
- K45. Same box falls flat on its front from 1 m: the floor is in front of the lid, so the lid does not open. Fault: 'refusé' because the shock is stronger than the catch.
- K46. Unknown floor: the word is 'ça dépend' with the necessary friction, never 'bon'. After « Mon sol accroche assez »: 'bon' with the condition in the sentence. After the tap at 0.10, change the walk so that it needs 0.15: 'ça dépend' again. Fault: the tap stored as yes or no.
- K47. Shortcut: a run at the lowest friction with no slip gives the same bytes at friction 0.3, 0.6 and 1.0. Fault: shortcut used when one foot slips.
- K48. One run in 1, 4 and 40 slices, with 1 and 8 workers: same bytes.
- K49 does not exist any more. The line « Air » and its cases belong to S3.11 (`autres-fabrications-et-air`).
- K50. Real throws of a cube (arXiv 2110.00541): a comparison only, not a gate, and only if a licence permits the data.
- K51. Complete machine for each level: one good version and six faults: foot 2 mm too short, mass too far forward, friction 0.05, half motor, wrong order of the legs, belly 5 mm too low. Another agent changes the numbers after the freeze of the code. One 'bon' on a fault fails the level.

# PACKAGES
1. Rules for all packages. One session and one branch for each package. First, another agent writes the cases of the package as a task. Then the code. Then a third agent reviews. S1 to S9 change nothing in `Design.Contracts`. Each package updates the table of the tested range (section 6.9). Each package runs all older cases.
2. S0. ADR of the method, and the cases as data. Needs C0, C1 and W0a. Files: one ADR, the case files in `Design.Tests/Mechanics/Cases/Ground/`, and the console program `eng/long-cases/`. Done when each case has a source or a formula, and a second script gives the same numbers.
   The pipeline runs a part of each long case, at most 5 s for one package: 500 shocks (K19), 20 starts (K22), 10 throws (K23, K41), one walk of 1 s (K27). `eng/long-cases` runs all of it on the PC, before the merge of the package and at each stop. The package commits the numbers, the time and the commit.
3. S1. Contact solver with three kinds of rows, scale, loop, Newton finish and error. Needs S0. Cases K9, K19 (only the count of solved shocks). Done when at most 10 of 30,000 are unsolved and each one says so.
4. S2. Step with contact in joint coordinates, free base, drift correction, h against h/2, servo row, dry friction row. Needs S1, C3 and C4. Cases K1, K2, K7, K11, K32, K34.
5. S3. Floor shapes: corners, true ball, rim, flat end, points on demand. Needs S2. Cases K5, K6, K8, K10, K42.
6. S4. Stand check, necessary friction, friction sweep, shortcut, words. Needs S3. Cases K3, K4, K12, K25, K46, K47, and K51 for level 3a. First gate: if it fails, use the smaller scope of section 10.
7. S5a. Real faces, edges and corners of a part; names of pairs and points; ball on a part; almost round STL. Needs S3. Cases K37 to K40, K43.
8. S5b. Gap between two parts with a box tree and the safe advance of section 6.4. Needs S5a. Cases K22 and K41, and K51 for level 3b. If the correction limit fails for a throw, this throw answers 'pas vérifié'.
9. S6. Search of the instant, limits of events and gap tests. Needs S3; S5b uses it. If S5b comes first, S6 gives only the floor part. Do S6 before S5b. Case K13. K22 needs a part on a part: it belongs to S5b.
10. S7. Shock law in four steps, shock orders, range of the shock force. Needs S6. Cases K14 to K21, K36, K44, K45, and K51 for level 4.
11. S8. Repeated runs: generator, seed, limits, slices, workers. Needs S7. Cases K23, K24, K48.
12. S9. Comparison with MuJoCo on the PC. Needs S7 and C6 (same version and folder). Files: `eng/mujoco-judge/` (the program of S2.7), `eng/judges/cases/ground/`. Commit the numbers and the version. No new download.
13. S10a. Commands and records: floor, contact shape, surface pair, codes. The unit kinds come from B2.1. Needs S4. Files: `Design.Contracts`, `FieldSchema`, `Design.Core/Commands/`, `HandlerCatalog.cs`, `docs/diagnostics.md`, one ADR. Done when old files give the same bytes.
14. S10b. Query `CheckStance`, and the ground added to `CheckMotion` (runner of B2.2), true round faces from the engine, « Garder l'essai ». Needs S10a, S5b, S8 and C8. Case K48.
15. S11. Window: Programmer > Scène > Sol, marks of the feet, card, all texts of section 4. Needs S10b and C9. Images at the four sizes of `registry.md` 13: 1440x900, 384x823, 384 on its side, 360x640. The card never hides the part that it names. G1 to G3 are then usable.
16. S12. Test robot and walk, 3 and 2 joints. Files: `Design.Tests/Mechanics/Ground/WalkRobot.cs`, `WalkTests.cs`, `ScenarioHarness.cs`, never the folder of the cases. Needs S7 and the orders of C7. Cases K26 to K31, K33, K35, and K51 for level 6. New criteria in the scenario harness: Walks, FootSlipBelow, NoBellyTouch, TiltBelow.
17. S13. Walk in the window: distance, slip, tilt, motor margin, « Accepter cet écart », « Corriger », 60 runs, two kept runs. Needs S11 and S12.
18. S14. Speed on the PC. The emulator only proves that the run ends. Needs S13. One hash of a run inside a unit test, on the three systems of the pipeline. The probe and the real phone wait for S15 (row S7.17). Report the median of five runs. Above 10 s the run goes to the background.
19. S15. The robot of the owner, and the third big stop. Needs S14. Here the probe changes one time (`CrossPlatformProbe`): one hash on four systems, the fourth on the real phone, with the speed there. The test skips when his files are absent. He makes the robot walk on a normal floor, then on a slippery floor, and says why the result changes. One false 'bon' fails the stop.
20. Order: S0, S1, S2, S3, S4, S10a, S6, S5a, S5b, S7, S8, S9, S10b, S11, S12, S13, S14, S15. S9 does not block S10b. If S5b fails, S7 and S12 continue on the floor only, and part on part stays 'pas vérifié'.

# RULES TO CHANGE
- Read at HEAD d617d28f (v0.622). If row S1.1 already changed a decision for the linked parts, only check it. The charter needs no change any more. His answer 66 of 2026-12-23 (we write our own simulation) is the reason to cite.
- `docs/CHARTER.md`, "The choices of today", done: the design engine computes the geometry; the separate module Design.Mechanics computes force, time, contact and shock, outside the log. An external program only checks our tests on the PC.
- `docs/limits.md`, "Opened since 2026-12-22", done: simulation in the engine, balance of a pose, torque at a joint. "Refused, unless the owner opens it again": the closed loop.
- Our own solver is small, in Design.Mechanics, with the case ladder and the stop rule. Fluid dynamics and molecular dynamics stay out (`docs/limits.md`).
- `docs/limits.md`, "The rules of construction", does not change: the result stays outside the log, and a contact shape is an explicit record or comes from the steps of the body.
- docs/adr/0207-the-geometry-of-a-motion-in-the-engine-and-its-physics-outside.md:43-52 (item 1), :70-72 (item 8, MuJoCo first), :75 (item 10, static balance): superseded by the new ADR. Item 8 keeps its words on download: approval of the owner, pinned version, checksum.
- docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md:61-63 (item 3, 'No solver is in the engine'): add that it is about the placement of parts from joints and not about Design.Mechanics.
- docs/adr/0058-the-engine-reads-the-owned-kernel.md:43 ('No other project of the engine does'): amended one time, by P0.280. This lane adds only Design.Mechanics to the list of the gate. Design.Core gives it plain numbers.
- CLAUDE.md, section "Determinism rules": add rule 7: runs may go in parallel, but each run is serial, results are stored by run number, and no sum depends on the order of the workers. Add a gate test in the same change.
- Design.Tests/Governance/DeterminismCallGateTests.cs:41-42 (LogPathProjects): add Design.Mechanics.
- Design.Tests/Governance/DependencyDirectionGateTests.cs:1205-1207 (no package), :1216-1219 (the exact list of Design.Core), :1259 (list): add Design.Mechanics. It references only Design.Values, and no package. It gets its own rule: one permitted reference.
- Design.Tests/Governance/BuiltAssemblyReferenceTests.cs:45 and :53, Design.Tests/Hosting/DocumentWriteGateTests.cs:44, eng/android/check-platforms.js:20-27: add Design.Mechanics.
- Design.Contracts/Schema/FieldSchema.cs:20-60 (UnitKinds): B2.1 adds all unit kinds one time, also ratio, time, speed, force and torque. This lane adds none.
- docs/diagnostics.md: register the new codes in the same change. docs/roadmap.md:1196-1197 (rows P22a and P22b), :1429 (K29) and :1496: say that the export serves the comparison tests (P0.272 adds the rows).

# CHOICES
- Marques sous les pieds : rond plein, flèche avec la distance, rond vide. Recommandé, car la forme se lit aussi sans la couleur.
- Glissade d’un pied : montrée, mais pas refusée tant qu’il n’a pas fixé de limite. Recommandé, car une patte à deux articulations glisse presque toujours un peu.
- Sol au départ : sous le point le plus bas de la machine, à plat, surface « Sol inconnu ». Recommandé, car il voit une réponse sans remplir de champ.
- Nombre d’essais quand le hasard compte : 60. Recommandé, car zéro chute sur 60 garantit moins de 5 % de risque, à 95 % de confiance ; 20 essais ne garantissent que 14 %.
- Mots : « tient », « glisse », « bascule », « en l’air », « à la limite ». Recommandé, car ils se comprennent sans explication.
- Robot d’essai de l’app : trois articulations par patte, avec une version à deux articulations à côté pour montrer la différence.
- Carte de réponse sur un très petit écran (360 x 640) : rangée en bas dès le départ. Sur les autres écrans, elle s’ouvre près de la pièce.

# SOURCES
- All prototype numbers in this answer: JavaScript scripts in planning folder work/ground/ (lib.js, sim.js, t_*.js), Node v22.11.0, Intel i7-14700K. Calculated.
- Comparison of contact models: four-sided cone loses the same friction in each direction; the convex relaxation makes a cube slide at a height proportional to the step; contact-by-contact methods stall before high accuracy on complex cases. https://arxiv.org/pdf/2304.06372. Read (text of the PDF, sections IV and V in part).
- Proximal ADMM with the De Saxcé correction for hard and soft contacts. https://arxiv.org/pdf/2405.17020. Extract (searched text of the PDF; the update steps in my sheet are my own derivation, tested in the prototype).
- Comparison of many solvers for contact with friction: Gauss-Seidel is robust at low accuracy and slow at 1e-8; proximal solvers are best for rigid stacks at 1e-8. https://tripop.inrialpes.fr/people/acary/publications/Acary_Bremond_Huber.pdf. Read (general conclusions), extract (the rest).
- Contact-by-contact method with exact cone (Hwangbo). https://research-collection.ethz.ch/bitstream/handle/20.500.11850/335381/contact-iteration-method%284%29.pdf?sequence=1. Search result only.
- MuJoCo: 'gradual contact slip cannot be avoided'; meshes collide with their convex hull. https://raw.githubusercontent.com/google-deepmind/mujoco/main/doc/overview.rst. Extract.
- MuJoCo: elliptic cones, large impratio and the NoSlip solver against slip. https://mujoco.readthedocs.io/en/stable/modeling.html. Extract (first half of the page only).
- MuJoCo licence Apache-2.0. https://raw.githubusercontent.com/google-deepmind/mujoco/main/LICENSE. Extract.
- Newton's law of restitution with friction can increase the energy (Kane's double pendulum), and a Poisson law can too with more than one frictional contact (Glocker, part I and II). https://doc.rero.ch/record/319413 and https://doc.rero.ch/record/325312/files/11044_2013_Article_9387.pdf. Search result only (the first page answered 503).
- Shocks at almost the same time have a set of possible results. https://arxiv.org/abs/2103.15714v2. Extract (abstract).
- Friction of one robot foot: ceramic 0.97 (0.05), marble 0.83 (0.15), carpet 0.82 (0.02), rock 0.80 (0.08), asphalt 0.74 (0.12), grass 0.53 (0.10). https://arxiv.org/pdf/1706.08685, table I. Read (table in the PDF text; the material of the foot is not stated where I read). Wood 0.88 (0.12): search result only.
- PLA on PLA static friction 0.12 to 0.38, PETG 0.13 to 0.21. https://api.crossref.org/works/10.1177/1464420720978997. From the earlier notes of the plan, not opened again.
- Bounce of plastic balls: a survey exists (acetate, nylon, delrin), but no value for printed PLA or TPU was found. https://arxiv.org/pdf/1204.0001. Extract (searched text).
- Real cube tosses, 13.5 to 25.1 % error of tuned programs. arXiv 2110.00541. From r12.txt/r13.txt, not opened again.
- Weak points of other programs (creep, filled holes, thin boxes, peg in hole, silent reset). planning file r12.txt and r13.txt. Read.
- Servo numbers (stall 1.91 N.m, nominal 0.49 N.m, 312.5 deg/s). Same folder, plan.md. Read in the plan, source not opened again.
- Convex cells can come from the tree of planes: Design.Kernel/Bsp.cs. Read. That no function gives cells today: read.
- Gap-limited steps and the limit of 4096 samples: docs/adr/0195-the-travel-of-a-pivot.md:23, :60, :80. Read in part.
- Split query form: Design.Core/Queries/ISplitQueryHandler.cs:12-15. Read.
- Unit kinds: Design.Contracts/Schema/FieldSchema.cs:20-60 of the same repository. Read. Criteria records: Design.Tests/Scenarios/ScenarioHarness.cs:28-83. Read.
- Charter, ADR and gate lines in 'rules': read with line numbers at HEAD d617d28f, clean tree.

# VERIFIED BY THE CHECKER
- Draft prototype run again: the numbers of K1 to K11, K13 to K19, K21 to K26 and K32 came out as the draft says.
- New prototype in joint coordinates (free base, 18 joints, leg mass, servos, joint friction): walk 320.98, 320.82 and 320.79 mm at 2, 1 and 0.5 ms; no fall. Friction from 1 down to 0.06, 3 joints: 320.78 to 317.67 mm. 2 joints: 316.4 to 319.2 mm.
- Cause of the small slip with 3 joints: the ball foot rolls. Radius 6, 3 and 0 mm gave slips of about 2.4, 1.1 and 0.17 mm; at radius 0 it halves with the step.
- Peak motor torque with 2 joints: 0.643 N.m at friction 0.1, 1.700 N.m at friction 1.
- Motors off: joint friction 0.3 N.m holds 10 s with a move of about 1e-9 mm; 0.05 N.m goes down in 0.43 s.
- Newton finish: 6 unsolved of 30,000 in place of 81; mean 15.7 iterations in place of 197; walk 2.3 s in place of 5.3 s (Node.js, this PC).
- Shock law: 6,317 of 29,994 solved shocks left a closing contact without the third solve, 0 with it; the energy grew in none.
- Real-face contact: slide over a hole 113.340767 mm (formula 113.340767), turned cube the same; stack of three turned cubes holds; balls of 10 and 14 mm fall through, 16 mm stays at 10.616 mm. 150 throws: 145 at rest, 3 over the side, 2 not at rest after 1.2 s, energy gain at most 6.1e-6 J, largest correction 0.74 mm, 18 steps not solved.
- Convex pieces: at least 64 for each round hole (geometric proof). The false catch at a joint of two pieces was shown for one corner with the smallest-depth rule.
- Lid of box 1, rempli à fond, box lying flat: 0.0552 and 1.128 m/s, work 0.1233 and 11.90 mJ, from objects.md section 3. A calculation by formula, not by the contact program.
- Spoked wheel: final 1.1657763 rad/s; inertia 0.02 gives 1.1019450 and smallest start 0.965314.
- Repository at d617d28f, read only: charter lines, ADR-0207, ADR-0157, ADR-0058, ADR-0195, ADR-0175, ADR-0221, the gate tests, `FieldSchema.cs`, `CurvedDistance.cs`, and `SetGround` in the proposal of 2026-12-05, line 92.
- Web pages opened again: arXiv 2304.06372, 2405.17020 and 2110.00541 (abstracts), MuJoCo overview.rst and LICENSE (Apache-2.0), crossref record of the PLA and PETG study (0.12 to 0.38 and 0.13 to 0.21).
- NOT verified: table I of arXiv 1706.08685 (the file did not open as text; the values come from the draft); the error range 13.5 to 25.1 % of the real throws (not on the abstract page); the 5.9 mm creep of the smoothed floor (from the research page, not run again); the k values of K36 for 43.3 and 93.6 N (the case tells the writer to calculate them again); speed in C# and on the phone; the slices of a run and the shortcut of K47 (the shortcut has a proof by reasoning, no run).