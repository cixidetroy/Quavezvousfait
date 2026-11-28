# Le bureau carbone — 1840 : l'écran final (ce qui est codé)

*Répond à `Docs/1840/prompt-dev-1840-ecran-final.md` (partie 2) et à son complément du 28 nov. Branche `proto-1840`, un commit par bloc, rien n'est poussé. Les règles du jeu ne changent pas. « À valider » : un choix fait en codant, à confirmer par Sophie.*

## Avant de commencer

- Les 36 images sont branchées depuis `Resources/Provisoire/1840-illustre/`.
- Quatre images ont un fond blanc au lieu d'un fond transparent (`bordereau`, `enveloppe`, `tampon_prix`, `comptoir`) : le jeu rend ce fond transparent.
- Réponses de Sophie :
  - on garde les 19 tronçons du jeu ;
  - la tasse **et** le bouton finissent la journée ;
  - la défausse n'est plus affichée.

## Bloc 1 — La disposition

- [x] Toutes les positions sont mesurées sur `montage-1840-final-v2.png` :
  - le titre, avec le ruban « 1840 » sur son coin bas-droit ;
  - le semainier dessiné, sur lequel le jeu marque :
    - aujourd'hui, surligné ;
    - la date limite, en rouge ;
    - le jour d'arrivée au crayon ;
    - les jours passés, barrés ;
  - les pastilles Argent et Suie, avec « trajets : +X F » au crayon sous l'argent ;
  - la fenêtre ;
  - les pancartes, sous la fenêtre ;
  - la carte, dans un cadre de bois foncé ;
  - les tickets, avec `cadre_ticket.png` derrière chacun ;
  - la pioche ;
  - le mur du hall ;
  - le comptoir, sur toute la largeur.
- [x] **La fenêtre** montre la vue derrière ses vitres : le jeu découpe la vue à la forme des vitres du cadre.
- [x] Retirés :
  - le ruban « Le guichet » ;
  - le calendrier du mois et la caisse ;
  - la légende de la carte ;
  - les jetons des villes.

## Bloc 2 — Le comptoir

- [x] Les bustes font 22 % de la hauteur, devant le mur, et le comptoir cache leur bas. Ils sont centrés sur les 4 places des bordereaux. Au-delà de 4 voyageurs, ils se resserrent.
- [x] Le bordereau dessiné affiche :
  - le nom ;
  - Pour (en bleu) ;
  - Avant (en rouge) ;
  - Places ;
  - le tampon du prix, en haut à droite.
- [x] **Survol** : le bordereau se soulève de 20 px avec une ombre douce, et l'enveloppe se soulève un peu.
- [x] **Clic** : le voyageur est choisi et sa lettre s'ouvre. Un clic ailleurs la referme.
- [x] L'enveloppe est dans le coin bas-droit, fermée tant que la lettre n'a pas été lue, pâlie ensuite.
- [x] Sur le comptoir, de gauche à droite :
  - la montre (décor) ;
  - **l'encrier, qui ouvre le registre** ;
  - les bordereaux ;
  - la tasse ;
  - le bouton « Finir la journée ».

**À valider :**

- **Plus de lettres qui s'ouvrent toutes seules le matin.** Je l'ai déduit de « l'enveloppe fermée tant que la lettre n'a pas été lue » : chaque lettre s'ouvre maintenant d'un clic.
- Avec moins de 4 voyageurs, ils prennent les places à partir de la gauche (30,1 %, puis 43,5 %, et ainsi de suite).

## Bloc 3 — La carte et les monuments

- [x] Les monuments sont posés en calques sur la nouvelle carte. Chacun a son étiquette arrondie au pied, crème (rouge pour Bruxelles). L'aimant et le survol visent le monument et son étiquette.
- [x] Les 11 tronçons du tableau ont leur propre courbe. Ces coordonnées sont dans le JSON (`bezierIllustre`, en % de la carte).
- [x] Ceux qui partent vers le haut passent derrière le monument : le tronçon et le trajet posé sont dessinés, puis le calque du monument. Cela concerne :
  - Gand–Anvers, derrière Gand ;
  - le rail et le canal Anvers–Bruxelles, derrière Bruxelles ;
  - Lille–Paris, derrière Paris ;
  - Bruxelles–Namur, derrière Namur.
- [x] La mer utilise la bande du canal.

