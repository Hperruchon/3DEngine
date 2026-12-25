# Où on en est

Mis à jour le 25 décembre 2026, à la version v0.678.

## L'étape en cours : de petits objets imprimés

Des boîtes et des outils. L'étape est finie quand un objet choisi se monte à l'écran, comme l'app l'avait
prédit. Aucune impression n'est demandée. Seul l'auteur dit que l'étape est finie.

**Le plan est fini et l'auteur a donné le feu vert le 24 décembre 2026.** Le code de l'app commence, dans l'ordre du plan.
L'ordre des tâches est dans `docs/design/order.md`. Les choix qu'un agent fait à la place de l'auteur sont sur la page
[Choix faits sans toi](choix-faits-sans-toi.md).

| Préparation | État |
|---|---|
| Le but | Validé le 22 décembre |
| La charte, en une page | Validée le 22 décembre, dans le projet depuis le 23 : [la lire](charte.md) |
| Les documents | Le ménage est fait : 698 anciens fichiers ont quitté le projet. Git les garde, et `docs/INDEX.md` dit comment les relire |
| Les noms dans le code | Faits : chaque projet et chaque classe a un nom qui dit ce qu'il fait. Un contrôle refuse un ancien nom |
| Les étapes qui font une forme | Rangées : chacune a une seule place dans le code. Un oubli dans une nouvelle étape, comme le chanfrein, est refusé tout de suite. Rien ne change à l'écran |
| Les chiffres prudents | L'outil est prêt : il garde un minimum et un maximum, toujours arrondis du côté prudent. Le contrôle des jeux entre faces plates est le premier à lire ses mots et ses limites. Un contrôle refuse une commande dont le nom n'est pas dans le plan |
| Notre calcul du mouvement | Sa place est prête : une seule façon de décrire une force, pour le poids, un ressort, un moteur, le sol et plus tard l'air. Les petits calculs de base sont prêts : tourner une pièce, et résoudre les équations de plusieurs articulations à la fois. Aucune machine ne bouge encore |
| Notre calcul de l'électricité | Il trouve la tension et le courant partout dans un circuit. Il dit aussi quand un fil de retour manque. Il donne un avis pour chaque moteur et chaque fil, avec la batterie pleine ou vide et un ou plusieurs moteurs bloqués. Il vérifie aussi le fusible, la chaleur d'un fil, la durée de la batterie et les signaux. Rien ne se voit encore dans l'app. Tu relieras les composants entre eux, dans la vue 3D ou dans une liste. L'app en tirera la notice de câblage |
| Notre calcul du mouvement | Sa place est prête : une seule façon de décrire une force, pour le poids, un ressort, un moteur, le sol et plus tard l'air. Les petits calculs de base sont prêts : tourner une pièce, et résoudre les équations de plusieurs articulations à la fois. Le calcul connaît aussi le centre d'une pièce et sa résistance à la rotation, pour une pièce dessinée ou un fichier STL. Un fichier STL troué, ou qui se traverse lui-même, reçoit sa raison et aucun chiffre. Aucune machine ne bouge encore |
| Notre calcul de l'électricité | Il trouve la tension et le courant partout dans un circuit. Il dit aussi quand un fil de retour manque. Il donne un avis pour chaque moteur et chaque fil, avec la batterie pleine ou vide et un ou plusieurs moteurs bloqués. Rien ne se voit encore dans l'app. Tu relieras les composants entre eux, dans la vue 3D ou dans une liste. L'app en tirera la notice de câblage |
| Notre calcul des pièces minces | Deux morceaux sont prêts : une tige qui plie, et le cran du couvercle. Le calcul dit si le couvercle tombe, si tu l'ouvres à la main et si les bras tiennent. Rien ne se voit encore dans l'app : il faut d'abord dessiner le cran (B5.5) |
| Le plan entier | Fini et accepté le 24 décembre : 338 tâches, chacune avec son ordre, sa preuve et sa règle d'arrêt |
| La maquette de la fenêtre, pour PC et téléphone | Essayée et acceptée le 24 décembre : c'est le modèle de la nouvelle fenêtre |
| Les règles du travail autonome | Faites : les files de travail, leurs verrous et la relance automatique. Quatre files depuis le 24 décembre au soir. Depuis le 25, aucune tâche et aucun contrôle qui n'est pas strictement nécessaire |
| Les programmes qui vérifient nos calculs | Vérifiés sur le PC : MuJoCo et CalculiX sont prêts, KiCad est téléchargé et s'installe plus tard |
| Les textes en français | Commencé : la question « Cette pièce n’a pas de fichier » est en français ou en anglais, selon la langue du PC. Les messages, les raisons d'un refus, les étapes et les erreurs au démarrage aussi. Les boutons et les titres arrivent avec la nouvelle fenêtre |
| Le cadre de la nouvelle fenêtre | Fait : la nouvelle fenêtre se construira morceau par morceau, et l'ancienne ne peut plus que raccourcir. Rien ne change encore à l'écran |
| La carte des réponses | Faite : elle s'ouvre près de la pièce, se déplace et se fixe à droite ou en bas. « Status » est la première réponse qui l'utilise ; les contrôles suivront |
| Démarrer d'un double-clic | Fait : `node eng/windows-folder/make-windows-folder.js` crée le dossier `artifacts/3DEngine`, avec un raccourci. Le PC n'a pas besoin de .NET |
| Le travail sur le téléphone | Corrigé : un travail pas enregistré reste, et l'écran de départ le propose. Un enregistrement qui échoue se voit, avec sa raison. Le téléphone n'écrase plus tout seul un fichier que le PC a changé. À essayer sur le vrai téléphone |
| Les anciens projets | Huit projets écrits par la version v0.622 s'ouvrent à chaque test, avec le même dessin. Ceux de l'auteur n'ont pas encore été essayés |
| La règle du jeu entre deux pièces | Décidée : dix fonctions, chacune avec son jeu. Les réponses justes sont écrites avant le code, et les jeux sont relus dans la norme. Par l'agent, un projet garde la fonction d'un jeu, et l'app dit si le jeu est bon entre deux faces plates. Les dix couvercles d'essai ont la bonne réponse. Les axes et les trous ronds arrivent avec B1.3, et la fenêtre plus tard |
| Les parois d'une pièce creuse | Par l'agent, l'app donne la paroi plate la plus fine et la plus épaisse d'une pièce, avec leur place. Une boîte dont une paroi fait 2,3 mm au lieu de 2 est trouvée. Creuser une pièce arrive avec B4.1 |
| La matière d'une pièce | Sa place est prête : par l'agent, un projet garde sa fiche de matière, et chaque pièce garde sa matière et son remplissage, par exemple 15 %. Un chiffre inconnu reste inconnu. L'app ne fournit pas encore de fiche : celle du PLA arrive avec B5.4 |
| La matière d'une pièce | Sa place est prête : par l'agent, un projet garde sa fiche de matière, et chaque pièce garde sa matière et son remplissage, par exemple 15 %. Un chiffre inconnu reste inconnu. L'app fournit la fiche du PLA, avec la source de chaque chiffre : une pour une pièce pleine, une pour un remplissage de 25 % ou plus. En dessous, elle dit qu'il manque une mesure. Aucun contrôle ne s'en sert encore |
| La règle du jeu entre deux pièces | Décidée : dix fonctions, chacune avec son jeu. Les réponses justes sont écrites avant le code, et les jeux sont relus dans la norme. Par l'agent, un projet garde la fonction d'un jeu, et l'app dit si le jeu est bon entre deux faces plates, ou entre un trou et son axe avec leurs vrais diamètres. Les dix couvercles et les huit axes d'essai ont la bonne réponse. La fenêtre arrive plus tard |
| Les calculs longs | Leur place est prête : un calcul avance avec un pourcentage, s'arrête quand tu veux, et garde sa réponse à côté du projet. Si tu changes une taille après, la réponse est marquée « périmée ». Aucun vrai calcul ne l'utilise encore |
| Les biseaux et les arrondis | Commencé : par l'agent, l'app coupe en biseau une ou plusieurs arêtes droites et d'équerre. Le biseau suit un changement de taille. Une arête qui ne convient pas est refusée avec sa raison. Les arrondis suivent (B3.2), et la fenêtre plus tard (B3.4) |
| Les nervures | Commencé : l'app sait calculer leur place sur une face plate. Leur nombre suit la taille de la face, et chaque nervure s'arrête avant une ouverture. Aucune commande ne s'en sert encore : la première arrive avec B6.2 |
| Les cinq objets d'essai | Fiches écrites, quelques valeurs restent à confirmer |

