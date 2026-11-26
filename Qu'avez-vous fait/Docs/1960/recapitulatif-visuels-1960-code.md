# Le bureau carbone — visuels provisoires de 1960 : ce qui est branché (26 novembre 2026)

*Répond à `Docs/1960/PROMPT-DEV-1960-assets.md`. Branche `proto-1840`. Les règles de 1960 n'ont pas changé.*

## La règle de chargement

Pour chaque visuel de 1960, le jeu cherche d'abord `Resources/Melissa/1960/<chemin>`, puis `Resources/Provisoire/1960/<chemin>`, sous le même nom. Le code n'a rien à changer quand Melissa ajoute un dessin, et rien n'est copié de `Provisoire/` vers `Melissa/`. Les images ne sont ni retouchées ni recadrées sur le disque.

Le jeu de visuels suit le monde joué : `essor`, `ouverture` ou `enracinement`, choisi par la fin de 1840 ou à l'accueil. En 1840 et en 2020, rien ne change.

## Ce qui est branché

| Élément | Où, comment |
|---|---|
| **Carte** (`carte/carte_<monde>`) | Elle remplace le fond de 1840. Les coordonnées des villes et des tronçons ne changent pas. Comme la carte n'a ni villes ni noms, le jeu dessine les ronds (Bruxelles en carré) et écrit les noms. Vérifié à l'écran : aucune ville ne tombe sur un dessin décoratif (usine d'Essor, bateau et rose des vents d'Ouverture, village, champs et arbre d'Enracinement). |
| **Vitre** (`vitre/vitre_<monde>`) | Sous la carte, derrière le comptoir et les voyageurs, de x 560 à 1120. Seule la fenêtre (le haut de l'image) est montrée ; le bas, un aplat, ne l'est pas. Elle ne cache pas la carte. |
| **Comptoir** | Devant les voyageurs, en bas de l'écran, sous les pancartes, qui sont posées dessus. Il cache le bas des personnages, comme un vrai comptoir. |
| **Calendrier** | À la place du panneau de 1840 (en bas à gauche). Le jeu écrit les dates dans la grille vierge, avec les mêmes marques (jour barré, aujourd'hui entouré, échéance en rouge). |
| **Caisse** | À droite du calendrier : la pièce et l'argent écrits au-dessus, les frais du soir au crayon dessous. En Ouverture, le plateau de monnaie est posé au-dessus. |
| **Tache de suie** | Près de la caisse, avec le nombre de Suies écrit dessus. |
| **Bordereau** | Il est dessiné en largeur, donc moins haut que celui de 1840 : même largeur, calé en bas de sa place. Le jeu écrit l'en-tête, Pour, Avant et Places. |
| **Tampon du prix** (`objets/tampon_prix`) | Sur le rond du bordereau, avec le billet et le bonus écrits par-dessus. |
| **Enveloppe** | Sur le coin du bordereau, comme avant. |
| **Lettre** | La feuille du monde, à ses proportions. Le texte rapetisse pour y tenir. Une marge en haut laisse la place au trombone (Essor) et au liseré par avion (Ouverture). Une feuille blanche est posée dessous, car la feuille d'Essor est en partie transparente. |
| **Pancartes** « Attendez un peu » et « Revenez demain » | Les dessins remplacent les cartons, aux mêmes places. Leur texte est dans le dessin. |
| **Tasse** « Finir la journée » | Le dessin remplace la tasse dessinée en code. L'étiquette « Finir la journée » reste celle de Melissa. |
| **Registre fermé** et **registre ouvert** | « Registre » est écrit sur l'étiquette du registre fermé. Le registre ouvert sert de livre, et le jeu écrit les lignes sur ses pages. |
| **Banc** | Le dessin remplace le banc provisoire. |
| **Véhicules** (`vehicules/<nom>`) | Sur la carte, à la place du morceau de ticket, de profil, avec la bande de couleur du trajet dessous. |
| **Valise** | À côté du médaillon d'un voyageur qui attend sa correspondance. |
| **Tampons doré et argenté** | Sur les billets du soir (rare, commune). |
| **Couleurs** | Air #8E6BBF, tram #F28C28 (déjà fait avec 2020). |

Captures : `1960-<monde>-1-lettre` à `-5-registre`, prises par le test d'interface `Visuals1960InEachWorld` (lancé avec la variable `BC_SHOTS`).

## Compromis (à revoir avec les dessins de Melissa)

- **Le bordereau** : le dessin est en largeur (environ 1,6 : 1), la place du bordereau en hauteur. J'ai gardé la largeur, ce qui le rend moins haut. « Avant » et « Places » s'écrivent juste après leur mot, à gauche du tampon.
- **Le calendrier** : sa grille dessinée est petite. Le mois et les initiales des jours ne sont plus écrits, mais les chiffres restent petits. Le titre « Le bureau carbone 1960 » du panneau de 1840 n'apparaît plus en 1960.
- **Le registre ouvert** est étiré à la taille du registre du jeu (1240 × 700), soit environ 15 % de déformation en Ouverture.
- **Le comptoir d'Enracinement** est plus haut que les deux autres : il est réduit à la même hauteur (104 px), donc plus étroit.

## Ce qui manque (voir `assets-1960-manquants.md`)

- La légende de la carte avec l'air et le tram : la légende de Melissa n'a encore que route, rail et eau.
- Les portraits de 1960, les cartes Suie et Prime, les cartes d'action, les écrans de transition.
- Les dossiers `Melissa/1960/…` sont créés mais vides. Git ne garde pas les dossiers vides, donc ils ne sont pas dans le commit.

## Tests

73 tests de règles et 5 tests d'interface, dont le nouveau test des 3 mondes de 1960 : tout est vert.
