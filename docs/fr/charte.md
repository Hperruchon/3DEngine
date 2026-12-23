# La charte

Henri a validé ce texte le 22 décembre 2026. Cinq passages ont changé depuis, d’après ses réponses. Le tableau en bas les
montre, et il peut encore corriger leurs mots.

Si ce texte et le texte anglais (`docs/CHARTER.md`) ne disent pas la même chose, c’est ce texte français qui compte.

« L’auteur » veut dire Henri. Demyr est le nom choisi pour l’app ; dans le code, elle s’appelle encore 3DEngine. La liste
de ce qui manque aux promesses 5, 8 et 9 est dans `docs/limits.md`, en anglais.

## But

Le projet aide une personne à concevoir, vérifier, simuler et fabriquer ce qu’elle imagine, avec un agent. Cela peut être une
boîte, un outil, une machine, un avion ou un bâtiment.

C’est un projet personnel et open source, fait en dehors de tout travail pour une entreprise. Il est séparé de toute
application d’impression 3D. Il doit être utile, et il peut aussi servir à apprendre.

Nous ne construisons pas une application unique, mais des blocs : dessin, contrôles, simulation, fabrication. Un autre
programme peut utiliser un bloc sans prendre les autres. La fenêtre Demyr est un programme qui les réunit.

## Étape en cours

De petits objets imprimés : des boîtes et des outils. L’étape finit quand un objet choisi se monte du premier coup, comme
l’app l’avait prédit.

En même temps, nous commençons notre propre calcul du mouvement. Si les deux ont besoin de la même chose, les objets passent
d’abord.

Les machines et les drones viennent ensuite, puis le mouvement du corps humain. Une étape future ne bloque jamais l’étape en
cours.

## Dix promesses

Un changement qui casse une promesse est refusé. Les promesses 5, 8 et 9 ne sont pas encore tenues partout : ce qui manque est
écrit dans une liste.

1. **Une seule vérité par projet.** Ce que la personne décide est une liste de commandes : les formes, l’assemblage, la
   matière, et plus tard les moteurs et la scène. L’image et les mesures se reconstruisent à partir d’elle. Un résultat de
   simulation reste à part.
2. **Seule une commande change le dessin.** Regarder, mesurer et prévisualiser ne changent rien.
3. **Tout ou rien.** Une commande passe en entier ou pas du tout. Une erreur ne fait jamais perdre un fichier.
4. **Rien d’invisible.** Un résultat de calcul ne devient jamais une étape du dessin. Un modèle importé ou un résultat garde sa
   référence et sa source : le dessin, les réglages et le programme utilisés. Si le dessin change ensuite, le résultat est
   marqué « périmé ».
5. **Un ancien fichier s’ouvre toujours**, et il donne le même dessin. Si un changement casse cela, l’auteur le décide, et l’app
   le dit à l’ouverture.
6. **Même dessin partout.** Un même dessin se reconstruit à l’identique sur Windows, Linux, Mac et Android. Une simulation peut
   varier un peu d’un appareil à l’autre, et elle le dit.
7. **L’agent propose, la personne accepte.** C’est la règle dans la fenêtre. La personne peut permettre des changements directs
   pour une séance, et la fenêtre le montre. Un programme sans fenêtre valide ses propres commandes.
8. **Mêmes commandes pour tous.** Une personne, un script et un agent passent par les mêmes commandes. Ce qu’un écran montre
   marche au doigt comme à la souris. Une commande sans place dans la fenêtre est notée dans la liste.
9. **Rien en silence.** L’app peut réparer ou convertir un modèle, mais elle le dit et garde l’original. Chaque résultat dit s’il
   est exact, estimé ou mesuré, et ce qui n’a pas été vérifié.
10. **Fermé au réseau.** Aucun autre appareil ne peut commander l’app, tant qu’il n’existe pas de clé d’accès. Envoyer un fichier
    à ta demande reste permis.

## Choix d’aujourd’hui

Ils sont bons maintenant, et ils peuvent changer.

- Le dessin et son image à l’écran restent séparés.
- Nous écrivons nous-mêmes la simulation : le mouvement, le sol, les chocs et la résistance des pièces. Aucun autre programme ne
  calcule un résultat de simulation dans l’app. Des programmes libres vérifient nos calculs, seulement dans nos tests. Raison :
  s’inspirer de ce qui existe, faire mieux, et ne pas être bloqué par une licence.
- Les arrondis d’une pièce peuvent se rejoindre dans un coin, avec un seul rayon à la fois. Nous écrivons ce calcul nous-mêmes.
  Nous n’écrivons pas de calcul général de surfaces.
- Une norme qui existe passe avant un format inventé.
- C# d’abord. Une bibliothèque d’un autre langage est permise. Ce que lisent d’autres programmes ne change de forme qu’avec une
  décision écrite.
- Le travail se coupe en morceaux d’une séance, et il se reprend facilement après trois semaines de pause.

## Comment décider

1. La demande casse une promesse : la session dit laquelle et propose une autre voie. Seul l’auteur peut changer la promesse.
2. Elle change la forme des fichiers enregistrés, le résultat d’un ancien dessin ou le rôle de l’agent : la session écrit une
   décision, et l’auteur tranche. Une information ajoutée dans les fichiers ne demande pas l’auteur, si tous les projets d’essai
   s’ouvrent encore avec le même dessin, et si un autre agent a relu la décision. L’auteur voit la liste au grand arrêt suivant.
   Si un ancien projet change, ne s’ouvre plus ou perd une information, l’auteur décide.
3. Sinon, un ordre clair de l’auteur suffit, et il entre dans le plan. Une question ou une envie n’est pas un ordre.
4. Une idée de l’agent s’écrit en une ligne. Il ne la construit pas sans l’accord de l’auteur. Un outil qui manque à l’objet en
   cours n’est pas une idée de l’agent. Il cherche pourquoi l’outil manque, le définit en entier, regarde les apps semblables, le
   crée et réessaie. Il s’arrête seulement pour une dépense, une suppression de données, un changement de la charte ou un nouveau
   composant externe.

## Changer ce texte

Seul l’auteur le change, avec une date et une raison.

Les changements depuis le 22 décembre 2026 :

| Date | Changement | Raison |
|---|---|---|
| 22 décembre 2026 | « Comment décider », règle 4 : un outil qui manque n’est pas une idée de l’agent. | Ses réponses du 22 décembre au soir : l’agent cherche la cause et crée l’outil. |
| 23 décembre 2026 | « Étape en cours » : notre propre calcul du mouvement commence en même temps. | Réponse B à la question 58 : deux travaux en même temps. |
| 23 décembre 2026 | « Choix d’aujourd’hui » : nous écrivons nous-mêmes la simulation. | Réponse « oui » à la question 66. La raison est dans le texte. |
| 23 décembre 2026 | « Choix d’aujourd’hui » : les arrondis peuvent se rejoindre dans un coin. | Réponse A à la question 74. Avant, une boîte gardait des coins vifs. |
| 23 décembre 2026 | « Comment décider », règle 2 : une information ajoutée dans les fichiers. | Réponse A à la question 71 : l’agent continue seul si aucun ancien projet ne change. |
