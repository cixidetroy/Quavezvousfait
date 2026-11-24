# Le bureau carbone — ce qui a été codé les 23 et 24 novembre

*Écrit le 25 novembre 2026, à la fin de la session de développement avec Claude Code. Branche `proto-1840`, rien n'est poussé sur GitHub. Dernier commit de code : `22d3899`.*

Ce document dit ce qui est dans le jeu Unity aujourd'hui, les choix faits en codant (à confirmer), et ce qui reste à faire. Les décisions de design restent dans les documents de Sophie (`ecran-de-jeu.md`, `poser-un-ticket.md`, récap du 24 nov.).

## Les commits

| Commit | Contenu |
|---|---|
| `4a6289b` | Deck de 1840 (23 nov.), atelier du jeudi, montée automatique, bulle courte |
| `9233fde` | Écran d'accueil de Melissa, billet du soir (maquette D) |
| `fa512ab` | Guichet du 23 nov. : lettre, bordereau, ville en bleu, calendrier |
| `e81e9d3` | La nuit et le registre, pose sur les villes, trajets libres, carte sans texte |
| `76d2d69` | Correctif : la séquence de montée plantait dans l'éditeur |
| `22d3899` | Un ticket sur plusieurs tronçons, viser une ville ou un tronçon, style à la plume |

## Ce qui est dans le jeu

