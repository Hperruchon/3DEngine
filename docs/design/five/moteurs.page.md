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
