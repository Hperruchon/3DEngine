# Où on en est

Mis à jour le 26 décembre 2026, à la version v0.917.

## L'étape en cours : de petits objets imprimés

Des boîtes et des outils. L'étape est finie quand un objet choisi se monte à l'écran, comme l'app l'avait
prédit. Aucune impression n'est demandée. Seul l'auteur dit que l'étape est finie.

**Le plan est fini et l'auteur a donné le feu vert le 24 décembre 2026.** Le code de l'app commence, dans l'ordre du plan.
L'ordre des tâches est dans `docs/design/order.md`. Les choix qu'un agent fait à la place de l'auteur sont sur la page
[Choix faits sans toi](choix-faits-sans-toi.md).

| Préparation | État |
|---|---|
| Le but | Validé le 22 décembre |
| La charte, en une page | Validée le 22 décembre, dans le projet depuis le 23 : [la lire](charte.md) |
| Les documents | Le ménage est fait : 698 anciens fichiers ont quitté le projet. Git les garde, et `docs/INDEX.md` dit comment les relire |
| Les noms dans le code | Faits : chaque projet et chaque classe a un nom qui dit ce qu'il fait. Un contrôle refuse un ancien nom |
| Les étapes qui font une forme | Rangées : chacune a une seule place dans le code. Un oubli dans une nouvelle étape, comme le chanfrein, est refusé tout de suite. Rien ne change à l'écran |
| Les chiffres prudents | L'outil est prêt : il garde un minimum et un maximum, toujours arrondis du côté prudent. Le contrôle des jeux entre faces plates est le premier à lire ses mots et ses limites. Un contrôle refuse une commande dont le nom n'est pas dans le plan |
| Notre calcul de l'électricité | Il trouve la tension et le courant partout dans un circuit. Il dit aussi quand un fil de retour manque. Il donne un avis pour chaque moteur et chaque fil, avec la batterie pleine ou vide et un ou plusieurs moteurs bloqués. Il vérifie aussi le fusible, la chaleur d'un fil, la durée de la batterie et les signaux. Un projet garde maintenant ses composants et leurs fiches : moteur, batterie, carte, câble. Il garde aussi les fils entre eux, et l'app donne un avis sur chaque question du montage. Par l'agent, une pièce électrique prend sa place dans le dessin avec les tailles de sa fiche, sans fichier à imprimer pour elle. Tu relies les composants dans une liste, et l'app en tire la notice de câblage |
| Le sol, les chocs et la marche | Les réponses justes sont écrites avant le programme : tenir debout, glisser, basculer, rebondir et marcher à six pattes. Deux agents les ont calculées chacun de son côté, et ils sont d'accord. Le calcul fait maintenant bouger une machine sur le sol, avec des coins, des boules, des roues et des pieds ronds. Il trouve l'instant où une pièce touche le sol, même si elle tourne très vite. Il dit quand il n'a pas de réponse. Il dit aussi si une machine immobile tient, et le frottement qu'il lui faut. Un projet peut garder son sol et ses pieds, par l'agent, et la vérification d'un mouvement s'en sert : elle fait 60 essais et refuse une machine qui tombe à chaque fois. Les ressorts, les butées, les pertes des engrenages et les incertitudes sur les masses et les moteurs comptent dans ces essais. Les chocs sont calculés : une machine qui tombe rebondit, glisse ou s'arrête, et le calcul donne la force du choc entre un minimum et un maximum. Quand plusieurs résultats sont possibles, il dit « ça dépend ». Une pièce touche maintenant le sol avec ses vraies faces, ses vrais bords et ses vrais coins, sauf certaines formes rondes, où il dit laquelle il ne connaît pas. Deux pièces libres peuvent aussi se toucher, se poser l'une sur l'autre ou tomber l'une de l'autre. Un robot d'essai à six pattes marche maintenant dans le calcul : il avance de 32 cm en 4 secondes, comme dans les réponses écrites avant. Avec certains réglages, le calcul s'arrête sans réponse, et il le dit. Une machine posée qui ne glisse pas et ne bascule pas peut maintenant être « bon », même quand elle bouge ses bras. Une marche reste « ça dépend ». Rien ne se voit encore dans l'app |
| Prêt à fabriquer | Les réponses justes sont écrites avant le programme : le jeu après l'impression, la place sur le plateau, ce qui pend dans le vide, le cran du couvercle et les fichiers à imprimer. Trois morceaux sont prêts : par l'agent, l'app dit si deux pièces iront ensemble une fois fabriquées, et quelle cote décide. Elle dit aussi si chaque pièce tient sur le plateau de son imprimante, droite ou de biais, et si sa paroi la plus fine est assez épaisse. Elle donne aussi les faces qui pendent dans le vide, avec leur aire : c'est une information, jamais un refus. Elle compte maintenant les couches : quelle face est posée sur le plateau, quelle hauteur sort vraiment, si la lèvre imprimée dans le vide a la place de descendre, et si le cran tient avec ces couches. Rien ne se voit encore dans la fenêtre |
| Tirer la forme | Les réponses justes sont écrites avant le programme : tirer un côté de la boîte, garder la rainure exacte, voir une paroi trop fine, faire une boule, un anneau ou un bras. Rien ne se voit encore dans l'app |
| Notre calcul du mouvement | Sa place est prête : une seule façon de décrire une force, pour le poids, un ressort, un moteur, le sol et plus tard l'air. Les petits calculs de base sont prêts : tourner une pièce, et résoudre les équations de plusieurs articulations à la fois. Le calcul connaît aussi le centre d'une pièce et sa résistance à la rotation, pour une pièce dessinée ou un fichier STL. Un fichier STL troué, ou qui se traverse lui-même, reçoit sa raison et aucun chiffre. Une pièce peut avoir la masse que tu as pesée : l'agent la donne, et l'app la dit « supposée » si la pièce change après. Quand on lui donne un mouvement voulu, il trouve l'effort de chaque moteur et la force dans chaque articulation. Il fait aussi l'inverse : il trouve comment une machine bouge avec son poids, ses ressorts et le vent. S'il n'est pas sûr d'un chiffre, il donne la raison et aucun chiffre. Il compte aussi le frottement, les butées et les moteurs. Un programme gratuit fait par d'autres, MuJoCo, trouve les mêmes mouvements sur 16 machines d'essai. La vitesse du calcul est mesurée sur le PC, mais pas essayée sur le téléphone. Rien ne se voit encore dans l'app |
| Notre calcul des pièces minces | Deux morceaux sont prêts : une tige qui plie, et le cran du couvercle. Le calcul dit si le couvercle tombe, si tu l'ouvres à la main et si les bras tiennent. Par l'agent, l'app mesure le cran sur le vrai couvercle et donne son mot. La fiche dans la fenêtre vient avec la tâche B5.7 |
| Notre calcul d'une pièce entière | Les réponses justes sont écrites avant le programme : une plaque, un trou, un angle vif, la boîte 1 et le serre-joint. Deux agents les ont calculées chacun de son côté, et ils sont d'accord. Aucun programme extérieur ne les a encore vérifiées. Le calcul découpe la pièce en petits blocs et trouve de combien elle bouge. Les faces penchées et rondes coupent ces blocs au bon endroit, et deux parois séparées par une fente ne se tiennent jamais l'une l'autre. La pièce peut avoir n'importe quelle forme fermée. Si une paroi est trop fine pour les blocs, le calcul le dit et ne donne aucun chiffre. On peut dire au calcul où la pièce est tenue, posée ou montée sur un axe, et où ça pousse. Il choisit la taille des blocs, refait le calcul trois fois, avec des blocs de plus en plus petits, et il dit de combien il peut se tromper. Si la question n'a pas de réponse, il donne la raison et aucun chiffre. Il connaît aussi les couches d'une impression, et les forces qu'un mouvement donne à une pièce. Il prévoit la mémoire qu'il lui faut, et il s'arrête en moins d'une demi-seconde (pas essayé sur le téléphone). Par l'agent, l'app dit maintenant de combien une pièce entière plie, avec son poids, tes forces ou un mouvement. Elle ne dit jamais « bon » pour l'instant : le point le plus chargé n'est pas encore vérifié. Rien ne se voit encore dans la fenêtre |
| La question « Ça tient ? » | Faite pour une partie mince, comme un clip ou un bras. Tu écris la force, tu touches l'endroit où elle pousse, puis la face qui tient la pièce. L'app dit « bon », « ça dépend », « refusé » ou « pas vérifié », avec la raison. La pièce doit avoir sa matière : pour l'instant, demande à l'agent de la donner. Une plaque, un trou, une dent ou une courbe donnent « pas vérifié » pour l'instant |
| Le plan entier | Fini et accepté le 24 décembre : 338 tâches, chacune avec son ordre, sa preuve et sa règle d'arrêt |
| La maquette de la fenêtre, pour PC et téléphone | Essayée et acceptée le 24 décembre : c'est le modèle de la nouvelle fenêtre |
| Les règles du travail autonome | Faites : les files de travail, leurs verrous et la relance automatique. Quatre files depuis le 24 décembre au soir. Depuis le 25, aucune tâche et aucun contrôle qui n'est pas strictement nécessaire |
| Les programmes qui vérifient nos calculs | Vérifiés sur le PC : MuJoCo et CalculiX sont prêts, KiCad est téléchargé et s'installe plus tard |
| Les textes en français | Commencé : la question « Cette pièce n’a pas de fichier » est en français ou en anglais, selon la langue du PC. Les messages, les raisons d'un refus, les étapes et les erreurs au démarrage aussi. Les boutons, les titres et les cotes aussi. Le cartouche d'un plan reste en anglais |
| La nouvelle fenêtre | Elle se voit. Cinq espaces : Dessiner, Assembler, Animer, Vérifier, Fabriquer. Un appui long ou un clic droit ouvre un anneau d'outils, où chaque outil garde sa direction. Une collision prévient sans arrêter. Une pièce cachée laisse un signe, et un œil la remontre. L'ancienne fenêtre est partie : les cotes sont sur la pièce, et un petit repli donne son nom et son état. Un export ne remplace plus un ancien fichier sans question |
| La carte des réponses | Faite : elle s'ouvre près de la pièce, se déplace et se fixe à droite ou en bas. « Status » est la première réponse qui l'utilise ; les contrôles suivront |
| Démarrer d'un double-clic | Fait : `node eng/windows-folder/make-windows-folder.js` crée le dossier `artifacts/3DEngine`, avec un raccourci. Le PC n'a pas besoin de .NET |
| Le travail sur le téléphone | Corrigé : un travail pas enregistré reste, et l'écran de départ le propose. Un enregistrement qui échoue se voit, avec sa raison. Le téléphone n'écrase plus tout seul un fichier que le PC a changé. À essayer sur le vrai téléphone |
| Les anciens projets | Huit projets écrits par la version v0.622 s'ouvrent à chaque test, avec le même dessin. Ceux de l'auteur n'ont pas encore été essayés |
| Les parois d'une pièce creuse | Par l'agent, l'app donne la paroi plate la plus fine et la plus épaisse d'une pièce, avec leur place. Une boîte dont une paroi fait 2,3 mm au lieu de 2 est trouvée. L'agent peut aussi creuser une boîte, un cylindre ou un contour dessiné, avec leurs arrondis : le rayon intérieur est le rayon extérieur moins la paroi, et l'app dit quand un coin devient vif. Les parois gardent leur épaisseur quand la taille change. La fenêtre arrive avec B4.4. La fenêtre dit maintenant si la paroi la plus mince de chaque pièce est assez épaisse, montre l'endroit par deux marques, et dit d'où vient l'épaisseur minimum. C'est l'agent qui donne cette épaisseur |
| La matière d'une pièce | Sa place est prête : par l'agent, un projet garde sa fiche de matière, et chaque pièce garde sa matière et son remplissage, par exemple 15 %. Un chiffre inconnu reste inconnu. L'app fournit la fiche du PLA, avec la source de chaque chiffre : une pour une pièce pleine, une pour un remplissage de 25 % ou plus. En dessous, elle dit qu'il manque une mesure. La question « Ça tient ? » s'en sert |
| La règle du jeu entre deux pièces | Décidée : dix fonctions, chacune avec son jeu. Les réponses justes sont écrites avant le code, et les jeux sont relus dans la norme. Par l'agent, un projet garde la fonction d'un jeu, et l'app dit si le jeu est bon entre deux faces plates, ou entre un trou et son axe avec leurs vrais diamètres. Les dix couvercles et les huit axes d'essai ont la bonne réponse. L'app nomme aussi les pièces qui se touchent ou se frôlent sans fonction, et une seule action donne « poser » à tous les contacts. La fenêtre a maintenant l'outil « Fonction » et les trois comptes : bon, refusé, pas vérifié. Le premier jalon est fini : un bon couvercle, un couvercle qui frotte et deux pièces sans fonction donnent chacun le bon mot, sur l'écran du PC et sur un écran de la taille du téléphone. **Pas essayé sur le téléphone** |
| Les calculs longs | Leur place est prête : un calcul avance avec un pourcentage, s'arrête quand tu veux, et garde sa réponse à côté du projet. Si tu changes une taille après, la réponse est marquée « périmée ». Aucun vrai calcul ne l'utilise encore |
| Les biseaux et les arrondis | Commencé : par l'agent, l'app coupe en biseau ou arrondit des arêtes droites et d'équerre. La coupe suit un changement de taille. Une arête qui ne convient pas est refusée avec sa raison. Un autre logiciel reçoit un vrai arrondi, et pas des petites faces plates. Toutes les arêtes d'une boîte peuvent être arrondies en une fois, coins compris. L'agent peut changer la taille ou les arêtes après coup, ou enlever la coupe : la suite se refait. La fenêtre suit plus tard (B3.4) |
| Les nervures | Fait : dans la fenêtre et par l'agent, l'app met sur une face plate une rangée de nervures, de rainures ou de fentes, ou une grille de trous carrés. Le nombre suit la taille de la face. On touche une copie pour l'enlever, et la carte donne la paroi qui reste derrière une rainure. Il manque les trous ronds et les autres sections (triangle, trapèze, rond) |
| Les cinq objets d'essai | Fiches écrites, quelques valeurs restent à confirmer |
| Moteur, ressort et transmission | Un projet les garde sur une liaison, avec leur fiche. Le calcul du mouvement les lira plus tard. Une bielle reste « en attente ». |
| Mouvements | Un projet garde la liste des ordres d'un mouvement, les pièces tenues et le sens du poids. L'app ne calcule pas encore le mouvement. |
| B2.5 | « Réunir » et « Trou » sont dans la nouvelle fenêtre. |
| Le couvercle qui glisse | Fait, dans la fenêtre et par l'agent : la boîte creuse donne sa rainure et son couvercle, avec le bon jeu. Si tu allonges la boîte, le couvercle suit et le jeu reste le même. L'app dit aussi à quel endroit un couvercle se bloque. Dans la fenêtre, tu choisis glissière ou charnière, tu tapes ses tailles, tu l'ouvres et tu le fermes. Le couvercle « emboîté » vient plus tard |
| Machines | L'app sait tirer d'un projet les masses, les liaisons, les moteurs et les ressorts d'une machine, et nommer ce qui manque. Elle ne calcule pas encore le mouvement. |
| Le miroir d'une pièce | Fait, par l'agent : l'app fait la pièce gauche à partir de la droite, et la copie suit chaque changement. Elle peut aussi compléter une moitié. Elle dit ce que la copie ne prend pas. Pas encore dans la fenêtre. |
| Bilan et champ « Écris ce que tu veux » | fait, sauf l’essai avec le clavier d’un vrai téléphone |
| Le cran du couvercle | Fait, par l'agent : la boîte reçoit deux petites bosses et le couvercle deux petits bras qui passent dessus. L'app vérifie que le couvercle passe, et elle montre toute autre pièce qui le bloque. Elle dit aussi si le cran tient, si une main l'ouvre et si les bras cassent. Sans cran, la fiche dit que le couvercle peut tomber |
| Feuille de départ : tracer d’un geste, trois exemples | fait, sauf l’essai au doigt sur un vrai téléphone |
| Cotes sur la pièce, dessin et « Percer » dans la nouvelle fenêtre | fait, sauf l’essai au doigt sur un vrai téléphone |
| Le repère X, Y, Z et l’origine sur une face | fait, sauf l’essai au doigt sur un vrai téléphone |
| La proposition de l’assistant dans la nouvelle fenêtre : accepter, refuser, demander un changement | fait, sauf l’essai au doigt sur un vrai téléphone |
| L’histoire du projet dans la nouvelle fenêtre, et les marques des liaisons, des vis et des contraintes | fait, sauf l’essai au doigt sur un vrai téléphone |
| Le plan coté, la coupe et les images dans la nouvelle fenêtre | fait, sauf l’essai au doigt sur un vrai téléphone |
| Le tour d'une charnière | Fait : l'app dit en quelques secondes si le couvercle tourne librement d'une limite à l'autre, ou à quel angle il touche une pièce. Si le calcul est trop long, elle dit « pas vérifié » avec l'angle déjà vérifié, jamais « libre ». L'app fait aussi la boîte à charnière, avec une goupille achetée : l'agent donne les tailles |
| Vérifier un mouvement | Fait pour l'agent et la ligne de commande : l'app dit si chaque moteur a assez de force et si une pièce en touche une autre en route, avec l'endroit et l'instant. S'il manque une valeur, elle dit « pas vérifié », jamais « bon ». Dans la fenêtre, « Jouer » donne la réponse sur une carte ; « Voir » montre l'instant du problème, et « Corriger » propose ce qui a été recalculé et qui passe |
| Les parois et le fond d'une pièce | Fait, par l'agent : l'app liste les parois, le fond, les ponts et les languettes d'une pièce, avec leurs tailles et leurs bords tenus. Quand une formule sûre existe, elle donne la flexion la plus petite et la plus grande, et la force qui fait plier de côté. Sinon elle dit pourquoi. Pas de chiffre pour une paroi de boîte ouverte. Pas encore dans la fenêtre |
| Composants électriques de la bibliothèque | 19 vraies pièces ont leur fiche et leurs broches : servos STS3215 et XL330, carte Pico, adaptateurs, fusibles, un fil. Deux agents ont lu chaque notice, chacun de son côté. Le plus souvent, la réponse reste « pas vérifié », car les fabricants ne donnent pas tout. |
| Courant des moteurs pendant un mouvement | Dans la fenêtre, sur la carte du mouvement. Pas encore de courbe |
| Fusible, chaleur des fils et durée de la pile pendant un mouvement | Dans la fenêtre, sur la carte du mouvement |
| La lumière et l'ombre | Fait : un soleil donne une ombre douce sur les pièces et sur le sol. Les faces au soleil et les signes gardent leur couleur. Sur un appareil lent, l'ombre attend que la vue s'arrête. « Caméra et lumière » garde des vues avec un nom, un objectif et leur lumière dans le projet. Une vue peut suivre une pièce qui bouge. Le temps sur le téléphone reste à mesurer |
| Moteur pas à pas | Calculé (agent) : avec la courbe de sa fiche, l'app dit s'il garde sa place pendant un mouvement. Pas encore sur le sol, ni pour son courant |
| Câbler dans la fenêtre | Fait, sur le PC et au téléphone : ajouter une pièce électrique, relier deux broches en cinq touches, et lire pourquoi un fil est faux. Pas essayé sur le téléphone. Un câble tout fait relie deux prises d'un coup, si sa fiche dit quelle broche va où. « Corriger » essaie un fil plus épais, un fil par moteur ou un autre fusible, et montre les mots avant et après. La notice de câblage donne un fil à la fois, la source en dernier, avec le dessin de chaque prise vue du côté du fil, en PDF, en image et en tableau. Le chemin d'un fil se dessine au doigt, à travers les trous, et l'app dit s'il passe |
| Moteur, ressort et transmission dans la fenêtre | Fait, sur le PC et à la taille du téléphone : choisir un moteur ou taper sa fiche, choisir une transmission parmi cinq, ajouter un ressort, et lire ce qui manque. Pas essayé sur le vrai téléphone |
| Le sol et l'équilibre dans la fenêtre | Fait, sur le PC et à la taille du téléphone : ajouter un sol, sa pente et sa surface, voir où la machine le touche, et lire si elle tient avec sa marge. Une pièce imprimée reste « ça dépend » tant que son poids n'est pas mesuré. Pas essayé sur le vrai téléphone. |
| Programmer un mouvement dans la fenêtre | Fait : dans « Animer », on écrit un ordre, on attend ou on tire une pièce, et tout va dans la même liste « Ordres », comme les ordres de l'agent. La barre de lecture montre le mouvement sans rien changer au projet. Une carte dit si le mouvement est bon |
| Un fil qui passe par une articulation : assez long, pas trop plié, et libre sur toute la course | Fait, dans la page « Dessiner le chemin » |
| Une machine qui marche, dans la fenêtre | Fait, sur le PC et à la taille du téléphone : pour une machine posée sur le sol, « Jouer » montre le mouvement calculé, avec un rond sous chaque pied (plein : il touche, vide : en l'air, flèche et mm : il glisse). La carte donne la distance, la glissade, l'angle, l'effort du moteur le plus chargé et les 60 essais. Tu gardes deux essais pour les comparer. Une marche reste « ça dépend », jamais « bon ». Pas essayé sur le vrai téléphone |
| Arrêt « boîtes 1 » | Pas encore réussi. Les 12 défauts sont refusés, avec le bon mot et les bonnes pièces. Mais une bonne boîte est refusée à tort, et l'autre a un « pas vérifié » de trop. [La page de l'arrêt](arret-boites-1.md) |
| Arrêt « machines 1 » | Prêt à essayer. Aucun défaut n'est dit « bon », et chaque bonne machine est acceptée. Téléphone : pas essayé. [La page de l'arrêt](arret-machines-1.md) |
| La patte et le robot tenu | Dans Animer, « Jouer » donne le mot d'une patte à deux moteurs, puis d'un robot de 28 pièces et 18 moteurs tenu par son socle. La carte nomme le moteur le plus chargé en premier, et elle dit « Tenu par son socle, sans toucher le sol ». Pour ce robot, le calcul prend environ 20 secondes sur le PC. Rien n'est essayé sur ton robot ni sur un vrai téléphone |
| Couvercle qui glisse dans une rainure de la boîte ; il suit la boîte quand elle change. Tu choisis ses tailles, tu l'ouvres et tu le fermes. Si sa lèvre pend dans le vide à l'impression, l'app propose de la mettre en biais | Fenêtre |
| Des fiches de vis, d'écrous, de rondelles, d'inserts de deux marques et de clés six pans dans la bibliothèque. Un chiffre trouvé dans une seule table est marqué « non confirmé » | Agent |
| Donner un nom à une mesure, comme « paroi », et une formule à une cote. L’app dit quelle pièce ne suit plus | Agent |
| La page « Matières » | elle marche : la liste par famille avec une recherche, la fiche de chaque matière, deux ou trois matières côte à côte, donner une matière à la pièce choisie, et faire la sienne |
| Forme libre : une boîte ou un cylindre devient une peau lisse, tenue par une cage de points. On tire un point, un bord ou une face, et un bord peut rester vif. Les parois, les jeux et la masse de cette forme restent « pas vérifié » | Agent |
| La force que tient une vis dans du plastique, avec un chiffre bas et un chiffre haut | Agent |
| Donner un nom à une cote, comme « paroi », et la lier à d’autres par une formule. L’app montre chaque pièce qui va changer, et chaque défaut nouveau, avant « Appliquer » | Fenêtre |
| La liste à acheter | elle marche : dans « Fabriquer », la liste compte les vis, les écrous, les pièces achetées et chaque copie, dit quels écrous manquent, et s'enregistre en tableau |
| Forme libre : une boîte ou un cylindre devient une peau lisse, tenue par une cage de points. On tire un point, un bord ou une face, et un bord peut rester vif. Les trous, les découpes et la matière ajoutée restent exacts, et une forme qui les abîme est refusée ou donne « ça dépend ». Les parois, les jeux et la masse de cette forme restent « pas vérifié » | Agent |
| Liaison fixe, pivot, glissière, pivot glissant, rotule, leur mouvement et leurs limites | Fenêtre |

