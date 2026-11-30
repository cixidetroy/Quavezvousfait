# 1960 et 2020 : raccords et équilibrage (30 nov., soir)

Outil : `Outils/simulateur/Epoques.cs`. Les 5 robots (Pressé, Soigneux, Casanier, Scrupuleux, Voyageur) jouent avec les règles d'aujourd'hui :
- un ticket = un tronçon ;
- 1 Suie par trajet qui fume ;
- les tickets posés reviennent en fin de semaine ;
- paiement des tickets à l'ouverture du guichet ;
- amélioration par type ;
- la Suie repart à 0 à chaque époque.

On mesure de deux façons :
- **à la suite** : 1840, puis 1960, puis 2020. C'est la vraie partie : l'argent et le deck passent d'une époque à l'autre ;
- **chaque monde seul**, en partant de 3 F.

Il y a 200 parties par robot. Les variantes ont été mesurées sur des copies des données, jamais dans le jeu, avant d'en garder deux.

## Ce qui a changé dans le jeu

| Quoi | Avant | Après | Pourquoi |
|---|---|---|---|
| Billets de 2020 (les 195 qui étaient des valeurs de test) | 2 F par place | **3 F par place** | 2020 rapportait deux fois moins que 1960 |
| Cascade de 1960 : seuil de pollution | 4 Suie | **6 Suie** | Enracinement n'arrivait presque jamais |
| Cascade de 1960 : seuil d'étranger | 3 voyageurs | **5 voyageurs** | même raison |
| `gen1960.ps1` / `gen2020.ps1` : argent de départ | copié de 1840 (10 F depuis ce matin) | **0 F** | la caisse de l'époque d'avant passe déjà en entier ; sinon on recevait 10 F de plus à chaque époque |

Les billets fixés un par un (N10, N21 à 0 F) n'ont pas bougé. Tout se défait en remettant 2 dans `gen2020.ps1` (`$billetParPlace`) et 4 / 3 dans `parametres` du JSON.

## Les chiffres (moyenne des 5 robots, par partie)

### À la suite : quel monde on atteint

| Monde de 1960 | Avant (1 000 parties) | Après |
|---|---|---|
| Essor | 443 | 264 |
| Ouverture | 526 | 343 |
| Enracinement | **31** | **393** |

| 1960, à la suite | À l'heure | Billets | Frais | Argent à la fin |
|---|---|---|---|---|
| Enracinement | 86 % | 106 F | −43 F | 16 F |
| Essor | 70 % | 95 F | −43 F | 8 F |
| Ouverture | 60 % | 85 F | −45 F | 13 F |

### 2020 : ce que rapportent les billets

| 2020, chaque monde seul | Billets avant | Billets après | Frais | À l'heure |
|---|---|---|---|---|
| Sous terre | 57 | 86 | −27 | 96 % |
| Autarcie heureuse | 49 | 73 | −24 | 86 % |
| Europe mosaïque | 48 | 72 | −29 | 74 % |
| Musée vivant | 46 | 69 | −28 | 73 % |
| Ville insatiable | 42 | 66 | −37 | 77 % |
| Ère spatiale | 43 | 65 | −38 | 77 % |
| Pays-jardin | 40 | 66 | −51 | 72 % |
| Monde des vestiges | 34 | 54 | −32 | 65 % |
| Monde-Marché | 30 | 47 | −24 | 53 % |

Pour comparer, 1960 rapporte 70 à 106 F, et 1840 77 F.

## Ce qui ressort

1. **La Suie ne s'accumule plus** d'une époque à l'autre : en fin d'époque, 0 à 14 Suie, contre 20 à 50 auparavant. Le problème n° 1 du rapport de la nuit est réglé par la règle « la Suie repart à 0 ».
2. **2020 rapporte maintenant comme 1960.** Pays-jardin n'est plus déficitaire : 66 F de billets pour 51 F de frais, contre 40 pour 51 avant.
3. **Joué seul, 1960 est dur pour Essor et Ouverture** (49 à 55 % à l'heure). Joué à la suite, avec l'argent et le deck de 1840, il est plus facile (60 à 70 %). Une vraie partie passe toujours par 1840, donc c'est le chiffre « à la suite » qui compte.
4. **Monde-Marché reste le plus dur** (53 %). Son deck n'a aucun ticket sans fumée (jet privé, avion low-cost, autocar), et Paris est demandé 5 fois. Les robots « propres » refusent 11 voyageurs par partie. C'est cohérent avec le thème du monde ; donner une case de plus aux délais ne change rien (mesuré).
5. **Sous terre reste beaucoup trop facile** (96 %), parce que le métro (6 places, vitesse 3, sans fumée, 2 F) fait tout. Enlever un jour aux délais ne le fait descendre qu'à 92 %. Mais les robots n'y arrivent presque jamais (1 partie sur 1 000).
6. **Les futurs de 2020 sont très inégaux.** En suivant la partie, on atteint surtout Europe mosaïque, Musée vivant et Pays-jardin. Monde-Marché, Sous terre et Monde des vestiges n'arrivent presque jamais. Les robots ne visent aucun futur (le monde se décide par les dossiers-signatures et les pratiques), donc ce n'est pas une mesure d'un vrai joueur.

## Raccords vérifiés à l'écran (3 mondes de 1960, 9 de 2020)

- Corrigé : la pancarte « Oust » se posait sur la carte en 1960 et en 2020, depuis la cour de Gabriel.
- Corrigé : la légende de la Feuille de route ne montrait que Route, Rail et Eau ; elle montre maintenant les lignes de l'époque (air, espace, galerie…).
- Bon partout : les cartes, les cadres, le casier, les tickets, la Feuille de route, les comptoirs et les fonds de chaque monde.
- Le tutoriel ne se joue qu'en 1840 ; ses textes n'ont pas à suivre les autres époques.

## Propositions, pas appliquées (à toi de voir)

| # | Proposition | Effet attendu |
|---|---|---|
| A | Sous terre : métro à 4 places (au lieu de 6) | revenir vers 80 % |
| B | Monde-Marché : un train dans le deck à la place d'un autocar | une voie propre ; vers 65 % |
| C | Futurs de 2020 : vérifier que chaque futur a assez de dossiers-signatures | des mondes de 2020 moins déséquilibrés |
| D | Argent de départ d'une partie commencée directement en 1960 ou 2020 (menu) : 10 F comme 1840 | seulement pour les tests et le menu ; la vraie partie n'est pas touchée |
