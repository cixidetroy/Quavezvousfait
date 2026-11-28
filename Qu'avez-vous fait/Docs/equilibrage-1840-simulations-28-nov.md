# Le bureau carbone — 1840 : équilibrage des tickets (simulations du 28 nov.)

*Demande de Sophie : proposer des valeurs pour le deck de départ, les prix, les distances, les destinations, les places des demandes et des transports ; une simulation telle quelle, une autre avec la succursale. Rien n'est changé dans le jeu : ce sont des propositions.*

## Comment

- Un simulateur joue les **vraies règles du jeu** (le code de `Scripts/Core`), hors d'Unity, 150 parties par réglage. Il est dans `Outils/simulateur/`.
- Deux robots jouent :
  - **le robot des tests** : il prend toujours le ticket le plus rapide, depuis Bruxelles. C'est un joueur maladroit ;
  - **le joueur attentif** : il fait comme l'aide « le voyageur d'abord ». Il prend un ticket qui amène le voyageur à l'heure, le moins cher, sinon il attend demain, et en dernier recours il le fait partir en retard. Les chiffres ci-dessous sont les siens, sauf mention.
- **La succursale n'est pas codée.** Elle est imitée avec les correspondances qui existent déjà : un voyageur de la succursale attend dans sa ville et monte dans un trajet qui part de là. Le robot l'ouvre au premier atelier (10 F), et ses voyageurs arrivent à partir de la semaine 2.

## Les résultats

| Réglage | À l'heure | Servis | Argent à la fin | Suie |
|---|---|---|---|---|
| **Tel quel** (robot des tests) | 57 % | 77 % | 218 F | 5,1 |
| **Tel quel** (joueur attentif) | 69 % | 72 % | 239 F | 5,4 |
| Sans messager, remplacé par 2 cavaliers, rien d'autre | 60 % | 70 % | 222 F | 5,8 |
| P1 + P2 : la carte et les demandes corrigées | 72 % | 74 % | 248 F | 5,4 |
| **P6 : la proposition complète** | **76 %** | 78 % | 296 F | 8,0 |
| P6 (robot des tests) | 62 % | 78 % | 262 F | 8,6 |

Ce qui ne va pas aujourd'hui (joueur attentif, tel quel) :

| Destination | Par partie | À l'heure | Ratés | Pourquoi |
|---|---|---|---|---|
| Londres | 3,0 | **29 %** | 66 % | 5 tronçons d'eau au Voilier (vitesse 1), 3 jours de délai |
| Gand | 5,8 | 67 % | 32 % | une demande de **6 places** (seul le train), une de 3 places en 1 jour |
| Ostende | 3,0 | 59 % | 34 % | Gand–Ostende fait 3 par la route |
| Paris, Liège | 2,9 · 4,7 | 70 % · 71 % | 28 % · 22 % | longs ; ils tiennent grâce au Messager |
| Anvers, Lille, Namur | | 82–87 % | | |

## Le Messager

- **Il n'est pas redondant aujourd'hui : c'est le seul ticket rapide de la route** (vitesse 3). Le joueur attentif le pose presque autant que le Cavalier (8 tronçons par partie), rempli à 90 %.
- **L'enlever sans rien changer d'autre fait perdre 9 points** : Paris passe de 70 % à 27 %, Ostende de 59 % à 25 %.
- **Tu as raison sur le Cavalier** : à vitesse 2 et 1 place, il ne sert qu'aux petits trajets proches.
- **Proposition** : on enlève le Messager, et **le Cavalier prend sa place** (vitesse 3, 1 place, 3 F). **La Malle-poste devient le ticket moyen courant** : vitesse 2, 2 places, 2 F, et commune au lieu de rare.

## Les valeurs proposées (P6)

### Tickets

| Ticket | Aujourd'hui (vitesse · places · frais · rareté) | Proposé |
|---|---|---|
| Cavalier | 2 · 1 · 2 F · commune | **3 · 1 · 3 F** · commune |
| Messager | 3 · 1 · 4 F · commune | **retiré** |
| Malle-poste | 2 · 2 · 4 F · rare | 2 · 2 · **2 F** · **commune** |
| Diligence | 1 · 3 · 2 F · rare | 1 · **4** · 2 F · **commune** |
| Voilier | 1 · 4 · 3 F · commune | 1 · 4 · **2 F** · commune |
| Bateau à vapeur | 2 · 4 · 2 F · fume 2 · rare | inchangé |
| Train | 3 · 6 · 2 F · fume 2 · rare | 3 · 6 · **3 F** · fume 2 · rare |

Les prix au comptoir du soir (4 à 7 F) n'ont pas été testés : le robot achète toujours le moins cher.

### Deck de départ

