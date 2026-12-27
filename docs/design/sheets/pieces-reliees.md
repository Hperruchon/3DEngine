# Own motion calculation, levels 1 and 2, and the leg in the air

Machine steps 3, 5 and 6. This document uses Simplified Technical English. The texts of the app are in French, in the language file (package W5).

Status: planning. No engine code exists. Each technical point is a decision of the session, has a reason, and can be changed, unless the text says that the owner chose it.

A trial program in Node.js proves the method. It is not engine code. Write the C# code from this sheet. Its planning folder is `work/motion`, not part of the repository. A second program, written apart, checks it in `work/motion2`. The folder is temporary, so this sheet holds each formula and each number.

The list of cases (1 to 50) and the list of packages (M1 to M21, then D0) belong to this sheet.

## 1. What the person gets

**Step 3 of the machines, one axis (milestone 13).** He touches a joint and adds a motor or a spring. He pulls the part to the wanted place, or types it. He presses Jouer. The solid part shows the calculated motion. The transparent part shows the wanted motion. A card gives one word, one sentence and one curve.

**Step 5, his own machine (milestone 13, FIRST BIG STOP).** He adds a gear, a belt, a screw, a stop, friction. Several parts move in a tree of joints. The card names the worst motor. Corriger gives at most three proposals, only when he asks.

**Step 6, a leg, then a robot that is held (milestone 14).** Several motors follow one list of orders. The card lists the worst motor first. The text always says « Tenu par son socle, sans toucher le sol ». Never write "robot en l'air".

Not in this topic: the ground, shocks, the strength of parts, the real controller of a motor.

## 2. The whole tool

The objects of the examples only show gaps. No function may work for one object only.

| Part | Content |
|---|---|
| A, level 1 | mass, centre, inertia; weight in a chosen direction; one motor (real sheet, typed, not chosen); one spring (turn or length); damper; dry friction that holds and slides; stops; list of orders; low and high values; card; stored result |
| B, level 2 | tree of fixed, pivot and slider joints; gear, belt and screw with two efficiencies; spring between two points; pushes and loads; several motors; forces in each joint for the strength topic |
| C | leg, held robot, group of low and high runs, comparison of two tests |
| D, place kept | propeller, drag, free body, play in the motion, heat, electric delay, closed loops |

The person can do each action by hand. The assistant writes the same records with the same commands, and never blocks him.

## 3. The calculation

### 3.1 The module

Create the project `Design.Mechanics`. It references only `Design.Values`, and no package (`registry.md` 2): in `DependencyDirectionGateTests.cs` it gets its own rule, one permitted reference. `Design.Core` references it. It takes numbers and gives numbers, in kg, m, s, N and rad. It uses `+ - * /`, `sqrt` and comparisons only. So each platform gives the same bits, and another program can use the module.

The reader in `Design.Core/Mechanics` converts mm to m and degrees to radians. One degree is the constant 0.017453292519943295.

### 3.2 The unknowns

One number for each free joint: an angle in rad with its full turns, or a length in m. Reason: a joint cannot come apart by a calculation error, and a leg has 2 numbers and not 12.

- A fixed joint adds no unknown, and its two bodies move as one. They stay two bodies in the tree, so the force in the joint is known (S2.3).
- Pivot: `R = R_parent * R0 * Turn(axis, q)`. Slider: `p = p_parent + R_parent * r + axis * q`.
- The axis is the normal of the connector of the parent. Use the sign, the frames and the half turn of `Flip` in `JointTree.cs`.
- Each joint is a list of 0, 1 or 6 motion columns. The 6 columns are the place kept for a free body.
- The held body is the root. If it is not the root in the project, turn the chain around: same joint number, opposite axis, inverse frames. The displayed value keeps the sign of the project.

**What is joined.**

| Case | What the app does |
|---|---|
| Pivot or slider with no motor | free, moved by weight and other parts |
| Planar joint | holds the body where it is. If `GetFreeMotions` still shows a free motion, list « peut encore glisser sur sa face, compté comme fixé », word at most ça dépend, one touch « Fixer ici » |
| Later planar parent that holds | no effect. If it fails: pas vérifié |
| Loose joint on a moving part | pas vérifié « Cette liaison est desserrée » |
| Body with no joint that never touches a moving part | stands still, listed |
| Body with no joint that touches a moving part | pas vérifié « Attache Charge au bras », with the names |
| Body with role context or excluded | not in the mass; context stays in the contact check |
| No held body | no calculation, « Rien ne tient la machine. Choisis la pièce tenue. » |

### 3.3 Own sine and cosine

- `k = floor(t * 2/pi + 0.5)`, then `r = t - k*H - k*L`.
- H = 1.57079632673412561417 (first 33 bits of pi/2). L = 6.07710050650619224932e-11.
- Taylor series: sine to r^17, cosine to r^18, on -pi/4 to pi/4. Then use k modulo 4.
- Refuse |k| of 2^20 or more.

Measured: largest error 9.0e-17 on 60,000 values for |t| up to 20. Name it `SineCosine`. The gate `DeterminismCallGateTests` forbids the names Sin, Cos and SinCos.

### 3.4 Mass, centre and inertia

For each triangle a, b, c with `w = a . (b x c)` and `s = a + b + c`:

- `V = sum(w) / 6`
- `centre = sum(w * s) / (24 V)`
- `Q = sum(w / 120 * (a aT + b bT + c cT + s sT))`
- `Qc = Q - V * centre centreT`
- `I = density * (trace(Qc) * 1 - Qc)`

**Where the sum is.** The exact sum of volume, centre and six second moments is in `Design.Core` (`Design.Core/Queries/ShapeMoments.cs`, new, beside `GetMassPropertiesQueryHandler.Of`). It uses `Rational` of `Design.Kernel` and rounds one time at the end. `Design.Mechanics` cannot reference the kernel: it receives plain numbers, turns them, moves them to another centre and adds them.

A round solid uses its facets for the inertia. A closed STL uses the exact solid of the pair check. An open STL has no mass: pas vérifié.

**Which mass.** The first that exists: weighed mass, mass of the slicer, density times volume. A weighed mass scales the inertia. A printed part with no weight runs with full mass as high value, and filling times full mass as low value. If the filling is unknown, the low value is 0. With no material: pas vérifié « matière inconnue ». Never 0 g in silence.

### 3.5 Needed effort

From a wanted motion, calculate the effort of each joint, from the tips to the root (recursive Newton-Euler). The base accelerates at minus g, so the weight enters one time. Add `J * a` for the rotor of each motor. `J = N^2 * J_rotor`, where N is the ratio. The turning effect of a spinning rotor on its support is not counted, and the list says so. The friction in motion is against the speed. At the speed 0 with an acceleration, a motion starts or ends, so the friction makes the effort larger. A joint that stands still gets no help from its friction.

This part alone gives "a motor of at least X N.m at Y turns a minute". It is the smaller scope if the rest fails.

### 3.6 From effort to motion

Mass matrix M from the composite bodies, then the factor L D LT. Reason: dry friction ties the joints, so the matrix is needed. It is fast enough below about 30 joints.

The module gives the factor and the motion columns of any point. The ground topic needs them for `J A^-1 JT`. Do not hide them.

### 3.7 The time step

Middle rule, order 2. With q and v at the start, u at the end, and h the step:

1. `qm = q + h/2 * w`. Pass 1 uses `w = v`. Pass 2 uses `w = (v + u) / 2`.
2. b = needed effort at (qm, w) with zero acceleration, minus the complete outside efforts at (qm, w). The efforts of the springs and the dampers are in it.
3. `A = M + J + h/2 * D + h^2/4 * K`, with dampers D and springs K.
4. `r = (M + J) * v + (h/2 * D + h^2/4 * K) * w1 - h * b`. w1 is the end speed u of the last pass, and v in pass 1. D and K come from the force records (ADR-0801 item 8) and from the springs of the joints.
5. Solve `A * u = r + P(u)`. P holds the bounded pushes: motor, friction, stop.
6. `q = q + h * (v + u) / 2`.

S1.1 corrected the lines 2 and 4: a force record is complete, so the old line 4 counted a spring two times. Recalculated with one free number: `MOT-02` gives 9.999873 mm and `MOT-32` gives 16.8541 m/s in 256 steps.

Reason: a free fall is exact, a spring keeps its energy, and a stiff spring does not explode. The error becomes 4 times smaller when h is halved.

### 3.8 Friction, motor and stop

