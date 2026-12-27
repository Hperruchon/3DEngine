# Arrêt « machines 1 »

26 décembre 2026. Cette page montre deux machines à moteur, un chariot et un bras, et comment les essayer.

**Le résultat : aucun défaut n'est « bon », et chaque bonne machine est acceptée.** Il reste ton essai, sur le PC et sur ton téléphone.
Téléphone : pas essayé.

## Ce que tu peux essayer

**Pourquoi le chariot est-il en retard ?**, sur le PC. Trouve la réponse seul, sans lire la suite de la page.

1. Fais une copie du fichier `docs/fr/exemples/chariot-en-retard.3de`. L'app enregistre tes changements dans le fichier ouvert.
2. Dans l'app, appuie sur « Ouvrir un fichier » et choisis ta copie.
3. Va dans « Animer », puis appuie sur « Jouer ».
4. Attends la phrase. La carte montre l'avance du calcul, et « Arrêter » l'arrête.
5. Lis la carte, puis appuie sur « Voir ».
6. Appuie sur « Corriger », choisis une proposition et appuie sur « Appliquer ».
7. Joue encore. La carte doit dire « Bon ».

**Sur le téléphone**, les étapes sont les mêmes. Je ne les ai pas essayées sur ton téléphone.

**Une articulation de ton projet.** Je n'ai ni cherché ni ouvert tes fichiers. Travaille aussi sur une copie.

1. Ouvre ta copie. Garde une seule articulation qui bouge : un pivot ou une glissière, avec ses deux butées.
2. Donne une matière ou un poids à chaque pièce qui bouge. Pour un poids pesé, demande à l'agent.
3. Dans « Assembler », choisis l'articulation, puis « Choisir un moteur », ou « Taper ses valeurs » avec la fiche du vendeur.
4. Dans « Animer », ajoute un mouvement court, d'une demi-seconde, puis appuie sur « Jouer ».
5. Lis la carte. Avec un moteur tapé, attends-toi à « Pas vérifié » : la fenêtre ne demande pas encore toutes les valeurs utiles.
6. Note ce que la carte demande et ce que tu ne comprends pas.

## Le score

J'ai écrit deux listes de cas. J'ai calculé les réponses justes à part, avant de lancer l'app.

| | Première liste | Deuxième liste |
|---|---|---|
| Cas | 10 | 18 |
| Défauts dits « bon » | 0 | 0 |
| Bonnes machines acceptées | toutes | toutes |
| Réponses justes au premier essai | 7 sur 10 | 9 sur 17 |
| Réponses justes après mes corrections | 10 sur 10 | 18 sur 18 |

Les défauts : un moteur lent, un moteur faible, un ordre trop rapide, un choc sur le chemin, une charge trop lourde, une valeur
qui manque et un ordre qui dépasse la butée.

**J'ai changé neuf réponses attendues après le premier essai.** L'app n'a pas changé.

- Quatre nombres : l'app donne la part du moteur moyen de la fiche. J'avais calculé celle du moteur le plus faible.
- Trois phrases : l'app dit autrement que le poids d'une pièce manque.
- Deux mots : pour un ordre qui dépasse la butée, j'attendais « pas vérifié ». L'app dit « refusé », ce qui est plus sévère.

Le bras de la deuxième liste avait les mêmes nombres que le premier. J'ai donc ajouté un bras différent, le dix-huitième cas. J'ai écrit
sa réponse avant de le lancer, et elle était juste.

## Ce que l'app ne sait pas

- Elle affiche la part du moteur moyen. Un moteur plus faible de la même série travaille plus : 48 % au lieu de 29 % dans un cas.
- Le choc contre une butée n'est pas essayé ici : l'app refuse l'ordre avant de le calculer.
- La fiche du servo STS3215 ne donne pas tout. Seule, elle donne « pas vérifié ». Pour le bras, j'ai ajouté des valeurs inventées.
- Quand le moteur est en retard, la carte ne vérifie pas encore si les pièces se touchent.
- Le calcul est lent : environ 9 secondes sur le PC pour une demi-seconde de mouvement. Le temps sur ton téléphone est inconnu.
- Elle ne compte pas la chaleur, l'usure, la flexion, les fils, l'air ni le réglage du moteur.

## Les images

Attention, elles donnent la réponse.

| | PC | Téléphone |
|---|---|---|
| Le retard | ![Le chariot en retard, sur PC](images/machine-1-retard-pc.png) | ![Le chariot en retard, taille du téléphone](images/machine-1-retard-tel.png) |
| Les propositions | ![Les propositions, sur PC](images/machine-1-corriger-pc.png) | ![Les propositions, taille du téléphone](images/machine-1-corriger-tel.png) |

Les images « téléphone » sont faites sur le PC, dans une fenêtre de la taille du téléphone. En orange : la vraie place du chariot.

## Les choix faits sans toi

Cet arrêt ne change aucun calcul. Les choix déjà faits pour les machines sont dans [les choix](choix-faits-sans-toi.md), lignes S3.
L'exemple a deux moteurs inventés, et leurs noms le disent.

## Ce qui est nouveau dans les projets enregistrés

Rien de nouveau avec cet arrêt.

## Ce qui n'est pas vérifié

- Pas essayé sur le téléphone. Android : pas encore vérifié.
- Aucune machine réelle n'a été mesurée.
- L'articulation de ton projet n'a pas été essayée.

## Mes questions

1. As-tu trouvé seul pourquoi le chariot est en retard ? Quelle phrase t'a aidé ?
2. Combien de temps le calcul prend-il sur ton téléphone ? Est-ce trop long ?
3. Quelle réponse as-tu eue pour ton articulation ?
4. La carte doit-elle aussi montrer la part du moteur le plus faible ?
5. Veux-tu pouvoir taper dans la fenêtre toutes les valeurs d'un moteur ?
