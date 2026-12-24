# Le cran du couvercle, puis la pièce entière

## Ta remarque était juste

Tu as dit que l’app doit savoir si le couvercle tombe, sans imprimer. J’ai fait le calcul pour la boîte 1. Il répond.

Chaque valeur est prise au pire et au mieux : matière, impression, jeu, frottement. Si la réponse est la même partout, l’app peut dire « bon ».

## Le cran que je propose

Deux bras fins sont découpés sur les côtés du couvercle. Ils font 55 mm de long et 5,6 mm de large. Chacun passe une petite bosse de 1 mm, dans la rainure de la boîte.

Les deux fentes finissent par un bout rond. Un bout carré ferait un point faible.

Quand la boîte est fermée, les bras sont droits et ne forcent pas.

| Question | Calcul | Réponse |
|---|---|---|
| Le couvercle seul tombe, si tu imprimes plein ? | Il pèse 0,18 N. Le cran retient au moins 0,49 N, soit 2,7 fois plus. | Bon |
| Et si tu ne dis pas comment tu imprimes ? | Le cran retient au moins 0,18 N. C’est trop près du poids. | Ça dépend : l’app te demande le remplissage |
| Je l’ouvre à la main ? | Il faut au plus 12,5 N. La limite est 22,2 N : c’est la force qu’une règle d’accessibilité permet pour ouvrir d’une main. | Bon |
| Les bras cassent en pliant ? | Le plastique s’étire de 0,453 % au plus. La limite est 0,465 %. | Bon |
| Des objets appuient dessus, boîte retournée ? | Boîte pleine : sûr jusqu’à 23 g de contenu, pour une charge courte. | Ça dépend au-delà |
| Sans cran ? | Le couvercle glisse dès 7 à 21 degrés. | Refusé |

Ces chiffres partent du jeu dessiné, avec une matière prise au pire. La boîte 1 du plan est imprimée pleine, et son fichier le dit. Avec une imprimante mal réglée, le jeu change et la réponse devient « ça dépend ».

Pour dire « bon », l’app demande une marge : le cran doit tenir au moins 1,2 fois le poids. Ce nombre est un choix. La raison : la solidité du plastique vient d’essais faits sur une autre imprimante que la tienne.

Pour un contenu plus lourd, l’app proposera d’imprimer plein, puis un clip à l’extérieur, une vis ou une charnière.

L’app écrira toujours « calculé, pas mesuré ».

## Ce que tu verras

Une carte s’ouvre près de la pièce. Tu peux la déplacer, ou la fixer à droite ou en bas.

Un curseur penche la boîte. Tu vois à quel angle le couvercle bouge.

Si la réponse est « ça dépend », la carte nomme la valeur qui décide et que tu peux changer.

Le même calcul servira pour un clip, un renfort, une étagère ou une paroi mince. Tu toucheras l’endroit tenu, puis l’endroit où ça pousse.

## Ensuite, la pièce entière

Pour une forme compliquée, une simple barre ne suffit plus. L’app coupera la pièce en petits blocs et calculera comment chacun se déforme. Ce sera notre propre code.

J’ai essayé la méthode dans de petits programmes de test.

| Essai | Réponse connue | Trouvé |
|---|---|---|
| Tube épais sous pression | 100 | 98 à 101 |
| Boule creuse sous pression | 1,13 | 1,12 à 1,14 |
| Bande percée d’un trou | 74,4 | 75,1 |
| Même barre, droite puis penchée dans tous les sens | 2,00 mm | 1,99 mm |
| Deux lames très proches | 4,32 mm | 4,32 mm après correction |

La relecture a trouvé deux pièges dans la première version. Le plus grave collait une languette d’essai au couvercle à travers la fente : elle paraissait 14 fois trop raide. L’app aurait pu dire « bon » à tort. Les deux sont corrigés, et ils sont dans la liste des tests obligatoires.

L’app fera trois calculs, du plus grossier au plus fin. L’écart entre eux donne l’erreur affichée.

## Ce que l’app refusera de dire

- Un coin intérieur vif n’a pas de valeur juste : l’effort monte sans fin. L’app montrera le coin et proposera de l’arrondir.
- Elle ne dira jamais à quelle force exacte une pièce imprimée casse.
- Si la pièce est trop grosse pour le téléphone, elle le dira. Le calcul continuera sur le PC.

## Ce que je ne sais pas encore

- La vitesse sur ton téléphone. Dans mon essai sur ton PC, le calcul le plus fin de la boîte 1 a pris 33 secondes.
- L’usure du cran après beaucoup d’ouvertures.
- Une charge qui reste des jours. Le plastique continue de plier avec le temps. L’app écrit toujours que ce n’est pas compté. Pour un crochet qui porte un poids pendant des mois, elle répond « pas vérifié ».
- Une chute ou une forte secousse. Cela viendra avec le calcul des chocs.
- Le frottement vient d’une seule étude. Imprimé plein, le couvercle seul tient même sans frottement. L’effort pour ouvrir, lui, en dépend.
- La limite d’étirement vient d’un guide pour plastiques moulés et de la fiche du fabricant, pas d’un essai sur un bras imprimé.

## L’ordre

1. Le cran et sa réponse, avec la boîte 1.
2. Les barres, les renforts et les parois.
3. La pièce entière, après le robot qui marche.