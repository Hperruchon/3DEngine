# Les deux outils de simulation à l’écran

Tu as essayé la maquette et tu l’as acceptée le 24 décembre. Rien n’est encore programmé dans l’app. L’agent a fait les choix de cette page, et tu peux revenir dessus. Tu as choisi où lire la réponse : près de la pièce.

**Où tu lis la réponse.** Elle s'ouvre près de la pièce en cause, reliée par un trait fin. Elle ne cache jamais cette pièce. Tu peux la déplacer, la ranger à droite ou en bas, ou la réduire à une ligne. Chaque appareil se souvient de ton choix.

**Ce qu'elle montre, toujours dans le même ordre :** le mot, la phrase, une courbe ou quelques lignes, ce qui n'est pas compté, puis les boutons Voir et Corriger.

**Le bilan.** Sous le nom de l'objet, un seul mot donne le plus mauvais résultat. Touche-le pour voir tous les contrôles.

**Les couleurs.** Cyan : ce que tu tiens, ce que tu demandes. Orange : ce que l'assistant propose. Vert et rouge : seulement pour « bon » et « refusé ». Un signe accompagne toujours la couleur.

**Un appui long** ouvre toujours l'anneau des outils. Il ne cache plus la pièce, comme dans l'app d'aujourd'hui. « Cacher » est dans l'anneau.

## L’outil simple : Animer

1. Touche une liaison, puis choisis **Moteur** ou **Ressort**. Le poids agit tout seul.
2. Tire la pièce là où elle doit aller. L’ordre s’ajoute à la liste, et **Annuler** l’enlève. Tu peux aussi l’écrire, ou le demander à l’assistant : c’est la même liste.
3. Appuie sur **Jouer**. La pièce pleine montre le mouvement calculé. La pièce transparente montre la place demandée.
4. Lis une phrase et une courbe.

Si le moteur n’est pas encore choisi, l’app joue le mouvement demandé. Elle calcule le moteur qu’il faut, et elle écrit « pas vérifié ».

Exemple : « Refusé. À 0,5 s, le chariot est vers 88 mm au lieu de 140 mm. Le moteur ne tourne pas assez vite. »

*Calcul à la main, sans la masse : départ à 40 mm, vis de 8 mm par tour, moteur à 750 tours par minute, donc 100 mm par seconde au plus. L’ordre demande 100 mm en 0,5 s, avec un départ et un arrêt doux.*

**Voir** montre l’endroit et l’instant. **Corriger** propose des solutions, seulement si tu le demandes.

## L’outil complet : Programmer

Le bouton **Ordres** ouvre une colonne nommée Programmer. La liste d’ordres est en haut. Dessous, quatre lignes repliées : Scène, Capteurs, Conditions, Essais. La réponse reste près de la pièce.

| Ligne | Ce que tu y fais |
|---|---|
| Ordres | « Quand la butée est touchée, le chariot s’arrête » |
| Scène | Ajouter un sol, un obstacle, une charge |
| Capteurs | Toucher un point pour le mesurer |
| Conditions | Poids, frottement, batterie, retard accepté |
| Essais | Garder, refaire, comparer deux essais |

Quand tu fermes Programmer, une ligne rappelle ce qui agit encore : « Actifs : sol, 1 condition ».

## Ce que l’app écrit

| Situation | Texte |
|---|---|
| Vide | Rien ne bouge encore. Touche une liaison pour ajouter un moteur. |
| En cours | Calcul : 0,8 s sur 2 s. **Arrêter** |
| Bon | La pièce arrive à l’heure, et la marge qui reste au moteur |
| Refusé | L’endroit, l’instant et la cause |
| Ça dépend | La donnée qui manque |
| Pas vérifié | Ce qui n’est pas compté, par exemple le sol |
| Périmé | Tu as changé la vis. **Jouer** refait le calcul. |

- « Bon » apparaît seulement pour un calcul qui a réussi ses cas simples.
- Un calcul qui s’arrête donne « pas vérifié », jamais « bon ».
- Si le moteur est à fond et que la pièce n’arrive pas, c’est « refusé ». L’écart doit être plus grand que l’erreur du calcul.
- Si la pièce arrive un peu en retard, l’app donne l’écart. Elle écrit « ça dépend » tant que tu n’as pas donné le retard accepté.
- Avec plusieurs moteurs, comme sur le robot à pattes, le plus mauvais résultat passe devant.

## PC et téléphone

Les mêmes mots, dans le même ordre. Sur le téléphone tenu droit, la réponse se place près de la pièce ou en bas. Couché, elle peut aussi se ranger à droite. Sur un très petit écran, elle commence en bas, sur une ligne.

## Ce que je reprends des autres logiciels

J’ai lu des pages d’aide, des articles et des forums. Je n’ai essayé aucun de ces logiciels.

| Ce que j’ai lu | Ce que je choisis |
|---|---|
| SolidWorks : après un changement, [il faut recalculer soi-même avant de rejouer](https://help.solidworks.com/2021/English/SolidWorks/motionstudies/r_motionmanager_tools.htm) | Un seul bouton, **Jouer**, qui recalcule si besoin |
| SolidWorks : [un message d’erreur](https://3dswym.3dexperience.3ds.com/question/solidworks-user-forum/i-have-a-big-problem-with-motion-sos_476-u7h4QpWdMeHr2LmGhg) donne l’instant et des causes possibles, mais pas la pièce | La pièce, l’instant et la cause, en mots simples |
| Fusion : [une icône dans la liste](https://help.autodesk.com/cloudhelp/ENU/Fusion-Simulate/files/GUID-417AB8B2-0920-433F-B72A-FA5198727700.htm) signale un résultat qui n’est plus à jour | « Périmé », écrit sur le résultat lui-même |
| Altair Inspire : [un petit cadre pour le moteur, puis la vitesse demandée et la vitesse obtenue](https://help.altair.com/inspire/en_us/topics/inspire/tutorials/tut_joints_motors_plotting_c.htm) sur une courbe | La même idée, avec la position d’abord |
| Webots : sans [un ordre précis avant d’enregistrer](https://raw.githubusercontent.com/cyberbotics/webots/master/docs/guide/tutorial-1-your-first-simulation-in-webots.md), les positions se décalent | La position de départ reste dans le projet. Jouer ne la change jamais. |
| Isaac Sim : dans plusieurs essais, [le verdict en haut, puis une ligne par liaison](https://docs.isaacsim.omniverse.nvidia.com/6.3.0/robot_setup/ext_isaacsim_robot_setup_gain_tuner.html) | La phrase, puis la liaison, puis la courbe |

À vérifier : comment Siemens montre une erreur ou compare deux essais. Je n’ai pas trouvé non plus de bon exemple sur téléphone.

## Tes essais

Les trois premiers essais étaient dans la tâche 4 de la maquette, que tu as acceptée. Les deux autres se font à tes grands arrêts, et un agent les fait avant toi.

| Outil | Essai | Réussi si |
|---|---|---|
| Programmer | Ajouter un sol et 3 kg, puis comparer | Tu dis ce qui a changé |
| Programmer | Arrêter le chariot avec un capteur | Tu sais que la règle reste active |

Si l’app écrit « bon » à tort une seule fois, l’écran est à refaire.
