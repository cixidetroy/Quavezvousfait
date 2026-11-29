# Le bureau carbone — 1840 : le grand test d'équilibrage (29 nov. 2026)

*Demande de Sophie : un rapport complet sur l'équilibrage de 1840, pour rendre le jeu intéressant et varié. Son impression : les voyages sont trop courts et se ressemblent. Rien n'a été changé dans le jeu : toutes les variantes sont appliquées en mémoire, dans `Outils/simulateur/`. Il n'y a pas de condition de victoire : ce rapport décrit ce que vit le joueur, il ne note pas une difficulté.*

## Comment

- Les vraies règles du jeu (`Scripts/Core`) sont jouées hors d'Unity par 5 robots (voir « Les robots »).
- **300 parties par réglage et par robot**, donc 1 500 parties par réglage. 44 lots de 1 500 parties ont été joués (le profil C est rejoué comme témoin en tête de chaque bloc).
- Le point de départ est le dépôt d'aujourd'hui (branche `proto-1840`, réglage du 29 nov., « option b » comprise).
- Tous les chiffres viennent des fichiers de `Outils/simulateur/resultats/`. Les commandes pour les refaire sont à la fin.
- **Bloqué** : un voyageur est au guichet, le robot veut le servir, et aucun ticket de la main ne l'amène à l'heure ce jour-là. Un voyageur bloqué deux jours compte deux fois.
- **Vrai choix** : au moins deux solutions de la main amènent le voyageur à l'heure, avec un coût, un jour d'arrivée ou une Suie différents.
- **Refus choisi** : le robot dit non (c'est loin, ça fume, c'est moralement mauvais). **Refus subi** : le jeu renvoie le voyageur (encore là le dernier soir, ou plus aucun moyen d'arriver à l'heure).

## 1. L'essentiel en dix lignes

1. **Ton impression est juste.** Aujourd'hui, 43 % des voyages durent 1 jour, 55 % durent 2 ou 3 jours, 2 % durent 4 à 6 jours, aucun ne dure une semaine. 5 % arrivent un samedi ou un dimanche.
2. **Allonger les délais ne suffit pas.** Avec tous les délais doublés, 6 % des voyages durent 4 à 6 jours, et toujours aucun 7 jours. La durée d'un voyage, c'est la distance divisée par la vitesse du ticket ; le délai ne fait que permettre. Les délais longs donnent surtout 5 à 7 points de voyageurs à l'heure en plus.
3. **Ce qui allonge vraiment les voyages** : des distances plus grandes (tout à +1 : 11 % de voyages de 4 à 6 jours, 13 % d'arrivées le week-end) et plus de tickets lents dans le deck (un seul Messager et un seul Voilier au départ, c'est trop peu).
4. **Le jeudi soir vide le guichet.** Le délai court pendant le week-end : un voyageur qui a moins de 6 jours devant lui le jeudi soir est renvoyé par le jeu. Les refus subis tombent presque tous le jeudi.
5. **La caisse bloque les départs.** Les frais d'un ticket se paient avant d'encaisser le billet. Avec 0 F au départ et 3 F le matin, on ne peut pas poser la Diligence (4 F) le premier jour. 3 blocages par partie viennent seulement de là. Avec 0 F le matin, plus rien ne part de toute la partie.
6. **La Suie supprime le choix de la main.** Dès 4 Suie, toute la main (4 tickets) est tirée au hasard. Le robot Pressé y arrive le jeudi de la semaine 2.
7. **Le lundi, on n'achète presque rien.** Les robots dépensent tout le vendredi ; le lundi il reste 4 à 9 F, et les objets coûtent 9 à 22 F. Aucun objet n'est pris dans plus de 7 % des parties. La ligne de train de Liège n'est jamais achetée.
8. **Le monde Enracinement ne sort jamais** (0 % des 1 500 parties). Le Soigneux finit en Ouverture (99 %), le Voyageur en Essor (99 %) parce qu'il prend le Train. Avec les seuils 8 (Suie) et 6 (étranger), on obtient 50 % Essor, 15 % Ouverture, 35 % Enracinement.
9. **Des demandes sont impossibles.** Aucun ticket de route n'a plus de 3 places : un groupe de 4 pour Paris ou de 5 pour Liège n'est jamais servi (0 %). Les fileuses (6 places) ne partent qu'en Train.
10. **Les changements qui apportent le plus de variété** : (a) des voyageurs patients qui vont loin, avec Paris et Londres plus loin et deux tickets lents de plus (réglage 1 : 19 % de voyages de 4 à 6 jours, 2 % de 7 jours et plus, 15 % d'arrivées le week-end, 80 % à l'heure) ; (b) une main de 5 (vrais choix : de 10,6 à 13,2 par partie) ; (c) 5 F au départ ; (d) les seuils de fin 8 et 6 ; (e) ne plus donner de délai court le jeudi.

## 2. L'état des lieux (bloc 0)

### Les écarts entre le cahier des charges et le dépôt

Le cahier des charges a été écrit avant tes derniers réglages. Je suis parti du dépôt.

