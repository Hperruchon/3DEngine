# Choix faits sans toi

Cette page liste les choix qu'un agent a faits à ta place pendant le travail autonome. Tu peux revenir sur chacun.
Les choix qui disent ce qui est « bon » ou « mauvais » dans l'app viennent en premier.

Un autre agent accepte un choix technique seulement à trois conditions : aucune promesse de la charte n'est cassée, tes anciens
projets s'ouvrent avec le même dessin, et aucun composant extérieur n'est ajouté. Tout le reste t'attend, sur la page du prochain
rendez-vous.

## Choix qui changent ce que l'app dit « bon »

Aucun pour le moment.

## Autres choix

| Date | Tâche | Le choix | Pourquoi | Pour revenir en arrière |
|---|---|---|---|---|
| 24 décembre 2026 | P0.271 | Une séance qui ne donne plus signe de vie pendant 45 minutes perd sa place, et une autre peut la prendre. | Une séance arrêtée par une limite d'usage ne doit pas bloquer le travail. | Changer la durée dans `eng/lane/lane.js` et dans `eng/lane/restart.js`. |
| 24 décembre 2026 | P0.271 | Les verrous et le réglage de la relance sont dans le dossier Git du PC, pas dans le projet public. | Ils contiennent des chemins de ton PC, et deux dossiers de travail doivent voir les mêmes verrous. | Rien à défaire : supprimer le dossier `lanes` enlève tout. |
| 24 décembre 2026 | P0.271 | Quand une file attend ta réponse, la relance regarde quand même une fois par 24 heures. | Pour voir ta réponse, une date limite ou une panne, sans tourner pour rien. | Changer la durée dans `eng/lane/restart.js`. |
| 24 décembre 2026 | P0.271 | Une revue complète du code commence après 12 tâches comptées. La limite qui bloque reste à 15. | Les deux files ajoutent des tâches pendant que la revue se fait. | Changer le nombre dans `docs/design/order.md`, section 6. |
