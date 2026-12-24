**Les faits que le plan a vérifiés avant ton « go »**

J'ai cherché trois choses : les programmes qui vont contrôler nos calculs, le tableau des jeux entre les pièces, et les valeurs encore marquées « à confirmer ». Un deuxième agent a tout recalculé. Aucun programme n'a été téléchargé. Rien n'a changé dans ton projet.

**1. Les trois programmes de contrôle**

Ils refont nos calculs à leur façon. Si leur réponse est différente de la nôtre, on cherche la faute. Ils servent seulement aux essais, sur ton PC. Ils ne vont jamais dans l'app.

| Programme | Il contrôle | Version | Taille |
|---|---|---|---|
| MuJoCo | les machines qui bougent | 4.2.0 | 22 Mo |
| CalculiX | la solidité | 2.24 | 47 Mo |
| KiCad | les cartes électroniques | 10.0.9 | 974 Mo |

Les trois sont gratuits et leur licence permet cet usage. Ils vont dans un seul dossier, hors du projet. Pour les enlever, on efface ce dossier. Pour KiCad, on lance d'abord sa désinstallation.

Une empreinte permet de vérifier qu'un fichier est bien le bon. Il y en a une pour MuJoCo et pour KiCad. CalculiX n'en donne pas. On prend donc son fichier sur le site de son auteur et on note l'empreinte du premier téléchargement. On verra si le fichier change plus tard. Mais on ne peut pas prouver que le premier est bon.

**2. Le tableau des jeux**

Il est juste. Chaque nombre a été comparé avec la norme elle-même et avec au moins un autre tableau public. Les 114 nombres du plan sont corrects.

Une seule règle change. Pour les pièces de plus de 250 mm, la distance qui fait dire « attention, ces pièces sont proches » était trop courte. On prend la valeur de la norme.

**3. Les valeurs à confirmer**

*C'est confirmé :* le petit moteur XL330, le plastique PLA imprimé plein, les goupilles, la plupart des vis, les inserts longs d'une marque précise, la résistance des fils, les fusibles, et la force qu'une main peut fournir.

*C'est corrigé :*
- **Le couvercle de ta première boîte.** Le plan prenait la moyenne de cinq essais comme valeur la plus basse. C'était un faux « bon » possible. Maintenant, si tu ne dis pas comment tu imprimes, l'app répond « ça dépend » et te pose la question. Si tu imprimes plein, c'est « bon » : le cran retient au moins 2,7 fois le poids du couvercle, avec 23 g de contenu sûr.
- **Le moteur STS3215.** Il coupe aussi sa force après 2 secondes au-dessus de 2 ampères. Le plan ne le disait pas.
- **Le PETG.** Deux bobines de la même marque n'ont pas la même force. L'app demandera laquelle tu as, quand ça change la réponse.

*Ça reste incertain :*
- La taille des embouts de tournevis n'est pas parmi les 114 nombres. Elle vient d'une norme de 1975. Le jalon 7 cherche l'édition actuelle avant de faire le manche.
- Le frottement du PLA sur le PLA vient d'une seule étude, et on n'a lu que son résumé. La réponse « le couvercle s'ouvre à la main » en dépend. L'app le dira.
- Les fiches de plastique viennent de pièces séchées et chauffées après l'impression. Les tiennes peuvent être moins solides.
- La précision de ton imprimante n'est pas mesurée.
- Une pièce remplie à moins de 25 % n'a pas de valeur sûre. L'app écrira « pas vérifié ».
- Quelques vis, prises, piles et bois n'ont pas de source sûre. Une valeur à confirmer ne donne jamais « bon ».

**4. Ce que tu as permis avec ton « go »**

Tu as dit oui le 24 décembre 2026. Voici la partie sur les téléchargements.

> Je permets de télécharger trois programmes, sur mon PC seulement, pour contrôler nos calculs : MuJoCo 4.2.0 (22 Mo), CalculiX 2.24 (47 Mo) et KiCad 10.0.9 (974 Mo). Je permets d'installer KiCad pour mon compte seulement, plus tard, quand on arrive à la carte électronique. J'accepte que CalculiX n'ait pas d'empreinte publiée. Ils vont dans le dossier C:\Outils-de-test. Ils ne vont jamais dans l'app ni dans le projet.

En tout, c'est environ 1 Go à télécharger. KiCad peut prendre jusqu'à 10 Go une fois installé.

Si un programme ne marche pas, le travail continue. Un autre agent refait alors le calcul avec une autre méthode. Pour les cartes électroniques, l'app dira qu'aucun autre programme ne les a contrôlées.

Je n'ai pas de question pour toi aujourd'hui.