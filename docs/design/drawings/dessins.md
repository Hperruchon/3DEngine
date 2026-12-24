# Five screens that the mock-up does not draw

Pictures beside this file: `<name>-pc.png` (1440 x 900) and `<name>-tel.png` (384 x 823, two pixels for each unit). Names: cabler, circuit, sol, cran, montage.
They are pictures only. Nobody tried them by hand. The size 360 x 640 was not drawn.
`screens.md` is the authority. This file adds only what the pictures show. All texts go in the language file.

## Shared parts

| Part | PC | Phone |
|---|---|---|
| Top bar | three groups, 46 high, 8 from the top | one bar, 52 high, targets 48 |
| Five spaces | centre of the top bar | bottom, 60 high |
| Tool bar | 14 from the bottom, slots 66 wide, 54 high | above the spaces, 5 slots of 76 x 52 |
| Answer card | 340 wide, buttons 32 | 368 wide, header and buttons 48 |
| Column | 320 wide, 14 from the right, rows 30 | sheet at the bottom, rows 48 |
| Label on a part | 28 high, sign + word + name | 26 high, sign + word. It is not a target |

- Card: its heights are in `screens.md` 5.2 (260 at most, 318 with a curve or rows). The pictures were drawn with the older limit of 260 for each card.
- Card: a touch on Voir frames the place. Corriger shows at most three proposals. Détail opens the lines that the phone hides (« Ce qui décide », « Pas compté »). The three small buttons are place, fold, close.
- The cyan line goes from the card to the marked place. The card never hides that place.
- Cyan = in hand. Red and green are only for a sign, a word, a mark or an outline.
- Calculation that stops: word « Pas vérifié », text « Le calcul s'est arrêté ici : {lieu}. Ton dessin n'a pas changé. » + Recalculer. Below, « error » adds only what is special.

## 1. Câbler — rows S5.8 (PC), S5.9 (phone), S5.10 (Corriger)

Space Assembler, tool Câbler. Object: Machine A (`electronique` case 50) + a sensor « Butée ».

1. 3D view: Bloc 5 V, Fusible 3 A, Carte, Servo 1 to 4, Butée. Wires keep their real colour. « + » and « − » stand at the terminals.
2. One label for each cable: « Bon » Bloc vers carte; « Ça dépend » Carte vers servos; « Pas vérifié » Carte vers butée.
3. The cable in hand has a cyan outline on each wire.
4. Card: « Bon si chaque fil fait moins de 3,7 m. », field « Longueur de chaque fil » in m, Voir, Corriger (phone: Détail).
5. PC: field « Écris ce que tu veux », then the bar. The picture still shows the older text « Écris ou dis ce que tu veux » and a microphone. Do not copy them: no row gives the voice. Phone: the field hides while the card is open.

Taps: a cable or its label takes the cable and opens its card. A part, then « Brancher » (ring E) opens the list of its pins. Phone: pin, second part, pin, card, Créer. No drag. The length field accepts a number, and the answer runs again.
Label « Pas vérifié »: « L'ordre des broches n'est pas confirmé. Regarde le repère sur la pièce, ou mesure. »
Empty: « Aucun composant. Ajoute une batterie ou une alimentation pour commencer. » Then: « 3 composants, aucun branchement. Touche un composant, puis Brancher. »
Error: shared text.

## 2. Circuit imprimé — rows S9.9 (page), S9.10 (states, card), S9.12 (tracks), S9.19 (files)

Page « Circuit », opened from Assembler. One back arrow. The five spaces are hidden.

1. Views: Schéma, Tracé, Dans la boîte. PC: centre of the top bar, 46 high. Phone: under the top bar, 48 high.
2. Board 40 x 20 mm, seen from above. PC: 22 units for 1 mm. Phone: 9.2. White line = outline of the plate of the box. The person changes it in the box, not here.
3. Copper below = blue-grey, hatched, with the label « Cuivre dessous ». Copper above = pale gold, full.
4. Places of J1, R1, D1 and of the 6 pads: `circuit-imprime` case 4. Track 0.5 wide.
5. Planted fault, in this picture only. GND: straight from (30, 8.73) to (5, 8.73). LED: (22.16, 15), (22.16, 10.41), (23.16, 9.41), (27.5, 9.41), (29.36, 11.27), (30, 11.27). Centres 0.68 apart, less 0.5 of copper = 0.18.
6. Red ring on the place, and a round magnifier with « 0,18 mm ».
7. Card: « Ces deux pistes sont à 0,18 mm. Il faut 0,30 mm. », Voir, Corriger (phone: Détail).
8. « Récupérer les fichiers »: PC in the top bar. Phone: full width, 48 high, above the tools.
9. Bar: Placer, Tracer, Largeur, Mesurer, Plus.

Taps: a track takes it. Label « Pas vérifié » of J1: « L'ordre des broches de J1 n'est pas confirmé. » + Voir, Je confirme. « Récupérer les fichiers » first shows « 1 point refusé, 1 pas vérifié. » + Voir, Récupérer quand même. Tracer on the phone: pad, points, pad, with the magnifier above the finger, then « Terminé ».
Empty: « Pas encore de circuit. Choisis une plaque de ta boîte, ou crée-en une. » + Choisir une plaque, Créer une plaque.
Error: shared text.

## 3. Sol — row S7.13 (the four lines: S6.1)

Space Animer. Object: test robot of `sol-chocs-marche` section 7, 3 joints for each leg, at 1.3 s, friction 0.05.

