# Le bureau carbone — écran d'accueil : consigne pour Claude Code

*Écrite le 23 novembre 2026, d'après la maquette validée par Sophie (« idée 1 · le bureau vu d'en haut »). Les images viennent de Melissa.*

## Ce qu'on te demande

Créer l'écran d'accueil du jeu dans Unity, en reproduisant `reference-accueil-1920x1080.png` (dans ce dossier).

**Avant de coder :**
- Regarde comment le projet est organisé : les scènes existantes, le système d'interface utilisé (UGUI ou UI Toolkit), l'usage de TextMeshPro.
- Montre ton plan à Sophie et **attends qu'elle valide** avant de modifier quoi que ce soit.
- Ne supprime ni ne remplace aucun fichier existant.

## Les fichiers (dans `Assets/BureauCarbone/Resources/Melissa/accueil/`)

| Fichier | Contenu |
|---|---|
| `reference-accueil-1920x1080.png` | L'écran fini, pour comparer. |
| `sprites/carte-encre.png` | La carte de Melissa passée à l'encre (terre couleur papier, mer grise), recadrée. |
| `sprites/ticket-cavalier-tampon.png` | Ticket du cavalier, tampon « Bruxelles → Namur, 4 mars 1840 » déjà imprimé sur le talon. |
| `sprites/ticket-diligence-tampon.png` | Ticket de la diligence, tampon « Bruxelles → Liège, 3 mars 1840 ». |
| `sprites/ticket-train-tampon.png` | Ticket du train, tampon « Bruxelles → Anvers, 2 mars 1840 ». |
| `sprites/tampon-credits.png` | Le tampon « CRÉDITS » (rectangle à double trait), à poser sur la tasse. |
| `sprites/tasse.png` | La tasse de Melissa, recadrée. |
| `polices/` | Caveat (Regular, Bold) et IM FELL English (Regular, Italic), licence OFL (fichiers OFL joints). |

Les sprites sont **droits** (sans rotation ni ombre) : la rotation et l'ombre se font dans Unity. Les tickets sont à 2 fois leur taille d'affichage, pour rester nets. Les images d'origine de Melissa (calques 1920 × 1080) restent dans le dossier parent, non modifiées.

## La mise en page (référence 1920 × 1080)

Canvas Scaler : « Scale With Screen Size », 1920 × 1080. Fond uni **#D8D0BD**.

Positions = **centre** de l'élément. « Depuis le haut à gauche » en pixels d'écran ; « anchoredPosition » pour une ancre et un pivot au centre. Rotation = valeur Z dans Unity (positive = sens inverse des aiguilles d'une montre).

Ordre d'affichage, du fond vers le dessus :

| # | Élément | Fichier | Taille affichée (px) | Centre depuis haut-gauche | anchoredPosition | Rotation Z |
|---|---|---|---|---|---|---|
| 1 | Ticket cavalier | ticket-cavalier-tampon.png | 456 × 172 | 1608 ; 129 | 648 ; 411 | −7° |
| 2 | Carte | carte-encre.png | 1080 × 635 | 624 ; 425 | −336 ; 115 | +2° |
| 3 | Ticket diligence | ticket-diligence-tampon.png | 504 × 190 | 300 ; 863 | −660 ; −323 | −5° |
| 4 | Ticket train | ticket-train-tampon.png | 480 × 181 | 804 ; 918 | −156 ; −378 | +7° |
| 5 | Tasse | tasse.png | 204 × 233 | 1734 ; 884 | 774 ; −344 | 0° |
| 6 | Tampon « CRÉDITS » | tampon-credits.png | 146 × 49 | 1699 ; 925 | 739 ; −385 | +38° |
| 7 | Titre | texte | 624 × 237 | 1524 ; 419 | 564 ; 121 | 0° |
| 8 | Sous-titre | texte | 436 × 40 | 1524 ; 574 | 564 ; −34 | 0° |
| 9 | Bouton « Ouvrir le guichet » | texte + fond | 430 × 91 | 1524 ; 690 | 564 ; −150 | 0° |

**Ombres portées** (ombre nette, sans flou, comme un papier posé) :
- Tickets : décalage 3,6 px à droite et 6 px vers le bas, noir à 20 %.
- Carte : décalage 4,8 px à droite et 7,2 px vers le bas, noir à 18 %.
- Tasse et tampon : pas d'ombre.

Le tampon « CRÉDITS » est déjà semi-transparent dans son image (85 %).

## Les textes

| Élément | Texte | Police | Taille | Couleur | Détails |
|---|---|---|---|---|---|
| Titre | Le bureau carbone | Caveat Bold | 125 px | #1A1714 | Centré, sur 2 lignes (« Le bureau » / « carbone »), interligne 0,95. |
| Sous-titre | Agence Vandermeulen · Bruxelles, 1840 | IM FELL English Italic | 31 px | #3A342A | Centré. |
| Bouton | Ouvrir le guichet | Caveat Bold | 55 px | #1A1714 | Voir ci-dessous. |

**Le bouton** : fond **#F3DF9A**, bord 3,6 px **#1A1714**, coins arrondis 19 px, marges intérieures 7 px en haut et en bas, 58 px à gauche et à droite. Ombre pleine **#1A1714** décalée de 3,6 px à droite et 4,8 px vers le bas.

## Ce qui se passe

| Élément | Au clic | Au survol |
|---|---|---|
| Bouton « Ouvrir le guichet » | Lance la partie : charge la scène de jeu qui existe déjà (à retrouver dans le projet). | *Proposition, à valider par Sophie :* le bouton s'enfonce (il descend de 3 px et son ombre disparaît). |
| Tampon « CRÉDITS » | Ouvre un panneau de crédits. Il n'existe pas encore : crée un panneau vide avec un bouton pour le fermer, Sophie écrira le texte. | *Proposition :* le tampon fonce un peu (opacité 100 %). |
| Tickets, carte, tasse | Rien : c'est du décor. | Rien. |

**À ne pas mettre** : pas de bouton « Jouer », pas de texte « Tout se joue à la souris », pas de boutons sur les tickets. Dans la partie, la tasse sert de bouton « Finir la journée », mais à l'accueil, elle ne doit pas être cliquable.

## Encore ouvert (ne rien inventer)

- Une fumée animée au-dessus de la tasse a été envisagée, puis retirée de la maquette : ne pas l'ajouter.
- Les options (son, etc.) et un bouton « Quitter » ne sont pas décidés.
- Le texte des crédits est à écrire.
