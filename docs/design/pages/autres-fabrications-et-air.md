# Autres fabrications, et la place de l'air

## Ce que tu pourras faire

Tu choisis une matière et une fabrication pour chaque pièce. L'app répond à deux questions : est-ce faisable, et est-ce que le jeu tient ? Le dessin ne change pas. Seule la réponse change.

Exemple avec une plaque de 6 mm, une fenêtre à coins vifs et un trou de 2 mm :

| Fabrication | Réponse | Pourquoi |
| --- | --- | --- |
| Laser, un atelier précis | Refusé | Il demande un trou de 3 mm au moins |
| Fraisage | Refusé | Un outil rond ne fait pas un coin intérieur vif |
| Panneau de bois | Ça dépend | Il faut une défonceuse ou une scie sauteuse |

L'app montre l'endroit, le chiffre et une correction possible. Tu peux aussi corriger à la main.

## Le même jeu, quatre réponses

Une fente de 63,2 mm reçoit un couvercle de 62,87 mm. Le jeu voulu va de 0,14 à 0,52 mm.

| Fabrication des deux pièces | Jeu possible | Réponse |
| --- | --- | --- |
| Usinage précis | 0,28 à 0,38 mm | Bon |
| Laser, à 0,127 mm près | 0,08 à 0,58 mm | Ça dépend |
| Imprimante de bureau | de -0,41 à 1,07 mm | Ça dépend |
| Bois scié, si ta scie fait 0,2 mm au mieux | au mieux, de -0,07 à 0,73 mm | Refusé tel quel |

Pour le bois, l'app propose d'ajuster la deuxième pièce sur la première.

## L'ordre de construction

1. **La découpe à plat.** L'app reconnaît une plaque et sort un fichier DXF propre, à l'échelle 1.
2. **Le bois.** Elle prépare la liste des planches, le plan de coupe, les trous, les vis et les chevilles.
3. **Le fraisage.** Elle cherche les coins trop serrés, les creux trop profonds et le nombre de retournements.
4. **La tôle pliée.** Elle calcule la pièce à plat.
5. **Beaucoup de pièces.** Les pièces égales tiennent sur une ligne, et les contrôles restent rapides.
6. **Le moulage.** Il a seulement sa place. L'app répond « pas vérifié ».

Chaque fabrication est une fiche de valeurs avec leur source. Un nouvel atelier est une nouvelle fiche.

## Deux exemples calculés

**Le sens du bois compte.** Prends un couvercle en hêtre avec le fil dans le mauvais sens. Si l'humidité du bois passe de 9 à 12 %, il gonfle de 0,25 à 1,1 mm selon la planche. Le jeu devient trop petit, et il peut se coincer. Avec le fil dans l'autre sens, il bouge d'environ 0,01 mm.

**L'épaisseur de la scie compte aussi.** Dans une planche de 2500 x 1250 mm, tu places 20 pièces de 500 x 312,5 mm si tu oublies la scie. Avec un trait de 3 mm, il en reste 16. Si le sens du bois est imposé, il en reste 12.

## Ce que l'app ne fera pas maintenant

Elle ne pilotera pas de machine. Elle ne connaît ni ta machine, ni tes outils, ni ta façon de tenir la pièce. Un mauvais trajet peut casser ou blesser. Elle donne des fichiers DXF, STEP et des plans. On pourra revoir ce choix si tu as une machine.

## L'air

Aujourd'hui, l'app ne calcule pas l'air. Sa place est prévue : une force de l'air entre dans la simulation comme un poids ou un ressort. Rien ne sera donc à réécrire.

| Étape | Ce que tu obtiens |
| --- | --- |
| Au départ | « Pas compté : air », ou une estimation haute qui montre si l'air peut changer la réponse |
| Hélice | La poussée, d'après une fiche ou une mesure |
| Formes simples | Le frein de l'air sur une boule, une plaque ou un cube |
| Début des drones | Le choix d'un calcul complet de l'air |

Prends une patte de robot de 200 g. À 1 m/s, l'estimation haute donne environ 0,02 N, soit 1 % de son poids. À 10 m/s, elle dépasse la moitié du poids. L'app refait alors le contrôle avec l'air.

Une hélice de 25 cm, mesurée par une université, pousse environ 6,4 N à 5960 tours par minute, à l'arrêt. Vers 4000 tours, avancer à 7,4 m/s lui enlève plus de la moitié de sa poussée. L'app garde donc les deux séparées.

## Ce que je ne sais pas encore

- La précision de tes outils pour le bois. Tape ton chiffre, ou l'app répond avec une valeur basse et une valeur haute.
- Les règles exactes de ton futur atelier. Les valeurs de départ viennent d'un atelier américain et de guides publics.
- La bonne méthode pour le calcul complet de l'air. Des cas connus jugeront ma proposition.
- Un vol réel : le vent, le sol proche et les vibrations ne sont pas comptés, et l’app l’écrit.

## Ce que j'attends de toi

Rien maintenant.