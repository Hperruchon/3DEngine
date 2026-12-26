STRENGTH: LEVEL 1 BIS (BAR, PLATE, CATCH) AND LEVEL 5 (WHOLE PART)

Units: mm, N, MPa, g. Degrees only on the screen.
Origin of the numbers: small Node.js programs of the planning phase, in the planning folders work/strength and work/strength-check, not part of the repository. They are test programs. Do not copy them into the engine.
Each technical decision here is reversible. The reason is beside it.
Words of the app: bon, refusé, ça dépend, pas vérifié, périmé. The worst fault is a false "bon".
Start condition: no code before the whole plan is finished and the owner gives his "feu vert" (answers 59 B and 64 B).

=====================================================
PART A. LEVEL 1 BIS (early, with the boxes, milestone 5c)
=====================================================

A1. WHAT THE PERSON GETS
- He adds a catch to a lid, or taps a thin part (clip, rib, wall, shelf). The app answers with no print:
  1. "Le couvercle tombe ?"
  2. "Je peux l'ouvrir à la main ?"
  3. "Ça casse quand ça plie ?"
  4. "Combien je peux poser dessus ?"
- Each answer has a low value, a high value, one word, and the value that decides.
- Everything works by hand. The assistant uses the same queries and never blocks.

A2. THE WHOLE TOOL (the number is the order of construction)
1. Catch of a sliding lid: hold, opening force, strain, sure mass of the contents. (1)
2. Bar held at one end, force at the other end or spread. (1)
3. Clip of a snap box: the catch law with a thick body behind the root, plus the pushing force. (2)
4. Bar on two supports, resting or held, force in the middle or spread. (2)
5. Rib: a bar with a T section. The section is measured, not guessed. (2)
6. Thin wall or lid: plate with four resting edges, four held edges, two edges, one edge. (3)
7. Bar in compression: Euler load, low and high end condition. (3)
8. List of the thin zones of a part, each with "Calculer". (3)

A3. THE CATCH OF BOX 1
See objects.md section 3.2: two side arms cut in the lid, 55 long and 5.6 wide. They bend in the plane of the lid. Each one passes a bump of 1.0 on the side wall of the groove. That file holds each size, each number, each text and each planted fault. This sheet repeats a number only where a case needs it.
Variants:
- "Printed full", then a clip outside the room, a screw or a hinge: the app proposes them in this order when the contents are too heavy.
- Front tongue (24 x 36 x 2.4, bump 0.8), the first form of this sheet: variant after level 5, "pas vérifié" until then. Reason: the first law came from a lid that was glued in its groove. With lips that push on one side only, the tongue is softer (3.22 to 3.34, not 1.94), and it holds 0.155 to 0.17 N for a lid of 0.188 N. The old "bon" was false.

A4. CALCULATION OF THE CATCH
The law, its formulas, its errors and its range are in objects.md section 3.3. Use that law and no other one. Outside its range (L/t from 6.25 to 17.2, t from 3.2 to 6.4): "pas vérifié", with the button of level 5. Two more rules stay in this sheet:
1. Pull of the lid at tilt t (0 = upside down and flat, 90 = opening side down): g [mL sin t + mc min(muC cos t, sin t)] - mu low (mL + mc) g cos t. The friction of the contents never exceeds what the slope asks. The slider "Pencher la boîte" uses it.
2. Sure mass = (low hold / 1.2 - weight of the lid) / g. This is safe at any place and with any friction, because the arms do not bend up or down. Not valid for the slanted lip (B8.4): there the contents bend the arms. See `nervures-fabrication` 7.5.
If the bump face locks itself (1 - mu tan a is zero or less): "Ne s'ouvre pas en tirant". Never show a negative force.
Own sine, cosine and tangent of Design.Values (made here, S1.3). No system function.

Low and high values, each with its reason:
| value | low | high | reason |
|---|---|---|---|
| E, filling not known (25 % or more) | 893 | 2910 | low: mean 1245.41 minus 4.203 x deviation 83.79, five bars, 95 % of the parts with 95 % confidence (`faits-a-confirmer` 3.2 A). High: maker sheet in bending, plus its spread. Below 25 %: no value, "pas vérifié" |
| E, "Rempli à fond" | 2360 | 2910 | maker sheet minus its spread |
| t (arm width), b (lid thickness), o (bump), L (length) | -0.15, -0.125, -0.125, +0.37 | +0.15, +0.125, +0.125, -0.37 | class IT14, for a desktop printer |
| j, total side play | 0.14 | 0.52 | "Glisser large" of the drawing. With a making: the made sizes (objects.md 3.4) |
| corners of the bump that the print rounds | 0.12 | 0 | choice, no measure |
| mu PLA on PLA | 0.12 | 0.38 | one published study, abstract only |
| strain that bends without damage | 0.465 % | | 0.42 x 31 / 2800: lowest strength on highest stiffness (2580 + 220) of the same tension test, x 0.7 (guide, one bend) x 0.6 (guide, many bends). The 2910 of the bending test is for forces only |
| strain at break | | 3.128 % | (76 + 5) / (2750 - 160) = 3.1274, sheet in bending. A high side is rounded up (B5.4). The older cases have 3.127 |
| opening by hand | | 22.2 N | 5 lbf, US access rule 309.4, strictest public limit found |
| density | 1.24 g/cm3 | | sheet |

Results for box 1: the table of objects.md section 3.4. In short, for a lid of 0.1836 N (18.711 g): opening at most 12.41 N for 22.2 N, stretch at most 0.453 % for 0.465 %. **Filling not known: hold 0.1885 N, 1.03 times: "ça dépend", and the app asks how he prints. Printed full: hold 0.4981 N, 2.71 times: "bon", sure contents 23 g.** The good file of box 1 says "Rempli à fond". No catch: the lid slides from a tilt of 6.8 to 20.8 degrees: refusé.
- With the start sheet of a desktop printer (IT14 on the side play) the word is "ça dépend", like the gap of the lid. The line of the catch is never better than the line of its gap.

Rule of the words. A question compares a low and a high effect with a low and a high limit.
- bon: the high effect is below the low limit. **Margin:** if the low limit rests on a value that was measured on another object than his (study or maker bar of a printed or worked material: stiffness, strength, friction), the low limit must be at least 1.2 times the high effect. Reason and exceptions: `registry.md` 11.3.
- refusé: the low effect is above the high limit. No margin here: a refusal needs a proof.
- else: ça dépend. Put each value at its middle, one at a time, and name the one that changes the answer most. For this hold with a filling that is not known: stiffness x2.13, root x1.49, friction x1.31, bump x1.25, play x1.19. "Root" is a limit of our calculation, not a choice of the person. So the card names the first value that he can change or measure: here the stiffness, "Dis comment tu imprimes".
- Always write "calculé, pas mesuré".
- Round to the safe side: 2.71 becomes "2,7 fois", 23.60 g becomes "23 g".

