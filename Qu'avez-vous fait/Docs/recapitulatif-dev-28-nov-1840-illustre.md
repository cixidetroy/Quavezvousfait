# Le bureau carbone — 1840 : nouvel écran, trajets courbes, glisser le véhicule (ce qui est codé)

*Répond à `Docs/1840/prompt-dev-1840-ecran-illustre.md` (partie 1 sur 2) du 28 novembre. Branche `proto-1840`. Un commit par bloc, rien n'est poussé. Les règles ne changent pas. Ce qui est marqué « à valider » est un choix fait en codant, à confirmer par Sophie.*

## 0. Avant de commencer

- Les finitions du 27 nov. étaient déjà toutes codées : ce document a été fait directement.
- **Aucune image n'est encore dans `Resources/Provisoire/1840-illustre/`** (les dossiers sont vides). Tout l'écran illustré tourne donc sur des formes de remplacement. Chaque image se branche toute seule dès qu'elle est enregistrée sous son nom.
- Décisions de Sophie pour cette session :
  - **le banc n'est plus affiché** : « Revenez demain » marche toujours selon les règles, la personne revient au comptoir le lendemain ;
  - **le clic droit sur un véhicule posé** remet son ticket dans la main, en plus du glisser vers la main ;
  - la ligne de la pastille d'argent reste **« trajets : +9 F »**.

## Bloc 1 — L'interrupteur de style

- [x] Réglage `style1840` dans le JSON de 1840 : `"melissa"` (l'écran d'avant, inchangé) ou `"illustre"`. **Il est sur `"illustre"`** depuis la fin du bloc 3.
- [x] En `"illustre"`, chaque image se charge depuis `Resources/Provisoire/1840-illustre/<chemin>`.
  - Si elle manque : un aplat de couleur avec le nom du fichier écrit petit dans un coin.
  - Les objets posés sur fond blanc (bordereau, pancartes, véhicules, pioche…) ont leur fond rendu transparent. Le fond, la carte, le comptoir et les bandes des trajets sont pris tels quels.
- [x] Restent ceux de Melissa : les tickets, la tasse et **les portraits en couleur** (`perso/*C.png`).
- [x] Polices : titres et pancartes en Caveat (gras), noms des villes en IM Fell English.

## Bloc 2 — La nouvelle disposition

D'après `montage-1840-fenetre.png`, ramenée à l'écran du jeu (1600 × 900, même format 16:9).

- [x] **En haut** :
  - le cartouche du titre et le ruban « 1840 » ;
  - **le semainier** : 3 semaines × Lun à Ven, avec les rails sur le lundi et la clé sur le vendredi. Aujourd'hui est surligné, la date limite du voyageur choisi ou survolé est entourée en rouge, et le jour d'arrivée du ticket survolé est marqué au crayon. Les jours passés sont barrés, et la croix de la nuit s'y trace aussi ;
  - **deux pastilles** : l'argent, avec « trajets : +9 F » dessous quand des trajets ont des voyageurs, et la Suie.
- [x] **Colonne de gauche** :
  - **la fenêtre**, qui fait partie du fond. Ses vitres ont un emplacement masqué (`Vitres`) pour la future vue, pour l'instant vide ;
  - **pas d'objectifs dans le code**, donc le calendrier du mois et la caisse actuels (avec « en route » et « reste » au crayon) ;
  - la pioche et son nombre (les tickets en arrivent), puis la défausse à côté.
- [x] **Au centre** : la carte (924 px, 58 % de la largeur).
- [x] **À droite** : les 5 tickets de Melissa empilés en entier, à la largeur de la colonne.
- [x] **En bas, le comptoir** :
  - le ruban « Le guichet » ;
  - les voyageurs en buste derrière le comptoir, côte à côte : 4 sans se chevaucher, au-delà ils se resserrent ;
  - devant chacun, son bordereau un peu penché : « N° · nom », Pour (ville en bleu), Avant (date en rouge), Places, le tampon du prix et l'enveloppe qui rouvre la lettre ;
  - **le bordereau grossit au survol (× 1,6)** ;
  - le voyageur choisi : bordereau droit, liseré bleu, soulevé.
- [x] **Au bout du comptoir** : « Revenez demain » et « Oust », écrits par le jeu en Caveat sur la pancarte dessinée (ou sur un carton, en attendant). Puis le registre et la tasse.
- [x] La lettre s'ouvre au-dessus de la carte.

**À valider :**

- **Le calendrier du mois est gardé sous la fenêtre**, à la place des objectifs, comme demandé. Il fait un peu doublon avec le semainier, et la caisse avec la pastille d'argent.

