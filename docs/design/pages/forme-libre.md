# Tirer la forme, jalons 9 et 10

## Ce que tu pourras faire

Tu prends la boîte 1 et tu touches « Libérer l'extérieur ». La boîte ne change pas encore. Des points apparaissent autour d'elle : on appelle cela la cage. Tu tires un point, et la peau de la boîte suit ton doigt, toute lisse.

L'intérieur, la glissière et le jeu du couvercle ne bougent pas. L'app garde leurs cotes exactes et les retire toujours en dernier.

| Outil | Ce que tu fais | Quand |
| --- | --- | --- |
| Tirer | Pousser et tirer une boîte ou un cylindre | Jalon 9 |
| Pli | Rendre un bord rond, serré ou vif | Jalon 9 |
| Garder la matière | Laisser une épaisseur autour d'une glissière ou d'un trou | Jalon 9 |
| Ajouter | Une boucle de points, une bosse, un manche | Jalon 9, à la fin |
| Reprendre un STL | Réparer, couper, percer, alléger une sculpture de Blender | Jalon 10 |
| Habiller | Texte et motifs, en relief ou en creux | Jalon 10 |
| Déformer | Plier, tordre, effiler | Jalon 10 |

Le pinceau de sculpture reste dans Blender.

## Un exemple calculé

La paroi derrière la glissière fait 1,60 mm. Pour l'essai, la limite est 1,2 mm : c'est la largeur de trois lignes de plastique de 0,4 mm. Tu pousses le milieu du grand côté vers l'intérieur.

| La peau rentre de | Paroi de la boîte | Matière derrière la glissière | Réponse |
| --- | --- | --- | --- |
| 0,89 mm | 2,31 mm | 1,25 mm | bon |
| 1,11 mm | 2,09 mm | 1,17 mm | refusé |
| 3,56 mm | percée | 0,22 mm | refusé |

Tu pousses au milieu, et c'est la glissière, plus haut, qui devient trop fine. L'app le calcule et te montre l'endroit. Elle te propose « Garder la matière ici ». Aucune impression n'est nécessaire.

## Sur le PC et sur le téléphone

- Un doigt sur un point le déplace. Un doigt à côté tourne la vue. Deux doigts déplacent et zooment.
- La valeur s'affiche au-dessus du doigt. Tu peux aussi l'écrire.
- La symétrie est active au départ. Tu peux la couper.
- Un cadenas marque les zones exactes. Elles ne se laissent pas attraper.
- La réponse s'ouvre dans une fiche près de la pièce. Tu peux la déplacer, ou la ranger à droite ou en bas.
- Un geste compte pour une seule annulation.

## Ce que l'app te dira franchement

- **La forme libre est faite de petites facettes.** L'écran, les contrôles et le fichier STL utilisent les mêmes. L'app affiche l'écart estimé avec la forme lisse. Sur nos exemples, il est d'environ 0,01 mm ou moins.
- **Le fichier CAO** garde les trous et les faces plates exacts. La partie libre y devient des facettes, un peu plus grandes. L'app l'écrit avant l'export.
- **Les arrondis du dehors** sont remplacés par un pli quand tu libères la boîte. Exemple : un arrondi de 3 mm devient un pli de 2,97 mm. L'app te demande avant.
- **Un arrondi entre une face exacte et une face libre** est refusé au début. Tu utilises le pli.
- **La matière gardée** peut dépasser un peu de la peau. Dans l'exemple, elle dépasse de 0,56 mm. L'app te le dit avant.
- **Un trou qui devient plus court** parce que la peau est rentrée donne « ça dépend ». L'app te demande la profondeur dont tu as besoin.
- **Ajouter une boucle de points** peut bouger un peu la peau déjà tirée. Dans l'exemple, elle avance de 1 mm de plus. L'app te montre ce nombre avant.
- **Une boule libre** n'est pas parfaitement ronde. Pour une boule de 40 mm, l'écart est de 0,05 mm. L'app le dit.
- **Un STL abîmé** est réparé sur une copie. Tu vois ce qui a changé. L'original reste intact.
- **Un texte sur une face très courbe** s'étire. L'app donne le pourcentage avant de l'appliquer.
- **Le plan 2D** d'une forme libre n'existe pas encore. L'app le dit.

## Comment on saura que c'est juste

Chaque calcul est comparé à une réponse connue d'avance. Un autre agent écrit ces réponses. Il cache aussi des erreurs : un trou refermé par la peau, une paroi trop fine, un texte à l'envers, une facette retournée. Si une erreur passe avec « bon », le jalon s'arrête.

La relecture a déjà servi. Le contrôle des parois actuel aurait refusé une bonne boîte : il voyait une paroi de 0,1 mm au bord, là où rien n'est fin. La nouvelle règle est écrite et essayée dans un petit programme.

## Si ça ne marche pas

- Si la mesure des parois n'est pas sûre, tu peux tirer la forme, mais l'app écrit « pas vérifié ». Jamais « bon ».
- Si les zones exactes bougent, même un peu, on s'arrête et on corrige avant la suite.
- Si le texte sur une face courbe échoue, on garde le texte sur les faces plates.

## Ce qu'on ne sait pas encore

- La vitesse sur ton téléphone. Seul un petit programme d'essai a été mesuré, sur ce PC. Le geste devrait rester fluide, car il ne recalcule pas toute la pièce.
- Le comportement exact du moteur qui coupe les formes, après une coupe. Le premier travail est de le mesurer.
- La facilité d'ouverture d'un gros fichier CAO dans les autres programmes.

## Ce qu'on te demandera

Rien avant le code. Au troisième grand arrêt des boîtes, tu tires toi-même la boîte 2. Aucune impression n'est demandée.

La place pour le calcul de l'air est gardée : la forme est fermée, et son écart avec la forme lisse est connu.