A5. BAR, CLIP, RIB: THE HELD END
- The held end is never a perfect clamp. Our flat calculation on a body at least 2 h thick gives an extra length of 0.35 to 0.38 h.
- Soft side: length L + 0.5 h and force x 0.9. Stiff side: length L and factor 1 / (1 - nu^2).
- Body behind the root thinner than 2 h: use the law of the side arms if the arm lies in the plane of the plate and in the checked range. A tongue that bends out of the plate, and all the rest: "pas vérifié".
- Strain factor at the root, bar between two round inner corners: 1.3 for a radius from 0.5 h to h. Calculated from L/h 5 to 40: 1.09 to 1.25 for radius 0.5 h, and 1.08 to 1.15 for radius h. So a larger radius gets no smaller factor. Smaller radius: "ça dépend", "Arrondis ce coin". Larger radius: "ça dépend" too, because nobody calculated one before S1.2. The review of S1.2 found a factor of 1.37 for radius 3 h at L/h 10: the round makes the part that bends shorter.
- **One corner only (S4.1).** When the other side of the bar goes straight on along the body, our flat calculation gives 1.31 to 1.37 for radius 0.5 h. So `CheckBending` uses 1.4 there. An arm of the lid of box 1 has this form, and the law of the side arms keeps 1.3. There the overlap is given and not the force. The held end gives way by 0.354 h or more, so the real force is smaller than the one of the clamp: 1.37 / (1 + 0.354 / 17.2)^3 = 1.29 at most in the range of the law (B5.6, TASK-1639).
- **Range of the clip law (S1.3).** The exact bar with the pull at its edge gives the first two conditions. High force and high stretch: the overlap is at most 0.6 h, because the pull of a deeper one makes the clip stiffer than the clamp. Low force: `(F / P) (0.75 h - 1.2 u) / L` is at most 0.11, because the pull makes a short clip softer than the 0.9. F / P is the force along the slide over the force across. L/h from 5 to 40 for the high side, as for the factor 1.3, and at least 3 for the low side. Outside, only this side is missing: "ça dépend", never "bon", and the other side can still refuse (case 15). Below L/h 3: "pas vérifié".
- **Form of the clip (S1.3).** The law is for a hook flush with the arm and a slope on the other part, with the same angle on its two faces. The usual tooth stands out of the arm and turns with it, so it is softer: the exact bar gives 17.6 N to open the clip of case 15 with the undercut 1.5, and not 25.1 N. This clip is then not refused. So a clip with a tooth is "pas vérifié" until a row has its law. One clip alone also presses the lid against the opposite wall: add this force to the weight that rubs.
- **The made radius counts.** Box 1 draws exactly 0.5 h, so a round that is made smaller gives "ça dépend". B5.5 draws 0.5 h, so B5.6 calculates the factor for a smaller one.
- Undercut of a clip: low and high = undercut -/+ 0.25 (two printed sizes). Then the low side loses the whole play, because the lid can lie against the other side, and the 0.12 of the rounded corners. The high side loses nothing, so the undercut is measured with the lid against the side of the clip. Case 14 counts neither: with half of a play of 0.52 and the corners, its hold falls from 2.84 to 0.88 times the weight.
- **Errors of the other sizes of a clip**, print not known: e = half of the width IT14 of this size. For 10 x 2 x 34: b 0.18, h 0.125, L 0.31. With a known making: the made sizes. Low force: b - e, h - e, L + e, then the 0.5 h with the drawn h. High force and high stretch: b + e, h + e, **L - e**.
- **Stretch of a clip (high)** = 1.3 x 1.5 x h x undercut / L^2 x s, with the high sizes and the push of the closing `s` of `objects.md` 3.3, item 7. The closing force is the opening force divided by (1 - 1.5 a) of the same item.

A6. HOW THE APP FINDS LENGTH, WIDTH AND THICKNESS
1. Known family (catch, clip): read the parameters of the step "Fermer sans vis". Then measure the solid and compare. A difference above 0.01 mm: "pas vérifié".
2. By hand: the person taps the held face, then the point and the direction of the force.
   - Use 41 planes across the line from the free end to the held face.
   - Cut each exact polygon of KernelSolid by the plane. Keep the oriented segments, and join them by their exact end points. Keep the loop that touches the last one. Do not build the cap with PlanarBoolean.Cut: its cost grows with the square of the edges.
   - Compute area, center, second moments and farthest fibre from the segments. Use + - x / and sqrt only.
   - The root is the first section whose area is twice the last one, or the held face.
   - Bend = sum of M m / (E I) plus V v / (G x shear area). This covers a taper, a T and a tube. The shear area of a rectangle is A / 1.2. A T or a tube has less: S4.1 calculates it. A neck between two planes is not in the sum: S4.1 looks for it.
3. Automatic list: pairs of parallel opposite faces with material between them. One held edge = tongue. Two opposite = bridge. Three = wall of an open box. Four = panel. CheckWallsAndGaps gives only the thinnest wall of a body: use it as a test of this list.

A7. LIMITS
- L/h at least 5: bar with its shear part. 3 to 5: same, with "large marge". Below 3: "pas vérifié", propose level 5.
- The thickness and the width change by at most 1 for each 6 of the length. Above, at a shoulder: "pas vérifié". The corners of the thick part carry nothing, so the bar is softer than the sum of its sections: 2 to 17 % in eight cases of the review of S1.2. A bar that changes needs 41 sections, and its high side has 4 % more.
- A flange of a T is at most L/10 wide. Above: "pas vérifié". S4.1 checks it, because a wide thin flange does not carry on its full width: a flange 100 wide on a bar of 200 bends 14.5 % more than the sum. The end of a thin flange counts as a shoulder. L/10 is a choice between L/50 with no error and L/5.
- P L^2 / (E I) at most 0.4: the simple formula is at most 1.8 % too large. Above: "pas vérifié".
- Centers of the sections not on a line within L/20; a hole larger than half of a section; a force beside an open section; more than one piece: "pas vérifié".
- If the person does not know "posé" or "tenu", use both. They differ by 5 for a spread load and by 4 for a middle load.
- Above 40 degrees C: "pas vérifié". The sheet gives softening from 54 to 57. The 40 is a safety choice.
- Wear after many openings: in the line « Pas compté » (`screens.md` 2.4).
- **A load that stays.** The stiffness comes from a short test, and printed plastic bends more with days. So each hold, bend and sure content is for a load of minutes. The card adds « pour une charge courte » to a sure content and to a bend, and always « charge longue » in the line « Pas compté ». If he asks about a load of days, the answer is "pas vérifié". There is no number for days, so no word "bon" may speak of days. The closed catch of a box that stands on its floor carries nothing, so its word does not change. A part whose use is a long load (a hook, a clip that stays bent) has the line « Charge longue » with the word "pas vérifié" (`registry.md` 11.4).

A8. DATA, QUERIES, COMMANDS
Module Design.Mechanics comes from row S1.1: plain numbers in and out, no package, one reference (Design.Values). New files: Design.Mechanics/Bars/Bar.cs, Catch.cs, Section.cs, Plate.cs. LowHigh and Verdict come from Design.Values (P0.280).
- The saved form of a value is `DataValue` (registry.md 3.1), with its states.
- Query CheckCatch: lidBodyId, boxBodyId, catchId, contentsMass (optional). Result: weight, hold low/high, open low/high, strain low/high, sureMass, worstTilt, four words, decidingValue, unverified list.
- Query CheckBending: bodyId, heldFaces, forcePoint, forceDirection, forceLow, forceHigh, ends (held, resting, unknown), materialId. Result: length, width, thickness, bend, strain, word, decidingValue, unverified list.
- Query GetThinZones: bodyId, force (optional). Result: faces, kind, held edges, sizes, bend low/high, force along the bar low/high, and the reasons (ADR-0407).
- All three use ISplitQueryHandler (ADR-0276): copy under the lock, calculate outside.
- Commands AddStrengthCheck, SetStrengthCheck, RemoveStrengthCheck, with the fields of registry.md 5.1. They save the QUESTION in the document. This is optional added data: answer 71 A permits it if each test project still opens with the same design and another agent has read the ADR.
- The RESULT is never in the log. It goes to the results file beside the project: check id, version of the drawing, of the material and of the program, settings, date, numbers, word. A changed input gives "périmé".
- Typed values: RequirementValue already accepts N and g. The unit kinds force, pressure and mass come from B2.1.
- Material: the data sheet of the family `material` (B2.1, B5.4) holds density, E low/high, side contraction, strain limit, strength in the plane and across, friction, each with its source. With no material: "Il manque la matière". Never a silent default.
- Register each new diagnostic code in docs/diagnostics.md.

