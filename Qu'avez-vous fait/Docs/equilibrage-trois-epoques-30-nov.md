# Équilibrage : les trois époques jouées par les robots (nuit du 30 nov.)

*Rien n'a été changé dans le jeu : ce sont des mesures et des propositions. C'est toi qui décides.*

Outil : `Outils/simulateur/Epoques.cs`. Il fait jouer les 5 robots du grand test (Pressé, Soigneux, Casanier, Scrupuleux, Voyageur) avec les vraies règles du jeu. Il joue de deux façons :
- **à la suite** : 1840, puis le monde de 1960 où mène la partie, puis le monde de 2020. L'argent, le deck et la Suie passent d'une époque à l'autre ;
- **chaque monde seul**, en partant de zéro.

Il y a 200 parties par robot (1 000 à la suite), plus 200 par robot pour chacun des 3 mondes de 1960 et des 12 cas monde × origine de 2020. Toutes les époques suivent les règles de 1840 : un ticket = un tronçon. Les billets de 2020 sont encore ceux de test (2 F par place).

Les tableaux complets sont à la fin.

## Ce qui ressort

1. **La Suie s'accumule d'une époque à l'autre et écrase le score final de 2020.**
   - Les robots qui prennent des tickets qui fument finissent 1840 avec environ 5 Suie, 1960 avec environ 16, et 2020 avec 20 à 50 (Musée vivant et Monde-Marché : 45 à 50).
   - À 1 F de pénalité par Suie, leur score final est presque toujours négatif : de −12 à −47 F.
   - Les robots « propres » (Soigneux, Scrupuleux) finissent à +3 à +31 F.
   - Message très net : en l'état, polluer fait perdre la partie de 2020.

2. **2020 rapporte deux fois moins que 1960.**
   - Billets encaissés par partie : 35 à 60 F en 2020, contre 75 à 105 F en 1960 et 65 à 103 F en 1840.
   - La cause, ce sont les billets de test de 2020 (2 F par place). Ce sont les prochains chiffres à fixer.

3. **Les mondes de 2020 n'ont pas tous la même difficulté.** Voyageurs à l'heure, en moyenne des 5 robots, chaque monde joué seul :
   - **Sous terre : 99 %**, aucun blocage. C'est beaucoup trop facile.
   - **Autarcie heureuse : 92 %** ; Europe mosaïque : 85 %.
   - Ère spatiale, Ville insatiable, Musée vivant : 77 à 80 %.
   - Pays-jardin : 70 % (les frais y sont élevés : 49 F de frais pour 41 F de billets).
   - **Monde des vestiges : 65 %** ; **Monde-Marché : 55 %**. Ce sont les plus durs.

4. **1960 Ouverture coûte cher aux joueurs propres.**
   - Le Soigneux et le Scrupuleux y refusent environ 12 voyageurs par partie. Ils ne prennent pas l'avion, qui fume, et Tokyo, New York et Rio n'ont que l'avion.
   - Résultat : 57 % à l'heure, contre 83 % en Enracinement.
   - C'est peut-être voulu : s'ouvrir au monde coûte de la Suie.

5. **La cascade de 1960 n'envoie presque jamais en Enracinement.**
   - Sur 1 000 parties à la suite : Essor 507, Ouverture 483, **Enracinement 10**.
   - Les robots qui fument vont en Essor, les propres en Ouverture.
   - C'était déjà noté le 29 nov. (équilibrage de 1840) : les seuils du choix du monde sont à revoir si Enracinement doit être un vrai résultat.

6. **En 2020, les propres finissent presque tous en Europe mosaïque** (393 parties sur 400). Les autres se répartissent surtout entre Pays-jardin et Ère spatiale. Les 4 futurs de chaque monde de 1960 ne sont donc pas tous atteints.

7. **L'argent est toujours très bas à la fin de chaque époque** (3 à 15 F). Les robots dépensent tout à la boutique. Un joueur humain épargnera peut-être plus, mais la caisse n'est jamais confortable.

## Propositions (à décider)

