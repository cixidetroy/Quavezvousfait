# Prompt pour la session de dev — Le bureau carbone, 2020 : une carte, des lieux et un réseau par monde

*À coller tel quel dans la session Claude Code du projet Unity (dossier « Qu'avez-vous fait »). Préparé le 30 novembre 2026, d'après les décisions de Sophie du 29 et du 30 nov. Tout ce qu'il faut est dans ce prompt et dans les fichiers du bloc 0. À faire après `prompt-dev-1960-ecran-et-reseaux` (qui rend les villes et les tronçons propres à chaque monde) : si ce n'est pas encore fait, commence par son bloc 2.*

---

Tu travailles sur **Le bureau carbone** (Unity). 2020 tourne aujourd'hui sur une **carte de test** (celle de 1960 plus des ajouts, valeurs `PROVISOIRE` dans `Outils/2020/gen2020.ps1`). Cette session la remplace par **une carte, des lieux et un réseau propres à chacun des 9 mondes**, donne les **vrais chiffres** aux 21 cartes, met à jour le **passage du deck** et branche les **textes réécrits avec les lieux**. Sophie a tout rangé ; ne déplace rien. Ne pousse rien sans son accord.

## Bloc 0 — Les fichiers

| Emplacement | Rôle |
|---|---|
| `Docs/2020/reseaux_2020.json` | **Fait foi** : pour chaque monde (`vi`, `ve`, `pj`, `es`, `mm`, `em`, `mv`, `ah`, `st`), `roles` (clé de rôle → id du lieu) et `troncons` (a, b, terrain, longueur, lundi). |
| `Docs/2020/carte_coords_2020.json` | Pour chaque monde : l'image de carte, et pour chaque lieu son id, son **nom affiché**, son rôle (ville de la V4.1 qu'il remplace) et sa position **en pixels sur l'image 1672 × 941** (centre du monument). |
| `Docs/2020/transports-2020.json` | **Mis à jour le 30 nov.** : chiffres (vitesse, places, coût, fumée) et rareté des 21 cartes, et nouvelle table `passage_deck_1960_2020`. |
| `Docs/2020/textes_2020_lieux.json` | Pour chaque monde et chaque dossier, les champs dont le texte change (GUICHET, MAUVAISE VILLE…) : **le texte complet** qui remplace celui de la V4.1. |
| `Docs/2020/apercus/reseaux_2020_apercu.jpg` | Les 9 réseaux tracés sur leurs cartes (pour comparer avec ton écran). |
| `Resources/Provisoire/2020-illustre/carte/carte_<monde>.png` | Les 9 cartes (1672 × 941). |
| `Resources/Provisoire/2020-illustre/interface/vue/vue_<monde>_claire.png` / `_fumee.png` | Les vues par la vitrine (3:2), **les 9 mondes**. |
| `Resources/Provisoire/2020-illustre/<monde>/…` | Le guichet de chaque monde : `fond_bureau.png`, `interface/comptoir/comptoir.png` et `mur_hall.png`, `interface/fenetre/cadre.png`, `interface/deco/registre.png`, `horloge.png`, `tasse.png`, `objet.png`, `interface/panneaux/pancarte_demain.png` et `pancarte_oust.png`, `interface/ruban_2020.png`. **Tout existe, sauf `em/fond_bureau.png` et `em/interface/comptoir/`** (à venir sous ces noms). |
| `Resources/Provisoire/2020-illustre/perso/1C.png` … `36C.png`, `lina.png` | Les 36 visages de 2020 et celui de Lina. |

Règle inchangée : `Melissa/<même chemin>` d'abord, `Provisoire/` sinon ; ne jamais copier un fichier provisoire dans `Melissa/`.

## Bloc 1 — L'écran de 2020

