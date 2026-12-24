# Choix faits sans toi

Cette page liste les choix qu'un agent a faits à ta place pendant le travail autonome. Tu peux revenir sur chacun.
Les choix qui disent ce qui est « bon » ou « mauvais » dans l'app viennent en premier.

Un autre agent accepte un choix technique seulement à trois conditions : aucune promesse de la charte n'est cassée, tes anciens
projets s'ouvrent avec le même dessin, et aucun composant extérieur n'est ajouté. Tout le reste t'attend, sur la page du prochain
rendez-vous.

## Choix qui changent ce que l'app dit « bon »

| Date | Tâche | Le choix | Pourquoi | Pour revenir en arrière |
|---|---|---|---|---|
| 24 décembre 2026 | P0.272 | Le cran du couvercle de la boîte 1 : l'app dit « bon » pour les bras qui plient, avec une petite marge. Le plastique s'étire de 0,453 % au plus, pour une limite de 0,465 %. | Le calcul additionne déjà les pires valeurs, et une seule d'entre elles ajoute au moins 30 %. La limite est déjà réduite, elle aussi. Le mot change si le frottement dépasse 0,49. La seule étude trouvée donne 0,38 au plus. | Dis « ça dépend » au prochain rendez-vous. L'app garde alors ce mot jusqu'à ce qu'une deuxième source donne le frottement. On change `docs/design/objects.md`, section 3.4, et les réponses attendues. |

## Autres choix

| Date | Tâche | Le choix | Pourquoi | Pour revenir en arrière |
|---|---|---|---|---|
| 24 décembre 2026 | P0.271 | Une séance qui ne donne plus signe de vie pendant 45 minutes perd sa place, et une autre peut la prendre. | Une séance arrêtée par une limite d'usage ne doit pas bloquer le travail. | Changer la durée dans `eng/lane/store.js`. |
| 24 décembre 2026 | P0.271 | Les verrous sont dans le dossier Git du PC, pas dans le projet public. | Les deux dossiers de travail doivent voir les mêmes verrous tout de suite. | Rien à défaire : supprimer le dossier `lanes` enlève tout. |
| 24 décembre 2026 | P0.271 | Quand une file attend ta réponse, la relance regarde quand même une fois par 24 heures. | Pour voir ta réponse, une date limite ou une panne, sans tourner pour rien. | Changer la durée dans `eng/lane/lane.js`. |
| 24 décembre 2026 | P0.271 | Une revue complète du code commence après 9 tâches comptées (12 avant les quatre files). La limite qui bloque reste à 15. | Les autres files ajoutent des tâches pendant que la revue se fait. | Changer le nombre dans `docs/design/order.md`, section 6. |
| 24 décembre 2026 | P0.295 | Un trou suit maintenant sa face quand la taille de la boîte ou du cylindre change. Une boîte ou un cylindre garde aussi sa nouvelle taille quand on change une autre partie du même corps. Un ancien projet touché par un de ces deux défauts s'ouvre donc avec le bon dessin, pas avec l'ancien. | C'étaient deux défauts : le dessin et le fichier STL ne disaient pas la même chose que le volume. Les décisions écrites demandaient déjà le bon résultat. | Reprendre les anciennes versions de `Regeneration.cs` et de `FeatureList.cs`, dans `Engine.Core/Features/`. Je ne le conseille pas. |
| 24 décembre 2026 | P0.292 | Un test de plus de 3 secondes environ est « lent ». Avant une fusion, ton PC le lance seulement si la tâche touche ce qu'il vérifie. | Tu as demandé de ne pas attendre des tests que la tâche ne touche pas. GitHub les lance tous après chaque fusion. | Changer la liste `eng/quick-check/slow-tests.txt`. |
| 25 décembre 2026 | P0.293 | Tu as demandé d'enlever les tests lents. Quand un de ces tests était le seul à surveiller une règle, un petit test de moins d'une seconde le remplace. | Une règle sans aucun test pourrait se casser sans que personne le voie. | Supprimer le petit test : le tableau de `tasks/TASK-0645-no-slow-tests.md` donne chaque nom. |
| 24 décembre 2026 | P0.292 | GitHub ne contrôle plus chaque branche, seulement le projet principal après une fusion. | Ce contrôle faisait le même travail deux fois, et plus aucune fusion ne l'attend. | Remettre la ligne `push:` seule dans `.github/workflows/ci.yml`. |
| 24 décembre 2026 | P0.282 | Les trois programmes de contrôle ont un numéro de version et une empreinte fixés dans le projet (décision 0600, acceptée par un autre agent). | Un autre fichier donnerait d'autres nombres, et on ne saurait plus qui a raison. | Changer `eng/judges/judges.json`. Une autre version demande ton accord. |
| 24 décembre 2026 | P0.282 | CalculiX n'a pas d'empreinte publiée : on garde celle du premier téléchargement. On utilise son programme `ccx_i4_static.exe`. | Les deux autres programmes du fichier demandent une bibliothèque d'Intel, donc un téléchargement que tu n'as pas permis. | Supprimer le dossier `C:\Outils-de-test\calculix-2.24`. Un deuxième calcul prend alors sa place. |
| 25 décembre 2026 | P0.276 | L'app du dossier « double-clic » n'a pas de console noire. Si elle ne démarre pas, une petite fenêtre dit pourquoi. Lancée par `dotnet run`, elle garde sa console. | Après un double-clic, personne ne lit une console. Pour développer, la console reste utile. | Enlever la ligne `WinExe` dans `3DEngine/3DEngine.csproj`. |
| 25 décembre 2026 | P0.276 | Aucun réglage de Windows ne change : pas d'entrée dans le menu Démarrer, et un double-clic sur un fichier `.3de` n'ouvre pas l'app. | Ces réglages touchent ton PC. L'installation les fera plus tard (B16.4), avec ton accord. | Rien à défaire : supprimer le dossier `artifacts/3DEngine` enlève tout. |
| 25 décembre 2026 | P0.273 | L'essai des anciens projets compare le dessin : les pièces, les places, les volumes, les triangles, les liaisons et les feuilles. Il ne compare pas la réponse des contrôles (vis, tournevis, jeu) ni le texte des messages. | Le premier jalon rend les contrôles plus sévères exprès. Un ancien projet peut donc passer de « bon » à « refusé », sans que son dessin change. | Ajouter les réponses des contrôles dans `OldProjectContent.cs`, dans `Engine.Tests/Persistence/`. |
| 25 décembre 2026 | B2.0 | Six unités s'ajoutent à la liste du plan : mH, °/s, °/m, K/W, N·m/A et mT. Le kg·cm des fiches de servos n'y est pas : on écrit la valeur en N·m, sans perte. | Ces six valeurs sont dans des fiches prévues, et aucune unité de la liste ne pouvait les écrire. | Dis que tu veux taper des kg·cm. On ajoute alors cette unité dans `docs/design/registry.md`, section 10.2. |
| 25 décembre 2026 | B2.0 | Les cinq fausses fiches d'essai : un minimum plus grand que le maximum, une unité inconnue, un état inconnu, un champ inconnu, un texte trop long. L'app refuse chacune, et dit la ligne pour les quatre premières. | Le plan demandait cinq fiches sans dire lesquelles. | Changer les fichiers de `Engine.Tests/Data/Cases/`, dans une tâche à part. |
