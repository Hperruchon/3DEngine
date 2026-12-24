# One interface

Date: 2026-12-23. This file is the authority for names, places, gestures, colours, states and the answer card.
A sheet in `sheets/` or `five/` that says something else is wrong on that point. This file wins. The copies in this folder are corrected.

**The mock-up and this file** (review of 2026-12-24). The mock-up that the owner accepted (Q80) shows how the window looks and behaves. This file wins where the two disagree. A function that only the mock-up has is written here first, or it goes in the list of the next stop: it is not copied from the mock-up. Do not copy from the mock-up: the labels of the place tool (the frame is X to the side, Y in depth, Z up), a rounding on a cylinder, the red fill of a part in collision, nine places in the bar, « Contrainte » under « Plus », two tools « Déformer », the text « Tiens ton téléphone droit », the colours of the parts. The sizes and the names of this file win, also for the targets of the bar and of the buttons of a card. The corrections of `review-2026-12-24.md` for this file (reports 6 and 8) are written in it.
Marks: [HIS] = the owner decided it. [AGENT] = a choice of the agent, he sees it at the next big stop. [SEEN] = seen in the running mock-up today.

Sizes are in units of the window (dp on the phone). PC reference: 1440 x 900. Phones: 384 x 823 (reference phone), 411 x 858 (emulator), 360 x 640 (small), 384 x 700 (the same phone inside a browser, for the trial only).

## 1. Rules that decide the rest

1. One gesture has one meaning in the whole app. A mode can turn a gesture off. A mode can never give it a second meaning.
2. One word has one meaning. One thing has one name. A verb names an action (Vider). A noun names a thing that you place (Moteur, Couvercle).
3. One colour has one meaning. Colour is never alone: a sign or a word comes with it.
4. A tool has one home space. The ring can show it in another space. The search field finds it from each space.
5. Each function exists on the PC and on the phone. The place can change. The name, the order of the fields and the result do not change.
6. A new thing replaces an old thing. It is not added beside it.
7. A tool that does not exist yet is not drawn. No grey tool.
8. No information exists only on hover. The phone has no hover.
9. The hand works without the assistant. The assistant never blocks. [HIS]

## 2. The list

### 2.1 Spaces [HIS: five, in this order]

| Space | Icon | Key | Opens with | Phone |
|---|---|---|---|---|
| Dessiner | pencil | Ctrl+1 | no column | bottom bar, 60 high |
| Assembler | two squares | Ctrl+2 | no column | same |
| Animer | triangle | Ctrl+3 | no column, play bar | same |
| Vérifier | check mark | Ctrl+4 | the list of checks | same |
| Fabriquer | factory | Ctrl+5 | the list of parts | same |

Vérifier and Fabriquer open their list because the list is the space. The person can close it, and the device remembers. The other three open no column [HIS: no column by default].

The app opens on the start sheet « Feuille » [HIS]. « Récents » is an option of « Réglages » (section 2.3). On the sheet Rectangle is already in hand, so one finger draws at once. The mock-up does it today (`feuille()`, `attente='rect'`).

### 2.2 Tools

"Bar n" = slot n of the bar on the PC. "Plus" = the last slot of the bar. "Ring" = direction on the ring (N, NE, E, SE, S, SO, O, NO). The phone gesture is the same for each tool: touch the thing, then the tool in the bar; or press long and slide to the tool. A different gesture is written in the last column.

**Dessiner**

| Tool | Place | Ring | Icon idea | Key | Phone, if different |
|---|---|---|---|---|---|
| Rectangle | bar 1 | empty sheet N | rectangle | R | draw with one finger |
| Cercle | bar 2 | empty sheet E | circle with centre | O | draw with one finger |
| Extruder | bar 3 | face or outline N | flat shape, arrow up | E | pull the handle |
| Arrondir (Rond or Biseau), edge by edge: see C27 | bar 4 | edge NE | corner with an arc | A | pull the handle |
| Vider | bar 5 | face E | open box | V | |
| Trou | bar 6 | face SE | plate with a hole | T | |
| Répéter (nervures, copies, cercle) | bar 7 | face O | one block, three points | G | number pad |
| Plus | bar 8 | | three points | | |
| Tirer | Plus | face S | curve pulled up | | drag the skin |
| Déformer (Bomber, Plier, Tordre, Effiler) | Plus | | twisted strip | | |
| Libérer l'extérieur | Plus | | open padlock | | |
| Réunir (Réunir, Couper, Garder le commun) | Plus | | two shapes that overlap | | « Plusieurs », then two touches |
| Miroir | Plus | | two halves, one line | | |
| Habiller (texte, motif) | Plus | | letter on a curved face | | |
| Formes (boîte, cylindre, cône, sphère, tore) | Plus | | cube | | |
| Révolution, Balayage, Raccorder (B17.8, B17.10, B17.11) | Plus | | the icons of the mock-up | | |
| Décalquer une photo | Plus | | picture with an outline | | |
| Reprendre un modèle (STL, and STEP from B19.9) | start sheet and Plus | | arrow into a mesh | | file screen of Android |
| Point | Plus | face SO | cross with a dot | | |
| Percer (a circle drawn on a part becomes a hole in this part) | Plus of a sketch | circle on a part S | the icon of the mock-up | | |

With a sketch in hand the bar changes (B2.12) [AGENT, shown at the next stop]:
- PC: Rectangle, Cercle, Ligne, Arc, Contrainte, Extruder, Terminé, Plus. Rectangle and Cercle keep slots 1 and 2.
- Phone: Extruder, Contrainte, Rectangle, Terminé, Plus. While a contour is open: Ligne, Arc, Contrainte, Terminé, Plus.
- « Point » and « Percer » are in « Plus ». On the phone, « Plus » also holds each sketch tool that the bar does not show.
- « Contrainte » exists only here [HIS]. It is E on the ring of an outline.

**Percer** (B2.12). The person draws a circle on a part, then takes « Percer »: in « Plus », at S on the ring of the circle, or with the word « percer » in the field. The circle becomes a hole in this part. One undo gives the circle back.

**Cage** (B9.6 on the PC, B9.7 on the phone). This mode of « Tirer » has its own bar, and the bar never scrolls.
- PC: « Point, Bord, Face » in one slot, « Pli », « Symétrie », « Garder la matière », « Terminé », Plus.
- Phone: « Point, Bord, Face » in one slot, « Pli », « Symétrie », « Terminé », Plus.
- A tool with no slot goes to « Plus ». « Plusieurs » adds to the selection, on both.

The « Plus » of a sketch also holds from B17: « Rainure », « Couper », « Prolonger », « Décaler », « Courbe libre », « Trait d'aide ». « Lisse » is one more word in the list of « Contrainte ». So the bar keeps its 8 slots. « Couper » is here a tool of the sketch. The mode « Couper » of « Réunir » cuts one part with another. The two never show at the same time.
« Cotes » (always visible on the PC, in the ⋯ menu on the phone) also opens the panel of the named sizes from B17.15. A linked field has the small sign « ƒ ».

**Un contour se colle** (B2.11) [HIS, trial of 2026-12-24]. His words: the extrusions for a tongue are hard, and they need constraints between the drawing and the 3D. Cause: the outline moved on a grid of 5 mm, so it never met the edge of a box of 104 mm, and « Couvercle » was only in Assembler. Rule: within 12 points of an outside edge, an inside edge or the middle, the end of the outline takes this place and keeps it. Two ends that stick make the outline grow with the part. The label says « collé à 3 bords ». A size typed by hand frees that side.

**Vider asks for the place inside** (B4.4) [HIS, log of 2026-12-24, PC 1652 x 1212: tasks 1, 2 and 3 blocked, tasks 4 and 5 finished]. The card has the wall and the three inside sizes as fields. An inside size typed by hand sets « du dedans ».

**Couvercle in Dessiner** (B5.3). When the part in hand is hollow and has no lid, « Couvercle » takes the place of « Vider » in the bar and on the ring. « Vider » is then in « Plus » and in the list of steps.