Amended rule of the materials page: one typical value alone never gives "bon". A low AND a high value, each with a source or a written reason, that give the same answer over the whole range, give "bon" with "calculé, pas mesuré".

A9. SCREENS
The answer card of milestone 2 (row B2.3). Its sizes, its order and its places are in screens.md section 5. This package only gives its rows.
Card, top to bottom: title "Cran du couvercle"; four rows with a word and one line; "Ce qui décide"; then the buttons Voir, Corriger, Détail.
On the part: the two arms have an outline, an arrow shows the pull, a slider "Pencher la boîte" goes from 0 to 180 degrees. The lid moves only when the pull is above the high hold. Between low and high it trembles in place and the word is "ça dépend".
Texts (keys strength.*, outside the code):
- Empty: "Touche une pièce mince ou un clip pour savoir s’il tient."
- Missing: "Il manque la matière du couvercle." [Choisir]
- Running over 1 s: the texts of screens.md 2.5 [Arrêter]
- Good: "Bon. Le couvercle ne tombe pas, même boîte retournée. Il tient au moins 2,7 fois son poids." (with "Rempli à fond"), "Bon. Tu l’ouvres à la main : 12,5 N au plus.", "Bon. Les bras plient sans s’abîmer : 0,453 % pour 0,465 % au plus." and "Calculé, pas mesuré."
- Depends: "Ça dépend de ce qui appuie sur le couvercle. Sûr jusqu’à 23 g, pour une charge courte." With no filling named: "Ça dépend : le couvercle tient, mais de peu. Le remplissage décide. Dis comment tu imprimes."
- Refused: "Refusé. Le couvercle glisse dès que tu penches la boîte de 7 à 21 degrés." [Ajouter un cran]
- Not verified: "Pas vérifié. Cette forme est trop courte pour ce calcul." [Calculer la pièce entière] (grey until level 5 exists)
- Out of date: "Périmé. La boîte a changé depuis ce calcul." [Recalculer]
- Error: "Le calcul s’est arrêté. Rien n’a changé dans ton dessin." [Recalculer], with the word "pas vérifié"
Fixed line under the four rows: « Pas compté : usure, poussière, charge longue, chute. »
PC keys: Tab goes through the rows, Enter opens "Détail", Escape closes. Never use colour alone.
Speed target: under 1 s on both devices, median of 5 runs.

A10. STOP RULE AND FALLBACK
If the finder of sections fails its cases, ship only the catch and the clip from their parameters. If the catch law fails, the app says "pas vérifié". No level 5 work starts before level 1 bis is green.

=====================================================
PART B. LEVEL 5 (whole solid part, own code, after the walking robot)
=====================================================

B1. WHAT THE PERSON GETS
He asks "Cette pièce tient ?". He sees how much the part bends (a to b mm), the most loaded zone in colour, one word, and what to change. The forces come from the joints, the contacts and the worst instants of the motion.

B2. THE WHOLE TOOL (order of construction)
1 one part, linear and static; 2 three grids and the error; 3 curved and slanted shapes; 4 highest stress and sharp corners; 5 layers of a print; 6 forces from joints, contacts and motion, free parts; 7 phone, memory forecast, cancel; 8 buckling; 9 several parts pressed together, large bending, heat: later, and "pas vérifié" before.
Place for the air (answer 67): a load can be a list of pressures on points of faces. A later air calculation fills this list with no rewrite.

B3. METHOD
Element: brick with 27 nodes (second order) on a grid of straight lines in the frame of the part. No mesher.
Reasons:
- Bricks with 8 nodes give 65, 88, 94, 96 % of the right bend with 1, 2, 3, 4 bricks in the thickness. Too stiff is the dangerous side. The 27 node brick gives 99.3 % with one.
- A mesher of tetrahedra is the hard part. A known free one fails on 378 of 4408 models.
- The 8 node brick with 9 bending terms gives 99.4 % at one tenth of the unknowns on straight walls, but it is not correct in a cut brick. Keep it for a preview.
Grid lines: through each flat face parallel to the axes, and through the extreme points of each curved face. Then fill to the wanted spacing. One brick in the thickness of a wall is enough.

Cut bricks, in this order:
1. Clip the exact solid to the brick. Volume and first moments must agree with the exact solid to 1e-10.
2. For each cut brick, compute exact weights for its fixed 5 x 5 x 5 Gauss points: the integral of the 125 Lagrange polynomials over the clipped tetrahedra (7 point rule in each direction). A cut brick then costs the same as a whole brick with 125 points.
3. Pieces: split the material of a brick into pieces that touch through an area. Each piece gets its own copy of the brick.
4. Links: two copies are linked if their material shares an area on the common face.
5. Nodes: at each node place, make groups of linked copies among the bricks around it. Each group gets its own copy of the node. This is the most important rule of the method. Without it, two walls with a gap are glued.
6. Small bricks (less than 30 % filled): a node that belongs to no brick above 30 % is not free. It has ONE owner: the linked copy with the most material, lowest number if equal. Its value follows the polynomial of the root of that owner. The root is the fullest linked brick above 30 %. All bricks that share the node use the same owner.
7. A piece with no root: use the next finer grid. If there is still none: "pas vérifié", "Paroi trop mince pour cette grille".
The 0.3 is a choice. The cases must give the same answer with 0.2 and 0.4, within the shown error.
Changed by ADR-0405 (S8.4): the limit is 0.2 in place of 0.3, and the root can be more than one link away, if its brick touches the small one.
ADR-0406 (S8.5) gives the first grid, the look for thin walls and necks, and the count of the memory.

Solver: direct, by blocks that follow the grid (multifrontal Cholesky, cut across the longest direction). Reasons: an iterative solver needed 3425 to 4107 steps for a thin beam of 2205 unknowns; the direct one finds a part that is not held; it knows its memory before the start.
Same result on each device: fixed order, sums in fixed blocks of 4 numbers, + - x / sqrt only, no fused multiply-add, result independent of the number of threads.

B4. SUPPORTS AND LOADS
- Supports: "fixe", "posé" (pushes only), "axe" (held across, free to turn and slide), "collé au sol". Held faces use springs of 10000 E/h per area, so a slanted face works like a flat one.
- "posé": calculate, release the points that pull, repeat at most 20 times. No stable set: "pas vérifié".
- Joint: fixed = 6 values, hinge = 5, slide = 5, spread on the joint faces. Pin in a hole: cosine pressure on the loaded half.
- Contact: the force of the motion result on the contact patch, never on one point.
- Motion: the instants where each force component, each moment component, the total and the acceleration are greatest. At most 12. One factorisation, 12 cheap solves.
- Part with no support: add the mass forces that balance it, hold 6 values, and check that the reactions are zero within 1e-6 of the load.
- Always check the sums of forces and moments within 1e-6.
- Not held: a pivot <= 0, or a pivot below 1e-12 of the largest one, or reactions that do not balance the loads. All three give "Cette pièce n’est tenue nulle part".

