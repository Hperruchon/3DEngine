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
