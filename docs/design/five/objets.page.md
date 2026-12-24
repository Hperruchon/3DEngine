# Les cinq objets d’essai

Chaque objet a une version bonne et six versions avec un seul défaut. La bonne ne doit donner aucune alarme. Chaque défaut doit être trouvé au bon endroit, avec le bon chiffre.

L’agent qui écrit ces fiches ne programme pas les contrôles. À chaque arrêt, un agent neuf ajoute un deuxième lot avec d’autres chiffres. Sinon, l’app pourrait réussir parce qu’elle connaît déjà les réponses.

| Objet | Cotes et raison | Jalons |
|---|---|---|
| Boîte à couvercle coulissant | 100 × 60 × 30 mm dedans, l’exemple de ton parcours | 1 à 10 |
| Boîte à charnière | 10 embouts [de 25 mm](https://digicat.wiha.com/detail/cce2e293df59a9388e2a828a4e23687d), axe acheté de 3 × 30 mm | 1 à 7 |
| Manche à embouts | 40 mm de diamètre et 120 de long, [conseillés pour une prise à pleine main](https://ccohs.ca/oshanswers/ergonomics/handtools/tooldesign.html) | 7 et 9 |
| Rail mural | 440 mm en deux moitiés, car le plateau d’essai fait 256 mm. Vis du bord à 400 mm, [un écart courant entre montants](https://www.rockwool.com/siteassets/rw-f/telechargements/guides-de-pose-et-mise-en-oeuvre/cloisons/rockwool_mise_en_oeuvre_isolation_des_cloisons.pdf) | 7, 11, 12 |
| Serre-joint | Serre de 0 à 30 mm, avec une vis M6 de 60 mm et un écrou achetés | 11 et 12 |

## Le jeu vient de la fonction

| Fonction | Où | Jeu voulu |
|---|---|---|
| Glisser large | Largeur du couvercle | 0,14 à 0,52 mm |
| Tourner large | Couvercle sur son axe de 3 mm | 0,07 à 0,22 mm |
| Entrer facilement | Embout rangé dans son logement | 0,08 à 0,26 mm |
| Bloquer la rotation | Embout dans le nez du manche | 0,04 à 0,156 mm |
| Poser | Crochet sur le rail | 0 |
| Serrer | Axe dans le socle | De 0,004 mm de jeu à 0,012 mm de serrage. La tenue reste « pas vérifié » : l’app ne la calcule pas encore |

**La règle du jeu a maintenant dix fonctions.** Quatre se sont ajoutées à ta première liste : glisser large, tourner large, bloquer la rotation, et ne jamais toucher. Cette liste n’avait que des versions précises pour glisser et tourner, trop fines pour une imprimante de bureau.

Les trois premières plages viennent de la classe large H11/c11. Je les ai lues dans [une table ANSI](https://faculty.ksu.edu.sa/sites/default/files/2_-_n7h6_ansi_b4_2_fit.pdf) et dans [une table publique](https://en.wikipedia.org/wiki/Engineering_fit). Elles sont d’accord, sauf une case fausse dans la deuxième. Depuis, chaque nombre a été comparé avec la norme elle-même.

## Un défaut par objet

| Défaut | L’app doit répondre |
|---|---|
| Couvercle aussi large que la rainure | Refusé : jeu dessiné 0, il faut 0,14 à 0,52 mm |
| Embouts trop près du bord | Refusé : le couvercle les touche à 5,1 degrés d’ouverture |
| Manche agrandi à 105 % | Refusé : le logement du nez passe de 6,42 à 6,74 mm |
| Rail d’une seule pièce | Refusé : 440 mm pour un plateau de 256 |
| Vis de 45 mm au lieu de 60 | Refusé : serre à partir de 12 mm, pas de 0 |

L’app donne deux chiffres : le jeu dessiné, et le pire cas de la fabrication.

## Ce que la recherche a changé

- **L’embout.** Il mesure de 6,292 à 6,35 mm entre deux faces plates, donc un logement de 6,35 est trop juste. [La norme des embouts](https://cdn.standards.iteh.ai/samples/5753/e09ec66c04eb4e148c53c7b553bb83f3/ISO-1173-1975.pdf) donne 6,39 à 6,448 mm pour le nez. Pour ranger, la fiche met 6,49. J’ai lu l’édition de 1975. Ce nombre reste à confirmer : le jalon 7 cherche l’édition actuelle avant de faire le manche.
- **L’écrou.** [Sa taille varie de 0,22 mm](https://cdn.standards.iteh.ai/samples/26382/0f8d850e82f741f5b13e5ed78b236426/ISO-4032-1999.pdf), plus que la plage « entrer facilement ». Son logement suit donc une autre règle : plus de 10 mm pour qu’il entre, moins de 11,05 pour qu’il ne tourne pas.
- **Le bon serre-joint.** D’après ses règles écrites, l’app ne trouverait pas son ordre de montage aujourd’hui. L’écrou doit monter, puis sortir de côté, et elle ne connaît qu’un seul mouvement droit. Le jalon 11 corrige cela.

## « Bon » dépend de la fabrication

Les versions bonnes supposent une fabrication assez précise. Avec une imprimante de bureau, la réponse juste est « ça dépend », et l’app dit quelle mesure trancherait.

« Refusé » demande une preuve. Si l’app n’a seulement pas trouvé de chemin de montage, elle écrit « pas vérifié ».

## Ce qui reste « pas vérifié »

- La tenue de l’axe et du bouchon.
- La tenue des embouts. Les essais à l’écran se font sans aimant.
- Le mur et ses chevilles.
- La solidité, avant le jalon 12.

Le couvercle de la première boîte a un petit cran : deux bras fins sur ses côtés. L’app calcule qu’il ne tombe pas, si la boîte est imprimée pleine. Sinon elle répond « ça dépend » et te demande comment tu imprimes. L’usure n’est pas comptée, et l’app l’écrit.
