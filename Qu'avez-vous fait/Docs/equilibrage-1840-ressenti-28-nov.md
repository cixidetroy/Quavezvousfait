# Le bureau carbone — 1840 : ce que ressent le joueur (simulations du 28 nov., suite)

*Demande de Sophie : le jeu ne doit pas être difficile, on ne perd pas, on fait évoluer le monde. Mesurer combien de fois on est bloqué alors qu'on voudrait agir, combien de fois on regrette un choix, ce qu'on voudrait de plus (moins cher, plus de places, plus rapide), les trajets à plusieurs tronçons, l'intérêt de l'argent (sans les primes), et comment la pollution se sent dans les pioches. Rien n'est changé dans le jeu.*

## Comment

- Un nouveau robot, `Outils/simulateur/Ressenti.cs`. C'est le joueur attentif de la première étude, avec trois différences :
  - il prend le billet du soir, comme un vrai joueur (le premier robot passait toujours son tour) ;
  - il sait monter deux tickets à la suite pour un voyageur lointain ;
  - il note ce qu'il ressent.
- 150 parties par réglage. Lancer : `Outils/simulateur/sim.exe <json> ressenti` (et aussi `ressenti2`, `ressenti3`, `ressenti4`).
- **Bloqué** : un voyageur est au guichet, le joueur veut le faire partir à l'heure, et aucun ticket de la main ne le peut ce jour-là. Un même voyageur bloqué deux jours compte deux fois.

## Les chiffres

| Réglage | À l'heure | Bloqué (par partie · part des demandes) | Solution dans la pioche | Suie piochées | Suie à la fin | Argent à la fin |
|---|---|---|---|---|---|---|
| Tel quel, avec primes | 70 % | 15,0 · 43 % | 8,9 | 17 % | 12 | 259 F |
| **Tel quel, sans primes** | 70 % | 14,6 · 42 % | 8,7 | 17 % | 12 | **105 F** |
| P6, sans primes | 77 % | 11,5 · 35 % | 8,8 | 19 % | 13 | 125 F |
| P6, sans Suie *(pour mesurer la Suie)* | 85 % | 7,8 · 25 % | 5,5 | 0 % | 0 | 132 F |
| P6, main de 6 | 82 % | 9,0 · 28 % | 6,8 | 21 % | 14 | 130 F |
| P6, billet du soir qui ne fume pas | 82 % | 9,3 · 29 % | 6,8 | 13 % | 6 | 130 F |
| P6, défausser-repiocher 1 carte par jour | 82 % | 9,4 · 29 % | 7,0 | 21 % | 14 | 127 F |
| P6, une Suie retirée le jeudi pour 5 F | 78 % | 10,8 · 33 % | 8,3 | 16 % | 11 | 111 F |
| **P6 + main de 6 + défausser-repiocher + billet propre** | **91 %** | **4,9 · 16 %** | 3,2 | 15 % | 7 | 136 F |

P6 = les valeurs proposées dans `equilibrage-1840-simulations-28-nov.md` (sans Messager, Cavalier rapide, Malle-poste et Diligence communes, 4 distances, 5 demandes).

## 1. Bloqué alors qu'on voudrait agir

- **Tel quel, on est bloqué 15 fois par partie**, soit 43 % des demandes au guichet. 85 % des journées ont au moins un blocage.
- **Ton impression est juste : 6 fois sur 10, la solution était dans le deck, mais pas dans la main** (dans la pioche ou la défausse). Et 7 fois sur 10, ces matins-là, une Suie occupait une place de la main.
- L'autre grande cause : **pas le bon terrain en main** (7 fois par partie). Par exemple, aucun ticket d'eau pour Londres.
- Les jours où l'on n'a rien à faire du tout sont rares (2 %).
- Les blocages augmentent en semaine 3, quand la Suie s'accumule : de 24 % en semaine 1 à 47 % en semaine 3, avec P6.

**Ce qui débloque le plus** :

| Changement | Bloqué (part des demandes) |
|---|---|
| Aucun (P6) | 35 % |
| Main de 6 | 28 % |
| Billet du soir qui ne fume pas | 29 % |
| Défausser-repiocher une fois par jour | 29 % |
| Les trois ensemble | **16 %** |

## 2. Les regrets

- **Peu de regrets dans la journée.** Environ 3 fois par partie, un ticket posé pour un voyageur aurait aussi pu servir un autre. Seulement 0,5 à 1 fois par partie, le premier aurait pu attendre le lendemain : c'est un vrai regret.
- **Le vrai regret, c'est le billet du soir.** Le robot en prend 8 par partie, et **4 à 5 ne sont jamais posés** : ils grossissent le deck (17 cartes en moyenne, au lieu de 8 au départ) et éloignent les bons tickets de la main.
- **Le billet du soir pousse aussi à polluer.** Le Train et le Vapeur sont rares, donc souvent proposés, et ils sont les plus gros. Prendre un ticket qui ne fume pas divise la Suie par deux (13 → 6).

