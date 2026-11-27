# Le bureau carbone — finitions avant la fin de la jam (ce qui est codé)

*Répond à `prompt-dev-finitions-jam.md` (v2) du 27 novembre. Branche `proto-1840`. Un commit par bloc, rien n'est poussé. Les règles ne changent pas. Ce qui est marqué « à valider » est un choix fait en codant, à confirmer par Sophie.*

## 0. Les réglages de 1840

- **Gardés** : `comptoirEntier: true`, `main: 5`, le canal `bru-anv-s`.
- **Coupés** : `cartesGardees: 0` et `trajetsRestent: false`.
  - Le trombone n'apparaît plus.
  - Le code reste en place : il suffit de remettre 1 et `true` pour les rallumer.
  - Les deux tests de ces règles les rallument eux-mêmes, pour continuer à les vérifier.

## Bloc 1 — Jouer en partant du voyageur choisi

- [x] **Les tickets parlent du voyageur choisi.** Sur la droite de chaque ticket, un petit papier écrit à la main :
  - s'il peut l'emmener : « arrive mardi soir », puis « à l'heure » ou « en retard » (en rouge), et « +1 place » s'il reste de la place ;
  - sinon, le ticket pâlit et dit pourquoi : « pas d'eau vers Paris », « 1 place : il en faut 2 », « trop lent : 2 tronçons », « pas assez d'argent : 4 F ».
- [x] **Un clic sur un ticket possible le pose** sur le plus court chemin jusqu'à sa ville, et le voyageur monte. Le ticket part de Bruxelles, ou du bout d'un trajet déjà posé s'il y a de la place sur tout le chemin. S'il y a deux départs possibles, le jeu prend celui qui arrive le plus tôt.
- [x] **Au survol d'un ticket possible** : le trajet se dessine en aperçu sur la carte (le reste pâlit), et le jour d'arrivée se marque au crayon sur le calendrier. Si c'est le jour de la date limite, la marque au crayon se met à l'intérieur du rond rouge.
- [x] **Un trajet posé où le voyageur choisi peut monter** : son véhicule s'encadre de vert, et un clic dessus le fait monter.
- [x] **Au survol d'un trajet posé** : les bordereaux qui peuvent y monter se soulèvent. Ils restent soulevés 1,6 s après qu'on quitte le trajet, le temps d'aller cliquer l'un d'eux. Un clic le fait monter.

**À valider :**

- **La pose libre.** Un clic sur un ticket possible le pose tout de suite. La pose « deux clics » (soulever, puis viser un tronçon) ne marche donc plus que pour un ticket qui ne peut pas emmener le voyageur choisi. Le glisser marche toujours pour tous les tickets.
- **Le cadre vert du véhicule.** Le vert est aussi la couleur de la route. Le prompt demandait du vert.

## Bloc 2 — Prévisualiser les conséquences

- [x] **Au survol d'un médaillon** : « arrive mardi soir · à l'heure ». Si le trajet ne va pas jusqu'à sa ville : « arrive mardi soir à Lille · pas à Paris ».
- [x] **Au survol d'un véhicule** : son arrivée au terminus, et « tous à l'heure » ou « 1 en retard ».
- [x] **« Revenez demain »** au survol : « revient mardi 10 · bonus −1 F ». S'il y a lieu, s'ajoute « risque d'être en retard » ou « il sera en retard ».
- [x] **« Oust »** au survol : « billet perdu : 4 F · bonus 7 F ».
- [x] **Mises en garde**, sans rien interdire, à deux moments :
  - **quand on tient un ticket** : l'étiquette de la ville visée dit aussi « à l'heure », « en retard » ou « ne va pas à Paris » pour le voyageur choisi ;
  - **après une montée** dans un trajet qui ne va pas jusqu'à sa ville, ou qui arrivera trop tard : une étiquette à côté de la ville où il descend. Elle s'efface après 2,5 s.

## Bloc 3 — L'argent qu'on va gagner

- [x] **Le bénéfice prévu** s'écrit petit sous chaque véhicule qui a des voyageurs : billets + bonus (si à l'heure) − frais.
  - Il suit exactement les règles de la caisse. Un test le vérifie.
  - Un trajet sans voyageur n'a rien d'écrit : il ne part pas et ne coûte rien.
- [x] **Au survol du véhicule**, une deuxième ligne donne le détail : « billets 6 F + bonus 7 F − frais 2 F = +11 F ».
- [x] **Recalcul immédiat** quand quelqu'un monte ou descend.
- [x] **La caisse.** À la place du « −2 », trois lignes au crayon :
  - « trajets : +9 F » : le bénéfice prévu des trajets préparés ;
  - « en route : +12 F » : les bonus encore à venir des voyageurs partis ;
  - « reste 2 F » : il sert toujours au contrôle d'achat.

**À valider :**

- **Les mots de la caisse.** Le prompt proposait « attendu ce soir ». J'ai écrit « trajets », parce que le bonus arrive à l'arrivée du voyageur, pas forcément ce soir.
- **La place libérée pour ces lignes.** Le comptoir commence 72 px plus à droite. La bulle du guichet (1960, 2020) est décalée de 42 px.

## Bloc 4 — Les retours immédiats

