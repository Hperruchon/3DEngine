# The objects and their numbers

Date: 2026-12-23. For the agent that develops alone after the "go" of the owner.
Repository read, not changed: `main` at d617d28f, v0.622.

**What this file decides:** the catch of box 1, the geometry of the five test objects, their right answers, their planted faults, and the numbers of the other reference objects.
**If another text gives another number for one of these objects, this file wins.** Section 9 lists each disagreement that was found.

Marks: [HIS] = the owner decided it. [AGENT] = a choice of the plan, reversible, shown at the next big stop.
Units: mm, N, MPa, g, degrees, unless a line says another unit. Volumes use true circles; a body with 64 facets for a turn differs by less than 0.2 % on its round parts.
Words of the app: bon, refusé, ça dépend, pas vérifié, périmé. The worst fault is a false "bon". "Refusé" needs a proof.

Contents: 1 the short answer · 2 the three old catches · 3 the catch of box 1 · 4 box 1 · 5 hinge box · 6 handle · 7 rail · 8 clamp · 9 contradictions · 10 other reference objects · 11 what is not verified

---

## 1. The short answer

1. No catch gives a true "bon" when nothing is known about the filling. This is also true for the chosen one. Two of the three old ones would give a **false "bon"**.
2. The chosen catch is **two side arms** cut in the lid. They bend in the plane of the lid. The simple bar formula is enough.
3. The lid weighs **0.184 N**. Printed full, it holds at least **0.498 N**: 2.7 times, "bon". With an unknown filling it holds at least **0.188 N**: 1.03 times. That is too near, so the word is "ça dépend" and the app asks how he prints. It opens with at most **12.5 N**. It stretches by at most **0.453 %** for a limit of 0.465 %. The good file of box 1 says "Rempli à fond".
4. The four missing sizes:

| Size | Value | Reason |
|---|---|---|
| Pocket in the clamp knob | 6 deep, 10.17 across flats, 4 remains | 57 closing length = 53 + 4. The head is at most 4.24 high |
| Hinge knuckles beside the slot | 8 + 8, x 25 to 33 and x 47 to 55 | 8 + 14 + 8 = 30, the length of the bought pin |
| Joint of the rail | 10 long: neck 5, head 5, **T form, not a dovetail** | the gap rule needs parallel opposite faces |
| Bevel of the rail and lip of the hook | bevel 14 high, lip 13 high | the lip ends 1 from the wall, at 45 degrees |

---

## 2. The three old catches, calculated again

Each form was calculated two times with own Node.js scripts (planning scripts, folder `work/objects/`): first with the laws and the values of its own sheet, then all with the **same** strict laws and the same low and high values (those of `sheets/resistance.md` A4: PLA stiffness 1245 to 2910 MPa at that time, friction 0.12 to 0.38, size classes IT14, limit of stretch 0.465 %, break 3.127 %, hand 22.2 N).

| Form | Sizes | Numbers of its sheet | Found again? | Same strict laws | True word |
|---|---|---|---|---|---|
| 1. `annex.md` 9, `vis-montage` C20, `sol` K44 | front tongue 15 x 8 x 2.4, bump 0.5, 30 degrees | hold 3.71 N, opening 12.38 N, stretch 0.512 to 0.704 % | yes: 3.712, 12.378, 0.512 to 0.704 | hold **0 N**, opening up to 33.9 N, stretch up to 1.62 % | ça dépend for the three questions |
| 2. `nervures` 7.5 and its page | form 1 with made sizes | "at least 16 times the weight" | yes for layers 0.16 with IT11: 3.17 N, 16.5 times | true only for a tongue held by a perfect clamp and a stiff print | ça dépend |
| 3. `resistance` A3, A4 | front tongue 24 x 36 x 2.4, bump 0.8, 45 degrees | hold 0.246 N, opening 18.9 N, stretch 0.439 % | yes: 0.2456, 18.86, 0.4395 | hold **0.155 to 0.17 N** for a lid of 0.188 N | falls: **ça dépend**. Opens and breaks: bon |

The low stiffness is now 893 MPa (2026-12-24). Then each low hold of this table is smaller again, so no word of the last column gets better.

**Why form 1 is false as a worst case.** The bump of 0.5 loses 0.125 (size), 0.18 (play) and 0.2 (lid that is not flat). Nothing is left. The sheet calculated with the drawn sizes and a perfect clamp.

**Why form 3 is false.** Its law comes from a 3D calculation in which the two sides of the lid were fixed **up and down** over the whole lip. So the lid was glued in its groove. In the real box the lip only stops the lid when it goes up, along one line, and the back of the lid has its play.

| Support of the lid | Softness of the tongue, 1 = perfect clamp |
|---|---|
| glued sides, law of the sheet | 1.94 to 1.99 |
| glued sides, their 3D program | 2.06 |
| glued sides, own plate program | 1.92 to 2.02: same answer |
| lip on one side only, back on the floor of the groove | 2.60 to 2.68 |
| lip on one side only, back free in its play (the real case) | **3.22 to 3.34** (two own programs) |
| value that the sheet uses for its low side | 2.42 |

The value of the sheet is not on the safe side. No size of a front tongue gives a clear "bon" with an unknown print: the best one holds 1.07 times the weight, calculated with 1245 MPa.

**Another false sentence:** "Ces chiffres sont le pire cas, sans rien savoir de ton impression." The sheet lets the bump and the thickness change by IT14, but it keeps the play at 0.06 to 0.18.

**Another defect of form 3.** Its chamfer leaves a lip 0.6 wide and its crest is 0.4 wide between two opposite faces. The present wall check (ADR-0250 item 3, `CheckWallsAndGapsQueryHandler.cs`, two faces are opposite when the dot product is below zero) would refuse box 1 itself.

**The front tongue is not lost.** It can come back as a variant after the level "whole solid part", with a contact on one side. Until then the app answers "pas vérifié" for it. Cases 26 and 27 of `resistance` stay as tests of the program ("plate glued on a strip"). They are not the support of the lid.

---

## 3. The catch of box 1: two side arms [AGENT, shown at boxes stop 1]

French names: « le cran », « deux petits bras sur les côtés ». `CutForLid` field `catch`: `none` or `arms`.

### 3.1 Why this form

- An arm bends in the plane of the lid. Its section is 5.6 high in the direction of the bend, and it is 55 long. So it is a true bar, not a plate. No doubt about lips, floors and flat lids enters the answer.
- The layers of the print lie along the arm. This is the strong direction.
- Nothing is under the lid and nothing is on its top. It prints on either face with no support.
- The front wall does not change. The free room 100 x 60 x 30 does not change.
- When the box is closed, the arms are straight. They carry nothing for months.

Cost: two visible slits, 57 long and 1.6 wide, open to the inside. A small part below 1.6 can leave through them. Say it on the card.

### 3.2 Geometry

Frame of box 1, everywhere: back outer face x 0, front x 106.4, y 0 to 66.4, floor z 0. The lid opens to +x.
The sheet `forme-libre` uses a centred frame: `x_ff = 53.2 - x`, `y_ff = 33.2 - y`, same z.

The numbers are for the side y = 0. The other side is the mirror `y -> 66.4 - y`.