## 3. Ce qu'on voudrait de plus

| Aujourd'hui (tel quel) | Fois par partie |
|---|---|
| Un ticket de la main l'aurait fait avec **+1 vitesse** | 3,1 |
| … avec **plus de places** | 1,7 |
| … **moins cher** | 0,4 |

- **Avec P6, ces envies tombent à moins de 0,5 par partie** : le Cavalier rapide et la Diligence de 4 places, commune, y répondent.
- **Les places : l'inadéquation est réelle.**
  - Les gros tickets partent à moitié vides : 58 % des places sont occupées.
  - Les groupes (2, 3, 4 et 6 personnes) n'ont, sur la route, que des tickets d'1 ou 2 places, la Diligence étant rare.
  - C'est ce que P6 corrige (Diligence 4 places commune, D06 de 6 à 4 places).
- **L'argent ne manque presque jamais** : moins d'une fois par partie.

## 4. Les trajets à plusieurs tronçons

- **Un trajet sur trois couvre plusieurs tronçons** (31 % tel quel, 38 % avec P6). Presque toujours, c'est **un seul ticket**, qui va aussi loin que sa vitesse.
- **Deux tickets à la suite, c'est rare** : 2 % des trajets tel quel, 8 % avec P6, soit 1,5 trajet monté exprès en chaîne par partie.
- Les villes à 2 tronçons de Bruxelles :

  | | À l'heure |
  |---|---|
  | Tel quel | 59 à 63 % |
  | P6 | **82 %** |
  | P6 + main de 6 | 87 % |

  Tel quel, elles dépendent du Messager.
- **Conséquence de la règle** : un ticket de vitesse 1 (Diligence, Voilier) ne passe qu'un tronçon. Pour aller plus loin, il faut l'enchaîner avec un deuxième ticket, ce qui suppose d'avoir les deux en main le même jour. C'est là que la pioche bloque le plus.
- *Non mesuré* : les correspondances voulues (descendre à une ville et repartir le lendemain). Le robot ne les utilise pas.

## 5. L'argent, sans les primes

- **Sans les primes, la fin passe de 259 F à 105 F** (tel quel) **ou 125 F** (P6). Le jeu n'en devient pas plus dur : 70 % à l'heure dans les deux cas, parce que l'argent ne manque jamais.
- **Pourquoi il est peu intéressant** :
  - en 1840, il n'y a presque rien à acheter : le comptoir est fermé les jours de calendrier, et seule la ligne Bruxelles–Liège (rail, 8 F) s'achète ;
  - les billets rapportent 100 à 120 F et l'argent du matin 54 F, contre 50 F de frais. **Il reste environ 70 F par partie sans usage.**
- **Proposition : que l'argent serve à faire évoluer le monde.** Ces quatre achats absorberaient à peu près les 70 F :
  - **Payer le billet du soir** à son prix de comptoir (4 à 7 F). Cela freine aussi les billets pris pour rien, qui gonflent le deck : environ 30 à 40 F par partie.
  - **Acheter des lignes** : Bruxelles–Liège existe déjà. On pourrait en ajouter 2 ou 3 (par exemple Gand–Ostende en rail, le canal), à 8–12 F.
  - **Ouvrir la succursale** : 10 F.
  - **Retirer une Suie** le jeudi (ramoneur) : 5 F. Testé : 15 F par partie, et un peu moins de Suie (13 → 11).
- Dans les quatre cas, on dépense pour changer la carte ou le deck, et non pour survivre.

## 6. La pollution dans les pioches

