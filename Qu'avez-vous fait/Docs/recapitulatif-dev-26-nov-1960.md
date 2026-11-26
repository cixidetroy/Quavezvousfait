# Le bureau carbone — récap pour le dev : 1960 (26 novembre 2026)

*Décidé par Sophie le 24 et le 26 nov. 2026. Tout le détail (textes des dossiers, variantes, règles 2020) est dans « Le_Bureau_Carbone_GDD_1960_dossiers_v4.docx ». Les données sont dans « bureau-carbone-1960-donnees.json » (format à adapter au JSON du jeu). Les chiffres sont à tester : l'équilibrage se fera en jouant.*

## 1. Le calendrier (vaut aussi pour 1840)

| Lundi | Mardi | Mercredi | Jeudi | Vendredi | Week-end |
|---|---|---|---|---|---|
| Une ligne s'ouvre | Guichet | Guichet | Guichet | Événement de deck (l'ancien jeudi) | Fermé |

- 3 semaines, donc 9 jours de guichet. Une carte à ajouter chaque soir de guichet.
- Le lundi, le vendredi et le week-end, les délais, le banc et les véhicules avancent (comme les jours de pause actuels).
- **La ligne du lundi** : une par lundi, imposée, gratuite. Elle reste sur la carte pour la suite de la partie et pour l'époque suivante.
- Dates proposées : 1840 = guichet 3–5, 10–12, 17–19 mars ; 1960 = 8–10, 15–17, 22–24 mars.

## 2. Les mondes de 1960

À la fin de 1840, la cascade choisit le monde : Pollution → Essor (A), Étranger → Ouverture (B), sinon → Enracinement (C).

### Les 8 transports

| Transport | Terrain | Vitesse | Places | Coût | Fumée | A | B | C |
|---|---|---|---|---|---|---|---|---|
| Autocar | route | 2 | 6 | 2 F | 1 | ✓ | | ✓ |
| Voiture | route | 3 | 2 | 2 F | 1 | ✓ | ✓ | |
| Vélo | route | 1 | 1 | 1 F | 0 | ✓ | | ✓ |
| Car-ferry | mer | 2 | 6 | 2 F | 2 | ✓ | ✓ | |
| Train électrique | rail | 3 | 3 | 4 F | 0 | ✓ | ✓ | ✓ |
| Train de nuit | rail | 2 | 6 | 3 F | 0 | | ✓ | ✓ |
| Avion à réaction | air | 5 | 4 | 4 F | 3 | | ✓ | |
| Tram vicinal | tram | 2 | 4 | 1 F | 0 | | | ✓ |

Deux terrains nouveaux : **air** et **tram**.

### Le deck passe de 1840 à 1960

Chaque carte du deck de fin 1840 est remplacée selon le monde :

| Carte de 1840 | Essor (A) | Ouverture (B) | Enracinement (C) |
|---|---|---|---|
| Diligence | Autocar | Train de nuit | Autocar |
| Cavalier | Voiture | Voiture | Vélo |
| Messager | Vélo | Avion à réaction | Train électrique |
| Malle-poste | Autocar | Train électrique | Tram vicinal |
| Voilier | Car-ferry | Car-ferry | Train de nuit |
| Bateau à vapeur | Car-ferry | Car-ferry | Train de nuit |
| Train à vapeur | Train électrique | Train électrique | Tram vicinal |

Les améliorations, les Suies, les Primes et les cartes d'action passent telles quelles.

### La carte

- Base : la carte de 1840 (mêmes villes, mêmes tronçons, mêmes longueurs), plus les lignes ouvertes en 1840.
- Enracinement ajoute des tronçons de tram : Bruxelles–Anvers, Bruxelles–Gand, Anvers–Gand, Namur–Liège (longueur 2).
- Un tronçon qu'aucune carte du monde ne peut utiliser n'est pas affiché : pas de mer en Enracinement, pas d'air hors d'Ouverture, pas de tram hors d'Enracinement.
- Jours de trajet = longueur ÷ vitesse, arrondi au-dessus (comme en 1840).

### Les lignes du lundi

| Lundi | Essor (A) | Ouverture (B) | Enracinement (C) |
|---|---|---|---|
| Semaine 1 | Rail Bruxelles–Namur (2) | Air Bruxelles–Londres (5) + Bruxelles–Paris (5) | Rail Bruxelles–Namur (2) |
| Semaine 2 | Rail Bruxelles–Lille (3) | Rail Bruxelles–Lille (3) + Lille–Paris (4) | Tram Gand–Lille (2) |
| Semaine 3 | Rail Lille–Paris (4) | Rail Bruxelles–Namur (2) | Rail Bruxelles–Lille (3) + Lille–Paris (4) |

(Longueur entre parenthèses.)

## 3. Les dossiers

- **29 par monde** : 26 communs (01–29 sans 09, 13, 26) + 3 propres au monde (A1–A3, B1–B3, C1–C3). Ville, places, délai, billet, bonus et signature 2020 par monde : dans le JSON.
- **Variantes de jeu** : pour 9 dossiers communs, le monde change la ville, les places ou le délai. Quand le nombre de places change, nom, texte de guichet et issues changent ensemble (ex. 05 Verbruggen : 2 femmes en C).
- **Le premier jour** : A1, B1 et C1 apparaissent le mardi de la semaine 1. A1 et C1 ont 2 jours de délai, B1 a 3 jours (sinon seul l'avion arrive à temps).
- **Deux règles d'apparition** :
  - 05 Verbruggen en Ouverture : pas avant la semaine 2.
  - 11 Wouters en Enracinement : pas avant la semaine 3.
- **L'arc Dumont–Morel–Halleux (22–24)** : une seule résolution commune (ACCORD_AMÉNAGÉ > TRACÉ_IMPOSÉ > SURSIS), voir le GDD.

## 4. Le passage vers 2020 (règle de Sophie, v3)

- Chaque dossier a, par monde, une signature (un des 4 futurs) ou « neutre ».
- Score d'un futur = 2 × dossiers-signature arrivés à temps + bonus de pratique (1 point par semaine où le signal du futur est vérifié, 2 au plus). Les signaux sont dans le GDD, section 05.
- Égalité : le futur du dernier dossier-signature arrivé à temps, puis celui du dernier signal, sinon A → Accélérer, B → Commercer, C → Se suffire.
- Les compteurs restent internes. À la transition, une phrase factuelle explique la cause.

## 5. Ce qui a été vérifié par programme

- Les 35 dossiers peuvent arriver à temps, avec les règles d'apparition ci-dessus (en supposant la bonne carte en main).
- Chaque futur de 2020 a au moins 4 dossiers-signature jouables dès la semaine 1, dans chaque monde.

## Encore ouvert (ne pas coder pour l'instant)

- Choisir la ligne du lundi parmi plusieurs (pour l'instant : imposée).
- L'équilibrage de l'argent : polluer rapporte peu en 1960 (environ 1 F de plus). À régler après les tests.
- La rareté des cartes de 1960 (proposée : communes = vélo, voiture, autocar, tram ; rares = les autres).
- Les événements du vendredi propres à 1960.
