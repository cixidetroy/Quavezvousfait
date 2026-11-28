# Le bureau carbone — 1840 : choisir sa main (récapitulatif du 28 nov.)

*Prompt : « 1840 : choisir sa main », maquette piste 5 (casier cliquable). Réponses de Sophie avant le code : « laisser un trajet » enlevé ; les cartes action ont leur case au casier et peuvent sortir au hasard ; moins de cartes disponibles = main plus petite ; un ticket en route revient le matin qui suit l'arrivée de son véhicule.*

## Bloc 1 — La règle : fait

- Seulement en 1840, par un réglage de l'époque dans le JSON : `"mainChoisie": true`. 1960 et 2020 gardent la pioche.
- Le matin : la main est vide ; **1 Suie = 1 carte tirée au hasard** parmi les cartes disponibles, sans plafond (5 Suie ou plus : toute la main). Puis le joueur choisit les autres places, guichet fermé.
- **Cartes disponibles** : tout le deck jouable (tickets et actions), sauf la main et les tickets en route.
- **Un ticket parti** revient le matin qui suit l'arrivée de son véhicule au bout de ses tronçons (le week-end compte).
- **La Suie** reste comptée dans le deck, mais n'est jamais tirée ni mise en main : c'est la pastille « Suie : N ».
- **Plus de pioche ni de défausse** : le soir, les cartes non jouées reviennent au deck ; une action jouée aussi, dès le lendemain. Le billet du soir et la carte de l'atelier sont disponibles dès le matin suivant.
- On ne change pas sa main pendant la journée ; moins de 5 cartes disponibles : la main est plus petite.
- **Réglages** (`// RÉGLAGE`) :
  - `ReglageMain.Taille = 5` et `ReglageMain.SuieParHasard = 1`, dans `Scripts/Core/GameState.cs` (le cœur du jeu, partagé avec le simulateur) ;
  - `Reglages.MainRegroupee = false` (séparé : un ticket par place) et `Reglages.TicketHasardOpacite = 0.8`, dans `Scripts/UI/Reglages.cs`.

## Bloc 2 — Ce qui change autour : fait

- **Le trombone** : `DayFlow.Keep` refuse avec la main choisie ; il n'est plus dessiné (`cartesGardees` est à 0).
- **« Laisser un trajet »** : enlevé (décision de Sophie), `trajetsRestent` reste à `false`.
- Le billet du soir, le Ramoneur, le deck de départ et les cartes action ne sont pas modifiés.

**Ce qui ne marche plus avec la nouvelle règle** :

| Carte | En 1840 | Pourquoi |
|---|---|---|
| Télégraphe (« regarde 2 cartes de ta pioche, garde-en 1 ») | **ne sert plus** | il n'y a plus de pioche : le jeu répond « Il n'y a plus de carte à regarder. » |
| « Piocher 2 » (effet `draw`) | pas en 1840 | ne servirait plus à rien : rien à piocher |
| « 2 Suie de ta main » (effet `plant`) | pas en 1840 | la Suie n'est plus jamais en main |
| Ramoneur (retire une Suie du deck) | marche | une carte au hasard de moins dès le lendemain |
| Porte-voix, Express | marchent | |
| Atelier (épurer, améliorer, ajouter) | marche | épurer réduit le choix ; ajouter l'élargit tout de suite |

- **La taille du deck ne dilue plus rien** : plus le deck est grand, plus on a de choix. Le contrôle « 8 cartes au départ » n'a plus le même sens.
- **Les actions prennent une place de la main** comme un ticket : il faut les choisir le matin.

## Bloc 3 — L'écran du matin : fait (écran illustré)

- **Guichet fermé** : pas de portraits ; un écriteau crème sur le mur du hall, « Guichet fermé · on prépare la journée » ; les bordereaux restent sur le comptoir et un clic ouvre la lettre (pas obligatoire). L'enveloppe d'une lettre non lue porte un petit « + » rouge.
- **Le casier à billets**, à gauche, devant la fenêtre et les pancartes (sous le ruban « 1840 ») :
  - en haut : « Le casier à billets » et « au hasard (Suie) : 3 · choisis : 1 / 2 » ;
  - une case par transport (et par action, et à part un ticket amélioré) : l'image du ticket, « ×2 libre » en gros, et en petit « sur 3 possédés · 1 hasard · 1 en route · 1 en main » ;
  - une case vide ou une main complète : pâlie ; au survol d'une case avec un ticket en route : « En route : revient mardi matin » ;
  - en bas : « Ouvrir le guichet », pâli tant que la main n'est pas complète (« Choisis encore 2 tickets » au survol), puis il invite au clic.
