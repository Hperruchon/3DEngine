# Où on en est

Mis à jour le 24 décembre 2026, à la version v0.627.

## L'étape en cours : de petits objets imprimés

Des boîtes et des outils, imprimés en PLA ou en PETG sur une Bambu Lab P1S. L'étape est finie quand un objet choisi se monte du
premier coup, comme l'app l'avait prédit.

**Le plan est fini et l'auteur a donné le feu vert le 24 décembre 2026.** Le code de l'app commence, dans l'ordre du plan.
L'ordre des tâches est dans `docs/design/order.md`. Les choix qu'un agent fait à la place de l'auteur sont sur la page
[Choix faits sans toi](choix-faits-sans-toi.md).

| Préparation | État |
|---|---|
| Le but | Validé le 22 décembre |
| La charte, en une page | Validée le 22 décembre, dans le projet depuis le 23 : [la lire](charte.md) |
| Les documents | Première étape faite et relue, le ménage vient avec les premières tâches |
| Le plan entier | Fini et accepté le 24 décembre : 338 tâches, chacune avec son ordre, sa preuve et sa règle d'arrêt |
| La maquette de la fenêtre, pour PC et téléphone | Essayée et acceptée le 24 décembre : c'est le modèle de la nouvelle fenêtre |
| Les règles du travail autonome | Faites : deux files de travail, leurs verrous et la relance automatique |
| La règle du jeu entre deux pièces | Décidée : dix fonctions, chacune avec son jeu |
| Les cinq objets d'essai | Fiches écrites, il manque encore quelques tailles |

Depuis le oui de l'auteur, deux travaux avancent en même temps :

1. **Les boîtes et les outils.** Le premier jalon corrige les contrôles, pour qu'un « bon » soit toujours vrai.
2. **Notre propre calcul du mouvement.** Si les deux ont besoin de la même chose, les boîtes passent d'abord.

Ensuite viennent les machines et les drones, puis le mouvement du corps humain. Une étape future ne bloque jamais l'étape en cours.

## Ce qui est décidé

- L'agent aide, et il n'interdit rien. Tout ce qu'il fait doit aussi pouvoir se faire à la main.
- Tout doit marcher sur tous les supports, le PC comme le téléphone.
- L'app sera en français d'abord, puis en anglais et dans d'autres langues, au choix.
- La pire erreur est de dire « ça se monte » quand c'est faux. Dans le doute, l'app écrit « pas vérifié ».
- Le téléphone passe par l'app Claude et le PC pour commencer. Un connecteur permettra ensuite de choisir son IA.
- Le dessin avec des cotes et la forme libre iront ensemble, sur la même pièce, après les boîtes simples.
- Chacun imprime avec le programme de son choix, à partir d'un fichier STL ou CAO.
- Nous écrivons nous-mêmes la simulation : le mouvement, le sol, les chocs et la résistance des pièces. Des programmes libres
  vérifient nos calculs, seulement dans nos tests.
- L'électronique est dans le plan : les composants, les fils, la batterie et la carte.
- L'auteur essaie la maquette avant le code.
- Le jeu entre deux pièces dépend de ce qu'elles font ensemble. Il y a dix fonctions, par exemple poser, glisser, tourner ou serrer.
- Les arrondis d'une pièce peuvent se rejoindre dans un coin, avec un seul rayon à la fois.
- Le couvercle de la première boîte a un petit cran qui le retient. L'app calculera s'il tient ou s'il tombe.
- D'autres personnes pourront installer l'app après la première machine.

## Ce qui attend l'auteur

- Laisser l'app Claude ouverte et le PC allumé : deux tâches planifiées de l'app, une par file, doivent relancer le travail.
- Venir essayer l'app aux grands arrêts : la page de chaque arrêt dit quoi essayer.
- Donner quelques photos de ses outils et de son stock : vis, inserts, filaments.
- Dire quels anciens projets peuvent servir de test public.

## Les défauts connus

- Le contrôle du jeu saute deux pièces qui se touchent, et répond quand même « bon ».
- Le contrôle des vis accepte une prise dans la matière beaucoup trop courte.
- Le contrôle des vis et celui du tournevis sautent un modèle STL importé sans le dire.
- L'ordre de montage ne connaît pas les vis.
- Le zoom à deux doigts n'a jamais été essayé sur le téléphone.
- Quelques très anciens projets ne s'ouvrent plus, ou donnent un dessin un peu différent. Aucun essai automatique ne le vérifie
  encore.

## Après les petits objets

Les machines et les drones, puis le mouvement du corps humain. Ces étapes n'ont pas de date. Le calcul de l'air attend les drones,
mais le plan lui garde déjà une place.
