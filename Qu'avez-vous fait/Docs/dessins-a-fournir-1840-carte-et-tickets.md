# Le bureau carbone — 1840 : dessins à fournir (carte et tickets), 28 nov.

Pour Melissa. Comme d'habitude : un fichier PNG de 1920 x 1080, fond transparent, l'élément posé n'importe où (le jeu le recadre tout seul). On peut remplacer un fichier sans toucher au code.

## 1. Les véhicules sur la carte (le plus important)

Chaque ticket posé sur la carte y montre son véhicule, sur son tronçon. Depuis le 28 nov., un ticket ne fait qu'un tronçon : un trajet Bruxelles → Anvers → Londres montre donc deux véhicules. Le véhicule tourne et se retourne dans le sens de la marche.

| Fichier | Transport | Remarque |
|---|---|---|
| `vehicules/cavalier.png` | Cavalier (1 place) | un cheval monté, au galop |
| `vehicules/malleposte.png` | Malle-poste (2 places) | petite voiture postale fermée, 2 chevaux |
| `vehicules/diligence.png` | Diligence (4 places) | grosse voiture, bagages sur le toit, 4 chevaux |
| `vehicules/voilier.png` | Voilier (4 places) | voiles bien visibles |
| `vehicules/bateauvapeur.png` | Bateau à vapeur (4 places, fume) | cheminée avec un panache de fumée |
| `vehicules/trainvapeur.png` | Train (6 places, fume) | locomotive et un ou deux wagons, fumée |

- **De profil, tourné vers la droite** : le jeu le retourne quand il va vers la gauche.
- **Taille à l'écran** : environ 60 x 40 pixels sur la carte. La silhouette doit se lire à cette taille : contour épais, peu de détails, couleurs franches qui se détachent du vert et du bleu de la carte.
- **Pas d'ombre au sol ni de décor** : le jeu met dessous une petite bande de la couleur du trajet.
- La fumée du Bateau à vapeur et du Train aide à voir ceux qui donnent de la Suie : elle peut être appuyée.
- Le Messager est revenu (deck modeste, 28 nov. au soir) : `vehicules/messager.png` (3 de vitesse, 1 place), un messager à cheval, plus léger que le Cavalier.
- Les fichiers provisoires actuels sont dans `Resources/Provisoire/1840-illustre/vehicules/`. Attention, le Cavalier y est nommé `cvalier.png` (faute de frappe), et le Train `trainvapeur`.png` (avec une apostrophe).

## 2. Les icônes de la case des tickets

La case de gauche des tickets ne montre plus de mots : quatre icônes avec leur chiffre (le prix, les places, la vitesse, la fumée). Les pièces et la Suie existent déjà (`interface/icones/pieces.png`, `interface/icones/suie.png`). Il manque :

| Fichier | Icône | Remarque |
|---|---|---|
| `interface/icones/places.png` | une silhouette (tête et épaules), ou un petit siège | |
| `interface/icones/vitesse.png` | des flèches, un sabot, une aile… | doit dire « rapide » sans mot |

- **Taille à l'écran** : 20 à 40 pixels, à côté d'un chiffre écrit à la main. Formes simples et pleines, encre foncée.
- En attendant, ces deux icônes sont dessinées par le code : une silhouette, et deux chevrons « » ».
- Si les cases de gauche des tickets (`ticket_vehicule/`) étaient redessinées vides (sans texte imprimé), les icônes s'y poseraient mieux.

## 3. Les portraits (médaillons des passagers)

Les médaillons sur la carte sont maintenant plus grands, et cadrés sur le visage. Le jeu cherche la tête dans chaque buste : il la place à 45 % de la hauteur du dessin, au milieu des pixels dessinés à cette hauteur.

- Rien à refaire si les bustes gardent **la même composition** : tête en haut, épaules coupées en bas, comme `perso/1C.png` à `12C.png`.
- Un chapeau haut ou un chignon très haut décalent un peu le cadrage. Si un portrait est mal cadré, le réglage est `Reglages.MedaillonTete` (et `MedaillonHauteurVue` pour le zoom), ou bien le dessin peut être un peu moins haut.