**Card of the lid** (B5.3, B5.8, B5.13) [HIS, trial of 2026-12-24]. He asks: change the size of the lid, lock the slide or not, other kinds of lids, and the height of the rib of the slide. The mock-up has it. The card, from top to bottom:
1. Kind: « Glissière », « Emboîté », « Charnière ». « Glissière » is the first choice.
2. « Taille du couvercle, en mm »: length, width, thickness. The app keeps the difference with the box, so the lid still follows the box. The same three sizes are written on the lid and can be typed there.
3. Fields of the kind. Glissière: « Hauteur du rebord » (the material above the lid) and « Rainure, de chaque côté ». Emboîté: « Rebord dans la boîte » and « Jeu du rebord ». Charnière: « S'ouvre jusqu'à ». « Jeu du rebord » starts at the middle value of the function. A value that the person types stays with the lid: it is the optional `gap` of the kind `rim` (`registry.md` 5.1). « Glissière » and « Charnière » have no typed gap.
4. « Quand il est fermé »: « Libre » or « Tenu par un cran ». Our reading of "bloquer": the lid stays closed until a person pulls. He has not confirmed this reading.
A thicker lid, a higher rim or a deeper groove makes the outside of the box larger. The inside does not change. « Hauteur du rebord » is `lipThickness` in `registry.md`. A lid with screws comes with B11. A lid with magnets is an idea, not a row.

**Touch on a real phone** (the reference phone, 2026-12-24, by adb, in Chrome, page of 384 x 686 points) [SEEN]. The five tasks and the three kinds of lids work. Three rules come from this run:
1. A label of a size has a touch zone larger than its drawing. If the touch is outside the drawing and on a face of a part, the face wins. If not, the label wins. Before this rule, a touch on the front face opened the keyboard.
2. The keyboard takes 375 of 686 points. So a tool never needs a button that is below an open keyboard. A choice of a face never opens the keyboard.
3. The value of a joint never covers a label of a size. It moves up or down.
A tap by adb is exact. A thumb is not. So the owner still tries it at each stop.

**Languette** (B5.12). Place: « Plus », and « Languette » in the list of tools of an edge. Way: touch one edge or the whole rim, see the tongue in cyan, write thickness and height, touch the other part if there is one: its groove comes with the gap of the function. « Créer ». Idea read on 2026-12-24: SolidWorks has one command "Lip/Groove" that asks for the two bodies, the edges and the gap. Its weak point in the forum of its users: a change of one part can break the other. Here the two shapes are one group with one undo, and the groove reads its sizes from the tongue (`registry.md` 5.1).

**Assembler**

| Tool | Place | Ring | Icon idea | Key | Phone, if different |
|---|---|---|---|---|---|
| Placer (déplacer, tourner, face contre face) | bar 1 | part N | cross of arrows | P | drag the part |
| Fonction (the ten functions) | bar 2 | face NE | two lines, a gap, two arrows | N | touch face, tool, other face |
| Liaison | bar 3 | part E | two rings | L | touch two parts |
| Kinds on the card of « Liaison » | card | | | | Fixe, Pivot, Glissière; from S11.3 also « Pivot glissant » and « Rotule » |
| Couvercle (glissière, clip, charnière). The answer of the catch opens here, and it is the line « Cran du couvercle » in Vérifier | bar 4 | open rim E | box with a lid that slides | | |
| Fixer (vis, écrou, insert) | bar 5 | part SE | screw | | « Catalogue » is inside |
| Moteur | bar 6 | part or joint O | motor with its shaft | | |
| Câbler | bar 7 | component E, « Brancher » | plug | | no drag |
| Plus | bar 8 | | three points | | |
| Ressort | Plus | joint S | spring | | |
| Limites | card of the joint | joint E | arc with two stops | | |
| Bouger (try a joint by hand) | | joint N | hand | | drag the part |
| Transmission, Frottement: the kinds are below | Plus, and card of the joint | | gears; two rough lines | | |
| Éclater | Plus | part S | four arrows out | | slider |
| Cacher: see « Pièces cachées » | Plus | NO in each ring | closed eye | H | |
| Couleur (B18.3) | Plus | | palette: Bleu #4f7fe8, Jaune #f0d53c, Olive #5f6f3a, Rose #f0a8d0, Blanc #eceff2, Brun #b98a5e, Prune #c65a9e; then « Uni » and six textures | | card « Couleur de {pièce} » |
| Groupe | Plus | | dotted frame | | « Plusieurs » |
| Circuit | Plus, and in Câbler | | square with tracks | | opens a page |
| Montage. Its player takes the place of the tool bar, and it stops before a refused step | Plus, and in Vérifier | | 1, 2, 3 | | one finger turns the view; previous and next buttons, or a tap on the rail (C33) |

**Kinds on the card of « Transmission »** (S3.7) [accepted with the mock-up]. The list shows only the kinds that fit the driven joint. A kind that the engine does not have yet is absent (section 1, rule 7).

| Kind | It drives | Fields, with the first value |
|---|---|---|
| Vis et écrou | Glissière | « Avance par tour » 8 mm |
| Pignon et crémaillère | Glissière | « Diamètre du pignon » 20 mm |
| Vis sans fin et roue | Pivot | « Dents de la roue » 30, « Filets de la vis » 1 |
| Engrenage | Pivot | « Dents du premier » 20, « Dents du second » 40 |
| Courroie | Pivot | « Poulie du moteur » 20 mm, « Poulie entraînée » 40 mm |

- All five use one formula, `q = G * z + g0` (`sheets/pieces-reliees.md` 3.9). Pignon et crémaillère: distance = pi x diameter x turns. Vis sans fin et roue: turns of the wheel = threads / teeth x turns of the worm.
- Each kind also has « Rendement », in %. Its value comes from the data sheet of the transmission (`registry.md` 3.3). Do not copy the first value of the mock-up, 100 %: it hides the loss.

**Collision** (B2.8) [HIS: the app warns, it does not block]. A pull or a motion that makes two parts overlap never stops. The two parts get a red outline, and the answer « Collisions » says refusé.
- « Arrêter au contact » is a switch in « Plus » of Assembler, off at the start. When it is on, a pull by hand stops at the first new contact. It is a setting of the device, and it never changes a check.
- « C'est voulu » is a button of the answer. It keeps this contact as intended, as one undo step (`AddIntendedContact`). The word then follows `annex.md` 4.
- Vérifier lists these pairs under « Emboîtements voulus ». « Signaler de nouveau » beside a pair removes the intention (`RemoveIntendedContact`).

**Pièces cachées** (B2.8) [HIS, trial of the mock-up: hide a part, then show all again]. A hidden part must never look deleted.
- While a part is hidden, a chip stands under the top bar: « 1 pièce cachée, **Tout montrer** » or « {n} pièces cachées, **Tout montrer** ». A touch shows all parts.
- While a part is isolated, the chip says « Seulement : {pièce}, **Tout revoir** ».
- Each line of the column « Pièces » has an eye that hides or shows this part. The line of a hidden part is pale.

**Animer.** There is no tool bar. There is one play bar.

| Item | Place | Icon | Key | Phone |
|---|---|---|---|---|
| Jouer, Pause | play bar, left, 56 high | triangle, two bars | J | touch |
| Time rail, with one mark for each order | play bar | line | arrows, when the rail has the focus | drag |
| Time, « 0,8 s » | play bar | | | always visible |
| Speed, « x 1 », then 1/2, 1/4, 1/10 | play bar | | | in the ⋯ menu |
| Ordres | play bar, right | list | | opens a sheet |
| Moteur, Ressort, Limites, Bouger | ring on a joint | as in Assembler | | long press |

« Ordres » opens one column named « Programmer ». Its first part is the list of orders, then a field for a new order, then « Écrire tous les ordres en texte ». This button shows the whole list as text, and « Revenir à la liste » goes back (S3.8). Under it, four folded lines: Scène, Capteurs, Conditions, Essais. There is one list of orders, not two (conflict C13). When the column is closed, one line over the play bar recalls what still acts: « Actifs : sol, 1 condition ».

**Vérifier.** Bar: Mesurer (M, ring N), Équilibre (ring E). The list holds one line for each check that exists: Jeux, Parois, Collisions, Équilibre, Mouvement, Sol, Solidité, Montage, Câblage, Circuit, Fabrication. A touch on a line opens its answer near the part. « Équilibre » says if the object stands or tips, with its margin in mm. Its calculation is `CheckStance` (S7.12), so the line and the tool are absent before that row [AGENT]. Under the checks, « Mesures » shows « Masse » and « Taille ». They have no sign and no word: a measure is not a check. The « Bilan » does not count them. From S11.5 the answer « Mouvement » of a joint with two movements offers « Vérifier un seul chemin ».

**Fabriquer.** List: one line for each part (Pièce, Procédé, Matière, word). Actions: Récupérer les fichiers, Plan coté, Notice, Liste d'achat, Comparer, Plan de coupe.

**Always visible.** Back, name of the object, « Bilan » (section 2.4), Annuler (Ctrl+Z), Rétablir (Ctrl+Y), Assistant. On the PC also: Pièces (C), Cotes, Liaisons, Couleurs, Isoler (I), Cadrer (F), Vues (Shift+F), Réglages. On the phone these eight are in the ⋯ menu.