- **Friction in motion:** a constant effort against the speed. When the speed changes sign, cut the step at that instant.
- **Friction at rest:** the joint stays at exactly 0 while the effort is not above the hold value. Then it uses the slide value. The efforts just after a cut say if a joint starts, so an order that jumps there counts at once. The step is also cut when the effort on a joint at rest passes its hold value. That instant has an error of about 1e-6 of the part, because the effort is read just before the end of the part (S2.5).
- **Motor on a line:** effort at most `stall - (stall / no-load speed) * speed` when it pushes in its direction of motion, and at most the stall value when it brakes. A sheet with points gives a falling broken line.
- **Stop:** cut the step at contact. The joint speed becomes 0, and the other joints change through M. Record instant, speed and lost energy. Then the stop can only push. No rebound. During the shock, the friction gives nothing: it has a limit, and the shock takes no time (S2.5). Text: « Le choc sur la butée n'est pas calculé ».
- **Cuts:** at most 8 in a step. Find the instant by the secant method, at most 6 trials, until the speed at the cut is below 1e-13 of the largest speed. The instant of a stop comes from the curve of the place: a straight line does not find a stop that is just below the highest place (S2.5). If it does not settle, halve the step.
- **Between the two ends of a part (S2.5):** an effort can pass the hold value and come back, or a speed can go through 0 two times. The two ends do not show it, and the error would not be small. So the step compares the slopes at the two ends. If the two tangents meet beyond the limit, it searches the lowest place, at most 6 trials, and cuts there. Each slope moves the places and the speeds together.
- **What a cut cannot see (S2.5):** a curve with some bends inside one step, and a joint that passes its stop and comes back inside one step. The smaller steps see them.
- **Almost on the limit (S2.5):** a peak within 1e-4 of the hold value, or a speed that almost comes to 0, can give the number of the other side. The first runs then agree, although a small step gives another answer. Nobody knows a friction so well. So the query (S3.6) must calculate with the two limits of the friction, and it never says "bon" with one value.
- **Hits that come faster and faster (S2.5):** when two joints hit their stops again and again, in a shorter and shorter time, the module gives no number: pas vérifié. It is not rare (section 8.1, R-0702).
- **Solving P(u):** suppose for each joint that it stays or that it moves, solve directly, and check. Then change the first joint of the list that does not fit, and solve again, at most 2,000 times. Each answer is a direct solve, so a joint that stays has the speed 0 exactly. No fit: pas vérifié (S2.5). The solver of the contacts (`ContactSolver`, S7.1) has another aim: its speeds are near 0 and not 0, and it has one friction value. The tests use it as a judge.
- **Solving with a motor (S2.6):** the loss of a transmission depends on the sense of the load, so the equations are not symmetric. When a machine has a motor, another search does the same work: each joint has a list of pieces (brakes, reaches its aim, is at its limit), and each piece has two senses of the load. A list of all the states gives the same answer on 9,000 random machines (case 41).
- **Comparisons** use a tolerance relative to the largest effort of the step. In my trial an absolute tolerance failed when the step became very small.

### 3.9 Gear, belt, screw

A transmission ties a joint to a motor or to another joint: `q = G * z + g0`. For a screw, distance = lead * turns.

**Kinds on the card of Transmission.** The mock-up has five kinds. All five use this formula and the same loss rule. No kind needs its own solver.

| Kind on the card | Driven joint | Fields of the card | G |
|---|---|---|---|
| Vis et écrou | slider | Avance par tour | the lead for each turn |
| Pignon et crémaillère | slider | Diamètre du pignon | the lead = pi x diameter, for each turn |
| Vis sans fin et roue | pivot | Dents de la roue, Filets de la vis | threads / teeth |
| Engrenage | pivot | Dents du premier, Dents du second | teeth of the first / teeth of the second |
| Courroie | pivot | Poulie du moteur, Poulie entraînée | diameter at the motor / driven diameter |

The sign of G gives the direction. In the mock-up it is minus for the screw, the worm and the gear, and plus for the rack and the belt. The efficiency formula with d, l and mu below is for the screw. The four other kinds take eta and eta back from their data sheet.

**Loss.** T is the effort at the joint, `T = M * a + b`. The equation of each motor stays on its own side:

`J_i * a_i + s_i * T_i + friction = motor`

- The motor drives the load: `s = 1 / eta`.
- The load drives the motor: `s = eta_back`.
- At rest, the joint holds while the motor effort is between `eta_back * T` and `T / eta`, widened by the friction.
- Screw with mean diameter d, lead l and friction mu: `eta = [l / 2pi] / [d/2 * (l + pi mu d) / (pi d - mu l)]` and `eta_back = [d/2 * (l - pi mu d) / (pi d + mu l)] / [l / 2pi]`.
- `eta_back` at 0 or below means that the screw holds alone.

Never divide the equation by s.

**When there is one single answer.** Each eta_back is 0 or more: always one answer. An eta_back below 0: one answer if `J_i > n * |eta_back| * M_ii`, where n is the number of moving joints in the same tree. Reason: M is at most n times its diagonal. If the condition fails: pas vérifié « La vis peut se coincer pendant la descente ». Test: 9,000 random cases inside the conditions have one answer each, and the sweeps found it each time with at most 109 sweeps. Of 4,500 cases with holding screws and no condition, 1,087 had no answer and 1,209 had several.

**What S2.6 fixed.** A screw that holds alone and moves outside the condition gives no number, also when the search finds one. When it stands still, the answer is good to use. The loss of a transmission does not count in the shock on a stop. In two stages, a last stage that holds alone holds the whole: `eta_back = eta_back of the last / eta of the first`.

**Limits.** Loss in series multiplies. One motor that drives 2 to 4 joints with loss: try each state; if not exactly one fits, pas vérifié. Two motors on one joint, and a differential: refused with the reason.

**Forbidden shortcut:** friction calculated from the load of the last pass. It gives 2.79 m for a true 3.81 m, and smaller steps do not show the fault (case 12).

### 3.10 The motor follows the order

Level 2 uses a perfect driver, limited by the strength of the motor. With the wanted place x1 and speed v1 at the end of the step:

- `e1 = x1 - q - h * (v + v1) / 2`
- aim at `u = v1 + e1 / h`
- keep u inside `v1 +- sqrt(2 * a * gap)`, where a is the largest wanted acceleration. So the part can brake in time.

Do not aim at `2 * e / h - v`. That form changes the sign of an error at each step.

What S2.6 fixed:

- The driver aims one time in each full step, and its speed goes in a straight line. A driver that aims again after each cut never lets the instant of the cut settle.
- The wanted place and speed are those of the end of the step, also when a corner of the order is inside the step.
- The share of a motor comes from the wanted motion, with no calculation in time. The lag comes from the calculated motion.
- The lag of a motor that is too weak settles slowly: half the step halves the error. The leg of case 25 needs about 0.13 ms for each step on the PC. The query (S3.6) must look at the share first, because it is much faster.
- A share within 1e-4 of the whole motor, or above it, never gives bon.
- The caller gives the instants and the shortest time of the outside forces also to the share. The list of efforts has at least 32 points in each turn, 16 in each part of an order and 8 in the shortest change outside. An effort is never too low, and at most 1/100 of the highest effort too high. More than 2^20 points give no list.
- Above its free speed, a motor brakes with its line only. A curve that stops at a speed says nothing above this speed, also for a brake.
- The first and the last place are held. The word counts the effort before the order and after it. After « relâche » for all the motors, nothing is held. When only some motors are released, the result is pas vérifié.
- Waits for S3.6: the query must read the times of the outside forces in the forces themselves. A force that changes in time, with no time given, can give a false bon.
- The state of the numbers goes with the result. An unconfirmed number gives pas vérifié, and a supposed one never gives bon.
- A lag below 1e-9 rad or m is a rounding, not a lag.

A result says « réglage du moteur » in the line of things not counted. The word bon speaks of strength and speed only.

### 3.11 Shape and end of an order

**Shape of "va à".** Three equal thirds of time T for a distance D: speed up with `a = 4.5 D / T^2`, constant speed `1.5 D / T`, brake with the same a.

| Order | Meaning |
|---|---|
| va à | the shape above. Wanted places count from the last wanted place. 370° is not 10° |
| avance de, tourne de | same, relative |
| tourne à | the driver aims at a speed. The order ends when the speed is reached, and the motion continues until arrête |
| arrête | brakes and holds the place. « relâche » cuts the motor |
| attends, mets, en même temps, répète | as in the sheet of orders. A repeat is written out before the calculation |
| line that waits for a sensor or an output | pas vérifié until machine step 7 |

An order has a duration or a speed, never both. The order ends when the real part is inside the allowed gap and still. The allowed gap comes from the motor sheet, the sensor or the person. If it is unknown, the next line starts at the planned time and the result stays pas vérifié. If the part is late, the next line waits. If it never arrives, write « bloqué ici ».

**No duration.** Find the shortest time by halving an interval on 3.5, with the weakest motor, the highest friction and the largest rotor. Round up to 0.1 s. Check it with the full calculation. The arm of case 23 gives 1.2498 s with the sheet values and 1.6472 s with the bad values, so the app writes 1.7 s.

**No motor.** The motion plays « pour regarder », and the app gives the needed motor.

### 3.12 Choice of the step and self checks