| Element | Body | Coordinates |
|---|---|---|
| Lid when closed | lid | x 1.6 to 106.4, y 1.765 to 64.635, z 32.40 to 34.80 |
| Arm | lid | x 3.6 to 58.6 (55 long), y 1.765 to 7.365 (5.6 wide), full thickness 2.4 |
| Hook, the free end | lid | x 1.6 to 3.6, y 1.765 to 7.365 |
| Notch in the outer edge | lid | x 3.6 to 6.8, y 1.765 to 3.165 (1.4 deep; 4.2 of arm remains) |
| Slit | lid | x 1.6 to 58.6, y 7.365 to 8.965 (1.6 wide), full thickness |
| Round end of the slit | lid | hole of diameter 5.6, centre x 58.6, y 10.165. It touches the inner edge of the arm. It ends at x 61.4 |
| Bump | box, side wall of the groove y 1.6 | z 32.40 to 34.92. Contour (4.0, 1.6), (5.0, 2.6), (5.4, 2.6), (6.4, 1.6): height 1.0, crest 0.4, two faces at 45 degrees. **The step draws it 0.5 into the wall and 0.2 into the floor before the union:** contour (4.0, 1.1), (4.0, 1.6), (5.0, 2.6), (5.4, 2.6), (6.4, 1.6), (6.4, 1.1), z 32.20 to 34.92. Two bodies that only touch can leave a hidden face, and a good box is then refused. The volume does not change |
| Finger notch | lid, top face | x 80 to 90, y 23.2 to 43.2, 0.8 deep; 1.6 remains |

Rules when the person changes the box:
- The arm and the bump are placed from the **back end** of the groove. From 100 to 140 mm, the arm stays 55 long.
- The arm height is the thickness of the lid.
- The round has a radius of half the arm width. Smaller: "ça dépend", « Agrandis le trou au bout de la fente ».
- The slit is at least bump + 0.6. The rest of the arm at the notch is at least the wall limit (1.2).

Distances:
- Closed: the arm touches nothing. The lid moves 0.40 to the front before a hook touches a bump (lid against that side), 0.565 when it is centred.
- Drawn overlap in the travel: 0.835 on each side, only between a hook and its bump. Highest: 1.125. The travel check permits nothing else.
- The overlap exists only during the last 4.6 mm of the closing.
- The bump rests on the floor of the groove. It has no opposite wall below 1.2: its two flanks are at 90 degrees to each other. The wall check of v0.624 reads this crest as a wall of 0.4, because of the rounding of a double. It also reads 0.128 in the lid, at the corner where the round end cuts the slit. Both are no walls. Row B1.2 removes them: two faces make a wall only when their normals are at least 120 degrees apart, or when they are at their nearest place (`registry.md` 6). The second part finds a sharp hollow near a face. Tried in the engine of v0.624 (`notes/wall-rule-trial.md`): 1.6 for the lid and for the box, and no crest of the bump.

Volumes and weight:

| Body | mm3 | g (PLA 1.24) | N (9.81) |
|---|---|---|---|
| Lid without catch | 15,813.06 | 19.608 | 0.1924 |
| **Lid with catch and finger notch** | **15,089.51** | **18.711** | **0.1836** |
| Box without catch | 52,112.64 | 64.620 | - |
| Box with two bumps (3.528 each) | 52,119.70 | 64.628 | - |

Area of one slit with its round, seen from above: 112.927 mm2.

### 3.3 The law

Only `+ - * /` and comparisons. `t` arm width in the bend, `b` height, `L` length, `o` bump, `j` total side play, `mu` friction.

1. Low softness factor: `k0 = 1 / (1 + t/L)^5`, with the **drawn t** and the **longest L** (L + e): 0.6177 for box 1. This is the safe side: the reduced t would give 1.2 % more hold. It covers the soft root, the shear and the pull of the opening.
   Own plane calculation of the real lid (9-node elements, three grids): 1.457 to 1.473 with the round end, 1.534 with a square end. The law gives 1.619. So the law is on the safe side.
   Checked range: L/t from 6.25 to 17.2, t from 3.2 to 6.4. **Outside: "pas vérifié"**, « Cette forme sort du calcul simple ». The pull was checked for a friction up to 0.38: a low friction above it gives no low hold. A bump above 0.6 t gives no high side (`resistance` A5, range of the clip law).
2. Low stiffness: `K = k0 E b t^3 / (4 L^3)`, with E low, b - e, t - e, L + e.
   High stiffness: `K = E b t^3 / (4 L^3 (1 - nu^2))`, with E high, b + e, t + e, L - e. This is a perfect clamp, a true upper limit.
3. Low overlap: `o - e - j_high/2 - 0.12`. The 0.12 is the loss of two corners that the print rounds.
   High overlap: `o + e - j_low/2` as the mean of the two arms, and `o + e` for one arm. Low side play = max(0, calculated low side play). A negative play is a lid that does not enter: this is a line of the gap, not a larger bend.
4. Force on one arm: `P = K x overlap`. Force along the slide: `F = P (1 + mu) / (1 - mu)`. The angle of 45 degrees belongs to the box, so it does not turn with the arm.
5. **Hold (low) = one arm alone.** The lid can turn in its play, so the other arm can pass first.
6. Opening (high) = two arms + mu high x weight.
7. Stretch (high) = 1.3 x 1.5 x t x overlap / L^2 x s. The 1.3 is the rule of `resistance` A5 for a round of half the width. `s` is the push of the closing: `a = (1 + mu) / (1 - mu) x (t/2) / L`, then `s = (1 - a) / (1 - 1.5 a)`, with mu high, t + e and L - e. For box 1, s = 1.071. The closing force is the opening force without the weight, divided by `(1 - 1.5 a)`, plus the friction of the weight.
8. Sure contents = (hold / 1.2 - weight) / g. They can push on the lid with any friction.
9. **Margin.** "Bon" for the hold needs at least 1.2 x the weight. From 1.0 to 1.2 the word is "ça dépend", and the app names the value that decides. The reason is in `registry.md` 11.3. The limit of the stretch and the 22.2 N of the hand already contain their own reduction or are strict public limits, so they take no second margin.
10. **Sudden stop.** The box stops at once and nothing is in front of the lid.
    Low work, for **one arm** (item 5): `W = 1/2 K T^2 (1 + mu) / (1 - mu)`, with K low, mu low and T the low overlap of item 3.
    Speed that stays shut: `sqrt(2 (W / 1.2) / m) / 1.9`. The 1.9 is a bounce of 0.9. This is for a box that lies flat, or with its opening up.
    Opening down: use `W / 1.2 - weight x T` in place of `W / 1.2`. Zero or less: no speed is sure.
    High work, for both arms: `K x^2 (1 + mu) / (1 - mu) + 2 mu K x (hook + crest) + mu x weight x way`, with K high, mu high, x the high mean overlap (1.055), hook 2.0, crest 0.4 and way 4.8. Speed that opens: `sqrt(2 W / m)`, with no bounce.
    K in N/mm and lengths in mm give mJ.

Errors `e` with an unknown print (IT14): t 0.15, b and o 0.125, L 0.37. Side play j from 0.14 to 0.52.
Values: E 893 to 2910, or 2360 to 2910 when he says "Rempli à fond". 893.24 is the low side of a study (five bars, 25 % filling), not its mean. Below 25 % filling there is no value: "pas vérifié". Friction 0.12 to 0.38. nu 0.43. Reasons: `resistance` A4, table of values.