**Repère** (B2.17) [HIS, 2026-12-24: « il manque un repère de coordonnées »]. In the mock-up since this day.
- Three axes at the bottom left, in each space, on PC and phone. X goes right, Y goes away, Z goes up. A touch on a letter looks along this axis. A second touch looks from the other side.
- Beside them, the place of the thing in hand: X, Y, Z in millimetres, and from which origin.
- A touch on these numbers opens three lines: « Origine du projet », « Origine sur la face touchée », « Montrer l'origine ». With the origin on a face, Z leaves this face. So he reads the distance from any face to any other.
- The origin is a choice of the view. It moves no part and changes no size.
- The axes have pale red, green and blue, always with their letter. They are not signs of good or refused. [AGENT]
- When there is no free place, the numbers leave first and the axes stay. An open sheet or answer on the phone hides both.

**Caméra et lumière** (B7.12, B7.13) [HIS, 2026-12-24: « c'est de bons outils que l'on doit ajouter »]. Place: « Vues », on the PC and in the ⋯ menu of the phone. The mock-up shows the light and the shadow, but has no tool to change them.
- Camera: his views with a name, a lens or no perspective, and « Suivre cette pièce » in Animer.
- Light: he pulls the sun on the part. Direction, force and shadow. Three ready lights: Travail, Photo, Contre-jour.
- « Travail » is the light of each day. It is even, so a sign or a fault is never in the shadow.
- The picture of the page Fabriquer (B7.8) uses the view and the light that he chose.

**Histoire** (B2.18). A line « Histoire » at the foot of the column Pièces, folded. It opens the list of steps, the last one first. A touch on a step shows its part. On the phone it is in the ⋯ menu. [AGENT]

**Coupe** (B2.14). « Vues », then « Couper ». A plane shows on the part: he pulls it, or gives its distance. « Tourner la coupe » takes X, Y or Z. A second touch on « Couper » removes it. It changes no part. [AGENT]

### 2.3 Pages

A page replaces the 3D view. It has a name and one arrow back at the top left, always at the same place.

Feuille (start) · Récents · Plan coté · Circuit (three views: Schéma, Tracé, Dans la boîte) · Notice (two parts: Montage, Câblage) · Liste d'achat · Catalogue · Comparer · Plan de coupe · Réglages.
The page Circuit has its own bar: Placer, Tracer, Largeur, Mesurer, Plus. « Récupérer les fichiers » is in the top bar on the PC and above the bar on the phone. [AGENT]
« Réglages » has the parts Langue, « Au démarrage » (« Feuille » at the start, or « Récents »), « Outils » (« Barre et anneau » at the start, or « Anneau seul »: section 3.1), Assistants (B16.2, B16.16) and « À propos » (B16.10). These choices are settings of the device. They never go into the project. « Conversation » also holds « Demandes » (B16.2). While an access is open, « Assistant » has an amber dot and the word « ouvert ».

Catalogue is a page on the phone and a column on the right on the PC.

### 2.4 Cards and windows

| Name in the plan | What it is | Where | How many |
|---|---|---|---|
| Plaque | one value and the next three tools | on the thing in hand | 1 |
| Réglage | the fields of a tool with more than one value | PC: near the part. Phone: bottom | 1 |
| Réponse | the answer of a check or of a motion | section 5 | 1 |
| Bilan | the overall word: sign, word, count | under the name of the object | 1, always visible |
| Colonne | Pièces, Programmer, Catalogue, Câblage | PC: 320 wide. Phone: sheet at the bottom | 1 for each side |
| Proposition | what the assistant wants to change, amber: before and after on the part, with « Accepter », « Refuser », « Demander un changement » (B2.13). It takes the place of the « Réponse », which folds. The work goes on while it waits [AGENT] | near the part. Phone: bottom | 1, the others wait in Conversation |
| Conversation | the assistant, amber | PC: right. Phone: sheet at the bottom | 1 |
| Avis court | one sentence, white, for 4.2 s, or 75 ms for each letter if this is longer | above the bar, never on a card | 1 |

A « Réglage » and a « Réponse » are the same component. They never show together. While a « Réglage » is open, the answer folds into the « Bilan ». « Créer » closes the « Réglage » and opens the answer.

**Fiche de la pièce** (B2.7, B2.8). This panel is a « Colonne ». Its fields, in this order on both devices: Place (X, Y, Z, angle), Dedans, Dehors, Matière with the mass, Procédé, Couleur with the texture, « Supprimer ». A field that a part does not have is absent.

**Card of the joint** (S3.7). Its fields, in this order on both devices: Genre, Position (the person tries the joint there), Limites, Transmission, Frottement, Moteur, then « Retourner » and « Supprimer ».

**The field** « Écris ce que tu veux » (B2.9). It stands above the bar in Dessiner, Assembler and Vérifier. It is absent in Animer and Fabriquer, and on the phone while a « Réglage » is open. In Animer, Ctrl+K opens « Ordres » and goes to the field of the list. With no assistant the field reads:
- the name of a tool or of a space;
- a tool with its value: « rayon 5 »;
- sizes: « 100 × 60 × 30 », « largeur 63,2 », « couvercle à 63,2 »;
- a number alone: the value in hand;
- a clear order, as below.

No row gives the voice. So the field does not say « ou dis », and the button « Parler » of the mock-up is not copied.

**Ordre clair** (B2.9) [HIS: do a clear order at once, as « socle plus large »]. The field reads this order alone, without the assistant. The order names one part, or the part in hand, and one size. It gives a value, « plus », « moins » or « de 100 à 140 mm ».
- The app does it at once, as one undo step. One line shows what changed, with « Un peu moins » (half of the change), « Un peu plus » (one and a half times the change) and « Annuler ».
- An order with no number changes the size by 20 %. With « un peu » it is 10 %, with « beaucoup » 50 %, as in the mock-up [AGENT].
- If two parts or two sizes fit, the app asks « Laquelle ? » and changes nothing.
- A sentence that the field cannot read goes to the assistant, and the answer is a « Proposition ».
- An order that an assistant sends runs at once only when B16.2 permits direct changes for the session. If not, it is a « Proposition ».

**Idées** [HIS: one idea or five, beside the part]. Up to five ideas of the assistant can stand beside the part, each with a number. On the phone one idea shows at a time.
- « Prendre » takes the whole idea. « Prendre cette pièce » takes one part of it. « Écarter » puts it away. Each take is one undo step.
- The work goes on while the ideas stand there. What the person changed in the meantime stays. If the idea changes the same size, the value of the idea wins, and the app says it.
- B2.13 shows one proposal only. The ideas beside the part come after it, in row B16.15.

« Bilan »: the worst word of all checks. Order: refusé, périmé, pas vérifié, ça dépend, bon. Text: « Refusé (1) ». A touch opens the list of Vérifier. « Bon » shows only when each check of the list ran and gave « bon », and it says how many: « Bon, 4 contrôles sur 4 ».

**« Pas compté » is not « Pas vérifié ».** [AGENT] A limit that is the same for each object (wear, dust, a load that stays for days, a fall, vibration) goes in the line « Pas compté : … » of the card. It is always written, and it does not change the word nor the « Bilan ». « Pas vérifié » is only for a value or a calculation of **this** check that is absent and that somebody can give. Reason: if not, « Bilan » can never say « Bon », and the word loses its use. If the person asks exactly this question (« et après un mois ? »), the answer to the question is « Pas vérifié ». **Exception: a load that stays because of the use of the object.** A fixing with `Stays` = `months`, a clip that stays bent when it is closed, a hook or a rail that carries a weight: the line « Charge longue » has the word `not-verified`, so the whole is not "bon". The closed catch of box 1 carries nothing, so it has no such line.

### 2.5 States

| State | Sign | Colour | Text model | Button |
|---|---|---|---|---|
| Vide | none | text | what is absent, then the first gesture | the first tool |
| Under 1 s | none | | no text | |
| 1 s to 10 s | ring that turns | text | « Calcul : 0,8 s sur 2 s. » or « Calcul 2 sur 7. » | Arrêter |
| Over 10 s | ring and percent | text | « Le calcul continue. Tu peux dessiner. » | Arrêter |
| Bon | ✓ | green | place, number, what stays free | |
| Refusé | ✕ | red | place, instant, cause | Voir, Corriger |
| Ça dépend | ◐ | text | the value that decides, low and high | Voir, Corriger |
| Pas vérifié | ? | text | what is missing for this check | the tool that gives it |
| Périmé | clock | grey text, grey curve | what changed | Recalculer; in Animer: Jouer |
| Error | ? | text | « Le calcul s'est arrêté ici : {lieu}. Ton dessin n'a pas changé. » | Recalculer |
| Stopped by the person | ? | text | « Calcul arrêté. Ton dessin n'a pas changé. » | Recalculer |