- First step: at most 1/8 of the shortest part of an order, or of the shortest time in which an outside force changes. The caller gives this time, and the step cannot find it. A push that comes and goes in less than a step is 0 for the calculation.
- A force never jumps at a place: nobody knows the instant, and a false number settles. Its source spreads the jump over a width. The shortest time is then at most 1/3 of the time that a part takes to go through this width (S2.4).
- No number comes from a step above 1/16 of the fastest spring period, or above 2 m / c for a damper c. A damper on the same joint makes the first limit weaker, at worst 1/11 of the period. Each step reads the two in its own matrix: `trace(A^-1 * h^2/4 * K)` is at most 0.0371 and `trace(A^-1 * h/2 * D)` at most 0.5. A faster damper turns its speed around at each step.
- No number comes from a step in which a part turns more than 1/16 of a turn. A part with its mass on one side, at 64 turns per second, feels its weight always on the same side in each run, and its false speed settles (S2.4).
- A change of an order or of an outside force always falls on the limit of a step. The caller gives each such instant. Each part between two instants has its own equal steps.
- Calculate with h, h/2, h/4. Do at least 3 runs.
- Accept when the last change is below 1/10 of the margin that decides the word, and is at least 1.5 times smaller than the change before. A change below 1/1000 of the margin is also accepted. The change before must be below the whole margin: after a large change, a small one can be an accident (S2.4).
- When a number is above its margin, do one more run, with 11/32 of the steps. A driver that starts to brake at the limit of a step has the same instant with half steps, and the change is small by accident (E307).
- Limit: 2^15 steps for each second and 60 s of work. Then pas vérifié. The caller counts the 60 s and stops the calculation: a clock in the module gives another word on a slow machine.
- If a number is nearer to its limit than 10 times the last change, 5 times the gap to that other run, or 2 margins, and all checks pass: ça dépend « juste à la limite ».

Four checks, for each result:

1. the change becomes smaller as above;
2. energy: work of motors and outside efforts = change of energy + losses, within 1 % of the largest term. The term of the weight is the largest work that it can give at this speed: the net work is almost 0 for arms in balance (S2.4);
3. from the found motion, calculate the efforts again: equal to 1e-9. In a cut step, compare effort times time, to 1e-9 of the largest value of a full step;
4. each number is finite.

If one fails: pas vérifié. No other word is possible. The limits 8, 2,000, 2^15, 60 s and 1 % are working values. Measure them in M7 and M9, then keep or change them in the decision record.

### 3.13 Low and high values

Each uncertain value has a low and a high: mass of a print, friction, efficiency, rotor inertia, stall effort, no-load speed. When a sheet gives no tolerance for the motor, use 10 % on stall and on no-load speed. Reason: a sheet of the same servo family and a sheet of a motor maker give 10 %.

With k uncertain values, calculate 2k + 1 + 2^k runs: the middle, each value alone at its low and high, and each combination of lows and highs. The app names the value alone that changes the result most.

What S2.6 fixed: the first text had 2k + 3 runs, with all values bad together and all values good together. Nobody can say which side of a value is the bad one: a large rotor helps a brake and is bad for a start. So each combination has its run. More than 10 values give pas vérifié, and the caller must then put values together. A value with one number for the low and the high is not uncertain, or nobody gave its two sides. It never gives bon.

A sheet measured at the output already holds the friction of the gears. Then friction is 0 at the low end and the known value at the high end. A bare motor uses its full friction.

## 4. The words

Judge each motor on its own. The card shows the worst. Apply the rules in this order.

| Order | Condition | Word |
|---|---|---|
| 1 | a self check fails, a limit of the calculation is reached, a needed value is missing, or a part of the machine is not calculated and could change the answer | pas vérifié, with the name of the cause |
| 2 | each run of section 3.13 fails | refusé |
| 3 | at least one run fails | ça dépend, with the value that decides |
| 4 | no run fails, but an effort is above the low side of the limit with no end (section "Effort in time"), a value is supposed, or the lag needs his choice | ça dépend, with the reason |
| 5 | all the rest | bon |

**A run fails** in one of these cases:

- At the planned end, the part is outside the allowed gap. With no known gap: the motor is still at its limit at that instant, and the part is not there.
- The part is behind during the motion by more than the accepted delay. If this value is empty, a lag above the allowed gap gives rule 4 « ça dépend du retard que tu acceptes ».
- The effort is above the smallest of stall, gearbox limit and protection for longer than the time of that limit. With no time: at once.
- A stepper needs an effort above its curve. It loses its place. A stepper with no curve: pas vérifié.

**Effort in time.** Three zones, on the highest effort, also when the part stands still:

- up to the low side of the limit with no end: bon for the effort;
- above it and below the smallest limit with seconds: ça dépend « combien de temps ce moteur supporte cet effort »;
- above the high side of the smallest limit with seconds: refusé.

Both limits have a low and a high side: `faits-a-confirmer` 3.2 B. At 7.4 V the STS3215 has 0.441 and 0.539 N.m with no end, 1.306 and 1.656 N.m for 2 s.

**The first and the last place.** The motor holds them until « relâche », and the list names no duration. So the three zones above apply. When he says that it stays with no end (« combien de temps ? » answered by « toujours »), only the limit with no end applies: above its high side **refusé**, between its two sides ça dépend. After « relâche » the motor holds nothing.

A mean over the list never gives bon: rests hide the overload. If the sheet or the person gives a short-time effort with its seconds, compare the sum of effort squared times time. No rated effort: pas vérifié.

**Supposed values.** They never give bon. For an unknown rotor inertia, the app gives the largest inertia with which the motor still follows. A range with its source counts as low and high.

**No fixed safety factor.** The app shows what is left: « il reste 13 % ». Each result ends with « calculé, pas mesuré ».

**Contact between parts** is a second line with its own word. « Moteur : bon. Contact entre les pièces : pas vérifié. » The sign, the word and the left edge line of the card have the colour of the worst line. The check uses the calculated places, at most 1 mm apart, in the background, with the class of `CheckPoses`. An overlap gives refusé with the place and the instant. If the work limit comes first: « vérifié à 40 positions sur 210 ». A heavy STL robot costs about 40 s for each place today, so this line often stays pas vérifié until the assembly check is faster (milestone 5a). `CheckPoses` refuses a body with several parents: pas vérifié with this reason.

## 5. Screens

**Card.** Sizes, content, place and docking: screens.md section 5. The owner chose: the card opens near the part, he can move it, and he can dock it at the right or at the bottom. Each device remembers its place.

**Touch targets** are at least 48 on the phone. Rows are 30 on the PC.

**Ring on a joint:** Moteur, Ressort, Limites, Bouger. Under Plus: Transmission, Frottement. The bottom bar holds Jouer, 56 high.

**Motor card:** « Pas encore choisi », « Choisir un vrai moteur », « Taper ses valeurs ». Each value shows number, unit, condition, state (fiche, mesuré, supposé, inconnu) and source.

**Playing** never changes the project and adds no undo step. The parts return to the start. It plays one time at normal speed, then at 1/2, 1/4 or 1/10.

**Corriger** gives at most 3 proposals: longer time, other motor, other ratio, or a spring that carries the weight. Each is calculated on a copy, with what is left and what it costs. « Appliquer » is one undo step.

| State | Text |
|---|---|
| Empty | Rien ne bouge encore. Touche une liaison pour poser un moteur. |
| No held body | Rien ne tient la machine. Choisis la pièce tenue. |
| Held body found | Tenue par : socle. |
| Under 1 s | no text |
| Longer | Calcul : 0,8 s sur 2 s. Arrêter |
| Over 10 s | goes to the background, with a percent |
| Bon | Bon. Le moteur est assez fort pour arriver à l'heure. Au pire moment, il utilise 60 % de sa force. Calculé, pas mesuré. |
| Refusé | Refusé. À 0,5 s, le chariot est à 84 mm au lieu de 140 mm. Le moteur ne tourne pas assez vite. |
| Refusé, protection | Refusé. Le moteur se protège : il ne tient cet effort que 2 s. |
| Ça dépend, value | Ça dépend de la vraie force du moteur. Fort : à l'heure. Faible : 11° de retard. |
| Ça dépend, choice | Ça dépend du retard que tu acceptes. Le bras a 2° de retard, puis arrive à l'heure. |
| Ça dépend, effort | Ça dépend. Le moteur suit, mais il force trop pour durer. Sa chauffe n'est pas calculée. |
| No motor chosen | Pas vérifié. Il faut un moteur d'au moins 1,3 N·m à 15 tr/min. |
| Error | Pas vérifié. Le calcul s'est arrêté à 0,8 s, sur la liaison Vis. Voir |
| Loop | Pas vérifié. Cette liaison ferme une boucle : la pièce est tenue par deux chemins. |
| Old result | Périmé. Tu as changé la vis. Jouer refait le calcul. (grey curve) |
| Several motors | Refusé. Le genou lâche en premier, dès le départ. (then the list) |
| Not counted | Pas compté : sol, air, chocs, jeu, chauffe, réglage du moteur. |

**Curve:** place against time. Dashed line = wanted, full line = calculated, grey band = low to high. Touch: value at this instant, and the parts go there.

## 6. Data

The owner accepted that the agent adds optional data to the project files alone. Each change of `Design.Contracts` still needs its decision record in the same commit. An old project opens with no change. A project with no motion keeps the same bytes.