Depuis le oui de l'auteur, deux listes de travail avancent en même temps. Chaque liste a deux files :

1. **Les boîtes et les outils.** Le premier jalon corrige les contrôles, pour qu'un « bon » soit toujours vrai.
2. **Notre propre calcul du mouvement.** Si les deux ont besoin de la même chose, les boîtes passent d'abord.

Ensuite viennent les machines et les drones, puis le mouvement du corps humain. Une étape future ne bloque jamais l'étape en cours.

## Le prochain rendez-vous

Le premier grand arrêt des boîtes vient quand elles se ferment sans vis. L'auteur ouvre et ferme alors les deux premières boîtes,
sur le PC et sur le téléphone. Un arrêt des machines tombe presque au même moment : un premier moteur. Les deux se font donc en
un seul rendez-vous.

Il y a sept grands arrêts en tout, en quatre rendez-vous si tout va bien. Entre deux, le travail continue avec ce qui ne dépend
pas de l'auteur.

## Ce qui est décidé

- L'agent aide, et il n'interdit rien. Tout ce qu'il fait doit aussi pouvoir se faire à la main.
- Tout doit marcher sur tous les supports, le PC comme le téléphone.
- L'app sera en français d'abord, puis en anglais et dans d'autres langues, au choix.
- La pire erreur est de dire « ça se monte » quand c'est faux. Dans le doute, l'app écrit « pas vérifié ».
- Le téléphone passe par l'app Claude et le PC pour commencer. Ensuite, Claude pourra se relier avec une clé. ChatGPT et Gemini
  attendent.
