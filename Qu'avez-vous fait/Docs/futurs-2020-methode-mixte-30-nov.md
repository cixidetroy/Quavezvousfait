# Le choix du futur de 2020 : la méthode mixte (30 nov., soir)

Fait d'après le prompt « le choix du futur de 2020 » validé par Sophie.

## Ce qui a changé dans le jeu

- **Les 5 signaux** : Conquérir `etranger-4`, Démanteler `peu-de-fumee`, Commercer `international-rentable-3`, S'abriter `oust`, Préserver `lent-propre-5`. Ils sont comptés par semaine (`GameState.WeekCounts`).
- **La méthode mixte** est dans `Futures.DecideMixte`. Elle s'applique dès qu'un futur a une `moyenne` dans le JSON.
- **Les seuils et les moyennes** sont dans `Outils/1960/gen1960-textes.json`, que le générateur recopie dans le JSON du jeu.
- **Tests** : `FuturesMixteTests` vérifie chaque signal (un cas qui l'allume, un qui ne l'allume pas), un cas gagnant par futur et par monde, et un cas d'égalité. Les anciens tests sont adaptés.

## Mesures (simulateur, 80 parties par robot, 1960 monde par monde)

Mêmes chiffres que ceux du prompt : le jeu fait bien ce qui a été calculé. Le signe ⚠ marque un futur sous 15 % ou au-dessus de 45 %.

### Avec la règle d'avant
### Essor
| Futur | Pressé | Soigneux | Casanier | Scrupuleux | Voyageur | Les 5 |
|---|---|---|---|---|---|---|
| Accélérer | 4 % | 1 % | 4 % | 1 % | 13 % | **5 %** ⚠ moins de 15 % |
| Démanteler | 4 % | 10 % | 13 % | 10 % | 19 % | **11 %** ⚠ moins de 15 % |
| Réparer | 91 % | 88 % | 84 % | 88 % | 49 % | **80 %** ⚠ plus de 45 % |
| Conquérir | 1 % | 1 % | 0 % | 1 % | 20 % | **5 %** ⚠ moins de 15 % |

### Ouverture
| Futur | Pressé | Soigneux | Casanier | Scrupuleux | Voyageur | Les 5 |
|---|---|---|---|---|---|---|
| Commercer | 8 % | 20 % | 3 % | 20 % | 5 % | **11 %** ⚠ moins de 15 % |
| Cohabiter | 65 % | 74 % | 65 % | 74 % | 60 % | **68 %** ⚠ plus de 45 % |
| Explorer | 6 % | 0 % | 0 % | 0 % | 24 % | **6 %** ⚠ moins de 15 % |
| Exposer | 21 % | 6 % | 33 % | 6 % | 11 % | **16 %** |

### Enracinement
| Futur | Pressé | Soigneux | Casanier | Scrupuleux | Voyageur | Les 5 |
|---|---|---|---|---|---|---|
| Se suffire | 61 % | 58 % | 70 % | 58 % | 50 % | **59 %** ⚠ plus de 45 % |
| S’abriter | 0 % | 0 % | 5 % | 0 % | 6 % | **2 %** ⚠ moins de 15 % |
| Replanter | 0 % | 0 % | 0 % | 0 % | 0 % | **0 %** ⚠ moins de 15 % |
| Préserver | 39 % | 43 % | 25 % | 43 % | 44 % | **39 %** |


### Avec la méthode mixte
#### Essor
| Futur | Pressé | Soigneux | Casanier | Scrupuleux | Voyageur | Les 5 |
|---|---|---|---|---|---|---|
| Accélérer | 9 % | 0 % | 53 % | 0 % | 43 % | **21 %** |
| Démanteler | 4 % | 85 % | 9 % | 85 % | 15 % | **40 %** |
| Réparer | 49 % | 0 % | 36 % | 0 % | 4 % | **18 %** |
| Conquérir | 39 % | 15 % | 3 % | 15 % | 39 % | **22 %** |

#### Ouverture
| Futur | Pressé | Soigneux | Casanier | Scrupuleux | Voyageur | Les 5 |
|---|---|---|---|---|---|---|
| Commercer | 18 % | 55 % | 10 % | 55 % | 10 % | **30 %** |
| Cohabiter | 10 % | 29 % | 13 % | 29 % | 33 % | **23 %** |
| Explorer | 45 % | 0 % | 39 % | 0 % | 50 % | **27 %** |
| Exposer | 28 % | 16 % | 39 % | 16 % | 8 % | **21 %** |