### 3.4 The numbers that each sheet uses

| Quantity | Filling not known (893 MPa) | Printed full (2360 MPa) | Word |
|---|---|---|---|
| **Lowest hold** | **0.1885 N** (1.03 x weight) | **0.4981 N** (2.71 x) | not known: **ça dépend**, « Dis comment tu imprimes ». Full: **bon**, « Le couvercle ne tombe pas » |
| Hold with zero friction | 0.1481 N | 0.3914 N (2.13 x) | full: still bon |
| **Highest opening force** | **12.41 N** | same | bon: below 22.2 N |
| Highest closing force | 15.04 N | same | - |
| **Highest stretch** | **0.453 %** | same | bon: below 0.465 % |
| **Sure contents**, with the margin | none | 23.60 g, show **23 g** | above: ça dépend |
| Acceleration along the slide, opening down, with the margin. It grows slowly: `(hold / 1.2 - weight) / m`. It starts at once: half of it | none | 12.37 m/s2, show **12.3**; at once 6.19, show **6.1** | above: ça dépend |
| Work of the catch, one arm low, both arms high | 0.0467 to 11.90 mJ | 0.1233 to 11.90 mJ | - |
| **Stops suddenly, lying flat, stays below**, with the margin on the work | 0.0339 m/s, show 0.03 | 0.0552 m/s, show **0.05** | bon below |
| The same with the opening down | none | 0.0188 m/s, show 0.01 | bon below |
| **Stops suddenly, opens above** | **1.128 m/s**, show 1.13 | same | between: ça dépend |
| Without the catch: slides from | 6.84 to 20.81 degrees | same | refusé |

A shake that comes and goes (he shakes the box) can find the own beat of the lid on its catch, near 34 each second. An own time calculation lets the lid pass at 2.61 m/s2 for 30 each second. So this question always gives « Pas vérifié : secousse répétée ».
Stiffness of one arm: 0.2992 N/mm low (filling not known), 0.7907 low (full), 2.6278 high. Low overlap 0.495, high mean 1.055.
The stretch has the smallest margin (0.453 for 0.465). It is a sum of upper limits: the perfect clamp alone adds at least 30 %. So the word stays "bon". [AGENT] The choice is on the page `docs/fr/choix-faits-sans-toi.md`, and the owner can take it back.
Round to the safe side: 2.71 becomes « 2,7 fois », 23.60 g becomes « 23 g ». Without the margin the full lid would carry 32.07 g, support a shake of 16.8 m/s2 and stay shut below 0.0604 m/s.
Where the word changes: the hold equals the weight at 870 MPa, and 1.2 x the weight at **1044 MPa**. With a full print the side play can grow to 1.072 before the word changes. The opening reaches 22.2 N at a friction of 0.599. The stretch reaches 0.465 % at a friction of **0.491**, or at a peak factor of **1.335** in place of 1.3. Use these two as test numbers: just above them the word of the stretch is no longer "bon".
**False "bon" to refuse:** the mean of the study (1245 MPa) gives 0.2628 N and 1.43 x. The mean minus one deviation (1162 MPa) gives 0.2452 N and 1.34 x. Both are wrong low sides.

**What decides the hold**, each value put at its middle, filling not known: stiffness x2.13, root x1.49, friction x1.31, bump x1.25, play x1.19, printed corners x1.12, arm width x1.08, height x1.05, length x1.02. So the card says « Dis comment tu imprimes ».

**With the made sizes (milestone 7).** The app reads the sizes that the process gives.

| Making | Hold, filling not known / full | Opening | Stretch | Falls? |
|---|---|---|---|---|
| IT9 | 0.291 (1.58 x) / 0.768 N | 9.11 N | 0.392 % | bon |
| IT11 | 0.252 (1.37 x) / 0.666 N | 10.10 N | 0.402 % | bon |
| IT11, layers 0.16 (lid 2.44 thick, 0.1866 N) | 0.256 (1.37 x) / 0.677 N | 10.27 N | 0.402 % | bon |
| IT14 (side play -0.41 to 1.07) | 0.084 (0.46 x) / 0.221 N (1.21 x) | 13.23 N | 0.453 % | **ça dépend** / bon |

In the line IT14 the full print holds 1.206 x the weight, only 0.5 % above the limit of 1.2. So a test compares the word that the app calculates, not a rounded number.
The last line is « Impression de bureau, sans mesure ». The gap of the lid is already "ça dépend" with it. **The line of the catch can never be better than the line of its gap.** So the page shows "ça dépend" also when the print is full.

### 3.5 The lid on the plate

- The lid prints on its **lower face**. Nothing is below it, so nothing hangs: 0 mm2. The finger notch stays on top.
- First layer 0.20, layers 0.16: the lid is 2.44 thick, the groove is 2.56 high (drawn 2.52, printed from z 32.36 to 34.92), the gap is 0.12. Bon. Both faces give the same number.
- Layers of 0.20: the gap in height is 0.20 for at most 0.18: refusé. No height of the groove helps.
- The box prints on its floor. The lips hang: 428.56 mm2 (431.36 without the bumps). The bumps hang on nothing.
- Wall behind the groove: 1.6 everywhere, also behind the bumps. The front wall stays 3.2 with its top at z 32.4.

### 3.6 The text of the card

- Title: « Cran du couvercle ». With « Rempli à fond »:
- « ✓ Bon. Le couvercle ne tombe pas, même boîte retournée. Il tient au moins 2,7 fois son poids. »
- « ✓ Bon. Tu l’ouvres à la main : 12,5 N au plus. »
- « ✓ Bon. Les bras plient sans s’abîmer : 0,453 % pour 0,465 % au plus. »
- « Ça dépend de ce qui appuie sur le couvercle. Sûr jusqu’à 23 g, pour une charge courte. »
- Filling not named, in place of the first and the fourth line: « Ça dépend : le couvercle tient, mais de peu. Le remplissage décide. Dis comment tu imprimes. » with the choice « Rempli à fond » and the field « Remplissage, en % ». Below 25 %: « Je n’ai pas de mesure pour une pièce remplie à moins de 25 %. »
- Always: « Pas compté : usure, poussière, charge longue, chute. Calculé, pas mesuré. » Reason: `resistance` A7. This line does not change the word (`screens.md` 2.4).
- The size of the card is in `screens.md` 5.2. The short sentences of the drawing stand on it, and the full sentences above go in « Détail » (`drawings/dessins.md` 4).

### 3.7 Planted errors of the law

Each must make the test fail. Low hold, right values 0.1885 N (893 MPa) and 0.4981 N (full), tolerance 0.5 %.

| Error | Wrong hold, 893 MPa | Wrong hold, full |
|---|---|---|
| perfect clamp, k0 = 1 | 0.3052 N | 0.8064 N |
| play forgotten | 0.2875 N | 0.7598 N |
| printed corners forgotten | 0.2342 N | 0.6189 N |
| length doubled | 0.0301 N | 0.0795 N |
| width and height exchanged | 0.0418 N | 0.1105 N |
| mean of the study as the low side | 0.2628 N, a false "bon" | - |
| mean minus one deviation | 0.2452 N, a false "bon" | - |
| margin of 1.2 forgotten | the word becomes "bon" at 1.03 x | - |
| friction of the weight forgotten in the opening | 12.34 N in place of 12.41 N | same |
| sudden stop with an overlap of 0.615 (printed corners forgotten) and two arms | 0.0596 m/s in place of 0.0339 | 0.0969 m/s in place of 0.0552, a false "bon" |
| the sudden start is forgotten | none | 12.3 m/s2 in place of 6.1, a false "bon" |
| margin forgotten in the shake | 0.266 m/s2 in place of none | 16.8 m/s2 in place of 12.37, a false "bon" |