- Le dessin avec des cotes et la forme libre iront ensemble, sur la même pièce, après les boîtes simples.
- Chacun imprime avec le programme de son choix, à partir d'un fichier STL ou CAO.
- Nous écrivons nous-mêmes la simulation : le mouvement, le sol, les chocs et la résistance des pièces. Des programmes libres
  vérifient nos calculs, seulement dans nos tests.
- L'électronique est dans le plan : les composants, les fils, la batterie et la carte.
- Le jeu entre deux pièces dépend de ce qu'elles font ensemble. Il y a dix fonctions, par exemple poser, glisser, tourner ou serrer.
- Les arrondis d'une pièce peuvent se rejoindre dans un coin, avec un seul rayon à la fois.
- Le couvercle de la première boîte a un petit cran qui le retient. L'app calculera s'il tient ou s'il tombe.
- D'autres personnes pourront installer l'app après la première machine.

## Ce qui attend l'auteur

- Laisser l'app Claude ouverte et le PC allumé : deux tâches planifiées de l'app, une par file, doivent relancer le travail.
- Donner un dossier avec des copies de ses anciens projets. Sans lui, les essais utilisent des fichiers fabriqués.
- Dire quels anciens projets peuvent servir de test public. La réponse « aucun » ne bloque rien.
- Venir essayer l'app aux grands arrêts, avec le téléphone sur son câble : la page de chaque arrêt dit quoi essayer.
- Au prochain rendez-vous, une question : quand tu coupes ou perces une face qui porte une pièce attachée, cette pièce doit-elle rester à sa place ?
  Aujourd'hui elle suit le milieu de la face. Le changer modifierait d'anciens dessins.
