# Le bureau carbone — 2020 : transports et passage du deck (26 novembre 2026)

*Décidé par Sophie le 26 nov. 2026. Narration : « Le_Bureau_Carbone_2020_v4_1.md » (validée le 26 nov.). Les chiffres des cartes ne sont pas encore fixés. Données machine : `transports-2020.json` (même dossier).*

## Les 21 transports de 2020

Chaque monde a 5 cartes : 3 communes + 2 à lui.

- **Communes (9 mondes)** : vélo, autocar, train.
- **VI Ville insatiable** : capsule express, trottinette électrique.
- **VE Vestiges** : draisine, vieille voiture.
- **PJ Pays-jardin** : train à hydrogène, voilier-cargo.
- **ES Ère spatiale** : navette lunaire, monorail.
- **MM Monde-Marché** : jet privé, avion low-cost.
- **EM Europe mosaïque** : train de nuit européen, tram transfrontalier.
- **MV Musée vivant** : bateau à vapeur, train à vapeur.
- **AH Autarcie heureuse** : vélo-cargo, carriole à cheval.
- **ST Sous terre** : métro, ascenseur.

## Terrains et couleurs des tickets

| Terrain | Couleur | Cartes 2020 | Cartes 1960 |
|---|---|---|---|
| Rail | rouge #FD2731 | train, capsule express, train à hydrogène, train de nuit européen, train à vapeur, draisine, monorail | train électrique, train de nuit |
| Route | vert #648F3C | vélo, autocar, trottinette, vieille voiture, vélo-cargo, carriole | autocar, voiture, vélo |
| Eau | bleu #3C7C8F | voilier-cargo, bateau à vapeur | car-ferry |
| Air | violet #8E6BBF (nouveau) | jet privé, avion low-cost | avion à réaction |
| Tram | orange #F28C28 (nouveau) | tram transfrontalier | tram vicinal |
| Espace | bleu nuit #2B2D5C (nouveau) | navette lunaire | — |
| Galerie | brun #8B5A3C (nouveau) | métro, ascenseur | — |

Talon : même couleur éclaircie (55 % vers le blanc). Le monorail roule sur les tronçons de rail.

## Passage du deck de 1960 à 2020

Aussi dans `transports-2020.json` (même dossier) (`passage_deck_1960_2020`). Améliorations, Suies, Primes et actions passent telles quelles.

**Depuis Essor (A)**

| 1960 | VI | VE | PJ | ES |
|---|---|---|---|---|
| Autocar | autocar | autocar | autocar | autocar |
| Voiture | trottinette | vieille voiture | vélo | monorail |
| Vélo | trottinette | vélo | vélo | vélo |
| Car-ferry | autocar | autocar | voilier-cargo | navette lunaire |
| Train électrique | capsule express | draisine | train à hydrogène | train |

**Depuis Ouverture (B)**

| 1960 | MM | EM | ES | MV |
|---|---|---|---|---|
| Voiture | jet privé | tram transfrontalier | monorail | autocar |
| Car-ferry | autocar | autocar | navette lunaire | bateau à vapeur |
| Avion | avion low-cost | train de nuit européen | navette lunaire | autocar |
| Train de nuit | autocar | train de nuit européen | train | train à vapeur |
| Train électrique | train | train | train | train |

**Depuis Enracinement (C)**

| 1960 | AH | ST | PJ | MV |
|---|---|---|---|---|
| Autocar | autocar | autocar | autocar | autocar |
| Vélo | vélo-cargo | vélo | vélo | vélo |
| Train électrique | train | métro | train à hydrogène | train |
| Tram | carriole | ascenseur | train | train à vapeur |
| Train de nuit | train | train | train | train | PJ et MV venant d'Enracinement n'ont pas de bateau au départ (pas de mer en 1960 C).

**ES au jour 1** : le lundi de la semaine 1, la ligne lunaire s'ouvre et une navette est posée en haut de la pioche (même règle qu'en 1960).

## Pénalité de Suie (acceptée, à tester)
À la fin de 2020, chaque Suie restante retire 1 F au score final.

## À revoir plus tard (ne pas coder)
- Lundi et vendredi en 2020 (sauf la ligne lunaire d'ES en semaine 1).
- Billet, bonus (dont N18 en VI), chiffres des 21 cartes : équilibrage.
- Carte de 2020 : colonie lunaire, niveaux ST, Londres pour ES et EM.