### L'accueil
- L'écran d'accueil de Melissa (« le bureau vu d'en haut ») s'affiche au lancement. « Ouvrir le guichet » lance 1840 avec le deck « Le bureau ».
- Le tampon « CRÉDITS » ouvre un panneau vide. Son texte s'écrit dans le champ `credits` du fichier `bureau-carbone-v0.json`.
- F5 ouvre l'écran de choix d'époque et de deck (pour le développement).

### Le deck de 1840
- Un seul deck de départ, « Le bureau » : 2 cavaliers, 2 messagers, 2 voiliers, une rare et une action tirées au hasard.
- Les transports ont les chiffres et les raretés du document du 23 nov. Main de 4 cartes.
- **Le billet du soir** (maquette D) : chaque soir de jour ouvert, après la nuit, un billet parmi 3 (2 rares, 1 commune), ou passer. Billets en éventail, tampon doré ou argenté, bouton du deck en bas à gauche. Rien le soir du jour 9, pas de carte d'action.
- **Le jeudi** garde l'ancien atelier (épurer ou améliorer, puis une carte parmi 3) : la liste des événements du jeudi n'est pas encore arrivée.

### Le guichet
- **La lettre** s'ouvre seule la première fois qu'un voyageur arrive, près du comptoir, sous un voile sépia. Restent éclairés : la première personne, son bordereau, les pancartes, la date limite. Un clic sur la croix ou sur le voile la replie en enveloppe sur le bordereau ; l'enveloppe la rouvre.
- **Le bordereau** remplace la bulle : Pour (bleu), Avant, Places, prix au tampon rond rouge.
- **Les pancartes** « Attendez un peu » et « Revenez demain » remplacent la flèche et le X. Le bouton Refuser est retiré.
- **Le calendrier** remplace « Jour 1 sur 9 » : jours passés barrés au crayon gris, aujourd'hui entouré en noir, date limite entourée au stylo rouge.
- **La ville du voyageur** est entourée en bleu sur la carte, une fois la lettre fermée.
- La personne du guichet **monte toute seule** quand on pose un trajet qui passe par sa ville et qui a de la place.

### Poser un ticket
- **Un ticket va jusqu'à « vitesse » tronçons de son type.** Les jours : longueur totale ÷ vitesse, arrondie au-dessus. Le prix et la Suie se comptent une fois par ticket.
- **Pose libre** : on peut poser un ticket sur n'importe quel tronçon, dans l'ordre qu'on veut. Les morceaux qui se touchent se raccordent. Un trajet sans passager le soir est annulé, sans rien payer.
- **Trois façons de poser** : clic sur le ticket puis clic sur une ville (le plus court chemin), clic sur un tronçon (le chemin jusqu'à son bout le plus proche, plus lui), ou glisser une petite vignette depuis la main.
- **L'aimant** : 40 px autour d'une ville, 25 px d'un tronçon (réglage `aimantVille` dans le JSON pour les villes).
- **Le style** : couleur du type de ticket (vert, rouge, bleu), ronds à la plume qui se dessinent, lavis et pointillés qui avancent sur la cible, une seule étiquette en papier crème, rien au repos. Ticket soulevé penché avec une ombre, les autres pâlissent. Un ticket posé quitte la main.
- Plus aucun bandeau de consigne ni de message sur la carte.

### Les trajets sur la carte
- Trajets posés en pointillés à l'encre ; deux trajets sur le même tronçon passent côte à côte.
- Chaque trajet a un petit véhicule (le dessin de son ticket) et les médaillons de ses passagers. Au survol : le trajet s'éclaire, la destination prend le cercle bleu, le reste de la carte pâlit.
- **Faire descendre un passager** : glisser son médaillon jusqu'au comptoir ou au banc. Un simple clic ne fait rien.
- **Retirer un ticket** : glisser le véhicule du trajet jusqu'à la main (le dernier ticket revient).
- Un voyageur qui attend sa correspondance : son médaillon à la ville, avec une valise et un anneau bleu qui pulse.
- Quand la personne du guichet monte : « tac » d'encre, bordereau coché puis plié, médaillon qui vole jusqu'au véhicule (un clic passe la séquence).
- Près de la caisse : les frais du soir au crayon (« −2 ») et la Suie en tache avec son nombre.

### La nuit et le registre
- Après « Finir la journée », pas de fenêtre : les villes d'arrivée brillent en doré, un petit papier vole jusqu'au registre, les véhicules avancent, puis le billet du soir, puis le matin (avec un léger fondu).
- **Le registre** (à côté de la tasse) : fermé, un livre de toile noire ; ouvert, deux pages sur le voile, colonnes Demande · Réponse · Argent, date au centre quand le jour change, reports de page en page, « Total au … », coins pour tourner les pages, onglet « Refermer ». Il s'ouvre seul à la première arrivée.

## Choix faits en codant (à confirmer)

- La lettre ne s'ouvre seule qu'une fois par voyageur.
- Le champ `metier` des dossiers est vide : la lettre n'affiche que le nom.
- Le voile sépia est réglé à 78 % (et non 58 %) pour rendre la même teinte que la maquette dans Unity.
- Les deux personnes suivantes de la file sont décalées à droite pour laisser la place aux pancartes.
- Les frais d'un trajet sont partagés entre ses passagers selon leurs places (pour le registre).
- Les refusés et les jamais servis ne vont pas dans le registre.
- Retirer un ticket : glisser le véhicule vers la main (le document ne disait pas quel geste remplace le « × »).
- Les places libres restent de petits ronds vides à côté du véhicule ; un clic fait monter la personne du guichet.
- Les tronçons du bon type qui ne mènent nulle part restent à demi visibles (pose libre).
- Le jour dans l'étiquette « arrive … » suit la règle longueur ÷ vitesse.

## En attente

- `recap-dev-23-nov.md` : la liste des événements du jeudi (le jeudi garde l'ancien atelier en attendant).
- Relire l'histoire d'un voyageur déjà parti : à décider.
- La défausse affichée deux fois (compteur et pile) : à trancher.
- Dessins de Melissa : lettre, enveloppe, bordereau, tampons, calendrier, registre, pancartes, médaillons, valise, petits véhicules, pièce, tache de suie, ronds à la plume.

## Tests

- 55 tests de règles et 4 tests d'interface (la souris simulée, l'accueil, les trois époques jouées par un robot), tous verts au dernier commit.
- Une erreur de Unity sur le pipeline de rendu (URP) apparaît parfois pendant les tests d'interface. Elle ne vient pas du jeu.
