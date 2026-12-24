# Les vraies vis et le montage pas à pas

## Ce que tu pourras faire

Tu choisis une vraie vis, un écrou, un insert, une goupille ou un roulement dans une liste. L'app fait les bons trous dans les deux pièces. Elle dit si la vis tient et dans quel ordre tout se monte, puis elle te le montre à l'écran. À la fin, tu as la liste à acheter et la notice.

Tout peut se faire à la main, sur le PC et sur le téléphone. L'assistant propose, il ne bloque jamais.

## Trois façons de tenir une vis dans le plastique

| Façon | Quand la prendre | Exemple pour une vis de 3 |
|---|---|---|
| Vis directe dans le plastique | Tu démontes rarement | Trou 2,4, plot de 6, au moins 6 mm de prise |
| Écrou caché dans un logement | Tu veux du solide sans outil spécial | Logement 5,65 entre les plats |
| Insert posé à chaud | Tu démontes souvent | Trou 4,0, plot de 7,2 |

L'app calcule une valeur basse et une valeur haute. Une vis de 3 avec sa rondelle et 6 mm de prise lâche entre 439 et 926 newtons, soit environ 45 à 94 kg.

| Tu demandes | Réponse |
|---|---|
| 400 newtons | pas vérifié, tant que la taille exacte de la rondelle n'est pas confirmée. Ensuite, bon |
| 700 newtons | ça dépend |
| 1000 newtons | refusé |

Ici, c'est le plot qui casse en premier, pas le filet. Sans rondelle, la tête peut déjà s'enfoncer à 240 newtons. L'app te propose alors d'en mettre une.

C'est calculé, pas mesuré. Ça vaut pour du PLA plein, à température normale, avec un effort court.

## Des réponses séparées

| Question | Réponses |
|---|---|
| Est-ce que ça se monte ? | bon, refusé, ça dépend, pas vérifié |
| Est-ce pénible ? | facile, ou pénible avec la raison |
| Qu'est-ce qui tombe si je le retourne ? | le nom des pièces |

« Refusé » demande une preuve : la pièce est enfermée, ou une valeur que tu as demandée n'est pas tenue. Si l'app ne trouve pas de chemin, elle dit « pas vérifié », parce qu'un chemin peut exister.

Pour le serre-joint, l'app dit d'abord d'ouvrir le mors de 30 mm. La vis se met alors en 9 tours. Mors fermé, il en faudrait 39 et le patin ne rentrerait plus. Elle prévient aussi que le patin tombe si tu retournes le serre-joint ouvert.

## Les faux « bon » qui disparaissent

| Aujourd'hui, l'app peut dire bon | Demain |
|---|---|
| Un couvercle sans aucun jeu | Refusé si tu as demandé un jeu, sinon pas vérifié |
| Une pièce coincée, rangée dans le groupe qui la bloque | Refusé, avec la pièce qui bloque |
| Une vis qui tient à peine | Refusé, avec la longueur qu'il faut |
| Un plot ou un couvercle qui casse avant le filet | La tenue prend toujours le point le plus faible |
| Une vis oubliée dans l'ordre | La vis devient une étape |
| Un fichier STL sauté | Vérifié, ou nommé dans « pas vérifié » |
| Une tête M6 moletée dans un trou de 10,10 | Refusé : elle peut faire 10,22 |

## Les mouvements

L'app saura vérifier :

- un mouvement droit, dans tous les sens, même en biais ;
- deux mouvements à la suite, comme l'écrou du serre-joint qui monte puis part sur le côté ;
- une pièce qu'on tourne, et une vis qu'on visse ;
- un sous-ensemble monté à part, puis posé d'un bloc ;
- le cran du couvercle, qui plie sans casser ;
- la place pour la clé, le tournevis et la main.

Au-delà de deux mouvements, tu traces le chemin toi-même et l'app le vérifie.

## Dans quel ordre on le construit

1. La liste des vraies pièces, les trous et la tenue des vis.
2. La liste à acheter.
3. L'ordre de montage, avec les preuves.
4. La lecture pas à pas et la notice.
5. Le serre-joint, monté seulement avec sa notice.
6. Plus tard, un bras de robot à l'écran. L'app dira quelles étapes il peut faire.

## Ce qu'on ne sait pas

- **L'usure** d'un filet dans le plastique ou d'un cran, après beaucoup d'ouvertures.
- **Un effort qui reste des mois.** Le plastique se déforme lentement. Je n'ai pas trouvé de valeur fiable.
- **La tenue exacte à 20 % de remplissage.** L'app compte seulement les parois pleines, donc sa valeur basse est prudente.
- **La tenue d'un insert dans ton PLA.** Les essais publiés portent sur un PLA proche. L'app donne une fourchette.
- **L'effort de tes doigts.** Les chiffres viennent de 24 étudiants. L'app avertit, elle n'interdit pas.
- **La vitesse du calcul.** Elle sera mesurée au début, sur le PC et sur le téléphone.

## Si c'est trop long

Le minimum utile est la liste des vraies pièces, la tenue des vis, la liste à acheter, et un ordre que tu écris toi-même et que l'app vérifie étape par étape. La recherche automatique de deux mouvements peut attendre.

## Ce que tu as à décider

Rien maintenant. Les petits choix de goût sont notés pour le prochain grand arrêt, chacun avec une réponse conseillée.