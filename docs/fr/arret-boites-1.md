# Arrêt « boîtes 1 »

26 décembre 2026. Cette page montre ce que l'app sait dire de deux boîtes : une boîte avec un couvercle qui glisse, et une boîte
à charnière pour dix embouts de visseuse.

**Le résultat : l'arrêt n'est pas encore réussi.** L'app trouve les douze fautes et n'a jamais dit « bon » sur une faute. Au premier
passage, elle refusait une bonne boîte et avait un doute de trop sur l'autre. Ces deux points sont corrigés. Il reste à refaire un essai
avec de nouveaux nombres, car on ne juge pas une correction avec les nombres qui ont montré l'erreur.

## Ce que tu peux essayer

Il n'y a rien à imprimer.

**La boîte qui glisse, sur le PC**
1. Sur la feuille de départ, touche « Une boîte à couvercle ».
2. Touche le couvercle, puis « Ouvrir le couvercle ». Il glisse hors de sa rainure.
3. Touche « Fermer le couvercle ».
4. Ajoute un cran avec « Tenu par un cran », puis ouvre « Le cran tient-il ? ». Le curseur « Pencher la boîte » la retourne.

**La boîte à charnière, sur le PC**
1. Fais une boîte, puis creuse-la avec « Vider », ouverte en haut.
2. Touche « Couvercle », puis « Charnière », puis « Créer ».
3. Ouvre et ferme le couvercle, et change son angle.

**Sur le téléphone**, les étapes sont les mêmes. Je ne les ai pas essayées sur ton téléphone, car il n'était pas branché.

## Le score

Pour chaque boîte, j'ai écrit les réponses justes avant de lancer l'app : une bonne version et six fautes. Les nombres sont différents
de ceux du premier essai. Les réponses doivent être justes à 0,01 mm près.

| | Boîte qui glisse | Boîte à charnière |
|---|---|---|
| Fautes refusées, avec les bonnes pièces | 6 sur 6 | 6 sur 6 |
| Fautes refusées avec le bon nombre | 6 sur 6 (5 au premier passage) | 6 sur 6 |
| « Bon » sur une faute | 0 | 0 |
| La bonne boîte | **« pas vérifié »** pour son cran dessiné à la main (refusée au premier passage) | acceptée (un « pas vérifié » de trop au premier passage) |

Les 28 essais des anciens projets, et les 25 dans la fenêtre, passent : ils s'ouvrent avec le même dessin.

**Le cran dessiné à la main.** L'app reconnaît un cran seulement quand le couvercle est fait avec son outil « Couvercle ». Ici, le cran
est dessiné à la main. Au premier passage, elle disait que le couvercle était bloqué après 0,665 mm. Maintenant, elle dit « pas vérifié » :
deux formes passent l'une sur l'autre, comme un cran peut le faire. Elle donne le nom de l'outil « Tenu par un cran ». Elle ne dit jamais
« bon » à cet endroit. Elle continue le chemin, et elle trouve donc le vrai blocage à 82 mm. J'ai changé quatre réponses attendues de
cette bonne boîte, de « bon » à « pas vérifié ». Aucune autre réponse attendue n'a changé.

**La limite.** L'app ne parle d'un cran que si le passage est court (10 mm au plus) et peu profond (1,125 mm au plus), et si le chemin
est libre avant et après. Une pièce serrée de deux côtés doit aussi avoir assez de vide, comme des fentes, pour plier. Sinon, l'app dit
« refusé », comme avant. Un couvercle dont deux crochets serrent la boîte par dehors reste donc « refusé ».

**Le doute de trop.** L'app ajoutait « pas vérifié » au jeu des embouts à cause du rond de la charnière, qui est pourtant loin. Elle ne
compte plus un rond qui est trop loin pour toucher.

Quand le couvercle vient de l'outil, sa forme est un peu différente de mon dessin. Quatre nombres changent donc : le volume, le poids, la
paroi la plus mince et le jeu avant le cran. Je n'ai pas recalculé ces quatre nombres à la main.

## Ce que l'app ne sait pas

- Si les lèvres de la rainure s'affaissent à l'impression. Elle dit « pas vérifié », comme prévu.
- Si la goupille serrée tient bien dans la boîte. Elle dit « pas vérifié », comme prévu.
- Que le poids garde le couvercle à charnière fermé, ni que les embouts tombent si tu retournes la boîte ouverte.
- Si un cran tient après des secousses répétées.
- Faire un couvercle sur une boîte qui a déjà des arrondis ou des trous.

## Les images

Les images « téléphone » sont faites sur le PC, dans une fenêtre de la taille du téléphone.

| | PC | Téléphone |
|---|---|---|
| Glisse, fermée | ![Boîte qui glisse, fermée, sur PC](images/boite-1-fermee-pc.png) | ![Boîte qui glisse, fermée, taille du téléphone](images/boite-1-fermee-tel.png) |
| Glisse, ouverte | ![Boîte qui glisse, ouverte, sur PC](images/boite-1-ouverte-pc.png) | ![Boîte qui glisse, ouverte, taille du téléphone](images/boite-1-ouverte-tel.png) |
| Charnière, fermée | ![Boîte à charnière, fermée, sur PC](images/boite-charniere-fermee-pc.png) | ![Boîte à charnière, fermée, taille du téléphone](images/boite-charniere-fermee-tel.png) |
| Charnière, ouverte | ![Boîte à charnière, ouverte, sur PC](images/boite-charniere-ouverte-pc.png) | ![Boîte à charnière, ouverte, taille du téléphone](images/boite-charniere-ouverte-tel.png) |

## Les choix faits sans toi

D'abord ceux qui changent un « bon » ou un « refusé ». La liste entière est dans [les choix](choix-faits-sans-toi.md), lignes B5.

- Une petite butée d'au plus 1,125 mm, que l'app refusait, devient « pas vérifié » : l'app ne sait pas si c'est un cran.
- Si une autre pièce prend la place d'un bras du cran, le couvercle est « refusé », même si cette pièce peut sortir avant.
- Si l'imprimante peut faire un jeu trop grand, un cran assez fort devient « ça dépend ».
- Un bras percé, ou deux côtés différents, donnent « pas vérifié ».
- Un couvercle à charnière posé sur sa boîte est « libre », même s'il la touche quand il est fermé.
- Entre les deux pièces d'une charnière, l'app peut ne pas voir un chevauchement de moins de 0,02 mm.
- Une goupille serrée peut sortir, mais seulement en poussant le long de son axe.
- Quand le couvercle est ouvert, l'état du projet, en haut, peut dire « Refusé ».

## Ce qui est nouveau dans les projets enregistrés

Un projet peut garder la question « est-ce que ce couvercle tient ? », avec le poids du contenu. C'est un ajout.

## Ce qui n'est pas vérifié

- Pas essayé sur le téléphone. Android : pas encore vérifié. Sans le téléphone, cet arrêt ne peut pas être réussi en entier.
- Aucune boîte n'a été imprimée ni essayée en vrai.

## Mes questions

1. As-tu réussi à ouvrir et à fermer les deux boîtes, sur le PC et sur le téléphone ?
2. Qu'est-ce qui t'a gêné ?
3. Un cran dessiné à la main : l'app doit-elle le comprendre, ou suffit-il qu'elle dise « pas vérifié » et propose son outil ? Je
   propose la deuxième réponse, et c'est ce que l'app fait maintenant : elle est plus simple et ne donne jamais de faux « bon ».
