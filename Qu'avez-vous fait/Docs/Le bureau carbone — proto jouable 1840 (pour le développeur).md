# Le bureau carbone — proto jouable 1840 (pour le développeur)

Nov 18, 2026 · @Sophie

Tout ce qui manquait pour jouer 1840 de bout en bout est rempli ici. Sophie a validé les décisions du 18 novembre ; le reste est une proposition de Claude, marquée comme telle, à intégrer telle quelle pour pouvoir tester.

## Règles qui changent

Ce tableau remplace les lignes correspondantes de la version 0. « Décidé » = validé par Sophie le 18 nov. ; « Proposition » = inventé pour le proto, à revoir.

| Sujet | Version 0 (17 nov.) | Maintenant | Statut |
| --- | --- | --- | --- |
| Deck de départ | 6 cartes (packs) | 3 decks de 8 cartes au choix à l'accueil | 8 cartes décidé ; decks en proposition |
| Carte | Piste : véhicule réservé | Une carte est un véhicule réservé, avec plusieurs places | Décidé |
| Suie | Carte morte ajoutée par point de fumée | Inchangé : chaque point de fumée d'un trajet parti ajoute une Suie au deck. Pas de jauge, pas de malus d'argent | Décidé |
| Prime (carte) | Ajoutée au deck par une famille à l'heure | Retirée. Une famille rapporte seulement sa prime en argent | Décidé |
| Plantation | À redéfinir | Retirée en 1840 | Décidé |
| Ramoneur | Retire une Suie du deck | Inchangé | Comme la version 0 |
| Porte-voix | Personne ne quitte la salle ce soir-là | Cette nuit, les personnes sur le banc ne perdent pas de prime | Proposition |
| Ramonage (service du comptoir) | 5 F : retire une Suie | Inchangé | Comme la version 0 |
| Places sur le banc | 2 | Pas de limite | Décidé |
| Prime sur le banc | −1 F par nuit | −1 F par nuit, jamais moins de 0 F | Décidé (plancher en proposition) |
| Délai sur le banc | Continue de courir | Continue de courir | Décidé |
| Plusieurs nuits sur le banc | Non | Oui, autant de nuits que le délai le permet | Décidé |
| Délais affichés | Numéro de jour | Jour de la semaine : « au plus tard jeudi ». Jour 1 = lundi 2 mars 1840 … jour 6 = samedi 7 mars 1840 | Décidé (formulation en proposition) |
| Comptoir | 3 cartes au hasard | 3 cartes tirées selon la rareté : commune ×6, peu commune ×3, rare ×1 | Proposition |
| Ligne Bruxelles–Liège | Amélioration, prix à décider | En vente au comptoir 8 F, une fois par partie, utilisable dès le lendemain | Proposition (prix du développeur gardé) |
| Bouton Refuser | Retiré par le développeur | Retiré. Au guichet : « Attendez un peu » (renvoie dans la file) et « Revenez demain » (banc). Voir la maquette plus bas | Décidé |
| Fin de partie | Argent, sort des familles, carte | Idem, plus le nombre de Suie dans le deck (gardé pour l'enchaînement avec 1960) | Proposition |

Les coûts de pose et les prix au comptoir restent ceux de l'éditeur : Sophie les retravaillera après les premiers tests.

## La salle d'attente (maquette v2 de Sophie)

La salle d'attente a un guichet, une file et un banc. Ce sont les règles du tableau ci-dessus qui font foi, pas les chiffres du dessin.

&#91;image: Maquette de la salle d'attente v2, jours 1 et 2\]

- **Au guichet** : une personne à la fois, avec sa réplique, sa ville, ses places, son délai et sa prime. Deux boutons : « Attendez un peu » la renvoie dans la file ; « Revenez demain » la met sur le banc.
- **Dans la file** : les autres voyageurs du jour, en petites bulles. Ceux qui reviennent du banc portent le badge « Depuis hier ».
- **Monter** : on glisse n'importe qui sur un trajet, depuis le guichet ou la file.
- **Le banc (« Revient demain »)** : en bas de la colonne.

À ignorer sur le dessin, tranché autrement :

- le banc limité à 2 places (« 0/2 ») : il n'a pas de limite, donc pas de compteur sur 2 ;
- « avant la fin du jour 2 » : afficher le jour de la semaine (« au plus tard mardi ») ;
- le texte de Marie (couturière, l'Amérique) : garder celui du tableau des cas.

## Cartes et decks de départ

Les 11 cartes de 1840 et les 3 decks de départ sont dans le Sheet [Le bureau carbone — cartes de 1840](https://claude.ai/artifact/DQkre3mziqbAJp5gHpxBpX) (onglets « Cartes 1840 » et « Decks de départ »). Vitesse, places, coût, fumée et prix au comptoir sont ceux de l'éditeur ; rareté, nouveaux effets et decks sont des propositions.

| Deck | Contenu (8 cartes) | Ce qu'il favorise |
| --- | --- | --- |
| La poste | 3 diligences, 2 cavaliers, 1 malle-poste, 1 messager, 1 Télégraphe | Route, propre, aucune carte de mer |
| Le vent | 3 diligences, 1 cavalier, 1 malle-poste, 1 messager, 1 voilier, 1 Express | Propre, peut aller à Londres |
| La vapeur | 3 diligences, 1 cavalier, 1 train à vapeur, 1 bateau à vapeur, 1 Télégraphe, 1 Porte-voix | Rapide et rentable, mais remplit le deck de Suie |

Les anciens packs et le deck fixe de 3 cartes disparaissent.

## Les 14 cas de 1840

Villes, places, délais et primes viennent de la version 0. Nouveautés : le délai affiché en jour de la semaine, la prime de Paul (0 F) et les textes des 11 cas qui n'en avaient pas (propositions). Les textes des trois familles viennent de l'éditeur. Ils remplacent ceux écrits provisoirement pour Lambert et Paul.

| Jour | Qui | Ville | Places | Délai affiché | Prime | Si à l'heure | Si en retard ou parti |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Lundi | Marie Vandenberghe (famille) | Anvers | 1 | au plus tard mardi | 10 F | Marie a serré Jan dans ses bras sur le quai d'Anvers. | Le bateau de Jan était parti. Marie ne l'a jamais revu. |
| Lundi | Sœur Agathe, béguine | Gand | 1 | au plus tard mardi | 5 F | Agathe arrive à temps pour les vêpres du béguinage. | Le béguinage a fermé ses portes. Agathe dort à l'auberge. |
| Mardi | Dr Peeters, pour les Martens (famille) | Gand | 1 | au plus tard mardi | 10 F | Le petit Martens est sauvé. Il deviendra médecin. | Le remède est arrivé trop tard. L'enfant Martens restera fragile. |
| Mardi | Émile Lambert, savant | Paris | 1 | au plus tard vendredi | 14 F | Émile présente sa découverte à l'Académie. Son nom restera. | Son rival présente la découverte à sa place. |
| Mercredi | M. Delcourt, filateur (famille) | Londres | 3 | au plus tard vendredi | 20 F | Delcourt est ravi. Sa fabrique va grandir. | Delcourt confie ses draps à un concurrent. |
| Mercredi | Les Dewitte, jeunes mariés | Ostende | 2 | au plus tard vendredi | 7 F | Les Dewitte voient la mer pour la première fois. | Le voyage de noces se fera à la maison. |
| Mercredi | Joseph Lenoir, typographe | Lille | 1 | au plus tard jeudi | 7 F | Joseph compose sa première page pour le journal de Lille. | Le journal a pris un autre typographe. |
| Jeudi | Paul, ton fils, 10 ans | Gand | 1 | au plus tard samedi | 0 F | Paul entre au collège de Gand. | Paul fera sa rentrée avec un mois de retard. |
| Jeudi | Mme Wouters, logeuse d'Émile Lambert | Paris | 1 | au plus tard samedi | 14 F | Les carnets d'Émile arrivent avant son discours. | Les carnets restent dans la malle de Mme Wouters. |
| Vendredi | Sergent Maes et une recrue | Liège | 2 | au plus tard samedi | 8 F | La recrue prête serment à la caserne de Liège. | Le sergent Maes est puni pour son retard. |
| Vendredi | Hélène, tante du petit Martens | Gand | 1 | au plus tard samedi | 5 F | Hélène veille le petit Martens. | Hélène arrive quand le petit dort déjà. |
| Vendredi | Pieter, mousse | Ostende | 1 | au plus tard samedi | 7 F | Pieter embarque comme mousse à Ostende. | Le bateau est parti sans Pieter. |
| Samedi | Maître Van Damme, notaire | Anvers | 1 | au plus tard samedi | 5 F | Le testament est signé à temps. | Le testament n'est pas signé. La famille se dispute l'héritage. |
| Samedi | Mme Claes et deux écoliers | Gand | 3 | au plus tard samedi | 5 F | Les écoliers ont vu le chemin de fer ! | Les enfants rentrent déçus. |

- « Au plus tard mardi » = arriver le soir du mardi au plus tard (délai = dernier jour à l'heure, comme dans la version 0).
- Paul rapporte 0 F : c'est ton fils, le voyage est un choix, pas un gain.
- Vérifié par le calcul sur les tronçons de l'éditeur : chaque cas peut arriver à l'heure. Delcourt (train + bateau à vapeur) et Mme Claes (train) seulement en polluant. Lambert a besoin d'au moins un messager, Mme Wouters de deux (le deuxième s'achète), le sergent Maes d'une malle-poste ou de la ligne de Liège.

## Paramètres à mettre dans le JSON

Tous ces chiffres sont des paramètres, jamais des constantes dans le code.

| Paramètre | Valeur | Statut |
| --- | --- | --- |
| Journées | 6 (lundi 2 – samedi 7 mars 1840) | Décidé |
| Argent au départ | 0 F | Comme les maquettes |
| Revenu du matin | 6 F | Comme les maquettes |
| Suie ajoutée par point de fumée | 1 | Comme la version 0 |
| Cartes piochées par jour | 4 | Décidé |
| Taille du deck de départ | 8 | Décidé |
| Places sur le banc | illimité | Décidé |
| Perte de prime par nuit sur le banc | 1 F (plancher 0 F) | Décidé |
| Nuits maximum sur le banc | illimité | Décidé |
| Prime d'un voyageur en retard | 1 F | Comme les maquettes |
| Cartes au comptoir | 3 | Comme les maquettes |
| Poids de rareté au comptoir | commune 6, peu commune 3, rare 1 | Proposition |
| Ramonage (service du comptoir) | 5 F, retire une Suie | Comme la version 0 |
| Ligne Bruxelles–Liège | 8 F au comptoir, une fois, utilisable le lendemain | Proposition |
| Prime de Paul | 0 F | Proposition |

Champs à ajouter dans les données : `rarete` sur chaque carte, `delaiAffiche` (ou calcul du jour de la semaine) sur chaque cas. Effets d'action : `draw`, `express`, `clean` (inchangé), `calm` (devient : le banc ne perd rien cette nuit). Les cartes Prime et Plantation sortent des données de 1840.

## Vérification par un robot simple

Avec la Suie qui encombre le deck, les trois decks servent 8 cas sur 14 environ. La vapeur sauve plus de familles et finit avec plus d'argent, mais avec 4 Suie en moyenne dans le deck. Un robot écrit par Claude en Python (hors Unity) a joué 1 000 parties par deck, sans jamais acheter de Ramonage ; aucune partie ne finit avec une caisse négative.

| Deck | Cas servis à l'heure (sur 14) | Familles à l'heure (sur 3) | Argent final | Suie ajoutées au deck |
| --- | --- | --- | --- | --- |
| La poste | 8,3 | 1,8 | 30 F | 0,7 |
| Le vent | 8,2 | 1,8 | 29 F | 0,5 |
| La vapeur | 7,7 | 2,2 | 35 F | 4,3 |

- Si le robot achète un Ramonage (5 F) dès qu'il le peut, La vapeur tombe à 24 F : nettoyer coûte cher. Les deux autres decks ne bougent presque pas (28 et 27 F).
- Cas presque toujours servis : Marie, Sœur Agathe, Paul, Hélène. Rarement (moins de 35 %) : les Dewitte, Pieter, Mme Wouters, Mme Claes, et Delcourt sans la vapeur.
- Limites du robot : il n'utilise ni l'Express ni le Porte-voix, regroupe peu et achète au hasard. Un joueur fera mieux. Le robot du développeur, sur ces données, donnera des chiffres plus fiables.
- Première version testée : La vapeur avec 2 trains et 1 bateau servait 10 cas sur 14 et dominait les autres decks ; elle n'a plus qu'un train.

## Ce qui attend encore Sophie

Rien de ceci ne bloque le proto 1840.

- [ ] Envoyer la nouvelle maquette du bouton Refuser.
- [ ] Relire les textes des 11 cas et les effets proposés.
- [ ] Retravailler les coûts après les premiers tests.
- [ ] Décider les conséquences de 1840 sur 1960 et 2020 : sort des familles (déjà prévu par les variantes ok/ko), Suie dans le deck, deck transmis.
- [ ] Choisir quelle source fait foi : l'éditeur ou le JSON du jeu. Ce doc n'a rien changé dans l'éditeur.
