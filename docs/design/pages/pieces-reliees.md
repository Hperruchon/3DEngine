# Le mouvement calculé par l'app : un axe, puis une patte tenue

Rien n'est encore écrit dans l'app. Un petit programme d'essai, à part, a servi à choisir la méthode. Un deuxième programme, écrit séparément, a refait les calculs. Ils tombent d'accord.

## Ce que tu pourras faire

| Étape | Ce que tu fais | Ce que l'app répond |
|---|---|---|
| Un axe et son moteur | Tu poses un moteur ou un ressort, puis tu tires la pièce | La pièce suit, ou elle est en retard, et de combien |
| Ta propre machine | Tu ajoutes une courroie, un engrenage, une vis, une butée | Le moteur le plus chargé, et à quel instant |
| Une patte, puis le robot tenu par son socle | Tu donnes un geste à plusieurs moteurs | Quel moteur lâche en premier |

Le robot est tenu et ne touche pas le sol. Le sol vient à l'étape suivante.

## Un exemple avec le servo STS3215

Un bras de 200 mm porte 0,5 kg. Il monte de l'horizontale à la verticale.

| Durée demandée | Ce que dit le calcul | Réponse |
|---|---|---|
| 1,5 s | Il suit, avec 87 % de sa force. Mais c'est plus que ce que sa fiche permet longtemps | **Ça dépend** de la durée de l'effort |
| 1 s | À l'heure si le moteur est un peu plus fort que sa fiche. Jusqu'à 16° de retard s'il est un peu plus faible | **Ça dépend** de la vraie force du moteur |

Deux servos identiques n'ont pas exactement la même force. L'app essaie donc toujours un moteur 10 % plus faible et un moteur 10 % plus fort.

Ce servo se protège aussi tout seul : au-dessus de 80 % de sa force pendant 2 s, il lâche presque tout. Un bras de 150 mm qui tient 1,2 kg à l'horizontale est donc **refusé**.

## Une patte

Une patte de deux fois 100 mm fait trois pas en 2,4 s. Réponse : **refusé**. Le genou lâche en premier, dès le départ. Il lui faut entre 3,5 et 4,4 s.

La raison est cachée dans le servo. Son petit moteur tourne 345 fois plus vite que le genou, et il faut le lancer puis le freiner. Un calcul qui oublie cela dirait « bon ». Cette valeur n'est pas sur la fiche. Elle est déduite d'autres mesures, et l'app l'écrira.

## Où tu lis la réponse

Une petite carte s'ouvre près de la pièce. Elle montre un mot, une phrase et une courbe. Tu peux la déplacer, ou la ranger à droite ou en bas. L'app retient sa place sur chaque appareil.

La pièce pleine montre le mouvement calculé. La pièce transparente montre la place demandée. **Voir** montre l'endroit et l'instant. **Corriger** propose des solutions, seulement si tu le demandes.

Le contact entre les pièces a sa propre ligne : « Moteur : bon. Contact entre les pièces : pas vérifié. » La carte n'est verte que si tout est bon.

## Comment l'app évite un faux « bon »

- Elle refait chaque calcul avec des pas de temps deux fois plus petits, jusqu'à ce que la réponse ne change plus.
- Elle vérifie que l'énergie donnée par les moteurs se retrouve quelque part.
- Elle repart du mouvement trouvé et recalcule les forces. Elle doit retomber sur les mêmes.
- Si une valeur n'est pas sûre, elle essaie une valeur basse et une valeur haute. Si la réponse change, elle écrit « ça dépend » et nomme la valeur.
- Elle compte aussi l'effort quand la machine ne bouge plus : un moteur qui tient une charge continue de forcer.
- Si une vérification échoue, elle écrit « pas vérifié ».

La relecture a trouvé six cas où l'app aurait pu dire « bon » à tort. Le premier plan est corrigé, et chaque cas a maintenant son test.

## Ce que l'app ne saura pas encore

| Cas | Ce qu'elle dira |
|---|---|
| Une bielle, ou une pièce tenue par deux chemins | « Pas vérifié. Cette liaison ferme une boucle. » |
| Une pièce posée sur le bras, sans liaison | « Pas vérifié. Attache la charge au bras. » |
| Le jeu dans les engrenages | L'erreur au bout est donnée. Le choc dans le jeu n'est pas compté. |
| La chauffe du moteur | « Il suit, mais il force trop pour durer. » |
| Le vrai réglage du servo | Il est cité dans la ligne « Pas compté ». |
| L'air | « Pas compté : sol, air, chocs. » |

## La place gardée pour l'air

Une hélice est une force qui dépend de la vitesse du moteur. L'app aura déjà une liste de forces extérieures. L'hélice entrera dans cette liste, sans réécrire le calcul. Premier pas possible pour les drones : une hélice sur un bras tenu, avec la fiche de l'hélice.

## Ce que je ne sais pas

- La vitesse du calcul sur ton téléphone. Sur le PC, trois secondes d'un robot à 18 moteurs demandent environ 1,5 s. La mesure sur le téléphone est prévue dès le premier niveau.
- Si ton vrai servo se comporte comme sa fiche.
- Si ta première machine contient une boucle. Dans ce cas, une partie restera « pas vérifiée ».

Aucune impression n'est nécessaire pour cette partie. Chaque résultat porte la mention « calculé, pas mesuré ».