- [x] **« Complet ! »** Quand un véhicule se remplit, un anneau doré s'allume sur chaque médaillon, l'un après l'autre, puis « Complet ! » s'écrit à la main. Pas de bonus d'argent.
- [x] **« +4 F »** monte en vert au-dessus du bénéfice quand un passager monte dans un trajet déjà posé.
- [x] **Action impossible** : le ticket tremble et revient, et la raison s'écrit sur un petit papier près de la souris.
  - Cela vaut pour toutes les raisons que le jeu donnait déjà en message.
  - Ces messages ne s'affichaient plus depuis le 24 nov. : on ne savait donc pas pourquoi une pose échouait.
- [x] **La Suie** : la tache qui vole devient à mi-chemin une petite carte Suie grise. Elle part dans la défausse, dont le compteur monte à son arrivée.
- [x] **Les cartes glissent** :
  - de la pioche (le compteur en haut de la main) à la main ;
  - de la main à la défausse le soir ;
  - du billet du soir à la défausse (c'est là qu'il va d'après les règles).

**À valider :**

- **« Complet ! » seulement à partir de 2 places.** Un cavalier est toujours plein avec un seul voyageur : l'annoncer à chaque fois faisait trop.

## Bloc 5 — La nuit

- [x] **Le nouvel ordre** :
  1. les départs, avec la Suie ;
  2. les véhicules qui avancent ;
  3. les arrivées ;
  4. les pièces vers la caisse ;
  5. la croix au crayon ;
  6. le bilan de la nuit ;
  7. le comptoir du soir (1960, 2020) ;
  8. le billet du soir.
- [x] **Un tampon** à côté de la ville d'arrivée : « À l'heure » en vert, « En retard » ou « Mauvaise ville » en rouge. Quand on clique « Oust », le bordereau reçoit « Voyage non réalisé ».
- [x] **Les pièces** volent jusqu'à la caisse, et le chiffre monte :
  - celles des départs (billets − frais) partent des véhicules ;
  - celles des arrivées (bonus) partent des villes.
- [x] **La croix au crayon** se trace sur le jour qui se termine.
- [x] **Le bilan de la nuit**, en grand, dans le style du registre. Il donne : arrivées (à l'heure, en retard), départs, billets, bonus, frais, encore en route (et les bonus à venir), les voyages non réalisés (les refusés du soir, par leur nom), et le total. Un clic le ferme ; il se ferme seul après 5 s.
- [x] **Passer** : un clic passe l'étape en cours. Le bouton « Passer la nuit » (en bas à droite de la carte) passe tout jusqu'au billet du soir.

**À valider :**

- **Le comptoir du soir passe après le bilan.** Avant, il venait avant que les véhicules avancent.
- **Les refusés du soir n'ont pas de tampon sur la carte** : leur bordereau n'est plus à l'écran. Ils sont écrits en rouge dans le bilan, sous « Voyage non réalisé ».

## Bloc 6 — L'atelier

- [x] **Avant / après d'une amélioration.** Sous chaque choix, l'ancien chiffre est barré au crayon rouge et le nouveau est écrit à côté (« vitesse 1 → vitesse 2 »). Une fois l'amélioration choisie, le ticket tressaute et le nouveau chiffre s'entoure en doré.

## Les réglages

Ils sont tous dans `Scripts/UI/Reglages.cs`, marqués `// RÉGLAGE` :

| Réglage | Valeur |
|---|---|
| Taille de l'écriture sur les tickets | 24 |
| Opacité d'un ticket impossible | 0,55 |
| Bordereau soulevé | 16 px, pendant 1,6 s après avoir quitté le trajet |
| Cadre vert du véhicule | 3 px, #4E8A3A |
| Mise en garde | 2,5 s |
| Tremblement | 0,4 s, 10 px |
| « Complet ! » | une place toutes les 0,12 s, reste 1 s, à partir de 2 places |
| « +4 F » | 0,9 s, monte de 30 px |
| Cartes qui glissent | 0,4 s, 0,07 s d'écart |
| Tampon | reste 1,4 s |
| Pièces | 0,45 s, 0,12 s d'écart |
| Croix | 0,4 s |
| Bilan de la nuit | 5 s, écriture taille 28 |

## Ce qui reste

- **Rien n'a été joué à la main.** Je n'ai vérifié que par les tests et par des captures d'écran prises pendant les tests :
  - le bloc 1 et la caisse au crayon (1840, 1960, 2020) ;
  - le bilan de la nuit ;
  - l'atelier avant / après.

  Les survols et les animations (pièces, tampons, « Complet ! », cartes qui glissent) n'ont pas pu être vus en mouvement : c'est à vérifier au prochain test.
- **Retiré par le prompt v2** : les prolongements en pointillé, le clic droit pour retirer un véhicule, les trois états du médaillon, le bilan au survol de la tasse, les points d'accroche des sons, l'animation du retrait d'une carte, la transformation des tickets entre époques.

## Tests

- **Tests de règles : 81/81.** Deux sont nouveaux :
  - `ClickTicketForChosenTraveler` (bloc 1) ;
  - `ProfitShownIsWhatTheCashGets` (bloc 3).
- **Tests d'interface : 5/5.** Le test à la souris a été mis à jour :
  - un clic sur le cavalier le pose jusqu'à la ville de Marie, et elle monte ;
  - le voilier, qui ne peut pas l'emmener, se pose toujours en deux clics vers Anvers.
- **Nouvelles captures** dans les tests d'interface (avec `BC_SHOTS`) :
  - les tickets écrits pour Marie ;
  - le bilan de la nuit ;
  - l'atelier avant et après une amélioration.
