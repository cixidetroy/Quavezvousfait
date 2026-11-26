# Le bureau carbone — refonte du gameplay 1840, essai 1 (ce qui est codé)

*Répond à « refonte du gameplay 1840, essai 1 (pour le dev) » du 26 novembre. Branche `proto-1840`. Seules les pistes A, B et D sont codées, et seulement pour 1840 : 1960 et 2020 ne changent pas. Les autres règles (transports, prix, délais, Suie) sont inchangées.*

## Comment c'est réglé

Quatre réglages dans le JSON, sur l'époque 1840 (`Resources/bureau-carbone-v0.json`) :

| Réglage | Valeur | Effet |
|---|---|---|
| `comptoirEntier` | `true` | Piste A : toute la journée au comptoir |
| `main` | `5` | Piste D : 5 cartes en main (0 = la règle commune, 4) |
| `cartesGardees` | `1` | Piste D : 1 carte gardée pour le lendemain |
| `trajetsRestent` | `true` | Piste D : un trajet vide reste sur la carte |

Le canal (piste B) est un tronçon de plus dans la carte de 1840 : `bru-anv-s`. Pour revenir à l'ancienne règle, il suffit de remettre un réglage à 0 ou `false`, ou d'enlever le tronçon.

## A. Toute la journée au comptoir

- Le matin, les voyageurs du jour entrent l'un après l'autre. La lettre du premier s'ouvre. Quand on la referme, son bordereau reste sur le comptoir et la lettre du suivant s'ouvre, jusqu'au dernier.
- Les bordereaux sont posés côte à côte, un peu penchés, avec le portrait de chaque voyageur au-dessus. Chaque bordereau porte la ville (en bleu), la date limite (en rouge), les places s'il y en a plusieurs, le tampon du prix et l'enveloppe qui rouvre la lettre.
- **Choisir un voyageur** : un clic sur son bordereau ou son portrait. Son bordereau se redresse, monte un peu et prend un liseré bleu. Sa ville prend le cercle bleu sur la carte, et sa date est entourée en rouge sur le calendrier. Il y a toujours un voyageur choisi : au début, le premier arrivé.
- **Au survol** d'un bordereau, sans clic : sa ville et sa date s'affichent de la même façon, pour comparer.
- **Faire monter** : comme avant. Le voyageur choisi monte tout seul quand on pose un ticket qui passe par sa ville. On peut aussi cliquer une place libre, ou glisser son bordereau sur un trajet. Plusieurs voyageurs peuvent prendre le même trajet.
- **Deux pancartes au bout du comptoir**, pour le voyageur choisi (demandé par Sophie le 26 nov.) :
  - **« Oust »** le renvoie : il est refusé (billet 0, bonus 0) et s'en va tout de suite ;
  - **« Revenez demain »** l'envoie sur le banc.
- **Le tirage** : 3 ou 4 nouveaux dossiers par jour ouvert (`tirage.min` passé de 2 à 3, réponse de Sophie). Avec 29 dossiers, il en manque parfois le jour 9, quand des dossiers conditionnels n'ont pas pu venir. Sur 300 parties, cela arrive dans 22 parties : 18 n'ont que 2 dossiers le jour 9, et 4 n'en ont qu'1. Les jours 1 à 8 ont toujours 3 ou 4 dossiers.
- **« Attendez un peu »** est retiré.
- **Le soir** : ceux qui ne peuvent plus arriver à l'heure partent, refusés, comme à la fin du jour 9. « Ne plus pouvoir arriver à l'heure » veut dire que leur date limite tombe avant le prochain jour ouvert. Les autres restent pour le lendemain. Ceux qui sont sur le banc restent aussi, même en retard.

Le comptoir tient 4 bordereaux sans qu'ils se chevauchent. À partir de 5, ils se chevauchent un peu, et celui qu'on survole passe devant.

## B. Le canal de Bruxelles

- Un tronçon d'eau Bruxelles – Anvers, de longueur 2 (comme la route). Il est tracé en pointillés bleus, un peu à l'ouest de la route.
- Le voilier part maintenant de Bruxelles vers Anvers, et on peut faire Bruxelles → Anvers → Londres en n'utilisant que l'eau.
- Le bateau à vapeur peut aussi l'emprunter, puisque c'est un tronçon d'eau.