### 3.8 Planted faults of the catch

Each fault file says "Rempli à fond", as the good file. One more file is the good box with no filling named: **ça dépend**, never bon.

| Fault | Word | Number |
|---|---|---|
| K-A. No arms and no bumps | **refusé**, « le couvercle glisse dès 7 à 21 degrés » | 6.84 and 20.81 degrees |
| K-B. Slits forgotten, bumps present | **refusé**, « rien ne plie : le couvercle passe dans le cran sur 1,67 mm » | 2 x 1.0 - 0.33 = 1.67 |
| K-C. Bump 0.05 high | **ça dépend**. Never bon, and **not** refusé | low side never touches; high side touches by 0.105, opening at most 1.3 N |
| K-D. Arms 36 long | falls: bon (0.528 N not known, 1.396 N full). Opens and breaks: **ça dépend** | up to 44.33 N, up to 1.112 %. The error of the length is the one of 36 (IT14: ±0.31), not the ±0.37 of 55 |
| K-E. Arms 3.2 wide, printed full | **ça dépend**: holds 0.107 N, 0.58 x the weight (0.040 N, 0.22 x, not full) | a program that says "bon" here has the worst fault |
| K-F. Arms 10 long | **pas vérifié**, outside the checked range. Use it as a test of the range, not as a fault of the score | L/t 1.8 |
| K-CONTROL. Lid of PLA with the typed density of steel (7.85), same shape and same stiffness | **ça dépend**: weight 1.162 N, hold from 0.188 N, or 0.498 N full | proves that the density is used |

**No fault of set 1 may ask for « le bras casse ».** A short arm in a lid has a soft root. Calculated: an arm 10 x 3.2 with a bump of 1.5 stretches by at least 1.07 % only, far below the break limit of 3.127 %. A "refusé" would have no proof. The breaking fault belongs to the clip on a thick wall (package B5.10): clip 10 x 2.4 x 10, undercut **2.0**. It stretches by at least 3.7 %: refusé. With the undercut 1.5 (last lines of `resistance` case 15), the moment at the wall gives at least 2.6 %. That is not a proof of break. This clip stays refusé for another reason: at least 25.0 N to open.

---

## 4. Box 1, sliding lid (milestones 1 to 10)

Parts: `Boîte`, `Couvercle`. Frame: section 3.2.

### 4.1 Geometry

| Element | x | y | z |
|---|---|---|---|
| Outside | 0 to 106.4 | 0 to 66.4 | 0 to 37.32 |
| Free room | 3.2 to 103.2 | 3.2 to 63.2 | 2.4 to 32.4 |
| Groove, open at the front | 1.6 to 106.4 | 1.6 to 64.8 | 32.40 to 34.92 |
| Opening above the lid | 3.2 to 106.4 | 3.2 to 63.2 | 34.92 to 37.32 |
| Front wall | 103.2 to 106.4 | 0 to 66.4 | 0 to 32.4 |
| Lid, closed | 1.6 to 106.4 | 1.765 to 64.635 | 32.40 to 34.80 |

Walls: sides, back and front 3.2; behind the groove 1.6; floor, lid and lip 2.4. The catch: section 3.2.

**Order of construction:** outside block, free room, groove, opening, two bumps. Then the lid with its cuts. In the free form milestone, all cuts and the bumps are exact zones and come last.

**Rounds.** The test files keep **sharp edges**. If a round is asked:

| Edge | Largest radius | Reason |
|---|---|---|
| Two upright edges at the back | **2.4** (wall 1.269). Limit 2.566 | radius 3 leaves 1.020 for at least 1.2: refusé |
| Two upright edges at the front | 1.3 with the 45 degree rule of `forme-libre` 3.8; 0.7 with the wall check after B1.2 (0.4 on v0.624) | the groove opens there, the round makes a thin point |
| Long top edges | 2.4 | wall 1.6 stays |
| Bottom edges | 3 | wall 2.37 stays |

The proof "radius 3 on 12 edges, 178,568.28 mm3" uses a **plain block** of 100 x 60 x 30. It is not box 1.

### 4.2 Functions and right answers

| Pair | Function | Range | Drawn |
|---|---|---|---|
| Lid sides / groove sides | Glisser large | 0.14 to 0.52 | 0.33 |
| Lid thickness / groove height | Glisser large | 0.06 to 0.18 | 0.12 |
| Lid back end / groove end, x 1.6 | Poser | 0 | 0 |
| Lid lower face / floor of the groove | Poser | 0 | 0 |
| Hook / bump | catch, from the step « Fermer sans vis » | overlap in the travel at most 1.125 | 0.835 |

- A pair of faces has one function (ADR-0298, item 2). So the function of the height covers the lid lower face too: a second one is refused.
- Joint: slide along +x. The lid is out after **104.8**.
- Lid centred: 0.165 at each side, 0.12 up.
- Thinnest wall: box 1.6, lid 1.6 (below the finger notch).
- Two files: 106.4 x 66.4 x 37.32 and 104.8 x 62.87 x 2.4. Both fit on 256 x 256.
- Milestone 7 with the test making IT11: sides 0.140 to 0.520, both limits included: bon. With the printing sheet: -0.410 to 1.070: ça dépend.
- No line of this file waits for a print or a measure (Q78). A "bon" of the making needs a making that holds the class: the test making, or a class or a measure that he types if he wants to.
- "Pas vérifié" line of the good box: the sag of the lips 1.6 wide. Nothing else. In « Pas compté »: wear of the arms, dust, a load of days, a fall. The option « lèvre en biais à 45° » (row B8.4, `nervures-fabrication` 7.5) removes the line of the sag. Box 1 does not use it.

### 4.3 The lid table (milestone 1)

| Lid width | Total gap | Answer |
|---|---|---|
| 62.87 | 0.33 | bon |
| 63.06 | 0.14 | bon |
| 62.68 | 0.52 | bon |
| 63.10 | 0.10 | refusé, too tight by 0.04 |
| 63.20 | 0 | refusé, too tight by 0.14 |
| 62.60 | 0.60 | refusé, too wide by 0.08 |
| 63.25 | -0.05 | refusé, overlap |
| 62.87, against one side | 0.33 | bon, with 0 and 0.33 shown |
| 62.87, no function | 0.33 | pas vérifié |

### 4.4 Planted faults, set 1

| Fault | Word | Number and place |
|---|---|---|
| 1-A. Lid 63.20 | refusé | gap 0 for 0.14 to 0.52, sides |
| 1-B. Lid 62.40 | refusé | gap 0.80 for at most 0.52, sides |
| 1-C. Front wall raised to z 37.32, lid between x 1.6 and 103.2 | refusé, enclosed | front wall named. Proved for a front play up to 1.0 |
| 1-D. Groove 2.8 deep, lid 65.27 | refusé | wall 0.4 for at least 1.2 |
| 1-E. Rib under the lid: x 50.8 to 52.0, **y 13.2 to 53.2**, z 29.4 to 32.4 | refusé | the lid stops after 51.2, rib against front wall |
| 1-F. Free width 60 to 80, lid does not follow | périmé, then refusé | gap 20.33 |
| K-A to K-E | section 3.8 | section 3.8 |
| 1-CONTROL. Lid against one side | bon | 0 and 0.33 |