- Plus tard, créer la clé qui signe l'app Android.
- Les fichiers STL en miroir d'un de ses robots : une question ancienne, qui attend toujours.

## Les défauts connus

Un essai gardait chaque « bon » faux trouvé dans les contrôles des parois, des vis, du tournevis et de l'ordre de montage. Ils sont tous corrigés : la réponse
est maintenant « refusé » ou « pas vérifié ». Le calcul trop long de la boîte vient plus tard.

- Corrigé, aussi pour les pièces rondes : le contrôle du jeu ne répond plus « bon » pour deux pièces qui se touchent. Il dit « pas vérifié », et « refusé » si elles se
  traversent. Le contrôle des collisions répond maintenant la même chose.
- Corrigé : une pièce en défaut garde sa marque après chaque étape. Les contrôles des vis et du tournevis disent « pas vérifié » quand ils ne peuvent
  pas lire une pièce, et ils la nomment. Le contrôle des parois aussi, quand il n'a pas fini de chercher. L'impression refuse une pièce en défaut.
- Corrigé, à essayer sur le vrai téléphone : un enregistrement raté se voit, le travail reste, et le téléphone ne remplace plus tout seul un
  fichier que le PC a changé.
- Corrigé : pour une grosse pièce ronde, le contrôle « jeu minimum » et celui des collisions comptent maintenant le vrai rond, et plus les 64 petites
  faces plates du dessin. Quand ces petites faces ne suffisent pas pour décider, la réponse est « pas vérifié ». Un cas rare reste : un rond qui dépasse d'une face plate de moins d'un
  dixième de millimètre environ (0,12 mm pour un rayon de 100 mm). L'app ne voit pas ce dépassement et peut encore dire « bon ».