B5. LAYERS OF A PRINT
- Open study of printed PLA (CC BY 4.0): E1 2669, E2 2583, E3 2208; nu 0.43 and 0.37; G 919 and 844. Choice for the missing values: nu23 = nu13, G23 = G31.
- Maker sheet: 2580 in the plane, 2060 across. Filling not known: low 893 in all directions. Below 25 % filling: no value.
- Each part has a print direction. Unknown: use the direction that gives the worst answer.
- Low strengths in MPa, before the 0.66 of B6:
| | in the plane | across | slip between layers |
|---|---|---|---|
| full, sheet | 31 | 28 | 14.3 |
| hollow (25 % or more) or not known | 23.0 | 14.8 | 10.6 |
  Reasons: 31 = 35 - 4 and 28 = 31 - 3 (sheet); 23.0 = 26.24 - 4.203 x 0.77, five bars at 25 % filling; across 0.644 and slip 0.463 of the plane are the ratios of the study. 0.463 x 31 = 14.35, and a low side is rounded down (B5.4 corrected 14.4).
- A hollow part is a solid with low values. The skin and the filling are not separate. The card says it.

B6. ERROR AND THE WORD "BON"
- Three nested grids, spacing divided by 2. Ratio r = (f2 - f1) / (f3 - f2). Error = 1.25 |f3 - f2| / (r - 1). No logarithm and no power is calculated: the gate forbids them in `Design.Mechanics`. The order p = log2(r) is only a word of this sheet: where the sheet gives a limit on p, the code compares r with 2^p as a typed number (p 0.5 is r 1.4142; p 1.09 is r 2.1287).
- With a sharp inner corner, use the smaller of p and 1.09 (2 x 0.5445). Reason: on box 1 the coarse set gave p 1.47 and an error of 1.3 %, but the real one was 1.5 %. With 1.09 it says 2.1 %.
- Changed by ADR-0404 (S8.3): the steps are the largest ones of the whole part and of the work of the loads, and the error of a movement is 3.02 times the last step. The cap of 1.09 is too fast for the edge of a held face.
- Steps that change sign or grow, or p < 0.5: no number, "pas vérifié".
- Highest stress: read it from the brick with more material at each point. A stress that still grows by more than 20 % at the last step is a sharp corner (theory 1.371 for each halving).
- Sharp corner in a wall of at least 4.8 mm, printed PLA: use the stress 1.2 mm inside the material (published law, length 2.4 mm, error about 20 %). Thinner wall: "ça dépend", "Arrondis ce coin". If the mean stress of the whole section already exceeds the limit: "refusé".
- Multiply the low strength of a printed part by 0.66. A strength that the person typed or measured on his own object keeps its value. The app asks him for no print and no measure (Q78). Reason: two printed ABS parts of a study broke 27 % and 34 % below the calculation.
"bon" needs all of these: a material with sources; part held; forces balanced; three orderly grids; value plus error below the low limit; turn below 0.2 rad; no compressed thin wall without the buckling check; a kind of shape that is in the tested list. If one is missing: "pas vérifié" with its reason.
The app never says at which force a part breaks.