**Numbers** are decimal texts with a unit, as the person typed them. Angles are decimal degrees with full turns. Reason: the own sine is the same on each platform, and going back from a cosine and a sine to an angle needs a forbidden function. CLAUDE.md, determinism rule 2, needs an exception for angles of the calculation. Places of parts do not change.

Each value is a `DataValue` (registry.md 3.1), with its nine states.

| Record | Fields | Commands |
|---|---|---|
| MakingRecord, field Mass | body, mass low and high, state, source | SetBodyMass |
| MotorRecord | id, joint, sheet, component?, reverse. All other values are in the data sheet of the motor: kind (line or stepper), points speed / effort, rated, short-time effort with seconds, protection effort with seconds and kept share, gearbox limit, rotor inertia with its place, hold and slide friction, friction included yes or no, precision, play, mass, voltage | AddMotor, SetMotor, RemoveMotor |
| SpringRecord | id, sheet, joint or two points, free place. Stiffness and damping are in the data sheet | AddSpring, SetSpring, RemoveSpring |
| TransmissionRecord | id, sheet, driver joint, driven joint (or the same joint), ratio top and bottom, or lead. Eta, eta back and play are in the data sheet | AddTransmission, SetTransmission, RemoveTransmission |
| MotionRecord | id, name, orders, held bodies (the list `HeldBodyIds`), direction of the weight, accepted delay, allowed gap | AddMotion, SetMotion, RemoveMotion |

A motor sheet is good for its voltage only. Another voltage makes the values supposed.

**Waiting joint.** Add the third state `waiting` to `JointRecord.State`, beside tight and loose. A waiting joint places nothing, does not count as a parent and does not count for a loop. Reason: add, remove, follow and the tree of the window work with no new record. The window offers « Garder cette liaison en attente » at `E-JOINT-PARENT-IN-USE` and at `E-JOINT-LOOP`. Leave waiting joints out of `ParentOf` and of the ancestor test. A loose joint keeps its present meaning.

**Unit kinds** in `FieldSchema.cs`: mass, density, force, torque, inertia, time, speed, turn-speed, voltage, current, ratio. B2.1 adds them all, one time (registry.md 10.1).

**Queries:** GetInertia, GetRequiredEffort, CheckMotion, GetMotionResult. CheckMotion has the two parts of `ISplitQueryHandler`: copy in the session, calculate outside. It stops less than 0.2 s after a cancel.

**Codes to register:** E-MOTOR-JOINT-KIND, E-MOTOR-JOINT-TAKEN, E-MOTOR-NOT-FOUND, E-SPRING-INVALID, E-SPRING-NOT-FOUND, E-TRANSMISSION-INVALID, E-TRANSMISSION-NOT-FOUND, E-MOTION-NOT-FOUND, E-MOTION-ORDER-INVALID, E-MOTION-NO-HOLDER, W-MOTION-RESULT-NOT-SAVED. A bad motor sheet gives E-DATA-SHEET-INVALID (B2.1). "Pas vérifié" is a word of the answer, never a code.

**Results beside the project.** Folder `<project file name>-results`, one JSON file for each motion. The store is built by row B2.2 and all results use it. Reason: `docs/limits.md`, "The rules of construction", keeps results out of the log.

- Content: format number, app version, method number, key, date, settings, words, numbers, things not counted, self checks, curves with 120 points for each second.
- Write a temporary name, then rename. On the phone, use the private folder of the app.
- The key is the SHA-256 of all numbers that enter the module, and of the method number. Another key: périmé.
- Lost folder: « Aucun résultat sur cet appareil. Jouer refait le calcul. »

## 7. The place for the air

The owner said: not now, but taken into account. One general record serves weight, load, push, spring and later air:

`ForceRecord` (its fields are in `registry.md`, section 2)

A source gets the time, the places and the speeds of the bodies, at the middle of the step, in both passes. A propeller on a motor is a body, so its turn speed is there (ADR-0801 item 6). Its work enters the energy check. The first sources are load and push. A new source needs no change of the step.

- **Propeller, later:** `T = CT * rho * n^2 * D^4` and `Q = CP * rho * n^2 * D^5 / (2 pi)`, n in turns for each second. Or a table speed, thrust, torque, with straight lines between points. Outside the table: pas vérifié.
- **Air density:** low 1.0161, normal 1.225, high 1.3137 kg/m3.
- **Drag, later:** `c * v * |v|`.
- Until then the card says « Pas compté : … air … », and it adds « ne change pas la réponse » when the high estimate shows it (S3.11, ADR-0853).

**Start of the drones:** D0, a propeller on a held arm, with case 33. D1, a free body with four propellers and the 6 columns. The turn is a quaternion updated with the mean turn speed in the Cayley form: only `+ - * /` and `sqrt`, as in the trial of the ground. D2, the controller. D3, drag and wind. D0 is ready to start after M12.

## 8. Limits, speed and stop rules

**Not calculated, and said by the app:** bending parts, ground, shocks, forces of contact, heat, play in the motion, electric delay, fall of voltage, closed loops. The error of play is given: play times length.

**Closed loops wait.** The app keeps the joint in waiting and answers pas vérifié. The factor of 3.6 gives the place to add them later.

**Sensitive motion.** If two runs separate after an instant, write « Mouvement sensible au départ. Juste jusqu'à 1,2 s. »

**Speed aims:** on the phone, one axis below 1 s and 18 joints below 10 s, for 3 s of motion. If it is slower, use the background. Never lower the precision. Measured on the PC in Node.js: 5 microseconds for each step for one axis, 9 for the leg, 70 to 83 for 18 joints. M9 measures the phone at level 1. No phone number exists today.

**Stop rules.**

- A level opens only if all its cases pass on Windows, Linux and macOS with the same hash, in a unit test (the macOS of the pipeline is arm64). Section 8.2 says what goes into the hash. Android is shown at S3.12, S6.8 and S7.17: these rows put the cases 6, 12, 19, 21 and 25 and the sine into the probe. Until then the ledger writes « Android : pas encore vérifié ».
- One planted fault that gets bon: do not merge.
- After two failed sessions on M6 or M7: ship the needed effort only (3.5), with the word pas vérifié for the motion.
- If loss fails: use constant friction with low and high.
- If the inertia of an STL fails: typed mass, and the inertia of its box as high value.

**If the owner or the phone is absent at the big stop:** continue M20 and M21 in the module and in tests. Do not open milestone 14 in the window.

### 8.1 What the outside judge can say (S2.7)

MuJoCo 4.2.0 gives the same motions and efforts as our module, from the same file of the machine. A person runs `eng/mujoco-judge` on the PC. It writes
`eng/judges/cases/motion/results.json`, and `OutsideJudgeTests` compares our code with these numbers. The margin is 0.1 % for an effort and 1 % for a motion, of the
largest number of the joint in the case.

| Case | Largest difference, in parts of the margin |
|---|---|
| JUD-6, JUD-7, the efforts of case 25 and of six joints that turn and slide fast | below 0.0001 |
| Swing (6), two pendulums (19), a servo that lets go (24) | 0.02 to 0.03 |
| Three, five, six and eighteen joints, with springs and dampers, at up to 35 rad/s | 0.01 to 0.03 |
| Leg on two motors with their ratio, rotor and friction | 0.04 |
| Leg that swings with friction | 0.11 |
| Arm on a stop (22) | 0.17 |
| Leg on its motors and its stops, with friction | 0.17 |
| Leg on its stops, with friction | 0.42 |

**Where MuJoCo is another machine.**

- Its friction is a very stiff damper. A joint that holds creeps. So it cannot judge that a joint holds: JUD-8 has the mark "formula only", and the formula gives 0.
- Its stop is a very stiff spring with a damper. A joint enters the stop a little, and its speed there comes back to 0 slowly. Ours is exactly 0. The instant of a shock and the speeds of the other joints can be compared. The rows of a case are not just after a shock.
- It has no loss in a transmission. Case 12 has only our own judges.
- Its cases have the step `h` and `h/2`. If they differ by more than a third of the margin, the word is "not decided", and the test fails.

**A search by hand.** 200 random machines of one to five joints, with springs, dampers, stops, friction and motors with a ratio, had 0.2 s of motion. This table is from
a trial with 200 cuts in a step, and not 8.

| Answer | Machines |
|---|---|
| Our numbers agree | 144 |
| They differ by more than the margin | 53 |
| The judge does not settle | 3 |

The 19 largest differences and the 3 machines that do not settle ran again with a stop that is 8 times stiffer. 17 agree, 3 differ less than before, and 2 do not
settle. Three of these five were read number by number: a joint rests on its stop, with a speed of 0 with us and almost 0 with MuJoCo. The other two were not read. The other 34 machines
that differ were not run again. No fault of our code was found.

With the 8 cuts, 8 of the first 100 machines have no number: two joints hit their stops in turn, each time more weakly. With 200 cuts, all 8 settle and agree with
MuJoCo. This is R-0702.