- Quand tu coupes ou perces une face qui porte une pièce attachée, la pièce attachée peut bouger un peu, et l'app ne le dit pas encore. Un message sera ajouté.
- Corrigé : une pièce en forme de coin et deux blocs qui tiennent par une seule arête ne sont plus « bons ». C'est « pas vérifié ».
- Corrigé : une vis qui prend moins d'un tour de filet est « refusée ». Une vis qui traverse une pièce à côté de son axe aussi.
- Corrigé : une vis dans une pièce fermée, où le tournevis ne peut pas entrer, n'est plus « bonne ».
- Corrigé : un couvercle coincé entre deux parois n'a plus un ordre de montage « bon ». Un bloc posé sur un autre n'est plus « bloqué » par un arrondi.
- Une vis à tête conique dans un trou simple est encore dite « bonne », alors que sa tête dépasse.
- Les contrôles refusent encore de bons objets : le cran et la fente de la première boîte sont vus comme des parois trop fines.
- La boîte à couvercle glissant et la boîte à charnière existent maintenant comme fichiers d'essai, avec leurs bonnes réponses. L'app ne dit pas
  encore « bon » pour elles, et une liste dit quelle tâche enlève chaque réponse.
- L'ordre de montage de ces deux boîtes se calcule maintenant en quelques secondes. Il est
  complet pour les deux : le cran du couvercle plie, et la goupille serrée sort en poussant le long de son axe.