## Bloc 3 — La carte et les trajets courbes

- [x] **Les villes** sont posées aux pourcentages donnés dans le prompt des images (`xIllustre`, `yIllustre` dans le JSON, en fraction de l'image). Les anciennes positions sont gardées pour `"melissa"`.
  - **À faire quand `carte_1840.png` arrive** : mesurer le centre des 9 places rondes et corriger ces 18 nombres.
- [x] **Les jetons** : crème, Bruxelles plus grand et rouge. Le nom de chaque ville est sur une étiquette crème en IM Fell English (Bruxelles sur une étiquette rouge). Le jeu choisit le côté où l'étiquette ne touche aucun tronçon : dessous, dessus, à droite, à gauche ou en biais.
- [x] **Les trajets courbes** : chaque tronçon est une courbe de Bézier quadratique.
  - Le creux vaut 12 % de la longueur. Il change de côté d'une paire de villes à l'autre.
  - Un tronçon peut avoir son propre creux (champ `courbe` du JSON).
  - Les types différents entre les deux mêmes villes restent côte à côte, en courbes parallèles.
  - Tout suit la courbe : l'aimant, le survol, les pointillés des trajets posés, les véhicules et leur avance la nuit.
- [x] **La texture des trajets** : les bandes `carte/trajets/rail.png`, `route.png`, `eau_mer.png` (vers Londres) et `eau_canal.png` (le canal) se répètent le long de la courbe, sans être étirées. En attendant les images : rail prune à traverses, route double trait vert, mer en tirets blancs, canal en bande bleue.
- [x] Les états ne changent pas : tronçon possible plus épais, impossible pâli, trajet posé en pointillés d'encre avec son véhicule.
- [x] Une légende Rail / Route / Eau en bas à droite de la carte (Paris est en bas à gauche).

**À valider :**

- **Le rail est prune** (prompt des images), alors que la règle des couleurs des finitions disait « rouge rail ».

## Bloc 4 — Glisser le véhicule

- [x] On attrape un ticket : **son petit véhicule** (`vehicules/<nom du transport>.png`, sinon la vignette d'aujourd'hui) suit la souris, en haut à droite du curseur. Le ticket reste pâle dans la main.
- [x] Pendant le glisser, comme avant : les tronçons possibles s'allument, l'aimant marche, et l'étiquette « arrive mardi soir · à l'heure » suit la cible accrochée.
- [x] **Lâché sur une ville ou un tronçon** : le trajet se pose (même règle qu'avant) et le voyageur choisi monte s'il le peut. Le véhicule va à la ville de départ, puis **roule le long de la courbe** jusqu'à sa place (0,5 s, un clic passe).
- [x] **Lâché ailleurs** : le véhicule rentre dans son ticket (0,25 s).
- [x] **Le clic reste un raccourci** : un clic sur un ticket possible le pose pour le voyageur choisi.
- [x] **Clic droit sur un véhicule posé** : son ticket revient dans la main. Ailleurs, le clic droit annule comme avant. Ça vaut pour les trois époques.
- [x] Les véhicules posés sont **tournés dans le sens de la marche** : retournés s'ils vont vers la gauche, et penchés comme la courbe (35° au plus). La nuit, ils avancent le long de la courbe.

## Les réglages

Dans `Scripts/UI/Reglages.cs`, marqués `// RÉGLAGE` :

| Réglage | Valeur |
|---|---|
| Bordereau qui grossit au survol | × 1,6 |
| Creux des tronçons courbes | 12 % de la longueur, 24 points |
| Épaisseur des bandes rail / route / eau | 9 (repère de la carte) |
| Véhicule qui roule jusqu'à sa place | 0,5 s |
| Véhicule qui rentre dans son ticket | 0,25 s |
| Pente maximale d'un véhicule | 35° |

## Ce qui reste

- **Brancher les images** au fur et à mesure (rien à coder, sauf mesurer les villes sur `carte_1840.png`).
- Vérifié à l'écran avec l'écran final : voir `recapitulatif-dev-28-nov-1840-ecran-final.md`.

## Tests

- Le code du jeu et les tests compilent.
- **Tous les tests passent** (lancés avec l'écran final, même jour). Deux tests sont nouveaux :
  - `DraggingTheVehicleToACityGivesTheSameRouteAsAClick` : glisser le véhicule sur la ville du voyageur choisi donne le même trajet qu'un clic, et le clic droit sur le véhicule le retire ;
  - `IllustratedScreenPlaysWithMissingImages` : l'écran illustré se joue (journée et nuit) avec des images manquantes. Il prend les captures `illustre-*`.
