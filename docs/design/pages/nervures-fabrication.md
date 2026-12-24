# Nervures et fabrication : jalons 6 et 7

## Ce que tu pourras faire

**Jalon 6.** Tu touches un côté plat, tu choisis « Répéter », et tu vois les nervures tout de suite. Tu changes la largeur, la hauteur ou l’espace, puis tu crées.

Si le côté de la boîte passe de 106 à 146 mm, les nervures passent de 22 à 30. L’espace entre deux reste presque le même : 3,50 puis 3,59 mm. Les deux bouts restent égaux. Une nervure s’arrête avant une ouverture, puis reprend après.

Il y a aussi un miroir. Tu peux faire une pièce gauche à partir d’une droite, ou dessiner une moitié et la compléter.

**Jalon 7.** Tu dis comment chaque pièce est fabriquée, et en quelle matière. L’app répond pour chaque jeu, chaque paroi et le plateau. Ensuite tu récupères tes fichiers.

| Fichier | À quoi il sert |
| --- | --- |
| Un STL par pièce | Pour ton programme d’impression |
| Un STEP par pièce | Pour un atelier ou une autre app |
| Une fiche | Ce qui est bon, refusé ou pas vérifié |
| Une image | Pour montrer l’objet |

La version est dans le nom du fichier. Si la pièce change ensuite, l’app marque les anciens fichiers « périmé ».

## Comment l’app juge la fabrication

Chaque réponse montre deux nombres : le jeu dessiné, et le pire cas une fois fabriqué.

| Réponse | Sens |
| --- | --- |
| Bon | Le jeu convient, même dans le pire cas |
| Ça dépend | Une bonne machine y arrive, une moins bonne non |
| Refusé | Même une très bonne machine n’y arrive pas |
| Pas vérifié | Il manque une information |

« Ça dépend » donne toujours la valeur qui décide. Pour les côtés du couvercle, il faut tenir environ 0,09 mm en plus ou en moins sur chaque cote.

La réponse s’ouvre dans une carte près de la pièce. Tu peux la déplacer, ou la fixer à droite ou en bas.

## Une découverte sur la boîte 1

Une imprimante arrondit chaque hauteur à un nombre entier de couches. Le jeu au-dessus du couvercle doit rester entre 0,06 et 0,18 mm.

| Couche | Jeu imprimé | Résultat |
| --- | --- | --- |
| 0,08 | entre 0,04 et 0,20 | ça dépend de l’arrondi |
| 0,12 | 0,16 | pas assez de marge |
| 0,16 | 0,12 | au milieu, c’est le bon choix |
| 0,20 | 0,20 | trop grand |

Avec des couches de 0,20, aucune hauteur de rainure ne convient. Changer le dessin ne sert donc à rien, il faut changer la couche.

Le couvercle s’imprime à plat, sur sa face du dessous. Rien ne dépasse. L’app choisit cette face, te le dit, et tu peux la changer.

## Le cran du couvercle

L’app refait le calcul avec les erreurs de fabrication. Avec une impression soignée, le cran retient au moins 1,3 fois le poids du couvercle, et 3,6 fois si tu imprimes plein : c’est bon. Avec une imprimante mal réglée, il peut retenir moins que ce poids : l’app dit « ça dépend ». Pas besoin d’imprimer pour le savoir.

## Ce qui reste dans ton programme d’impression

Les supports, le remplissage, le poids et le temps. L’app dit seulement si la pièce entre sur le plateau. Une pièce de 257 × 100 mm entre de travers sur un plateau de 256. Une pièce de 257 × 120 n’entre pas.

## La petite pièce de mesure

Elle n’est jamais obligatoire. Elle a cinq languettes et cinq fentes, et donne la vraie précision de ta machine. Avec dix de chaque, la réponse est bien plus utile.

## Si ça bloque

On garde le plus utile. Jalon 6 : des nervures droites sur un côté plat. Jalon 7 : les réponses, un STL par pièce et la fiche.

## Ce que je ne sais pas encore

- La vitesse, surtout 60 nervures sur le téléphone.
- La vraie précision des imprimantes. Je n’ai lu que le résumé d’une étude de 2026.
- De combien descend le dessous de la lèvre, qui a 1,6 mm de vide sous elle. Le couvercle ne frotte pas si elle descend de 0,06 mm au plus, mais le jeu est alors plus petit que prévu : « ça dépend ». Tant que cette valeur n’est pas mesurée, l’app écrit « pas vérifié » pour ce point, et donc pour la boîte entière. À partir du jalon 8, elle te propose aussi une lèvre en biais, sans rien à mesurer. Elle demande des couches de 0,08 mm pour être « bon ». La boîte 1 garde sa lèvre plate.
- Le retrait des grandes pièces.

## Ce que tu as à faire

Rien pour le moment. Au prochain grand arrêt, tu verras l’aspect des nervures et tu pourras le changer.