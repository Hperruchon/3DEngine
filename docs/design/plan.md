# Nouvelle phase : but, charte et documentation

> Relu le 24 décembre 2026 par neuf lecteurs neufs. Quand cette page et `order.md` disent deux choses différentes, `order.md` gagne. La liste des corrections est dans `review-2026-12-24.md`.

Dec 22, 2026 · état examiné : `main` v0.621

Cette page dit ce que j’ai compris du but, ce que tu as répondu, ce qui manque encore et comment refaire l’interface. Tu as donné ton feu vert le 24 décembre 2026. Le code de l’app suit l’ordre de [`order.md`](order.md).

## Ce que j’ai compris

Voici le but de la phase en sept lignes. Tu l’as confirmé le 22 décembre.

1. **Une app de conception pour tout le monde**, qui fait bien les choses. On mélange les cotes exactes et la forme libre sur la même pièce.
2. **La réussite** est un objet que tu utilises vraiment, conçu en entier dans l’app.
3. **Le premier objet** est une boîte avec du style, qui pourrait plaire sur MakerWorld et qui se ferme sans vis. La version 1 a des arrondis et des nervures, la version 2 a la forme libre.
4. **Le métier d’abord.** Le jeu vient de la fonction, puis de la fabrication. La façon de travailler évite les erreurs, l’alerte n’est qu’un filet.
5. **Les outils** suivent une carte par famille, comparée aux grandes apps. Chaque outil est défini en entier, puis construit par morceaux.
6. **La boucle de travail.** Quand un outil manque, l’agent continue seul : il cherche pourquoi, définit l’outil entier, regarde les idées semblables ailleurs, le crée et réessaie. Il s’arrête seulement pour une dépense, une suppression de données, un changement de la charte ou un nouveau composant extérieur.
7. **La suite s’organise aussi dans cette phase :** moteurs, simulation, vis, CNC et grands objets.

**Je suppose aussi quatre choses :**

- « Automatiser l’assemblage » veut dire que l’app place les pièces, ajoute les vis et donne l’ordre de montage. Toi, tu montes à la main.
- Les matières de départ sont le PLA et le PETG. L’acier, le bois ou le béton auront la même place plus tard. J’ai lu « pfe » comme PETG.
- Le projet est fait de blocs : dessin, contrôles, simulation, fabrication. Demyr est la fenêtre qui les réunit, et un autre programme peut utiliser un seul bloc.
- Le code, les règles et les documents changent dans l’ordre du plan. Tu as donné ton accord le 24 décembre.

## Tes réponses du 22 décembre fixent le but

| Sujet | Ta réponse | Ce que ça change |
| --- | --- | --- |
| Ce que les autres reçoivent | Un fichier STL ou CAO, à ouvrir avec le programme de leur choix | L’app n’a pas besoin d’imprimer. L’installation chez d’autres vient après la première machine. La notice sert d’abord à ton montage |
| Qui place les vis | Les trois façons : toi à la main, l’agent, ou une proposition de l’app | L’agent aide, il n’interdit rien. Tu peux aussi dessiner et essayer des formes sans lui |
| La pire erreur | L’app dit « ça se monte », et c’est faux | Dans le doute, elle écrit « pas vérifié », jamais « bon » |

## Cinq objets d’essai : des boîtes et des outils

Tu as choisi des boîtes et des outils à imprimer. Je propose ces cinq objets, parce que chacun fait apparaître un manque différent. Aucun n’a besoin d’être imprimé : tout se vérifie à l’écran.

| Objet | Ce qu’il met à l’épreuve | Ce que l’app ne sait pas encore faire |
| --- | --- | --- |
| Boîte stylée à couvercle coulissant | fermer sans vis, avec le bon jeu | mesurer le jeu de deux pièces qui se touchent |
| Boîte à charnière pour embouts de tournevis | loger une pièce achetée, faire tourner un couvercle | décrire une pièce achetée et sa référence |
| Petit serre-joint | une vis qui pousse, une pièce qui coulisse | décrire une vis et un écrou achetés. Dire si ça tient l’effort attend les machines |
| Manche de tournevis à embouts | un logement serré, une forme pour la main | arrondir une arête. Un contour arrondi suffit pour commencer |
| Rail mural en deux parties | une pièce plus longue que le plateau d’essai | connaître la taille de l’imprimante |