| # | Proposition | Pourquoi | Effet attendu |
|---|---|---|---|
| A | Fixer les billets de 2020 : environ 3 F par place, comme 1960 | 2020 rapporte deux fois moins (point 2) | Des revenus semblables à 1960 |
| B | Que la Suie ne passe pas en entier d'une époque à l'autre : par exemple, la moitié (arrondie au-dessous) | La Suie de 1840 et de 1960 écrase le score de 2020 (point 1) | Des scores de 2020 entre −10 et +20 au lieu de −47 |
| C | Ou bien : la pénalité de fin à 1 F pour 2 Suie | Même raison, sans toucher aux decks | Pareil, plus simple |
| D | Rendre Sous terre plus dur : retirer un tronçon de galerie, ou allonger le Puits et les Profondeurs | 99 % à l'heure (point 3) | Revenir vers 80 % |
| E | Rendre Monde-Marché un peu plus facile : une route de plus | 55 % à l'heure (point 3) | Revenir vers 70 % |
| F | Revoir les seuils de la cascade de 1960 pour qu'Enracinement arrive | 1 % des parties (point 5) | Un tiers des parties par monde |
| G | Laisser Ouverture tel quel | Le choix « monde ouvert = avion = Suie » est lisible (point 4) | – |

Je n'ai rien appliqué. Dis-moi lesquelles tu veux essayer : je les mesure avant de les mettre dans le jeu.

## Pour relancer

Depuis le dossier du projet, compiler avec `csc` comme dans `build.sh`, en ajoutant `Epoques.cs` et `-main:BureauCarbone.Sim.EpoquesMain`. Puis :
`sim-epoques.exe Assets/BureauCarbone/Resources/bureau-carbone-v0.json 200 resultat.md`
Le calcul prend environ 30 secondes.

## Les tableaux complets


Règles de 1840 partout (un ticket = un tronçon). Billets de 2020 : ceux de test (2 F par place). Par ligne : moyenne par partie.

### 1. Les trois époques à la suite (l'argent et le deck passent)