- **Même disposition que l'écran illustré de 1840 et de 1960.** Seules les images changent.
- **Le style change selon le monde** (décision de Sophie) : les images d'un monde se cherchent dans cet ordre :
  1. `Provisoire/2020-illustre/<monde>/<chemin>` (le guichet de chaque monde) ;
  2. `Provisoire/2020-illustre/<chemin>` (cartes et vues, déjà là) ;
  3. `Provisoire/1960-illustre/<chemin>` (repli : le guichet de 1960 en attendant).
  Où `<chemin>` est le même que dans `1840-illustre/` (`fond_bureau.png`, `interface/comptoir/comptoir.png`…). Une image manquante ne doit jamais bloquer le jeu.
  Noms nouveaux en 2020 (voir `Docs/2020/prompts-assets-2020-guichet-gens.md`) : `interface/deco/registre.png` (le registre du monde, à la place de la machine à écrire de 1960 ; un clic l'ouvre), `interface/deco/objet.png` (décor), `interface/ruban_2020.png`.
- **Visages** : en 2020, les voyageurs tirent leur visage dans `Provisoire/2020-illustre/perso/1C.png` … `36C.png`, **mêmes types et même numérotation qu'en 1960** ; repli sur les visages de 1960 tant que ceux de 2020 manquent. **Lina (N10) a un visage fixé**, `perso/lina.png`, aussi dans ses épilogues.
- Carte : `carte/carte_<monde>.png`. Vue par la vitrine et écran de fin de journée : `interface/vue/vue_<monde>_claire` / `_fumee` (même règle claire / enfumée qu'en 1840 et 1960). Dans 5 mondes (VI, VE, PJ, MV, AH), la vitrine n'occupe que le tiers du haut de la vue et le mur du bas est plus grand : cadre la vitrine de l'écran de jeu sur la partie vitrée, pas sur le centre de l'image.
- **Légende** : seulement les terrains présents dans le monde (espace bleu nuit #2B2D5C, galerie brun #8B5A3C, air #8E6BBF, tram #F28C28).

## Bloc 2 — Les lieux et les réseaux

- **Supprime la carte de test** de 2020 (`PROVISOIRE_villes`, `PROVISOIRE_troncons`, la carte de 1960 reprise et ses lignes du lundi) : **le réseau de 2020 repart de zéro** dans chaque monde. Les lignes achetées ou ouvertes en 1960 ne passent pas en 2020 (décision de Sophie).
- **Clés des lieux** : garde la clé de rôle de la V4.1 (`bru`, `lie`, `gan`, `anv`, `nam`, `ost`, `lil`, `par`, `lon`) et `lun` pour la colonie lunaire, avec la table `roles` de `reseaux_2020.json`. Ainsi les dossiers, leurs variantes et la programmation suivent sans rien renommer ; seuls **le nom affiché et la position** changent par monde.
  - **ST : la sortie extérieure et Ostende ne font qu'un lieu, le Port d'en haut (`ost`)**. ST01 (Iris) va donc à `ost` ; supprime le nœud `sor`.
  - ST : N08 et N18 vont au **Niveau administratif** (`lie`), qui existe maintenant.
  - Mondes sans Londres : VI, VE, PJ, AH, ST (OB n'y vient pas).
- **Noms affichés** : le champ `nom` de `carte_coords_2020.json`. Dans les mondes aux villes réelles, il contient toujours la ville (« Gand · comté de Flandre », « Liège · centre de mission »…).
- **Positions** : en pixels sur 1672 × 941 → convertis en fraction de l'image. Affine à l'écran pour que le point tombe au pied du monument, sans chevaucher une étiquette.
- **Tronçons** : courbe de Bézier comme en 1840 et 1960. Deux tracés frôlent un autre lieu et doivent être bombés à la main : **EM Lille–Londres** (passe près d'Ostende) et **MM Liège Cargo–Londres** (traverse la carte). Les tronçons parallèles (route + rail, route + tram) doivent rester distincts.
- **Règle des tickets en 2020** : un ticket couvre **jusqu'à « vitesse » tronçons de son terrain** (comme aujourd'hui en 1960 et 2020 ; seul 1840 a `unTronconParTicket`). **Ne mets pas `unTronconParTicket` en 2020** : les réseaux ont été vérifiés avec cette règle ; avec un seul tronçon par ticket, plusieurs dossiers ne peuvent plus arriver à temps quand ils apparaissent un jeudi.
- **Lignes du lundi** (`lundi` dans `reseaux_2020.json`) : 0 = dès le début ; 1 = ligne offerte le lundi de la semaine 1, **avec son véhicule en haut de la pioche** (règle existante) ; 2 et 3 = lignes de ces lundis (même règle qu'en 1960 pour leur prix). Véhicule de la ligne de la semaine 1, par monde :

| Monde | Ligne de la semaine 1 | Véhicule en haut de la pioche |
|---|---|---|
| VI | rail Centre–Fonderie | capsule express |
| VE | rail Bruxelles–Namur (réouverture) | train |
| PJ | rail Bruxelles-Jardin–Verger | train à hydrogène |
| ES | espace Ostende–Lune (ligne lunaire) | navette lunaire (règle déjà codée : ne la donne pas deux fois) |
| MM | air Bruxelles–Londres | avion low-cost |
| EM | rail Bruxelles–Liège | train |
| MV | rail Bruxelles–Namur (ligne à vapeur) | train à vapeur |
| AH | rail Bourg–Coopérative + Coopérative–Grande Ville (deux tronçons, une seule ligne) | train |
| ST | galerie Place–Galeries anciennes (percement) | métro |

- **La ligne lunaire part maintenant d'Ostende (le port spatial)**, plus de Bruxelles.
- **Contrôle au chargement** : si un dossier va vers un lieu absent du monde, ou si un tronçon cite un lieu inconnu, écris-le dans la console (sans planter).

## Bloc 3 — Les cartes et le passage du deck

- Remplace le bloc `PROVISOIRE_cartes` par les chiffres et la rareté de `transports-2020.json` (`vitesse`, `places`, `cout`, `fumee`, `rarete`). Garde les améliorations A et B actuelles. Retire la mention PROVISOIRE de ces valeurs (elles restent à tester, mais elles sont choisies).
- Rareté : dans chaque monde, une des deux cartes propres est **commune**, l'autre **rare** (voir le JSON).
- **Passage du deck** : applique la nouvelle table `passage_deck_1960_2020`. 10 conversions ont changé pour que le deck d'arrivée roule sur le réseau de son monde (ex. ES depuis B n'arrive plus avec 4 navettes ; ST arrive avec des ascenseurs au lieu de trains inutilisables).
- **Billets** : toujours ceux de test (2 F par place ; 0 F pour N10 et N21).

## Bloc 4 — Les textes

- Pour chaque monde, **remplace le champ indiqué par le texte de `textes_2020_lieux.json`** (après avoir appliqué la variante de jeu : ville, places, fenêtre). Ces textes intègrent déjà les variantes de ville ; les substitutions « à Lille » → « à Liège », « concours de Namur » → « concours de Liège » de `gen2020-textes.json` deviennent inutiles pour ces champs.
- Garde la règle « demain » → « dans deux jours » quand la fenêtre passe à 3.
- VE, ES, EM, MV gardent les vrais noms de villes dans les textes ; MM ne change que Lille (Euralille) et Paris (la Défense).
- **L'arc « Le corridor de Liège »** : nomme-le d'après le lieu `lie` du monde (« Le corridor de la Fonderie », « … du Niveau administratif », « … de la Forge », « … de Val-de-Meuse », « … de Liège » ailleurs).
- **Échos qui citent une ville du passé** (`gen2020-textes.json`, rubrique `echos`) : « les Conti ont rejoint Liège » (1960), « affiche de 1960 : … à Paris » (1960), « les Janssens ont atteint Londres » (1840). Depuis le 29 nov., **les villes de 1960 dépendent du monde de 1960** (table de `prompt-dev-1960-ecran-et-reseaux`, bloc 3 : par exemple Liège → Charleroi en Essor, Luxembourg en Ouverture, Louvain en Enracinement). L'écho doit nommer la ville **de l'époque et du monde où le dossier a réellement eu lieu** (lis l'origine A, B ou C). Les échos de 1840 gardent les villes de 1840.
- La note DEV de la V4.1 sur AH01 (« Paris accessible par le rail hérité d'Enracinement ») est caduque : la Grande Ville est desservie par la ligne de la semaine 1 et par la route du Marché.

## Bloc 5 — Le robot

Mets à jour le test des dossiers de 2020 : pour chaque monde (et chaque origine pour PJ, ES, MV), chaque dossier disponible doit pouvoir arriver à temps, avec la bonne carte en main et les règles du jeu (un ticket = jusqu'à « vitesse » tronçons de son terrain ; jours = longueur cumulée ÷ vitesse, arrondi au-dessus ; arrivée = soir du départ + jours − 1 ; échéance = apparition + fenêtre − 1 ; correspondance seulement un jour de guichet ; assez de places ; ligne du lundi à partir de son lundi). Jours d'apparition : dossier exclusif au jour 2 ; N16 et N17 jours 9–11 ; N18 jours 16–18 ; Lina jour 18 ; N21 en MM jour 2 ; les autres n'importe quel jour de guichet.

Résultats attendus (calculés de notre côté) : **tous les dossiers sont possibles dans les 9 mondes, et à temps quel que soit leur jour d'apparition** (23 dossiers par monde, 25 pour PJ, ES et MV en comptant les deux dossiers d'origine). Si ton test trouve autre chose, dis lequel et pourquoi plutôt que de changer les réseaux.

## À la fin

- Une capture de 2020 dans chacun des 9 mondes (F5 permet de choisir le monde et l'origine).
- Un récap court sur le modèle des précédents : ce qui est branché, les choix faits en codant, ce qui manque (vues et guichets des mondes, billets), et les phrases qui te semblent bizarres.
