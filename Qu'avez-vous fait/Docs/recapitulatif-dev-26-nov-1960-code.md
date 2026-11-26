# Le bureau carbone — ce qui a été codé le 26 novembre : 1960 et le nouveau calendrier

*Écrit le 26 novembre 2026, à la fin de la session de développement avec Claude Code. Branche `proto-1840`. Il répond à `recapitulatif-dev-26-nov-1960.md` (le récap de Sophie), qui reste la référence de design.*

Ce document dit ce qui est dans le jeu Unity aujourd'hui, les choix faits en codant (à confirmer), et ce qui reste à faire.

## Ce qui est dans le jeu

### Le calendrier (1840 et 1960)
- **Lundi** : les lignes du lundi s'ouvrent. **Mardi, mercredi, jeudi** : guichet. **Vendredi** : l'atelier du deck (l'ancien jeudi). **Week-end** fermé.
- Le jeu commence le mardi : 1840 du 3 au 5, du 10 au 12 et du 17 au 19 mars ; 1960 du 8 au 10, du 15 au 17 et du 22 au 24 mars.
- Le lundi, le vendredi et le week-end, les délais, le banc et les véhicules avancent, comme avant pendant la pause.
- Le soir d'un jour de guichet, un billet parmi 3 (en 1960 aussi, parmi les cartes du monde). Les boutons du soir disent « Vers vendredi », « Pause · mardi ».

### Les lignes du lundi
- Une ligne du lundi **n'existe pas** avant son lundi : rien sur la carte, impossible d'y poser un ticket.
- Le lundi, elle s'ouvre, gratuite, pour toute la suite. Le matin suivant, l'annonce de la date le dit : « Mardi 8 mars 1960 · nouvelle ligne Bruxelles–Namur (rail) ».
- Les lignes ouvertes (et celle de Liège achetée en 1840) passent à l'époque suivante.

### 1960 : les trois mondes
- **Essor** (fin de 1840 : Pollution), **Ouverture** (Étranger), **Enracinement** (sinon), avec leurs 5 cartes chacun parmi les 8 transports de 1960.
- **La carte** : les 9 villes et les 18 tronçons de 1840 (la ligne de Liège est ouverte), plus le tram d'Enracinement (Bruxelles–Anvers, Bruxelles–Gand, Anvers–Gand, Namur–Liège) et les lignes du lundi de chaque monde. Un tronçon qu'aucune carte du monde ne peut prendre n'est pas dessiné. Le fond est la carte de Melissa, aux couleurs de 1960.
- **Deux terrains nouveaux** : le tram (trait ocre avec un filet blanc) et l'air (tirets violets).
- **Les 29 dossiers de chaque monde**, avec les chiffres du JSON de Sophie (ville, places, délai, billet, bonus, signature 2020) et les textes du GDD v4 (guichet, 5 issues). La phrase « variante de monde » s'affiche dans la lettre, sous la demande.
- **Le tirage** : 2 ou 3 nouveaux dossiers par jour de guichet. A1, B1 ou C1 vient toujours le premier mardi. 05 Verbruggen ne vient pas avant la semaine 2 en Ouverture ; 11 Wouters pas avant la semaine 3 en Enracinement.
- **Les tickets dessinés** : autocar, vélo et voiture (dossier « tickets 1960 » de Melissa). Les autres ont un ticket provisoire.

### Le passage de 1840 à 1960
- À la fin de 1840, un bouton **« Passer à 1960 · Essor »** (ou Ouverture, ou Enracinement, selon la cascade) lance 1960.
- **Le deck se transforme** carte par carte selon le tableau du récap (en Ouverture, une diligence devient un train de nuit, etc.). Les améliorations restent sur la carte transformée ; les Suies, les actions passent telles quelles.
- **L'argent ne passe pas** : 1960 commence avec la caisse de départ habituelle.
- F8 fait le même passage, depuis n'importe quel moment de 1840. F5 permet aussi de commencer directement en 1960 en choisissant le monde (le deck « Le bureau » de 1840, transformé).

### Le passage vers 2020 (compteurs internes)
- Pour chaque futur du monde : 2 points par dossier-signature arrivé à temps, plus 1 point par semaine où son signal est vérifié (2 au plus).
- Égalité : le futur du dernier dossier-signature arrivé à temps, puis celui du dernier signal, sinon l'inertie (Accélérer, Commercer, Se suffire).
- Rien n'est affiché pendant la partie. À la fin de 1960 : « Vers 2020 : « Accélérer » », puis une phrase factuelle, par exemple « Vous avez mené à temps André Delcourt et Émile Halleux, et vous avez fait partir des trajets rapides qui fument (2 semaines). »
- Le bilan de test (bouton « Bilan pour 2020 ») montre les quatre scores, l'égalité éventuelle, le corridor, les lignes ouvertes et le deck. Il est aussi enregistré en JSON.

### Le corridor de Liège (22 à 24)
- Une seule résolution à la fin de 1960 : **Accord aménagé** si Dumont et Morel sont arrivés à temps, sinon **Tracé imposé** si Halleux est arrivé à temps, sinon **Sursis**. Sa phrase s'affiche sur l'écran de fin.

## Choix faits en codant (à confirmer)

- **Les lignes du lundi de 1840** : le récap n'en donne pas. Pour l'instant, le lundi de 1840 n'ouvre rien (la ligne de Liège reste à acheter le vendredi).
- **L'argent ne passe pas de 1840 à 1960.**
- **2 ou 3 dossiers par jour en 1960** (« 2 à 3 proposés » dans le GDD), contre 2 à 4 en 1840.
- **Rareté des cartes de 1960** : celle proposée (communes : vélo, voiture, autocar, tram ; rares : les autres).
- **Les améliorations du vendredi pour les cartes de 1960** (deux par carte, inventées) : autocar vitesse ou fumée ; voiture places ou fumée ; vélo vitesse ou places ; car-ferry fumée ou vitesse ; train électrique places ou coût ; train de nuit vitesse ou coût ; avion fumée ou coût ; tram vitesse ou places.
- **Le vendredi de 1960** garde l'atelier de 1840 (épurer ou améliorer, puis une carte parmi 3), en attendant ses événements.
- **Les signaux de pratique**, tels que je les ai lus :
  - « trajet rapide » : une carte de vitesse 3 ou plus sur le trajet ;
  - « deux dossiers dans un même véhicule » : un trajet qui part avec au moins deux dossiers (tous montent au départ) ;
  - « voyage international rentable » : billets + bonus de ceux qui arriveront à temps − coût des cartes, compté au départ ;
  - « atteint une ville étrangère » (Conquérir) : toute arrivée à Lille, Paris ou Londres, même en retard ;
  - « Suie retirée » (Réparer, Replanter) : par le Ramoneur ou par l'épuration du vendredi ;
  - Démanteler : épurer le vendredi une carte qui fume (l'action existe, le signal est donc actif).
- **Le corridor** : « avant décision définitive » n'est pas codé ; seule compte l'arrivée à temps des dossiers.
- **La phrase de transition** dit « vous », comme l'exemple du GDD, et cite trois noms au plus (« et 2 autres dossiers »).
- **Textes écrits pour les variantes de jeu** (le GDD n'en donnait qu'un début ou rien), à relire :
  - 04 Delcourt, Ouverture et Enracinement : la phrase de guichet complète et le banc (un contremaître, ou seul) ; en Enracinement, « Delcourt manque le salon » au lieu de « La délégation » ;
  - 05 Verbruggen, Ouverture : « Une entreprise de Lille » ;
  - 06, 10, 16, 19, 21 : la suite de la phrase de guichet reprise de la version de base ;
  - 19 Verhaegen : « loin de Londres » et « loin de Liège » dans l'issue « mauvaise ville ».
- **B1 Anouk Lievens** garde 3 jours de délai (« à confirmer » dans le GDD).
- **Les mémoires 1840 et les échos 2020** ne sont pas codés : le GDD les présente comme des notes de production.
- **2020** n'est pas refait : la fin de 1960 ne propose pas de « Passer à 2020 ». F8 mène encore à l'ancien 2020.
- **La légende** de la carte ne montre pas encore le tram ni l'air.

## En attente

- Les lignes du lundi de 1840 (lesquelles ?).
- Les événements du vendredi de 1960 (et de 1840).
- 2020 avec ses 12 futurs.
- L'équilibrage de l'argent, de la rareté, des bonus des variantes.
- Choisir la ligne du lundi parmi plusieurs (pour l'instant imposée).
- Dessins de Melissa : tickets car-ferry, train électrique, train de nuit, avion à réaction, tram vicinal ; tram et air dans la légende.

## Pour régénérer les données de 1960

Le script `Outils/1960/gen1960.ps1` refait l'époque 1960 de `bureau-carbone-v0.json` à partir de `Docs/bureau-carbone-1960-donnees.json` (les chiffres) et du GDD `.docx` (les textes). Les textes écrits pour le jeu (variantes, futurs, introductions, corridor) sont dans `Outils/1960/gen1960-textes.json`. Si les chiffres changent dans le JSON de Sophie, relancer le script suffit.

## Tests

- 64 tests de règles (dont 9 nouveaux pour 1960) et 4 tests d'interface, tous verts.
- Un robot joue 12 parties de 1840 à 2020 : les trois mondes et des futurs variés apparaissent (Cohabiter, Préserver, Se suffire, Explorer, Accélérer, Réparer, Démanteler, Exposer…).