- **Elle se sent, et de plus en plus** : les Suie sont 3 à 5 % des cartes piochées en semaine 1, 19 à 25 % en semaine 2, 29 à 33 % en semaine 3.
- **Elle explique un tiers des blocages** : avec P6, 35 % des demandes bloquées avec la Suie, contre 25 % sans.
- **Les jours avec une Suie en main sont plus souvent bloqués** : 79 %, contre 60 % sans Suie.
- **Mais elle vient surtout du billet du soir** : le Train et le Vapeur proposés comme rares. Un joueur qui choisit des tickets propres garde la Suie basse (6 au lieu de 13) : le choix est lisible.
- Le défausser-repiocher peut laisser la Suie en main (sinon, on s'en débarrasse trop facilement). Elle reste alors un poids, mais pas un mur.

## Ce que je proposerais, pour un jeu où l'on ne perd pas

1. **Main de 6**, et **une fois par jour, défausser une carte (pas une Suie) pour en piocher une autre**.
2. **Le billet du soir payant**, au prix du comptoir. On le prend quand on en a besoin.
3. **L'argent fait évoluer le monde** : des lignes à acheter, la succursale, le ramoneur.
4. **Personne n'est refusé le soir** : qui ne peut plus arriver à l'heure reste et part en retard. Testé avec P6 : 83 % servis au lieu de 79 %, et 4,6 refusés au lieu de 6 (il reste les refus du dernier jour).
5. Avec P6 et les points 1 et 2 (billet propre) : **91 % à l'heure, 16 % des demandes bloquées**.

Ce sont des changements de règles : rien n'est appliqué sans ton accord.

## Limites

- Le robot n'utilise ni les correspondances voulues, ni les cartes d'action, ni le banc.
- Au billet du soir, il prend le ticket le plus gros (places × vitesse). Un vrai joueur choisit mieux.
- Les « regrets » sont une approximation : un ticket posé pour un voyageur aurait servi un autre, qui pouvait attendre demain.
- 150 parties par réglage : un écart de moins de 2 points n'est pas significatif.

## Suite : le ressenti avec la main choisie (28 nov., soir)

*Mêmes mesures, refaites après le passage à « choisir sa main » (1 Suie = 1 carte au hasard), sans primes, 150 parties par ligne. Lancer : `sim.exe <json> ressenti5`. Deux joueurs : **pressé** (le ticket qui arrive le plus tôt, souvent le train) et **soigneux** (le ticket à l'heure qui fume le moins ; billet du soir propre).*

| Réglage | À l'heure | Bloqué | Solution dans le deck, pas choisie | Suie à la fin | Plus aucun choix | Argent à la fin |
|---|---|---|---|---|---|---|
| Ancienne pioche, tel quel (pour mémoire) | 70 % | 42 % | 8,7 | 12 | – | 105 F |
| Tel quel, pressé | 80 % | 31 % | 4,4 | 17 | toutes les parties, dès le jour 4,8 | 118 F |
| Tel quel, soigneux | 83 % | 25 % | 0,8 | 4 | 29 % des parties, dès le jour 7,7 | 96 F |
| P6, pressé | 83 % | 26 % | 5,5 | 17 | toutes, dès le jour 4,7 | 127 F |
| **P6, soigneux** | **93 %** | **13 %** | 1,4 | 5 | 50 %, dès le jour 7,5 | 137 F |
| P6, soigneux, personne n'est refusé le soir | 93 % (97 % servis) | 22 % | 1,4 | 6 | 51 %, dès le jour 7,4 | 141 F |
| **P6, soigneux, 1 carte au hasard pour 2 Suie** | **95 %** | **9 %** | 0,4 | 5 | 3 %, dès le jour 8,8 | 137 F |
| P6, pressé, 1 carte au hasard pour 2 Suie | 85 % | 24 % | 4,8 | 17 | 99 %, dès le jour 6,5 | 128 F |

- **Bloqué** : de 42 % (pioche) à 25–31 % tel quel, 13 % avec P6 et un joueur soigneux. Le blocage « la solution était dans le deck » tombe sous 1,5 fois par partie pour le soigneux ; chez le pressé, il revient (4 à 5 fois) parce que sa main est tirée au hasard dès la semaine 2.
- **Ce qui bloque encore** : tel quel, surtout « aucun ticket du deck ne le peut » (5 à 7 fois : le deck de départ n'a pas ce qu'il faut) ; avec P6, le terrain (pas d'eau, pas de rail en main) et la Suie.
- **Regrets dans la journée** : rares (0,2 à 1 par partie), moins qu'avec la pioche.
- **Regrets du matin** (nouveau) : environ la moitié des cartes choisies ne sont pas posées dans la journée. Le robot remplit toutes les places, même sans besoin : ce n'est pas un vrai regret, mais cela montre qu'**il y a plus de places que de besoins** les jours calmes. La moitié des cartes tirées au hasard servent quand même.
- **Envies** : sous 1 par partie avec P6 ; tel quel, le soigneux voudrait souvent plus de places (2,2) ou +1 vitesse (1,6), parce qu'il évite le train.
- **Places occupées** : 75 % chez le soigneux tel quel (il prend des tickets à la taille des groupes), 53 à 56 % chez le pressé.
- **Plusieurs tronçons** : un trajet sur trois, presque toujours d'un seul ticket ; les villes à 2 tronçons passent de 59 % (pioche) à 73 % tel quel et 93 % avec P6 + soigneux.
- **La pollution** : c'est maintenant le cœur du ressenti. Le pressé finit à 17 Suie et sa main est entièrement tirée au hasard dès le milieu de la semaine 2 ; le soigneux reste à 4–5 Suie. Le choix entre vite et propre est très lisible.
- **Personne n'est refusé le soir** : 97 % servis au lieu de 94 %, mais plus de blocages comptés (les mêmes voyageurs restent et reviennent).
- **L'argent** (sans primes) : 96 à 141 F à la fin, toujours sans usage. Le soigneux dépense plus en frais (tickets propres plus chers) : 70 F contre 58 F.
- **Limites** : le robot ne joue pas les cartes action ; « regrets du matin » compte aussi les places remplies sans besoin.