| Époque et monde | Robot | Parties | Argent au début | Argent à la fin | Billets | Frais | Achats | À l'heure | En retard | Refus subis | Refus choisis | Suie à la fin | Blocages | dont faute d'argent |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1840 | Casanier | 200 | 3 F | 6 F | 65 | -42 | 44 | 65 % | 2 % | 3,4 | 5,9 | 5,4 | 7,5 | 2,7 |
| 1840 | Pressé | 200 | 3 F | 7 F | 82 | -52 | 51 | 69 % | 3 % | 7,9 | 0,0 | 6,6 | 17,9 | 4,3 |
| 1840 | Scrupuleux | 200 | 3 F | 10 F | 69 | -53 | 33 | 65 % | 2 % | 4,5 | 4,9 | 0,0 | 13,2 | 1,5 |
| 1840 | Soigneux | 200 | 3 F | 12 F | 77 | -57 | 35 | 71 % | 2 % | 5,3 | 2,2 | 0,0 | 15,9 | 1,7 |
| 1840 | Voyageur | 200 | 3 F | 7 F | 103 | -56 | 67 | 71 % | 2 % | 7,0 | 0,5 | 5,2 | 15,6 | 4,4 |
| 1960 Enracinement | Casanier | 6 | 8 F | 7 F | 107 | -42 | 91 | 84 % | 5 % | 2,2 | 1,0 | 9,0 | 6,3 | 0,8 |
| 1960 Enracinement | Scrupuleux | 1 | 13 F | 27 F | 104 | -42 | 72 | 86 % | 0 % | 0,0 | 4,0 | 0,0 | 4,0 | 0,0 |
| 1960 Enracinement | Soigneux | 3 | 14 F | 28 F | 106 | -45 | 73 | 87 % | 0 % | 0,0 | 3,7 | 0,0 | 3,7 | 0,0 |
| 1960 Essor | Casanier | 164 | 9 F | 8 F | 90 | -39 | 76 | 67 % | 1 % | 4,1 | 5,0 | 15,4 | 8,5 | 0,9 |
| 1960 Essor | Pressé | 183 | 9 F | 7 F | 101 | -51 | 77 | 75 % | 1 % | 6,9 | 0,0 | 15,9 | 15,9 | 1,7 |
| 1960 Essor | Voyageur | 160 | 10 F | 7 F | 89 | -42 | 73 | 64 % | 2 % | 8,9 | 1,1 | 15,8 | 18,9 | 1,5 |
| 1960 Ouverture | Casanier | 30 | 9 F | 7 F | 81 | -45 | 62 | 56 % | 3 % | 3,8 | 8,0 | 14,3 | 9,0 | 1,1 |
| 1960 Ouverture | Pressé | 17 | 10 F | 10 F | 106 | -54 | 77 | 67 % | 3 % | 8,8 | 0,0 | 17,8 | 20,3 | 1,9 |
| 1960 Ouverture | Scrupuleux | 199 | 13 F | 14 F | 76 | -44 | 55 | 57 % | 0 % | 0,0 | 12,3 | 0,0 | 13,0 | 0,4 |
| 1960 Ouverture | Soigneux | 197 | 15 F | 15 F | 75 | -43 | 57 | 57 % | 0 % | 0,0 | 12,4 | 0,0 | 13,2 | 0,5 |
| 1960 Ouverture | Voyageur | 40 | 9 F | 7 F | 98 | -53 | 70 | 64 % | 4 % | 9,4 | 0,0 | 15,2 | 19,4 | 2,1 |
| 2020 Autarcie heureuse (depuis C) | Casanier | 2 | 10 F | 4 F | 46 | -26 | 50 | 81 % | 2 % | 0,5 | 3,0 | 16,0 | 3,0 | 0,0 |
| 2020 Ère spatiale (depuis A) | Pressé | 2 | 19 F | 1 F | 47 | -50 | 40 | 86 % | 0 % | 3,0 | 0,0 | 29,5 | 8,0 | 0,5 |
| 2020 Ère spatiale (depuis A) | Voyageur | 35 | 10 F | 3 F | 48 | -41 | 39 | 79 % | 1 % | 3,8 | 0,6 | 22,9 | 10,3 | 1,3 |
| 2020 Ère spatiale (depuis B) | Voyageur | 2 | 5 F | 4 F | 36 | -40 | 21 | 59 % | 0 % | 8,5 | 0,5 | 15,5 | 18,0 | 4,5 |
| 2020 Europe mosaïque (depuis B) | Casanier | 27 | 10 F | 4 F | 42 | -26 | 47 | 61 % | 2 % | 6,2 | 2,0 | 18,4 | 11,9 | 0,4 |
| 2020 Europe mosaïque (depuis B) | Pressé | 13 | 13 F | 3 F | 42 | -30 | 45 | 61 % | 1 % | 8,4 | 0,0 | 19,2 | 15,3 | 0,2 |
| 2020 Europe mosaïque (depuis B) | Scrupuleux | 197 | 17 F | 11 F | 59 | -32 | 58 | 94 % | 1 % | 1,1 | 0,0 | 0,0 | 2,6 | 0,0 |
| 2020 Europe mosaïque (depuis B) | Soigneux | 196 | 18 F | 10 F | 59 | -31 | 60 | 95 % | 1 % | 1,1 | 0,0 | 0,0 | 2,7 | 0,1 |
| 2020 Europe mosaïque (depuis B) | Voyageur | 27 | 11 F | 3 F | 42 | -29 | 45 | 61 % | 1 % | 7,8 | 0,4 | 18,5 | 16,0 | 0,4 |
| 2020 Monde des vestiges (depuis A) | Casanier | 1 | 17 F | 8 F | 36 | -32 | 37 | 64 % | 5 % | 5,0 | 2,0 | 30,0 | 10,0 | 0,0 |
| 2020 Monde des vestiges (depuis A) | Pressé | 2 | 14 F | 3 F | 37 | -30 | 43 | 61 % | 7 % | 6,5 | 0,0 | 33,0 | 14,5 | 0,5 |
| 2020 Monde des vestiges (depuis A) | Voyageur | 11 | 10 F | 4 F | 41 | -36 | 36 | 68 % | 1 % | 6,1 | 0,5 | 25,7 | 12,6 | 0,5 |
| 2020 Monde-Marché (depuis B) | Pressé | 2 | 13 F | 4 F | 42 | -34 | 41 | 74 % | 0 % | 5,5 | 0,0 | 49,5 | 11,0 | 0,0 |
| 2020 Monde-Marché (depuis B) | Soigneux | 1 | 22 F | 3 F | 32 | -28 | 47 | 67 % | 0 % | 0,0 | 7,0 | 0,0 | 7,0 | 0,0 |
| 2020 Monde-Marché (depuis B) | Voyageur | 1 | 14 F | 1 F | 50 | -32 | 55 | 82 % | 0 % | 3,0 | 1,0 | 30,0 | 7,0 | 0,0 |
| 2020 Musée vivant (depuis B) | Casanier | 3 | 10 F | 9 F | 51 | -29 | 48 | 83 % | 2 % | 1,7 | 1,7 | 44,0 | 4,3 | 0,0 |
| 2020 Musée vivant (depuis B) | Pressé | 2 | 12 F | 1 F | 54 | -34 | 55 | 86 % | 2 % | 2,5 | 0,0 | 48,5 | 5,0 | 0,0 |
| 2020 Musée vivant (depuis B) | Scrupuleux | 2 | 15 F | 3 F | 52 | -34 | 54 | 86 % | 0 % | 0,5 | 2,5 | 0,0 | 4,0 | 0,0 |
| 2020 Musée vivant (depuis B) | Voyageur | 10 | 10 F | 3 F | 56 | -35 | 52 | 88 % | 0 % | 2,5 | 0,2 | 46,5 | 5,3 | 0,6 |
| 2020 Musée vivant (depuis C) | Casanier | 4 | 10 F | 4 F | 59 | -32 | 57 | 92 % | 0 % | 1,3 | 0,5 | 38,3 | 2,5 | 0,0 |
| 2020 Musée vivant (depuis C) | Scrupuleux | 1 | 30 F | 31 F | 56 | -28 | 51 | 86 % | 0 % | 1,0 | 2,0 | 0,0 | 4,0 | 0,0 |
| 2020 Musée vivant (depuis C) | Soigneux | 3 | 31 F | 4 F | 46 | -35 | 61 | 83 % | 0 % | 0,7 | 3,0 | 0,0 | 4,3 | 0,3 |
| 2020 Pays-jardin (depuis A) | Casanier | 152 | 11 F | 3 F | 36 | -38 | 30 | 59 % | 4 % | 6,2 | 1,8 | 20,8 | 13,3 | 1,5 |
| 2020 Pays-jardin (depuis A) | Pressé | 176 | 10 F | 3 F | 43 | -54 | 20 | 70 % | 3 % | 6,0 | 0,0 | 18,8 | 13,6 | 4,4 |
| 2020 Pays-jardin (depuis A) | Voyageur | 100 | 10 F | 3 F | 38 | -41 | 28 | 60 % | 3 % | 7,6 | 0,2 | 21,0 | 16,5 | 2,5 |
| 2020 Ville insatiable (depuis A) | Casanier | 11 | 10 F | 4 F | 53 | -43 | 41 | 83 % | 2 % | 1,3 | 1,9 | 29,3 | 3,5 | 1,1 |
| 2020 Ville insatiable (depuis A) | Pressé | 3 | 5 F | 2 F | 48 | -51 | 24 | 77 % | 2 % | 4,7 | 0,0 | 32,7 | 11,0 | 6,7 |
| 2020 Ville insatiable (depuis A) | Voyageur | 14 | 11 F | 3 F | 58 | -45 | 45 | 92 % | 0 % | 1,0 | 0,8 | 31,6 | 5,0 | 1,4 |