Depuis le oui de l'auteur, deux listes de travail avancent en même temps. Chaque liste a deux files :

1. **Les boîtes et les outils.** Le premier jalon corrige les contrôles, pour qu'un « bon » soit toujours vrai.
2. **Notre propre calcul du mouvement.** Si les deux ont besoin de la même chose, les boîtes passent d'abord.

Ensuite viennent les machines et les drones, puis le mouvement du corps humain. Une étape future ne bloque jamais l'étape en cours.

## Le prochain rendez-vous

Le premier grand arrêt des boîtes vient quand elles se ferment sans vis. L'auteur ouvre et ferme alors les deux premières boîtes,
sur le PC et sur le téléphone. Un arrêt des machines tombe presque au même moment : un premier moteur. Les deux se font donc en
un seul rendez-vous.

Il y a sept grands arrêts en tout, en quatre rendez-vous si tout va bien. Entre deux, le travail continue avec ce qui ne dépend
pas de l'auteur.

## Ce qui est décidé

- L'agent aide, et il n'interdit rien. Tout ce qu'il fait doit aussi pouvoir se faire à la main.
- Tout doit marcher sur tous les supports, le PC comme le téléphone.
- L'app sera en français d'abord, puis en anglais et dans d'autres langues, au choix.
- La pire erreur est de dire « ça se monte » quand c'est faux. Dans le doute, l'app écrit « pas vérifié ».
- Le téléphone passe par l'app Claude et le PC pour commencer. Ensuite, Claude pourra se relier avec une clé. ChatGPT et Gemini
  attendent.
