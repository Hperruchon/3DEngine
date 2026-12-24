## Couleurs, fichiers STEP et deux nouvelles liaisons

Rien n'est encore programmé. Cette page dit ce que tu auras, et ce que je ne sais pas encore.

### 1. La couleur d'une pièce

Tu touches une pièce, puis « Couleur », puis une couleur. C'est tout. Deux pièces identiques peuvent avoir deux couleurs différentes, comme tu l'avais demandé.

Il y a aussi un bouton « Couleurs ». Il donne d'un coup une couleur différente à chaque pièce. Il ne change rien dans ton projet. Tu le touches encore, et tout revient.

J'ai changé certaines couleurs de la maquette. L'une ressemblait trop au vert de « bon ». D'autres se confondaient pour une personne daltonienne. Il en reste sept. Après sept pièces, l'app ajoute des rayures, des points ou un damier. Cela fait 28 pièces faciles à distinguer.

Quelques couleurs sont réservées aux signes de l'app, par exemple l'orange de l'assistant. Si tu choisis le même orange, l'app garde ton choix, mais le montre un peu plus foncé.

La couleur ne change jamais un calcul, ni un poids, ni une réponse.

### 2. Ouvrir un fichier STEP

Un fichier STEP est le format que beaucoup de fabricants donnent, par exemple pour un moteur ou un support. Aujourd'hui, l'app sait en écrire, mais pas en ouvrir.

Plus tard, tu choisiras le fichier, sur le PC ou sur le téléphone. Les pièces arriveront à leur place, à la bonne taille, avec leurs noms et leurs couleurs. Les formes simples deviendront de vraies pièces : tu pourras les mesurer, les percer et vérifier qu'elles passent. Un seul « Annuler » retirera tout.

Une petite carte te dira toujours :

- combien de pièces sont là ;
- lesquelles sont exactes ;
- lesquelles sont approchées, et de combien ;
- ce qui a été laissé de côté.

Si une surface n'est pas lue, l'app ne l'invente pas. Elle montre la pièce avec son trou et écrit « Forme incomplète ». Elle ne dira jamais « bon » pour cette pièce. Si le fichier est abîmé, elle te dit à quelle ligne, et ton projet ne bouge pas.

Si notre lecture s'améliore plus tard, tes anciens projets ne changeront pas.

Ce que je ne sais pas : comment se comportent de vrais fichiers. Mes essais utilisent des fichiers fabriqués pour le test. Les vrais sont souvent moins propres. Si tu veux, tu pourras apporter deux ou trois fichiers qui t'intéressent, par exemple celui d'un servo. Rien ne les attend.

### 3. Deux nouvelles liaisons

**Le pivot glissant.** La pièce tourne et glisse sur le même axe. C'est un axe dans une longue bague, une fermeture à baïonnette ou un écrou sur une vis.

**La rotule.** La pièce tourne dans tous les sens autour d'un point. C'est une boule dans une coupelle, comme la tête d'une lampe.

Tu touches les deux pièces, et l'app propose la liaison. Tu bouges la pièce avec la souris ou le doigt. Tu règles jusqu'où elle va, par exemple « penche jusqu'à 30° ». L'assistant peut le proposer aussi, et c'est toi qui acceptes.

Ensuite l'app vérifie que rien ne touche. Il faut essayer les mouvements ensemble, et pas l'un après l'autre. Un exemple : un doigt monte bien par une fente, et il tourne bien en bas. Mais s'il tourne pendant qu'il monte, il tape. Une vérification trop simple dirait « bon ». Ce piège est dans les essais.

Pour une baïonnette, tu peux demander de vérifier un seul chemin. L'app dira alors que ce chemin passe, et que les autres positions ne sont pas vérifiées.

Pour une boule que tu forces dans sa coupelle, l'app calcule de combien le bord doit s'ouvrir. Si c'est clairement impossible, elle refuse. Sinon elle dit « ça dépend », avec le chiffre. Un petit essai imprimé peut trancher, mais il n'est jamais obligatoire. Elle ne dira pas « bon », car elle ne calcule pas comment ce bord plie.

Pour savoir si une rotule tient toute seule, il faut connaître son frottement. Je n'ai pas de valeur sûre pour une boule imprimée. Tu donneras une valeur basse et une valeur haute, ou tu la mesureras.

Une tige avec une rotule à chaque bout, prise entre deux pièces fixes, reste en dehors du calcul. L'app le dira clairement.

Ce que je ne sais pas : le temps de cette vérification sur le téléphone. S'il est trop long, l'app dira « pas vérifié » et proposera de réduire la plage.

### L'ordre

La couleur vient après les vis et le montage. Le STEP et les deux liaisons viennent après la première machine. Chaque partie peut attendre sans bloquer les autres.

Tu as répondu le 24 décembre : les surfaces courbes libres d'un fichier STEP deviennent de petites facettes, à 0,02 mm près. L'app l'écrit. La surface d'origine est perdue dans le projet, mais le fichier d'origine est gardé.