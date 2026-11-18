# Le bureau carbone — récapitulatif du 17 novembre

*17 novembre 2026, mis à jour le 18 novembre (décisions du 18 nov., ci-dessous). Version modifiable en ligne : [Le bureau carbone — récapitulatif du 17 novembre](https://claude.ai/artifact/9fyYwN4x7L5WVtBChMAU6u) (pas encore mise à jour avec le 18 nov.). Ce récapitulatif remplace les notes de design sur les points ci-dessous (notamment les événements, retirés).*

## Décisions du 18 novembre

- **Le deck de départ fait 8 cartes** (les packs de 6 cartes du jeu Unity sont provisoires).
- **Une carte est un véhicule réservé**, avec plusieurs places (confirmé).
- **La Suie reste** : chaque point de fumée d'un trajet parti ajoute une Suie (carte morte) au deck. Pas de jauge de pollution ni de malus d'argent pour l'instant (11 h 20).
- **Prime (carte) et Plantation sont retirées.** Le Porte-voix change d'effet (proposition ci-dessous).
- **Le banc (« Revenez demain »)** : pas de limite de places ; la prime baisse de 1 F par nuit sur le banc ; le délai continue de courir. Une personne peut y rester plusieurs nuits.
- **Les délais s'écrivent en jours de la semaine** : « au plus tard jeudi ». En 1840, la partie va du lundi 2 au samedi 7 mars 1840 (dates de la version 0 ; jours de la semaine vérifiés par calcul).
- **Les coûts sont à retravailler** après les premiers tests.
- **Le bouton Refuser est retiré** (maquette « Salle d'attente v2 » de Sophie, 18 nov.) : au guichet, « Attendez un peu » renvoie la personne dans la file, « Revenez demain » la met sur le banc. Sur ce dessin, le banc à 2 places, « avant la fin du jour 2 » et le texte de Marie sont faux : on garde les décisions ci-dessus et le texte de la version 0.

### Proto jouable 1840 (18 nov., propositions de Claude à la demande de Sophie)

Sophie a demandé d'inventer tout ce qui manquait pour jouer 1840, puis de l'envoyer au développeur. Tout est marqué comme proposition, à revoir.

- Doc pour le développeur : [Le bureau carbone — proto jouable 1840](https://claude.ai/artifact/KkzmErTiZKNPz7dDyUUC8y), avec la maquette de la salle d'attente. Lien ajouté dans le suivi.
- Cartes, rareté et 3 decks de départ : [Le bureau carbone — cartes de 1840](https://claude.ai/artifact/DQkre3mziqbAJp5gHpxBpX).
- Principales propositions : Porte-voix = le banc ne perd rien cette nuit ; comptoir tiré selon la rareté (6/3/1) ; ligne de Liège à 8 F ; prime de Paul 0 F ; textes des 11 cas sans texte. Ramoneur et Ramonage inchangés (retirent une Suie).
- Decks : La poste, Le vent, La vapeur. Robot simple (1 000 parties par deck, sans Ramonage) : environ 8 cas servis sur 14 pour chacun ; La vapeur sauve plus de familles (2,2 sur 3 contre 1,8) et finit avec plus d'argent (35 F contre 29–30), mais avec environ 4 Suie dans le deck contre moins de 1.
- Prochaine étape pour Sophie : les conséquences de 1840 sur les actes 2 et 3 (sort des familles, Suie dans le deck, deck transmis).

## Le principe

On tient une agence de voyage familiale à Bruxelles, transmise de génération en génération (1840, 1960, 2020). Chaque jour, on organise les trajets des voyageurs avec un deck de cartes de transport.

- **Les cartes** : les transports avec qui l'agence travaille. Une carte est un véhicule réservé, pas un billet (elle a plusieurs places).
- **L'argent** : la caisse de l'agence. Il paie les trajets et les cartes, et c'est aussi le score.
- **Les familles** : Vandenberghe, Martens et Delcourt reviennent d'une époque à l'autre.
- **Le ton** : on ne parle jamais de carbone. La pollution se voit (arbres qui disparaissent, fumées, carte qui s'assombrit).
- **Le style** : 1840 en noir et blanc, 1960 en ligne claire couleur, 2020 en comics.

## Le plateau et les trajets

La carte est le plateau : Bruxelles au centre, les villes reliées par des tronçons de route, de rail ou de mer (et d'air en 1960 et 2020). En 1840 : Bruxelles, Anvers, Gand, Ostende, Liège, Namur, Lille, Paris et Londres.

- Chaque transport ne va que sur son type de tronçon. Plusieurs chemins mènent souvent à la même ville.
- **Le réseau ne change pas pendant la partie.** La ligne de train vers Liège devient une amélioration à acheter.
- **Poser un trajet** : glisser une carte sur un tronçon qui part de Bruxelles. Une carte posée au bout d'un trajet le prolonge.
- **Les passagers** : glisser les voyageurs du guichet ou de la file sur le trajet. Chacun descend dans sa ville. Chaque tronçon affiche ses places (ex. 2/3).
- **Le soir** : les trajets avec des passagers partent et se paient. Les trajets vides sont annulés sans rien payer.
- **Un trajet en route ne peut pas être annulé.**

## Une journée, une partie

Une partie dure une époque, soit 6 journées (du lundi au samedi). Chaque journée est un tour :

1. **Le matin** : toutes les demandes du jour sont visibles dès le début (pas de version stressante). On pioche 4 cartes.
2. **La journée** : on pose les trajets, puis on y fait monter les passagers. Au guichet, on peut aussi dire « Attendez un peu » (retour dans la file) ou « Revenez demain » (banc).
3. **Le soir** : les trajets partent (la fumée ajoute des Suie au deck), les voyageurs arrivent, puis on gagne des cartes.
4. **La nuit** : les véhicules avancent. Les personnes sur le banc perdent 1 F de prime ; leur délai continue de courir.

## Le deck

Le joueur choisit son deck de départ, qui fait 8 cartes, et en pioche 4 par jour.

- **Le choix du deck de départ** : on le garde. 3 decks proposés pour le proto 1840 (voir plus haut).
- **Une carte jouée va à la défausse.** Elle ne revient pas à l'arrivée du véhicule. On remélange la défausse quand la pioche est vide.
- **On gagne des cartes le soir**, au comptoir (rareté et prix : voir la liste des cartes de 1840).
- **La Suie** encombre la main ; le Ramoneur et le Ramonage (5 F) en retirent une.

## Retiré pour la jam

Les événements annoncés (tempête, foire, nouvelle ligne, routes détrempées, fumées sur Bruxelles) sont retirés : ils compliquent trop le jeu.

- Les fumées sur Bruxelles disparaissent avec eux.
- Prime (carte), Plantation et bouton Refuser sont retirés (18 nov.).
- À voir plus tard : un seul événement à un moment de la partie.

## Travaillé ailleurs

Ces sujets sont ouverts, mais se règlent hors de ce doc.

| Sujet | Où |
| --- | --- |
| Les cartes : effets, decks de départ, rareté, coûts | [Le bureau carbone — cartes de 1840](https://claude.ai/artifact/DQkre3mziqbAJp5gHpxBpX) |
| Le proto 1840 pour le développeur | [Le bureau carbone — proto jouable 1840](https://claude.ai/artifact/KkzmErTiZKNPz7dDyUUC8y) |
| Les missions des voyageurs | Autre onglet |
| Gens servis par jour, prix, tarifs des voyageurs | Doc d'équilibrage |

## Plus tard et pistes

Rien n'est validé ici : ce sont des idées gardées pour après.

- **Une jauge de pollution** visible sur la carte, avec un effet sur l'argent (proposée le 18 nov., écartée pour l'instant).
- **Les succursales** : ouvrir une agence dans une autre ville. Elles regroupent plusieurs idées :
    - des trajets qui partent d'autres villes que Bruxelles (comme à Ticket to Ride, en surlignant les tronçons compatibles) ;
    - des voyageurs hors de Bruxelles, dont la demande se fait quand même au guichet (« un billet pour ma fille à Lille », « un aller-retour ») ;
    - monter dans un véhicule déjà en route, à la gare où il se trouve.
- **Le passage du deck d'une époque à l'autre**, et peut-être rénover des trajets d'une époque à l'autre.
- **Un événement unique** à un moment de la partie.
- **Réécrire le GDD** à partir de ce récapitulatif.