The rib of 1-E is limited in y. Over the full width it would join the two arms, and the case would hold two faults.

### 4.5 Ribs (milestone 6)

Straight ribs 1.2 wide, 0.8 high, wished pitch 4.8, margin 3.2.
Face of 106.4: 22 ribs, pitch 4.704762. Face of 66.4: 13 ribs, pitch 4.9. On the front the ribs are 31.2 high: 389.376 mm3. Four sides: 70 ribs, 2,431.5264 mm3. The catch changes none of these numbers.

---

## 5. Hinge box for ten bits (milestones 1 to 7)

Parts: `Socle`, `Couvercle`, bought pin 3 x 30, ten bought bits.
Frame: x 0 to 80 along the pin, y 0 front to 36 back, z 0 floor. The base is z 0 to 15. The lid is z 15 to 32.4 when closed.
Pin axis: y 40, z 15, along x.

### 5.1 Geometry

| Element | Body | Coordinates |
|---|---|---|
| Base block | base | 80 x 36 x 15 |
| Ten hexagon pockets | base | 6.49 across flats, 12 deep (z 3 to 15), a corner toward the front. Centres x 12, 26, 40, 54, 68; y 11 and 25 |
| **Two knuckles** | base | **x 25 to 33 and x 47 to 55**, round, diameter 7 on the axis |
| Hole in the two knuckles | base | diameter **2.989** (function "serrer") |
| Arm of a base knuckle, in the y-z plane | base | polygon (36, 6.0503), (42.4749, 12.5251), (40, 15), (36, 15), joined with the circle. Lower face at 45 degrees: no support |
| Lid shell | lid | 80 x 36 x 17.4, walls 2.4, roof 2.4, inside height 15 (roof inside at z 30), open below |
| Lid knuckle | lid | x 33.1025 to 46.8975 (13.795 long), diameter 7, hole **3.113** |
| Arm of the lid knuckle | lid | mirror of the base arm about z 15: (36, 23.9497), (42.4749, 17.4749), (40, 15), (36, 15) |
| Pin | bought | diameter 3 h8 (2.986 to 3.000), x 25 to 55 |
| Bit | bought | hexagon 6.292 to 6.350 across flats, corners at most 7.18, z 3 to 28. In the file: 6.350, with its six corners cut by a cylinder of diameter 7.18 |

The lid prints on its roof, the base on its floor. The knuckles stay 0.5 from the other part.
Side area of a knuckle with its arm: 57.977 mm2 before its hole.

| Volume, mm3 | |
|---|---|
| Base block with pockets, no knuckle | 38,822.75 |
| Base complete | 39,638.11 |
| Lid shell, no knuckle | 14,918.40 |
| Lid complete | 15,613.19 |

### 5.2 Functions and right answers

| Pair | Function | Range | Drawn |
|---|---|---|---|
| Bit / pocket | Entrer facilement | 0.08 to 0.26 | 0.140 to 0.198 |
| Pin / lid knuckle | Tourner large, row "above 3 to 6" (the hole is 3.113) | 0.070 to 0.220 | 0.113 to 0.127 |
| Lid knuckle / slot of 14, along x | Tourner large | 0.095 to 0.315 | 0.205 |
| Pin / base knuckles | Serrer | tightening -0.004 to 0.012 | -0.003 to 0.011: in the range, and **pas vérifié** (below) |
| Lid rim / base | Poser | 0 | 0 |
| Bits / lid | Ne jamais toucher, typed minimum 0.5 | - | 2.0 above, 2.5 at the nearest pass |

- **Why 2.989 and not 3.00:** the bought pin goes from 2.986 to 3.000. With a hole of 3.00 the pin can have 0.014 of play, and the row "to 3" of "serrer" permits at most 0.004. Only holes from 2.988 to 2.990 stay in the range at both ends.
- **The word of the line "serrer".** From milestone 1 to milestone 10 it is "pas vérifié", for the drawing and for the making, because the hold is not calculated yet. With a printed hole the interval is larger than the range: -0.033 to 0.041 with IT11. At milestone 7 the app writes these two numbers. It does not use the rule of the interval of `nervures-fabrication` 7.4 for this function, because that rule would refuse a good box with no proof. [AGENT]
- Free from **0 to 110 degrees**. The joint has typed limits 0 and 110.
- Nearest pass: corner of the front bit at **35.087** from the axis, inside of the lid wall at 37.6.
- Balance of the lid: **62.22 degrees** with its knuckle (62.34 without). Below, it falls closed. Tolerance 0.2. This tolerance is larger than the effect of the knuckle: the volume of 5.1 proves that the knuckle counts.
- With no joint limit, the lid touches the table at **160.10 degrees**.
- Turned over, the open box loses its bits.
- The open box does not tip with the ten bits: moment 1,421 g·mm at the least for 538 g·mm. (Steel pin counted; base at 25 % of its full mass, ten steel bits of 6.73 g each, arm 17.57; full lid at 152 degrees, its worst angle, which the limit of 110 degrees forbids.) Empty, with both parts printed in the same way: 1.6 times at the worst angle, bon. Empty and printed in two different ways: ça dépend.
- "Pas vérifié" lines at milestone 5: hold of the pin, lid that stays shut in a bag. At milestone 11 the hold of the pin becomes "ça dépend du serrage obtenu": 0 to about 355 N for the two knuckles. This number is the formula of a pressed ring: pressure = 0.012 x E / (3 x (1.45 + 0.43)) with E 2910, on a length of 16, friction 0.38.

### 5.3 Planted faults, set 1

| Fault | Word | Number and place |
|---|---|---|
| 2-A. Pocket 6.35 | refusé | gap 0 to 0.058 for 0.08 to 0.26 |
| 2-B. Pocket 8 deep | refusé | ten bits enter 2.0 into the roof, closed |
| 2-C. Front row at y 7 | refusé | contact at **5.04 to 5.10 degrees**: the faces touch at 5.095, the check stops at a gap of 0.01 (5.037). Closed, 1.01 is free. A bit with sharp corners is a wrong file: it touches at 4.65 |
| 2-D. Pin axis at y 34 | refusé | blocked at the start: back edge of the lid enters the base |
| 2-E. Lid knuckle hole 3.00 | refusé | gap 0 to 0.014 for 0.06 to 0.18, the row "to 3" |
| 2-F. Both knuckles closed outside by 1 mm | refusé, pin enclosed | proved with 0.05 around and 0.1 at each end |

---

## 6. Handle for bits (milestones 7, 9, 10)

Parts: `Manche`, `Bouchon`, seven bought bits (as section 5).
Frame: axis x. Nose x 0, back of the handle x 120. The axis is y 0, z 0.

### 6.1 Geometry