### 2. Chaque monde seul (partie neuve)

| Époque et monde | Robot | Parties | Argent au début | Argent à la fin | Billets | Frais | Achats | À l'heure | En retard | Refus subis | Refus choisis | Suie à la fin | Blocages | dont faute d'argent |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1960 Enracinement | Casanier | 200 | 3 F | 9 F | 101 | -46 | 73 | 83 % | 2 % | 3,3 | 1,0 | 3,6 | 8,2 | 4,5 |
| 1960 Enracinement | Pressé | 200 | 3 F | 11 F | 103 | -57 | 63 | 82 % | 1 % | 4,7 | 0,0 | 2,1 | 10,1 | 3,0 |
| 1960 Enracinement | Scrupuleux | 200 | 3 F | 17 F | 102 | -50 | 62 | 82 % | 0 % | 0,7 | 4,4 | 0,0 | 8,2 | 2,4 |
| 1960 Enracinement | Soigneux | 200 | 3 F | 17 F | 102 | -50 | 62 | 82 % | 0 % | 0,7 | 4,4 | 0,0 | 8,2 | 2,4 |
| 1960 Enracinement | Voyageur | 200 | 3 F | 10 F | 108 | -50 | 76 | 86 % | 1 % | 3,3 | 0,5 | 3,4 | 8,3 | 2,6 |
| 1960 Essor | Casanier | 200 | 3 F | 6 F | 64 | -26 | 60 | 51 % | 3 % | 8,3 | 5,0 | 7,6 | 15,9 | 1,3 |
| 1960 Essor | Pressé | 200 | 3 F | 6 F | 88 | -51 | 58 | 67 % | 1 % | 9,0 | 0,0 | 6,8 | 20,2 | 2,7 |
| 1960 Essor | Scrupuleux | 200 | 3 F | 13 F | 87 | -54 | 47 | 67 % | 3 % | 2,0 | 6,9 | 0,0 | 10,9 | 2,8 |
| 1960 Essor | Soigneux | 200 | 3 F | 13 F | 87 | -54 | 47 | 67 % | 3 % | 2,0 | 6,9 | 0,0 | 10,9 | 2,8 |
| 1960 Essor | Voyageur | 200 | 3 F | 5 F | 59 | -27 | 54 | 46 % | 2 % | 14,3 | 0,6 | 8,3 | 27,2 | 1,9 |
| 1960 Ouverture | Casanier | 200 | 3 F | 5 F | 65 | -38 | 50 | 50 % | 2 % | 6,0 | 8,0 | 19,4 | 12,4 | 2,1 |
| 1960 Ouverture | Pressé | 200 | 3 F | 7 F | 98 | -51 | 68 | 66 % | 1 % | 9,7 | 0,0 | 25,7 | 21,7 | 4,2 |
| 1960 Ouverture | Scrupuleux | 200 | 3 F | 12 F | 68 | -39 | 45 | 47 % | 1 % | 1,6 | 13,4 | 0,0 | 13,2 | 2,8 |
| 1960 Ouverture | Soigneux | 200 | 3 F | 12 F | 68 | -39 | 45 | 47 % | 1 % | 1,6 | 13,4 | 0,0 | 13,2 | 2,8 |
| 1960 Ouverture | Voyageur | 200 | 3 F | 6 F | 86 | -47 | 60 | 56 % | 2 % | 12,2 | 0,0 | 26,3 | 25,0 | 4,5 |
| 2020 Autarcie heureuse (depuis C) | Casanier | 200 | 3 F | 6 F | 46 | -18 | 49 | 83 % | 0 % | 0,9 | 2,9 | 0,0 | 1,7 | 0,0 |
| 2020 Autarcie heureuse (depuis C) | Pressé | 200 | 3 F | 6 F | 53 | -26 | 48 | 95 % | 0 % | 1,0 | 0,0 | 0,1 | 3,2 | 0,8 |
| 2020 Autarcie heureuse (depuis C) | Scrupuleux | 200 | 3 F | 9 F | 53 | -25 | 46 | 94 % | 1 % | 1,1 | 0,0 | 0,0 | 3,6 | 0,2 |
| 2020 Autarcie heureuse (depuis C) | Soigneux | 200 | 3 F | 9 F | 53 | -25 | 46 | 94 % | 1 % | 1,1 | 0,0 | 0,0 | 3,6 | 0,2 |
| 2020 Autarcie heureuse (depuis C) | Voyageur | 200 | 3 F | 5 F | 53 | -26 | 48 | 95 % | 0 % | 0,8 | 0,2 | 0,1 | 2,8 | 0,3 |
| 2020 Ère spatiale (depuis A) | Casanier | 200 | 3 F | 3 F | 47 | -35 | 36 | 80 % | 0 % | 2,4 | 1,7 | 4,7 | 6,8 | 1,7 |
| 2020 Ère spatiale (depuis A) | Pressé | 200 | 3 F | 3 F | 43 | -44 | 24 | 78 % | 0 % | 4,8 | 0,0 | 1,5 | 11,7 | 3,7 |
| 2020 Ère spatiale (depuis A) | Scrupuleux | 200 | 3 F | 4 F | 43 | -39 | 27 | 80 % | 0 % | 0,4 | 3,8 | 0,0 | 5,9 | 1,0 |
| 2020 Ère spatiale (depuis A) | Soigneux | 200 | 3 F | 4 F | 43 | -39 | 27 | 80 % | 0 % | 0,4 | 3,8 | 0,0 | 5,9 | 1,0 |
| 2020 Ère spatiale (depuis A) | Voyageur | 200 | 3 F | 3 F | 49 | -41 | 31 | 81 % | 1 % | 3,8 | 0,2 | 5,2 | 10,3 | 2,7 |
| 2020 Ère spatiale (depuis B) | Casanier | 200 | 3 F | 3 F | 45 | -35 | 34 | 76 % | 1 % | 2,4 | 2,7 | 4,8 | 6,9 | 1,9 |
| 2020 Ère spatiale (depuis B) | Pressé | 200 | 3 F | 3 F | 41 | -43 | 22 | 74 % | 0 % | 5,6 | 0,0 | 1,4 | 12,9 | 4,5 |
| 2020 Ère spatiale (depuis B) | Scrupuleux | 200 | 3 F | 5 F | 42 | -41 | 23 | 78 % | 0 % | 0,9 | 3,9 | 0,0 | 7,2 | 1,3 |
| 2020 Ère spatiale (depuis B) | Soigneux | 200 | 3 F | 5 F | 42 | -41 | 23 | 78 % | 0 % | 0,9 | 3,9 | 0,0 | 7,2 | 1,3 |
| 2020 Ère spatiale (depuis B) | Voyageur | 200 | 3 F | 3 F | 46 | -41 | 29 | 78 % | 1 % | 4,5 | 0,2 | 4,4 | 11,1 | 3,5 |
| 2020 Europe mosaïque (depuis B) | Casanier | 200 | 3 F | 4 F | 51 | -27 | 48 | 80 % | 1 % | 2,3 | 1,9 | 3,7 | 4,7 | 0,3 |
| 2020 Europe mosaïque (depuis B) | Pressé | 200 | 3 F | 4 F | 57 | -36 | 44 | 91 % | 0 % | 1,8 | 0,0 | 1,4 | 5,2 | 1,4 |
| 2020 Europe mosaïque (depuis B) | Scrupuleux | 200 | 3 F | 8 F | 54 | -31 | 42 | 85 % | 1 % | 3,1 | 0,0 | 0,0 | 8,2 | 0,6 |
| 2020 Europe mosaïque (depuis B) | Soigneux | 200 | 3 F | 8 F | 54 | -31 | 42 | 85 % | 1 % | 3,1 | 0,0 | 0,0 | 8,2 | 0,6 |
| 2020 Europe mosaïque (depuis B) | Voyageur | 200 | 3 F | 4 F | 53 | -34 | 42 | 85 % | 1 % | 3,0 | 0,1 | 4,1 | 6,8 | 0,6 |
| 2020 Monde des vestiges (depuis A) | Casanier | 200 | 3 F | 3 F | 37 | -34 | 28 | 68 % | 1 % | 4,8 | 1,9 | 19,5 | 10,3 | 1,0 |
| 2020 Monde des vestiges (depuis A) | Pressé | 200 | 3 F | 3 F | 39 | -41 | 22 | 70 % | 1 % | 6,4 | 0,0 | 23,5 | 13,6 | 2,0 |
| 2020 Monde des vestiges (depuis A) | Scrupuleux | 200 | 3 F | 5 F | 30 | -26 | 27 | 58 % | 0 % | 0,7 | 8,3 | 0,0 | 11,5 | 1,2 |
| 2020 Monde des vestiges (depuis A) | Soigneux | 200 | 3 F | 5 F | 30 | -26 | 27 | 58 % | 0 % | 0,7 | 8,3 | 0,0 | 11,5 | 1,2 |
| 2020 Monde des vestiges (depuis A) | Voyageur | 200 | 3 F | 3 F | 40 | -39 | 25 | 71 % | 1 % | 5,8 | 0,4 | 20,0 | 13,2 | 1,8 |
| 2020 Monde-Marché (depuis B) | Casanier | 200 | 3 F | 3 F | 34 | -23 | 35 | 52 % | 1 % | 4,4 | 5,7 | 17,2 | 8,6 | 0,3 |
| 2020 Monde-Marché (depuis B) | Pressé | 200 | 3 F | 3 F | 33 | -26 | 31 | 56 % | 0 % | 9,5 | 0,0 | 28,1 | 17,1 | 1,0 |
| 2020 Monde-Marché (depuis B) | Scrupuleux | 200 | 3 F | 4 F | 27 | -25 | 24 | 49 % | 1 % | 1,5 | 9,4 | 0,0 | 5,3 | 0,5 |
| 2020 Monde-Marché (depuis B) | Soigneux | 200 | 3 F | 4 F | 27 | -25 | 24 | 49 % | 1 % | 1,5 | 9,4 | 0,0 | 5,3 | 0,5 |
| 2020 Monde-Marché (depuis B) | Voyageur | 200 | 3 F | 3 F | 42 | -25 | 41 | 71 % | 1 % | 5,8 | 0,3 | 27,2 | 11,5 | 0,4 |
| 2020 Musée vivant (depuis B) | Casanier | 200 | 3 F | 3 F | 53 | -32 | 45 | 83 % | 1 % | 1,7 | 1,8 | 24,5 | 4,8 | 1,1 |
| 2020 Musée vivant (depuis B) | Pressé | 200 | 3 F | 3 F | 56 | -35 | 44 | 87 % | 1 % | 2,6 | 0,0 | 26,9 | 6,8 | 1,4 |
| 2020 Musée vivant (depuis B) | Scrupuleux | 200 | 3 F | 5 F | 40 | -29 | 33 | 65 % | 2 % | 3,7 | 3,6 | 0,0 | 4,9 | 1,0 |
| 2020 Musée vivant (depuis B) | Soigneux | 200 | 3 F | 5 F | 40 | -29 | 33 | 65 % | 2 % | 3,7 | 3,6 | 0,0 | 4,9 | 1,0 |
| 2020 Musée vivant (depuis B) | Voyageur | 200 | 3 F | 3 F | 56 | -36 | 44 | 88 % | 1 % | 2,3 | 0,2 | 27,9 | 6,5 | 1,5 |
| 2020 Musée vivant (depuis C) | Casanier | 200 | 3 F | 3 F | 54 | -33 | 45 | 86 % | 1 % | 2,0 | 0,8 | 24,8 | 5,2 | 1,2 |
| 2020 Musée vivant (depuis C) | Pressé | 200 | 3 F | 3 F | 56 | -35 | 46 | 89 % | 0 % | 2,2 | 0,0 | 25,7 | 6,1 | 1,5 |
| 2020 Musée vivant (depuis C) | Scrupuleux | 200 | 3 F | 4 F | 40 | -30 | 33 | 67 % | 1 % | 4,3 | 2,6 | 0,0 | 3,7 | 0,9 |
| 2020 Musée vivant (depuis C) | Soigneux | 200 | 3 F | 4 F | 40 | -30 | 33 | 67 % | 1 % | 4,3 | 2,6 | 0,0 | 3,7 | 0,9 |
| 2020 Musée vivant (depuis C) | Voyageur | 200 | 3 F | 3 F | 56 | -35 | 46 | 90 % | 1 % | 2,0 | 0,1 | 26,5 | 5,8 | 1,5 |
| 2020 Pays-jardin (depuis A) | Casanier | 200 | 3 F | 3 F | 41 | -46 | 20 | 70 % | 3 % | 4,2 | 1,8 | 0,0 | 10,2 | 4,5 |
| 2020 Pays-jardin (depuis A) | Pressé | 200 | 3 F | 3 F | 41 | -51 | 14 | 69 % | 2 % | 6,4 | 0,0 | 0,0 | 14,8 | 8,0 |
| 2020 Pays-jardin (depuis A) | Scrupuleux | 200 | 3 F | 3 F | 42 | -49 | 17 | 70 % | 2 % | 3,8 | 2,1 | 0,0 | 12,1 | 0,4 |
| 2020 Pays-jardin (depuis A) | Soigneux | 200 | 3 F | 3 F | 42 | -49 | 17 | 70 % | 2 % | 3,8 | 2,1 | 0,0 | 12,1 | 0,4 |
| 2020 Pays-jardin (depuis A) | Voyageur | 200 | 3 F | 3 F | 40 | -49 | 16 | 69 % | 2 % | 6,2 | 0,0 | 0,0 | 14,2 | 7,3 |
| 2020 Pays-jardin (depuis C) | Casanier | 200 | 3 F | 3 F | 41 | -45 | 19 | 72 % | 2 % | 4,1 | 1,7 | 0,0 | 9,6 | 3,9 |
| 2020 Pays-jardin (depuis C) | Pressé | 200 | 3 F | 2 F | 40 | -51 | 14 | 69 % | 1 % | 6,3 | 0,0 | 0,0 | 14,3 | 7,5 |
| 2020 Pays-jardin (depuis C) | Scrupuleux | 200 | 3 F | 3 F | 42 | -49 | 17 | 72 % | 2 % | 3,4 | 2,2 | 0,0 | 11,4 | 0,4 |
| 2020 Pays-jardin (depuis C) | Soigneux | 200 | 3 F | 3 F | 42 | -49 | 17 | 72 % | 2 % | 3,4 | 2,2 | 0,0 | 11,4 | 0,4 |
| 2020 Pays-jardin (depuis C) | Voyageur | 200 | 3 F | 3 F | 41 | -49 | 16 | 71 % | 1 % | 6,0 | 0,0 | 0,0 | 13,5 | 7,0 |
| 2020 Sous terre (depuis C) | Casanier | 200 | 3 F | 10 F | 58 | -21 | 54 | 96 % | 0 % | 0,0 | 0,9 | 0,0 | 0,1 | 0,1 |
| 2020 Sous terre (depuis C) | Pressé | 200 | 3 F | 10 F | 60 | -23 | 53 | 100 % | 0 % | 0,0 | 0,0 | 0,0 | 0,3 | 0,1 |
| 2020 Sous terre (depuis C) | Scrupuleux | 200 | 3 F | 12 F | 60 | -22 | 52 | 100 % | 0 % | 0,1 | 0,0 | 0,0 | 0,4 | 0,0 |
| 2020 Sous terre (depuis C) | Soigneux | 200 | 3 F | 12 F | 60 | -22 | 52 | 100 % | 0 % | 0,1 | 0,0 | 0,0 | 0,4 | 0,0 |
| 2020 Sous terre (depuis C) | Voyageur | 200 | 3 F | 10 F | 59 | -23 | 53 | 100 % | 0 % | 0,0 | 0,0 | 0,0 | 0,2 | 0,1 |
| 2020 Ville insatiable (depuis A) | Casanier | 200 | 3 F | 3 F | 51 | -38 | 37 | 82 % | 1 % | 1,9 | 1,8 | 10,2 | 4,8 | 1,8 |
| 2020 Ville insatiable (depuis A) | Pressé | 200 | 3 F | 3 F | 48 | -50 | 22 | 79 % | 0 % | 4,5 | 0,0 | 12,3 | 10,6 | 5,2 |
| 2020 Ville insatiable (depuis A) | Scrupuleux | 200 | 3 F | 6 F | 39 | -25 | 35 | 74 % | 0 % | 1,9 | 3,6 | 0,0 | 5,5 | 0,3 |
| 2020 Ville insatiable (depuis A) | Soigneux | 200 | 3 F | 6 F | 39 | -25 | 35 | 74 % | 0 % | 1,9 | 3,6 | 0,0 | 5,5 | 0,3 |
| 2020 Ville insatiable (depuis A) | Voyageur | 200 | 3 F | 3 F | 57 | -43 | 37 | 90 % | 1 % | 1,6 | 0,4 | 11,3 | 5,7 | 2,2 |

