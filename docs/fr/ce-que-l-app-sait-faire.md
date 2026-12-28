# Ce que l'app sait faire

État de la version v0.814. Les nombres ont été recomptés dans le code de la version v0.888, le 27 décembre 2026.

L'app compte 154 commandes, qui changent le dessin, et 77 questions, qui le lisent ou le vérifient. La fenêtre utilise 114
commandes et 54 questions. Le reste passe par l'agent.

- **Fenêtre** : tu peux le faire toi-même sur le PC.
- **Agent** : cela existe, mais sans place dans la fenêtre. Il faut le demander à l'agent.
- **Non** : cela n'existe pas.

## La fenêtre

En haut sur le PC, en bas sur le téléphone, cinq espaces : **Dessiner**, **Assembler**, **Animer**, **Vérifier** et **Fabriquer**.
Chaque espace a sa barre d'outils. « Plus » montre ses autres outils, et son champ de recherche cherche dans les cinq espaces.
Un appui long, ou un clic droit, ouvre un **anneau** d'outils sous le doigt. Chaque outil y garde toujours la même direction.
Deux tapes montrent une pièce seule. Une pièce cachée laisse un signe, et chaque ligne de la liste des pièces a un œil.
Un outil qui n'existe pas encore n'est pas dessiné. Un outil gris dit ce qu'il attend quand tu le touches. Animer est encore vide.
Sous le nom du projet, le **bilan** dit « Bon », « Refusé », « Pas vérifié » ou « Contrôles en cours ». Une touche dessus ouvre la liste. Il dit « Bon » seulement si chaque contrôle de la liste a tourné et a répondu « bon ».
Le **repère** X, Y, Z est en bas à gauche. Touche une lettre pour regarder le long de son axe, et encore une fois pour voir l'autre côté.
Un **soleil** donne aux pièces une ombre douce, sur elles et sur le sol. Les couleurs des signes et les cotes ne sont jamais dans l'ombre.

« Vues », puis **« Caméra et lumière »** : tu gardes une vue avec un nom, tu choisis l'objectif ou une vue sans perspective, et tu tires le soleil. La vue et sa lumière restent dans le projet. L'agent peut aussi préparer une vue. Dans Animer, choisis une pièce puis **« Suivre »** : pendant le mouvement, la pièce garde sa place à l'écran.
À côté, l'app donne la place de la pièce ou de la face que tu tiens. Touche ces nombres pour mettre l'origine sur une face plate, et lire
la distance d'une face à une autre. Cette origine n'est pas gardée dans le projet.
Le **champ** « Écris ce que tu veux » (Ctrl K sur le PC, en bas sur le téléphone) lance un outil ou change une taille, sans assistant : « socle plus large », « de 100 à 140 mm », « diamètre de l’axe à 25 ».
Si l'ordre va à deux pièces ou à deux tailles, rien ne change et l'app demande laquelle. « Un peu moins », « Un peu plus » et « Annuler » restent sous la réponse.
« Vérifier » ouvre la liste des contrôles, et « Fabriquer » la liste des pièces. Si tu fermes une liste, l'appareil s'en souvient.

## Dessiner

L'app s'ouvre sur une **feuille**, avec Rectangle en main : tu traces tout de suite, d'un seul geste, au doigt ou à la souris. La taille s'affiche pendant le geste, et tu peux la taper après.
La feuille propose trois exemples qui bougent, un axe linéaire, un bras et une boîte à couvercle, puis tes projets récents et « Ouvrir un fichier ». La flèche en haut à gauche y ramène.