**Écarts entre le tableau et le jeu** (aucun tronçon créé ni supprimé) :

- **8 tronçons du jeu ne sont pas dans le tableau.** Ils gardent la courbe automatique :
  - la route Anvers–Bruxelles ;
  - la route Gand–Bruxelles ;
  - le rail Gand–Ostende ;
  - la route Bruxelles–Liège ;
  - la route Namur–Liège ;
  - la route Gand–Lille ;
  - la route Lille–Ostende ;
  - la route Namur–Paris.
- **Le rail Paris–Bruxelles du tableau n'existe pas dans le jeu** : il n'est pas dessiné.

**À valider :** le rail et le canal Anvers–Bruxelles sont écartés de 13 px (`decalage_px` de `carte_coords.json`). Je n'ai pas pu savoir de quel côté va chacun : j'ai choisi un côté.

## Bloc 4 — La pioche

- [x] 6 dos de ticket en diagonale :
  - chacun 5 px plus à droite et 6 px plus haut que le précédent ;
  - penchés de 10° ;
  - avec une petite ombre.
- [x] Le nombre de tickets restants est dans une pastille ronde crème. Il n'y a plus le mot « Pioche ».
- [x] **La défausse n'est plus affichée** (choix de Sophie). Son nombre apparaît au survol de la pioche, et les cartes jouées volent vers la pioche.

## Bloc 5 — La fin de la semaine

- [x] Après la nuit du jeudi, avant l'atelier, un écran plein :
  - **en haut, la vue** : claire, ou enfumée à partir de 6 de Suie. La semaine où la Suie passe 6, la vue s'enfume en fondu ;
  - **en bas, sur le mur crème, le bilan de la semaine** : voyageurs à l'heure, en retard, non réalisés, argent, Suie ;
  - **le panneau « Vendredi · l'atelier »**, avec le bouton pour y aller ;
  - **le panneau « Lundi · ce qui change »** : la ligne qui s'ouvre lundi, ou « Rien de nouveau ».
- [x] La fin de journée garde le bilan de la nuit. Après la dernière semaine, on passe directement à la fin de l'époque.

**À valider :**

- **La vue enfumée à partir de 6 de Suie, aussi dans la fenêtre de l'écran de jeu.** C'est ce que disent le prompt et le complément ; dans tes réponses, tu avais choisi « toujours claire ». C'est le réglage `VueFumeeSeuil` : une valeur très haute garde la vue claire.
- « Non réalisés » compte les voyageurs refusés, ceux partis seuls, et ceux arrivés dans une mauvaise ville.

## Réglages

Il y en a un nouveau, dans `Scripts/UI/Reglages.cs` : `VueFumeeSeuil = 6`.

## Vérifié à l'écran (captures des tests)

Unity a été fermé en fin de session : tous les tests ont tourné et j'ai regardé les captures. Corrigé après les avoir vues :

- **La fin de semaine dépassait de l'écran** (la vue prenait toute la hauteur) : la fenêtre de la vue est en haut, le bilan et les deux panneaux tiennent dessous.
- **Les vitres du bas de la fenêtre** montraient le mur crème de la vue : seule la partie fenêtre de l'image est prise.
- **Le texte des bordereaux** était minuscule : il est agrandi. Les **noms des villes** sont plus grands et les **bandes des trajets** plus épaisses (réglage `BandeEpaisseur` passé de 9 à 13).
- Une croix au crayon d'une partie précédente restait sur le semainier : elle est remise à zéro à chaque partie.

## Tests

- **Tous les tests passent : 81 en EditMode, 7 en PlayMode.**
- Les tests ont été mis à jour pour le nouvel écran :
  - le test souris d'origine joue l'écran `"melissa"` (lettres du matin, banc, caisse) ;
  - le robot referme la lettre que son clic ouvre ;
  - le test du glisser du véhicule prend toujours un voyageur que le cavalier peut emmener (avant, il était parfois « non concluant ») et prend la capture du survol avec la souris ;
  - `IllustratedScreenPlaysWithMissingImages` vérifie le nouvel écran et prend les captures :
    - `illustre-1-journee` ;
    - `illustre-2-survol-bordereau` ;
    - `illustre-3-lettre` ;
    - `illustre-4-derriere-bruxelles` ;
    - `illustre-6-fin-de-semaine`.