B7. SPEED AND MEMORY (Node.js, one thread, on the development PC; C# and the phone are not measured)
| box 1, spacing | unknowns | memory | time |
|---|---|---|---|
| 10 | 17 241 | 42 MB | 1.1 s |
| 5 | 47 781 | 138 MB | 4.9 s |
| 2.5 | 168 045 | 604 MB | 33 s |
| 1.25 | 1 091 175 | 7.6 GB | not run |
- Before the start the app counts unknowns, memory and operations from the grid, and divides by the speed that it measured on this device.
- Limits (choice): 2 GB on the PC, 512 MB on the phone. The 2.5 grid of box 1 fits the PC. The 5 grid fits the phone.
- The phone uses 20 / 10 / 5 when 10 / 5 / 2.5 does not fit. The error is larger and it is shown. If this is not orderly: "Trop gros pour ce téléphone. Ouvre le projet sur le PC, le calcul reprendra là." The word stays "pas vérifié". Never a silent coarse answer.
- Over 10 s: background, percent, [Arrêter]. Android stops when the app leaves the screen, and keeps the finished grids.

B8. DATA AND COMMANDS
- AddStrengthCheck with kind `whole`: supports (face, kind), loads (face and force, or joint id, or motion run id, or pressure list), printDirection, grids.
- `CheckStrength` in the CalculationRunner of B2.2, with POST, GET and DELETE /runs. No own runner and no own route. The hand and the agent use the same path.
- Result file: the three values, error, order, worst zone, word, reasons, forces used, versions, time. There is no file of colours: the app calculates them again from the kept result (`registry.md`). Colours never enter the document.
- Files: Design.Mechanics/Solid/Grid.cs, Element27.cs, Front.cs, Loads.cs, GridStudy.cs, CutCell.cs, Pieces.cs, Corner.cs, Layers.cs.

B9. SCREENS
Same card. Rows: "Plie de a à b mm", "Zone la plus chargée", the word, "Ce qui décide". The button Détail shows the three calculations.
Five flat colours with words, from "peu chargé" to "très chargé": the violet scale of screens.md C41. Slider "Exagérer la forme", x1 to x50, factor always visible.
Texts:
- "Dis où la pièce est tenue et où ça pousse."
- "Cette pièce n’est tenue nulle part. Choisis une face."
- "Calcul 2 sur 3."
- "Pas vérifié. Ce coin est vif : l’effort monte sans fin quand on regarde de plus près." [Voir]
- "Bon. Plie de 0,21 à 0,22 mm. Marge calculée, pas mesurée."
Phone: one finger turns the part, a tap reads the value of a point. A long press opens the ring, as everywhere.

B10. STOP RULE AND FALLBACK
- General solids fail: keep flat faces and drawings pulled along one axis. The rest is "pas vérifié".
- Cut bricks fail: keep parts with faces parallel to the axes.
- All fails: keep level 1 bis. A mesher of tetrahedra is a later task.
- CalculiX is only a judge in tests on the development PC (answer 53, yes). Its download is named in the one go message (order.md section 3).

=====================================================
PART C. RULES AND LINES TO CHANGE
=====================================================
Repository read at d617d28f (v0.622). The new charter is in `main` (v0.623, corrected in v0.624). It already permits this work:
- `docs/CHARTER.md`, "The choices of today": we write the calculation, free programs only check in tests. `docs/limits.md`, "Opened since 2026-12-22" and "The geometry". Nothing to change there.
Still to change:
- ADR-0207 items 1, 8, 10, 14; ADR-0126 item 1; ADR-0157 item 3.
Row S1.1 amends these decisions. ADR-0058 item 1 is amended one time, by P0.280.
Then, in this lane (TASK-0800 and ADR-0400 upward):
- Design.Tests/Governance/DependencyDirectionGateTests.cs:1202-1220, 1259, 1319, 1373, 1482: add Design.Mechanics. It references only Design.Values, and no package. It gets its own rule: one permitted reference.
- Design.Tests/Governance/DeterminismCallGateTests.cs:41-42 (LogPathProjects): add Design.Mechanics.
- Design.Contracts/Schema/FieldSchema.cs (UnitKinds): B2.1 does it for all.
Plan texts: the changes that this sheet asked for are in plan.md and annex.md.

=====================================================
PART D. CHOICES FOR THE NEXT BIG STOP (recommended answer taken)
=====================================================
1. Two side arms that give way when he pulls (taken).
2. Two visible slits on the sides of the lid (taken).
3. "Calculé, pas mesuré" under each "bon" (taken).
4. Five flat colours with words for the whole part (taken).
5. Limit of the opening force 22.2 N (taken).

=====================================================
PART E. WHAT IS STILL WEAK
=====================================================
- The friction comes from one abstract. "Tombe" does not depend on it. "S'ouvre" depends on it only above 0.59 (objects.md 11).
- The strain limit joins a guide for moulded plastics and a maker sheet. No test of a printed PLA catch was found.
- The size errors of IT14 and the loss of 0.12 at the printed corners are not measured on his printer.
- The low stiffness 893 MPa supposes a normal spread and comes from five bars of one printer. The full value 2360 comes from a maker sheet with dried and annealed bars.
- The softness law of the arms and the peak factor come from our own calculation only. CalculiX judges them later.
- Two pieces inside one brick were tested only for a drawing pulled along one axis. The node groups were tested in the real lid.
- LE1, LE10 and the shaft were not run in the planning phase.
- The highest stress at a thick hole still went down on the third grid.
- 0.66 comes from two ABS parts. The law for sharp corners is measured on thick parts.
- No time on the phone, and no time in C#.

=====================================================
PART F. SOURCES
=====================================================
- PLA sheet (PLA Basic V3.0) of the maker, file tds_pla3.pdf, not part of the repository. Read again. Samples full and annealed. No open licence: use the numbers, copy no text.
- Bayer, Snap-Fit Joints for Plastics. Read again. No open licence: use the formulas, copy no text or figure.
- Li et al. 2024, Thin-Walled Structures 199, 111800, https://opus.lib.uts.edu.au/bitstream/10453/186075/2/1-s2.0-S026382312400243X-main.pdf, CC BY 4.0. Strengths read again.
- 25 % filling, means 1245.41 and 26.24 MPa, deviations 83.79 and 0.77, five bars: https://www.mdpi.com/1996-1944/18/14/3262, read two times (`faits-a-confirmer` 3.1, rows 12 and 13).
- Opening force: https://www.access-board.gov/ada/guides/chapter-3-operable-parts/, from the draft.
- Notched printed PLA, length 2.4 mm: Ahmed and Susmel 2019, https://eprints.whiterose.ac.uk/id/eprint/138308/, from the draft; licence not seen.
- Ideas for cut cells, no code copied: https://arxiv.org/abs/1709.09122, https://arxiv.org/abs/2106.13728, https://doi.org/10.1145/1015706.1015734.
- ABS parts, https://par.nsf.gov/servlets/purl/10291825, and the mesher count: earlier research files.

# CASES
- 1. Lid weight. Without the catch 15,813.06 mm3 at 1.24 g/cm3: 19.608 g, 0.1924 N. With the catch and the finger notch 15,089.51 mm3: 18.711 g, 0.1836 N. Class: law. Tolerance 0.1 %. Planted error: density read in kg/m3; the unit check must refuse a lid of 19.6 kg.
- 2. Lid with no catch, friction 0.12 and 0.38: first slide at 6.84 and 20.81 degrees. Class: law. Tolerance 0.01 degree. Word: refusé. Planted error: degrees used as radians.
- 3. Catch of box 1, low side, filling not known. E 893.24, arm width 5.45, thickness 2.275, length 55.37, bump 0.875, side play 0.52, printed corners 0.12, mu 0.12. Expected: k0 0.6177 (drawn width 5.6, longest length), K 0.2992 N/mm, overlap 0.495 mm, P 0.1481 N, hold of one arm 0.1885 N, 1.03 times the weight. Class: formula, two own calculations. Tolerance 0.5 %. Word: ça dépend, and the filling decides. The word becomes bon at E 1044 MPa. Planted errors: the table of objects.md 3.7. Each must fail the case. Worst ones: E 1161.62 (0.2452 N, 1.34 times) and E 1245 (0.2628 N, 1.43 times) give a false bon. Pure formula test with no word: E 1245 gives K 0.4171 and hold 0.2628 N.
- 4. Catch of box 1, high side. E 2910, arm width 5.75, thickness 2.525, length 54.63, bump 1.125, side play 0.14, mu 0.38. Expected: K 2.6278 N/mm, mean overlap 1.055 mm, P 2.7723 N for one arm, opening 12.41 N, closing 15.04 N, stretch 0.453 %. Tolerance 0.5 %. Words: opens bon (22.2 N), breaks bon (0.465 %). Planted error: friction of the weight forgotten gives 12.34 N.
- 5. Zero friction, printed full: hold 0.3914 N, 2.13 times the weight: bon. Filling not known: 0.1481 N, 0.81 times. Tolerance 0.5 %. With a full print the word for the lid alone does not depend on friction.
- 6. Contents on the lid, any friction, any place, with the margin of 1.2: printed full 23.60 g, shown as 23 g. Filling not known: none. Tolerance 1 %. Planted errors: margin forgotten gives 32.07 g; contents with a friction of 0.38 only gives a larger false number.
- 7. Test of the law of the pull, with a lid of 19.604 g. Friction of the contents 0.38, of the lid 0.12: 0.301 N at 39.66 degrees for 0.1 kg; 1.239 N at 20.81 for 0.5 kg; 2.431 N at 20.81 for 1 kg. Class: law. Tolerance 0.5 %. Planted error: friction not limited by the slope gives 2.535 N for 1 kg.
- 8. Printed full, E low 2360, the good file of box 1: K 0.7907 N/mm, hold 0.4981 N, 2.71 times the weight: bon, shown "2,7 fois". Opening and stretch as in case 4. Tolerance 0.5 %.
- 9. Removed. The side arms do not use the flatness of the lid. In its place: a larger side play. Printed full, the word changes at a total side play of 1.072 mm (hold = 1.2 x weight), and the hold equals the weight at 1.145 mm. Filling not known: 0.353 and 0.546 mm. Tolerance 0.005 mm.
- 10. Steel copy of the lid with the same catch and the stiffness of the PLA case: weight 1.162 N, low hold 0.188 N (0.498 N with 2360 MPa). Word: ça dépend, never bon. It proves that the density is used.
- 11. Self locking: 83.16 degrees at mu 0.12, 69.19 at mu 0.38. A face at 90 degrees answers 'Ne s'ouvre pas en tirant', never a negative force. Tolerance 0.01 degree.
- 12. Published example of the guide: length 19, width 9.5, root 3.28 tapering to half, strain 2 %, modulus 1815, friction 0.6, angle 30. Expected 32.544 N, factor 1.8014, push 58.624 N (the guide rounds to 58.5). Tolerance 0.5 %.
- 13. Tapered tongue h to h/2: k = 1.0904; constant thickness 0.6667. Own integration, agrees with the guide (1.09 and 0.67). Tolerance 0.2 %. It proves the sum over the sections.
- 14. Clip on a thick wall, 45 degrees, undercut -/+ 0.25, soft side L + 0.5 h and x 0.9. Errors of the sizes: half of IT14, so b 0.18, h 0.125, L 0.31 (0.26 for a length of 30). (a) 10 x 2 x 34, undercut 0.8, for a lid of 0.1924 N: printed full hold 0.5465 N, 2.84 times: bon. Filling not known: 0.2069 N, 1.08 times: ça dépend. Opening 5.33 N, closing 5.96 N: bon. Strain 0.398 %: bon. (b) Same with length 30: strain 0.514 %: ça dépend. (c) Same with length 31: strain 0.482 %: ça dépend. Tolerance 0.5 %. Planted error: the drawn length and no push of the closing give 0.453 % in (c), a false bon (limit 0.465 %).
- 15. The faults of the first fault set are K-A to K-E of objects.md 3.8: no arms and no bumps, slits forgotten, bump 0.05, arms 36 long, arms 3.2 wide. Then the breaking fault of row B5.10: clip 10 x 2.4 x 10 on a thick wall, undercut 2.0. It stretches by at least 3.7 %, above the break limit 3.127 %: refusé. With the undercut 1.5 there is no proof of a break (at least 2.6 % at the wall face). This clip is refused only because it needs at least 25.0 N to open.
- 16. Arms 3.2 wide, printed full: low hold 0.1067 N, 0.58 times the weight (filling not known: 0.0404 N, 0.22 times): ça dépend. A program that answers bon here has the worst fault.
- 17. Bars of `annex.md`. Aluminium 100 long, 10 x 2, 1 N at the end, 70 000 MPa: 0.7143 mm and 15 MPa. Steel 1000 long, 10 x 10, pulled by 1000 N, 210 000 MPa: 0.0476 mm longer. Formula, pure clamp. Tolerance 1e-6 relative.
- 18. Large bending of a clamped bar, P L^2/(E I) = 0.1, 0.4, 1, 2: bend/L 0.03330, 0.13098, 0.30172, 0.49346. The simple formula is 0.11, 1.80, 10.48, 35.10 % too large. Own converged calculation. Tolerance 0.05 %. The app refuses the simple formula above 0.4.
- 19. Short bar, square section, nu 0.35: shear adds 9.00, 3.24, 0.81 % at L/h 3, 5, 10. Tolerance 0.01 point.
- 20. Held end on a body at least 2 h thick, nu 0: extra length 0.354 to 0.376 h for L/h 5 to 20. Round inner corners on both sides: peak over nominal 1.234 for radius 0.5 h, 1.056 for radius h. Own calculation, no independent judge yet. Tolerance 5 %. The law must stay on the safe side: extra length 0.5 h, and factor 1.3 for radius 0.5 h and for radius h. Planted errors: factor 1.1 for radius h (two calculations give 1.126 to 1.146 from L/h 10 to 40), and extra length 0 h.
- 21. Plate, four resting edges, spread load, w = a q b^4 / D: a = 0.004062 (square), 0.010129 (2 to 1), 0.008669 (104.8 x 62.87). Series. Tolerance 0.1 %. Bar resting or held at both ends: ratio 5 spread, 4 in the middle, exact.
- 22. Column 10 x 4 x 120, E 2060: hinged at both ends 75.30 N; held at one end and free at the other 18.83 N. Euler formula. Tolerance 0.1 % for the formula, 2 % for level 5.
- 23. Thin beam of MacNeal, 6 x 0.2 x 0.1, E 1e7, nu 0.3, unit end force: 0.1081 and 0.4321. Published. Tolerance 2 %. Prototype with 12 bricks: 0.990 and 0.989 of the answer. Planted error: 8 node bricks 60 x 2 x 1 give 0.878 and 0.648.
- 24. Thickness test, bar 20 x 1 x 1: one brick of 27 nodes gives 99.3 % of the formula. 8 node bricks 1 to 4 in the thickness: 64.6, 87.5, 93.8, 96.2 %. Tolerance 1 % for the chosen element.
- 25. Patch test on cut bricks. Bar 40 x 8 x 6 turned in three directions, E 1e6, nu 0.25, full constant stress state (1000, -500, 700, 300, 400, -200) as surface load. Expected: the same stress everywhere. Tolerance 1e-8 relative. Prototype 2.5e-10 and 3.3e-10, smallest filled part 6e-9. Planted error: each small brick follows its own root; the error becomes 0.13 to 1.9. Watch it fail.
- 26. One copy of a node for each group. Program test only: plate glued on a strip. It is not the support of a real lid. Lid 62.87 wide, 2.4 thick, tongue 24 x 35.6, slits 1.0, holes of diameter 4, coarse grid with a line in the middle of the slit. Expected softness against the clamp formula 2.06. Prototype 2.057, then 2.073 and 2.076 on finer grids. Planted error: one value for each node place gives 0.143, 14 times too stiff, with a correct sum of the loads. Watch it fail. Tolerance 2 %.
- 27. Program test only, same plate glued on a strip. Peak strain at the end hole of the same tongue, over 1.5 h y / L^2: 1.164 and 1.146 for a free lid, 1.594 and 1.573 when the lid is held 1 mm behind the root. Own calculation. Tolerance 5 %. The law must stay above: 1.7.
- 28. Two leaves 60 x 1 x 10, gap 0.4 inside one brick, 0.1 N on the upper one, E 2000: 4.320 mm for the upper leaf, 0 for the lower. Formula. Tolerance 0.5 %. Prototype 4.315. Planted error: one shared brick gives 0.314.
- 29. Bar 100 x 10 x 10, E 2000, nu 0.3, 10 N across, turned in three directions: 1.954, 1.979, 1.992 mm with cells 12, 8, 6. Straight 1.997, formula with shear 2.0156. Turned in the plane by 0, 10, 30, 45 degrees: 1.9966, 1.9952, 1.9970, 1.9946. Tolerance 0.2 % between angles on 5 mm cells, 1.5 % to the formula.
- 30. Sphere shell, radii 20 and 30, inside pressure 1, E 2000, nu 0.3. Exact: hoop stress inside 1.1316, growth inside 0.010921, outside 0.006632. Prototype with 128 sides: 1.118 to 1.137, 0.010907, 0.006630. Tolerance 2 % stress, 0.3 % growth. With 64 sides the growth is 0.010863: the facets are the cause.
- 31. Thick tube, radii 100 and 200, inside pressure 60, E 200 000, nu 0.3, free ends: hoop 100 and 40 MPa, growth 0.0590 and 0.0400 mm. Formula. Prototype 98.3 to 101.0, then 99.2 to 100.3; growth 0.05899. Tolerance 2 % and 0.2 %.
- 32. Strip 50 wide, hole 20, 10 thick, pull 20 MPa. Published fit 74.43. Own flat limit 75.08 (79.03, 76.30, 75.28, 75.11). Tolerance 2 % for the flat case. Thick strip, nu 0.3: middle 77.6, face 71.9: give a range. Planted error: read only at the face.
- 33. Sharp inner corner, 100 x 100 with 50 x 50 removed, pull 1 MPa. No value exists. Prototype 1.394, 1.684, 2.073, 2.600 while the energy settles: 11.5666, 11.6124, 11.6323, 11.6412. The app shows no stress number. Planted error: accept the third grid. The edge of a full clamp and a point load are refused in the same way.
- 34. Part not held: a cube with a force and no support. Expected: refused, 'n'est tenue nulle part'. Prototype pivot -8.9e-10. Rounding can give a small positive pivot, so test the three checks of B4.
- 35. Layers. Bar 60 x 10 x 4, 10 N: E 2669 along gives 5.0581 mm, 2208 gives 6.1141 mm. Prototype 4.9519 and 6.0215, ratio 1.216. Tolerance 3 %. Planted error: directions exchanged.
- 36. Box 1 held on its floor, 10 N on the upper edge of a long side, patch 20 x 17.32, E 2060, nu 0.35: 0.2109, 0.2149, 0.2167 mm at 10, 5, 2.5 mm; limit 0.2182. Second element 0.2158 at 1.25. Own converged value, judge CalculiX later. Tolerance 1.5 %. Planted error: the order 1.47 of the set 20/10/5 gives an error bar that does not contain the limit.
- 37. Shaft L 0.5 m, R 0.1 m, E 208 GPa, nu 0.3, 50 kNm: 1.9894e-3 rad, 31.831 MPa. Formula, calculated again (a published 31.847 is wrong). Tolerance 1 % and 3 %. Not run in the prototype.
- 38. NAFEMS LE1: 92.7 MPa, tolerance 3 %. NAFEMS LE10: -5.38 MPa, 5 % good, 10 % stop, because known programs give 5.2 to 5.9. Published. The agent that writes the answers opens the public definition of the shape and writes it in the test. Not run in the prototype.
- 39. Same bits: cases 23, 26, 30 and 36 with 1, 4 and 16 threads, on Windows, Linux, macOS, x64 and arm64: equal hash.
- 41. Side arm of box 1 (objects.md 3.2), whole part: softness against the clamp formula 1.46 with the round end and 1.52 to 1.53 with a square end. Own plane calculation. Tolerance 5 %. It must stay below 1.62, the value of the law. Rows S8.13 (judge) and S8.14 (proof).
- 40. Optional real measure, never a condition of bon: printed PLA bar 200 x 20 x 10 with 0.5 kg, expected 2.9 to 3.5 mm.

# PACKAGES
0. The numbers of order.md replace the numbers of this sheet. The map is in registry.md 14.2.
1. Rules for all packages. Lane of the calculation: TASK-0800 and ADR-0400 upward, track letter S. One package = one session, one branch, one task. First another agent writes the answers in its own 'answers' task, and a second one calculates them again. The programmer never changes them. Plant one error, watch the test fail, then repair. A fresh agent reviews. Order: S20 to S26 with the boxes, S50 to S61 after the walking robot.
2. S20 (row S1.2). Low and high values, words, bar laws. Files: Design.Mechanics/Bars/Bar.cs; Design.Tests/Mechanics. Needs: S1.1 and P0.280. Proof: cases 13, 17, 18, 19, 20 and one fixed hash in a unit test on the three systems of the pipeline.
3. S21 (row S1.3). First commit: the own sine, alone, `Design.Values/SineCosine.cs`. Then catch and clip law, tilt, sure mass, sudden stop (objects.md 3.3, item 10). File: Design.Mechanics/Bars/Catch.cs. Needs: S20. Proof: cases 1 to 12 and 14 to 16, each planted error watched.
4. S22 (row B5.5). Shape of the catch in the step 'Fermer sans vis': two arms, two slits with round ends, notches, two bumps in the groove, finger notch. Areas: the family of milestone 5; existing commands ExtrudeCommand, SubtractCommand, UnionCommand, AddSketchArcCommand. Needs: the slide 5b. Proof: sizes of objects.md 3.2 within 0.01 mm; smallest wall 1.6; free room 100 x 60 x 30 untouched; closed state with no overlap; travel overlap only between hook and bump and at most 1.125; the arms stay 55 long when the box changes from 100 to 140.
5. S23 (milestone 5c). Query CheckCatch, commands AddStrengthCheck, SetStrengthCheck and RemoveStrengthCheck, results file in the store of B2.2. Files: Design.Core/Queries/CheckCatchQuery.cs and its handler, Design.Core/Commands, Design.Core/Hosting/HandlerCatalog.cs, Design.Contracts/Schema/FieldSchema.cs, docs/diagnostics.md, one ADR. Needs: S21, S22, small material record. Proof: box 1 gives the four words through Design.Tests/Scenarios/ScenarioHarness.cs; the faults of case 15; 'périmé' after a change; each old test project opens with the same design.
6. S24. The rows of this check in the answer card of milestone 2, and the tilt slider. Areas: Client.App, Client.Desktop, Client.Android. Needs: S23 and the frozen mock-up. Proof: pictures of the 9 states on both devices, also 360 x 640; card moved, docked right and bottom, and remembered; texts outside the code; keyboard path.
7. S25. Sections from any solid, tap by hand. Files: Design.Mechanics/Bars/Section.cs, Design.Core/Queries/CheckBendingQuery.cs and its handler, Client.App/Ui/WindowUi.Bending.cs (new). Needs: S20, the sheet of the material (B5.4), the store (B2.2) and the card (B2.3). Proof: a tapered bar, a T, a tube and one arm of the lid of box 1 give area, second moment and length within 0.01 %; a curved arm, a large hole, a thin body behind the root and L/h 2 are refused.
8. S26. Plates, compression, thin zones. Files: Design.Mechanics/Bars/Plate.cs, Design.Core/Queries/GetThinZonesQuery.cs and its handler. Needs: S25, and box 1 with its catch (B5.5). Proof: cases 21 and 22; box 1 gives four walls, one floor, one lid and two arms with the right number of held edges.
9. S50. Brick with 27 nodes on a straight grid, direct solver. Files: Design.Mechanics/Solid/Grid.cs, Element27.cs, Front.cs. Needs: S20 green. Proof: cases 23, 24, 34, patch test on whole bricks, case 39 on case 23.
10. S51. Supports, loads, balance, refusals, pressure list. File: Solid/Loads.cs. Needs: S50. Proof: the refusals of cases 33 and 34, sums within 1e-6, 'posé' on three points.
11. S52. Three grids and the error. File: Solid/GridStudy.cs. Needs: S51. Proof: case 36 with its planted order, case 33 refused.
12. S53. Cut bricks: weights, pieces, links, node groups, one owner for each node. First for a drawing pulled along one axis. Files: Solid/CutCell.cs, Pieces.cs. Needs: S52. First tests: cases 25, 26, 28, each watched failing with its planted error. Then 29 in the plane and 31. Then 0.2 and 0.4 in place of 0.3.
13. S54. General solids. Same files. Needs: S53. Proof: volume and first moments to 1e-10 on 50 turned solids; cases 29 and 30; two leaves turned in three directions with the gap inside one brick (not tried in the prototype). Stop rule: two sessions, then the fallback B10.
14. S55. Highest stress and sharp corners. File: Solid/Corner.cs. Needs: S53. Proof: cases 27, 32, 33, 37, 38.
15. S56. Layers. File: Solid/Layers.cs. Needs: S52. Proof: case 35, exchanged directions, unknown direction gives the worst answer.
16. S57. Forces from joints, contacts and motion; free part. Needs: S51 and the results of levels 2 to 4. Proof: a bar thrown and turning with no support has reactions of zero within 1e-6 and the known inner force; the same instants on two devices.
17. S58. Speed, memory forecast, cancel. Needs: S50. Proof: memory forecast within 5 %, stop within 0.5 s, case 39 complete, times of case 36 on the PC and on the reference phone in the ledger. No phone: write 'pas essayé sur le téléphone', and the next stop row measures it.
18. S59. CheckStrength in the runner and the store of B2.2. Files: Design.Core/Queries. Needs: S52, S58. Proof: the hand and an agent get the same file; 'périmé' works; a stop leaves no half file.
19. S60. Card, colours, bent shape, phone. Needs: S59, S24. Proof: pictures of each state on both devices; a model too big for the phone gives 'pas vérifié' and continues on the PC.
20. S61. Buckling and compressed thin walls. Needs: S55. Proof: case 22 at 2 %; a compressed thin wall is 'pas vérifié' before this package and answered after it.
21. S62 (after the 'feu vert'; the go message names the download; answer 53 is yes). CalculiX as a judge in tests on the development PC only, with 20 node bricks, for cases 20, 26, 27, 32, 36 and 41. Commit its numbers and its version. No code of Design.* starts it. If the download is refused, another agent writes a second calculation with another element.

# RULES TO CHANGE
- All paths are in the repository (`main` at d617d28f, v0.622). The owner accepted the new charter (Q72 A). It is in `main` (v0.623, corrected in v0.624). No row of this sheet changes it.
- The charter, done in `main`, only read it: `docs/CHARTER.md`, "The choices of today" (own calculation of forces; external programs only as judges in tests).
- `docs/limits.md`, "Opened since 2026-12-22": simulation, a field on a body in the view, static balance and torque are permitted. The record of an external run in the Document is not planned: a result names its source (promise 4).
- `docs/limits.md`, "The rules of construction": the code of Design.* starts no external program. Fluids stay out for now (owner answer 67), with a place kept for pressures as a load.
- `docs/limits.md`, "The geometry": rounds that meet at a corner with one radius are permitted (Q74 A). The round end of a slit is an arc in a sketch.
- `docs/limits.md`, "The platforms", and promise 6: the replay stays. A result of a calculation is not in the log.
- docs/adr/0207 items 1, 8, 10 and 14 (engine computes no stress, external program calculates): amended by the ADR of row S1.1.
- docs/adr/0157 item 3: read again and amend with ADR-0207.
- docs/adr/0058 item 1 (Design.Core references only Design.Contracts and Design.Kernel): amended one time by P0.280. This lane adds only its project to the lists.
- Design.Tests/Governance/DependencyDirectionGateTests.cs:1202-1220, 1259, 1319, 1373, 1482: add Design.Mechanics by hand; no package; Design.Core may reference it; it references only Design.Values.
- Design.Tests/Governance/DeterminismCallGateTests.cs near line 41 (LogPathProjects): add Design.Mechanics, so sine, cosine, fused multiply-add and native vector calls are refused there.
- Design.Contracts/Schema/FieldSchema.cs (UnitKinds has no force, pressure, mass): B2.1 adds all unit kinds one time.
- The old sentences of the plan on clips (« pas vérifié ») are corrected in plan.md.
- Rule of the materials page 'Une valeur typique ne donne jamais bon': add the sentence on a low and a high value with sources (this sheet, end of A8).

# CHOICES
- Cran du couvercle : deux bras fins sur ses côtés, qui cèdent quand on tire. Conseil : oui pour la boîte 1. On voit deux fentes sur les côtés du couvercle. Tu peux changer chaque valeur et la réponse suit.
- Le mot « calculé, pas mesuré » reste écrit sous chaque « bon ». Conseil : oui.
- Couleurs de la pièce entière : cinq couleurs plates avec des mots, de « peu chargé » à « très chargé ». Conseil : oui, plus lisible qu'un arc-en-ciel.
- Limite de l'effort pour ouvrir : 22,2 N, la règle américaine d'accès pour tous. Conseil : oui, c'est la limite publique la plus stricte trouvée.

# SOURCES
- Catch, tilt, contents, limits of the bar formula, plate values: calculated, planning scripts catch2.js and last.js, folder work/strength (not part of the repository).
- Element comparison, direct solver, box 1 times and memory: calculated, fem3d.js, front.js, box.js in the same folder (Node.js, one thread, PC of the owner).
- Cut bricks, hole, turned bar, sharp corner, layers, separate pieces, root radius, root softness: calculated, cut.js, cases.js, hole2.js, more.js, pieces.js, fillet.js, tongue.js in the same folder.
- Snap-fit formulas, friction form, 60 % for repeated opening, worked example 32.5 N and 58.5 N, taper factor 1.09: Bayer, Snap-Fit Joints for Plastics, pages 9 to 17; read as text (bayer.txt in the same folder). No open licence: use the formulas, copy no text or figure.
- Printed PLA E1 2669, E2 2583, E3 2208 MPa, nu 0.43 and 0.37, G 919 and 844 MPa, strengths 47.7, 35.8, 30.7, 25.5, 22.1 MPa: Li et al., Thin-Walled Structures 199 (2024) 111800, https://opus.lib.uts.edu.au/bitstream/10453/186075/2/1-s2.0-S026382312400243X-main.pdf ; tables read; CC BY 4.0.
- PLA sheet: E 2580 and 2060, bending 2750 and 2370 MPa, bending strength 76 and 59, softening 54 to 57 degrees C, samples full and annealed: maker sheet tds_pla3.pdf, not part of the repository; read.
- Critical distance L = 2.4 mm from 42.9 MPa and 3.7 MPa m^0.5, error mostly within 20 %, printed PLA with notches: Ahmed and Susmel 2019, https://eprints.whiterose.ac.uk/id/eprint/138308/1/KT_3D-printed%20PLA_Accepted.pdf ; passages read; licence not seen on the file.
- Second report of L = 2.4 mm: https://shura.shu.ac.uk/35148/1/Susmel-TheoryOfCritical(VoR).pdf ; passages read; CC BY-NC-ND 4.0.
- Opening force limit 5 lbf: https://www.access-board.gov/ada/guides/chapter-3-operable-parts/ ; extract. 22.2 N is my conversion.
- Printed PA12 hook: measured force about half of the bar formula: arXiv 2602.14561; read earlier in this task.
- 25 % infill: means 1245 MPa and 26.24 MPa against 2645 and 60.04 at 100 %; friction PLA on PLA 0.12 to 0.38 (abstract only); ABS parts broken 27 and 34 % below the calculation (https://par.nsf.gov/servlets/purl/10291825); TetGen 378 failures of 4408: from the earlier research files of this plan (five/matieres.txt, r12.txt, r13.txt); read there, not opened again today.
- Grouping of small cut cells: Badia, Verdugo, Martin, https://arxiv.org/abs/1709.09122 ; elasticity in https://arxiv.org/abs/2106.13728 ; search extract only.
- One copy of a cell per piece of material: Molino, Bao, Fedkiw 2004, https://doi.org/10.1145/1015706.1015734 ; search extract only.
- Finite cell method, second order cells cut by the shape: Schillinger and Ruess 2015; search extract only.
- Slow creep of printed PLA below its softening point: https://arxiv.org/abs/2302.11240 ; abstract only, no number.
- Beam 0.1081 and 0.4321, LE1, LE10, thick tube, shaft, corner exponent 0.5445, factor 1.25 for three grids: planning research files r12.txt and r13.txt; checked there.
- The charter of before v0.623, at d617d28f, and the new one with `docs/limits.md` at v0.624.
- No fillet command in Design.Core/Commands: listing of the folder at d617d28f; read today (first 80 names) and a search of 'fillet' in the code.

# VERIFIED BY THE CHECKER
- Calculated again with own scripts (planning folder work/strength-check): lid weight, tilt angles, draft catch, front tongue low and high (now replaced by objects.md section 3), planted errors, sure mass, clip examples, guide example, taper, large bending, shear, plates, Euler column, shaft formula, bars of `annex.md`.
- Draft scripts run again, same results: element comparison, MacNeal beam, box 1 (three grids, memory, times), thick tube, strip with hole, turned bar in the plane, two leaves, sharp corner, layers, part not held, root radius.
- New runs: patch test on cut bricks turned in three directions (fails with the draft rule, passes with one owner for each node), bar turned in three directions, sphere shell, tongue in the real lid with round slit ends on three grids, lid held by a thumb behind the root, softness law on 12 lids, held end on a thick body, round inner corners.
- New fault found and repaired in the prototype: node shared across an empty slit, 0.143 in place of 2.057. The same two lids give 2.073 and 2.774 on the finer grid with and without the repair, and 2.057 and 2.766 on the coarse grid only with it.
- Repository read at d617d28f, clean: docs/CHARTER.md lines cited, DependencyDirectionGateTests.cs lines cited, DeterminismCallGateTests.cs:41-42, ISplitQueryHandler (ADR-0276), UnitKinds and RequirementValue in FieldSchema.cs, PlanarBoolean.Cut at PlanarBoolean.cs:119, ScenarioHarness.cs, the commands cited, no Design.Core/Analysis folder, ADR-0207 items 1, 8, 10, 14.
- Sources opened again: maker sheet of the PLA, Bayer guide, Li 2024 strengths, abstract page of arXiv 2602.14561 (it does not show the claim of the draft).
- Owner answers read in the memory file: 53, 59, 64 to 74. The CalculiX question of the draft was already answered (53, yes), so no question stays.
- Not verified: LE1, LE10 and the shaft in the prototype; the 25 % filling study, the access rule page, the ABS study, the notch law and the cut cell papers were not opened again; no independent program judged the tongue or box 1; two pieces inside one brick for a general solid; C# and phone times. The new charter came after this reading (v0.623).
- Nothing outside the work folder was changed. No download, no build, no engine code.