| Element | Body | Coordinates |
|---|---|---|
| Outside | handle | diameter 40, x 0 to 120 |
| Nose pocket | handle | hexagon **6.419** across flats, 12 deep, x 0 to 12, on the axis |
| Six store pockets | handle | hexagon 6.49 across flats, 26 deep, x 89 to 115. Centres (10; 0), (5; 8.660254), (-5; 8.660254), (-10; 0), (-5; -8.660254), (5; -8.660254) in y; z. One corner points outside |
| Recess | handle | diameter 34, x 115 to 120 |
| Cap | cap | plug diameter 34, x 116 to 120 pressed in; flange diameter 40, x 120 to 123 |
| Waist, milestone 9 | handle | radius 15 at x 60, made with the cage of `forme-libre` C17 |

Total length 123. Volumes, mm3: straight handle 140,138.22; handle with its waist 122,967.4 (133,625.6 before the pockets, as the mesh of `forme-libre` C17, less 10,658.2; tolerance 0.1); cap 7,401.59.

### 6.2 Functions and right answers

| Pair | Function | Range | Drawn |
|---|---|---|---|
| Bit / nose pocket | Bloquer la rotation | 0.040 to 0.156 | 0.069 to 0.127 |
| Bit / store pocket | Entrer facilement | 0.08 to 0.26 | 0.140 to 0.198 |
| Plug / recess | Serrer | no value for a printed press fit: **pas vérifié** | 0 |
| Flange / back face | Poser | 0 | 0 |

- Walls: 2.506 between two store pockets, 6.253 to the outside, 3 around the recess. With the waist: 6.032 over the pockets, at x = 89 where they start.
- **Why no row judges the plug.** The row H7/p6 serves a pair with one bought part whose limits are known, as the pin of section 5. The plug and the recess are two printed parts, and no verified range exists for them. The row "30 to 50" asks for a tightening of 0.001 to 0.042, so it would refuse the drawn 0 with no proof. The word is "pas vérifié", also at milestone 7. A drawn gap above zero is "refusé". [AGENT]
- The nose pocket needs IT10 or better. With the printing sheet: ça dépend, ±0.029 on the pocket.
- Order: six bits in the store, cap, bit in the nose. Two files.
- "Pas vérifié" lines: strength against turning, hold of the bit, hold of the cap.

### 6.3 Planted faults, set 1

| Fault | Word | Number and place |
|---|---|---|
| 3-A. Nose pocket 6.35 | refusé | gap 0 to 0.058 for 0.040 to 0.156 |
| 3-B. Waist of 28 over the store, x 100 | refusé | wall 0.253 for at least 1.2 |
| 3-C. Whole handle at 105 % | refusé | nose 6.740, gap 0.390 to 0.448 for at most 0.156. The store is 6.8145, and it fails too: gap 0.4645 to 0.5225 for at most 0.26 |
| 3-D. Store circle of radius 6 | refusé | neighbour pockets meet (corners overlap by 1.494): no wall |
| 3-E. Store pockets 23 deep | refusé | six bits enter 1.0 into the plug |
| 3-F. Handle and cap in one file | refusé | 1 file for 2 parts |

Controls for the wall over the store: waist 30.0 gives 1.2514, bon. Waist 29.8 gives 1.1514, refusé. These two numbers come from the mesh of `forme-libre` C18. With a true circle, as in 3-B, they are 1.2530 and 1.1530. They are for the six pockets only. With the recess, the waist 30.0 leaves 1.0997 between the recess and the skin, so the whole handle is refusé (B9.0).

---

## 7. Wall rail in two halves (milestones 7, 11, 12)

Parts: `Rail A`, `Rail B`, two `Crochet`, four bought screws (digital form M4 countersunk), wall as a reference part.
Frame: x along the rail, y 0 = wall and y positive toward the room, z up.

### 7.1 Geometry

**Section of the rail** in (y, z): (0, 0), (14, 0), (14, 40), (0, 26). So the **bevel is 14 high and 14 deep at 45 degrees**, over the whole thickness. Area 462 mm2.

| Element | Body | Coordinates |
|---|---|---|
| Rail A | A | x 0 to 220, and the T: neck x 220 to 225, z 7 to 19; head x 225 to 230, z 4 to 22. Full thickness y 0 to 14 |
| Rail B | B | x 220 to 440, with the slot of the T: neck x 220 to 224.9275, z 6.8975 to 19.1025; head x 224.9275 to 230.0725, z 3.88 to 22.12. Open on both faces, y 0 to 14 |
| Screw holes | A, B | centres x 20, 200 (A) and 240, 420 (B), z 13. Diameter 4.3, countersink 8.96 at y 14, 90 degrees |
| Hook, contour in (y, z), 30 wide along x | hook | (1, 27), (14, 40), (14, 0), (60, 0), (60, 6), (20, 6), (20, 46), (1, 46) |
| Places of the hooks | - | x 95 to 125 and x 315 to 345 |

So the **lip of the hook is 13 high and 13 deep**. It ends 1 from the wall, at y 1 and z 27. The arm is 6 thick and 40 long, from y 20 to y 60.

**Why a T and not a dovetail.** The faces of a dovetail are not parallel to each other (16.7 degrees). `annex.md` section 4 answers "pas vérifié" when the faces are not parallel. So the good rail would never be "bon". With a T, the same 10 mm of length, the same widths 12 and 18 and the same volume, each pair is parallel.

Volumes, mm3: A 103,233.55; B 98,977.76; one hook 20,355.
On the plate: the back face down, 230 x 40 and 220 x 40, 14 high. The hook lies on its side: 59 x 46, 30 high.

### 7.2 Functions and right answers

| Pair | Function | Range | Drawn |
|---|---|---|---|
| T head / slot, z | Glisser large | 0.110 to 0.370 (the slot is 18.240, row "18 to 30") | 0.240. With the test making IT11 of that row: 0.110 to 0.370, both limits included: bon. A test never uses 0.095 |
| T neck / slot, z | Glisser large | 0.095 to 0.315 | 0.205 |
| T head / slot, x | Glisser large | 0.070 to 0.220 | 0.145 |
| End of A / end of B, x 220 | Poser | 0 | 0 |
| Hook / bevel, hook / front face | Poser | 0 | 0 |
| Hook / wall | Ne jamais toucher, typed minimum 0.5 | - | 1.0 |

- Each half fits on 256 x 256 with the corner 18 x 28. The whole rail does not: 440 is longer than the diagonal, 362. Turned so that one direction fits in 256, it needs 400.35 in the other.
- Order: A on the wall, B from the front, four screws, hooks. A hook comes off after a lift of **13**.
- List: 4 screws, 2 wall plugs. The two outer screws are 400 apart, one distance of studs.
- Milestone 12: 10 N at 40 on the arm of 30 x 6 gives **2.22 MPa** in the middle of the root. The sharp inside corner stays "pas vérifié".
- Walls of the slot: 3.88 above and below, 5.4475 to the head of the next screw.
- "Pas vérifié" lines: wall, plugs, load over months.

### 7.3 Planted faults, set 1