1. View: robot, floor « Sol inconnu » as a light surface with an edge. The grid is not the floor.
2. Marks: full disc « tient »; full disc + arrow « glisse, 4 mm »; ring « en l'air ». Thin line = support. Cross = point below the mass centre, red when it is outside.
3. Column « Programmer »: the order « Avancer de 320 mm », « 0 à 4 s ». Then four folded lines: Scène « Sol inconnu », Capteurs « Aucun », Conditions « Aucune », Essais « Aucun ».
4. PC card: « Il faut un frottement de 0,10. »; Ça dépend « À 0,05 : 315 mm au lieu de 320. Chaque pied glisse de 4 à 6 mm par pas. »; Bon « Dès 0,10 : 320 mm. »; Voir, Mon sol accroche assez. Phone: the card is folded, 48 high, because the sheet is open.
5. Play bar 56 high: Jouer, rail with the order, time, speed (PC), Ordres.

Taps: Scène opens the rows of Sol: Hauteur, Pente, Surface, Frottement bas / normal / haut, Rebond bas / haut. A mark shows the slip of that foot. « Mon sol accroche assez » writes a friction of at least 0,10, and the answer runs again. Ordres opens and closes the column. Column closed: « Actifs : sol » above the play bar.
Empty: « Rien ne touche le sol. Ajoute un sol pour voir si la machine tient. » + Ajouter un sol.
Error: « Le sol traverse la pièce au départ. » + Mettre le sol sous la pièce. A stop in the middle: « Le calcul s'est arrêté à 1,2 s. Le début reste visible. »

## 4. Cran du couvercle — row B5.7

Space Assembler, tool Couvercle. Object: box 1 (`objects.md` section 3), filling not known.

1. View: the box is transparent, the lid is full, the opening points down. The two arms have a cyan outline. The two bumps are white.
2. Magnifier, true scale: hook of the arm, bump « Cran, 1 mm ».
3. Two numbers: « un bras : 0,188 N », « poids : 0,184 N » with an arrow down.
4. Card: « Il tient, mais de peu. Dis comment tu imprimes. » PC rows: Ça dépend « Il retient 0,188 N pour 0,184 N. »; Bon « Tu l'ouvres à la main : 12,5 N au plus. »; Bon « Bras pliés : 0,453 % pour 0,465 %. »; then « Pas compté : usure, poussière, charge longue, chute. Calculé, pas mesuré. » On the phone the rows are in Détail.
5. Field « Remplissage » in %, button « Rempli à fond ». This line is in the place of « Ce qui décide ».
6. Slider « Pencher la boîte », 0 to 180°. PC: 600 x 46, in the place of the field. Phone: 368 x 52.

Taps: « Rempli à fond » gives « Bon », « Le couvercle ne tombe pas, même boîte retournée. Il tient au moins 2,7 fois son poids. » Below 25 %: « Je n'ai pas de mesure pour une pièce remplie à moins de 25 %. » The slider turns the box and the arrow. Between the low and the high hold, the lid trembles in place.
Empty: « Touche une pièce mince ou un clip pour savoir s'il tient. » No material: « Il manque la matière du couvercle. » + Choisir. No catch: « Le couvercle glisse dès que tu penches la boîte de 7 à 21 degrés. » + Ajouter un cran.
Error: shared text.

## 5. Montage — row B11.19

Space Assembler, tool Montage (in Plus, and a line of Vérifier). The player takes the place of the tool bar. Object: clamp « Serre-joint » with the planted fault 5-D (arm hole 5.0).

1. View: Cadre, the nut that enters, its path in cyan (sideways, then 6 mm down). The screw and its knob wait below, with a red dashed line and « Refusé trou de 5,0 mm ».
2. List « Montage »: number, name, sign, word. Step 1 in hand: « De côté, puis 6 mm vers le bas. » Step 2 refused: « La vis mord dans Cadre : trou 5,0 mm, il faut 6,4 mm au moins. » + Voir, Corriger. Step 3: « Pas vérifié ».
3. Player 56 high: previous, Pause or Jouer, next, rail with one part for each step (red = refused, dashed = not checked), « Étape 1 sur 3 » (phone: « 1 sur 3 »).

Taps: a step of the list or of the rail goes to this step. Play stops before a refused step. One finger turns the view. The buttons and the rail change the step. A step in hand shows its sentence. Step 3: « Étape 3 non vérifiée. » A movement that is not checked is dashed in the view.
All good: « Ça se monte, en 3 étapes. » Turned over: « Patin tombe si tu retournes l'objet. »
Empty: « Il faut au moins deux pièces pour un ordre de montage. »
Error: « Le calcul a échoué sur {pièce}. Ton projet n'a pas changé. »

## Decisions on the drawings [AGENT]

- The page Circuit has its own bar: Placer, Tracer, Largeur, Mesurer, Plus (`screens.md` 2.3).
- The answer of the catch opens from Couvercle in Assembler. It is also the line « Cran du couvercle » in Vérifier.
- The player of Montage takes the place of the tool bar. It stops before a refused step.
- Wear, dust, a load of days and a fall are in the line « Pas compté ». They do not change the word (`screens.md` 2.4).
- Phone: the title « Cran du couvercle » is too long for the header with three buttons of 48. It is « Cran ».
- Card of the catch: the four sentences of `objects.md` 3.6 are shorter in the picture. The full sentences go in Détail.
- The two « tient » and the one « glisse » of the floor at 1.3 s are an example. The sheet gives the slip of each foot for each step (4 to 6 mm), not at one instant.
