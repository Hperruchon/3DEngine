# Le sol, les chocs et la marche

Rien n'est encore écrit dans l'app. J'ai essayé la méthode dans un petit programme à part.

## Ce que tu pourras faire

1. Poser ta machine sur un sol et voir si elle tient, glisse ou bascule.
2. Faire rouler une boule ou une roue, et empiler des pièces.
3. Faire tomber une pièce et voir ses rebonds.
4. Faire marcher un robot, puis lire pourquoi il glisse ou tombe.

Tu le fais à la main, sur PC et sur téléphone. L'air n'entre pas encore dans le calcul, et l'app l'écrit : « Pas compté : air ». Sa place est prévue.

## Ce que tu vois

Ouvre **Programmer**, **Scène**, **Ajouter un sol**, puis touche **Jouer**. La réponse s'ouvre dans une carte près de la pièce. Tu peux la déplacer, ou la ranger à droite ou en bas.

| Réponse | Exemple |
| --- | --- |
| Bon | Sur un sol qui accroche à 0,10 ou plus, le robot avance de 320 mm. |
| Refusé | À 1,9 s, le robot bascule en avant. Son poids sort de ses trois appuis. |
| Ça dépend | Il faut un frottement de 0,10, et ton sol est inconnu. |
| Pas vérifié | Le calcul s'est arrêté à 1,2 s. |
| Périmé | Tu as changé la patte. **Jouer** refait le calcul. |

Sous chaque pied, un rond plein veut dire « tient », une flèche « glisse », et un rond vide « en l'air ».

## La méthode que j'ai choisie

Dans certains programmes connus, le sol est un peu mou. Un bloc posé sur une pente peut alors descendre tout seul, très lentement. Je choisis un sol vraiment dur : un pied qui tient ne bouge pas.

| Essai | Résultat | Réponse exacte |
| --- | --- | --- |
| Bloc sur une pente de 10°, pendant 10 s | bouge de moins d'un millionième de mm | 0 |
| Boule sur une pente de 15°, pendant 1 s | 906,79 mm | 906,79 mm |
| 10 kg posés sur un bloc de 0,1 kg | 99,08 N sous le petit bloc | 99,08 N |
| Cube qui glisse par-dessus un trou | 113,34 mm | 113,34 mm |

Un trou reste un trou : une boule plus petite passe, une boule plus grande reste dessus. Une roue reste vraiment ronde, même percée pour son axe.

En relisant la méthode, j'ai trouvé un défaut dans le calcul des chocs : une pièce pouvait encore s'enfoncer dans le sol juste après le rebond. Il est corrigé, et vérifié sur 30 000 chocs tirés au hasard. Six de ces chocs n'ont pas de réponse. L'app écrirait alors « pas vérifié ».

## Quand une valeur n'est pas connue

L'app essaie plusieurs frottements, du plus glissant au plus accrochant. Si la réponse change, elle écrit « ça dépend » et donne la valeur qui décide. Si tu sais que ton sol accroche assez, tu le dis d'une touche. Tu n'as pas besoin d'imprimer un essai.

Quand le hasard compte trop, l'app fait 60 essais un peu différents et donne le compte. Zéro chute sur 60 ne veut pas dire « jamais » : le vrai risque peut encore atteindre 5 %.

## Ce que j'ai appris sur la marche

J'ai fait marcher un robot d'essai à six pattes de 1,5 kg pendant 4 s. Il devait avancer de 320 mm.

| Robot d'essai | Distance | Glissade d'un pied à chaque pas |
| --- | --- | --- |
| 3 articulations par patte | 320,8 mm | environ 0,5 mm |
| 3 articulations, sol très glissant (0,05) | 315,3 mm | 4 à 6 mm |
| 2 articulations par patte | 316,8 mm | 4 à 11 mm |

- Avec deux articulations, un pied ne peut pas rester en place pendant que le corps avance tout droit. Il glisse un peu à chaque pas.
- Un sol qui accroche beaucoup n'est pas toujours mieux. Avec deux articulations, les pattes forcent les unes contre les autres : le moteur le plus chargé passe de 0,64 à 1,70 N·m.

L'app montre la glissade. Elle ne la refuse pas : c'est toi qui dis si l'écart te va.

## Et le couvercle de la boîte 1 ?

Avec son petit cran, et imprimé plein, il reste fermé si la boîte s'arrête à moins de 0,05 m/s, posée à plat. Il s'ouvre au-dessus de 1,13 m/s si rien n'est devant lui. Entre les deux, ça dépend du cran. Si la boîte tombe à plat sur sa face avant, le sol retient le couvercle.

## Si un niveau échoue

| Niveau raté | Ce qui reste dans l'app |
| --- | --- |
| Le sol | Tient, glisse ou bascule, pour une machine immobile |
| Les chocs | Une marche lente, avec des pieds posés sans choc |
| La marche | L'équilibre à chaque instant, sans promesse sur la marche |

Le reste devient « pas vérifié », et on ne commence pas le niveau suivant.

## Ce que je ne sais pas encore

- La vitesse du calcul sur ton téléphone. Sur ce PC, mon programme d'essai met environ 2,3 s pour calculer 4 s de marche une fois. Une réponse complète demande plusieurs calculs.
- Le frottement du PLA sur un parquet ou un carrelage, et le rebond d'une pièce imprimée. Je n'ai pas trouvé de mesure.
- La force exacte d'un choc. L'app donnera un bas et un haut.
- Les pièces lancées sur une autre pièce percée. Sur 150 lancers, 148 finissent bien, mais quelques instants sont encore mal résolus. L'app devra le voir et écrire « pas vérifié ».

## Ce que tu essaieras

Au troisième grand arrêt des machines, tu fais marcher le robot sur un sol normal, puis glissant. Tu dois pouvoir dire pourquoi le résultat change. Si l'app écrit « bon » à tort une seule fois, le niveau est raté.