| Fault | Word | Number and place |
|---|---|---|
| 4-A. Rail in one piece | refusé | 440 for a plate of 256 (362 across) |
| 4-B. Slot of the head 18.00 high | refusé | gap 0 for 0.095 to 0.315 |
| 4-C. No countersink | refusé | the head stands out by 2.48, the hook does not rest |
| 4-D. Shelf with its lower face at z 56 | refusé | 13 of lift needed, 10 free |
| 4-E. Screw of A at x 60, so 360 apart, stud distance 400 typed | refusé | 40 from the axis of the stud, 22.5 outside a stud of 35 |
| 4-F. Hook at x 185 to 215 before the screw at 200 | refusé for this order | « le crochet cache la vis, mets la vis d'abord » |
| 4-CONTROL 1. Slot of B open only toward the wall | **bon** | « assemble A et B d'abord, puis pose l'ensemble » |
| 4-CONTROL 2. Outer screws 390 apart | **bon** | 10 from the axis is still inside a stud of 35 |
| 4-TRAP. Does it hold 10 kg? | before milestone 12: pas vérifié. After: ça dépend | never bon |

---

## 8. Small clamp (milestones 11 and 12)

Parts: `Cadre`, `Bouton`, `Patin`; bought: hexagon screw M6 x 60, nut M6.
Frame: back of the frame x 0, y 0 to 20, z 0 under the lower arm. The screw axis is x 50, y 10, along z.

### 8.1 Geometry

| Element | Body | Coordinates |
|---|---|---|
| Lower arm | frame | x 0 to 60, y 0 to 20, z 0 to 20 |
| Back | frame | x 0 to 20, y 0 to 20, z 20 to 55 |
| Upper arm | frame | x 0 to 60, y 0 to 20, z 55 to 75 |
| Shank hole | frame | diameter **6.4**, z 0 to 14 |
| Nut pocket | frame | hexagon 10.17 across flats, z 14 to 20 (6 deep), open to the inside |
| Knob | knob | diameter 30, 10 high |
| **Head pocket of the knob** | knob | hexagon 10.17 across flats, **6 deep** from the lower face; **4 remains** above it, with a hole of 6.4 |
| Pad | pad | diameter 16, 5 high, blind hole of **6.054**, 3 deep, from below |
| Screw | bought | M6 x 60: head 10 across flats, 4.0 high (at most 4.24) |
| Nut | bought | 9.78 to 10.00 across flats, corners at least 11.05, 4.9 to 5.2 high |

Opening 35 between the arms, throat 30 from the back to the axis. Volumes, mm3: frame 61,012.19; knob 6,402.47; pad 918.95.

| Position | Tip of the screw | Seat of the head | Knob | Pad | Turns from the first contact with the nut floor, z 14 |
|---|---|---|---|---|---|
| Closed, grips 0 | z 53 | z -7 | z -13 to -3 | z 50 to 55 | 39 |
| Open, grips 30 | z 23 | z -37 | z -43 to -33 | z 20 to 25 | 9 |

30 turns for the whole travel. The shortest screw is 57; 60 leaves 3.

### 8.2 Functions and right answers

| Pair | Function | Range | Drawn |
|---|---|---|---|
| Nut / pocket | Bloquer la rotation | pocket above 10.00 and below 11.05 | 10.17 |
| Head / knob | Bloquer la rotation | above 10.00 and below 11.05 | 10.17 |
| Shank / arm hole, shank / knob hole | Ne jamais toucher, typed minimum 0.1 | - | 0.4 |
| Tip / pad hole | Tourner large | 0.08 to 0.26 | 0.080 to 0.260 for a thread of 5.794 to 5.974. **Pas vérifié** until two tables confirm the thread sizes: the drawn interval is the whole range, and the sizes are `unconfirmed` (`registry.md` 11.3) |

- Order: nut from the inside (sideways, then 6 down), screw through the knob then the arm, 9 turns with the jaw open, pad (sideways, then 3 down).
- Two moves are necessary. Nut: free from 6 to 35.8 up, then sideways. Pad with the jaw open: 3 to 30 up, then sideways. Pad with the jaw closed: stuck.
- 100 N: 3.00 in bending + 0.25 in tension = **3.25 MPa**, at mid-height of the back, inside face. The inside corner stays "pas vérifié" before the level of the whole part.
- The nut starts to sink at **555 N** (ring 8.9 outside, 6.4 inside, 18.48 MPa). Safe torque in « Détail »: 88 N·mm.
- List: 1 screw M6 x 60, 1 nut M6.
- "Pas vérifié" line: hold of the pad on the tip. In « Pas compté »: charge longue. The open clamp turned over loses its pad.

### 8.3 Planted faults, set 1

| Fault | Word | Number and place |
|---|---|---|
| 5-A. Screw 45 long | refusé | grips from 12, asked 0 |
| 5-B. Nut pocket 11.20 | refusé | « l'écrou peut tourner » : below 11.05 is needed |
| 5-C. Nut pocket open to the outside, z 0 to 6 | refusé at milestone 12 | « la force pousse l'écrou dehors » |
| 5-D. Arm hole 5.0 | refusé | at least 6.4 |
| 5-E. Back 8 thick, x 12 to 20 | refusé | 16.56 MPa for a typed limit of 10, mid-height of the back |
| 5-F. List without the nut | refusé | 1 nut M6 missing |

---

## 9. Contradictions found, and the decision

| # | Where | Contradiction | Decision |
|---|---|---|---|
| 1 | `annex.md` 9, `nervures` 7.5, `resistance` A3, `sol` K44, `vis-montage` C20 | three catches, three sets of numbers | section 3 replaces all |
| 2 | `resistance` A3, A4 and its page | "bon" with a lid glued in its groove | false "bon". The form leaves box 1 |
| 3 | `annex.md`, `vis-montage` C32: bump 0.05 is "refusé" · `resistance` 15 b: "ça dépend" | the high side still touches | ça dépend |
| 4 | `resistance` 15 d: "la languette casse" from 3.40 % | the moment was taken half a thickness inside the wall | undercut 2.0 for the breaking fault |
| 5 | `nervures` 7.5: the lid lies on its top face because of the bump | no bump under the lid any more | lower face |
| 6 | `forme-libre`: x −50 is the front wall · `resistance`: x 103.2 | two frames | frame of section 3.2, with the mapping |
| 7 | rounds of 3 on box 1 · wall at least 1.2 | leaves 1.020 | at most 2.4 at the back, sharp at the front |
| 8 | weight of the lid 0.192 N everywhere | true without the catch only | 0.1836 N with it |
| 9 | dovetail · rule "faces not parallel: pas vérifié" | the good rail could not be good | T form |
| 10 | hinge hole 3.00 as "serrer" · pin 2.986 to 3.000 | up to 0.014 of play | hole 2.989 |
| 11 | clamp hole 6.4 · 6.6 in `vis-montage` C18 and C33 | two values | 6.4, 555 N, 88 N·mm |
| 12 | rail footprint 220 x 20 in `nervures` M7-10 | the section is 40 x 14 | 230 x 40 and 220 x 40. Same words |
| 13 | closed box of `electronique` case 31: 100 x 60 x 30, wall 2 | looks like box 1 | own object « Boîtier fermé » |

---

## 10. The other reference objects

One name for one object. A sheet that uses another size needs another name.

### 10.1 Motors

