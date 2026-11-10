# Le bureau carbone — GDD développeur (Unity)

Nov 10, 2026 · @Sophie

Game jam « Voyage » · moteur : Unity. Ce document remplace le premier GDD.

## En bref

Tu es employée de l'agence de transport Vandermeulen, à Bruxelles, en **1840, 1960 et 2020**. Chaque dossier est un voyage à organiser sous pression. Tu cherches à gagner de l'argent pour faire vivre ta famille ; tes choix touchent tes enfants, les descendants des voyageurs, et le monde, qui se dégrade sans que le jeu le dise jamais.

- **Contenu narratif** : l'[arbre des dossiers](https://claude.ai/artifact/DgHkjwnW1jdzQRp6aDUaq4) (25 dossiers, 6 fins). C'est la source des textes et des règles ; il s'exporte en JSON.
- **Prototypes de référence** : les [maquettes jouables 1840, 1960 et 2020](https://claude.ai/artifact/DvoFAeuEgq1EAP5XsQvkiR). Elles montrent l'ambiance et le rythme, mais **ce document fait foi** quand ils diffèrent.
- **Intentions** : rendre les choix difficiles sans jamais faire la leçon ; le message naît de l'écart entre ta réussite affichée et le monde qui s'abîme.

## Structure du jeu

Une partie dure environ 30 à 45 minutes et se déroule dans cet ordre :

1. **Prologue, 2100** (moins d'une minute). Le bureau de l'agence, abîmé. Une directrice te tend un dossier : « Retourne en 1840. » On montre l'enjeu, rien de plus.
2. **1840** : une pile de dossiers. C'est aussi le tutoriel.
3. **1960** : une pile de dossiers, ceux des descendants.
4. **2020** : une journée en direct.
5. **Fin, 2100** : un dernier dossier arrive sur ton bureau, avec la carte du monde que tu as façonnée, puis la fin obtenue.

**Le twist** : l'agence ne fait pas que du transport, elle tente de corriger l'histoire. Le prologue le laisse deviner, la fin le confirme.

**Continuité** : l'état du joueur (argent, enfants, monde, flags) traverse les trois époques sans remise à zéro. L'argent devient la fortune familiale, les enfants la relation de la lignée.

## Boucle de jeu d'une époque

1. **Le matin** : la règle ou l'ambiance du jour (post-it, message du patron, ciel dans la fenêtre).
2. **Un dossier arrive** dans la pile. On voit son expéditeur ; le délai n'apparaît que dans le texte (« après-demain », « avant le 17 mars »).
3. **Tu l'ouvres et tu choisis** une des 2 ou 3 options : un transport ou une décision personnelle (« le porter toi-même, de nuit », « fermer le bureau plus tôt »). Tu peux aussi garder un dossier pour plus tard.
4. **Le coup de tampon** : retour sonore et visuel fort. Le voyage part sur la carte.
5. **Le dossier suivant arrive** pendant ce temps : la pression monte (voir « Pression et stress »).
6. **Fin de l'époque** après 3 ou 4 dossiers, ou quand l'horloge atteint la fermeture.
7. **Le rapport** : ce qui est arrivé à chaque voyageur (avec la conséquence écrite de l'option choisie), l'argent gagné, une lettre ou un mot de tes enfants. Pas de jauge de carbone.

Une option choisie applique ses effets **immédiatement** à l'état du joueur, pose ses flags et détermine les dossiers suivants.

## État du joueur

| Variable | Valeur de départ | Visible par le joueur ? | Comment il la perçoit |
| --- | --- | --- | --- |
| `argent` (entier) | 0 | Oui, c'est le score | Compteur affiché en permanence |
| `enfants` (entier) | 5 | Non | Lettres et mots des enfants, ton du rapport, dossiers de famille |
| `monde` (entier, peut être négatif) | 0 | Jamais | Dégradation de l'interface, de la carte, du ciel |
| `flags` (ensemble de chaînes) | vide | Non | Déterminent quels dossiers et quelles fins apparaissent |

- Aucune borne n'est imposée aux valeurs ; seuls les seuils des conditions comptent.
- Les valeurs de départ et le nombre de dossiers par époque (4) sont réglables, et présents dans l'export JSON (`config`).

## Dossiers et arbre narratif

Le contenu vient de l'[arbre des dossiers](https://claude.ai/artifact/DgHkjwnW1jdzQRp6aDUaq4). Bouton « Exporter en JSON » : un fichier `bureau-carbone-arbre.json` à placer dans le projet Unity et à charger au démarrage. Le jeu ne code aucun texte en dur.

**Format du fichier**

```json
{
  "config": { "argent": 0, "enfants": 5, "monde": 0, "max": 4 },
  "dossiers": [
    { "id": "1840-marie", "era": "1840", "order": 1,
      "title": "L'adieu de Marie", "from": "Marie Vandenberghe, couturière",
      "text": "Mon fils Jan embarque…", "cond": "",
      "options": [
        { "label": "Train pour Anvers", "argent": 3, "enfants": 0, "monde": 2,
          "flags": "jan_adieu", "result": "Marie arrive à l'aube…" } ] } ],
  "fins": [ { "id": "fin-forteresse", "order": 2, "title": "La forteresse",
              "cond": "argent >= 30 et monde >= 25", "text": "…" } ]
}
```

- `flags` est une chaîne, plusieurs flags séparés par des virgules.
- `era` vaut `1840`, `1960` ou `2020`.

**Sélection des dossiers** (à reproduire exactement, c'est ce que fait le test de parcours de l'arbre) :

1. Pour l'époque en cours, prendre les dossiers non encore vus dont la condition est vraie, triés par `order` croissant.
2. Proposer le premier. Après le choix du joueur, appliquer les effets et les flags, puis recommencer l'étape 1.
3. Passer à l'époque suivante quand `max` dossiers ont été traités, ou quand aucun dossier n'est éligible.
4. Après 2020, prendre la première fin (par `order`) dont la condition est vraie. Une fin à condition vide sert de fin par défaut.

Conséquence : les dossiers d'un même créneau s'excluent selon l'état. Par exemple, en 1960, Mary arrive reconnaissante si `jan_adieu`, en colère si `jan_sans_adieu`.

**Grammaire des conditions**

| Écriture | Sens |
| --- | --- |
| *(vide)* | toujours vraie |
| `argent >= 6` | comparaison sur `argent`, `enfants` ou `monde` ; opérateurs `>=` `<=` `>` `<` `=` `==` `!=` |
| `flag:jan_adieu` | le flag a été posé |
| `!flag:jan_adieu` ou `non flag:jan_adieu` | le flag n'a pas été posé |
| `A et B` | les deux |
| `A ou B` | l'un ou l'autre ; `et` est prioritaire sur `ou` |

Pas de parenthèses : une condition est une liste de groupes séparés par `ou`, chaque groupe une liste de termes séparés par `et`.

**État actuel du contenu** : 25 dossiers (7 en 1840, 10 en 1960, 8 en 2020) et 6 fins, dont une secrète. Une simulation de tous les parcours possibles confirme que chaque dossier et chaque fin peuvent être atteints. Le contenu continue d'évoluer dans l'arbre.

## Les trois époques

|  | 1840 | 1960 | 2020 |
| --- | --- | --- | --- |
| Date du jeu | Lundi 2 mars 1840 | Lundi 7 mars 1960 | Lundi 10 février 2020 |
| Ce qu'on joue | La pile du mois | La pile du mois | Une journée en direct |
| Unité de durée des voyages | Jours | Jours | Heures |
| Carte (option C) | Avance en fin de journée | Avance un peu entre deux dossiers | Avance en direct |
| Transports | À pied, cheval, diligence, malle-poste, cavalier, voilier, bateau à vapeur, train à vapeur, montgolfière (exceptionnelle) | Train, train de nuit, voiture, camion, ambulance, paquebot, avion, avion à réaction, avion cargo | Vélo-cargo, scooter, voiture, train, TGV, train de nuit, train sous la Manche, bus, covoiturage, avion low-cost, avion, hélicoptère, jet privé, visio |
| Format des dossiers | Lettre manuscrite | Télégramme, message téléphonique, lettre tapée | SMS, mail, appel urgent |
| Style graphique | Ligne claire noir et blanc | Ligne claire couleur | Comics |
| Tentation dominante | Le train et le charbon, symboles du progrès | Le confort : quelqu'un paie toujours l'avion | La vitesse et le prix : l'avion à 19 €, le jet |
| Mécanique propre | Places limitées pour les transports propres | Places limitées (cabine, couchettes) | Dossiers qui arrivent en continu et expirent ; imprévus ; visio |

**Cohérence historique vérifiée pour 1840** : la ligne Bruxelles–Malines (5 mai 1835) est la première ligne de voyageurs du continent ; en 1840, Bruxelles est reliée à Anvers, Malines, Louvain, Gand, Bruges et Ostende, mais pas à Paris. C'est le destinataire qui paie le courrier (premier timbre belge en 1849).

**Durées** : chaque option a une fourchette (min–max) tirée au hasard à l'envoi. Le lent peut arriver à temps, le rapide peut avoir un incident. Ces fourchettes sont encore à intégrer à l'arbre (voir Questions ouvertes).

## La carte

La carte est le second écran : c'est là que les voyages vivent, et que le monde s'abîme.

- **Ce qu'elle montre** : chaque voyage envoyé, avec son tracé (style selon le transport : rail, route, mer, air), un marqueur qui avance, son heure ou sa date d'arrivée, puis « arrivé ».
- **Option C, le monde accélère** :
  - **1840** : rien ne bouge pendant la journée. À la fermeture, le mois défile en quelques secondes et les voyages arrivent (ou pas).
  - **1960** : après chaque dossier traité, la carte avance de quelques jours.
  - **2020** : les voyages avancent en temps réel pendant la journée ; le joueur doit surveiller à la fois le bureau et la carte.
- **Imprévus** (surtout en 2020) : affichés en bandeau « Flash info » sur la carte, ils allongent les voyages en cours. Exemples du prototype : grève des trains (+2 h sur le rail) et tempête (+1 h 30 sur les vols).
- **Traces** : les voyages très polluants laissent des taches (encre en 1840, fumée grise ensuite) qui s'accumulent d'une époque à l'autre. Voir « Dégradation de l'interface ».

## Pression et stress

- **L'horloge** : le bureau ouvre à 8 h et ferme à 18 h, en temps réel (réglable ; 4 à 5 minutes dans les prototypes). À la fermeture, les dossiers non traités sont reportés ou perdus.
- **Le dossier suivant** : il arrive pendant que tu lis le précédent (son et petite animation dans la pile).
- **Le patron** : messages qui tombent (« Le jet, c'est LA priorité »), et sa silhouette qui souffle derrière toi quand tu traînes.
- **Le client qui choisit à ta place** (2020) : chaque dossier a une heure limite de réponse. 25 minutes avant, le client relance (« Allô ? »). À l'heure limite, il annule et **prend lui-même l'option la plus polluante** : ne rien faire coûte aussi.
- **Places limitées** pour les transports sobres (1840 et 1960) : par exemple 3 places en diligence, 1 cavalier, 1 voilier par jour. Le train et la marche sont illimités.
- **Limite** : le stress sert la décision, il ne doit pas empêcher de lire les lettres. À régler en test.

## Dégradation de l'interface

Le jeu n'affiche jamais `monde`. Il le traduit en dégradation progressive du bureau, de la carte et des lettres. Plus le monde s'abîme, plus le bureau devient pénible à utiliser, sans un mot d'explication. Les dessins restent les mêmes : presque tout passe par le code et les shaders.

**Paliers proposés** (sur la valeur cumulée de `monde`, à régler en test ; une partie très polluante monte vers 50) :

| Palier | `monde` | Ce qui change |
| --- | --- | --- |
| 0 | moins de 8 | Rien : l'interface est propre |
| 1 | 8 à 17 | Papier légèrement jauni, quelques taches d'encre sur la carte, ciel un peu voilé |
| 2 | 18 à 29 | L'encre bave sur les lettres, le tampon colle (petit délai et double impression), brume sur la carte, ciel gris |
| 3 | 30 et plus | Lettres tachées et en partie illisibles, horloge qui s'emballe par moments, curseur qui traîne, carte embrumée, ciel noir |

| Effet | Technique suggérée |
| --- | --- |
| Papier jauni, taches, encre qui bave | Shader de UI : multiplication de couleur, texture de taches en overlay, léger flou ou déplacement sur le texte |
| Tampon qui colle | Code : délai avant validation, impression décalée, son étouffé |
| Horloge qui s'emballe | Code : accélération ponctuelle de l'aiguille et du temps de jeu |
| Curseur qui traîne | Code : interpolation retardée de la position du curseur dessiné |
| Brume et fumée sur la carte | Calque de brouillard (shader de bruit) dont l'opacité suit le palier |
| Ciel de la fenêtre | 3 dessins (propre, gris, noir) en fondu |

**Règle** : jamais de texte du type « pollution » ou « carbone ». Les lettres peuvent évoquer une chaleur inhabituelle ou une inondation, sans commentaire.

## Écrans et contrôles

Tout se joue à la souris.

- **Prologue et fin** : une scène fixe du bureau en 2100, un dossier, un texte court, un clic pour continuer.
- **Le bureau** (écran principal) : la pile de dossiers, la lettre ouverte, les tampons, l'horloge, le compteur d'argent, la fenêtre, la silhouette du patron, le fil de messages (2020).
- **La carte** : à côté du bureau en 2020 ; en 1840 et 1960, une carte murale qu'on regarde, et qui s'anime à la fermeture ou entre deux dossiers.
- **Le rapport d'époque** : une page par voyageur (conséquence de ton choix), l'argent, une lettre de tes enfants.

| Action | Commande |
| --- | --- |
| Ouvrir un dossier | Clic sur la pile |
| Choisir | Clic sur un tampon (ou glisser le tampon sur la lettre, à tester) |
| Garder pour plus tard | Bouton sur la lettre |
| Regarder la carte | Clic sur la carte murale (1840, 1960) ; toujours visible en 2020 |
| Fermer le bureau | Bouton, ou automatique à 18 h |

## Direction artistique

**Ligne claire, dessinée à la main par Sophie.** Contours noirs d'épaisseur régulière, aplats, pas de hachures. On reprend le style, jamais d'élément reconnaissable d'une BD existante.

| Époque | Rendu | Typographie (prototypes) |
| --- | --- | --- |
| 1840 | Noir et blanc, encre | IM Fell English (titres), Caveat (lettres manuscrites) |
| 1960 | Ligne claire couleur, aplats chauds, bleu et rouge | Patrick Hand (interface), Special Elite (machine à écrire) |
| 2020 | Comics : contours épais, trame de points, onomatopées (« TCHAK ! ») | Bangers (titres), Comic Neue (texte) |

**Un seul décor** : le même bureau à chaque époque. Seuls changent les objets, la fenêtre et la carte.

**Liste des dessins**

| Dessin | Quantité |
| --- | --- |
| Bureau (fond) | 1 par époque, ou 1 base + calques d'objets |
| Objets d'époque (plume, télégraphe, téléphone, écran, tampon) | Environ 3 par époque |
| Fenêtre | 3 états : propre, gris, noir |
| Carte | 1 par époque (1840 : Belgique et Manche ; 1960 et 2020 : Europe et Atlantique) |
| Supports de dossier (lettre, télégramme, écran de mail) | 1 ou 2 par époque |
| Silhouette du patron | 1 par époque |
| Icônes de transport pour les tampons | Environ 8 par époque |
| Prologue et fin 2100 | 1 scène |

Les taches, la brume et le jaunissement sont générés par le code : aucun dessin supplémentaire.

## Architecture Unity suggérée

Une base de départ, à adapter librement. Principe : **les règles en C# pur, testables sans scène ; l'interface ne fait qu'afficher l'état.**

| Élément | Rôle |
| --- | --- |
| `ContentData` | Classes `[Serializable]` qui miroitent le JSON (config, dossiers, options, fins), chargées depuis un `TextAsset` avec `JsonUtility` |
| `PlayerState` | `argent`, `enfants`, `monde`, `HashSet<string>` de flags ; sérialisable pour une sauvegarde |
| `ConditionParser` | Lit une condition (grammaire ci-dessus) et l'évalue sur `PlayerState`. À couvrir par des tests unitaires |
| `DossierSelector` | Applique l'algorithme de sélection (époque, `order`, `max`, dossiers vus), puis choisit la fin |
| `GameFlow` | Machine à états : Prologue → Époque (Matin → Dossiers → Fermeture → Rapport) × 3 → Fin |
| `DayClock` | Temps de jeu de 8 h à 18 h, vitesse réglable, événements à heure fixe (imprévus, messages du patron) |
| `TripManager` | Voyages en cours : départ, durée tirée dans la fourchette, retards d'imprévus, arrivée ; avance selon le rythme de l'époque (option C) |
| `MapView` | Tracés, marqueurs, taches, brume |
| `DegradationController` | Calcule le palier à partir de `monde` et pilote les matériaux et effets (papier, encre, tampon, curseur, horloge, ciel) |
| Vues UI | Pile, lettre, tampons, fil de messages, rapport, prologue et fin |

- **Interface** : uGUI (Canvas) est le plus simple pour poser des matériaux et shaders personnalisés sur les éléments.
- **Tests prioritaires** : grammaire des conditions, sélection des dossiers, et un parcours complet comparé au test de parcours de l'arbre (mêmes choix, même fin attendue).
- **Pour travailler avec Claude Code** : préciser la version exacte d'Unity et le système d'entrées utilisé ; relier les références dans l'éditeur reste un travail manuel.

## Planning

| Période | Objectif |
| --- | --- |
| Jusqu'au 15 novembre | Game design et histoire : ce document, contenu de l'arbre, textes des fins |
| 16 au 22 novembre | Unity : chargement du JSON, sélection des dossiers, boucle complète de 1840 avec placeholders. En parallèle : dessins de 1840 |
| 23 au 29 novembre | 1960 et 2020, carte en option C, dégradation, prologue et fin. Dessins de 1960 et 2020. Tests avec d'autres participants vers le 26 |
| Jusqu'au rendu | Signes et retours (sons, tampon, transitions), corrections, équilibrage, build |

**Ce qu'on coupe en premier si on est en retard**, dans cet ordre :

1. Les imprévus de la carte en dehors de 2020.
2. Les paliers 3 de dégradation (curseur, horloge folle).
3. Le prologue animé (un simple texte suffit).
4. La fin secrète.
5. En dernier recours : 2020 en pile, comme 1840 et 1960, au lieu de la journée en direct.

## Questions ouvertes

- [ ] Date exacte de rendu de la jam.
- [ ] Ajouter dans l'arbre les fourchettes de durée et les délais de chaque option (aujourd'hui seulement dans les prototypes).
- [ ] Décider si les places limitées et le « client qui choisit à ta place » existent à toutes les époques ou seulement là où les prototypes les mettent.
- [ ] Textes du prologue et de la scène finale de 2100.
- [ ] Seuils exacts des paliers de dégradation, après test.
- [ ] Le joueur incarne-t-il la même personne aux trois époques (voyage dans le temps) ou trois membres de la même lignée ?
- [ ] Version d'Unity et système d'entrées.
