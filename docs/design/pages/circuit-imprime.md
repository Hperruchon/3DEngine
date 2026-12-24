# Ton circuit imprimé

## Ce que tu obtiens

Tu pars de la liste des branchements entre tes composants. L'app t'aide à en faire un vrai circuit imprimé, à la bonne taille pour ta boîte. À la fin, tu as les fichiers pour un fabricant.

Cette partie vient après la première machine, qui utilise des cartes achetées.

| Niveau | Le circuit | Ce que l'app apprend à faire |
| --- | --- | --- |
| 1 | Une LED et une résistance, 40 × 20 mm | Poser, relier, vérifier, sortir les fichiers |
| 2 | Un pilote de moteur, deux faces, 30 × 25 mm | Grande zone de cuivre, passage d'une face à l'autre, chaleur |
| 3 | Le circuit du petit robot, 100 × 70 mm | 12 moteurs, une batterie, des modules achetés |

## Comment tu dessines

1. Tu choisis une plaque de ta boîte.
2. Tu poses les composants dessus. Tu les vois aussi en 3D dans la boîte.
3. Tu traces les branchements, point par point.
4. Si tu veux, l'app propose le chemin d'un branchement en orange. Tu gardes ou tu refuses.

L'app ne dessine pas tout le circuit dans ton dos. Tout reste faisable à la main.

## Ce que l'app vérifie

| Question | Exemple calculé |
| --- | --- |
| Tout est relié ? | Il reste 2 branchements à tracer |
| Deux pistes sont trop proches ? | 0,18 mm au lieu de 0,30 mm : refusé |
| La piste est assez large ? | 2 A demandent environ 1,55 mm |
| La puce du moteur chauffe trop ? | À 0,65 A : bon. À 1 A et à 2,1 A : ça dépend de l'air dans la boîte |
| Les pieds de la boîte tiennent à la chaleur ? | En PLA, à 0,65 A : ça dépend |
| La batterie convient aux moteurs ? | 8,4 V pour un moteur de 7,4 V au plus : refusé |
| Le couvercle ferme ? | Il reste entre 2,24 et 2,56 mm |
| La prise est en face de son trou ? | Oui ou non, avec l'endroit |

L'exemple de la puce vaut pour le petit circuit de 30 × 25 mm, avec de l'air à 40 °C.

Une erreur mérite une attention spéciale : inverser le plus et le moins d'un connecteur. L'app demande donc une preuve de l'ordre des broches. Une page de la fiche, une photo ou ta confirmation suffit.

« Refusé » ne te bloque pas. L'app montre d'abord les points refusés. Ensuite, tu peux sortir les fichiers quand même. L'assistant ne le fait jamais à ta place.

## Sur le PC et sur le téléphone

Tu fais la même chose sur les deux. Sur le téléphone, tu touches un départ, des points, puis l'arrivée. Une loupe montre ce qui est sous ton doigt. L'app propose le reste du chemin, et le bouton « Terminé » le garde.

La réponse s'ouvre dans un petit cadre près de la pièce. Tu peux le déplacer, ou le ranger à droite ou en bas.

## Les circuits difficiles

Pour un circuit avec processeur nu, USB ou radio, l'app prépare un fichier pour KiCad. C'est un programme gratuit, sur PC. Tu termines là-bas, puis l'app relit ton circuit et vérifie qu'il entre toujours dans la boîte.

KiCad sert aussi à contrôler nos propres circuits pendant nos tests. Il ne calcule rien dans l'app.

## Ce que l'app refuse de dessiner

- Plus de 30 V, et toujours la tension du secteur.
- Plus de deux faces.
- Un fichier d'une version de KiCad qu'elle ne connaît pas.

Elle ne dit jamais que le circuit marche. Elle dit : « calculé, pas mesuré ».

## Ce qu'on ne sait pas encore

- **La chaleur dans une boîte fermée.** L'écart est grand. À 1 A, la puce serait entre 60 °C et plus de 150 °C. L'app dit ce qui aide : un circuit plus grand, plus de cuivre, une ouverture, ou des pieds dans une autre matière.
- **La chaleur exacte des pistes.** Notre formule vient de mesures sur un cuivre plus épais que le cuivre habituel. L'app donne donc une valeur basse et une valeur haute.
- **Le dessin au doigt.** Nous n'avons trouvé aucune étude sérieuse. Tu le testeras avec le premier circuit.
- **Le sens d'un circuit à une seule face.** Les règles des fichiers ne sont pas claires. Nous écrivons un mot dans le cuivre pour voir l'erreur. Tu compares aussi avec l'image du fabricant.
- **Le prix.** Nous ne l'avons pas cherché.

## Quand tu interviens

Tu n'as rien à décider maintenant.

1. Tu as dit oui à KiCad pour nos tests, avec ton feu vert du 24 décembre.
2. La fin du premier circuit se voit sur la page « où on en est ». Tu l'essaies au grand arrêt suivant.
3. Tu choisis si tu commandes un vrai circuit. Ce n'est jamais obligatoire.

## Si on n'y arrive pas

L'app garde le circuit comme une pièce de ta boîte. Elle donne à KiCad le contour, les trous, les connecteurs et les branchements. Tu dessines alors les pistes dans KiCad, sur le PC.