- An error and a stop always have the word « pas vérifié ». Never no word.
- Périmé: a check under 1 s runs again alone, so the person sees no « périmé ». A longer check stays « périmé » until the button. The old curve stays, in grey.
- The word is a field of its own. The sentence in the language file does not contain it. So « Bon. », « Bon : » and a sentence without a word cannot exist together. The window writes sign, word, then the sentence on its own line.

### 2.6 Texts

One language file. French first. These keys are shared. A sheet must not write its own version.

| Key | Text | Replaces |
|---|---|---|
| run.stop | Arrêter | « Annuler » for a run |
| run.again | Recalculer | Refaire, Refaire le calcul, Recommencer, Réessayer, Contrôler à nouveau |
| run.play | Jouer | |
| see.place | Voir | Voir l'endroit, Montrer le coin, Montrer comment |
| see.detail | Détail | Voir le calcul, Voir les 3 calculs, Voir la courbe |
| fix.ask | Corriger | Proposer une correction, Changer |
| fix.apply | Appliquer | « Garder » for a correction |
| make | Créer | Poser, Relier (wire) |
| add | Ajouter | Poser le sol, poser un moteur |
| mode.end | Terminé | Finir |
| undo | Annuler | |
| agent.yes, agent.no | Accepter, Refuser | |
| trial.keep | Garder l'essai | |
| files.get | Récupérer les fichiers | Exporter, Tous les fichiers |
| files.anyway | Récupérer quand même | Sortir quand même |
| not.counted | Pas compté : {liste}. | « Air : pas compté » as a line of its own |
| not.measured | Calculé, pas mesuré. | |
| select.many | Plusieurs | |
| empty.motion | Rien ne bouge encore. Touche une liaison pour ajouter un moteur. | |
| stale | {chose} a changé. | Tu as changé {chose}. |
| not.enough.memory | Trop gros pour ce téléphone. Continue sur le PC. | |
| agent.none | L'assistant n'est pas relié. Tous les outils marchent sans lui. | |

« Annuler » means undo, and only undo. All other texts of the nine sheets stay, with the words of this table. Punctuation: one space before « : », decimal comma, no dash between two parts of a sentence.

## 3. Gestures and keys

### 3.1 One table for the app

| Gesture on the phone | Mouse | Meaning everywhere | Off in |
|---|---|---|---|
| tap | click | select; on a value: edit; on a curve or a coloured part: read the value | |
| double tap | double click | isolate the part, and back | sketch, Circuit |
| one finger on a handle, or on the movable part in hand | left drag | moves it | |
| one finger elsewhere, 3D | left drag | turns the view | |
| one finger elsewhere, page | left drag | draws if a drawing tool is in hand, else moves the page | |
| two fingers | wheel; middle drag; Shift and left drag | zoom and move | |
| long press | long press or right click | opens the ring on the thing under the finger | |
| long press, slide, release | the same | chooses the tool in that direction | |
| two-finger tap | Shift+H | shows all hidden parts | sketch, free form |
| three-finger tap | Ctrl+Z | undo | |
| four-finger tap | Ctrl+Y, Ctrl+Shift+Z | redo | |
| Back of Android | Esc | closes the front thing: ring, card, page, then mode | |

« Plusieurs » is a button in the bar. While it is on, each tap adds or removes one thing. The PC has it too. Shift and click does the same on the PC.

The time of the long press is 280 ms, as in the accepted mock-up [AGENT]. The present app uses 500 ms (ADR-0029 item 4). B2.8 changes it.

**The bar teaches the ring** (B2.8) [HIS: a bar at the start, then the ring as the natural way]. At the second use of a tool from the bar that is also on the ring, one short notice says it one time: « Plus vite : appuie longtemps au même endroit. {Outil} est {en haut à droite}. » « Réglages » has « Outils »: « Barre et anneau » at the start, or « Anneau seul ».

### 3.2 Keys

| Key | Meaning |
|---|---|
| Space, Ctrl+K | the field « Écris ce que tu veux »; in Animer, the field of « Ordres » |
| a digit | the value of the thing in hand; if nothing is in hand, the field |
| Enter, Tab, Esc | confirm; next field; close or stop |
| Delete | deletes the thing in hand |
| arrows, + and - | turn, zoom |
| R O E A V T G, P N L, J, M | the tools of section 2.2 |
| H, Shift+H, I, C, F, Shift+F | hide, show all, isolate, column, frame, views |

A letter follows the letter of the keyboard, not the place of the key. No key works while a field has the focus.

### 3.3 What changes in the present app

Read in `docs/adr/0026` item 3, `docs/adr/0029` item 4 and `3DEngine.Core/Input/InputSamples.cs` (P0.286 changes the names of the projects):
- today a long press and a right click HIDE a part. They must open the ring. « Cacher » is on the ring at NO and on H. This amends ADR-0026 item 3 and ADR-0029 item 4.
- today the keys 1, 3, 7 and 0 choose a flat view, and L shows lines. A digit is now a value, and L is Liaison. The views go to Shift+F, the lines to a switch of the page « Plan coté ». This amends ADR-0138 and ADR-0166 item 3.
- today the free handle is yellow (ADR-0241). It becomes cyan.
- `3DEngine.Vulkan/SdlInput.cs` maps no Back of Android. Add it with the five spaces.

## 4. Conflicts and decisions

### 4.1 Places