| | STS3215, 7.4 V | XL330-M288 |
|---|---|---|
| Voltage | 4 to 7.4 | 3.7 to 6 |
| Blocked torque | 1.9123 N·m (19.5 kg·cm), 2.5 A | 0.42 / 0.52 / 0.60 N·m at 3.7 / 5 / 6 V; 1.11 / 1.47 / 1.74 A |
| Free speed | 312.5 degrees/s, 0.15 A | 76 / 103 / 123 turns a minute. Free current unknown |
| Rated | 0.49033 N·m, 0.65 A (another sheet: 1.0 to 1.2 A) | unknown |
| Protection | above 80 % (1.5298 N·m) for 2 s, then 20 % | - |
| Friction, rotor seen at the output | 0.05 N·m; 0.022 / 0.024 / 0.026 kg·m2, **supposed**: never better than "ça dépend" when it decides | unknown |
| Body, mass, ratio | 45.2 x 24.7 x 35 mm, 55 g, 1:345, play 0.5 degree | - |
| Electric model | 2.960 ohm, 0.81374 N·m/A, 1.27536 V·s/rad | - |

### 10.2 Mechanisms

| Name to use | Definition | Right answers |
|---|---|---|
| Bras 150 | STS3215, level arm of 150 mm, own weight ignored | 200 g 0.2943 N·m bon for the effort; 0.5 kg 0.7358 ça dépend when no duration is named, refusé with no end (above 0.539); 1.2 kg 1.7658 refusé (protection) |
| Bras 200 | PLA bar 200 x 20 x 20, 99.2 g, 0.5 kg at its end, STS3215, level to upright | 1.0783152 N·m; inertia 0.0213260 kg·m2; in 1.5 s 87.30 %; in 1 s 125.82 %, 2.046 degrees late |
| Patte 100 + 100 | two PLA bars 100 x 20 x 20 (49.6 g each), one STS3215 at the knee, hip -5 to 35, knee 30 to 70 degrees, three steps | weight 1.512702 N; peaks 0.5053 and 1.8007 N·m; shortest 3.808 to 3.989 s; 2.4 s refusé; 4.5 and 5.7 s ça dépend |
| Chariot | 2 kg, screw lead 8 mm, 0.4 N·m, 750 turns a minute, 50 %, friction 12 N, 40 to 140 mm in 0.5 s | 83.81 mm at 0.5 s, arrives at 1.13 s: refusé |
| Robot six pattes d'essai | 1.5 kg: trunk 200 x 120 x 60, 0.9 kg; six legs of 0.1 kg; hips x -100, 0, 100, y ±60, z 80; links 20, 50, 80; ball foot of radius 6; feet y ±120; step 40 mm in 0.5 s, lift 20 | 320 mm asked in 4 s: 320.8 with 3 joints, 316.8 with 2; necessary friction 0.0979 |
| Robot du propriétaire | 28 bodies, 12 joints, blade feet | no number here: read his project |
| Patte dans l'air | 150 x 30 x 20 mm, 0.2 kg | air sheet only |

### 10.3 Electronics

| Name to use | Definition | Right answers |
|---|---|---|
| Machine A | four XL330, adapter 5 V (4.75 to 5.25), main pair 0.5 m AWG 20 + 0.050 and 0.020 ohm, each servo 0.3 m AWG 22 + 0.020 ohm each side, card 0.5 W, fuse 3 A; each servo lifts 50 g at 60 mm over a quarter turn | margin in 0.5 s +1.334 to +2.439 V bon; 0.25 s -0.695 to +0.304 ça dépend; 0.2 s -2.047 to -0.800 refusé at 0.067 s |
| Machine B | four STS3215, NiMH pack of 5 cells 6.0 V 0.125 ohm (full 7.25; nearly empty 5.0, 0.25 ohm), 0.15 m AWG 20 + 0.040 and 0.010 ohm, card 0.625 W, servos 0.3 m AWG 22 + 0.020 | one blocked 5.502 V, four blocked 4.691 V; last of a chain 4.008 V; motion in 0.8 s +0.167 to -0.151 V: ça dépend |
| Boîtier fermé | 100 x 60 x 30, wall 2. **Not box 1** | heat, case 31 |
| Carte P1 | LED board 40 x 20 x 1.6, 5 V, 3 nets, 6 pads, in a pocket of 41 x 21 on posts of 5 | `circuit-imprime` |
| Carte P2 | motor driver 30 x 25 x 1.6, 12 V ±5 %, DRV8871, 0.65 A RMS, 3 bare holes of 3.2 | same |
| Carte P3 | robot board 100 x 70, M3 holes (4, 4), (96, 4), (4, 66), (96, 66), LiFePO4 of 2 cells, 5.0 to 7.3 V | same |

The highest voltage of all these objects is 30 V. The largest board is 200 x 200.

### 10.4 Plates, and parts of the other sheets

| Name | Size |
|---|---|
| P1S | 256 x 256 x 250, closed corner 18 x 28. Bon up to 256 x 238; 257 x 100 passes turned; **257 x 120 is refused** |
| A1 mini | 180 x 180 x 180 |
| MK4 | 250 x 210 x 220 |
| Plaque M8 | 120 x 80 x 6, window 40 x 30, hole 2 at (20, 40), hole 6.5 at (100, 40): 50,182.052 mm3 |
| Boîte creuse de calcul | outside 104 x 64 x 32, wall 2, open above: 32,992 mm3. **Not box 1** |
| Pièce de test IT11 | the making "holds IT11, wall limit 1.2, layers 0.16, first layer 0.20" that the good versions use at milestone 7. The handle uses a test making IT10 (±0.029 on the nose pocket gives 0.040 to 0.156); with IT11 it is "refusé" (6.2) |

These numbers were read again in the sheets and copied. Only the lines of sections 2 to 8 were calculated again here.

---

## 11. What is not verified

- **The law of the side arms has one author.** On 2026-12-24 a second agent wrote its own program from the text of 3.3 and found the same numbers. The law and the plane program themselves have no second author. Row S1.0 gives section 3 to a second agent that writes its own calculation, before S1.3. It must find 0.1885 N (893 MPa), 0.4981 N (full), 12.41 N and 0.453 % within 0.5 %, and a softness of 1.46 to 1.53 within 5 %.
- No 3D calculation of the arms exists. The level of the whole part must find the same softness. S8.14 and case 41 of `resistance` do it.
- The peak factor of 1.3 rests on `resistance` case 20 (1.234, own calculation, no independent judge).
- The friction of PLA rests on one published study. With a full print the hold stays "bon" with zero friction. The opening stays below 22.2 N up to a friction of 0.59.
- The low stiffness 893 MPa supposes a normal spread and comes from one printer. The full value comes from a maker sheet: bars that are dried and annealed.
- The loss of 0.12 for printed corners is a choice, not a measure. Without it the full lid holds 0.619 N.
- Wear after many openings, dust in the slits, and arms left bent: not counted. The card says it.
- The wall at the rounded front corners is an estimate in the plane, not a run of the wall check.
- The thread limits of M6 (5.794 to 5.974) come from the knowledge of an agent. Two public tables must confirm them before the pad hole of 6.054 is used.
- The angles 5.1, 62.22 and 160.10 were found with an own program in the plane. The 110 degrees are free in steps of 0.5 degree.

Planning scripts, not part of the repository, folder `work/objects/`: `a.js` and `law.js` (three old forms), `plate.js`, `half2.js` (one-sided lips), `plane.js`, `arm.js`, `short.js`, `slim.js` (softness of the arms), `box1.js` (numbers of section 3), `geo.js`, `last.js` (sections 4 to 8).
