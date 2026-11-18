# Le bureau carbone — version 0 pour le programmeur

Nov 17, 2026 · @Sophie

## Ce qui a changé depuis le 10 novembre

Le jeu n'est plus une pile de dossiers à options : c'est un **deckbuilder sur une carte**, joué en tour par tour, une journée par tour. Ce document remplace le [GDD développeur du 10 novembre](https://claude.ai/artifact/DPLkMyinT9bmecRmS3sc77) pour tout ce qui suit. Les personnages du 10 novembre sont gardés.

| Avant (10 nov. et versions intermédiaires) | Maintenant (17 nov.) |
| --- | --- |
| Une pile de 3 ou 4 dossiers par époque, chacun avec 2 ou 3 options écrites | 6 journées par époque. Chaque jour, on pose des cartes de transport sur la carte, puis on y fait monter des voyageurs |
| Le bureau est l'écran principal, la carte est secondaire | La carte est le plateau de jeu |
| Horloge en temps réel, patron, client qui choisit à ta place | Tour par tour, pas de temps réel. Toutes les demandes du jour sont visibles dès le matin |
| Durée d'un voyage tirée au hasard dans une fourchette | Durée calculée : jours = longueur du tronçon ÷ vitesse, arrondi au-dessus |
| Variables cachées enfants, monde et flags | Plus de jauges cachées. La pollution devient des cartes Suie qui encombrent le deck, et elle se voit sur la carte |
| Arbre des dossiers, conditions sur les flags | Les familles changent de version selon la réussite de l'ancêtre (variante « ok » ou « ko ») |
| 2020 en journée en direct | Les trois époques ont les mêmes règles, seules les données changent |
| Imprévus, puis événements annoncés (ajoutés le 13 nov.) | Tous les événements sont retirés pour la jam |
| Foule de bulles qui grossissent | Salle d'attente, sans urgence, avec « Revenez demain » |
| Voyageurs anonymes | Seulement des personnages nommés |
| Dates : 2 mars 1840, 7 mars 1960, 10 février 2020 | 2–7 mars 1840, 11–16 avril 1960, 10–15 février 2020 |

Pas encore redécidé depuis le 10 novembre : le prologue et la fin en 2100, et ce que deviennent les dossiers de ta propre famille (Paul, Rose, Théo).

## Le principe

Tu tiens l'agence de voyage Vandermeulen, à Bruxelles, transmise de génération en génération : 1840, 1960, 2020. Chaque jour, tu organises les trajets de tes voyageurs avec un deck de cartes de transport.

- **Les cartes** sont les transports avec qui l'agence travaille. Piste à confirmer : une carte est un véhicule réservé, avec plusieurs places.
- **L'argent** est la caisse de l'agence. Il paie les trajets et les cartes, et c'est aussi le score.
- **Les familles** Vandenberghe, Martens et Delcourt reviennent d'une époque à l'autre.
- **Le ton** : on ne parle jamais de carbone. La pollution se voit : arbres qui disparaissent, fumées, carte qui s'assombrit.
- **Une partie = une époque = 6 journées.** Pour l'instant, chaque époque se joue seule ; l'enchaînement des trois viendra plus tard.

## Une journée

Chaque journée est un tour en quatre temps. C'est ce que font les maquettes, sauf la salle d'attente (voir plus bas).

1. **Le matin** : +6 F dans la caisse. On pioche 4 cartes. Les nouveaux voyageurs du jour entrent dans la salle d'attente ; ceux qui sont sur le banc depuis hier y sont toujours.
2. **La journée** : on pose des cartes sur la carte pour former des trajets, puis on y fait monter des voyageurs. On peut jouer des cartes action.
3. **Le soir, dans cet ordre** :
   1. Les trajets qui ont au moins un passager partent : on paie le coût de leurs cartes, et chaque point de fumée ajoute une carte Suie au deck. Les trajets vides sont annulés sans rien payer.
   2. Les voyageurs dont le trajet se termine ce jour-là arrivent : prime pleine s'ils sont à l'heure, 1 F s'ils sont en retard. Une famille à l'heure ajoute aussi une carte Prime au deck.
   3. La salle d'attente se vide, sauf le banc (voir plus bas).
   4. Toute la main va à la défausse.
   5. Le comptoir : on peut acheter des cartes.
4. **La nuit** : les véhicules en route avancent d'un jour sur la carte.

- **Jour d'arrivée** : un trajet parti le jour J arrive le soir du jour J + (somme des jours de ses tronçons) − 1. Un voyageur est à l'heure si ce jour est inférieur ou égal à son délai.
- **Fin de partie** : après le soir du 6e jour. Les familles encore en route ou en attente comptent comme échouées. On affiche l'argent, le sort des familles (texte « ok » ou « ko ») et la carte telle qu'on l'a laissée.
- Cet ordre est celui de la [maquette 1840](https://claude.ai/artifact/AH2VpZF4gM4bTf7uHcgqzg), relu dans son code le 17 novembre.

## La carte et les trajets

Un trajet est une chaîne de cartes posées bout à bout sur des tronçons, toujours au départ de Bruxelles. Le réseau ne change pas pendant la partie.

- **Tronçon** : deux villes, un type (route, rail, mer ou air) et une longueur en étapes.
- **Poser une carte** : glisser la carte vers la carte. Elle se colle au tronçon compatible le plus proche du pointeur ; on ignore les 30 premiers pixels autour de la ville de départ, là où toutes les lignes se touchent. Tout marche aussi au clic : carte, puis tronçon.
- **Ce qu'une carte accepte** : un transport ne va que sur son type de tronçon. La première carte d'un trajet touche Bruxelles. Une carte posée au bout d'un trajet le prolonge, vers une ville où ce trajet n'est pas encore passé.
- **Argent** : on ne peut pas poser une carte si la caisse, moins le coût des trajets déjà prévus, ne la couvre pas. On paie le soir, au départ.
- **Durée d'un tronçon** : jours = longueur ÷ vitesse, arrondi au-dessus (vitesse 1 au minimum). Un tronçon qui prolonge un trajet part quand le précédent arrive.
- **Places** : chaque tronçon affiche ses places occupées (ex. 2/3). Un voyageur occupe une place sur chaque tronçon jusqu'à sa ville, et ses places comptent (un cas peut en demander plusieurs).
- **Monter** : glisser un voyageur sur un trajet qui passe par sa ville. Il descend chez lui.
- **Retirer** : cliquer l'étiquette d'un tronçon le retire, avec tous ceux qui le suivent. Les voyageurs qui n'atteignent plus leur ville retournent dans la salle d'attente. Cliquer l'étiquette d'un passager le renvoie dans la salle d'attente.
- **Un trajet parti ne peut plus être annulé.**
- **La ligne de train Bruxelles–Liège (1840)** n'ouvre plus au jour 4 : elle devient une amélioration à acheter. Son prix et le moment où on l'achète restent à décider. Même question pour l'autoroute Bruxelles–Lille de 1960, qui ouvre encore au jour 4 dans l'éditeur.

## La salle d'attente

La salle d'attente remplace la foule de bulles : la colonne de droite de l'écran, agrandie grâce à la place libérée par les annonces d'événements. Maquette : [5 pistes pour la foule](https://claude.ai/artifact/4QHTra9DGtLRmbALKCbjFR), piste 2.

**Ce qui est décidé**

- Que des personnages nommés, pas d'anonymes.
- Toutes les demandes du jour sont visibles dès le matin. Rien ne se cache, les bulles ne se chevauchent plus.
- Plus de bulle qui grossit : pas d'urgence.
- Chaque personne est un personnage dessiné, avec une bulle qui montre sa ville, son délai, sa prime et ses places. Les familles se distinguent par la couleur, mais elles sont assises avec tout le monde.
- **« Revenez demain »** : on glisse une personne sur le banc « Depuis hier ». Elle sera encore là le lendemain.
- Le soir, ceux qu'on n'a ni servis ni mis sur le banc s'en vont. Une famille qui s'en va compte comme échouée.

**Propositions, à régler par l'équilibrage** (mettre ces valeurs en paramètres)

| Réglage | Valeur de départ proposée |
| --- | --- |
| Places sur le banc | 2 |
| Perte sur la prime, par nuit passée sur le banc | 1 F |
| Le délai continue de courir sur le banc | Oui |
| Nouveaux cas par jour | 3 |
| Refuser quelqu'un | 1 F, comme dans les maquettes |

- Question : une personne déjà sur le banc peut-elle y rester une deuxième nuit ?
- La carte action Porte-voix (« la foule patiente un jour de plus ») n'a plus de sens sans urgence : elle est à redéfinir.

## Le deck et le comptoir

Le joueur choisit son deck de départ (8 cartes) et en pioche 4 par jour.

- **Pioche et défausse** : une carte jouée va à la défausse ; elle ne revient pas quand le véhicule arrive. Quand la pioche est vide, on remélange la défausse.
- **Le deck de départ** : les decks proposés au choix restent à définir. Dans les maquettes, c'est provisoire : 3 cartes fixes, plus un pack de 3 cartes choisi parmi 2, soit 6 cartes et pas 8.
- **Suie** : une carte morte, ajoutée au deck pour chaque point de fumée d'un trajet parti. Elle encombre la main. Son effet visible sur la carte est à redéfinir.
- **Prime** : ajoutée au deck quand une famille arrive à l'heure. Dans les maquettes, la piocher rapporte 2 F. À redéfinir, comme la Plantation.
- **Les cartes action** : piocher 2 cartes, retirer de la Suie, Express (+1 de vitesse au prochain tronçon posé), et le Porte-voix, à redéfinir. Leurs noms changent selon l'époque (voir plus bas).
- **Le comptoir du soir** (maquettes, provisoire) : 3 cartes tirées au hasard, à acheter de 3 à 8 F selon la carte, et un service à 5 F qui retire une Suie du deck (Ramonage en 1840, Replanter en 1960, Compenser en 2020). L'argent dépensé là est perdu pour le score.
- **À décider ailleurs** : quelles cartes on gagne le soir, leur rareté et leur prix.

## Les personnages

Il existe aujourd'hui 4 à 5 cas nommés par époque ; il en faut autour de 15 (proposition, environ 3 par jour sur 6 jours). Les autres restent à écrire. Tous viennent de deux sources : l'[éditeur](https://claude.ai/artifact/TFTzU2Z8yEd6aN9cT78t57) (les familles, chiffres à jour) et l'[arbre des dossiers](https://claude.ai/artifact/DgHkjwnW1jdzQRp6aDUaq4) du 10 novembre (les autres). Rien n'est inventé ici.

- **Délai** = dernier jour où la personne peut arriver à l'heure.
- **Variante** : en 1960 et 2020, chaque famille a deux versions. On montre « ok » si l'ancêtre est arrivé à l'heure à l'époque d'avant, « ko » sinon. Tant que les époques se jouent séparément, la variante est tirée au hasard sur l'écran d'accueil, et on peut cliquer pour la changer.
- **Cas repris de l'arbre** : la ville vient du texte du dossier. La prime est celle de la ville dans l'éditeur, en attendant l'équilibrage. On compte 1 place, sauf mention contraire.
- **Un quatrième fil existe déjà dans l'arbre** : Émile Lambert (1840), puis Claire Lambert (1960), puis Amina Diallo (2020), chacun conditionné au succès du précédent.

### 1840

| Qui | Ville | Jour | Places | Délai | Prime | Réplique |
| --- | --- | --- | --- | --- | --- | --- |
| Marie Vandenberghe (famille) | Anvers | 1 | 1 | jour 2 | 10 F | « Mon fils Jan embarque à Anvers demain soir ! » |
| Dr Peeters, pour les Martens (famille) | Gand | 2 | 1 | jour 2 | 10 F | « Un remède pour le petit Martens, ce soir ! » |
| M. Delcourt, filateur (famille) | Londres | 3 | 3 | jour 5 | 20 F | « Dix tonnes de draps pour Londres ! » |
| Émile Lambert, savant | Paris | à placer | 1 | 4 jours après son arrivée | 14 F | Son rival présente la même découverte à l'Académie dans quatre jours. |
| Paul, ton fils, 10 ans | Gand | à placer | 1 | à définir | à définir | Admis au collège de Gand. Le 10 nov., ce voyage coûtait 4 F au lieu de rapporter. |

- Lambert : le 10 nov., il partait en montgolfière ; ce transport n'existe plus.
- Delcourt proposait aussi d'investir dans une ligne de chemin de fer pour son charbon. Piste (non décidée) : c'est lui qui vend l'amélioration de la ligne Bruxelles–Liège.

### 1960

| Qui | Variante | Ville | Jour | Places | Délai | Prime | Réplique |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Mary Vandenberghe (famille) | ok | Londres | 1 | 1 | jour 2 | 12 F | « Mon avion pour Chicago part de Londres demain soir ! » |
| Mary Vandenberghe (famille) | ko | Anvers | 1 | 1 | jour 1 | 6 F | « On dit que ma famille venait d'Anvers… » |
| Clinique Martens (famille) | ok | Paris | 2 | 1 | jour 3 | 14 F | « La petite Lise doit être opérée à Paris demain ! » |
| Mme Martens (famille) | ko | Paris | 2 | 1 | jour 3 | 5 F | « Ma fille Lise est malade. On n'a pas d'argent. » |
| Delcourt & Fils (famille) | ok | Milan | 3 | 2 | jour 5 | 24 F | « Nos échantillons doivent être à Milan avant vendredi ! » |
| Mme Delcourt (famille) | ko | Lille | 3 | 1 | jour 4 | 6 F | « Je suis couturière. Une robe pour un mariage à Lille ! » |
| Pr Claire Lambert | si Émile a réussi | Rome | à placer | 1 | 3 jours après son arrivée | 18 F | Arrière-petite-nièce d'Émile, elle présente ses travaux à Rome. |
| Rose-Marie, petite-fille de Rose | — | Nice | à placer | — | samedi | — | Elle se marie à Nice. **Nice n'est pas sur la carte de 1960.** |

### 2020

| Qui | Variante | Ville | Jour | Places | Délai | Prime | Réplique |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Noah Vandenberghe (famille) | ok | Lisbonne | 1 | 1 | jour 4 | 15 F | « Mon Erasmus commence à Lisbonne jeudi ! » |
| Noah Vandenberghe (famille) | ko | Lisbonne | 1 | 1 | jour 4 | 10 F | « Lisbonne, jeudi. Je pars seul, sans adresse. » |
| Clinique Martens (famille) | ok | Paris | 2 | 1 | jour 2 | 14 F | « Un greffon pour Yanis, 9 ans, opéré à Paris ce soir ! » |
| Hôpital de Gand (famille) | ko | Paris | 2 | 1 | jour 2 | 8 F | « Un greffon pour Yanis. Il doit être à Paris ce soir. » |
| Groupe Delcourt (famille) | ok | Milan | 3 | 1 | jour 5 | 26 F | « Le PDG signe à Milan vendredi matin. Un jet ? » |
| Atelier Delcourt (famille) | ko | Paris | 3 | 2 | jour 5 | 7 F | « Une petite collection à livrer au salon de Paris. » |
| Dr Amina Diallo | si Claire a réussi | New York | à placer | 1 | le lendemain de son arrivée | 26 F | Elle présente ses travaux sur la montée des eaux à New York. |
| Potager de la friche Delcourt | si l'atelier Delcourt a survécu | Milan | à placer | 1 | à définir | 12 F | 30 kg de semences anciennes pour une banque de graines. « Petit budget, grandes convictions ! » |
| Théo, ton fils | — | Paris | à placer | 2 ? | samedi | à définir | « Tu viens avec moi à la marche pour le climat ? » |

- Les dossiers de ta propre famille (Paul, Théo, Rose, le séminaire) supposaient la jauge « enfants », qui n'existe plus. Il faut décider s'ils restent des voyageurs comme les autres.
- Les textes de réussite et d'échec de chaque famille sont dans l'éditeur (onglet Rencontres).

## Les trois époques

Les règles sont les mêmes aux trois époques ; seules les données changent. Toutes les valeurs ci-dessous viennent de l'[éditeur](https://claude.ai/artifact/TFTzU2Z8yEd6aN9cT78t57), qui fait foi.

|  | 1840 | 1960 | 2020 |
| --- | --- | --- | --- |
| Journées | 2–7 mars 1840 | 11–16 avril 1960 (avant Pâques) | 10–15 février 2020 |
| Style | Noir et blanc, encre | Ligne claire couleur | Comics |
| Villes (Bruxelles comprise) | 9 : Anvers, Gand, Ostende, Liège, Namur, Lille, Paris, Londres | 12 : Anvers, Gand, Ostende, Lille, Amsterdam, Cologne, Paris, Londres, Genève, Milan, Rome | 12 : Anvers, Amsterdam, Paris, Londres, Berlin, Vienne, Milan, Barcelone, Rome, Lisbonne, New York |
| Tronçons | 18 (route, rail, mer) | 29 (+ air) | 28 (+ air) |
| Deck de départ des maquettes | 2 diligences, 1 cavalier | 2 autocars, 1 voiture | 2 covoiturages, 1 TGV |
| Piocher 2 cartes | Télégraphe | Téléphone | Smartphone |
| Retirer de la Suie | Ramoneur | Plantation | Plantation |
| Porte-voix (à redéfinir) | Porte-voix | Haut-parleur | Notification |
| Service du comptoir | Ramonage | Replanter | Compenser |
| « Rapide » à partir de | vitesse 3 | vitesse 3 | vitesse 4 |

**Règle d'équilibrage des transports** : chaque transport est bon sur 2 points au plus, parmi rapide, beaucoup de places (4 ou plus) et propre (fumée 0).

| Époque | Transport | Type | Vitesse | Places | Coût | Fumée | Prix au comptoir |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1840 | Diligence | route | 1 | 3 | 2 F | 0 | 5 F |
| 1840 | Cavalier | route | 2 | 1 | 2 F | 0 | 4 F |
| 1840 | Messager | route | 3 | 1 | 4 F | 0 | 7 F |
| 1840 | Malle-poste | route | 2 | 2 | 4 F | 0 | 7 F |
| 1840 | Voilier | mer | 1 | 4 | 3 F | 0 | 6 F |
| 1840 | Bateau à vapeur | mer | 2 | 4 | 2 F | 2 | 5 F |
| 1840 | Train à vapeur | rail | 3 | 6 | 2 F | 2 | 5 F |
| 1960 | Voiture | route | 3 | 2 | 2 F | 1 | 5 F |
| 1960 | Autocar | route | 2 | 6 | 2 F | 1 | 5 F |
| 1960 | Avion à réaction | air | 5 | 4 | 4 F | 3 | 7 F |
| 1960 | Train électrique | rail | 3 | 3 | 4 F | 0 | 7 F |
| 1960 | Train de nuit | rail | 2 | 6 | 3 F | 0 | 6 F |
| 1960 | Car-ferry | mer | 2 | 6 | 2 F | 2 | 5 F |
| 2020 | TGV | rail | 4 | 3 | 4 F | 0 | 7 F |
| 2020 | Train de nuit | rail | 3 | 6 | 3 F | 0 | 6 F |
| 2020 | Avion low-cost | air | 5 | 6 | 1 F | 3 | 4 F |
| 2020 | Jet privé | air | 6 | 1 | 6 F | 4 | 8 F |
| 2020 | Covoiturage | route | 3 | 4 | 1 F | 1 | 4 F |
| 2020 | Vélo-cargo | route | 1 | 2 | 1 F | 0 | 3 F |

- Les tronçons de chaque époque (villes, type, longueur) sont dans l'onglet Lieux de l'éditeur.
- Les positions des villes ne sont pas dans l'éditeur : elles dépendent du dessin de la carte.
- Les événements de 1960 et 2020 (brouillard, grève, tempête…) sont retirés, comme ceux de 1840.

## Retiré, provisoire, à équilibrer

Le squelette est posé ; l'équilibrage commence maintenant. Tout chiffre de ce document est un paramètre, jamais une constante dans le code.

**Retiré pour la jam** : les événements annoncés, les fumées sur Bruxelles (−3 F le lendemain), les bulles qui grossissent, les voyageurs anonymes, l'horloge en temps réel, le patron, l'arbre des dossiers comme mécanique.

**Paramètres à régler**

| Paramètre | Valeur actuelle | Source |
| --- | --- | --- |
| Journées par époque | 6 | maquettes |
| Argent au matin | +6 F | maquettes |
| Cartes piochées par jour | 4 | maquettes |
| Taille du deck de départ | 8 | décision du 17 nov. (6 dans les maquettes) |
| Nouveaux cas par jour | 3 | proposition |
| Places sur le banc | 2 | proposition |
| Perte de prime par nuit sur le banc | 1 F | proposition |
| Prime d'un voyageur en retard | 1 F | maquettes |
| Refuser quelqu'un | 1 F | maquettes |
| Cartes au comptoir | 3 | maquettes |
| Service du comptoir (retirer une Suie) | 5 F | maquette 1840 |
| Piocher une Prime | +2 F | maquettes, à redéfinir |

**À décider** : les decks de départ proposés, les cartes gagnées le soir et leur rareté, le nouveau rôle des Suie, Primes et Plantation, le Porte-voix, le prix des améliorations (ligne de Liège), le passage du deck d'une époque à l'autre, le prologue et la fin en 2100.

## Pour Unity

Même principe que le 10 novembre : les règles en C# pur, testables sans scène, et l'interface qui ne fait qu'afficher l'état. Les données viennent de l'éditeur ; un export JSON reste à faire, avec les mêmes noms de champs que la base.

| Donnée | Champs (noms de l'éditeur) |
| --- | --- |
| Ville | cle, nom, epoque, position sur le dessin (à ajouter) |
| Tronçon | cle, a, b, type (road, rail, sea, air), longueur |
| Carte transport | cle, nom, type, vitesse, places, cout, fumee, comptoir (prix), depart (nombre dans le deck de départ) |
| Carte action | cle, nom, cout, effet (draw, clean, plant, calm, express), texte |
| Cas (voyageur) | qui, famille, variante (ok, ko), jour, destination, places, delai, prime, replique, texteOk, texteKo |
| Paramètres | tous ceux de la section précédente, par époque |

| Classe | Rôle |
| --- | --- |
| GameState | jour, argent, pioche, main, défausse, salle d'attente, banc, trajets en préparation, voyages en route, sort des familles |
| RouteBuilder | vérifie et pose une carte (type, départ de Bruxelles ou bout de trajet, argent), calcule les jours par tronçon, vérifie les places |
| WaitingRoom | cas du jour, banc et sa limite, « Revenez demain », départs du soir |
| DayFlow | machine à états : Matin → Journée → Soir (départs, arrivées, salle d'attente, défausse, comptoir) → Nuit, × 6 → Fin |
| MapView | tronçons, aimantation des cartes, étiquettes de places, véhicules qui avancent |

**Tests prioritaires** : durée d'un trajet sur plusieurs tronçons, places sur chaque tronçon, ordre du soir, remélange de la défausse. Une partie automatique (un robot) servira ensuite à l'équilibrage.

Sources : [maquette 1840](https://claude.ai/artifact/AH2VpZF4gM4bTf7uHcgqzg) · [maquette 1960](https://claude.ai/artifact/9uwwyYrzPsVgdMqPDDHkis) · [maquette 2020](https://claude.ai/artifact/M1JEZ6iM9j25fXz6knLwJg) · [éditeur](https://claude.ai/artifact/TFTzU2Z8yEd6aN9cT78t57) · [arbre des dossiers](https://claude.ai/artifact/DgHkjwnW1jdzQRp6aDUaq4) · [5 pistes pour la foule](https://claude.ai/artifact/4QHTra9DGtLRmbALKCbjFR)