- Aujourd'hui : 2 Cavaliers, 2 Messagers, 2 Voiliers, 1 rare, 1 action.
- **Proposé : 2 Cavaliers, 2 Malles-postes, 2 Voiliers, 1 rare, 1 action.**

### Distances (tronçons)

| Tronçon | Aujourd'hui | Proposé | Pourquoi |
|---|---|---|---|
| Gand–Ostende, route | 3 | **2** | Ostende ratée une fois sur trois |
| Anvers–Londres, mer | 3 | **2** | Londres |
| Bruxelles–Anvers, canal | 2 | **1** | Londres par Anvers en 3 tronçons d'eau |
| Lille–Paris, route | 5 | **4** | Paris sans Messager |

Le reste ne change pas. Les autres longueurs : routes 2 à 4, Namur–Paris 6, Ostende–Londres 2.

### Demandes

| Demande | Aujourd'hui | Proposé |
|---|---|---|
| D06 (Gand) | 6 places | **4 places** (6, c'était le train ou rien) |
| D10 (Gand, 3 places) | délai 1 jour | **2 jours** (aucun ticket de 3 places ne le fait en 1) |
| D04 · D05 (Londres) | délai 3 jours | **4 jours** |
| D15 (Londres, 4 places) | délai 4 jours | **5 jours** |

Les destinations, les billets et les primes ne changent pas.

### Effets de P6

- **76 % à l'heure** (contre 69 %).
- Londres passe à 62 % et Ostende à 82 %. Gand, Liège et Lille restent autour de 70 %.
- **La Suie monte : 8 au lieu de 5,4.** Le Vapeur et le Train sont plus posés, parce que la Malle-poste et la Diligence ne suffisent pas aux gros groupes. Pour la garder plus basse : le Vapeur à 3 F.

**À valider :**

- **La difficulté.** P6 est plus facile qu'aujourd'hui pour un joueur attentif (76 %), mais pas pour le joueur pressé (62 %).
- **L'argent ne limite rien.** On finit avec 240 à 300 F. Les primes d'arrivée à l'heure rapportent le plus (+170 F par partie), devant les billets (+110 F) et l'argent du matin (+54 F). Passer l'argent du matin de 6 à 3 F ne coûte qu'un point. Si l'argent doit compter, il faut baisser les primes.

## La succursale

### Comme dans le prompt (un tiers des nouveaux voyageurs, au hasard)

- **Ça fait baisser le score** : 59 à 62 % à l'heure selon la ville, contre 69 % sans succursale. Avec P6 et une succursale à Anvers : 68 % au lieu de 76 %.
- La raison : la carte est une étoile autour de Bruxelles. Un voyageur qui part de Gand pour Liège ou Londres n'a pas de chemin direct. Depuis Gand, Londres n'est réussie qu'une fois sur 100, Liège 8 %.

### Proposition : la succursale de proximité

**Un voyageur part de la succursale seulement si sa destination est plus proche d'elle que de Bruxelles.**

| Succursale | Tel quel (69 % sans) | Avec P6 (76 % sans) |
|---|---|---|
| **Ostende** | **72 %** | **77 %** |
| **Anvers** | 70 % | **77 %** |
| Liège | 68 % | 75 % |
| Lille | 68 % | |
| Namur | 67 % | |
| Gand | 63 % | |

- **Ostende et Anvers sont les bonnes villes** : elles prennent les voyageurs pour Londres, qui arrivent alors à l'heure 9 fois sur 10 (contre 4 sur 10 depuis Bruxelles).
- **Les autres villes ont peu de demandes proches d'elles.** Liège n'a pas de voisine plus proche d'elle que de Bruxelles, à part Namur. Gand envoie vers Lille et Ostende, mais avec des tickets d'une place.
- **Pour que la succursale compte plus, il faut changer des destinations** :
  - ajouter 2 ou 3 demandes vers les voisines de la succursale (pour Anvers : Gand, Londres ; pour Liège : Namur, Paris par Namur) ;
  - ou bien tourner vers Londres 2 demandes de Gand ou d'Anvers (D02, D19), si on choisit Anvers ou Ostende.
- Ces demandes changent de ville de départ, donc il faut **relire leurs lettres** : D04, D05 et D15 pour Londres, avec Anvers ou Ostende.

## Limites

- Le robot n'utilise ni les correspondances voulues, ni le trombone, ni les cartes d'action (sauf la pioche), et il achète au hasard.
- Un vrai joueur se situe sans doute entre les deux robots.
- La succursale est imitée : ni bordereau « Départ », ni carte. Seule la règle de départ est simulée.
- Chaque réglage est joué sur 150 parties. Les écarts de moins de 2 points ne sont pas significatifs.