| Fonction | Où |
|---|---|
| Boîte, cylindre, cône, sphère, tore | Fenêtre |
| Esquisse avec lignes, arcs, cercles et contraintes, puis extrusion | Fenêtre |
| Réunir deux pièces, en couper une avec l’autre, ou garder leur partie commune | Fenêtre |
| Un contour dessiné sur une face se colle aux bords et au milieu, puis grandit avec la pièce | Fenêtre |
| Percer une pièce : dessiner un cercle dessus, puis « Percer » | Fenêtre |
| Changer une cote après coup, taper un calcul comme `2*30+4` | Fenêtre |
| Donner un nom à une cote, comme « paroi », et la lier à d’autres par une formule. L’app montre chaque pièce qui va changer, et chaque défaut nouveau, avant « Appliquer » | Fenêtre |
| Voir chaque étape du projet dans « Histoire », et toucher une étape pour montrer sa pièce ou ouvrir son esquisse | Fenêtre |
| Montrer ou cacher les marques des liaisons, des vis et des contraintes | Fenêtre |
| Retrouver un contour sur une photo | Fenêtre |
| Annuler et refaire, même après avoir rouvert le projet | Fenêtre |
| Trou : une touche sur une face plate, puis le diamètre et la profondeur | Fenêtre |
| Forme libre : une boîte ou un cylindre devient une peau lisse, tenue par une cage de points. On tire un point, un bord ou une face, et un bord peut rester vif. On peut la couper et la percer : les faces de la coupe restent exactes, et l'app refuse une forme qui les abîme. Les parois, les jeux et la masse de cette forme restent « pas vérifié » | Agent |
| Copies liées d'une pièce, copies en ligne ou en cercle | Agent |
| Pièce en miroir, liée à la première, ou moitié de pièce complétée par son miroir | Agent |
| Chanfrein plat sur des arêtes droites et d'équerre (« Arrondir », puis « Biseau »), une touche par arête | Fenêtre |
| Arrondi sur des arêtes droites et d'équerre, coins compris, avec un seul rayon par coin : une touche par arête, « Tout le tour » ou « Les 4 coins » | Fenêtre |
| Changer la taille ou les arêtes d'un chanfrein ou d'un arrondi, ou l'enlever, sans défaire la suite | Fenêtre |
| Enlever un trou, des nervures ou le creux, sans défaire la suite | Agent |
| Rangée de nervures en relief sur une face plate, dans le sens de son plus grand côté (« Répéter ») | Fenêtre |
| Rangée de rainures ou de trous dans une face plate, avec la paroi qui reste sous une rainure (« Répéter ») | Fenêtre |
| Grille de carrés sur une face plate, en relief, en creux ou à travers. Tu touches une copie pour l’enlever (« Répéter », « Grille ») | Fenêtre |
| Changer une rangée ou une grille déjà faite : largeur, hauteur, sens, nombre, écart, marges. La pièce montre le résultat avant que tu acceptes | Fenêtre |
| Boîte creuse ou cylindre creux, avec des parois de même épaisseur. On écrit la taille du dedans ou du dehors, et on change après coup | Fenêtre |
| Pièce creuse à partir d'un contour dessiné, avec ses arrondis | Fenêtre |
| Donner une couleur unie à une pièce, la copier sur les pièces pareilles, ou revenir à la couleur de la matière (« Couleur ») | Fenêtre |
| Voir chaque pièce dans une couleur différente, sans changer le projet (« Couleurs ») | Fenêtre |
| Couvercle qui glisse dans une rainure de la boîte ; il suit la boîte quand elle change. Tu choisis ses tailles, tu l'ouvres et tu le fermes | Fenêtre |
| Couvercle à charnière qui tourne sur une goupille achetée ; l'app calcule les deux trous et le jeu, et tu choisis son angle | Fenêtre |
| Couvercle emboîté : une plaque, et un rebord qui entre dans l'ouverture. L'app calcule un seul jeu pour les quatre côtés, et le couvercle se retire tout droit | Fenêtre |
| Cran du couvercle : deux petits bras dans le couvercle et deux bosses dans la boîte. L'app dit s'il tient, si une main l'ouvre, si les bras cassent et ce que le couvercle peut porter. « Tenu par un cran » et « Le cran tient-il ? » sont dans la fiche du couvercle. Un curseur penche la boîte à l'écran | Fenêtre et agent |
| Languette sur un bord ou sur tout le tour, avec sa rainure dans l'autre pièce. Tu touches l'arête, puis l'autre pièce. Les deux suivent quand la boîte change, et le jeu reste | Fenêtre |

## Assembler