- **La main**, à droite : un clic sur une case y ajoute le ticket, qui vole depuis la case ; un clic sur un ticket choisi le repose (étiquette « − reposer ») ; les tickets tirés au hasard portent « au hasard », un peu grisés, et ne se reposent pas ; les places libres sont en pointillé (« place libre »). Réglage regroupé : un ticket par transport et un badge « ×2 ».
- **La pile** : elle ne sert plus qu'au hasard. Le matin, les cartes tirées au hasard sortent de la pile et volent vers la colonne ; le nombre sur la pile = les cartes disponibles (au survol : « Disponibles : 6 · en route : 1 »).
- **À l'ouverture du guichet** : le casier laisse la place à la fenêtre et aux pancartes, les portraits apparaissent derrière les bordereaux, « Finir la journée » et la tasse redeviennent utilisables (pâlis pendant le choix).
- **L'ancien écran** (`style1840: "melissa"`) n'a pas de casier : la main s'y compose toute seule (le robot `DayFlow.AutoCompose`).

## Bloc 4 — Le robot : fait

Le simulateur (`Outils/simulateur`, robot « ressenti », 150 parties par ligne) compose sa main **après avoir lu les bordereaux** : pour chaque voyageur, du plus pressé au moins pressé, un ticket disponible qui l'emmène à l'heure, puis il complète. Lancer : `sim.exe <json> main` et `main2`.

Deux joueurs :
- **pressé** : le ticket qui arrive le plus tôt (souvent le train), puis les plus rapides ;
- **soigneux** : le ticket à l'heure qui fume le moins, puis les plus propres ; au billet du soir, un ticket propre.

| | Demandes bloquées | À l'heure | Suie finale | Cartes au hasard par semaine (S1 · S2 · S3, sur 15) | Plus aucun choix |
|---|---|---|---|---|---|
| Valeurs actuelles, ancienne pioche | 43 % | 70 % | 12,1 | – | – |
| **Valeurs actuelles, main choisie, pressé** | 32 % | 80 % | 17,0 | 3,2 · 13,6 · 15,0 | toutes les parties, dès le jour 4,8 (sur 9) |
| **Valeurs actuelles, main choisie, soigneux** | 25 % | 83 % | 3,7 | 0,9 · 3,4 · 6,9 | 27 % des parties, dès le jour 7,6 |
| P6, ancienne pioche | 36 % | 76 % | 13,6 | – | – |
| **P6, main choisie, pressé** | 27 % | 83 % | 16,7 | 3,7 · 13,7 · 15,0 | toutes les parties, dès le jour 4,7 |
| **P6, main choisie, soigneux** | 13 % | 92 % | 5,2 | 1,2 · 5,2 · 9,5 | 49 % des parties, dès le jour 7,6 |
| P6, soigneux, 1 carte au hasard pour 2 Suie | 10 % | 95 % | 4,3 | 0,6 · 2,4 · 4,6 | 3 % des parties, dès le jour 8,8 |

Ce que ça dit :
- **Le blocage « le bon ticket était dans le deck » disparaît** pour le joueur soigneux (0,8 à 1,5 fois par partie, contre 9 avec la pioche). Il ne reste que la pollution, comme voulu.
- **La Suie se sent fort et vite.** Un joueur qui prend le train finit avec 17 Suie : dès le milieu de la deuxième semaine, toute sa main est tirée au hasard. Un joueur soigneux reste à 4 ou 5 Suie et garde presque toujours du choix. Le choix est très lisible.
- **Les tickets en route** : en moyenne 1 carte par matin (les trajets de 2 ou 3 jours). Ce n'est pas une gêne mesurable.
- Avec 1 Suie = 1 carte, le joueur pressé perd tout choix vers le jeudi de la semaine 2. Si c'est trop dur, `ReglageMain.SuieParHasard = 2` garde du choix presque jusqu'au bout.

## À la fin

- **Tests** : tous verts (83 de règles, 8 d'écran). Trois tests ont dû être ajustés : l'accueil ouvre le guichet avant de finir la journée ; le test souris prend un voyageur d'une ville sans eau ; le tirage des dossiers admet des jours courts aux jours 8 et 9 (le hasard a changé). Nouveaux tests : `MorningHandIsChosenAndSuieDealsAtRandom`, `TicketComesBackTheMorningAfterItsVehicleArrives` (règles), `ChoosingTheHandInTheMorning` (écran, captures `main-1-casier`, `main-2-lettre`, `main-3-guichet-ouvert`). Les anciens tests de la pioche (trombone, trajet laissé, Télégraphe) gardent l'ancienne règle (`New1840(pioche: true)`).
- Rien n'est poussé.