#### Enracinement
| Futur | Pressé | Soigneux | Casanier | Scrupuleux | Voyageur | Les 5 |
|---|---|---|---|---|---|---|
| Se suffire | 45 % | 20 % | 20 % | 20 % | 18 % | **25 %** |
| S’abriter | 5 % | 49 % | 10 % | 49 % | 10 % | **25 %** |
| Replanter | 9 % | 1 % | 60 % | 1 % | 63 % | **27 %** |
| Préserver | 41 % | 30 % | 10 % | 30 % | 10 % | **24 %** |


## 2020 à la suite (400 parties)

| Monde de 2020 | Règle d'avant | Méthode mixte |
|---|---|---|
| Musée vivant |  33 %  |  28 %  |
| Pays-jardin |  23 %  |  19 %  |
| Ville insatiable |  2 %  |  15 %  |
| Ère spatiale |  4 %  |  13 %  |
| Monde-Marché |  1 %  |  13 %  |
| Autarcie heureuse |  6 %  |  7 %  |
| Europe mosaïque |  31 %  |  4 %  |
| Sous terre |  0 %  |  3 %  |
| Monde des vestiges |  0 % |  0 % |

**Ce qui reste :**
- Plus aucun futur de 1960 n'est sous 15 % ni au-dessus de 45 % ; Démanteler est le plus haut (40 %).
- En 2020, à la suite : Monde des vestiges n'est jamais atteint, Sous terre et Europe mosaïque très rarement (3 et 4 %). Raison : ils viennent d'Essor (Démanteler) et d'Enracinement (S'abriter), et les robots « propres » de 1840 vont rarement dans ces mondes de 1960.
- Le Soigneux et le Scrupuleux jouent pareil en 1960 (mêmes chiffres).

## Les 12 phrases de transition (proposées, pas dans le jeu)

Elles citent les critères atteints du futur choisi. Entre crochets : les noms des dossiers-signature arrivés à temps, comme aujourd'hui.

| Monde | Futur | Phrase proposée |
|---|---|---|
| Essor | Accélérer | « Vous finissez 1960 avec beaucoup de Suie : la vitesse a compté plus que l'air. » |
| | Démanteler | « Vos trajets ont peu fumé trois semaines sur trois, et vous finissez sans Suie. » |
| | Réparer | « Vous avez mené à temps [noms], fait partir des trajets propres en retirant de la Suie, et la plupart de vos voyageurs sont arrivés à l'heure. » |
| | Conquérir | « Vous avez mené à temps [noms], conduit beaucoup de voyageurs à l'étranger plusieurs semaines, et servi plus de dix voyageurs hors de Belgique. » |
| Ouverture | Commercer | « Vous avez mené à temps [noms], fait plusieurs voyages internationaux rentables par semaine, et les billets ont bien rempli la caisse. » |
| | Cohabiter | « Vous avez mené à temps [noms], fait voyager ensemble des inconnus chaque semaine, et vous n'avez renvoyé personne. » |
| | Explorer | « Vous avez mené à temps [noms], fait décoller des avions chaque semaine, et vous finissez avec beaucoup de Suie. » |
| | Exposer | « Vous avez mené à bon port [noms], des projets de culture et de patrimoine, et la plupart de vos voyageurs sont arrivés à l'heure. » |
| Enracinement | Se suffire | « Vous avez peu dépensé en frais : on a voyagé sobrement, près de chez soi. » |
| | S'abriter | « Vous avez renvoyé des voyageurs chaque semaine, et les billets ont peu rapporté : on s'est replié sur soi. » |
| | Replanter | « Vous avez fait partir des trajets propres et retiré de la Suie du deck. » |
| | Préserver | « Vous avez fait partir beaucoup de trajets lents et propres chaque semaine, et presque tous vos voyageurs sont arrivés à l'heure. » |

En attendant ta relecture, le jeu garde la phrase d'aujourd'hui. Attention, deux phrases actuelles ne collent plus aux nouveaux signaux :
- S'abriter n'a pas de phrase : il affiche « Aucun voyage n'a infléchi… » ;
- Préserver dit encore « fait rouler le tram vicinal ».