Les manches, les serre-joints et les rangements reviennent dans [les listes d’outils à imprimer](https://www.3dsourced.com/guides/3d-printed-tools/). MakerWorld, le site de modèles de Bambu Lab, accepte déjà [une liste de pièces à acheter avec un modèle](https://blog.bambulab.com/from-vision-to-reality-creating-without-limits-with-makers-supply/).

## La fenêtre, le téléphone et la langue

Tu as répondu le 22 décembre. Le code a été lu pour savoir ce que chaque réponse demande.

| Sujet | Ta réponse | Aujourd’hui | Ce que ça demande |
| --- | --- | --- | --- |
| La fenêtre | Un gros travail d’interface | Elle sait surtout dessiner | Un chantier à part entière, avant le code : parcours, croquis, maquette, essais, corrections |
| Les supports | Tout faire sur tous les supports | PC et téléphone partagent la même fenêtre, mais l’agent ne marche pas sur le téléphone | Chaque écran est dessiné pour les deux, et chaque jalon est essayé sur les deux. Il faut aussi amener l’agent sur le téléphone |
| La langue | Français d’abord, puis anglais et d’autres, au choix | Les textes sont en anglais, écrits directement dans le code | Tous les textes sortent du code, dans un fichier par langue. Ajouter une langue ne demande alors plus de programmer |
| Bambu Studio | Chacun imprime avec le programme de son choix | L’app exporte en STL et en STEP | L’app vérifie la taille, les parois, les jeux et l’assemblage. L’autre programme garde l’orientation, les supports et le poids |

## Neuf choses à préparer

Les trois premières comptent le plus. Sans elles, tu ne pourras pas juger les prochains jalons.

| À préparer | Pourquoi | Qui |
| --- | --- | --- |
| Les bonnes réponses des objets d’essai | Le jeu, l’ordre et les défauts cachés s’écrivent avant le code, avec au moins deux défauts par objet. Sinon, on ne sait pas si l’app a raison. | un autre agent que celui qui programme |
| Un écran qui montre les contrôles | La fenêtre écrivait « all correct » dès qu’aucune pièce n’en traversait une autre, même si le couvercle n’avait pas de jeu. Depuis la v0.693, elle compte les jeux. | moi. Tu as accepté le dessin avec la maquette |
| Une version qui s’ouvre d’un double-clic | L’app se lance aujourd’hui par une commande de développeur. | moi |
| Une copie de tes projets | Un projet ne contient pas les modèles STL importés. Ils sont à part, dans le dossier de données de l’app. | toi |
| Tes outils et ton stock | Pied à coulisse, vis, inserts, filaments : l’app ne doit pas proposer ce que tu n’as pas. Plus tard, pas dans ce plan. | toi, si tu veux, avec quelques photos |
| De vrais projets dans les tests | Si une nouvelle version refuse une seule étape d’un ancien dessin, tout le fichier reste fermé, et aucun vrai projet n’est testé. | moi, tu dis lesquels peuvent être publics |
| La liste de ce qu’on ne fait pas | Fait le 23 décembre : [la page des limites](../limits.md), en anglais. L’air attend, mais sa place est gardée. | fait |
| Le nom Demyr | Demyr remplace le nom 3DEngine en une seule fois, avec les documents et l’interface. Tu as dit oui le 24 décembre. Vérifier que le nom est libre : plus tard, pas dans ce plan. | moi |
| L’ordre du travail | Fait : le but, la charte, la maquette et le plan sont prêts. Le ménage des documents vient avec les premières tâches, puis le premier jalon. | fait |

## L’interface se refait en partant du but

Oui, un gros travail attend, et il faut partir du but final comme tu le dis. La base reste bonne. Il manque le chemin complet, de l’idée jusqu’à l’objet monté.

Aujourd’hui, la fenêtre sait dessiner. Dès qu’on assemble, vérifie ou fabrique, presque tout passe par l’agent :

| Étape | Dans la fenêtre | Par l’agent seulement | N’existe pas |
| --- | --- | --- | --- |
| Dessiner | formes simples, esquisse, coupe, cotes | trou en un geste, copie d’une pièce | arrondi, pièce creuse |
| Assembler | articulations, face contre face | vis, groupes, pièce à ne pas imprimer | insert à chaud |
| Vérifier | chevauchements, course d’une articulation | vis, passage du tournevis, ordre de montage, épaisseur, jeu | taille du plateau, porte-à-faux |
| Fabriquer | export STL et STEP, plans en PDF | un STL par pièce | liste des pièces, filament, notice |

En chiffres, relevés dans le code : la fenêtre utilise 45 des 69 commandes et 2 des 8 contrôles. C’est sans doute pour cela que tu ne trouves rien à juger.

La refonte de novembre a commencé par le style, sans parcours complet. Ensuite, des choses ont changé de place : les valeurs de la pièce choisie sont passées de droite à gauche, et le panneau de gauche a été redessiné, puis retiré.

La page des plans, elle, est partie de 19 questions et d’un essai. Elle a été faite en trois jours, et on ne l’a pas réorganisée depuis.

Pour toute la fenêtre, on commence donc aussi par des questions et un essai. On part d’un objet, et on descend jusqu’au code :

*Diagram: Du but jusqu’au code, tu valides trois fois (du but au code · 5 étapes, 3 validations)*

1\. Le but · Tu valides · Un objet réel qui se monte du premier coup · Exemple : un bac, un couvercle et quatre vis\
2\. Le parcours · Ce que tu fais, de l’idée jusqu’à l’objet monté · Exemple : dessiner, assembler, vérifier, fabriquer\
3\. Les informations · Ce que tu dois savoir et décider à chaque étape · Exemple : le jeu, la matière, les vis, l’ordre de montage\
4\. Les écrans · Tu valides · Une maquette cliquable du parcours entier, sans code · Exemple : tu fais la boîte dans la maquette, sur PC et téléphone\
5\. Les règles et les jalons · Tu valides · Ce que la charte doit permettre, puis l’ordre du code · Exemple : d’abord un contrôle du jeu fiable

**Pour mettre du sens, les mêmes cinq questions à chaque étape du parcours :**

1. Qu’est-ce que tu veux obtenir ?
2. Qu’est-ce que l’app sait déjà ?
3. Qu’est-ce que toi seul peux décider ?
4. Comment vois-tu que c’est bon, ou pas ?
5. Qu’est-ce qui sert à l’étape suivante ?

Une information qui ne répond à aucune de ces questions ne va pas sur l’écran.

**Cinq espaces dans la fenêtre : dessiner, assembler, animer, vérifier, fabriquer.** Tu les as essayés dans la maquette, et tu les as acceptés le 24 décembre. L’arbre des pièces, la sélection, le bouton Annuler et l’agent restent toujours à la même place.

**La maquette est passée avant le code.** Tu l’as essayée et tu l’as acceptée le 24 décembre. C’est le modèle de la nouvelle fenêtre. Si la maquette et [`screens.md`](screens.md) ne disent pas la même chose, `screens.md` gagne.

**Ce qui ne bouge plus est écrit avant le code.** Je propose les commandes, les fichiers, le pavé de nombres, les cotes sur les arêtes, les couleurs et les polices. Sans cette liste, la place des choses changerait encore.

**La boîte d’abord, le robot ensuite.** Le même parcours servira aux machines, avec une étape de plus pour le mouvement. Les deux écrans déjà dessinés pour les pièces réelles y trouveront leur place.

## Des skills existent, et je reprends leurs règles sans rien installer

Tu as raison, ces skills existent et ils sont très utilisés. J’ai lu leurs textes sur GitHub le 22 décembre.

| Skill | Ce que j’en reprends |
| --- | --- |
| [grill-me](https://github.com/mattpocock/skills/blob/main/skills/productivity/grilling/SKILL.md), le plus connu | Je cherche les faits moi-même. Tu ne réponds qu’aux décisions. |
| [interview-me](https://github.com/addyosmani/agent-skills/blob/main/skills/interview-me/SKILL.md) | Le but redit en six lignes, avec ce qui est hors de la phase. |
| [brainstorming](https://github.com/obra/superpowers/blob/main/skills/brainstorming/SKILL.md) | La question 3 : qu’est-ce qui rendrait le projet raté, même s’il fonctionne ? |
| [design-skills](https://github.com/cuellarfr/design-skills), déjà installé | L’ordre pour l’interface : les besoins, le parcours, puis les écrans. |

« Tout A » est rapide, mais ça ne prouve pas que j’ai compris. Les trois questions sur le but n’avaient donc pas de réponse conseillée. Pour les choix techniques, je garde les lettres et mon conseil.

Un agent qui ne connaît pas le projet a lu cette page et l’a redite avec ses mots. Il a retrouvé le but, et j’ai corrigé les phrases qu’il avait mal comprises.

# Plan de la phase

La préparation sans code est finie, et tu l’as validée. Dix jalons mènent à deux boîtes stylées, puis cinq autres aux machines. Chaque jalon est coupé en petites tâches, dans [`order.md`](order.md). Tu as donné ton feu vert le 24 décembre 2026, et le code avance dans cet ordre.

Trois mots reviennent partout. « L’app » est ton outil de dessin 3D. « La fenêtre » est ce que tu vois à l’écran. « L’agent » est Claude, qui commande l’app à ta demande, souvent avec des contrôles que la fenêtre ne montre pas encore.

Cette page remplace l’ancien plan de la boîte imprimée.

## Préparer, sans code

| Étape | Ce que tu reçois | Ce que tu fais |
| --- | --- | --- |
| 1. Le but | La page « But de la phase » | Fait le 22 décembre : tu as répondu aux trois questions |
| 2. La charte | Les règles du projet, en une page | Fait le 22 décembre : tu l’as validée |
| 3. Le parcours de la boîte | Une histoire courte, de l’idée à l’objet monté | Fait : la page « Le parcours de la boîte », et la maquette la suit |
| 4. La maquette cliquable | Le plus gros travail de la préparation, en plusieurs tours : croquis, maquette PC et téléphone, corrections. Elle montre les cinq espaces : dessiner, assembler, animer, vérifier, fabriquer. Et la liste de ce qui ne bougera plus | Fait le 24 décembre : tu l’as essayée et acceptée |
| 5. La règle du jeu | Un dessin : quelles faces peuvent se toucher, lesquelles gardent un jeu, et combien | Fait le 23 décembre : la règle est décidée, avec dix fonctions |
| 6. Les cinq objets d’essai | Une fiche par objet : cotes, bonnes réponses, défauts cachés. Un autre agent que celui qui programme les écrit | Les fiches sont écrites. Aucun objet n’a besoin d’être imprimé. Tout se vérifie à l’écran |
| 7. Les documents | Les pages qui manquent. L’ancien texte quitte le projet. Git le garde | Première étape faite et acceptée le 22 décembre. Tu as dit oui à la suite le 23 décembre. Elle vient avec les premières tâches du code |

Les étapes 2 et 7 changent les règles et les documents du projet, jamais tes dessins. Tu as dit oui aux deux.

**Il me faut une chose de toi :** les noms des anciens projets qui peuvent servir de test public. Les photos de tes outils et de ton stock attendent. Plus tard, pas dans ce plan.

## Construire, après ton feu vert

Chaque jalon ajoute une chose visible dans la fenêtre, avec un essai de cinq minutes, sur le PC et sur le téléphone. Un agent fait l’essai. À chaque grand arrêt, tu reçois une page avec une image par jalon.

Toi, tu essaies aux grands arrêts. Il y a trois grands arrêts pour les boîtes, après les jalons 5, 8 et 10, et quatre pour les machines. Tu viens quatre fois si tout va bien. Entre deux arrêts, le travail continue avec ce qui ne dépend pas de toi. Quand un outil manque, l’agent suit la boucle : pourquoi il manque, quel est l’outil entier, comment les autres font, puis il le crée et réessaie l’objet.

Les limites chiffrées de chaque jalon sont écrites avant son code. Un gros jalon se coupe en morceaux, un par séance de travail de l’agent.

**Cinq choses passent avant le jalon 1 :**

- de vrais anciens projets sont rouverts à chaque test, et ils donnent le même dessin ;
- chaque fichier note la version de l’app qui l’a écrit ;
- un agent neuf relit les contrôles d’impression avec une boîte et un couvercle, car seul leur auteur les a relus ;
- l’app s’ouvre d’un double-clic, pour que tu puisses l’essayer seul ;
- les textes sortent du code, dans un fichier par langue. Le français est la langue de départ, l’anglais suit, et un test refuse un texte écrit directement dans le code.

| Jalon | Ce que tu peux faire de nouveau | L’essai de cinq minutes | Aujourd’hui |
| --- | --- | --- | --- |
| 1. Un verdict juste | L’app mesure le jeu entre les faces qui doivent en garder un. Elle dit ce qu’elle a vérifié et ce qu’elle a sauté | Un couvercle avec le jeu voulu passe. Le même qui frotte est refusé | à corriger |
| 2. Tout dans la fenêtre | Les cinq espaces de la maquette, les contrôles, et les outils réservés à l’agent : fusion, trou, répétition | Une paroi trop fine et un jeu trop petit sont montrés sur la pièce | existe pour l’agent, sauf les espaces |
| 3. Arrondir et chanfreiner | Choisir une arête et lui donner un rayon | La boîte change de taille, et les arrondis suivent | n’existe pas |
| 4. Vider une pièce | Donner une épaisseur et choisir les faces ouvertes | Un bloc arrondi devient une boîte, avec la même paroi partout | à la main seulement |
| 5. Fermer sans vis | Choisir glissière, clip ou charnière. Le couvercle naît de la boîte, avec le jeu de sa fonction | Le couvercle s’ouvre et se ferme à l’écran, sans frotter | n’existe pas |
| 6. Nervures et motifs | Répéter une forme sur une face, et le miroir | Les nervures restent régulières quand la boîte grandit | en partie, pour l’agent |
| 7. Prêt à fabriquer | Choisir procédé et matière. Un fichier par pièce, et une image | Une pièce plus longue que le plateau est signalée | en partie, pour l’agent |
| 8. La boîte 1 | L’objet entier, conçu sans autre logiciel de dessin | Tu l’ouvres et la fermes à l’écran, et tu notes ce qui manque | pas encore dessinée |
| 9. Tirer sur la forme | Pousser et tirer une cage qui devient lisse, sans toucher aux zones exactes | Le côté se courbe, et la glissière ne bouge pas | n’existe pas |
| 10. La boîte 2 | La même boîte, avec une forme libre | Les deux boîtes côte à côte, à l’écran | pas encore dessinée |

### Ensuite, les machines

| Jalon | Ce que tu peux faire de nouveau | L’essai |
| --- | --- | --- |
| 11. Vis et catalogue | Choisir une vraie vis, un écrou ou un roulement. Liste d’achat et notice | Le serre-joint se monte avec la notice |
| 12. Matières et solidité | Donner une matière, un effort, et voir si ça tient | Le serre-joint dit quel effort il supporte |
| 13. Moteurs et ressorts | Poser un vrai moteur sur une liaison, avec ses défauts | Un bras levé trop lourd est refusé |
| 14. Scène et simulation | Sol, gravité, frottement et séquence. L’app calcule elle-même. Un programme libre vérifie nos tests, sur le PC | Un robot à six pattes marche avec de vrais moteurs, ou tombe, et on sait pourquoi |
| 15. Autres fabrications et grands objets | CNC, bois et découpe. Des projets avec beaucoup de pièces | Le même objet passe du PLA au bois, et seule la réponse de l’app change |

L’ordre des tâches est dans [`order.md`](order.md). Le calcul des jalons 12 à 14 avance en même temps que les boîtes. Après la boîte 2, tu peux changer l’ordre de ce qui reste.

Le verdict juste passe en premier. Une fenêtre qui affiche un « bon » faux est pire qu’une fenêtre qui ne dit rien. Un agent neuf relit donc chaque contrôle qui change.

Une petite pièce de mesure existe à partir du jalon 7. Elle rend les réponses plus précises pour ta machine, et elle n’est jamais obligatoire.

### Les cinq objets d’essai prouvent que l’app a raison

À chaque arrêt, l’app passe sur tous les objets qu’elle sait déjà traiter. Tu reçois le score : défauts trouvés, et bons objets refusés à tort. L’arrêt est réussi seulement si tous les défauts sont trouvés et qu’aucun bon objet n’est refusé.

| Objet | Jalons qui le couvrent |
| --- | --- |
| Boîte stylée à couvercle coulissant | 1 à 10 |
| Boîte à charnière pour embouts | 1 à 7 |
| Manche de tournevis à embouts | 7, 9 |
| Rail mural en deux parties | 7, 11, 12 |
| Petit serre-joint | 11, 12 |

Aucun objet n’est imprimé d’office. Tu imprimes seulement si tu en as besoin.

### Si tu imprimes et que le montage rate, on sait quoi faire

Avant d’imprimer, l’app écrit sa prédiction : les trois cotes les plus risquées, leur marge et l’ordre de montage. Si une cote sort de sa marge, on regarde d’abord l’imprimante. Si les trois sont bonnes et que ça ne se monte pas, on regarde d’abord l’app.

La cause peut aussi rester inconnue, et on l’écrit. Dans tous les cas, « du premier coup » est manqué. Si la cause est trouvée, on corrige, on repasse les cinq objets, puis on réimprime seulement la pièce fautive. Si ce deuxième montage réussit, le bilan le dit : « premier coup manqué, deuxième réussi ». Tu décides alors si la phase est finie. S’il rate, ou si la cause reste inconnue, tu décides de la suite.

**Il y a trois grands arrêts pour les boîtes, après les jalons 5, 8 et 10, et quatre pour les machines.** Tu essaies alors ce que la page de l’arrêt propose. Ta liste de ce qui gêne passe devant la suite.

### Tes réponses sont dans le plan

- **Les fichiers.** Un STL ou un STEP suffit, chacun imprime avec le programme de son choix. Le 3MF peut attendre, et l’installation chez d’autres vient après la première machine.
- **L’agent aide, il n’interdit rien.** Ce que l’agent fait dans un jalon, tu peux aussi le faire à la main dans la fenêtre. Depuis le téléphone, tu parles d’abord à l’agent par l’app Claude et ton PC allumé. Ensuite, avec une clé, Claude peut se relier directement. ChatGPT et Gemini attendent.
- **La pire erreur est un « bon » faux.** Dans le doute, l’app écrit « pas vérifié ».

## Paramétrique et forme libre dans la même app

Tu veux les deux façons de modéliser dans la même app, sur la même pièce et dans les deux sens. Une pièce à imprimer, utile et belle, est un premier cas. Une coque de drone ou une forme du corps en seraient d’autres. Une pièce a donc deux couches :

- **la forme** : l’extérieur, que l’on tire et que l’on arrondit librement ;
- **les zones exactes** : trous, appuis, logements et jeux, qui gardent leurs cotes.

On commence par la couche que l’on veut. L’app applique toujours les zones exactes en dernier, donc tirer sur la forme ne déplace jamais un trou. Elle vérifie ensuite de nouveau les parois et les jeux.

| Palier | Ce que tu peux faire | L’essai |
| --- | --- | --- |
| A. Une forme venue d’ailleurs | Ouvrir un STL sculpté dans Blender, le couper et le percer aux cotes exactes | Une poignée sculptée reçoit un logement d’embout exact |
| B. Tirer sur la forme dans l’app | Pousser et tirer une cage simple, que l’app transforme en surface lisse | Le manche de tournevis entier, sans Blender |
| C. L’habillage | Texte et motifs en relief sur une face | Un couvercle de boîte avec un motif, et ses vis toujours en place |

Le pinceau de sculpture reste dans Blender. Ces paliers viennent juste après la première boîte stylée, avant les machines.

**Tu as dit oui le 22 décembre**, et la charte ouvre maintenant les formes libres. Une limite reste : dans un fichier STEP, la forme libre sortirait en petites facettes. Le STL n’a pas ce problème.

## Où mènent les machines

1. **Machines.** De vrais moteurs et ressorts, avec leurs défauts, posés sur une liaison. Notre app calcule. MuJoCo sert seulement à vérifier nos tests.
2. **Drones.** Les hélices, la batterie et les fils.
3. **Corps humain.** Un squelette et ses articulations, à partir des connaissances disponibles.

Le serre-joint fait le lien : une vis pousse, une pièce coulisse, et il faut savoir si ça tient. Les drones et le corps humain gardent leur place dans la fenêtre et dans la charte, sans date pour l’instant.

# Simulation

Nous écrivons notre propre simulation, dans l’app. Elle lit directement ton projet : formes, matières, moteurs et ordres. Il n’y a rien à exporter, et pas de licence à payer.

Cette page est le plan au 24 décembre 2026. Rien n’est encore codé. Le calcul avance en même temps que les boîtes. Si les deux ont besoin de la même chose, les boîtes passent d’abord.

## Ce que tu as décidé

1. Un outil simple au début, puis un outil plus complet pour programmer un système, par exemple un robot.
2. La simulation sert aussi à trouver les erreurs de conception et à corriger le modèle.
3. On va de la CAO vers l’électronique, puis vers le contrôle, avec les mêmes données dans l’app.
4. On peut simuler avant que la pièce soit finie. On ajoute ensuite les limites, les frottements, la traction et la torsion.
5. L’app vérifie qu’un assemblage se monte vraiment, à la main, et plus tard avec un bras robot.
6. Nous écrivons tout le calcul nous-mêmes, même le sol, les chocs et la FEM (le calcul d’une pièce qui plie). On s’inspire de ce qui existe.
7. Quand l’app trouve une erreur, elle montre où et pourquoi. Elle propose des corrections quand tu le demandes.
8. L’électronique couvre les composants, les fils, la batterie et le circuit imprimé. La première machine utilise des cartes toutes faites.
9. Des programmes libres peuvent vérifier nos calculs, seulement dans nos tests sur PC : MuJoCo, CalculiX et KiCad. Ils n’entrent jamais dans l’app.

## Les modules

| Module | La question |
| --- | --- |
| Contacts | Quelles pièces se touchent, et où ? Il existe déjà en partie |
| Montage | Peut-on l’assembler, et est-ce pénible ? Il existe déjà en partie |
| Mouvement | Le moteur est-il assez fort et assez rapide ? |
| Flexion | Une forme simple plie-t-elle trop ? |
| Électricité | La batterie et les fils suffisent-ils ? |
| Commande | Le programme réagit-il bien aux capteurs ? |
| Sol et chocs | La machine glisse-t-elle, tombe-t-elle ? |
| FEM | Où une pièce pleine est-elle la plus chargée ? |

Nous écrivons tous ces modules. Les deux outils, le simple et le complet, lisent la même liste d’ordres. Les résultats sont gardés à part de ton dessin, avec leur date. Si le dessin change, ils sont marqués « périmés ».

## L’échelle des cas : du plus simple au plus dur

Chaque calcul commence par des cas dont on connaît déjà la réponse. L’app dit « bon » seulement pour ce que son niveau a prouvé. Au-dessus, elle écrit « pas vérifié ».

| Niveau | Exemples de cas | Ce que l’app peut dire ensuite |
| --- | --- | --- |
| 1. À la main | Une chute, un ressort, un moteur seul, une vis qui monte une charge | « Trop lent, 54 mm de retard » |
| 1 bis. Une barre | Une barre tirée, une barre qui plie sous un poids | « Plie d’environ 3 mm », avec une fourchette |
| 2. Des pièces reliées | Un pendule, un bras à deux articulations, un bloc qui bascule | « Le moteur du bras est trop faible » |
| 3. Le sol | Un bloc posé, un bloc sur une pente, une boule qui roule | « Le pied tient » ou « glisse » |
| 4. Les chocs | Une balle qui rebondit, une roue à rayons qui descend une pente | « Sur sol plat, il marche », ou « ça dépend du frottement » |
| 5. La FEM | Une poutre, un arbre tordu, une plaque trouée | « Plie de a à b mm », puis la zone la plus chargée |
| 6. La machine entière | Une patte, puis le robot qui marche | « Mesuré », après un vrai essai |

Deux changements depuis mon message : la barre passe plus tôt, car elle sert déjà pour les boîtes. Et la bielle attend, car ses pièces forment une boucle fermée. Ce calcul n’est pas dans ce plan.

**Les règles de l’échelle**

- Un agent écrit les cas et leurs réponses. Un autre écrit le calcul, et il ne peut pas changer les cas.
- On met exprès des erreurs dans le calcul. Si nos tests en ratent une, le niveau n’est pas réussi.
- Tous les anciens cas repassent à chaque changement.
- Chaque niveau a aussi une machine complète, car des cas simples ne suffisent pas.
- Une valeur douteuse, comme un frottement, a un bas et un haut. Si la réponse change entre les deux, l’app écrit « ça dépend » et dit de quoi.
- « Bon » veut dire calculé et vérifié. « Mesuré » demande un vrai objet, et ce n’est jamais obligatoire.

**Ce que la FEM ne dira pas :** l’effort exact qui casse une pièce imprimée. Dans [une étude sur de l’ABS](https://par.nsf.gov/servlets/purl/10291825), deux pièces ont cassé 27 % et 34 % sous la valeur calculée. L’app ne dira rien non plus d’un mur trop mince pour son calcul.

## L’électronique, aussi par petits cas

| Étape | Ce que tu peux faire |
| --- | --- |
| 1. Une batterie, deux fils, un moteur | Voir la tension qui arrive vraiment au moteur |
| 2. Toute la machine | Relier batterie, carte et moteurs dans une seule liste, et voir le point le plus faible |
| 3. Les composants dans la boîte | Placer batterie et carte, et vérifier que la prise est en face de son trou |
| 4. Un fil fixe | Le dessiner, mesurer sa longueur, vérifier que son connecteur passe aussi |
| 5. Les capteurs | Donner un nom à chaque capteur. Les ordres utilisent ce nom |
| 6. Un fil qui bouge | Le faire passer par une articulation, et voir s’il est trop court ou trop tordu |
| 7. Le courant pendant le mouvement | Voir l’instant où la carte ne reçoit plus assez |
| 8. Notre circuit imprimé simple | Dessiner une carte à pistes larges. L’app connaît alors le vrai courant |
| 9. Une vraie carte | Sortir les fichiers pour l’usine, et suivre une liste pour le premier branchement |

L’app ne dira jamais qu’une batterie est sûre, ni combien de mouvements un fil supporte. Elle refuse la tension du secteur.

## Ce qu’on reprend, et ce qu’on veut faire mieux

| L’idée | D’où elle vient | Chez nous |
| --- | --- | --- |
| Commencer avec une forme simple, puis mettre la vraie pièce | [Siemens](https://www.siemens.com/en-gb/products/designcenter/nx-cad-software/machine-engineering/mechatronic-design/) et [Altair Inspire](https://help.altair.com/inspire/en_us/topics/inspire/motion/motion_inspire_c.htm) | Les liaisons et les moteurs restent en place quand la pièce change |
| Chercher de meilleures cotes à partir du mouvement | [PTC Creo](https://support.ptc.com/help/creo/creo_pma/r12/usascii/model_analysis/bemod/To_Perform_an_Optimization_Study.html) | L’app montre les cotes qui jouent, avant et après. Tu choisis |
| Le même programme pour la machine simulée et la vraie | [ros2_control](https://github.com/ros-controls/ros2_control), en robotique | Sans installer d’outils de robotique |
| Démonter à l’écran, puis inverser l’ordre | [AssembleX](https://github.com/IDEALLab/AssembleX), un travail de recherche | L’app dit aussi ce qu’elle n’a pas vérifié, comme la place de la main |
| Décrire une machine par ses articulations | [MuJoCo](https://roboti.us/lab/papers/TodorovIROS12.pdf) | Pareil, mais un trou reste un trou, et un bloc posé ne doit pas glisser tout seul |

On reprend les idées, pas le code.

## Les boucles qui font évoluer toute l’app

Une boucle, c’est : essayer, voir vite ce qui ne va pas, corriger, recommencer. Elles servent à toute l’app. Les voici dans ton ordre.

| Boucle | Quand | Ce qui change ensuite |
| --- | --- | --- |
| 1. Toi et l’app | Aux grands arrêts seulement | Ta liste de ce qui gêne passe devant la suite |
| 2. L’objet et l’outil | À chaque objet que l’on conçoit | Si un outil manque, l’agent cherche pourquoi, définit l’outil entier, le crée et réessaie |
| 3. Le calcul et la réalité | À chaque nouveau calcul, puis quand une mesure existe | Le calcul est corrigé. Sans vérification, l’app n’écrit jamais « bon ». Sans mesure, elle écrit « calculé, pas mesuré » |
| 4. L’agent et son code | À chaque changement | Les anciens projets et les objets d’essai repassent. L’agent corrige ce qui casse |

**Si un module est mal parti,** l’agent peut le jeter et le réécrire seul, à une condition : tes projets s’ouvrent toujours et donnent le même dessin. Il te le dit clairement au grand arrêt suivant. Il s’arrête quand même et te demande pour une dépense, une suppression de données, un changement de la charte ou un nouveau programme extérieur.

**« Mieux que l’existant »** se regarde dans cet ordre :

1. l’app se trompe moins, et elle dit ce qu’elle ne sait pas ;
2. la même tâche prend moins de temps et moins d’étapes ;
3. on peut tester plus tôt, avec une pièce pas finie ;
4. tout est au même endroit, sans licence chère.

## L’ordre proposé

Les boîtes ne bougent pas. Ce tableau détaille les machines. L’ordre complet est dans [`order.md`](order.md), et tu peux changer l’ordre de ce qui reste après la boîte 2.

| Étape | Ce que tu peux faire | Dans le plan |
| --- | --- | --- |
| 1. Un verdict juste | Ouvrir deux boîtes, une bonne et une sans jeu. L’app refuse la deuxième et montre où ça coince | Jalon 1 |
| 2. Le montage pas à pas | Voir chaque étape du montage, et la plus pénible | Jalons 5 et 11 |
| 3. Un axe et son moteur | Changer la charge ou la durée, et voir si le moteur suit | Jalon 13 |
| 4. Une barre qui plie | Donner une matière et un poids, et voir de combien elle plie | Jalon 12 |
| 5. Ta propre machine | Poser un moteur sur ta liaison, et corriger le modèle. **Premier grand arrêt** | Jalon 13 |
| 6. Une patte, puis le robot tenu en l’air | Voir quel moteur lâche en premier | Jalon 14 |
| 7. Électronique, puis contrôle | Écrire « arrête quand le capteur touche ». **Deuxième grand arrêt** | Nouveau |
| 8. Un vrai moteur | Comparer la vraie courbe et la courbe calculée. Plus tard, pas dans ce plan | Plus tard |
| 9. Le robot marche | Voir s’il glisse ou s’il tombe. **Troisième grand arrêt** | Jalon 14 |
| 10. La FEM d’une pièce pleine | Voir la zone la plus chargée, avec les efforts du mouvement | Jalon 12 |
| 11. Notre circuit imprimé | Dessiner une carte simple et sortir ses fichiers. Toi seul décides si tu la commandes. **Quatrième grand arrêt** | Nouveau |
| 12. Un bras aide à monter | Savoir quelles étapes le bras peut faire. Plus tard, pas dans ce plan | Plus tard |

Le robot qui marche arrive tard, car il a besoin du sol et de tous les moteurs ensemble. Ces quatre grands arrêts sont un choix de l’agent.

## Le montage : ce que l’app accepte à tort aujourd’hui

L’app sait déjà retirer les pièces une par une, en ligne droite. Mais elle peut encore répondre « bon » dans ces cas :

- un couvercle plat sans aucun jeu ;
- une pièce coincée, si elle est dans le même groupe que celle qui la bloque ;
- une vis qui tient à peine, ou qui manque dans l’ordre de montage ;
- une pièce importée en STL, que le contrôle des vis et du tournevis saute sans le dire.

Le premier cas est celui du jalon 1. Pour les autres, l’app doit au moins écrire « pas vérifié ». Un cran ou un clip est calculé avec des valeurs basses et hautes. L’usure n’est pas comptée, et l’app l’écrit.

Deux réponses resteront séparées : **est-ce possible**, et **est-ce pénible**. « Je n’ai pas trouvé de chemin » ne veut pas dire « impossible ».

## Ce que je ne sais pas encore

- **L’effort pour le sol, les chocs et la FEM.** Je n’ai pas de base pour donner une durée. À ton premier grand arrêt, je te donnerai l’effort réel des premiers niveaux.
- **La vitesse sur ton téléphone.** Elle n’est pas mesurée. On la mesure dès le niveau 1, avant de promettre les niveaux durs.
- **La réalité.** Dans [un test avec un vrai cube lancé](https://arxiv.org/pdf/2110.00541), trois programmes connus se trompent en moyenne de 13 à 25 % de la largeur du cube, même après réglage. Nous ne promettons pas mieux.


# La liste d’ordres

Tu écris ce que la machine doit faire, une ligne à la fois. L’outil simple et l’outil complet lisent la même liste. Tous les choix de cette page sont décidés par l’agent, et réversibles. Les nombres des lignes sont des exemples.

**Huit mots pour commencer**

| Mot | Exemple | La ligne est finie quand |
|---|---|---|
| va à | Chariot va à 140 mm en 0,5 s | la pièce est arrivée |
| avance de, tourne de | Chariot avance de 10 mm en 0,2 s | la pièce est arrivée |
| tourne à | Roue tourne à 60 tr/min | la vitesse est atteinte ; Roue continue jusqu’à « arrête » |
| arrête | Arrête Roue | Roue ne bouge plus ; elle tient sa place, sauf si tu choisis « relâche » |
| attends | Attends 1 s, ou : Attends Capteur, au plus 2 s | le temps est passé, ou le capteur touche |
| mets | Mets Lampe en marche | tout de suite |
| en même temps | les lignes du groupe partent ensemble | la dernière du groupe est finie |
| répète | Répète 3 fois | le dernier tour est fini |

L’outil simple propose les mouvements et « attends 1 s ». L’outil complet ajoute les capteurs, les sorties comme une lampe, et le temps maximum. L’outil simple sait quand même jouer une liste complète.

**Le même exemple, de trois façons**

À la main :

1. Tu tires Chariot de 40 à 140 mm. L’ombre transparente montre la place voulue.
2. Tu touches « Garder » et tu écris 0,5 s.
3. Tu ajoutes « Attendre », tu touches le capteur et tu écris 2 s au plus.
4. Tu touches « Retour au départ » et tu écris 0,5 s.

En texte :

```
Départ : Chariot à 40 mm
Chariot va à 140 mm en 0,5 s
Attends Capteur, au plus 2 s
Chariot va à 40 mm en 0,5 s
```

Pour un programme, la deuxième ligne devient :

```
{"do":"moveTo","axis":"a1","to":"140","unit":"mm","in":"0.5"}
```

« a1 » désigne Chariot, même si tu changes son nom. En anglais, tu lis « Chariot goes to 140 mm in 0.5 s ». L’ordre gardé est le même, seul l’affichage change.

**Une jambe qui fait trois pas**

```
Départ : Hanche à -5°, Genou à 30°
Répète 3 fois :
  En même temps :
    Hanche va à 35° en 0,4 s
    Genou va à 70° en 0,2 s, puis à 30° en 0,2 s
  Hanche va à -5° en 0,4 s
```

« Puis » enchaîne deux mouvements sur la même ligne. La jambe est tenue en l’air : c’est un essai de la liste, pas encore une marche.

**Ce que l’app répond**

| Cas | Réponse | Ce que tu vois |
|---|---|---|
| la pièce arrive à l’heure, avec un moteur connu et un calcul déjà prouvé | bon | le vrai mouvement sur le mouvement voulu |
| 160 mm demandés sur un rail de 150 mm | refusé | la butée en cause |
| moteur trop lent | refusé | le temps minimum, et la pièce en retard sur son ombre |
| capteur pas touché après 2 s d’attente | refusé | la liste s’arrête à cette ligne, Chariot tient sa place |
| deux ordres en même temps pour Chariot | refusé | les deux lignes, aucune n’est effacée |
| la réponse change avec une valeur mal connue, comme le frottement | ça dépend | la valeur qui décide |
| pas de moteur choisi, ou précision inconnue | pas vérifié | le mouvement voulu, et ce qui manque |
| un ordre, un moteur ou un poids a changé après le calcul | périmé | l’ancien résultat, marqué |

« Refusé » ne te bloque pas : tu peux lancer le mouvement quand même. L’app propose une correction seulement si tu la demandes.

**Des essais avec une réponse connue**

Avec un mouvement parfait, sans moteur :

- Chariot est à 90 mm après 0,25 s. Sa vitesse monte à 300 mm/s.
- Le capteur touche à 0,8 s et reste touché. La liste finit à 1,3 s.
- Le capteur touche trop tôt, de 0,2 à 0,3 s. L’attente commence à 0,5 s et le rate. La liste s’arrête à 2,5 s.
- Dix fois « avance de 10 mm » donne exactement 100 mm.
- Les trois pas de la jambe durent 2,4 s.
- La liste en français et la liste en anglais donnent le même ordre gardé.

Avec le moteur d’exemple de la maquette, qui n’est pas un vrai moteur :

- 8 mm par tour et 750 tours par minute donnent 100 mm/s au plus.
- Avancer de 100 mm prend donc plus de 1 s. L’ordre en 0,5 s est refusé.

**Règles précises, pour l’agent qui code**

- **Arrivée.** La pièce est arrivée quand la vraie pièce est à la place voulue et ne bouge plus. L’écart permis vient du moteur, du capteur ou de la fonction, jamais d’une valeur par défaut.
- **Précision inconnue, ou moteur qui ne renvoie pas sa position.** La ligne suivante part à l’heure prévue, et le résultat reste « pas vérifié ».
- **Retard.** La ligne suivante attend que la pièce arrive. Si plus rien ne peut bouger, l’app écrit « bloqué ici » et montre la ligne.
- **Deux ordres qui se contredisent.** Si tu lances quand même, la liste s’arrête à cet endroit.
- **Durée ou vitesse, jamais les deux.** Sans durée, l’app calcule le temps le plus court pour ce moteur. Sans moteur, elle joue le mouvement à une vitesse marquée « pour regarder ».
- **Forme du mouvement.** Un tiers pour accélérer, un tiers à vitesse fixe, un tiers pour freiner. Parmi les formes de ce type, [c’est celle qui chauffe le moins le moteur](https://www.machinedesign.com/archive/article/21814565/optimal-velocity-for-start-stop-systems).
- **Avance de.** L’app compte depuis la dernière place voulue. Les petits écarts ne s’ajoutent donc pas.
- **Tours.** 370° n’est pas 10°. L’app ne prend jamais le chemin le plus court toute seule.
- **Unités.** Si tu oublies l’unité, l’app prend celle de la liaison et l’écrit. « Hanche à 30 mm » est refusé.
- **Doute.** Si un nom désigne deux pièces, ou si un nombre se lit de deux façons, l’app demande. Une ligne pas comprise reste écrite et marquée.
- **Capteur.** Le moment où il touche vient de la géométrie ou des conditions d’essai, jamais de la liste.
- **Engrenages et courroies.** Ils restent dans l’outil Transmission. Ce ne sont pas des ordres.
- **Ce qui est gardé.** Des codes et des nombres décimaux exacts, sans mot français ni anglais. Les noms que tu donnes ne sont jamais traduits.

La maquette que tu as acceptée suit déjà trois de ces règles. Deux ordres qui se chevauchent restent écrits et sont refusés. Si deux noms sont proches, elle demande « Laquelle ? ». Elle vérifie aussi l’unité.

**Plus tard**

- À l’étape 7 du plan : « Chariot va vers 140 mm et s’arrête quand Capteur touche ».
- Ensuite : pousser avec une force, suivre un autre moteur, choisir avec « si », passer par un point sans s’arrêter. Sans ce dernier, une marche sera saccadée.
- Avec un vrai moteur : retrouver son zéro, et un bouton d’arrêt d’urgence toujours visible, en dehors de la liste.

**À changer dans les règles du projet avant le code**

- La charte permet notre propre calcul du mouvement depuis le 23 décembre. La tâche S1.1 adapte la décision ADR-0207 avant le code du calcul.
- Une règle interdit de garder un angle. Il faut une exception pour compter les tours.
- La liste est une nouvelle donnée enregistrée. Elle demande sa propre décision écrite.
- Le contrôle des collisions accepte 20 positions à la fois. C’est trop peu pour un mouvement entier.

**D’où viennent ces idées**

- Les ordres des moteurs s’inspirent de [PLCopen](https://plcopen.org/downloads), une spécification de l’industrie. On peut la lire gratuitement, mais elle est protégée : on reprend les idées, pas le texte.
- L’attente et les lignes ensemble viennent du [GRAFCET](https://fr.wikipedia.org/wiki/Grafcet). Sa [norme officielle](https://webstore.iec.ch/en/publication/3684) coûte 335 francs suisses. Je ne l’ai pas lue, et je propose de ne pas l’acheter maintenant.
- Le temps maximum d’une attente existe déjà dans [LinuxCNC](https://linuxcnc.org/docs/html/gcode/m-code.html), un programme libre pour machines.

**À vérifier**

- Comment décider qu’une pièce ne bouge plus. Le premier axe avec moteur le dira.
- Si le départ brusque de cette forme de mouvement fait vibrer une pièce imprimée légère.
- L’envoi de la liste vers un vrai moteur. Rien n’a été essayé.

Je n’ai pas de question pour toi sur ce sujet. Si un mot te gêne, dis-le.


# Moteurs, transmissions et ressorts

Chaque valeur d’une fiche dit d’où elle vient : **fiche**, **mesuré**, **supposé** ou **inconnu**. Une valeur supposée ne donne jamais « bon ». Au mieux : « ça dépend ».

## Exemple réel : servo STS3215, 7,4 V, rapport 1:345

| Valeur | Nombre | État |
|---|---|---|
| Couple bloqué | 1,91 N·m | [fiche](https://docs.waveshare.com/ST3215_Servo) |
| Couple nominal (usage normal) | 0,49 N·m | fiche, sans la durée permise |
| Vitesse à vide | 312,5 °/s | fiche |
| Protection contre un effort trop fort | au-dessus de 80 % du couple bloqué pendant 2 s | [fiche, réglable](https://docs.waveshare.com/Memory_Map_Explanation/ST_Servo_Memory_Map_Explanation) |
| Protection contre la chaleur | 70 °C | **pas vérifié** : les documents se contredisent |
| Jeu | 0,5° au plus | fiche |
| Erreur au bout, version 12 V | 0,57° à 0,87° | [mesuré par d’autres](https://robonine.com/testing-of-feetech-sts3215-servomotor-backlash-repeatability-and-torque/) |
| Frottement | environ 0,05 N·m | [estimé par d’autres à partir d’essais](https://github.com/Rhoban/bam) |
| Temps avant surchauffe | ? | inconnu |

**Ce que ça change, avec un bras de 150 mm sans compter le poids du bras**

- Le grand chiffre annoncé fait croire à 1,3 kg.
- Pour un effort de quelques secondes, la protection ne coupe pas jusqu’à 0,88 kg. Au-dessus de 1,13 kg, le servo se protège et ne garde que 20 % de sa force : la charge tombe. Entre les deux, ça dépend du servo. Si l’effort dure sans fin, c’est bon jusqu’à 0,29 kg et refusé au-dessus de 0,37 kg.
- Son couple nominal correspond à 333 g.

**Deux pièges trouvés**

- **La chaleur.** La fiche annonce une coupure à 70 °C. [Un autre document du même fabricant](https://www.mantech.co.za/datasheets/products/sts3215-200620a-1.pdf) parle seulement d’une alarme. Un essai sur la version 12 V est monté à 71 °C sans voir de coupure. L’app ne comptera donc pas sur cette protection.
- **Le jeu.** L’erreur mesurée de 0,87° mélange le jeu des engrenages et un réglage du servo qui ignore les petits ordres. Seule une mesure peut séparer les deux, et elle n’est jamais obligatoire.

## Ce qui manquait dans les fiches lues

Une seule fiche lue par sorte de pièce, donc ce n’est pas une règle générale.

| Pièce lue | Ce qui manque ou trompe | Ce que l’app dira |
|---|---|---|
| Servo de modélisme MG996R | couple nominal, jeu, chaleur | durée : pas vérifié |
| [Moteur et réducteur 37D](https://www.pololu.com/file/0J1706/pololu-37d-metal-gearmotors.pdf) | jeu absent ; à partir du rapport 70:1, le couple bloqué dépasse la limite conseillée du réducteur | la limite est la plus petite des deux |
| Moteur pas à pas 17HS19 | couple en mouvement | mouvement : pas vérifié |
| Moteur sans balais | la résistance se mesure entre deux fils chez un fabricant, entre un fil et le centre chez un autre : du simple au double pour un montage en étoile | elle demande laquelle |
| Écrou de vis de 8 mm | jeu en mm | précision : pas vérifié |
| [Ressort Lee](https://www.leespring.com/product/compression-spring-lc095n07m-music-wire) | durée de vie, température maximale ; raideur donnée à ±10 % | la force avec sa marge |
| Courroie, engrenage | aucune fiche lue | à vérifier |

L’app compare aussi la fiche avec elle-même. [Une fiche officielle](https://akizukidenshi.com/goodsaffix/ST-3215-C046%20SEPC.pdf) annonce 1:191 en titre et 1/147 dans son tableau. L’app montre les deux et ne choisit pas.

## Les cinq premiers cas

1. **Servo, bras de 150 mm sans poids.** 200 g : bon pour tenir ou pour un seul geste, à 264 °/s au mieux. En va-et-vient continu : ça dépend. 500 g : ça dépend de la durée. 1,2 kg : refusé, le servo se protège et lâche. 1,4 kg : refusé, il ne bouge pas.
2. **Effort court.** 1 N·m pendant 1 s, puis 0,2 N·m pendant 9 s, en boucle. Pour la chaleur, cela compte comme 0,369 N·m. La moyenne simple, 0,28, trompe. Verdict : ça dépend, car la vitesse de chauffe est inconnue.
3. **Vis, diamètre moyen 7 mm, 20 N, frottement 0,15.** Avance de 8 mm par tour : la charge redescend seule. Avance de 2 mm : elle tient. Avec un frottement de 0,09, elle redescend aussi. Si le frottement n’est pas mesuré : ça dépend.
4. **Ressort en acier.** Fil 1 mm, diamètre moyen 10 mm, 10 spires actives : raideur 1 N/mm. Écrasé de 10 mm : 10 N. Au-delà des spires qui se touchent : refusé.
5. **Jeu.** 0,5° donne 1,3 mm au bout d’un bras de 150 mm. 0,87° donne 2,3 mm.

## Choisi par l’agent, modifiable

- **Servo, courant continu et sans balais :** une droite entre la vitesse à vide et le couple bloqué. Raison : ces deux points étaient dans les fiches lues.
- **Trois zones d’effort :** jusqu’à 0,9 fois le couple nominal, « bon » pour l’effort seulement. Ensuite, « ça dépend ». Au-dessus du haut de la plus petite limite (blocage, réducteur ou protection), « refusé ». Si l’effort dure sans fin : refusé au-dessus de 1,1 fois le couple nominal.
- **Tension :** on lit la ligne de la fiche pour cette tension. En dehors des lignes, la valeur est « supposée ». Raison : une règle de trois se trompe de 27 % sur une des fiches.
- **Pas à pas :** sa courbe, avec sa tension et son pilote. Sans courbe : « pas vérifié ».
- **Vis et engrenages :** deux rendements, un quand le moteur pousse, un quand la charge pousse.
- **Ressorts :** la raideur de la fiche d’abord. La formule sert à la contrôler.
- **Fiches :** de petits fichiers texte à nous, avec la référence exacte, la date et le lien. Nous ne copions pas les documents des fabricants.

## Détail pour l’agent qui développe

**Chaque valeur porte** : nombre, unité, condition (tension, courant, pilote, air, température), type (typique, minimum, maximum), état et source. La fiche utilisée est copiée dans le projet avec sa version.

| Fiche | Champs |
|---|---|
| Moteur sur une droite | tension, vitesse et courant à vide, couple et courant bloqués, couple nominal, protections, limite de température ; en option : jeu, zone morte, frottement, inertie, chaleur |
| Moteur pas à pas | angle du pas, couple à l’arrêt, courant, résistance, inductance, inertie, points vitesse/couple avec tension, courant et pilote |
| Transmission | rapport ou avance par tour, deux rendements, frottement bas et haut, jeu, force et vitesse maximales |
| Ressort | raideur et tolérance, longueur libre, longueur spires jointives, charge maximale ; en option : fil, diamètre moyen, spires actives, matière |

**Formules**

- Moteur : vitesse = vitesse à vide × (1 − couple / couple bloqué).
- Effort qui change : racine de la moyenne des couples au carré, comparée au couple nominal. Valable seulement si le cycle est court devant le temps de chauffe.
- Vis à filet carré, sans frottement d’appui. Monter : F·d/2 × (l + π·μ·d) / (π·d − μ·l). Descendre : F·d/2 × (π·μ·d − l) / (π·d + μ·l). Elle tient si μ > l / (π·d). Filet trapézoïdal : à vérifier.
- Ressort de compression : G·d⁴ / (8·D³·n). Ressort de torsion : E·d⁴ / (64·D·n) par radian.
- Jeu : le moteur traverse tout le jeu avant que le bras bouge. Erreur au bout = angle × longueur du bras.

**Valeurs exactes des tests**

| Cas | Attendu |
|---|---|
| Servo, 200 g à 150 mm | 0,2942 N·m, 264,42 °/s, 90° en 0,3404 s sans le démarrage |
| Servo, limites à 150 mm | sans fin : 0,29 à 0,37 kg ; protection : 0,88 à 1,13 kg ; blocage : 1,3 kg |
| Effort en boucle | 0,36878 N·m |
| Vis, avance 8 mm | monter 38,04 N·mm, la charge pousse avec 14,19 N·mm |
| Vis, avance 2 mm | monter 17,10 N·mm, 4,08 N·mm pour descendre, limite de frottement 0,0909 |
| Ressort de compression, G = 80 000 MPa, 10 spires | 1 N/mm, 50 mJ à 10 mm |
| Ressort de torsion, fil 1, diamètre 10, 5 spires, E = 200 000 MPa | 62,5 N·mm par radian |
| Ressort Lee, spires jointives | 143,4 N calculés, 143,38 N sur la fiche |
| Engrenage 12/60 dents, 300 tr/min, 0,5 N·m | 60 tr/min et 2,5 N·m sans perte |

**Ordre du travail** : 1. format de fiche et contrôle de la fiche. 2. moteur et engrenage sur un axe. 3. vis, courroie et crémaillère. 4. ressorts. 5. chaleur et effort répété. 6. pas à pas avec sa courbe. 7. mesure d’un vrai servo : jeu, zone morte, vitesse et température. Ce point 7 vient plus tard, pas dans ce plan.

**Avant l’étape d’une pièce**, lire au moins une vraie fiche de cette sorte. Il en manque pour la courroie, l’engrenage, la courbe d’un pas à pas, et les ressorts de traction et de torsion.

## Ce qu’on ne promet pas

La droite ne décrit pas le démarrage, le réglage interne du servo, un moteur chaud ou une batterie faible. L’app l’écrit à côté du résultat.


# Matières

Chaque matière a une fiche. Chaque valeur montre son chiffre, son sens, sa source et son état. Une valeur absente reste absente : l’app n’en invente jamais une.

## Quatre choses séparées

| Quoi | Où | Exemple |
| --- | --- | --- |
| Matière | une fiche, copiée dans ton projet | PLA Basic |
| Fabrication | sur la pièce | sens des couches ou du bois, remplissage |
| Frottement | entre deux matières | PLA sur PLA |
| Aspect | sur la pièce | bleu, texture |

Changer la couleur ne change aucun calcul.

## Les valeurs utiles, dans l’ordre

| Question | Valeur |
| --- | --- |
| Combien ça pèse ? | densité si la pièce est pleine, sinon la pièce pesée |
| Ça glisse ? | frottement des deux matières |
| Ça plie ? | rigidité, selon le sens |
| Ça casse ? | résistance, selon le sens |
| Et s’il fait chaud ? | dilatation, température limite |

## Trois fiches d’exemple

1 MPa, c’est la force de 1 newton (environ 100 g) sur 1 mm².

| | PLA Basic imprimé plein | Bois de structure C24 | Aluminium 6082 T6, profilé ouvert, 5 mm au plus |
| --- | --- | --- | --- |
| Densité, kg/m³ | 1240, typique | 420, moyenne | 2710, typique |
| Rigidité, MPa | 2580 le long des couches, 2060 en travers, typique | 11 000 dans le fil, 370 en travers, moyenne | 70 000, typique |
| Traction avant rupture, MPa | 35 le long des couches, 31 en travers, typique | 14,5 dans le fil, 0,4 en travers, valeur basse de la classe | 290, minimum |
| Reste tordu à partir de, MPa | absent | absent | 250, minimum |
| 100 mm chauffés de 30 °C | absent | absent : l’humidité compte souvent plus | + 0,07 mm, calculé |
| Chaleur | ramollit vers 57 °C sous une petite charge | absent | absent |
| Source | fiche du fabricant, V3.0 | norme EN 338, lue dans deux copies, pas dans la norme | fiche du fabricant, 03/2023 |

## Ce que l’app répond

| Elle connaît | Elle dit |
| --- | --- |
| Un minimum fait pour ce produit, cette épaisseur et ce sens | **bon** ou **refusé**, avec la marge écrite à côté |
| Une valeur basse et une haute, et la réponse change entre les deux | **ça dépend** |
| Une valeur typique seulement | **ça dépend**, ou **refusé** si même la valeur haute ne suffit pas |
| Rien, ou une valeur mesurée dans d’autres conditions | **pas vérifié**, avec le nom de ce qui manque |
| Une fiche, un sens ou un réglage qui a changé | **périmé** |

Deux pièges évités :

- **Le bois.** Pour C24, la fiche dit 24 MPa en flexion. Mais environ 5 pièces sur 100 peuvent faire moins, et le bois tient moins bien une charge qui reste. Un guide de calcul descend à environ 11 MPa pour une charge permanente (coefficients français à vérifier). Une planche sans marquage n’a pas droit à la classe C24 : pas vérifié.
- **L’aluminium.** Le minimum change avec l’épaisseur et la forme. L’app demande donc les deux, et le nom exact du métal acheté.

## Les pièces imprimées

Le fabricant a testé des barres pleines, chauffées 8 heures à 55 °C. Ta pièce est différente.

Dans une étude, 25 % de remplissage donne 26 MPa au lieu de 60. Dans une autre, on reste entre 35 et 42 MPa, car les parois font l’essentiel du travail. L’app ne calcule donc pas la résistance à partir du remplissage. Si la pièce n’est pas pleine, l’app prend les valeurs mesurées à 25 % comme valeurs basses. Moins de 25 % : pas vérifié. Pièce de plus de 2,4 mm, remplissage pas connu : ça dépend au mieux.

Pour mesurer la rigidité : cinq petites barres par sens, avec ton filament et tes réglages. Pour savoir quand ça casse, il faut aller jusqu’à la casse. Ce n’est jamais obligatoire. La méthode est calculée, pas encore essayée.

## Les normes

Elles donnent les noms, les essais et les classes. Parmi celles regardées, aucune n’est une bibliothèque gratuite de valeurs. On recopie donc peu de valeurs, chacune avec sa source, et jamais le texte d’une norme.

## Premiers cas d’essai

- Un cube plein de 20 mm pèse 9,9 g en PLA et 21,7 g en aluminium. Sans matière : pas vérifié, et jamais 0 g.
- PLA sur PLA en pente, avec un frottement donné de 0,12 à 0,38 : à 5° ça tient, à 15° ça dépend, à 25° ça glisse. Ces chiffres viennent d’une seule étude.
- La même barre en bois, coupée en travers du fil : le calcul donne environ 30 fois plus de flexion. L’app doit montrer que le sens du bois est la cause.

## Pas encore su

- Une charge qui reste des mois sur du plastique, par exemple un clip qui reste plié : pas vérifié. Les bras du cran de la boîte 1 sont droits quand elle est fermée, donc cette limite ne les touche pas.
- Le frottement du PLA sur l’acier ou l’aluminium : pas trouvé.
- La dilatation exacte du PLA imprimé : pas trouvée.

## Décidé par l’agent, réversible

- Quatre fiches au départ : PLA Basic, bois C24, aluminium 6082, acier S235. Pas de grand catalogue.
- Une valeur typique ne donne jamais « bon ».
- La marge de sécurité est 1,2. Quand la solidité vient d’essais faits sur un autre objet que le tien, « bon » demande de tenir au moins 1,2 fois l’effort. C’est un choix : les essais viennent d’une seule imprimante, et la tienne peut être différente.
- Notre propre fiche, simple. Vers les autres logiciels, le but est de transmettre au moins le nom et la densité (à vérifier).
- Pas d’achat de la norme du bois (23,92 €) tant qu’aucun objet en bois n’est prévu.

## Sources lues

[PLA Basic](https://cdn.shopify.com/s/files/1/0584/7236/6216/files/Bambu_PLA_Basic_Technical_Data_Sheet_bf3411ce-be39-4db7-9669-1b4671d2196b.pdf?v=1734060943) · [bois C24 et charge permanente](https://www.universityofgalway.ie/media/timberengineeringresearchgroup/Design-of-timber-structures_Volume2_Rules-and-formulas-according-to-Eurocode-5.pdf) · [aluminium 6082](https://hydro.com/globalassets/08-about-hydro/hydro-worldwide/austria/nenzing/alloy-data-sheets/hydro-en-aw-6082.pdf) · [acier S235](https://www.ovako.com/media/205/s235.pdf) · [remplissage, étude 1](https://mdpi.com/1996-1944/18/14/3262) · [remplissage, étude 2](https://mdpi-res.com/d_attachment/polymers/polymers-18-03113/article_deploy/polymers-18-03113.pdf) · [frottement du PLA, résumé seulement](https://api.crossref.org/works/10.1177/1464420720978997) · [norme EN 338, page du catalogue](https://genorma.com/en/standards/en-338-2016)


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

Les trois premières plages viennent de la classe large H11/c11. Je les ai lues dans [une table ANSI](https://faculty.ksu.edu.sa/sites/default/files/2_-_n7h6_ansi_b4_2_fit.pdf) et dans [une table publique](https://en.wikipedia.org/wiki/Engineering_fit). Elles sont d’accord, sauf une case fausse dans la deuxième. Depuis, chaque nombre de ces trois plages a été comparé avec la norme elle-même.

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


# La carte des outils

**Le plus gros manque est la forme : arrondir, vider, suivre un chemin et sculpter.** L’app sait déjà bien esquisser, assembler, vérifier et faire des plans.

Chaque ligne est une famille d’outils, avec son rôle complet. On définit la famille entière, puis on construit d’abord ce que l’objet demande.

| Ordre | Ce que ça veut dire |
| --- | --- |
| Boîte 1 | La boîte stylée, avec arrondis, nervures et fermeture sans vis |
| Boîte 2 | La même, avec une forme libre par-dessus |
| Après les boîtes | Des outils de dessin en plus, qui viennent après la boîte 2 |
| Machines | Vis, moteurs, simulation, CNC et grands objets, organisés dans cette phase |

## Pourquoi ces outils manquent

- **L’ancienne charte refusait** les arrondis et les surfaces libres, pour sortir vite une première version.
- **L’app a grandi par cas** : l’étagère, puis le robot. Aucun des deux ne demandait une belle forme.
- **Une partie existe sans place dans la fenêtre.** Il faut alors la montrer, pas la refaire.

## 1. Créer une forme avec des cotes

| Famille | Rôle complet | Aujourd’hui | Il manque | Ordre |
| --- | --- | --- | --- | --- |
| Esquisser | Dessiner un contour et le tenir par des règles | Lignes, arcs, cercles et 14 règles | Rectangle et rainure en un geste, courbe libre, décalage, couper un trait, texte | Boîte 1 pour le rectangle, boîte 2 pour le texte, le reste après les boîtes |
| Donner du volume | Passer d’un contour à une pièce | Extrusion | Tourner autour d’un axe, suivre un chemin, relier deux contours, hélice | Après les boîtes. L’hélice : plus tard, pas dans ce plan |
| Finir les arêtes | Arrondir ou casser une arête, et garder ce choix si une cote change | Rien | Arrondi, chanfrein, rayon variable | Boîte 1. Le rayon variable : plus tard, pas dans ce plan |
| Vider et amincir | Donner une épaisseur régulière, avec des faces ouvertes | Possible à la main, en retirant un volume | Vider en un geste, épaissir, incliner les faces | Boîte 1 pour vider. Le reste : plus tard, pas dans ce plan |
| Répéter | Refaire une forme sans la redessiner | En ligne, en grille ou en cercle, par l’agent | La place dans la fenêtre, le miroir, le long d’une courbe | Boîte 1 |
| Combiner | Ajouter, retirer ou garder la partie commune | Les trois. Seul retirer est dans la fenêtre | Les deux autres dans la fenêtre | Boîte 1 |
| Percer | Faire le bon trou pour la bonne vis | Trou simple, par l’agent | Trou lamé, fraisé ou taraudé, choisi dans une norme | Machines |
| Régler par des noms | Changer une cote et tout suit | Cotes modifiables et calculs | Cotes nommées, partagées entre pièces, versions d’un même objet | Après les boîtes. Les versions d’un même objet : plus tard, pas dans ce plan |

## 2. Créer une forme libre

| Famille | Rôle complet | Aujourd’hui | Il manque | Ordre |
| --- | --- | --- | --- | --- |
| Tirer une cage | Pousser et tirer une forme simple qui devient lisse | Rien | Toute la famille | Boîte 2 |
| Habiller une face | Mettre un motif, un texte ou une image en relief | Rien | Nervures et motifs d’abord, puis texte et image | Boîte 1 pour les nervures |
| Déformer | Plier, tordre, effiler une pièce entière | Rien | Toute la famille | Boîte 2 |
| Sculpter au pinceau | Pousser, lisser, gonfler, pincer la matière | Rien | Toute la famille. Blender a des dizaines de pinceaux | Plus tard, pas dans ce plan |
| Reprendre un modèle | Couper, percer et réparer une forme venue d’ailleurs | Ouvrir un STL, sans pouvoir le couper | Couper, percer, réparer, alléger | Boîte 2 |
| Garder l’exact | Protéger les trous et les appuis quand on tire sur la forme | Rien | Les zones exactes, appliquées en dernier | Boîte 2 |

## 3. Assembler

| Famille | Rôle complet | Aujourd’hui | Il manque | Ordre |
| --- | --- | --- | --- | --- |
| Placer | Mettre une pièce à sa place, sans calcul | Face contre face, déplacer, tourner | Rien pour la boîte | – |
| Lier | Dire ce qui bouge et ce qui est bloqué | Fixe, pivot, glissière, plan | Rotule, pivot glissant, engrenage, courroie, vis | Machines |
| Ajuster | Choisir la fonction de deux faces : glisser, centrer, serrer | Rien | La règle du jeu, plus bas dans cette page | Boîte 1 |
| Fermer sans vis | Glissière, clip ou charnière, faits à partir de la boîte | Rien | Toute la famille | Boîte 1 |
| Visser et acheter | Choisir une vraie pièce dans un catalogue | Vis, par l’agent | Écrous, inserts, roulements, références, liste d’achat | Machines |

## 4. Vérifier

| Famille | Rôle complet | Aujourd’hui | Il manque | Ordre |
| --- | --- | --- | --- | --- |
| Mesurer | Lire une distance, un angle, un volume | Oui, en partie par l’agent | La place dans la fenêtre | Boîte 1 |
| Contrôler l’assemblage | Dire si ça entre, si ça bouge et si ça se monte | Collisions, course, ordre de montage | Le jeu voulu entre deux faces qui se touchent ailleurs | Boîte 1 |
| Contrôler la fabrication | Dire si le procédé choisi peut le faire | Paroi et jeu, pour l’impression | Plateau, porte-à-faux, puis CNC et bois | Boîte 1 pour l’impression |
| Contrôler la solidité | Dire si ça tient l’effort | Rien | Matières, efforts, calcul de résistance | Machines |

## 5. Matière, mouvement et simulation

| Famille | Rôle complet | Aujourd’hui | Il manque | Ordre |
| --- | --- | --- | --- | --- |
| Matière | Donner à chaque pièce son poids, sa rigidité et son aspect | Rien | Une bibliothèque de matières | Boîte 1 pour le PLA, puis les machines. La couleur après les boîtes |
| Moteurs et ressorts | Poser un vrai composant sur une liaison, avec ses défauts | Rien | Axe, zéro, sens, couple, vitesse, jeu, retard | Machines |
| Séquence | Dire qui bouge, quand et comment | Position d’une liaison, une par une | Ligne de temps, lecture, boucle | Machines |
| Scène | Mettre l’objet dans un monde | Rien | Sol, gravité, vent, frottement, obstacles, capteurs | Machines |
| Calcul | Obtenir un mouvement proche de la réalité | Export du robot, sans moteur | Notre propre calcul, que MuJoCo vérifie dans nos tests | Machines |

## 6. Fabriquer et partager

| Famille | Rôle complet | Aujourd’hui | Il manque | Ordre |
| --- | --- | --- | --- | --- |
| Imprimer | Donner un fichier prêt par pièce | Un STL par pièce, par l’agent | La place dans la fenêtre | Boîte 1 |
| Usiner et découper | Préparer la CNC, le laser et le bois | Contour en DXF | Outils, sens d’usinage, liste de débit | Machines |
| Documenter | Expliquer l’objet à quelqu’un d’autre | Plans cotés | Notice de montage, vue éclatée, image de présentation | Boîte 1 pour l’image |
| Échanger | Lire et écrire les fichiers des autres | Écrit STL, STEP, URDF. Ouvre STL | Ouvrir un STEP | Machines |

## Ce que la boîte demande en premier

1. Arrondir et chanfreiner.
2. Vider une pièce.
3. Fermer sans vis, avec le bon jeu.
4. Répéter des nervures sur une face.
5. Montrer dans la fenêtre ce que seul l’agent sait faire.

## Avec quoi j’ai comparé

Lus le 22 décembre 2026 : les outils de [FreeCAD](https://github.com/FreeCAD/FreeCAD/blob/main/src/Mod/PartDesign/Gui/Workbench.cpp) et de [Blender](https://github.com/blender/blender/blob/main/source/blender/makesdna/DNA_brush_enums.h) dans leur code public, les [liaisons d’Onshape](https://cad.onshape.com/help/Content/mate.htm) et la [référence de MuJoCo](https://mujoco.readthedocs.io/en/stable/XMLreference.html), lue en partie. SolidWorks et Fusion n’ont pas été vérifiés. Pour notre app, la source est le code de la version v0.621.

# Le parcours de la boîte

Tu veux une boîte stylée, qui se ferme sans vis et qui pourrait plaire sur MakerWorld. Ce parcours va de l’idée à l’objet dans la main, et chaque moment devient un écran de la maquette.

Les cotes sont des exemples : 100 × 60 × 30 mm de place à l’intérieur, et un couvercle qui coulisse.

## Les huit moments

| Moment | Ce que tu fais | Ce que l’app fait pour toi | Aujourd’hui dans la fenêtre |
| --- | --- | --- | --- |
| 1. L’idée | Tu donnes la place qu’il faut à l’intérieur, en la tapant ou en la disant à l’agent | Elle en déduit les cotes extérieures | Tu tapes des cotes extérieures |
| 2. La boîte | Tu pars d’un bloc ou d’une esquisse, et tu le vides | Elle garde la même épaisseur partout | Possible, en retirant un bloc plus petit |
| 3. La fermeture | Tu choisis : glissière, clip ou charnière | Elle crée le couvercle à partir de la boîte, avec le bon jeu. Si la boîte change, il suit | Tu dessines tout et tu calcules le jeu |
| 4. Le style | Tu arrondis les arêtes, tu poses des nervures ou un motif | Elle garde le style quand une cote change | Rien |
| 5. La fabrication | Tu choisis le procédé et la matière, quand tu veux | Elle dit si le procédé peut tenir le jeu et les parois | Rien |
| 6. La vérification | Tu regardes ce qui est bon, faux ou pas vérifié. Tu ouvres et fermes le couvercle | Elle montre le défaut sur la pièce, et propose une correction | Les pièces qui se traversent, et le mouvement d’une liaison |
| 7. Les fichiers | Tu récupères un STL par pièce et une belle image | Elle met la version dans le nom | Toutes les pièces dans un seul STL |
| 8. L’objet réel | Tu ouvres et tu fermes la boîte à l’écran, et tu notes ce qui manque | Chaque manque entre dans la boucle de travail | Rien |

L’ordre est libre. Tu peux commencer par le style, revenir à la taille, ou demander un moment entier à l’agent.

## La boîte 2, avec une forme libre

On repart de la boîte 1. Tu tires sur l’extérieur pour lui donner une courbe. L’intérieur, la glissière et le jeu ne bougent pas, et l’app vérifie de nouveau l’épaisseur des parois.

## Ce qui peut mal tourner

Je suppose ces inquiétudes, et tu me corriges.

| Ce qui t’inquiète | Comment le parcours l’évite |
| --- | --- |
| Le couvercle ne rentre pas, ou il flotte | Il est créé à partir de la boîte, avec la fonction « glisser » |
| Je change une cote, et le reste ne suit pas | Couvercle, arrondis et nervures suivent la boîte |
| Le style casse la solidité ou la fermeture | L’épaisseur et la glissière sont vérifiées après chaque changement |
| L’app dit « bon », mais elle n’a pas tout regardé | La liste « pas vérifié » est aussi visible que les erreurs |
| L’agent a changé quelque chose que je n’ai pas vu | L’avant et l’après sur le dessin, puis accepter ou refuser |
| Je fabrique la mauvaise version | La version est dans le nom du fichier |

## Sur le PC et sur le téléphone

Les huit moments se font sur les deux. Tu commences sur l’un et tu continues sur l’autre, en ouvrant le même fichier de projet.

Sur le téléphone, le dessin prend tout l’écran, et les outils arrivent près du pouce. Une cote exacte se tape, et une forme se tire avec le doigt.

## Les cinq petites tâches de l’essai

Tu as essayé la maquette et tu l’as acceptée le 24 décembre. Ces tâches servent encore : un agent les refait dans l’app à la fin du jalon 6.

1. Fais une boîte où tient un objet de 100 × 60 × 30 mm.
2. Donne-lui un couvercle qui coulisse. Puis mets ce couvercle à 63,2 mm de large, et dis si ça marche encore. Range la réponse là où elle te gêne le moins.
3. Arrondis les bords, mets des nervures sur un côté, puis passe la boîte de 100 à 140 mm. Dis ce qui a suivi.
4. Ouvre l'axe linéaire. Fais aller le chariot à 140 mm en 0,5 s. Dis s'il y arrive, et pourquoi. Puis change quelque chose pour que ça passe.
5. Reviens à ta boîte. Récupère ses fichiers, et dis ce que l'app n'a pas vérifié.

Sur le téléphone, les nombres changent : un objet de 120 × 70 × 25 mm, un couvercle à 73,2 mm, une boîte de 120 à 150 mm, un chariot à 120 mm.

## Ce que je te demande

Rien maintenant. Le parcours reste comme il est écrit ici. S’il manque une inquiétude dans la liste, dis-le à un grand arrêt.

# Le premier écran et le mélange des outils

**L’app s’ouvre sur une feuille, tout se fait dans un seul espace de travail, et l’assistant aide sans jamais bloquer.** Ces choix viennent de tes réponses du 23 décembre. Ils se voient dans [la maquette](mock-up/index.html). Ses objets sont des exemples.

## Pourquoi quelqu’un ouvre l’app

| Ce qu’il a en tête | Ce qu’il doit voir tout de suite |
| --- | --- |
| Je reprends mon objet d’hier | Cet objet, à l’endroit où il l’a laissé |
| J’ai une idée avec des cotes | Un endroit où taper ou dessiner |
| J’ai une forme en tête | Une matière à tirer, sans menu à apprendre |
| On m’a envoyé un fichier | Ouvrir, puis voir si tout est bon |
| C’est mon premier jour | Un exemple à modifier, qui marche déjà |

## Ce que tu as décidé

| Sujet | Décision |
| --- | --- |
| Ouverture | Une feuille où l’on commence tout de suite. La liste des objets récents reste en option |
| Outils | Une barre au départ. L’anneau autour du doigt, puis l’anneau avec l’assistant, doivent devenir la façon naturelle de travailler |
| Panneaux | Aucune colonne par défaut. On les montre ou on les cache à la demande |
| Espaces | Dessiner, assembler, animer, vérifier, fabriquer. Acceptés avec la maquette |
| Liaisons | Un seul outil « Liaison » entre deux pièces. On choisit le mouvement après l’avoir placée. « Contrainte » reste réservé à l’esquisse |
| Moteurs | Un moteur est une pièce posée sur une liaison, avec sa force, sa vitesse et son zéro |
| Collisions | L’app prévient, elle ne bloque pas. L’arrêt au contact est une option |
| Supports | Les mêmes gestes sur PC et sur téléphone |

## Ce que ton essai a ajouté

Tu as essayé la maquette à partir du 23 décembre, et tu l’as acceptée le 24. Chaque gêne que tu as signalée est devenue un besoin de l’app.

| Besoin | Dans la maquette |
| --- | --- |
| Placer un cercle à une distance précise d’un bord | Fait, avec les contraintes de l’esquisse |
| Distinguer les pièces par une couleur ou une texture | Fait |
| Voir la surface sur laquelle on travaille | Fait |
| Ne pas confondre déplacer un trou et changer son diamètre | Fait, les deux poignées sont éloignées |
| Garder l’assemblage en place quand une pièce change de taille | Fait, les pièces posées dessus suivent |
| Cacher une pièce, puis tout remontrer | Fait |
| Choisir ce qui transmet le mouvement : vis et écrou, vis sans fin, engrenage, courroie, crémaillère | Accepté avec la maquette, le 24 décembre |
| Commander un mouvement, le simuler et lire ses courbes | Accepté avec la maquette, le 24 décembre |

## Comment l’assistant travaille avec toi

L’assistant choisit sa démarche : poser une question, montrer une idée ou cinq, chercher longtemps. Rien de cela n’est écrit dans l’app, pour qu’elle reste bonne quand les IA changent.

*Image: La maquette sur PC et sur téléphone : deux idées de l'assistant posées à côté de la lampe en cours*

La maquette sur PC et en taille téléphone. À gauche ta lampe, à côté deux idées de l’assistant.

L’app lui donne seulement des moyens :

- poser une ou plusieurs idées à côté de ta pièce ;
- montrer une pièce dans la scène ;
- proposer une valeur à régler ;
- poser une question ;
- faire tout de suite un ordre clair, comme « socle plus large ».

**Rien ne t’arrête.** Tu dessines pendant qu’il cherche. Tu prends une idée entière, une seule pièce, ou rien. Ce que tu as changé entre-temps reste, sauf si l’idée touche la même cote : sa valeur gagne alors, et l’app le dit. Tout marche aussi sans lui.

## Ce que font les autres

- **Fusion** ouvre [un environnement à part](https://help.autodesk.com/cloudhelp/ENU/Fusion-Sculpt/files/GUID-39A52CE7-F03B-43D4-AE06-4F6B84121CD1.htm) pour la forme libre, et la convertit quand on en sort. Notre maquette garde un seul espace.
- **Shapr3D** [propose les outils selon ce qu’on sélectionne](https://discourse.shapr3d.com/t/ipad-adaptive-ui-the-key-to-quick-streamlined-modeling/7942). Notre anneau reprend cette idée.
- **Les écrans vides** sont souvent critiqués dans les articles de design, mais je n’ai pas trouvé d’étude chiffrée pour un logiciel de dessin.

Ces points viennent de résultats de recherche du 22 décembre 2026. Je n’ai pas essayé ces apps.

## Comment on vérifie la fenêtre

La maquette est acceptée. Aux grands arrêts, on regarde les mêmes signes dans la vraie fenêtre. On note chaque hésitation, puis on corrige.

| Ce qu’on regarde | Bon signe |
| --- | --- |
| Le premier geste | Il est juste, sans chercher |
| Les hésitations | Aucune sur les gestes de tous les jours |
| Les retours en arrière | Aucun pour changer de façon de dessiner |
| Le téléphone | Les mêmes gestes marchent avec le pouce |
| Après l’essai | Tu peux dire ce qui était exact et ce qui était libre |

## Garder l’app cohérente quand elle change

Chaque changement futur de la fenêtre passe ces cinq questions :

1. Le même geste fait-il la même chose partout ?
2. Le même mot désigne-t-il toujours la même chose ?
3. Une couleur a-t-elle un seul sens ?
4. Le changement marche-t-il sur le PC et sur le téléphone ?
5. Est-ce qu’il remplace quelque chose, au lieu de s’ajouter à côté ?

Si une réponse est non, on corrige le changement, ou on change la règle partout. Rien de la première version n’est gardé par habitude.

# La règle du jeu

**Le jeu vient de la fonction entre deux pièces : poser, glisser, tourner, centrer ou serrer.** La fonction donne un jeu minimum et un jeu maximum. Elle ne dépend ni de la matière, ni de la machine.

La fabrication vient après. L’app regarde seulement si le procédé choisi peut tenir ce jeu.

Un même objet a souvent plusieurs fonctions. Ce couvercle se pose en haut, et son bord entre facilement :

*Diagram: Le couvercle se pose en haut et garde un jeu sur les côtés (coupe d’une boîte et de son couvercle · 1 appui, 1 jeu)*

Boîte\
Couvercle\
Entrer facilement : un jeu · le bord entre sans frotter\
Posé : 0 mm · le couvercle · s’appuie ici\
Boîte coupée en deux. Le jeu est agrandi pour qu’on le voie.

Aujourd’hui, le contrôle voit que les deux pièces se touchent en haut et arrête là. Il ne regarde donc pas les côtés, même s’ils frottent.

## D’abord, la fonction

Les ajustements ISO 286 donnent déjà ces plages, selon la taille. Exemple pour un axe de 10 mm. Chaque nombre a été comparé avec la norme elle-même :

| Fonction | Ajustement courant | Jeu voulu |
| --- | --- | --: |
| Poser | aucun | 0, les faces se touchent |
| Glisser avec précision | H7/g6 | 0,005 à 0,029 mm |
| Tourner | H8/f7 | 0,013 à 0,050 mm |
| Centrer, aligner | H7/h6 | 0 à 0,024 mm |
| Entrer facilement | H11/c11 | 0,080 à 0,260 mm |
| Serrer à la presse | H7/p6 | 0 à 0,024 mm de serrage |

Trop de jeu est aussi une erreur, par exemple pour un alignement. Si personne n’a choisi la fonction, l’app donne le vide exact et ne dit jamais « bon ».

## Ensuite, la fabrication

La fonction reste dans le dessin. Si tu passes du PLA à l’alu, seule la réponse de l’app change. Avec le même axe de 10 mm :

| Fonction | CNC précise (IT6 et IT7) | Imprimante de bureau (IT9 à IT14) |
| --- | --- | --- |
| Glisser avec précision | Bon | Refusé : même au mieux, l’erreur dépasse la plage |
| Entrer facilement | Bon | Ça dépend de ta machine : une mesure trancherait |

Quand c’est refusé, l’app propose un ajustement plus large, un perçage de reprise ou un autre procédé. Chaque pièce a sa propre fabrication, donc un couvercle imprimé sur une boîte en bois marche aussi.

## D’où vient l’erreur d’une pièce

L’app prend la meilleure source disponible, et elle dit laquelle :

1. ta mesure, si tu en as une ;
2. sinon, les données du fabricant ou de l’atelier, comme [ce guide pour le PLA et le PETG](https://www.sovol3d.com/blogs/news/fdm-3d-printing-tolerances-clearances-how-to-design-parts-that-fit) ;
3. sinon, une norme ou une table du procédé.

Tu peux toujours taper ton propre chiffre, et l’app note qu’il vient de toi.

## Ce que l’app répond

Une mesure n’est jamais obligatoire. L’app répond avec ce qu’elle a.

| Réponse | Quand |
| --- | --- |
| Bon | Le jeu reste dans la plage de la fonction, même dans le pire cas |
| Refusé | Le procédé ne peut pas rester dans la plage, même au mieux |
| Ça dépend | C’est entre les deux. L’app dit quelle information trancherait |
| Pas vérifié | Il manque une information, par exemple la fonction. Si la fabrication n’est pas choisie, l’app répond quand même pour le dessin seul |
| Périmé | Une cote ou un choix a changé après la réponse |

## Les normes qui existent

La fonction et la fabrication ont chacune leurs références.

| Sujet | Référence | Ce qu’elle donne |
| --- | --- | --- |
| Le but | ISO 286 | Des classes par usage : H7/g6 glisse, H7/h6 s’ajuste à la main, H7/p6 se monte à la presse. Pensée pour des axes et des alésages |
| Les trous de vis | ISO 273 | Un trou de passage par taille de vis. L’app utilise déjà sa série fine |
| La précision d’une impression | Pas de table générale trouvée | Elle dépend de la machine et du filament. On part d’un guide, et une mesure la précise |

Usiner donne en général les classes IT6 à IT8. Une [étude de 2026](https://onlinelibrary.wiley.com/doi/10.1155/mdp2/7177386) sur des imprimantes de bureau trouve IT9 à IT14. Pour une cote de 100 mm, cela va d’environ 0,09 à 0,9 mm d’écart total. Les petits jeux d’ISO 286 ne tiennent donc pas tels quels sur une pièce imprimée.

L’app garde donc deux tables. La première donne la fonction, avec des mots simples et la classe ISO quand elle existe. La seconde décrit les fabrications : impression, CNC, bois, pièce achetée. On ajoute une fabrication en ajoutant une ligne, sans changer l’app. Pour le bois, la ligne compte aussi le gonflement avec l’humidité.

## Qui choisit

- L’app propose une fonction quand deux faces se font face, et tu le changes d’un geste.
- L’agent peut aussi le proposer. Tu acceptes ou tu refuses.
- Le choix reste dans le projet. Si tu changes une cote, l’app vérifie de nouveau.
- Rien n’est interdit. Tu peux garder et fabriquer une pièce refusée, mais le fichier porte l’avertissement.

## Ce qui est décidé

Tu as dit oui le 23 décembre.

- La fonction donne le jeu, et la fabrication dit seulement si on peut le tenir.
- Il y a dix fonctions : poser, glisser précis, glisser large, tourner précis, tourner large, centrer, entrer facilement, serrer, bloquer la rotation, ne jamais toucher.
- L’app répond avec cinq mots : bon, refusé, ça dépend, pas vérifié, périmé. Le dessin et la fabrication ont chacun leur réponse.

# Charte

*La nouvelle charte est dans le projet depuis le 23 décembre 2026, avec quelques corrections le 24. Le texte en vigueur est [la charte](../fr/charte.md). Cette page garde le travail qui l’a préparée. Si les deux ne disent pas la même chose, la charte gagne.*

Tu as raison : la charte bloque maintenant plus qu’elle n’aide. Depuis octobre, son texte a changé 8 fois, et 6 fois c’était pour ouvrir un sujet que tu voulais traiter.

Ce qui protège tes fichiers doit rester. Le reste tient en une page, écrite plus bas. Tu l’as validée le 22 décembre.

## Un sujet absent est remis à plus tard

C’est la règle qui te gêne le plus. Android, le dessin 2D et les assemblages ont attendu un changement du texte. Les filaments, le jeu entre deux pièces et les moteurs n’y sont pas non plus.

La charte n’est pas seule en cause. Le jeu du couvercle et l’orientation d’impression viennent d’autres décisions, dont certaines sont les tiennes.

| Ce que tu veux | Ce qui l’arrête | Ce que je propose |
| --- | --- | --- |
| Liste des pièces, profil de l’imprimante, contrôles dans la fenêtre | Aucun refus écrit : le sujet est seulement absent | Les construire |
| La matière et le poids d’une pièce | « Matière » est rangée avec la chimie, et une pièce n’a ni matière ni densité | Séparer les deux. Une pièce peut être en PLA, en acier, en bois ou en béton. Le filament est un cas parmi d’autres, avec ses réglages d’impression. Le poids calculé viendra avec les machines |
| Le jeu d’un couvercle posé | Une autre décision, prise en décembre | La corriger au premier jalon |
| Une arête adoucie par un petit plat (chanfrein) | Le chanfrein simple est permis, mais il attend un essai prévu sur une lampe | Ne plus attendre cet essai |
| Un moteur avec son couple, une simulation dans la fenêtre | La charte, depuis le 4 décembre | Ouvrir au début des machines |
| Le téléphone relié au PC | Une règle de sécurité | La garder, et ajouter une clé d’accès le jour où tu en as besoin |

Les refus sur la simulation viennent de tes réponses du 4 décembre. Ils ont aidé à finir la première version, et tu peux les rouvrir.

## Le texte que je te propose

*Corrigé le 24 décembre : le but est plus court, et l’étape en cours n’est plus dans la charte. Elle est dans la feuille de route (`docs/roadmap.md`, « Order », « The stage ») et dans `docs/fr/ou-on-en-est.md`.*

L’ancienne charte faisait 3 000 mots. Celle-ci en fait environ 650. Sa traduction en anglais simple est dans [`CHARTER.md`](../CHARTER.md).

### But

Le projet aide une personne à concevoir, vérifier, simuler et fabriquer ce qu’elle imagine, avec un agent. Cela peut être une boîte, un outil, une machine, un avion ou un bâtiment.

C’est un projet open source où on peut apprendre. Il doit aussi être utile.

Nous ne construisons pas une application unique, mais des blocs : dessin, contrôles, simulation, fabrication. Un autre programme peut utiliser un bloc sans prendre les autres. La fenêtre Demyr est un programme qui les réunit.

### Dix promesses

Un changement qui casse une promesse est refusé. Les promesses 5, 8 et 9 ne sont pas encore tenues partout : ce qui manque est écrit dans une liste.

1. **Une seule vérité par projet.** Ce que la personne décide est une liste de commandes : les formes, l’assemblage, la matière, et plus tard les moteurs et la scène. L’image et les mesures se reconstruisent à partir d’elle. Un résultat de simulation reste à part.
2. **Seule une commande change le dessin.** Regarder, mesurer et prévisualiser ne changent rien.
3. **Tout ou rien.** Une commande passe en entier ou pas du tout. Une erreur ne fait jamais perdre un fichier.
4. **Rien d’invisible.** Un résultat de calcul ne devient jamais une étape du dessin. Un modèle importé ou un résultat garde sa référence et sa source : le dessin, les réglages et le programme utilisés. Si le dessin change ensuite, le résultat est marqué « périmé ».
5. **Un ancien fichier s’ouvre toujours**, et il donne le même dessin. Si un changement casse cela, l’auteur le décide, et l’app le dit à l’ouverture.
6. **Même dessin partout.** Un même dessin se reconstruit à l’identique sur Windows, Linux, Mac et Android. Une simulation peut varier un peu d’un appareil à l’autre, et elle le dit.
7. **L’agent propose, la personne accepte.** C’est la règle dans la fenêtre. La personne peut permettre des changements directs pour une séance, et la fenêtre le montre. Un programme sans fenêtre valide ses propres commandes.
8. **Mêmes commandes pour tous.** Une personne, un script et un agent passent par les mêmes commandes. Ce qu’un écran montre marche au doigt comme à la souris. Une commande sans place dans la fenêtre est notée dans la liste.
9. **Rien en silence.** L’app peut réparer ou convertir un modèle, mais elle le dit et garde l’original. Chaque résultat dit s’il est exact, estimé ou mesuré, et ce qui n’a pas été vérifié.
10. **Fermé au réseau.** Aucun autre appareil ne peut commander l’app, tant qu’il n’existe pas de clé d’accès. Envoyer un fichier à ta demande reste permis.

### Choix d’aujourd’hui

Ils sont bons maintenant, et ils peuvent changer.

- Le dessin et son image à l’écran restent séparés.
- Nous écrivons nous-mêmes la simulation : le mouvement, le sol, les chocs et la résistance des pièces. Aucun autre programme ne calcule un résultat de simulation dans l’app. Des programmes libres vérifient nos calculs, seulement dans nos tests. Raison : s’inspirer de ce qui existe, faire mieux, et ne pas être bloqué par une licence.
- Les arrondis d’une pièce peuvent se rejoindre dans un coin, avec un seul rayon à la fois. Nous écrivons ce calcul nous-mêmes. Nous n’écrivons pas de calcul général de surfaces.
- Une norme qui existe passe avant un format inventé.
- C# d’abord. Une bibliothèque d’un autre langage est permise. Ce que lisent d’autres programmes ne change de forme qu’avec une décision écrite.
- Le travail se coupe en morceaux d’une séance, et il se reprend facilement après trois semaines de pause.

### Comment décider

1. La demande casse une promesse : la session dit laquelle et propose une autre voie. Seul l’auteur peut changer la promesse.
2. Elle change la forme des fichiers enregistrés, le résultat d’un ancien dessin ou le rôle de l’agent : la session écrit une décision, et l’auteur tranche. Une information ajoutée dans les fichiers ne demande pas l’auteur, si tous les projets d’essai s’ouvrent encore avec le même dessin, et si un autre agent a relu la décision. L’auteur voit la liste au grand arrêt suivant. Si un ancien projet change, ne s’ouvre plus ou perd une information, l’auteur décide.
3. Sinon, un ordre clair de l’auteur suffit, et il entre dans le plan. Une question ou une envie n’est pas un ordre.
4. Une idée de l’agent s’écrit en une ligne. Il ne la construit pas sans l’accord de l’auteur. Un outil qui manque à l’objet en cours n’est pas une idée de l’agent. Il cherche pourquoi l’outil manque, le définit en entier, regarde les apps semblables, le crée et réessaie. Il s’arrête seulement pour une dépense, une suppression de données, un changement de la charte ou un nouveau composant externe.

### Changer ce texte

Seul l’auteur le change, avec une date et une raison.

## Ce que deviennent les 89 règles actuelles

La deuxième lecture a trouvé des protections que mon premier texte perdait. Les principales sont revenues dans le texte ci-dessus. Les autres, plus techniques, restent dans les règles des agents, par exemple l’essai automatique sur Android.

La promesse 5 est nouvelle. L’ancienne charte ne garantissait pas qu’un ancien fichier s’ouvre, et au moins deux décisions acceptent que certains ne s’ouvrent plus. Je le vérifierai avec tes vrais projets avant le jalon 1.

Les nombres viennent de la première lecture. Quelques règles ont pu changer de ligne dans la version finale.

| Sort | Règles | Exemple |
| --- | --: | --- |
| Gardées telles quelles | 7 | une question ne change jamais rien |
| Raccourcies | 19 | l’aperçu reste hors du fichier |
| Réécrites | 24 | « matière » veut dire ce dont la pièce est faite, et non le brillant à l’écran |
| Sorties de la charte, avec un moment de relecture | 20 | pas d’import STEP |
| Retirées, car en double ou déjà faites | 19 | la première démonstration avec deux boîtes |

Les limites gardent leur raison, dans [une page courte à part](../limits.md), en anglais. Certaines ont un moment de relecture, et d’autres restent refusées :

| Quand | Limites |
| --- | --- |
| Déjà ouvertes | formes libres, notre propre simulation, couple à une liaison, électricité, arrondis et chanfreins qui se rejoignent dans un coin droit avec un seul rayon |
| Ouvertes par ton « go » du 24 décembre, chacune avec sa tâche | installation chez d’autres, clé d’accès, formes tournées, import STEP, vues enregistrées |
| Au début des drones | calcul de l’air |
| Au début du corps humain | chimie et données du vivant |
| Seulement si tu en as besoin | travail à plusieurs, version web, très grandes scènes |
| Refusées, sauf si tu les rouvres | plusieurs rayons au même coin, arrondis sur une forme libre, calcul général de surfaces comme dans SolidWorks, calcul général des boucles de liaisons, une tolérance pour chaque face |

## L’attente freine plus que les règles

Le jour le plus rapide, 20 étapes sont sorties en 12,6 heures avec toutes les règles actuelles. Une charte courte te laisse faire ce que tu veux, mais elle ne rendra pas le travail plus rapide à elle seule.

Ce qui prend du temps, c’est d’attendre un ordre ou une réponse. Voici ce que je changerais aussi :

| Aujourd’hui | Je propose |
| --- | --- |
| Du 19 au 21 décembre, la liste était vide : 44 corrections pour une seule fonction | Une liste de tâches toujours prête. Si elle est vide, la séance essaie ou relit l’objet en cours |
| Des questions pour toi à tout moment | Un rendez-vous à chaque arrêt du plan, cinq questions au plus |
| Une séance seule choisit parfois sans que tu le saches | La liste « choix faits sans toi », avec en premier ceux qui disent ce qui est bon ou mauvais |
| Depuis le 17 décembre, aucun agent neuf ne relit un changement | Un agent neuf relit chaque calcul, chaque contrôle et chaque changement de fichier |
| De grandes relectures qui recopient les anciennes remarques | Une relecture du code après 12 tâches comptées, ou sur demande |
| Une décision écrite pour presque chaque fonction | Une décision seulement pour les fichiers, les calculs, les contrôles et le rôle de l’agent |

Les tests, les fautes mises exprès pour essayer les contrôles et tes essais à la main restent. Ce sont eux qui trouvent les vrais défauts.

**Avant le jalon 1, un agent neuf relit les contrôles. Le jalon 1 corrige ce qu’il trouve.** Les contrôles d’impression, les vis et les copies datent des 18 et 19 décembre, et personne d’autre ne les a relus. Ces deux jours-là, tu avais demandé un travail sans questions, et la séance a fait 22 choix seule. Cinq disent ce qu’un contrôle accepte, dont celui du jeu qui est à corriger.

Voici ce que ces contrôles acceptent aujourd’hui. Le 22 décembre, tu as accepté de les corriger. La règle du jeu est décidée :

| Contrôle | Ce qu’il accepte | Mon conseil |
| --- | --- | --- |
| Jeu entre deux pièces | Deux pièces qui se touchent ne sont pas jugées, et la réponse reste « bon » | Corriger au jalon 1 |
| Paroi la plus fine | Une pointe fine, au bout d’un angle aigu, n’est pas comptée | Le dire dans le résultat |
| Trou de passage d’une vis M3 | 3,2 mm suffisent | Garder. Une mesure de toi peut l’affiner, mais elle n’est jamais nécessaire |
| Prise d’une vis dans la matière | N’importe quelle longueur, même un dixième de millimètre | Au jalon 1, « pas vérifié » si tu n’as pas demandé de longueur. Le calcul de la tenue vient au jalon 11 |
| Passage du tournevis | L’outil est un cylindre droit, sans la main | Garder, et dire quand un STL importé n’est pas vérifié |

## Ce que tu as validé

**La phrase que tu veux garder est revenue dans « But ».** Le projet reste fait de blocs.

**Tu as validé la charte le 22 décembre 2026.** Les choix conseillés du tableau sont donc pris.

**Le même jour, tu as rouvert les formes libres.** La raison : une seule app doit permettre le paramétrique et la forme libre sur la même pièce. Le calcul général de surfaces reste refusé.

| Choix | Conseillé | Autre possibilité |
| --- | --- | --- |
| Le texte | Il remplace l’ancien. L’ancien texte quitte le projet. Git le garde | Garder l’ancien et changer seulement les lignes qui bloquent |
| Les limites | Dans une page courte à part, avec un contrôle automatique | Dans la charte, comme aujourd’hui |
| Tes demandes | Oui par défaut. Si une promesse ou une limite bloque, je te le demande | Un dossier avant chaque nouveau sujet, comme aujourd’hui |
| La façon de travailler | Les six changements du tableau | Rien ne change |

Le changement est fait dans le projet. Les contrôles automatiques qui lisent la charte ont changé en même temps. Les anciens numéros restent valables, car environ 500 passages les citent. [Une table](../charter-numbers.md) donne leur nouvelle place.

# Documentation

Oui, il est temps. Les documents pèsent 13 Mo, 17 fois plus que fin septembre, et presque tout raconte du travail fini. Aucune page ne disait ce que l’app sait faire. Cette page existe depuis la première étape : [ce que l’app sait faire](../fr/ce-que-l-app-sait-faire.md).

Corrigé le 24 décembre 2026 : les documents inutiles quittent le projet, et Git garde tout. La section 5.1 de [`order.md`](order.md) dit lesquels, et quand.

## Garder, ranger ou réécrire

« Retirer » veut dire que le fichier quitte le projet. Git le garde, et on peut toujours le relire.

| Document | Taille | Je propose | Pourquoi |
| --- | --: | --- | --- |
| Relectures du code (66) | 4,9 Mo | Retirer, garder la dernière | Les deux tiers recopient d’anciennes remarques |
| Tâches (619) | 3,2 Mo | Retirer les tâches finies | Aucune n’est à faire |
| Décisions (277) | 2 Mo | Garder, avec des règles courtes au-dessus | Une nouvelle fonction en fait relire une soixantaine |
| Journal (620 entrées) | 1,6 Mo | Garder les dernières. Les autres quittent le projet, et Git les garde | Il dit ce qui a changé, pas ce qui existe |
| Propositions (33) | 0,6 Mo | Retirer celles qui sont décidées | 28 sont déjà décidées |
| Feuille de route | 306 Ko | Une page | Presque toutes ses lignes parlent de tâches finies |
| Questions ouvertes | 166 Ko | Une page | 91 questions fermées, aucune ouverte |
| Messages d’erreur | 73 Ko | Garder | Un test compare la liste au code |
| Guide de l’agent | 61 Ko | Garder | Il ne parle ni des vis, ni de l’ordre de montage, ni des contrôles d’impression |
| Modèles de documents | 31 Ko | Raccourcir | Trois phrases sont fausses |
| Charte | 18 Ko | Une page | Voir la page « Charte » |
| Index et glossaire | 30 Ko | Réécrire | Des chemins et des mots ne sont plus justes |
| Règles des agents | 10 Ko | Raccourcir | Au moins deux phrases sont fausses, et rien n’explique comment lancer l’app |

## Les pages courtes

Les quatre premières sont pour toi. Les trois premières existent déjà.

| Page | Ce qu’elle dit |
| --- | --- |
| Accueil | Ce qu’est le projet, une image, comment lancer l’app sur PC et sur téléphone |
| Ce que l’app sait faire | Une ligne par fonction : dans la fenêtre, sur le téléphone, ou par l’agent seulement |
| Où on en est | Le jalon en cours, le suivant, ce qui attend ta réponse, les défauts connus |
| Imprimer une petite boîte | Le parcours complet, de l’idée à l’objet monté. Plus tard, pas dans ce plan |
| Règles par sujet, pour l’agent | Les règles en vigueur, avec le test qui tient chacune |

Une page que personne ne contrôle devient fausse. Un programme écrira donc les listes chaque fois que c’est possible.

## Comment ranger

Quatre étapes, et chacune peut s’annuler.

1. **Une petite première étape, sans toucher à un programme.** L’accueil, « ce que l’app sait faire », « où on en est », et les phrases fausses corrigées. Les recherches ne lisent plus les anciens documents.
2. **Les règles par sujet, pour la boîte imprimée d’abord.** C’est ce qui fera gagner le plus de temps aux agents. Le rangement seul ne raccourcit pas la liste des décisions à relire.
3. **La charte et les règles des agents, en version courte.** Les contrôles automatiques qui les lisent changent en même temps.
4. **Le grand rangement, en dernier, car il fait gagner le moins de temps et touche aux contrôles automatiques.** Les tâches finies partent avec leurs lignes de la feuille de route. Viennent ensuite les propositions, les anciennes relectures et l’ancien journal. Une recherche lira 3 Mo au lieu de 13.

Ensuite, chaque relecture du code retire les tâches finies avec leurs documents. Sans cette habitude, tout regrossit.

Au moins neuf contrôles automatiques lisent ces dossiers. J’ai fait simuler les déplacements dans l’ordre du point 4 : ils passent, avec deux contrôles à ajuster. Dans un autre ordre, ces contrôles échouent. Tes dessins ne risquent rien. Les vrais contrôles restent à lancer.

## Des points ouverts, dispersés

- Un rapport du 4 décembre garde 25 remarques en attente. Au moins 17 sont encore vraies.
- Le contrôle des vis et celui du tournevis sautent un STL importé sans le dire. Un « bon » peut donc être faux.
- Le journal garde deux remarques ouvertes, dont le zoom à deux doigts sur le téléphone.

Tout ira dans une seule liste, sur la page « où on en est ».

## Ce que tu as validé

**Tu as dit oui le 22 décembre 2026, avec les choix conseillés.** La première étape est faite et relue. Tu as dit oui aux étapes 2 à 4 le 23 décembre. Le 24 décembre, tu as choisi de retirer les anciens documents.

| Choix | Conseillé | Autre possibilité |
| --- | --- | --- |
| L’ancien | Il quitte le projet. Git le garde | Le ranger en archive |
| La langue | Tes pages en français. L’accueil, qui est public, dans les deux langues. Les règles des agents en anglais simple | Tout en anglais simple, comme aujourd’hui |
| Le début | La petite première étape, puis je te montre | Tout ranger d’un coup |

# SolidCraft

Oui, leur code est public, et je l’ai lu ([version 0.69](https://github.com/tangency-labs/solidcraft/tree/88365a9acf46f76fedf8b0d07c35d6d98f13e52a)). Ils sont loin devant pour dessiner une boîte et la préparer pour l’impression.

Nous sommes devant sur la confiance : l’agent ne change rien sans ton accord, et l’app cherche un ordre de montage. Mais beaucoup de nos contrôles n’ont encore aucun bouton dans la fenêtre.

## Mieux chez eux, mieux chez nous

J’ai lu les deux codes sans les lancer. « Par l’agent » veut dire que la fenêtre n’a pas de bouton pour le faire.

| Sujet | SolidCraft | 3DEngine | Devant |
| --- | --- | --- | --- |
| Dessiner une boîte | Pièce creuse, support de vis, rebord de couvercle, clip, filetage | Une boîte coupée dans une autre. Trous et copies par l’agent | eux |
| Préparer l’impression | Face posée sur le plateau, fichier 3MF, ouverture du logiciel de l’imprimante | Un STL contrôlé par pièce, par l’agent | eux |
| Porte-à-faux | En couleurs dans la fenêtre | Rien | eux |
| Taille du plateau | Rien trouvé | Rien | personne |
| Donner un nom à une cote | Oui, avec des formules | Non | eux |
| Rouvrir un ancien fichier | Conversion à chaque format, testée sur d’anciens fichiers | Aucun ancien fichier dans les tests | eux |
| Copier un fichier sur un autre PC | Il contient ses STL et ses images | Il les perd | eux |
| Travailler avec l’agent | Il change le dessin, tu annules après | Il travaille sur une copie, tu acceptes avant | nous |
| Ordre de montage | Vérifie un chemin que tu choisis | Cherche l’ordre de toutes les pièces, par l’agent | nous |
| Contrôler un STL importé | Il faut le convertir d’abord | Direct pour les chevauchements, les parois, et le jeu de pièces qui ne se touchent pas | nous |
| Garder une exigence et son essai réel | Rien trouvé | Dans le fichier, par l’agent | nous |
| Téléphone | Version web, que je n’ai pas testée sur un téléphone | Vraie app Android, sans agent | nous |
| Langue | Français compris | Anglais | eux |

Leur page dit elle-même que le logiciel est encore jeune et sert aux pièces simples. Il est écrit surtout par des agents qui travaillent en parallèle, chacun sur un sujet. Sa taille ne se compare donc pas à ton rythme.

**Pour les moteurs, personne n’a la solution.** Chez eux, un moteur est une force de rotation, à entrer au clavier à chaque calcul. Il n’a pas de vitesse maximale et ne reste pas dans le dessin. Leur calcul n’a ni sol, ni contact entre les pièces : un robot n’y marche pas.

## Ce que je reprendrais

La première idée est de montrer dans la fenêtre ce que nous avons déjà. Elle coûte moins cher que d’ajouter des fonctions.

| Idée | Pourquoi | Quand |
| --- | --- | --- |
| Mettre nos contrôles et le STL par pièce dans la fenêtre | Ils existent, et tu ne peux pas les utiliser seul | jalon 2 |
| Rouvrir de vrais anciens fichiers à chaque test | Chaque nouveauté peut casser tes dessins | avant le jalon 1 |
| Noter la version de l’app dans chaque fichier | Ton PC et ton téléphone peuvent avoir deux versions | avant le jalon 1 |
| Un fichier qui contient ses STL et ses images | Tu pourras le copier ou le donner sans rien perdre | jalon 11 |
| Écrire un 3MF et ouvrir Bambu Studio | Moins de gestes entre le dessin et la pièce | Plus tard, pas dans ce plan |
| Signaler une pièce plus grande que le plateau | C’est le raté le plus simple à éviter. Les porte-à-faux restent dans Bambu Studio, comme tu l’as décidé le 5 décembre | jalon 7 |
| Dire ce qui tient une vis : plastique, écrou ou insert | Une boîte vissée en dépend | jalon 11 |
| Des recettes de boîte pour l’agent : pièce creuse, support de vis, rebord | Elles utilisent des commandes qui existent | jalons 4, 5 et 11 |
| Donner un nom à une cote, comme « épaisseur » | Une boîte change de taille en une fois | après les boîtes |
| Épingler une remarque sur une face | Tes essais laisseraient une trace au bon endroit | Plus tard, pas dans ce plan |

Un exemple proche de ton idée existe déjà : [un utilisateur fait dessiner par un agent des rangements de jeux de société](https://github.com/ShawnMarx/BoxInsertDesigner), et il les imprime.

## Ce que je ne copierais pas

- **La course aux commandes.** Ils en ont environ 1 140. Nous en avons 102 : 69 qui changent le dessin et 33 qui le lisent. Près d’un tiers des leurs règlent la fenêtre, les fichiers ou les images.
- **Leur chaîne d’arrondis.** Nous arrondissons une arête à la fois. Plusieurs rayons au même coin attendent.
- **Leur calcul de mouvement.** Sans sol ni contact, il ne sert ni à un robot ni à un serre-joint. Nous écrivons donc le nôtre, et MuJoCo vérifie nos tests.
- **Leur organisation à plusieurs.** Elle règle des problèmes que tu n’as pas en travaillant seul.

## Un essai simple pour mesurer l’écart

Fais la même petite boîte dans les deux logiciels, et note le temps et ce qui te manque. Leur version web s’ouvre sans installation. Son bouton « EasyPrint » envoie la pièce chez Printables, donc n’y mets pas un dessin privé.

Tu verras tout de suite ce qui te plaît chez eux. Cet essai n’est pas dans le plan, et rien ne l’attend. Tu décides si tu veux le faire.