| # | Conflict | Decision |
|---|---|---|
| C1 | The answer: fixed band at the bottom (`plan.md` page « Les deux outils de simulation à l'écran », `five/ecrans.txt`) against a card near the part (Q69 B). | Card near the part. The band is dead. |
| C2 | Card size: 340 x 212 (`pieces-reliees`), 320 wide (`sol-chocs-marche`), 368 x 180, 40 % of the height, or the lower third on the phone. | One size rule, section 5. |
| C3 | Who builds the card: milestone 1 (`nervures-fabrication`), S24 (`resistance`), C9 (`annex.md`), EL-09 (`electronique`), PCB8b (`circuit-imprime`). | Built one time, in the lane of the boxes, at milestone 2 with the new window. All others use it. |
| C4 | Four spaces (`plan.md` step 4 and milestone 2) against five. | Five. |
| C5 | Circuit in Dessiner (`circuit-imprime`), Câbler in Assembler (`electronique`). They share one list of connections. | Both in Assembler. Circuit is a page. |
| C6 | « Solidité » has no space in its sheet. The mock-up has it in Vérifier. | Vérifier. |
| C7 | « Montage », « Notice », « Liste d'achat » have no space. | Montage: Assembler, with its line in Vérifier. Notice and list: Fabriquer. |
| C8 | Two instruction pages: « Notice » and « Notice de câblage ». | One page « Notice », two parts. |
| C9 | Material: panel of the part (mock-up), line of Fabriquer (`nervures-fabrication`). | One value. Both places show it and change it. The panel is « Fiche de la pièce » (section 2.4). |
| C10 | Right column opens alone in Animer on the PC [SEEN], against « Aucune colonne ». | No column in Animer. |

### 4.2 Names

| # | Two names or two meanings | Decision |
|---|---|---|
| C11 | « Carte »: the answer, the electronic board, the PCB tool, one of its views. | On screen « carte » is only a bought electronic board. The answer has no name on screen. The tool is « Circuit », its view « Tracé ». |
| C12 | « Liaison »: joint, but also electrical connection in the texts of `circuit-imprime`. | Joint only [HIS]. Electrical: « branchement ». |
| C13 | Two lists of orders: the list of Animer and the line « Programme » of Programmer. | One list, « Ordres ». |
| C14 | « Fermer » a box, « Fermer » a card. | The tool is « Couvercle ». |
| C15 | « Ajuster » (mock-up) and « Fonction » (`annex.md`). | Fonction. |
| C16 | « Visserie » (mock-up), « Fixer » and « Catalogue » (`vis-montage`). | Fixer. The catalogue is inside. |
| C17 | « Coque » (mock-up), « Vider » (plan). | Vider. |
| C18 | « Galbe », « Torsion » (mock-up), « Plier, Tordre, Effiler », « Tirer la forme » (`forme-libre`). | Tirer (one side or the cage). Déformer (four ways). |
| C19 | « Relier »: a tool that joins two outlines, a group of tools, a button for a wire. | Raccorder (outlines), no group name, « Créer » (wire). |
| C20 | « Poser »: one of the ten functions, a button for ribs, a motor, a floor. | The function only. Buttons: Créer, Ajouter. |
| C21 | « clé » (mock-up) and « ordre ». | Ordre. « Poser une clé » goes away. |
| C22 | « Voulu / Simulé / Obtenu ». « Voulu » has two meanings. | « Demandé » and « Calculé ». Both show together. No switch. |
| C23 | « Fixée » (`sol-chocs-marche`), « Tenue par » (`pieces-reliees`). | « Tenue par : {pièce} » or « Rien ne la tient ». |
| C24 | « Essai »: a saved run, and one run of a low and high group (« essai 2 sur 7 »). | Essai = saved run. The other is « Calcul 2 sur 7 ». |
| C25 | « Retirer » (component) and « Supprimer ». | Supprimer. |
| C26 | Patterns in two tools: Répéter and Habiller. | Répéter repeats a shape. Habiller puts a picture or a text on a skin. |
| C27 | Arrondi and Chanfrein are two tools that act on the same edge. | One tool « Arrondir », switch Rond or Biseau. Two steps stay in the engine. One tap rounds ONE edge, never the whole outline [HIS, 2026-12-24]. The tool stays in the hand: a tap on another edge adds it with the same value, a tap on a chosen edge removes it, a tap on a face or « Terminé » ends. « Tout le tour » and « Les 4 coins » are buttons, never the default. With a face selected, the tool waits for an edge. A round corner makes its two edges one smooth line, so the round follows that line, and the window says it. |
| C28 | Six names for "calculate again", three for "go there", three for "apply". | Section 2.6. |

### 4.3 Gestures

| # | One gesture, two meanings | Decision |
|---|---|---|
| C29 | Long press: ring (mock-up), hide (present app), add to the selection (`forme-libre`), read a value (`resistance`), change a point of a wire (`electronique`). | Ring, always. Selection: « Plusieurs ». Value: tap. Wire point: drag it, or its ring (Bouger N, Attacher E, Supprimer S). |
| C30 | A digit: field (mock-up), number pad (`forme-libre`), flat view (present app). | Section 3.2. |
| C31 | Répéter is at E on a side face and at O on a top face. Point is at SO in Dessiner and at SE in Assembler (mock-up, `menuAnneau`). Its own comment says that a tool never changes direction. | Répéter O. Point SO. Couleur leaves the ring. |
| C32 | A finger on the curves moves the time and scrolls (mock-up). | It reads the value and moves the time. There is one curve in the card, so nothing scrolls. |
| C33 | Swipe: next step in Montage, next part in Fabriquer, card down. | Swipe turns pages in a page only. It never closes a card. |
| C34 | No sheet says what Back of Android does. | Back = Esc. |

### 4.4 Colours

| # | Conflict | Decision |
|---|---|---|
| C35 | Ribs of the person in amber before « Poser » (`nervures-fabrication`). Amber is the assistant. | Cyan. Amber is only for the assistant. |
| C36 | Curve: demanded grey and calculated cyan (mock-up); demanded dashed cyan and calculated solid white (the picture that he chose for Q69 B). | The picture: demanded = dashed cyan, calculated = solid #eaf2fb, low to high = grey band. |
| C37 | Two reds (#ff8d84 and #ff5a66), two greens (#7fe3a1 and #8cf4bf of `Theme.cs`). | #ff8d84 and #7fe3a1. |
| C38 | No sheet gives a colour for ça dépend, pas vérifié, périmé. | Text colour and a sign. No yellow and no orange: they look like the assistant. |
| C39 | « The colour of the card is the colour of the worst line » (`pieces-reliees`) against word and sign. | Sign and word have the colour, and a line of 3 on the left edge. The card stays dark. |
| C40 | Parts, wires and copper can be red, orange or gold. | Verdict colours and amber are never a fill of a part. They are a sign, a word or an outline. Copper: pale gold full above, blue-grey hatched below, with a label. |
| C41 | Five load colours are not chosen. | One violet scale from dark to light: #3b2f73, #5a49a6, #7f6fd0, #ab9fe8, #dcd6fb, each with its word. It has no cyan, amber, green or red. |

Cyan #30eaff = you: what you hold, what you ask, what you are about to create. Amber #ffa040 = the assistant. Contrast on the panel #0f1d31: text 14.99, second text 8.80, cyan 11.56, amber 8.35, green 10.81, red 7.57, grey of périmé #8fa3bc 6.56. All are above 4.5.

### 4.5 The phone and the PC

| # | Difference | Decision |
|---|---|---|
| C42 | Targets of 44 (`autres-fabrications-et-air`, the brief of the mock-up) against 48 (ADR-0221). | 48 on the phone. Rows of 30 on the PC (ADR-0175). |
| C43 | "Same functions, except the opening of KiCad" (`circuit-imprime`). | The app reads and writes the file on both devices. It starts KiCad on none. No exception stays. |
| C44 | A whole-part strength run can be too big for the phone (`resistance`). | It stays « pas vérifié » and says to continue on the PC. This is a limit of memory. Write it on the page of each big stop. |
| C45 | PC: folder. Phone: one .zip. | Accepted. Same button, same files inside. |
| C46 | The phone has no assistant and no field today (`docs/fr/ce-que-l-app-sait-faire.md`). No sheet gives this work. | The field comes at milestone 2: it runs tools and values alone. The link of the assistant is block B16 (B16.2 for the way through the PC, B16.13 to B16.18 for the key). Until it exists the field shows « L'assistant n'est pas relié. » |
| C47 | Shift adds to the selection. The phone has no Shift. | « Plusieurs », on both. |
| C48 | The phone version of the mock-up hides Cadrer, Cotes, Liaisons, Couleurs and the time. | The ⋯ menu holds the first four. The time is on the play bar. |
| C49 | Top bar of the phone: 8 buttons of 40. At 48 they take 384 of 384, and the name has no room. | Back, name with « Bilan », Annuler, Rétablir, ⋯, Assistant. 5 x 48 = 240, so 144 stay for the name, 120 at 360. |

### 4.6 The first screen is too full

On 2026-12-23 the mock-up had 17 tools in Dessiner, and 4 of them did nothing [SEEN]. Assembler had 10, and 2 did nothing. The sheets add more than 15 tools. So these rules apply:

1. A bar holds at most 8 slots on the PC and 5 on the phone. « Plus » is the last slot. On the phone each slot is 76 wide at 384, and 72 at 360.
2. The bar never scrolls sideways. A tool out of view is a tool that does not exist for the person. A row of ideas or of objects can scroll sideways, if the next item is partly visible.
3. On the PC each tool keeps its slot. On the phone the bar shows the first four tools that can act on the thing in hand.
4. « Plus » opens a panel with all tools of the space, by name, with the search field at the top.
5. A ring holds at most 8 tools. A tool has the same direction in each ring.
6. A new tool enters the bar only if another tool leaves it. Otherwise it goes to « Plus ».
7. The start sheet has one field, three ideas and the objects. A new tool adds nothing there. The three ideas are examples that open and work with no assistant: a box with a lid, a linear axis, an arm [AGENT]. An example is absent until its functions exist (section 1, rule 7). A request to the assistant shows only when an assistant is connected. Under the objects: « Ouvrir un fichier ».

### 4.7 Smaller conflicts

| # | Conflict | Decision |
|---|---|---|
| C50 | Order of the worst word: given by `vis-montage` and `electronique` without périmé, not given by others. | Refusé, périmé, pas vérifié, ça dépend, bon. |
| C51 | Périmé: alone (`autres-fabrications-et-air`, `nervures-fabrication`) or by a button (others). | Under 1 s alone. Longer by the button. |
| C52 | An error with a word (`pieces-reliees`) or without (`resistance`, `vis-montage`, `electronique`). | Always « pas vérifié ». |
| C53 | One example, four numbers: 87 mm (picture), 88 (`plan.md`), 84 (`pieces-reliees`), 78.4 in the mock-up at 0.5 s (gap 61.6 mm) [SEEN]. | A screen shows the number that its own calculation gives. No text on a page repeats a fixed number for the trial. |
| C54 | Two series of five trials: the box (`plan.md`) and the simulation (same file, « Tes essais »). | One series of five, section 6. The simulation trials with a floor and a sensor go to the big stops. |
| C55 | « Task 1 of the mock-up » runs at milestone 2 (`annex.md`), but « Vider » exists at milestone 4. | At milestone 2 the test cuts a second box. The test of the way with « Vider » comes at milestone 4. |
| C56 | Three buttons in a card (`sol-chocs-marche`), four named actions (`resistance`). | At most three buttons. |

## 5. The answer near the part

One component. [HIS: near the part, movable, dockable at the right or at the bottom, on both devices, Q69 B.]

### 5.1 Content, from top to bottom

1. Top bar: sign, word, name of the part. At the right: place (three choices), fold, close. The whole bar is the handle.
2. One sentence, two lines at most: place, instant, cause.
3. The evidence: one curve, OR at most four rows. A row has its own sign and word.
4. « Ce qui décide : … ». Only for refusé and ça dépend.
5. Small line: « Pas compté : … Calculé, pas mesuré. »
6. At most three buttons, in this order: Voir, Corriger, then one of Garder l'essai, Recalculer, Détail. In the answer « Collisions » the third button is « C'est voulu ».

With several motors or several checks the worst is in the sentence. The others are one folded line: « 7 autres liaisons ».

« Corriger » replaces lines 3 to 5 with at most three proposals. Each proposal was calculated on a copy with the same check. It shows before, after and its cost. « Appliquer » is one undo step. If no proposal gives a better word, the card says « Je n'ai rien trouvé qui passe. »

### 5.2 Size

| | PC | Phone upright | Phone on its side |
|---|---|---|---|
| Near the part | 340 wide, 260 high at most; 318 with a curve or rows | screen width minus 16, 260 high at most; 318 with a curve or rows | 340 wide, if a free place exists |
| At the right | 320 wide, from the top bar to the play bar | not offered | 320 wide, full free height |
| At the bottom | full width, 226 high at most; 250 with a curve: text at the left, curve at the right | full width, 260 high at most; 300 with a curve | not offered |
| While « Corriger » is open | 420 high at most, never more than 62 % of the height; at the bottom 276; at the right no limit | 320 high at most, never more than 54 % of the height | at the right, full free height |
| Folded | one line of 32 | one line of 48, its text on two lines at most | one line of 48 |

These are the sizes of the accepted mock-up (Q80). They replace the limit of 260 for each card.

- PC: bar 34 with buttons of 30, curve 106, action buttons 32. The curve is 150 high at the right and 142 at the bottom.
- Phone: bar 48 with buttons of 48, curve 98, action buttons 48. « Ce qui décide » is in Détail there.
- A « Réglage » is 316 wide on the PC. On the phone it takes the full width at the bottom, 58 % of the height at most. A value line of 48 and a number pad of 4 rows of 48 make 240.
- The top bar 52, the spaces 60 and the play bar 60 stay. The table gives the units that an open card leaves to the view:

| Card on the phone | 384 x 823 | 411 x 858 | 384 x 700 | 360 x 640 |
|---|---|---|---|---|
| 260 | 391 | 426 | 268 | 208 |
| 300, at the bottom with a curve | 351 | 386 | 228 | 168 |
| 318, near with a curve or rows | 333 | 368 | 210 | 150 |
| 320, « Corriger » | 331 | 366 | 208 | 148 |

- At 360 x 640 the card starts folded at the bottom. So the view keeps at least 200 units until the person opens the card.
- On its side, the phone puts the five spaces in the top bar, so the free height is 384 - 52 - 60 = 272.
- « Not offered » does not remove a choice of the owner. Upright, 320 at the right would leave 64 units of view. On its side, a card at the bottom would leave 12.

### 5.3 Where it opens

0. It opens by itself after « Créer », after « Jouer » and after a touch on a line of Vérifier. It also opens when a check goes from another word to refusé. It never opens during a gesture, a motion, a « Réglage » or a proposal. If the person closed it, only a new refusé opens it again.
1. Take the box of the named part and of the marked place on the screen.
2. Try right, left, above, below, 12 units away. Take the first place that is inside the view and does not touch these two boxes.
3. If no place works, dock at the bottom. On its side, the phone docks at the right.
4. A thin line goes from the card to the marked place. The line follows the part. The card does not move while the motion plays.
5. If a turn of the view puts the part under the card, the card goes to the next free place after the finger is up.
6. If the person moves the card, it stays there for this answer. The next answer opens there only if it does not hide its part.

### 5.4 Move and dock

- Drag the top bar. Within 48 units of the right edge or of the bottom edge, a cyan outline shows the place. Release to dock.
- Drag a docked card 24 units away from its edge to free it.
- The place button gives the same three choices with a tap or with the keyboard: « Près de la pièce », « À droite », « En bas ».
- The device remembers the choice and the folded state. They are settings of the device. They never go into the project.
- A docked card pushes the view. It does not cover it. The part is framed again in the free room.

### 5.5 Drawing

```
PC, near the part                                 PC, docked at the bottom
┌───────────────────────────────────────────────┐ ┌───────────────────────────────────────────────┐
│ ‹ Axe linéaire   Dessiner … Fabriquer    ↶ ↷ ⋯│ │ ‹ Axe linéaire   Dessiner … Fabriquer    ↶ ↷ ⋯│
│   ✕ Refusé (1)                                │ │   ✕ Refusé (1)                                │
│              ┌──────────────────────────┐     │ │                                               │
│              │ ✕ Refusé  Chariot  ▣ – × │     │ │        ▄▄█████▄▄▄▄▄▄▄▄▄                       │
│              │ À 0,5 s, il est à 78 mm  │     │ │                                               │
│              │ au lieu de 140 mm.       │     │ ├───────────────────────────────────────────────┤
│              │  ╭╌╌╌╌╌╌╌╌  demandé      │     │ │ ✕ Refusé  Chariot                       ▣ – × │
│              │ ╱  ___/‾‾‾  calculé      │     │ │ À 0,5 s, il est à 78 mm    │   ╭╌╌╌╌╌╌╌╌╌     │
│              │ Ce qui décide : vitesse  │     │ │ au lieu de 140 mm.         │  ╱    ___/‾‾‾    │
│              │ Pas compté : sol, air.   │     │ │ [Voir] [Corriger]          │ ╱ ___/           │
│              │ [Voir] [Corriger]        │     │ ├───────────────────────────────────────────────┤
│              └───────────┬──────────────┘     │ │ (▶) ──●───────────────  0,5 s   x1    Ordres  │
│                          │                    │ └───────────────────────────────────────────────┘
│        ▄▄█████▄▄▄▄▄▄▄▄▄──┘                    │
│ (▶) ──●───────────────  0,5 s   x1    Ordres  │
└───────────────────────────────────────────────┘

Phone upright, near        Phone, bottom, folded     Phone on its side, right
┌──────────────────────┐   ┌──────────────────────┐  ┌───────────────────────────────────────┐
│ ‹ Axe      ↶ ↷ ⋯  ☺ │   │ ‹ Axe      ↶ ↷ ⋯  ☺ │  │ ‹ Axe  ✎ ▣ ▶ ✓ ⌂        ↶ ↷ ⋯ ☺     │
│   ✕ Refusé (1)       │   │   ✕ Refusé (1)       │  ├───────────────────────┬───────────────┤
│┌────────────────────┐│   │                      │  │                       │ ✕ Refusé    ▣ │
││ ✕ Refusé  Chariot ▣││   │                      │  │  ▄▄█████▄▄▄▄▄▄▄       │ À 0,5 s, …    │
││ À 0,5 s, il est à  ││   │   ▄▄█████▄▄▄▄▄▄      │  │                       │  ╭╌╌╌ ___/‾   │
││ 78 mm au lieu de 140│   │                      │  │                       │ [Voir]        │
││  ╭╌╌╌╌  ___/‾‾‾    ││   │                      │  │                       │ [Corriger]    │
││ [Voir] [Corriger]  ││   ├──────────────────────┤  ├───────────────────────┴───────────────┤
│└─────────┬──────────┘│   │ ✕ Refusé  Chariot  ⌃ │  │ (▶) ──●────────  0,5 s         Ordres │
│   ▄▄█████▄▄▄▄▄▄      │   ├──────────────────────┤  └───────────────────────────────────────┘
│ (▶) ──●──── 0,5 s ≡  │   │ (▶) ──●──── 0,5 s ≡  │
│  ✎   ▣   ▶   ✓   ⌂   │   │  ✎   ▣   ▶   ✓   ⌂   │
└──────────────────────┘   └──────────────────────┘
```

## 6. The trial of the owner

**Done on 2026-12-24.** The owner accepted the mock-up (Q80). Sections 6.1, 6.2, 6.3, 6.5 and 6.6 are history. Two parts of them stay in use. The texts of 6.1 and the lines « Success » of 6.2 are the test of B6.8. B2.10 uses task 1 and the file output of task 5. Section 6.4 is a live rule.

He decided it: five small tasks, before any code (Q65 A). First on the PC, then on his phone. The numbers change on the phone, so that he cannot repeat them from memory. He has no help. A place where he hesitates is a fault of the mock-up.

### 6.1 Text for him (French, on the page and in the mock-up)

Done on 2026-12-24. History. The tasks stay the test of B6.8.

> **Cinq petites tâches**
>
> 1. Fais une boîte où tient un objet de 100 × 60 × 30 mm.
> 2. Donne-lui un couvercle qui coulisse. Puis mets ce couvercle à 63,2 mm de large, et dis si ça marche encore. Range la réponse là où elle te gêne le moins.
> 3. Arrondis les bords, mets des nervures sur un côté, puis passe la boîte de 100 à 140 mm. Dis ce qui a suivi.
> 4. Ouvre l'axe linéaire. Fais aller le chariot à 140 mm en 0,5 s. Dis s'il y arrive, et pourquoi. Puis change quelque chose pour que ça passe.
> 5. Reviens à ta boîte. Récupère ses fichiers, et dis ce que l'app n'a pas vérifié.
>
> Fais-les sur le PC, puis sur ton téléphone. Si tu bloques, touche « Je bloque » et passe à la suite. C'est la maquette qui a tort, pas toi.
>
> Sur le téléphone, les nombres changent : un objet de 120 × 70 × 25 mm, un couvercle à 73,2 mm, une boîte de 120 à 150 mm, un chariot à 120 mm.

### 6.2 The five tasks

Done on 2026-12-24. History. The lines « Success » stay the test of B6.8.

**T1. A box for an object.** Decides: the start sheet, the bar, the ring, the name « Vider », how a value is typed on both devices.

| | |
|---|---|
| He sees | The start sheet with its field. Then the block with its sizes. |
| He does | Types or draws the block. Touches the top face. Chooses « Vider ». Types the wall. |
| We observe | First gesture: field, drawing or tool. Bar or ring for « Vider ». Does he see that the inside is smaller than the outside. Undo count. |
| Success | The inside is at least 100 x 60 x 30, and he says so by reading the screen. With a wall of 2 and the inside kept, the outside is 104 x 64 x 32. |
| Needs first | M1, M2, M3, M4, M14, M16 |

**T2. A lid, and an answer to read.** Decides: the place of « Couvercle », the card, its docking, the five words, « Voir » and « Corriger ».

| | |
|---|---|
| He sees | A cyan lid before « Créer ». Then the card near the lid: « ✓ Bon. Le couvercle glisse. Jeu 0,33 mm. Il faut 0,14 à 0,52. » After the change: « ✕ Refusé. Il ne reste aucun jeu. Jeu 0,00 mm. Il faut 0,14 à 0,52. » |
| He does | Creates the lid. Changes its width. Reads. Touches « Voir », then « Corriger », « Appliquer ». Moves the card, docks it at the right and at the bottom. |
| We observe | Where he looks first for the lid (Dessiner or Assembler). If he understands the word before he reads the number. If the card hides what he wants to see. Which place he keeps. Drag or button for docking. |
| Success | He says « refusé, il n'y a plus de jeu » without help. After « Appliquer » the lid is at 62,87 and the word is « bon ». After a reload the card opens at his place. |
| Needs first | M5, M6, M7, M8, M9, M14, M16 |

**T3. The box grows.** Decides: the fields of « Répéter », cyan before « Créer », the « Bilan », what « a suivi » looks like.

| | |
|---|---|
| He sees | Ribs in cyan, then in the colour of the part. After the growth: « La boîte a grandi : {n} nervures au lieu de {m}. » The gap of the lid stays 0,33. |
| He does | Rounds edges. Puts ribs. Changes 100 to 140. |
| We observe | If he changes the inside or the outside size. If he looks at the « Bilan » or turns the object to check by eye. If he thinks that the cyan ribs already exist. |
| Success | He names the four things that followed: lid, rounds, ribs, gap. No « going back » in his steps. |
| Needs first | M2, M6, M8, M10, M14 |

**T4. The carriage is late.** Decides: one play bar, pull or type an order, one curve in the card, dashed and solid, « Corriger » on demand, « périmé ».

| | |
|---|---|
| He sees | The full carriage (calculated) and the transparent one (demanded). The card with its curve. |
| He does | Gives the order. Plays. Reads. Changes the time, the screw or the motor. Sees « périmé ». Plays again. |
| We observe | Pull, list or field for the order. If he reads the solid line as the real one. If he finds « périmé » without a word from us. If he opens « Corriger » or changes it alone. |
| Success | He says that the motor is too slow, and at which instant the gap is largest. He sees « périmé » before the second « Jouer ». He never says that it works when the card says « refusé ». |
| Needs first | M6, M7, M8, M11, M12, M13, M14, M15, M16, and the faults of section 6.4 on motion |

**T5. The files, and what is not verified.** Decides: Fabriquer as a list, the difference between « pas vérifié » and « refusé », the output with a warning.

| | |
|---|---|
| He sees | One line for each part. Above the button: « 1 pas vérifié : la solidité du couvercle ». |
| He does | Opens Fabriquer. Reads. Takes the files. |
| We observe | If he goes to Vérifier, to Fabriquer or to the « Bilan ». If he reads the « pas vérifié » line before the button. If he expects one file or several. |
| Success | He lists each « pas vérifié » line of the screen, and no other. He says that « pas vérifié » does not mean « mauvais ». |
| Needs first | M8, M9, M14, M17 |

**Pass of the trial.** On each device: the five results are right; no wrong reading of a word; the first gesture of each task is right; he can say what was exact and what was not verified. One wrong « ça marche » stops the freeze. A hesitation gives one correction, and he does that one task again. No time limit: the time is noted, not judged. It has no basis yet.

### 6.3 Changes of the mock-up that are necessary

Done on 2026-12-24. History.

The names of files in this section are files of the sources of the mock-up (`src/`, `build.sh`, `tools/`). They are not in the repository. `mock-up/index.html` holds the content of `src/` in one file: search the name of the function there.

| # | Change | Where |
|---|---|---|
| M1 | Remove the four grey tools and the 17-tool bar. Dessiner: Rectangle, Cercle, Extruder, Arrondir, Vider, Trou, Répéter, Plus. Phone: four that can act, and Plus. No side scroll. | `ESP`, `O` in 4-interface.js; style.css |
| M2 | Names: Vider, Arrondir (Rond, Biseau), Couvercle, Fonction hidden until it works. | `O`, `AUTRES`, `NOMF` |
| M3 | « Vider »: switch « Garder les cotes : du dehors, du dedans ». Show « Dedans 100 × 60 × 30 » on the object. Today a wall of 4 is taken alone and the inside is not written [SEEN]. | `K.coque`, 5-gestes.js l.14, 7-cotes.js |
| M4 | Répéter always at O, Point always at SO, Couleur off the ring. | `menuAnneau` in 6-variantes.js |
| M5 | New tool « Couvercle », at first with « Glissière » only. Since 2026-12-24 also « Emboîté » and « Charnière »: section 2.2, « Card of the lid ». It makes the slot, the lid and the joint. Slot = inside width + 3.2, lid = slot - 0.33, range 0.14 to 0.52 for a width from 50 to 80 mm. Outside this width the word is « pas vérifié ». The side walls go to 3.2, and a sentence says it. | new 20-couvercle.js |
| M6 | The answer card of section 5: three places, fold, remember, never on the named part. | new 21-reponse.js |
| M7 | « Voir » goes to place and instant. « Corriger » gives at most three proposals. Each runs in the same calculation, and only a better word shows. | with M6; `simuler()`, `verdict()` |
| M8 | « Bilan » under the name. Vérifier: one line for each check, with « Mouvement » and one line for each motor, worst first. | 4-interface.js l.74-78 |
| M9 | Five words, five signs. Mass and size have no check mark: today they show a green tick [SEEN], and they are not checks. | 4-interface.js l.74-77 |
| M10 | « Répéter »: « Nervures » with Largeur, Hauteur, Espacement voulu. Cyan before « Créer ». Count again after a size change. | 5-gestes.js l.17, `copies` |
| M11 | Animer: one play bar. Tabs « Pistes, Ordres, Courbes » and « Voulu, Simulé » go away. The list opens as a column (PC) or a sheet (phone). | `sequence()`, `courbes()` in 19-ordres.js |
| M12 | A pull of the part in Animer adds one order, and Annuler removes it. | 5-gestes.js, `ajouterOrdre()` |
| M13 | Curve: dashed cyan demanded, solid white calculated, times under it. | `courbes()` |
| M14 | Phone: top bar of C49; targets of 48 (today 40 and 38, points 13); nothing outside the screen; test at 384 x 823, 384 x 700 and 360 x 640. | style.css l.74-210 |
| M15 | « Périmé » on the card after a change, grey curve, until « Jouer ». | with M6 |
| M16 | Trial mode `#essai`: hide the three selectors of the top frame; show the task, « J'ai fini », « Je bloque »; keep first gesture, undo count, changes of space and place of the card on the device; « Copier le carnet ». Nothing goes to a network. | head.html, body.html |
| M17 | Fabriquer: one line for each part, worst word, « Récupérer les fichiers » with the « pas vérifié » lines above it. It says « La maquette n'écrit pas de fichier. » | 4-interface.js l.79 |
| M18 | A short notice leaves when the space changes, and never lies on a card. Today « Plus vite : … » of Dessiner covers the motor answer in Animer [SEEN]. | `mot()`, `aller()` |
| M19 | « Molette », « Batterie » and « Abat-jour » (#e8a94e) get another colour. Orange means the assistant. | 2-objets.js |

### 6.4 Faults that the new window must not have

These faults were seen in the mock-up, or read in its code. The row of the third column tests that the new window does not have the fault.

| Fault | Seen or read | Row that tests it | What it must do |
|---|---|---|---|
| The robot hangs and the app says « Le moteur suit » and « 100 % de réserve » | [SEEN], `verdict()`, `avis()` | S3.9; S7.13 with the floor | « ? Pas vérifié. Le poids sur les pattes n'est pas compté. » Never green |
| Weight on the legs, mass of the screw and of the motor not counted, `charges()` | read | S3.9 for the text; S7.12 for the weight on the legs | « Pas compté : appui au sol, masse de la vis et du moteur. » |
| Green verdict in the column, red verdict and red curves in the band | [SEEN] on the axis with an order of 0.5 s | S3.9 | one word from `verdict()`; `avis()` and `avisV()` go away |
| No overall result | [SEEN]: Vérifier says nothing on motors | B2.9; S3.9 for the motors | one word for the object, and one line for each motor |
| An order that overlaps deletes the old one | [SEEN]: a new order at 0 s replaced « 140 mm en 2 s » without a word. The accepted mock-up corrects it | S3.8 | both lines stay, both « refusé », « Ces deux ordres se chevauchent. », as in the page « La liste d'ordres » |
| First name match taken, `lireOrdre()` | read. The accepted mock-up corrects it | S3.8 | ask « Laquelle ? » with the names |
| Unit not checked | [SEEN]: « Chariot à 90 ° » became 90 mm | S3.8 | the line stays, « Le chariot avance en mm. » |
| A joint with no motor follows the demand in « Simulé », `angleA()` | read | S3.6; S3.9 in the window | « ? Pas vérifié. Rien ne fait bouger {liaison}. » and « Ajouter un moteur » |
| « Poser une clé » changes the motion, and is off the screen on the phone | read | S3.8 | there is no such button (C21) |
| « Ordre envoyé » and « Position à cet instant » disagree | read | S3.9 | « Demandé » and « Calculé », side by side |
| Change of the motor size erases typed values, `poserMoteur()` | read | S3.7 | « Force et vitesse remplacées. Annuler les ramène. » |
| Phone: settings cover the time line and the curves | [SEEN] | S3.9 | the card and the setting never show together; the play bar stays |
| Phone: « va à » and « en » hidden, `.ord em` | read | S3.8 | show them |
| Phone: one curve and a cut second one, time not written | [SEEN] | S3.9 | one curve in the card, time on the play bar |
| Phone: a finger on the curves scrolls and moves the time | read | S3.9 | C32 |
| Points of an order past a reduced limit | read | S3.8 | « refusé », line marked |
| A motor on a slide gets 1.2 N | read | S3.7 | N and N·m are two values |
| Gravity not saved, not undone | read | S6.1 | one undo step |
| Focus lost after a change in the list | read | S3.8 | the focus stays |
| « 0 N·m » for a small effort, scales hard to read | [SEEN] | S3.9 | one curve in the card, with a scale that a person can read |
| Joint buttons that cover each other on the turntable | read | B2.8 | no button covers another one, on both sizes |

Trap for « Corriger » in T4. The order asks for 100 mm in 0.5 s with a soft start, so 300 mm/s at the peak. The motor turns 12.5 turns a second (100 mm/s with 8 mm a turn). A screw of 20 mm a turn gives 250 mm/s: still too slow. It needs at least 24 mm a turn, or 1.5 s with 8 mm a turn. So the mock-up must calculate each proposal and not write a fixed one. A first order of 2 s already gives a gap of 6.6 mm [SEEN]: this is « ça dépend du retard que tu acceptes ».

### 6.5 Before he starts

Done on 2026-12-24. History.

An agent that did not change the mock-up does the five tasks on both sizes, by hand gestures only. The script that did it, `tools/drive.js`, is not in the repository. Then a second pass looks for one false « bon » in each object of the start sheet. If one exists, the trial does not start.

### 6.6 Drawing changes that are NOT necessary for the trial

Done on 2026-12-24. History.

- Circuit, Câbler, Fixer, Catalogue, Montage, Notice, Liste d'achat.
- Floor, slope, foot marks, Scène, Capteurs, Conditions, Essais. The four folded lines are not drawn: no empty tool.
- Whole-part strength, five load colours, slider « Exagérer la forme ».
- Cage of the free form, Habiller, Libérer l'extérieur, Reprendre un modèle.
- The force of the catch and the check of the knuckles of « Couvercle »: they are drawn, and the answer is « pas vérifié ». The catch of box 1: its check comes with milestone 5, and T5 shows « pas vérifié » for it.
- Choice between the ten functions in the card. He accepted them (Q73 A). The card writes the function as text only.
- Other processes, Comparer, Plan de coupe, change of the Plan coté page.
- Phone on its side. It is tested by the agent before the freeze, not by him.
- Two, three and four-finger taps. The buttons do the same in the mock-up.
- The present window of the app. It changes at milestone 2.
- New work on the assistant. He tries it since 2026-12-23, and the five tasks do not need it.
- A new look, new icons for the tools of this list, a light theme.

## 7. Where each decision goes after the trial

1. The accepted mock-up is frozen in `docs/design/mock-up/`. Do not change it.
2. Milestone 1 stays in the present window. It uses only the ring entry « Fonction » and the words of section 2.5.
3. Milestone 2 builds the new window in separate pieces, and each old part leaves in the row that replaces it (`order.md` 5.1). No old window stays after B2.15. It builds: five spaces, bar, ring, card, « Bilan », field on the phone, gestures and keys of section 3, language file with the keys of section 2.6.
4. A test reads the ring tables and fails if one tool has two directions. A test reads the language file and fails on a word of the column « Replaces » used as a button. A test puts the card on each side at each size and fails if it covers the named part. A test goes through section 6.4.
5. Each later milestone adds its tool with one line in section 2.2 and one icon. If the bar is full, it goes to « Plus ».

## 8. Texts for the owner page (French, ready to paste)

These lines are for `plan.md`, page « Les deux outils de simulation à l'écran ». They replaced the text on the old band there on 2026-12-24. If the two differ, this file wins.

> **Où tu lis la réponse.** Elle s'ouvre près de la pièce en cause, reliée par un trait fin. Elle ne cache jamais cette pièce. Tu peux la déplacer, la ranger à droite ou en bas, ou la réduire à une ligne. Chaque appareil se souvient de ton choix.
>
> **Ce qu'elle montre, toujours dans le même ordre :** le mot, la phrase, une courbe ou quelques lignes, ce qui n'est pas compté, puis les boutons Voir et Corriger.
>
> **Le bilan.** Sous le nom de l'objet, un seul mot donne le plus mauvais résultat. Touche-le pour voir tous les contrôles.
>
> **Les couleurs.** Cyan : ce que tu tiens, ce que tu demandes. Orange : ce que l'assistant propose. Vert et rouge : seulement pour « bon » et « refusé ». Un signe accompagne toujours la couleur.
>
> **PC et téléphone.** Les mêmes mots, dans le même ordre. Sur le téléphone tenu droit, la réponse se place près de la pièce ou en bas. Couché, elle peut aussi se ranger à droite. Sur un très petit écran, elle commence en bas, sur une ligne.
>
> **Un appui long** ouvre toujours l'anneau des outils. Il ne cache plus la pièce, comme dans l'app d'aujourd'hui. « Cacher » est dans l'anneau.