| Fonction | Où |
|---|---|
| Déplacer, tourner, poser une face contre une autre | Fenêtre |
| Liaison fixe, pivot, glissière, pivot glissant, rotule, leur mouvement et leurs limites | Fenêtre |
| Groupe de pièces | Agent |
| Vis : taille, tête, longueur et place | Agent |
| Pièce à ne pas imprimer | Agent |
| Matière et remplissage d'une pièce, avec la fiche de la matière | Agent |
| Masse pesée d'une pièce, et sa masse, son centre et son inertie calculés | Agent |
| Moteur, ressort et transmission d'une liaison (espace Assembler) : choisir un moteur ou taper sa fiche, choisir une transmission parmi cinq, et lire ce qui manque | Fenêtre et agent |
| Liaison « en attente » pour une bielle | Agent |
| Mouvement gardé dans le projet : la liste des ordres, les pièces tenues et le sens du poids | Agent |
| Programmer un mouvement : grouper des ordres, les répéter, attendre avec un maximum, allumer ou éteindre une sortie. Sous la liste, quatre lignes pliées : Scène, Capteurs, Conditions (poids et frottement) et Essais. Un ordre qui attend un capteur s'arrête quand il touche, à l'instant que tu donnes ; s'il ne touche pas à temps, toute la liste s'arrête et la réponse est « Refusé » | Fenêtre et agent |
| Arrêter une pièce qui tourne quand son capteur touche : « tourne à 90 °/s en 0,2 s », « attends Butée, au plus 2 s », « arrête en 0,2 s ». Pour une pièce qui glisse, ce n'est pas encore possible | Fenêtre et agent |
| Écrire les ordres d'un mouvement (taper une ligne, tirer une pièce, attendre, répéter), les changer dans une seule liste, et les jouer à l'écran. Une carte dit si les moteurs suivent, si des pièces se touchent et ce qui n'est pas compté. Si ça ne va pas, « Voir » montre l'instant, et « Corriger » propose de bouger plus lentement ou de changer le moteur, seulement si le nouveau calcul dit « bon » | Fenêtre |
| Vérifier un mouvement : si chaque moteur est assez fort, et si une pièce en traverse une autre sur le chemin. Le moteur le plus faible vient en premier, avec son pire instant | Agent |
| Dire si un moteur pas à pas garde sa place pendant un mouvement, avec la courbe de sa fiche | Agent |
| Dire si chaque moteur reçoit assez de courant pendant le mouvement, avec ses fils et sa pile, et à quel instant il manque de tension. La carte du mouvement le dit, et « Voir » montre l'instant et la pièce | Fenêtre |
| Dire si le fusible tient pendant le mouvement, si un fil chauffe trop, et combien de temps la pile tient | Fenêtre |
| Le mouvement d'une machine posée sur le sol : de combien elle penche, avance et glisse, avec les chocs. Si une pièce peut tomber, l'app fait 60 essais avec de petites différences et dit combien de fois la machine tombe. « Bon » pour une machine posée qui ne glisse pas et qui a de la marge, ou pour une machine sans moteur en mouvement qui glisse moins que le jeu permis dans tous les cas. Une marche est au mieux « ça dépend », et c'est « refusé » si elle tombe à chaque fois avec des valeurs sûres. Les fourchettes des masses et des moteurs, les butées, les ressorts et les pertes des engrenages comptent | Agent |
| Comparer deux calculs, par exemple avant et après un autre moteur | Agent |
| « Est-ce qu'elle tient debout ? » : si la machine à l'arrêt tient, tombe ou glisse sur le sol, de combien le sol peut pencher, et la poussée qu'elle supporte. La fenêtre (« Équilibre », dans Vérifier) montre le mot, la marge en mm, la raison et les marques des pieds | Fenêtre et agent |
| Le sol : sa hauteur, sa pente et sa surface, et le contact de chaque pièce avec lui (ses faces, une boule ou une roue). La question « tient debout » et la vérification d'un mouvement s'en servent | Fenêtre et agent |
| Les pièces électriques (pile, carte, moteur, fil, prise…) : leur nom, leur fiche, leur pièce dans le dessin et leurs réglages | Agent |
| Câbler (espace Assembler) : ajouter une pièce électrique, toucher une broche, puis l'autre pièce et sa broche, et « Créer ». La réponse vient tout de suite, avec la raison en mots simples. Au téléphone, cinq touches suffisent | Fenêtre |
| La liste des connexions, avec le nombre de refus, et un câble tout fait entre deux prises | Fenêtre |
| La notice de câblage : une étape par fil, à cocher, avec la broche, la couleur, la longueur et le contrôle à faire. Elle s'enregistre en PDF, en image et en tableau, avec la liste à suivre avant d'allumer | Fenêtre |
| Dessiner le chemin d'un fil dans la scène : toucher les trous et les pièces, glisser un point, l'attacher ou le supprimer. L'app donne la longueur à couper et dit si le fil passe. Il faut que la place des deux prises soit connue | Fenêtre |
| « Corriger » un branchement : au plus trois propositions, avec les mots avant et après. L'app dit quand elle n'en a aucune | Fenêtre |
| Le câblage complet : vérifier les tensions, les courants, la chaleur des fils, la protection et les signaux. Le plus souvent, l'app répond « pas vérifié » tant que tu n'as pas regardé l'ordre des broches | Agent |
| Des fiches de vraies pièces électriques dans la bibliothèque : servos, cartes, adaptateurs, fusibles, interrupteur, batterie et un fil. Un chiffre que le fabricant ne donne pas reste « inconnu » | Agent |
| Dessiner une pièce électrique avec les tailles de sa fiche, en une seule étape à annuler. L'app ne donne pas de fichier à imprimer pour ce dessin. Tu peux mettre une vraie forme à sa place, et les fils restent | Agent |
| Dire si une prise peut sortir tout droit, ou quelle pièce la bloque et après combien de mm. Dire aussi si elle passe dans un trou rond, ou si seuls ses fils passent. La place pour ta main n'est pas comptée | Agent |
| Dire si un fil dessiné passe entre les pièces : la place libre autour de lui, les bords coupants, et si sa prise peut suivre le même trajet. Les autres fils ne sont pas comptés | Agent |
| Dire si un fil qui passe par une articulation est trop court, se plie trop ou peut toucher une pièce, sur toute la course. Il faut donner sa longueur libre entre deux attaches. Sa durée de vie reste inconnue. Un appui sur la phrase montre l’endroit, et le mouvement se joue avec le fil | Fenêtre |
| Dire si l'air d'une boîte fermée en PLA devient trop chaud pour elle, avec la chaleur de ce qu'elle contient | Agent |
| Fiches fournies avec l'app : PLA, deux PETG, aluminium 6082, acier S235, bois C24, et frottement de PLA sur PLA | Agent |
| Fiches fournies avec l'app pour douze autres plastiques. À imprimer : ABS, ASA, TPU 95A, PC, PA6 et PETG avec fibre de carbone, PLA Pro. En plaques et barres : POM-C, PMMA, PA6, PC et PE-HD | Agent |
| Page « Fabriquer » : choisir comment chaque pièce est fabriquée et sa matière, lire si elle passe et pourquoi, puis créer les fichiers | Fenêtre |
| Page « Matières » : chercher une matière, lire ses chiffres et leur source, en comparer deux ou trois, en donner une à une pièce, ou créer la sienne | Fenêtre |
| Liste à acheter : compter les vis, les écrous et les pièces achetées, copies comprises, voir l'écrou qui manque, et enregistrer le tableau CSV | Fenêtre |
| Une image de 1920 x 1080 depuis une vue gardée, avec sa lumière et son ombre, sans aucun bouton dessus | Fenêtre |
| Sens de pose d'une pièce vers le bas, et erreurs de taille d'un procédé | Agent |
| Jeu entre deux pièces une fois fabriquées, avec la cote qui décide et l'erreur permise | Fenêtre |
| Place de chaque pièce sur le plateau de ton imprimante, et paroi la plus fine | Fenêtre |
| Pièce de mesure, jamais obligatoire : tu l'imprimes, tu mesures cinq fentes et cinq languettes au pied à coulisse, et l'app calcule les jeux avec les erreurs de ton imprimante | Agent |
| Faces d'une pièce imprimée qui pendent dans le vide, avec leur aire. Une information, jamais un refus | Fenêtre |
| Jeu en hauteur d'une pièce imprimée, couche par couche, avec les épaisseurs qui marchent, et la face posée sur le plateau | Agent |
| Liste des pièces à acheter, insert à chaud | Non |