## D. Plus de contrôle sur la main

1. **5 cartes** : chaque matin, on pioche jusqu'à avoir 5 cartes en main. La carte gardée compte dans les 5.
2. **Le trombone** : un trombone pâle est accroché en haut de chaque ticket et de chaque action en main. Un clic l'accroche et la carte restera en main ce soir. Un autre clic le retire. Si on accroche un deuxième trombone, il remplace le premier. Le trombone se met pendant la journée, avant « Finir la journée », parce que la main part à la défausse dès que la journée finit.
3. **Le trajet laissé** : un trajet sans passager n'est plus annulé le soir. Il reste sur la carte sans rien payer et partira le soir où quelqu'un y monte. Son ticket reste sur la carte et ne revient pas dans la main. On peut toujours le retirer en glissant le véhicule vers la main. Le soir du dernier jour, les trajets vides sont annulés. À l'atelier, on ne peut pas épurer un ticket posé sur un trajet qui attend.

## Le robot avant et après

Le robot a joué 1840 sur 60 parties pour chaque réglage (test `RobotCompares1840BeforeAndAfter`). Il est meilleur que l'ancien robot de `notes-design.md` : il sait poser un ticket sur plusieurs tronçons et utiliser le trombone. Avec les règles d'avant, il sert donc déjà 44 % des voyageurs à l'heure, au lieu d'environ un tiers.

| Règles | À l'heure | Servis (à l'heure ou en retard) | Argent à la fin | Suie à la fin |
|---|---|---|---|---|
| Avant | 44 % | 65 % | 167 F | 2,5 |
| A seul | 49 % | 67 % | 165 F | 2,2 |
| B seul | 48 % | 75 % | 191 F | 4,4 |
| D seul | 51 % | 69 % | 162 F | 3,6 |
| **A + B + D** | **61 %** | **76 %** | **195 F** | **4,3** |

À savoir pour lire ce tableau :

- **A + B + D rend le jeu nettement plus facile** : +17 points de voyageurs à l'heure et +28 F. C'est ce que le document demandait de surveiller.
- **Le robot ne mesure pas le vrai effet de A.** Il voyait déjà tous les voyageurs du jour, car dans le moteur ils étaient tous dans la salle. Sa différence vient seulement de la règle du soir.
- **B fait monter la Suie** (2,5 → 4,4) : le bateau à vapeur, qui fume, part maintenant de Bruxelles.

## À décider par Sophie

- **Le tirage** : fait, 3 ou 4 par jour (voir plus haut pour le jour 9). Avec ce tirage, le robot sert 58 % des voyageurs à l'heure avec A + B + D, contre 43 % avec les règles d'avant.
- **La carte gardée** : à revoir le 27 nov.
- **Le canal** : selon le monde, à revoir après 1840.
- **Le banc** : les voyageurs non servis restent gratuitement d'un jour à l'autre, alors que le banc coûte 1 F de bonus par nuit. Le banc ne sert donc plus qu'à garder quelqu'un qui ne peut plus être à l'heure, pour encaisser son billet en retard. Est-ce voulu ?
- **Les questions du document** : retirer « Attendez un peu » (fait), les voyageurs non servis qui restent (fait), et les valeurs 5 / 1 / trajet laissé (faites). Elles restent toutes à confirmer.

## Tests

- Tests de règles : 79/79.
- Tests d'interface : 5/5.

Nouveaux tests de règles :

- `HandOfFiveAndOneKeptCard`
- `EmptyRouteStaysUntilSomeoneBoards`
- `WholeDayAtTheCounter`
- `CanalFromBrusselsToAntwerp`
- `RobotCompares1840BeforeAndAfter`

Tests mis à jour pour les nouvelles règles :

- le voilier va maintenant de Bruxelles à Anvers ;
- la carte de 1840 a 19 tronçons ;
- les refus du dernier jour sont comptés à part ;
- le test à la souris lit toutes les lettres, puis glisse le bordereau de Marie.