- Corrigé : une goupille serrée n'est plus « refusée » à tort selon le sens dans lequel le rond est dessiné. Un arrondi sur le côté ne bloque
  plus le contrôle du jeu entre deux faces plates.
- L'ordre de montage met les vis à la fin. Si une vis est cachée par une autre pièce, il dit « pas vérifié ».
- Le zoom à deux doigts n'a jamais été essayé sur le téléphone.
- La flèche qui déplace une face et la fenêtre « Export STEP... » n'ont jamais été essayées dans l'app ouverte. Leurs calculs ont
  des tests.
- Un dessin avec environ 550 étapes sur une même pièce peut arrêter le programme. Aucun projet n'en a autant.
- Corrigé : une barre carrée dans un trou rond reçoit sa réponse pour l'ordre de montage, dans chaque sens.
- Corrigé : le fichier STEP garde les facettes d'un trou quand son vrai cercle croiserait le bord d'à côté.
- Une pièce unie à une copie indépendante ne se recalcule pas quand l'autre partie change. L'app montre un défaut.
- Quelques très anciens projets ne s'ouvrent plus, ou donnent un dessin un peu différent. Un essai automatique
  garde maintenant les projets de la version v0.622. Les projets plus anciens n'ont pas encore d'essai.

## Après les petits objets

Les machines et les drones, puis le mouvement du corps humain. Ces étapes n'ont pas de date. Le calcul de l'air attend les drones,
mais le plan lui garde déjà une place.