## Vérifier

| Fonction | Où |
|---|---|
| Deux pièces qui se traversent, à l'arrêt ou pendant un mouvement | Fenêtre |
| Le tour d'une charnière, d'une limite à l'autre, en quelques secondes : libre, l'angle du premier contact, ou « pas vérifié » avec l'angle déjà vérifié | Fenêtre |
| Paroi trop fine, avec sa place sur la pièce | Fenêtre |
| Jeu trop petit entre deux pièces | Agent |
| Jeu entre deux faces plates, ou entre un trou et son axe, selon sa fonction (poser, glisser, tourner, centrer) : la réponse, et le choix de la fonction en touchant les deux faces | Fenêtre |
| Paroi plate la plus fine et la plus épaisse d'une pièce, avec leur place | Agent |
| Pièces qui se touchent ou se frôlent sans fonction : la liste, et « poser » pour toutes en une fois | Fenêtre |
| Vis, et passage du tournevis | Agent |
| Ordre de montage. Les vis se mettent à la fin, sinon l'app dit « pas vérifié » | Agent |
| Volume et centre d'une pièce | Agent |
| Une partie mince qui plie sous une force : elle tient ou non (« Ça tient ? ») | Fenêtre |
| Liste des parties plates et minces (parois, fond, languettes), avec les bords qui les tiennent et, quand le calcul est connu, combien elles plient | Agent |
| De combien une pièce entière plie sous son poids, sous des forces, ou pendant un mouvement. La fenêtre montre où elle est le plus chargée, en cinq couleurs, et sa forme pliée. L'app ne dit pas encore si elle casse : la réponse est « pas vérifié » | Fenêtre et agent |
| Taille du plateau, porte-à-faux, casse d'une pièce entière | Non |