### 8.2 What goes into the hash of case 34 (S2.7)

The cases 6, 12, 19, 21 and 25 run with fixed steps, in `SameBitsTests`. For each part of each step, the hash takes the time at its end. Then it takes the place and the
speed of each joint, the effort of each joint, the push of its friction or of its motor, and the effort of its motor. Each number gives its eight bytes, the lowest one first. The hash is
SHA-256, and the test keeps its first 32 characters. The same expected text is in the test for the three systems. The probe of the platforms holds the five motions since S3.12. Android : pas encore vérifié : no run on a phone.

### 8.3 The speed (S2.7)

Measured on 2026-12-25 on the PC, in C#, Release. Pas essayé sur le téléphone : S3.12 had no phone, and the page of the stop asks the owner for the time.

| Joints | Our step, in microseconds | A step of MuJoCo | Our answer for 3 s of motion on motors, in s |
|---|---|---|---|
| 1 | 12 | 3 | 0.02 |
| 2, with friction | 45 | 2 | 0.04 |
| 18 | 88 | 13 | 2.7 |

The answer has all its runs: smaller and smaller steps until the numbers settle. With 18 joints, the aim of 10 s on the phone holds only if the phone is less than four times
slower than the PC.

## 9. First big stop (M19)

He tries the carriage on its screw and the arm of 150 mm with the STS3215. Then he puts a motor on a joint of his own project. Before that, a fresh agent plants two sets of faults: weak motor, wrong ratio, missing mass, closed loop, old result.

Pass:

- zero false bon, and each fault has its part and its cause;
- he moves the carriage with no help, and says when and why it is late;
- he sees périmé after a change of the screw;
- he moves the card and docks it on both devices.

## 10. Rules to change

Package W0 may move the line numbers. Search for the sentence.

| Where (repository at d617d28f) | Change |
|---|---|
| `docs/adr/0207`, items 1 (43-52), 8 (70-72), 10 (75-76) | the engine calculates forces and motion itself; MuJoCo only checks in tests |
| `docs/CHARTER.md`, "The choices of today"; `docs/limits.md`, "Opened since 2026-12-22" | done in `main` (v0.624): our own simulation is permitted. Only read them |
| `docs/adr/0058:43` and four test files | the new project `Design.Mechanics` |
| `docs/adr/0157:61-63`, `CLAUDE.md:107-108` | exception for angles of the calculation |
| `CLAUDE.md:130-132`, `FieldSchema.cs` | new unit kinds and codes |
| `CLAUDE.md:175-176` | a new command changes more files than the rule says: 26 files in commit 442399c9 |
| `docs/adr/0215` item 4 | the limit of 20 places: call by groups |
| Annex, calculation lane | error ratio 3.6 to 4.4 and not 14 to 18; angles as decimal degrees; results beside the project; M replaces C as below |

**M replaces C:** C0 = M1, C1 = M2, C2 = M5, C3 = M6 and M7, C4 = M8, C5 = M4, C6 = M9, C7 = M10 to M12, C8 = M13, C9 = M16 to M18. The bar of C stays with the strength topic.

## 11. Choices to show at the next big stop

These are small choices of taste. The recommended answer is taken.

1. The first curve shows the place, with the wanted motion dashed.
2. The app shows what is left, with no safety factor.
3. The accepted delay is empty at the start.
4. The place of the card is remembered for each device.
5. The app proposes the first body of the tree as the held part.
6. A joint that closes a loop stays « en attente ».
7. No rebound on a stop.
8. The worst motor comes first.
9. At most 3 proposals, one of them a spring that carries the weight.
10. Slow play at 1/2, 1/4 and 1/10.
11. The folder of results is beside the project.
12. The contact has its own line.
13. A motor sheet with no tolerance gets 10 %.
14. A part on a planar joint counts as held, and the card says it.

## 12. What is weak

- All proofs are in Node.js. No C# code exists.
- The rotor inertia of the servo (0.022 to 0.026 kg.m2 at the output) decides the leg. It comes from open files of measurements, and its unit is inferred. A simple estimate agrees: 0.024 at the output is 2.0 g.cm2 at the rotor, and a 11 g iron rotor of 12 mm has 2.0 g.cm2. It stays supposed.
- The real driver of a servo is not perfect. A real one is later work.
- The calculation of loss was tested on 1 to 4 joints. One motor with several driven joints was not tested.
- Trees above 30 joints were not tested.
- The lag of an overloaded leg depends on how the driver catches up. Two programs gave 20.9 and 20.8 degrees. Use the tolerance of case 25.
- MuJoCo treats friction as a soft limit, so it cannot prove that a joint holds. Use cases 5 and 17 for that.
- The card was not drawn. The mock-up of the owner comes first.

## 13. Sources

- MuJoCo documentation, computation chapter (Apache-2.0): https://mujoco.readthedocs.io/en/stable/computation/index.html. Judge in tests only. First 100,000 characters read again.
- Propeller data, University of Illinois: https://m-selig.ae.illinois.edu/props/volume-1/data/apcsf_9x4.7_static_kt1032.txt. Read again: CT 0.1192 and CP 0.0484 at 6,026 turns a minute. It asks for a citation and no licence was found, so do not copy the table into the repository.
- Servo friction models: https://github.com/Rhoban/bam (Apache-2.0). Read again: it lists the STS3215 for 7.4 V and 12 V. The page does not give the rotor inertia.
- Not read again by the checker: Featherstone https://royfeatherstone.org/spatial/index.html (no licence stated, no code used); linear complementarity https://en.wikipedia.org/wiki/Linear_complementarity_problem (CC BY-SA 4.0); friction and work https://sites.pitt.edu/%7Egdhart/AniHa04.pdf; fdlibm sine https://www.netlib.org/fdlibm/k_sin.c (free use with notice, not copied).
- Motor values: the sheet of motors of this plan.

