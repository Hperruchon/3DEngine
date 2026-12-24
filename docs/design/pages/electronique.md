# Électronique dans l'app, première partie

## Ce que tu pourras faire

Tu poses une batterie, une carte, des moteurs et des capteurs dans ton objet. Tu les relies en touchant deux broches. L'app dit si le courant suffit, si les fils passent, et dans quel ordre brancher.

Les cartes sont achetées toutes faites. Notre propre carte viendra après, avec les mêmes données.

| Étape | Ce que tu obtiens |
|---|---|
| 1 | Une batterie, deux fils, un moteur : la tension qui arrive vraiment |
| 2 | Toute la machine dans une liste, et son point le plus faible |
| 3 | Les composants dans la boîte, avec la prise en face de son trou |
| 4 | Un fil dessiné, sa longueur à couper, et la notice de câblage |
| 5 | Des capteurs avec un nom, utilisés par les ordres |
| 6 | Un fil qui traverse une articulation |
| 7 | Le courant pendant le mouvement, puis un grand arrêt avec toi |

## Un exemple calculé

Quatre servos STS3215 lèvent chacun 200 g au bout d'un bras de 150 mm, sur un quart de tour. La batterie donne 6 V. Les pièces sont les mêmes dans les deux colonnes. Seul le branchement change.

| Situation | Un fil par moteur | Moteurs branchés à la suite |
|---|---|---|
| Geste en 1 s | il reste 1,0 V | il reste 0,7 V |
| Geste en 0,8 s | il reste 0,17 V | il manque 0,15 V au dernier moteur |
| Geste en 1 s, batterie presque vide | il manque 0,3 V | il manque 0,6 V |
| Les 4 moteurs bloqués, batterie pleine : courant dans la première prise, faite pour 3 A | 2,0 A | 7,8 A |

C'est calculé, pas mesuré. J'ai supposé la résistance de la batterie et des prises.

Sur cette machine, l'app dira au mieux « ça dépend ». La fiche du servo donne sa force à 7,4 V, mais pas à 6 V.

Une deuxième machine sert donc d'exemple. Elle a quatre petits servos XL330 et un bloc de 5 V. Leur fiche donne trois tensions, et l'app peut trancher :

| Durée du geste | Réponse |
|---|---|
| 0,5 s | bon |
| 0,25 s | ça dépend du servo reçu |
| 0,2 s | refusé |

## Un piège trouvé

Une batterie lithium vendue pour 7,4 V donne 8,4 V quand elle est pleine. La fiche du servo permet 7,4 V au plus. L'app compte donc toujours la batterie pleine, et refuse ce couple.

## Ce que l'app refuse

- **Plus de 30 V.** C'est la première classe des sources à puissance limitée, dans les normes des appareils électroniques. Elle contient les batteries courantes et le 24 V.
- **Le 230 V.** Tu prends un bloc tout fait et tu branches seulement sa sortie.
- **Une cellule lithium seule**, ou deux batteries reliées ensemble.
- **Une forte batterie sans fusible.** Même à basse tension, un court-circuit peut brûler un fil.
- **Un fusible trop gros** : le fil brûlerait avant lui.
- **Le plus et le moins inversés**, un fil de retour oublié, ou 5 V sur une broche trop fragile.

Tu peux quand même dessiner un mauvais branchement. L'app l'accepte, puis montre où est la faute et pourquoi.

## Quand un chiffre manque

L'app ne s'arrête pas. Elle calcule la limite. Par exemple : « Ça dépend. Bon si la batterie a moins de 0,57 ohm » ou « Bon si chaque fil fait moins de 3,7 m ».

## Sur PC et sur téléphone

L'outil s'appelle **Câbler**. Les mots et l'ordre sont les mêmes partout.

Tu touches un composant, puis Brancher, puis une broche. Tu fais pareil sur l'autre composant, puis tu touches Créer. Il n'y a rien à faire glisser.

La réponse s'ouvre près de la pièce. Tu peux la déplacer, ou la fixer à droite ou en bas. L'assistant peut proposer tout le câblage, mais rien ne l'attend.

## La notice de câblage

Chaque page montre un seul fil : sa couleur, son nom, les deux prises vues du côté du fil, et la longueur à couper. La batterie se branche toujours en dernier.

Avant la première mise en marche, une courte liste dit quoi mesurer et quelle valeur attendre.

## Ce que l'app ne sait pas

- **La durée de vie d'un fil qui bouge.** Elle écrit « inconnue ».
- **La chaleur exacte d'un fil.** Elle donne un bas et un haut. Pour un fil très fin à 3 A : entre 34 et 61 °C. Le PLA ramollit entre 54 et 57 °C, donc c'est « ça dépend ».
- **Le temps exact de la batterie.** Elle donne une durée courte et une durée longue.
- **La sécurité d'une batterie.** Elle ne dira jamais qu'une batterie est sûre.
- **Les parasites et les chutes de tension très courtes.** Ils ne sont pas calculés, et l'app l'écrit.

## Ce qui reste fragile

- Plusieurs valeurs des fiches viennent d'un résumé. Deux agents les reliront séparément dans les documents d'origine.
- Un deuxième agent a refait les calculs. Il a trouvé des réponses « bon » à tort : le moteur, les prises, le fusible et le fil qui bouge. Les règles et les exemples sont corrigés.
- Tracer un fil au doigt sur le téléphone n'est pas essayé. Si c'est trop difficile, tu choisiras les trous dans une liste.
- L'étape 7 attend le calcul des moteurs.

## Pour toi

Aucune question maintenant. Mes petits choix seront listés au grand arrêt.