**À savoir avant d'imprimer.** La fenêtre compte les jeux et les parois : bon, refusé, pas vérifié. Pour les parois, il faut une
épaisseur minimum, et c'est l'agent qui l'écrit dans le projet. Sans elle, la réponse est « pas vérifié ». Le vert ne dit rien sur les vis ou le
montage, et la fenêtre l'écrit : « Autres contrôles : pas lancés ».

## Fabriquer et partager

| Fonction | Où |
|---|---|
| Toutes les pièces dans un seul fichier STEP | Fenêtre |
| Plans cotés en PDF, SVG ou DXF, avec vues et coupes | Fenêtre |
| Couper la vue pour voir dedans, puis changer la direction, la distance ou le côté | Fenêtre |
| Poser une image sur un plan, la mettre à l’échelle et en tirer un contour | Fenêtre |
| Ouvrir un modèle STL | Fenêtre |
| Un projet complet : un seul fichier ZIP avec le projet et ses fichiers STL, à ouvrir sur un autre appareil | Fenêtre |
| Un fichier STL par pièce à imprimer | Fenêtre |
| Les fichiers pour fabriquer : un STL par pièce posée comme sur le plateau, son STEP, et une fiche qui dit le mot de chaque contrôle et ce qui n'est pas vérifié | Agent |
| Un robot au format URDF, pour un simulateur | Agent |
| Fichier 3MF, notice de montage, ouvrir un fichier STEP | Non |

## Travailler avec l'agent

L'agent travaille sur une copie du projet. Il montre son changement, et tu acceptes ou tu refuses. Rien ne change avant ton
accord. Sa proposition est une carte orange près de la pièce, ou en bas du téléphone. Tu vois avant, après ou les deux, puis tu acceptes, tu refuses ou tu
demandes un changement. Tu peux continuer à dessiner pendant qu'elle attend. On peut aussi lancer l'app pour que l'agent change le projet directement : la fenêtre l'affiche alors en haut.

## Sur le téléphone

Le téléphone utilise la même fenêtre que le PC, en hauteur. Le bouton Retour ferme une chose à la fois, puis revient à Dessiner.

- **Essayé sur le Galaxy S23 Ultra :** créer une boîte et un cylindre, couper, annuler, ouvrir un STL, ouvrir et enregistrer un
  projet, retrouver sa pièce après une pause.
- **Pas encore essayé :** le zoom à deux doigts, l'export STL et STEP, les plans.
- **Ton travail reste, mais personne ne l'a encore essayé sur un vrai téléphone :** la feuille de départ propose chaque travail pas enregistré.
  Si un enregistrement échoue, l'app dit pourquoi. Elle n'écrit pas toute seule sur un fichier que le PC a changé.
- **Absent :** l'agent, et la ligne où l'on tape une commande.
