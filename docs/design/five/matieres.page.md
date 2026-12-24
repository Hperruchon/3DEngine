# Matières

Chaque matière a une fiche. Chaque valeur montre son chiffre, son sens, sa source et son état. Une valeur absente reste absente : l’app n’en invente jamais une.

## Quatre choses séparées

| Quoi | Où | Exemple |
| --- | --- | --- |
| Matière | une fiche, copiée dans ton projet | PLA Basic |
| Fabrication | sur la pièce | sens des couches ou du bois, remplissage |
| Frottement | entre deux matières | PLA sur PLA |
| Aspect | sur la pièce | bleu, texture |

Changer la couleur ne change aucun calcul.

## Les valeurs utiles, dans l’ordre

| Question | Valeur |
| --- | --- |
| Combien ça pèse ? | densité si la pièce est pleine, sinon la pièce pesée |
| Ça glisse ? | frottement des deux matières |
| Ça plie ? | rigidité, selon le sens |
| Ça casse ? | résistance, selon le sens |
| Et s’il fait chaud ? | dilatation, température limite |

## Trois fiches d’exemple

1 MPa, c’est la force de 1 newton (environ 100 g) sur 1 mm².

| | PLA Basic imprimé plein | Bois de structure C24 | Aluminium 6082 T6, profilé ouvert, 5 mm au plus |
| --- | --- | --- | --- |
| Densité, kg/m³ | 1240, typique | 420, moyenne | 2710, typique |
| Rigidité, MPa | 2580 le long des couches, 2060 en travers, typique | 11 000 dans le fil, 370 en travers, moyenne | 70 000, typique |
| Traction avant rupture, MPa | 35 le long des couches, 31 en travers, typique | 14,5 dans le fil, 0,4 en travers, valeur basse de la classe | 290, minimum |
| Reste tordu à partir de, MPa | absent | absent | 250, minimum |
| 100 mm chauffés de 30 °C | absent | absent : l’humidité compte souvent plus | + 0,07 mm, calculé |
| Chaleur | ramollit vers 57 °C sous une petite charge | absent | absent |
| Source | fiche du fabricant, V3.0 | norme EN 338, lue dans deux copies, pas dans la norme | fiche du fabricant, 03/2023 |

## Ce que l’app répond

| Elle connaît | Elle dit |
| --- | --- |
| Un minimum fait pour ce produit, cette épaisseur et ce sens | **bon** ou **refusé**, avec la marge écrite à côté |
| Une valeur basse et une haute, et la réponse change entre les deux | **ça dépend** |
| Une valeur typique seulement | **ça dépend**, ou **refusé** si même la valeur haute ne suffit pas |
| Rien, ou une valeur mesurée dans d’autres conditions | **pas vérifié**, avec le nom de ce qui manque |
| Une fiche, un sens ou un réglage qui a changé | **périmé** |

Deux pièges évités :

- **Le bois.** Pour C24, la fiche dit 24 MPa en flexion. Mais environ 5 pièces sur 100 peuvent faire moins, et le bois tient moins bien une charge qui reste. Un guide de calcul descend à environ 11 MPa pour une charge permanente (coefficients français à vérifier). Une planche sans marquage n’a pas droit à la classe C24 : pas vérifié.
- **L’aluminium.** Le minimum change avec l’épaisseur et la forme. L’app demande donc les deux, et le nom exact du métal acheté.

## Les pièces imprimées

Le fabricant a testé des barres pleines, chauffées 8 heures à 55 °C. Ta pièce est différente.

Dans une étude, 25 % de remplissage donne 26 MPa au lieu de 60. Dans une autre, on reste entre 35 et 42 MPa, car les parois font l’essentiel du travail. L’app ne calcule donc pas la résistance à partir du remplissage. Si la pièce n’est pas pleine, l’app prend les valeurs mesurées à 25 % comme valeurs basses. Moins de 25 % : pas vérifié. Pièce de plus de 2,4 mm, remplissage pas connu : ça dépend au mieux.

Pour mesurer la rigidité : cinq petites barres par sens, avec ton filament et tes réglages. Pour savoir quand ça casse, il faut aller jusqu’à la casse. Ce n’est jamais obligatoire. La méthode est calculée, pas encore essayée.

## Les normes

Elles donnent les noms, les essais et les classes. Parmi celles regardées, aucune n’est une bibliothèque gratuite de valeurs. On recopie donc peu de valeurs, chacune avec sa source, et jamais le texte d’une norme.

## Premiers cas d’essai

- Un cube plein de 20 mm pèse 9,9 g en PLA et 21,7 g en aluminium. Sans matière : pas vérifié, et jamais 0 g.
- PLA sur PLA en pente, avec un frottement donné de 0,12 à 0,38 : à 5° ça tient, à 15° ça dépend, à 25° ça glisse. Ces chiffres viennent d’une seule étude.
- La même barre en bois, coupée en travers du fil : le calcul donne environ 30 fois plus de flexion. L’app doit montrer que le sens du bois est la cause.

## Pas encore su

- Une charge qui reste des mois sur du plastique, par exemple un clip qui reste plié : pas vérifié. Les bras du cran de la boîte 1 sont droits quand elle est fermée, donc cette limite ne les touche pas.
- Le frottement du PLA sur l’acier ou l’aluminium : pas trouvé.
- La dilatation exacte du PLA imprimé : pas trouvée.

## Décidé par l’agent, réversible

- Quatre fiches au départ : PLA Basic, bois C24, aluminium 6082, acier S235. Pas de grand catalogue.
- Une valeur typique ne donne jamais « bon ».
- La marge de sécurité est 1,2. Quand la solidité vient d’essais faits sur un autre objet que le tien, « bon » demande de tenir au moins 1,2 fois l’effort. C’est un choix : les essais viennent d’une seule imprimante, et la tienne peut être différente.
- Notre propre fiche, simple. Vers les autres logiciels, le but est de transmettre au moins le nom et la densité (à vérifier).
- Pas d’achat de la norme du bois (23,92 €) tant qu’aucun objet en bois n’est prévu.

## Sources lues

[PLA Basic](https://cdn.shopify.com/s/files/1/0584/7236/6216/files/Bambu_PLA_Basic_Technical_Data_Sheet_bf3411ce-be39-4db7-9669-1b4671d2196b.pdf?v=1734060943) · [bois C24 et charge permanente](https://www.universityofgalway.ie/media/timberengineeringresearchgroup/Design-of-timber-structures_Volume2_Rules-and-formulas-according-to-Eurocode-5.pdf) · [aluminium 6082](https://hydro.com/globalassets/08-about-hydro/hydro-worldwide/austria/nenzing/alloy-data-sheets/hydro-en-aw-6082.pdf) · [acier S235](https://www.ovako.com/media/205/s235.pdf) · [remplissage, étude 1](https://mdpi.com/1996-1944/18/14/3262) · [remplissage, étude 2](https://mdpi-res.com/d_attachment/polymers/polymers-18-03113/article_deploy/polymers-18-03113.pdf) · [frottement du PLA, résumé seulement](https://api.crossref.org/works/10.1177/1464420720978997) · [norme EN 338, page du catalogue](https://genorma.com/en/standards/en-338-2016)