- Le dessin avec des cotes et la forme libre iront ensemble, sur la même pièce, après les boîtes simples.
- Chacun imprime avec le programme de son choix, à partir d'un fichier STL ou CAO.
- Nous écrivons nous-mêmes la simulation : le mouvement, le sol, les chocs et la résistance des pièces. Des programmes libres
  vérifient nos calculs, seulement dans nos tests.
- L'électronique est dans le plan : les composants, les fils, la batterie et la carte.
- Le jeu entre deux pièces dépend de ce qu'elles font ensemble. Il y a dix fonctions, par exemple poser, glisser, tourner ou serrer.
- Les arrondis d'une pièce peuvent se rejoindre dans un coin, avec un seul rayon à la fois.
- Le couvercle de la première boîte a un petit cran qui le retient. L'app calculera s'il tient ou s'il tombe.
- D'autres personnes pourront installer l'app après la première machine.

## Ce qui attend l'auteur

- Laisser l'app Claude ouverte et le PC allumé : deux tâches planifiées de l'app, une par file, doivent relancer le travail.
- Donner un dossier avec des copies de ses anciens projets. Sans lui, les essais utilisent des fichiers fabriqués.
- Dire quels anciens projets peuvent servir de test public. La réponse « aucun » ne bloque rien.
- Venir essayer l'app aux grands arrêts, avec le téléphone sur son câble : la page de chaque arrêt dit quoi essayer.
- Plus tard, créer la clé qui signe l'app Android.

## Les défauts connus

Un essai garde maintenant chaque mauvaise réponse trouvée dans les contrôles. Il échoue quand le contrôle devient juste, donc aucune ne s'oublie.
Le premier jalon les corrige ou les change en « pas vérifié ». Le calcul trop long de la boîte et les vis dans l'ordre de montage
viennent plus tard.

- Corrigé : le contrôle du jeu ne répond plus « bon » pour deux pièces qui se touchent. Il dit « pas vérifié », et « refusé » si elles se
  traversent. Le même saut reste dans le contrôle des collisions, jusqu'à B1.4.
- Corrigé : une pièce en défaut garde sa marque après chaque étape. Les contrôles des vis et du tournevis disent « pas vérifié » quand ils ne peuvent
  pas lire une pièce, et ils la nomment. Le contrôle des parois aussi, quand il n'a pas fini de chercher. L'impression refuse une pièce en défaut.
- **À corriger tout de suite, trouvé par la relecture du code du 25 décembre :**
  - Sur le téléphone, un enregistrement raté ne se voit pas : l'écran dit « saved ». Le travail peut disparaître au démarrage suivant.
  - Le téléphone peut remplacer un fichier plus récent, modifié entre-temps sur le PC.
- Le contrôle des parois répond « bon » pour une pièce en forme de coin trop fine, et pour deux blocs qui tiennent par une seule arête.
- Le contrôle des vis accepte une prise dans la matière beaucoup trop courte. Il ne voit pas non plus une pièce à côté de l'axe,
  même si la vis la traverse.
- Le contrôle du tournevis accepte une vis dans une pièce fermée, où rien ne peut entrer.
- L'ordre de montage laisse sortir un couvercle coincé entre deux parois. À l'inverse, il peut dire « bloqué » pour un bloc
  simplement posé sur un autre, à cause d'un arrondi du calcul.
- Les contrôles refusent encore de bons objets : le cran et la fente de la première boîte sont vus comme des parois trop fines.
  La boîte est aussi trop longue à calculer pour l'ordre de montage.
- L'ordre de montage ne connaît pas les vis.
- Le zoom à deux doigts n'a jamais été essayé sur le téléphone.
- La flèche qui déplace une face et la fenêtre « Export STEP... » n'ont jamais été essayées dans l'app ouverte. Leurs calculs ont
  des tests.
- Un dessin avec environ 550 étapes sur une même pièce peut arrêter le programme. Aucun projet n'en a autant.
- Une barre carrée dans un trou rond peut recevoir « je ne sais pas » pour l'ordre de montage.
- Une pièce unie à une copie indépendante ne se recalcule pas quand l'autre partie change. L'app montre un défaut.
- Quelques très anciens projets ne s'ouvrent plus, ou donnent un dessin un peu différent. Un essai automatique
  garde maintenant les projets de la version v0.622. Les projets plus anciens n'ont pas encore d'essai.

## Après les petits objets

Les machines et les drones, puis le mouvement du corps humain. Ces étapes n'ont pas de date. Le calcul de l'air attend les drones,
mais le plan lui garde déjà une place.