# CASES
- COMMON RULES. g = 9.81 m/s2. The error becomes 3.6 to 4.4 times smaller when the step is halved, except in cases with a cut. Another agent calculates each number again before the code. Each case also runs with one planted error and must fail: gravity 9.8, degree for radian, ratio not squared, loss reversed, friction sign, stop that pulls, wrong parent, turning effect forgotten, fixed step with no halving, old result shown as new.
- 1. Free fall, 1 s: -4.905 m, -9.81 m/s. Tolerance 1e-12.
- 2. Spring 100 N/m, 1 kg, from 10 mm: period 0.6283185 s, energy 5 mJ. After one period: 9.999873 mm with 64 steps, 9.999992 mm with 128. Energy to 1e-12.
- 3. Same with a damper of 2 N.s/m: ratio after one period 0.5318021, period 0.6314838 s. Tolerance 1e-4 with 256 steps.
- 4. Spring 100 N/m, 1 kg, dry friction 2 N, from 100 mm: turns at -60 mm, then +20 mm, then stays.
- 5. Block of 1 kg, friction hold 0.3 and slide 0.2. Push 2.9 N: exactly 0. Push 3.0 N: 1.038 m/s after 1 s. Thrown at 1 m/s: stops after 254.842 mm and 0.5097 s, loses 0.5 J.
- 6. Pendulum 1 m. Small swing 2.0060667 s; 5 degrees 2.0070219 s; 90 degrees 2.3678419 s. Released level: 4.4294469 m/s at the bottom and 29.43 N in the rod for 1 kg. Tolerance 1e-6 relative at 1/1024 s.
- 7. Rod of 1 m held at its end: small period 1.6379466 s.
- 8. Motor alone, 12 V, 2 ohm, 0.02 N.m/A, rotor 1e-5 kg.m2: stall 0.12 N.m, 600 rad/s with no load, 379.27234 rad/s after 0.05 s.
- 9. Hoist, 5 kg, drum radius 20 mm, ratio 30: 0.0327 N.m, 1.635 A, steady 0.291 m/s, acceleration 4.761818 m/s2 at stall. Ratio not squared gives 22.774: must fail.
- 10. Hoist with 70 % both ways: rises above 0.0467143 N.m, falls below 0.0228900 N.m, stays between. With 0.1 N.m: 1.3481928 m after 1 s.
- 11. Screw d 7 mm, friction 0.2, 50 N. Lead 2 mm: raise 0.0518588 N.m, lower 0.0187436 N.m, eta 0.3069008, eta back -1.1776936, holds alone (limit of friction 0.0909457). Lead 8 mm: raise 0.1064035, hold back 0.0267181, eta 0.5983070, eta back 0.4196864, does not hold (limit 0.3637827).
- 12. TRAP. Lead 8 mm, a weight of 50 N (5.09684 kg), rotor 1e-6 kg.m2, no motor: 7.6142572 m/s2, 3.8071286 m after 1 s. The forbidden shortcut gives 2.79 m.
- 13. Belt 1 to 3, rotor 1e-5, driven 2e-4 kg.m2, 0.02 N.m: inertia seen 3.2222e-5 kg.m2, motor 620.690 rad/s2, driven 206.897 rad/s2.
- 14. Carriage 2 kg on a screw of 8 mm a turn, motor 0.4 N.m and 750 turns a minute, 50 %, friction 12 N, from 40 to 140 mm in 0.5 s: at 83.81 mm at 0.5 s, 56.19 mm short, arrives at 1.13 s, steady speed 92.3606 mm/s. Word: refuse. Full power with no braking would give 86.06 mm. Tolerance 0.05 mm.
- 15. PLA box 100 x 60 x 40 mm, 0.2976 kg: 128.96, 287.68 and 337.28 kg.mm2. Turned 45 degrees about the 40 mm side: 208.32, 208.32, 337.28, side term 79.36 in size with the written sign. Exact.
- 15b. `testdata/stl/bracket.stl`, 540 triangles, closed (the file in the repository; units taken as mm). Volume 15614.168541 mm3, centre 30.000000, 12.748680, 7.994556. Density 1, about the centre: 3691869.3697, 5907609.1125, 7185621.4902 mm5, side terms xy -0.004342, xz 0.002313, yz 1006076.4887 with the written sign (I = trace x 1 - Qc). Tolerance 1e-9 of the largest. The same triangles without the first one: no mass, with the reason. (`bracket-damaged.stl` is refused at the import, so it never gets here.)
- 16. Two bars of 100 mm and 0.1 kg. Angles in radians, positive upwards from level; the second angle, speed and acceleration are relative to the first bar; the number is the effort of the motor. Angles 0.3 and -0.7, speeds 2 and -3, accelerations 4 and 5: +0.19809429 and +0.04841929 N.m. Level at rest: +0.1962 and +0.04905 N.m. Tolerance 1e-8. Planted error: one sign of the weight turned gives -0.17341733 and -0.04193679.
- 17. Same arm, friction 1 % above the needed effort: speed exactly 0 for 10 s. 1 % below: it moves.
- 18. Double pendulum 1 m, 1 kg, small swing: 2.3971994 and 5.7873513 rad/s.
- 19. Same, released from 2 rad with a straight elbow, after 2 s: -1.5795346 and -0.3304948 rad. Two programs agree. Tolerance 1e-5.
- 20. Solver of bounded pushes: 3,000 random trees, same answer as the list of all states.
- 21. Leg of case 25 with no rotor, friction 0.01 N.m, from 1 and -0.5 rad, after 1 s: -0.31242 and 0.08960 rad. Tolerance 5e-5. Two programs agree.
- 22. Arm of 0.5 kg at 200 mm falls 90 degrees... point mass, from level to a stop below: 9.9045444 rad/s at the stop, 0.981 J lost, then no motion.
- 23. Arm of 200 mm (99.2 g of PLA) with 0.5 kg at its end, STS3215 7.4 V, rotor 0.024 kg.m2, friction 0.05 N.m, level to upright. Level effort 1.0783152 N.m, inertia 0.0213260 kg.m2. In 1.5 s: 87.30 % of what the motor can give. In 1 s: 125.82 %, lag 2.046 degrees, then on time. Tolerance 0.1 % and 0.01 degree.
- 24. Same arm, no current, from level to straight down. No loss and no rotor: 0.260741 s, 10.0561891 rad/s. With rotor 0.024 and friction 0.05: 0.390282 s, 6.6419048 rad/s.
- 25. Leg of two bars of 100 x 20 x 20 mm in PLA, one servo of 55 g at the knee (a point), 3 steps of 0.8 s, hip -5 to 35 degrees, knee 30 to 70 degrees. Orders of `five/ordres.txt`: hip up in 0.4 s and back in 0.4 s; knee up in 0.2 s and back in 0.2 s, both start together. The hip angle is from the vertical, leg down. The knee bends against the hip. Friction 0.05 N.m at each joint. Rotor 0.022: peaks 0.5053 (hip) and 1.8007 N.m (knee). A knee that bends in the direction of the hip gives 0.5475 and 1.8131. Shortest time for the 3 steps: 3.808 s (rotor 0.022), 3.900 s (0.024), 3.989 s (0.026), tolerance 0.02 s. In 2.4 s the knee is more than 0.1 degree late at 0.020 s, and at most 20.8 degrees late, tolerance 0.4. Word for 2.4 s: refuse.
- 26. TRAP. Same leg with the rotor forgotten: the knee shows 94 % to 95 % and the word becomes bon for the strength. The test must see that a motor with no rotor inertia never gives bon.
- 27. Same leg, thigh and shin level, at rest: 0.1512702 and 0.0243288 N.m, weight 1.512702 N.
- 28. Same leg, three cycles 1.8 times slower: work lost in friction 0.4188790 J. Work of the motors equal to 1e-6 J at 1,536 steps for each cycle.
- 29. TRAP. Spring of 1,000,000 N/m with 1 kg: true -0.9996475 of the start value at 0.066 s. Values with fewer steps: -0.0595, -0.2684, -0.9511, -0.9982, -0.9999870. The app must halve until it settles, or say pas verifie.
- 30. TRAP. Pendulum on a light cart. Cart of 1 kg settles with 256 steps, 0.1 kg with 512, 0.01 kg with 8,192. Cart of 0.001 kg and less does not settle at 32,768: pas verifie, never a number.
- 31. Turning spring of 0.5 N.m/rad with a load of 0.1962 N.m when level: rest at 20.9908483 degrees.
- 32. Body of 0.2976 kg that falls 2 s with drag 0.00385875: 16.8540652 m/s, 18.1520218 m, limit 27.5060 m/s. Motor 0.12 N.m, 1,200 rad/s, inertia 2e-5, load 1.4921860e-7 w^2: 257.0350825 rad/s after 0.05 s, steady 622.2440 rad/s.
- 33. PLACE FOR THE AIR. Propeller of 9 inches, CT 0.1192, CP 0.0484, 6,026 turns a minute, density 1.225: 4.02229 N and 0.0594208 N.m. To hold 0.3 kg: 5,154.5 turns a minute, 0.0434766 N.m, 23.468 W.
- 34. Cases 6, 12, 19, 21 and 25 give the same hash on Windows, Linux and macOS, in a unit test (S2.7). On Android: in the probe, at S3.12.
- 35. FALSE BON, protection. STS3215 at 7.4 V, level arm of 150 mm. 1.2 kg: 1.7658 N.m, above 1.656 (the high side of the two protections: 80 % of the blocked torque for 2 s, and 2 A for 2 s): refusé, it lets go after 2 s. 0.5 kg: 0.7358 N.m: below 1.306, so bon for the time rule; ça dépend when no duration is named; refusé when he says that it stays with no end (above 0.539). 200 g: 0.2943 N.m: bon, also with no end (at most 0.441). Row at 6 V: 2.0 A blocked, 0.13 A free, 1.618 N.m, 252.1 deg/s. Its limits: 1.165 and 1.424 for 2 s, 0.353 and 0.431 with no end. All limits: `faits-a-confirmer` 3.2 B.
- 36. FALSE BON, holding. The arm of case 23 goes slowly from upright to level. (a) The list ends there and no duration is named: 1.0783 N.m, 2.20 times the rated effort: ça dépend « combien de temps ». (b) He says that it stays with no end: refusé, above 0.539. (c) With « relâche » at the end: the arm falls, and the app says so.
- 37. FALSE BON, rests. 1 N.m for 1 s, then 0.2 N.m for 9 s. Mean 0.3688 N.m, rated 0.4903: ca depend, not bon. With a typed short-time effort of 1 N.m for 2 s: bon for the effort.
- 38. Stepper with a curve. Effort 1 % above the curve at its speed: refuse, not 'late'. No curve: pas verifie.
- 39. Spread of the motor on case 23 in 1 s. Lag alone: motor -10 % 11.11 degrees, +10 % 0.06; friction 0 or 0.1: 1.09 and 3.48; rotor 0.022 or 0.026: 1.84 and 2.26. All bad 15.99, all good 0.0015. Word: ca depend, and the named value is the strength of the motor. In 1.5 s, all bad: 0.27 degree. Tolerance 0.02 degree.
- 40. Holding screw lowered by its motor. Lead 2 mm, 5 kg, d 7 mm, friction 0.2. Rotor 1e-6 kg.m2 is seen as 9.8696 kg, limit 5.8885 kg: constant descent needs -0.0183874 N.m at the motor, and -0.03 N.m gives -9.16369 m/s2. Rotor 5e-7 is seen as 4.9348 kg: pas verifie, the screw can jam.
- 41. Several axes with loss. 1 to 4 joints, random, at rest and in motion: 4,500 cases with eta back of 0 or more, and 4,500 with holding screws inside the condition of 3.9. Each has one answer, and the sweeps give it to 1e-6. A case outside the condition gives pas verifie.
- 42. The driver does not ring. Case 23 in 1 s with 1,024 steps: fewer than 20 jumps of torque above 0.6 N.m. The bad form gives 365. In 1.5 s the lag falls 4 times at each halving: 0.0220, 0.0055, 0.0014 degree for 32, 64, 128 steps.
- 43. Held body that is not the root: hold the last bar of the arm of case 16. Same efforts as the same arm built from that bar. Tolerance 1e-12.
- 44. Joints that are not simple. A cover on a planar joint: held and listed, at most ca depend. A loose joint on the moving arm: pas verifie. A load that lies on the arm with no joint: pas verifie, with its name. A free box far away: listed, no effect.
- 45. Contact. A block stands at half of the travel of the carriage: 'Moteur : bon' and 'Contact : refuse' with place and instant. The card has the colour of refuse. With the check not finished: contact pas verifie, and the card is not green.
- 46. Margin of zero. The motor has exactly the needed effort: ca depend, 'juste a la limite'. The calculation ends and does not halve for ever.
- 47. Wheel. 'tourne a 60 tr/min' ends when the speed is reached. The wheel continues through the next line and stops at 'arrete'. 370 degrees and 10 degrees give different motions.
- 48. No duration on case 23: 1.2498 s with the sheet values, 1.6472 s with all bad values. The app writes 1.7 s, and the full calculation of 1.7 s has no lag above 0.5 degree.
- 49. Check at a cut step. Case 4 and case 22: effort times time agrees to 1e-9 in the cut step. A cut placed 1 % too late must fail the check.
- 50. Words of the leg of case 25. 2.4 s: refuse, also with the best values (needs 3.48 s). 4.5 s: follows with the bad values (needs 4.41 s) but above the rated effort: ca depend. 5.7 s: highest effort 0.4796 N.m, below the rated 0.4903 but above 0.441, the low side of the limit with no end: ca depend. The rotor inertia is supposed too, so it is ca depend in each case; the app says that the knee follows at 4.5 s up to 0.0279 kg.m2.