| Le cahier des charges dit | Le dépôt dit |
|---|---|
| La main est de 5 tickets | **4** (`ReglageMain.Taille`). Le bloc 6 compare donc 4 (aujourd'hui), 5 et 6. |
| « Moins de 5 tickets libres = pas de choix » | Avec une main de 4 : pas de choix quand il reste 4 tickets libres ou moins. |
| La Diligence et le Voilier sont les tickets lents et propres | Depuis l'« option b » du 29 nov., la **Diligence est rapide** (vitesse 3, 3 places, 4 F, rare). Les lents et propres sont le **Messager** (vitesse 1, 1 place, 1 F) et le **Voilier**. |
| Lignes du lundi : 3 lignes | La ligne Gand–Ostende par mer (semaine 1) **n'est plus jamais proposée** : il n'y a plus d'achats le premier lundi. Il reste 2 lignes. |
| Le deck de départ a 6 tickets | Oui : 2 Cavaliers, 1 Messager, 1 Malle-poste, 1 Diligence, 1 Voilier. |

### Les 29 cas

« Au plus vite » : le nombre de jours du voyage le plus rapide possible, avec des tickets assez grands pour le groupe. Les deux dernières colonnes sont les délais des profils C et D du bloc 4.


| Cas | Qui | Ville | Places | Jour (champ « jour », pas lu avec le tirage) | Condition d'apparition | Délai (fenetre) | Billet | Étranger | Au plus vite, tous tickets | Au plus vite, deck de départ | Profil C | Profil D |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| D01 | Dr Henri Peeters | Gand | 1 | 1 | – | 1 j | 2 F | non | 1 j | 1 j | 1 | 1 |
| D02 | Sœur Agathe | Gand | 1 | 1 | – | 2 j | 2 F | non | 1 j | 1 j | 2 | 2 |
| D12 | Marie Vandenberghe | Anvers | 1 | 1 | – | 2 j | 2 F | non | 1 j | 1 j | 2 | 2 |
| D13 | Élise et Mathieu Verhaegen | Paris | 2 | 1 | – | 6 j | 16 F | oui | 3 j | 3 j | 10 | 10 (sem. 1) |
| D03 | Hélène | Gand | 1 | 2 | après D01 | 2 j | 2 F | non | 1 j | 1 j | 2 | 2 |
| D04 | Auguste Delcourt | Londres | 3 | 2 | – | 3 j | 15 F | oui | 2 j | 3 j | 8 | 8 (sem. 1) |
| D07 | Joseph Lenoir | Lille | 1 | 2 | – | 2 j | 3 F | oui | 1 j | 1 j | 3 | 2 |
| D14 | Victor et Clara Dewitte | Ostende | 2 | 2 | – | 3 j | 8 F | non | 2 j | 2 j | 5 | 6 (sem. 1) |
| D05 | Edward Hargreaves | Londres | 1 | 3 | après D04 ou D06 | 3 j | 5 F | oui | 2 j | 3 j | 6 | 6 (sem. 2) |
| D08 | Émile Lambert | Paris | 1 | 3 | – | 4 j | 8 F | oui | 3 j | 3 j | 7 | 7 (sem. 1) |
| D10 | Élisabeth Claes et ses deux élèves | Gand | 3 | 3 | – | 1 j | 6 F | non | 1 j | 1 j | 1 | 1 |
| D20 | Baron Théodore Vanderlinden | Namur | 1 | 3 | un jour où un autre cas est à 1 jour | 1 j | 3 F | non | 1 j | 1 j | 1 | 1 |
| D06 | Louise Verbruggen et les cinq fileuses | Gand | 6 | 4 | après D04 ou D05 | 2 j | 12 F | non | 1 j | impossible | 3 | 6 (sem. 2) |
| D09 | Adèle Wouters | Paris | 1 | 4 | après D08 | 3 j | 8 F | oui | 3 j | 3 j | 6 | 6 (sem. 2) |
| D11 | Paul | Gand | 1 | 4 | semaine 2 (forcément) | 3 j | 0 F | non | 1 j | 1 j | 3 | 3 |
| D15 | La famille Janssens | Londres | 4 | 5 | – | 4 j | 20 F | oui | 2 j | 3 j | 9 | 9 (sem. 2) |
| D21 | Charlotte Dumont | Liège | 1 | 5 | – | 2 j | 4 F | non | 2 j | 2 j | 3 | 3 |
| D23 | Catherine Moreau | Lille | 1 | 5 | après D04 ou D05 ou D06 | 2 j | 3 F | oui | 1 j | 1 j | 3 | 3 |
| D17 | Charles Halleux | Liège | 1 | 6 | après D21 | 2 j | 4 F | non | 2 j | 2 j | 3 | 3 |
| D22 | Marguerite Morel | Liège | 1 | 6 | après D21 | 2 j | 4 F | non | 2 j | 2 j | 3 | 4 |
| D24 | Thomas Régnier | Namur | 1 | 6 | – | 2 j | 3 F | non | 1 j | 1 j | 3 | 3 |
| D16 | Pieter De Smet | Ostende | 1 | 7 | – | 2 j | 4 F | non | 2 j | 2 j | 4 | 4 |
| D18 | Sergent Antoine Maes et Adrien Voss | Liège | 2 | 7 | – | 2 j | 8 F | non | 2 j | 2 j | 4 | 7 (sem. 2) |
| D19 | Maître Armand Van Damme | Anvers | 1 | 7 | – | 1 j | 2 F | non | 1 j | 1 j | 1 | 1 |
| D25 | Madeleine | Anvers | 1 | 8 | après D19 | 1 j | 2 F | non | 1 j | 1 j | 1 | 1 |
| D26 | Anne Voss | Liège | 1 | 8 | après D18 | 2 j | 4 F | non | 2 j | 2 j | 3 | 3 |
| D29 | Clémence Rolin | Lille | 1 | 8 | après D04 ou D05 ou D06 ou D07 | 2 j | 3 F | oui | 1 j | 1 j | 3 | 4 |
| D27 | Lucie Bernard | Anvers | 1 | 9 | – | 2 j | 0 F | non | 1 j | 1 j | 2 | 2 |
| D28 | Oscar Legrand | Ostende | 1 | 9 | – | 2 j | 4 F | non | 2 j | 2 j | 4 | 4 |

Délais d'aujourd'hui : 5 cas à 1 j, 16 cas à 2 j, 5 cas à 3 j, 2 cas à 4 j, 1 cas à 6 j.
Réglé dans : `epoques[1840].cas[]` (ville, places, apres, semaine, avecUrgence, fenetre, billet, etranger).

À noter :

- Le champ `jour` des cas **n'est pas lu** par le jeu : avec le tirage (3 à 4 nouveaux cas par jour, au hasard), seuls `apres`, `semaine` et `avecUrgence` comptent. Un cas peut venir n'importe quel jour.
- Le billet suit une règle simple : un prix par place selon la ville (Gand 2 F, Anvers 2 F, Lille 3 F, Namur 3 F, Liège 4 F, Ostende 4 F, Londres 5 F, Paris 8 F), multiplié par les places. Paul (D11) et Lucie Bernard (D27) ne paient rien.
- D06 (les fileuses, 6 places) ne peut partir qu'en Train : aucun autre ticket n'a 6 places. Avec le deck de départ, c'est impossible.

### Les villes


| Ville | Étranger | Longueur du plus court chemin | Jours au plus vite | Jours au plus lent sans fumée (Messager, Voilier) |
|---|---|---|---|---|
| Anvers | non | 1 | 1 | 1 |
| Gand | non | 2 | 1 | 2 |
| Ostende | non | 4 | 2 | 4 |
| Liège | non | 4 | 2 | 4 |
| Namur | non | 3 | 1 | 3 |
| Lille | oui | 3 | 1 | 3 |
| Paris | oui | 7 | 3 | 7 |
| Londres | oui | 3 | 2 | 3 |

### Les 21 tronçons


| Tronçon | De | À | Terrain | Longueur | Ligne du lundi |
|---|---|---|---|---|---|
| bru-anv-r | Bruxelles | Anvers | route | 2 | – |
| bru-anv-t | Bruxelles | Anvers | rail | 2 | – |
| bru-gan-r | Bruxelles | Gand | route | 2 | – |
| bru-gan-t | Bruxelles | Gand | rail | 2 | – |
| gan-ost-r | Gand | Ostende | route | 2 | – |
| gan-ost-t | Gand | Ostende | rail | 2 | – |
| bru-lie-r | Bruxelles | Liège | route | 4 | – |
| bru-lie-t | Bruxelles | Liège | rail | 3 | à acheter le lundi de la semaine 2, 18 F |
| gan-ost-s | Gand | Ostende | mer | 3 | à acheter le lundi de la semaine 1, 15 F |
| anv-ost-s | Anvers | Ostende | mer | 2 | à acheter le lundi de la semaine 3, 15 F |
| bru-nam-r | Bruxelles | Namur | route | 3 | – |
| nam-lie-r | Namur | Liège | route | 2 | – |
| gan-lil-r | Gand | Lille | route | 2 | – |
| bru-lil-r | Bruxelles | Lille | route | 3 | – |
| lil-par-r | Lille | Paris | route | 4 | – |
| anv-gan-r | Anvers | Gand | route | 2 | – |
| lil-ost-r | Lille | Ostende | route | 3 | – |
| nam-par-r | Namur | Paris | route | 6 | – |
| ost-lon-s | Ostende | Londres | mer | 2 | – |
| anv-lon-s | Anvers | Londres | mer | 2 | – |
| bru-anv-s | Bruxelles | Anvers | mer | 1 | – |

Réglé dans : `epoques[1840].troncons[]` (type, longueur, lundiAchat, amelioration).

### Les 7 tickets, le deck, le billet du soir


| Ticket | Terrain | Vitesse | Places | Frais | Fumée | Rareté | Dans le deck de départ |
|---|---|---|---|---|---|---|---|
| Diligence | route | 3 | 3 | 4 F | 0 | rare | 1 |
| Cavalier | route | 2 | 1 | 2 F | 0 | commune | 2 |
| Messager | route | 1 | 1 | 1 F | 0 | commune | 1 |
| Malle-poste | route | 2 | 2 | 4 F | 0 | rare | 1 |
| Voilier | mer | 1 | 4 | 3 F | 0 | commune | 1 |
| Bateau à vapeur | mer | 2 | 4 | 2 F | 2 | rare | 0 |
| Train à vapeur | rail | 3 | 6 | 2 F | 2 | rare | 0 |

Deck de départ (« Le bureau », 6 tickets) : 2 Cavalier, 1 Messager, 1 Malle-poste, 1 Diligence, 1 Voilier. Réglé dans `epoques[1840].decks[0].cartes`, `tailleDeck` = 6.
Billet du soir : 3 tickets proposés, dont 2 rares, un seul à prendre, gratuit (`parametres.choixSoir`, `raresSoir`) ; pas le dernier soir.

### L'argent


- Départ : 0 F (`epoques[1840].argentDepart`). Matin : 3 F (`argentMatin`). Primes : enlevées (`sansPrimes`).
- Ramoneur du vendredi : 15 F (`prixRamoneur`). Objets proposés chaque lundi : 2 (`objetsLundi`).
- Les 16 objets (`objets[].prix`) : Brosse de ramoneur 18 F · Fougère en pot 15 F · Pièce porte-bonheur 12 F · Balance du comptable 12 F · Grand tiroir 22 F · Indicateur des horaires 15 F · Courrier de la veille 12 F · Carnet de groupe 15 F · Chronomètre de poche 15 F · Harnais renforcé 18 F · Boussole marine 12 F · Caisse en fer 15 F · Chaudière neuve 12 F · Contrat de charbon 9 F · Wagon supplémentaire 12 F · Exclusivité ferroviaire 9 F.
- Les 4 améliorations (`ameliorations[].prix`) : Vitesse améliorée 12 F · Capacité augmentée 12 F · Entretien optimisé 12 F · Combustion améliorée 12 F.
- Les 6 cartes spéciales (`actions[].comptoir`) : Télégraphe 3 F · Express 5 F · Billet de groupe 5 F · Raccourci 5 F · Réquisition 3 F · Charbon rationné 6 F.

### Le rythme et la fin


- Nouvelles demandes par jour ouvert : 3 à 4 (`epoques[1840].tirage`).
- Taille de la main : 4 (`ReglageMain.Taille`, dans Core/GameState.cs : une valeur du code, pas du JSON ; le champ JSON `main` = 5 n'est pas lu quand la main est choisie).
- Suie par ticket au hasard : 1 Suie = 1 ticket tiré au hasard (`ReglageMain.SuieParHasard`, dans le code) ; 1 Suie par point de fumée (`parametres.suieParFumee`).
- Jours ouverts : 2, 3, 4, 9, 10, 11, 16, 17, 18 (`ouverts`).
- Fin : `parametres.seuilPollution` = 4, `parametres.seuilEtranger` = 3.

**Ce que compte l'étranger** : le jeu compte des **cas**, pas des places. Il ajoute 1 pour chaque dossier dont la ville est Lille, Paris ou Londres (`etranger` = vrai), au moment où son trajet part le soir, si le trajet va jusqu'à sa ville. Peu importe qu'il arrive à l'heure ou en retard (`DayFlow.Dispatch`, `ForeignServed`). La Suie est comptée en premier : avec 4 Suie ou plus dans le deck, c'est Essor, quel que soit l'étranger.

**Le dernier vendredi** (20 mars) : il y a encore des achats après le dernier jour de guichet. Le ramoneur y retire une Suie juste avant le choix du monde. Les autres achats de ce vendredi ne servent plus à rien.

### Les 5 questions

1. **Un voyage peut-il arriver un lundi, un vendredi, un samedi ou un dimanche ?** Oui. Les jours fermés, les voyages en route arrivent (`DayFlow.PassDays`). Aujourd'hui, 16 à 23 % des voyages arrivent un vendredi, 1 à 7 % un samedi, 0 à 1 % un dimanche, presque aucun un lundi. Le joueur le voit en partie : le ticket posé dit « arrive samedi soir », et les arrivées des jours fermés sont écrites dans le journal de la nuit. Je n'ai pas vérifié l'écran dans Unity : la nuit du jeudi au mardi passe d'un coup, et rien dans les règles ne met le samedi ou le dimanche en avant.
2. **Un voyage peut-il durer plus d'une semaine ?** Oui, rien ne le limite. Le plus long par le plus court chemin : Paris avec deux Messagers, 3 + 4 = **7 jours**. Par Namur (3 + 6), 9 jours : c'est le plus long vu dans la référence. Mais c'est très rare : 0 % des voyages durent 7 jours ou plus.
3. **Un ticket couvre-t-il un seul tronçon ?** Oui (`unTronconParTicket`). Pour **Paris**, il faut 2 tickets de route : Bruxelles–Lille (3) puis Lille–Paris (4), ou Bruxelles–Namur (3) puis Namur–Paris (6). Pour **Londres**, 2 tickets : Bruxelles–Anvers (canal 1, route 2 ou rail 2) puis Anvers–Londres par mer (2) ; ou 3 tickets par Gand et Ostende. Le deck de départ n'a qu'un ticket de mer : on va à Anvers par la route, puis on prend le Voilier. Ostende et Liège par Namur demandent aussi 2 tickets.
4. **Que deviennent les voyages en route après le jeudi 19 mars ?** Ils vont au bout (`DayFlow.Finish`). Ils sont à l'heure si leur jour d'arrivée ne dépasse pas leur délai, sans date limite. Attention : le calendrier du JSON s'arrête au dimanche 29 mars (jour 28). Au-delà, le jeu écrit « jour 29 » au lieu d'un nom de jour. Avec des délais de 10 ou 12 jours donnés en semaine 3, on y arrive.
5. **Un délai court-il pendant les jours fermés ?** Oui : dernier jour = jour d'apparition + délai − 1, en jours du calendrier (`CasData.Echeance`). Un délai de 7 jours donné le jeudi tombe le **mercredi suivant**. Conséquence forte : le jeudi soir, le jeu renvoie tous ceux qui ne pourront plus arriver à l'heure en partant le mardi (`comptoirEntier`). Un délai de 1 à 5 jours donné le jeudi veut donc dire « ce soir ou jamais ».

## 3. Les robots (bloc 1)

Les 5 robots partent du joueur attentif de `Ressenti.cs`. Tous lisent les bordereaux avant de composer leur main, prennent le billet du soir, savent monter deux tickets à la suite, et achètent le lundi et le vendredi avec la règle du jeu (`Boutique.AutoShop`).

| Robot | L'ordre où il sert | Le ticket qu'il prend | Le billet du soir | Ses achats | Ce qu'il refuse |
|---|---|---|---|---|---|
| **Pressé** | les plus pressés d'abord | celui qui arrive le plus tôt | le plus rapide | liste « pressé » | jamais |
| **Soigneux** | les plus pressés d'abord | sans fumée, le moins cher | sans fumée, le plus gros | liste « soigneux » | ce qui ne peut plus arriver à l'heure qu'en fumant |
| **Casanier** | les villes proches d'abord | le moins cher | le plus gros | liste « pressé » | Paris et Londres, dès qu'ils se présentent |
| **Scrupuleux** | comme le Soigneux | comme le Soigneux | comme le Soigneux | liste « soigneux » | D06, D17, D18, D20 dès qu'ils se présentent, et ce qui fume |
| **Voyageur** | Paris, Lille, Londres d'abord | le moins cher | le plus gros | liste « pressé » | Anvers et Gand, quand tous les tickets de sa main sont déjà partis |

Précisions :

- Le refus « Suie » du Soigneux : même en partant ce soir, aucun ticket sans fumée du jeu (assez grand) n'arrive à temps, alors qu'un Train ou un Vapeur le pourrait. Il attend donc d'abord, puis refuse quand il ne reste que la fumée.
- Un voyageur qu'on ne peut pas servir à l'heure aujourd'hui attend demain si c'est encore possible. Sinon il part en retard si son billet paie les frais. Sinon le jeu le renvoie (refus subi).
- Le robot de test de `Tests/Editor/RulesTests.cs` n'est pas utilisé ici.

## 4. La référence (bloc 3) : le jeu d'aujourd'hui

**Les voyageurs, la Suie, le monde de 1960** (par partie) :

| Robot | Venus | À l'heure | En retard | Refus choisis (loin · Suie · moral · proche) | Refus subis | Étranger servi (cas · places) | Suie à la fin (min–max) | Essor | Ouverture | Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 28,1 | 18,8 (67 %) | 0,9 | 0,0 (0,0 · 0,0 · 0,0 · 0,0) | 8,4 | 4,0 · 5,4 | 12,9 (3–31) | 100 % | 0 % | 0 % |
| Soigneux | 28,1 | 20,0 (71 %) | 0,7 | 2,2 (0,0 · 2,2 · 0,0 · 0,0) | 5,2 | 4,6 · 5,7 | 0,0 (0–0) | 0 % | 99 % | 1 % |
| Casanier | 28,1 | 17,5 (62 %) | 0,9 | 5,9 (5,9 · 0,0 · 0,0 · 0,0) | 3,8 | 2,7 · 2,7 | 10,3 (2–22) | 99 % | 1 % | 0 % |
| Scrupuleux | 28,1 | 18,5 (66 %) | 0,5 | 4,8 (0,0 · 1,2 · 3,6 · 0,0) | 4,4 | 5,0 · 6,6 | 0,0 (0–0) | 0 % | 99 % | 1 % |
| Voyageur | 28,1 | 19,0 (67 %) | 0,8 | 0,5 (0,0 · 0,0 · 0,0 · 0,5) | 7,8 | 6,5 · 10,0 | 10,9 (2–27) | 99 % | 1 % | 0 % |

**La variété des voyages** :

| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 19,7 | 56 % | 42 % | 2 % | 0 % | 6 j | 0 % | 13 % | 31 % | 35 % | 16 % | 3 % | 1 % | 30 % | 60 % | 10 % | 0 % |
| Soigneux | 20,6 | 35 % | 63 % | 2 % | 0 % | 9 j | 0 % | 7 % | 31 % | 33 % | 23 % | 5 % | 1 % | 26 % | 61 % | 12 % | 1 % |
| Casanier | 18,4 | 48 % | 52 % | 1 % | 0 % | 5 j | 0 % | 12 % | 32 % | 35 % | 20 % | 1 % | 0 % | 28 % | 65 % | 7 % | 0 % |
| Scrupuleux | 18,9 | 34 % | 64 % | 2 % | 0 % | 9 j | 1 % | 7 % | 31 % | 31 % | 23 % | 6 % | 1 % | 24 % | 60 % | 15 % | 1 % |
| Voyageur | 19,8 | 42 % | 55 % | 3 % | 0 % | 5 j | 0 % | 10 % | 28 % | 33 % | 21 % | 7 % | 1 % | 25 % | 53 % | 19 % | 3 % |

**Les tickets** (poses par partie · places occupées) :

| Robot | Messager | Cavalier | Malle-poste | Diligence | Voilier | Bateau à vapeur | Train à vapeur |
|---|---|---|---|---|---|---|---|
| Pressé | 1,0 · 100 % | 5,4 · 100 % | 1,0 · 70 % | 5,0 · 51 % | 0,7 · 57 % | 1,1 · 51 % | 5,8 · 37 % |
| Soigneux | 3,7 · 100 % | 10,7 · 100 % | 0,8 · 85 % | 6,5 · 54 % | 1,3 · 54 % | jamais | jamais |
| Casanier | 2,3 · 100 % | 5,5 · 100 % | 0,7 · 69 % | 3,9 · 53 % | 0,0 · 29 % | 0,3 · 28 % | 5,1 · 36 % |
| Scrupuleux | 3,8 · 100 % | 10,7 · 100 % | 0,8 · 83 % | 5,2 · 54 % | 1,6 · 57 % | jamais | jamais |
| Voyageur | 1,9 · 100 % | 5,8 · 100 % | 1,2 · 71 % | 5,3 · 55 % | 1,1 · 70 % | 1,1 · 59 % | 5,0 · 43 % |

**Les choix et les tickets immobilisés** (par partie de 9 jours ouverts) :

| Robot | Blocages (dont faute d'argent en caisse) | Attentes voulues | Vrais choix | Jours sans départ | Jours où le guichet déborde | Tickets en route le matin | Tickets libres le matin | Matins sans choix de main |
|---|---|---|---|---|---|---|---|---|
| Pressé | 19,3 (4,6) | 0,0 | 8,5 (22 %) | 0,2 | 4,1 | 0,5 | 9,5 | 0,0 |
| Soigneux | 15,8 (1,7) | 0,0 | 8,4 (24 %) | 0,1 | 2,6 | 0,9 | 9,1 | 0,0 |
| Casanier | 8,6 (2,7) | 0,0 | 10,3 (40 %) | 0,3 | 1,5 | 0,6 | 9,4 | 0,0 |
| Scrupuleux | 13,0 (1,5) | 0,0 | 8,4 (27 %) | 0,2 | 2,2 | 0,9 | 9,1 | 0,0 |
| Voyageur | 17,6 (4,7) | 0,0 | 7,8 (21 %) | 0,2 | 3,6 | 0,8 | 9,2 | 0,0 |

**L'argent** (F par partie ; entre parenthèses, la caisse au moment d'acheter) :

| Robot | Billets | Matin | Frais | Achats | Reste à la fin (min–max) | Propositions payables : ven. 1 | lun. 2 | ven. 2 | lun. 3 | ven. 3 | Moments où rien n'est payable | où tout est payable |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 78 | 27 | -51 | -49 | 6 (0–21) | 1,4 (16 F) | 0,0 (4 F) | 1,8 (21 F) | 0,1 (5 F) | 2,1 (26 F) | 38 % | 9 % |
| Soigneux | 77 | 27 | -57 | -35 | 11 (0–35) | 1,3 (14 F) | 0,1 (5 F) | 1,6 (19 F) | 0,3 (9 F) | 1,8 (23 F) | 32 % | 32 % |
| Casanier | 62 | 27 | -42 | -41 | 6 (0–14) | 1,4 (15 F) | 0,0 (3 F) | 1,6 (18 F) | 0,0 (4 F) | 1,8 (21 F) | 39 % | 3 % |
| Scrupuleux | 70 | 27 | -53 | -34 | 11 (0–44) | 1,2 (13 F) | 0,1 (5 F) | 1,5 (18 F) | 0,3 (8 F) | 1,7 (22 F) | 34 % | 29 % |
| Voyageur | 97 | 27 | -54 | -63 | 7 (0–30) | 2,1 (24 F) | 0,1 (5 F) | 2,2 (27 F) | 0,2 (6 F) | 2,3 (29 F) | 35 % | 22 % |

**Jour par jour** (matin des 9 jours ouverts ; J3, J6 et J9 sont les jeudis) :

| Robot | Mesure | J1 | J2 | J3 | J4 | J5 | J6 | J7 | J8 | J9 |
|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | caisse (F) | 3 | 6 | 11 | 6 | 11 | 17 | 7 | 13 | 20 |
| Pressé | Suie dans le deck | 0,0 | 0,0 | 1,0 | 2,9 | 4,2 | 6,1 | 8,0 | 9,4 | 11,2 |
| Pressé | tickets tirés au hasard | 0,0 | 0,0 | 1,0 | 2,7 | 3,4 | 3,8 | 3,9 | 4,0 | 4,0 |
| Pressé | tickets en route | 0,0 | 0,6 | 0,7 | 0,0 | 0,8 | 1,0 | 0,0 | 0,7 | 1,0 |
| Pressé | tickets libres | 6,0 | 6,4 | 7,3 | 9,0 | 9,2 | 10,0 | 12,0 | 12,3 | 13,0 |
| Pressé | blocages | 1,9 | 2,8 | 2,6 | 1,3 | 1,9 | 2,1 | 1,5 | 2,4 | 2,8 |
| Pressé | refus choisis | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 |
| Pressé | refus subis | 0,3 | 0,6 | 2,4 | 0,1 | 0,3 | 1,8 | 0,1 | 0,3 | 2,5 |
| Soigneux | caisse (F) | 3 | 7 | 12 | 7 | 12 | 17 | 8 | 14 | 19 |
| Soigneux | Suie dans le deck | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 |
| Soigneux | tickets tirés au hasard | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 |
| Soigneux | tickets en route | 0,0 | 0,9 | 1,1 | 0,0 | 1,5 | 1,6 | 0,0 | 1,6 | 1,7 |
| Soigneux | tickets libres | 6,0 | 6,1 | 6,9 | 9,0 | 8,5 | 9,4 | 12,0 | 11,4 | 12,3 |
| Soigneux | blocages | 1,9 | 2,9 | 2,7 | 1,2 | 1,5 | 1,5 | 1,1 | 1,5 | 1,5 |
| Soigneux | refus choisis | 0,0 | 0,2 | 0,4 | 0,1 | 0,2 | 0,3 | 0,1 | 0,4 | 0,5 |
| Soigneux | refus subis | 0,2 | 0,5 | 2,1 | 0,1 | 0,1 | 1,1 | 0,1 | 0,1 | 0,9 |
| Casanier | caisse (F) | 3 | 7 | 12 | 6 | 11 | 17 | 7 | 12 | 18 |
| Casanier | Suie dans le deck | 0,0 | 0,0 | 0,8 | 2,3 | 3,5 | 5,2 | 6,7 | 7,7 | 9,0 |
| Casanier | tickets tirés au hasard | 0,0 | 0,0 | 0,8 | 2,1 | 2,9 | 3,5 | 3,8 | 3,9 | 4,0 |
| Casanier | tickets en route | 0,0 | 0,8 | 1,0 | 0,0 | 1,1 | 1,1 | 0,0 | 0,7 | 0,9 |
| Casanier | tickets libres | 6,0 | 6,2 | 7,0 | 9,0 | 8,9 | 9,9 | 12,0 | 12,3 | 13,1 |
| Casanier | blocages | 1,2 | 1,4 | 0,9 | 0,6 | 0,8 | 0,7 | 0,8 | 1,2 | 1,1 |
| Casanier | refus choisis | 0,7 | 0,7 | 0,6 | 0,6 | 0,6 | 0,5 | 0,7 | 0,8 | 0,7 |
| Casanier | refus subis | 0,3 | 0,6 | 0,7 | 0,0 | 0,2 | 0,6 | 0,1 | 0,4 | 0,9 |
| Scrupuleux | caisse (F) | 3 | 7 | 11 | 7 | 12 | 16 | 8 | 13 | 19 |
| Scrupuleux | Suie dans le deck | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 |
| Scrupuleux | tickets tirés au hasard | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 |
| Scrupuleux | tickets en route | 0,0 | 0,8 | 1,0 | 0,0 | 1,4 | 1,5 | 0,0 | 1,5 | 1,7 |
| Scrupuleux | tickets libres | 6,0 | 6,2 | 7,0 | 9,0 | 8,6 | 9,5 | 12,0 | 11,5 | 12,3 |
| Scrupuleux | blocages | 1,7 | 2,5 | 2,4 | 0,9 | 1,2 | 1,1 | 0,8 | 1,2 | 1,1 |
| Scrupuleux | refus choisis | 0,3 | 0,5 | 0,6 | 0,4 | 0,4 | 0,6 | 0,5 | 0,7 | 0,9 |
| Scrupuleux | refus subis | 0,2 | 0,4 | 1,9 | 0,1 | 0,1 | 0,8 | 0,0 | 0,1 | 0,8 |
| Voyageur | caisse (F) | 3 | 7 | 15 | 8 | 15 | 23 | 8 | 14 | 22 |
| Voyageur | Suie dans le deck | 0,0 | 0,0 | 0,8 | 2,0 | 3,3 | 5,0 | 6,6 | 7,7 | 9,5 |
| Voyageur | tickets tirés au hasard | 0,0 | 0,0 | 0,8 | 2,0 | 2,8 | 3,5 | 3,7 | 3,9 | 3,9 |
| Voyageur | tickets en route | 0,0 | 0,8 | 1,2 | 0,0 | 1,4 | 1,7 | 0,0 | 0,9 | 1,3 |
| Voyageur | tickets libres | 6,0 | 6,2 | 6,8 | 9,0 | 8,6 | 9,3 | 12,0 | 12,1 | 12,7 |
| Voyageur | blocages | 1,9 | 2,9 | 2,4 | 1,1 | 1,6 | 1,6 | 1,4 | 2,3 | 2,5 |
| Voyageur | refus choisis | 0,0 | 0,0 | 0,1 | 0,0 | 0,1 | 0,1 | 0,0 | 0,1 | 0,1 |
| Voyageur | refus subis | 0,3 | 0,9 | 2,1 | 0,1 | 0,4 | 1,3 | 0,2 | 0,5 | 2,1 |

**Les achats les plus fréquents** (part des parties) :

- Pressé : Entretien optimisé 53 % · Capacité augmentée 52 % · Combustion améliorée 52 % · Vitesse améliorée 47 % · Le ramoneur 41 % ; les moins pris : Chaudière neuve 2 % · Boussole marine 1 % · Wagon supplémentaire 0 %
- Soigneux : Entretien optimisé 63 % · Capacité augmentée 60 % · Télégraphe 38 % · Express 37 % · Billet de groupe 35 % ; les moins pris : Carnet de groupe 1 % · Caisse en fer 1 % · Harnais renforcé 1 %
- Casanier : Entretien optimisé 54 % · Capacité augmentée 51 % · Combustion améliorée 50 % · Vitesse améliorée 48 % · Télégraphe 37 % ; les moins pris : Boussole marine 1 % · Chaudière neuve 0 % · Wagon supplémentaire 0 %
- Scrupuleux : Capacité augmentée 62 % · Entretien optimisé 58 % · Réquisition 37 % · Billet de groupe 36 % · Express 35 % ; les moins pris : Brosse de ramoneur 1 % · Caisse en fer 1 % · Grand tiroir 0 %
- Voyageur : Le ramoneur 71 % · Entretien optimisé 59 % · Combustion améliorée 58 % · Vitesse améliorée 55 % · Capacité augmentée 51 % ; les moins pris : Ligne Anvers–Ostende 2 % · Caisse en fer 1 % · Carnet de groupe 0 %


**Ce qu'on en retient :**

- **Les voyages sont courts.** Presque tout dure 1 à 3 jours. Les arrivées tombent le mercredi, le jeudi et le vendredi.
- **On pose le ticket au dernier moment.** 8 à 9 fois sur 10, il reste 0 ou 1 jour de délai quand on pose.
- **Deux tiers des voyageurs arrivent à l'heure** (62 à 71 % selon le robot). 4 à 8 par partie sont renvoyés par le jeu, surtout le jeudi (J3, J6, J9).
- **On est bloqué 9 à 19 fois par partie.** Dont 1,5 à 4,7 fois seulement parce que la caisse ne peut pas avancer les frais.
- **Les vrais choix sont rares** : 8 à 10 par partie, soit 21 à 40 % des fois où le robot regarde un voyageur.
- **Les tickets partis ne manquent pas** : moins d'un ticket en route le matin, 9 tickets libres pour une main de 4. Ce qui enlève le choix, c'est la Suie : le Pressé a 3,8 tickets sur 4 tirés au hasard dès J6.
- **Le Cavalier fait presque tout** (5 à 11 poses par partie, toujours plein). Le Train roule à moitié vide (36 à 43 % des places). Le Soigneux et le Scrupuleux ne posent jamais le Train ni le Vapeur : c'est leur règle.
- **L'argent** : il reste 6 à 12 F à la fin. Le lundi, rien n'est payable ou presque (0,0 à 0,3 proposition sur 3). Le vendredi, on peut payer 1 à 2 propositions sur 3.
- **Les achats** : seulement ceux du vendredi (améliorations, cartes spéciales, ramoneur). Chaque objet du lundi est pris dans moins de 7 % des parties. La ligne Anvers–Ostende est achetée dans 0 à 9 % des parties selon le robot, la ligne de Liège jamais.
- **Le monde** : Essor 60 %, Ouverture 40 %, **Enracinement 0 %**. Ce monde sort dans moins de 10 % des parties, tous robots confondus : c'est à signaler. Le Soigneux sert 4,6 cas étrangers par partie, plus que le seuil de 3 : il finit en Ouverture.

## 5. Les délais (bloc 4)

Les délais de chaque cas pour les profils C et D sont dans le tableau des 29 cas (deux dernières colonnes). Profil B : +1 jour, sauf les 5 urgents. Profil E : délais doublés, sauf les 5 urgents. Pour le profil D, le jeu n'a pas de réglage « vient en semaine 1 ou 2 » : chaque patient a reçu sa semaine (champ `semaine`), et il vient alors forcément.

| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A · Aujourd'hui | 43 % | 55 % | 2 % | 0 % | 5 % | 17 % | 18 % | 14,8 (3,1) | 8,7 | 2,7 | 5,9 | 67 % | 0,8 | 0,0 | 6,8 | 8 | 36 % | 19 % | 60 · 40 · 0 |
| B · Un jour de plus | 42 % | 56 % | 2 % | 0 % | 8 % | 20 % | 17 % | 13,9 (3,3) | 9,7 | 2,3 | 5,3 | 72 % | 1,0 | 0,0 | 7,3 | 9 | 34 % | 22 % | 60 · 40 · 0 |
| C · Selon la distance | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,3 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| D · Trois sortes | 40 % | 55 % | 4 % | 0 % | 8 % | 20 % | 18 % | 19,5 (3,8) | 10,1 | 2,8 | 4,7 | 73 % | 1,0 | 0,0 | 7,4 | 10 | 31 % | 26 % | 60 · 40 · 0 |
| E · Tout long | 43 % | 51 % | 6 % | 0 % | 9 % | 20 % | 17 % | 15,9 (3,3) | 10,5 | 2,4 | 4,8 | 74 % | 1,0 | 0,0 | 7,3 | 10 | 33 % | 25 % | 60 · 40 · 0 |

Les tickets posés, profil A puis profil E (poses par partie · places occupées) :

| Robot | Messager | Cavalier | Malle-poste | Diligence | Voilier | Bateau à vapeur | Train à vapeur |
|---|---|---|---|---|---|---|---|
| Pressé | 1,0 · 100 % | 5,4 · 100 % | 1,0 · 70 % | 5,0 · 51 % | 0,7 · 57 % | 1,1 · 51 % | 5,8 · 37 % |
| Soigneux | 3,7 · 100 % | 10,7 · 100 % | 0,8 · 85 % | 6,5 · 54 % | 1,3 · 54 % | jamais | jamais |
| Casanier | 2,3 · 100 % | 5,5 · 100 % | 0,7 · 69 % | 3,9 · 53 % | 0,0 · 29 % | 0,3 · 28 % | 5,1 · 36 % |
| Scrupuleux | 3,8 · 100 % | 10,7 · 100 % | 0,8 · 83 % | 5,2 · 54 % | 1,6 · 57 % | jamais | jamais |
| Voyageur | 1,9 · 100 % | 5,8 · 100 % | 1,2 · 71 % | 5,3 · 55 % | 1,1 · 70 % | 1,1 · 59 % | 5,0 · 43 % |

| Robot | Messager | Cavalier | Malle-poste | Diligence | Voilier | Bateau à vapeur | Train à vapeur |
|---|---|---|---|---|---|---|---|
| Pressé | 1,8 · 100 % | 5,8 · 100 % | 1,1 · 70 % | 5,3 · 55 % | 0,8 · 57 % | 1,2 · 53 % | 5,9 · 38 % |
| Soigneux | 4,5 · 100 % | 11,2 · 100 % | 0,9 · 81 % | 7,3 · 61 % | 1,8 · 53 % | jamais | jamais |
| Casanier | 3,0 · 100 % | 5,3 · 100 % | 0,8 · 69 % | 4,0 · 54 % | 0,1 · 26 % | 0,3 · 28 % | 5,4 · 35 % |
| Scrupuleux | 4,6 · 100 % | 11,2 · 100 % | 0,9 · 84 % | 6,1 · 61 % | 2,1 · 54 % | jamais | jamais |
| Voyageur | 2,6 · 100 % | 5,6 · 100 % | 1,5 · 74 % | 5,5 · 57 % | 1,4 · 68 % | 1,3 · 60 % | 5,7 · 40 % |

Le délai restant au moment de la pose, profils A, C, D et E (lignes du Soigneux et du Voyageur) :

Profil A :

| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Soigneux | 20,6 | 35 % | 63 % | 2 % | 0 % | 9 j | 0 % | 7 % | 31 % | 33 % | 23 % | 5 % | 1 % | 26 % | 61 % | 12 % | 1 % |
| Voyageur | 19,8 | 42 % | 55 % | 3 % | 0 % | 5 j | 0 % | 10 % | 28 % | 33 % | 21 % | 7 % | 1 % | 25 % | 53 % | 19 % | 3 % |

Profil C :

| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Soigneux | 21,8 | 33 % | 63 % | 4 % | 0 % | 7 j | 0 % | 6 % | 27 % | 34 % | 23 % | 8 % | 2 % | 20 % | 22 % | 49 % | 8 % |
| Voyageur | 21,0 | 42 % | 53 % | 5 % | 0 % | 5 j | 1 % | 10 % | 24 % | 35 % | 20 % | 9 % | 2 % | 19 % | 23 % | 37 % | 20 % |

Profil D :

| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Soigneux | 22,6 | 33 % | 63 % | 4 % | 0 % | 7 j | 1 % | 8 % | 31 % | 29 % | 22 % | 7 % | 2 % | 21 % | 27 % | 42 % | 10 % |
| Voyageur | 21,3 | 39 % | 54 % | 7 % | 0 % | 5 j | 2 % | 10 % | 28 % | 31 % | 17 % | 10 % | 2 % | 19 % | 26 % | 31 % | 23 % |

Profil E :

| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Soigneux | 22,3 | 38 % | 53 % | 8 % | 0 % | 7 j | 0 % | 9 % | 20 % | 36 % | 24 % | 9 % | 2 % | 20 % | 1 % | 66 % | 13 % |
| Voyageur | 21,2 | 42 % | 51 % | 7 % | 0 % | 5 j | 1 % | 10 % | 21 % | 35 % | 22 % | 9 % | 2 % | 17 % | 3 % | 56 % | 24 % |

**Les réponses :**

- **Prend-on les tickets lents au lieu du Train ?** Un peu, et seulement le Soigneux : Messager de 3,7 à 4,5 poses par partie, Voilier de 1,3 à 1,8 (profil A → profil E). Le Pressé garde son Train (5,8 → 5,9). La raison : le deck n'a qu'un Messager et un Voilier, et le billet du soir en donne peu.
- **La Suie baisse-t-elle ?** Non : 6,8 → 7,3 à la fin. Les robots servent plus de monde, donc ils fument un peu plus.
- **Les tickets partis manquent-ils le matin ?** Non : 0,8 → 1,0 ticket en route. Aucun matin sans choix.
- **Les arrivées du week-end apparaissent-elles ?** Un peu : de 5 % à 8 ou 9 %.
- **Ce que les délais changent vraiment** : les voyageurs à l'heure (67 % → 72 à 74 %) et le moment où l'on pose. Avec C et D, les poses se répartissent entre « ce soir », « demain », « dans 2 ou 3 jours » et « plus tard » : c'est là que la variété apparaît. Avec E, presque tout est à 2 ou 3 jours.
- Les blocages montent avec C et D (16,9 et 19,5) : un voyageur patient reste au guichet plusieurs jours, et il est compté chaque jour. Ce n'est pas une gêne de plus.

**Conclusion** : les délais longs aident, mais ils ne font pas des voyages longs. Entre B, C, D et E, les écarts sont petits (72 à 74 % à l'heure). **Je garde le profil C** pour la suite : il est simple à expliquer (plus c'est loin, plus on a de temps), il ne force aucune semaine, et il donne des délais restants variés. Le profil D fait aussi bien, à 1 ou 2 points près.

## 6. Les demandes d'essai (bloc 5)

Les demandes d'essai sont ajoutées au profil C, sans texte. Leur billet suit la règle des cas (prix par place selon la ville). Leur jour d'apparition passe par le champ `jourImpose` : le champ `jour` n'est pas lu par le jeu.

| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Profil C (selon la distance) | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,3 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| Profil C (selon la distance) + 4 demandes d'essai | 41 % | 54 % | 5 % | 0 % | 10 % | 20 % | 18 % | 23,8 (2,6) | 10,2 | 3,2 | 6,4 | 67 % | 1,0 | 0,0 | 7,2 | 10 | 33 % | 25 % | 60 · 40 · 1 |
| Profil C (selon la distance) + 8 demandes d'essai | 39 % | 57 % | 4 % | 0 % | 10 % | 22 % | 18 % | 30,5 (2,1) | 10,0 | 3,2 | 7,8 | 63 % | 1,0 | 0,0 | 7,4 | 10 | 31 % | 28 % | 60 · 39 · 1 |

Les 8 demandes d'essai (profil C + 8 essais, les 5 robots ensemble) :

| Cas | Ville | Places | Délai | Vient | À l'heure | En retard | Refus choisi | Refus subi | Jours de voyage | Ticket le plus fréquent | Arrive sam.–dim. |
|---|---|---|---|---|---|---|---|---|---|---|---|
| E1 | Paris | 4 | 10 j | 100 % | 0 % | 0 % | 20 % | 80 % | – | – | – |
| E2 | Londres | 3 | 8 j | 100 % | 45 % | 0 % | 43 % | 12 % | 2,8 | diligence+voilier (41 %) | 40 % |
| E3 | Paris | 1 | 7 j | 100 % | 55 % | 0 % | 20 % | 25 % | 4,4 | messager+cavalier (46 %) | 69 % |
| E4 | Liège | 5 | 6 j | 100 % | 0 % | 0 % | 0 % | 100 % | – | – | – |
| E5 | Londres | 2 | 12 j | 100 % | 64 % | 0 % | 20 % | 16 % | 2,8 | malle+voilier (32 %) | 26 % |
| E6 | Ostende | 3 | 5 j | 100 % | 32 % | 0 % | 0 % | 68 % | 2,0 | diligence+diligence (48 %) | 0 % |
| E7 | Namur | 1 | 9 j | 100 % | 100 % | 0 % | 0 % | 0 % | 2,2 | cavalier (48 %) | 2 % |
| E8 | Paris | 6 | 9 j | 100 % | 0 % | 0 % | 20 % | 80 % | – | – | – |

Dans les « refus choisis » ci-dessus, 20 % viennent toujours du Casanier, qui refuse Paris et Londres par principe.

| Essai | Ce qui se passe |
|---|---|
| **E1** Paris, 4 places, 10 j | **Jamais servie.** Aucun ticket de route n'a 4 places (la Diligence en a 3). À retirer, ou à passer à 3 places. |
| **E2** Londres, 3 places, 8 j | Servie une fois sur deux, en 3 jours environ (Diligence ou Train jusqu'à Anvers, puis Voilier). 40 % arrivent le week-end. Le Soigneux la refuse souvent à la fin (59 %) : il attend deux tickets propres de 3 places, et quand il ne reste que 2 jours, seul le Vapeur irait. **Un vrai choix pour le Voyageur** (37 % des fois). |
| **E3** Paris, 1 place, 7 j | **La meilleure.** Servie 55 % du temps, en 4,4 jours (Messager puis Cavalier), 69 % d'arrivées le week-end. Un vrai choix une fois sur trois. |
| **E4** Liège, 5 places, 6 j | **Jamais servie.** 5 places par la route : impossible. Le Train de Liège n'est jamais acheté. |
| **E5** Londres, 2 places, 12 j | Servie 64 % du temps, en 2,8 jours (Malle-poste puis Voilier). Le délai de 12 jours ne sert à rien : personne ne met 12 jours pour Londres. |
| **E6** Ostende, 3 places, 5 j | Servie une fois sur trois : il faut deux Diligences ou deux Trains le même jour. Aucun vrai choix (4 %). |
| **E7** Namur, 1 place, 9 j | **Toujours servie** (100 %), en 2,2 jours. Trop facile : 9 jours pour une ville à 3 étapes. |
| **E8** Paris, 6 places, 9 j | **Jamais servie.** Aucun rail ne va à Paris, et la route n'a pas 6 places. |

**Conclusion** : les demandes patientes pour une personne seule marchent (E3, E7), et celles de 2 ou 3 places pour Londres aussi (E2, E5). Les groupes de 4 et plus par la route sont impossibles avec les tickets d'aujourd'hui. Avec 8 essais, il y a 37 cas pour 27 à 36 places dans le tirage : des cas de l'histoire ne viennent plus, et les refus subis montent (4,9 → 7,8). Je garde **E2, E3, E5 et E7** pour le réglage 1 du bloc 10.

## 7. Le rythme (bloc 6)

| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Profil C (selon la distance) (3 à 4 demandes par jour, main de 4) | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,3 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| 2 à 3 demandes par jour | 39 % | 56 % | 4 % | 0 % | 9 % | 20 % | 18 % | 10,6 (2,0) | 9,6 | 1,9 | 2,8 | 78 % | 0,9 | 0,0 | 6,7 | 9 | 34 % | 21 % | 60 · 38 · 2 |
| 4 à 5 demandes par jour | 43 % | 54 % | 3 % | 0 % | 7 % | 20 % | 17 % | 22,6 (4,7) | 9,1 | 2,9 | 6,3 | 67 % | 1,0 | 0,0 | 6,4 | 9 | 32 % | 22 % | 59 · 40 · 1 |
| Paris et Londres avancés en semaine 1 | 42 % | 55 % | 3 % | 0 % | 6 % | 19 % | 18 % | 17,7 (3,6) | 10,3 | 2,6 | 4,2 | 75 % | 0,9 | 0,0 | 7,3 | 7 | 30 % | 26 % | 60 · 40 · 1 |
| Main de 5 | 40 % | 56 % | 4 % | 0 % | 9 % | 20 % | 19 % | 14,6 (4,8) | 13,2 | 2,5 | 3,8 | 77 % | 1,1 | 0,3 | 8,2 | 11 | 33 % | 26 % | 60 · 40 · 0 |
| Main de 6 | 39 % | 57 % | 4 % | 0 % | 9 % | 20 % | 20 % | 13,4 (6,0) | 14,9 | 2,5 | 3,2 | 79 % | 1,1 | 2,3 | 9,0 | 11 | 31 % | 28 % | 60 · 40 · 0 |

D'autres chiffres, les 5 robots ensemble, par partie :

| Réglage | Voyageurs venus | Jours où il y a plus de demandes que de tickets en main | Jours sans aucun départ |
|---|---|---|---|
| Profil C (3 à 4 par jour, main de 4) | 28,1 | 4,1 | 0,1 |
| 2 à 3 par jour | 22,0 | 1,4 | 0,2 |
| 4 à 5 par jour | 28,8 | 5,5 | 0,9 |
| Paris et Londres avancés en semaine 1 | 27,3 | 4,2 | 0,1 |
| Main de 5 | 28,1 | 1,6 | 0,1 |
| Main de 6 | 28,1 | 0,5 | 0,1 |

**Ce qu'on en retient :**

- **À partir de quand est-on obligé de refuser ?** Dès aujourd'hui : à 3 ou 4 demandes par jour avec une main de 4, le guichet déborde 4 jours sur 9, et le jeu renvoie 4,9 voyageurs par partie. À 4 ou 5 par jour, 6,3.
- **4 à 5 par jour ne tient pas trois semaines** : il n'y a que 29 cas. Ils sont presque tous venus avant la fin (28,8), et un jour par partie reste sans départ.
- **À partir de quand s'ennuie-t-on ?** À 2 ou 3 par jour, 22 voyageurs viennent au lieu de 28 ; le guichet ne déborde plus que 1,4 jour sur 9, et le jeu ne renvoie plus que 2,8 voyageurs. Les robots ne s'ennuient pas : ce chiffre dit seulement qu'il n'y a presque plus de tension.
- **La main de 5 est le réglage le plus utile de ce bloc** : les vrais choix passent de 10,6 à 13,2 par partie, les refus subis de 4,9 à 3,8. La main de 6 va plus loin (14,9 vrais choix), mais 2,3 matins sur 9 n'ont plus de choix de main : tous les tickets libres y entrent.
- **Avancer Paris et Londres en semaine 1** : 75 % à l'heure au lieu de 72 %, peu d'effet sur le reste. Les voyages longs partent plus tôt, mais ils ne sont pas plus nombreux.
- La taille de la main n'est pas dans le JSON : c'est une valeur du code (`ReglageMain.Taille`, dans `Core/GameState.cs`).

## 8. L'argent, sans primes (bloc 7)

| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Profil C (selon la distance) (3 F le matin, prix du 29 nov., ramoneur 15 F) | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,3 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| Matin : 0 F | 0 % | 0 % | 0 % | 0 % | 0 % | 0 % | 0 % | 51,2 (34,2) | 0,0 | 2,6 | 25,5 | 0 % | 0,0 | 0,0 | 0,0 | 0 | 100 % | 0 % | 0 · 0 · 100 |
| Matin : 6 F | 41 % | 55 % | 4 % | 0 % | 8 % | 19 % | 16 % | 12,4 (0,7) | 12,3 | 2,5 | 3,4 | 78 % | 1,2 | 0,2 | 7,0 | 16 | 22 % | 46 % | 59 · 41 · 0 |
| Billets + 50 % | 41 % | 56 % | 3 % | 0 % | 8 % | 19 % | 17 % | 14,9 (2,1) | 11,3 | 2,6 | 4,1 | 75 % | 1,1 | 0,1 | 7,1 | 26 | 17 % | 52 % | 59 · 41 · 0 |
| Prix des achats du 28 nov. | 42 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 17,4 (3,5) | 10,5 | 2,6 | 5,1 | 72 % | 1,0 | 0,0 | 7,4 | 12 | 23 % | 36 % | 60 · 40 · 0 |
| Prix des achats + 50 % encore | 41 % | 56 % | 3 % | 0 % | 8 % | 20 % | 17 % | 16,5 (3,1) | 10,5 | 2,6 | 4,8 | 73 % | 1,0 | 0,0 | 7,5 | 8 | 39 % | 11 % | 60 · 40 · 0 |
| Ramoneur à 10 F | 42 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,1 | 9 | 34 % | 28 % | 59 · 40 · 0 |
| Ramoneur à 20 F | 42 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,5 | 10 | 32 % | 19 % | 60 · 40 · 0 |
| Départ : 5 F au lieu de 0 (hors cahier des charges) | 42 % | 55 % | 4 % | 0 % | 8 % | 19 % | 16 % | 14,1 (1,5) | 11,9 | 2,6 | 4,0 | 76 % | 1,1 | 0,2 | 7,2 | 10 | 30 % | 30 % | 60 · 40 · 0 |

Ce qu'on peut payer à chaque moment d'achat (nombre de propositions payables en même temps, sur 3 ; les 5 robots ensemble) :

| Réglage | Billets encaissés (F) | Vendredi 1 | Lundi 2 | Vendredi 2 | Lundi 3 | Vendredi 3 | Moments avec 0 · 1 · 2 · 3 propositions payables | Achats par partie |
|---|---|---|---|---|---|---|---|---|
| Profil C (aujourd'hui) | 85 | 1,5 | 0,1 | 1,9 | 0,3 | 2,0 | 34 % · 26 % · 33 % · 8 % | 5,4 |
| Matin : 0 F | 0 | 0 | 0 | 0 | 0 | 0 | 100 % · 0 · 0 · 0 | 0 |
| Matin : 6 F | 98 | 2,2 | 0,4 | 2,3 | 0,8 | 2,4 | 22 % · 15 % · 43 % · 20 % | 7,5 |
| Billets + 50 % | 140 | 2,2 | 0,6 | 2,4 | 1,2 | 2,5 | 17 % · 14 % · 42 % · 26 % | 8,2 |
| Prix du 28 nov. | 84 | 1,9 | 0,4 | 2,2 | 0,7 | 2,3 | 23 % · 20 % · 44 % · 13 % | 6,9 |
| Prix + 50 % encore | 86 | 1,2 | 0,0 | 1,6 | 0,1 | 1,7 | 39 % · 34 % · 24 % · 3 % | 4,2 |
| Ramoneur à 10 F | 85 | 1,6 | 0,1 | 2,0 | 0,3 | 2,2 | 34 % · 23 % · 31 % · 12 % | 5,7 |
| Ramoneur à 20 F | 85 | 1,5 | 0,1 | 1,8 | 0,3 | 1,9 | 32 % · 27 % · 36 % · 4 % | 5,3 |
| Départ : 5 F (hors cahier des charges) | 92 | 2,0 | 0,2 | 1,9 | 0,3 | 2,0 | 30 % · 20 % · 40 % · 9 % | 6,0 |

**Ce qu'on en retient :**

- **Aujourd'hui, l'argent limite déjà** : on peut tout payer dans 23 % des moments d'achat, rien dans 34 %. Mais ce « rien », ce sont les lundis : les robots vident la caisse le vendredi. Ils ne savent pas économiser pour le lundi (voir les limites).
- **0 F le matin tue la partie** : avec 0 F au départ, on ne peut avancer les frais d'aucun ticket, donc rien ne part, donc aucun billet n'entre. 0 voyage en 1 500 parties.
- **6 F le matin ou les billets à + 50 %, c'est trop** : on peut tout payer une fois sur deux (46 % et 52 %).
- **Les prix du 28 nov.** étaient trop bas (tout payable dans 36 % des moments). **+ 50 % encore** serre bien : tout payable dans 11 % des moments, mais rien dans 39 %.
- **Le ramoneur** : à 10 F, 7,1 Suie à la fin ; à 20 F, 7,5. L'écart est trop petit pour compter.
- **5 F au départ** (essai en plus) : les blocages faute d'argent passent de 3,3 à 1,5 par partie, et 76 % des voyageurs sont à l'heure au lieu de 72 %. C'est le premier jour qui change : on peut enfin poser la Diligence.
- **« 1 F par jour de voyage et par place » n'existe pas dans le code.** Le billet est un montant fixe par cas, encaissé au départ. Je ne l'ai pas simulé. Un repère seulement : dans la référence, les voyages posés font 43 jours × places par partie, pour 77 F de billets. Cette règle paierait donc à peu près moitié moins, et elle paierait mieux les tickets lents.

**Pour que l'argent limite sans bloquer** : garder 3 F le matin, ajouter 5 F au départ, et monter encore un peu les prix si l'on ajoute des demandes lointaines (elles rapportent beaucoup : voir le réglage 1).

## 9. La carte, les tickets et le deck (bloc 8)

Un seul changement à la fois, sur le profil C. Les distances et le deck :

| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Profil C (selon la distance) (distances et deck d'aujourd'hui) | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,3 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| Paris et Londres plus loin | 42 % | 51 % | 8 % | 0 % | 10 % | 20 % | 18 % | 17,1 (3,3) | 10,6 | 2,5 | 5,3 | 72 % | 1,0 | 0,0 | 7,2 | 9 | 34 % | 21 % | 60 · 40 · 0 |
| Toutes les distances + 1 | 31 % | 57 % | 11 % | 1 % | 13 % | 12 % | 20 % | 20,0 (4,0) | 7,3 | 2,4 | 6,5 | 66 % | 1,1 | 0,0 | 7,6 | 7 | 36 % | 17 % | 60 · 39 · 1 |
| Deck de départ de 8 (28 nov.) | 36 % | 59 % | 4 % | 1 % | 9 % | 28 % | 16 % | 16,3 (2,8) | 10,4 | 2,6 | 4,6 | 74 % | 1,2 | 0,0 | 6,7 | 10 | 32 % | 25 % | 59 · 41 · 0 |
| Deck de 8 avec 2 Messagers et 2 Voiliers (hors cahier des charges) | 36 % | 59 % | 4 % | 1 % | 10 % | 31 % | 16 % | 16,2 (2,6) | 9,9 | 2,5 | 4,7 | 73 % | 1,2 | 0,0 | 6,6 | 11 | 30 % | 27 % | 59 · 40 · 0 |

Les tickets :

| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Profil C (selon la distance) (tickets d'aujourd'hui) | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,3 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| Diligence à 4 places | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,5 (3,3) | 10,7 | 2,6 | 4,8 | 73 % | 1,0 | 0,0 | 7,3 | 11 | 33 % | 24 % | 60 · 40 · 0 |
| Voilier à 2 F | 41 % | 55 % | 3 % | 0 % | 8 % | 25 % | 17 % | 16,3 (3,1) | 10,3 | 2,6 | 4,7 | 73 % | 1,0 | 0,0 | 7,2 | 11 | 33 % | 25 % | 59 · 41 · 0 |
| Train et Vapeur à 3 F de frais | 41 % | 55 % | 3 % | 0 % | 8 % | 21 % | 13 % | 17,3 (3,7) | 10,5 | 2,6 | 5,1 | 72 % | 1,0 | 0,0 | 5,5 | 9 | 34 % | 22 % | 55 · 44 · 1 |
| Train et Vapeur à 3 de fumée | 42 % | 55 % | 3 % | 0 % | 8 % | 20 % | 17 % | 17,1 (3,3) | 10,5 | 2,6 | 5,0 | 72 % | 1,0 | 0,0 | 11,0 | 10 | 34 % | 22 % | 60 · 40 · 0 |

Les lignes du lundi :

| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Profil C (selon la distance) (lignes à acheter le lundi) | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,9 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,3 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| Aucune ligne du lundi | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,8 (3,3) | 10,6 | 2,6 | 4,9 | 72 % | 1,0 | 0,0 | 7,3 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| Bruxelles–Liège (rail) ouverte d'office en semaine 2 | 45 % | 52 % | 3 % | 0 % | 8 % | 20 % | 20 % | 16,4 (3,2) | 11,0 | 2,6 | 4,7 | 73 % | 0,9 | 0,0 | 8,2 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| Anvers–Ostende (mer) ouverte d'office en semaine 3 | 41 % | 55 % | 3 % | 0 % | 8 % | 20 % | 18 % | 16,7 (3,3) | 10,7 | 2,6 | 4,9 | 73 % | 1,0 | 0,0 | 7,4 | 10 | 34 % | 23 % | 60 · 40 · 0 |
| Gand–Ostende (mer) ouverte d'office en semaine 1 | 41 % | 54 % | 4 % | 0 % | 9 % | 21 % | 18 % | 16,7 (3,4) | 10,7 | 2,6 | 4,8 | 73 % | 1,0 | 0,0 | 7,5 | 10 | 33 % | 23 % | 60 · 40 · 0 |

**Ce qu'on en retient :**

- **Les distances sont le levier le plus fort pour la durée.** Tout à +1 : les voyages de 4 à 6 jours passent de 3 % à 11 %, les arrivées du week-end de 8 % à 13 %. Mais on perd 6 points de voyageurs à l'heure (66 %) et des vrais choix (7,3 au lieu de 10,6) : les villes proches ne se font plus en un jour avec le Cavalier.
- **Paris et Londres plus loin** (Lille–Paris 6, Namur–Paris 8, les deux traversées à 3) : 8 % de voyages de 4 à 6 jours, sans rien perdre ailleurs. C'est le changement le plus propre.
- **Le deck de 8** (celui du 28 nov.) : les tickets lents passent de 20 % à 28 % des poses, et 1 % des voyages durent une semaine. Avec 2 Messagers et 2 Voiliers (essai en plus) : 31 %.
- **La Diligence à 4 places, le Voilier à 2 F** : presque aucun effet (écarts de moins de 2 points). Le Voilier à 2 F est un peu plus posé (25 % des poses pour Messager + Voilier, au lieu de 20 %).
- **Train et Vapeur à 3 F de frais** : on les pose moins (13 % des poses au lieu de 18 %), la Suie à la fin baisse (5,5 au lieu de 7,3), et Essor recule de 60 % à 55 %. **À 3 de fumée** : la Suie monte à 11,0 et rien d'autre ne change. Les robots ne regardent pas la fumée quand ils choisissent, sauf le Soigneux et le Scrupuleux qui ne fument jamais.
- **Les lignes du lundi ne changent presque rien** (écarts de moins de 2 points). Les robots n'achètent jamais la ligne de Liège (18 F un lundi où il reste 4 à 9 F), et la ligne Anvers–Ostende dans 2 à 9 % des parties. Ouverte d'office, la ligne de Liège fait monter le Train (20 % des poses) et la Suie (8,2). La ligne Gand–Ostende par mer, jamais proposée aujourd'hui, n'apporte rien de mesurable.

## 10. La cascade (bloc 9)

La règle du jeu : Essor si la Suie du deck atteint `seuilPollution` ; sinon Ouverture si les cas partis vers l'étranger atteignent `seuilEtranger` ; sinon Enracinement. Aujourd'hui : 4 et 3.

Dans chaque case : **Essor · Ouverture · Enracinement** (les 5 robots ensemble), puis le **lien** = la moyenne de trois parts : le Pressé en Essor, le Voyageur en Ouverture, le Soigneux en Enracinement. Un lien de 100 voudrait dire que chacun finit toujours dans « son » monde.

Le comptage **par places** n'existe pas dans le jeu. Il est refait après coup sur les parties jouées, avec la même cascade.

**Référence (le jeu d'aujourd'hui), étranger compté par cas (la règle du jeu) :**

| Seuil Suie ↓ / seuil étranger → | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|
| 3 | 60 · 40 · 0 — 33 | 60 · 40 · 0 — 34 | 60 · 36 · 5 — 39 | 60 · 25 · 15 — 49 | 60 · 11 · 29 — 60 |
| 4 | 60 · 40 · 0 — 34 | 60 · 40 · 0 — 34 | 60 · 36 · 5 — 39 | 60 · 25 · 16 — 49 | 60 · 11 · 30 — 60 |
| 5 | 58 · 42 · 0 — 34 | 58 · 41 · 1 — 34 | 58 · 36 · 6 — 39 | 58 · 25 · 17 — 50 | 58 · 11 · 31 — 60 |
| 6 | 56 · 44 · 0 — 35 | 56 · 43 · 1 — 35 | 56 · 38 · 6 — 40 | 56 · 27 · 17 — 51 | 56 · 12 · 31 — 61 |
| 7 | 52 · 48 · 0 — 36 | 52 · 46 · 1 — 36 | 52 · 39 · 8 — 41 | 52 · 28 · 20 — 52 | 52 · 13 · 34 — 62 |
| 8 | 50 · 50 · 0 — 38 | 50 · 49 · 1 — 39 | 50 · 41 · 9 — 44 | 50 · 30 · 20 — 54 | 50 · 15 · 35 — 64 |

**Référence, étranger compté par places (ce comptage n'existe pas dans le jeu) :**

| Seuil Suie ↓ / seuil étranger → | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|
| 3 | 60 · 40 · 0 — 33 | 60 · 40 · 0 — 34 | 60 · 36 · 4 — 38 | 60 · 28 · 12 — 46 | 60 · 22 · 18 — 51 |
| 4 | 60 · 40 · 0 — 34 | 60 · 40 · 0 — 34 | 60 · 36 · 4 — 38 | 60 · 28 · 12 — 46 | 60 · 22 · 18 — 51 |
| 5 | 58 · 42 · 0 — 34 | 58 · 41 · 1 — 34 | 58 · 37 · 5 — 38 | 58 · 29 · 13 — 46 | 58 · 23 · 19 — 51 |
| 6 | 56 · 44 · 0 — 35 | 56 · 43 · 1 — 35 | 56 · 38 · 6 — 40 | 56 · 30 · 14 — 47 | 56 · 24 · 20 — 53 |
| 7 | 52 · 48 · 0 — 36 | 52 · 46 · 1 — 36 | 52 · 40 · 8 — 41 | 52 · 32 · 16 — 48 | 52 · 25 · 22 — 53 |
| 8 | 50 · 50 · 0 — 38 | 50 · 49 · 1 — 39 | 50 · 42 · 8 — 43 | 50 · 33 · 16 — 50 | 50 · 27 · 23 — 56 |

**Réglage 2 « Tout est plus loin », par cas :**

| Seuil Suie ↓ / seuil étranger → | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|
| 3 | 60 · 40 · 0 — 34 | 60 · 40 · 1 — 34 | 60 · 37 · 3 — 36 | 60 · 31 · 9 — 42 | 60 · 18 · 22 — 52 |
| 4 | 60 · 40 · 0 — 33 | 60 · 40 · 1 — 34 | 60 · 37 · 3 — 36 | 60 · 31 · 9 — 42 | 60 · 18 · 22 — 52 |
| 5 | 59 · 40 · 0 — 34 | 59 · 40 · 1 — 34 | 59 · 37 · 3 — 36 | 59 · 31 · 10 — 42 | 59 · 18 · 22 — 52 |
| 6 | 59 · 41 · 0 — 34 | 59 · 41 · 1 — 34 | 59 · 38 · 3 — 37 | 59 · 31 · 10 — 42 | 59 · 19 · 23 — 52 |
| 7 | 56 · 44 · 0 — 34 | 56 · 44 · 1 — 34 | 56 · 39 · 5 — 37 | 56 · 32 · 12 — 42 | 56 · 20 · 25 — 52 |
| 8 | 54 · 46 · 0 — 34 | 54 · 46 · 1 — 35 | 54 · 41 · 6 — 37 | 54 · 34 · 13 — 42 | 54 · 21 · 26 — 52 |

**Réglage 3 « Le guichet débordé », par cas :**

| Seuil Suie ↓ / seuil étranger → | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|
| 3 | 57 · 43 · 0 — 33 | 57 · 42 · 1 — 35 | 57 · 35 · 8 — 38 | 57 · 23 · 20 — 49 | 57 · 10 · 33 — 59 |
| 4 | 56 · 44 · 0 — 33 | 56 · 43 · 1 — 35 | 56 · 36 · 8 — 39 | 56 · 23 · 21 — 49 | 56 · 11 · 33 — 60 |
| 5 | 50 · 50 · 0 — 34 | 50 · 48 · 2 — 35 | 50 · 38 · 12 — 39 | 50 · 25 · 25 — 49 | 50 · 12 · 38 — 60 |
| 6 | 48 · 52 · 0 — 34 | 48 · 50 · 2 — 36 | 48 · 40 · 13 — 39 | 48 · 27 · 26 — 50 | 48 · 13 · 39 — 60 |
| 7 | 38 · 61 · 0 — 33 | 38 · 59 · 3 — 34 | 38 · 44 · 18 — 38 | 38 · 30 · 32 — 49 | 38 · 16 · 46 — 59 |
| 8 | 36 · 64 · 0 — 34 | 36 · 61 · 3 — 36 | 36 · 45 · 18 — 40 | 36 · 31 · 33 — 50 | 36 · 17 · 47 — 60 |

**Réglage 1 « Les longs courriers », par cas :**

| Seuil Suie ↓ / seuil étranger → | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|
| 3 | 60 · 40 · 0 — 33 | 60 · 40 · 0 — 33 | 60 · 40 · 0 — 33 | 60 · 40 · 0 — 33 | 60 · 40 · 0 — 33 |
| 4 | 59 · 41 · 0 — 33 | 59 · 41 · 0 — 33 | 59 · 40 · 0 — 33 | 59 · 40 · 0 — 33 | 59 · 40 · 0 — 33 |
| 5 | 59 · 41 · 0 — 33 | 59 · 41 · 0 — 33 | 59 · 40 · 1 — 33 | 59 · 40 · 1 — 33 | 59 · 40 · 1 — 34 |
| 6 | 58 · 42 · 0 — 34 | 58 · 42 · 0 — 34 | 58 · 41 · 1 — 34 | 58 · 41 · 1 — 34 | 58 · 41 · 1 — 34 |
| 7 | 56 · 44 · 0 — 34 | 56 · 43 · 1 — 34 | 56 · 41 · 3 — 34 | 56 · 41 · 3 — 34 | 56 · 41 · 3 — 34 |
| 8 | 54 · 46 · 0 — 34 | 54 · 45 · 1 — 34 | 54 · 43 · 3 — 34 | 54 · 43 · 3 — 34 | 54 · 43 · 3 — 34 |

Le détail par robot pour les couples proposés :

| Réglage | Seuils (Suie · étranger) | Pressé | Soigneux | Casanier | Scrupuleux | Voyageur | Les 5 ensemble |
|---|---|---|---|---|---|---|---|
| Référence | 4 · 3 par cas (aujourd'hui) | 100 · 0 · 0 | 0 · 99 · 1 | 99 · 1 · 0 | 0 · 99 · 1 | 99 · 1 · 0 | 60 · 40 · 0 |
| Référence | **8 · 6 par cas** | 93 · 2 · 6 | 0 · 20 · 80 | 81 · 0 · 19 | 0 · 33 · 67 | 78 · 19 · 3 | 50 · 15 · 35 |
| Référence | 8 · 6 par places | 93 · 4 · 3 | 0 · 47 · 53 | 81 · 0 · 19 | 0 · 63 · 37 | 78 · 21 · 1 | 50 · 27 · 23 |
| Réglage 1 | 8 · 11 par cas (hors du cadre 2 à 6) | 94 · 1 · 5 | 0 · 31 · 69 | 85 · 0 · 15 | 0 · 39 · 61 | 92 · 7 · 1 | 54 · 16 · 30 |
| Réglage 2 | 8 · 6 par cas | 91 · 2 · 7 | 0 · 44 · 56 | 88 · 0 · 12 | 0 · 47 · 53 | 89 · 10 · 1 | 54 · 21 · 26 |
| Réglage 3 | 8 · 5 par cas | 70 · 11 · 19 | 0 · 53 · 47 | 43 · 0 · 57 | 0 · 60 · 40 | 67 · 33 · 0 | 36 · 31 · 33 |

(Chaque case : Essor · Ouverture · Enracinement, en %.)

**Ce qu'on en retient :**

- **Avec 4 et 3, Enracinement est impossible à atteindre** pour un joueur qui sert ses voyageurs : même le Soigneux sert plus de 3 cas étrangers. Il faut monter le seuil de l'étranger à **5 ou 6**.
- **Le couple que je propose pour le jeu d'aujourd'hui : Suie 8, étranger 6, compté par cas.** 50 % Essor, 15 % Ouverture, 35 % Enracinement. Le Pressé reste en Essor (93 %), le Soigneux passe en Enracinement (80 %).
- **Le Voyageur ne finit presque jamais en Ouverture** (une fois sur cinq au mieux). Il sert pourtant 6,5 cas étrangers par partie. Mais il prend le Train, il finit avec 11 Suie en moyenne, et la cascade regarde la Suie en premier. Monter le seuil de Suie au-delà de 8 n'a pas été testé (le cahier des charges s'arrête à 8). Dans la règle actuelle, pour finir en Ouverture, il faut voyager loin **et** proprement : c'est ce que fait le Soigneux. C'est peut-être ce que tu veux ; sinon, il faudrait poser la question de l'étranger avant celle de la Suie. Cet ordre n'existe pas dans le code, je ne l'ai pas simulé.
- **Compter par places** donne plus d'Ouverture (27 % au lieu de 15 % avec 8 et 6) mais brouille le lien : le Soigneux se partage alors moitié-moitié. Le comptage par cas est plus lisible.
- **Avec le réglage 1**, tout le monde sert 8 à 11 cas étrangers : les seuils de 2 à 6 ne séparent plus personne (Enracinement 0 à 3 %). Il faut un seuil d'étranger de 10 à 12. Ce calcul sort du cadre demandé ; il est fait sur le fichier `gt-reglages-parties.csv`.
- Le ramoneur du dernier vendredi compte : il retire une Suie juste avant le choix du monde.

## 11. Trois réglages complets (bloc 10)

| | **1 · Les longs courriers** | **2 · Tout est plus loin** | **3 · Le guichet débordé** |
|---|---|---|---|
| Ce qu'on y ressent | Des voyageurs patients partent loin et longtemps ; on jongle avec des tickets lents, absents plusieurs jours. | Chaque voyage prend du temps ; les arrivées s'étalent jusqu'au week-end, mais on rate plus de monde. | Trop de monde au guichet ; on choisit qui part, on refuse souvent, chaque franc compte. |
| Délais | Profil D (10 urgents, 10 normaux, 9 patients en semaines 1 et 2) ; Paris à 10 ou 12 jours | Profil E (tout doublé, sauf les 5 urgents) | Profil B (+1 jour, sauf les 5 urgents) |
| Demandes d'essai | E2, E3 (délai porté à 10 jours), E5, E7 | aucune | aucune |
| Rythme | 3 à 4 par jour, **main de 5** | 3 à 4 par jour, main de 4 | **4 à 5 par jour**, main de 4 |
| Argent | **5 F au départ**, 3 F le matin, **achats + 50 %** | comme aujourd'hui | 3 F le matin, **achats + 50 %**, Train et Vapeur à **3 F** de frais |
| Distances | **Paris et Londres plus loin** | **toutes à +1** | comme aujourd'hui |
| Deck (en plus de la liste demandée) | 8 tickets : **2 Messagers**, 2 Cavaliers, 1 Malle-poste, 1 Diligence, **2 Voiliers** | comme aujourd'hui | comme aujourd'hui |
| Seuils proposés | Suie 8, étranger 11 (par cas) | Suie 8, étranger 6 (par cas) | Suie 8, étranger 5 (par cas) |

Les trois, joués par les 5 robots (les mondes de ce tableau sont ceux des seuils du jeu d'aujourd'hui, 4 et 3 ; avec les seuils proposés, voir le tableau de la cascade ci-dessus) :

| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 · Les longs courriers | 33 % | 47 % | 19 % | 2 % | 15 % | 33 % | 15 % | 15,8 (1,6) | 14,0 | 3,2 | 2,6 | 80 % | 1,8 | 0,2 | 8,1 | 9 | 30 % | 32 % | 59 · 41 · 0 |
| 2 · Tout est plus loin | 29 % | 52 % | 18 % | 1 % | 17 % | 18 % | 19 % | 17,9 (3,8) | 8,6 | 2,2 | 6,1 | 69 % | 1,4 | 0,1 | 7,4 | 8 | 35 % | 21 % | 60 · 40 · 1 |
| 3 · Le guichet débordé | 44 % | 54 % | 2 % | 0 % | 6 % | 20 % | 12 % | 18,5 (5,2) | 8,2 | 2,6 | 6,9 | 66 % | 1,0 | 0,0 | 4,9 | 6 | 40 % | 7 % | 56 · 43 · 1 |

**Réglage 1 · Les longs courriers** — voyageurs, Suie et monde (avec les seuils du jeu, 4 et 3) :

| Robot | Venus | À l'heure | En retard | Refus choisis (loin · Suie · moral · proche) | Refus subis | Étranger servi (cas · places) | Suie à la fin (min–max) | Essor | Ouverture | Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 30,6 | 25,0 (82 %) | 0,6 | 0,0 (0,0 · 0,0 · 0,0 · 0,0) | 5,0 | 8,5 · 14,7 | 15,4 (2–29) | 99 % | 1 % | 0 % |
| Soigneux | 30,6 | 27,3 (89 %) | 0,1 | 1,9 (0,0 · 1,9 · 0,0 · 0,0) | 1,3 | 9,9 · 16,2 | 0,0 (0–0) | 0 % | 100 % | 0 % |
| Casanier | 30,6 | 19,7 (65 %) | 0,2 | 9,0 (9,0 · 0,0 · 0,0 · 0,0) | 1,6 | 2,7 · 2,7 | 11,4 (2–22) | 98 % | 2 % | 0 % |
| Scrupuleux | 30,6 | 25,2 (82 %) | 0,2 | 4,2 (0,0 · 0,8 · 3,4 · 0,0) | 1,1 | 10,1 · 16,9 | 0,0 (0–0) | 0 % | 100 % | 0 % |
| Voyageur | 30,7 | 25,3 (82 %) | 0,6 | 0,8 (0,0 · 0,0 · 0,0 · 0,8) | 4,1 | 11,1 · 19,1 | 13,5 (3–26) | 100 % | 0 % | 0 % |

La variété :

| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 25,6 | 45 % | 38 % | 16 % | 1 % | 11 j | 1 % | 15 % | 24 % | 25 % | 18 % | 10 % | 6 % | 18 % | 21 % | 31 % | 30 % |
| Soigneux | 27,4 | 24 % | 52 % | 23 % | 1 % | 11 j | 2 % | 7 % | 22 % | 25 % | 26 % | 11 % | 7 % | 16 % | 18 % | 35 % | 32 % |
| Casanier | 19,9 | 39 % | 58 % | 3 % | 0 % | 4 j | 0 % | 11 % | 27 % | 34 % | 26 % | 2 % | 0 % | 21 % | 24 % | 37 % | 18 % |
| Scrupuleux | 25,3 | 23 % | 49 % | 27 % | 1 % | 9 j | 3 % | 7 % | 22 % | 24 % | 24 % | 12 % | 8 % | 14 % | 18 % | 35 % | 32 % |
| Voyageur | 25,9 | 34 % | 39 % | 23 % | 3 % | 9 j | 2 % | 11 % | 24 % | 25 % | 21 % | 9 % | 8 % | 17 % | 21 % | 26 % | 36 % |

Les choix :

| Robot | Blocages (dont faute d'argent en caisse) | Attentes voulues | Vrais choix | Jours sans départ | Jours où le guichet déborde | Tickets en route le matin | Tickets libres le matin | Matins sans choix de main |
|---|---|---|---|---|---|---|---|---|
| Pressé | 26,6 (3,0) | 0,0 | 14,2 (28 %) | 0,0 | 5,4 | 1,2 | 10,8 | 0,0 |
| Soigneux | 17,4 (1,0) | 0,0 | 14,3 (32 %) | 0,0 | 3,0 | 2,1 | 9,9 | 0,2 |
| Casanier | 4,5 (1,4) | 0,0 | 13,7 (57 %) | 0,2 | 0,7 | 1,1 | 10,9 | 0,0 |
| Scrupuleux | 14,6 (0,8) | 0,0 | 14,2 (36 %) | 0,0 | 2,6 | 2,1 | 9,9 | 0,2 |
| Voyageur | 16,0 (2,1) | 0,0 | 13,6 (33 %) | 0,0 | 2,7 | 2,2 | 9,8 | 0,5 |

L'argent :

| Robot | Billets | Matin | Frais | Achats | Reste à la fin (min–max) | Propositions payables : ven. 1 | lun. 2 | ven. 2 | lun. 3 | ven. 3 | Moments où rien n'est payable | où tout est payable |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 139 | 27 | -78 | -86 | 6 (0–21) | 2,1 (34 F) | 0,0 (8 F) | 2,5 (41 F) | 0,1 (9 F) | 2,1 (32 F) | 38 % | 20 % |
| Soigneux | 149 | 27 | -87 | -78 | 16 (0–52) | 2,0 (35 F) | 0,4 (17 F) | 2,0 (45 F) | 0,8 (25 F) | 1,7 (33 F) | 19 % | 53 % |
| Casanier | 73 | 27 | -46 | -55 | 4 (0–14) | 1,2 (19 F) | 0,0 (3 F) | 1,8 (26 F) | 0,0 (5 F) | 1,5 (22 F) | 40 % | 0 % |
| Scrupuleux | 139 | 27 | -82 | -75 | 15 (0–55) | 2,0 (35 F) | 0,4 (16 F) | 1,9 (42 F) | 0,7 (23 F) | 1,7 (31 F) | 20 % | 52 % |
| Voyageur | 153 | 27 | -79 | -100 | 6 (0–14) | 2,7 (45 F) | 0,1 (10 F) | 2,7 (46 F) | 0,2 (11 F) | 2,0 (31 F) | 33 % | 36 % |

**Réglage 2 · Tout est plus loin** — voyageurs, Suie et monde (avec les seuils du jeu, 4 et 3) :

| Robot | Venus | À l'heure | En retard | Refus choisis (loin · Suie · moral · proche) | Refus subis | Étranger servi (cas · places) | Suie à la fin (min–max) | Essor | Ouverture | Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 28,1 | 19,9 (71 %) | 0,4 | 0,0 (0,0 · 0,0 · 0,0 · 0,0) | 7,8 | 4,4 · 5,9 | 13,0 (3–28) | 100 % | 0 % | 0 % |
| Soigneux | 28,1 | 20,3 (72 %) | 0,5 | 1,1 (0,0 · 1,1 · 0,0 · 0,0) | 6,1 | 5,2 · 6,9 | 0,0 (0–0) | 0 % | 98 % | 2 % |
| Casanier | 28,0 | 18,3 (65 %) | 0,2 | 5,8 (5,8 · 0,0 · 0,0 · 0,0) | 3,7 | 2,8 · 2,8 | 11,4 (2–22) | 100 % | 0 % | 0 % |
| Scrupuleux | 28,1 | 18,8 (67 %) | 0,3 | 3,8 (0,0 · 0,2 · 3,6 · 0,0) | 5,2 | 5,4 · 7,3 | 0,0 (0–0) | 0 % | 99 % | 1 % |
| Voyageur | 28,1 | 20,0 (71 %) | 0,3 | 0,2 (0,0 · 0,0 · 0,0 · 0,2) | 7,6 | 7,0 · 11,0 | 12,7 (4–29) | 100 % | 0 % | 0 % |

La variété :

| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 20,4 | 35 % | 54 % | 10 % | 1 % | 8 j | 1 % | 9 % | 23 % | 33 % | 21 % | 8 % | 5 % | 18 % | 1 % | 68 % | 12 % |
| Soigneux | 20,9 | 22 % | 53 % | 24 % | 1 % | 9 j | 2 % | 6 % | 11 % | 29 % | 30 % | 13 % | 8 % | 18 % | 1 % | 68 % | 14 % |
| Casanier | 18,5 | 36 % | 58 % | 6 % | 0 % | 5 j | 0 % | 8 % | 19 % | 38 % | 26 % | 7 % | 1 % | 18 % | 2 % | 73 % | 7 % |
| Scrupuleux | 19,1 | 24 % | 48 % | 27 % | 1 % | 9 j | 3 % | 6 % | 11 % | 29 % | 29 % | 13 % | 9 % | 18 % | 1 % | 65 % | 16 % |
| Voyageur | 20,3 | 31 % | 45 % | 22 % | 2 % | 7 j | 3 % | 8 % | 15 % | 29 % | 24 % | 13 % | 8 % | 15 % | 2 % | 57 % | 25 % |

Les choix :

| Robot | Blocages (dont faute d'argent en caisse) | Attentes voulues | Vrais choix | Jours sans départ | Jours où le guichet déborde | Tickets en route le matin | Tickets libres le matin | Matins sans choix de main |
|---|---|---|---|---|---|---|---|---|
| Pressé | 23,1 (5,0) | 0,0 | 8,4 (20 %) | 0,2 | 5,7 | 1,0 | 9,0 | 0,1 |
| Soigneux | 20,8 (2,9) | 0,0 | 8,0 (19 %) | 0,1 | 4,6 | 1,7 | 8,3 | 0,2 |
| Casanier | 8,5 (3,4) | 0,0 | 10,2 (38 %) | 0,3 | 1,9 | 1,0 | 9,0 | 0,1 |
| Scrupuleux | 17,9 (2,9) | 0,0 | 7,7 (21 %) | 0,1 | 4,3 | 1,7 | 8,3 | 0,2 |
| Voyageur | 19,2 (4,8) | 0,0 | 8,7 (22 %) | 0,2 | 4,5 | 1,4 | 8,6 | 0,2 |

L'argent :

| Robot | Billets | Matin | Frais | Achats | Reste à la fin (min–max) | Propositions payables : ven. 1 | lun. 2 | ven. 2 | lun. 3 | ven. 3 | Moments où rien n'est payable | où tout est payable |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 84 | 27 | -53 | -52 | 7 (0–29) | 1,5 (17 F) | 0,1 (4 F) | 1,9 (23 F) | 0,1 (5 F) | 2,2 (27 F) | 38 % | 12 % |
| Soigneux | 86 | 27 | -65 | -36 | 12 (0–38) | 1,3 (14 F) | 0,1 (6 F) | 1,6 (20 F) | 0,4 (10 F) | 1,8 (24 F) | 31 % | 35 % |
| Casanier | 64 | 27 | -43 | -42 | 6 (0–14) | 1,4 (15 F) | 0,0 (3 F) | 1,6 (18 F) | 0,1 (4 F) | 1,9 (22 F) | 39 % | 3 % |
| Scrupuleux | 77 | 27 | -61 | -33 | 10 (0–49) | 1,1 (11 F) | 0,1 (5 F) | 1,6 (19 F) | 0,4 (9 F) | 1,7 (22 F) | 33 % | 29 % |
| Voyageur | 105 | 27 | -57 | -68 | 7 (0–25) | 2,3 (27 F) | 0,1 (6 F) | 2,3 (29 F) | 0,2 (7 F) | 2,3 (29 F) | 33 % | 26 % |

**Réglage 3 · Le guichet débordé** — voyageurs, Suie et monde (avec les seuils du jeu, 4 et 3) :

| Robot | Venus | À l'heure | En retard | Refus choisis (loin · Suie · moral · proche) | Refus subis | Étranger servi (cas · places) | Suie à la fin (min–max) | Essor | Ouverture | Enracinement |
|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 28,8 | 19,5 (68 %) | 0,3 | 0,0 (0,0 · 0,0 · 0,0 · 0,0) | 9,0 | 3,9 · 5,2 | 9,0 (2–20) | 97 % | 3 % | 0 % |
| Soigneux | 28,8 | 19,9 (69 %) | 0,2 | 1,2 (0,0 · 1,2 · 0,0 · 0,0) | 7,5 | 4,6 · 5,7 | 0,0 (0–0) | 0 % | 95 % | 5 % |
| Casanier | 28,8 | 18,4 (64 %) | 0,3 | 6,0 (6,0 · 0,0 · 0,0 · 0,0) | 4,1 | 2,8 · 2,8 | 6,5 (0–18) | 86 % | 13 % | 1 % |
| Scrupuleux | 28,8 | 18,2 (63 %) | 0,1 | 4,0 (0,0 · 0,2 · 3,8 · 0,0) | 6,5 | 4,8 · 6,1 | 0,0 (0–0) | 0 % | 99 % | 1 % |
| Voyageur | 28,8 | 19,3 (67 %) | 0,3 | 1,6 (0,0 · 0,0 · 0,0 · 1,6) | 7,6 | 7,3 · 10,9 | 9,1 (2–18) | 97 % | 3 % | 0 % |

La variété :

| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 19,8 | 51 % | 49 % | 1 % | 0 % | 5 j | 0 % | 15 % | 28 % | 36 % | 17 % | 3 % | 0 % | 23 % | 22 % | 55 % | 0 % |
| Soigneux | 20,1 | 38 % | 60 % | 1 % | 0 % | 7 j | 0 % | 11 % | 25 % | 37 % | 20 % | 5 % | 0 % | 22 % | 15 % | 61 % | 1 % |
| Casanier | 18,7 | 48 % | 52 % | 0 % | 0 % | 4 j | 0 % | 14 % | 32 % | 35 % | 16 % | 2 % | 0 % | 23 % | 13 % | 64 % | 0 % |
| Scrupuleux | 18,3 | 39 % | 59 % | 2 % | 0 % | 7 j | 0 % | 11 % | 25 % | 37 % | 20 % | 7 % | 0 % | 21 % | 13 % | 65 % | 1 % |
| Voyageur | 19,7 | 43 % | 52 % | 6 % | 0 % | 5 j | 0 % | 12 % | 22 % | 35 % | 19 % | 10 % | 1 % | 19 % | 16 % | 56 % | 9 % |

Les choix :

| Robot | Blocages (dont faute d'argent en caisse) | Attentes voulues | Vrais choix | Jours sans départ | Jours où le guichet déborde | Tickets en route le matin | Tickets libres le matin | Matins sans choix de main |
|---|---|---|---|---|---|---|---|---|
| Pressé | 23,2 (7,3) | 0,0 | 7,8 (18 %) | 0,8 | 5,0 | 0,7 | 9,3 | 0,0 |
| Soigneux | 20,3 (3,5) | 0,0 | 7,6 (19 %) | 1,1 | 4,6 | 1,2 | 8,8 | 0,0 |
| Casanier | 10,6 (4,9) | 0,0 | 10,0 (35 %) | 1,3 | 3,8 | 0,7 | 9,3 | 0,0 |
| Scrupuleux | 16,9 (3,0) | 0,0 | 7,9 (22 %) | 1,2 | 4,5 | 1,1 | 8,9 | 0,0 |
| Voyageur | 21,5 (7,2) | 0,0 | 7,7 (19 %) | 0,9 | 4,7 | 1,1 | 8,9 | 0,1 |

L'argent :

| Robot | Billets | Matin | Frais | Achats | Reste à la fin (min–max) | Propositions payables : ven. 1 | lun. 2 | ven. 2 | lun. 3 | ven. 3 | Moments où rien n'est payable | où tout est payable |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Pressé | 80 | 27 | -55 | -48 | 5 (0–13) | 1,3 (18 F) | 0,0 (4 F) | 1,6 (24 F) | 0,0 (5 F) | 1,4 (20 F) | 41 % | 2 % |
| Soigneux | 77 | 27 | -56 | -40 | 8 (0–30) | 1,0 (15 F) | 0,0 (6 F) | 1,4 (24 F) | 0,1 (9 F) | 1,3 (21 F) | 37 % | 15 % |
| Casanier | 64 | 27 | -44 | -42 | 4 (0–12) | 1,1 (16 F) | 0,0 (5 F) | 1,4 (21 F) | 0,0 (5 F) | 1,3 (19 F) | 42 % | 0 % |
| Scrupuleux | 68 | 27 | -52 | -35 | 8 (0–37) | 1,0 (13 F) | 0,0 (5 F) | 1,3 (21 F) | 0,1 (8 F) | 1,2 (21 F) | 39 % | 11 % |
| Voyageur | 101 | 27 | -58 | -65 | 4 (0–14) | 1,9 (30 F) | 0,0 (5 F) | 2,0 (30 F) | 0,0 (6 F) | 1,4 (21 F) | 40 % | 7 % |

**Ce qu'on y lit :**

- **Réglage 1** : c'est celui qui répond le mieux à ta demande. 19 % de voyages de 4 à 6 jours, 2 % de 7 jours et plus (jusqu'à 11 jours), 15 % d'arrivées le week-end, 80 % à l'heure, 14 vrais choix par partie, 2,6 refus subis. Les tickets lents font un tiers des poses. Le Soigneux a 2,1 tickets en route chaque matin : on commence à sentir les tickets partis. Les billets rapportent beaucoup plus (131 F au lieu de 77 F) : c'est pour cela que les achats sont à + 50 %. Avec ce réglage, 37 cas se partagent le tirage : Hélène (D03) ne vient plus que dans 67 % des parties, Madeleine (D25) dans 70 %.
- **Réglage 2** : presque autant de voyages longs (18 % de 4 à 6 jours, 17 % d'arrivées le week-end), sans toucher aux cas ni au deck. Mais 69 % à l'heure seulement, 6,1 refus subis, et moins de vrais choix (8,6).
- **Réglage 3** : pas de voyages longs (2 %). On y sent la foule et le manque d'argent : 6,9 refus subis par partie, 40 % des moments d'achat où rien n'est payable, 7 % où tout l'est. Un jour par partie reste sans départ en semaine 3, parce que les 29 cas sont épuisés. C'est le seul où le Casanier quitte Essor (86 % au lieu de 99 %), grâce au Train à 3 F.

### La liste exacte des valeurs à changer

Tout est dans `Assets/BureauCarbone/Resources/bureau-carbone-v0.json`, époque 1840, sauf mention contraire. Rien n'a été écrit dans ce fichier.

**Réglage 1 · Les longs courriers**

- `cas[].fenetre` : D02, D03, D12, D27, D07 = 2 ; D11, D21, D23, D17, D24, D26 = 3 ; D22, D16, D29, D28 = 4 ; D05, D06, D14 = 6 ; D18 = 7 ; D04 = 8 ; D15 = 9 ; D08, D09 = 10 ; D13 = 12. Les 5 urgents (D01, D10, D19, D20, D25) restent à 1.
- `cas[].semaine` : D13, D04, D08, D14 = 1 ; D05, D09, D06, D15, D18 = 2.
- 4 cas à ajouter (à écrire : ils n'ont pas de texte), avec `jourImpose` pour leur jour : E2 (Londres, 3 places, jour 2, `fenetre` 8, billet 15 F, étranger), E3 (Paris, 1 place, jour 4, `fenetre` 10, billet 8 F, étranger), E5 (Londres, 2 places, jour 1, `fenetre` 12, billet 10 F, étranger), E7 (Namur, 1 place, jour 2, `fenetre` 9, billet 3 F).
- `troncons[].longueur` : `lil-par-r` = 6, `nam-par-r` = 8, `ost-lon-s` = 3, `anv-lon-s` = 3.
- `decks[0].cartes` : messager, messager, cavalier, cavalier, malle, diligence, voilier, voilier ; `tailleDeck` = 8.
- `argentDepart` = 5.
- `objets[].prix` : Brosse 27, Fougère 23, Pièce 18, Balance 18, Grand tiroir 33, Indicateur 23, Courrier 18, Carnet 23, Chronomètre 23, Harnais 27, Boussole 18, Caisse en fer 23, Chaudière 18, Contrat de charbon 14, Wagon 18, Exclusivité 14.
- `ameliorations[].prix` = 18 (les 4).
- `actions[].comptoir` : Télégraphe 5, Express 8, Billet de groupe 8, Raccourci 8, Réquisition 5, Charbon rationné 9.
- `troncons[].amelioration` : `bru-lie-t` = 27, `anv-ost-s` = 23, `gan-ost-s` = 23.
- Dans le code, pas dans le JSON : `ReglageMain.Taille` = 5 (`Core/GameState.cs`).
- `parametres.seuilPollution` = 8, `parametres.seuilEtranger` = 11.

**Réglage 2 · Tout est plus loin**

- `cas[].fenetre` doublée pour les 24 cas non urgents : les 16 cas à 2 jours passent à 4 ; D14, D04, D05, D09, D11 (3 jours) passent à 6 ; D08, D15 (4 jours) passent à 8 ; D13 (6 jours) passe à 12.
- `troncons[].longueur` + 1 partout : `bru-anv-r` 3, `bru-anv-t` 3, `bru-gan-r` 3, `bru-gan-t` 3, `gan-ost-r` 3, `gan-ost-t` 3, `bru-lie-r` 5, `bru-lie-t` 4, `gan-ost-s` 4, `anv-ost-s` 3, `bru-nam-r` 4, `nam-lie-r` 3, `gan-lil-r` 3, `bru-lil-r` 4, `lil-par-r` 5, `anv-gan-r` 3, `lil-ost-r` 4, `nam-par-r` 7, `ost-lon-s` 3, `anv-lon-s` 3, `bru-anv-s` 2.
- `parametres.seuilPollution` = 8, `parametres.seuilEtranger` = 6.

**Réglage 3 · Le guichet débordé**

- `cas[].fenetre` + 1 pour les 24 cas non urgents : les 16 cas à 2 jours passent à 3 ; D14, D04, D05, D09, D11 passent à 4 ; D08, D15 passent à 5 ; D13 passe à 7.
- `tirage` : `min` = 4, `max` = 5.
- `transports[].cout` : Train à vapeur = 3, Bateau à vapeur = 3.
- Les mêmes prix d'achats que le réglage 1 (`objets[].prix`, `ameliorations[].prix`, `actions[].comptoir`, `troncons[].amelioration`).
- `parametres.seuilPollution` = 8, `parametres.seuilEtranger` = 5.

Pour le jeu d'aujourd'hui sans autre changement : `parametres.seuilPollution` = 8 et `parametres.seuilEtranger` = 6.

## 12. Les cas à signaler, un par un

Dans la référence, les 5 robots ensemble. Rappel : le Casanier refuse toujours Paris et Londres (20 % de refus choisis sur ces cas), le Scrupuleux refuse toujours D06, D17, D18 et D20.

**Presque toujours servis à l'heure** (plus de 9 fois sur 10) : D02 Sœur Agathe (97 %), D12 Marie Vandenberghe (98 %), D27 Lucie Bernard (98 %), D25 Madeleine (97 %), D03 Hélène (95 %), D19 Maître Van Damme (95 %), D07 Joseph Lenoir (94 %), D01 le Dr Peeters (93 %), D11 Paul (93 %), D29 Clémence Rolin (93 %), D23 Catherine Moreau (91 %). Ce sont des personnes seules pour Gand, Anvers ou Lille : un Cavalier ou un Messager suffit. Elles ne posent aucune question au joueur.

**Rarement servis à l'heure** :

- **D15 la famille Janssens** (Londres, 4 places, 4 jours) : 23 % à l'heure. Seuls le Voilier, le Vapeur et le Train ont 4 places ; il faut deux tickets de 4 places le même jour.
- **D09 Adèle Wouters** (Paris, 3 jours) : 25 %. Paris prend au moins 3 jours : il faut partir le jour même où elle se présente, avec une Diligence puis un Cavalier ou une autre Diligence.
- **D13 Élise et Mathieu Verhaegen** (Paris, 2 places, 6 jours) : 26 %, et 54 % de refus subis. Il faut deux tickets de route de 2 places (Malle-poste, Diligence) le même jour, et 8 F de frais d'avance. Avec 12 jours et le réglage 1 : 66 %.
- **D04 Auguste Delcourt** (Londres, 3 places, 3 jours) : 26 %. Une Diligence jusqu'à Anvers puis le Voilier : 3 jours, sans un jour de marge.
- **D05 Edward Hargreaves** (Londres, 3 jours) : 34 %. **D08 Émile Lambert** (Paris, 4 jours) : 36 %.
- **D28 Oscar Legrand, D16 Pieter De Smet** (Ostende, 2 jours) : 39 % et 42 %. Ostende demande 2 tickets et 2 jours avec deux Cavaliers : aucun jour de marge. Avec 4 jours (profil C) : 68 % et 67 %.
- **D14 Victor et Clara Dewitte** (Ostende, 2 places, 3 jours) : 45 %, et 52 % de refus subis. Malle-poste puis Diligence, les deux seuls tickets de route à 2 places du deck.
- **D06 Louise Verbruggen et les fileuses** (Gand, 6 places) : 42 %. **Seul le Train a 6 places.** Sans Train dans le deck, c'est impossible. Le Soigneux ne la sert jamais (0 %) : pour lui, c'est toujours un refus « Suie ».
- **D18 le sergent Maes et Adrien Voss** (Liège, 2 places, 2 jours) : 43 %. Seules la Malle-poste et la Diligence font Liège en 2 jours avec 2 places (4 F de frais chacune), et il faut partir le jour même.
- **D20 le baron Vanderlinden** (Namur, 1 jour) : 44 %, et il ne vient que dans 74 % des parties (il lui faut un jour où un autre cas est à 1 jour). Namur en 1 jour : seule la Diligence le peut.
- **D10 Élisabeth Claes et ses élèves** (Gand, 3 places, 1 jour) : 75 %. Seuls la Diligence (4 F) et le Train le peuvent. Si elle vient le premier jour, la caisse n'a que 3 F : impossible.

**Les demandes d'essai** : E1, E4 et E8 ne sont jamais servies (groupes de 4, 5 et 6 par la route). E7 est toujours servie. Voir le bloc 5.

Le tableau complet de la référence (les 5 robots ensemble) :

| Cas | Ville | Places | Délai | Vient | À l'heure | En retard | Refus choisi | Refus subi | Jours de voyage | Ticket le plus fréquent | Arrive sam.–dim. |
|---|---|---|---|---|---|---|---|---|---|---|---|
| D01 | Gand | 1 | 1 j | 100 % | 93 % | 1 % | 0 % | 6 % | 1,0 | cavalier (64 %) | 0 % |
| D02 | Gand | 1 | 2 j | 99 % | 97 % | 0 % | 1 % | 2 % | 1,5 | messager (52 %) | 0 % |
| D12 | Anvers | 1 | 2 j | 100 % | 98 % | 0 % | 1 % | 2 % | 1,5 | messager (52 %) | 0 % |
| D13 | Paris | 2 | 6 j | 99 % | 26 % | 0 % | 20 % | 54 % | 3,0 | diligence+diligence (69 %) | 73 % |
| D03 | Gand | 1 | 2 j | 93 % | 95 % | 0 % | 2 % | 3 % | 1,4 | messager (44 %) | 0 % |
| D04 | Londres | 3 | 3 j | 100 % | 26 % | 2 % | 44 % | 28 % | 2,6 | diligence+voilier (28 %) | 27 % |
| D07 | Lille | 1 | 2 j | 99 % | 94 % | 2 % | 0 % | 5 % | 1,6 | cavalier (58 %) | 1 % |
| D14 | Ostende | 2 | 3 j | 99 % | 45 % | 3 % | 0 % | 52 % | 2,1 | malle+diligence (40 %) | 3 % |
| D05 | Londres | 1 | 3 j | 95 % | 34 % | 2 % | 35 % | 29 % | 2,7 | cavalier+voilier (30 %) | 36 % |
| D08 | Paris | 1 | 4 j | 100 % | 36 % | 5 % | 20 % | 39 % | 3,5 | diligence+cavalier (35 %) | 52 % |
| D10 | Gand | 3 | 1 j | 100 % | 75 % | 0 % | 0 % | 24 % | 1,0 | diligence (61 %) | 0 % |
| D20 | Namur | 1 | 1 j | 74 % | 44 % | 11 % | 19 % | 26 % | 1,3 | diligence (80 %) | 2 % |
| D06 | Gand | 6 | 2 j | 95 % | 42 % | 0 % | 43 % | 15 % | 1,0 | train (100 %) | 0 % |
| D09 | Paris | 1 | 3 j | 93 % | 25 % | 5 % | 20 % | 50 % | 3,3 | diligence+cavalier (42 %) | 55 % |
| D11 | Gand | 1 | 3 j | 100 % | 93 % | 0 % | 2 % | 6 % | 1,4 | messager (35 %) | 0 % |
| D15 | Londres | 4 | 4 j | 100 % | 23 % | 0 % | 32 % | 45 % | 2,6 | train+voilier (34 %) | 32 % |
| D21 | Liège | 1 | 2 j | 100 % | 78 % | 7 % | 0 % | 16 % | 2,1 | cavalier (70 %) | 3 % |
| D23 | Lille | 1 | 2 j | 96 % | 91 % | 2 % | 0 % | 7 % | 1,6 | cavalier (51 %) | 2 % |
| D17 | Liège | 1 | 2 j | 92 % | 61 % | 5 % | 20 % | 14 % | 2,1 | cavalier (53 %) | 3 % |
| D22 | Liège | 1 | 2 j | 93 % | 79 % | 7 % | 0 % | 15 % | 2,1 | cavalier (59 %) | 4 % |
| D24 | Namur | 1 | 2 j | 99 % | 89 % | 2 % | 0 % | 9 % | 1,6 | cavalier (56 %) | 1 % |
| D16 | Ostende | 1 | 2 j | 99 % | 42 % | 5 % | 0 % | 53 % | 2,1 | cavalier+cavalier (29 %) | 4 % |
| D18 | Liège | 2 | 2 j | 100 % | 43 % | 7 % | 20 % | 29 % | 2,0 | diligence (87 %) | 0 % |
| D19 | Anvers | 1 | 1 j | 100 % | 95 % | 1 % | 0 % | 4 % | 1,0 | cavalier (55 %) | 0 % |
| D25 | Anvers | 1 | 1 j | 92 % | 97 % | 0 % | 1 % | 2 % | 1,0 | cavalier (43 %) | 0 % |
| D26 | Liège | 1 | 2 j | 94 % | 79 % | 7 % | 0 % | 14 % | 2,1 | cavalier (62 %) | 4 % |
| D29 | Lille | 1 | 2 j | 98 % | 93 % | 2 % | 0 % | 5 % | 1,6 | cavalier (52 %) | 1 % |
| D27 | Anvers | 1 | 2 j | 100 % | 98 % | 0 % | 1 % | 2 % | 1,4 | messager (45 %) | 0 % |
| D28 | Ostende | 1 | 2 j | 99 % | 39 % | 4 % | 0 % | 56 % | 2,1 | cavalier+cavalier (27 %) | 2 % |

## 13. Les limites

**Ce que les robots ne savent pas faire**

- **Ils servent dès qu'ils peuvent.** Aucun robot ne garde un ticket lent pour un voyageur patient, ni ne fait attendre un patient pour garder sa Diligence. Un vrai joueur le ferait : les voyages longs sont sans doute un peu sous-estimés avec les délais longs.
- **Ils n'économisent pas.** `Boutique.AutoShop` achète tout ce qui est payable le vendredi. Les lundis sont donc presque toujours vides. Un joueur qui met de côté pour un objet du lundi verrait autre chose. Ils achètent aussi le dernier vendredi, alors que seul le ramoneur y sert encore.
- **Ils ne jouent pas les cartes spéciales** (Télégraphe, Express, Billet de groupe, Raccourci, Réquisition, Charbon rationné) **ni les objets « une fois par jour »** (Carnet de groupe, Chronomètre, Indicateur, Pièce porte-bonheur). Ils les achètent pourtant (chaque carte spéciale dans un tiers des parties environ) : cet argent est perdu, et leur effet n'est pas mesuré.
- **Deux tickets à la suite au plus**, posés le même jour. Ils ne déposent jamais un voyageur dans une ville d'étape pour le reprendre un autre jour, et ne font pas Londres par Gand et Ostende (3 tickets).
- **Le billet du soir** suit une règle fixe (le plus rapide, ou le plus gros, ou le plus gros sans fumée). Aucun robot ne prend exprès un Messager ou un Voilier pour les voyages lents.
- **Le Casanier et le Voyageur** ne regardent pas la fumée. Ils prennent le Train parce qu'il coûte 2 F et qu'il est gros : ils finissent en Essor.
- **Le refus « Suie »** du Soigneux tombe souvent à la fin d'une attente : une partie de ses « refus choisis » seraient des « refus subis » pour un autre robot.
- **Le refus du Voyageur** (« ville proche quand la main est pleine ») est mon interprétation : il refuse Anvers et Gand quand tous les tickets de sa main sont déjà posés.
- **L'ennui ne se mesure pas** avec des robots. Les « jours sans départ » et les « jours où le guichet déborde » ne sont que des indices.

**Les règles qui manquent dans le code** (elles n'ont pas été simulées à côté, sauf mention)

1. **Le jour d'apparition d'un cas** : le champ `jour` n'est pas lu quand le tirage est actif. Les demandes d'essai utilisent `jourImpose`, qui existe.
2. **« Vient en semaine 1 ou 2 »** : il n'y a que `semaine` (une seule semaine, et le cas vient alors forcément). Le profil D donne donc une semaine à chaque patient.
3. **Le billet à « 1 F par jour de voyage et par place »** : n'existe pas. Pas simulé.
4. **L'étranger compté par places** : n'existe pas, le jeu compte des cas. Refait après coup sur les parties jouées, et signalé comme tel partout.
5. **Poser la question de l'étranger avant celle de la Suie** : n'existe pas. Pas simulé.
6. **La taille de la main** n'est pas un réglage du JSON : c'est une valeur du code (`ReglageMain.Taille`). Le champ JSON `main` (5) n'est pas lu.
7. **Les achats du premier lundi** n'existent plus : la ligne Gand–Ostende par mer (`lundiAchat` 1) n'est jamais proposée.
8. **Le calendrier** a 28 dates (jusqu'au dimanche 29 mars). Un délai qui tombe plus tard s'affiche « jour 29 ».
9. **Arriver un dimanche** : la règle existe (voir la question 1). Rien ne manque dans les règles.

**Les écarts trop petits pour compter** (moins de 2 points sur 300 parties par robot)

- Entre les profils B, C, D et E : la part à l'heure (72 à 74 %), les voyages de 4 à 6 jours entre B, C et D (2 à 4 %).
- La Diligence à 4 places, le Voilier à 2 F (sauf ses poses), les trois lignes du lundi, le ramoneur à 10 ou 20 F.
- Avancer Paris et Londres en semaine 1, sauf la part à l'heure (+ 3 points).
- Dans tous les tableaux, « 0 % » peut vouloir dire « moins de 0,5 % », pas « jamais ». Quand c'est vraiment jamais, c'est écrit « jamais ».

## 14. Les fichiers et les commandes

Le code (commenté en français) :

- `Outils/simulateur/GrandTest.cs` : les 5 robots (`Agent`), les mesures (`Partie`, `Mesures`), les tableaux, les CSV, la cascade.
- `Outils/simulateur/GrandTestJeux.cs` : les variantes (profils de délais, demandes d'essai, argent, distances, tickets, deck, lignes), les jeux par bloc, les 3 réglages complets, l'état des lieux.
- `Outils/simulateur/Experiments.cs` et `build.sh` : une ligne chacun, pour brancher les jeux `gt-…`.

Compiler, depuis le dossier du projet Unity : `sh Outils/simulateur/build.sh`

Lancer un jeu : `Outils/simulateur/sim.exe Assets/BureauCarbone/Resources/bureau-carbone-v0.json <jeu>`

| Jeu | Bloc | Durée environ |
|---|---|---|
| `gt-etat` | 0 · l'état des lieux | 1 s |
| `gt-verif` | vérifie que les parties jouées plusieurs à la fois donnent les mêmes résultats que jouées une par une | 2 min |
| `gt-ref` | 3 · la référence | 15 s |
| `gt-delais` | 4 · les 5 profils de délais | 1 min 15 |
| `gt-essais` | 5 · les demandes d'essai | 45 s |
| `gt-rythme` | 6 · le rythme | 1 min 30 |
| `gt-argent` | 7 · l'argent | 2 min |
| `gt-carte`, `gt-tickets`, `gt-lignes` | 8 · distances et deck, tickets, lignes du lundi | 1 min 15 chacun |
| `gt-cascade` | 9 · la cascade (référence et profil C) | 30 s |
| `gt-reglages` | 10 · les 3 réglages complets, avec leur cascade | 30 s |

Pour un essai rapide : `GT_N=30` avant la commande (30 parties au lieu de 300).

Chaque jeu écrit dans `Outils/simulateur/resultats/` :

- `<jeu>.txt` : les tableaux lisibles (ceux de ce rapport en sont recopiés) ;
- `<jeu>-resume.csv` : une ligne par réglage et par robot (et une ligne « Tous »), toutes les mesures, jour par jour compris ;
- `<jeu>-cas.csv` : une ligne par réglage, robot et cas (D01 à D29, E1 à E8) ;
- `<jeu>-parties.csv` : une ligne par partie (monde, Suie, étranger par cas et par places, argent) ;
- `<jeu>-achats.csv` : la part des parties où chaque achat est fait ;
- `<jeu>-cascade.csv` (pour `gt-cascade` et `gt-reglages`) : les mondes pour chaque couple de seuils, par cas et par places.

Les CSV sont en UTF-8, séparés par des virgules, avec le point pour les décimales.

**Le jeu n'a pas changé** : rien n'est modifié sous `Assets/`. Les tests de règles lancés hors d'Unity donnent 88 réussis et 6 échecs ; ces 6 sont ceux qui ne tournent que dans Unity (les mêmes qu'avant ce travail).