# PACKAGES
1. RULES FOR ALL. One package = one session, one branch, one task. Lane numbers: TASK-0800 and up, ADR-0400 and up. Packages run one after the other. W0 (charter and rules) and W2 (app version in each line) come first, W5 (language file) before M16. M replaces C0 to C9 of the annex. M1 to M9 change no saved file. Each package adds its cases, plants its errors and follows the merge rule of `order.md`, section 2.
2. M1. Decision and empty module. Project Design.Mechanics, solution, decision record for method and words, INDEX. Tests: DependencyDirectionGateTests.cs (1193-1220 and 1259), DeterminismCallGateTests.cs (41-42), BuiltAssemblyReferenceTests.cs (45, 53), DocumentWriteGateTests.cs (43-44). Done: a call of Math.Sin in the module and a reference to Design.Core both fail a test.
3. M2. Expected answers. Another agent writes Design.Tests/Mechanics/Cases/*.json from the list of cases, with formula and tolerance, and calculates each number again. Done: each case has a file, and no engine code was read.
4. M3. Small maths: vectors, 3 x 3 matrices, SineCosine, factor L D LT. Files: Design.Mechanics, Design.Values. The sine itself comes from S1.3. Done: sine error below 1e-12 against 256-bit numbers, one fixed hash in a unit test on the three systems of the pipeline. The row of the stop changes the probe, not this package.
5. M4. Inertia of a shape and query GetInertia. Files: Design.Core/Queries/ShapeMoments.cs (new, the exact sum), Design.Mechanics (turn and add plain numbers). Case 15, a tetrahedron, an open mesh. Done: exact on the box; case 15b on `testdata/stl/bracket.stl`; an open mesh gives its reason. If `ENGINE_ROBOT_FILES` names a folder, run also on the closed files of his robots and write the result as local. No folder: write « pas essayé sur son robot ». This does not stop the package.
6. M5. Tree, needed effort, joint forces, mass matrix, held body that is not the root. Cases 16, 25 (peaks), 27, 43 and the matrix part of 20. This is the SMALLER SCOPE: useful alone.
7. M6. Step, springs, dampers, list of efforts, halving, self checks. Cases 1, 2, 3, 6, 7, 18, 19, 29, 30, 31, 32 (the fall), 33.
8. M7. Friction, stops, cuts, solver. Cases 4, 5, 17, 20, 21, 22, 49. Done: measured values for the limits 8 and 2,000 are in the decision record.
9. M8. Motor line, stepper, rotor, ratio, loss on the motor side, driver, low and high runs, words. Cases 8 to 14, 23, 24, 25 (times and word), 26, 28, 32 (the motor), 35 to 42, 46, 48, 50. Extra: one motor that drives 2 joints with loss, against the list of states.
10. M9. Outside judge and speed. MuJoCo on the PC only, in tests, after the start message of the owner that names its download, pinned version with checksum. Allowed difference 0.1 % on efforts and 1 % on free motion. Speed on the phone in PhoneMeasure.cs. Case 34. Done: a table of times on PC and phone. No phone: write 'pas essayé sur le téléphone', and the next stop row measures it.
11. M10. SetBodyMass, density. The units and the value come from B2.1. Files: Design.Contracts/Mechanics, Design.Core/Commands, HandlerCatalog.cs, DocumentFork.cs, PreviewDifferences.cs, Proposing/PreviewContent.cs, docs/diagnostics.md, decision record. Done: undo, redo, save, open; an old project keeps its bytes.
12. M11. Records of motor, spring and transmission, and the joint state waiting. Same files, plus JointRecord.cs, JointTree.cs, AddJointCommandHandler.cs. Done: a connecting rod can stay as a waiting joint after E-JOINT-PARENT-IN-USE; the travel check and the robot export ignore it.
13. M12. Motion with its orders, with the stored form of the sheet of orders. Done: 13 decimal texts come back exact; 370 degrees stays 370; case 47.
14. M13. Reader from project to numbers, Design.Core/Mechanics. Table 3.2 of the sheet. Case 44. Done: a test project made by commands gives its tree and a list of what is held. It is « Robot six pattes d'essai » of `objects.md` 10.2 (a trunk, six legs of three links, 18 pivots) with 9 more parts on fixed joints: 28 bodies. If `ENGINE_ROBOT_FILES` names a folder, run also on his robot and write the result as local. No folder: write « pas essayé sur son robot ». This does not stop the package.
15. M14. Result file, key, perime. Files: Design.Core/Persistence, ProjectFiles.cs, Client.App/PhoneFiles.cs. Done: a change of the screw gives perime; a change of a name does not; a cut in the middle of a write leaves the old file; no byte enters the log.
16. M15. Queries for command line and agent, contact line, cancel below 0.2 s, docs/guides/agent-loop.md. Case 45. Done: an agent finds a weak motor with commands only.
17. M16. Window: place a motor, a spring, a transmission. The card of Transmission has the five kinds of 3.9. Files: WindowUi.Ring, WindowUi.Joint, WindowUi.Card, SessionJoints. Needs the mock-up that the owner tried. Done: pictures on PC and at 384 x 823; each target at least 48.
18. M17. Window: Jouer, card, move, dock right and bottom, curve. Done: pictures at PC, 384 x 823, on its side, and 360 x 640; the place comes back after a restart; the card never hides the part.
19. M18. Voir and Corriger, at most 3 proposals, each calculated on a copy. Done: each shown proposal gives the word that it promises.
20. M19. FIRST BIG STOP, milestone 13. Design.Tests/Scenarios, eng/scenario-run, two sets of planted faults by a fresh agent, his phone. Pass rules in section 9 of the sheet. The report gives the true effort spent.
21. M20. Several motors, group of low and high runs, comparison of two tests. Done: the leg of case 25 gives its list with the worst motor first.
22. M21. Leg, then the test robot of 28 bodies of M13, held by its base; his robot too if `ENGINE_ROBOT_FILES` names a folder. Cases 25 to 28 and 50 in the window. Text: 'Tenu par son socle, sans toucher le sol'. End of milestone 14.
23. D0, LATER, first step of the drones. Propeller as a source of effort on a held arm, case 33. No change of the step is allowed: if the step must change, stop and report.

# RULES TO CHANGE
- docs/adr/0207:43-46 item 1: 'The engine computes no force, no time, no dynamics and no stress'. New text: the engine calculates motion and forces with its own code; no external program gives a result in the app.
- docs/adr/0207:70-72 item 8: MuJoCo by hand by the owner. New text: MuJoCo is a judge in our tests on the PC; version, checksum and numbers are kept.
- docs/adr/0207:75 item 10: static balance and torque at a joint are a non-goal. Remove.
- The charter, done in `main` (v0.623 and v0.624), only read it: `docs/CHARTER.md`, "The choices of today": we write the simulation, a free program only checks in tests.
- `docs/limits.md`, "Opened since 2026-12-22": played motion in the view, static balance and torque are permitted. "Refused, unless the owner opens it again": a solver for a closed loop stays refused.
- `docs/limits.md`, "Limits that the owner reads again": fluids stay out. The place for an outside effort is kept.
- `docs/limits.md`, "The rules of construction": results stay outside the log. This decides the result file beside the project.
- docs/adr/0058:43 item 1: amended one time, by P0.280. This lane only adds Design.Mechanics to the list of the gate. Test: Design.Tests/Governance/DependencyDirectionGateTests.cs:1219 holds the exact list.
- Design.Tests/Governance/DependencyDirectionGateTests.cs:1205 (no package) and 1259 (list): add Design.Mechanics. It references only Design.Values, and no package. It gets its own rule: one permitted reference.
- Design.Tests/Governance/DeterminismCallGateTests.cs:41-42, BuiltAssemblyReferenceTests.cs:45 and 53, Design.Tests/Hosting/DocumentWriteGateTests.cs:43-44: lists written by hand. Without the new name the gate passes and proves nothing.
- docs/adr/0157:61-63 item 3: 'No solver is in the engine', a loop is refused. New sentence: it speaks of the PLACES of the parts; the bounded solver of the motion is another thing. The refusal of a loop stays.
- CLAUDE.md, section "Determinism rules", rule 2, "Do not store a rotation as an angle". Exception: an angle that is an input of a calculation (order, free place of a spring) is a decimal text in degrees with its turns, and it places no geometry.
- CLAUDE.md, section "Stop and ask", "You must change the public shape of Design.Contracts", and Design.Contracts/Schema/FieldSchema.cs:20-60: new unit kinds and records need the decision text in the same commit, and the answer of the owner on data added to saved files.
- CLAUDE.md, section "Method", "A new command changes no host": done in `main` (P0.271). The sentence now permits the contract, the records, the tests and the documents of a command. The real commit 442399c9 (limits of a joint) changed 26 files.
- docs/adr/0215 item 4 (20 poses in CheckPoses, Design.Core/Queries/CheckPosesQueryHandler.cs): the contact check of a gesture must choose at most 20 instants, or use several calls. Write which instants: start, end, each change of an order, the worst instant.
- docs/diagnostics.md: register the new codes in the same change.

# CHOICES
- First curve: place (wanted dashed, calculated solid). Speed and effort on demand. Reason: it answers 'does it arrive?'.
- The card shows what remains of the motor ('il reste 13 %') and no fixed safety factor.
- Accepted delay: empty at the start. The app gives the delay and writes 'ça dépend' until he types a value or the function gives one.
- The place of the card is kept for each device, not in the project.
- The machine is held by the part that he chooses; the app proposes the first body of the tree of joints and writes 'Tenue par : socle'.
- A loop can be kept as 'liaison en attente' so that the app does not forget it.
- At a stop the part stops with no rebound, and the app gives its speed. The shock comes with a later level.
- For several motors the worst one is first, with its instant; the others are folded.
- Corriger gives at most three proposals, among them a counter spring.
- Playing starts at normal speed and plays once. 1/2, 1/4 and 1/10 are beside the time.
- Results are in a folder beside the project with the same name plus '-results'. On the phone they stay in the app and can be calculated again.
- A supposed value can give 'refusé' or 'ça dépend', never 'bon'.

# SOURCES
- All numbers in the cases, the shares of the servo, the sine error, the 3^n comparison, the time for each step on the PC: calculated, planning folder work/motion (core.js, sim.js, sim2.js = wrong loss kept as a trap, sim3.js = exact loss, leg.js, t1.js to t9.js).
- MuJoCo: dry friction as a force with a limit, stops, integrators, time step as a central choice. https://mujoco.readthedocs.io/en/stable/computation/index.html : extract. Program under Apache-2.0 (r12.txt).
- MuJoCo: rotor inertia multiplied by the square of the gear ratio ('armature'), dry friction of a joint. https://raw.githubusercontent.com/google-deepmind/mujoco/main/doc/XMLreference.rst : extract.
- MuJoCo tests: energy of a pendulum by method, rotor inertia against a coupled mass, inverse against forward. https://raw.githubusercontent.com/google-deepmind/mujoco/main/test/engine/engine_forward_test.cc : extract of the first part.
- Recursive Newton-Euler, composite bodies, spatial vectors: Featherstone. https://royfeatherstone.org/spatial/index.html : extract, no licence stated for his software; survey of Featherstone and Orin 2000: search result only, the link did not open. No code was used.
- One solution when the matrix is symmetric and positive: https://en.wikipedia.org/wiki/Linear_complementarity_problem (CC BY-SA 4.0): extract. The form with two limits is my extension and was tested by the search of all states.
- Steps with impulses for joints and friction, simple methods have an error of first order: https://sites.pitt.edu/%7Egdhart/AniHa04.pdf : read in part; Breuling et al. and Capobianco et al.: search result only.
- Volume integrals of a closed surface: Eberly, 'Polyhedral Mass Properties (Revisited)', copy at cs.upc.edu : read in part. No licence found. Our formula with tetrahedra is our own derivation, tested on a box, a turned box and a tetrahedron.
- Error limit of a sine polynomial (2^-58, degree 13): https://www.netlib.org/fdlibm/k_sin.c , free use with its notice : extract. We use our own Taylor numbers.
- Propeller: static coefficients of an APC Slow Flyer 9 × 4.7. https://m-selig.ae.illinois.edu/props/volume-1/data/apcsf_9x4.7_static_kt1032.txt : extract. The site asks for a citation and states no licence. Do not put the table in the repository. The definition CT = T/(ρ n² D⁴) is the usual one; on the site it is only in a picture that I did not read.
- Thrust and torque with the square of the speed, valid near hover: arXiv 1601.00733 and others: search result only.
- Servo STS3215, screw formulas, sheet states, orders, texts of the screen: five/moteurs.txt, ordres.txt, ecrans.txt and their drafts : read. The rotor inertia 0.022 to 0.026 kg·m² is inferred there, not on the sheet.
- Corrections of the cases: r12.txt and r13.txt : read.
- Repository at d617d28f, v0.622 : read. Design.Core/Commands/JointTree.cs and AddJointCommandHandler.cs:206 (loop refused); Design.Core/Queries/GetMassPropertiesQueryHandler.cs, MeasureCurve.cs, ISplitQueryHandler.cs, CheckPosesQueryHandler.cs; Design.Core/Persistence/DocumentFile.cs; Client.App/PhoneFiles.cs, ProjectFiles.cs, PhoneMeasure.cs; the gates; docs/CHARTER.md; docs/adr/0058, 0157, 0207; commit 442399c9 (26 files for one joint command).
- Air density low, normal, high: calculated with p/(287.05·T).

# VERIFIED BY THE CHECKER
- OWN CALCULATION, written apart from the draft (work/motion2/a.js to f.js, Node.js): cases 1, 2, 3, 5 to 16, 18, 19, 21 to 25, 27, 29, 31 to 33, 35, 37, 39, 40, 42, 48 and 50 by closed form, by Lagrange equations or by Runge-Kutta. All agree with the numbers of the sheet.
- OWN TEST of losses on 1 to 4 joints against the list of all states: 4,500 cases with eta back of 0 or more and 4,500 with holding screws inside the condition give one answer each, at most 109 sweeps. 4,500 cases with holding screws and no condition: 1,087 with no answer, 1,209 with several.
- OWN TEST of the driver: arm in 1 s with 1,024 steps, 365 torque jumps with the old form, 6 with the new form, same lag of 2.0459 degrees.
- RE-RUN of the scripts of the draft (t1 to t9, leg.js): all numbers of the draft come back. Cases 4, 17, 20, 26, 28 and 30 are confirmed by these scripts only, not by my own program.
- NOT RUN: cases 36, 38, 41 for one motor with several driven joints, 43 to 47 and 49. They are rules with an expected word or a planned test, not measured results.
- The lag of the overloaded leg is 20.9 degrees in the program of the draft and 20.8 in mine, with values from 20.75 to 22 for different steps. My own program lost its state at 24,576 steps for each cycle because its tolerance was absolute; the sheet now asks for a relative one.
- REPOSITORY at d617d28f, opened again: ADR-0207 items 1, 8, 10; the charter of before v0.623; ADR-0058:43; ADR-0157:61-63; ADR-0215 item 4; ADR-0276; ADR-0197; CLAUDE.md 107-108, 130-132, 175-176; the four gate files; JointRecord, JointTree, AddJointCommandHandler 203-206; ISplitQueryHandler; FieldSchema; commit 442399c9 with 26 files. All line references of the sheet are right.
- NOT OPENED in the repository: DocumentFile.cs, ProjectFiles.cs, HandlerCatalog.cs, DocumentFork.cs, PreviewDifferences.cs, CrossPlatformProbe.cs. The packages name them from the draft.
- WEB, opened again on 2026-12-23: MuJoCo computation page (first 100,000 of 176,257 characters: joint friction is part of its soft limits), Illinois propeller table (CT 0.1192 and CP 0.0484 at 6,026 turns a minute), BAM page (Apache-2.0, lists the STS3215, does not mention rotor inertia). The other sources were not opened again.
- Rotor inertia of the servo: not confirmed by a source that I opened. A simple estimate agrees with it: 2.0 g.cm2 for an iron rotor of 12 mm and 11 g. It stays supposed in the app.
- No file was changed outside the work folder. No download, no build, no engine code. The answers of the owner 64 to 74 were compared with the sheet, and no question is left for him.